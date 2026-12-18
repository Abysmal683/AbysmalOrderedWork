using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using OrderedWork.Config;
using OrderedWork.Core;
using OrderedWork.Data;
using RimWorld;
using UnityEngine;
using Verse;

namespace OrderedWork.Services
{
    /// <summary>
    /// RimWorld adapter for zone policy: map area APIs, saved PawnZoneBinding updates
    /// and live pawn restrictions. No per-tick or per-frame work; called from UI actions
    /// and draw-time read helpers only.
    /// </summary>
    public enum ZoneCreateFailure
    {
        None,
        NoMap,
        InvalidLabel,
        DuplicateLabel,
        MaxZones,
        AreaLabelConflict,
        SaveFailed
    }

    public enum ZoneRenameFailure
    {
        None,
        NotFound,
        InvalidLabel,
        DuplicateLabel,
        AreaLabelConflict,
        SaveFailed
    }

    public static class ZoneAssignmentService
    {
        private static FieldInfo? selectedAreaField;
        private static bool selectedAreaFieldResolved;

        public static bool IsAssignableArea(Area? area)
        {
            return area is Area_Allowed || area is Area_Home;
        }

        public static List<Area> AssignableAreas(Map? map)
        {
            List<Area> result = new List<Area>();
            if (map?.areaManager?.AllAreas == null)
            {
                return result;
            }
            foreach (Area area in map.areaManager.AllAreas)
            {
                if (area != null && IsAssignableArea(area))
                {
                    result.Add(area);
                }
            }
            result.Sort((a, b) => string.Compare(a.Label ?? "", b.Label ?? "",
                StringComparison.OrdinalIgnoreCase));
            return result;
        }

        /// <summary>
        /// Describes every area of a map for the zone manager list: allowed areas,
        /// Home and the default map zones, with label, color and current cell count.
        /// </summary>
        public static List<ZoneAreaInfo> DescribeMapAreas(Map? map)
        {
            List<ZoneAreaInfo> result = new List<ZoneAreaInfo>();
            foreach (Area area in CollectMapAreas(map))
            {
                ZoneAreaInfo? info = DescribeArea(area);
                if (info != null)
                {
                    result.Add(info);
                }
            }
            return result;
        }

        /// <summary>Describes one map area with its label, color and cell count.</summary>
        public static ZoneAreaInfo? DescribeArea(Area? area)
        {
            if (area == null)
            {
                return null;
            }
            return new ZoneAreaInfo
            {
                AreaId = area.ID,
                AreaUniqueId = area.GetUniqueLoadID() ?? "",
                Label = area.Label ?? area.InspectLabel ?? "",
                ColorHex = ToColorHex(area.Color),
                CellCount = area.TrueCount,
                AreaIsAllowed = area is Area_Allowed
            };
        }

        public static List<Area> CollectMapAreas(Map? map)
        {
            List<Area> result = new List<Area>();
            AreaManager? manager = map?.areaManager;
            if (manager == null)
            {
                return result;
            }
            HashSet<Area> seen = new HashSet<Area>();
            if (manager.AllAreas != null)
            {
                foreach (Area area in manager.AllAreas)
                {
                    AddArea(result, seen, area);
                }
            }
            AddArea(result, seen, manager.Home);
            AddArea(result, seen, manager.BuildRoof);
            AddArea(result, seen, manager.NoRoof);
            AddArea(result, seen, manager.SnowOrSandClear);
            AddArea(result, seen, manager.PollutionClear);
            return result;
        }

        /// <summary>Finds the concrete map area behind a merged zone manager row.</summary>
        public static Area? ResolveEntryArea(Map? map, ZoneListEntry? entry)
        {
            if (entry == null || !entry.HasArea)
            {
                return null;
            }
            Area? byId = null;
            foreach (Area area in CollectMapAreas(map))
            {
                if (entry.AreaId != 0 && area.ID == entry.AreaId)
                {
                    byId = area;
                }
                if (!string.IsNullOrEmpty(entry.AreaUniqueId)
                    && string.Equals(area.GetUniqueLoadID(), entry.AreaUniqueId,
                        StringComparison.Ordinal))
                {
                    return area;
                }
            }
            return byId;
        }

