using System;
using System.Collections.Generic;
using System.Linq;
using OrderedWork.Core;
using OrderedWork.Services;
using OrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;

namespace OrderedWork.UI
{
    /// <summary>
    /// Schedule brush selection and paint operation. Paint writes through the
    /// schedule adapter so the pawn timetable is always the live source of truth.
    /// The palette control lives in the shared <see cref="UiPaintPalette"/>.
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
            List<TimeAssignmentDef> defs = DefDatabase<TimeAssignmentDef>.AllDefsListForReading
                .OrderBy(d => d.LabelCap.ToString(), StringComparer.OrdinalIgnoreCase)
                .ToList();
            List<UiPaintSwatch> options = new List<UiPaintSwatch>(defs.Count);
            for (int i = 0; i < defs.Count; i++)
            {
                options.Add(new UiPaintSwatch(defs[i].LabelCap.ToString(), ScheduleVisuals.AssignmentColor(defs[i])));
            }
            UiPaintPalette.Draw(rect, ScheduleVisuals.AssignmentColor(Selected), ScheduleVisuals.ShortLabel(Selected),
                OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Schedule.BrushTip",
                    "Active schedule brush. Click or drag over a cell to paint this assignment."),
                options,
                delegate(int index)
                {
                    if (index >= 0 && index < defs.Count)
                    {
                        Selected = defs[index];
                    }
                });
        }
    }
}
