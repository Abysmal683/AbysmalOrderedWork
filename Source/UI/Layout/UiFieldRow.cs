using UnityEngine;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI.Layout
{
    /// <summary>Label + text field row with a consistent label width.</summary>
    public static class UiFieldRow
    {
        public static string Text(Rect row, string label, string value, float labelWidth = 110f, string? tooltip = null)
        {
            if (!string.IsNullOrEmpty(tooltip))
            {
                TooltipHandler.TipRegion(row, tooltip);
            }
            Widgets.Label(new Rect(row.x, row.y, labelWidth, row.height), label);
            return Widgets.TextField(
                new Rect(row.x + labelWidth + UiSpacing.Pad, row.y, Mathf.Max(40f, row.width - labelWidth - UiSpacing.Pad), row.height),
                value ?? "");
        }
    }
}