        private static void AddArea(List<Area> areas, HashSet<Area> seen, Area? area)
        {
            if (area != null && seen.Add(area))
            {
                areas.Add(area);
            }
        }

        public static bool TryCreateAllowedArea(Map? map, string? label, out Area_Allowed? created)
        {
            created = null;
            if (map?.areaManager == null)
            {
                return false;
            }
            if (!map.areaManager.TryMakeNewAllowed(out Area_Allowed allowed) || allowed == null)
            {
                return false;
            }
            string trimmed = (label ?? "").Trim();
            if (trimmed.Length > 0)
            {
                allowed.SetLabel(trimmed);
            }
            created = allowed;
            return true;
        }

        public static bool RenameArea(Area? area, string? label)
        {
            if (!(area is Area_Allowed allowed))
            {
                return false;
            }
            string trimmed = (label ?? "").Trim();
            if (trimmed.Length == 0)
            {
                return false;
            }
            string oldLabel = allowed.Label ?? "";
            allowed.SetLabel(trimmed);
            UpdateBindingLabelsForArea(allowed, oldLabel, trimmed);
            return true;
        }

        /// <summary>Resolves the global definition to the allowed area of a map by label.</summary>
        public static Area_Allowed? ResolveZoneArea(Map? map, ZoneDefinition? definition)
        {
            if (map == null || definition == null)
            {
                return null;
            }
            return FindAllowedAreaByLabel(map, definition.Label);
        }

