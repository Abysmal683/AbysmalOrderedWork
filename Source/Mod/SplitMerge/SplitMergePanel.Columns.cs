using System;
using System.Collections.Generic;
using System.Linq;
using OrderedWork.Config;
using OrderedWork.UI;
using OrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;

namespace OrderedWork
{
    internal sealed partial class SplitMergePanel
    {
        internal void DrawMergeDestinationColumn(Rect area, List<string>? existingNames, List<string>? incomingNames, ref float scroll)
        {
            Widgets.DrawBoxSolid(area, UiColors.ColumnBackground);

            int fixedCount = existingNames != null ? existingNames.Count : 0;
            int incomingCount = incomingNames != null ? incomingNames.Count : 0;
            Event current = Event.current;
            Vector2 mouse = current.mousePosition;
            if (DragState.IsAny)
            {
                DragState.UpdateMoved(mouse, UiSpacing.Pad);
            }
            bool dragInMode = DragState.IsAny && DragMoved && dragMergeMode;
            bool bodyMode = UiDragGhost.DestinationBodyEnabled;
            int sourceIndex = -1;
            if (dragInMode && !DragFromOrigin
                && DragState.SourceIndex >= 0 && DragState.SourceIndex < incomingCount)
            {
                sourceIndex = DragState.SourceIndex;
            }
            bool destTarget = dragInMode && DragState.Active
                && SplitMergeDragKeys.IsDestTarget(DragState.TargetKey);
            int gapIndex = bodyMode && destTarget
                ? UiDragGap.InsertIndex(DragState.TargetIndex, DragState.TargetBefore)
                : UiDragGap.NoGap;
            if (gapIndex > incomingCount)
            {
                gapIndex = incomingCount;
            }
            if (gapIndex < 0)
            {
                gapIndex = UiDragGap.NoGap;
            }
            int visibleGapIndex = UiDragGap.VisibleGapIndex(gapIndex, sourceIndex);
            int visibleCount = UiDragGap.VisibleCount(incomingCount, gapIndex, sourceIndex);
            int slots = UiDragGap.SlotCount(incomingCount, gapIndex, sourceIndex);
            int totalSlots = fixedCount + slots;
            float maxScroll = totalSlots > 0
                ? Mathf.Max(0f, totalSlots * SplitMergeRowHeight - area.height)
                : 0f;
            float contentWidth = area.width - (maxScroll > 0f ? SplitMergeScrollbarWidth + UiSpacing.Micro : 0f);
            Rect track = new Rect(area.xMax - SplitMergeScrollbarWidth, area.y, SplitMergeScrollbarWidth, area.height);

            HandleColumnWheel(area, track, maxScroll, ref scroll);
            HandleColumnScrollbarInput(2, track, area.height, maxScroll, ref scroll);
            ClampColumnScroll(maxScroll, ref scroll);

            if (fixedCount + incomingCount == 0 && totalSlots == 0)
            {
                Widgets.Label(
                    new Rect(area.x + UiSpacing.RowPadding, area.y + UiSpacing.Pad, contentWidth - UiSpacing.MediumLarge, area.height - UiSpacing.Small),
                    OrderedWorkMod.ConfigText("OrderedWork.Config.SplitMerge.DragTarget", "Select a target, then drag origin givers here."));
                DrawColumnScrollbar(track, area.height, maxScroll, scroll, 2);
                MergeDropIndex = -1;
                return;
            }

            bool overArea = area.Contains(mouse);
            bool targetUpdated = false;
            bool gapSlotUnderMouse = false;
            string gapLabel = gapIndex != UiDragGap.NoGap ? DragPreviewLabel() : "";

            for (int i = 0; i < fixedCount; i++)
            {
                float y = area.y + i * SplitMergeRowHeight - scroll;
                if (y + SplitMergeRowHeight <= area.y || y >= area.yMax)
                {
                    continue;
                }
                string name = existingNames![i] ?? "";
                Rect row = new Rect(area.x + UiSpacing.Pad, y, contentWidth - UiSpacing.RowPadding, SplitMergeRowHeight - UiSpacing.Micro);
                UiZebra.Draw(row, i);
                DrawSplitMergeRow(row, (i + 1) + ". " + name, true,
                    OrderedWorkMod.ConfigText("OrderedWork.Config.SplitMerge.Fixed", "(fixed)"), false);
            }

            int incomingSlot = 0;
            for (int j = 0; j < incomingCount; j++)
            {
                if (UiDragGap.Hidden(j, sourceIndex, gapIndex))
                {
                    continue;
                }
                int visibleIndex = UiDragGap.VisibleIndex(j, sourceIndex, gapIndex);
                if (gapIndex != UiDragGap.NoGap && visibleIndex == visibleGapIndex)
                {
                    float gapY = area.y + (fixedCount + incomingSlot) * SplitMergeRowHeight - scroll;
                    Rect gapRect = new Rect(area.x + UiSpacing.Pad, gapY,
                        contentWidth - UiSpacing.RowPadding, SplitMergeRowHeight - UiSpacing.Micro);
                    if (gapY + SplitMergeRowHeight > area.y && gapY < area.yMax)
                    {
                        UiDragGhost.DrawDestination(gapRect, UiDragAxis.Horizontal, true, true,
                            null, gapLabel);
                    }
                    if (overArea && gapRect.Contains(mouse))
                    {
                        gapSlotUnderMouse = true;
                    }
                    incomingSlot++;
                }

                float y = area.y + (fixedCount + incomingSlot) * SplitMergeRowHeight - scroll;
                Rect row = new Rect(area.x + UiSpacing.Pad, y, contentWidth - UiSpacing.RowPadding, SplitMergeRowHeight - UiSpacing.Micro);
                if (y + SplitMergeRowHeight > area.y && y < area.yMax)
                {
                    string name = incomingNames![j] ?? "";
                    UiZebra.Draw(row, fixedCount + j);
                    if (dragInMode && overArea && row.Contains(mouse))
                    {
                        DragState.Hover(new UiDragTarget(j, SplitMergeDragKeys.DestKey(name),
                                UiDragGhost.IsBefore(row, UiDragAxis.Horizontal, mouse)),
                            mouse);
                        targetUpdated = true;
                    }
                    bool source = dragInMode && !DragFromOrigin
                        && DragState.SourceIndex == j
                        && string.Equals(SplitMergeDragKeys.GiverName(DragState.SourceKey), name, StringComparison.Ordinal);
                    bool lineTargetRow = !bodyMode && dragInMode && DragState.Active
                        && SplitMergeDragKeys.IsDestTarget(DragState.TargetKey)
                        && !string.Equals(DragState.TargetKey, SplitMergeDragKeys.DestTopKey, StringComparison.Ordinal)
                        && !string.Equals(DragState.TargetKey, SplitMergeDragKeys.DestEndKey, StringComparison.Ordinal)
                        && DragState.TargetIndex == j
                        && string.Equals(DragState.TargetKey, SplitMergeDragKeys.DestKey(name), StringComparison.Ordinal);
                    int position = fixedCount + j + 1;
                    DrawSplitMergeRow(row, position + ". " + name, false, null, true, source, lineTargetRow);
                    if (lineTargetRow)
                    {
                        UiDragGhost.DrawDestination(row, UiDragAxis.Horizontal,
                            DragState.TargetBefore, false);
                    }
                    if (!source && !DragState.IsAny)
                    {
                        TooltipHandler.TipRegion(row, OrderedWorkMod.GiverTooltip(DefDatabase<WorkGiverDef>.GetNamedSilentFail(name)));
                    }
                    if (!DragState.IsAny
                        && current.type == EventType.MouseDown
                        && current.button == 0
                        && row.Contains(mouse))
                    {
                        BeginDrag(false, true, j, name);
                        current.Use();
                    }
                }
                incomingSlot++;
            }

            if (gapIndex != UiDragGap.NoGap && visibleGapIndex == visibleCount)
            {
                float gapY = area.y + (fixedCount + incomingSlot) * SplitMergeRowHeight - scroll;
                Rect gapRect = new Rect(area.x + UiSpacing.Pad, gapY,
                    contentWidth - UiSpacing.RowPadding, SplitMergeRowHeight - UiSpacing.Micro);
                if (gapY + SplitMergeRowHeight > area.y && gapY < area.yMax)
                {
                    UiDragGhost.DrawDestination(gapRect, UiDragAxis.Horizontal, true, true,
                        null, gapLabel);
                }
                if (overArea && gapRect.Contains(mouse))
                {
                    gapSlotUnderMouse = true;
                }
                incomingSlot++;
            }

            if (dragInMode && overArea && !targetUpdated && !gapSlotUnderMouse)
            {
                float incomingTop = area.y + fixedCount * SplitMergeRowHeight - scroll;
                if (mouse.y < incomingTop)
                {
                    DragState.Hover(new UiDragTarget(0, SplitMergeDragKeys.DestTopKey, true), mouse);
                }
                else
                {
                    DragState.Hover(new UiDragTarget(
                            incomingCount > 0 ? incomingCount - 1 : 0,
                            SplitMergeDragKeys.DestEndKey,
                            incomingCount <= 0),
                        mouse);
                }
            }

            if (!bodyMode && dragInMode && DragState.Active
                && SplitMergeDragKeys.IsDestTarget(DragState.TargetKey))
            {
                if (string.Equals(DragState.TargetKey, SplitMergeDragKeys.DestTopKey, StringComparison.Ordinal))
                {
                    float topY = area.y + fixedCount * SplitMergeRowHeight - scroll;
                    Rect anchor = new Rect(area.x + UiSpacing.Pad, topY,
                        contentWidth - UiSpacing.RowPadding, SplitMergeRowHeight - UiSpacing.Micro);
                    UiDragGhost.DrawDestination(anchor, UiDragAxis.Horizontal, true, false);
                }
                else if (string.Equals(DragState.TargetKey, SplitMergeDragKeys.DestEndKey, StringComparison.Ordinal))
                {
                    float endY = area.y + (fixedCount + incomingSlot) * SplitMergeRowHeight - scroll;
                    Rect anchor = new Rect(area.x + UiSpacing.Pad, endY,
                        contentWidth - UiSpacing.RowPadding, SplitMergeRowHeight - UiSpacing.Micro);
                    UiDragGhost.DrawDestination(anchor, UiDragAxis.Horizontal, true, false);
                }
            }

            MergeDropIndex = dragInMode && DragState.Active
                && SplitMergeDragKeys.IsDestTarget(DragState.TargetKey)
                ? UiDragGap.InsertIndex(DragState.TargetIndex, DragState.TargetBefore)
                : -1;
            DrawColumnScrollbar(track, area.height, maxScroll, scroll, 2);
        }

