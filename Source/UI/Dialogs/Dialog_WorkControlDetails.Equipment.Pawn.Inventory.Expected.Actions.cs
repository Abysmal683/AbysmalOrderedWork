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
                if (FindPawnInventoryGroup(entry, target!) != null)
                {
                    selectedRequiredGroupId = target;
                }
                else
                {
                    selectedRequiredGroupId = null;
                    inventoryOverrideListMode = InventoryOverrideListMode.Global;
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
                bool exists = setGroup.Alternatives != null && setGroup.Alternatives.Any(value =>
                    value != null && string.Equals(value.DefName, defName,
                        StringComparison.Ordinal));
                bool changed = exists
                    ? EquipmentSetEditing.RemoveGroupAlternative(set, setGroup, defName)
                    : EquipmentSetEditing.AddGroupAlternative(set, setGroup, defName);
                if (changed)
                {
                    PersistSetEdit(set);
                }
                if (FindSetInventoryGroup(target!, out _) != null)
                {
                    selectedRequiredGroupId = target;
                }
                else
                {
                    selectedRequiredGroupId = null;
                    inventoryOverrideListMode = InventoryOverrideListMode.Global;
                }
            }
            if (!string.IsNullOrWhiteSpace(selectedRequiredGroupId))
            {
                inventoryOverrideListMode = InventoryOverrideListMode.Local;
            }
            equipmentOverridesView = true;
            equipmentOverrideScroll = Vector2.zero;
            equipmentAddCandidates = null;
            equipmentAddCacheTick = -1;
        }

        private void PersistSetEdit(EquipmentSet set)
        {
            if (set == null)
            {
                return;
            }
            EquipmentSetStore.Save(set);
            selectedEquipmentSetId = set.Id;
            equipmentPawnPlanCache = null;
            equipmentPawnPlanTick = -1;
            equipmentSetsVersion = -1;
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
            List<string> order = LocalAlternativesFor(selected)
                .OrderBy(value => value.Priority)
                .Select(value => value.DefName)
                .Where(value => !string.IsNullOrWhiteSpace(value))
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
            if (custom != null)
            {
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
            InventoryGroup? setGroup = FindSetInventoryGroup(groupId, out EquipmentSet? set);
            if (set == null || setGroup == null)
            {
                return false;
            }
            if (EquipmentSetEditing.MoveGroupAlternative(setGroup, defName, targetIndex))
            {
                PersistSetEdit(set);
                return true;
            }
            return false;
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
            if (FindPawnInventoryGroup(entry, selected.GroupId) != null)
            {
                RemovePawnInventoryAlternative(entry, selected.GroupId, defName);
                if (FindPawnInventoryGroup(entry, selected.GroupId) == null)
                {
                    selectedRequiredGroupId = null;
                    inventoryOverrideListMode = InventoryOverrideListMode.Global;
                    requiredLocalDrag.Cancel();
                }
                return true;
            }
            InventoryGroup? setGroup = FindSetInventoryGroup(selected.GroupId,
                out EquipmentSet? set);
            if (set == null || setGroup == null)
            {
                return false;
            }
            if (!EquipmentSetEditing.RemoveGroupAlternative(set, setGroup, defName))
            {
                return false;
            }
            PersistSetEdit(set);
            if (FindSetInventoryGroup(selected.GroupId, out _) == null)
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
            if (FindPawnInventoryGroup(entry, groupId) == null
                && string.Equals(selectedRequiredGroupId, groupId, StringComparison.Ordinal))
            {
                selectedRequiredGroupId = null;
                inventoryOverrideListMode = InventoryOverrideListMode.Global;
                requiredLocalDrag.Cancel();
            }
        }
    }
}
