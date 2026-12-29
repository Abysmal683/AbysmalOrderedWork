using UnityEngine;
using AbysmalOrderedWork.UI.Layout;

namespace AbysmalOrderedWork.UI
{
    public partial class Dialog_WorkControlDetails
    {
        private readonly ScheduleEditorState scheduleState = new ScheduleEditorState();
        private readonly ScheduleBrush scheduleBrush = new ScheduleBrush();
        private ScheduleApplyController? scheduleApply;
        private ScheduleEditorView? scheduleView;

        private void DrawScheduleTab(Rect content)
        {
            scheduleApply = scheduleApply ?? new ScheduleApplyController(scheduleState, pawn);
            scheduleView = scheduleView ?? new ScheduleEditorView(scheduleState, scheduleBrush, scheduleApply);
            bool focusVisible = AbysmalOrderedWorkSettings.FocusPlanningEnabled;
            bool zonesVisible = AbysmalOrderedWorkSettings.ZoneSystemEnabled;
            ScheduleTabMetrics.SetFocusPlanningVisible(focusVisible);
            ScheduleTabMetrics.SetZoneSystemVisible(zonesVisible);
            if (focusVisible)
            {
                EnsureFocusEditor();
            }
            if (zonesVisible)
            {
                EnsureZoneState();
            }

            float gap = ScheduleTabMetrics.ModuleGap;
            float scheduleHeight = ScheduleTabMetrics.HoursModuleHeightFor(focusVisible);
            Rect scheduleRect = new Rect(0f, 0f, content.width, scheduleHeight);
            if (focusVisible)
            {
                float focusHeight = ScheduleTabMetrics.FocusModuleHeightFor(true);
                Rect focusRect = new Rect(0f, scheduleRect.yMax + gap, content.width, focusHeight);
                // R22 S12: each module owns its own panel background. Horario on top;
                // Priorities and Remaining are separate bottom modules (no wrapping fill).
                Rect[] bottomModules = UiFlex.Columns(focusRect, gap, 1.35f, 1f);
                scheduleView?.Draw(scheduleRect, pawn, DrawFocusHourRow);
                DrawFocusPrioritiesModule(bottomModules[0]);
                DrawFocusRemainingModule(bottomModules[1]);
                if (zonesVisible)
                {
                    float zoneHeight = ScheduleTabMetrics.ZoneModuleHeight(content.height,
                        true, true);
                    Rect zoneRect = new Rect(0f, focusRect.yMax + gap, content.width,
                        zoneHeight);
                    DrawZoneModule(zoneRect);
                }
            }
            else
            {
                scheduleView?.Draw(scheduleRect, pawn, null);
                if (zonesVisible)
                {
                    float zoneHeight = ScheduleTabMetrics.ZoneModuleHeight(content.height,
                        false, true);
                    Rect zoneRect = new Rect(0f, scheduleRect.yMax + gap, content.width,
                        zoneHeight);
                    DrawZoneModule(zoneRect);
                }
            }
        }

        private void ResetScheduleEditor()
        {
            scheduleState.Reset();
            scheduleBrush.Reset();
            scheduleApply = null;
            scheduleView = null;
        }
    }
}