        internal void DrawGiverColumn(
            Rect area,
            List<string> names,
            HashSet<string> draftNames,
            bool originSide,
            bool mergeMode,
            ref float scroll,
            string? draftMarker,
            int columnId)
        {
            Widgets.DrawBoxSolid(area, UiColors.ColumnBackground);

            Event current = Event.current;
            Vector2 mouse = current.mousePosition;
            if (DragState.IsAny)
            {
                DragState.UpdateMoved(mouse, UiSpacing.Pad);
            }
            int count = names != null ? names.Count : 0;
            bool hasRows = count > 0;
            bool dragInThisMode = DragState.IsAny && DragMoved && dragMergeMode == mergeMode;
            bool bodyMode = UiDragGhost.DestinationBodyEnabled;

            if (!originSide && area.Contains(mouse) && DragState.IsAny)
            {
                if (dragInThisMode && DragFromOrigin)
                {
                    DragState.Hover(new UiDragTarget(count, SplitMergeDragKeys.DestEndKey, true), mouse);
                }
                else
                {
                    DragState.ClearTarget();
                }
            }

            bool destTarget = !originSide && dragInThisMode && DragFromOrigin
                && DragState.Active && SplitMergeDragKeys.IsDestTarget(DragState.TargetKey);
            int gapIndex = destTarget && bodyMode
                ? UiDragGap.InsertIndex(DragState.TargetIndex, DragState.TargetBefore)
                : UiDragGap.NoGap;
            if (gapIndex > count)
            {
                gapIndex = count;
            }
            if (gapIndex < 0)
            {
                gapIndex = UiDragGap.NoGap;
            }
            int visibleGapIndex = UiDragGap.VisibleGapIndex(gapIndex, -1);
            int visibleCount = UiDragGap.VisibleCount(count, gapIndex, -1);
            int slots = UiDragGap.SlotCount(count, gapIndex, -1);
            float maxScroll = slots > 0
                ? Mathf.Max(0f, slots * SplitMergeRowHeight - area.height)
                : 0f;
            float contentWidth = area.width - (maxScroll > 0f ? SplitMergeScrollbarWidth + UiSpacing.Micro : 0f);
            Rect track = new Rect(area.xMax - SplitMergeScrollbarWidth, area.y, SplitMergeScrollbarWidth, area.height);

            HandleColumnWheel(area, track, maxScroll, ref scroll);
            HandleColumnScrollbarInput(columnId, track, area.height, maxScroll, ref scroll);
            ClampColumnScroll(maxScroll, ref scroll);

            if (!hasRows && slots == 0)
            {
                Widgets.Label(
                    new Rect(area.x + UiSpacing.RowPadding, area.y + UiSpacing.Pad, contentWidth - UiSpacing.MediumLarge, area.height - UiSpacing.Small),
                    originSide ? OrderedWorkMod.ConfigText("OrderedWork.Config.SplitMerge.NoGivers", "No givers on this work type.") : OrderedWorkMod.ConfigText("OrderedWork.Config.SplitMerge.DragOrigin", "Drag origin givers here."));
                DrawColumnScrollbar(track, area.height, maxScroll, scroll, columnId);
                return;
            }

            string gapLabel = originSide ? "" : DragPreviewLabel();
            bool originTargetSet = false;
            bool overArea = area.Contains(mouse);
            int slot = 0;
            for (int i = 0; i < count; i++)
            {
                Rect gapRect = default(Rect);
                if (!originSide && gapIndex != UiDragGap.NoGap && i == visibleGapIndex)
                {
                    float gapY = area.y + slot * SplitMergeRowHeight - scroll;
                    gapRect = new Rect(area.x + UiSpacing.Pad, gapY,
                        contentWidth - UiSpacing.RowPadding, SplitMergeRowHeight - UiSpacing.Micro);
                    if (gapY + SplitMergeRowHeight > area.y && gapY < area.yMax)
                    {
                        UiDragGhost.DrawDestination(gapRect, UiDragAxis.Horizontal, true, true,
                            null, gapLabel);
                    }
                    slot++;
                }

                float y = area.y + slot * SplitMergeRowHeight - scroll;
                Rect row = new Rect(area.x + UiSpacing.Pad, y, contentWidth - UiSpacing.RowPadding, SplitMergeRowHeight - UiSpacing.Micro);
                string name = names![i];
                if (y + SplitMergeRowHeight > area.y && y < area.yMax)
                {
                    UiZebra.Draw(row, i);
                    if (originSide && dragInThisMode && !DragFromOrigin && overArea && row.Contains(mouse))
                    {
                        DragState.Hover(new UiDragTarget(i, SplitMergeDragKeys.OriginKey(name), true), mouse);
                        originTargetSet = true;
                    }
                    bool source = dragInThisMode && DragFromOrigin == originSide
                        && DragState.SourceIndex == i
                        && string.Equals(SplitMergeDragKeys.GiverName(DragState.SourceKey), name, StringComparison.Ordinal);
                    bool dropTarget = originSide && dragInThisMode && !DragFromOrigin
                        && DragState.Active && SplitMergeDragKeys.IsOriginTarget(DragState.TargetKey)
                        && DragState.TargetIndex == i
                        && string.Equals(DragState.TargetKey, SplitMergeDragKeys.OriginKey(name), StringComparison.Ordinal);
                    bool inDraft = originSide && draftNames.Contains(name);
                    DrawSplitMergeRow(row, name, inDraft, inDraft ? draftMarker : null, true, source, dropTarget);

                    if (!DragState.IsAny)
                    {
                        TooltipHandler.TipRegion(row, OrderedWorkMod.GiverTooltip(DefDatabase<WorkGiverDef>.GetNamedSilentFail(name)));
                    }

                    if (!DragState.IsAny
                        && current.type == EventType.MouseDown
                        && current.button == 0
                        && row.Contains(mouse))
                    {
                        BeginDrag(originSide, mergeMode, i, name);
                        current.Use();
                    }
                }
                slot++;
            }

            if (!originSide && gapIndex != UiDragGap.NoGap && visibleGapIndex == visibleCount)
            {
                float gapY = area.y + slot * SplitMergeRowHeight - scroll;
                Rect gapRect = new Rect(area.x + UiSpacing.Pad, gapY,
                    contentWidth - UiSpacing.RowPadding, SplitMergeRowHeight - UiSpacing.Micro);
                if (gapY + SplitMergeRowHeight > area.y && gapY < area.yMax)
                {
                    UiDragGhost.DrawDestination(gapRect, UiDragAxis.Horizontal, true, true,
                        null, gapLabel);
                }
                slot++;
            }

            if (!originSide && !bodyMode && destTarget && DragState.Active)
            {
                float endY = area.y + slot * SplitMergeRowHeight - scroll;
                Rect anchor = new Rect(area.x + UiSpacing.Pad, endY,
                    contentWidth - UiSpacing.RowPadding, SplitMergeRowHeight - UiSpacing.Micro);
                UiDragGhost.DrawDestination(anchor, UiDragAxis.Horizontal, true, false);
            }

            if (originSide && overArea && DragState.IsAny && !originTargetSet)
            {
                DragState.ClearTarget();
            }

            DrawColumnScrollbar(track, area.height, maxScroll, scroll, columnId);
        }

