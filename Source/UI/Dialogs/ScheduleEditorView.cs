using System;
using OrderedWork.Config;
using OrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;

namespace OrderedWork.UI
{
    /// <summary>
    /// Draws the Schedule tab. The pawn's vanilla timetable is the live source of
    /// truth; every paint writes through ScheduleAdapter immediately.
    /// </summary>
    internal sealed class ScheduleEditorView
    {
        private readonly ScheduleEditorState state;
        private readonly ScheduleBrush brush;
        private readonly ScheduleApplyController controller;
        // Shared drag gesture for brush painting: painting has no destination slot,
        // so it uses the shared press/release cleanup (including outside release)
        // without a UiDragGhost body gap or insertion line.
        private readonly UiDragState paintDrag = new UiDragState("schedule-paint", slotIndex: true);
        private bool paintErase;
        private int paintButton = UiDragPaintGesture.LeftButton;

        internal ScheduleEditorView(ScheduleEditorState state, ScheduleBrush brush, ScheduleApplyController controller)
        {
            this.state = state;
            this.brush = brush;
            this.controller = controller;
        }

        internal void Draw(Rect content, Pawn pawn, Action<Rect, float, float> drawFocus)
        {
            PollPaintDrag();
            if (Event.current != null && Event.current.type == EventType.MouseUp)
            {
                ResetPaintDrag();
            }
            state.Ensure(pawn);
            brush.Ensure();

            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(0f, 0f, 100f, 24f), OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Schedule.Title", "Schedule"));
            Text.Font = GameFont.Small;
            Rect infoRect = new Rect(104f, UiSpacing.Micro, UiSpacing.XLarge, 20f);
            Widgets.Label(infoRect, "?");
            TooltipHandler.TipRegion(infoRect,
                OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Schedule.Info", "Live timetable: edits apply immediately. Left click paints; right click resets the hour to Anything. Loading a preset replaces all 24 hours."));

            Rect panel = new Rect(0f, 28f, content.width, Mathf.Max(0f, content.height - 28f));
            GUI.BeginGroup(panel);
            try
            {
                Widgets.DrawBoxSolid(new Rect(0f, 0f, panel.width, panel.height), UiColors.PanelBody);
                Rect inner = UiInset.All(new Rect(0f, 0f, panel.width, panel.height), UiSpacing.RowPadding);
                GUI.BeginGroup(inner);
                try
                {
                    DrawPanel(new Rect(0f, 0f, inner.width, inner.height), pawn, drawFocus);
                }
                finally
                {
                    GUI.EndGroup();
                }
            }
            finally
            {
                GUI.EndGroup();
                Text.Font = GameFont.Small;
            }
        }

        private void DrawPanel(Rect content, Pawn pawn, Action<Rect, float, float> drawFocus)
        {
            float y = 0f;
            float line = 24f;
            if (UiButtonBar.Button(new Rect(0f, y, 64f, line), OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Common.Load", "Load")))
            {
                controller.OpenLoad();
            }
            if (UiButtonBar.Button(new Rect(68f, y, 64f, line), OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Common.Save", "Save")))
            {
                controller.OpenSave();
            }
            y += line + UiSpacing.Small;

            Rect brushRect = new Rect(0f, y, 210f, line);
            brush.Draw(brushRect);
            Widgets.LabelEllipses(new Rect(brushRect.xMax + UiSpacing.Small, y, content.width - brushRect.width - UiSpacing.Small, line),
                OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Schedule.PaintHint", "Left click: paint · Right click: Anything"));
            y += line + UiSpacing.Small;

            float hourWidth = Mathf.Max(22f, (content.width - 76f) / SchedulePreset.SlotCount);
            float hourHeaderTop = y;
            Widgets.Label(new Rect(0f, y, 72f, UiSpacing.XLarge), OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Schedule.Hour", "Hour"));
            for (int hour = 0; hour < SchedulePreset.SlotCount; hour++)
            {
                Text.Anchor = TextAnchor.MiddleCenter;
                Widgets.Label(new Rect(76f + hour * hourWidth, y, hourWidth, UiSpacing.XLarge), hour.ToString("00"));
                Text.Anchor = TextAnchor.UpperLeft;
            }
            y += 20f;
            Widgets.DrawBoxSolid(new Rect(0f, y - UiSpacing.Micro, content.width, UiSpacing.Micro), UiColors.SectionSeparator);
            DrawScheduleRow(y, hourWidth, OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Schedule.Edit", "Edit"), pawn);
            y += 42f;
            float focusTop = y;
            Widgets.DrawBoxSolid(new Rect(0f, y - UiSpacing.Pad, content.width, UiSpacing.Micro), UiColors.SectionSeparator);
            drawFocus?.Invoke(content, y, hourWidth);
            if (pawn != null && pawn.Map != null)
            {
                ScheduleVisuals.DrawCurrentHourHighlight(hourHeaderTop, focusTop + 34f, hourWidth, GenLocalDate.HourOfDay(pawn.Map));
            }
        }

        private void PollPaintDrag()
        {
            if (paintDrag.CancelIfReleased(paintButton))
            {
                paintErase = false;
                paintButton = UiDragPaintGesture.LeftButton;
            }
        }

        private void ResetPaintDrag()
        {
            paintDrag.Cancel();
            paintErase = false;
            paintButton = UiDragPaintGesture.LeftButton;
        }

        private void DrawScheduleRow(float y, float hourWidth, string label, Pawn pawn)
        {
            Widgets.Label(new Rect(0f, y, 72f, 24f), label);
            for (int hour = 0; hour < SchedulePreset.SlotCount; hour++)
            {
                Rect cell = new Rect(76f + hour * hourWidth, y, hourWidth - 1f, 30f);
                if (pawn != null && Mouse.IsOver(cell))
                {
                    Event current = Event.current;
                    if (current.type == EventType.MouseDown
                        && UiDragPaintGesture.IsPaintButton(current.button))
                    {
                        paintDrag.Begin(hour, "hour|" + hour, current.mousePosition);
                        paintButton = current.button;
                        paintErase = UiDragPaintGesture.IsErase(current.button);
                        brush.Paint(pawn, hour, paintErase);
                        current.Use();
                    }
                    else if (current.type == EventType.MouseDrag
                        && UiDragPaintGesture.IsPaintButton(current.button))
                    {
                        if (!paintDrag.IsAny)
                        {
                            paintDrag.Begin(hour, "hour|" + hour, current.mousePosition);
                            paintButton = current.button;
                            paintErase = UiDragPaintGesture.IsErase(current.button);
                        }
                        brush.Paint(pawn, hour, paintErase);
                        current.Use();
                    }
                }
                TimeAssignmentDef? def = pawn != null && pawn.timetable != null
                    ? pawn.timetable.GetAssignment(hour)
                    : null;
                Color color = def != null ? ScheduleVisuals.AssignmentColor(def) : new Color(0.18f, 0.18f, 0.20f, 1f);
                if ((hour & 1) == 1)
                {
                    color = new Color(color.r * 0.82f, color.g * 0.82f, color.b * 0.82f, color.a);
                }
                Widgets.DrawBoxSolid(cell, color);
                if (def != null)
                {
                    Text.Anchor = TextAnchor.MiddleCenter;
                    Widgets.Label(cell, ScheduleVisuals.ShortLabel(def, hourWidth));
                    Text.Anchor = TextAnchor.UpperLeft;
                }
                TooltipHandler.TipRegion(cell, def != null
                    ? def.LabelCap + "\n" + def.defName
                    : OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Schedule.ClickPaint", "Click to paint ")
                        + (brush.Selected != null ? brush.Selected.LabelCap.ToString() : "—"));
            }
        }
    }
}
