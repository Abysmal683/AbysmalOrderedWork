using System;
using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.Core;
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
    /// R41 S52: safe-zone candidate picker on the shared picker standard (search
    /// field, arrow keys, Enter, hover/zebra rows, no initial selection, draggable
    /// and non-resizable, up to ten visible rows with scroll). Candidates are the
    /// aggregated unique zone names across every map; each row shows the zone name
    /// over the map labels that contain it and the tooltip lists every map wrapped
    /// into readable rows.
    /// </summary>
    internal sealed class Dialog_SafeZoneCandidatePicker : Window
    {
        private const float RowHeight = 44f;
        private const float RowGap = UiSpacing.Pad;
        private const int TooltipMapsPerRow = 3;

        private readonly List<ZoneAssignmentService.SafeZoneCandidate> candidates;
        private readonly Action<ZoneAssignmentService.SafeZoneCandidate> onPick;
        private readonly object scrollOwner = new object();
        private string search = "";
        private Vector2 scroll;
        private int selectedIndex = -1;
        private bool initialSizeComputed;
        private Vector2 computedInitialSize;

        public Dialog_SafeZoneCandidatePicker(
            List<ZoneAssignmentService.SafeZoneCandidate> candidates,
            Action<ZoneAssignmentService.SafeZoneCandidate> onPick)
        {
            this.candidates = candidates
                ?? new List<ZoneAssignmentService.SafeZoneCandidate>();
            this.onPick = onPick;
            doCloseX = true;
            doCloseButton = false;
            resizeable = false;
            draggable = true;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = false;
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
                    float maxLabel = UiPresetDialog.MeasureTextWidth(Title());
                    for (int i = 0; i < candidates.Count; i++)
                    {
                        ZoneAssignmentService.SafeZoneCandidate? candidate = candidates[i];
                        if (candidate == null)
                        {
                            continue;
                        }
                        maxLabel = Math.Max(maxLabel,
                            UiPresetDialog.MeasureTextWidth(RowLabel(candidate)));
                        maxLabel = Math.Max(maxLabel,
                            UiPresetDialog.MeasureTextWidth(RowDetail(candidate)));
                    }
                    PresetDialogSize size = PresetDialogMetrics.PickerWindowSize(
                        candidates.Count,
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
                T("AbysmalOrderedWork.Zone.SafeZoneCandidateSearchTip",
                    "Search safe zones by name or map."));
            if (!string.Equals(previousSearch, search, StringComparison.Ordinal))
            {
                selectedIndex = -1;
                scroll = Vector2.zero;
            }

            List<ZoneAssignmentService.SafeZoneCandidate> matches = FilteredCandidates();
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
                    T("AbysmalOrderedWork.Common.NoMatches", "No matches"));
                return;
            }

            UiScrollPane.Draw(listRect, ref scroll,
                Mathf.Max(listRect.height,
                    PresetDialogMetrics.ListContentHeight(matches.Count, RowHeight, RowGap)),
                scrollOwner, delegate(Rect view)
                {
                    for (int i = 0; i < matches.Count; i++)
                    {
                        ZoneAssignmentService.SafeZoneCandidate candidate = matches[i];
                        Rect row = new Rect(0f, i * (RowHeight + RowGap), view.width,
                            RowHeight);
                        PresetRowHit hit = UiPresetDialog.DrawPickerRowTwoLine(row, i,
                            RowLabel(candidate), RowDetail(candidate),
                            i == selectedIndex, RowTooltip(candidate));
                        if (hit.Kind == PresetRowHitKind.Select
                            || hit.Kind == PresetRowHitKind.Activate)
                        {
                            selectedIndex = i;
                            Pick(candidate);
                            return;
                        }
                    }
                }, true, 0f);
        }

        private List<ZoneAssignmentService.SafeZoneCandidate> FilteredCandidates()
        {
            string term = (search ?? "").Trim();
            return candidates
                .Where(candidate => candidate != null)
                .Where(candidate => SafeZoneRules.CandidateMatchesSearch(term,
                    candidate.Label, candidate.Name, candidate.MapLabels))
                .ToList();
        }

        private void PickSelected(List<ZoneAssignmentService.SafeZoneCandidate> matches)
        {
            if (selectedIndex < 0 || selectedIndex >= matches.Count)
            {
                return;
            }
            Pick(matches[selectedIndex]);
        }

        private void Pick(ZoneAssignmentService.SafeZoneCandidate candidate)
        {
            onPick?.Invoke(candidate);
            Close();
        }

        private static string Title()
        {
            return T("AbysmalOrderedWork.Zone.SafeZoneCandidatePickerTitle", "Add safe zone");
        }

        private static string RowLabel(ZoneAssignmentService.SafeZoneCandidate candidate)
        {
            return SafeZoneRules.CandidateRowLabel(candidate.Label, candidate.Name);
        }

        private static string RowDetail(ZoneAssignmentService.SafeZoneCandidate candidate)
        {
            return SafeZoneRules.CandidateMapsDetail(candidate.MapLabels);
        }

        private static string RowTooltip(ZoneAssignmentService.SafeZoneCandidate candidate)
        {
            return SafeZoneRules.CandidateTooltip(candidate.Label, candidate.Name,
                T("AbysmalOrderedWork.Zone.SafeZoneCandidateMapsTip", "Maps with this zone:"),
                candidate.MapLabels, TooltipMapsPerRow);
        }

        private static string T(string key, string fallback)
        {
            return AbysmalOrderedWorkText.T(key, fallback);
        }
    }
}