        internal string DragPreviewLabel()
        {
            if (!DragState.IsAny)
            {
                return "";
            }
            string giver = SplitMergeDragKeys.GiverName(DragState.SourceKey);
            if (DragFromOrigin)
            {
                string? marker = null;
                if (dragMergeMode)
                {
                    if (MergeDraft.Contains(giver))
                    {
                        marker = OrderedWorkMod.ConfigText("OrderedWork.Config.SplitMerge.InMerge", "(in merge)");
                    }
                }
                else if (SplitDraft.Contains(giver))
                {
                    marker = OrderedWorkMod.ConfigText("OrderedWork.Config.SplitMerge.InSplit", "(in split)");
                }
                return string.IsNullOrEmpty(marker) ? giver : giver + "  " + marker;
            }
            if (dragMergeMode)
            {
                int fixedCount = GiversForWorkType(MergeTarget).Count;
                int position = Mathf.Clamp(DragState.SourceIndex, 0, Mathf.Max(0, MergeDraft.Count - 1));
                return (fixedCount + position + 1) + ". " + giver;
            }
            return giver;
        }

        private static void HandleColumnWheel(Rect area, Rect track, float maxScroll, ref float scroll)
        {
            if (maxScroll <= 0f)
            {
                return;
            }

            Event current = Event.current;
            if (current.type != EventType.ScrollWheel)
            {
                return;
            }

            bool ctrl = current.control || Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
            bool overTrack = track.Contains(current.mousePosition);
            bool ctrlOverColumn = ctrl && Mouse.IsOver(area);
            if (!overTrack && !ctrlOverColumn)
            {
                // Not ours: leave the event alone so the outer settings scroll handles the wheel.
                return;
            }

            OrderedWorkMod.ApplyWheelStep(current, maxScroll, ref scroll, SplitMergeRowHeight);
            current.Use();
        }

