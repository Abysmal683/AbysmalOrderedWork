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
        private void DrawAddedLocalGrouped(Rect list, List<CellRule> rules)
        {
            if (set == null)
            {
                return;
            }
            bool bodyMode = UiDragGhost.DestinationBodyEnabled;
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
                contentHeight += UiSpacing.SectionBodyOffset + alternatives.Count * (UiCard.RowHeight(false) + UiSpacing.Pad);
            }

            if (visible.Count == 0)
            {
                Widgets.Label(list, T("AbysmalOrderedWork.Equipment.Editor.NoAdded", "No alternatives added."));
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

            int headerGapIndex = UiDragGhost.GapIndex(addedLocalGroupHeaderDrag, bodyMode);
            int headerSourceIndex = addedLocalGroupHeaderDrag.SourceIndex;
            bool headerLift = headerGapIndex >= 0 && headerSourceIndex >= 0
                && headerSourceIndex < visible.Count;
            int visibleHeaderGap = UiDragGap.VisibleGapIndex(headerGapIndex, headerSourceIndex);
            int visibleHeaderCount = visible.Count - (headerLift ? 1 : 0);
            int itemGapIndex = addedLocalGroupCell != null
                ? UiDragGhost.GapIndex(addedLocalGroupDrag, bodyMode) : UiDragGap.NoGap;
            int itemGroupIndex = addedLocalGroupCell != null
                ? visible.FindIndex(rule => rule.Cell == addedLocalGroupCell.Value) : -1;
            int itemGroupCount = itemGroupIndex >= 0 ? items[itemGroupIndex].Count : 0;
            bool itemLift = itemGapIndex >= 0 && addedLocalGroupDrag.SourceIndex >= 0
                && addedLocalGroupDrag.SourceIndex < itemGroupCount;
            if (headerGapIndex >= 0 && !headerLift)
            {
                contentHeight += UiSpacing.SectionBodyOffset;
            }
            if (headerLift)
            {
                contentHeight -= items[headerSourceIndex].Count * 32f;
            }
            if (itemGapIndex >= 0 && !itemLift)
            {
                contentHeight += 32f;
            }
            Texture2D? headerGapIcon = null;
            string headerGapLabel = "";
            if (headerGapIndex >= 0)
            {
                EquipmentEntry? headerGapEntry = ResolveExecutionEntry(
                    addedLocalGroupHeaderDrag.SourceKey);
                if (headerGapEntry != null)
                {
                    headerGapIcon = EntryIcon(headerGapEntry);
                    headerGapLabel = EntryLabel(headerGapEntry);
                }
            }
            Texture2D? itemGapIcon = null;
            string itemGapLabel = "";
            if (itemGapIndex >= 0 && addedLocalGroupDrag.SourceKey != null)
            {
                string itemGapDef = GroupedDragDef(addedLocalGroupDrag.SourceKey);
                itemGapIcon = ApparelIconResolver.IconOf(itemGapDef);
                itemGapLabel = DefLabel(itemGapDef);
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
                    bool headerHidden = UiDragGap.Hidden(r, headerSourceIndex, headerGapIndex);
                    if (headerHidden)
                    {
                        continue;
                    }
                    int visibleHeaderIndex = UiDragGap.VisibleIndex(r, headerSourceIndex, headerGapIndex);
                    if (headerGapIndex >= 0 && visibleHeaderIndex == visibleHeaderGap)
                    {
                        UiDragGhost.DrawDestination(new Rect(0f, y, view.width, UiSpacing.CompactRowHeight),
                            UiDragAxis.Horizontal, true, true, headerGapIcon, headerGapLabel);
                        y += UiSpacing.SectionBodyOffset;
                    }
                    {
                        Rect header = new Rect(0f, y, view.width, UiSpacing.CompactRowHeight);
                        BlockWindowDragOver(header);
                        Widgets.Label(header, cellName);
                        EquipmentEntry? entry = GroupHeaderEntry(rule);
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
                            if (addedLocalGroupHeaderDrag.IsTarget(r) && !bodyMode)
                            {
                                UiDragGhost.DrawDestination(header, UiDragAxis.Horizontal,
                                    addedLocalGroupHeaderDrag.TargetBefore, false);
                            }
                        }
                        if (Widgets.ButtonInvisible(header))
                        {
                            SelectTabForCell(rule.Cell);
                            metadataState.SelectedDefName = rule.Alternatives.FirstOrDefault()?.DefName;
                        }
                        y += UiSpacing.SectionBodyOffset;
                    }
                    int itemGap = addedLocalGroupCell == rule.Cell
                        ? itemGapIndex : UiDragGap.NoGap;
                    List<CellAlternative> groupItems = items[r];
                    int itemSource = addedLocalGroupDrag.SourceIndex;
                    bool liftItems = itemGap >= 0 && itemSource >= 0
                        && itemSource < groupItems.Count;
                    int visibleItemGap = UiDragGap.VisibleGapIndex(itemGap, itemSource);
                    int visibleItemCount = groupItems.Count - (liftItems ? 1 : 0);
                    for (int itemIndex = 0; itemIndex < groupItems.Count; itemIndex++)
                    {
                        if (UiDragGap.Hidden(itemIndex, itemSource, itemGap))
                        {
                            continue;
                        }
                        CellAlternative alternative = groupItems[itemIndex];
                        int visibleItemIndex = UiDragGap.VisibleIndex(itemIndex, itemSource, itemGap);
                        if (itemGap >= 0 && visibleItemIndex == visibleItemGap)
                        {
                            UiDragGhost.DrawDestination(new Rect(0f, y, view.width, 30f),
                                UiDragAxis.Horizontal, true, true, itemGapIcon, itemGapLabel);
                            y += 32f;
                        }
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
                        bool targetHighlight = target && !bodyMode;
                        DrawLocalRow(row, alternative.DefName, DefLabel(alternative.DefName),
                            hovered && !addedLocalGroupDrag.Active
                            ? BuildApparelTooltip(alternative.DefName, null, 0, 0, true) : null,
                            hovered || targetHighlight, targetHighlight, false, false,
                            LocalAlternativeColor(rule, alternative.DefName),
                            LocalPrimaryDef(rule, alternative.DefName));
                        if (targetHighlight)
                        {
                            UiDragGhost.DrawDestination(row, UiDragAxis.Horizontal,
                                addedLocalGroupDrag.TargetBefore, false);
                        }
                        y += 32f;
                    }
                    if (itemGap >= 0 && visibleItemGap == visibleItemCount)
                    {
                        UiDragGhost.DrawDestination(new Rect(0f, y, view.width, 30f),
                            UiDragAxis.Horizontal, true, true, itemGapIcon, itemGapLabel);
                        y += 32f;
                    }
                }
                if (headerGapIndex >= 0 && visibleHeaderGap == visibleHeaderCount)
                {
                    UiDragGhost.DrawDestination(new Rect(0f, y, view.width, UiSpacing.CompactRowHeight),
                        UiDragAxis.Horizontal, true, true, headerGapIcon, headerGapLabel);
                }
            }, true, Mathf.Max(list.width, 260f),
                addedLocalGroupDrag.IsAny || addedLocalGroupHeaderDrag.IsAny);
            string? headerSourceKey = addedLocalGroupHeaderDrag.SourceKey;
            if (addedLocalGroupHeaderDrag.Active && !string.IsNullOrEmpty(headerSourceKey))
            {
                EquipmentEntry? headerEntry = ResolveExecutionEntry(headerSourceKey);
                if (headerEntry != null)
                {
                    UiDragGhost.DrawFloating(EntryIcon(headerEntry),
                        EntryLabel(headerEntry), Event.current.mousePosition,
                        new Vector2(0f, UiCard.RowHeight(true)),
                        delegate(Rect card) { DrawGlobalEntryPreview(card, headerSourceKey); });
                }
            }
            else if (addedLocalGroupDrag.Active
                && addedLocalGroupDrag.SourceKey != null)
            {
                string sourceDef = GroupedDragDef(addedLocalGroupDrag.SourceKey);
                ApparelSlotKey? sourceCell = addedLocalGroupCell;
                UiDragGhost.DrawFloating(ApparelIconResolver.IconOf(sourceDef),
                    DefLabel(sourceDef), Event.current.mousePosition,
                    new Vector2(0f, UiCard.RowHeight(false)),
                    delegate(Rect card)
                    {
                        CellRule? liveRule = sourceCell.HasValue
                            ? SelectedRules().FirstOrDefault(rule => rule.Cell == sourceCell.Value)
                            : null;
                        DrawLocalRowPreview(card, sourceDef, liveRule, null, false);
                    });
            }
        }

        private EquipmentEntry? GroupHeaderEntry(CellRule rule)
        {
            return set?.ExecutionOrder.FirstOrDefault(value =>
                value != null && value.Kind == EquipmentEntryKind.ApparelCell
                && value.Cell == rule.Cell);
        }

        private static string GroupedDragDef(string sourceKey)
        {
            int separator = sourceKey.IndexOf("::", StringComparison.Ordinal);
            return separator >= 0 ? sourceKey.Substring(separator + 2) : sourceKey;
        }
    }
}
