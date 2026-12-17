using System;
using OrderedWork.Config;
using OrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;

namespace OrderedWork.UI
{
    /// <summary>
    /// Draws the Schedule hours module inside the Schedule tab mosaic. The pawn's
    /// vanilla timetable is the live source of truth; every paint writes through
    /// ScheduleAdapter immediately. The paint gesture is the shared
    /// <see cref="UiPaintGesture"/>.
    /// </summary>
    internal sealed class ScheduleEditorView
    {
        /// <summary>Panel height used by the Schedule tab mosaic for the hours module.</summary>
        internal const float ModuleHeight = 160f;

        private readonly ScheduleEditorState state;
        private readonly ScheduleBrush brush;
        private readonly ScheduleApplyController controller;
        // Shared drag gesture for brush painting: painting has no destination slot,
        // so it uses the shared press/release cleanup (including outside release)
        // without a UiDragGhost body gap or insertion line.
        private readonly UiPaintGesture paint = new UiPaintGesture("schedule-paint");

        internal ScheduleEditorView(ScheduleEditorState state, ScheduleBrush brush, ScheduleApplyController controller)
        {
            this.state = state;
            this.brush = brush;
            this.controller = controller;
        }

        internal void Draw(Rect moduleRect, Pawn pawn, Action<Rect, float, float> drawFocusRow)
        {
            paint.PollReleased();
            if (Event.current != null && Event.current.type == EventType.MouseUp)
            {
                paint.End();
            }
            state.Ensure(pawn);
            brush.Ensure();

            UiPanel.Draw(moduleRect, UiColors.PanelBody, body =>
            {
                GUI.BeginGroup(body);
                try
                {
                    DrawPanel(new Rect(0f, 0f, body.width, body.height), pawn, drawFocusRow);
                }
                finally
                {
                    GUI.EndGroup();
                    Text.Font = GameFont.Small;
                }
            });
        }

        private void DrawPanel(Rect content, Pawn pawn, Action<Rect, float, float> drawFocusRow)
        {
            const float line = UiSpacing.ControlHeight;
            float width = content.width;
            float y = 0f;

            Text.Font = GameFont.Medium;
            string title = OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Schedule.Title", "Schedule");
            Rect titleRect = new Rect(0f, 0f, Mathf.Min(120f, width), 22f);
            Widgets.Label(titleRect, title);
            Text.Font = GameFont.Small;
            TooltipHandler.TipRegion(titleRect,
                OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Schedule.Info", "Live timetable: edits apply immediately. Left click paints; right click resets the hour to Anything. Loading a preset replaces all 24 hours."));
            y += 26f;

            if (UiButtonBar.Button(new Rect(0f, y, 64f, line), OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Common.Load", "Load")))
            {
                controller.OpenLoad();
            }
            if (UiButtonBar.Button(new Rect(68f, y, 64f, line), OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Common.Save", "Save")))
            {
                controller.OpenSave();
            }
            float brushX = 140f;
            float brushWidth = Mathf.Min(210f, Mathf.Max(0f, width - brushX - 120f));
            Rect brushRect = new Rect(brushX, y, brushWidth, line);
            brush.Draw(brushRect);
            Widgets.LabelEllipses(
                new Rect(brushRect.xMax + UiSpacing.Small, y,
                    Mathf.Max(0f, width - brushRect.xMax - UiSpacing.Small), line),
                OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Schedule.PaintHint", "Left click: paint · Right click: Anything"));
            y += line + UiSpacing.Pad;

            float hourWidth = Mathf.Max(22f, (width - 76f) / SchedulePreset.SlotCount);
            Widgets.Label(new Rect(0f, y, 72f, UiSpacing.CompactRowHeight),
                OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Schedule.Hour", "Hour"));
            for (int hour = 0; hour < SchedulePreset.SlotCount; hour++)
            {
                Text.Anchor = TextAnchor.MiddleCenter;
                Widgets.Label(new Rect(76f + hour * hourWidth, y, hourWidth, UiSpacing.CompactRowHeight),
                    hour.ToString("00"));
                Text.Anchor = TextAnchor.UpperLeft;
            }
            y += UiSpacing.CompactRowHeight;
            Widgets.DrawBoxSolid(new Rect(0f, y, width, UiSpacing.Micro), UiColors.SectionSeparator);
            y += UiSpacing.Micro;
            DrawScheduleRow(y, hourWidth, OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Schedule.Edit", "Edit"), pawn);
            y += 30f;
            Widgets.DrawBoxSolid(new Rect(0f, y + UiSpacing.Pad, width, UiSpacing.Micro), UiColors.SectionSeparator);
            y += UiSpacing.Pad + UiSpacing.Micro;
            drawFocusRow?.Invoke(content, y, hourWidth);
        }

        private void DrawScheduleRow(float y, float hourWidth, string label, Pawn pawn)
        {
            int currentHour = pawn != null && pawn.Map != null ? GenLocalDate.HourOfDay(pawn.Map) : -1;
            Widgets.Label(new Rect(0f, y, 72f, 24f), label);
            for (int hour = 0; hour < SchedulePreset.SlotCount; hour++)
            {
                Rect cell = new Rect(76f + hour * hourWidth, y, hourWidth - 1f, 30f);
                if (pawn != null)
                {
                    paint.HandleCell(cell, hour, delegate(int index, bool erase)
                    {
                        brush.Paint(pawn, index, erase);
                    });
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
                if (hour == currentHour)
                {
                    ScheduleVisuals.DrawCurrentHourBars(cell, hour);
                }
                TooltipHandler.TipRegion(cell, def != null
                    ? def.LabelCap + "\n" + def.defName
                    : OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Schedule.ClickPaint", "Click to paint ")
                        + (brush.Selected != null ? brush.Selected.LabelCap.ToString() : "—"));
            }
        }
    }
}
