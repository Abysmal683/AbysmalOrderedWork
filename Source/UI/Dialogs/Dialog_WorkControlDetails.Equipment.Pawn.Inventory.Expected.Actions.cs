using System;
using System.Collections.Generic;
using System.Linq;
using OrderedWork.Config;
using OrderedWork.Core;
using OrderedWork.Data;
using OrderedWork.Services;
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

        private InventoryGroup? FindSetInventoryGroup(string groupId, out EquipmentSet? set)
        {
            set = null;
            if (string.IsNullOrWhiteSpace(groupId))
            {
                return null;
            }
            foreach (EquipmentSet candidate in GetEquipmentSets())
            {
                if (candidate?.Inventory == null)
                {
                    continue;
                }
                InventoryGroup? group = candidate.Inventory.FirstOrDefault(value => value != null
                    && string.Equals(value.Id, groupId, StringComparison.Ordinal));
                if (group != null)
                {
                    set = candidate;
                    return group;
                }
            }
            return null;
        }

        /// <summary>
        /// A4: repeated "+" clicks do not create more groups. The temporary group
        /// lives only as a UI id until its first element is added, so empty draft
        /// groups are never persisted or left behind.
        /// </summary>
        private void BeginRequiredDraftGroup(PawnWorkOrder? entry)
        {
            if (entry == null)
            {
                return;
            }
            if (!string.IsNullOrWhiteSpace(requiredDraftGroupId))
            {
                selectedRequiredGroupId = requiredDraftGroupId;
                inventoryOverrideListMode = InventoryOverrideListMode.Local;
                equipmentOverridesView = true;
                equipmentOverrideScroll = Vector2.zero;
                SetAddableMode(AddableMode.RequiredGroup);
                return;
            }
            requiredDraftGroupId = Guid.NewGuid().ToString("N");
            selectedRequiredGroupId = requiredDraftGroupId;
            inventoryOverrideListMode = InventoryOverrideListMode.Local;
            equipmentOverridesView = true;
            equipmentOverrideScroll = Vector2.zero;
            SetAddableMode(AddableMode.RequiredGroup);
        }

        private void ClearRequiredDraft()
        {
            requiredDraftGroupId = null;
        }

        private void RemoveRequiredDraftGroup()
        {
            string? draftId = requiredDraftGroupId;
            ClearRequiredDraft();
            if (!string.IsNullOrWhiteSpace(draftId)
                && string.Equals(selectedRequiredGroupId, draftId, StringComparison.Ordinal))
            {
                selectedRequiredGroupId = null;
            }
            if (addableMode == AddableMode.RequiredGroup)
            {
                SetAddableMode(AddableMode.Wear);
            }
            ClearExpectedDragState();
        }

        private void EnsureRequiredDraftSelected()
        {
            if (string.IsNullOrWhiteSpace(requiredDraftGroupId))
            {
                return;
            }
            selectedRequiredGroupId = requiredDraftGroupId;
            inventoryOverrideListMode = InventoryOverrideListMode.Local;
            equipmentOverridesView = true;
            equipmentOverrideScroll = Vector2.zero;
            SetAddableMode(AddableMode.RequiredGroup);
        }

        private void LeaveExpectedView()
        {
            equipmentInventoryExpectedView = false;
            equipmentInventoryScroll = Vector2.zero;
            ClearRequiredDraft();
            if (addableMode == AddableMode.RequiredGroup)
            {
                SetAddableMode(AddableMode.Wear);
            }
            ClearExpectedDragState();
        }

        private void ToggleRequiredGroupSelection(PawnWorkOrder? entry, string groupId)
        {
            if (string.IsNullOrWhiteSpace(groupId))
            {
                return;
            }
            if (string.Equals(selectedRequiredGroupId, groupId, StringComparison.Ordinal))
            {
                bool wasDraft = string.Equals(requiredDraftGroupId, groupId, StringComparison.Ordinal);
                selectedRequiredGroupId = null;
                if (wasDraft)
                {
                    ClearRequiredDraft();
                }
                if (addableMode == AddableMode.RequiredGroup)
                {
                    SetAddableMode(AddableMode.Wear);
                }
                return;
            }
            ClearRequiredDraft();
            selectedRequiredGroupId = groupId;
            inventoryOverrideListMode = InventoryOverrideListMode.Local;
            equipmentOverridesView = true;
            equipmentOverrideScroll = Vector2.zero;
            SetAddableMode(AddableMode.RequiredGroup);
        }

        /// <summary>Group that receives the next def picked in the workspace Addable.</summary>
        private string? RequiredAddableTargetGroupId(PawnWorkOrder? entry)
        {
            if (!string.IsNullOrWhiteSpace(requiredDraftGroupId))
            {
                return requiredDraftGroupId;
            }
            if (!string.IsNullOrWhiteSpace(selectedRequiredGroupId) && entry != null
                && (FindPawnInventoryGroup(entry, selectedRequiredGroupId!) != null
                    || FindSetInventoryGroup(selectedRequiredGroupId!, out _) != null))
            {
                return selectedRequiredGroupId;
            }
            return null;
        }

        /// <summary>
        /// P6/A3: the Required "+" opens a temporary group and the workspace Addable
        /// lists candidate defs; picking one fills the group and commits it.
        /// </summary>
        private void AddRequiredGroupDef(string defName)
        {
            if (string.IsNullOrWhiteSpace(defName))
            {
                return;
            }
            PawnWorkOrder? entry = OrderedWorkGameComponent.GetOrCreate()?.GetEntry(pawn);
            if (entry == null)
            {
                return;
            }
            string? target = RequiredAddableTargetGroupId(entry);
            if (string.IsNullOrWhiteSpace(target))
            {
                Messages.Message(T("OrderedWork.Equipment.RequiredPanel.NoGroupTarget",
                    "Select a required group or press + in Required."),
                    MessageTypeDefOf.RejectInput, false);
                return;
            }
            bool isDraft = string.Equals(requiredDraftGroupId, target, StringComparison.Ordinal);
            if (isDraft || FindPawnInventoryGroup(entry, target!) != null)
            {
                if (FindPawnInventoryGroup(entry, target!) == null)
                {
                    entry.inventoryGroups ??= new List<PawnInventoryGroup>();
                    entry.inventoryGroups.Add(new PawnInventoryGroup
                    {
                        id = target!,
                        count = 1,
                        equipInHand = false,
                        alternatives = new List<PawnInventoryAlternative>()
                    });
                }
                AddPawnInventoryAlternative(entry, target!, defName);
                PawnInventoryGroup? committed = FindPawnInventoryGroup(entry, target!);
                if (committed != null && committed.count < 1)
                {
                    committed.count = 1;
                    TouchEquipmentOverrides(entry);
                }
                if (isDraft)
                {
                    requiredDraftGroupId = null;
                    selectedRequiredGroupId = target;
                }
            }
            else
            {
                InventoryGroup? setGroup = FindSetInventoryGroup(target!, out EquipmentSet? set);
                if (set == null || setGroup == null)
                {
                    Messages.Message(T("OrderedWork.Equipment.InventoryGroupNoEditor",
                        "This group is not part of a saved set or of this pawn, so it cannot be opened here."),
                        MessageTypeDefOf.RejectInput, false);
                    return;
                }
                if (EquipmentSetEditing.AddGroupAlternative(set, setGroup, defName))
                {
                    EquipmentSetStore.Save(set);
                    selectedEquipmentSetId = set.Id;
                    equipmentPawnPlanCache = null;
                    equipmentPawnPlanTick = -1;
                    equipmentSetsVersion = -1;
                }
                selectedRequiredGroupId = target;
            }
            inventoryOverrideListMode = InventoryOverrideListMode.Local;
            equipmentOverridesView = true;
            equipmentOverrideScroll = Vector2.zero;
            equipmentAddCandidates = null;
            equipmentAddCacheTick = -1;
        }

        private int InventoryGroupSetCount(PawnWorkOrder entry, string groupId)
        {
            EquipmentEffectivePlan? plan = GetPawnPlan(entry, GetEquipmentCatalog(),
                GetEquipmentSets());
            InventoryPlanEntry? entryPlan = plan?.InventoryEntries?.FirstOrDefault(value =>
                value != null
                && string.Equals(value.GroupId, groupId, StringComparison.Ordinal));
            return Math.Max(0, entryPlan?.FromSets ?? 0);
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
            int baseSets = InventoryGroupSetCount(entry, groupId);
            int minCount = -baseSets;
            PawnEquipmentOverride? value = FindInventoryGroupOverride(entry, groupId);
            if (value == null)
            {
                int created = delta > 0 ? delta : Math.Max(minCount, delta);
                if (created == 0 || (delta <= 0 && baseSets <= 0))
                {
                    return;
                }
                value = new PawnEquipmentOverride
                {
                    kind = EquipmentOverridesMapper.InventoryGroupKind,
                    groupId = groupId,
                    count = created
                };
                entry.equipmentOverrides.Add(value);
            }
            else
            {
                int desired = value.count + delta;
                int clamped = Math.Max(minCount, desired);
                if (baseSets <= 0)
                {
                    clamped = Math.Max(0, clamped);
                }
                if (clamped == 0)
                {
                    entry.equipmentOverrides.Remove(value);
                }
                else
                {
                    value.count = clamped;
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
        /// Opens the group editor (P4): set/tag groups open their set editor,
        /// pawn-owned groups open their alternative editor.
        /// </summary>
        private void OpenGroupEditorFor(PawnWorkOrder entry, string groupId)
        {
            if (entry == null || string.IsNullOrWhiteSpace(groupId))
            {
                return;
            }
            PawnInventoryGroup? custom = FindPawnInventoryGroup(entry, groupId);
            if (custom != null)
            {
                OpenPawnInventoryGroupMenu(entry, custom);
                return;
            }
            EquipmentSet? set = GetEquipmentSets().FirstOrDefault(value => value != null
                && (value.Inventory ?? new List<InventoryGroup>()).Any(group => group != null
                    && string.Equals(group.Id, groupId, StringComparison.Ordinal)));
            if (set != null)
            {
                selectedEquipmentSetId = set.Id;
                Find.WindowStack.Add(new Dialog_EquipmentEditor(
                    LoadedModManager.GetMod<OrderedWorkMod>(), set.Id));
                return;
            }
            Messages.Message(T("OrderedWork.Equipment.InventoryGroupNoEditor",
                "This group is not part of a saved set or of this pawn, so it cannot be opened here."),
                MessageTypeDefOf.RejectInput, false);
        }

        /// <summary>Quick unlock or removal of an Overrides-view row.</summary>
        private void UnlockRequiredRow(PawnWorkOrder? entry, RequiredOverrideRow data)
        {
            if (data == null)
            {
                return;
            }
            switch (data.Kind)
            {
                case RequiredOverrideRowKind.PrimaryLock:
                    if (entry != null)
                    {
                        PrimaryEquipmentPolicy.SetLocked(entry, null);
                        InventoriesChanged();
                    }
                    break;
                case RequiredOverrideRowKind.ForcedApparel:
                    if (data.Apparel != null)
                    {
                        pawn.outfits?.forcedHandler?.SetForced(data.Apparel, false);
                        InventoriesChanged();
                    }
                    break;
                case RequiredOverrideRowKind.HandGroup:
                    PawnInventoryGroup? group = entry == null
                        ? null : FindPawnInventoryGroup(entry, data.GroupId);
                    if (group != null)
                    {
                        group.equipInHand = false;
                        TouchEquipmentOverrides(entry!);
                    }
                    break;
                case RequiredOverrideRowKind.CustomGroup:
                case RequiredOverrideRowKind.GroupOverride:
                    if (entry != null)
                    {
                        RemoveInventoryGroupOverride(entry, data.GroupId);
                    }
                    break;
            }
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
