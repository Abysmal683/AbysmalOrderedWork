using System;
using System.Collections.Generic;
using System.Linq;
using OrderedWork.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace OrderedWork.UI
{
    /// <summary>
    /// Schedule brush selection and paint operation. Paint writes through the
    /// schedule adapter so the pawn timetable is always the live source of truth.
    /// </summary>
    internal sealed class ScheduleBrush
    {
        internal TimeAssignmentDef? Selected;

        internal void Reset()
        {
            Selected = null;
        }

        internal void Ensure()
        {
            if (Selected == null)
            {
                Selected = SchedulePolicyResolver.SanitizeAssignment(null)
                    ?? DefDatabase<TimeAssignmentDef>.AllDefsListForReading
                        .OrderBy(d => d.LabelCap.ToString(), StringComparer.OrdinalIgnoreCase)
                        .FirstOrDefault();
            }
        }

        /// <summary>
        /// Paints/erases one hour immediately. Erasing falls back to the sanitized
        /// non-empty assignment (Anything) because the schedule never has empty hours.
        /// </summary>
        internal bool Paint(Pawn pawn, int hour, bool erase)
        {
            TimeAssignmentDef? def = erase ? null : Selected;
            return ScheduleAdapter.SetHour(pawn, hour, def);
        }

        internal void Draw(Rect rect)
        {
            Ensure();
            if (Selected == null)
            {
                Widgets.Label(rect, OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Schedule.NoAssignment", "No assignment defs"));
                return;
            }
            Color color = ScheduleVisuals.AssignmentColor(Selected);
            Widgets.DrawBoxSolid(new Rect(rect.x, rect.y + 4f, 16f, 16f), color);
            if (Widgets.ButtonText(new Rect(rect.x + 20f, rect.y, rect.width - 20f, rect.height), ScheduleVisuals.ShortLabel(Selected)))
            {
                List<FloatMenuOption> options = new List<FloatMenuOption>();
                foreach (TimeAssignmentDef def in DefDatabase<TimeAssignmentDef>.AllDefsListForReading
                    .OrderBy(d => d.LabelCap.ToString(), StringComparer.OrdinalIgnoreCase))
                {
                    TimeAssignmentDef captured = def;
                    options.Add(new FloatMenuOption(captured.LabelCap.ToString(), delegate { Selected = captured; }));
                }
                Find.WindowStack.Add(new FloatMenu(options));
            }
            TooltipHandler.TipRegion(rect, OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Schedule.BrushTip", "Active schedule brush. Click or drag over a cell to paint this assignment."));
        }
    }
}
