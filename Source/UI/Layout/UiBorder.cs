using UnityEngine;
using Verse;

namespace OrderedWork.UI.Layout
{
    /// <summary>
    /// Shared border/hover drawing for Ordered Work modules. Standardizes:
    /// normal = 1px default border; selected = 2px; forced/lock = 2px red;
    /// hover = 3px translucent highlight drawn on top (last).
    /// Borders are always on the full rect (never inset/outset) to avoid
    /// background-colored gaps and neighbor overlap. Draw order in callers:
    /// fill -> UiBorder.Draw (border) -> UiBorder.DrawHover (hover on top).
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
            Color previous = GUI.color;
            GUI.color = new Color(UiColors.CellHover.r, UiColors.CellHover.g, UiColors.CellHover.b, 0.6f);
            Widgets.DrawBox(rect, 3);
            GUI.color = previous;
        }
    }
}
