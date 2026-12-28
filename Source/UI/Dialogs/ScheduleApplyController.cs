using OrderedWork.Config;
using OrderedWork.Services;
using RimWorld;
using Verse;

namespace OrderedWork.UI
{
    /// <summary>
    /// Instant Schedule editor actions and preset persistence. The view never writes files.
    /// </summary>
    internal sealed class ScheduleApplyController
    {
        private readonly ScheduleEditorState state;
        private readonly Pawn? pawn;

        internal ScheduleApplyController(ScheduleEditorState state, Pawn? pawn)
        {
            this.state = state;
            this.pawn = pawn;
        }

        internal void OpenLoad()
        {
            Pawn? target = pawn;
            Find.WindowStack.Add(new Dialog_SchedulePreset(true, null, delegate(SchedulePreset loaded)
            {
                if (loaded == null || target == null)
                {
                    return;
                }
                SchedulePolicyResolver.SanitizePreset(loaded);
                state.SetPresetName(loaded.Name);
                ScheduleAdapter.ApplyPreset(target, loaded);
            }));
        }

        internal void OpenSave()
        {
            Pawn? target = pawn;
            if (target == null)
            {
                return;
            }
            string initialName = string.IsNullOrWhiteSpace(state.Name) ? target.LabelShort : state.Name;
            Find.WindowStack.Add(new Dialog_SchedulePreset(false,
                delegate { return ScheduleAdapter.CaptureCurrent(target, state.Name)!; }, null, initialName));
        }

        internal void CopySchedule()
        {
            Pawn? target = pawn;
            if (!ScheduleClipboard.Copy(target!))
            {
                Messages.Message(OrderedWork.Localization.OrderedWorkText.T(
                    "OrderedWork.ScheduleClipboard.CopyFailed",
                    "No timetable schedule to copy."), MessageTypeDefOf.RejectInput, false);
                return;
            }
            Messages.Message(string.Format(OrderedWork.Localization.OrderedWorkText.T(
                    "OrderedWork.ScheduleClipboard.Copied",
                    "Schedule copied from {0}."), target?.LabelShort ?? ""),
                MessageTypeDefOf.TaskCompletion, false);
        }

        internal void PasteSchedule()
        {
            Pawn? target = pawn;
            if (!ScheduleClipboard.HasSchedule)
            {
                Messages.Message(OrderedWork.Localization.OrderedWorkText.T(
                    "OrderedWork.ScheduleClipboard.ClipboardEmpty",
                    "No copied schedule."), MessageTypeDefOf.RejectInput, false);
                return;
            }
            if (!ScheduleClipboard.Paste(target!))
            {
                Messages.Message(OrderedWork.Localization.OrderedWorkText.T(
                    "OrderedWork.ScheduleClipboard.PasteFailed",
                    "Could not replace the schedule."), MessageTypeDefOf.RejectInput, false);
                return;
            }
            Messages.Message(string.Format(OrderedWork.Localization.OrderedWorkText.T(
                    "OrderedWork.ScheduleClipboard.Pasted",
                    "Schedule replaced from {0} to {1}."),
                ScheduleClipboard.SourceLabel, target?.LabelShort ?? ""),
                MessageTypeDefOf.TaskCompletion, false);
        }
    }
}
