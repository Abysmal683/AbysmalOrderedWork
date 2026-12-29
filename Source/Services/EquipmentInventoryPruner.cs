using System;
using System.Collections.Generic;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Data;

namespace AbysmalOrderedWork.Services
{
    /// <summary>
    /// Removes inventory group overrides whose group id is unknown or that no
    /// longer carry a set contribution. Positive custom deltas survive.
    /// </summary>
    internal static class EquipmentInventoryPruner
    {
        public static bool Normalize(PawnWorkOrder? entry, EquipmentPlan plan)
        {
            if (entry?.equipmentOverrides == null)
            {
                return false;
            }
            HashSet<string> known = new HashSet<string>(StringComparer.Ordinal);
            HashSet<string> setGroups = new HashSet<string>(StringComparer.Ordinal);
            if (entry.inventoryGroups != null)
            {
                foreach (PawnInventoryGroup group in entry.inventoryGroups)
                {
                    if (group != null && !string.IsNullOrWhiteSpace(group.id))
                    {
                        known.Add(group.id);
                    }
                }
            }
            foreach (InventoryPlanEntry planEntry in plan.InventoryEntries)
            {
                if (planEntry == null || string.IsNullOrWhiteSpace(planEntry.GroupId))
                {
                    continue;
                }
                known.Add(planEntry.GroupId);
                if (planEntry.FromSets > 0 || planEntry.SourceSetIds.Count > 0)
                {
                    setGroups.Add(planEntry.GroupId);
                }
            }

            int removed = entry.equipmentOverrides.RemoveAll(value => value != null
                && string.Equals(value.kind, EquipmentOverridesMapper.InventoryGroupKind,
                    StringComparison.Ordinal)
                && (string.IsNullOrWhiteSpace(value.groupId)
                    || !known.Contains(value.groupId.Trim())
                    || (value.count <= 0 && !setGroups.Contains(value.groupId.Trim()))));
            // N21/N23: per-def list overrides survive while their group exists.
            int removedList = entry.equipmentOverrides.RemoveAll(value => value != null
                && EquipmentAssignmentRules.IsInventoryGroupListKind(value.kind)
                && (string.IsNullOrWhiteSpace(value.groupId)
                    || !known.Contains(value.groupId.Trim())
                    || string.IsNullOrWhiteSpace(value.defName)));
            int total = removed + removedList;
            if (total > 0)
            {
                entry.orderVersion++;
            }
            return total > 0;
        }
    }
}
