using System;
using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.Config;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Data;
using RimWorld;
using UnityEngine;
using Verse;

namespace AbysmalOrderedWork.Services
{
    public static partial class ZoneAssignmentService
    {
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

        /// <summary>
        /// S26: renames the actual Area_Allowed on its map, checking duplicate names
        /// only within that map (same names on other maps stay allowed) and updating
        /// bindings and safe-zone names that referenced it.
        /// </summary>
        public static bool RenameArea(Map? map, Area? area, string? label,
            out ZoneRenameFailure failure)
        {
            failure = ZoneRenameFailure.None;
            if (!(area is Area_Allowed allowed))
            {
                failure = ZoneRenameFailure.NotFound;
                return false;
            }
            Map? ownerMap = map ?? allowed.Map;
            if (ownerMap == null)
            {
                failure = ZoneRenameFailure.NotFound;
                return false;
            }
            string trimmed = (label ?? "").Trim();
            if (!ZonePolicyRules.IsValidAreaLabel(trimmed))
            {
                failure = ZoneRenameFailure.InvalidLabel;
                return false;
            }
            string oldLabel = allowed.Label ?? "";
            if (string.Equals(oldLabel, trimmed, StringComparison.Ordinal))
            {
                return true;
            }
            if (!IsAreaLabelAvailable(ownerMap, trimmed, allowed))
            {
                failure = ZoneRenameFailure.DuplicateLabel;
                return false;
            }
            allowed.SetLabel(trimmed);
            UpdateBindingLabelsForArea(allowed, oldLabel, trimmed);
            return true;
        }

        /// <summary>
        /// S31/S85: next free vanilla-style default allowed-area name using
        /// RimWorld's localized AreaDefaultLabel base (for example Area 1 or
        /// Área 1), scanning the current map's listed area labels.
        /// </summary>
        public static string DefaultAreaName(Map? map)
        {
            List<string> labels = new List<string>();
            foreach (ZoneAreaInfo info in DescribeMapAreas(map))
            {
                labels.Add(info.Label);
            }
            return ZonePolicyRules.NextDefaultAreaName(labels, DefaultAreaLabelFormat());
        }

        private static string DefaultAreaLabelFormat()
        {
            string localized = AreaDefaultLabelKey.Translate("{0}");
            return ZonePolicyRules.NormalizeAreaLabelFormat(localized);
        }

