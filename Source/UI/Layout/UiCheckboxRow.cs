using System;
using UnityEngine;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI.Layout
{
    /// <summary>
    /// Pure geometry for the shared Config Mod checkbox row: left-aligned icon
    /// before the label, a short leader line between them and a subtle separator
    /// across the row width. No Unity types so the layout stays testable.
    /// </summary>
    public struct CheckboxRowLayout
    {
        public float IconX;
        public float IconY;
        public float IconSize;
        public float LeaderX;
        public float LeaderY;
        public float LeaderWidth;
        public float LeaderHeight;
        public float SeparatorX;
        public float SeparatorY;
        public float SeparatorWidth;
        public float SeparatorHeight;
        public float LabelX;
        public float LabelWidth;
        public float LabelHeight;
    }

    public static class UiCheckboxRowMetrics
    {
        public const float RowHeight = UiSpacing.ControlHeight;
        public const float IconSize = UiSpacing.IconMedium;
        public const float IconInset = UiSpacing.Pad;
        public const float LeaderGap = UiSpacing.Pad;
        public const float LeaderLength = UiSpacing.Small;
        public const float LabelGap = UiSpacing.Pad;
        public const float SeparatorHeight = 1f;
        public const float LineAlpha = 0.45f;

        public static CheckboxRowLayout Layout(float rowWidth, float rowHeight)
        {
            float width = rowWidth > 0f ? rowWidth : 0f;
            float height = rowHeight > 0f ? rowHeight : RowHeight;
            float availableForIcon = Math.Max(0f, width - IconInset * 2f);
            float iconSize = Math.Min(IconSize, Math.Min(height, availableForIcon));
            float iconX = Math.Min(IconInset, Math.Max(0f, width - iconSize));
            float iconY = Math.Max(0f, (height - iconSize) * 0.5f);
            float iconRight = iconX + iconSize;
            float leaderX = Math.Min(width, iconRight + LeaderGap);
            float leaderWidth = Math.Max(0f,
                Math.Min(LeaderLength, Math.Max(0f, width - leaderX - LeaderGap - LabelGap)));
            float labelX = Math.Min(width, leaderX + LeaderLength + LabelGap);
            float labelWidth = Math.Max(0f, width - labelX - IconInset);
            float lineY = Math.Max(0f, height - SeparatorHeight);

            return new CheckboxRowLayout
            {
                IconX = iconX,
                IconY = iconY,
                IconSize = iconSize,
                LeaderX = leaderX,
                LeaderY = Math.Max(0f, (height - SeparatorHeight) * 0.5f),
                LeaderWidth = leaderWidth,
                LeaderHeight = SeparatorHeight,
                SeparatorX = 0f,
                SeparatorY = lineY,
                SeparatorWidth = width,
                SeparatorHeight = width > 0f && height > 0f ? SeparatorHeight : 0f,
                LabelX = labelX,
                LabelWidth = labelWidth,
                LabelHeight = height
            };
        }
    }

    /// <summary>
    /// Single shared Config Mod checkbox row: checkbox left of the label,
    /// full-row hover highlight, subtle leader/separator line and whole-row
    /// click/label toggling with disabled and tooltip support.
    /// </summary>
    public static class UiCheckboxRow
    {
        public static bool Draw(Listing_Standard list, string label, ref bool value,
            bool disabled = false, string? tooltip = null)
        {
            return Draw(list.GetRect(UiCheckboxRowMetrics.RowHeight), label, ref value,
                disabled, tooltip);
        }

        public static bool Draw(Rect row, string label, ref bool value,
            bool disabled = false, string? tooltip = null)
        {
            bool before = value;
            if (Mouse.IsOver(row))
            {
                Widgets.DrawHighlight(row);
            }

            CheckboxRowLayout layout = UiCheckboxRowMetrics.Layout(row.width, row.height);
            DrawLines(row, layout);

            bool displayed = value;
            Widgets.Checkbox(new Vector2(row.x + layout.IconX, row.y + layout.IconY),
                ref displayed, layout.IconSize, disabled);
            if (displayed != value)
            {
                value = displayed;
            }

            TextAnchor previousAnchor = Text.Anchor;
            Text.Anchor = TextAnchor.MiddleLeft;
            if (layout.LabelWidth > 0f)
            {
                Widgets.LabelEllipses(new Rect(row.x + layout.LabelX, row.y,
                    layout.LabelWidth, layout.LabelHeight), label ?? "");
            }
            Text.Anchor = previousAnchor;

            if (!string.IsNullOrEmpty(tooltip))
            {
                TooltipHandler.TipRegion(row, tooltip);
            }

            if (!disabled && displayed == before
                && Event.current != null && Event.current.type != EventType.Used
                && Widgets.ButtonInvisible(row))
            {
                value = !value;
            }

            return value != before;
        }

        private static void DrawLines(Rect row, CheckboxRowLayout layout)
        {
            Color previous = GUI.color;
            Color baseColor = UiColors.BorderDefault;
            GUI.color = new Color(baseColor.r, baseColor.g, baseColor.b,
                baseColor.a * UiCheckboxRowMetrics.LineAlpha);
            if (layout.LeaderWidth > 0f && layout.LeaderHeight > 0f)
            {
                Widgets.DrawBoxSolid(new Rect(row.x + layout.LeaderX,
                    row.y + layout.LeaderY, layout.LeaderWidth, layout.LeaderHeight),
                    GUI.color);
            }
            if (layout.SeparatorWidth > 0f && layout.SeparatorHeight > 0f)
            {
                Widgets.DrawBoxSolid(new Rect(row.x + layout.SeparatorX,
                    row.y + layout.SeparatorY, layout.SeparatorWidth,
                    layout.SeparatorHeight), GUI.color);
            }
            GUI.color = previous;
        }
    }
}
