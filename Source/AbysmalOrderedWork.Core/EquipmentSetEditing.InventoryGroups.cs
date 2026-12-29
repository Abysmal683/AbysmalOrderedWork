using System;
using System.Collections.Generic;
using System.Linq;

namespace AbysmalOrderedWork.Core
{
    public static partial class EquipmentSetEditing
    {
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

    }
}
