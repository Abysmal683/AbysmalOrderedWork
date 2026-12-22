using System;
using System.Collections.Generic;
using System.Linq;
using OrderedWork.Core;
using Verse;

namespace OrderedWork.Data
{
    public enum PolicySource
    {
        Preset,
        Manual,
        Schedule,
        Emergency,
        Legacy
    }

    public class PawnWorkGiverOrder : IExposable
    {
        public string workTypeDefName = "";
        public List<string> giverDefNames = new List<string>();
        public PolicySource source = PolicySource.Manual;

        public void ExposeData()
        {
            Scribe_Values.Look(ref workTypeDefName, "workTypeDefName", "");
            Scribe_Collections.Look(ref giverDefNames, "giverDefNames", LookMode.Value);
            Scribe_Values.Look(ref source, "source", PolicySource.Manual);
            if (Scribe.mode == LoadSaveMode.LoadingVars && giverDefNames == null)
            {
                giverDefNames = new List<string>();
            }
        }
    }

    public class PawnWorkOverride : IExposable
    {
        public string workTypeDefName = "";
        public int rank;
        public bool enabled = true;
        public bool locked;
        public PolicySource source = PolicySource.Manual;

        public void ExposeData()
        {
            Scribe_Values.Look(ref workTypeDefName, "workTypeDefName", "");
            Scribe_Values.Look(ref rank, "rank", 0);
            Scribe_Values.Look(ref enabled, "enabled", true);
            Scribe_Values.Look(ref locked, "locked", false);
            Scribe_Values.Look(ref source, "source", PolicySource.Manual);
        }
    }

    public class PawnScheduleOverride : IExposable
    {
        public int hour;
        public string assignmentDefName = "";
        public PolicySource source = PolicySource.Manual;

        public void ExposeData()
        {
            Scribe_Values.Look(ref hour, "hour", 0);
            Scribe_Values.Look(ref assignmentDefName, "assignmentDefName", "");
            Scribe_Values.Look(ref source, "source", PolicySource.Manual);
        }
    }

    public class PawnZoneBinding : IExposable
    {
        public int mapUniqueId;
        public int areaId;
        public string areaUniqueId = "";
        public string areaLabel = "";
        public bool unrestricted;
        public PolicySource source = PolicySource.Manual;
        // Logical zone name/key kept for area-name resolution (shared normal-zone
        // bindings store the area name here); empty when the binding has no name.
        public string zoneKey = "";

        public void ExposeData()
        {
            Scribe_Values.Look(ref mapUniqueId, "mapUniqueId", 0);
            Scribe_Values.Look(ref areaId, "areaId", 0);
            Scribe_Values.Look(ref areaUniqueId, "areaUniqueId", "");
            Scribe_Values.Look(ref areaLabel, "areaLabel", "");
            Scribe_Values.Look(ref unrestricted, "unrestricted", false);
            Scribe_Values.Look(ref source, "source", PolicySource.Manual);
            Scribe_Values.Look(ref zoneKey, "zoneKey", "");
            if (zoneKey == null)
            {
                zoneKey = "";
            }
        }
    }

    /// <summary>
    /// S39a: previous allowed area remembered per pawn+map while safe mode owns
    /// the pawn's restriction. A record with hadArea=false restores unrestricted.
    /// </summary>
    public class PawnSafeZoneMemory : IExposable
    {
        public int mapUniqueId;
        public bool hadArea;
        public int areaId;
        public string areaUniqueId = "";
        public string areaLabel = "";
        // True once a real threat was seen while this memory was active, so an
        // explicit calm apply is not immediately undone by the next periodic tick.
        public bool threatSeen;

