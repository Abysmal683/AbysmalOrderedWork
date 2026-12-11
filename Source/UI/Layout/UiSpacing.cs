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

        // Row metrics
        public const float RowHeight = 28f;
        public const float RowGap = 4f;
        public const int MaxVisibleRows = 10;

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

        // Dropdowns
        public const float DropdownMinWidth = 200f;
        public const float DropdownMaxWidth = 260f;
    }
}
