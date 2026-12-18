using UnityEngine;

namespace OrderedWork.UI.Layout
{
    /// <summary>
    /// Shared spacing and sizing constants for Ordered Work panels. Centralizes
    /// paddings, gaps, row heights and panel dimensions so views stay consistent
    /// (mirrors UiColors for spacing). Values derived from existing module
    /// references (UiPanel.Padding=6, UiCard inset=6, WorkControlMetrics).
    /// </summary>
    public static class UiSpacing
    {
        // Micro / base spacing
        public const float Micro = 2f;
        public const float Pad = 4f;          // small gap (UiPanel uses PanelPadding for modules)
        public const float Gap = 4f;
        public const float RowPadding = 6f;   // matches UiPanel.Padding / UiCard inset
        public const float PanelPadding = 6f;  // standard module padding (UiPanel.Padding)
        public const float Large = 16f;
        public const float Small = 8f;
        public const float Medium = 10f;
        public const float MediumLarge = 12f;
        public const float LargeGap = 14f;
        public const float XLarge = 18f;

        // Row metrics
        public const float RowHeight = 28f;
        public const float RowGap = 4f;
        public const int MaxVisibleRows = 10;

        // Compact rows, one-line labels and section heading bands
        public const float CompactRowHeight = 20f;    // compact list row / one-line label height
        public const float SectionBodyOffset = 22f;   // body top below a CompactRowHeight heading
        public const float ControlHeight = 24f;       // standard button, search field or switch
        public const float ControlWidthWide = 120f;   // wide inline action button

        // Panel dimensions (dynamic)
        public const float LeftColumnRatio = 0.22f;
        public const float LeftColumnMin = 120f;
        public const float LeftColumnMax = 260f;
        public const float MinBodyHeight = 40f;
        public const float MinPanelWidth = 400f;
        public const float MaxPanelWidth = 900f;

        // Fixed elements
        public const float ResizeGripWidth = 160f;
        public const float ResizeGripHeight = 12f;
        public const float CloseButtonSize = 18f;
        public const float IconSmall = 16f;
        public const float IconMedium = 20f;
        public const float IconLarge = 24f;

        // RimWorld's Widgets.LabelEllipses (Text.ClampTextWithEllipsis) keeps the full
        // label only when the rect is at least 13 px wider than the measured text, so
        // a rect sized from a measured label must add that slack or the label is cut
        // with "..." even though it fits (R24 S14/S15/S18).
        public const float EllipsisSlack = 13f;
        public const float EllipsisPadding = 1f;      // float-rounding guard on top of EllipsisSlack

        // Dropdowns
        public const float DropdownMinWidth = 200f;
        public const float DropdownMaxWidth = 260f;

        // ---- Rect helpers (respect Pad/PanelPadding/RowHeight) ----

        public static Rect FullWidthRow(Rect area, float height)
        {
            return new Rect(area.x, area.y, area.width, height);
        }

        public static Rect BodyBelowHeader(Rect area, float headerHeight, float gap = 0f)
        {
            return new Rect(area.x, area.y + headerHeight + gap, area.width,
                Mathf.Max(0f, area.height - headerHeight - gap));
        }

        public static Rect RightAligned(Rect area, float width, float height, float margin = 0f)
        {
            return new Rect(area.xMax - width - margin, area.y + margin, width, height);
        }

        public static Rect Centered(Rect area, float width, float height)
        {
            return new Rect(area.x + (area.width - width) / 2f, area.y + (area.height - height) / 2f, width, height);
        }

        public static Rect Inset(Rect area, float padding)
        {
            return new Rect(area.x + padding, area.y + padding, Mathf.Max(0f, area.width - padding * 2f), Mathf.Max(0f, area.height - padding * 2f));
        }

        public static Rect CompactEmptyState(Rect area)
        {
            return new Rect(area.x + Micro, area.y + Micro, Mathf.Max(0f, area.width - Pad), CompactRowHeight);
        }

        /// <summary>
        /// Width for a label rect sized from its measured text: keeps the label whole
        /// while it fits (measured text + the 13 px RimWorld ellipsis tolerance + 1 px
        /// float safety) and never exceeds <paramref name="maxWidth"/>, so it only
        /// elides when it truly runs out of space. Plain float math.
        /// </summary>
        public static float FitLabelWidth(float measuredWidth, float maxWidth)
        {
            if (measuredWidth <= 0f || maxWidth <= 0f)
            {
                return 0f;
            }
            float wanted = measuredWidth + EllipsisSlack + EllipsisPadding;
            return wanted < maxWidth ? wanted : maxWidth;
        }
    }
}
