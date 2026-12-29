using System;
using System.Collections.Generic;
using System.Linq;

namespace AbysmalOrderedWork.Core
{
    /// <summary>
    /// Composes the persisted Required-inventory order. Entries are inventory
    /// group ids: saved positions survive, pawn-owned custom groups are appended
    /// first and set groups last.
    /// </summary>
    public static class EquipmentInventoryOrder
    {
        public static List<string> Normalize(IEnumerable<string>? order)
        {
            List<string> result = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string value in order ?? Enumerable.Empty<string>())
            {
                string id = (value ?? "").Trim();
                if (id.Length > 0 && seen.Add(id))
                {
                    result.Add(id);
                }
            }
            return result;
        }

        public static List<string> Merge(
            IEnumerable<string>? saved,
            IEnumerable<string>? customGroups,
            IEnumerable<string>? setGroups,
            IEnumerable<string>? activeGroups)
        {
            List<string> active = Normalize(activeGroups);
            HashSet<string> activeSet = new HashSet<string>(active, StringComparer.Ordinal);
            List<string> result = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);

            AppendSource(saved, activeSet, result, seen);
            AppendSource(customGroups, activeSet, result, seen);
            AppendSource(setGroups, activeSet, result, seen);
            // Keep a plan entry even if its source list was incomplete.
            AppendSource(active, activeSet, result, seen);
            return result;
        }

        public static List<InventoryPlanEntry> OrderEntries(
            IEnumerable<InventoryPlanEntry> entries, IEnumerable<string>? order)
        {
            Dictionary<string, InventoryPlanEntry> byGroup =
                new Dictionary<string, InventoryPlanEntry>(StringComparer.Ordinal);
            foreach (InventoryPlanEntry entry in entries ?? Enumerable.Empty<InventoryPlanEntry>())
            {
                if (entry != null && !string.IsNullOrWhiteSpace(entry.GroupId))
                {
                    byGroup[entry.GroupId] = entry;
                }
            }

            List<InventoryPlanEntry> result = new List<InventoryPlanEntry>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string groupId in Normalize(order))
            {
                if (byGroup.TryGetValue(groupId, out InventoryPlanEntry? entry)
                    && seen.Add(groupId))
                {
                    result.Add(entry);
                }
            }
            foreach (KeyValuePair<string, InventoryPlanEntry> pair in byGroup
                .OrderBy(value => value.Key, StringComparer.Ordinal))
            {
                if (seen.Add(pair.Key))
                {
                    result.Add(pair.Value);
                }
            }
            return result;
        }

        /// <summary>Group ids of a set in execution order, then remaining groups.</summary>
        public static List<string> GroupIds(EquipmentSet? set)
        {
            List<string> result = new List<string>();
            if (set == null)
            {
                return result;
            }
            List<InventoryGroup> groups = (set.Inventory ?? new List<InventoryGroup>())
                .Where(group => group != null && !string.IsNullOrWhiteSpace(group.Id))
                .ToList();
            HashSet<string> known = new HashSet<string>(
                groups.Select(group => group.Id), StringComparer.Ordinal);
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (EquipmentEntry entry in set.ExecutionOrder ?? new List<EquipmentEntry>())
            {
                if (entry != null
                    && entry.Kind == EquipmentEntryKind.InventoryGroup
                    && known.Contains(entry.GroupId)
                    && seen.Add(entry.GroupId))
                {
                    result.Add(entry.GroupId);
                }
            }
            foreach (InventoryGroup group in groups)
            {
                if (seen.Add(group.Id))
                {
                    result.Add(group.Id);
                }
            }
            return result;
        }

        /// <summary>Returns the alternative def names of a set's hand group.</summary>
        public static List<string> HandAlternatives(EquipmentSet? set)
        {
            List<string> result = new List<string>();
            if (set?.Inventory == null)
            {
                return result;
            }
            foreach (InventoryGroup group in set.Inventory)
            {
                if (group == null || !group.EquipInHand)
                {
                    continue;
                }
                foreach (InventoryAlternative alternative in (group.Alternatives
                    ?? new List<InventoryAlternative>())
                    .Where(value => value != null
                        && !string.IsNullOrWhiteSpace(value.DefName))
                    .OrderBy(value => value.Priority))
                {
                    if (!result.Contains(alternative.DefName))
                    {
                        result.Add(alternative.DefName);
                    }
                }
            }
            return result;
        }

        private static void AppendSource(IEnumerable<string>? source, HashSet<string> active,
            List<string> result, HashSet<string> seen)
        {
            foreach (string id in Normalize(source))
            {
                if (active.Contains(id) && seen.Add(id))
                {
                    result.Add(id);
                }
            }
        }
    }
}
