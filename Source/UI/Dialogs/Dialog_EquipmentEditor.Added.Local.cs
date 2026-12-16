using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using OrderedWork.Config;
using OrderedWork.Core;
using OrderedWork.Localization;
using OrderedWork.Services;
using OrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;

namespace OrderedWork.UI
{
    public sealed partial class Dialog_EquipmentEditor
    {
        private void ConfirmRemoveCell(CellRule rule)
        {
            if (set == null || rule == null)
            {
                return;
            }

            string cellName = RowLabel(rule.Cell.BodyPartGroupDefName) + " · " + LayerLabel(rule.Cell.ApparelLayerDefName);
            string items = string.Join(", ", rule.Alternatives
                .OrderBy(value => value.Priority)
                .Select(value => DefLabel(value.DefName)));
            Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
                T("OrderedWork.Equipment.Editor.RemoveItemConfirm",
                    "Remove this cell and the matching apparel from other cells?") + "\n"
                    + cellName + "\n" + items,
                delegate
                {
                    int removed = EquipmentSetEditing.RemoveTargetAndSharedItems(set, rule.Cell);
                    selectedCells.RemoveWhere(cell => !set.Cells.Any(value => value.Cell == cell));
                    SyncCellContextAfterRemoval();
                    dirty = true;
                    if (removed > 0)
                    {
                        OrderedWorkMod.DebugLog("Removed " + removed + " equipment cell(s) for target "
                            + cellName + ".", OrderedWorkLogCategory.Equipment);
                    }
                },
                true,
                T("OrderedWork.Equipment.Editor.RemoveItemTitle", "Remove sharing cells")));
        }
        private void DrawAddedLocalWeapon(Rect list)
        {
            if (set == null)
            {
                return;
            }

            string term = (addedSearch ?? "").Trim();
            InventoryGroup? hand = HandGroup();
            List<string> alternatives = (hand?.Alternatives ?? new List<InventoryAlternative>())
                .Where(value => value != null)
                .OrderBy(value => value.Priority)
                .Select(value => value.DefName)
                .Where(value => string.IsNullOrEmpty(term)
                    || value.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0
                    || DefLabel(value).IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0)
                .ToList();
            if (alternatives.Count == 0)
            {
                Widgets.Label(list, T("OrderedWork.Equipment.Editor.WeaponNoAlternatives", "No weapon alternatives."));
                return;
            }

            if (Event.current.type == EventType.MouseUp
                && addedLocalWeaponDrag.TryComplete(out UiDragResult weaponDrop))
            {
                ApplyAddedLocalWeaponDrop(alternatives, weaponDrop);
            }
            UiScrollPane.Draw(list, ref addedScroll,
                Mathf.Max(list.height, alternatives.Count * (UiCard.RowHeight(false) + UiSpacing.Pad) + UiSpacing.Pad),
                addedScrollOwner,
                delegate(Rect view)
                {
                    UiRows rows = new UiRows(view, UiCard.RowHeight(false), UiSpacing.Pad);
                    for (int i = 0; i < alternatives.Count; i++)
                    {
                        string defName = alternatives[i];
                        Rect row = rows.Next();
                        BlockWindowDragOver(row);
                        bool hovered = Mouse.IsOver(row);
                        if ((Event.current.type == EventType.MouseDown && Event.current.button == 1
                                || Event.current.type == EventType.MouseDown && Event.current.button == 0
                                && Event.current.clickCount >= 2)
                            && Mouse.IsOver(row))
                        {
                            if (hand != null)
                            {
                                EquipmentSetEditing.RemoveGroupAlternative(set, hand, defName);
                            }
                            dirty = true;
                            metadataState.SelectedDefName = null;
                            Event.current.Use();
                            break;
                        }

                        if (Event.current.type == EventType.MouseDown && Event.current.button == 0
                            && Mouse.IsOver(row) && !addedLocalWeaponDrag.IsAny)
                        {
                            addedLocalWeaponDrag.Begin(i, defName, Event.current.mousePosition);
                            metadataState.SelectedDefName = defName;
                        }
                        else if (addedLocalWeaponDrag.IsAny && Mouse.IsOver(row))
                        {
                            addedLocalWeaponDrag.Hover(new UiDragTarget(i, defName,
                                    UiDragGhost.IsBefore(row, UiDragAxis.Horizontal,
                                        Event.current.mousePosition)),
                                Event.current.mousePosition);
                        }
                        bool target = addedLocalWeaponDrag.IsTarget(i);
                        bool dragging = target;
                        if (DrawLocalRow(row, defName, DefLabel(defName),
                            hovered && !addedLocalWeaponDrag.Active ? BuildWeaponTooltip(defName) : null,
                            hovered || target, dragging, true) && !addedLocalWeaponDrag.Active)
                        {
                            metadataState.SelectedDefName = defName;
                        }
                        if (target)
                        {
                            UiDragGhost.DrawDestination(row, UiDragAxis.Horizontal,
                                addedLocalWeaponDrag.TargetBefore,
                                UiDragGhost.DestinationBodyEnabled);
                        }
                    }
                }, true, Mathf.Max(list.width, 240f), false, addedLocalWeaponDrag.IsAny);
            if (addedLocalWeaponDrag.Active && addedLocalWeaponDrag.SourceIndex >= 0
                && addedLocalWeaponDrag.SourceIndex < alternatives.Count)
            {
                string sourceDef = alternatives[addedLocalWeaponDrag.SourceIndex];
                UiDragGhost.DrawFloating(ApparelIconResolver.IconOf(sourceDef),
                    DefLabel(sourceDef), Event.current.mousePosition);
            }
        }
        private void DrawAddedLocal(Rect list)
        {
            if (inventoryPicker)
            {
                DrawAddedLocalInventory(list);
                return;
            }
            if (weaponPicker)
            {
                DrawAddedLocalWeapon(list);
                return;
            }
            if (selectedCells.Count == 0)
            {
                Widgets.Label(list, T("OrderedWork.Equipment.Editor.SelectCell", "Select a cell."));
                return;
            }

            List<CellRule> rules = SelectedRules();
            if (rules.Count > 1)
            {
                DrawAddedLocalGrouped(list, rules);
                return;
            }
            string term = (addedSearch ?? "").Trim();
            List<CellAlternative> alternatives = rules
                .SelectMany(rule => rule.Alternatives)
                .GroupBy(value => value.DefName, StringComparer.Ordinal)
                .Select(group => group.OrderBy(value => value.Priority).First())
                .Where(value => string.IsNullOrEmpty(term)
                    || value.DefName.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0
                    || DefLabel(value.DefName).IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0)
                .OrderBy(value => value.Priority)
                .ThenBy(value => value.DefName, StringComparer.Ordinal)
                .ToList();
            if (alternatives.Count == 0)
            {
                Widgets.Label(list, T("OrderedWork.Equipment.Editor.NoAdded", "No alternatives for this cell."));
                return;
            }

            if (Event.current.type == EventType.MouseUp
                && addedLocalCellDrag.TryComplete(out UiDragResult cellDrop))
            {
                ApplyAddedLocalCellDrop(alternatives, cellDrop);
            }
            UiScrollPane.Draw(list, ref addedScroll, Mathf.Max(list.height, alternatives.Count * (UiCard.RowHeight(false) + UiSpacing.Pad) + UiSpacing.Pad), addedScrollOwner, delegate(Rect view)
            {
                UiRows rows = new UiRows(view, UiCard.RowHeight(false), UiSpacing.Pad);
                for (int i = 0; i < alternatives.Count; i++)
                {
                    CellAlternative alternative = alternatives[i];
                    Rect row = rows.Next();
                        BlockWindowDragOver(row);
                    string sub = DefLabel(alternative.DefName);
                    if (Mouse.IsOver(row))
                    {
                        previewDefName = alternative.DefName;
                        metadataState.HoverDefName = alternative.DefName;
                        if (catalog.Footprints.TryGetValue(alternative.DefName, out ApparelFootprint? footprint))
                        {
                            previewCells = new HashSet<ApparelSlotKey>(footprint.AllCells);
                        }
                    }

                    if (Event.current.type == EventType.MouseDown && Event.current.button == 1 && Mouse.IsOver(row))
                    {
                        if (catalog.Footprints.TryGetValue(alternative.DefName, out ApparelFootprint? footprint))
                        {
                            EquipmentSetEditing.RemoveByFootprint(set, alternative.DefName, footprint);
                        }
                        else
                        {
                            foreach (CellRule rule in rules)
                            {
                                rule.Alternatives.RemoveAll(value =>
                                    string.Equals(value.DefName, alternative.DefName, StringComparison.Ordinal));
                                EquipmentSetEditing.NormalizePriorities(rule);
                            }
                        }
                        dirty = true;
                        Event.current.Use();
                        break;
                    }

                    if (Event.current.type == EventType.MouseDown && Event.current.button == 0
                        && Event.current.clickCount >= 2 && Mouse.IsOver(row))
                    {
                        if (catalog.Footprints.TryGetValue(alternative.DefName, out ApparelFootprint? doubleFootprint))
                        {
                            EquipmentSetEditing.RemoveByFootprint(set, alternative.DefName, doubleFootprint);
                            dirty = true;
                            Event.current.Use();
                            break;
                        }
                    }

                    if (Event.current.type == EventType.MouseDown && Event.current.button == 0
                        && Mouse.IsOver(row) && !addedLocalCellDrag.IsAny)
                    {
                        addedLocalCellDrag.Begin(i, alternative.DefName, Event.current.mousePosition);
                        metadataState.SelectedDefName = alternative.DefName;
                    }
                    else if (addedLocalCellDrag.IsAny && Mouse.IsOver(row))
                    {
                        addedLocalCellDrag.Hover(new UiDragTarget(i, alternative.DefName,
                                UiDragGhost.IsBefore(row, UiDragAxis.Horizontal,
                                    Event.current.mousePosition)),
                            Event.current.mousePosition);
                    }

                    bool target = addedLocalCellDrag.IsTarget(i);
                    if (DrawLocalRow(row, alternative.DefName, sub,
                        Mouse.IsOver(row) && !addedLocalCellDrag.Active
                        ? BuildApparelTooltip(alternative.DefName, null, alternatives.Count, 0, true) : null,
                        Mouse.IsOver(row) || target, target, true, true,
                        LocalAlternativeColor(rules[0], alternative.DefName),
                        LocalPrimaryDef(rules[0], alternative.DefName)) && !addedLocalCellDrag.Active)
                    {
                        metadataState.SelectedDefName = alternative.DefName;
                    }
                    if (target)
                    {
                        UiDragGhost.DrawDestination(row, UiDragAxis.Horizontal,
                            addedLocalCellDrag.TargetBefore,
                            UiDragGhost.DestinationBodyEnabled);
                    }
                }
            }, true, Mathf.Max(list.width, 240f), false, addedLocalCellDrag.IsAny);
            if (addedLocalCellDrag.Active && addedLocalCellDrag.SourceIndex >= 0
                && addedLocalCellDrag.SourceIndex < alternatives.Count)
            {
                string sourceDef = alternatives[addedLocalCellDrag.SourceIndex].DefName;
                UiDragGhost.DrawFloating(ApparelIconResolver.IconOf(sourceDef),
                    DefLabel(sourceDef), Event.current.mousePosition);
            }
        }
        private void ApplyAddedLocalGroupHeaderDrop(List<CellRule> visible,
            UiDragResult result)
        {
            int sourceIndex = result.SourceIndex;
            int targetIndex = result.TargetIndex;
            if (set == null || sourceIndex < 0 || targetIndex < 0
                || sourceIndex >= visible.Count || targetIndex >= visible.Count)
            {
                return;
            }
            EquipmentEntry? sourceEntry = set.ExecutionOrder.FirstOrDefault(value =>
                value != null && value.Key == result.SourceKey);
            EquipmentEntry? targetEntry = set.ExecutionOrder.FirstOrDefault(value =>
                value != null && value.Key == result.TargetKey);
            if (sourceEntry == null || targetEntry == null)
            {
                return;
            }
            int sourceExec = set.ExecutionOrder.IndexOf(sourceEntry);
            int targetExec = set.ExecutionOrder.IndexOf(targetEntry);
            if (sourceExec < 0 || targetExec < 0)
            {
                return;
            }
            int index = EquipmentInventoryViewRules.MoveTargetIndex(sourceExec, targetExec,
                result.Before, set.ExecutionOrder.Count);
            if (index < 0)
            {
                return;
            }
            if (EquipmentSetEditing.MoveExecutionEntry(set, sourceEntry.Key, index))
            {
                dirty = true;
            }
        }
        private void ApplyAddedLocalGroupDrop(List<CellRule> visible,
            List<List<CellAlternative>> items, ApparelSlotKey cell,
            UiDragResult result)
        {
            int sourceIndex = result.SourceIndex;
            int targetIndex = result.TargetIndex;
            if (sourceIndex < 0 || targetIndex < 0)
            {
                return;
            }
            CellRule? rule = visible.FirstOrDefault(value => value.Cell == cell);
            if (rule == null || string.IsNullOrEmpty(result.SourceKey)
                || string.IsNullOrEmpty(result.TargetKey))
            {
                return;
            }
            int separator = result.SourceKey.IndexOf("::", StringComparison.Ordinal);
            string sourceDef = separator >= 0 ? result.SourceKey.Substring(separator + 2) : result.SourceKey;
            int targetSeparator = result.TargetKey.IndexOf("::", StringComparison.Ordinal);
            string targetDef = targetSeparator >= 0 ? result.TargetKey.Substring(targetSeparator + 2) : result.TargetKey;
            int targetAlt = rule.Alternatives
                .OrderBy(value => value.Priority)
                .ToList()
                .FindIndex(value => string.Equals(value.DefName, targetDef,
                    StringComparison.Ordinal));
            if (targetAlt < 0)
            {
                return;
            }
            int sourceAlt = rule.Alternatives
                .OrderBy(value => value.Priority)
                .ToList()
                .FindIndex(value => string.Equals(value.DefName, sourceDef,
                    StringComparison.Ordinal));
            int index = EquipmentInventoryViewRules.MoveTargetIndex(sourceAlt, targetAlt,
                result.Before, rule.Alternatives.Count);
            bool moved = index >= 0
                && EquipmentSetEditing.MoveAlternative(rule, sourceDef, index);
            if (moved) dirty = true;
            OrderedWorkMod.DebugLog("[OrderedWork][RowDrag:group] apply moved=" + moved
                + " index=" + index + " source=" + sourceDef + " target=" + targetDef, OrderedWorkLogCategory.Equipment);
        }
        private void ApplyAddedLocalWeaponDrop(List<string> alternatives,
            UiDragResult result)
        {
            int sourceIndex = result.SourceIndex;
            int targetIndex = result.TargetIndex;
            if (sourceIndex < 0 || targetIndex < 0
                || sourceIndex >= alternatives.Count || targetIndex >= alternatives.Count)
            {
                return;
            }
            sourceIndex = alternatives.FindIndex(value =>
                string.Equals(value, result.SourceKey, StringComparison.Ordinal));
            targetIndex = alternatives.FindIndex(value =>
                string.Equals(value, result.TargetKey, StringComparison.Ordinal));
            if (sourceIndex < 0 || targetIndex < 0)
            {
                return;
            }
            int index = EquipmentInventoryViewRules.MoveTargetIndex(sourceIndex, targetIndex,
                result.Before, alternatives.Count);
            if (index < 0)
            {
                return;
            }
            bool moved = EquipmentSetEditing.MoveGroupAlternative(HandGroup(),
                alternatives[sourceIndex], index);
            if (moved) dirty = true;
            OrderedWorkMod.DebugLog("[OrderedWork][RowDrag:weapon] apply moved=" + moved, OrderedWorkLogCategory.Equipment);
        }
        private void ApplyAddedLocalCellDrop(List<CellAlternative> alternatives,
            UiDragResult result)
        {
            int sourceIndex = result.SourceIndex;
            int targetIndex = result.TargetIndex;
            if (sourceIndex < 0 || targetIndex < 0
                || sourceIndex >= alternatives.Count || targetIndex >= alternatives.Count)
            {
                return;
            }
            sourceIndex = alternatives.FindIndex(value =>
                string.Equals(value.DefName, result.SourceKey, StringComparison.Ordinal));
            targetIndex = alternatives.FindIndex(value =>
                string.Equals(value.DefName, result.TargetKey, StringComparison.Ordinal));
            if (sourceIndex < 0 || targetIndex < 0)
            {
                return;
            }
            int index = EquipmentInventoryViewRules.MoveTargetIndex(sourceIndex, targetIndex,
                result.Before, alternatives.Count);
            if (index < 0)
            {
                return;
            }
            MoveAlternativeInSelection(alternatives[sourceIndex].DefName, index);
        }
        private void MoveAlternativeInSelection(string defName, int targetIndex)
        {
            bool changed = false;
            foreach (CellRule rule in SelectedRules())
            {
                changed |= EquipmentSetEditing.MoveAlternative(rule, defName, targetIndex);
            }
            if (changed)
            {
                dirty = true;
            }
        }
        private List<CellRule> SelectedRules()
        {
            if (set == null)
            {
                return new List<CellRule>();
            }
            return set.Cells.Where(rule => selectedCells.Contains(rule.Cell)).ToList();
        }
        private void DrawAddedLocalGrouped(Rect list, List<CellRule> rules)
        {
            if (set == null)
            {
                return;
            }
            bool useGap = OrderedWorkMod.Settings?.equipmentApparelDragGap ?? true;
            string term = (addedSearch ?? "").Trim();
            List<CellRule> visible = new List<CellRule>();
            List<List<CellAlternative>> items = new List<List<CellAlternative>>();
            float contentHeight = UiSpacing.Pad;
            List<CellRule> orderedRules = rules
                .OrderBy(rule => ExecutionIndex(rule.Cell) < 0 ? int.MaxValue : ExecutionIndex(rule.Cell))
                .ThenBy(rule => rule.Cell.BodyPartGroupDefName, StringComparer.Ordinal)
                .ThenBy(rule => rule.Cell.ApparelLayerDefName, StringComparer.Ordinal)
                .ToList();
            foreach (CellRule rule in orderedRules)
            {
                string cellName = RowLabel(rule.Cell.BodyPartGroupDefName) + " · " + LayerLabel(rule.Cell.ApparelLayerDefName);
                List<CellAlternative> alternatives = rule.Alternatives
                    .OrderBy(value => value.Priority)
                    .Where(value => string.IsNullOrEmpty(term)
                        || cellName.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0
                        || value.DefName.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0
                        || DefLabel(value.DefName).IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0)
                    .ToList();
                if (alternatives.Count == 0)
                {
                    continue;
                }
                visible.Add(rule);
                items.Add(alternatives);
                contentHeight += 22f + alternatives.Count * (UiCard.RowHeight(false) + UiSpacing.Pad);
            }

            if (visible.Count == 0)
            {
                Widgets.Label(list, T("OrderedWork.Equipment.Editor.NoAdded", "No alternatives added."));
                return;
            }
            if (Event.current.type == EventType.MouseUp
                && addedLocalGroupHeaderDrag.TryComplete(out UiDragResult headerDrop))
            {
                ApplyAddedLocalGroupHeaderDrop(visible, headerDrop);
            }
            if (Event.current.type == EventType.MouseUp
                && addedLocalGroupCell != null
                && addedLocalGroupDrag.TryComplete(out UiDragResult groupDrop))
            {
                ApplyAddedLocalGroupDrop(visible, items, addedLocalGroupCell.Value, groupDrop);
                addedLocalGroupCell = null;
            }

            UiScrollPane.Draw(list, ref addedScroll, contentHeight, addedScrollOwner, delegate(Rect view)
            {
                float y = UiSpacing.Micro;
                for (int r = 0; r < visible.Count; r++)
                {
                    CellRule rule = visible[r];
                    int order = ExecutionOrderNumber(rule.Cell);
                    string cellName = (order > 0 ? "#" + order + "  " : "")
                        + RowLabel(rule.Cell.BodyPartGroupDefName) + " · " + LayerLabel(rule.Cell.ApparelLayerDefName);
                    Rect header = new Rect(0f, y, view.width, 20f);
                    BlockWindowDragOver(header);
                    Widgets.Label(header, cellName);
                    EquipmentEntry? entry = set.ExecutionOrder.FirstOrDefault(value =>
                        value != null && value.Kind == EquipmentEntryKind.ApparelCell && value.Cell == rule.Cell);
                    if (entry != null)
                    {
                        if (Event.current.type == EventType.MouseDown && Event.current.button == 0
                            && Mouse.IsOver(header) && !addedLocalGroupHeaderDrag.IsAny)
                        {
                            addedLocalGroupHeaderDrag.Begin(r, entry.Key, Event.current.mousePosition);
                        }
                        else if (addedLocalGroupHeaderDrag.IsAny && Mouse.IsOver(header)
                            && r != addedLocalGroupHeaderDrag.SourceIndex)
                        {
                            addedLocalGroupHeaderDrag.Hover(new UiDragTarget(r, entry.Key,
                                    GroupTargetBefore(header, addedLocalGroupHeaderDrag, r)),
                                Event.current.mousePosition);
                        }
                        if (addedLocalGroupHeaderDrag.IsTarget(r))
                        {
                            UiDragGhost.DrawDestination(header, UiDragAxis.Horizontal,
                                addedLocalGroupHeaderDrag.TargetBefore, useGap);
                        }
                    }
                    if (Widgets.ButtonInvisible(header))
                    {
                        SelectTabForCell(rule.Cell);
                        metadataState.SelectedDefName = rule.Alternatives.FirstOrDefault()?.DefName;
                    }
                    y += 22f;
                    foreach (CellAlternative alternative in items[r])
                    {
                        int itemIndex = items[r].IndexOf(alternative);
                        Rect row = new Rect(0f, y, view.width, 30f);
                        bool hovered = Mouse.IsOver(row);
                        if (hovered)
                        {
                            metadataState.HoverDefName = alternative.DefName;
                            if (catalog.Footprints.TryGetValue(alternative.DefName, out ApparelFootprint? hoverFootprint))
                            {
                                previewDefName = alternative.DefName;
                                previewCells = new HashSet<ApparelSlotKey>(hoverFootprint.AllCells);
                            }
                        }

                        if (Event.current.type == EventType.MouseDown && Event.current.button == 0
                            && Mouse.IsOver(row) && !addedLocalGroupDrag.IsAny)
                        {
                            addedLocalGroupCell = rule.Cell;
                            addedLocalGroupDrag.Begin(itemIndex,
                                GroupedDragKey(rule.Cell, alternative.DefName),
                                Event.current.mousePosition);
                            metadataState.SelectedDefName = alternative.DefName;
                            SelectTabForCell(rule.Cell);
                        }
                        else if (addedLocalGroupDrag.IsAny
                            && addedLocalGroupCell == rule.Cell && Mouse.IsOver(row)
                            && itemIndex != addedLocalGroupDrag.SourceIndex)
                        {
                            addedLocalGroupDrag.Hover(new UiDragTarget(itemIndex,
                                    GroupedDragKey(rule.Cell, alternative.DefName),
                                    GroupTargetBefore(row, addedLocalGroupDrag, itemIndex)),
                                Event.current.mousePosition);
                        }

                        bool target = addedLocalGroupCell == rule.Cell
                            && addedLocalGroupDrag.IsTarget(itemIndex);
                        DrawLocalRow(row, alternative.DefName, DefLabel(alternative.DefName),
                            hovered && !addedLocalGroupDrag.Active
                            ? BuildApparelTooltip(alternative.DefName, null, 0, 0, true) : null,
                            hovered || target, target, false, false,
                            LocalAlternativeColor(rule, alternative.DefName),
                            LocalPrimaryDef(rule, alternative.DefName));
                        if (target)
                        {
                            UiDragGhost.DrawDestination(row, UiDragAxis.Horizontal,
                                addedLocalGroupDrag.TargetBefore, useGap);
                        }
                        y += 32f;
                    }
                }
            }, true, Mathf.Max(list.width, 260f), false,
                addedLocalGroupDrag.IsAny || addedLocalGroupHeaderDrag.IsAny);
            if (addedLocalGroupHeaderDrag.Active
                && addedLocalGroupHeaderDrag.SourceIndex >= 0
                && addedLocalGroupHeaderDrag.SourceIndex < visible.Count)
            {
                CellRule headerRule = visible[addedLocalGroupHeaderDrag.SourceIndex];
                EquipmentEntry? headerEntry = set?.ExecutionOrder.FirstOrDefault(value =>
                    value != null && value.Kind == EquipmentEntryKind.ApparelCell
                    && value.Cell == headerRule.Cell);
                if (headerEntry != null)
                {
                    UiDragGhost.DrawFloating(EntryIcon(headerEntry),
                        EntryLabel(headerEntry), Event.current.mousePosition);
                }
            }
            else if (addedLocalGroupDrag.Active
                && addedLocalGroupDrag.SourceKey != null)
            {
                string sourceKey = addedLocalGroupDrag.SourceKey;
                int separator = sourceKey.IndexOf("::", StringComparison.Ordinal);
                string sourceDef = separator >= 0 ? sourceKey.Substring(separator + 2) : sourceKey;
                UiDragGhost.DrawFloating(ApparelIconResolver.IconOf(sourceDef),
                    DefLabel(sourceDef), Event.current.mousePosition);
            }
        }
    }
}