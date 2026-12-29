using UnityEngine;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI.Layout
{
    /// <summary>
    /// Selectable card used by the equipment cells, candidate rows and set rows.
    /// Centralizes card colors, insets, icon placement and click handling.
    /// The background is aesthetics only (UiColors.Card unless an explicit fill
    /// is passed); selection, state and hover are border-only through UiBorder.
    /// </summary>
    public static class UiCard
    {
        public static float RowHeight(bool hasSubLabel)
        {
            Text.Font = GameFont.Small;
            float lines = hasSubLabel ? 2f : 1f;
            // R18 S3: floor heights are multiples of 4 (40 two-line, 32 one-line).
            return Mathf.Max(hasSubLabel ? 40f : 32f, Text.LineHeight * lines + UiSpacing.LargeGap);
        }
        public static bool Draw(
            Rect rect,
            string label,
            string? subLabel = null,
            bool selected = false,
            Texture2D? icon = null,
            string? tooltip = null,
            Color? state = null,
            Color? fill = null,
            bool interactive = true,
            Color? labelColor = null)
        {
            Widgets.DrawBoxSolid(rect, fill ?? UiColors.Card);
            bool hovered = Mouse.IsOver(rect) || rect.Contains(Event.current.mousePosition);
            UiBorder.Draw(rect, UiBorderStyle.Standard, selected, hovered, state);
            if (!string.IsNullOrEmpty(tooltip))
            {
                TooltipHandler.TipRegion(rect, tooltip);
            }

            Rect content = UiInset.All(rect, UiSpacing.RowPadding);
            float x = content.x;
            if (icon != null)
            {
                float iconSize = Mathf.Min(content.height - UiSpacing.Pad, 28f);
                GUI.DrawTexture(new Rect(content.x, content.y + (content.height - iconSize) / 2f, iconSize, iconSize), icon);
                x += iconSize + UiSpacing.RowPadding;
            }

            float textWidth = Mathf.Max(0f, content.xMax - x);
            float lineHeight = Text.LineHeight;
            bool twoLines = !string.IsNullOrEmpty(subLabel)
                && content.height >= lineHeight * 2f;
            TextAnchor previousAnchor = Text.Anchor;
            Text.Anchor = TextAnchor.UpperLeft;
            Color? previousLabelColor = null;
            if (labelColor.HasValue)
            {
                previousLabelColor = GUI.color;
                GUI.color = labelColor.Value;
            }
            if (string.IsNullOrEmpty(subLabel))
            {
                float top = content.y + Mathf.Max(0f, (content.height - lineHeight) * 0.5f);
                Widgets.LabelEllipses(new Rect(x, top, textWidth, lineHeight), label);
            }
            else if (twoLines)
            {
                float top = content.y + Mathf.Max(0f, (content.height - lineHeight * 2f) * 0.5f);
                Widgets.LabelEllipses(new Rect(x, top, textWidth, lineHeight), label);
                Widgets.LabelEllipses(new Rect(x, top + lineHeight, textWidth, lineHeight), subLabel);
            }
            else
            {
                // A short row still has to be readable: keep the main label and
                // the secondary text on one line instead of clipping both.
                float top = content.y + Mathf.Max(0f, (content.height - lineHeight) * 0.5f);
                Widgets.LabelEllipses(new Rect(x, top, textWidth, lineHeight),
                    label + " · " + subLabel);
            }
            if (previousLabelColor.HasValue)
            {
                GUI.color = previousLabelColor.Value;
            }
            Text.Anchor = previousAnchor;

            return interactive && Widgets.ButtonInvisible(rect);
        }
    }
}
