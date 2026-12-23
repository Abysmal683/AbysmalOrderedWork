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
    public sealed partial class Dialog_ZoneManager
    {
        private const float RowHeight = ZoneManagerMetrics.RowHeight;
        private const float RowGap = ZoneManagerMetrics.RowGap;
        private const float SwatchSize = ZoneManagerMetrics.SwatchSize;
        private const float InlineButtonWidth = ZoneManagerMetrics.InlineButtonWidth;
        private const string RenameFieldControl = "OrderedWork.ZoneManager.RenameField";

        /// <summary>Search field and New-zone button row of the header.</summary>
        private void DrawSearchRow(Rect searchRow)
        {
            string newLabel = T("OrderedWork.Zone.New", "New");
            float newWidth = Mathf.Max(46f,
                UiSpacing.FitLabelWidth(Text.CalcSize(newLabel).x, Mathf.Max(0f, searchRow.width * 0.35f)));
            Rect newRect = new Rect(searchRow.xMax - newWidth, searchRow.y, newWidth, searchRow.height);
            Rect searchRect = new Rect(searchRow.x, searchRow.y,
                Mathf.Max(0f, searchRow.width - newWidth - UiSpacing.Pad), searchRow.height);
            search = UiSearchField.Draw(searchRect, search,
                T("OrderedWork.Zone.SearchTip", "Search zones by name."));
            bool canCreate = CanCreate(search, selectedMap);
            string createTip = canCreate
                ? T("OrderedWork.Zone.NewTip",
                    "Create a new allowed zone on this map. Empty text creates the next free default name (Area N); entered text uses that name when it is free on this map.")
                : CreateDisabledTip(search, selectedMap);
            if (UiButtonBar.ButtonEllipsis(newRect, newLabel, canCreate, createTip))
            {
                CreateZone();
            }
        }

        private void DrawZoneList(Rect listRect, List<ZoneListEntry> entries,
            Map? map, ZoneListEntry? selected, List<string> safeZones)
        {
            if (listRect.height <= 0f)
            {
                return;
            }
            string query = (search ?? "").Trim();
            List<ZoneListEntry> filtered = entries
                .Where(entry => entry != null)
                .Where(entry => query.Length == 0
                    || (entry.Label ?? "").IndexOf(query,
                        StringComparison.OrdinalIgnoreCase) >= 0
                    || (entry.Key ?? "").IndexOf(query,
                        StringComparison.OrdinalIgnoreCase) >= 0)
                .ToList();
            List<ZonePawnUsage> usages = ZoneAssignmentService.BuildUsages(map);
            float contentHeight = ZoneManagerMetrics.ListContentHeight(filtered.Count);
            UiScrollPane.Draw(listRect, ref listScroll, contentHeight, listScrollOwner,
                delegate(Rect view)
                {
                    if (filtered.Count == 0)
                    {
                        WorkPanel.DrawRowText(new Rect(0f, 0f, view.width, RowHeight),
                            entries.Count == 0
                                ? T("OrderedWork.Zone.Manager.Empty",
                                    "No zones yet. Type a name and press New.")
                                : T("OrderedWork.Common.NoMatches", "No matches"));
                        ClearZoneSelectionOnEmptyArea(view, 0f);
                        return;
                    }
                    for (int i = 0; i < filtered.Count; i++)
                    {
                        Rect row = new Rect(0f, i * (RowHeight + RowGap), view.width, RowHeight);
                        DrawZoneRow(row, filtered[i], map, usages, selected, safeZones);
                    }
                    // R41 S55: clicking the empty list area clears the selection.
                    ClearZoneSelectionOnEmptyArea(view,
                        filtered.Count * (RowHeight + RowGap));
                });
        }

        private void ClearZoneSelectionOnEmptyArea(Rect view, float rowsBottom)
        {
            if (Event.current.type != EventType.MouseDown || Event.current.button != 0)
            {
                return;
            }
            Vector2 mouse = Event.current.mousePosition;
            if (mouse.x < 0f || mouse.x > view.width || mouse.y < rowsBottom
                || mouse.y > view.height)
            {
                return;
            }
            inlineRenameKey = null;
            if (string.IsNullOrEmpty(selectedKey))
            {
                return;
            }
            selectedKey = null;
            Event.current.Use();
        }

        private void DrawZoneRow(Rect row, ZoneListEntry entry,
            Map? map, List<ZonePawnUsage> usages, ZoneListEntry? selectedEntry,
            List<string> safeZones)
        {
            bool selected = selectedEntry != null
                && string.Equals(selectedEntry.Key, entry.Key, StringComparison.OrdinalIgnoreCase);
            bool hovered = Mouse.IsOver(row) || row.Contains(Event.current.mousePosition);
            Area? rowArea = ZoneAssignmentService.ResolveEntryArea(map, entry);
            if (hovered)
            {
                previewArea = rowArea;
            }
            Widgets.DrawBoxSolid(row, UiColors.Card);
            Color? rowState = ZonePolicyRules.IsZoneEmpty(entry)
                ? UiColors.ConfirmDanger
                : (Color?)null;
            UiBorder.Draw(row, UiBorderStyle.Standard, selected, hovered, rowState);

            if (Event.current.type == EventType.MouseDown
                && row.Contains(Event.current.mousePosition))
            {
                blockWindowDrag = true;
                if (Event.current.button == 1)
                {
                    selectedKey = entry.Key;
                    inlineRenameKey = null;
                    OpenZoneMenu(entry, map, safeZones);
                    Event.current.Use();
                    return;
                }
                if (Event.current.button == 0 && Event.current.clickCount == 2
                    && OrderedWorkSettings.SafeZoneFeatureEnabled)
                {
                    selectedKey = entry.Key;
                    inlineRenameKey = null;
                    ToggleSafeZoneMembership(entry, map, safeZones);
                    Event.current.Use();
                    return;
                }
            }

            Rect swatch = ZoneManagerRects.RowSwatchRect(row, SwatchSize);
            Widgets.DrawBoxSolid(swatch,
                rowArea != null ? rowArea.Color : ZoneColorUi.FromHex(entry.ColorHex));
            UiBorder.Draw(swatch);
            bool canChangeColor = rowArea != null && ZonePolicyRules.CanColorZone(entry.Kind);
            if (canChangeColor && Widgets.ButtonInvisible(swatch))
            {
                OpenColorPicker(entry);
                return;
            }

            Rect inner = UiInset.All(row, UiSpacing.RowPadding);
            float left = swatch.xMax + UiSpacing.Pad;
            bool renaming = !string.IsNullOrEmpty(inlineRenameKey)
                && string.Equals(inlineRenameKey, entry.Key, StringComparison.OrdinalIgnoreCase);
            if (renaming)
            {
                if (rowArea == null)
                {
                    inlineRenameKey = null;
                }
                else
                {
                    DrawInlineRename(row, left, rowArea);
                    return;
                }
            }

            int used = map != null
                ? ZonePolicyRules.UsedByCount(usages, map.uniqueID, TargetFor(entry))
                : 0;
            string countText = used.ToString();
            float countWidth = Mathf.Max(UiSpacing.CompactRowHeight,
                UiSpacing.FitLabelWidth(Text.CalcSize(countText).x, Mathf.Max(0f, row.width * 0.2f)));
            Rect countRect = new Rect(row.xMax - countWidth - UiSpacing.RowPadding, row.y,
                countWidth, row.height);
            WorkPanel.DrawCellText(countRect, countText, TextAnchor.MiddleRight);
            float labelLeft = Mathf.Max(inner.x, left);
            Rect labelRect = new Rect(labelLeft, row.y,
                Mathf.Max(0f, countRect.x - UiSpacing.Pad - labelLeft), row.height);
            WorkPanel.DrawRowText(labelRect, entry.Label ?? "");
            string tooltip = entry.Label ?? "";
            tooltip += "\n" + string.Format(T("OrderedWork.Zone.UsedByTip", "Used by {0} pawn(s)"),
                used);
            tooltip += "\n" + string.Format(T("OrderedWork.Zone.Manager.AreaSizeTip",
                "Area size on this map: {0} cell(s)"), entry.CellCount);
            if (canChangeColor)
            {
                tooltip += "\n" + T("OrderedWork.Zone.Manager.ColorSwatchTip",
                    "Click the color swatch to choose a color.");
            }
            tooltip += "\n" + T("OrderedWork.Zone.Manager.SelectTip",
                "Click a zone to select it; selecting never assigns it to a pawn.");
            tooltip += "\n" + (OrderedWorkSettings.SafeZoneFeatureEnabled
                ? T("OrderedWork.Zone.Manager.RowActionsTip",
                    "Right-click for zone actions; double-click toggles safe-zone membership.")
                : T("OrderedWork.Zone.Manager.RowActionsNoSafeTip",
                    "Right-click for zone actions."));
            TooltipHandler.TipRegion(row, tooltip);
            if (Widgets.ButtonInvisible(row))
            {
                // R41 S55: clicking the selected row again clears the selection.
                selectedKey = ZoneListSelection.Toggle(selectedKey, entry.Key);
                inlineRenameKey = null;
            }
        }

        private void DrawInlineRename(Rect row, float textLeft, Area? area)
        {
            float fieldHeight = Mathf.Min(UiSpacing.ControlHeight,
                Mathf.Max(0f, row.height - UiSpacing.Pad));
            float fieldY = row.y + Mathf.Max(0f, (row.height - fieldHeight) * 0.5f);
            float cancelX = row.xMax - InlineButtonWidth - UiSpacing.RowPadding;
            Rect cancelRect = new Rect(cancelX, fieldY, InlineButtonWidth, fieldHeight);
            Rect saveRect = new Rect(cancelX - UiSpacing.Pad - InlineButtonWidth, fieldY,
                InlineButtonWidth, fieldHeight);
            Rect fieldRect = new Rect(textLeft, fieldY,
                Mathf.Max(0f, saveRect.x - UiSpacing.Pad - textLeft), fieldHeight);
            TooltipHandler.TipRegion(fieldRect, T("OrderedWork.Zone.Manager.RenameKeysTip",
                "Enter saves the rename; Esc cancels it."));
            GUI.SetNextControlName(RenameFieldControl);
            inlineRenameText = Widgets.TextField(fieldRect, inlineRenameText);
            if (inlineRenameFocusPending)
            {
                GUI.FocusControl(RenameFieldControl);
                inlineRenameFocusPending = false;
            }
            if (UiButtonBar.ButtonEllipsis(saveRect,
                T("OrderedWork.Common.Save", "Save"), true, null))
            {
                CommitInlineRename(area);
                return;
            }
            if (UiButtonBar.ButtonEllipsis(cancelRect,
                T("OrderedWork.Common.Cancel", "Cancel"), true, null))
            {
                CancelInlineRename();
            }
        }

        private bool IsInlineRenameFocused()
        {
            return !string.IsNullOrEmpty(inlineRenameKey)
                && (inlineRenameFocusPending
                    || string.Equals(GUI.GetNameOfFocusedControl(), RenameFieldControl,
                        StringComparison.Ordinal));
        }

        private bool HandleInlineRenameShortcut()
        {
            if (Event.current.type != EventType.KeyDown || !IsInlineRenameFocused())
            {
                return false;
            }
            bool accept = Event.current.keyCode == KeyCode.Return
                || Event.current.keyCode == KeyCode.KeypadEnter;
            bool cancel = Event.current.keyCode == KeyCode.Escape
                || UiKeyBindings.IsEvent(Event.current, KeyBindingDefOf.Cancel);
            PresetInlineEditKey action = UiPresetDialog.InlineEditKey(true, true,
                accept, cancel);
            if (action == PresetInlineEditKey.Accept)
            {
                CommitInlineRename(ResolveInlineRenameArea());
                Event.current.Use();
                return true;
            }
            if (action == PresetInlineEditKey.Cancel)
            {
                CancelInlineRename();
                Event.current.Use();
                return true;
            }
            return false;
        }

        private Area? ResolveInlineRenameArea()
        {
            if (selectedMap == null || string.IsNullOrEmpty(inlineRenameKey))
            {
                return null;
            }
            List<ZoneAreaInfo> areas = ZoneAssignmentService.DescribeMapAreas(selectedMap);
            List<ZoneListEntry> entries = ZonePolicyRules.BuildZoneList(areas);
            ZoneListEntry? entry = ZonePolicyRules.FindListEntry(entries, inlineRenameKey);
            return ZoneAssignmentService.ResolveEntryArea(selectedMap, entry);
        }

        private void CancelInlineRename()
        {
            inlineRenameKey = null;
            inlineRenameFocusPending = false;
            GUI.FocusControl(null);
        }

        private void BeginRename(ZoneListEntry? selected, Area? area)
        {
            if (selected == null || !ZonePolicyRules.CanRenameZone(selected.Kind)
                || !(area is Area_Allowed))
            {
                return;
            }
            selectedKey = selected.Key;
            inlineRenameKey = selected.Key;
            inlineRenameText = area.Label ?? selected.Label ?? "";
            inlineRenameFocusPending = true;
            GUI.FocusControl(RenameFieldControl);
        }

        private void OpenColorPicker(ZoneListEntry entry)
        {
            Area? area = ZoneAssignmentService.ResolveEntryArea(selectedMap, entry);
            if (!(area is Area_Allowed))
            {
                return;
            }
            Color live = area.Color;
            Color initial = new Color(live.r, live.g, live.b, 1f);
            Find.WindowStack.Add(new Dialog_ZoneColorPicker(initial, delegate(Color color)
            {
                string hex = ZoneColorUi.ToHex(color);
                if (ZoneAssignmentService.SetAreaColor(area, hex))
                {
                    selectedKey = entry.Key;
                }
            }));
        }

        private void CreateZone()
        {
            string label = (search ?? "").Trim();
            if (!ZoneAssignmentService.TryCreateZoneArea(selectedMap, label,
                out Area_Allowed? created, out ZoneCreateFailure failure))
            {
                ShowTransientWarning(CreateFailureText(failure));
                return;
            }
            if (created != null)
            {
                ZoneAreaInfo? info = ZoneAssignmentService.DescribeArea(created);
                selectedKey = info != null ? ZonePolicyRules.AreaEntryKey(info) : "";
                inlineRenameKey = null;
            }
        }

        private void CommitInlineRename(Area? area)
        {
            string? key = inlineRenameKey;
            inlineRenameKey = null;
            inlineRenameFocusPending = false;
            if (area == null || string.IsNullOrEmpty(key))
            {
                return;
            }
            string newLabel = (inlineRenameText ?? "").Trim();
            if (string.Equals(newLabel, area.Label ?? "", StringComparison.Ordinal))
            {
                return;
            }
            if (!ZoneAssignmentService.RenameArea(selectedMap, area, newLabel,
                out ZoneRenameFailure failure))
            {
                ShowTransientWarning(RenameFailureText(failure));
                inlineRenameKey = key;
                inlineRenameText = newLabel;
                return;
            }
            selectedKey = key;
        }

        private static bool CanCreate(string search, Map? map)
        {
            string trimmed = (search ?? "").Trim();
            bool hasMap = map?.areaManager != null;
            bool canMake = hasMap && map!.areaManager.CanMakeNewAllowed();
            bool available = trimmed.Length == 0
                || ZoneAssignmentService.IsAreaLabelAvailable(map, trimmed, null);
            return ZonePolicyRules.CanCreateZoneArea(hasMap, canMake, trimmed, available);
        }

        private static string CreateDisabledTip(string search, Map? map)
        {
            string trimmed = (search ?? "").Trim();
            if (map?.areaManager == null)
            {
                return T("OrderedWork.Zone.Manager.NoMapTip", "No map is available.");
            }
            if (trimmed.Length > 0 && !ZonePolicyRules.IsValidAreaLabel(trimmed))
            {
                return T("OrderedWork.Zone.Manager.InvalidNameTip",
                    "Enter a valid zone name.");
            }
            if (trimmed.Length > 0 && !ZoneAssignmentService.IsAreaLabelAvailable(map, trimmed, null))
            {
                return T("OrderedWork.Zone.Manager.NameExistsTip",
                    "An area with that name already exists on this map.");
            }
            return T("OrderedWork.Zone.MaxZonesTip",
                "This map has reached the maximum number of allowed zones.");
        }

        private static string CreateFailureText(ZoneCreateFailure failure)
        {
            switch (failure)
            {
                case ZoneCreateFailure.NoMap:
                    return T("OrderedWork.Zone.Manager.NoMapTip", "No map is available.");
                case ZoneCreateFailure.InvalidLabel:
                    return T("OrderedWork.Zone.Manager.InvalidNameTip",
                        "Enter a valid zone name.");
                case ZoneCreateFailure.DuplicateLabel:
                    return T("OrderedWork.Zone.Manager.NameExistsTip",
                        "An area with that name already exists on this map.");
                case ZoneCreateFailure.MaxZones:
                    return T("OrderedWork.Zone.MaxZonesTip",
                        "This map has reached the maximum number of allowed zones.");
                default:
                    return T("OrderedWork.Zone.Manager.CreateFailedTip",
                        "The zone could not be created.");
            }
        }

        private static string RenameFailureText(ZoneRenameFailure failure)
        {
            switch (failure)
            {
                case ZoneRenameFailure.InvalidLabel:
                    return T("OrderedWork.Zone.Manager.InvalidNameTip",
                        "Enter a valid zone name.");
                case ZoneRenameFailure.DuplicateLabel:
                    return T("OrderedWork.Zone.Manager.NameExistsTip",
                        "An area with that name already exists on this map.");
                case ZoneRenameFailure.NotFound:
                    return T("OrderedWork.Zone.Manager.CreateFailedTip",
                        "The operation could not be completed.");
                default:
                    return T("OrderedWork.Zone.Manager.CreateFailedTip",
                        "The zone could not be created.");
            }
        }

        private static ZoneTarget TargetFor(ZoneListEntry entry)
        {
            string name = (entry.Label ?? "").Trim();
            return ZoneTarget.ForArea(entry.AreaId, entry.AreaUniqueId, name, name);
        }
    }

    /// <summary>Unity color conversions shared by the zone list and color picker.</summary>
    internal static class ZoneColorUi
    {
        /// <summary>Neutral swatch used for Unrestricted / missing area colors.</summary>
        internal static readonly Color UnrestrictedSwatch =
            new Color(0.65f, 0.65f, 0.65f, 0.18f);
        internal static readonly List<Color> PaletteColors = BuildPaletteColors();

        internal static Color FromHex(string? colorHex)
        {
            if (ZonePolicyRules.TryParseZoneColor(colorHex, out int red, out int green,
                out int blue))
            {
                return new Color(red / 255f, green / 255f, blue / 255f, 1f);
            }
            return UnrestrictedSwatch;
        }

        internal static string ToHex(Color color)
        {
            return ZonePolicyRules.FormatColorHex(
                Mathf.RoundToInt(Mathf.Clamp01(color.r) * 255f),
                Mathf.RoundToInt(Mathf.Clamp01(color.g) * 255f),
                Mathf.RoundToInt(Mathf.Clamp01(color.b) * 255f));
        }

        private static List<Color> BuildPaletteColors()
        {
            List<Color> colors = new List<Color>();
            foreach (string hex in ZonePolicyRules.ColorPalette)
            {
                colors.Add(FromHex(hex));
            }
            return colors;
        }
    }

    /// <summary>
    /// Vanilla RimWorld color picker (HSV wheel + palette) for zone colors. Uses the
    /// game's Dialog_ColorPickerBase UI and saves the chosen color through the callback.
    /// </summary>
    internal sealed class Dialog_ZoneColorPicker : Dialog_ColorPickerBase
    {
        private readonly Action<Color> onSave;

        public Dialog_ZoneColorPicker(Color initial, Action<Color> onSave)
            : base(Widgets.ColorComponents.None, Widgets.ColorComponents.None)
        {
            Color opaque = new Color(initial.r, initial.g, initial.b, 1f);
            color = opaque;
            oldColor = opaque;
            this.onSave = onSave;
        }

        protected override Color DefaultColor => oldColor;
        protected override bool ShowDarklight => false;
        protected override List<Color> PickableColors => ZoneColorUi.PaletteColors;
        protected override float ForcedColorValue => -1f;
        protected override bool ShowColorTemperatureBar => false;

        protected override void SaveColor(Color saved)
        {
            onSave?.Invoke(new Color(saved.r, saved.g, saved.b, 1f));
        }
    }
}