        public static Area_Allowed? FindAllowedAreaByLabel(Map? map, string? label)
        {
            if (map?.areaManager?.AllAreas == null || string.IsNullOrWhiteSpace(label))
            {
                return null;
            }
            string trimmed = label.Trim();
            foreach (Area area in map.areaManager.AllAreas)
            {
                if (area is Area_Allowed allowed
                    && string.Equals((allowed.Label ?? "").Trim(), trimmed,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return allowed;
                }
            }
            return null;
        }

        public static bool IsZoneDefinitionUsedOnAnyMap(ZoneDefinition? definition)
        {
            if (definition == null || Find.Maps == null)
            {
                return false;
            }
            foreach (Map map in Find.Maps)
            {
                if (ResolveZoneArea(map, definition) != null)
                {
                    return true;
                }
            }
            return false;
        }

        public static string DefaultZoneColorForNewDefinition()
        {
            List<ZoneDefinition> definitions = ZoneDefinitionStore.LoadCached();
            int index = definitions.Count % ZonePolicyRules.ColorPalette.Length;
            return ZonePolicyRules.ColorPalette[index];
        }

        /// <summary>
        /// Creates the global ZoneDefinition and its Area_Allowed on the selected map.
        /// Fails without mutating either store when the label is invalid/duplicated,
        /// the map cannot hold another allowed area, or the area label is taken.
        /// </summary>
        public static bool TryCreateZoneDefinition(Map? map, string? label,
            out ZoneDefinition? definition, out ZoneCreateFailure failure)
        {
            definition = null;
            failure = ZoneCreateFailure.None;
            if (map?.areaManager == null)
            {
                failure = ZoneCreateFailure.NoMap;
                return false;
            }
            string trimmed = (label ?? "").Trim();
            if (trimmed.Length == 0)
            {
                failure = ZoneCreateFailure.InvalidLabel;
                return false;
            }
            List<ZoneDefinition> definitions = ZoneDefinitionStore.LoadCached();
            if (!ZonePolicyRules.IsDefinitionLabelAvailable(definitions, trimmed, null))
            {
                failure = ZoneCreateFailure.DuplicateLabel;
                return false;
            }
            if (!IsAreaLabelAvailable(map, trimmed, null))
            {
                failure = ZoneCreateFailure.AreaLabelConflict;
                return false;
            }
            if (!map.areaManager.CanMakeNewAllowed())
            {
                failure = ZoneCreateFailure.MaxZones;
                return false;
            }
            if (!TryCreateAllowedArea(map, trimmed, out Area_Allowed? area) || area == null)
            {
                failure = ZoneCreateFailure.MaxZones;
                return false;
            }
            string color = ZonePolicyRules.ColorPalette[
                definitions.Count % ZonePolicyRules.ColorPalette.Length];
            string key = ZonePolicyRules.UniqueKey(trimmed,
                definitions.Select(value => value?.Key ?? ""));
            ZoneDefinition created = new ZoneDefinition
            {
                Key = key,
                Label = trimmed,
                ColorHex = color
            };
            created.Normalize();
            if (!ZoneDefinitionStore.Save(created))
            {
                area.Delete();
                failure = ZoneCreateFailure.SaveFailed;
                return false;
            }
            ApplyAreaColor(area, created.ColorHex);
            definition = created;
            return true;
        }

        /// <summary>
        /// Renames the global definition and every matching map area whose label is
        /// free. Renames bindings of renamed areas so legacy label fallbacks keep working.
        /// </summary>
        public static bool RenameZoneDefinition(ZoneDefinition? definition, string? newLabel,
            Map? selectedMap, out ZoneRenameFailure failure)
        {
            failure = ZoneRenameFailure.None;
            if (definition == null)
            {
                failure = ZoneRenameFailure.NotFound;
                return false;
            }
            string trimmed = (newLabel ?? "").Trim();
            if (trimmed.Length == 0)
            {
                failure = ZoneRenameFailure.InvalidLabel;
                return false;
            }
            List<ZoneDefinition> definitions = ZoneDefinitionStore.LoadCached();
            if (!ZonePolicyRules.IsDefinitionLabelAvailable(definitions, trimmed, definition.Key))
            {
                failure = ZoneRenameFailure.DuplicateLabel;
                return false;
            }
            string oldLabel = definition.Label ?? "";
            if (selectedMap != null)
            {
                Area_Allowed? selectedArea = FindAllowedAreaByLabel(selectedMap, oldLabel);
                if (!IsAreaLabelAvailable(selectedMap, trimmed, selectedArea))
                {
                    failure = ZoneRenameFailure.AreaLabelConflict;
                    return false;
                }
            }
            definition.Label = trimmed;
            definition.Normalize();
            if (!ZoneDefinitionStore.Save(definition))
            {
                definition.Label = oldLabel;
                definition.Normalize();
                failure = ZoneRenameFailure.SaveFailed;
                return false;
            }
            if (Find.Maps != null)
            {
                foreach (Map map in Find.Maps)
                {
                    Area_Allowed? area = FindAllowedAreaByLabel(map, oldLabel);
                    if (area == null)
                    {
                        continue;
                    }
                    if (!IsAreaLabelAvailable(map, trimmed, area))
                    {
                        continue;
                    }
                    RenameArea(area, trimmed);
                }
            }
            return true;
        }

        public static bool SetZoneColor(ZoneDefinition? definition, string? colorHex)
        {
            if (definition == null || !ZonePolicyRules.TryParseZoneColor(colorHex, out _, out _, out _))
            {
                return false;
            }
            string normalized = ZonePolicyRules.NormalizeColorHex(colorHex);
            definition.ColorHex = normalized;
            if (!ZoneDefinitionStore.Save(definition))
            {
                return false;
            }
            if (Find.Maps != null)
            {
                foreach (Map map in Find.Maps)
                {
                    Area_Allowed? area = FindAllowedAreaByLabel(map, definition.Label);
                    if (area != null)
                    {
                        ApplyAreaColor(area, normalized);
                    }
                }
            }
            return true;
        }

        public static void ApplyAreaColor(Area_Allowed? area, string? colorHex)
        {
            if (area == null || !ZonePolicyRules.TryParseZoneColor(colorHex, out int red,
                out int green, out int blue))
            {
                return;
            }
            area.SetColor(new Color(red / 255f, green / 255f, blue / 255f, 1f));
        }

        public static bool SetAreaColor(Area? area, string? colorHex)
        {
            if (!(area is Area_Allowed allowed)
                || !ZonePolicyRules.TryParseZoneColor(colorHex, out int red,
                    out int green, out int blue))
            {
                return false;
            }
            allowed.SetColor(new Color(red / 255f, green / 255f, blue / 255f, 1f));
            allowed.MarkForDraw();
            return true;
        }

        public static string ToColorHex(Color color)
        {
            return ZonePolicyRules.FormatColorHex(
                Mathf.RoundToInt(Mathf.Clamp01(color.r) * 255f),
                Mathf.RoundToInt(Mathf.Clamp01(color.g) * 255f),
                Mathf.RoundToInt(Mathf.Clamp01(color.b) * 255f));
        }

        /// <summary>
        /// Starts the vanilla allowed-area expand/shrink designator for one area.
        /// Vanilla keeps the active area in the private static Designator_AreaAllowed.selectedArea
        /// field; there is no public setter, so it is set through cached reflection.
        /// </summary>
        public static bool TryActivateAreaDesignator(Area? area, bool expand)
        {
            return TryActivateAreaDesignator(area, expand, out _);
        }

        public static bool TryActivateAreaDesignator(Area? area, bool expand,
            out Designator? designator)
        {
            designator = null;
            if (!(area is Area_Allowed) || area.Map == null || Find.CurrentMap != area.Map
                || Find.DesignatorManager == null)
            {
                return false;
            }
            try
            {
                if (!selectedAreaFieldResolved)
                {
                    selectedAreaField = typeof(Designator_AreaAllowed).GetField("selectedArea",
                        BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                    selectedAreaFieldResolved = true;
                }
                if (selectedAreaField == null)
                {
                    return false;
                }
                Designator created = expand
                    ? (Designator)new Designator_AreaAllowedExpand()
                    : new Designator_AreaAllowedClear();
                selectedAreaField.SetValue(null, area);
                Find.DesignatorManager.Select(created);
                designator = created;
                return true;
            }
            catch (Exception)
            {
                designator = null;
                return false;
            }
        }

        /// <summary>
        /// Vanilla has no invert area designator; the closest vanilla API is
        /// Area.Invert(), applied directly to the selected allowed area.
        /// </summary>
        public static bool TryInvertArea(Area? area)
        {
            if (!(area is Area_Allowed allowed) || area.Map == null
                || Find.CurrentMap != area.Map)
            {
                return false;
            }
            allowed.Invert();
            allowed.MarkForDraw();
            return true;
        }

        private static void UpdateBindingLabelsForArea(Area area, string oldLabel, string newLabel)
        {
            Map? map = area.Map;
            if (map == null)
            {
                return;
            }
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            if (component?.entries == null)
            {
                return;
            }
            List<ZoneDefinition> definitions = ZoneDefinitionStore.LoadCached();
            string resolvedKey = ZonePolicyRules.KeyForAreaLabel(definitions, newLabel);
            foreach (PawnWorkOrder entry in component.entries)
            {
                if (entry?.zones == null)
                {
                    continue;
                }
                foreach (PawnZoneBinding binding in entry.zones)
                {
                    if (binding == null || binding.mapUniqueId != map.uniqueID
                        || binding.unrestricted)
                    {
                        continue;
                    }
                    bool matches = binding.areaId == area.ID
                        || (!string.IsNullOrEmpty(binding.areaUniqueId)
                            && string.Equals(binding.areaUniqueId, area.GetUniqueLoadID(),
                                StringComparison.Ordinal))
                        || (!string.IsNullOrEmpty(oldLabel)
                            && string.Equals(binding.areaLabel ?? "", oldLabel,
                                StringComparison.OrdinalIgnoreCase));
                    if (!matches)
                    {
                        continue;
                    }
                    binding.areaLabel = newLabel;
                    if (!string.IsNullOrEmpty(resolvedKey))
                    {
                        binding.zoneKey = resolvedKey;
                    }
                }
            }
        }

        public static bool IsAreaLabelAvailable(Map? map, string? label, Area? ignore)
        {
            string trimmed = (label ?? "").Trim();
            if (trimmed.Length == 0)
            {
                return false;
            }
            if (map?.areaManager?.AllAreas == null)
            {
                return true;
            }
            foreach (Area area in map.areaManager.AllAreas)
            {
                if (area == null || area == ignore)
                {
                    continue;
                }
                if (string.Equals(area.Label ?? "", trimmed, StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }
            return true;
        }

        public static string SuggestZoneName(Map? map, string pattern)
        {
            if (string.IsNullOrEmpty(pattern))
            {
                pattern = "Zone {0}";
            }
            for (int index = 1; index < 10000; index++)
            {
                string candidate = string.Format(pattern, index);
                if (IsAreaLabelAvailable(map, candidate, null))
                {
                    return candidate;
                }
            }
            return string.Format(pattern, 1);
        }

        /// <summary>
        /// Resolves a saved binding on a map by area ID, unique load ID, or the saved
        /// label as the last fallback (S4).
        /// </summary>
        public static Area? ResolveArea(Map? map, PawnZoneBinding? binding)
        {
            return ResolveArea(map, binding, ZoneDefinitionStore.LoadCached());
        }

        /// <summary>
        /// Resolves a saved binding on a map: a logical zoneKey resolves through the
        /// global definition label first; legacy bindings fall back to area ID, unique
        /// load ID and finally the saved label (S4).
        /// </summary>
        public static Area? ResolveArea(Map? map, PawnZoneBinding? binding,
            IReadOnlyList<ZoneDefinition>? definitions)
        {
            if (map?.areaManager?.AllAreas == null || binding == null || binding.unrestricted)
            {
                return null;
            }
            if (!string.IsNullOrEmpty(binding.zoneKey))
            {
                ZoneDefinition? definition = ZonePolicyRules.FindDefinition(definitions, binding.zoneKey);
                Area_Allowed? byDefinition = ResolveZoneArea(map, definition);
                if (byDefinition != null)
                {
                    return byDefinition;
                }
            }
            Area? byId = null;
            Area? byLabel = null;
            foreach (Area area in map.areaManager.AllAreas)
            {
                if (area == null)
                {
                    continue;
                }
                if (area.ID == binding.areaId
                    || (!string.IsNullOrEmpty(binding.areaUniqueId)
                        && string.Equals(area.GetUniqueLoadID(), binding.areaUniqueId, StringComparison.Ordinal)))
                {
                    byId = area;
                    break;
                }
                if (byLabel == null && !string.IsNullOrEmpty(binding.areaLabel)
                    && string.Equals(area.Label ?? "", binding.areaLabel, StringComparison.OrdinalIgnoreCase))
                {
                    byLabel = area;
                }
            }
            return byId ?? byLabel;
        }

        public static void AssignPawn(Pawn? pawn, Map? map, Area? area, PolicySource source = PolicySource.Manual)
        {
            if (pawn == null || map == null)
            {
                return;
            }
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            PawnWorkOrder? entry = component?.GetOrCreateEntry(pawn);
            if (entry == null)
            {
                return;
            }
            List<ZoneBinding> current = ToCoreBindings(entry.zones);
            List<ZoneBinding> updated = ZonePolicyRules.UpsertBinding(current, map.uniqueID, ToTarget(area));
            ApplyBindings(entry, updated, source);
            if (pawn.Map == map && pawn.playerSettings != null)
            {
                pawn.playerSettings.AreaRestrictionInPawnCurrentMap = area;
            }
        }

        /// <summary>
        /// One-shot bulk assignment to every pawn assigned on the map (free colonists
        /// plus any pawn with an existing order on that map). Returns the pawn count.
        /// </summary>
        public static int ApplyToAllPawnsInMap(Map? map, Area? area)
        {
            if (map == null)
            {
                return 0;
            }
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            if (component == null)
            {
                return 0;
            }
            List<Pawn> pawns = new List<Pawn>();
            Dictionary<string, Pawn> pawnById = new Dictionary<string, Pawn>(StringComparer.Ordinal);
            if (map.mapPawns != null)
            {
                foreach (Pawn pawn in map.mapPawns.FreeColonists)
                {
                    AddPawn(pawns, pawnById, pawn);
                }
            }
            if (component.entries != null)
            {
                foreach (PawnWorkOrder entry in component.entries)
                {
                    if (entry?.pawn == null || entry.pawn.Dead || entry.pawn.Map != map
                        || entry.pawn.playerSettings == null)
                    {
                        continue;
                    }
                    AddPawn(pawns, pawnById, entry.pawn);
                }
            }
            List<ZonePawnBindings> payload = new List<ZonePawnBindings>(pawns.Count);
            foreach (Pawn pawn in pawns)
            {
                PawnWorkOrder? entry = component.GetEntry(pawn);
                payload.Add(new ZonePawnBindings
                {
                    PawnId = pawn.GetUniqueLoadID(),
                    Bindings = ToCoreBindings(entry?.zones)
                });
            }
            List<ZonePawnBindings> assigned = ZonePolicyRules.AssignBulk(payload, map.uniqueID, ToTarget(area));
            int count = 0;
            foreach (ZonePawnBindings bulk in assigned)
            {
                if (!pawnById.TryGetValue(bulk.PawnId, out Pawn? pawn) || pawn == null)
                {
                    continue;
                }
                PawnWorkOrder? entry = component.GetOrCreateEntry(pawn);
                if (entry == null)
                {
                    continue;
                }
                ApplyBindings(entry, bulk.Bindings, PolicySource.Manual);
                if (pawn.Map == map && pawn.playerSettings != null)
                {
                    pawn.playerSettings.AreaRestrictionInPawnCurrentMap = area;
                }
                count++;
            }
            return count;
        }

        /// <summary>
        /// Snapshot of pawn bindings and live map restrictions for the map, used by
        /// used-by counts and safe-delete affected pawn collection.
        /// </summary>
        public static List<ZonePawnUsage> BuildUsages(Map? map)
        {
            List<ZonePawnUsage> result = new List<ZonePawnUsage>();
            if (map == null)
            {
                return result;
            }
            Dictionary<string, ZonePawnUsage> byId = new Dictionary<string, ZonePawnUsage>(StringComparer.Ordinal);
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            if (component?.entries != null)
            {
                foreach (PawnWorkOrder entry in component.entries)
                {
                    if (entry == null)
                    {
                        continue;
                    }
                    string id = entry.pawn != null ? entry.pawn.GetUniqueLoadID() : (entry.pawnId ?? "");
                    if (string.IsNullOrEmpty(id))
                    {
                        continue;
                    }
                    if (!byId.TryGetValue(id, out ZonePawnUsage? usage))
                    {
                        usage = new ZonePawnUsage { PawnId = id };
                        byId[id] = usage;
                        result.Add(usage);
                    }
                    if (entry.zones != null)
                    {
                        foreach (PawnZoneBinding binding in entry.zones)
                        {
                            if (binding != null)
                            {
                                usage.Bindings.Add(ToCore(binding));
                            }
                        }
                    }
                    if (entry.pawn != null && entry.pawn.Map == map && entry.pawn.playerSettings != null)
                    {
                        FillLive(usage, entry.pawn);
                    }
                }
            }
            if (map.mapPawns?.AllPawnsSpawned != null)
            {
                foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned)
                {
                    if (pawn == null || pawn.Dead || pawn.playerSettings == null)
                    {
                        continue;
                    }
                    string id = pawn.GetUniqueLoadID();
                    if (!byId.TryGetValue(id, out ZonePawnUsage? usage))
                    {
                        usage = new ZonePawnUsage { PawnId = id };
                        byId[id] = usage;
                        result.Add(usage);
                    }
                    FillLive(usage, pawn);
                }
            }
            return result;
        }

        public static List<string> AffectedPawnLabels(Map? map, Area? area)
        {
            List<string> labels = new List<string>();
            if (map == null || area == null)
            {
                return labels;
            }
            List<ZonePawnUsage> usages = BuildUsages(map);
            List<string> ids = ZonePolicyRules.AffectedPawnIds(usages, map.uniqueID, ToTarget(area));
            if (ids.Count == 0)
            {
                return labels;
            }
            Dictionary<string, Pawn> pawnById = new Dictionary<string, Pawn>(StringComparer.Ordinal);
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            if (component?.entries != null)
            {
                foreach (PawnWorkOrder entry in component.entries)
                {
                    if (entry?.pawn != null)
                    {
                        pawnById[entry.pawn.GetUniqueLoadID()] = entry.pawn;
                    }
                }
            }
            if (map.mapPawns?.AllPawnsSpawned != null)
            {
                foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned)
                {
                    if (pawn != null)
                    {
                        pawnById[pawn.GetUniqueLoadID()] = pawn;
                    }
                }
            }
            foreach (string id in ids)
            {
                if (pawnById.TryGetValue(id, out Pawn? pawn) && pawn != null)
                {
                    string label = pawn.LabelShort;
                    labels.Add(string.IsNullOrEmpty(label) ? id : label);
                }
                else
                {
                    labels.Add(id);
                }
            }
            return labels;
        }

        /// <summary>
        /// Safe delete: reassigns every affected binding and live restriction to the
        /// replacement (null = Unrestricted), removes the area from map.areaManager and
        /// leaves no saved binding pointing at the deleted area.
        /// </summary>
        public static int DeleteAreaSafe(Map? map, Area? area, Area? replacementArea)
        {
            if (map?.areaManager == null || area == null)
            {
                return 0;
            }
            if (replacementArea == area)
            {
                replacementArea = null;
            }
            ZoneTarget deleted = ToTarget(area);
            ZoneTarget replacement = ToTarget(replacementArea);
            List<ZonePawnUsage> usages = BuildUsages(map);
            List<string> affectedIds = ZonePolicyRules.AffectedPawnIds(usages, map.uniqueID, deleted);
            HashSet<string> affected = new HashSet<string>(affectedIds, StringComparer.Ordinal);
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            if (component?.entries != null)
            {
                foreach (PawnWorkOrder entry in component.entries)
                {
                    if (entry == null)
                    {
                        continue;
                    }
                    string key = EntryKey(entry);
                    List<ZoneBinding> core = ToCoreBindings(entry.zones);
                    List<ZoneBinding> updated = ZonePolicyRules.ReassignForDelete(
                        core, map.uniqueID, deleted, replacement);
                    if (affected.Contains(key))
                    {
                        updated = ZonePolicyRules.UpsertBinding(updated, map.uniqueID, replacement);
                        if (entry.pawn != null && entry.pawn.Map == map && entry.pawn.playerSettings != null)
                        {
                            entry.pawn.playerSettings.AreaRestrictionInPawnCurrentMap = replacementArea;
                        }
                    }
                    ApplyBindings(entry, updated, PolicySource.Manual);
                }
            }
            if (map.mapPawns?.AllPawnsSpawned != null)
            {
                foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned)
                {
                    if (pawn == null || pawn.Dead)
                    {
                        continue;
                    }
                    string id = pawn.GetUniqueLoadID();
                    if (!affected.Contains(id))
                    {
                        continue;
                    }
                    if (pawn.playerSettings != null)
                    {
                        pawn.playerSettings.AreaRestrictionInPawnCurrentMap = replacementArea;
                    }
                    if (component == null)
                    {
                        continue;
                    }
                    PawnWorkOrder? entry = component.GetOrCreateEntry(pawn);
                    if (entry == null)
                    {
                        continue;
                    }
                    List<ZoneBinding> core = ToCoreBindings(entry.zones);
                    List<ZoneBinding> updated = ZonePolicyRules.UpsertBinding(
                        core, map.uniqueID, replacement);
                    ApplyBindings(entry, updated, PolicySource.Manual);
                }
            }
            area.Delete();
            return affectedIds.Count;
        }

        private static string EntryKey(PawnWorkOrder entry)
        {
            return entry.pawn != null ? entry.pawn.GetUniqueLoadID() : (entry.pawnId ?? "");
        }

        private static void AddPawn(List<Pawn> pawns, Dictionary<string, Pawn> pawnById, Pawn? pawn)
        {
            if (pawn == null || pawn.Dead || pawn.playerSettings == null)
            {
                return;
            }
            string id = pawn.GetUniqueLoadID();
            if (string.IsNullOrEmpty(id) || pawnById.ContainsKey(id))
            {
                return;
            }
            pawnById[id] = pawn;
            pawns.Add(pawn);
        }

        private static void FillLive(ZonePawnUsage usage, Pawn pawn)
        {
            Area? live = pawn.playerSettings != null
                ? pawn.playerSettings.AreaRestrictionInPawnCurrentMap
                : null;
            if (live == null)
            {
                usage.LiveHasArea = false;
                usage.LiveAreaId = 0;
                usage.LiveAreaUniqueId = "";
                return;
            }
            usage.LiveHasArea = true;
            usage.LiveAreaId = live.ID;
            usage.LiveAreaUniqueId = live.GetUniqueLoadID();
        }

        private static ZoneTarget ToTarget(Area? area)
        {
            if (area == null)
            {
                return ZoneTarget.UnrestrictedTarget;
            }
            string zoneKey = ZonePolicyRules.KeyForAreaLabel(
                ZoneDefinitionStore.LoadCached(), area.Label);
            return ZoneTarget.ForArea(area.ID, area.GetUniqueLoadID(), area.Label, zoneKey);
        }

        private static ZoneBinding ToCore(PawnZoneBinding binding)
        {
            return new ZoneBinding
            {
                MapUniqueId = binding.mapUniqueId,
                AreaId = binding.areaId,
                AreaUniqueId = binding.areaUniqueId ?? "",
                AreaLabel = binding.areaLabel ?? "",
                Unrestricted = binding.unrestricted,
                ZoneKey = binding.zoneKey ?? ""
            };
        }

        private static List<ZoneBinding> ToCoreBindings(List<PawnZoneBinding>? zones)
        {
            List<ZoneBinding> result = new List<ZoneBinding>();
            if (zones == null)
            {
                return result;
            }
            foreach (PawnZoneBinding binding in zones)
            {
                if (binding != null)
                {
                    result.Add(ToCore(binding));
                }
            }
            return result;
        }

        private static void ApplyBindings(PawnWorkOrder entry, List<ZoneBinding> bindings, PolicySource source)
        {
            if (entry.zones == null)
            {
                entry.zones = new List<PawnZoneBinding>();
            }
            List<PawnZoneBinding> existing = entry.zones.Where(b => b != null).ToList();
            List<PawnZoneBinding> result = new List<PawnZoneBinding>(bindings.Count);
            foreach (ZoneBinding binding in bindings)
            {
                PawnZoneBinding? prior = existing.FirstOrDefault(b => b.mapUniqueId == binding.MapUniqueId);
                if (prior != null && SameBindingTarget(prior, binding))
                {
                    prior.areaLabel = binding.AreaLabel ?? "";
                    prior.zoneKey = binding.ZoneKey ?? "";
                    result.Add(prior);
                    continue;
                }
                result.Add(new PawnZoneBinding
                {
                    mapUniqueId = binding.MapUniqueId,
                    areaId = binding.AreaId,
                    areaUniqueId = binding.AreaUniqueId ?? "",
                    areaLabel = binding.AreaLabel ?? "",
                    unrestricted = binding.Unrestricted,
                    source = source,
                    zoneKey = binding.ZoneKey ?? ""
                });
            }
            entry.zones.Clear();
            entry.zones.AddRange(result);
        }

        private static bool SameBindingTarget(PawnZoneBinding prior, ZoneBinding binding)
        {
            if (prior.unrestricted != binding.Unrestricted)
            {
                return false;
            }
            if (binding.Unrestricted)
            {
                return true;
            }
            if (prior.areaId != binding.AreaId)
            {
                return false;
            }
            if (!string.Equals(prior.zoneKey ?? "", binding.ZoneKey ?? "",
                StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
            return string.Equals(prior.areaUniqueId ?? "", binding.AreaUniqueId ?? "",
                StringComparison.Ordinal);
        }
    }
}
