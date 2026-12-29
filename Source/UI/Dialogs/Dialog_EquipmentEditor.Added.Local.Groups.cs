using System;
using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Services;
using AbysmalOrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI
{
    public sealed partial class Dialog_EquipmentEditor
    {
        private void DrawAddedLocal(Rect list)
        {
            PollEditorDragReleased();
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
                Widgets.Label(list, T("AbysmalOrderedWork.Equipment.Editor.SelectCell", "Select a cell."));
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
                Widgets.Label(list, T("AbysmalOrderedWork.Equipment.Editor.NoAdded", "No alternatives for this cell."));
                return;
            }

            if (Event.current.type == EventType.MouseUp
                && addedLocalCellDrag.TryComplete(out UiDragResult cellDrop))
            {
                ApplyAddedLocalCellDrop(alternatives, cellDrop);
            }
            string? cellSourceDef = addedLocalCellDrag.SourceKey;
            bool cellSourceLive = !string.IsNullOrEmpty(cellSourceDef)
                && alternatives.Any(value => string.Equals(value.DefName, cellSourceDef,
                    StringComparison.Ordinal));
            bool cellBodyMode = UiDragGhost.DestinationBodyEnabled;
            int cellSourceIndex = addedLocalCellDrag.SourceIndex;
            int cellGapIndex = UiDragGhost.GapIndex(addedLocalCellDrag, cellBodyMode);
            bool cellLift = cellGapIndex >= 0 && cellSourceIndex >= 0
                && cellSourceIndex < alternatives.Count;
            int cellVisibleGapIndex = UiDragGap.VisibleGapIndex(cellGapIndex, cellSourceIndex);
            int cellVisibleCount = alternatives.Count - (cellLift ? 1 : 0);
            Texture2D? cellGapIcon = null;
            string cellGapLabel = "";
            if (cellGapIndex >= 0 && cellSourceLive && cellSourceDef != null)
            {
                cellGapIcon = ApparelIconResolver.IconOf(cellSourceDef);
                cellGapLabel = DefLabel(cellSourceDef);
            }
            int cellSlots = UiDragGap.SlotCount(alternatives.Count, cellGapIndex, cellSourceIndex);
            UiScrollPane.Draw(list, ref addedScroll, Mathf.Max(list.height, cellSlots * (UiCard.RowHeight(false) + UiSpacing.Pad) + UiSpacing.Pad), addedScrollOwner, delegate(Rect view)
            {
                UiRows rows = new UiRows(view, UiCard.RowHeight(false), UiSpacing.Pad);
                for (int i = 0; i < alternatives.Count; i++)
                {
                    if (UiDragGap.Hidden(i, cellSourceIndex, cellGapIndex))
                    {
                        continue;
                    }
                    int visibleIndex = UiDragGap.VisibleIndex(i, cellSourceIndex, cellGapIndex);
                    if (cellGapIndex >= 0 && visibleIndex == cellVisibleGapIndex)
                    {
                        UiDragGhost.DrawDestination(rows.Next(), UiDragAxis.Horizontal,
                            true, true, cellGapIcon, cellGapLabel);
                    }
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
                    bool targetHighlight = target && !cellBodyMode;
                    if (DrawLocalRow(row, alternative.DefName, sub,
                        Mouse.IsOver(row) && !addedLocalCellDrag.Active
                        ? BuildApparelTooltip(alternative.DefName, null, alternatives.Count, 0, true) : null,
                        Mouse.IsOver(row) || targetHighlight, targetHighlight, true, true,
                        LocalAlternativeColor(rules[0], alternative.DefName),
                        LocalPrimaryDef(rules[0], alternative.DefName)) && !addedLocalCellDrag.Active)
                    {
                        metadataState.SelectedDefName = alternative.DefName;
                    }
                    if (targetHighlight)
                    {
                        UiDragGhost.DrawDestination(row, UiDragAxis.Horizontal,
                            addedLocalCellDrag.TargetBefore, false);
                    }
                }
                if (cellGapIndex >= 0 && cellVisibleGapIndex == cellVisibleCount)
                {
                    UiDragGhost.DrawDestination(rows.Next(), UiDragAxis.Horizontal,
                        true, true, cellGapIcon, cellGapLabel);
                }
            }, true, Mathf.Max(list.width, 240f), addedLocalCellDrag.IsAny);
            if (addedLocalCellDrag.Active && cellSourceLive)
            {
                string sourceDef = cellSourceDef!;
                UiDragGhost.DrawFloating(ApparelIconResolver.IconOf(sourceDef),
                    DefLabel(sourceDef), Event.current.mousePosition,
                    new Vector2(0f, UiCard.RowHeight(false)),
                    delegate(Rect card)
                    {
                        CellRule? liveRule = SelectedRules().FirstOrDefault(rule =>
                            rule.Alternatives.Any(alternative => string.Equals(
                                alternative.DefName, sourceDef, StringComparison.Ordinal)));
                        DrawLocalRowPreview(card, sourceDef, liveRule, null, true);
                    });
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
            AbysmalOrderedWorkMod.DebugLog("[AbysmalOrderedWork][RowDrag:group] apply moved=" + moved
                + " index=" + index + " source=" + sourceDef + " target=" + targetDef, AbysmalOrderedWorkLogCategory.Equipment);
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
            AbysmalOrderedWorkMod.DebugLog("[AbysmalOrderedWork][RowDrag:weapon] apply moved=" + moved, AbysmalOrderedWorkLogCategory.Equipment);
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
    }
}