        /// <summary>
        /// S26/S31/S85: creates only the map's Area_Allowed through vanilla
        /// AreaManager.TryMakeNewAllowed, checking duplicate names only within that
        /// map. Empty text uses the next free localized default name. No global
        /// definition store is written.
        /// </summary>
        public static bool TryCreateZoneArea(Map? map, string? label,
            out Area_Allowed? created, out ZoneCreateFailure failure)
        {
            created = null;
            failure = ZoneCreateFailure.None;
            if (map?.areaManager == null)
            {
                failure = ZoneCreateFailure.NoMap;
                return false;
            }
            string trimmed = (label ?? "").Trim();
            if (trimmed.Length == 0)
            {
                trimmed = DefaultAreaName(map);
            }
            if (!ZonePolicyRules.IsValidAreaLabel(trimmed))
            {
                failure = ZoneCreateFailure.InvalidLabel;
                return false;
            }
            if (!IsAreaLabelAvailable(map, trimmed, null))
            {
                failure = ZoneCreateFailure.DuplicateLabel;
                return false;
            }
            if (!map.areaManager.CanMakeNewAllowed())
            {
                failure = ZoneCreateFailure.MaxZones;
                return false;
            }
            int paletteIndex = CollectMapAreas(map).Count;
            if (!TryCreateAllowedArea(map, trimmed, out Area_Allowed? area) || area == null)
            {
                failure = ZoneCreateFailure.MaxZones;
                return false;
            }
            string color = ZonePolicyRules.ColorPalette[
                paletteIndex % ZonePolicyRules.ColorPalette.Length];
            SetAreaColor(area, color);
            created = area;
            return true;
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

        /// <summary>
        /// True when the area can use the vanilla expand/reduce/invert actions: an
        /// allowed or Home area of the map the player is currently viewing.
        /// </summary>
        public static bool CanUseAreaActions(Area? area)
        {
            if (area == null || !ZonePolicyRules.CanUseAreaActions(KindOf(area))
                || area.Map == null || Find.CurrentMap == null)
            {
                return false;
            }
            return area.Map == Find.CurrentMap
                || area.Map.uniqueID == Find.CurrentMap.uniqueID;
        }

        public static bool TryActivateAreaDesignator(Area? area, bool expand,
            out Designator? designator)
        {
            designator = null;
            if (!CanUseAreaActions(area) || Find.DesignatorManager == null)
            {
                return false;
            }
            Area target = area!;
            try
            {
                Designator created;
                if (target is Area_Home)
                {
                    Designator_AreaAllowed.selectedArea = null;
                    created = expand
                        ? (Designator)new Designator_AreaHomeExpand()
                        : new Designator_AreaHomeClear();
                }
                else
                {
                    // Vanilla keeps the active allowed area in the public static field;
                    // assign it before constructing and selecting the designator so the
                    // Gizmo reads it.
                    Designator_AreaAllowed.selectedArea = target;
                    created = expand
                        ? (Designator)new Designator_AreaAllowedExpand()
                        : new Designator_AreaAllowedClear();
                }
                Find.DesignatorManager.Select(created);
                if (!object.ReferenceEquals(Find.DesignatorManager.SelectedDesignator, created))
                {
                    designator = null;
                    return false;
                }
                designator = created;
                return true;
            }
            catch (Exception)
            {
                Designator_AreaAllowed.selectedArea = null;
                designator = null;
                return false;
            }
        }

        /// <summary>
        /// Vanilla has no invert area designator; the closest vanilla API is
        /// Area.Invert(), applied directly to the selected allowed or Home area.
        /// </summary>
        public static bool TryInvertArea(Area? area)
        {
            if (area == null
                || !ZonePolicyRules.CanUseAreaActions(KindOf(area))
                || area.Map == null || Find.CurrentMap == null
                || area.Map.uniqueID != Find.CurrentMap.uniqueID)
            {
                return false;
            }
            area.Invert();
            area.MarkForDraw();
            return true;
        }

        private static void UpdateBindingLabelsForArea(Area area, string oldLabel, string newLabel)
        {
            Map? map = area.Map;
            if (map == null)
            {
                return;
            }
            AbysmalOrderedWorkGameComponent? component = AbysmalOrderedWorkGameComponent.GetOrCreate();
            if (component?.entries != null)
            {
                foreach (PawnWorkOrder entry in component.entries)
                {
                    if (entry == null)
                    {
                        continue;
                    }
                    if (entry.zones == null)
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
                        binding.zoneKey = newLabel;
                    }
                    if (entry.hasSharedNormalZone && !entry.sharedNormalZoneUnrestricted
                        && SafeZoneRules.NameEquals(entry.sharedNormalZoneArea, oldLabel))
                    {
                        entry.sharedNormalZoneArea =
                            SafeZoneRules.NormalizeSharedAreaName(newLabel);
                    }
                }
            }
            SafeZoneStore.RenameName(oldLabel, newLabel);
        }