        private void HandleColumnScrollbarInput(int columnId, Rect track, float visibleHeight, float maxScroll, ref float scroll)
        {
            if (maxScroll <= 0f)
            {
                if (ScrollDragColumn == columnId)
                {
                    ScrollDragColumn = 0;
                }
                return;
            }

            Event current = Event.current;
            if (current.type == EventType.MouseDown && current.button == 0 && track.Contains(current.mousePosition))
            {
                ScrollDragColumn = columnId;
                UpdateColumnScrollFromMouse(track, visibleHeight, maxScroll, current.mousePosition.y, ref scroll);
                current.Use();
            }
            else if (ScrollDragColumn == columnId && current.type == EventType.MouseDrag)
            {
                UpdateColumnScrollFromMouse(track, visibleHeight, maxScroll, current.mousePosition.y, ref scroll);
                current.Use();
            }
            else if (ScrollDragColumn == columnId && current.type == EventType.MouseUp)
            {
                ScrollDragColumn = 0;
                current.Use();
            }
        }

        private static void UpdateColumnScrollFromMouse(Rect track, float visibleHeight, float maxScroll, float mouseY, ref float scroll)
        {
            float contentHeight = visibleHeight + maxScroll;
            float thumbHeight = Mathf.Clamp(track.height * (visibleHeight / contentHeight), 20f, track.height);
            float travel = track.height - thumbHeight;
            float t = travel <= 0f ? 0f : (mouseY - track.y - thumbHeight * 0.5f) / travel;
            scroll = Mathf.Clamp01(t) * maxScroll;
        }

