namespace AbysmalOrderedWork.Core
{
    /// <summary>Width/height pair for a window clamped to the usable screen.</summary>
    public struct PanelWindowSize
    {
        public float Width { get; set; }
        public float Height { get; set; }
    }

    /// <summary>
    /// Shared pure panel/picker sizing rules (measures-aesthetics T4): large
    /// panels show up to ten rows while compact/small viewports show five, and
    /// windows never exceed the usable screen (screen minus a margin per side).
    /// No UnityEngine or RimWorld types so the rules stay testable in Core.
    /// </summary>
    public static class PanelSizeRules
    {
        public const int LargeRows = 10;
        public const int CompactRows = 5;
        public const float DefaultScreenMargin = 16f;

        /// <summary>Usable extent after removing the given margin per side; falls back to the screen extent when margins consume it.</summary>
        public static float UsableExtent(float screenExtent, float margin)
        {
            if (!IsFinite(screenExtent) || screenExtent <= 0f)
            {
                return 0f;
            }
            float safeMargin = IsFinite(margin) && margin > 0f ? margin : 0f;
            float usable = screenExtent - safeMargin * 2f;
            if (usable <= 0f)
            {
                return screenExtent;
            }
            return usable;
        }

        /// <summary>
        /// Returns <see cref="LargeRows"/> when ten rows plus gaps and chrome fit
        /// the available height, otherwise <see cref="CompactRows"/> (stays five
        /// even when even five do not fit; the scroll pane handles the overflow).
        /// </summary>
        public static int ResolveRowCap(float availableHeight, float rowHeight,
            float rowGap, float chromeHeight)
        {
            if (!IsFinite(availableHeight) || !IsFinite(rowHeight) || rowHeight <= 0f)
            {
                return CompactRows;
            }
            float gap = IsFinite(rowGap) && rowGap > 0f ? rowGap : 0f;
            float chrome = IsFinite(chromeHeight) && chromeHeight > 0f ? chromeHeight : 0f;
            float required = LargeRows * rowHeight + (LargeRows - 1) * gap + chrome;
            return availableHeight + 0.001f >= required ? LargeRows : CompactRows;
        }

        public static bool IsCompact(float availableHeight, float rowHeight,
            float rowGap, float chromeHeight)
        {
            return ResolveRowCap(availableHeight, rowHeight, rowGap, chromeHeight)
                == CompactRows;
        }

        public static int ResolveVisibleRows(int count, float availableHeight,
            float rowHeight, float rowGap, float chromeHeight)
        {
            if (count <= 0)
            {
                return 0;
            }
            int cap = ResolveRowCap(availableHeight, rowHeight, rowGap, chromeHeight);
            return count > cap ? cap : count;
        }

        public static float ClampWindowWidth(float width, float screenWidth, float margin)
        {
            return ClampWindowWidth(width, 0f, screenWidth, margin);
        }

        public static float ClampWindowWidth(float width, float minWidth,
            float screenWidth, float margin)
        {
            float value = IsFinite(width) && width > 0f ? width : 0f;
            if (!IsFinite(screenWidth) || screenWidth <= 0f)
            {
                float fallbackMin = IsFinite(minWidth) && minWidth > 0f ? minWidth : 0f;
                return value < fallbackMin ? fallbackMin : value;
            }
            float usable = UsableExtent(screenWidth, margin);
            float min = IsFinite(minWidth) && minWidth > 0f ? minWidth : 0f;
            if (min > usable)
            {
                min = usable;
            }
            if (value < min)
            {
                value = min;
            }
            if (value > usable)
            {
                value = usable;
            }
            return value > 0f ? value : 0f;
        }

        public static float ClampWindowHeight(float height, float screenHeight, float margin)
        {
            return ClampWindowHeight(height, 0f, screenHeight, margin);
        }

        public static float ClampWindowHeight(float height, float minHeight,
            float screenHeight, float margin)
        {
            float value = IsFinite(height) && height > 0f ? height : 0f;
            if (!IsFinite(screenHeight) || screenHeight <= 0f)
            {
                float fallbackMin = IsFinite(minHeight) && minHeight > 0f ? minHeight : 0f;
                return value < fallbackMin ? fallbackMin : value;
            }
            float usable = UsableExtent(screenHeight, margin);
            float min = IsFinite(minHeight) && minHeight > 0f ? minHeight : 0f;
            if (min > usable)
            {
                min = usable;
            }
            if (value < min)
            {
                value = min;
            }
            if (value > usable)
            {
                value = usable;
            }
            return value > 0f ? value : 0f;
        }

        public static PanelWindowSize ClampWindowSize(float width, float height,
            float screenWidth, float screenHeight, float margin)
        {
            return ClampWindowSize(width, height, 0f, 0f, screenWidth, screenHeight, margin);
        }

        public static PanelWindowSize ClampWindowSize(float width, float height,
            float minWidth, float minHeight, float screenWidth, float screenHeight,
            float margin)
        {
            return new PanelWindowSize
            {
                Width = ClampWindowWidth(width, minWidth, screenWidth, margin),
                Height = ClampWindowHeight(height, minHeight, screenHeight, margin)
            };
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