        public static void AssignPawn(Pawn? pawn, Map? map, Area? area, PolicySource source = PolicySource.Manual)
        {
            if (pawn == null || map == null)
            {
                return;
            }
            AbysmalOrderedWorkGameComponent? component = AbysmalOrderedWorkGameComponent.GetOrCreate();
            PawnWorkOrder? entry = component?.GetOrCreateEntry(pawn);
            if (entry == null)
            {
                return;
            }
            // R47 S76 linked maps: an unlinked map (existing override) edits its
            // isolated override; a linked map edits the pawn's shared assignment so
            // every linked map follows.
            if (SafeZoneRules.HasNormalZoneOverrideForMap(ToCoreBindings(entry.zones),
                map.uniqueID))
            {
                SetNormalZoneOverride(entry, map.uniqueID, area);
            }
            else
            {
                SetSharedNormalZone(entry, area);
            }
            if (pawn.Map != null && pawn.playerSettings != null)
            {
                ApplyEffectiveNormalZone(pawn, true);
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
            AbysmalOrderedWorkGameComponent? component = AbysmalOrderedWorkGameComponent.GetOrCreate();
            if (component == null)
            {
                return 0;
            }
            List<Pawn> pawns = CollectAssignablePawns(map, component);
            int count = 0;
            foreach (Pawn pawn in pawns)
            {
                AssignPawn(pawn, map, area);
                count++;
            }
            return count;
        }

        private static List<Pawn> CollectAssignablePawns(Map map,
            AbysmalOrderedWorkGameComponent component)
        {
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
                    Pawn? entryPawn = entry?.pawn;
                    if (entryPawn == null || !IsUsablePawn(entryPawn)
                        || entryPawn.Map != map)
                    {
                        continue;
                    }
                    AddPawn(pawns, pawnById, entryPawn);
                }
            }
            return pawns;
        }

        /// <summary>
        /// R48 S80: global apply-to-all normal-zone assignment by zone name (blank
        /// or null = none/unrestricted) to every pawn on the map. A linked map (no
        /// map override) edits each pawn's shared assignment so every linked map
        /// follows; an unlinked map (map override present) edits only that map's
        /// per-pawn overrides. Returns the number of pawns updated; an unknown area
        /// name changes nothing and returns 0.
        /// </summary>
        public static int ApplyNormalZoneToAllPawns(Map? map, string? areaName)
        {
            return ApplyNormalZoneToAllPawns(map, areaName, false);
        }

        /// <summary>
        /// R48 S80: explicit "unlink/override this map and assign zone" action:
        /// creates or replaces a per-pawn per-map normal-zone override for every
        /// pawn on the map and assigns the zone there, leaving the shared normal
        /// zone of linked maps unchanged.
        /// </summary>
        public static int UnlinkMapAndApplyNormalZoneToAllPawns(Map? map,
            string? areaName)
        {
            return ApplyNormalZoneToAllPawns(map, areaName, true);
        }

