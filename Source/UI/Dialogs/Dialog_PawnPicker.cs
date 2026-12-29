using System;
using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI
{
    /// <summary>
    /// Compact colonist search used from the pawn detail header, on the shared
    /// picker standard (round 37 S44): draggable content-capped window (up to 10
    /// rows with scroll), search field, no default selection and zebra/hover rows.
    /// </summary>
    public sealed class Dialog_PawnPicker : Window
    {
        private readonly List<Pawn> pawns;
        private readonly Action<Pawn> onSelect;
        private readonly object scrollOwner = new object();
        private string query = "";
        private Vector2 scroll;
        private int selectedIndex = -1;
        private bool initialSizeComputed;
        private Vector2 computedInitialSize;

        public Dialog_PawnPicker(List<Pawn> pawns, Action<Pawn> onSelect)
        {
            this.pawns = pawns ?? new List<Pawn>();
            this.onSelect = onSelect;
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
                    string title = Title();
                    float maxLabel = UiPresetDialog.MeasureMaxLabelWidth(
                        pawns.Where(p => p != null && !p.Dead).Select(PawnLabel));
                    maxLabel = Math.Max(maxLabel, UiPresetDialog.MeasureTextWidth(title));
                    PresetDialogSize size = PresetDialogMetrics.PickerWindowSize(
                        pawns.Count,
                        PresetDialogMetrics.PickerRowWidth(maxLabel, null, true), true, 0f,
                        StandardMargin, Verse.UI.screenWidth, Verse.UI.screenHeight);
                    computedInitialSize = new Vector2(size.Width, size.Height);
                }
                return computedInitialSize;
            }
        }

        public override void DoWindowContents(Rect inRect)
        {
            List<Pawn> matches = FilteredPawns();
            UiPresetDialog.HandleListKeys(matches.Count, ref selectedIndex);
            if (UiPresetDialog.TryConsumeConfirm())
            {
                PickSelected(matches);
                return;
            }

            Text.Font = GameFont.Small;
            UiPresetDialog.DrawFrame(inRect, Title(), null, out Rect content);
            UiRows rows = new UiRows(content, UiSpacing.ControlHeight,
                PresetDialogMetrics.Gap);
            Rect searchRow = rows.Next();
            string previousQuery = query;
            query = UiSearchField.Draw(searchRow, query ?? "", Title());
            if (!string.Equals(previousQuery, query, StringComparison.Ordinal))
            {
                selectedIndex = -1;
                scroll = Vector2.zero;
                matches = FilteredPawns();
            }

            Rect listRect = rows.Remaining;
            if (matches.Count == 0)
            {
                UiPresetDialog.DrawEmptyState(listRect,
                    AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.Common.NoMatches", "No matches"));
                return;
            }
            UiScrollPane.Draw(listRect, ref scroll,
                Mathf.Max(listRect.height,
                    PresetDialogMetrics.ListContentHeight(matches.Count)),
                scrollOwner, delegate(Rect view)
                {
                    for (int i = 0; i < matches.Count; i++)
                    {
                        Pawn pawn = matches[i];
                        if (pawn == null)
                        {
                            continue;
                        }
                        Rect row = new Rect(0f,
                            i * (PresetDialogMetrics.RowHeight + PresetDialogMetrics.RowGap),
                            view.width, PresetDialogMetrics.RowHeight);
                        string label = PawnLabel(pawn);
                        RenderTexture? portrait = pawn != null
                            ? PortraitsCache.Get(pawn, new Vector2(32f, 32f), Rot4.South)
                            : null;
                        PresetRowHit hit = UiPresetDialog.DrawPickerRow(row, i, label,
                            null, i == selectedIndex, label, portrait, null);
                        if (hit.Kind == PresetRowHitKind.Select)
                        {
                            selectedIndex = i;
                            Pick(pawn!);
                            return;
                        }
                        if (hit.Kind == PresetRowHitKind.Activate)
                        {
                            Pick(pawn!);
                            return;
                        }
                    }
                });
        }

        private static string Title()
        {
            return AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T(
                "AbysmalOrderedWork.Common.SearchColonist", "Search colonist");
        }

        private static string PawnLabel(Pawn pawn)
        {
            if (pawn == null)
            {
                return "";
            }
            string full = pawn.Name != null ? pawn.Name.ToStringFull : "";
            if (!string.IsNullOrEmpty(full))
            {
                return full;
            }
            return pawn.LabelShort ?? "";
        }

        private List<Pawn> FilteredPawns()
        {
            string term = (query ?? "").Trim();
            return pawns
                .Where(p => p != null && !p.Dead)
                .Where(p => string.IsNullOrEmpty(term)
                    || (p.Name != null && p.Name.ToStringFull.IndexOf(term,
                        StringComparison.OrdinalIgnoreCase) >= 0)
                    || (p.LabelShort ?? "").IndexOf(term,
                        StringComparison.OrdinalIgnoreCase) >= 0)
                .ToList();
        }

        private void PickSelected(List<Pawn> matches)
        {
            if (selectedIndex < 0 || selectedIndex >= matches.Count)
            {
                return;
            }
            Pick(matches[selectedIndex]);
        }

        private void Pick(Pawn pawn)
        {
            onSelect?.Invoke(pawn);
            Close();
        }
    }
}
