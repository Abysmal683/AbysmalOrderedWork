using System;
using OrderedWork.Core;
using UnityEngine;
using Verse;

namespace OrderedWork.UI.Layout
{
    /// <summary>
    /// Shared scroll core for local lists and custom clipped surfaces. Tracks are
    /// reserved only when content actually overflows; otherwise the viewport uses the
    /// full module width/height. The shared wheel contract is plain wheel vertical
    /// (horizontal fallback) and real Shift horizontal (vertical fallback).
    /// </summary>
    internal static class UiScrollPane
    {
        internal const float TrackGap = WorkGridScrollView.TrackGap;

        // Number of ancestor panes under the pointer that can handle the requested wheel
        // axis during the current ScrollWheel event. Balanced through try/finally, so no
        // state leaks across windows or game loads.
        private static int wheelAncestorsCanHandleRequested;

        internal struct Frame
        {
            internal Rect Viewport;
            internal Rect Content;
            internal Rect VerticalTrack;
            internal Rect HorizontalTrack;
            internal bool Vertical;
            internal bool Horizontal;
            internal bool ShowVertical;
            internal bool ShowHorizontal;
        }

        /// <summary>Clears nested scroll arbitration and any captured track drag.</summary>
        internal static void ResetScrollState()
        {
            wheelAncestorsCanHandleRequested = 0;
            WorkGridScrollView.ResetState();
        }

        /// <summary>Computes viewport, content and external track rects for a surface.</summary>
        internal static Frame Layout(Rect outer, float contentHeight, float contentWidth = 0f,
            bool allowVertical = true, bool allowHorizontal = true, bool autoHide = false)
        {
            float track = WorkGridScrollView.Thickness;
            ScrollViewportLayout size = UiScrollRules.ResolveViewport(outer.width, outer.height,
                contentHeight, contentWidth, track, TrackGap, allowVertical, allowHorizontal);
            Rect viewport = new Rect(outer.x, outer.y,
                Mathf.Max(0f, size.Width), Mathf.Max(0f, size.Height));
            Frame frame = new Frame
            {
                Viewport = viewport,
                Content = new Rect(0f, 0f,
                    Mathf.Max(viewport.width, size.Horizontal ? contentWidth : viewport.width),
                    Mathf.Max(viewport.height, contentHeight)),
                VerticalTrack = new Rect(outer.xMax - track, outer.y, track, viewport.height),
                HorizontalTrack = new Rect(outer.x, outer.yMax - track, viewport.width, track),
                Vertical = size.Vertical,
                Horizontal = size.Horizontal
            };
            bool reveal = !autoHide || TrackRevealed(outer, frame);
            frame.ShowVertical = frame.Vertical && reveal;
            frame.ShowHorizontal = frame.Horizontal && reveal;
            return frame;
        }

        internal static void Draw(Rect outer, ref Vector2 scroll, float contentHeight,
            object owner, Action<Rect> draw, bool handleWheel = true,
            float contentWidth = 0f, bool ctrlWheel = false, bool blockDrag = false)
        {
            // ctrlWheel is deprecated and ignored: axis choice belongs to the shared
            // contract and Ctrl-free wheel usability (S3/S5); existing callers keep compiling.
            DrawCore(outer, ref scroll, contentHeight, contentWidth, owner, draw, null,
                handleWheel, blockDrag, false, true, true, true);
        }

        /// <summary>
        /// Shared core for clipped/manual surfaces. The callback receives the viewport
        /// and content rects; input is handled before it and tracks are drawn after it.
        /// </summary>
        internal static void DrawCustom(Rect outer, ref Vector2 scroll, float contentHeight,
            float contentWidth, object owner, Action<Rect, Rect> draw, bool handleWheel = true,
            bool blockDrag = false, bool autoHide = false, bool allowVertical = true,
            bool allowHorizontal = true)
        {
            DrawCore(outer, ref scroll, contentHeight, contentWidth, owner, null, draw,
                handleWheel, blockDrag, autoHide, allowVertical, allowHorizontal, false);
        }

