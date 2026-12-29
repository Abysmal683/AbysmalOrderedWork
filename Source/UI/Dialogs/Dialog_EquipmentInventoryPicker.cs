using System;
using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.Localization;
using AbysmalOrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI
{
    /// <summary>
    /// Generic def picker for the pawn's required-inventory view. On the shared
    /// picker standard (round 37 S44): draggable, non-resizable content-capped
    /// window (up to 10 rows with scroll), search, no default selection and
    /// zebra/hover rows through the shared row helper.
    /// </summary>
    public sealed class Dialog_EquipmentInventoryPicker : Window
    {
        private readonly Action<string> onPick;
        private readonly object scrollOwner = new object();
        private string search = "";
        private Vector2 scroll;
        private int selectedIndex = -1;
        private bool initialSizeComputed;
        private Vector2 computedInitialSize;

        public Dialog_EquipmentInventoryPicker(Action<string> onPick)
        {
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
                    List<ThingDef> eligible = DefDatabase<ThingDef>.AllDefsListForReading
                        .Where(def => def != null && def.EverHaulable && !def.IsCorpse)
                        .Take(300)
                        .ToList();
                    float maxLabel = UiPresetDialog.MeasureMaxLabelWidth(
                        eligible.Select(def => def.LabelCap.ToString()));
                    PresetDialogSize size = PresetDialogMetrics.PickerWindowSize(
                        eligible.Count,
                        PresetDialogMetrics.PickerRowWidth(maxLabel, null), true, 0f,
                        StandardMargin, Verse.UI.screenWidth, Verse.UI.screenHeight);
                    computedInitialSize = new Vector2(size.Width, size.Height);
                }
                return computedInitialSize;
            }
        }

        public override void DoWindowContents(Rect inRect)
        {
            List<ThingDef> candidates = FilteredCandidates();
            UiPresetDialog.HandleListKeys(candidates.Count, ref selectedIndex);
            if (UiPresetDialog.TryConsumeConfirm())
            {
                PickSelected(candidates);
                return;
            }

            Text.Font = GameFont.Small;
            UiPresetDialog.DrawFrame(inRect, Title(), null, out Rect content);
            UiRows rows = new UiRows(content, UiSpacing.ControlHeight,
                PresetDialogMetrics.Gap);
            Rect searchRow = rows.Next();
            string previousSearch = search;
            search = UiSearchField.Draw(searchRow, search,
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.InventorySearchRequired",
                    "Search inventory items."));
            if (!string.Equals(previousSearch, search, StringComparison.Ordinal))
            {
                selectedIndex = -1;
                scroll = Vector2.zero;
                candidates = FilteredCandidates();
            }

            Rect listRect = rows.Remaining;
            if (candidates.Count == 0)
            {
                UiPresetDialog.DrawEmptyState(listRect,
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.InventoryNoMatch",
                        "No inventory items match."));
                return;
            }

            UiScrollPane.Draw(listRect, ref scroll,
                Mathf.Max(listRect.height,
                    PresetDialogMetrics.ListContentHeight(candidates.Count)),
                scrollOwner, delegate(Rect view)
                {
                    for (int i = 0; i < candidates.Count; i++)
                    {
                        ThingDef def = candidates[i];
                        Rect row = new Rect(0f,
                            i * (PresetDialogMetrics.RowHeight + PresetDialogMetrics.RowGap),
                            view.width, PresetDialogMetrics.RowHeight);
                        string tip = def.LabelCap + "\n\n" + def.description
                            + "\n\n" + AbysmalOrderedWorkText.T(
                                "AbysmalOrderedWork.Equipment.InventoryPickRequiredTip",
                                "Add this item to the pawn's required inventory.");
                        PresetRowHit hit = UiPresetDialog.DrawPickerRow(row, i,
                            def.LabelCap.ToString(), def.defName, i == selectedIndex,
                            tip, def.uiIcon, null);
                        if (hit.Kind == PresetRowHitKind.Select)
                        {
                            selectedIndex = i;
                            Pick(def);
                            return;
                        }
                        if (hit.Kind == PresetRowHitKind.Activate)
                        {
                            Pick(def);
                            return;
                        }
                    }
                });
        }

        private static string Title()
        {
            return AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.InventoryAddRequired",
                "Add required item");
        }

        private List<ThingDef> FilteredCandidates()
        {
            string term = (search ?? "").Trim();
            return DefDatabase<ThingDef>.AllDefsListForReading
                .Where(def => def != null && def.EverHaulable && !def.IsCorpse)
                .Where(def => string.IsNullOrEmpty(term)
                    || def.defName.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0
                    || (def.label ?? "").IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0)
                .OrderBy(def => def.label)
                .ThenBy(def => def.defName, StringComparer.Ordinal)
                .Take(300)
                .ToList();
        }

        private void PickSelected(List<ThingDef> candidates)
        {
            if (selectedIndex < 0 || selectedIndex >= candidates.Count)
            {
                return;
            }
            Pick(candidates[selectedIndex]);
        }

        private void Pick(ThingDef def)
        {
            onPick?.Invoke(def.defName);
            Close();
        }
    }
}
