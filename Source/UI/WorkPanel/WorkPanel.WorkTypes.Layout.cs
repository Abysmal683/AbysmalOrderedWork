using AbysmalOrderedWork.UI.Layout;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI
{
    /// <summary>
    /// Pure layout rule for an add-worktype row (R19 S2, R24 S14): the worktype +
    /// skill text uses the whole text area left of the passion icon so it is never
    /// elided while there is space, and the icon sits right next to the measured
    /// text, clamped to the row edge when the label is too long.
    /// </summary>
    public static class AddTypeRowLayout
    {
        public const float MinWindowWidth = 340f;
        public const float MaxWindowWidth = 630f;
        public const float ScreenMargin = 16f;
        public const float EllipsisPadding = UiSpacing.EllipsisPadding;

        /// <summary>
        /// Window width for the add-worktype popup (R22 S11): grow with the widest
        /// measured row label plus its chrome so labels are never clipped by a narrow
        /// fixed popup, and keep a generous minimum so the list uses the available area.
        /// </summary>
        public static float WindowWidth(float maxLabelWidth, float chromeWidth)
        {
            return WindowWidth(maxLabelWidth, chromeWidth, MinWindowWidth, MaxWindowWidth);
        }

        public static float WindowWidth(float maxLabelWidth, float chromeWidth, float minWidth, float maxWidth)
        {
            if (minWidth < 0f)
            {
                minWidth = 0f;
            }
            if (maxWidth < minWidth)
            {
                maxWidth = minWidth;
            }
            float label = maxLabelWidth > 0f ? maxLabelWidth : 0f;
            float chrome = chromeWidth > 0f ? chromeWidth : 0f;
            float width = label + chrome;
            if (width < minWidth)
            {
                width = minWidth;
            }
            if (width > maxWidth)
            {
                width = maxWidth;
            }
            return width;
        }

        /// <summary>
        /// Largest popup width that fits the screen (R25 S20): the popup stays near
        /// 630 px so it no longer wastes horizontal space, and the width is additionally
        /// limited to the available screen width so long localized rows fit instead of
        /// eliding while the screen has room. A non-positive screen width (no UI yet)
        /// falls back to the fixed cap.
        /// </summary>
        public static float MaxWindowWidthForScreen(float screenWidth)
        {
            if (screenWidth <= 0f)
            {
                return MaxWindowWidth;
            }
            float available = screenWidth - ScreenMargin * 2f;
            if (available < MinWindowWidth)
            {
                return MinWindowWidth;
            }
            return available < MaxWindowWidth ? available : MaxWindowWidth;
        }

        /// <summary>
        /// Width of one measured row's real content (R24 S14): the label kept whole
        /// (with the RimWorld ellipsis slack) followed by the gap and the passion icon.
        /// </summary>
        public static float ContentWidth(float maxLabelWidth, float iconSize, float gap)
        {
            float label = maxLabelWidth > 0f ? maxLabelWidth : 0f;
            float icon = iconSize > 0f ? iconSize : 0f;
            float spacing = gap > 0f ? gap : 0f;
            return label + UiSpacing.EllipsisSlack + EllipsisPadding + icon + spacing;
        }

        /// <summary>
        /// Width of the label rect: the whole text area left of the icon, so the
        /// label is only elided when it truly runs out of space (R24 S14).
        /// </summary>
        public static float TextWidth(float availableWidth, float measuredTextWidth, float iconSize, float gap)
        {
            // Plain float math (no UnityEngine helpers) so the rule stays testable
            // without the RimWorld/Unity runtime, matching UiDragCardLayout.
            if (measuredTextWidth < 0f)
            {
                return 0f;
            }
            float icon = iconSize > 0f ? iconSize : 0f;
            float spacing = gap > 0f ? gap : 0f;
            float maxText = availableWidth - icon - spacing;
            return maxText > 0f ? maxText : 0f;
        }

        /// <summary>X of the passion icon: right after the visible label, clamped to the row.</summary>
        public static float IconX(float textX, float availableWidth, float measuredTextWidth, float iconSize, float gap)
        {
            float icon = iconSize > 0f ? iconSize : 0f;
            float spacing = gap > 0f ? gap : 0f;
            float maxText = availableWidth - icon - spacing;
            if (maxText < 0f)
            {
                maxText = 0f;
            }
            float label = measuredTextWidth > 0f ? measuredTextWidth : 0f;
            if (label > maxText)
            {
                label = maxText;
            }
            return textX + label + spacing;
        }
    }
}
