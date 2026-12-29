using System;
using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.Config;
using AbysmalOrderedWork.UI;
using AbysmalOrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork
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
            float contentHeight = totalSlots * SplitMergeRowHeight;
            bool overArea = area.Contains(mouse);
            bool dragThisMode = dragInMode;
            bool dragFromOrigin = DragFromOrigin;
            Vector2 scrollVector = new Vector2(0f, scroll);

            UiScrollPane.DrawCustom(area, ref scrollVector, contentHeight, 0f,
                mergeDestColumnOwner, delegate(Rect viewport, Rect content)
                {
                    if (fixedCount + incomingCount == 0 && totalSlots == 0)
                    {
                        Widgets.Label(
                            new Rect(viewport.x + UiSpacing.RowPadding, viewport.y + UiSpacing.Pad,
                                Mathf.Max(0f, viewport.width - UiSpacing.MediumLarge),
                                Mathf.Max(0f, viewport.height - UiSpacing.Small)),
                            AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.SplitMerge.DragTarget", "Select a target, then drag origin givers here."));
                        MergeDropIndex = -1;
                        return;
                    }

                    string gapLabel = gapIndex != UiDragGap.NoGap ? DragPreviewLabel() : "";
                    bool targetUpdated = false;
                    bool gapSlotUnderMouse = false;
                    float viewTop = scrollVector.y;
                    float viewBottom = scrollVector.y + viewport.height;
                    float rowWidth = Mathf.Max(0f, viewport.width - UiSpacing.RowPadding);

                    UiScrollPane.BeginContentGroup(viewport, content, scrollVector);
                    try
                    {
                        Vector2 localMouse = Event.current.mousePosition;
                        Vector2 screenMouse = UiScrollPane.ContentToScreen(viewport, scrollVector, localMouse);

                        for (int i = 0; i < fixedCount; i++)
                        {
                            float y = i * SplitMergeRowHeight;
                            if (y + SplitMergeRowHeight <= viewTop || y >= viewBottom)
                            {
                                continue;
                            }
                            string name = existingNames![i] ?? "";
                            Rect row = new Rect(UiSpacing.Pad, y, rowWidth, SplitMergeRowHeight - UiSpacing.Micro);
                            UiZebra.Draw(row, i);
                            DrawSplitMergeRow(row, (i + 1) + ". " + name, true,
                                AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.SplitMerge.Fixed", "(fixed)"), false);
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
                                float gapY = (fixedCount + incomingSlot) * SplitMergeRowHeight;
                                Rect gapRect = new Rect(UiSpacing.Pad, gapY,
                                    rowWidth, SplitMergeRowHeight - UiSpacing.Micro);
                                if (gapY + SplitMergeRowHeight > viewTop && gapY < viewBottom)
                                {
                                    UiDragGhost.DrawDestination(gapRect, UiDragAxis.Horizontal, true, true,
                                        null, gapLabel);
                                }
                                if (overArea && gapRect.Contains(localMouse))
                                {
                                    gapSlotUnderMouse = true;
                                }
                                incomingSlot++;
                            }

                            float y = (fixedCount + incomingSlot) * SplitMergeRowHeight;
                            Rect row = new Rect(UiSpacing.Pad, y, rowWidth, SplitMergeRowHeight - UiSpacing.Micro);
                            if (y + SplitMergeRowHeight > viewTop && y < viewBottom)
                            {
                                string name = incomingNames![j] ?? "";
                                UiZebra.Draw(row, fixedCount + j);
                                if (dragThisMode && overArea && row.Contains(localMouse))
                                {
                                    DragState.Hover(new UiDragTarget(j, SplitMergeDragKeys.DestKey(name),
                                            UiDragGhost.IsBefore(row, UiDragAxis.Horizontal, localMouse)),
                                        screenMouse);
                                    targetUpdated = true;
                                }
                                bool source = dragThisMode && !dragFromOrigin
                                    && DragState.SourceIndex == j
                                    && string.Equals(SplitMergeDragKeys.GiverName(DragState.SourceKey), name, StringComparison.Ordinal);
                                bool lineTargetRow = !bodyMode && dragThisMode && DragState.Active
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
                                    TooltipHandler.TipRegion(row, AbysmalOrderedWorkMod.GiverTooltip(DefDatabase<WorkGiverDef>.GetNamedSilentFail(name)));
                                }
                                if (!DragState.IsAny
                                    && current.type == EventType.MouseDown
                                    && current.button == 0
                                    && row.Contains(localMouse))
                                {
                                    BeginDrag(false, true, j, name, screenMouse);
                                    current.Use();
                                }
                            }
                            incomingSlot++;
                        }

                        if (gapIndex != UiDragGap.NoGap && visibleGapIndex == visibleCount)
                        {
                            float gapY = (fixedCount + incomingSlot) * SplitMergeRowHeight;
                            Rect gapRect = new Rect(UiSpacing.Pad, gapY,
                                rowWidth, SplitMergeRowHeight - UiSpacing.Micro);
                            if (gapY + SplitMergeRowHeight > viewTop && gapY < viewBottom)
                            {
                                UiDragGhost.DrawDestination(gapRect, UiDragAxis.Horizontal, true, true,
                                    null, gapLabel);
                            }
                            if (overArea && gapRect.Contains(localMouse))
                            {
                                gapSlotUnderMouse = true;
                            }
                            incomingSlot++;
                        }

                        if (dragThisMode && overArea && !targetUpdated && !gapSlotUnderMouse)
                        {
                            float incomingTop = fixedCount * SplitMergeRowHeight;
                            if (localMouse.y < incomingTop)
                            {
                                DragState.Hover(new UiDragTarget(0, SplitMergeDragKeys.DestTopKey, true), screenMouse);
                            }
                            else
                            {
                                DragState.Hover(new UiDragTarget(
                                        incomingCount > 0 ? incomingCount - 1 : 0,
                                        SplitMergeDragKeys.DestEndKey,
                                        incomingCount <= 0),
                                    screenMouse);
                            }
                        }

                        if (!bodyMode && dragThisMode && DragState.Active
                            && SplitMergeDragKeys.IsDestTarget(DragState.TargetKey))
                        {
                            if (string.Equals(DragState.TargetKey, SplitMergeDragKeys.DestTopKey, StringComparison.Ordinal))
                            {
                                float topY = fixedCount * SplitMergeRowHeight;
                                Rect anchor = new Rect(UiSpacing.Pad, topY,
                                    rowWidth, SplitMergeRowHeight - UiSpacing.Micro);
                                UiDragGhost.DrawDestination(anchor, UiDragAxis.Horizontal, true, false);
                            }
                            else if (string.Equals(DragState.TargetKey, SplitMergeDragKeys.DestEndKey, StringComparison.Ordinal))
                            {
                                float endY = (fixedCount + incomingSlot) * SplitMergeRowHeight;
                                Rect anchor = new Rect(UiSpacing.Pad, endY,
                                    rowWidth, SplitMergeRowHeight - UiSpacing.Micro);
                                UiDragGhost.DrawDestination(anchor, UiDragAxis.Horizontal, true, false);
                            }
                        }

                        MergeDropIndex = dragThisMode && DragState.Active
                            && SplitMergeDragKeys.IsDestTarget(DragState.TargetKey)
                            ? UiDragGap.InsertIndex(DragState.TargetIndex, DragState.TargetBefore)
                            : -1;
                    }
                    finally
                    {
                        UiScrollPane.EndContentGroup();
                    }
                },
                handleWheel: true, allowVertical: true, allowHorizontal: false,
                snapStep: SplitMergeRowHeight);
            scroll = scrollVector.y;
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
            float contentHeight = slots * SplitMergeRowHeight;
            bool overArea = area.Contains(mouse);
            bool dragThisMode = dragInThisMode;
            bool origin = originSide;
            bool dragFromOrigin = DragFromOrigin;
            Vector2 scrollVector = new Vector2(0f, scroll);
            object owner = ColumnScrollOwner(originSide, mergeMode);

            UiScrollPane.DrawCustom(area, ref scrollVector, contentHeight, 0f, owner,
                delegate(Rect viewport, Rect content)
                {
                    if (!hasRows && slots == 0)
                    {
                        Widgets.Label(
                            new Rect(viewport.x + UiSpacing.RowPadding, viewport.y + UiSpacing.Pad,
                                Mathf.Max(0f, viewport.width - UiSpacing.MediumLarge),
                                Mathf.Max(0f, viewport.height - UiSpacing.Small)),
                            originSide ? AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.SplitMerge.NoGivers", "No givers on this work type.") : AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.SplitMerge.DragOrigin", "Drag origin givers here."));
                        return;
                    }

                    string gapLabel = originSide ? "" : DragPreviewLabel();
                    bool originTargetSet = false;
                    float viewTop = scrollVector.y;
                    float viewBottom = scrollVector.y + viewport.height;
                    float rowWidth = Mathf.Max(0f, viewport.width - UiSpacing.RowPadding);

                    UiScrollPane.BeginContentGroup(viewport, content, scrollVector);
                    try
                    {
                        Vector2 localMouse = Event.current.mousePosition;
                        Vector2 screenMouse = UiScrollPane.ContentToScreen(viewport, scrollVector, localMouse);
                        int slot = 0;
                        for (int i = 0; i < count; i++)
                        {
                            if (!origin && gapIndex != UiDragGap.NoGap && i == visibleGapIndex)
                            {
                                float gapY = slot * SplitMergeRowHeight;
                                Rect gapRect = new Rect(UiSpacing.Pad, gapY,
                                    rowWidth, SplitMergeRowHeight - UiSpacing.Micro);
                                if (gapY + SplitMergeRowHeight > viewTop && gapY < viewBottom)
                                {
                                    UiDragGhost.DrawDestination(gapRect, UiDragAxis.Horizontal, true, true,
                                        null, gapLabel);
                                }
                                slot++;
                            }

                            float y = slot * SplitMergeRowHeight;
                            Rect row = new Rect(UiSpacing.Pad, y, rowWidth, SplitMergeRowHeight - UiSpacing.Micro);
                            string name = names![i];
                            if (y + SplitMergeRowHeight > viewTop && y < viewBottom)
                            {
                                UiZebra.Draw(row, i);
                                if (origin && dragThisMode && !dragFromOrigin && overArea && row.Contains(localMouse))
                                {
                                    DragState.Hover(new UiDragTarget(i, SplitMergeDragKeys.OriginKey(name), true), screenMouse);
                                    originTargetSet = true;
                                }
                                bool source = dragThisMode && dragFromOrigin == origin
                                    && DragState.SourceIndex == i
                                    && string.Equals(SplitMergeDragKeys.GiverName(DragState.SourceKey), name, StringComparison.Ordinal);
                                bool dropTarget = origin && dragThisMode && !dragFromOrigin
                                    && DragState.Active && SplitMergeDragKeys.IsOriginTarget(DragState.TargetKey)
                                    && DragState.TargetIndex == i
                                    && string.Equals(DragState.TargetKey, SplitMergeDragKeys.OriginKey(name), StringComparison.Ordinal);
                                bool inDraft = origin && draftNames.Contains(name);
                                DrawSplitMergeRow(row, name, inDraft, inDraft ? draftMarker : null, true, source, dropTarget);

                                if (!DragState.IsAny)
                                {
                                    TooltipHandler.TipRegion(row, AbysmalOrderedWorkMod.GiverTooltip(DefDatabase<WorkGiverDef>.GetNamedSilentFail(name)));
                                }

                                if (!DragState.IsAny
                                    && current.type == EventType.MouseDown
                                    && current.button == 0
                                    && row.Contains(localMouse))
                                {
                                    BeginDrag(originSide, mergeMode, i, name, screenMouse);
                                    current.Use();
                                }
                            }
                            slot++;
                        }

                        if (!origin && gapIndex != UiDragGap.NoGap && visibleGapIndex == visibleCount)
                        {
                            float gapY = slot * SplitMergeRowHeight;
                            Rect gapRect = new Rect(UiSpacing.Pad, gapY,
                                rowWidth, SplitMergeRowHeight - UiSpacing.Micro);
                            if (gapY + SplitMergeRowHeight > viewTop && gapY < viewBottom)
                            {
                                UiDragGhost.DrawDestination(gapRect, UiDragAxis.Horizontal, true, true,
                                    null, gapLabel);
                            }
                            slot++;
                        }

                        if (!origin && !bodyMode && destTarget && DragState.Active)
                        {
                            float endY = slot * SplitMergeRowHeight;
                            Rect anchor = new Rect(UiSpacing.Pad, endY,
                                rowWidth, SplitMergeRowHeight - UiSpacing.Micro);
                            UiDragGhost.DrawDestination(anchor, UiDragAxis.Horizontal, true, false);
                        }

                        if (origin && overArea && DragState.IsAny && !originTargetSet)
                        {
                            DragState.ClearTarget();
                        }
                    }
                    finally
                    {
                        UiScrollPane.EndContentGroup();
                    }
                },
                handleWheel: true, allowVertical: true, allowHorizontal: false,
                snapStep: SplitMergeRowHeight);
            scroll = scrollVector.y;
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
                        marker = AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.SplitMerge.InMerge", "(in merge)");
                    }
                }
                else if (SplitDraft.Contains(giver))
                {
                    marker = AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.SplitMerge.InSplit", "(in split)");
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
                Widgets.Label(new Rect(row.xMax - 20f, row.y, UiSpacing.IconSmall, row.height), "≡");
            }
        }
    }
}
