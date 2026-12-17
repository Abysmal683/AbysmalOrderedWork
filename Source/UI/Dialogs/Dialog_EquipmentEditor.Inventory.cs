using System;
using System.Collections.Generic;
using System.Linq;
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
        private string inventorySearch = "";
        private Vector2 inventoryScroll;
        private Vector2 inventoryLocalScroll;
        private readonly object inventoryScrollOwner = new object();
        private readonly object inventoryLocalScrollOwner = new object();
        private readonly UiDragPriority windowDragPriority = new UiDragPriority();
        private readonly UiDragState inventoryLocalDrag = new UiDragState("inventory-local");
        private readonly UiDragState inventoryCardDrag = new UiDragState("inventory-card");
        private bool inventoryCardDropHandled;
        private string? lastInventoryCardClickId;
        private float lastInventoryCardClickAt;

        private void ClearInventoryDragState()
        {
            inventoryLocalDrag.Cancel();
            inventoryCardDrag.Cancel();
            addedGlobalDrag.Cancel();
            addedGlobalClickKey = null;
            addedLocalCellDrag.Cancel();
            addedLocalWeaponDrag.Cancel();
            addedLocalGroupDrag.Cancel();
            addedLocalGroupHeaderDrag.Cancel();
            addedLocalGroupCell = null;
        }

        /// <summary>
        /// R16: central release poll for every editor drag state. A drag released
        /// outside the list never receives MouseUp; the poll clears the stale drag
        /// and its click/hover payload on the Repaint pass.
        /// </summary>
        private void PollEditorDragReleased()
        {
            if (addedGlobalDrag.CancelIfReleased())
            {
                addedGlobalClickKey = null;
            }
            addedLocalCellDrag.CancelIfReleased();
            addedLocalWeaponDrag.CancelIfReleased();
            if (addedLocalGroupDrag.CancelIfReleased())
            {
                addedLocalGroupCell = null;
            }
            addedLocalGroupHeaderDrag.CancelIfReleased();
            inventoryLocalDrag.CancelIfReleased();
            inventoryCardDrag.CancelIfReleased();
        }

        private void BlockWindowDragOver(Rect rect)
        {
            windowDragPriority.BlockOver(rect);
        }


        private void DrawInventory(Rect area)
        {
            PollEditorDragReleased();
            Widgets.Label(new Rect(area.x, area.y, area.width, UiSpacing.CompactRowHeight),
                T("OrderedWork.Equipment.Editor.InventoryTitle", "Inventory"));
            if (set == null)
            {
                return;
            }

            Rect list = new Rect(area.x, area.y + UiSpacing.SectionBodyOffset, area.width, Mathf.Max(0f, area.height - UiSpacing.SectionBodyOffset));
            RemoveDeselectedEmptyInventoryGroups();
            List<InventoryGroup> groups = InventoryGroupsInExecutionOrder();
            inventoryCardDropHandled = false;
            if (Event.current.type == EventType.MouseUp
                && inventoryCardDrag.TryComplete(out UiDragResult cardDrop))
            {
                inventoryCardDropHandled = true;
                ApplyInventoryCardDrop(groups, cardDrop);
            }
            // Reserve the vertical gutter while laying out cards so they never sit under the bar.
            float gridWidth = Mathf.Max(0f, list.width - 16f);
            Rect gridArea = new Rect(0f, 0f, gridWidth, list.height);
            int columns = UiFlowGrid.Columns(gridArea);
            float size = UiFlowGrid.CellSize(gridArea, columns);
            bool bodyMode = UiDragGhost.DestinationBodyEnabled;
            int sourceIndex = inventoryCardDrag.SourceIndex;
            int gapIndex = UiDragGhost.GapIndex(inventoryCardDrag, bodyMode);
            bool lift = gapIndex >= 0 && sourceIndex >= 0 && sourceIndex < groups.Count;
            int visibleGapIndex = UiDragGap.VisibleGapIndex(gapIndex, sourceIndex);
            int visibleGroupCount = groups.Count - (lift ? 1 : 0);
            Texture2D? gapIcon = null;
            string gapLabel = "";
            if (gapIndex >= 0 && !string.IsNullOrEmpty(inventoryCardDrag.SourceKey))
            {
                InventoryGroup? gapGroup = FindInventoryGroup(inventoryCardDrag.SourceKey);
                string gapDef = gapGroup?.PrimaryDefName ?? "";
                gapIcon = ApparelIconResolver.IconOf(gapDef);
                gapLabel = DefLabel(gapDef);
            }
            int slots = UiDragGap.SlotCount(groups.Count, gapIndex, sourceIndex) + 1;
            float contentHeight = UiFlowGrid.ContentHeight(slots, columns, size);
            UiScrollPane.Draw(list, ref inventoryScroll, contentHeight, inventoryScrollOwner,
                delegate(Rect view)
                {
                    if (gapIndex >= 0)
                    {
                        UiDragGhost.DrawDestination(
                            UiFlowGrid.Cell(view, visibleGapIndex, columns, size),
                            UiDragAxis.Vertical, true, true, gapIcon, gapLabel);
                    }
                    for (int i = 0; i < groups.Count; i++)
                    {
                        if (UiDragGap.Hidden(i, sourceIndex, gapIndex))
                        {
                            continue;
                        }
                        int visibleIndex = UiDragGap.VisibleIndex(i, sourceIndex, gapIndex);
                        DrawInventoryCard(view,
                            UiDragGap.ShiftedIndex(visibleIndex, visibleGapIndex), i,
                            columns, size, groups[i]);
                    }
                    DrawAddInventoryCard(view,
                        UiDragGap.ShiftedIndex(visibleGroupCount, visibleGapIndex),
                        columns, size);
                }, true, 0f, false, inventoryCardDrag.IsAny);
            DrawInventoryCardGhost(size);
        }

        private void DrawInventoryCardGhost(float size)
        {
            string? sourceKey = inventoryCardDrag.SourceKey;
            if (!inventoryCardDrag.Active || string.IsNullOrEmpty(sourceKey))
            {
                return;
            }
            InventoryGroup? group = FindInventoryGroup(sourceKey);
            if (group == null)
            {
                return;
            }
            string defName = group.PrimaryDefName;
            UiDragGhost.DrawFloating(ApparelIconResolver.IconOf(defName),
                DefLabel(defName), Event.current.mousePosition,
                new Vector2(size, size),
                delegate(Rect card)
                {
                    // R16: resolve the group again from live state on each frame so
                    // count, state, name and icon keep updating during the drag.
                    InventoryGroup? liveGroup = FindInventoryGroup(sourceKey);
                    if (liveGroup == null)
                    {
                        return;
                    }
                    DrawInventoryCardPreview(card, liveGroup, liveGroup.PrimaryDefName);
                });
        }

        private void DrawInventoryCardPreview(Rect card, InventoryGroup? group, string defName)
        {
            if (group == null)
            {
                return;
            }
            string topDef = group.PrimaryDefName;
            Color? state = group.EquipInHand ? UiColors.PrimaryState : null;
            UiCardPreview.Draw(card, "", null, ApparelIconResolver.IconOf(topDef),
                state, IsGroupSelected(group));
            const float cardInnerPad = 6f;
            float innerWidth = Mathf.Max(0f, card.width - cardInnerPad * 2f);
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.UpperLeft;
            Color oldColor = GUI.color;
            GUI.color = UiColors.DisabledText;
            Widgets.Label(new Rect(card.x + cardInnerPad, card.y + 4f,
                Mathf.Max(0f, innerWidth - 20f), UiSpacing.LargeGap),
                AlternativeBadgeText(group));
            Text.Anchor = TextAnchor.UpperRight;
            GUI.color = UiColors.WarningText;
            Widgets.Label(new Rect(card.x + cardInnerPad, card.y + 4f,
                innerWidth, UiSpacing.LargeGap), CounterDisplayText(group.Count));
            GUI.color = oldColor;
            Text.Anchor = TextAnchor.LowerCenter;
            GUI.color = UiColors.DisabledText;
            Widgets.LabelEllipses(new Rect(card.x + 3f, card.yMax - 15f,
                Mathf.Max(0f, card.width - 6f), 13f),
                string.IsNullOrEmpty(defName) ? DefLabel(topDef) : DefLabel(defName));
            GUI.color = oldColor;
            Text.Anchor = TextAnchor.UpperLeft;
            Text.Font = GameFont.Small;
        }

        private InventoryGroup? FindInventoryGroup(string? groupId)
        {
            if (string.IsNullOrWhiteSpace(groupId))
            {
                return null;
            }
            return set?.Inventory?.FirstOrDefault(group => group != null
                && string.Equals(group.Id, groupId, StringComparison.Ordinal));
        }

        /// <summary>
        /// N33: inventory groups behave like the pawn Required draft. The group
        /// created with "+" stays alive while it is the selected draft, but once
        /// it is deselected or the user leaves it, the empty group is deleted so
        /// empty groups never accumulate. Non-empty groups are never removed.
        /// </summary>
        private void RemoveDeselectedEmptyInventoryGroups()
        {
            if (set == null)
            {
                return;
            }
            InventoryGroup? selected = context.IsInventory
                ? ResolveSelectedInventoryGroup()
                : null;
            if (context.IsInventory && selected == null
                && !string.IsNullOrWhiteSpace(context.GlobalEntryKey)
                && context.GlobalEntryKey!.StartsWith("group:", StringComparison.Ordinal))
            {
                // The selected group disappeared (count 0, save normalize): drop the
                // stale selection instead of keeping a dead inventory context.
                context.ClearSelection(true);
            }
            if (set.Inventory == null || set.Inventory.Count == 0)
            {
                return;
            }
            string? keepId = EquipmentSetEditing.IsEmptyInventoryGroup(selected)
                ? selected!.Id
                : null;
            bool deselectedEmpty = set.Inventory.Any(group =>
                EquipmentSetEditing.IsEmptyInventoryGroup(group)
                && !string.Equals(group!.Id, keepId, StringComparison.Ordinal));
            if (!deselectedEmpty || !EquipmentSetEditing.RemoveEmptyInventoryGroups(set, keepId))
            {
                return;
            }
            dirty = true;
            if (inventoryCardDrag.IsAny && FindInventoryGroup(inventoryCardDrag.SourceKey) == null)
            {
                inventoryCardDrag.Cancel();
            }
        }

        private void ApplyInventoryCardDrop(List<InventoryGroup> groups,
            UiDragResult result)
        {
            int sourceIndex = result.SourceIndex;
            int targetIndex = result.TargetIndex;
            if (set?.ExecutionOrder == null || sourceIndex < 0 || targetIndex < 0
                || sourceIndex >= groups.Count || targetIndex >= groups.Count)
            {
                return;
            }
            string sourceId = string.IsNullOrEmpty(result.SourceKey)
                ? groups[sourceIndex].Id
                : result.SourceKey!;
            string targetId = string.IsNullOrEmpty(result.TargetKey)
                ? groups[targetIndex].Id
                : result.TargetKey!;
            EquipmentEntry sourceEntry = EquipmentSetEditing.EnsureExecutionEntry(set, sourceId);
            EquipmentEntry? targetEntry = set.ExecutionOrder.FirstOrDefault(value =>
                value != null && value.Kind == EquipmentEntryKind.InventoryGroup
                && string.Equals(value.GroupId, targetId, StringComparison.Ordinal));
            if (targetEntry == null)
            {
                return;
            }
            int sourceExec = set.ExecutionOrder.FindIndex(value => value != null
                && value.Key == sourceEntry.Key);
            int targetExec = set.ExecutionOrder.IndexOf(targetEntry);
            int moveIndex = EquipmentInventoryViewRules.MoveTargetIndex(sourceExec,
                targetExec, result.Before, set.ExecutionOrder.Count);
            if (moveIndex < 0)
            {
                return;
            }
            bool moved = EquipmentSetEditing.MoveExecutionEntry(set, sourceEntry.Key, moveIndex);
            if (moved)
            {
                dirty = true;
            }
            OrderedWorkMod.DebugLog("[OrderedWork][RowDrag:inventory-card] apply moved=" + moved
                + " source=" + sourceId + ":" + sourceExec
                + " target=" + targetId + ":" + moveIndex
                + " before=" + result.Before, OrderedWorkLogCategory.Equipment);
        }

        private List<InventoryGroup> InventoryGroupsInExecutionOrder()
        {
            List<InventoryGroup> result = new List<InventoryGroup>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            if (set?.ExecutionOrder != null)
            {
                foreach (EquipmentEntry entry in set.ExecutionOrder)
                {
                    if (entry == null || entry.Kind != EquipmentEntryKind.InventoryGroup
                        || !seen.Add(entry.GroupId))
                    {
                        continue;
                    }
                    InventoryGroup? group = FindInventoryGroup(entry.GroupId);
                    if (group != null)
                    {
                        result.Add(group);
                    }
                }
            }
            if (set?.Inventory != null)
            {
                foreach (InventoryGroup group in set.Inventory)
                {
                    if (group != null && seen.Add(group.Id))
                    {
                        result.Add(group);
                    }
                }
            }
            return result;
        }

        private void DrawInventoryCard(Rect view, int flowIndex, int index, int columns,
            float size, InventoryGroup group)
        {
            Rect card = UiFlowGrid.Cell(view, flowIndex, columns, size);
            BlockWindowDragOver(card);
            bool hovered = Mouse.IsOver(card);
            bool isTarget = inventoryCardDrag.IsTarget(index);
            // Body mode marks the destination with the opened gap only, so the
            // hovered card keeps its clean border.
            bool targetHighlight = isTarget && !UiDragGhost.DestinationBodyEnabled;
            bool selected = IsGroupSelected(group);
            if (Event.current.type == EventType.MouseDown && Event.current.button == 1
                && hovered)
            {
                OpenInventoryGroupMenu(group);
                Event.current.Use();
                return;
            }

            string topDef = group.PrimaryDefName;
            Color? state = group.EquipInHand
                ? UiColors.PrimaryState
                : (targetHighlight ? UiColors.SelectionGreen : (Color?)null);
            UiCard.Draw(card, "", null, selected,
                ApparelIconResolver.IconOf(topDef),
                hovered && !inventoryCardDrag.Active
                    ? BuildInventoryTooltip(topDef, group) : null,
                state,
                null, false);

            // N31: keep the top labels and steppers inside the hover/selected
            // border so the 2-3 px border never covers them.
            const float cardInnerPad = 6f;
            const float topLabelHeight = UiSpacing.LargeGap;
            float topLabelY = card.y + 5f;
            float innerWidth = Mathf.Max(0f, card.width - cardInnerPad * 2f);
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.UpperLeft;
            Color oldColor = GUI.color;
            GUI.color = UiColors.DisabledText;
            Widgets.Label(new Rect(card.x + cardInnerPad, topLabelY,
                Mathf.Max(0f, innerWidth - 20f), topLabelHeight),
                AlternativeBadgeText(group));
            Text.Anchor = TextAnchor.UpperRight;
            GUI.color = UiColors.WarningText;
            Widgets.Label(new Rect(card.x + cardInnerPad, topLabelY, innerWidth, topLabelHeight),
                CounterDisplayText(group.Count));
            GUI.color = oldColor;
            Text.Anchor = TextAnchor.UpperLeft;
            Text.Font = GameFont.Small;

            float buttonWidth = Mathf.Min(EquipmentUiMetrics.QuantityButtonWidth,
                Mathf.Max(12f, (innerWidth - 2f) * 0.5f));
            float buttonY = card.yMax - cardInnerPad - 17f;
            Rect minus = new Rect(card.x + cardInnerPad, buttonY, buttonWidth, 17f);
            Rect plus = new Rect(card.xMax - cardInnerPad - buttonWidth, buttonY, buttonWidth, 17f);
            bool overControls = Mouse.IsOver(minus) || Mouse.IsOver(plus);
            if (Event.current.type == EventType.MouseDown && Event.current.button == 0
                && Mouse.IsOver(card) && !overControls && !inventoryCardDrag.IsAny)
            {
                inventoryCardDrag.Begin(index, group.Id, Event.current.mousePosition);
            }
            else if (inventoryCardDrag.IsAny && Mouse.IsOver(card)
                && index != inventoryCardDrag.SourceIndex)
            {
                inventoryCardDrag.Hover(new UiDragTarget(index, group.Id,
                        UiDragGhost.IsBefore(card, UiDragAxis.Vertical,
                            Event.current.mousePosition)),
                    Event.current.mousePosition);
            }
            if (targetHighlight)
            {
                UiDragGhost.DrawDestination(card, UiDragAxis.Vertical,
                    inventoryCardDrag.TargetBefore, false);
            }

            int step = UiQuantityStep.Current();
            TooltipHandler.TipRegion(minus, T("OrderedWork.Equipment.QuantityStepTip",
                "Shift x10 · Ctrl x100 · Ctrl+Shift x1000."));
            TooltipHandler.TipRegion(plus, T("OrderedWork.Equipment.QuantityStepTip",
                "Shift x10 · Ctrl x100 · Ctrl+Shift x1000."));
            if (Widgets.ButtonText(minus, "−"))
            {
                ChangeInventory(group, -step);
                return;
            }
            if (Widgets.ButtonText(plus, "+"))
            {
                ChangeInventory(group, step);
                return;
            }
            if (Event.current.type == EventType.MouseUp && !inventoryCardDrag.Active
                && !inventoryCardDropHandled && Mouse.IsOver(card) && !overControls)
            {
                HandleInventoryCardClick(group);
                Event.current.Use();
            }
        }

        private string AlternativeBadgeText(InventoryGroup? group)
        {
            return AlternativeBadgeText(group?.Alternatives?.Count ?? 0);
        }

        private string AlternativeBadgeText(int count)
        {
            return string.Format(T("OrderedWork.Equipment.Editor.AlternativeBadge", "A{0}"),
                Mathf.Max(0, count));
        }

        /// <summary>
        /// Group row label with the top-priority def state (R16): the default pick
        /// carries no label, disabled and extra states are spelled out.
        /// </summary>
        private string LocalGroupLabel(InventoryGroup group, string topDef)
        {
            string label = DefLabel(topDef);
            string state = AlternativeStateLabel(group, topDef);
            string defaultState = T("OrderedWork.Equipment.GroupState.Default", "default");
            return string.Equals(state, defaultState, StringComparison.Ordinal)
                ? label
                : label + " · " + state;
        }

        private bool IsGroupSelected(InventoryGroup group)
        {
            return group != null && context.IsInventory
                && string.Equals(context.GlobalEntryKey, "group:" + group.Id, StringComparison.Ordinal);
        }

        private void OpenInventoryGroupMenu(InventoryGroup group)
        {
            if (set == null || group == null)
            {
                return;
            }
            if (!EquipmentInventoryRules.IsHandHomogeneous(group))
            {
                ConfirmRemoveInventory(group.Id);
                return;
            }
            bool primary = group.EquipInHand;
            List<FloatMenuOption> options = new List<FloatMenuOption>
            {
                new FloatMenuOption(
                    primary
                        ? T("OrderedWork.Equipment.Editor.RemovePrimary", "Remove primary")
                        : T("OrderedWork.Equipment.Editor.MakePrimary", "Make primary"),
                    delegate { ToggleGroupPrimary(group); }),
                new FloatMenuOption(
                    T("OrderedWork.Equipment.Editor.Delete", "Delete"),
                    delegate { ConfirmRemoveInventory(group.Id); })
            };
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private void ToggleGroupPrimary(InventoryGroup group)
        {
            if (set == null || group == null)
            {
                return;
            }
            if (group.EquipInHand)
            {
                if (EquipmentSetEditing.SetPrimary(set, group, false))
                {
                    dirty = true;
                }
                return;
            }
            if (!EquipmentInventoryRules.IsHandHomogeneous(group))
            {
                Messages.Message(T("OrderedWork.Equipment.Editor.GroupHandBlockedAlternative",
                    "Cannot be the hand group: it contains a non-hand-equippable alternative."),
                    MessageTypeDefOf.RejectInput, false);
                return;
            }
            if (EquipmentSetEditing.SetPrimary(set, group, true))
            {
                dirty = true;
            }
        }

        private void HandleInventoryCardClick(InventoryGroup group)
        {
            float now = Time.realtimeSinceStartup;
            bool doubleClick = string.Equals(lastInventoryCardClickId, group.Id,
                    StringComparison.Ordinal)
                && now - lastInventoryCardClickAt <= 0.35f;
            if (doubleClick)
            {
                lastInventoryCardClickId = null;
                lastInventoryCardClickAt = 0f;
                ToggleGroupPrimary(group);
                return;
            }
            lastInventoryCardClickId = group.Id;
            lastInventoryCardClickAt = now;
            OpenInventoryCardContext(group);
        }

        private void OpenInventoryCardContext(InventoryGroup group)
        {
            metadataState.SelectedDefName = group.PrimaryDefName;
            EquipmentEntry entry = EquipmentSetEditing.EnsureExecutionEntry(set!, group.Id);
            // R20 S3: clicking the selected group while on Global opens its Local
            // view; only a click while already on Local collapses back to Global.
            if (EquipmentInventoryLocalNavigation.ShouldCollapseSelection(context.IsInventory,
                context.AddedGlobal, context.GlobalEntryKey, entry.Key))
            {
                context.ClearSelection(true);
                return;
            }
            EnterInventoryContext(entry, group.PrimaryDefName);
        }

        private InventoryGroup? CreateInventoryGroupAndOpen()
        {
            if (set == null)
            {
                return null;
            }
            // N33: like the pawn Required "+", clicking "+" again keeps the empty
            // draft selected instead of accumulating empty groups.
            InventoryGroup? selected = context.IsInventory
                ? ResolveSelectedInventoryGroup()
                : null;
            if (EquipmentSetEditing.IsEmptyInventoryGroup(selected))
            {
                metadataState.SelectedDefName = null;
                inventorySearch = "";
                inventoryLocalScroll = Vector2.zero;
                addedSearch = "";
                EnterInventoryContext(
                    EquipmentSetEditing.EnsureExecutionEntry(set, selected!.Id), null);
                return selected;
            }
            InventoryGroup? group = EquipmentSetEditing.AddEmptyInventoryGroup(set);
            if (group == null)
            {
                return null;
            }
            EquipmentEntry entry = EquipmentSetEditing.EnsureExecutionEntry(set, group.Id);
            dirty = true;
            metadataState.SelectedDefName = null;
            inventorySearch = "";
            inventoryLocalScroll = Vector2.zero;
            addedSearch = "";
            EnterInventoryContext(entry, null);
            return group;
        }

        private void DrawAddInventoryCard(Rect view, int index, int columns, float size)
        {
            Rect card = UiFlowGrid.Cell(view, index, columns, size);
            BlockWindowDragOver(card);
            Widgets.DrawBoxSolid(card, UiColors.Card);
            bool hovered = Mouse.IsOver(card) || card.Contains(Event.current.mousePosition);
            UiBorder.Draw(card, UiBorderStyle.Standard, false, hovered);
            // N31: centered and larger "+" glyph than the regular card labels.
            Text.Font = GameFont.Medium;
            Text.Anchor = TextAnchor.MiddleCenter;
            Widgets.Label(card, "+");
            Text.Anchor = TextAnchor.UpperLeft;
            Text.Font = GameFont.Small;
            TooltipHandler.TipRegion(card,
                T("OrderedWork.Equipment.Editor.AddGroupTip", "Create a new inventory group."));
            if (Widgets.ButtonInvisible(card))
            {
                CreateInventoryGroupAndOpen();
            }
        }

        private void ChangeInventory(InventoryGroup group, int delta)
        {
            if (set == null || group == null)
            {
                return;
            }
            int next = EquipmentInventoryViewRules.StepCount(group.Count, delta, 0);
            if (next == group.Count)
            {
                return;
            }
            if (!EquipmentSetEditing.ChangeGroupCount(set, group, next - group.Count))
            {
                return;
            }
            dirty = true;
            if (set.Inventory.Contains(group))
            {
                return;
            }
            // N33: emptying the count to 0 still removes the group as before; drop
            // the selection so the editor does not point at the deleted group.
            if (context.IsInventory
                && string.Equals(context.GlobalEntryKey, "group:" + group.Id,
                    StringComparison.Ordinal))
            {
                context.ClearSelection(true);
            }
            metadataState.SelectedDefName = null;
        }

        private void RemoveInventoryGroup(string groupId)
        {
            if (set == null)
            {
                return;
            }
            if (EquipmentSetEditing.RemoveInventoryGroup(set, groupId))
            {
                if (context.IsInventory
                    && string.Equals(context.GlobalEntryKey, "group:" + groupId,
                        StringComparison.Ordinal))
                {
                    context.ClearSelection(true);
                }
                metadataState.SelectedDefName = null;
                dirty = true;
            }
        }

        private void RemoveInventoryAlternative(InventoryGroup group, string defName)
        {
            if (set == null || group == null)
            {
                return;
            }
            if (!EquipmentSetEditing.RemoveGroupAlternative(set, group, defName))
            {
                return;
            }
            dirty = true;
            metadataState.SelectedDefName = null;
            if (!set.Inventory.Contains(group) && context.IsInventory
                && string.Equals(context.GlobalEntryKey, "group:" + group.Id,
                    StringComparison.Ordinal))
            {
                context.ClearSelection(true);
            }
        }

        private void AssignInventory(string defName)
        {
            if (set == null)
            {
                return;
            }
            InventoryGroup? target = ResolveSelectedInventoryGroup();
            if (target != null)
            {
                if (!EquipmentSetEditing.AddGroupAlternative(set, target, defName))
                {
                    return;
                }
                metadataState.SelectedDefName = defName;
                dirty = true;
                // R20 S3: adding an alternative to the selected inventory group
                // always shows its Local row list, even if the user was on Global.
                context.SetAddedGlobal(false);
                return;
            }
            InventoryGroup? created = EquipmentSetEditing.AddInventoryGroup(set, defName);
            if (created == null)
            {
                return;
            }
            metadataState.SelectedDefName = defName;
            dirty = true;
            // R20 S3: a newly created inventory group opens its Local view too.
            EnterInventoryContext(EquipmentSetEditing.EnsureExecutionEntry(set, created.Id), defName);
        }

        private InventoryGroup? ResolveSelectedInventoryGroup()
        {
            if (set == null || string.IsNullOrWhiteSpace(context.GlobalEntryKey))
            {
                return null;
            }
            string key = context.GlobalEntryKey!;
            const string prefix = "group:";
            if (!key.StartsWith(prefix, StringComparison.Ordinal))
            {
                return null;
            }
            return FindInventoryGroup(key.Substring(prefix.Length));
        }

        private void ApplyInventoryLocalDrop(InventoryGroup group,
            List<string> alternatives, UiDragResult result)
        {
            if (set == null || group == null || string.IsNullOrEmpty(result.SourceKey)
                || string.IsNullOrEmpty(result.TargetKey))
            {
                return;
            }
            int sourceIndex = alternatives.FindIndex(value =>
                string.Equals(value, result.SourceKey, StringComparison.Ordinal));
            int targetIndex = alternatives.FindIndex(value =>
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
            if (EquipmentSetEditing.MoveGroupAlternative(group, alternatives[sourceIndex], index))
            {
                dirty = true;
            }
        }

        private void DrawAddedLocalInventory(Rect list)
        {
            PollEditorDragReleased();
            if (set == null)
            {
                return;
            }
            InventoryGroup? group = ResolveSelectedInventoryGroup();
            if (group == null)
            {
                Widgets.Label(list, T("OrderedWork.Equipment.Editor.NoInventory", "No inventory items."));
                return;
            }

            string topDef = group.PrimaryDefName;
            Rect header = new Rect(list.x, list.y, list.width, 24f);
            Widgets.LabelEllipses(new Rect(header.x, header.y,
                    Mathf.Max(0f, header.width - 90f), header.height),
                LocalGroupLabel(group, topDef));
            Rect minus = new Rect(header.xMax - 82f, header.y, 20f, 18f);
            Rect value = new Rect(minus.xMax + 4f, header.y, 30f, 18f);
            Rect plus = new Rect(value.xMax + 4f, header.y, 20f, 18f);
            if (DrawGlobalGroupCounter(minus, value, plus, group))
            {
                dirty = true;
                return;
            }

            Rect content = new Rect(list.x, list.y + 26f, list.width,
                Mathf.Max(0f, list.height - 26f));
            string term = (addedSearch ?? "").Trim();
            List<InventoryLocalRow> localRows = GroupLocalRows(group)
                .Where(row => string.IsNullOrEmpty(term)
                    || row.DefName.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0
                    || DefLabel(row.DefName).IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0)
                .ToList();
            if (localRows.Count == 0)
            {
                Widgets.Label(content, T("OrderedWork.Equipment.Editor.NoAdded",
                    "No alternatives for this cell."));
                return;
            }

            if (Event.current.type == EventType.MouseUp
                && inventoryLocalDrag.TryComplete(out UiDragResult localDrop))
            {
                ApplyInventoryLocalDrop(group,
                    localRows.Select(row => row.DefName).ToList(), localDrop);
            }
            bool localBodyMode = UiDragGhost.DestinationBodyEnabled;
            int localSourceIndex = inventoryLocalDrag.SourceIndex;
            int localGapIndex = UiDragGhost.GapIndex(inventoryLocalDrag, localBodyMode);
            bool localLift = localGapIndex >= 0 && localSourceIndex >= 0
                && localSourceIndex < localRows.Count;
            int localVisibleGapIndex = UiDragGap.VisibleGapIndex(localGapIndex, localSourceIndex);
            int localVisibleCount = localRows.Count - (localLift ? 1 : 0);
            Texture2D? localGapIcon = null;
            string localGapLabel = "";
            if (localGapIndex >= 0 && localSourceIndex >= 0
                && localSourceIndex < localRows.Count)
            {
                string gapDef = localRows[localSourceIndex].DefName;
                localGapIcon = ApparelIconResolver.IconOf(gapDef);
                localGapLabel = DefLabel(gapDef);
            }
            int localSlots = UiDragGap.SlotCount(localRows.Count, localGapIndex, localSourceIndex);
            UiScrollPane.Draw(content, ref inventoryLocalScroll,
                Mathf.Max(content.height,
                    localSlots * (UiCard.RowHeight(false) + UiSpacing.Pad) + UiSpacing.Pad),
                inventoryLocalScrollOwner,
                delegate(Rect view)
                {
                    UiRows rows = new UiRows(view, UiCard.RowHeight(false), UiSpacing.Pad);
                    for (int i = 0; i < localRows.Count; i++)
                    {
                        if (UiDragGap.Hidden(i, localSourceIndex, localGapIndex))
                        {
                            continue;
                        }
                        int visibleIndex = UiDragGap.VisibleIndex(i, localSourceIndex, localGapIndex);
                        if (localGapIndex >= 0 && visibleIndex == localVisibleGapIndex)
                        {
                            UiDragGhost.DrawDestination(rows.Next(), UiDragAxis.Horizontal,
                                true, true, localGapIcon, localGapLabel);
                        }
                        InventoryLocalRow localRow = localRows[i];
                        string defName = localRow.DefName;
                        Rect row = rows.Next();
                        BlockWindowDragOver(row);
                        bool hovered = Mouse.IsOver(row);
                        bool isTarget = inventoryLocalDrag.IsTarget(i);
                        bool targetHighlight = isTarget && !localBodyMode;
                        if ((Event.current.type == EventType.MouseDown && Event.current.button == 1
                                || Event.current.type == EventType.MouseDown && Event.current.button == 0
                                && Event.current.clickCount >= 2)
                            && Mouse.IsOver(row))
                        {
                            RemoveInventoryAlternative(group, defName);
                            Event.current.Use();
                            break;
                        }
                        if (Event.current.type == EventType.MouseDown && Event.current.button == 0
                            && Mouse.IsOver(row) && !inventoryLocalDrag.IsAny)
                        {
                            inventoryLocalDrag.Begin(i, defName, Event.current.mousePosition);
                            metadataState.SelectedDefName = defName;
                        }
                        else if (inventoryLocalDrag.IsAny && Mouse.IsOver(row))
                        {
                            inventoryLocalDrag.Hover(new UiDragTarget(i, defName,
                                    GroupTargetBefore(row, inventoryLocalDrag, i)),
                                Event.current.mousePosition);
                        }

                        Color? stateColor = EquipmentListUi.LocalRowStateColor(
                            EquipmentInventoryViewRules.ClassifyLocalRow(
                                localRow.Removed, localRow.Disabled, localRow.Expected,
                                localRow.Available, localRow.Added, false));
                        bool clicked = DrawLocalRow(row, defName, DefLabel(defName),
                            hovered && !inventoryLocalDrag.Active
                                ? BuildInventoryAlternativeTooltip(defName, group) : null,
                            hovered || targetHighlight, targetHighlight, true, true,
                            stateColor);
                        if (clicked && !inventoryLocalDrag.Active)
                        {
                            metadataState.SelectedDefName = defName;
                        }
                        if (targetHighlight)
                        {
                            UiDragGhost.DrawDestination(row, UiDragAxis.Horizontal,
                                inventoryLocalDrag.TargetBefore, false);
                        }
                    }
                    if (localGapIndex >= 0 && localVisibleGapIndex == localVisibleCount)
                    {
                        UiDragGhost.DrawDestination(rows.Next(), UiDragAxis.Horizontal,
                            true, true, localGapIcon, localGapLabel);
                    }
                }, true, Mathf.Max(content.width, 240f), false, inventoryLocalDrag.IsAny);
            string? localSourceDef = inventoryLocalDrag.SourceKey;
            if (inventoryLocalDrag.Active && !string.IsNullOrEmpty(localSourceDef))
            {
                UiDragGhost.DrawFloating(ApparelIconResolver.IconOf(localSourceDef),
                    DefLabel(localSourceDef), Event.current.mousePosition,
                    new Vector2(0f, UiCard.RowHeight(false)),
                    delegate(Rect card)
                    {
                        DrawInventoryLocalGhostPreview(card, group, localSourceDef);
                    });
            }
        }

        private void DrawInventoryLocalGhostPreview(Rect card, InventoryGroup? group,
            string defName)
        {
            // R16: rebuild the local row from the live plan/group state each frame.
            InventoryLocalRow? liveRow = GroupLocalRows(group).FirstOrDefault(row =>
                string.Equals(row.DefName, defName, StringComparison.Ordinal));
            Color? stateColor = liveRow != null
                ? EquipmentListUi.LocalRowStateColor(
                    EquipmentInventoryViewRules.ClassifyLocalRow(
                        liveRow.Removed, liveRow.Disabled, liveRow.Expected,
                        liveRow.Available, liveRow.Added, false))
                : (Color?)null;
            DrawLocalRowPreview(card, defName, null, stateColor, true);
        }

        private string BuildInventoryAlternativeTooltip(string defName, InventoryGroup group)
        {
            ThingDef? def = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
            string tooltip = def == null
                ? defName
                : def.LabelCap + "\n\n" + def.description;
            tooltip += "\n" + T("OrderedWork.Equipment.Quantity", "Quantity") + ": " + group.Count;
            return tooltip + "\n\n" + T("OrderedWork.Equipment.Editor.AddedActions",
                "Left-click pin; drag ≡ to reorder; right-click or double-click remove.");
        }

        private void DrawInventoryCandidates(Rect area)
        {
            Widgets.Label(new Rect(area.x, area.y, area.width, UiSpacing.CompactRowHeight),
                T("OrderedWork.Equipment.Editor.InventoryCandidates", "Choose inventory item"));
            Rect searchRect = new Rect(area.x, area.y + UiSpacing.SectionBodyOffset, area.width, UiSpacing.ControlHeight);
            inventorySearch = UiSearchField.Draw(searchRect, inventorySearch,
                T("OrderedWork.Equipment.Editor.InventorySearchTip", "Search inventory items."));
            float filterTop = area.y + 50f;
            InventoryGroup? targetGroup = ResolveSelectedInventoryGroup();
            bool handGroup = targetGroup?.EquipInHand == true;
            EquipmentAddableCategory allowed = handGroup
                ? EquipmentAddableCategory.Primary
                : EquipmentAddableCategory.All;
            EquipmentAddableCategory filter = handGroup
                ? EquipmentAddableCategory.Primary
                : addableCategory;
            EquipmentAddableCategory nextFilter = EquipmentAddableFilterBar.Draw(
                new Rect(area.x, filterTop, area.width, EquipmentAddableFilterBar.Height),
                filter, allowed, false, true);
            if (!handGroup)
            {
                addableCategory = nextFilter;
            }
            float listTop = filterTop + EquipmentAddableFilterBar.Height + UiSpacing.Micro;
            Rect list = new Rect(area.x, listTop, area.width, Mathf.Max(0f, area.yMax - listTop));
            string term = (inventorySearch ?? "").Trim();
            List<ThingDef> candidates = DefDatabase<ThingDef>.AllDefsListForReading
                .Where(def => def.EverHaulable && !def.IsCorpse)
                .Where(def => EquipmentAddableCategoryRules.Allows(
                    handGroup ? EquipmentAddableCategory.Primary : addableCategory,
                    allowed, def.defName))
                .Where(def => set == null || (!EquipmentInventoryRules.HasDef(set, def.defName)))
                .Where(def => !handGroup || EquipmentInventoryRules.IsHandEquippable(def.defName))
                .Where(def => string.IsNullOrEmpty(term)
                    || def.defName.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0
                    || def.label.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0)
                .OrderBy(def => def.label)
                .ThenBy(def => def.defName, StringComparer.Ordinal)
                .Take(300)
                .ToList();

            UiScrollPane.Draw(list, ref availableScroll, Mathf.Max(list.height, candidates.Count * (UiCard.RowHeight(false) + UiSpacing.Pad) + UiSpacing.Pad), availableScrollOwner,
                delegate(Rect view)
                {
                    UiRows rows = new UiRows(view, UiCard.RowHeight(false), UiSpacing.Pad);
                    foreach (ThingDef def in candidates)
                    {
                        Rect row = rows.Next();
                        BlockWindowDragOver(row);
                        bool hovered = Mouse.IsOver(row);
                        if (Event.current.type == EventType.MouseDown && Event.current.button == 1
                            && Mouse.IsOver(row))
                        {
                            AssignInventory(def.defName);
                            Event.current.Use();
                            break;
                        }
                        if (Event.current.type == EventType.MouseDown && Event.current.button == 0
                            && Event.current.clickCount >= 2 && Mouse.IsOver(row))
                        {
                            AssignInventory(def.defName);
                            Event.current.Use();
                            break;
                        }
                        if (DrawCandidateCard(row, def.defName, def.LabelCap.ToString(),
                            hovered ? BuildInventoryTooltip(def.defName, null) : null, hovered))
                        {
                            metadataState.SelectedDefName = def.defName;
                        }
                    }
                }, true, Mathf.Max(list.width, 280f));
        }

        private string BuildInventoryTooltip(string defName, InventoryGroup? group)
        {
            ThingDef? def = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
            string tooltip = def == null
                ? defName
                : def.LabelCap + "\n\n" + def.description;
            if (group != null)
            {
                tooltip += "\n" + T("OrderedWork.Equipment.Quantity", "Quantity")
                    + ": " + group.Count;
                if (group.EquipInHand)
                {
                    tooltip += "\n" + T("OrderedWork.Equipment.Editor.GroupHandLabel", "Hand group");
                }
                tooltip += "\n" + T("OrderedWork.Equipment.Editor.Alternatives", "Alternatives") + ":";
                foreach (InventoryAlternative alternative in group.Alternatives
                    .Where(value => value != null)
                    .OrderBy(value => value.Priority))
                {
                    tooltip += "\n  " + DefLabel(alternative.DefName)
                        + " — " + AlternativeStateLabel(group, alternative.DefName);
                }
            }
            else if (set != null)
            {
                InventoryGroup? found = set.Inventory.FirstOrDefault(value => value != null
                    && value.Alternatives.Any(alternative =>
                        string.Equals(alternative.DefName, defName, StringComparison.Ordinal)));
                if (found != null)
                {
                    tooltip += "\n" + T("OrderedWork.Equipment.Quantity", "Quantity")
                        + ": " + found.Count;
                }
            }
            return tooltip + "\n\n" + (group != null
                ? T("OrderedWork.Equipment.Editor.OpenGroupTip",
                    "Click to open the group and edit its alternatives.")
                    + "\n" + T("OrderedWork.Equipment.Editor.GroupCellActions",
                        "Double-click toggles primary; right-click opens actions.")
                : T("OrderedWork.Equipment.Editor.InventoryTooltip",
                    "Left-click select; double-click or right-click add."));
        }

        /// <summary>
        /// Def state inside a group list (R16): disabled when the resolved plan
        /// deactivated the alternative, extra when the pawn holds surplus copies,
        /// and no label for the default pick. The row state comes from the shared
        /// Core builder so the editor and the pawn tab classify identically.
        /// </summary>
        private string AlternativeStateLabel(InventoryGroup group, string defName)
        {
            InventoryLocalRow? row = GroupLocalRows(group).FirstOrDefault(value =>
                string.Equals(value.DefName, defName, StringComparison.Ordinal));
            if (row == null || (!row.Disabled && !row.Extra))
            {
                return T("OrderedWork.Equipment.GroupState.Default", "default");
            }
            return row.Disabled
                ? T("OrderedWork.Equipment.GroupState.Disabled", "disabled")
                : T("OrderedWork.Equipment.GroupState.Extra", "extra");
        }

        /// <summary>
        /// N25/N28: local rows of one inventory group, built by the same Core row
        /// builder the pawn tab uses so the order and per-def state stay identical.
        /// </summary>
        private List<InventoryLocalRow> GroupLocalRows(InventoryGroup? group)
        {
            if (group == null)
            {
                return new List<InventoryLocalRow>();
            }
            InventoryPlanEntry? entry = effectivePlan?.InventoryEntries.FirstOrDefault(value =>
                value != null
                && string.Equals(value.GroupId, group.Id, StringComparison.Ordinal));
            List<InventoryLocalPlanState> planStates =
                EquipmentInventoryViewRules.BuildPlanStates(entry);
            List<string> baseDefs = (group.Alternatives ?? new List<InventoryAlternative>())
                .Where(value => value != null && !string.IsNullOrWhiteSpace(value.DefName))
                .OrderBy(value => value.Priority)
                .Select(value => value.DefName)
                .ToList();
            return EquipmentInventoryViewRules.BuildOwnedLocalRows(baseDefs, planStates, null);
        }
    }

    /// <summary>
    /// R20 S3: pure click rule for inventory group cards. A selected inventory
    /// group only collapses back to Global when the Added panel is already on
    /// Local; clicking it from Global opens its Local row list.
    /// </summary>
    public static class EquipmentInventoryLocalNavigation
    {
        public static bool ShouldCollapseSelection(bool isInventory, bool addedGlobal,
            string? entryKey, string groupKey)
        {
            return isInventory && !addedGlobal
                && string.Equals(entryKey, groupKey, StringComparison.Ordinal);
        }
    }
}
