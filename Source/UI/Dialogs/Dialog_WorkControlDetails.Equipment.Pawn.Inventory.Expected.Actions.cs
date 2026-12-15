using System;
using System.Collections.Generic;
using System.Linq;
using OrderedWork.Core;
using OrderedWork.Data;
using RimWorld;
using UnityEngine;
using Verse;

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

        /// <summary>
        /// R16: double-click opens a group. Set/tag groups open their set editor;
        /// pawn-owned groups open their alternative editor.
        /// </summary>
        private void OpenExpectedGroupEditor(PawnWorkOrder entry, ExpectedInventoryEntry item)
        {
            if (entry == null || item == null || string.IsNullOrWhiteSpace(item.GroupId))
            {
                return;
            }
            PawnInventoryGroup? custom = FindPawnInventoryGroup(entry, item.GroupId);
            if (custom != null)
            {
                OpenPawnInventoryGroupMenu(entry, custom);
                return;
            }
            EquipmentSet? set = GetEquipmentSets().FirstOrDefault(value => value != null
                && (value.Inventory ?? new List<InventoryGroup>()).Any(group => group != null
                    && string.Equals(group.Id, item.GroupId, StringComparison.Ordinal)));
            if (set != null)
            {
                Find.WindowStack.Add(new Dialog_EquipmentEditor(
                    LoadedModManager.GetMod<OrderedWorkMod>(), set.Id));
                return;
            }
            Messages.Message(T("OrderedWork.Equipment.InventoryGroupNoEditor",
                "This group is not part of a saved set or of this pawn, so it cannot be opened here."),
                MessageTypeDefOf.RejectInput, false);
        }

        private void OpenPawnInventoryGroupMenu(PawnWorkOrder entry, PawnInventoryGroup group)
        {
            List<FloatMenuOption> options = new List<FloatMenuOption>
            {
                new FloatMenuOption(
                    T("OrderedWork.Equipment.InventoryAddAlternative", "Add alternative..."),
                    delegate
                    {
                        Find.WindowStack.Add(new Dialog_EquipmentInventoryPicker(defName =>
                        {
                            AddPawnInventoryAlternative(entry, group.id, defName);
                            equipmentInventoryExpectedScroll = Vector2.zero;
                        }));
                    })
            };
            foreach (PawnInventoryAlternative alternative in (group.alternatives
                ?? new List<PawnInventoryAlternative>())
                .Where(value => value != null)
                .OrderBy(value => value.priority))
            {
                string defName = alternative.defName;
                options.Add(new FloatMenuOption(
                    string.Format(T("OrderedWork.Equipment.InventoryRemoveAlternative",
                        "Remove alternative: {0}"), DefLabelOf(defName)),
                    delegate { RemovePawnInventoryAlternative(entry, group.id, defName); }));
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private void AddPawnInventoryAlternative(PawnWorkOrder entry, string groupId, string defName)
        {
            PawnInventoryGroup? group = FindPawnInventoryGroup(entry, groupId);
            if (group == null || string.IsNullOrWhiteSpace(defName))
            {
                return;
            }
            group.alternatives ??= new List<PawnInventoryAlternative>();
            if (group.alternatives.Any(value => value != null
                && string.Equals(value.defName, defName, StringComparison.Ordinal)))
            {
                return;
            }
            group.alternatives.Add(new PawnInventoryAlternative
            {
                defName = defName,
                priority = group.alternatives.Count
            });
            TouchEquipmentOverrides(entry);
        }

        private void RemovePawnInventoryAlternative(PawnWorkOrder entry, string groupId,
            string defName)
        {
            PawnInventoryGroup? group = FindPawnInventoryGroup(entry, groupId);
            if (group?.alternatives == null)
            {
                return;
            }
            group.alternatives.RemoveAll(value => value != null
                && string.Equals(value.defName, defName, StringComparison.Ordinal));
            if (group.alternatives.Count == 0)
            {
                entry.inventoryGroups.Remove(group);
                entry.inventoryOrder.RemoveAll(id => string.Equals(id, groupId,
                    StringComparison.Ordinal));
            }
            TouchEquipmentOverrides(entry);
        }
    }
}