        private static void DrawCore(Rect outer, ref Vector2 scroll, float contentHeight,
            float contentWidth, object owner, Action<Rect>? contentDraw, Action<Rect, Rect>? customDraw,
            bool handleWheel, bool blockDrag, bool autoHide, bool allowVertical,
            bool allowHorizontal, bool wrapScrollView)
        {
            // A module drag owns the pointer. Consume MouseDrag before the scroll
            // view can turn it into a panel scroll; child hit-tests still run.
            if (blockDrag && Event.current != null && Event.current.type == EventType.MouseDrag)
            {
                Event.current.Use();
            }

            Frame frame = Layout(outer, contentHeight, contentWidth,
                allowVertical, allowHorizontal, autoHide);
            if (frame.ShowVertical)
            {
                WorkGridScrollView.HandleVertical(frame.VerticalTrack, frame.Viewport,
                    frame.Content, ref scroll, owner);
            }
            if (frame.ShowHorizontal)
            {
                WorkGridScrollView.HandleHorizontal(frame.HorizontalTrack, frame.Viewport,
                    frame.Content, ref scroll, owner);
            }

            bool pushed = handleWheel && PushWheelAncestor(outer, frame);
            try
            {
                if (wrapScrollView)
                {
                    Widgets.BeginScrollView(frame.Viewport, ref scroll, frame.Content, false);
                    try
                    {
                        contentDraw?.Invoke(frame.Content);
                    }
                    finally
                    {
                        Widgets.EndScrollView();
                    }
                }
                else
                {
                    customDraw?.Invoke(frame.Viewport, frame.Content);
                }
            }
            finally
            {
                if (pushed)
                {
                    wheelAncestorsCanHandleRequested--;
                }
            }

            if (handleWheel)
            {
                HandleDeferredWheel(outer, frame, ref scroll);
            }
            if (frame.ShowVertical)
            {
                WorkGridScrollView.DrawVertical(frame.VerticalTrack, frame.Viewport,
                    frame.Content, ref scroll);
            }
            if (frame.ShowHorizontal)
            {
                WorkGridScrollView.DrawHorizontal(frame.HorizontalTrack, frame.Viewport,
                    frame.Content, ref scroll);
            }
        }

        private static bool TrackRevealed(Rect outer, Frame frame)
        {
            return Mouse.IsOver(outer)
                || Mouse.IsOver(frame.VerticalTrack)
                || Mouse.IsOver(frame.HorizontalTrack)
                || WorkGridScrollView.IsDragging
                || WorkGridScrollView.RecentlyScrolled;
        }

        private static bool PushWheelAncestor(Rect outer, Frame frame)
        {
            Event? current = Event.current;
            if (current == null || current.type != EventType.ScrollWheel
                || !outer.Contains(current.mousePosition))
            {
                return false;
            }
            ScrollAxis requested = UiScrollRules.RequestedAxis(UiKeyBindings.HorizontalScroll);
            if (!UiScrollRules.CanScroll(requested, frame.Vertical, frame.Horizontal))
            {
                return false;
            }
            wheelAncestorsCanHandleRequested++;
            return true;
        }

        private static void HandleDeferredWheel(Rect outer, Frame frame, ref Vector2 scroll)
        {
            Event? current = Event.current;
            if (current == null || current.type != EventType.ScrollWheel
                || !outer.Contains(current.mousePosition))
            {
                return;
            }
            bool shift = UiKeyBindings.HorizontalScroll;
            ScrollAxis requested = UiScrollRules.RequestedAxis(shift);
            bool canRequested = UiScrollRules.CanScroll(requested, frame.Vertical, frame.Horizontal);
            if (!canRequested && wheelAncestorsCanHandleRequested > 0)
            {
                // An outer pane can scroll the requested axis; let it handle the wheel
                // instead of consuming the event with this pane's fallback axis.
                return;
            }
            float maxX = frame.Horizontal
                ? UiScrollRules.MaxScroll(frame.Content.width, frame.Viewport.width)
                : 0f;
            float maxY = frame.Vertical
                ? UiScrollRules.MaxScroll(frame.Content.height, frame.Viewport.height)
                : 0f;
            WorkGridScrollView.ApplyWheel(current, ref scroll, maxX, maxY);
        }
    }
}
