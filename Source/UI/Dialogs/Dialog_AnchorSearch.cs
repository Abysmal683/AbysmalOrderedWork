using System;
using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.Localization;
using AbysmalOrderedWork.Services;
using AbysmalOrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI
{
    /// <summary>
    /// Dressing-anchor search on the shared picker standard (round 37 S44):
    /// draggable, non-resizable window whose height fits up to ten rows and
    /// scrolls beyond, search field, no default selection and zebra/hover rows.
    /// </summary>
    internal sealed class Dialog_AnchorSearch : Window
    {
        private const float RowHeight = 44f;
        private const float RowGap = UiSpacing.Pad;

        private readonly List<Thing> anchors;
        private readonly Action<Thing> onSelect;
        private readonly object scrollOwner = new object();
        private string search = "";
        private Vector2 scroll;
        private int selectedIndex = -1;
        private bool initialSizeComputed;
        private Vector2 computedInitialSize;

        public Dialog_AnchorSearch(List<Thing> anchors, Action<Thing> onSelect)
        {
            this.anchors = anchors ?? new List<Thing>();
            this.onSelect = onSelect;
            doCloseX = true;
            doCloseButton = false;
            resizeable = false;
            draggable = true;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = false;
            closeOnAccept = true;
            closeOnCancel = true;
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
                    float maxLabel = UiPresetDialog.MeasureMaxLabelWidth(
                        anchors.Where(anchor => anchor != null).Select(anchor =>
                            anchor.LabelCap + "  ·  "
                            + DressingAnchorService.AnchorGroupLabel(anchor)));
                    PresetDialogSize size = PresetDialogMetrics.PickerWindowSize(
                        anchors.Count,
                        PresetDialogMetrics.PickerRowWidth(maxLabel, null), true, 0f,
                        StandardMargin, Verse.UI.screenWidth, Verse.UI.screenHeight,
                        RowHeight, RowGap);
                    computedInitialSize = new Vector2(size.Width, size.Height);
                }
                return computedInitialSize;
            }
        }

        public override void DoWindowContents(Rect inRect)
        {
            Text.Font = GameFont.Small;
            UiPresetDialog.DrawFrame(inRect, Title(), null, out Rect content);
            UiRows rows = new UiRows(content, UiSpacing.ControlHeight,
                PresetDialogMetrics.Gap);
            Rect searchRow = rows.Next();
            string previousSearch = search;
            search = UiSearchField.Draw(searchRow, search,
                T("AbysmalOrderedWork.Equipment.DressingAnchorSearch", "Search anchors."));
            if (!string.Equals(previousSearch, search, StringComparison.Ordinal))
            {
                selectedIndex = -1;
                scroll = Vector2.zero;
            }

            List<Thing> matches = FilteredAnchors();
            UiPresetDialog.HandleListKeys(matches.Count, ref selectedIndex);
            if (UiPresetDialog.TryConsumeConfirm())
            {
                PickSelected(matches);
                return;
            }

            Rect listRect = rows.Remaining;
            if (matches.Count == 0)
            {
                UiPresetDialog.DrawEmptyState(listRect,
                    T("AbysmalOrderedWork.Equipment.DressingAnchorNoMatches",
                        "No active anchors match."));
                return;
            }

            UiScrollPane.Draw(listRect, ref scroll,
                Mathf.Max(listRect.height,
                    PresetDialogMetrics.ListContentHeight(matches.Count, RowHeight,
                        RowGap)),
                scrollOwner, delegate(Rect view)
                {
                    for (int i = 0; i < matches.Count; i++)
                    {
                        Rect row = new Rect(0f, i * (RowHeight + RowGap), view.width,
                            RowHeight);
                        Thing anchor = matches[i];
                        string group = DressingAnchorService.AnchorGroupLabel(anchor);
                        bool selected = i == selectedIndex;
                        bool hovered = Mouse.IsOver(row)
                            || row.Contains(Event.current.mousePosition);
                        UiZebra.Draw(row, i);
                        if (selected || hovered)
                        {
                            UiBorder.Draw(row, UiBorderStyle.Standard, selected, hovered);
                        }
                        float iconSize = 28f;
                        Rect iconRect = new Rect(row.x + PresetDialogMetrics.CardInset,
                            row.y + Mathf.Max(0f, (row.height - iconSize) * 0.5f),
                            iconSize, iconSize);
                        Widgets.ThingIcon(iconRect, anchor);
                        float textX = iconRect.xMax + PresetDialogMetrics.CardInset;
                        float textWidth = Mathf.Max(0f,
                            row.xMax - PresetDialogMetrics.CardInset - textX);
                        WorkPanel.DrawRowText(new Rect(textX, row.y + 3f, textWidth, 18f),
                            anchor.LabelCap + "  ·  " + group);
                        WorkPanel.DrawRowText(new Rect(textX, row.y + 22f, textWidth, 18f),
                            string.Format(
                                T("AbysmalOrderedWork.Equipment.DressingAnchorSearchDetail",
                                    "{0} cells  ·  {1}"),
                                DressingAnchorService.RadiusFor(anchor),
                                DressingAnchorService.WorkTypeSummary(anchor)));
                        TooltipHandler.TipRegion(row, BuildTooltip(anchor, group));
                        if (Widgets.ButtonInvisible(row))
                        {
                            selectedIndex = i;
                            Pick(anchor);
                            return;
                        }
                    }
                }, true, 0f);
        }

        private List<Thing> FilteredAnchors()
        {
            string term = (search ?? "").Trim();
            return anchors
                .Where(anchor => anchor != null && Matches(anchor, term))
                .OrderBy(anchor => DressingAnchorService.AnchorGroupLabel(anchor),
                    StringComparer.OrdinalIgnoreCase)
                .ThenBy(anchor => anchor.LabelCap, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private void PickSelected(List<Thing> matches)
        {
            if (selectedIndex < 0 || selectedIndex >= matches.Count)
            {
                return;
            }
            Pick(matches[selectedIndex]);
        }

        private void Pick(Thing anchor)
        {
            onSelect?.Invoke(anchor);
            Close();
        }

        private static string Title()
        {
            return T("AbysmalOrderedWork.Equipment.DressingAnchorSearchTitle",
                "Dressing anchors");
        }

        private static string BuildTooltip(Thing anchor, string group)
        {
            return anchor.LabelCap
                + "\n" + string.Format(
                    T("AbysmalOrderedWork.Equipment.DressingAnchorGroup", "Group: {0}"),
                    group)
                + "\n" + string.Format(
                    T("AbysmalOrderedWork.Equipment.DressingAnchorRadius",
                        "Search radius: {0}"),
                    DressingAnchorService.RadiusFor(anchor))
                + "\n" + string.Format(
                    T("AbysmalOrderedWork.Equipment.DressingAnchorWorkTypes",
                        "WorkTypes: {0}"),
                    DressingAnchorService.WorkTypeSummary(anchor));
        }

        private static bool Matches(Thing anchor, string term)
        {
            if (string.IsNullOrEmpty(term))
            {
                return true;
            }
            string haystack = anchor.LabelCap + " "
                + DressingAnchorService.AnchorGroupLabel(anchor) + " "
                + DressingAnchorService.WorkTypeSummary(anchor);
            return haystack.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string T(string key, string fallback)
        {
            return AbysmalOrderedWorkText.T(key, fallback);
        }
    }
}