        private static int ApplyNormalZoneToAllPawns(Map? map, string? areaName,
            bool forceMapOverride)
        {
            if (map == null || map.Disposed)
            {
                return 0;
            }
            AbysmalOrderedWorkGameComponent? component = AbysmalOrderedWorkGameComponent.GetOrCreate();
            if (component == null)
            {
                return 0;
            }
            NormalZoneApplyAllPlan plan = SafeZoneRules.ResolveNormalZoneApplyAll(
                SafeZoneStore.HasMapOverride(map.uniqueID), forceMapOverride, areaName);
            Area? area = null;
            if (!plan.Unrestricted)
            {
                area = ResolveSafeZoneArea(map, plan.AreaName);
                if (area == null)
                {
                    return 0;
                }
            }
            List<Pawn> pawns = CollectAssignablePawns(map, component);
            int count = 0;
            foreach (Pawn pawn in pawns)
            {
                PawnWorkOrder? entry = component.GetOrCreateEntry(pawn);
                if (entry == null)
                {
                    continue;
                }
                if (plan.TouchesSharedConfig)
                {
                    SetSharedNormalZone(entry, area);
                }
                else
                {
                    SetNormalZoneOverride(entry, map.uniqueID, area);
                }
                ApplyEffectiveNormalZone(pawn, true);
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
            AbysmalOrderedWorkGameComponent? component = AbysmalOrderedWorkGameComponent.GetOrCreate();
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
                    NormalZoneResolution sharedResolution = ResolveEffectiveNormalZone(
                        entry, map.uniqueID);
                    if (sharedResolution.Kind == NormalZoneResolutionKind.Shared
                        && sharedResolution.Binding != null
                        && ZonePolicyRules.FindBinding(usage.Bindings, map.uniqueID) == null)
                    {
                        usage.Bindings.Add(sharedResolution.Binding);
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
                    if (!IsUsablePawn(pawn))
                    {
                        continue;
                    }
                    string id = pawn!.GetUniqueLoadID();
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
            AbysmalOrderedWorkGameComponent? component = AbysmalOrderedWorkGameComponent.GetOrCreate();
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
            if (map?.areaManager == null || !(area is Area_Allowed))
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
            HashSet<string> processedEntries = new HashSet<string>(StringComparer.Ordinal);
            AbysmalOrderedWorkGameComponent? component = AbysmalOrderedWorkGameComponent.GetOrCreate();
            if (component?.entries != null)
            {
                foreach (PawnWorkOrder entry in component.entries)
                {
                    if (entry == null)
                    {
                        continue;
                    }
                    string key = EntryKey(entry);
                    processedEntries.Add(key);
                    List<ZoneBinding> core = ToCoreBindings(entry.zones);
                    ZoneBinding? mapOverride = ZonePolicyRules.FindBinding(core, map.uniqueID);
                    bool overrideMatched = mapOverride != null
                        && mapOverride.MatchesArea(deleted);
                    List<ZoneBinding> updated = ZonePolicyRules.ReassignForDelete(
                        core, map.uniqueID, deleted, replacement);
                    bool sharedMatched = entry.hasSharedNormalZone
                        && !entry.sharedNormalZoneUnrestricted
                        && SafeZoneRules.MatchesAreaName(entry.sharedNormalZoneArea,
                            area.Label, area is Area_Home);
                    bool sharedReassigned = false;
                    if (sharedMatched && mapOverride == null)
                    {
                        if (replacementArea == null)
                        {
                            entry.hasSharedNormalZone = true;
                            entry.sharedNormalZoneUnrestricted = true;
                            entry.sharedNormalZoneArea = "";
                        }
                        else
                        {
                            entry.hasSharedNormalZone = true;
                            entry.sharedNormalZoneUnrestricted = false;
                            entry.sharedNormalZoneArea =
                                SafeZoneRules.NormalizeSharedAreaName(replacementArea.Label);
                        }
                        sharedReassigned = true;
                    }
                    if (affected.Contains(key))
                    {
                        if (!overrideMatched && !sharedReassigned)
                        {
                            updated = ZonePolicyRules.UpsertBinding(updated,
                                map.uniqueID, replacement);
                        }
                        if (entry.pawn != null && entry.pawn.Map == map
                            && entry.pawn.playerSettings != null)
                        {
                            entry.pawn.playerSettings.AreaRestrictionInPawnCurrentMap =
                                replacementArea;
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
                    if (component == null || processedEntries.Contains(id))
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
            // Vanilla Notify_AreaRemoved clears pawns restricted to the deleted area.
            // A remembered previous area that is deleted becomes unrestricted too,
            // so a calm restore never points at a dead area.
            if (component?.entries != null)
            {
                foreach (PawnWorkOrder entry in component.entries)
                {
                    ClearSafeZoneMemoryForArea(entry, map, area);
                }
            }
            area.Delete();
            RefreshEffectiveNormalZones(null, false);
            return affectedIds.Count;
        }

        private static void ClearSafeZoneMemoryForArea(PawnWorkOrder entry, Map map,
            Area area)
        {
            if (entry?.safeZoneRestore == null || area == null)
            {
                return;
            }
            foreach (PawnSafeZoneMemory memory in entry.safeZoneRestore)
            {
                if (memory == null || memory.mapUniqueId != map.uniqueID || !memory.hadArea)
                {
                    continue;
                }
                if (!MatchesAreaIdentity(area, memory.areaId, memory.areaUniqueId))
                {
                    continue;
                }
                memory.hadArea = false;
                memory.areaId = 0;
                memory.areaUniqueId = "";
                memory.areaLabel = "";
            }
        }
    }
}
