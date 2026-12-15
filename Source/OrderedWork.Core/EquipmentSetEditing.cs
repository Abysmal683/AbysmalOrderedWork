using System;
using System.Collections.Generic;
using System.Linq;

namespace OrderedWork.Core
{
    /// <summary>
    /// Pure set editing operations. A footprint is the source of truth: adding or
    /// removing an apparel item updates every covered cell local list.
    /// </summary>
    public static class EquipmentSetEditing
    {
        public static bool AddByFootprint(EquipmentSet? set, ApparelFootprint? footprint)
        {
            if (set == null || footprint == null || string.IsNullOrWhiteSpace(footprint.DefName))
            {
                return false;
            }

            footprint.Normalize();
            if (footprint.Cells.Count == 0)
            {
                return false;
            }

            bool changed = false;
            foreach (ApparelSlotKey cell in footprint.Cells)
            {
                CellRule? rule = set.Cells.FirstOrDefault(value => value.Cell == cell);
                if (rule == null)
                {
                    rule = new CellRule { Cell = cell };
                    set.Cells.Add(rule);
                }

                if (rule.Alternatives.Any(value =>
                    string.Equals(value.DefName, footprint.DefName, StringComparison.Ordinal)))
                {
                    continue;
                }

                rule.Alternatives.Add(new CellAlternative
                {
                    DefName = footprint.DefName,
                    Priority = rule.Alternatives.Count
                });
                EnsureExecutionEntry(set, cell);
                changed = true;
            }

            return changed;
        }

        public static bool RemoveByFootprint(EquipmentSet? set, string? defName, ApparelFootprint? footprint)
        {
            if (set == null || string.IsNullOrWhiteSpace(defName) || footprint == null)
            {
                return false;
            }

            footprint.Normalize();
            bool changed = false;
            foreach (ApparelSlotKey cell in footprint.Cells)
            {
                CellRule? rule = set.Cells.FirstOrDefault(value => value.Cell == cell);
                if (rule == null)
                {
                    continue;
                }

                int removed = rule.Alternatives.RemoveAll(value =>
                    string.Equals(value.DefName, defName, StringComparison.Ordinal));
                if (removed > 0)
                {
                    changed = true;
                    NormalizePriorities(rule);
                }

                if (rule.Alternatives.Count == 0)
                {
                    set.Cells.Remove(rule);
                    set.ExecutionOrder?.RemoveAll(entry => entry.Kind == EquipmentEntryKind.ApparelCell && entry.Cell == cell);
                }
            }

            return changed;
        }

        public static int RemoveTargetAndSharedItems(EquipmentSet? set, ApparelSlotKey targetCell)
        {
            if (set == null)
            {
                return 0;
            }

            CellRule? target = set.Cells.FirstOrDefault(value => value != null && value.Cell == targetCell);
            if (target == null || target.Alternatives.Count == 0)
            {
                return 0;
            }

            HashSet<string> removedDefs = new HashSet<string>(
                target.Alternatives.Select(value => value.DefName),
                StringComparer.Ordinal);
            int before = set.Cells.Count;
            set.Cells.Remove(target);
            set.ExecutionOrder?.RemoveAll(entry => entry.Kind == EquipmentEntryKind.ApparelCell && entry.Cell == targetCell);
            foreach (CellRule rule in set.Cells)
            {
                rule.Alternatives.RemoveAll(value => removedDefs.Contains(value.DefName));
                NormalizePriorities(rule);
            }
            set.Cells.RemoveAll(rule => rule.Alternatives.Count == 0);
            return before - set.Cells.Count;
        }
        public static bool GroupByPrimary(EquipmentSet? set)
        {
            if (set == null || set.Cells.Count < 2)
            {
                return false;
            }

            bool changed = false;
            List<CellRule> sorted = BuildGroupedCells(set);
            if (!SameReferences(sorted, set.Cells))
            {
                set.Cells = sorted;
                changed = true;
            }

            List<EquipmentEntry>? groupedEntries = BuildGroupedApparelEntries(set);
            if (groupedEntries != null && !SameReferences(groupedEntries, set.ExecutionOrder))
            {
                set.ExecutionOrder = groupedEntries;
                changed = true;
            }

            return changed;
        }

        /// <summary>
        /// True when the cells and the apparel execution entries already follow the
        /// primary-apparel grouping order, so grouping would be a no-op.
        /// </summary>
        public static bool IsGroupedByPrimary(EquipmentSet? set)
        {
            if (set == null || set.Cells.Count < 2)
            {
                return true;
            }

            if (!SameReferences(BuildGroupedCells(set), set.Cells))
            {
                return false;
            }

            List<EquipmentEntry>? groupedEntries = BuildGroupedApparelEntries(set);
            return groupedEntries == null || SameReferences(groupedEntries, set.ExecutionOrder);
        }