        public void ExposeData()
        {
            Scribe_Values.Look(ref mapUniqueId, "mapUniqueId", 0);
            Scribe_Values.Look(ref hadArea, "hadArea", false);
            Scribe_Values.Look(ref areaId, "areaId", 0);
            Scribe_Values.Look(ref areaUniqueId, "areaUniqueId", "");
            Scribe_Values.Look(ref areaLabel, "areaLabel", "");
            Scribe_Values.Look(ref threatSeen, "threatSeen", false);
            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                if (areaUniqueId == null) areaUniqueId = "";
                if (areaLabel == null) areaLabel = "";
            }
        }
    }

    /// <summary>
    /// R39/R46: one per-pawn per-map safe-zone override block (presence = Own
    /// list and enable override; Inherit enable follows the effective map enabled).
    /// R48 S77: there is no pawn-wide fallback; maps without an entry inherit the
    /// effective map config (map override or shared default).
    /// </summary>
    public class PawnSafeZoneList : IExposable
    {
        public int mapUniqueId;
        public List<string> names = new List<string>();
        public SafeZoneEnabledOverride enabledOverride = SafeZoneEnabledOverride.Inherit;

        public void ExposeData()
        {
            Scribe_Values.Look(ref mapUniqueId, "mapUniqueId", 0);
            Scribe_Collections.Look(ref names, "names", LookMode.Value);
            Scribe_Values.Look(ref enabledOverride, "enabledOverride",
                SafeZoneEnabledOverride.Inherit);
            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                if (names == null)
                {
                    names = new List<string>();
                }
                else
                {
                    PolicyValidation.NormalizeSafeZoneNames(names);
                }
                enabledOverride = SafeZoneRules.NormalizeEnabledOverride(enabledOverride);
            }
        }
    }

    /// <summary>
    /// R39: optional per-map override block. Absence means inherit the save's
    /// global default (names and enabled default).
    /// </summary>
    public class SafeZoneMapOverride : IExposable
    {
        public int mapUniqueId;
        public List<string> names = new List<string>();
        public bool enabledDefault;

        public void ExposeData()
        {
            Scribe_Values.Look(ref mapUniqueId, "mapUniqueId", 0);
            Scribe_Collections.Look(ref names, "names", LookMode.Value);
            Scribe_Values.Look(ref enabledDefault, "enabledDefault", false);
            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                if (names == null)
                {
                    names = new List<string>();
                }
                else
                {
                    PolicyValidation.NormalizeSafeZoneNames(names);
                }
            }
        }
    }

    public class PawnHourFocusOverride : IExposable
    {
        public int hour;
        public List<string> workTypeDefNames = new List<string>();
        public PolicySource source = PolicySource.Manual;

        public void ExposeData()
        {
            Scribe_Values.Look(ref hour, "hour", 0);
            Scribe_Collections.Look(ref workTypeDefNames, "workTypeDefNames", LookMode.Value);
            Scribe_Values.Look(ref source, "source", PolicySource.Manual);
            if (Scribe.mode == LoadSaveMode.LoadingVars && workTypeDefNames == null)
            {
                workTypeDefNames = new List<string>();
            }
        }
    }

    public class PawnEquipmentOverride : IExposable
    {
        public string kind = "";
        public string bodyDefName = "";
        public string bodyPartGroupDefName = "";
        public string apparelLayerDefName = "";
        public string defName = "";
        public string groupId = "";
        public int count;
        public bool forbidden;

        public void ExposeData()
        {
            Scribe_Values.Look(ref kind, "kind", "");
            Scribe_Values.Look(ref bodyDefName, "bodyDefName", "");
            Scribe_Values.Look(ref bodyPartGroupDefName, "bodyPartGroupDefName", "");
            Scribe_Values.Look(ref apparelLayerDefName, "apparelLayerDefName", "");
            Scribe_Values.Look(ref defName, "defName", "");
            Scribe_Values.Look(ref groupId, "groupId", "");
            Scribe_Values.Look(ref count, "count", 0);
            Scribe_Values.Look(ref forbidden, "forbidden", false);
        }
    }

    /// <summary>One alternative of a pawn-owned inventory group.</summary>
    public class PawnInventoryAlternative : IExposable
    {
        public string defName = "";
        public int priority;

        public void ExposeData()
        {
            Scribe_Values.Look(ref defName, "defName", "");
            Scribe_Values.Look(ref priority, "priority", 0);
        }
    }

    /// <summary>
    /// A pawn-owned inventory group created by generic add. It is not part of any
    /// saved set and travels with the pawn's policy record.
    /// </summary>
    public class PawnInventoryGroup : IExposable
    {
        public string id = "";
        public int count;
        public bool equipInHand;
        public List<PawnInventoryAlternative> alternatives = new List<PawnInventoryAlternative>();

        public void ExposeData()
        {
            Scribe_Values.Look(ref id, "id", "");
            Scribe_Values.Look(ref count, "count", 0);
            Scribe_Values.Look(ref equipInHand, "equipInHand", false);
            Scribe_Collections.Look(ref alternatives, "alternatives", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.LoadingVars && alternatives == null)
            {
                alternatives = new List<PawnInventoryAlternative>();
            }
        }

        public InventoryGroup ToCore()
        {
            return new InventoryGroup
            {
                Id = id,
                Count = count,
                EquipInHand = equipInHand,
                Alternatives = (alternatives ?? new List<PawnInventoryAlternative>())
                    .Where(value => value != null)
                    .Select(value => new InventoryAlternative
                    {
                        DefName = value.defName,
                        Priority = value.priority
                    })
                    .ToList()
            };
        }

        public static PawnInventoryGroup FromCore(InventoryGroup group)
        {
            return new PawnInventoryGroup
            {
                id = group.Id,
                count = group.Count,
                equipInHand = group.EquipInHand,
                alternatives = (group.Alternatives ?? new List<InventoryAlternative>())
                    .Where(value => value != null)
                    .Select(value => new PawnInventoryAlternative
                    {
                        defName = value.DefName,
                        priority = value.Priority
                    })
                    .ToList()
            };
        }
    }
    internal static class PolicyValidation
    {
        public static void Normalize(List<PawnWorkOverride> values)
        {
            if (values == null)
            {
                return;
            }
            Dictionary<string, PawnWorkOverride> unique = new Dictionary<string, PawnWorkOverride>();
            foreach (PawnWorkOverride value in values)
            {
                if (value == null || string.IsNullOrEmpty(value.workTypeDefName))
                {
                    continue;
                }
                unique[value.workTypeDefName] = value;
            }
            values.Clear();
            values.AddRange(unique.Values);
        }

        public static void NormalizeWorkGivers(List<PawnWorkGiverOrder> values)
        {
            if (values == null)
            {
                return;
            }
            Dictionary<string, PawnWorkGiverOrder> unique = new Dictionary<string, PawnWorkGiverOrder>(StringComparer.Ordinal);
            foreach (PawnWorkGiverOrder value in values)
            {
                if (value == null || string.IsNullOrEmpty(value.workTypeDefName))
                {
                    continue;
                }
                value.giverDefNames = value.giverDefNames ?? new List<string>();
                value.giverDefNames = value.giverDefNames
                    .Where(name => !string.IsNullOrEmpty(name))
                    .Distinct(StringComparer.Ordinal)
                    .ToList();
                if (value.giverDefNames.Count == 0)
                {
                    continue;
                }
                unique[value.workTypeDefName] = value;
            }
            values.Clear();
            values.AddRange(unique.Values);
        }

        public static void Normalize(List<PawnScheduleOverride> values)
        {
            if (values == null)
            {
                return;
            }
            Dictionary<int, PawnScheduleOverride> unique = new Dictionary<int, PawnScheduleOverride>();
            foreach (PawnScheduleOverride value in values)
            {
                if (value == null || value.hour < 0 || value.hour > 23
                    || string.IsNullOrEmpty(value.assignmentDefName))
                {
                    continue;
                }
                unique[value.hour] = value;
            }
            values.Clear();
            values.AddRange(unique.Values);
        }

        public static void Normalize(List<PawnZoneBinding> values)
        {
            if (values == null)
            {
                return;
            }
            Dictionary<int, PawnZoneBinding> unique = new Dictionary<int, PawnZoneBinding>();
            foreach (PawnZoneBinding value in values)
            {
                if (value == null || value.mapUniqueId < 0)
                {
                    continue;
                }
                unique[value.mapUniqueId] = value;
            }
            values.Clear();
            values.AddRange(unique.Values);
        }

        public static void NormalizeSafeZoneMemories(List<PawnSafeZoneMemory> values)
        {
            if (values == null)
            {
                return;
            }
            Dictionary<int, PawnSafeZoneMemory> unique =
                new Dictionary<int, PawnSafeZoneMemory>();
            foreach (PawnSafeZoneMemory value in values)
            {
                if (value == null || value.mapUniqueId < 0)
                {
                    continue;
                }
                value.areaUniqueId = (value.areaUniqueId ?? "").Trim();
                value.areaLabel = (value.areaLabel ?? "").Trim();
                if (!value.hadArea)
                {
                    value.areaId = 0;
                    value.areaUniqueId = "";
                    value.areaLabel = "";
                }
                unique[value.mapUniqueId] = value;
            }
            values.Clear();
            values.AddRange(unique.Values);
        }

        public static void NormalizeSafeZoneNames(List<string> values)
        {
            if (values == null)
            {
                return;
            }
            List<string> normalized = SafeZoneRules.NormalizeNames(values);
            values.Clear();
            values.AddRange(normalized);
        }

        public static void NormalizeSafeZoneMapLists(List<PawnSafeZoneList>? values)
        {
            if (values == null)
            {
                return;
            }
            Dictionary<int, PawnSafeZoneList> unique =
                new Dictionary<int, PawnSafeZoneList>();
            foreach (PawnSafeZoneList? value in values)
            {
                if (value == null || value.mapUniqueId < 0)
                {
                    continue;
                }
                value.names = SafeZoneRules.NormalizeNames(value.names);
                value.enabledOverride = SafeZoneRules.NormalizeEnabledOverride(
                    value.enabledOverride);
                unique[value.mapUniqueId] = value;
            }
            values.Clear();
            values.AddRange(unique.Values);
        }

        public static void NormalizeSafeZoneMapOverrides(List<SafeZoneMapOverride>? values)
        {
            if (values == null)
            {
                return;
            }
            Dictionary<int, SafeZoneMapOverride> unique =
                new Dictionary<int, SafeZoneMapOverride>();
            foreach (SafeZoneMapOverride? value in values)
            {
                if (value == null || value.mapUniqueId < 0)
                {
                    continue;
                }
                value.names = SafeZoneRules.NormalizeNames(value.names);
                unique[value.mapUniqueId] = value;
            }
            values.Clear();
            values.AddRange(unique.Values);
        }

        public static void NormalizeHourFocus(List<PawnHourFocusOverride> values)
        {
            if (values == null)
            {
                return;
            }
            Dictionary<int, PawnHourFocusOverride> unique = new Dictionary<int, PawnHourFocusOverride>();
            foreach (PawnHourFocusOverride value in values)
            {
                if (value == null || value.hour < 0 || value.hour > 23)
                {
                    continue;
                }
                value.workTypeDefNames = HourFocusStack.NormalizeFocus(value.workTypeDefNames);
                if (value.workTypeDefNames.Count == 0)
                {
                    continue;
                }
                unique[value.hour] = value;
            }
            values.Clear();
            values.AddRange(unique.Values);
        }
        public static void NormalizeEquipmentSetIds(List<string> values)
        {
            if (values == null)
            {
                return;
            }
            List<string> normalized = EquipmentAssignmentRules.NormalizeSetIds(values);
            values.Clear();
            values.AddRange(normalized);
        }

        public static void NormalizeEquipmentOverrides(List<PawnEquipmentOverride> values)
        {
            if (values == null)
            {
                return;
            }
            Dictionary<string, PawnEquipmentOverride> unique =
                new Dictionary<string, PawnEquipmentOverride>(StringComparer.Ordinal);
            foreach (PawnEquipmentOverride value in values)
            {
                if (value == null)
                {
                    continue;
                }
                value.kind = (value.kind ?? "").Trim();
                value.bodyDefName = (value.bodyDefName ?? "").Trim();
                value.bodyPartGroupDefName = (value.bodyPartGroupDefName ?? "").Trim();
                value.apparelLayerDefName = (value.apparelLayerDefName ?? "").Trim();
                value.defName = (value.defName ?? "").Trim();
                value.groupId = (value.groupId ?? "").Trim();
                // Legacy def-based inventory overrides are dropped: inventory
                // overrides now target groups (groupId + count delta).
                if (string.Equals(value.kind, "inventory", StringComparison.Ordinal))
                {
                    continue;
                }
                if (!EquipmentAssignmentRules.IsValidOverride(
                    value.kind,
                    value.bodyDefName,
                    value.bodyPartGroupDefName,
                    value.apparelLayerDefName,
                    value.defName,
                    value.groupId))
                {
                    continue;
                }
                string key;
                if (string.Equals(value.kind, EquipmentAssignmentRules.InventoryGroupKind,
                        StringComparison.Ordinal))
                {
                    key = EquipmentAssignmentRules.OverrideKey(value.kind, "", "", "", value.groupId);
                }
                else if (EquipmentAssignmentRules.IsInventoryGroupListKind(value.kind))
                {
                    key = EquipmentAssignmentRules.GroupAlternativeKey(
                        value.kind, value.groupId, value.defName);
                }
                else
                {
                    key = EquipmentAssignmentRules.OverrideKey(
                        value.kind,
                        value.bodyDefName,
                        value.bodyPartGroupDefName,
                        value.apparelLayerDefName,
                        value.defName);
                }
                unique[key] = value;
            }
            values.Clear();
            values.AddRange(unique.Values);
        }

        public static void NormalizePawnInventoryGroups(List<PawnInventoryGroup> groups)
        {
            if (groups == null)
            {
                return;
            }
            List<InventoryGroup> core = groups
                .Where(value => value != null)
                .Select(value => value.ToCore())
                .ToList();
            EquipmentSet scratch = new EquipmentSet();
            scratch.Inventory = core;
            scratch.Normalize();
            groups.Clear();
            groups.AddRange(scratch.Inventory.Select(PawnInventoryGroup.FromCore));
        }
    }
}
