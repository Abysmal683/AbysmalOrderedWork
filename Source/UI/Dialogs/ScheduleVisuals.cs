using System;
using OrderedWork.Core;
using RimWorld;
using UnityEngine;
using Verse;

namespace OrderedWork.UI
{
    internal static class ScheduleVisuals
    {
        internal static string ShortLabel(TimeAssignmentDef def)
        {
            return ShortLabel(def, 999f);
        }

        internal static string ShortLabel(TimeAssignmentDef def, float width)
        {
            if (def == null)
            {
                return "—";
            }
            string label = def.LabelCap.ToString();
            if (string.IsNullOrEmpty(label))
            {
                label = def.defName ?? "—";
            }
            if (width < 36f)
            {
                return label.Length <= 1 ? label : label.Substring(0, 1).ToUpperInvariant();
            }
            if (width < 54f && label.Length > 3)
            {
                return label.Substring(0, 3);
            }
            return label.Length <= 5 ? label : label.Substring(0, 5);
        }

        internal static Color AssignmentColor(TimeAssignmentDef def)
        {
            if (def == null)
            {
                return new Color(0.18f, 0.18f, 0.20f, 1f);
            }
            Color color = def.color;
            if (color.a <= 0.01f || (color.r <= 0.01f && color.g <= 0.01f && color.b <= 0.01f))
            {
                int hash = 0;
                string name = def.defName ?? def.label ?? OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Common.Unknown", "unknown");
                for (int i = 0; i < name.Length; i++)
                {
                    hash = (hash * 31 + name[i]) & 0x7fffffff;
                }
                color = Color.HSVToRGB((hash % 360) / 360f, 0.55f, 0.75f);
            }
            color.a = 1f;
            return color;
        }

        /// <summary>Current-hour color from the pure 24h blue/violet - orange/yellow gradient.</summary>
        internal static Color CurrentHourColor(int hour)
        {
            ScheduleHourColor color = ScheduleRules.HourColor(hour);
            return new Color(color.R, color.G, color.B, 1f);
        }

        /// <summary>
        /// Renders the current hour as vertical gradient bars on the cell edges
        /// instead of a translucent overlay covering the hour column.
        /// </summary>
        internal static void DrawCurrentHourBars(Rect cell, int hour, float thickness = 2f)
        {
            if (cell.width <= 0f || cell.height <= 0f)
            {
                return;
            }
            float bar = Mathf.Min(thickness, cell.width * 0.5f);
            Color color = CurrentHourColor(hour);
            Widgets.DrawBoxSolid(new Rect(cell.x, cell.y, bar, cell.height), color);
            Widgets.DrawBoxSolid(new Rect(cell.xMax - bar, cell.y, bar, cell.height), color);
        }
    }
}
