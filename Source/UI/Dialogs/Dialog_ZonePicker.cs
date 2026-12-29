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
    /// Scrollable, searchable zone picker (R33 S25): Unrestricted plus every
    /// assignable area of the map, used by the Work Control zone cells and the
    /// assign-area-to-all dialog. R34 S29: no default selection, zebra/hover rows
    /// and live map preview of the hovered/selected area. R35 S36: height fits the
    /// item count up to ten rows, caps with scroll beyond, and the window is movable
    /// but not resizable. R36 S37: shares the compact picker metrics
    /// (PickerWindowHeight + window margin) with every picker.
    /// </summary>
    public sealed class Dialog_ZonePicker : Window
    {
        private sealed class PickerItem
        {
            public Area? Area;
            public string Label = "";
            public string ColorHex = "";
            public string ZoneKey = "";
        }

        private readonly Action<Area?> onPick;
        private readonly string title;
        private readonly List<PickerItem> items = new List<PickerItem>();
        private readonly object scrollOwner = new object();
        private string search = "";
        private Vector2 scroll;
        private int selectedIndex = -1;
        private Area? previewArea;
        private bool anyRowHovered;

        public Dialog_ZonePicker(Map? map, string title, Action<Area?> onPick)
        {
            this.title = title ?? "";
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
            BuildItems(map);
        }

        public override Vector2 InitialSize
        {
            get
            {
                float width = PanelSizeRules.ClampWindowWidth(
                    PresetDialogMetrics.PickerWindowWidth,
                    PresetDialogMetrics.MinWindowWidth,
                    Verse.UI.screenWidth, PresetDialogMetrics.ScreenMargin);
                float height = PresetDialogMetrics.PickerWindowHeight(items.Count, true,
                    0f, StandardMargin, Verse.UI.screenHeight);
                height = PanelSizeRules.ClampWindowHeight(height,
                    PresetDialogMetrics.MinWindowHeight,
                    Verse.UI.screenHeight, PresetDialogMetrics.ScreenMargin);
                return new Vector2(width, height);
            }
        }

        public override void PostClose()
        {
            previewArea = null;
            anyRowHovered = false;
        }

        public override void DoWindowContents(Rect inRect)
        {
            if (Event.current.type == EventType.KeyDown
                && UiKeyBindings.IsEvent(Event.current, KeyBindingDefOf.Cancel))
            {
                Event.current.Use();
                previewArea = null;
                Close();
                return;
            }

            Text.Font = GameFont.Small;
            UiPresetDialog.DrawFrame(inRect, title, null, out Rect content);
            UiRows rows = new UiRows(content, UiSpacing.ControlHeight, PresetDialogMetrics.Gap);

            Rect searchRow = rows.Next();
            string previousSearch = search;
            search = UiSearchField.Draw(searchRow, search,
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Zone.Picker.SearchTip",
                    "Search zones by name."));
            bool filterChanged = !string.Equals(previousSearch, search, StringComparison.Ordinal);
            if (filterChanged)
            {
                selectedIndex = -1;
                scroll = Vector2.zero;
            }

            List<PickerItem> filtered = FilteredItems();
            selectedIndex = ZonePolicyRules.ZonePickerSelection(selectedIndex,
                filtered.Count, filterChanged);
            UiPresetDialog.HandleListKeys(filtered.Count, ref selectedIndex);
            if (UiPresetDialog.TryConsumeConfirm())
            {
                PickSelected(filtered);
                return;
            }

            Rect listRect = rows.Remaining;
            if (filtered.Count == 0)
            {
                previewArea = null;
                UiPresetDialog.DrawEmptyState(listRect,
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.NoMatches", "No matches"));
                return;
            }

            previewArea = null;
            anyRowHovered = false;
            bool picked = false;
            UiScrollPane.Draw(listRect, ref scroll,
                Mathf.Max(listRect.height,
                    PresetDialogMetrics.ListContentHeight(filtered.Count)),
                scrollOwner, delegate(Rect view)
                {
                    for (int i = 0; i < filtered.Count; i++)
                    {
                        Rect row = new Rect(0f,
                            i * (PresetDialogMetrics.RowHeight + PresetDialogMetrics.RowGap),
                            view.width, PresetDialogMetrics.RowHeight);
                        bool hovered = Mouse.IsOver(row)
                            || row.Contains(Event.current.mousePosition);
                        if (hovered)
                        {
                            anyRowHovered = true;
                            previewArea = filtered[i].Area;
                        }
                        if (DrawRow(row, filtered[i], i, i == selectedIndex, hovered))
                        {
                            picked = true;
                            PickItem(filtered[i]);
                            return;
                        }
                    }
                });
            if (picked)
            {
                previewArea = null;
                return;
            }
            if (!anyRowHovered && selectedIndex >= 0 && selectedIndex < filtered.Count)
            {
                previewArea = filtered[selectedIndex].Area;
            }
            previewArea?.MarkForDraw();
        }

        private void BuildItems(Map? map)
        {
            items.Clear();
            items.Add(new PickerItem
            {
                Area = null,
                Label = AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.Unrestricted",
                    "Unrestricted"),
                ColorHex = "",
                ZoneKey = ""
            });
            if (map == null)
            {
                return;
            }
            foreach (Area area in ZoneAssignmentService.AssignableAreas(map))
            {
                if (area == null)
                {
                    continue;
                }
                ZoneColumnCell cell = ZonePolicyRules.ColumnCellForArea(area.Label,
                    ZoneAssignmentService.ToColorHex(area.Color), area.ID,
                    area.GetUniqueLoadID());
                items.Add(new PickerItem
                {
                    Area = area,
                    Label = cell.Label,
                    ColorHex = cell.ColorHex,
                    ZoneKey = cell.ZoneKey
                });
            }
        }

        private List<PickerItem> FilteredItems()
        {
            return items
                .Where(item => ZonePolicyRules.ZonePickerMatches(item.Label,
                    item.ZoneKey, search))
                .ToList();
        }

        private static bool DrawRow(Rect row, PickerItem item, int index, bool selected,
            bool hovered)
        {
            UiZebra.Draw(row, index);
            if (selected || hovered)
            {
                UiBorder.Draw(row, UiBorderStyle.Standard, selected, hovered);
            }

            float swatchSize = ZoneManagerMetrics.SwatchSize;
            Rect swatch = ZoneManagerRects.RowSwatchRect(row, swatchSize);
            Widgets.DrawBoxSolid(swatch, item.Area == null
                ? ZoneColorUi.UnrestrictedSwatch
                : ZoneColorUi.FromHex(item.ColorHex));
            UiBorder.Draw(swatch);

            float labelX = swatch.xMax + UiSpacing.Pad;
            Rect labelRect = WorkPanel.RowSlice(row, labelX,
                Mathf.Max(0f, row.xMax - UiSpacing.RowPadding - labelX));
            WorkPanel.DrawRowText(labelRect, item.Label);

            if (hovered)
            {
                TooltipHandler.TipRegion(row, string.Format(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Zone.Picker.RowTip",
                        "{0} — click, double-click or press Enter to assign."),
                    item.Label));
            }
            return Widgets.ButtonInvisible(row);
        }

        private void PickSelected(List<PickerItem> filtered)
        {
            if (selectedIndex < 0 || selectedIndex >= filtered.Count)
            {
                return;
            }
            PickItem(filtered[selectedIndex]);
        }

        private void PickItem(PickerItem item)
        {
            Area? area = item.Area;
            previewArea = null;
            onPick?.Invoke(area);
            Close();
        }
    }
}
