using RimWorld;
using UnityEngine;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI.Layout
{
    /// <summary>
    /// Shared quality background and quality label helpers for clothing/equipment
    /// views. Every helper restores the GUI color and font it changes.
    /// </summary>
    internal static class QualityUi
    {
        internal const float BackgroundQualityWeight = 0.32f;

        internal static Color CardBackground(Thing? thing)
        {
            return CardBackground(UiColors.Card, thing);
        }

        internal static Color CardBackground(Color baseColor, Thing? thing)
        {
            if (thing == null || !thing.TryGetQuality(out QualityCategory quality))
            {
                return baseColor;
            }
            Color qualityColor = QualityColorRegistry.GetColor(quality);
            float baseWeight = 1f - BackgroundQualityWeight;
            return new Color(
                baseColor.r * baseWeight + qualityColor.r * BackgroundQualityWeight,
                baseColor.g * baseWeight + qualityColor.g * BackgroundQualityWeight,
                baseColor.b * baseWeight + qualityColor.b * BackgroundQualityWeight,
                1f);
        }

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
    }
}