        public static bool MoveGroupAlternative(InventoryGroup? group, string? defName,
            int targetIndex)
        {
            if (group?.Alternatives == null || string.IsNullOrWhiteSpace(defName))
            {
                return false;
            }

            List<InventoryAlternative> ordered = group.Alternatives
                .Where(value => value != null)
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

            InventoryAlternative moving = ordered[current];
            ordered.RemoveAt(current);
            ordered.Insert(target, moving);
            for (int index = 0; index < ordered.Count; index++)
            {
                ordered[index].Priority = index;
            }
            group.Alternatives = ordered;
            return true;
        }

        public static void NormalizePriorities(InventoryGroup group)
        {
            if (group?.Alternatives == null)
            {
                return;
            }

            List<InventoryAlternative> ordered = group.Alternatives
                .Where(value => value != null)
                .OrderBy(value => value.Priority)
                .ToList();
            for (int index = 0; index < ordered.Count; index++)
            {
                ordered[index].Priority = index;
            }
            group.Alternatives = ordered;
        }

        /// <summary>
        /// Creates an empty inventory group ready for alternatives added from the
        /// Addable list. The group keeps its execution entry until an alternative is added.
        /// </summary>
        public static InventoryGroup? AddEmptyInventoryGroup(EquipmentSet? set)
        {
            if (set == null)
            {
                return null;
            }

            InventoryGroup group = new InventoryGroup
            {
                Id = Guid.NewGuid().ToString("N"),
                Count = 1,
                EquipInHand = false,
                Alternatives = new List<InventoryAlternative>()
            };
            set.Inventory.Add(group);
            EnsureExecutionEntry(set, group.Id);
            return group;
        }

        /// <summary>
        /// Creates a new inventory group with the def as its only alternative.
        /// Returns null when the def already belongs to another group in the set.
        /// </summary>
        public static InventoryGroup? AddInventoryGroup(EquipmentSet? set, string? defName,
            int count = 1, bool equipInHand = false)
        {
            if (set == null || string.IsNullOrWhiteSpace(defName))
            {
                return null;
            }
            string trimmed = defName.Trim();
            if (EquipmentInventoryRules.HasDef(set, trimmed))
            {
                return null;
            }
            if (equipInHand && !EquipmentInventoryRules.IsHandEquippable(trimmed))
            {
                return null;
            }
            if (equipInHand && set.Inventory.Any(value => value != null && value.EquipInHand))
            {
                return null;
            }

            InventoryGroup group = new InventoryGroup
            {
                Id = Guid.NewGuid().ToString("N"),
                Count = Math.Max(1, count),
                EquipInHand = equipInHand,
                Alternatives = new List<InventoryAlternative>
                {
                    new InventoryAlternative { DefName = trimmed, Priority = 0 }
                }
            };
            set.Inventory.Add(group);
            EnsureExecutionEntry(set, group.Id);
            return group;
        }

        /// <summary>
        /// Adds an alternative to a group. Duplicates across the set and
        /// non-hand-equippable defs in a hand group are rejected.
        /// </summary>
        public static bool AddGroupAlternative(EquipmentSet? set, InventoryGroup? group,
            string? defName)
        {
            if (set == null || group == null || string.IsNullOrWhiteSpace(defName))
            {
                return false;
            }
            string trimmed = defName.Trim();
            if (group.Alternatives.Any(value => value != null
                && string.Equals(value.DefName, trimmed, StringComparison.Ordinal)))
            {
                return false;
            }
            if (EquipmentInventoryRules.HasDef(set, trimmed, group))
            {
                return false;
            }
            if (group.EquipInHand && !EquipmentInventoryRules.IsHandEquippable(trimmed))
            {
                return false;
            }
            group.Alternatives.Add(new InventoryAlternative
            {
                DefName = trimmed,
                Priority = group.Alternatives.Count
            });
            NormalizePriorities(group);
            EnsureExecutionEntry(set, group.Id);
            return true;
        }

        /// <summary>
        /// N33: true when the group owns no usable alternative, which is the empty
        /// draft state a freshly created group starts in.
        /// </summary>
        public static bool IsEmptyInventoryGroup(InventoryGroup? group)
        {
            return group != null && !(group.Alternatives ?? new List<InventoryAlternative>())
                .Any(alternative => alternative != null
                    && !string.IsNullOrWhiteSpace(alternative.DefName));
        }

