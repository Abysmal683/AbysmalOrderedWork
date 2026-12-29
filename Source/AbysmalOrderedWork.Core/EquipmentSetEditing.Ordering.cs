using System;
using System.Collections.Generic;
using System.Linq;

namespace AbysmalOrderedWork.Core
{
    public static partial class EquipmentSetEditing
    {
        public static EquipmentEntry EnsureExecutionEntry(EquipmentSet set, string? groupId)
        {
            if (string.IsNullOrWhiteSpace(groupId))
            {
                throw new ArgumentException("Group id is required.", nameof(groupId));
            }
            if (set.ExecutionOrder == null)
            {
                set.ExecutionOrder = new List<EquipmentEntry>();
            }
            EquipmentEntry? existing = set.ExecutionOrder.FirstOrDefault(entry =>
                entry != null
                && entry.Kind == EquipmentEntryKind.InventoryGroup
                && string.Equals(entry.GroupId, groupId, StringComparison.Ordinal));
            if (existing != null)
            {
                return existing;
            }
            EquipmentEntry created = new EquipmentEntry
            {
                Kind = EquipmentEntryKind.InventoryGroup,
                GroupId = groupId
            };
            set.ExecutionOrder.Add(created);
            return created;
        }

        private static List<CellRule> BuildGroupedCells(EquipmentSet set)
        {
            Dictionary<string, List<CellRule>> groups = new Dictionary<string, List<CellRule>>(StringComparer.Ordinal);
            List<string> order = new List<string>();
            foreach (CellRule rule in set.Cells)
            {
                string key = rule.Alternatives
                    .OrderBy(value => value.Priority)
                    .Select(value => value.DefName)
                    .FirstOrDefault() ?? "";
                if (!groups.TryGetValue(key, out List<CellRule>? group))
                {
                    group = new List<CellRule>();
                    groups[key] = group;
                    order.Add(key);
                }
                group.Add(rule);
            }

            List<CellRule> sorted = new List<CellRule>(set.Cells.Count);
            foreach (string key in order)
            {
                sorted.AddRange(groups[key]);
            }
            return sorted;
        }

        private static List<EquipmentEntry>? BuildGroupedApparelEntries(EquipmentSet set)
        {
            if (set.ExecutionOrder == null || set.ExecutionOrder.Count <= 1)
            {
                return null;
            }

            Dictionary<string, List<EquipmentEntry>> entryGroups = new Dictionary<string, List<EquipmentEntry>>(StringComparer.Ordinal);
            foreach (EquipmentEntry entry in set.ExecutionOrder)
            {
                if (entry == null || entry.Kind != EquipmentEntryKind.ApparelCell)
                {
                    continue;
                }
                CellRule? rule = set.Cells.FirstOrDefault(value => value.Cell == entry.Cell);
                string key = rule?.Alternatives.OrderBy(value => value.Priority)
                    .Select(value => value.DefName).FirstOrDefault() ?? "";
                if (!entryGroups.TryGetValue(key, out List<EquipmentEntry>? entries))
                {
                    entries = new List<EquipmentEntry>();
                    entryGroups[key] = entries;
                }
                entries.Add(entry);
            }

            List<EquipmentEntry> groupedEntries = new List<EquipmentEntry>(set.ExecutionOrder.Count);
            HashSet<string> emitted = new HashSet<string>(StringComparer.Ordinal);
            foreach (EquipmentEntry entry in set.ExecutionOrder)
            {
                if (entry == null || entry.Kind != EquipmentEntryKind.ApparelCell)
                {
                    groupedEntries.Add(entry!);
                    continue;
                }
                CellRule? rule = set.Cells.FirstOrDefault(value => value.Cell == entry.Cell);
                string key = rule?.Alternatives.OrderBy(value => value.Priority)
                    .Select(value => value.DefName).FirstOrDefault() ?? "";
                if (emitted.Add(key) && entryGroups.TryGetValue(key, out List<EquipmentEntry>? group))
                {
                    groupedEntries.AddRange(group);
                }
            }

            return groupedEntries.Count == set.ExecutionOrder.Count ? groupedEntries : null;
        }

        private static bool SameReferences<T>(IReadOnlyList<T> first, IReadOnlyList<T> second) where T : class
        {
            if (first.Count != second.Count)
            {
                return false;
            }
            for (int i = 0; i < first.Count; i++)
            {
                if (!ReferenceEquals(first[i], second[i]))
                {
                    return false;
                }
            }
            return true;
        }

