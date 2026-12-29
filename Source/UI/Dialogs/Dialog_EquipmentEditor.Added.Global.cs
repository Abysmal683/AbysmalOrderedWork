using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using AbysmalOrderedWork.Config;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Localization;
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
        private bool addedGlobalDropHandled;
        private const int CounterMaxDisplay = 999;
        private const float GlobalClickSlop = 6f;
        private string? addedGlobalClickKey;
        private Vector2 addedGlobalClickMouse;

        private void DrawAddedGlobal(Rect list)
        {
            PollEditorDragReleased();
            if (set == null || set.ExecutionOrder.Count == 0)
            {
                Widgets.Label(list, T("AbysmalOrderedWork.Equipment.Editor.NoAdded", "No alternatives added."));
                return;
            }

            string term = (addedSearch ?? "").Trim();
            List<EquipmentEntry> entries = set.ExecutionOrder
                .Where(entry => entry != null && IsVisibleGlobalEntry(entry, term))
                .ToList();
            if (entries.Count == 0)
            {
                Widgets.Label(list, T("AbysmalOrderedWork.Equipment.Editor.NoAdded", "No alternatives added."));
                return;
            }

            addedGlobalDropHandled = false;
            if (Event.current.type == EventType.MouseUp
                && addedGlobalDrag.TryComplete(out UiDragResult globalDrop))
            {
                addedGlobalDropHandled = true;
                ApplyAddedGlobalDrop(entries, globalDrop);
                addedGlobalClickKey = null;
            }
            float rowHeight = UiCard.RowHeight(true);
            bool bodyMode = UiDragGhost.DestinationBodyEnabled;
            int sourceIndex = addedGlobalDrag.SourceIndex;
            int gapIndex = UiDragGhost.GapIndex(addedGlobalDrag, bodyMode);
            bool lift = gapIndex >= 0 && sourceIndex >= 0 && sourceIndex < entries.Count;
            int visibleGapIndex = UiDragGap.VisibleGapIndex(gapIndex, sourceIndex);
            int visibleCount = entries.Count - (lift ? 1 : 0);
            EquipmentEntry? globalSourceEntry = FindGlobalEntry(entries, addedGlobalDrag.SourceKey);
            Texture2D? gapIcon = null;
            string gapLabel = "";
            if (gapIndex >= 0 && globalSourceEntry != null)
            {
                gapIcon = EntryIcon(globalSourceEntry);
                gapLabel = EntryLabel(globalSourceEntry);
            }
            int slots = UiDragGap.SlotCount(entries.Count, gapIndex, sourceIndex);
            UiScrollPane.Draw(list, ref addedScroll,
                Mathf.Max(list.height, slots * (rowHeight + UiSpacing.Pad) + UiSpacing.Pad), addedScrollOwner,
                delegate(Rect view)
                {
                    if (addedGlobalClickKey != null && Event.current.type == EventType.MouseDrag
                        && Vector2.Distance(Event.current.mousePosition, addedGlobalClickMouse) > GlobalClickSlop)
                    {
                        addedGlobalClickKey = null;
                    }
                    UiRows rows = new UiRows(view, rowHeight, UiSpacing.Pad);
                    for (int i = 0; i < entries.Count; i++)
                    {
                        if (UiDragGap.Hidden(i, sourceIndex, gapIndex))
                        {
                            continue;
                        }
                        int visibleIndex = UiDragGap.VisibleIndex(i, sourceIndex, gapIndex);
                        if (gapIndex >= 0 && visibleIndex == visibleGapIndex)
                        {
                            UiDragGhost.DrawDestination(rows.Next(), UiDragAxis.Horizontal,
                                true, true, gapIcon, gapLabel);
                        }
                        EquipmentEntry entry = entries[i];
                        int order = set.ExecutionOrder.IndexOf(entry) + 1;
                        InventoryGroup? group = entry.Kind == EquipmentEntryKind.InventoryGroup
                            ? GroupOf(entry) : null;
                        bool selected = entry.Kind == EquipmentEntryKind.ApparelCell
                            ? selectedCells.Contains(entry.Cell)
                            : group != null && IsGroupSelected(group);
                        Rect row = rows.Next();
                        BlockWindowDragOver(row);
                        bool hovered = Mouse.IsOver(row);
                        if (hovered)
                        {
                            string? hoverDef = EntryPrimaryDef(entry);
                            metadataState.HoverDefName = hoverDef;
                            if (entry.Kind == EquipmentEntryKind.ApparelCell
                                && !string.IsNullOrWhiteSpace(hoverDef)
                                && catalog.Footprints.TryGetValue(hoverDef!, out ApparelFootprint? hoverFootprint))
                            {
                                previewDefName = hoverDef;
                                previewCells = new HashSet<ApparelSlotKey>(hoverFootprint.AllCells);
                            }
                        }
                        bool source = addedGlobalDrag.IsSource(i);
                        bool target = addedGlobalDrag.IsTarget(i);
                        // Body mode marks the destination with the opened gap only,
                        // so the target row keeps a clean border and no markers.
                        bool targetHighlight = target && !bodyMode;
                        Color? state = source || targetHighlight
                            ? UiColors.SelectionGreen
                            : (group?.EquipInHand == true
                                ? (Color?)UiColors.PrimaryState
                                : (entry.Kind == EquipmentEntryKind.ApparelCell
                                    ? CellStateColor(entry.Cell) : null));

                        Rect counterMinus = default(Rect);
                        Rect counterValue = default(Rect);
                        Rect counterPlus = default(Rect);
                        bool overCounter = false;
                        if (group != null)
                        {
                            // R18 S5: the alternatives badge moves into the sublabel
                            // ("#N · AN · Inventory"); the quantity lives only in the
                            // middle counter between - and +.
                            float controlsX = row.xMax - 82f;
                            counterMinus = new Rect(controlsX, row.yMax - 23f, 20f, 18f);
                            counterValue = new Rect(counterMinus.xMax + UiSpacing.Pad, row.yMax - 23f, 30f, 18f);
                            counterPlus = new Rect(counterValue.xMax + UiSpacing.Pad, row.yMax - 23f, 20f, 18f);
                            overCounter = Mouse.IsOver(counterMinus) || Mouse.IsOver(counterPlus);
                        }

                        if (Event.current.type == EventType.MouseDown && Event.current.button == 1
                            && Mouse.IsOver(row))
                        {
                            if (entry.Kind == EquipmentEntryKind.ApparelCell)
                            {
                                CellRule? removeRule = set.Cells.FirstOrDefault(value => value.Cell == entry.Cell);
                                if (removeRule != null)
                                {
                                    ConfirmRemoveCell(removeRule);
                                }
                            }
                            else
                            {
                                ConfirmRemoveInventory(entry.GroupId);
                            }
                            Event.current.Use();
                            return;
                        }

                        if (Event.current.type == EventType.MouseDown && Event.current.button == 0
                            && Mouse.IsOver(row) && !overCounter && !addedGlobalDrag.IsAny)
                        {
                            addedGlobalDrag.Begin(i, entry.Key, Event.current.mousePosition);
                            if (group != null)
                            {
                                addedGlobalClickKey = entry.Key;
                                addedGlobalClickMouse = Event.current.mousePosition;
                            }
                        }
                        else if (addedGlobalDrag.IsAny && Mouse.IsOver(row))
                        {
                            addedGlobalDrag.Hover(new UiDragTarget(i, entry.Key,
                                    UiDragGhost.IsBefore(row, UiDragAxis.Horizontal,
                                        Event.current.mousePosition)),
                                Event.current.mousePosition);
                        }

                        string label = EntryLabel(entry);
                        string sub = EntrySubLabel(entry, order);
                        bool cardClicked;
                        if (group == null)
                        {
                            cardClicked = UiCard.Draw(row, label, sub, selected,
                                EntryIcon(entry),
                                hovered && !addedGlobalDrag.Active ? EntryTooltip(entry) : null,
                                state);
                        }
                        else
                        {
                            // The group row owns child counter buttons, so the card
                            // cannot consume the pointer (UiCard contract).
                            UiCard.Draw(row, label, sub, selected,
                                EntryIcon(entry),
                                hovered && !addedGlobalDrag.Active ? EntryTooltip(entry) : null,
                                state, null, false);
                            bool changed = DrawGlobalGroupCounter(counterMinus, counterValue,
                                counterPlus, group);
                            if (changed)
                            {
                                return;
                            }
                            cardClicked = Event.current.type == EventType.MouseUp
                                && Event.current.button == 0
                                && !overCounter && !addedGlobalDrag.IsAny && !addedGlobalDropHandled
                                && Mouse.IsOver(row)
                                && !string.IsNullOrEmpty(addedGlobalClickKey)
                                && string.Equals(addedGlobalClickKey, entry.Key, StringComparison.Ordinal)
                                && Vector2.Distance(Event.current.mousePosition, addedGlobalClickMouse)
                                    <= GlobalClickSlop;
                        }
                        if (cardClicked && !addedGlobalDrag.Active && !addedGlobalDropHandled)
                        {
                            addedGlobalClickKey = null;
                            EnterGlobalEntryContext(entry);
                            Event.current.Use();
                            return;
                        }
                        if (targetHighlight)
                        {
                            UiDragGhost.DrawDestination(row, UiDragAxis.Horizontal,
                                addedGlobalDrag.TargetBefore, false);
                        }
                        if (entry.Kind == EquipmentEntryKind.ApparelCell)
                        {
                            DrawGlobalCellBadges(row, entry, targetHighlight ? 24f : UiSpacing.Pad);
                        }

                        if (targetHighlight)
                        {
                            Color old = GUI.color;
                            GUI.color = UiColors.DisabledText;
                            Widgets.Label(new Rect(group != null ? row.xMax - 110f : row.xMax - UiSpacing.XLarge,
                                row.y + UiSpacing.Pad, UiSpacing.LargeGap, UiSpacing.CompactRowHeight), "≡");
                            GUI.color = old;
                        }
                    }
                    if (gapIndex >= 0 && visibleGapIndex == visibleCount)
                    {
                        UiDragGhost.DrawDestination(rows.Next(), UiDragAxis.Horizontal,
                            true, true, gapIcon, gapLabel);
                    }
                    if (Event.current.type == EventType.MouseUp)
                    {
                        addedGlobalClickKey = null;
                    }
                }, true, Mathf.Max(list.width, 240f), addedGlobalDrag.IsAny);
            if (addedGlobalDrag.Active && globalSourceEntry != null)
            {
                string sourceKey = addedGlobalDrag.SourceKey ?? globalSourceEntry.Key;
                EquipmentEntry liveSource = ResolveExecutionEntry(sourceKey) ?? globalSourceEntry;
                int sourceOrder = EquipmentGlobalPreviewResolution.OrderOf(set?.ExecutionOrder, sourceKey);
                UiDragGhost.DrawFloating(EntryIcon(liveSource),
                    EntryLabel(liveSource) + "\n" + GhostSubLabel(liveSource, sourceOrder),
                    Event.current.mousePosition, new Vector2(0f, rowHeight),
                    delegate(Rect card) { DrawGlobalEntryPreview(card, sourceKey); });
            }
        }

        private static EquipmentEntry? FindGlobalEntry(List<EquipmentEntry> entries, string? key)
        {
            if (entries == null || string.IsNullOrEmpty(key))
            {
                return null;
            }
            return entries.FirstOrDefault(value => value != null
                && string.Equals(value.Key, key, StringComparison.Ordinal));
        }

        private void DrawGlobalEntryPreview(Rect card, string? entryKey)
        {
            // R17 S4 / R18 S5: resolve the dragged entry and its 1-based position by
            // key from the live execution order every frame so the ghost priority (#N),
            // alternatives count, label and state stay live during the drag.
            List<EquipmentEntry>? order = set?.ExecutionOrder;
            EquipmentEntry? entry = EquipmentGlobalPreviewResolution.Resolve(order, entryKey);
            if (entry == null)
            {
                return;
            }
            int position = EquipmentGlobalPreviewResolution.OrderOf(order, entryKey);
            InventoryGroup? group = entry.Kind == EquipmentEntryKind.InventoryGroup
                ? GroupOf(entry) : null;
            bool selected = entry.Kind == EquipmentEntryKind.ApparelCell
                ? selectedCells.Contains(entry.Cell)
                : group != null && IsGroupSelected(group);
            Color? state = group?.EquipInHand == true
                ? (Color?)UiColors.PrimaryState
                : (entry.Kind == EquipmentEntryKind.ApparelCell
                    ? CellStateColor(entry.Cell) : null);
            UiCardPreview.Draw(card, EntryLabel(entry), GhostSubLabel(entry, position),
                EntryIcon(entry), state, selected);
            // R20 S2: the floating ghost keeps the alternatives indicator (AN) in
            // its sublabel ("#N · AN · location") and the quantity stays only in the
            // real row counter.
            if (entry.Kind == EquipmentEntryKind.ApparelCell)
            {
                DrawGlobalCellBadges(card, entry, UiSpacing.Pad);
            }
        }

        /// <summary>
        /// R20 S2: floating ghost sublabel. Inventory rows restore the alternatives
        /// indicator as text ("#N · AN · location") without a quantity value (that
        /// stays only in the real row counter); Clothes rows share their row sublabel.
        /// </summary>
        private string GhostSubLabel(EquipmentEntry entry, int order)
        {
            if (entry.Kind == EquipmentEntryKind.ApparelCell)
            {
                return EntrySubLabel(entry, order);
            }
            InventoryGroup? group = GroupOf(entry);
            return EquipmentGlobalPreviewResolution.GroupGhostSubLabel(order,
                AlternativeBadgeText(group),
                T("AbysmalOrderedWork.Equipment.Editor.InventoryLabel", "Inventory"));
        }

        private void DrawGlobalCellBadges(Rect row, EquipmentEntry entry, float rightPadding)
        {
            if (effectivePlan == null ||
                !effectivePlan.Cells.TryGetValue(entry.Cell, out EquipmentCellState? cellState) ||
                cellState == null)
            {
                return;
            }
            if (cellState.Kind == EquipmentCellStateKind.Alternative &&
                effectivePlan.ByCell.TryGetValue(entry.Cell, out EquipmentSelection? chosen) &&
                chosen != null)
            {
                CellRule? ruleRow = set?.Cells.FirstOrDefault(value => value.Cell == entry.Cell);
                CellAlternative? firstRow = ruleRow?.Alternatives
                    .OrderBy(value => value.Priority).FirstOrDefault();
                if (firstRow != null &&
                    !string.Equals(chosen.DefName, firstRow.DefName, StringComparison.Ordinal))
                {
                    DrawSubstituteBadge(row, chosen.DefName, rightPadding);
                }
            }
            else if (cellState.Kind == EquipmentCellStateKind.Interference)
            {
                DrawReservedBadge(row, cellState.DefName, rightPadding);
            }
        }

        private InventoryGroup? GroupOf(EquipmentEntry entry)
        {
            return FindInventoryGroup(entry.GroupId);
        }

        private string? EntryPrimaryDef(EquipmentEntry entry)
        {
            if (entry.Kind == EquipmentEntryKind.ApparelCell)
            {
                return set?.Cells.FirstOrDefault(value => value.Cell == entry.Cell)
                    ?.Alternatives.OrderBy(value => value.Priority).FirstOrDefault()?.DefName;
            }
            return GroupOf(entry)?.PrimaryDefName;
        }

        private bool IsVisibleGlobalEntry(EquipmentEntry entry, string term)
        {
            string text;
            if (entry.Kind == EquipmentEntryKind.ApparelCell)
            {
                CellRule? rule = set?.Cells.FirstOrDefault(value => value.Cell == entry.Cell);
                if (rule == null || rule.Alternatives.Count == 0)
                {
                    return false;
                }
                StringBuilder search = new StringBuilder();
                search.Append(RowLabel(entry.Cell.BodyPartGroupDefName)).Append(" · ")
                    .Append(LayerLabel(entry.Cell.ApparelLayerDefName));
                if (effectivePlan != null &&
                    effectivePlan.ByCell.TryGetValue(entry.Cell, out EquipmentSelection? selected) &&
                    selected != null &&
                    !string.IsNullOrWhiteSpace(selected.DefName))
                {
                    search.Append(' ').Append(selected.DefName).Append(' ').Append(DefLabel(selected.DefName));
                }
                foreach (CellAlternative alternative in rule.Alternatives)
                {
                    search.Append(' ').Append(alternative.DefName).Append(' ').Append(DefLabel(alternative.DefName));
                }
                text = search.ToString();
            }
            else
            {
                InventoryGroup? group = GroupOf(entry);
                if (group == null)
                {
                    return false;
                }
                StringBuilder search = new StringBuilder("inventory inventory group ");
                foreach (InventoryAlternative alternative in group.Alternatives)
                {
                    search.Append(' ').Append(alternative.DefName).Append(' ').Append(DefLabel(alternative.DefName));
                }
                text = search.ToString();
            }
            return string.IsNullOrEmpty(term) || text.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private string EntryLabel(EquipmentEntry entry)
        {
            if (entry.Kind == EquipmentEntryKind.ApparelCell)
            {
                CellRule? rule = set?.Cells.FirstOrDefault(value => value.Cell == entry.Cell);
                CellAlternative? primary = rule?.Alternatives.OrderBy(value => value.Priority).FirstOrDefault();
                return primary == null ? RowLabel(entry.Cell.BodyPartGroupDefName) : DefLabel(primary.DefName);
            }
            string? defName = GroupOf(entry)?.PrimaryDefName;
            return string.IsNullOrWhiteSpace(defName)
                ? T("AbysmalOrderedWork.Equipment.Editor.InventoryLabel", "Inventory")
                : DefLabel(defName);
        }

        private string EntrySubLabel(EquipmentEntry entry, int order)
        {
            if (entry.Kind == EquipmentEntryKind.ApparelCell)
            {
                CellRule? rule = set?.Cells.FirstOrDefault(value => value.Cell == entry.Cell);
                // R20 S1: Clothes Global rows use the same AN alternatives
                // indicator as inventory ("#N · AN · location").
                string location = RowLabel(entry.Cell.BodyPartGroupDefName) + " · "
                    + LayerLabel(entry.Cell.ApparelLayerDefName);
                return EquipmentGlobalPreviewResolution.CellSubLabel(order,
                    AlternativeBadgeText(rule?.Alternatives.Count ?? 0), location);
            }
            InventoryGroup? group = GroupOf(entry);
            // R20 S1: both inventory and Clothes Global rows read
            // "#N · AN · location"; quantities stay out of the sublabel.
            return EquipmentGlobalPreviewResolution.GroupSubLabel(order,
                AlternativeBadgeText(group),
                T("AbysmalOrderedWork.Equipment.Editor.InventoryLabel", "Inventory"));
        }

        /// <summary>
        /// Group quantity control shared by the inventory panel and the Local group view.
        /// Returns true when the count changed so the caller stops drawing the stale list.
        /// </summary>
        private static string CounterDisplayText(int count)
        {
            return count > CounterMaxDisplay ? CounterMaxDisplay + "+" : count.ToString();
        }

        private bool DrawGlobalGroupCounter(Rect minus, Rect value, Rect plus,
            InventoryGroup group)
        {
            // N32: restore the visible per-group count in both Global and Local
            // lists (shared counter control).
            DrawGlobalCountText(value, group);
            string tip = T("AbysmalOrderedWork.Equipment.QuantityStepTip",
                "Shift x10 · Ctrl x100 · Ctrl+Shift x1000.");
            string countTip = string.Format(T("AbysmalOrderedWork.Equipment.CounterCountTip", "Count: {0}"),
                group.Count);
            TooltipHandler.TipRegion(minus, tip);
            TooltipHandler.TipRegion(value, countTip);
            TooltipHandler.TipRegion(plus, tip);
            int step = UiQuantityStep.Current();
            if (Widgets.ButtonText(minus, "−"))
            {
                ChangeInventory(group, -step);
                return true;
            }
            if (Widgets.ButtonText(plus, "+"))
            {
                ChangeInventory(group, step);
                return true;
            }
            return false;
        }

        private static void DrawGlobalCountText(Rect value, InventoryGroup group)
        {
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleCenter;
            Color previous = GUI.color;
            GUI.color = UiColors.WarningText;
            Widgets.Label(value, CounterDisplayText(group.Count));
            GUI.color = previous;
            Text.Anchor = TextAnchor.UpperLeft;
            Text.Font = GameFont.Small;
        }

        private Texture2D? EntryIcon(EquipmentEntry entry)
        {
            if (entry.Kind == EquipmentEntryKind.ApparelCell)
            {
                CellRule? rule = set?.Cells.FirstOrDefault(value => value.Cell == entry.Cell);
                string? defName = rule?.Alternatives.OrderBy(value => value.Priority).FirstOrDefault()?.DefName;
                return ApparelIconResolver.IconOf(defName);
            }
            return ApparelIconResolver.IconOf(GroupOf(entry)?.PrimaryDefName);
        }

        private string? EntryTooltip(EquipmentEntry entry)
        {
            if (entry.Kind == EquipmentEntryKind.ApparelCell)
            {
                CellRule? rule = set?.Cells.FirstOrDefault(value => value.Cell == entry.Cell);
                CellAlternative? primary = rule?.Alternatives.OrderBy(value => value.Priority).FirstOrDefault();
                string? defName = primary?.DefName;
                if (defName == null)
                {
                    return T("AbysmalOrderedWork.Equipment.Editor.CellEmpty", "No apparel in this cell.");
                }
                string tooltip = BuildApparelTooltip(defName, RowLabel(entry.Cell.BodyPartGroupDefName) + " · "
                    + LayerLabel(entry.Cell.ApparelLayerDefName), rule?.Alternatives.Count ?? 0,
                    set?.ExecutionOrder.IndexOf(entry) + 1 ?? 0, true);
                if (effectivePlan != null &&
                    effectivePlan.ByCell.TryGetValue(entry.Cell, out EquipmentSelection? selected) &&
                    selected != null &&
                    !string.IsNullOrWhiteSpace(selected.DefName) &&
                    !string.Equals(selected.DefName, defName, StringComparison.Ordinal))
                {
                    tooltip += "\n" + T("AbysmalOrderedWork.Equipment.Editor.Substitute", "Substitute") + ": "
                        + DefLabel(selected.DefName);
                }
                if (effectivePlan != null &&
                    effectivePlan.Cells.TryGetValue(entry.Cell, out EquipmentCellState? cellState) &&
                    cellState != null &&
                    cellState.Kind == EquipmentCellStateKind.Interference &&
                    !string.IsNullOrWhiteSpace(cellState.DefName))
                {
                    tooltip += "\n" + T("AbysmalOrderedWork.Equipment.Editor.ReservedBy", "Reserved by") + ": "
                        + DefLabel(cellState.DefName);
                }
                return tooltip;
            }
            InventoryGroup? group = GroupOf(entry);
            string topDef = group?.PrimaryDefName ?? "";
            return BuildInventoryTooltip(topDef, group);
        }

        private void ConfirmRemoveInventory(string groupId)
        {
            if (set == null)
            {
                return;
            }
            InventoryGroup? group = FindInventoryGroup(groupId);
            if (group == null)
            {
                return;
            }
            Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
                T("AbysmalOrderedWork.Equipment.Editor.RemoveInventoryConfirm", "Remove this inventory item from the set?") + "\n" + DefLabel(group.PrimaryDefName),
                delegate
                {
                    RemoveInventoryGroup(group.Id);
                    if (metadataState.SelectedDefName != null
                        && group.Alternatives.All(alternative => alternative.DefName != metadataState.SelectedDefName))
                    {
                        metadataState.SelectedDefName = null;
                    }
                    dirty = true;
                },
                true,
                T("AbysmalOrderedWork.Equipment.Editor.RemoveInventoryTitle", "Remove inventory item")));
        }

        private void ApplyAddedGlobalDrop(List<EquipmentEntry> entries,
            UiDragResult result)
        {
            int sourceIndex = result.SourceIndex;
            int targetIndex = result.TargetIndex;
            if (set == null || sourceIndex < 0 || targetIndex < 0
                || sourceIndex >= entries.Count || targetIndex >= entries.Count)
            {
                return;
            }
            EquipmentEntry? sourceEntry = entries.FirstOrDefault(value =>
                value.Key == result.SourceKey) ?? entries[sourceIndex];
            EquipmentEntry? targetEntry = entries.FirstOrDefault(value =>
                value.Key == result.TargetKey) ?? entries[targetIndex];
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
            bool moved = EquipmentSetEditing.MoveExecutionGroup(set, sourceEntry.Key, index);
            if (!moved)
            {
                moved = EquipmentSetEditing.MoveExecutionEntry(set, sourceEntry.Key, index);
            }
            if (moved)
            {
                dirty = true;
            }
            AbysmalOrderedWorkMod.DebugLog("[AbysmalOrderedWork][RowDrag] global apply moved=" + moved
                + " source=" + sourceEntry.Key + " target=" + targetEntry.Key, AbysmalOrderedWorkLogCategory.Equipment);
        }
    }

    /// <summary>
    /// R17 S4: live resolution of the Added Global drag preview. The floating
    /// ghost re-resolves the dragged entry and its execution order from the live
    /// set by stable key every frame so label, order, count, badges and state
    /// mirror the real row during the drag.
    /// </summary>
    public static class EquipmentGlobalPreviewResolution
    {
        public static EquipmentEntry? Resolve(List<EquipmentEntry>? entries, string? key)
        {
            if (entries == null || string.IsNullOrEmpty(key))
            {
                return null;
            }
            for (int i = 0; i < entries.Count; i++)
            {
                EquipmentEntry? entry = entries[i];
                if (entry != null && string.Equals(entry.Key, key, StringComparison.Ordinal))
                {
                    return entry;
                }
            }
            return null;
        }

        /// <summary>1-based execution order of the key, or 0 when missing.</summary>
        public static int OrderOf(List<EquipmentEntry>? entries, string? key)
        {
            if (entries == null || string.IsNullOrEmpty(key))
            {
                return 0;
            }
            for (int i = 0; i < entries.Count; i++)
            {
                EquipmentEntry? entry = entries[i];
                if (entry != null && string.Equals(entry.Key, key, StringComparison.Ordinal))
                {
                    return i + 1;
                }
            }
            return 0;
        }

        /// <summary>
        /// R20 S1: Global Clothes/cell row sublabel: 1-based execution position,
        /// alternatives indicator (AN) and the cell location; no quantity value.
        /// </summary>
        public static string CellSubLabel(int order, string alternativesBadge, string location)
        {
            return FormatSubLabel(order, alternativesBadge, location);
        }

        /// <summary>
        /// R20 S1: Global inventory row sublabel. Keeps the 1-based execution
        /// position and the alternatives indicator (AN) as text instead of a corner
        /// badge, and never shows the quantity (that lives only in the counter).
        /// </summary>
        public static string GroupSubLabel(int order, string alternativesBadge, string location)
        {
            return FormatSubLabel(order, alternativesBadge, location);
        }

        /// <summary>
        /// R20 S2: floating ghost sublabel for Global inventory rows: restores the
        /// alternatives indicator (AN) between position and location
        /// ("#N · AN · Inventory") and keeps the quantity out of the ghost.
        /// </summary>
        public static string GroupGhostSubLabel(int order, string alternativesBadge, string location)
        {
            return FormatSubLabel(order, alternativesBadge, location);
        }

        private static string FormatSubLabel(int order, string alternativesBadge, string location)
        {
            return "#" + order + " · " + alternativesBadge + " · " + location;
        }
    }
}
