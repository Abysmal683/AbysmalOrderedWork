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
                Widgets.Label(list, T("AbysmalOrderedWork.Equipment.Editor.NoInventory", "No inventory items."));
                return;
            }

            string topDef = group.PrimaryDefName;
            Rect header = new Rect(list.x, list.y, list.width, UiSpacing.ControlHeight);
            Widgets.LabelEllipses(new Rect(header.x, header.y,
                    Mathf.Max(0f, header.width - 90f), header.height),
                LocalGroupLabel(group, topDef));
            Rect minus = new Rect(header.xMax - 82f, header.y, 20f, 18f);
            Rect value = new Rect(minus.xMax + UiSpacing.Pad, header.y, 30f, 18f);
            Rect plus = new Rect(value.xMax + UiSpacing.Pad, header.y, 20f, 18f);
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
                Widgets.Label(content, T("AbysmalOrderedWork.Equipment.Editor.NoAdded",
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
                }, true, Mathf.Max(content.width, 240f), inventoryLocalDrag.IsAny);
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

    }
}