        private static void ClampColumnScroll(float maxScroll, ref float scroll)
        {
            // Keep scroll on whole rows so no row is ever drawn half-clipped.
            scroll = Mathf.Clamp(scroll, 0f, maxScroll);
            scroll = Mathf.Floor(scroll / SplitMergeRowHeight) * SplitMergeRowHeight;
            scroll = Mathf.Clamp(scroll, 0f, maxScroll);
        }

        private void DrawColumnScrollbar(Rect track, float visibleHeight, float maxScroll, float scroll, int columnId)
        {
            if (maxScroll <= 0f)
            {
                return;
            }

            Widgets.DrawBoxSolid(track, new Color(0.05f, 0.05f, 0.06f, 0.80f));
            float contentHeight = visibleHeight + maxScroll;
            float thumbHeight = Mathf.Clamp(track.height * (visibleHeight / contentHeight), 20f, track.height);
            float travel = track.height - thumbHeight;
            float t = Mathf.Clamp01(scroll / maxScroll);
            Rect thumb = new Rect(track.x + 1f, track.y + travel * t, track.width - UiSpacing.Micro, thumbHeight);
            bool active = ScrollDragColumn == columnId;
            Color color = active || Mouse.IsOver(thumb)
                ? new Color(0.72f, 0.80f, 0.92f, 1f)
                : new Color(0.48f, 0.53f, 0.60f, 0.95f);
            Widgets.DrawBoxSolid(thumb, color);
            TooltipHandler.TipRegion(track, OrderedWorkMod.ConfigText("OrderedWork.Config.SplitMerge.ScrollbarTip", "Scrollbar: drag it, or Ctrl+wheel over this column. A plain wheel scrolls the settings."));
        }

