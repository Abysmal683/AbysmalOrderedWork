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

        internal void Draw(Rect moduleRect, Pawn pawn, Action<Rect, float, float, float> drawFocusRow)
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

        private void DrawPanel(Rect content, Pawn pawn, Action<Rect, float, float, float> drawFocusRow)
        {
            const float line = UiSpacing.ControlHeight;
            float width = content.width;
            float y = 0f;

            Text.Font = GameFont.Medium;
            string title = OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Schedule.Title", "Schedule");
            // R22 S12: flexible title row: measure the actual font height and use
            // the full available width with ellipsis instead of a fixed 120x22 box.
            float titleHeight = Mathf.Max(UiSpacing.ControlHeight, Mathf.Ceil(Text.CalcSize(title).y));
            Rect titleRect = new Rect(0f, 0f, width, titleHeight);
            WorkPanel.DrawRowText(titleRect, title);
            // R24 S15/S18: the explanatory paint hint moved into the module title
            // tooltip (the inline label was clipped by the schedule area).
            TooltipHandler.TipRegion(titleRect,
                OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Schedule.Info",
                    "Live timetable: edits apply immediately. Left click paints; right click resets the hour to Anything. Loading a preset replaces all 24 hours."));
            Text.Font = GameFont.Small;
            y += titleHeight + UiSpacing.Pad;

            if (UiButtonBar.Button(new Rect(0f, y, 64f, line), OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Common.Load", "Load")))
            {
                controller.OpenLoad();
            }
            if (UiButtonBar.Button(new Rect(68f, y, 64f, line), OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Common.Save", "Save")))
            {
                controller.OpenSave();
            }
            float brushX = 140f;
            float brushWidth = Mathf.Min(240f, Mathf.Max(0f, width - brushX));
            Rect brushRect = new Rect(brushX, y, brushWidth, line);
            brush.Draw(brushRect);
            y += line + UiSpacing.Pad;

            // R22 S12: measure the row labels once instead of a fixed 76px gutter,
            // and let the hour cells shrink proportionally when compressed.
            string hourLabel = OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Schedule.Hour", "Hour");
            string editLabel = OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Schedule.Edit", "Edit");
            string focusLabel = OrderedWork.Localization.OrderedWorkText.T("OrderedWork.ScheduleFocus.Row", "Focus");
            float labelColumn = MeasureLabelColumn(hourLabel, editLabel, focusLabel);
            float hourWidth = Mathf.Max(1f, (width - labelColumn) / SchedulePreset.SlotCount);
            WorkPanel.DrawRowText(new Rect(0f, y, Mathf.Max(0f, labelColumn - UiSpacing.Pad), UiSpacing.CompactRowHeight), hourLabel);
            for (int hour = 0; hour < SchedulePreset.SlotCount; hour++)
            {
                Rect hourRect = new Rect(labelColumn + hour * hourWidth, y, Mathf.Max(1f, hourWidth - 1f), UiSpacing.CompactRowHeight);
                WorkPanel.DrawCellText(hourRect, hour.ToString("00"), TextAnchor.MiddleCenter);
            }
            y += UiSpacing.CompactRowHeight;
            Widgets.DrawBoxSolid(new Rect(0f, y, width, UiSpacing.Micro), UiColors.SectionSeparator);
            y += UiSpacing.Micro;
            DrawScheduleRow(y, labelColumn, hourWidth, editLabel, pawn);
            y += 30f;
            Widgets.DrawBoxSolid(new Rect(0f, y + UiSpacing.Pad, width, UiSpacing.Micro), UiColors.SectionSeparator);
            y += UiSpacing.Pad + UiSpacing.Micro;
            drawFocusRow?.Invoke(content, y, labelColumn, hourWidth);
        }

        private static float MeasureLabelColumn(string first, string second, string third)
        {
            GameFont previousFont = Text.Font;
            bool previousWrap = Text.WordWrap;
            Text.Font = GameFont.Small;
            Text.WordWrap = false;
            try
            {
                float measured = Mathf.Max(Text.CalcSize(first).x,
                    Mathf.Max(Text.CalcSize(second).x, Text.CalcSize(third).x));
                // R24 S15/S18: add the RimWorld ellipsis slack so the hour/edit/focus
                // row labels are never cut with "..."; the gutter follows the
                // localized labels instead of a narrow fixed width.
                return Mathf.Clamp(measured + UiSpacing.EllipsisSlack + UiSpacing.EllipsisPadding
                    + UiSpacing.Pad, 40f, 120f);
            }
            finally
            {
                Text.WordWrap = previousWrap;
                Text.Font = previousFont;
            }
        }

        private void DrawScheduleRow(float y, float labelColumn, float hourWidth, string label, Pawn pawn)
        {
            int currentHour = pawn != null && pawn.Map != null ? GenLocalDate.HourOfDay(pawn.Map) : -1;
            WorkPanel.DrawRowText(new Rect(0f, y, Mathf.Max(0f, labelColumn - UiSpacing.Pad), 24f), label);
            for (int hour = 0; hour < SchedulePreset.SlotCount; hour++)
            {
                Rect cell = new Rect(labelColumn + hour * hourWidth, y, Mathf.Max(1f, hourWidth - 1f), 30f);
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