        /// <summary>
        /// N33: empty groups behave like the pawn Required draft, so they are only
        /// kept while they are the open draft. Removes every empty group except
        /// <paramref name="keepGroupId"/> and their execution entries; non-empty
        /// groups are never touched.
        /// </summary>
        public static bool RemoveEmptyInventoryGroups(EquipmentSet? set, string? keepGroupId = null)
        {
            if (set?.Inventory == null)
            {
                return false;
            }
            List<string> empty = set.Inventory
                .Where(group => IsEmptyInventoryGroup(group)
                    && !string.Equals(group!.Id, keepGroupId, StringComparison.Ordinal))
                .Select(group => group!.Id)
                .ToList();
            bool changed = false;
            foreach (string groupId in empty)
            {
                changed |= RemoveInventoryGroup(set, groupId);
            }
            return changed;
        }

        public static bool RemoveGroupAlternative(EquipmentSet? set, InventoryGroup? group,
            string? defName)
        {
            if (set == null || group == null || string.IsNullOrWhiteSpace(defName))
            {
                return false;
            }
            int removed = group.Alternatives.RemoveAll(value => value != null
                && string.Equals(value.DefName, defName.Trim(), StringComparison.Ordinal));
            if (removed == 0)
            {
                return false;
            }
            NormalizePriorities(group);
            if (group.Alternatives.Count == 0)
            {
                RemoveInventoryGroup(set, group.Id);
            }
            return true;
        }

        public static bool RemoveInventoryGroup(EquipmentSet? set, string? groupId)
        {
            if (set == null || string.IsNullOrWhiteSpace(groupId))
            {
                return false;
            }
            int removed = set.Inventory.RemoveAll(value => value != null
                && string.Equals(value.Id, groupId, StringComparison.Ordinal));
            if (removed == 0)
            {
                return false;
            }
            set.ExecutionOrder?.RemoveAll(entry => entry != null
                && entry.Kind == EquipmentEntryKind.InventoryGroup
                && string.Equals(entry.GroupId, groupId, StringComparison.Ordinal));
            return true;
        }

        /// <summary>
        /// Sets whether the group is the hand/primary group. Making a group primary
        /// first clears every other group's mark so the primary stays unique; the
        /// group must be homogeneous and hand-equippable. Clearing is a plain toggle off.
        /// </summary>
        public static bool SetPrimary(EquipmentSet? set, InventoryGroup? group, bool value)
        {
            if (set == null || group == null)
            {
                return false;
            }
            if (!value)
            {
                if (!group.EquipInHand)
                {
                    return false;
                }
                group.EquipInHand = false;
                return true;
            }
            if (!EquipmentInventoryRules.IsHandHomogeneous(group))
            {
                return false;
            }

            bool changed = !group.EquipInHand;
            foreach (InventoryGroup other in (set.Inventory ?? new List<InventoryGroup>())
                .Where(other => other != null))
            {
                if (ReferenceEquals(other, group)
                    || string.Equals(other.Id, group.Id, StringComparison.Ordinal))
                {
                    continue;
                }
                if (other.EquipInHand)
                {
                    other.EquipInHand = false;
                    changed = true;
                }
            }
            group.EquipInHand = true;
            if (group.Count <= 0)
            {
                group.Count = 1;
                changed = true;
            }
            EnsureExecutionEntry(set, group.Id);
            return changed;
        }

        /// <summary>
        /// Toggles the hand mark. Marking is blocked when the group contains a
        /// non-hand-equippable alternative or another hand group already exists.
        /// </summary>
        public static bool SetEquipInHand(EquipmentSet? set, InventoryGroup? group, bool value)
        {
            if (set == null || group == null)
            {
                return false;
            }
            if (!value)
            {
                if (!group.EquipInHand)
                {
                    return false;
                }
                group.EquipInHand = false;
                return true;
            }
            if (group.EquipInHand || !EquipmentInventoryRules.CanEquipInHand(set, group))
            {
                return false;
            }
            group.EquipInHand = true;
            if (group.Count <= 0)
            {
                group.Count = 1;
            }
            EnsureExecutionEntry(set, group.Id);
            return true;
        }

        public static bool ChangeGroupCount(EquipmentSet? set, InventoryGroup? group, int delta)
        {
            if (set == null || group == null || delta == 0)
            {
                return false;
            }
            int next = EquipmentInventoryViewRules.StepCount(group.Count, delta, 0);
            if (next == group.Count)
            {
                return false;
            }
            group.Count = next;
            if (next == 0)
            {
                RemoveInventoryGroup(set, group.Id);
            }
            return true;
        }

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
