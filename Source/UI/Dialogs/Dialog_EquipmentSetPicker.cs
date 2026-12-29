using System;
using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Localization;
using AbysmalOrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI
{
    /// <summary>Searchable set picker used when assigning a role from a pawn tab.</summary>
    public sealed class Dialog_EquipmentSetPicker : Window
    {
        private static readonly PresetRowAction[] RowActions =
        {
            PresetRowAction.Assign
        };

        private readonly List<EquipmentSet> sets;
        private readonly Action<EquipmentSet> onPick;
        private readonly Func<EquipmentSet?>? create;
        private readonly string title;
        private string search = "";
        private int selectedIndex = -1;
        private string lastSearch = "";
        private Vector2 scroll;
        private bool initialSizeComputed;
        private Vector2 computedInitialSize;

        public Dialog_EquipmentSetPicker(string title, IEnumerable<EquipmentSet> sets,
            Action<EquipmentSet> onPick, Func<EquipmentSet?>? create = null)
        {
            this.create = create;
            this.title = title ?? "";
            this.sets = sets?.Where(value => value != null).ToList() ?? new List<EquipmentSet>();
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
                    float maxLabelWidth = Math.Max(
                        UiPresetDialog.MeasureTextWidth(title),
                        UiPresetDialog.MeasureMaxLabelWidth(sets.Select(set => set.Name)));
                    PresetDialogSize size = PresetDialogMetrics.PickerWindowSize(
                        sets.Count,
                        PresetDialogMetrics.PickerRowWidth(maxLabelWidth, RowActions),
                        true,
                        0f,
                        StandardMargin,
                        Verse.UI.screenWidth, Verse.UI.screenHeight);
                    computedInitialSize = new Vector2(size.Width, size.Height);
                }
                return computedInitialSize;
            }
        }

        public override void DoWindowContents(Rect inRect)
        {
            List<EquipmentSet> filtered = FilteredSets();
            if (UiPresetDialog.TryConsumeConfirm())
            {
                PickSelected(filtered);
                return;
            }

            Text.Font = GameFont.Small;
            UiPresetDialog.DrawFrame(inRect, title, null, out Rect content);
            UiPresetDialog.HandleListKeys(filtered.Count, ref selectedIndex);

            Rect searchRow = new Rect(content.x, content.y, content.width, UiSpacing.ControlHeight);
            string searchHint = AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.SearchSets",
                "Search saved sets.");
            if (create != null)
            {
                UiTable table = new UiTable(searchRow, PresetDialogMetrics.Gap);
                table.Flex().Add(104f);
                search = UiSearchField.Draw(table.Column(0), search, searchHint);
                if (UiButtonBar.ButtonEllipsis(table.Column(1),
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.NewSet", "New set"), true,
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.NewSetHint",
                        "Create and assign a new set here.")))
                {
                    EquipmentSet? created = create();
                    if (created != null)
                    {
                        onPick?.Invoke(created);
                        Close();
                        return;
                    }
                }
            }
            else
            {
                search = UiSearchField.Draw(searchRow, search, searchHint);
            }

            string term = (search ?? "").Trim();
            if (!string.Equals(term, lastSearch, StringComparison.Ordinal))
            {
                lastSearch = term;
                selectedIndex = -1;
                filtered = FilteredSets();
            }

            Rect listRect = new Rect(content.x, searchRow.yMax + PresetDialogMetrics.Gap,
                content.width,
                Mathf.Max(0f, content.yMax - searchRow.yMax - PresetDialogMetrics.Gap));
            if (filtered.Count == 0)
            {
                UiPresetDialog.DrawEmptyState(listRect,
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.NoSets", "No saved sets match."));
                return;
            }

            selectedIndex = selectedIndex < 0 || selectedIndex >= filtered.Count
                ? -1
                : selectedIndex;
            List<EquipmentSet> current = filtered;
            UiScrollPane.Draw(listRect, ref scroll,
                Mathf.Max(listRect.height, PresetDialogMetrics.ListContentHeight(current.Count)),
                this, delegate(Rect view)
                {
                    for (int i = 0; i < current.Count; i++)
                    {
                        EquipmentSet set = current[i];
                        Rect row = new Rect(0f,
                            i * (PresetDialogMetrics.RowHeight + PresetDialogMetrics.RowGap),
                            view.width, PresetDialogMetrics.RowHeight);
                        string hint = AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.AssignSetHint",
                            "Double-click or Assign to assign this set to the role.");
                        string tooltip = set.Name + "\n" + hint;
                        PresetRowButton[] buttons =
                        {
                            UiPresetDialog.RowButton(PresetRowAction.Assign,
                                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Assign", "Assign"), hint)
                        };
                        PresetRowHit hit = UiPresetDialog.DrawPickerRow(row, i, set.Name,
                            null, i == selectedIndex, tooltip, buttons);
                        if (hit.Action == PresetRowAction.Assign
                            || hit.Kind == PresetRowHitKind.Activate)
                        {
                            onPick?.Invoke(set);
                            Close();
                            return;
                        }
                        if (hit.Kind == PresetRowHitKind.Select)
                        {
                            selectedIndex = i;
                        }
                    }
                });
        }

        private void PickSelected(List<EquipmentSet> filtered)
        {
            if (selectedIndex < 0 || selectedIndex >= filtered.Count)
            {
                return;
            }
            onPick?.Invoke(filtered[selectedIndex]);
            Close();
        }

        private List<EquipmentSet> FilteredSets()
        {
            string term = (search ?? "").Trim();
            return sets
                .Where(set => string.IsNullOrEmpty(term)
                    || set.Name.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0)
                .OrderBy(set => set.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
    }
}
