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
                T("AbysmalOrderedWork.Equipment.Editor.InventoryTitle", "Inventory"));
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
            float gridWidth = Mathf.Max(0f, list.width - UiSpacing.Large);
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
                }, true, 0f, inventoryCardDrag.IsAny);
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
            const float cardInnerPad = UiSpacing.RowPadding;
            float innerWidth = Mathf.Max(0f, card.width - cardInnerPad * 2f);
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.UpperLeft;
            Color oldColor = GUI.color;
            GUI.color = UiColors.DisabledText;
            Widgets.Label(new Rect(card.x + cardInnerPad, card.y + UiSpacing.Pad,
                Mathf.Max(0f, innerWidth - 20f), UiSpacing.LargeGap),
                AlternativeBadgeText(group));
            Text.Anchor = TextAnchor.UpperRight;
            GUI.color = UiColors.WarningText;
            Widgets.Label(new Rect(card.x + cardInnerPad, card.y + UiSpacing.Pad,
                innerWidth, UiSpacing.LargeGap), CounterDisplayText(group.Count));
            GUI.color = oldColor;
            Text.Anchor = TextAnchor.LowerCenter;
            GUI.color = UiColors.DisabledText;
            Widgets.LabelEllipses(new Rect(card.x + 3f, card.yMax - 15f,
                Mathf.Max(0f, card.width - UiSpacing.RowPadding), 13f),
                string.IsNullOrEmpty(defName) ? DefLabel(topDef) : DefLabel(defName));
            GUI.color = oldColor;
            Text.Anchor = TextAnchor.UpperLeft;
            Text.Font = GameFont.Small;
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
