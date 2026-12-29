using System;
using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.Core;

namespace AbysmalOrderedWork.UI
{
    public sealed partial class Dialog_EquipmentEditor
    {
        // Single owner of the exclusive selection context. Panels read these proxies
        // instead of keeping their own weapon/inventory/global flags.
        private readonly EquipmentEditorContext context = new EquipmentEditorContext();

        private bool weaponPicker => context.IsWeapon;
        private bool inventoryPicker => context.IsInventory;
        private string? selectedGlobalEntryKey => context.GlobalEntryKey;
        private bool addedGlobal => context.AddedGlobal;

        private void ResetContextForSetLoad()
        {
            context.Reset();
            ClearInventoryDragState();
        }

        private void ResetContextForTabChange()
        {
            context.ResetForTabChange();
            ClearInventoryDragState();
        }

        /// <summary>
        /// Applies a cell selection. Selecting a cell clears any stale weapon or
        /// inventory entry so the Available panel cannot keep the wrong context.
        /// </summary>
        private void EnterCellContext(string? metadataDefName)
        {
            context.SelectCell(selectedCells.Count > 0);
            metadataState.SelectedDefName = metadataDefName;
            search = "";
        }

        private void ToggleWeaponContext(EquipmentEntry? entry, string? metadataDefName)
        {
            if (context.ToggleWeapon(entry?.Key))
            {
                selectedCells.Clear();
                weaponSearch = "";
                metadataState.SelectedDefName = metadataDefName;
            }
        }

        private void EnterInventoryContext(EquipmentEntry? entry, string? metadataDefName)
        {
            selectedCells.Clear();
            context.SelectInventory(entry?.Key);
            metadataState.SelectedDefName = metadataDefName;
        }

        private void ToggleInventoryContext()
        {
            context.ToggleInventory();
            inventorySearch = "";
        }

        private void EnterGlobalEntryContext(EquipmentEntry entry)
        {
            if (entry.Kind == EquipmentEntryKind.ApparelCell)
            {
                selectedCells.Clear();
                selectedCells.Add(entry.Cell);
                context.SelectGlobalEntry(EquipmentEditorContextKind.Cell, null);
                SelectTabForCell(entry.Cell);
                CellRule? rule = set?.Cells.FirstOrDefault(value => value.Cell == entry.Cell);
                metadataState.SelectedDefName = rule?.Alternatives.OrderBy(value => value.Priority).FirstOrDefault()?.DefName;
            }
            else
            {
                selectedCells.Clear();
                context.SelectGlobalEntry(EquipmentEditorContextKind.Inventory, entry.Key);
                InventoryGroup? group = set?.Inventory?.FirstOrDefault(value => value != null
                    && string.Equals(value.Id, entry.GroupId, StringComparison.Ordinal));
                metadataState.SelectedDefName = group?.PrimaryDefName;
            }
        }

        private void SelectEditorDefFromMetadata(string defName)
        {
            if (set == null || string.IsNullOrWhiteSpace(defName))
            {
                return;
            }
            ApparelSlotKey? target = FindMetadataCell(defName);
            if (!target.HasValue)
            {
                metadataState.SelectedDefName = defName;
                return;
            }
            selectedCells.Clear();
            selectedCells.Add(target.Value);
            SelectTabForCell(target.Value);
            EnterCellContext(defName);
            previewDefName = defName;
            if (catalog.Footprints.TryGetValue(defName, out ApparelFootprint? footprint) && footprint != null)
            {
                previewCells = new HashSet<ApparelSlotKey>(footprint.AllCells);
            }
        }

        private ApparelSlotKey? FindMetadataCell(string defName)
        {
            CellRule? rule = set?.Cells.FirstOrDefault(value => value.Alternatives.Any(alternative =>
                string.Equals(alternative.DefName, defName, StringComparison.Ordinal)));
            if (rule != null)
            {
                return rule.Cell;
            }
            if (catalog.Footprints.TryGetValue(defName, out ApparelFootprint? footprint) && footprint != null)
            {
                return FirstLayoutCell(footprint);
            }
            return null;
        }

        private void ClearWeaponContextAfterRemoval()
        {
            context.ClearWeaponContext(selectedCells.Count > 0);
            metadataState.SelectedDefName = null;
        }

        private void SyncCellContextAfterRemoval()
        {
            context.SyncCellKind(selectedCells.Count > 0);
        }
    }
}
