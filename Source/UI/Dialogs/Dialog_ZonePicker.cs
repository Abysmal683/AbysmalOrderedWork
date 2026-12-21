using System;
using System.Collections.Generic;
using System.Linq;
using OrderedWork.Config;
using OrderedWork.Core;
using OrderedWork.Localization;
using OrderedWork.Services;
using OrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;

namespace OrderedWork.UI
{
    /// <summary>
    /// Scrollable, searchable zone picker for Work Control (R33 S25): Unrestricted
    /// plus every assignable area of the map, used by per-pawn cells and the header
    /// Apply to all action instead of a vanilla FloatMenu.
    /// </summary>
    public sealed class Dialog_ZonePicker : Window
    {
        private const float DefaultWidth = 420f;
        private const float DefaultHeight = 460f;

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
        private int selectedIndex;

        public Dialog_ZonePicker(Map? map, string title, Area? current, Action<Area?> onPick)
        {
            this.title = title ?? "";
            this.onPick = onPick;
            doCloseX = true;
            doCloseButton = false;
            resizeable = true;
            draggable = true;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = false;
            closeOnCancel = true;
            doWindowBackground = true;
            drawShadow = true;
            BuildItems(map);
            selectedIndex = FindInitialIndex(current);
        }

        public override Vector2 InitialSize => new Vector2(DefaultWidth, DefaultHeight);

        public override void DoWindowContents(Rect inRect)
        {
            if (Event.current.type == EventType.KeyDown
                && UiKeyBindings.IsEvent(Event.current, KeyBindingDefOf.Cancel))
            {
                Event.current.Use();
                Close();
                return;
            }

            Text.Font = GameFont.Small;
            UiPresetDialog.DrawFrame(inRect, title, null, out Rect content);
            UiRows rows = new UiRows(content, UiSpacing.ControlHeight, PresetDialogMetrics.Gap);

            Rect searchRow = rows.Next();
            string previousSearch = search;
            search = UiSearchField.Draw(searchRow, search,
                OrderedWorkText.T("OrderedWork.Zone.Picker.SearchTip",
                    "Search zones by name."));
            if (!string.Equals(previousSearch, search, StringComparison.Ordinal))
            {
                selectedIndex = 0;
                scroll = Vector2.zero;
            }

            List<PickerItem> filtered = FilteredItems();
            if (selectedIndex < 0 || selectedIndex >= filtered.Count)
            {
                selectedIndex = filtered.Count > 0 ? 0 : -1;
            }
            UiPresetDialog.HandleListKeys(filtered.Count, ref selectedIndex);
            if (UiPresetDialog.TryConsumeConfirm())
            {
                PickSelected(filtered);
                return;
            }

            Rect listRect = rows.Remaining;
            if (filtered.Count == 0)
            {
                UiPresetDialog.DrawEmptyState(listRect,
                    OrderedWorkText.T("OrderedWork.Common.NoMatches", "No matches"));
                return;
            }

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
                        if (DrawRow(row, filtered[i], i == selectedIndex))
                        {
                            PickItem(filtered[i]);
                            return;
                        }
                    }
                });
        }

        private void BuildItems(Map? map)
        {
            items.Clear();
            items.Add(new PickerItem
            {
                Area = null,
                Label = OrderedWorkText.T("OrderedWork.Common.Unrestricted",
                    "Unrestricted"),
                ColorHex = "",
                ZoneKey = ""
            });
            if (map == null)
            {
                return;
            }
            List<ZoneDefinition> definitions = ZoneDefinitionStore.LoadCached();
            foreach (Area area in ZoneAssignmentService.AssignableAreas(map))
            {
                if (area == null)
                {
                    continue;
                }
                ZoneColumnCell cell = ZonePolicyRules.ColumnCellForArea(area.Label,
                    ZoneAssignmentService.ToColorHex(area.Color), area.ID,
                    area.GetUniqueLoadID(), definitions);
                items.Add(new PickerItem
                {
                    Area = area,
                    Label = cell.Label,
                    ColorHex = cell.ColorHex,
                    ZoneKey = cell.ZoneKey
                });
            }
        }

        private int FindInitialIndex(Area? current)
        {
            if (current == null)
            {
                return 0;
            }
            string uniqueId = current.GetUniqueLoadID() ?? "";
            for (int i = 0; i < items.Count; i++)
            {
                Area? area = items[i].Area;
                if (area == null)
                {
                    continue;
                }
                if (area.ID == current.ID
                    || (!string.IsNullOrEmpty(uniqueId)
                        && string.Equals(area.GetUniqueLoadID(), uniqueId,
                            StringComparison.Ordinal)))
                {
                    return i;
                }
            }
            return 0;
        }

        private List<PickerItem> FilteredItems()
        {
            return items
                .Where(item => ZonePolicyRules.ZonePickerMatches(item.Label,
                    item.ZoneKey, search))
                .ToList();
        }

        private bool DrawRow(Rect row, PickerItem item, bool selected)
        {
            bool hovered = Mouse.IsOver(row) || row.Contains(Event.current.mousePosition);
            Widgets.DrawBoxSolid(row, UiColors.Card);
            UiBorder.Draw(row, UiBorderStyle.Standard, selected, hovered);

            float swatchSize = ZoneManagerMetrics.SwatchSize;
            Rect swatch = new Rect(row.x + UiSpacing.RowPadding,
                row.y + Mathf.Max(0f, (row.height - swatchSize) * 0.5f),
                swatchSize, swatchSize);
            if (item.Area == null)
            {
                Widgets.DrawBoxSolid(swatch, new Color(0.65f, 0.65f, 0.65f, 0.18f));
            }
            else
            {
                Widgets.DrawBoxSolid(swatch, ZoneColorUi.FromHex(item.ColorHex));
            }
            UiBorder.Draw(swatch);

            float labelX = swatch.xMax + UiSpacing.Pad;
            Rect labelRect = new Rect(labelX, row.y,
                Mathf.Max(0f, row.xMax - UiSpacing.RowPadding - labelX), row.height);
            TextAnchor previousAnchor = Text.Anchor;
            bool previousWrap = Text.WordWrap;
            Text.Anchor = TextAnchor.MiddleLeft;
            Text.WordWrap = false;
            Widgets.LabelEllipses(labelRect, item.Label);
            Text.WordWrap = previousWrap;
            Text.Anchor = previousAnchor;

            TooltipHandler.TipRegion(row, string.Format(
                OrderedWorkText.T("OrderedWork.Zone.Picker.RowTip",
                    "{0} — click or press Enter to assign."),
                item.Label));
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
            onPick?.Invoke(area);
            Close();
        }
    }
}
