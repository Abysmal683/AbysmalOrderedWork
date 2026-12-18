using System;
using System.Collections.Generic;
using System.Linq;
using OrderedWork.Core;
using OrderedWork.Data;
using RimWorld;
using Verse;

namespace OrderedWork.Services
{
    /// <summary>
    /// RimWorld adapter for zone policy: map area APIs, saved PawnZoneBinding updates
    /// and live pawn restrictions. No per-tick or per-frame work; called from UI actions
    /// and draw-time read helpers only.
    /// </summary>
    public static class ZoneAssignmentService
    {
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
            allowed.SetLabel(trimmed);
            return true;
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
            if (map?.areaManager?.AllAreas == null || binding == null || binding.unrestricted)
            {
                return null;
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
            return ZoneTarget.ForArea(area.ID, area.GetUniqueLoadID(), area.Label);
        }

        private static ZoneBinding ToCore(PawnZoneBinding binding)
        {
            return new ZoneBinding
            {
                MapUniqueId = binding.mapUniqueId,
                AreaId = binding.areaId,
                AreaUniqueId = binding.areaUniqueId ?? "",
                AreaLabel = binding.areaLabel ?? "",
                Unrestricted = binding.unrestricted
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
                    source = source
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
            return string.Equals(prior.areaUniqueId ?? "", binding.AreaUniqueId ?? "",
                StringComparison.Ordinal);
        }
    }
}
