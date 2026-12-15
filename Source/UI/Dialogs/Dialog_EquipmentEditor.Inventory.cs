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
            addedLocalCellDrag.Cancel();
            addedLocalWeaponDrag.Cancel();
            addedLocalGroupDrag.Cancel();
            addedLocalGroupHeaderDrag.Cancel();
            addedLocalGroupCell = null;
        }

        private void BlockWindowDragOver(Rect rect)
        {
            windowDragPriority.BlockOver(rect);
        }


        private void DrawInventory(Rect area)
        {
            Widgets.Label(new Rect(area.x, area.y, area.width, 20f),
                T("OrderedWork.Equipment.Editor.InventoryTitle", "Inventory"));
            if (set == null)
            {
                return;
            }

            if (inventoryPicker)
            {
                UiBorder.Draw(area, UiBorderStyle.Standard, true);
            }
            Rect list = new Rect(area.x, area.y + 22f, area.width, Mathf.Max(0f, area.height - 22f));
            List<InventoryGroup> groups = InventoryGroupsInExecutionOrder();
            inventoryCardDropHandled = false;
            if (Event.current.type == EventType.MouseUp
                && inventoryCardDrag.TryComplete(out UiDragResult cardDrop))
            {
                inventoryCardDropHandled = true;
                ApplyInventoryCardDrop(groups, cardDrop);
            }
            int count = groups.Count + 1;
            // Reserve the vertical gutter while laying out cards so they never sit under the bar.
            float gridWidth = Mathf.Max(0f, list.width - 16f);
            Rect gridArea = new Rect(0f, 0f, gridWidth, list.height);
            int columns = UiFlowGrid.Columns(gridArea);
            float size = UiFlowGrid.CellSize(gridArea, columns);
            float contentHeight = UiFlowGrid.ContentHeight(count, columns, size);
            UiScrollPane.Draw(list, ref inventoryScroll, contentHeight, inventoryScrollOwner,
                delegate(Rect view)
                {
                    for (int i = 0; i < groups.Count; i++)
                    {
                        DrawInventoryCard(view, i, columns, size, groups[i]);
                    }
                    DrawAddInventoryCard(view, groups.Count, columns, size);
                }, true, 0f, false, inventoryCardDrag.IsAny);
            DrawInventoryCardGhost();
        }

        private void DrawInventoryCardGhost()
        {
            if (!inventoryCardDrag.Active || string.IsNullOrEmpty(inventoryCardDrag.SourceKey))
            {
                return;
            }
            InventoryGroup? group = FindInventoryGroup(inventoryCardDrag.SourceKey!);
            string defName = group?.PrimaryDefName ?? "";
            UiDragGhost.DrawFloating(ApparelIconResolver.IconOf(defName),
                DefLabel(defName), Event.current.mousePosition);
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
            if (!result.Before) targetExec++;
            if (sourceExec >= 0 && sourceExec < targetExec) targetExec--;
            bool moved = EquipmentSetEditing.MoveExecutionEntry(set, sourceEntry.Key, targetExec);
            if (moved)
            {
                dirty = true;
            }
            OrderedWorkMod.DebugLog("[OrderedWork][RowDrag:inventory-card] apply moved=" + moved
                + " source=" + sourceId + ":" + sourceExec
                + " target=" + targetId + ":" + targetExec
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

        private string? InventoryExecutionKey(string groupId)
        {
            return EquipmentSetEditing.EnsureExecutionEntry(set!, groupId).Key;
        }

        private void DrawInventoryCard(Rect view, int index, int columns, float size, InventoryGroup group)
        {
            Rect card = UiFlowGrid.Cell(view, index, columns, size);
            BlockWindowDragOver(card);
            bool hovered = Mouse.IsOver(card);
            bool isTarget = inventoryCardDrag.IsTarget(index);
            if (Event.current.type == EventType.MouseDown && Event.current.button == 1
                && Mouse.IsOver(card))
            {
                RemoveInventoryGroup(group.Id);
                Event.current.Use();
                return;
            }

            string topDef = group.PrimaryDefName;
            UiCard.Draw(card, "", null, false,
                ApparelIconResolver.IconOf(topDef),
                hovered && !inventoryCardDrag.Active
                    ? BuildInventoryTooltip(topDef, group) : null,
                isTarget ? UiColors.SelectionGreen : null,
                null, false);

            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.UpperLeft;
            Color oldColor = GUI.color;
            GUI.color = UiColors.DisabledText;
            Widgets.Label(new Rect(card.x + UiSpacing.Micro, card.y + 1f, Mathf.Max(0f, card.width - 22f), UiSpacing.LargeGap),
                AlternativeBadgeText(group));
            Text.Anchor = TextAnchor.UpperRight;
            GUI.color = UiColors.WarningText;
            Widgets.Label(new Rect(card.x + UiSpacing.Micro, card.y + 1f, Mathf.Max(0f, card.width - UiSpacing.Pad), UiSpacing.LargeGap),
                group.Count.ToString());
            GUI.color = oldColor;
            Text.Anchor = TextAnchor.UpperLeft;
            Text.Font = GameFont.Small;

            Rect handToggle = new Rect(card.xMax - 19f, card.y + 16f, 15f, 15f);
            DrawGroupHandToggle(handToggle, group);

            Rect minus = new Rect(card.x + UiSpacing.Pad, card.yMax - 20f, 20f, 17f);
            Rect plus = new Rect(card.xMax - 23f, card.yMax - 20f, 20f, 17f);
            bool overControls = Mouse.IsOver(minus) || Mouse.IsOver(plus)
                || Mouse.IsOver(handToggle);
            if (Event.current.type == EventType.MouseDown && Event.current.button == 0
                && Mouse.IsOver(card) && !overControls && !inventoryCardDrag.IsAny)
            {
                inventoryCardDrag.Begin(index, group.Id, Event.current.mousePosition);
            }
            else if (inventoryCardDrag.IsAny && Mouse.IsOver(card)
                && index != inventoryCardDrag.SourceIndex)
            {
                inventoryCardDrag.Hover(new UiDragTarget(index, group.Id,
                        Event.current.mousePosition.x < card.center.x),
                    Event.current.mousePosition);
            }
            if (isTarget)
            {
                UiDragGhost.DrawInsertion(card, UiDragAxis.Vertical, inventoryCardDrag.TargetBefore);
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
            if (Widgets.ButtonInvisible(handToggle))
            {
                ToggleGroupHandMark(group);
                Event.current.Use();
                return;
            }
            if (Event.current.type == EventType.MouseUp && !inventoryCardDrag.Active
                && !inventoryCardDropHandled && Mouse.IsOver(card) && !overControls)
            {
                HandleInventoryCardClick(group);
                Event.current.Use();
            }
        }

        private string AlternativeBadgeText(InventoryGroup group)
        {
            return string.Format(T("OrderedWork.Equipment.Editor.AlternativeBadge", "A{0}"),
                Mathf.Max(0, group.Alternatives.Count));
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

        private string AlternativeBadgeTip(InventoryGroup group)
        {
            return string.Format(T("OrderedWork.Equipment.Editor.AlternativeBadgeTip",
                "Alternatives in this group: {0}"), Mathf.Max(0, group.Alternatives.Count))
                + "\n" + T("OrderedWork.Equipment.Editor.OpenGroupTip",
                    "Double-click to open the group and edit its alternatives.");
        }

        private void DrawGroupHandToggle(Rect rect, InventoryGroup group)
        {
            bool marked = group.EquipInHand;
            Widgets.DrawBoxSolid(rect, marked ? UiColors.SelectionGreen : UiColors.Card);
            Color previous = GUI.color;
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleCenter;
            GUI.color = marked ? Color.black : UiColors.DisabledText;
            Widgets.Label(rect, "H");
            GUI.color = previous;
            Text.Anchor = TextAnchor.UpperLeft;
            Text.Font = GameFont.Small;
            TooltipHandler.TipRegion(rect, GroupHandToggleTip(group));
        }

        private string GroupHandToggleTip(InventoryGroup group)
        {
            if (group.EquipInHand)
            {
                return T("OrderedWork.Equipment.Editor.GroupHandOn",
                    "Hand group: one item is equipped in the hand. Click to clear the hand mark.");
            }
            if (!EquipmentInventoryRules.IsHandHomogeneous(group))
            {
                return T("OrderedWork.Equipment.Editor.GroupHandBlockedAlternative",
                    "Cannot be the hand group: it contains a non-hand-equippable alternative.");
            }
            if (set != null && (set.Inventory ?? new List<InventoryGroup>()).Any(other => other != null
                && !ReferenceEquals(other, group)
                && !string.Equals(other.Id, group.Id, StringComparison.Ordinal)
                && other.EquipInHand))
            {
                return T("OrderedWork.Equipment.Editor.GroupHandBlockedExisting",
                    "Cannot be the hand group: another group already is the hand group.");
            }
            return T("OrderedWork.Equipment.Editor.GroupHandOff",
                "Click to equip one item of this group in the hand. At most one hand group; every alternative must be hand-equippable.");
        }

        private void ToggleGroupHandMark(InventoryGroup group)
        {
            if (set == null || group == null)
            {
                return;
            }
            bool mark = !group.EquipInHand;
            if (mark && !EquipmentInventoryRules.IsHandHomogeneous(group))
            {
                Messages.Message(T("OrderedWork.Equipment.Editor.GroupHandBlockedAlternative",
                    "Cannot be the hand group: it contains a non-hand-equippable alternative."),
                    MessageTypeDefOf.RejectInput, false);
                return;
            }
            bool otherHand = (set.Inventory ?? new List<InventoryGroup>()).Any(other => other != null
                && !ReferenceEquals(other, group)
                && !string.Equals(other.Id, group.Id, StringComparison.Ordinal)
                && other.EquipInHand);
            if (mark && otherHand)
            {
                Messages.Message(T("OrderedWork.Equipment.Editor.GroupHandBlockedExisting",
                    "Cannot be the hand group: another group already is the hand group."),
                    MessageTypeDefOf.RejectInput, false);
                return;
            }
            if (EquipmentSetEditing.SetEquipInHand(set, group, mark))
            {
                dirty = true;
                return;
            }
            if (mark)
            {
                Messages.Message(T("OrderedWork.Equipment.Editor.GroupHandBlockedAlternative",
                    "Cannot be the hand group: it contains a non-hand-equippable alternative."),
                    MessageTypeDefOf.RejectInput, false);
            }
        }

        private void HandleInventoryCardClick(InventoryGroup group)
        {
            float now = Time.realtimeSinceStartup;
            bool doubleClick = string.Equals(lastInventoryCardClickId, group.Id,
                    StringComparison.Ordinal)
                && now - lastInventoryCardClickAt <= 0.35f;
            lastInventoryCardClickId = group.Id;
            lastInventoryCardClickAt = now;
            metadataState.SelectedDefName = group.PrimaryDefName;
            if (doubleClick)
            {
                OpenInventoryCardContext(group);
            }
        }

        private void OpenInventoryCardContext(InventoryGroup group)
        {
            metadataState.SelectedDefName = group.PrimaryDefName;
            EquipmentEntry entry = EquipmentSetEditing.EnsureExecutionEntry(set!, group.Id);
            if (context.IsInventory
                && string.Equals(context.GlobalEntryKey, entry.Key, StringComparison.Ordinal))
            {
                context.ClearSelection(true);
                return;
            }
            EnterInventoryContext(entry, group.PrimaryDefName);
        }

        private void DrawAddInventoryCard(Rect view, int index, int columns, float size)
        {
            Rect card = UiFlowGrid.Cell(view, index, columns, size);
            if (UiCard.Draw(card, "+", null,
                false, null, T("OrderedWork.Equipment.Editor.InventoryAddTip", "Add an item to this set's inventory.")))
            {
                ToggleInventoryContext();
            }
        }

        private void ChangeInventory(InventoryGroup group, int delta)
        {
            if (set == null || group == null)
            {
                return;
            }
            if (EquipmentSetEditing.ChangeGroupCount(set, group, delta))
            {
                dirty = true;
            }
        }

        private void RemoveInventoryGroup(string groupId)
        {
            if (set == null)
            {
                return;
            }
            if (EquipmentSetEditing.RemoveInventoryGroup(set, groupId))
            {
                if (selectedGlobalRowKey == "group:" + groupId)
                {
                    selectedGlobalRowKey = null;
                }
                metadataState.SelectedDefName = null;
                dirty = true;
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
                return;
            }
            InventoryGroup? created = EquipmentSetEditing.AddInventoryGroup(set, defName);
            if (created == null)
            {
                return;
            }
            metadataState.SelectedDefName = defName;
            dirty = true;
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

        private void ApplyInventoryLocalDrop(List<EquipmentEntry> entries,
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
            if (EquipmentSetEditing.MoveExecutionEntry(set, sourceEntry.Key, targetExec))
            {
                dirty = true;
            }
        }

        private void DrawAddedLocalInventory(Rect list)
        {
            if (set == null)
            {
                return;
            }
            string term = (addedSearch ?? "").Trim();
            List<EquipmentEntry> entries = set.ExecutionOrder
                .Where(entry => entry?.Kind == EquipmentEntryKind.InventoryGroup)
                .Where(entry =>
                {
                    InventoryGroup? group = FindInventoryGroup(entry.GroupId);
                    if (group == null)
                    {
                        return false;
                    }
                    if (string.IsNullOrEmpty(term))
                    {
                        return true;
                    }
                    return group.Alternatives.Any(alternative =>
                        alternative.DefName.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0
                        || DefLabel(alternative.DefName).IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0);
                })
                .ToList();
            if (entries.Count == 0)
            {
                Widgets.Label(list, T("OrderedWork.Equipment.Editor.NoInventory", "No inventory items."));
                return;
            }

            if (Event.current.type == EventType.MouseUp
                && inventoryLocalDrag.TryComplete(out UiDragResult localDrop))
            {
                ApplyInventoryLocalDrop(entries, localDrop);
            }
            UiScrollPane.Draw(list, ref inventoryLocalScroll, Mathf.Max(list.height, entries.Count * 34f + UiSpacing.Pad),
                inventoryLocalScrollOwner,
                delegate(Rect view)
                {
                    UiRows rows = new UiRows(view, 30f, UiSpacing.Pad);
                    for (int i = 0; i < entries.Count; i++)
                    {
                        EquipmentEntry entry = entries[i];
                        InventoryGroup? group = FindInventoryGroup(entry.GroupId);
                        if (group == null)
                        {
                            continue;
                        }
                        string topDef = group.PrimaryDefName;
                        Rect row = rows.Next();
                        bool hovered = Mouse.IsOver(row);
                        bool isTarget = inventoryLocalDrag.IsTarget(i);
                        if (Event.current.type == EventType.MouseDown && Event.current.button == 1
                            && Mouse.IsOver(row))
                        {
                            RemoveInventoryGroup(group.Id);
                            Event.current.Use();
                            break;
                        }
                        if (Event.current.type == EventType.MouseDown && Event.current.button == 0
                            && Mouse.IsOver(row) && !inventoryLocalDrag.IsAny)
                        {
                            inventoryLocalDrag.Begin(i, entry.Key, Event.current.mousePosition);
                        }
                        else if (inventoryLocalDrag.IsAny && Mouse.IsOver(row))
                        {
                            inventoryLocalDrag.Hover(new UiDragTarget(i, entry.Key,
                                    Mouse.IsOver(new Rect(row.x, row.y, row.width, row.height / UiSpacing.Micro))),
                                Event.current.mousePosition);
                        }

                        DrawLocalRow(row, topDef, LocalGroupLabel(group, topDef),
                            hovered && !inventoryLocalDrag.Active
                            ? BuildInventoryTooltip(topDef, group) : null,
                            hovered || isTarget, false, false, false);
                        if (isTarget)
                        {
                            UiDragGhost.DrawInsertion(row, UiDragAxis.Horizontal,
                                inventoryLocalDrag.TargetBefore);
                        }
                        // R3: the group row carries the alternative badge; the count
                        // control lives in the global execution row.
                        Text.Font = GameFont.Tiny;
                        Text.Anchor = TextAnchor.UpperRight;
                        Color old = GUI.color;
                        GUI.color = UiColors.DisabledText;
                        Rect badge = new Rect(row.xMax - 44f, row.y + UiSpacing.Pad, 38f, UiSpacing.LargeGap);
                        Widgets.Label(badge, AlternativeBadgeText(group));
                        GUI.color = old;
                        Text.Anchor = TextAnchor.UpperLeft;
                        Text.Font = GameFont.Small;
                        TooltipHandler.TipRegion(badge, AlternativeBadgeTip(group));
                        bool dragPending = inventoryLocalDrag.Active;
                        if (!dragPending && Widgets.ButtonInvisible(row))
                        {
                            metadataState.SelectedDefName = topDef;
                        }
                    }
                }, true, Mathf.Max(list.width, 220f), false, inventoryLocalDrag.IsAny);
            if (inventoryLocalDrag.Active && inventoryLocalDrag.SourceIndex >= 0
                && inventoryLocalDrag.SourceIndex < entries.Count)
            {
                EquipmentEntry sourceEntry = entries[inventoryLocalDrag.SourceIndex];
                InventoryGroup? group = FindInventoryGroup(sourceEntry.GroupId);
                string sourceDef = group?.PrimaryDefName ?? "";
                UiDragGhost.DrawFloating(ApparelIconResolver.IconOf(sourceDef),
                    DefLabel(sourceDef), Event.current.mousePosition);
            }
        }

        private void DrawInventoryCandidates(Rect area)
        {
            Widgets.Label(new Rect(area.x, area.y, area.width, 20f),
                T("OrderedWork.Equipment.Editor.InventoryCandidates", "Choose inventory item"));
            Rect searchRect = new Rect(area.x, area.y + 22f, area.width, 24f);
            inventorySearch = UiSearchField.Draw(searchRect, inventorySearch,
                T("OrderedWork.Equipment.Editor.InventorySearchTip", "Search inventory items."));
            float filterTop = area.y + 50f;
            addableCategory = EquipmentAddableFilterBar.Draw(
                new Rect(area.x, filterTop, area.width, EquipmentAddableFilterBar.Height),
                addableCategory, EquipmentAddableCategory.All, false);
            float listTop = filterTop + EquipmentAddableFilterBar.Height + UiSpacing.Micro;
            Rect list = new Rect(area.x, listTop, area.width, Mathf.Max(0f, area.yMax - listTop));
            string term = (inventorySearch ?? "").Trim();
            InventoryGroup? targetGroup = ResolveSelectedInventoryGroup();
            bool handGroup = targetGroup?.EquipInHand == true;
            List<ThingDef> candidates = DefDatabase<ThingDef>.AllDefsListForReading
                .Where(def => def.EverHaulable && !def.IsCorpse)
                .Where(def => EquipmentAddableCategoryRules.Allows(addableCategory,
                    EquipmentAddableCategory.All, def.defName))
                .Where(def => set == null || (!EquipmentInventoryRules.HasDef(set, def.defName)))
                .Where(def => !handGroup || EquipmentDefRules.IsHandEquippable(def.defName))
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
                    "Double-click to open the group and edit its alternatives.")
                : T("OrderedWork.Equipment.Editor.InventoryTooltip",
                    "Left-click select; double-click or right-click add."));
        }

        /// <summary>
        /// Def state inside a group list (R16): disabled when the resolved plan
        /// deactivated the alternative, extra when the pawn holds surplus copies,
        /// and no label for the default pick.
        /// </summary>
        private string AlternativeStateLabel(InventoryGroup group, string defName)
        {
            InventoryPlanEntry? entry = effectivePlan?.InventoryEntries.FirstOrDefault(value =>
                value != null
                && string.Equals(value.GroupId, group.Id, StringComparison.Ordinal));
            if (entry == null)
            {
                return T("OrderedWork.Equipment.GroupState.Default", "default");
            }
            int remaining = Math.Max(0, entry.Target);
            foreach (InventoryAlternativeState alternative in entry.OrderedAlternatives)
            {
                if (alternative == null)
                {
                    continue;
                }
                if (!alternative.Active)
                {
                    if (string.Equals(alternative.DefName, defName, StringComparison.Ordinal))
                    {
                        return T("OrderedWork.Equipment.GroupState.Disabled", "disabled");
                    }
                    continue;
                }
                int available = Math.Max(0, alternative.Carried)
                    + Math.Max(0, alternative.Equipped);
                int used = Math.Min(remaining, available);
                remaining -= used;
                if (string.Equals(alternative.DefName, defName, StringComparison.Ordinal))
                {
                    return available > used
                        ? T("OrderedWork.Equipment.GroupState.Extra", "extra")
                        : T("OrderedWork.Equipment.GroupState.Default", "default");
                }
            }
            return T("OrderedWork.Equipment.GroupState.Default", "default");
        }
    }
}
