using System;
using OrderedWork.Core;
using UnityEngine;
using Verse;

namespace OrderedWork.UI.Layout
{
    /// <summary>
    /// One scrollable row list with selection and drag/drop. Row hitboxes and drawing
    /// use the same local rect, which keeps selection stable while the list is scrolled.
    /// Drag feedback goes through the shared <see cref="UiDragState"/> and
    /// <see cref="UiDragGhost"/> destination visuals: body gap or insertion line per
    /// the apparel drag gap setting, lifted source in body mode and an exact floating
    /// row preview.
    /// </summary>
    public sealed class UiDragList
    {
        public const float RowHeight = 24f;
        private const float DragThreshold = 4f;

        private Vector2 scroll;
        private readonly UiDragState drag = new UiDragState("row");
        private bool dragMoved;
        private float dragStartY;

        public bool IsDragging
        {
            get { return drag.IsAny; }
        }

        public bool IsDragMoved
        {
            get { return dragMoved; }
        }

        public int DraggingIndex
        {
            get { return drag.IsAny ? drag.SourceIndex : -1; }
        }

        public void Draw(
            Rect viewport,
            int count,
            Action<int, Rect> drawRow,
            Func<int, Rect, Rect>? selectionRect,
            Action<int>? onSelect,
            Action<int, int> onMove,
            Action onCommit,
            Func<int, string>? rowLabel = null,
            Action<Rect, int>? drawPreview = null)
        {
            // R16: a row drag released outside the list never receives MouseUp.
            // Cancel (without committing) on the Repaint pass after input handling.
            if (drag.CancelIfReleased())
            {
                dragMoved = false;
            }
            bool bodyMode = UiDragGhost.DestinationBodyEnabled;
            int sourceIndex = drag.SourceIndex;
            int gapIndex = UiDragGhost.GapIndex(drag, bodyMode);
            int visibleGapIndex = UiDragGap.VisibleGapIndex(gapIndex, sourceIndex);
            int visibleCount = UiDragGap.VisibleCount(count, gapIndex, sourceIndex);
            int slots = UiDragGap.SlotCount(count, gapIndex, sourceIndex);
            string gapLabel = rowLabel != null && sourceIndex >= 0 && sourceIndex < count
                ? rowLabel(sourceIndex) : "";

            const float gap = 4f;
            float trackWidth = WorkGridScrollView.Thickness;
            Rect contentViewport = new Rect(viewport.x, viewport.y,
                Mathf.Max(0f, viewport.width - trackWidth - gap), viewport.height);
            Rect track = new Rect(viewport.xMax - trackWidth, viewport.y, trackWidth, viewport.height);
            Rect view = new Rect(0f, 0f,
                contentViewport.width,
                Mathf.Max(contentViewport.height, slots * RowHeight));
            WorkGridScrollView.HandleVertical(track, contentViewport, view, ref scroll, this);
            Widgets.BeginScrollView(contentViewport, ref scroll, view, false);
            try
            {
                int slot = 0;
                for (int i = 0; i < count; i++)
                {
                    if (UiDragGap.Hidden(i, sourceIndex, gapIndex))
                    {
                        continue;
                    }
                    int visibleIndex = UiDragGap.VisibleIndex(i, sourceIndex, gapIndex);
                    if (gapIndex != UiDragGap.NoGap && visibleIndex == visibleGapIndex)
                    {
                        Rect gapRow = RowRect(view, slot);
                        UiDragGhost.DrawDestination(gapRow, UiDragAxis.Horizontal, true, true,
                            null, gapLabel);
                        slot++;
                    }

                    Rect row = RowRect(view, slot);
                    if (drawRow != null)
                    {
                        drawRow(i, row);
                    }

                    if (Event.current.type == EventType.MouseDown && Event.current.button == 0
                        && Mouse.IsOver(row) && !drag.IsAny)
                    {
                        drag.Begin(i, RowKey(i), Event.current.mousePosition);
                        dragMoved = false;
                        dragStartY = Event.current.mousePosition.y;
                    }
                    else if (Event.current.type == EventType.MouseDrag && drag.IsAny)
                    {
                        if (!dragMoved
                            && Mathf.Abs(Event.current.mousePosition.y - dragStartY) > DragThreshold)
                        {
                            dragMoved = true;
                        }
                        if (dragMoved && Mouse.IsOver(row))
                        {
                            drag.Hover(new UiDragTarget(i, RowKey(i),
                                    UiDragGhost.IsBefore(row, UiDragAxis.Horizontal,
                                        Event.current.mousePosition)),
                                Event.current.mousePosition);
                        }
                    }

                    if (onSelect != null)
                    {
                        Rect select = selectionRect != null ? selectionRect(i, row) : row;
                        if (Widgets.ButtonInvisible(select))
                        {
                            onSelect(i);
                        }
                    }

                    if (!bodyMode && drag.Active && drag.TargetIndex == i)
                    {
                        UiDragGhost.DrawDestination(row, UiDragAxis.Horizontal,
                            drag.TargetBefore, false);
                    }
                    slot++;
                }

                if (gapIndex != UiDragGap.NoGap && visibleGapIndex == visibleCount)
                {
                    UiDragGhost.DrawDestination(RowRect(view, slot), UiDragAxis.Horizontal,
                        true, true, null, gapLabel);
                    slot++;
                }

                if (Event.current.type == EventType.MouseUp && drag.IsAny)
                {
                    bool hadMoved = dragMoved;
                    bool completed = drag.TryComplete(out UiDragResult result);
                    dragMoved = false;
                    if (completed)
                    {
                        int targetIndex = EquipmentInventoryViewRules.MoveTargetIndex(
                            result.SourceIndex, result.TargetIndex, result.Before, count);
                        if (targetIndex >= 0 && targetIndex != result.SourceIndex && onMove != null)
                        {
                            onMove(result.SourceIndex, targetIndex);
                        }
                        if (onCommit != null)
                        {
                            onCommit();
                        }
                    }
                    else if (hadMoved && onCommit != null)
                    {
                        onCommit();
                    }
                }
            }
            finally
            {
                Widgets.EndScrollView();
            }
            WorkGridScrollView.DrawVertical(track, contentViewport, view, ref scroll);

            if (drag.Active && drag.SourceIndex >= 0 && drag.SourceIndex < count)
            {
                int previewIndex = drag.SourceIndex;
                string previewLabel = rowLabel != null ? rowLabel(previewIndex) : "";
                Action<Rect>? preview = drawPreview != null
                    ? new Action<Rect>(delegate(Rect card) { drawPreview(card, previewIndex); })
                    : null;
                Vector2 preferred = drawPreview != null
                    ? new Vector2(view.width, RowHeight - 2f)
                    : new Vector2(0f, RowHeight - 2f);
                UiDragGhost.DrawFloating(null, previewLabel, Event.current.mousePosition,
                    preferred, preview);
            }
        }

        private static Rect RowRect(Rect view, int slot)
        {
            return new Rect(0f, slot * RowHeight, view.width, RowHeight - 2f);
        }

        private static string RowKey(int index)
        {
            return index.ToString();
        }
    }
}
