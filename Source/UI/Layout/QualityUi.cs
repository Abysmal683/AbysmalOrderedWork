using RimWorld;
using UnityEngine;
using Verse;

namespace OrderedWork.UI.Layout
{
    /// <summary>
    /// Shared quality label and dot badge helpers for clothing/equipment views.
    /// Every helper restores the GUI color and font it changes.
    /// </summary>
    internal static class QualityUi
    {
        internal const float DotSize = 8f;
        internal const float DotBorder = 1f;
        internal const float DotGap = 4f;
        internal const float DotReserve = DotSize + DotGap;
        internal const float BadgeInset = 3f;

        internal static void DrawLabel(Rect rect, string label, QualityCategory quality,
            bool ellipses = false, GameFont font = GameFont.Small)
        {
            if (string.IsNullOrEmpty(label))
            {
                return;
            }
            Color previousColor = GUI.color;
            GameFont previousFont = Text.Font;
            Text.Font = font;
            GUI.color = QualityColorRegistry.GetColor(quality);
            if (ellipses)
            {
                Widgets.LabelEllipses(rect, label);
            }
            else
            {
                Widgets.Label(rect, label);
            }
            GUI.color = previousColor;
            Text.Font = previousFont;
        }

        internal static void DrawDot(Rect rect, QualityCategory quality)
        {
            if (rect.width <= 0f || rect.height <= 0f)
            {
                return;
            }
            Widgets.DrawBoxSolid(rect, UiColors.ExtraDark);
            float inset = Mathf.Min(DotBorder, Mathf.Min(rect.width, rect.height) * 0.25f);
            Rect inner = new Rect(rect.x + inset, rect.y + inset,
                Mathf.Max(0f, rect.width - inset * 2f),
                Mathf.Max(0f, rect.height - inset * 2f));
            Widgets.DrawBoxSolid(inner, QualityColorRegistry.GetColor(quality));
        }

        internal static void DrawDot(float x, float y, QualityCategory quality)
        {
            DrawDot(new Rect(x, y, DotSize, DotSize), quality);
        }

        internal static void DrawBadge(Rect card, QualityCategory quality)
        {
            DrawBadge(card, BadgeInset, BadgeInset, quality);
        }

        internal static void DrawBadge(Rect card, float rightInset, float topInset,
            QualityCategory quality)
        {
            Rect badge = new Rect(card.xMax - rightInset - DotSize,
                card.y + topInset, DotSize, DotSize);
            DrawDot(badge, quality);
        }
    }
}
