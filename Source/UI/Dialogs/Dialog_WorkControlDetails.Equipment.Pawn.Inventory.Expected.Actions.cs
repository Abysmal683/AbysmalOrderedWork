using System;
using System.Collections.Generic;
using System.Linq;
using OrderedWork.Config;
using OrderedWork.Core;
using OrderedWork.Data;
using OrderedWork.Services;
using OrderedWork.UI.Layout;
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
            PawnInventoryGroup? custom = isDraft
                ? null : FindPawnInventoryGroup(entry, target!);
            InventoryGroup? setGroup = !isDraft && custom == null
                ? FindSetInventoryGroup(target!, out _)
                : null;
            if (!isDraft && custom == null && setGroup == null)
            {
                Messages.Message(T("OrderedWork.Equipment.InventoryGroupNoEditor",
                    "This group is not part of a saved set or of this pawn, so it cannot be opened here."),
                    MessageTypeDefOf.RejectInput, false);
                return;
            }
            // N22: a hand group only accepts hand-equippable weapons.
            bool equipInHand = custom != null ? custom.equipInHand
                : setGroup != null && setGroup.EquipInHand;
            if (equipInHand && !EquipmentInventoryRules.IsHandEquippable(defName))
            {
                Messages.Message(T("OrderedWork.Equipment.RequiredPanel.HandGroupBlocked",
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
            if (!item.IsPrimary || item.Def == null || delta <= 0)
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
                        defName = item.Def.defName,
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

        private void OpenRequiredCardMenu(PawnWorkOrder? entry, ExpectedInventoryEntry item)
        {
            if (item == null)
            {
                return;
            }
            List<FloatMenuOption> options = new List<FloatMenuOption>
            {
                new FloatMenuOption(T("OrderedWork.Equipment.InfoCard", "Info card"),
                    item.Def != null
                        ? (Action)delegate
                        {
                            Find.WindowStack.Add(new Dialog_InfoCard(item.Def));
                        }
                        : null),
                new FloatMenuOption(T("OrderedWork.Equipment.Editor.Delete", "Delete"),
                    CanDeleteRequiredCard(entry, item)
                        ? (Action)delegate { DeleteRequiredCard(entry, item); }
                        : null),
                new FloatMenuOption(T("OrderedWork.Equipment.RequiredPanel.OpenGroup",
                        "Open group"),
                    entry != null && !string.IsNullOrWhiteSpace(item.SelectionKey)
                        ? (Action)delegate
                        {
                            if (item.IsDraft)
                            {
                                EnsureRequiredDraftSelected();
                            }
                            else
                            {
                                ToggleRequiredGroupSelection(entry, item.SelectionKey);
                            }
                        }
                        : null)
            };
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private bool CanDeleteRequiredCard(PawnWorkOrder? entry,
            ExpectedInventoryEntry item)
        {
            if (item.IsDraft)
            {
                return true;
            }
            if (entry == null)
            {
                return false;
            }
            if (!string.IsNullOrWhiteSpace(item.GroupId))
            {
                return FindPawnInventoryGroup(entry, item.GroupId) != null
                    || HasInventoryGroupOverride(entry, item.GroupId);
            }
            return item.IsPrimary && item.Def != null
                && PrimaryEquipmentPolicy.IsLocked(entry, item.Def.defName);
        }

        private void DeleteRequiredCard(PawnWorkOrder? entry, ExpectedInventoryEntry item)
        {
            if (item == null)
            {
                return;
            }
            if (item.IsDraft)
            {
                RemoveRequiredDraftGroup();
                return;
            }
            if (entry == null)
            {
                return;
            }
            if (!string.IsNullOrWhiteSpace(item.GroupId))
            {
                RemoveInventoryGroupOverride(entry, item.GroupId);
                return;
            }
            if (item.IsPrimary && item.Def != null
                && PrimaryEquipmentPolicy.IsLocked(entry, item.Def.defName))
            {
                PrimaryEquipmentPolicy.SetLocked(entry, null);
                InventoriesChanged();
            }
        }

        private void ApplyRequiredLocalDrop(PawnWorkOrder? entry, ExpectedInventoryEntry selected,
            UiDragResult result)
        {
            if (entry == null || selected == null || selected.IsDraft
                || string.IsNullOrWhiteSpace(selected.GroupId)
                || string.IsNullOrWhiteSpace(result.SourceKey)
                || string.IsNullOrWhiteSpace(result.TargetKey)
                || string.Equals(result.SourceKey, result.TargetKey, StringComparison.Ordinal))
            {
                return;
            }
            PawnInventoryGroup? custom = FindPawnInventoryGroup(entry, selected.GroupId);
            if (custom == null)
            {
                // N23: tag/set rows keep the set's fixed order; only own groups move.
                return;
            }
            List<string> order = (custom.alternatives ?? new List<PawnInventoryAlternative>())
                .Where(value => value != null && !string.IsNullOrWhiteSpace(value.defName))
                .OrderBy(value => value.priority)
                .Select(value => value.defName)
                .ToList();
            int source = order.IndexOf(result.SourceKey);
            int target = order.IndexOf(result.TargetKey);
            if (source < 0 || target < 0)
            {
                return;
            }
            int insert = target + (result.Before ? 0 : 1);
            if (source < insert)
            {
                insert--;
            }
            insert = Mathf.Clamp(insert, 0, Math.Max(0, order.Count - 1));
            if (source == insert)
            {
                return;
            }
            MoveRequiredAlternative(entry, selected.GroupId, result.SourceKey, insert);
        }

        private bool MoveRequiredAlternative(PawnWorkOrder entry, string groupId,
            string defName, int targetIndex)
        {
            if (entry == null || string.IsNullOrWhiteSpace(groupId)
                || string.IsNullOrWhiteSpace(defName))
            {
                return false;
            }
            PawnInventoryGroup? custom = FindPawnInventoryGroup(entry, groupId);
            if (custom == null)
            {
                return false;
            }
            List<PawnInventoryAlternative> ordered = (custom.alternatives
                ?? new List<PawnInventoryAlternative>())
                .Where(value => value != null)
                .OrderBy(value => value.priority)
                .ToList();
            int source = ordered.FindIndex(value => string.Equals(value.defName,
                defName, StringComparison.Ordinal));
            if (source < 0)
            {
                return false;
            }
            int target = Mathf.Clamp(targetIndex, 0, Math.Max(0, ordered.Count - 1));
            if (source == target)
            {
                return false;
            }
            PawnInventoryAlternative moving = ordered[source];
            ordered.RemoveAt(source);
            ordered.Insert(target, moving);
            for (int index = 0; index < ordered.Count; index++)
            {
                ordered[index].priority = index;
            }
            custom.alternatives = ordered;
            TouchEquipmentOverrides(entry);
            return true;
        }

        private bool RemoveRequiredAlternative(PawnWorkOrder? entry,
            ExpectedInventoryEntry selected, string defName)
        {
            if (entry == null || selected == null || selected.IsDraft
                || string.IsNullOrWhiteSpace(selected.GroupId)
                || string.IsNullOrWhiteSpace(defName))
            {
                return false;
            }
            // Only pawn-owned groups delete alternatives; tag/set lists use the
            // reversible pawn list overrides.
            if (FindPawnInventoryGroup(entry, selected.GroupId) == null)
            {
                return false;
            }
            RemovePawnInventoryAlternative(entry, selected.GroupId, defName);
            if (FindPawnInventoryGroup(entry, selected.GroupId) == null)
            {
                selectedRequiredGroupId = null;
                inventoryOverrideListMode = InventoryOverrideListMode.Global;
                requiredLocalDrag.Cancel();
            }
            return true;
        }

        private void RemoveInventoryGroupOverride(PawnWorkOrder entry, string groupId)
        {
            if (entry == null || string.IsNullOrWhiteSpace(groupId))
            {
                return;
            }
            entry.equipmentOverrides.RemoveAll(value => value != null
                && IsInventoryGroupOverrideKind(value.kind)
                && string.Equals(value.groupId, groupId, StringComparison.Ordinal));
            PawnInventoryGroup? custom = FindPawnInventoryGroup(entry, groupId);
            if (custom != null)
            {
                entry.inventoryGroups.Remove(custom);
                entry.inventoryOrder.RemoveAll(id => string.Equals(id, groupId,
                    StringComparison.Ordinal));
            }
            TouchEquipmentOverrides(entry);
            if (string.Equals(selectedRequiredGroupId, groupId, StringComparison.Ordinal))
            {
                selectedRequiredGroupId = null;
                inventoryOverrideListMode = InventoryOverrideListMode.Global;
                requiredLocalDrag.Cancel();
            }
        }

        private void TouchEquipmentOverrides(PawnWorkOrder entry)
        {
            entry.NormalizePolicy();
            entry.orderVersion++;
            equipmentPawnPlanCache = null;
            equipmentPawnPlanTick = -1;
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
            if (FindPawnInventoryGroup(entry, groupId) == null
                && string.Equals(selectedRequiredGroupId, groupId, StringComparison.Ordinal))
            {
                selectedRequiredGroupId = null;
                inventoryOverrideListMode = InventoryOverrideListMode.Global;
                requiredLocalDrag.Cancel();
            }
        }

        /// <summary>N21/N23: defs added to a group's alternative list for this pawn.</summary>
        private List<string> GroupAddedDefs(PawnWorkOrder? entry, string groupId)
        {
            List<string> result = new List<string>();
            if (entry?.equipmentOverrides == null || string.IsNullOrWhiteSpace(groupId))
            {
                return result;
            }
            foreach (PawnEquipmentOverride value in entry.equipmentOverrides)
            {
                if (value == null
                    || !string.Equals(value.kind,
                        EquipmentAssignmentRules.InventoryGroupAddKind,
                        StringComparison.Ordinal)
                    || !string.Equals(value.groupId, groupId, StringComparison.Ordinal)
                    || string.IsNullOrWhiteSpace(value.defName)
                    || result.Contains(value.defName))
                {
                    continue;
                }
                result.Add(value.defName);
            }
            return result;
        }

        /// <summary>N21/N23: defs removed from a group's alternative list for this pawn.</summary>
        private HashSet<string> GroupRemovedDefs(PawnWorkOrder? entry, string groupId)
        {
            HashSet<string> result = new HashSet<string>(StringComparer.Ordinal);
            if (entry?.equipmentOverrides == null || string.IsNullOrWhiteSpace(groupId))
            {
                return result;
            }
            foreach (PawnEquipmentOverride value in entry.equipmentOverrides)
            {
                if (value == null
                    || !string.Equals(value.kind,
                        EquipmentAssignmentRules.InventoryGroupRemoveKind,
                        StringComparison.Ordinal)
                    || !string.Equals(value.groupId, groupId, StringComparison.Ordinal)
                    || string.IsNullOrWhiteSpace(value.defName))
                {
                    continue;
                }
                result.Add(value.defName);
            }
            return result;
        }

        /// <summary>
        /// Creates or removes one pawn-scoped list override record. The saved
        /// set/tag is never modified from the pawn workspace.
        /// </summary>
        private void SetGroupDefOverride(PawnWorkOrder entry, string kind, string groupId,
            string defName, bool present)
        {
            if (entry == null || string.IsNullOrWhiteSpace(groupId)
                || string.IsNullOrWhiteSpace(defName))
            {
                return;
            }
            entry.equipmentOverrides ??= new List<PawnEquipmentOverride>();
            int removed = entry.equipmentOverrides.RemoveAll(value => value != null
                && string.Equals(value.kind, kind, StringComparison.Ordinal)
                && string.Equals(value.groupId, groupId, StringComparison.Ordinal)
                && string.Equals(value.defName, defName, StringComparison.Ordinal));
            if (present)
            {
                entry.equipmentOverrides.Add(new PawnEquipmentOverride
                {
                    kind = kind,
                    groupId = groupId,
                    defName = defName
                });
            }
            else if (removed == 0)
            {
                return;
            }
            TouchEquipmentOverrides(entry);
            equipmentAddCandidates = null;
            equipmentAddCacheTick = -1;
        }

        private void SetRequiredGroupDefAdded(PawnWorkOrder entry, string groupId,
            string defName, bool added)
        {
            SetGroupDefOverride(entry, EquipmentAssignmentRules.InventoryGroupAddKind,
                groupId, defName, added);
        }

        private void SetRequiredGroupDefRemoved(PawnWorkOrder entry, string groupId,
            string defName, bool removed)
        {
            SetGroupDefOverride(entry, EquipmentAssignmentRules.InventoryGroupRemoveKind,
                groupId, defName, removed);
        }

        /// <summary>
        /// N23: right-click on a Local list row: info card plus the remove action
        /// of the row's kind (tag def = reversible red override, tag extra = delete
        /// from the override, own group = delete alternative).
        /// </summary>
        private void OpenRequiredLocalRowMenu(PawnWorkOrder? entry,
            ExpectedInventoryEntry selected, ExpectedAlternativeState alternative,
            PawnInventoryGroup? customGroup, InventoryGroup? setGroup)
        {
            if (selected == null || alternative == null)
            {
                return;
            }
            List<FloatMenuOption> options = new List<FloatMenuOption>
            {
                new FloatMenuOption(T("OrderedWork.Equipment.InfoCard", "Info card"),
                    delegate
                    {
                        ThingDef? def = DefDatabase<ThingDef>.GetNamedSilentFail(
                            alternative.DefName);
                        if (def != null)
                        {
                            Find.WindowStack.Add(new Dialog_InfoCard(def));
                        }
                    })
            };
            if (string.IsNullOrWhiteSpace(alternative.DefName) || selected.IsDraft)
            {
                options.Add(new FloatMenuOption(
                    T("OrderedWork.Equipment.NoCellActions", "No cell actions."), null));
                Find.WindowStack.Add(new FloatMenu(options));
                return;
            }
            if (customGroup != null && entry != null)
            {
                options.Add(new FloatMenuOption(
                    string.Format(T("OrderedWork.Equipment.InventoryRemoveAlternative",
                        "Remove alternative: {0}"), alternative.Label),
                    delegate { RemoveRequiredAlternative(entry, selected, alternative.DefName); }));
            }
            else if (setGroup != null && entry != null)
            {
                if (alternative.Added)
                {
                    options.Add(new FloatMenuOption(
                        string.Format(T("OrderedWork.Equipment.RequiredPanel.DeleteExtra",
                            "Delete extra: {0}"), alternative.Label),
                        delegate
                        {
                            SetRequiredGroupDefAdded(entry, selected.GroupId,
                                alternative.DefName, false);
                        }));
                }
                else if (alternative.Removed)
                {
                    options.Add(new FloatMenuOption(
                        string.Format(T("OrderedWork.Equipment.RequiredPanel.ReactivateDef",
                            "Reactivate: {0}"), alternative.Label),
                        delegate
                        {
                            SetRequiredGroupDefRemoved(entry, selected.GroupId,
                                alternative.DefName, false);
                        }));
                }
                else
                {
                    options.Add(new FloatMenuOption(
                        string.Format(T("OrderedWork.Equipment.RequiredPanel.DeactivateDef",
                            "Deactivate / Remove: {0}"), alternative.Label),
                        delegate
                        {
                            SetRequiredGroupDefRemoved(entry, selected.GroupId,
                                alternative.DefName, true);
                        }));
                }
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }
    }
}
