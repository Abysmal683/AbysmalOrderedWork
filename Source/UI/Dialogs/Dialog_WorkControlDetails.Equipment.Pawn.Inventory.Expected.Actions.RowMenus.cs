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
                new FloatMenuOption(T("AbysmalOrderedWork.Equipment.InfoCard", "Info card"),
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
                    T("AbysmalOrderedWork.Equipment.NoCellActions", "No cell actions."), null));
                Find.WindowStack.Add(new FloatMenu(options));
                return;
            }
            if (customGroup != null && entry != null)
            {
                options.Add(new FloatMenuOption(
                    string.Format(T("AbysmalOrderedWork.Equipment.InventoryRemoveAlternative",
                        "Remove alternative: {0}"), alternative.Label),
                    delegate { RemoveRequiredAlternative(entry, selected, alternative.DefName); }));
            }
            else if (setGroup != null && entry != null)
            {
                if (alternative.Added)
                {
                    options.Add(new FloatMenuOption(
                        string.Format(T("AbysmalOrderedWork.Equipment.RequiredPanel.DeleteExtra",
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
                        string.Format(T("AbysmalOrderedWork.Equipment.RequiredPanel.ReactivateDef",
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
                        string.Format(T("AbysmalOrderedWork.Equipment.RequiredPanel.DeactivateDef",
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

        private ApparelSlotKey? ForcedApparelCell(string defName)
        {
            if (string.IsNullOrWhiteSpace(defName))
            {
                return null;
            }
            EquipmentCatalogSnapshot? catalog = equipmentCatalogCache ?? GetEquipmentCatalog();
            if (catalog?.Footprints.TryGetValue(defName, out ApparelFootprint? footprint) == true
                && footprint != null)
            {
                footprint.Normalize();
                if (footprint.Cells.Count > 0)
                {
                    return footprint.Cells[0];
                }
            }
            return null;
        }

        private string GroupIdLabel(string groupId)
        {
            if (string.IsNullOrWhiteSpace(groupId))
            {
                return "";
            }
            InventoryGroup? setGroup = FindSetInventoryGroup(groupId, out _);
            if (setGroup?.Alternatives != null)
            {
                string? defName = setGroup.Alternatives
                    .Where(value => value != null
                        && !string.IsNullOrWhiteSpace(value.DefName))
                    .OrderBy(value => value.Priority)
                    .Select(value => value.DefName)
                    .FirstOrDefault();
                if (!string.IsNullOrWhiteSpace(defName))
                {
                    return DefLabelOf(defName!);
                }
            }
            return groupId;
        }

        private void OpenRequiredOverrideRowMenu(PawnWorkOrder? entry, RequiredOverrideRow data)
        {
            if (data == null)
            {
                return;
            }
            ThingDef? def = string.IsNullOrWhiteSpace(data.IconDefName)
                ? null
                : DefDatabase<ThingDef>.GetNamedSilentFail(data.IconDefName!);
            List<FloatMenuOption> options = new List<FloatMenuOption>
            {
                new FloatMenuOption(T("AbysmalOrderedWork.Equipment.InfoCard", "Info card"),
                    delegate
                    {
                        if (data.Apparel != null)
                        {
                            Find.WindowStack.Add(new Dialog_InfoCard(data.Apparel, null));
                        }
                        else if (def != null)
                        {
                            Find.WindowStack.Add(new Dialog_InfoCard(def));
                        }
                    })
            };
            if (data.Unlockable && entry != null)
            {
                options.Add(new FloatMenuOption(
                    T("AbysmalOrderedWork.Equipment.RequiredPanel.RemoveOverrideAction",
                        "Remove / Unlock"),
                    delegate { RemoveRequiredOverrideRow(entry, data); }));
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private void RemoveRequiredOverrideRow(PawnWorkOrder? entry, RequiredOverrideRow data)
        {
            UnlockRequiredRow(entry, data);
        }

        /// <summary>
        /// N29: single click focuses the underlying case (apparel -> cell;
        /// required inventory -> open group; primary lock -> primary focus).
        /// </summary>
        private void FocusRequiredOverrideCase(PawnWorkOrder? entry, RequiredOverrideRow data)
        {
            if (data == null)
            {
                return;
            }
            switch (data.Kind)
            {
                case RequiredOverrideRowKind.ForcedApparel:
                    ApparelSlotKey? cell = data.Cell
                        ?? (data.Apparel?.def != null
                            ? ForcedApparelCell(data.Apparel.def.defName)
                            : null);
                    if (cell.HasValue && cell.Value.IsValid)
                    {
                        FocusRequiredCell(cell.Value);
                    }
                    break;
                case RequiredOverrideRowKind.CustomGroup:
                case RequiredOverrideRowKind.GroupOverride:
                    if (entry != null && !string.IsNullOrWhiteSpace(data.GroupId)
                        && (FindPawnInventoryGroup(entry, data.GroupId) != null
                            || FindSetInventoryGroup(data.GroupId, out _) != null))
                    {
                        requiredLocalDrag.Cancel();
                        ClearRequiredDraft();
                        selectedRequiredGroupId = data.GroupId;
                        inventoryOverrideListMode = InventoryOverrideListMode.Local;
                        equipmentOverridesView = true;
                        equipmentOverrideScroll = Vector2.zero;
                        equipmentInventoryExpectedView = true;
                        SetAddableMode(AddableMode.RequiredGroup);
                    }
                    break;
                case RequiredOverrideRowKind.PrimaryLock:
                    selectedPawnCells.Clear();
                    showWornView = false;
                    addableMode = AddableMode.Primary;
                    InvalidateAddableCache();
                    break;
            }
        }

        private void FocusRequiredCell(ApparelSlotKey cell)
        {
            selectedPawnCells.Clear();
            selectedPawnCells.Add(cell);
            showWornView = false;
            EquipmentCatalogSnapshot catalog = GetEquipmentCatalog();
            EquipmentViewLayout layout = GetPawnCellLayout(catalog);
            string tabId = TabFor(cell);
            for (int index = 0; index < layout.Tabs.Count; index++)
            {
                if (string.Equals(layout.Tabs[index].Id, tabId, StringComparison.Ordinal))
                {
                    selectedPawnLayerTab = index;
                    break;
                }
            }
            addableMode = AddableMode.CellFilter;
            InvalidateAddableCache();
        }

        /// <summary>N26: shared primary action of a Local row (also used by right-click).</summary>
        private void ExecuteRequiredLocalRowPrimaryAction(PawnWorkOrder? entry,
            ExpectedInventoryEntry selected, ExpectedAlternativeState alternative,
            PawnInventoryGroup? customGroup, InventoryGroup? setGroup)
        {
            if (entry == null || selected == null || alternative == null
                || selected.IsDraft || string.IsNullOrWhiteSpace(alternative.DefName))
            {
                return;
            }
            if (customGroup != null)
            {
                RemoveRequiredAlternative(entry, selected, alternative.DefName);
                return;
            }
            if (setGroup == null)
            {
                return;
            }
            if (alternative.Added)
            {
                SetRequiredGroupDefAdded(entry, selected.GroupId, alternative.DefName, false);
            }
            else if (alternative.Removed)
            {
                SetRequiredGroupDefRemoved(entry, selected.GroupId, alternative.DefName, false);
            }
            else
            {
                SetRequiredGroupDefRemoved(entry, selected.GroupId, alternative.DefName, true);
            }
        }
    }
}
