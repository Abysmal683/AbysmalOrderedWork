using System.Collections.Generic;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Services;
using RimWorld;
using Verse;

namespace AbysmalOrderedWork.UI
{
    /// <summary>
    /// Session-only clipboard for a pawn's complete 24-hour vanilla timetable.
    /// Stores only sanitized TimeAssignmentDef defNames and the source label;
    /// never retains a Pawn/Thing, never persists and never touches focus,
    /// presets, zones or work priorities.
    /// </summary>
    internal static class ScheduleClipboard
    {
        private static List<string> slots = new List<string>();
        private static string sourceLabel = "";

        internal static bool HasSchedule => ScheduleClipboardRules.IsValid(slots);
        internal static string SourceLabel => sourceLabel;

        internal static bool Copy(Pawn source)
        {
            if (source == null || source.timetable == null)
            {
                return false;
            }
            List<string?> current = new List<string?>(ScheduleRules.SlotCount);
            for (int hour = 0; hour < ScheduleRules.SlotCount; hour++)
            {
                TimeAssignmentDef? def = source.timetable.GetAssignment(hour);
                current.Add(def != null ? def.defName : null);
            }
            List<string> captured = ScheduleClipboardRules.Capture(current,
                SchedulePolicyResolver.AvailableAssignmentDefNames(),
                SchedulePolicyResolver.FallbackAssignmentDefName());
            if (!ScheduleClipboardRules.IsValid(captured))
            {
                return false;
            }
            slots = captured;
            sourceLabel = source.LabelShort ?? "";
            return true;
        }

        internal static bool Paste(Pawn target)
        {
            if (target == null || target.timetable == null || !HasSchedule)
            {
                return false;
            }
            List<string>? resolved = ScheduleClipboardRules.ResolveForApply(slots,
                SchedulePolicyResolver.AvailableAssignmentDefNames(),
                SchedulePolicyResolver.FallbackAssignmentDefName());
            if (resolved == null)
            {
                return false;
            }
            bool applied = false;
            for (int hour = 0; hour < ScheduleRules.SlotCount; hour++)
            {
                TimeAssignmentDef? def = SchedulePolicyResolver.ResolveDef(resolved[hour])
                    ?? SchedulePolicyResolver.SanitizeAssignment(null);
                if (def == null)
                {
                    continue;
                }
                applied |= ScheduleAdapter.SetHour(target, hour, def);
            }
            return applied;
        }
    }
}
