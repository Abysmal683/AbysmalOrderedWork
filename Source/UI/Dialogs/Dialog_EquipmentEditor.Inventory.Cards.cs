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
            AbysmalOrderedWorkMod.DebugLog("[AbysmalOrderedWork][RowDrag:inventory-card] apply moved=" + moved
                + " source=" + sourceId + ":" + sourceExec
                + " target=" + targetId + ":" + moveIndex
                + " before=" + result.Before, AbysmalOrderedWorkLogCategory.Equipment);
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
            const float cardInnerPad = UiSpacing.RowPadding;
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
            TooltipHandler.TipRegion(minus, T("AbysmalOrderedWork.Equipment.QuantityStepTip",
                "Shift x10 · Ctrl x100 · Ctrl+Shift x1000."));
            TooltipHandler.TipRegion(plus, T("AbysmalOrderedWork.Equipment.QuantityStepTip",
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
            return string.Format(T("AbysmalOrderedWork.Equipment.Editor.AlternativeBadge", "A{0}"),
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
            string defaultState = T("AbysmalOrderedWork.Equipment.GroupState.Default", "default");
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
                        ? T("AbysmalOrderedWork.Equipment.Editor.RemovePrimary", "Remove primary")
                        : T("AbysmalOrderedWork.Equipment.Editor.MakePrimary", "Make primary"),
                    delegate { ToggleGroupPrimary(group); }),
                new FloatMenuOption(
                    T("AbysmalOrderedWork.Equipment.Editor.Delete", "Delete"),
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
                Messages.Message(T("AbysmalOrderedWork.Equipment.Editor.GroupHandBlockedAlternative",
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
                T("AbysmalOrderedWork.Equipment.Editor.AddGroupTip", "Create a new inventory group."));
            if (Widgets.ButtonInvisible(card))
            {
                CreateInventoryGroupAndOpen();
            }
        }

    }
}
