using UnityEngine;
using OrderedWork.UI.Layout;
using Verse;

namespace OrderedWork.UI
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
            EnsureFocusEditor();
            EnsureZoneState();

            float gap = UiSpacing.Small;
            float scheduleHeight = ScheduleEditorView.ModuleHeight;
            float focusHeight = FocusModuleHeight;
            float zoneHeight = Mathf.Max(140f,
                content.height - scheduleHeight - focusHeight - gap * 2f);
            Rect scheduleRect = new Rect(0f, 0f, content.width, scheduleHeight);
            Rect focusRect = new Rect(0f, scheduleRect.yMax + gap, content.width, focusHeight);
            Rect zoneRect = new Rect(0f, focusRect.yMax + gap, content.width, zoneHeight);

            // R22 S12: each module owns its own panel background. Horario on top;
            // Priorities and Remaining are separate bottom modules (no wrapping fill).
            Rect[] bottomModules = UiFlex.Columns(focusRect, gap, 1.35f, 1f);
            scheduleView?.Draw(scheduleRect, pawn, DrawFocusHourRow);
            DrawFocusPrioritiesModule(bottomModules[0]);
            DrawFocusRemainingModule(bottomModules[1]);
            DrawZoneModule(zoneRect);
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