        private void DrawSplitMergeRow(Rect row, string giverName, bool inDraft, string? draftMarker,
            bool showHandle = true, bool source = false, bool dropTarget = false)
        {
            if (Mouse.IsOver(row))
            {
                Widgets.DrawHighlight(row);
            }
            else if (inDraft)
            {
                Widgets.DrawBoxSolid(row, new Color(0.30f, 0.30f, 0.30f, 0.30f));
            }
            UiBorder.Draw(row, UiBorderStyle.Standard, false, false,
                source || dropTarget ? UiColors.SelectionGreen : (Color?)null);

            string text = SplitMergeRowText(giverName, draftMarker);
            Color previous = GUI.color;
            if (inDraft && !source)
            {
                GUI.color = new Color(0.62f, 0.62f, 0.62f, 0.90f);
            }
            DrawSplitMergeRowLabel(row, text, showHandle);
            GUI.color = previous;
        }

        private static void DrawSplitMergeRowPreview(Rect row, string text)
        {
            Widgets.DrawBoxSolid(row, UiColors.Card);
            UiBorder.Draw(row, UiBorderStyle.Standard, false, false);
            DrawSplitMergeRowLabel(row, text, true);
        }

        private static string SplitMergeRowText(string giverName, string? draftMarker)
        {
            return string.IsNullOrEmpty(draftMarker) ? giverName : giverName + "  " + draftMarker;
        }

        private static void DrawSplitMergeRowLabel(Rect row, string text, bool showHandle)
        {
            Widgets.LabelEllipses(new Rect(row.x + UiSpacing.Pad, row.y, row.width - 26f, row.height), text);
            if (showHandle)
            {
                Widgets.Label(new Rect(row.xMax - 20f, row.y, 16f, row.height), "≡");
            }
        }
    }
}
