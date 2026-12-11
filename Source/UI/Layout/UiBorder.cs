using UnityEngine;
using Verse;

namespace OrderedWork.UI.Layout
{
    /// <summary>
    /// Shared border/hover drawing for Ordered Work modules. Standardizes:
    /// normal = 1px default border; selected = 2px soft green; forced/lock = 2px red;
    /// hover = 3px bright highlight drawn on top (last). Borders are always on the
    /// full rect (never inset/outset) to avoid background-colored gaps and neighbor
    /// overlap. Draw order in callers: fill -> UiBorder.Draw (border) -> UiBorder.DrawHover.
    /// </summary>
    public static class UiBorder
    {
        public static readonly Color SelectedFill = new Color(0.30f, 0.60f, 0.35f, 0.95f);
        public static readonly Color HoverFill = new Color(0.38f, 0.85f, 0.42f, 0.95f);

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
                GUI.color = SelectedFill;
                Widgets.DrawBox(rect, 2);
                GUI.color = previous;
                return;
            }
            Widgets.DrawBox(rect, 1);
        }

        public static void DrawHover(Rect rect)
        {
            Color previous = GUI.color;
            GUI.color = HoverFill;
            Widgets.DrawBox(rect, 3);
            GUI.color = previous;
        }
    }
}
