using System;
using System.Linq;
using OrderedWork.Core;
using OrderedWork.Data;

namespace OrderedWork.UI
{
    public partial class Dialog_WorkControlDetails
    {
        private PawnInventoryGroup? FindPawnInventoryGroup(PawnWorkOrder entry, string groupId)
        {
            if (string.IsNullOrWhiteSpace(groupId))
            {
                return null;
            }
            return entry.inventoryGroups?.FirstOrDefault(value => value != null
                && string.Equals(value.id, groupId, StringComparison.Ordinal));
        }

        private PawnEquipmentOverride? FindInventoryGroupOverride(PawnWorkOrder entry,
            string groupId)
        {
            if (string.IsNullOrWhiteSpace(groupId))
            {
                return null;
            }
            return entry.equipmentOverrides.FirstOrDefault(value => value != null
                && value.kind == "inventoryGroup"
                && string.Equals(value.groupId, groupId, StringComparison.Ordinal));
        }

        /// <summary>Generic add creates a pawn-owned group with the def inside.</summary>
        private void AddPawnInventoryGroup(PawnWorkOrder entry, string defName)
        {
            if (entry == null || string.IsNullOrWhiteSpace(defName))
            {
                return;
            }
            PawnInventoryGroup? existing = entry.inventoryGroups?.FirstOrDefault(value =>
                value != null && (value.alternatives ?? new System.Collections.Generic.List<PawnInventoryAlternative>())
                    .Any(alternative => alternative != null
                        && string.Equals(alternative.defName, defName, StringComparison.Ordinal)));
            if (existing != null)
            {
                existing.count = Math.Max(1, existing.count + 1);
                TouchEquipmentOverrides(entry);
                return;
            }
            entry.inventoryGroups = entry.inventoryGroups
                ?? new System.Collections.Generic.List<PawnInventoryGroup>();
            entry.inventoryGroups.Add(new PawnInventoryGroup
            {
                id = Guid.NewGuid().ToString("N"),
                count = 1,
                equipInHand = false,
                alternatives = new System.Collections.Generic.List<PawnInventoryAlternative>
                {
                    new PawnInventoryAlternative { defName = defName, priority = 0 }
                }
            });
            TouchEquipmentOverrides(entry);
        }

        private void AdjustInventoryGroup(PawnWorkOrder entry, string groupId, int delta)
        {
            if (entry == null || string.IsNullOrWhiteSpace(groupId) || delta == 0)
            {
                return;
            }
            PawnInventoryGroup? custom = FindPawnInventoryGroup(entry, groupId);
            if (custom != null)
            {
                custom.count = Math.Max(0, custom.count + delta);
                if (custom.count == 0)
                {
                    entry.inventoryGroups.Remove(custom);
                    entry.inventoryOrder.RemoveAll(id => string.Equals(id, groupId,
                        StringComparison.Ordinal));
                }
                TouchEquipmentOverrides(entry);
                return;
            }
            PawnEquipmentOverride? value = FindInventoryGroupOverride(entry, groupId);
            if (value == null)
            {
                if (delta <= 0)
                {
                    return;
                }
                value = new PawnEquipmentOverride
                {
                    kind = "inventoryGroup",
                    groupId = groupId,
                    count = delta
                };
                entry.equipmentOverrides.Add(value);
            }
            else
            {
                value.count += delta;
                if (value.count == 0)
                {
                    entry.equipmentOverrides.Remove(value);
                }
            }
            TouchEquipmentOverrides(entry);
        }

        private void RemoveInventoryGroupOverride(PawnWorkOrder entry, string groupId)
        {
            if (entry == null || string.IsNullOrWhiteSpace(groupId))
            {
                return;
            }
            entry.equipmentOverrides.RemoveAll(value => value != null
                && value.kind == "inventoryGroup"
                && string.Equals(value.groupId, groupId, StringComparison.Ordinal));
            PawnInventoryGroup? custom = FindPawnInventoryGroup(entry, groupId);
            if (custom != null)
            {
                entry.inventoryGroups.Remove(custom);
                entry.inventoryOrder.RemoveAll(id => string.Equals(id, groupId,
                    StringComparison.Ordinal));
            }
            TouchEquipmentOverrides(entry);
        }

        private void TouchEquipmentOverrides(PawnWorkOrder entry)
        {
            entry.NormalizePolicy();
            entry.orderVersion++;
            equipmentPawnPlanCache = null;
            equipmentPawnPlanTick = -1;
        }
    }
}
