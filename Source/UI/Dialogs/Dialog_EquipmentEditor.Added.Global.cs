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
        private string? pendingGroupClickKey;
        private float pendingGroupClickAt;
        private Vector2 pendingGroupClickMouse;
        private bool addedGlobalDropHandled;

        private void CancelPendingGroupClick()
        {
            pendingGroupClickKey = null;
            pendingGroupClickAt = 0f;
        }

        private void SchedulePendingGroupClick(EquipmentEntry entry)
        {
            pendingGroupClickKey = entry.Key;
            pendingGroupClickAt = Time.realtimeSinceStartup;
            pendingGroupClickMouse = Event.current.mousePosition;
        }

        private void ProcessPendingGroupClick()
        {
            if (string.IsNullOrEmpty(pendingGroupClickKey))
            {
                return;
            }
            if (addedGlobalDrag.IsAny || Input.GetMouseButton(0))
            {
                return;
            }
            if (Time.realtimeSinceStartup - pendingGroupClickAt < 0.4f)
            {
                return;
            }
            EquipmentEntry? entry = set?.ExecutionOrder.FirstOrDefault(value =>
                value != null && string.Equals(value.Key, pendingGroupClickKey, StringComparison.Ordinal));
            string key = pendingGroupClickKey!;
            Vector2 origin = pendingGroupClickMouse;
            CancelPendingGroupClick();
            if (entry == null || !addedGlobal)
            {
                return;
            }
            if (Vector2.Distance(Event.current.mousePosition, origin) > 8f)
            {
                return;
            }
            EnterGlobalEntryContext(entry);
        }

        private void DrawAddedGlobal(Rect list)
        {
            if (set == null)
            {
                Widgets.Label(list, T("OrderedWork.Equipment.Editor.NoAdded", "No alternatives added."));
                return;
            }

            string term = (addedSearch ?? "").Trim();
            List<EquipmentEntry> entries = set.ExecutionOrder
                .Where(entry => entry != null && IsVisibleGlobalEntry(entry, term))
                .ToList();

            addedGlobalDropHandled = false;
            if (Event.current.type == EventType.MouseUp && addedGlobalDrag.IsAny)
            {
                bool moved = addedGlobalDrag.TryComplete(out UiDragResult globalDrop);
                if (moved)
                {
                    ApplyAddedGlobalDrop(entries, globalDrop);
                    addedGlobalDropHandled = true;
                    CancelPendingGroupClick();
                    lastGlobalClickKey = null;
                    lastGlobalClickAt = 0f;
                }
            }

            float gridWidth = Mathf.Max(0f, list.width - 16f);
            Rect gridArea = new Rect(0f, 0f, gridWidth, list.height);
            int columns = UiFlowGrid.Columns(gridArea);
            float size = UiFlowGrid.CellSize(gridArea, columns);
            int count = entries.Count + 1;
            float contentHeight = UiFlowGrid.ContentHeight(count, columns, size);
            UiScrollPane.Draw(list, ref addedScroll, contentHeight, addedScrollOwner,
                delegate(Rect view)
                {
                    for (int i = 0; i < entries.Count; i++)
                    {
                        DrawGlobalCell(UiFlowGrid.Cell(view, i, columns, size), i, entries[i]);
                        if (Event.current.type == EventType.Used)
                        {
                            return;
                        }
                    }
                    DrawAddInventoryGroupCell(UiFlowGrid.Cell(view, entries.Count, columns, size));
                }, true, 0f, false, addedGlobalDrag.IsAny);

            if (addedGlobalDrag.Active && addedGlobalDrag.SourceIndex >= 0
                && addedGlobalDrag.SourceIndex < entries.Count)
            {
                EquipmentEntry sourceEntry = entries[addedGlobalDrag.SourceIndex];
                UiDragGhost.DrawFloating(EntryIcon(sourceEntry), EntryLabel(sourceEntry),
                    Event.current.mousePosition);
            }
        }

        private void DrawGlobalCell(Rect card, int index, EquipmentEntry entry)
        {
            BlockWindowDragOver(card);
            InventoryGroup? group = entry.Kind == EquipmentEntryKind.InventoryGroup
                ? GroupOf(entry) : null;
            bool selected = entry.Kind == EquipmentEntryKind.ApparelCell
                ? selectedCells.Contains(entry.Cell)
                : group != null && IsGroupSelected(group);
            bool hovered = GroupContains(card);
            bool source = addedGlobalDrag.IsSource(index);
            bool target = addedGlobalDrag.IsTarget(index);
            Color? state = source || target
                ? UiColors.SelectionGreen
                : (group?.EquipInHand == true ? (Color?)UiColors.PrimaryState : null);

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

            if (Event.current.type == EventType.MouseDown && Event.current.button == 1
                && hovered)
            {
                CancelPendingGroupClick();
                if (group != null)
                {
                    OpenInventoryGroupMenu(group);
                }
                else
                {
                    CellRule? removeRule = set?.Cells.FirstOrDefault(value => value.Cell == entry.Cell);
                    if (removeRule != null)
                    {
                        ConfirmRemoveCell(removeRule);
                    }
                }
                Event.current.Use();
                return;
            }

            if (Event.current.type == EventType.MouseDown && Event.current.button == 0
                && hovered)
            {
                if (group != null)
                {
                    float now = Time.realtimeSinceStartup;
                    bool doubleClick = string.Equals(lastGlobalClickKey, entry.Key,
                            StringComparison.Ordinal)
                        && now - lastGlobalClickAt <= 0.35f;
                    if (doubleClick)
                    {
                        lastGlobalClickKey = null;
                        lastGlobalClickAt = 0f;
                        CancelPendingGroupClick();
                        ToggleGroupPrimary(group);
                        Event.current.Use();
                        return;
                    }
                    lastGlobalClickKey = entry.Key;
                    lastGlobalClickAt = now;
                    SchedulePendingGroupClick(entry);
                }
                if (!addedGlobalDrag.IsAny)
                {
                    addedGlobalDrag.Begin(index, entry.Key, Event.current.mousePosition);
                }
            }
            else if (addedGlobalDrag.IsAny && hovered)
            {
                addedGlobalDrag.Hover(new UiDragTarget(index, entry.Key,
                        GridTargetBefore(card)),
                    Event.current.mousePosition);
            }

            bool clicked = Event.current.type == EventType.MouseUp
                && Event.current.button == 0 && hovered && !addedGlobalDropHandled;
            if (clicked && group == null)
            {
                CancelPendingGroupClick();
                EnterGlobalEntryContext(entry);
                Event.current.Use();
                return;
            }

            Widgets.DrawBoxSolid(card, UiColors.Card);
            UiBorder.Draw(card, UiBorderStyle.Standard, selected, hovered, state);
            int order = set?.ExecutionOrder.IndexOf(entry) + 1 ?? 0;
            if (group != null)
            {
                DrawGlobalGroupCellContent(card, entry, group, order, hovered && !addedGlobalDrag.Active);
            }
            else
            {
                DrawGlobalApparelCellContent(card, entry, order);
            }

            if (hovered && !addedGlobalDrag.Active)
            {
                string? tooltip = EntryTooltip(entry);
                if (!string.IsNullOrEmpty(tooltip))
                {
                    TooltipHandler.TipRegion(card, tooltip);
                }
            }
            if (target)
            {
                UiDragGhost.DrawInsertion(card, UiDragAxis.Vertical,
                    addedGlobalDrag.TargetBefore);
            }
        }

        private void DrawGlobalApparelCellContent(Rect card, EquipmentEntry entry, int order)
        {
            ThingDef? def = DefDatabase<ThingDef>.GetNamedSilentFail(EntryPrimaryDef(entry));
            if (def?.uiIcon != null)
            {
                float iconSize = Mathf.Max(UiSpacing.MediumLarge,
                    Mathf.Min(card.width, card.height) - UiSpacing.LargeGap);
                GUI.DrawTexture(new Rect(card.x + (card.width - iconSize) * 0.5f,
                    card.y + (card.height - iconSize) * 0.5f, iconSize, iconSize),
                    def.uiIcon, ScaleMode.ScaleToFit, true);
            }

            if (order > 0)
            {
                Text.Font = GameFont.Tiny;
                Color old = GUI.color;
                GUI.color = UiColors.DisabledText;
                Widgets.Label(new Rect(card.x + UiSpacing.Pad, card.y + 1f,
                    32f, UiSpacing.LargeGap), "#" + order);
                GUI.color = old;
                Text.Font = GameFont.Small;
            }
            CellRule? rule = set?.Cells.FirstOrDefault(value => value.Cell == entry.Cell);
            int alternativeCount = rule?.Alternatives.Count ?? 0;
            if (alternativeCount > 1)
            {
                Text.Font = GameFont.Tiny;
                Color old = GUI.color;
                GUI.color = UiColors.CompareBlue;
                Widgets.Label(new Rect(card.x + UiSpacing.Pad, card.yMax - 16f,
                    23f, UiSpacing.LargeGap), alternativeCount.ToString());
                GUI.color = old;
                Text.Font = GameFont.Small;
            }
        }

        private void DrawGlobalGroupCellContent(Rect card, EquipmentEntry entry,
            InventoryGroup group, int order, bool showTooltip)
        {
            Texture2D? icon = ApparelIconResolver.IconOf(group.PrimaryDefName);
            float iconSize = Mathf.Max(12f, Mathf.Min(card.width - 8f, card.height * 0.45f));
            if (icon != null)
            {
                GUI.DrawTexture(new Rect(card.x + (card.width - iconSize) * 0.5f,
                    card.y + 13f, iconSize, iconSize), icon, ScaleMode.ScaleToFit, true);
            }

            Text.Font = GameFont.Tiny;
            Color old = GUI.color;
            GUI.color = UiColors.DisabledText;
            Rect badgeRect = new Rect(card.x + 2f, card.y + 1f, 26f, 12f);
            Widgets.Label(badgeRect, AlternativeBadgeText(group));
            GUI.color = UiColors.WarningText;
            Text.Anchor = TextAnchor.UpperRight;
            Widgets.Label(new Rect(card.x + 2f, card.y + 1f,
                Mathf.Max(0f, card.width - UiSpacing.Pad), 12f), group.Count.ToString());
            GUI.color = old;
            Text.Anchor = TextAnchor.UpperLeft;

            GUI.color = UiColors.DisabledText;
            Text.Anchor = TextAnchor.LowerCenter;
            Widgets.LabelEllipses(new Rect(card.x + 2f, card.yMax - 15f,
                Mathf.Max(0f, card.width - UiSpacing.Pad), 14f), EntryLabel(entry));
            GUI.color = old;
            Text.Anchor = TextAnchor.UpperLeft;
            Text.Font = GameFont.Small;
        }

        private void DrawAddInventoryGroupCell(Rect card)
        {
            BlockWindowDragOver(card);
            bool hovered = GroupContains(card);
            Widgets.DrawBoxSolid(card, UiColors.Card);
            UiBorder.Draw(card, UiBorderStyle.Standard, false, hovered);
            Text.Font = GameFont.Medium;
            Text.Anchor = TextAnchor.MiddleCenter;
            Widgets.Label(card, "+");
            Text.Anchor = TextAnchor.UpperLeft;
            Text.Font = GameFont.Small;
            TooltipHandler.TipRegion(card,
                T("OrderedWork.Equipment.Editor.AddGroupTip", "Create a new inventory group."));
            if (Widgets.ButtonInvisible(card))
            {
                CancelPendingGroupClick();
                CreateInventoryGroupAndOpen();
                Event.current.Use();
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
                ? T("OrderedWork.Equipment.Editor.InventoryLabel", "Inventory")
                : DefLabel(defName);
        }

        /// <summary>
        /// Group quantity control shared by the inventory panel and the Local group view.
        /// Returns true when the count changed so the caller stops drawing the stale list.
        /// </summary>
        private bool DrawGlobalGroupCounter(Rect minus, Rect value, Rect plus,
            InventoryGroup group)
        {
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleRight;
            Color previous = GUI.color;
            GUI.color = UiColors.WarningText;
            Widgets.Label(value, group.Count.ToString());
            GUI.color = previous;
            Text.Anchor = TextAnchor.UpperLeft;
            Text.Font = GameFont.Small;
            string tip = T("OrderedWork.Equipment.QuantityStepTip",
                "Shift x10 · Ctrl x100 · Ctrl+Shift x1000.");
            TooltipHandler.TipRegion(minus, tip);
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
                    return T("OrderedWork.Equipment.Editor.CellEmpty", "No apparel in this cell.");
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
                    tooltip += "\n" + T("OrderedWork.Equipment.Editor.Substitute", "Substitute") + ": "
                        + DefLabel(selected.DefName);
                }
                if (effectivePlan != null &&
                    effectivePlan.Cells.TryGetValue(entry.Cell, out EquipmentCellState? cellState) &&
                    cellState != null &&
                    cellState.Kind == EquipmentCellStateKind.Interference &&
                    !string.IsNullOrWhiteSpace(cellState.DefName))
                {
                    tooltip += "\n" + T("OrderedWork.Equipment.Editor.ReservedBy", "Reserved by") + ": "
                        + DefLabel(cellState.DefName);
                }
                return tooltip;
            }
            InventoryGroup? group = GroupOf(entry);
            string topDef = group?.PrimaryDefName ?? "";
            string groupTooltip = BuildInventoryTooltip(topDef, group);
            int order = set?.ExecutionOrder.IndexOf(entry) + 1 ?? 0;
            return order > 0
                ? groupTooltip + "\n" + T("OrderedWork.Equipment.Editor.CellOrder", "Order: ") + "#" + order
                : groupTooltip;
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
                T("OrderedWork.Equipment.Editor.RemoveInventoryConfirm", "Remove this inventory item from the set?") + "\n" + DefLabel(group.PrimaryDefName),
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
                T("OrderedWork.Equipment.Editor.RemoveInventoryTitle", "Remove inventory item")));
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
            if (!result.Before)
            {
                targetExec++;
            }
            if (sourceExec < targetExec)
            {
                targetExec--;
            }
            bool moved = EquipmentSetEditing.MoveExecutionGroup(set, sourceEntry.Key, targetExec);
            if (!moved)
            {
                moved = EquipmentSetEditing.MoveExecutionEntry(set, sourceEntry.Key, targetExec);
            }
            if (moved)
            {
                dirty = true;
            }
            OrderedWorkMod.DebugLog("[OrderedWork][RowDrag] global apply moved=" + moved
                + " source=" + sourceEntry.Key + " target=" + targetEntry.Key, OrderedWorkLogCategory.Equipment);
        }
    }
}
