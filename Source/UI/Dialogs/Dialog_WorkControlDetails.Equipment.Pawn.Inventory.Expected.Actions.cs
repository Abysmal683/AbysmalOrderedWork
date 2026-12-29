using System;
using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Data;
using AbysmalOrderedWork.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace AbysmalOrderedWork.UI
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
            requiredLocalDrag.Cancel();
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
            requiredLocalDrag.Cancel();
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
            requiredLocalDrag.Cancel();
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
            requiredLocalDrag.Cancel();
            if (string.Equals(selectedRequiredGroupId, groupId, StringComparison.Ordinal))
            {
                bool wasDraft = string.Equals(requiredDraftGroupId, groupId, StringComparison.Ordinal);
                selectedRequiredGroupId = null;
                inventoryOverrideListMode = InventoryOverrideListMode.Global;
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
        private void ToggleRequiredGroupDef(string defName)
        {
            if (string.IsNullOrWhiteSpace(defName))
            {
                return;
            }
            PawnWorkOrder? entry = AbysmalOrderedWorkGameComponent.GetOrCreate()?.GetEntry(pawn);
            if (entry == null)
            {
                return;
            }
            string? target = RequiredAddableTargetGroupId(entry);
            if (string.IsNullOrWhiteSpace(target))
            {
                Messages.Message(T("AbysmalOrderedWork.Equipment.RequiredPanel.NoGroupTarget",
                    "Select a required group or press + in Required."),
                    MessageTypeDefOf.RejectInput, false);
                return;
            }
            bool isDraft = string.Equals(requiredDraftGroupId, target, StringComparison.Ordinal);
            PawnInventoryGroup? custom = isDraft
                ? null : FindPawnInventoryGroup(entry, target!);
            InventoryGroup? setGroup = !isDraft && custom == null
                ? FindSetInventoryGroup(target!, out _)
                : null;
            if (!isDraft && custom == null && setGroup == null)
            {
                Messages.Message(T("AbysmalOrderedWork.Equipment.InventoryGroupNoEditor",
                    "This group is not part of a saved set or of this pawn, so it cannot be opened here."),
                    MessageTypeDefOf.RejectInput, false);
                return;
            }
            // N22: a hand group only accepts hand-equippable weapons.
            bool equipInHand = custom != null ? custom.equipInHand
                : setGroup != null && setGroup.EquipInHand;
            if (equipInHand && !EquipmentInventoryRules.IsHandEquippable(defName))
            {
                Messages.Message(T("AbysmalOrderedWork.Equipment.RequiredPanel.HandGroupBlocked",
                    "Only hand-equippable weapons can go in a hand group."),
                    MessageTypeDefOf.RejectInput, false);
                return;
            }
            if (isDraft || custom != null)
            {
                if (custom == null)
                {
                    entry.inventoryGroups ??= new List<PawnInventoryGroup>();
                    entry.inventoryGroups.Add(new PawnInventoryGroup
                    {
                        id = target!,
                        count = 1,
                        equipInHand = false,
                        alternatives = new List<PawnInventoryAlternative>()
                    });
                    AddPawnInventoryAlternative(entry, target!, defName);
                    requiredDraftGroupId = null;
                }
                else if (custom.alternatives != null && custom.alternatives.Any(value =>
                    value != null && string.Equals(value.defName, defName,
                        StringComparison.Ordinal)))
                {
                    // N10: second click on the same def removes it from the group.
                    RemovePawnInventoryAlternative(entry, target!, defName);
                }
                else
                {
                    AddPawnInventoryAlternative(entry, target!, defName);
                    if (custom.count < 1)
                    {
                        custom.count = 1;
                        TouchEquipmentOverrides(entry);
                    }
                }
            }
            else
            {
                // N20/N21/N23: tag/set group list changes are pawn-scoped overrides;
                // the saved set is never edited from this tab. N10: a second click
                // removes the def again.
                List<string> baseDefs = (setGroup!.Alternatives
                    ?? new List<InventoryAlternative>())
                    .Where(value => value != null && !string.IsNullOrWhiteSpace(value.DefName))
                    .Select(value => value.DefName)
                    .ToList();
                bool wasAdded = GroupAddedDefs(entry, target!).Contains(defName);
                bool wasRemoved = GroupRemovedDefs(entry, target!).Contains(defName);
                if (wasAdded)
                {
                    SetRequiredGroupDefAdded(entry, target!, defName, false);
                }
                else if (baseDefs.Contains(defName))
                {
                    SetRequiredGroupDefRemoved(entry, target!, defName, !wasRemoved);
                }
                else
                {
                    SetRequiredGroupDefAdded(entry, target!, defName, true);
                }
            }
            if (FindPawnInventoryGroup(entry, target!) != null
                || FindSetInventoryGroup(target!, out _) != null)
            {
                selectedRequiredGroupId = target;
                inventoryOverrideListMode = InventoryOverrideListMode.Local;
            }
            else
            {
                selectedRequiredGroupId = null;
                inventoryOverrideListMode = InventoryOverrideListMode.Global;
            }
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
                custom.count = EquipmentInventoryViewRules.StepCount(custom.count, delta, 0);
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
                int created = EquipmentInventoryViewRules.StepCount(0, delta, minCount);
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
                int clamped = EquipmentInventoryViewRules.StepCount(value.count, delta,
                    minCount);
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

        /// <summary>
        /// N7: a phantom primary has no group yet. The first + creates a pawn-owned
        /// hand group naturally so the equipped primary becomes a real target.
        /// </summary>
        private void AdjustRequiredEntry(PawnWorkOrder? entry, ExpectedInventoryEntry item,
            int delta)
        {
            if (entry == null || item == null || item.IsDraft || delta == 0)
            {
                return;
            }
            if (!string.IsNullOrWhiteSpace(item.GroupId))
            {
                AdjustInventoryGroup(entry, item.GroupId, delta);
                return;
            }
            if (!item.IsPrimary || string.IsNullOrWhiteSpace(item.DefName) || delta <= 0)
            {
                return;
            }
            string id = Guid.NewGuid().ToString("N");
            entry.inventoryGroups ??= new List<PawnInventoryGroup>();
            entry.inventoryGroups.Add(new PawnInventoryGroup
            {
                id = id,
                count = delta,
                equipInHand = true,
                alternatives = new List<PawnInventoryAlternative>
                {
                    new PawnInventoryAlternative
                    {
                        defName = item.DefName,
                        priority = 0
                    }
                }
            });
            if (entry.inventoryOrder != null && !entry.inventoryOrder.Contains(id))
            {
                entry.inventoryOrder.Add(id);
            }
            TouchEquipmentOverrides(entry);
            selectedRequiredGroupId = id;
            inventoryOverrideListMode = InventoryOverrideListMode.Local;
            equipmentOverridesView = true;
            equipmentOverrideScroll = Vector2.zero;
            requiredLocalDrag.Cancel();
            SetAddableMode(AddableMode.RequiredGroup);
        }

    }
}
