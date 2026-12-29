using System;
using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI
{
    /// <summary>
    /// Work Panel add-worktype dropdown (R17 S2, R19 S2, R22 S11): a popup with
    /// the shared gray panel background below the normal window title bar (so the
    /// vanilla close X is never covered by the fill). Its width is measured from
    /// the widest row label so labels fit comfortably, with a generous minimum.
    /// Rows keep only zebra over the panel background plus a hover border (no
    /// extra per-row fill), with the passion icon placed right next to the
    /// worktype + skill level text and the full WorkType tooltip.
    /// </summary>
    internal sealed class WorkPanelAddTypeWindow : Window
    {
        private const float RowHeight = UiSpacing.RowHeight;
        private const float HeaderHeight = UiSpacing.RowHeight;
        private const float RowInset = UiSpacing.Small;

        private readonly string title;
        private readonly List<WorkTypeDef> types;
        private readonly Func<WorkTypeDef, string> label;
        private readonly Func<WorkTypeDef, Passion> passion;
        private readonly Func<WorkTypeDef, string> tooltip;
        private readonly Action<WorkTypeDef> onSelect;
        private Vector2 scroll;
        private string search = "";
        private bool initialSizeComputed;
        private Vector2 computedInitialSize;

        internal WorkPanelAddTypeWindow(
            string title,
            IEnumerable<WorkTypeDef> types,
            Func<WorkTypeDef, string> label,
            Func<WorkTypeDef, Passion> passion,
            Func<WorkTypeDef, string> tooltip,
            Action<WorkTypeDef> onSelect)
        {
            this.title = title ?? "";
            this.types = (types ?? Enumerable.Empty<WorkTypeDef>())
                .Where(type => type != null)
                .ToList();
            this.label = label;
            this.passion = passion;
            this.tooltip = tooltip;
            this.onSelect = onSelect;
            doCloseX = true;
            doCloseButton = false;
            closeOnClickedOutside = true;
            absorbInputAroundWindow = true;
            resizeable = false;
            draggable = true;
            // R19 S2: restore the shared window/panel background and shadow.
            doWindowBackground = true;
            drawShadow = true;
        }

        public override Vector2 InitialSize
        {
            get
            {
                if (!initialSizeComputed)
                {
                    initialSizeComputed = true;
                    computedInitialSize = ComputeInitialSize();
                }
                return computedInitialSize;
            }
        }

        private Vector2 ComputeInitialSize()
        {
            // R24 S14: measure the real row content (label + passion icon) in the same
            // font the rows draw in, and open the popup wide enough to keep labels
            // whole instead of truncating them with "..." while space is wasted.
            GameFont previousFont = Text.Font;
            bool previousWrap = Text.WordWrap;
            Text.Font = GameFont.Small;
            Text.WordWrap = false;
            float maxLabelWidth = 0f;
            try
            {
                for (int i = 0; i < types.Count; i++)
                {
                    string text = label != null ? label(types[i]) : "";
                    if (string.IsNullOrEmpty(text))
                    {
                        continue;
                    }
                    float labelWidth = Text.CalcSize(text).x;
                    if (labelWidth > maxLabelWidth)
                    {
                        maxLabelWidth = labelWidth;
                    }
                }
            }
            finally
            {
                Text.Font = previousFont;
                Text.WordWrap = previousWrap;
            }

            // Content row: label kept whole (measured text + ellipsis slack) plus the
            // gap and the passion icon. Chrome: window margins, row insets and, only
            // when the list can actually overflow, the scrollbar gutter plus a little
            // slack so a vertical bar never clips a row. R25 S20: the narrower cap
            // keeps labels whole without premature ellipsis; rows only elide at the cap.
            float windowChromeHeight = HeaderHeight + UiSpacing.Pad
                + UiSpacing.ControlHeight + UiSpacing.Pad + StandardMargin * 2f;
            int maxVisibleRows = PanelSizeRules.ResolveRowCap(
                PanelSizeRules.UsableExtent(Verse.UI.screenHeight,
                    PresetDialogMetrics.ScreenMargin),
                RowHeight, 0f, windowChromeHeight);
            int visibleRows = types.Count <= 0
                ? 1
                : (types.Count > maxVisibleRows ? maxVisibleRows : types.Count);
            float rowWidth = AddTypeRowLayout.ContentWidth(maxLabelWidth,
                UiSpacing.IconSmall, UiSpacing.Pad);
            float scrollbar = types.Count > maxVisibleRows ? WorkGridScrollView.Thickness : 0f;
            float chrome = StandardMargin * 2f + RowInset * 2f + scrollbar
                + UiSpacing.Pad + UiSpacing.Small;
            float width = AddTypeRowLayout.WindowWidth(rowWidth, chrome, AddTypeRowLayout.MinWindowWidth,
                AddTypeRowLayout.MaxWindowWidthForScreen(Verse.UI.screenWidth));
            width = PanelSizeRules.ClampWindowWidth(width, 0f, Verse.UI.screenWidth,
                PresetDialogMetrics.ScreenMargin);
            // R24 S14/S18: the visible rows fill the list exactly, so a short list gets
            // no vertical bar (and no wasted 20 px gutter) that would clip the labels.
            float height = windowChromeHeight + visibleRows * RowHeight;
            height = PanelSizeRules.ClampWindowHeight(height, 0f, Verse.UI.screenHeight,
                PresetDialogMetrics.ScreenMargin);
            return new Vector2(width, height);
        }

        public override void DoWindowContents(Rect inRect)
        {
            // R22 S11: keep the title bar on the normal window background so the
            // vanilla close X is never covered; the gray panel fill starts below it.
            Rect header = new Rect(0f, 0f, Mathf.Max(0f, inRect.width - UiSpacing.CloseButtonSize - UiSpacing.Small), HeaderHeight);
            Rect body = new Rect(inRect.x, inRect.y + HeaderHeight, inRect.width,
                Mathf.Max(0f, inRect.height - HeaderHeight));
            Widgets.DrawBoxSolid(body, UiColors.PanelBody);
            GameFont previousFont = Text.Font;
            try
            {
                Text.Font = GameFont.Medium;
                WorkPanel.DrawRowText(header, title);
                if (Mouse.IsOver(header))
                {
                    TooltipHandler.TipRegion(header, title);
                }
                Text.Font = GameFont.Small;
                Rect searchRect = new Rect(body.x + RowInset, body.y + UiSpacing.Pad,
                    Mathf.Max(0f, body.width - RowInset * 2f), UiSpacing.ControlHeight);
                search = UiSearchField.Draw(searchRect, search ?? "",
                    AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.WorkTypes.SearchTip", "Search WorkTypes."));
                Rect listRect = new Rect(body.x, searchRect.yMax + UiSpacing.Pad, body.width,
                    Mathf.Max(0f, body.yMax - searchRect.yMax - UiSpacing.Pad));
                List<WorkTypeDef> visible = FilteredTypes();
                if (visible.Count == 0)
                {
                    Widgets.Label(new Rect(listRect.x + RowInset, listRect.y,
                        Mathf.Max(0f, listRect.width - RowInset * 2f), RowHeight),
                        AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.NoMatches", "No matches"));
                    return;
                }
                UiScrollPane.Draw(listRect, ref scroll,
                    Mathf.Max(listRect.height, visible.Count * RowHeight), this, delegate(Rect view)
                    {
                        bool previousWrap = Text.WordWrap;
                        Text.WordWrap = false;
                        try
                        {
                            for (int i = 0; i < visible.Count; i++)
                            {
                                WorkTypeDef type = visible[i];
                                Rect row = new Rect(0f, i * RowHeight, view.width, RowHeight);
                                // R19 S2: zebra straight over the panel background; hover
                                // adds only the standard border, never another fill.
                                UiZebra.Draw(row, i);
                                bool hovered = Mouse.IsOver(row);
                                if (hovered)
                                {
                                    UiBorder.Draw(row, UiBorderStyle.Standard, false, true);
                                }
                                string text = label(type);
                                Rect textArea = WorkPanel.RowSlice(row, row.x + RowInset,
                                    Mathf.Max(0f, row.width - RowInset * 2f));
                                float measuredWidth = Text.CalcSize(text).x;
                                float textWidth = AddTypeRowLayout.TextWidth(textArea.width, measuredWidth,
                                    UiSpacing.IconSmall, UiSpacing.Pad);
                                WorkPanel.DrawRowText(WorkPanel.RowSlice(row, textArea.x, textWidth), text);
                                float iconX = AddTypeRowLayout.IconX(textArea.x, textArea.width, measuredWidth,
                                    UiSpacing.IconSmall, UiSpacing.Pad);
                                Rect iconRect = new Rect(iconX,
                                    row.y + Mathf.Max(0f, (row.height - UiSpacing.IconSmall) * 0.5f),
                                    UiSpacing.IconSmall, UiSpacing.IconSmall);
                                WorkTypePaletteView.DrawPassionIcon(iconRect, passion(type));
                                if (hovered)
                                {
                                    TooltipHandler.TipRegion(row, tooltip(type));
                                }
                                if (Widgets.ButtonInvisible(row))
                                {
                                    onSelect?.Invoke(type);
                                    Close(true);
                                    return;
                                }
                            }
                        }
                        finally
                        {
                            Text.WordWrap = previousWrap;
                        }
                    });
            }
            finally
            {
                Text.Font = previousFont;
            }
        }

        private List<WorkTypeDef> FilteredTypes()
        {
            if (string.IsNullOrWhiteSpace(search))
            {
                return types;
            }
            string query = search.Trim();
            List<WorkTypeDef> result = new List<WorkTypeDef>();
            for (int i = 0; i < types.Count; i++)
            {
                WorkTypeDef type = types[i];
                if (type == null)
                {
                    continue;
                }
                if (Matches(type.labelShort, query)
                    || Matches(type.label, query)
                    || Matches(type.defName, query)
                    || Matches(label(type), query))
                {
                    result.Add(type);
                }
            }
            return result;
        }

        private static bool Matches(string? value, string query)
        {
            return !string.IsNullOrEmpty(value)
                && value!.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