        public static EquipmentEntry EnsureExecutionEntry(EquipmentSet set, ApparelSlotKey cell)
        {
            if (set.ExecutionOrder == null)
            {
                set.ExecutionOrder = new List<EquipmentEntry>();
            }
            EquipmentEntry? existing = set.ExecutionOrder.FirstOrDefault(entry =>
                entry.Kind == EquipmentEntryKind.ApparelCell && entry.Cell == cell);
            if (existing != null)
            {
                return existing;
            }
            EquipmentEntry created = new EquipmentEntry { Kind = EquipmentEntryKind.ApparelCell, Cell = cell };
            set.ExecutionOrder.Add(created);
            return created;
        }

        public static bool MoveExecutionEntry(EquipmentSet? set, string? key, int targetIndex)
        {
            if (set?.ExecutionOrder == null || string.IsNullOrWhiteSpace(key))
            {
                return false;
            }
            int current = set.ExecutionOrder.FindIndex(entry => entry != null && entry.Key == key);
            if (current < 0)
            {
                return false;
            }
            int target = Math.Clamp(targetIndex, 0, set.ExecutionOrder.Count - 1);
            if (current == target)
            {
                return false;
            }
            EquipmentEntry moving = set.ExecutionOrder[current];
            set.ExecutionOrder.RemoveAt(current);
            set.ExecutionOrder.Insert(target, moving);
            return true;
        }

        /// <summary>
        /// Moves the whole execution group of the dragged item (all its apparel cells)
        /// before the target entry. Dragging a cell inside its own group reorders that
        /// cell only, preserving the item's internal order.
        /// </summary>
        public static bool MoveExecutionGroup(EquipmentSet? set, string? draggedKey, int targetIndex)
        {
            if (set?.ExecutionOrder == null || string.IsNullOrWhiteSpace(draggedKey))
            {
                return false;
            }

            EquipmentEntry? dragged = set.ExecutionOrder.FirstOrDefault(entry =>
                entry != null && string.Equals(entry.Key, draggedKey, StringComparison.Ordinal));
            if (dragged == null)
            {
                return false;
            }

            string? itemDefName = ItemDefName(set, dragged);
            if (itemDefName == null)
            {
                return MoveExecutionEntry(set, draggedKey, targetIndex);
            }

            List<EquipmentEntry> group = set.ExecutionOrder
                .Where(entry => string.Equals(ItemDefName(set, entry), itemDefName, StringComparison.Ordinal))
                .ToList();
            if (group.Count <= 1)
            {
                return MoveExecutionEntry(set, draggedKey, targetIndex);
            }

            int target = Math.Clamp(targetIndex, 0, set.ExecutionOrder.Count - 1);
            EquipmentEntry targetEntry = set.ExecutionOrder[target];
            if (group.Any(entry => ReferenceEquals(entry, targetEntry)))
            {
                return MoveExecutionEntry(set, draggedKey, targetIndex);
            }

            int removedBefore = group.Count(entry => set.ExecutionOrder.IndexOf(entry) < target);
            int insertion = Math.Clamp(target - removedBefore, 0, set.ExecutionOrder.Count - group.Count);
            set.ExecutionOrder.RemoveAll(entry => group.Any(value => ReferenceEquals(value, entry)));
            set.ExecutionOrder.InsertRange(insertion, group);
            return true;
        }

        private static string? ItemDefName(EquipmentSet set, EquipmentEntry entry)
        {
            if (entry == null || entry.Kind != EquipmentEntryKind.ApparelCell)
            {
                return null;
            }
            CellRule? rule = set.Cells.FirstOrDefault(value => value.Cell == entry.Cell);
            return rule?.Alternatives.OrderBy(value => value.Priority).FirstOrDefault()?.DefName;
        }

        public static bool MoveAlternative(CellRule? rule, string? defName, int targetIndex)
        {
            if (rule == null || string.IsNullOrWhiteSpace(defName))
            {
                return false;
            }

            List<CellAlternative> ordered = rule.Alternatives
                .OrderBy(value => value.Priority)
                .ToList();
            int current = ordered.FindIndex(value =>
                string.Equals(value.DefName, defName, StringComparison.Ordinal));
            if (current < 0)
            {
                return false;
            }

            int target = Math.Clamp(targetIndex, 0, ordered.Count - 1);
            if (current == target)
            {
                return false;
            }

            CellAlternative moving = ordered[current];
            ordered.RemoveAt(current);
            ordered.Insert(target, moving);
            for (int index = 0; index < ordered.Count; index++)
            {
                ordered[index].Priority = index;
            }
            rule.Alternatives = ordered;
            return true;
        }

        public static void NormalizePriorities(CellRule rule)
        {
            if (rule?.Alternatives == null)
            {
                return;
            }

            List<CellAlternative> ordered = rule.Alternatives
                .OrderBy(value => value.Priority)
                .ToList();
            for (int index = 0; index < ordered.Count; index++)
            {
                ordered[index].Priority = index;
            }
            rule.Alternatives = ordered;
        }
    }
}
