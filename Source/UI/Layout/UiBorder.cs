using UnityEngine;
using Verse;

namespace OrderedWork.UI.Layout
{
    /// <summary>
    /// Shared border/hover drawing for Ordered Work modules. Standardizes:
    /// normal = 1px default border; selected = 2px selected color;
    /// forced = 2px red; hover = RimWorld highlight on the full rect.
    /// Borders are always drawn on the full rect (never inset/outset) to avoid
    /// background-colored gaps and neighbor overlap.
    /// </summary>
    public static class UiBorder
    {
        public static void Draw(Rect rect, bool selected = false, bool forced = false)
        {
            if (forced)
            {
                Color previous = GUI.color;
                GUI.color = UiColors.Forced;
                Widgets.DrawBox(rect, 2);
                GUI.color = previous;
                return;
            }
            if (selected)
            {
                Color previous = GUI.color;
                GUI.color = UiColors.AvailableHighlight;
                Widgets.DrawBox(rect, 2);
                GUI.color = previous;
                return;
            }
            Widgets.DrawBox(rect, 1);
        }

        public static void DrawHover(Rect rect)
        {
            Widgets.DrawHighlight(rect);
        }
    }
}
