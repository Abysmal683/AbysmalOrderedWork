using System;
using AbysmalOrderedWork.Services;
using Verse;

namespace AbysmalOrderedWork.UI
{
    /// <summary>
    /// Live Schedule editor state. The pawn timetable is the source of truth; state
    /// only tracks the save name and sanitizes the timetable once per pawn.
    /// </summary>
    internal sealed class ScheduleEditorState
    {
        internal string Name = "";
        private Pawn? sanitizedPawn;

        internal void Reset()
        {
            Name = "";
            sanitizedPawn = null;
        }

        internal void Ensure(Pawn pawn)
        {
            if (pawn == null || ReferenceEquals(sanitizedPawn, pawn))
            {
                return;
            }
            sanitizedPawn = pawn;
            ScheduleAdapter.SanitizeTimetable(pawn);
        }

        internal void SetPresetName(string? name)
        {
            Name = name ?? "";
        }
    }
}
