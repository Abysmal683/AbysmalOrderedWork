using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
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
    /// Map zone manager: manages the live Home and allowed areas of the selected
    /// map and the global safe-zone name order. Selecting a row never assigns
    /// anything to a pawn; pawn assignment stays in the details Zone module.
    /// </summary>
    public sealed class Dialog_ZoneManager : Window
    {
        private const float RowHeight = ZoneManagerMetrics.RowHeight;
        private const float RowGap = ZoneManagerMetrics.RowGap;
        private const float SwatchSize = ZoneManagerMetrics.SwatchSize;
        private const float InlineButtonWidth = ZoneManagerMetrics.InlineButtonWidth;
        private const float SafeZoneHeaderHeight = ZoneManagerMetrics.SafeZoneHeaderHeight;
        private const float SafeZoneRowHeight = ZoneManagerMetrics.SafeZoneRowHeight;
        private const float SafeZoneRowGap = ZoneManagerMetrics.SafeZoneRowGap;
        private const string RenameFieldControl = "OrderedWork.ZoneManager.RenameField";

        private Map? selectedMap;
        private string search = "";
        private string? selectedKey;
        private string? inlineRenameKey;
        private string inlineRenameText = "";
        private bool inlineRenameFocusPending;
        private Vector2 listScroll;
        private readonly object listScrollOwner = new object();
        private readonly UiDragState safeZoneDrag = new UiDragState("safe-zone");
        private List<string> safeZoneNames = new List<string>();
        private int safeZoneStoreVersion = -1;
        private int safeZoneMapId = -1;
        private bool safeZoneLoaded;
        private bool followMapView;
        private bool minimized;
        private Rect minimizedRestoreRect;
        private Designator? minimizedDesignator;
        private string minimizedLabel = "";
        private bool resizerConfigured;
        private Vector2 lastWindowSize;
        private bool blockWindowDrag;
        private Area? previewArea;

        public Dialog_ZoneManager(Map? map = null)
        {
            selectedMap = map ?? Find.CurrentMap;
            doCloseX = true;
            doCloseButton = false;
            resizeable = true;
            draggable = true;
            absorbInputAroundWindow = false;
            closeOnClickedOutside = false;
            closeOnCancel = true;
            forcePause = false;
            preventCameraMotion = false;
            focusWhenOpened = false;
            doWindowBackground = true;
            drawShadow = true;
        }

        public override Vector2 InitialSize => new Vector2(
            ZoneManagerMetrics.DefaultWindowWidth, ZoneManagerMetrics.DefaultWindowHeight);

        public override void PreOpen()
        {
            base.PreOpen();
            GUI.FocusControl(null);
            ConfigureResizer();
        }

        /// <summary>
        /// R39: Enter while the inline rename field is focused commits the rename
        /// and consumes the event so the window does not accept/close.
        /// </summary>
        public override void OnAcceptKeyPressed()
        {
            if (!string.IsNullOrEmpty(inlineRenameKey) && IsInlineRenameFocused())
            {
                CommitInlineRename(ResolveInlineRenameArea());
                if (Event.current != null && Event.current.type == EventType.KeyDown)
                {
                    Event.current.Use();
                }
                return;
            }
            base.OnAcceptKeyPressed();
        }

        public override void OnCancelKeyPressed()
        {
            if (minimized)
            {
                return;
            }
            if (UiPresetDialog.CancelKeyCancelsInlineEdit(
                !string.IsNullOrEmpty(inlineRenameKey), IsInlineRenameFocused()))
            {
                CancelInlineRename();
                if (Event.current != null && Event.current.type == EventType.KeyDown)
                {
                    Event.current.Use();
                }
                return;
            }
            // R41 S55: Esc clears the zone selection before closing the window.
            if (!string.IsNullOrEmpty(selectedKey))
            {
                selectedKey = null;
                inlineRenameKey = null;
                if (Event.current != null && Event.current.type == EventType.KeyDown)
                {
                    Event.current.Use();
                }
                return;
            }
            base.OnCancelKeyPressed();
        }

        private void ConfigureResizer()
        {
            if (resizerConfigured)
            {
                return;
            }
            FieldInfo? field = typeof(Window).GetField("resizer",
                BindingFlags.Instance | BindingFlags.NonPublic);
            WindowResizer? resizer = field != null ? field.GetValue(this) as WindowResizer : null;
            if (resizer != null)
            {
                resizer.minWindowSize = new Vector2(
                    ZoneManagerMetrics.MinWindowWidth, ZoneManagerMetrics.MinWindowHeight);
                resizerConfigured = true;
            }
        }

        private void EnforceMinimumWindowSize()
        {
            ConfigureResizer();
            if (!resizerConfigured)
            {
                if (windowRect.width < ZoneManagerMetrics.MinWindowWidth)
                {
                    windowRect.width = ZoneManagerMetrics.MinWindowWidth;
                }
                if (windowRect.height < ZoneManagerMetrics.MinWindowHeight)
                {
                    windowRect.height = ZoneManagerMetrics.MinWindowHeight;
                }
            }
            if (lastWindowSize != windowRect.size)
            {
                Widgets.mouseOverScrollViewStack.Clear();
                lastWindowSize = windowRect.size;
            }
        }

        public override void DoWindowContents(Rect inRect)
        {
            if (minimized)
            {
                if (IsMinimizedDesignatorFinished())
                {
                    RestoreWindowFromMinimize();
                    return;
                }
                DrawMinimizedContents(inRect);
                return;
            }
            blockWindowDrag = safeZoneDrag.IsAny;
            previewArea = null;
            EnforceMinimumWindowSize();
            if (HandleInlineRenameShortcut())
            {
                return;
            }
            Text.Font = GameFont.Small;
            string title = T("OrderedWork.Zone.Manager.Title", "Zone Manager");
            UiPresetDialog.DrawFrame(inRect, title, null, out Rect content);

            UiRows rows = new UiRows(content, UiSpacing.ControlHeight, RowGap);

            Rect mapRow = rows.Next();
            string mapLabel = T("OrderedWork.Common.Map", "Map");
            float mapLabelWidth = UiSpacing.FitLabelWidth(Text.CalcSize(mapLabel).x,
                Mathf.Max(0f, mapRow.width * 0.35f));
            WorkPanel.DrawRowText(new Rect(mapRow.x, mapRow.y, mapLabelWidth, mapRow.height),
                mapLabel);
            string followOnOff = followMapView
                ? T("OrderedWork.Zone.Manager.SafeZonesSwitchOn", "On")
                : T("OrderedWork.Zone.Manager.SafeZonesSwitchOff", "Off");
            string followLabel = string.Format(T(
                "OrderedWork.Zone.Manager.FollowMapLabel", "Follow map view: {0}"),
                followOnOff);
            float followWidth = ZoneManagerMetrics.MapRowFollowWidth(mapRow.width,
                mapLabelWidth, Text.CalcSize(followLabel).x);
            Rect followRect = new Rect(mapRow.xMax - followWidth, mapRow.y, followWidth,
                mapRow.height);
            float mapButtonWidth = ZoneManagerMetrics.MapRowMapButtonWidth(
                mapRow.width, mapLabelWidth, followWidth);
            Rect mapButton = new Rect(mapRow.x + mapLabelWidth + UiSpacing.Pad, mapRow.y,
                mapButtonWidth, mapRow.height);
            if (UiButtonBar.ButtonEllipsis(mapButton, MapLabel(selectedMap),
                Find.Maps != null && Find.Maps.Count > 0,
                T("OrderedWork.Zone.SelectMapTip", "Choose the map whose zones you want to manage.")))
            {
                ShowMapMenu();
            }
            if (UiButtonBar.ButtonEllipsis(followRect, followLabel, true,
                T("OrderedWork.Zone.Manager.FollowMapTip",
                    "When on, selecting another map in this panel moves the game view/camera to that map. Turning it on jumps to the currently selected panel map when it is not already the current map. Off leaves the camera untouched."),
                followMapView ? UiColors.SelectionGreen : (Color?)null))
            {
                ToggleFollowMapView();
            }

            Rect searchRow = rows.Next();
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

            List<ZoneAreaInfo> areas = ZoneAssignmentService.DescribeMapAreas(selectedMap);
            List<ZoneListEntry> entries = ZonePolicyRules.BuildZoneList(areas);
            if (!string.IsNullOrEmpty(inlineRenameKey)
                && ZonePolicyRules.FindListEntry(entries, inlineRenameKey) == null)
            {
                inlineRenameKey = null;
            }
            if (!string.IsNullOrEmpty(selectedKey)
                && ZonePolicyRules.FindListEntry(entries, selectedKey) == null)
            {
                selectedKey = null;
            }
            ZoneListEntry? selected = ZonePolicyRules.FindListEntry(entries, selectedKey);
            Area? selectedArea = ZoneAssignmentService.ResolveEntryArea(selectedMap, selected);
            if (selectedArea != null)
            {
                previewArea = selectedArea;
            }

            // R42 S56: map -> search -> zone actions -> zones list -> safe zones.
            float actionsHeight = ZoneManagerMetrics.ActionsHeight(content.width);
            Rect actionsRect = new Rect(content.x, searchRow.yMax + RowGap, content.width,
                actionsHeight);
            List<string> safeZoneNames = EnsureSafeZoneEntries(selectedMap);
            float safeZoneHeight = ZoneManagerMetrics.SafeZoneSectionHeightFor(
                safeZoneNames.Count);
            Rect safeZoneRect = new Rect(content.x, content.yMax - safeZoneHeight,
                content.width, safeZoneHeight);
            // R48 S80: global apply-to-all normal-zone action row above the list.
            Rect applyAllRect = new Rect(content.x, actionsRect.yMax + RowGap,
                content.width, UiSpacing.ControlHeight);
            Rect listRect = new Rect(content.x, applyAllRect.yMax + RowGap, content.width,
                Mathf.Max(0f, safeZoneRect.y - RowGap - applyAllRect.yMax - RowGap));
            DrawZoneList(listRect, entries, selectedMap, selected, safeZoneNames);
            DrawSafeZoneSection(safeZoneRect, safeZoneNames, selectedMap);
            DrawActionButtons(actionsRect, selected, selectedArea);
            DrawApplyAllNormalZoneButton(applyAllRect, selectedMap);
            previewArea?.MarkForDraw();
            draggable = !blockWindowDrag;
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
                if (Event.current.button == 0 && Event.current.clickCount == 2)
                {
                    selectedKey = entry.Key;
                    inlineRenameKey = null;
                    ToggleSafeZoneMembership(entry, map, safeZones);
                    Event.current.Use();
                    return;
                }
            }

            Rect swatch = new Rect(row.x + UiSpacing.RowPadding,
                row.y + Mathf.Max(0f, (row.height - SwatchSize) * 0.5f), SwatchSize, SwatchSize);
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
            tooltip += "\n" + T("OrderedWork.Zone.Manager.RowActionsTip",
                "Right-click for zone actions; double-click toggles safe-zone membership.");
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

        private void DrawActionButtons(Rect row, ZoneListEntry? selected, Area? area)
        {
            Rect[] slots = BuildActionSlots(row);
            bool hasSelection = selected != null;
            string renameLabel = T("OrderedWork.Zone.Rename", "Rename");
            string colorLabel = T("OrderedWork.Zone.Manager.Color", "Color");
            string deleteLabel = T("OrderedWork.Common.Delete", "Delete");
            bool canRename = selected != null && area != null
                && ZonePolicyRules.CanRenameZone(selected.Kind);
            if (UiButtonBar.ButtonEllipsis(slots[0], renameLabel, canRename,
                canRename
                    ? T("OrderedWork.Zone.RenameTip", "Rename the selected zone.")
                    : hasSelection
                        ? T("OrderedWork.Zone.Manager.AreaActionUnavailableTip",
                            "This action is not available for the selected zone.")
                        : T("OrderedWork.Zone.Manager.SelectZoneTip", "Select a zone first.")))
            {
                BeginRename(selected, area);
            }

            bool canChangeColor = selected != null && area != null
                && ZonePolicyRules.CanColorZone(selected.Kind);
            if (UiButtonBar.ButtonEllipsis(slots[1], colorLabel, canChangeColor,
                canChangeColor
                    ? T("OrderedWork.Zone.Manager.ColorTip",
                        "Choose the color of the selected zone.")
                    : hasSelection
                        ? T("OrderedWork.Zone.Manager.AreaActionUnavailableTip",
                            "This action is not available for the selected zone.")
                        : T("OrderedWork.Zone.Manager.SelectZoneTip", "Select a zone first.")))
            {
                if (selected != null)
                {
                    OpenColorPicker(selected);
                }
            }

            bool canDelete = selected != null && area != null
                && ZonePolicyRules.CanDeleteZone(selected.Kind);
            if (UiButtonBar.ButtonEllipsis(slots[2], deleteLabel, canDelete,
                canDelete
                    ? T("OrderedWork.Zone.DeleteTip",
                        "Delete the selected zone after reassigning affected pawns.")
                    : hasSelection
                        ? T("OrderedWork.Zone.OnlyAllowedTip",
                            "Only allowed zones can be deleted; Home cannot be deleted.")
                        : T("OrderedWork.Zone.Manager.SelectZoneTip", "Select a zone first."),
                canDelete ? UiColors.ConfirmDanger : (Color?)null))
            {
                OpenDeleteDialog(selected, area);
            }

            bool canUseArea = ZoneAssignmentService.CanUseAreaActions(area);
            string disabledTip = DisabledAreaActionTip(selected, area);
            if (UiButtonBar.ButtonEllipsis(slots[3],
                T("OrderedWork.Zone.Manager.Expand", "Expand"), canUseArea,
                canUseArea
                    ? T("OrderedWork.Zone.Manager.ExpandTip",
                        "Minimize the window while the vanilla expand-area designator is active; it returns automatically when the action ends.")
                    : disabledTip))
            {
                ActivateDesignator(selected, area, true);
            }
            if (UiButtonBar.ButtonEllipsis(slots[4],
                T("OrderedWork.Zone.Manager.Reduce", "Reduce"), canUseArea,
                canUseArea
                    ? T("OrderedWork.Zone.Manager.ReduceTip",
                        "Minimize the window while the vanilla remove-from-area designator is active; it returns automatically when the action ends.")
                    : disabledTip))
            {
                ActivateDesignator(selected, area, false);
            }
            if (UiButtonBar.ButtonEllipsis(slots[5],
                T("OrderedWork.Zone.Manager.Invert", "Invert"), canUseArea,
                canUseArea
                    ? T("OrderedWork.Zone.Manager.InvertTip",
                        "Invert this allowed or Home area and refresh its data. Vanilla has no invert designator, so the area is inverted directly.")
                    : disabledTip))
            {
                if (area == null || !ZoneAssignmentService.TryInvertArea(area))
                {
                    ShowTransientWarning(disabledTip);
                }
            }
        }

        private void OpenZoneMenu(ZoneListEntry entry, Map? map, List<string> safeZones)
        {
            Area? area = ZoneAssignmentService.ResolveEntryArea(map, entry);
            List<FloatMenuOption> options = new List<FloatMenuOption>();
            if (ZonePolicyRules.CanRenameZone(entry.Kind))
            {
                options.Add(new FloatMenuOption(T("OrderedWork.Zone.Rename", "Rename"),
                    delegate { BeginRename(entry, area); }));
            }
            if (ZonePolicyRules.CanColorZone(entry.Kind))
            {
                options.Add(new FloatMenuOption(T("OrderedWork.Zone.Manager.Color", "Color"),
                    delegate { OpenColorPicker(entry); }));
            }
            if (ZonePolicyRules.CanDeleteZone(entry.Kind))
            {
                options.Add(new FloatMenuOption(T("OrderedWork.Common.Delete", "Delete"),
                    delegate { OpenDeleteDialog(entry, area); }));
            }
            if (area != null && ZonePolicyRules.CanUseAreaActions(entry.Kind))
            {
                options.Add(new FloatMenuOption(
                    T("OrderedWork.Zone.Manager.Expand", "Expand"),
                    delegate { ActivateDesignator(entry, area, true); }));
                options.Add(new FloatMenuOption(
                    T("OrderedWork.Zone.Manager.Reduce", "Reduce"),
                    delegate { ActivateDesignator(entry, area, false); }));
                options.Add(new FloatMenuOption(
                    T("OrderedWork.Zone.Manager.Invert", "Invert"),
                    delegate
                    {
                        if (!ZoneAssignmentService.TryInvertArea(area))
                        {
                            ShowTransientWarning(DisabledAreaActionTip(entry, area));
                        }
                    }));
            }
            string name = SafeZoneNameFor(entry, area);
            bool isSafe = name.Length > 0 && SafeZoneRules.ContainsName(safeZones, name);
            if (map != null)
            {
                options.Add(new FloatMenuOption(isSafe
                    ? T("OrderedWork.Zone.Manager.RemoveSafeZone", "Remove safe zone")
                    : T("OrderedWork.Zone.Manager.MakeSafeZone", "Make safe zone"),
                    delegate { ToggleSafeZoneMembership(entry, map, safeZones); }));
            }
            if (area != null && map != null)
            {
                Area capturedArea = area;
                options.Add(new FloatMenuOption(
                    T("OrderedWork.Zone.Manager.AssignAll", "Assign to all pawns in map"),
                    delegate { ZoneAssignmentService.ApplyToAllPawnsInMap(map, capturedArea); }));
            }
            if (options.Count == 0)
            {
                return;
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private static string SafeZoneNameFor(ZoneListEntry entry, Area? area)
        {
            if (entry.Kind == ZoneAreaKind.Home)
            {
                return SafeZoneRules.HomeName;
            }
            if (area != null)
            {
                string label = (area.Label ?? "").Trim();
                if (label.Length > 0)
                {
                    return label;
                }
            }
            return (entry.Label ?? "").Trim();
        }

        private void ToggleSafeZoneMembership(ZoneListEntry entry, Map? map,
            List<string>? safeZones)
        {
            if (map == null || safeZones == null)
            {
                return;
            }
            int mapId = map.uniqueID;
            Area? area = ZoneAssignmentService.ResolveEntryArea(map, entry);
            string name = SafeZoneNameFor(entry, area);
            if (name.Length == 0)
            {
                ShowTransientWarning(T("OrderedWork.Zone.Manager.InvalidNameTip",
                    "Enter a valid zone name."));
                return;
            }
            if (!SafeZoneRules.ContainsName(safeZones, name)
                && safeZones.Count >= SafeZoneRules.MaxZones)
            {
                ShowTransientWarning(T("OrderedWork.Zone.Manager.SafeZoneMax",
                    "Safe-zone list is full (5 zones)."));
                return;
            }
            List<string> updated = SafeZoneRules.ToggleName(safeZones, name);
            safeZones.Clear();
            safeZones.AddRange(updated);
            SaveSafeZones(safeZones, mapId);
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

        private static Rect[] BuildActionSlots(Rect row)
        {
            if (ZoneManagerMetrics.ActionRowCount(row.width) == 1)
            {
                return UiFlex.Columns(row, ZoneManagerMetrics.ActionGap,
                    1f, 1f, 1f, 1f, 1f, 1f);
            }
            Rect[] slots = new Rect[ZoneManagerMetrics.ActionCount];
            float height = UiSpacing.ControlHeight;
            Rect[] top = UiFlex.Columns(new Rect(row.x, row.y, row.width, height),
                ZoneManagerMetrics.ActionGap, 1f, 1f, 1f);
            Rect[] bottom = UiFlex.Columns(
                new Rect(row.x, row.y + height + ZoneManagerMetrics.ActionGap,
                    row.width, height), ZoneManagerMetrics.ActionGap, 1f, 1f, 1f);
            for (int i = 0; i < 3; i++)
            {
                slots[i] = top[i];
                slots[i + 3] = bottom[i];
            }
            return slots;
        }

        private void ActivateDesignator(ZoneListEntry? selected, Area? area, bool expand)
        {
            if (area != null && ZoneAssignmentService.TryActivateAreaDesignator(area, expand,
                    out Designator? designator))
            {
                BeginMinimize(selected, designator);
                return;
            }
            ShowTransientWarning(DisabledAreaActionTip(selected, area));
        }

        private void BeginMinimize(ZoneListEntry? selected, Designator? designator)
        {
            minimizedDesignator = designator;
            minimizedLabel = selected?.Label ?? "";
            if (minimized)
            {
                return;
            }
            minimized = true;
            minimizedRestoreRect = windowRect;
            resizeable = false;
            float width = ZoneManagerMetrics.MinimizedWidth;
            float height = ZoneManagerMetrics.MinimizedHeight;
            float x = Mathf.Clamp(minimizedRestoreRect.x, 0f,
                Mathf.Max(0f, Verse.UI.screenWidth - width));
            float y = Mathf.Clamp(minimizedRestoreRect.y, 0f,
                Mathf.Max(0f, Verse.UI.screenHeight - height));
            windowRect = new Rect(x, y, width, height);
        }

        private bool IsMinimizedDesignatorFinished()
        {
            if (minimizedDesignator == null || Find.DesignatorManager == null)
            {
                return true;
            }
            Designator? current = Find.DesignatorManager.SelectedDesignator;
            return !object.ReferenceEquals(current, minimizedDesignator);
        }

        private void RestoreWindowFromMinimize()
        {
            minimized = false;
            minimizedDesignator = null;
            minimizedLabel = "";
            resizeable = true;
            if (minimizedRestoreRect.width > 0f && minimizedRestoreRect.height > 0f)
            {
                windowRect = new Rect(minimizedRestoreRect.x, minimizedRestoreRect.y,
                    Mathf.Max(minimizedRestoreRect.width, ZoneManagerMetrics.MinWindowWidth),
                    Mathf.Max(minimizedRestoreRect.height, ZoneManagerMetrics.MinWindowHeight));
            }
            resizerConfigured = false;
            EnforceMinimumWindowSize();
        }

        private void DrawMinimizedContents(Rect inRect)
        {
            Text.Font = GameFont.Small;
            string status = string.Format(T("OrderedWork.Zone.Manager.Minimized",
                "\"{0}\": right-click or Esc to finish; the window returns automatically."),
                string.IsNullOrEmpty(minimizedLabel) ? "—" : minimizedLabel);
            Widgets.DrawBoxSolid(inRect, UiColors.PanelBody);
            UiBorder.Draw(inRect);
            bool previousWrap = Text.WordWrap;
            Text.WordWrap = true;
            try
            {
                Widgets.Label(UiInset.All(inRect, UiSpacing.RowPadding), status);
            }
            finally
            {
                Text.WordWrap = previousWrap;
            }
            TooltipHandler.TipRegion(inRect, status);
        }

        private static string DisabledAreaActionTip(ZoneListEntry? selected, Area? area)
        {
            if (selected == null)
            {
                return T("OrderedWork.Zone.Manager.SelectZoneTip", "Select a zone first.");
            }
            if (area == null)
            {
                return T("OrderedWork.Zone.Manager.MissingArea",
                    "No area exists on this map for this zone.");
            }
            if (!ZonePolicyRules.CanUseAreaActions(ZoneAssignmentService.KindOf(area)))
            {
                return T("OrderedWork.Zone.Manager.AreaActionUnavailableTip",
                    "This action is not available for the selected zone.");
            }
            if (!ZoneAssignmentService.CanUseAreaActions(area))
            {
                return T("OrderedWork.Zone.Manager.NotCurrentMapTip",
                    "Switch to this map before using expand, reduce or invert.");
            }
            return T("OrderedWork.Zone.Manager.AreaActionUnavailableTip",
                "This action is not available for the selected zone.");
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

        private void OpenDeleteDialog(ZoneListEntry? selected, Area? area)
        {
            if (selected == null || area == null
                || !(area is Area_Allowed)
                || !ZonePolicyRules.CanDeleteZone(selected.Kind))
            {
                return;
            }
            Map? map = selectedMap;
            List<string> affected = map != null
                ? ZoneAssignmentService.AffectedPawnLabels(map, area)
                : new List<string>();
            string label = selected.Label ?? area.Label ?? "";
            Find.WindowStack.Add(new Dialog_ZoneDeleteConfirm(map, area, label, affected,
                delegate(Area? replacement)
                {
                    if (map != null)
                    {
                        ZoneAssignmentService.DeleteAreaSafe(map, area, replacement);
                    }
                    if (string.Equals(selectedKey, selected.Key,
                        StringComparison.OrdinalIgnoreCase))
                    {
                        selectedKey = null;
                    }
                    inlineRenameKey = null;
                }));
        }

        private List<string> EnsureSafeZoneEntries(Map? map)
        {
            int version = SafeZoneStore.Version;
            int mapId = map != null
                ? map.uniqueID
                : SafeZoneRules.UnsetMapUniqueId;
            if (!safeZoneLoaded || safeZoneStoreVersion != version
                || safeZoneMapId != mapId)
            {
                safeZoneLoaded = true;
                safeZoneStoreVersion = version;
                safeZoneMapId = mapId;
                safeZoneDrag.Cancel();
                safeZoneNames = SafeZoneStore.CopyEffectiveMapNames(mapId);
            }
            return safeZoneNames;
        }

        private void DrawSafeZoneSection(Rect rect, List<string> entries, Map? map)
        {
            if (rect.height <= 0f)
            {
                return;
            }
            Widgets.DrawBoxSolid(rect, UiColors.PanelBody);
            UiBorder.Draw(rect);
            Rect inner = UiInset.All(rect, UiSpacing.Pad);
            int mapId = map != null ? map.uniqueID : SafeZoneRules.UnsetMapUniqueId;
            bool hasMap = map != null;
            bool isUnique = hasMap && SafeZoneStore.HasMapOverride(mapId);
            SafeZoneEditScope scope = hasMap
                ? SafeZoneRules.ResolveEditScope(isUnique)
                : SafeZoneEditScope.InheritedReadOnly;
            bool editable = hasMap;
            string scopeTip = SafeZoneScopeTip(scope);
            SafeZoneScopeControlState scopeState = SafeZoneRules.ResolveScopeControlState(
                hasMap, isUnique);
            string scopeLabel = SafeZoneRules.ScopeControlLabel(scopeState,
                T("OrderedWork.Zone.Manager.ScopeShared", "Shared"),
                T("OrderedWork.Zone.Manager.ScopeOverride", "Unique for this map"),
                T("OrderedWork.Zone.Manager.ScopeUnavailable", "No map"));
            string scopeControlTip;
            switch (scopeState)
            {
                case SafeZoneScopeControlState.Override:
                    scopeControlTip = T("OrderedWork.Zone.Manager.ScopeOverrideTip",
                        "Unique for this map: this map uses its own safe-zone list and enabled default; edits stay isolated. Click to open the scope picker to link it back to the shared config or reset overrides.");
                    break;
                case SafeZoneScopeControlState.Inherits:
                    scopeControlTip = T("OrderedWork.Zone.Manager.ScopeSharedTip",
                        "Shared (linked): this map uses the shared safe-zone list and enabled default; edits change the shared config for every linked map. Click to open the scope picker to unlink this map or reset overrides.");
                    break;
                default:
                    scopeControlTip = T("OrderedWork.Zone.Manager.SafeZoneScopeInherited",
                        "No map selected: safe-zone edits are unavailable.");
                    break;
            }
            List<ZoneAssignmentService.SafeZoneCandidate> candidates =
                ZoneAssignmentService.SafeZoneCandidates(entries);
            bool canAdd = hasMap && entries.Count < SafeZoneRules.MaxZones
                && candidates.Count > 0;
            string addLabel = T("OrderedWork.Zone.Manager.SafeZoneAdd", "Add") + " ("
                + entries.Count + "/" + SafeZoneRules.MaxZones + ")";
            string addTip = map == null
                ? T("OrderedWork.Zone.Manager.NoMapTip", "No map is available.")
                : entries.Count >= SafeZoneRules.MaxZones
                    ? T("OrderedWork.Zone.Manager.SafeZoneMax",
                        "Safe-zone list is full (5 zones).")
                    : candidates.Count == 0
                        ? T("OrderedWork.Zone.Manager.SafeZoneAllAdded",
                            "Every zone from all maps is already in the safe-zone list.")
                        : T("OrderedWork.Zone.Manager.SafeZoneAddTip",
                            "Add a safe zone from any map to the edited safe-zone list.")
                            + "\n" + scopeTip;
            bool safeZonesEnabled = hasMap
                ? SafeZoneStore.CopyEffectiveMapEnabled(mapId)
                : SafeZoneStore.CopyDefaultEnabled();
            string onOffLabel = safeZonesEnabled
                ? T("OrderedWork.Zone.Manager.SafeZonesSwitchOn", "On")
                : T("OrderedWork.Zone.Manager.SafeZonesSwitchOff", "Off");
            SafeZoneEditScope enabledScope = SafeZoneRules.ResolveEnabledSwitchScope(
                isUnique);
            string switchMapLabel = MapLabel(map);
            string switchLabel = string.Format(T(
                "OrderedWork.Zone.Manager.SafeZonesDefaultLabel",
                "Safe zones: {0}"), onOffLabel);
            string switchTip = enabledScope == SafeZoneEditScope.MapOverride
                ? string.Format(T("OrderedWork.Zone.Manager.SafeZonesSwitchTipMap",
                    "Edits {0}'s per-map override enabled default. On: inheriting pawns on this map use safe zones. Off: they pause evaluations, triggers and restores without deleting zone lists. Explicit per-pawn overrides keep their value."),
                    switchMapLabel)
                : string.Format(T("OrderedWork.Zone.Manager.SafeZonesSwitchTip",
                    "Edits the global default enabled value shared by every inheriting map and pawn (current panel map: {0}). On: inheriting maps and pawns use safe zones. Off: they pause evaluations, triggers and restores without deleting zone lists. Explicit per-map and per-pawn overrides keep their value."),
                    switchMapLabel);
            Rect header = new Rect(inner.x, inner.y, inner.width, SafeZoneHeaderHeight);
            string title = T("OrderedWork.Zone.Manager.SafeZonesTitle", "Safe zones");
            float addMax = Mathf.Max(0f,
                inner.width * ZoneManagerMetrics.SafeZoneAddMaxRatio);
            float addWidth = Mathf.Clamp(UiSpacing.FitLabelWidth(
                Text.CalcSize(addLabel).x, addMax), Mathf.Min(44f, addMax), 110f);
            float switchMax = Mathf.Max(0f,
                inner.width * ZoneManagerMetrics.SafeZoneSwitchMaxRatio);
            float switchWidth = Mathf.Clamp(UiSpacing.FitLabelWidth(
                Text.CalcSize(switchLabel).x, switchMax), Mathf.Min(64f, switchMax), 160f);
            // R45 S66: the title is drawn bold, so its preferred width must be
            // measured with the bold style; the scope control uses normal text.
            SafeZoneHeaderWidths headerWidths =
                ZoneManagerMetrics.AllocateSafeZoneHeaderWidths(inner.width,
                    WorkPanel.MeasureBoldWidth(title),
                    WorkPanel.MeasureRowWidth(scopeLabel),
                    addWidth, switchWidth);
            ZoneManagerRects.SafeZoneHeaderLayout slots =
                ZoneManagerRects.SafeZoneHeaderSlots(header, headerWidths.TitleWidth,
                    addWidth, switchWidth);
            WorkPanel.DrawBoldRowText(slots.Title, title);
            TooltipHandler.TipRegion(slots.Title,
                T("OrderedWork.Zone.Manager.SafeZonesTip",
                    "Safe-zone list for the selected map (up to 5). Linked maps use the shared config: edits change the shared list and enabled default for every linked map. Unlink this map (unique) to isolate edits to this map. When the current zone becomes unsafe, undrafted free colonists move to the best safe zone. Ties favor more food, then more comfort, then this order."));
            // R47 S74: unified map link/scope control (linked shows Shared;
            // unlinked shows Unique for this map).
            if (slots.ScopeControl.width > 0f)
            {
                bool controlHovered = Mouse.IsOver(slots.ScopeControl)
                    || slots.ScopeControl.Contains(Event.current.mousePosition);
                Widgets.DrawBoxSolid(slots.ScopeControl, UiColors.Card);
                UiBorder.Draw(slots.ScopeControl, UiBorderStyle.Standard,
                    scopeState == SafeZoneScopeControlState.Override, controlHovered);
                Rect controlText = UiInset.Horizontal(slots.ScopeControl, UiSpacing.Pad);
                WorkPanel.DrawRowText(controlText, scopeLabel);
                TooltipHandler.TipRegion(slots.ScopeControl, scopeControlTip);
                if (Event.current.type == EventType.MouseDown
                    && Event.current.button == 0
                    && slots.ScopeControl.Contains(Event.current.mousePosition))
                {
                    blockWindowDrag = true;
                    Event.current.Use();
                    ShowScopePicker();
                    return;
                }
            }
            if (UiButtonBar.ButtonEllipsis(slots.Add, addLabel, canAdd, addTip))
            {
                ShowSafeZoneCandidatePicker(entries, mapId);
            }
            if (UiButtonBar.ButtonEllipsis(slots.Switch, switchLabel, true, switchTip,
                safeZonesEnabled ? UiColors.SelectionGreen : (Color?)null))
            {
                SaveSafeZoneEnabled(!safeZonesEnabled, entries, mapId);
            }
            safeZoneDrag.CancelIfReleased();
            float rowsTop = header.yMax + UiSpacing.Micro;
            bool bodyMode = UiDragGhost.DestinationBodyEnabled;
            int sourceIndex = editable && safeZoneDrag.IsAny ? safeZoneDrag.SourceIndex : -1;
            int gapIndex = UiDragGhost.GapIndex(safeZoneDrag, bodyMode);
            int visibleGapIndex = UiDragGap.VisibleGapIndex(gapIndex, sourceIndex);
            int visibleCount = UiDragGap.VisibleCount(entries.Count, gapIndex, sourceIndex);
            string dragLabel = sourceIndex >= 0 && sourceIndex < entries.Count
                ? SafeZoneLabelFor(entries[sourceIndex], map) : "";
            string dragTip = sourceIndex >= 0 && sourceIndex < entries.Count
                ? SafeZoneRowTooltip(entries[sourceIndex], map, editable) : "";
            int removeAt = -1;
            int slot = 0;
            for (int i = 0; i < entries.Count; i++)
            {
                if (UiDragGap.Hidden(i, sourceIndex, gapIndex))
                {
                    continue;
                }
                int visibleIndex = UiDragGap.VisibleIndex(i, sourceIndex, gapIndex);
                if (gapIndex != UiDragGap.NoGap && visibleIndex == visibleGapIndex)
                {
                    Rect gapRow = SafeZoneRowRect(inner, rowsTop, slot);
                    UiDragGhost.DrawDestination(gapRow, UiDragAxis.Horizontal, true, true,
                        null, dragLabel, dragTip);
                    slot++;
                }
                Rect row = SafeZoneRowRect(inner, rowsTop, slot);
                if (DrawSafeZoneRow(row, entries, i, map, editable))
                {
                    removeAt = i;
                    break;
                }
                if (!bodyMode && safeZoneDrag.Active && safeZoneDrag.TargetIndex == i)
                {
                    UiDragGhost.DrawDestination(row, UiDragAxis.Horizontal,
                        safeZoneDrag.TargetBefore, false);
                }
                slot++;
            }
            if (removeAt >= 0)
            {
                entries.RemoveAt(removeAt);
                SaveSafeZones(entries, mapId);
                return;
            }
            if (gapIndex != UiDragGap.NoGap && visibleGapIndex == visibleCount)
            {
                Rect gapRow = SafeZoneRowRect(inner, rowsTop, slot);
                UiDragGhost.DrawDestination(gapRow, UiDragAxis.Horizontal, true, true,
                    null, dragLabel, dragTip);
            }
            if (safeZoneDrag.IsAny && Event.current.type == EventType.MouseDrag)
            {
                Vector2 mouse = Event.current.mousePosition;
                if (safeZoneDrag.UpdateMoved(mouse, UiDragState.DragThreshold))
                {
                    float rowsBottom = rowsTop
                        + entries.Count * (SafeZoneRowHeight + SafeZoneRowGap);
                    if (mouse.x < inner.x || mouse.x > inner.xMax
                        || mouse.y < rowsTop || mouse.y > rowsBottom)
                    {
                        safeZoneDrag.ClearTarget();
                    }
                }
            }
            if (safeZoneDrag.IsAny && Event.current.type == EventType.MouseUp)
            {
                bool completed = safeZoneDrag.TryComplete(out UiDragResult result);
                if (completed && editable)
                {
                    MoveSafeZoneEntryTo(entries, result.SourceIndex, result.TargetIndex,
                        mapId);
                }
                safeZoneDrag.Cancel();
                Event.current.Use();
            }
            if (safeZoneDrag.Active && sourceIndex >= 0 && sourceIndex < entries.Count)
            {
                string label = SafeZoneLabelFor(entries[sourceIndex], map);
                string tooltip = SafeZoneRowTooltip(entries[sourceIndex], map, editable);
                UiDragGhost.DrawFloating(null, label, Event.current.mousePosition,
                    new Vector2(0f, SafeZoneRowHeight), null, tooltip);
            }
        }

        private void ToggleFollowMapView()
        {
            followMapView = !followMapView;
            FollowSelectedMapIfNeeded();
        }

        private void FollowSelectedMapIfNeeded()
        {
            Map? map = selectedMap;
            if (map == null)
            {
                return;
            }
            int currentId = Find.CurrentMap != null
                ? Find.CurrentMap.uniqueID
                : SafeZoneRules.UnsetMapUniqueId;
            if (!SafeZoneRules.ShouldFollowMapView(followMapView, currentId,
                map.uniqueID, true))
            {
                return;
            }
            JumpToMap(map);
        }

        private static void JumpToMap(Map map)
        {
            if (map == null || map.Disposed)
            {
                return;
            }
            CameraJumper.TryJump(map.Center, map);
        }

        /// <summary>
        /// R48 S80: global apply-to-all normal-zone button. The tooltip explains the
        /// map link semantics; the dialog offers the link-aware assign action and the
        /// explicit unlink-this-map-and-assign-only-here action.
        /// </summary>
        private void DrawApplyAllNormalZoneButton(Rect row, Map? map)
        {
            bool hasMap = map != null;
            string label = T("OrderedWork.Zone.Manager.ApplyAllNormal",
                "Assign Area to All Colonists");
            if (UiButtonBar.ButtonEllipsis(row, label, hasMap,
                ApplyAllNormalZoneTooltip(map)))
            {
                OpenApplyAllNormalZoneDialog(map);
            }
        }

        private static string ApplyAllNormalZoneTooltip(Map? map)
        {
            if (map == null)
            {
                return T("OrderedWork.Zone.Manager.NoMapTip", "No map is available.");
            }
            string scopeTip = SafeZoneRules.ApplyAllNormalZoneAffectsLinkedMaps(
                SafeZoneStore.HasMapOverride(map.uniqueID))
                ? T("OrderedWork.Zone.Manager.ApplyAllNormalLinkedTip",
                    "This map is linked to the shared config: assigning changes the shared normal zone of every colonist, so every linked map follows. Use \"Unlink & assign all\" to create a per-map override only here.")
                : T("OrderedWork.Zone.Manager.ApplyAllNormalUnlinkedTip",
                    "This map is unlinked (unique): assigning only changes this map's per-pawn normal-zone overrides; linked maps stay unchanged.");
            return T("OrderedWork.Zone.Manager.ApplyAllNormalTip",
                "Choose an area (or Unrestricted) for every colonist of the selected map.")
                + "\n" + scopeTip;
        }

        private void OpenApplyAllNormalZoneDialog(Map? map)
        {
            if (map == null)
            {
                return;
            }
            Map captured = map;
            Find.WindowStack.Add(new Dialog_ZoneManagerApplyAllNormalZone(captured,
                delegate(Area? area, bool unlinkOnly)
                {
                    ApplyNormalZoneToAllPawns(captured, area, unlinkOnly);
                }));
        }

        private void ApplyNormalZoneToAllPawns(Map map, Area? area, bool unlinkOnly)
        {
            string? areaName = area != null ? area.Label : null;
            int count = unlinkOnly
                ? SafeZoneApi.UnlinkMapAndAssignNormalZoneToAllPawns(map, areaName)
                : SafeZoneApi.AssignNormalZoneToAllPawns(map, areaName);
            if (count <= 0)
            {
                ShowTransientWarning(T("OrderedWork.Zone.Manager.ApplyAllNormalNoPawns",
                    "No pawns were updated."));
                return;
            }
            string zoneLabel = area != null && !string.IsNullOrEmpty(area.Label)
                ? area.Label
                : T("OrderedWork.Common.Unrestricted", "Unrestricted");
            SafeZoneTriggers.Notify(SafeZoneTrigger.Manual, map);
            Messages.Message(string.Format(T("OrderedWork.Zone.Manager.ApplyAllNormalDone",
                "Assigned {0} to {1} pawn(s) on {2}."), zoneLabel, count,
                MapLabel(map)), MessageTypeDefOf.TaskCompletion, false);
        }

        private void ToggleMapLink(int mapId, bool isUnique)
        {
            if (!SafeZoneRules.CanToggleMapOverride(mapId >= 0))
            {
                return;
            }
            if (isUnique)
            {
                SafeZoneStore.DisableMapOverride(mapId);
            }
            else
            {
                SafeZoneStore.EnableMapOverride(mapId);
            }
            RefreshSafeZonesAfterChange();
        }

        private void ShowScopePicker()
        {
            Map? panelMap = selectedMap;
            int mapId = panelMap != null
                ? panelMap.uniqueID
                : SafeZoneRules.UnsetMapUniqueId;
            bool hasMap = panelMap != null;
            bool hasMapOverride = hasMap && SafeZoneStore.HasMapOverride(mapId);
            SafeZoneScopeControlState state = SafeZoneRules.ResolveScopeControlState(
                hasMap, hasMapOverride);
            bool canToggle = SafeZoneRules.CanToggleMapOverride(hasMap);
            bool hasMapOverrides = SafeZoneService.HasAnyMapOverrides();
            bool hasPawnOverrides = SafeZoneService.HasAnyPawnOverrides();
            bool hasPawnOverridesOnMap = hasMap
                && SafeZoneService.HasPawnOverridesOnMap(mapId);
            List<SafeZoneScopeMenuEntry> entries = SafeZoneRules.BuildScopeMenuEntries(
                state, canToggle, hasMapOverrides, hasPawnOverrides,
                hasPawnOverridesOnMap);
            Find.WindowStack.Add(new Dialog_SafeZoneScopePicker(entries, hasMap,
                delegate(SafeZoneScopeMenuEntryKind kind)
                {
                    if (kind == SafeZoneScopeMenuEntryKind.ToggleOverride)
                    {
                        ToggleMapLink(mapId, hasMapOverride);
                        return;
                    }
                    HandleScopeReset(kind, mapId);
                }));
        }

        private void HandleScopeReset(SafeZoneScopeMenuEntryKind kind, int mapId)
        {
            int reset;
            switch (kind)
            {
                case SafeZoneScopeMenuEntryKind.ResetAllOverrides:
                    reset = SafeZoneService.ResetAllOverrides();
                    break;
                case SafeZoneScopeMenuEntryKind.ResetAllPawnOverrides:
                    reset = SafeZoneService.ResetAllPawnOverrides();
                    break;
                case SafeZoneScopeMenuEntryKind.ResetAllMapOverrides:
                    reset = SafeZoneService.ResetAllMapOverrides();
                    break;
                case SafeZoneScopeMenuEntryKind.ResetPawnOverridesOnMap:
                    reset = SafeZoneService.ResetAllPawnOverridesOnMap(mapId);
                    break;
                default:
                    return;
            }
            RefreshSafeZonesAfterChange();
            if (reset > 0)
            {
                ShowTransientWarning(string.Format(T(
                    "OrderedWork.Zone.Manager.SafeZonesResetDone",
                    "Reset {0} safe-zone override(s) to the shared config."),
                    reset));
            }
        }

        private void RefreshSafeZonesAfterChange()
        {
            safeZoneLoaded = false;
            safeZoneDrag.Cancel();
            SafeZoneTriggers.Notify(SafeZoneTrigger.Manual, selectedMap);
        }

        private static Rect SafeZoneRowRect(Rect inner, float rowsTop, int index)
        {
            return new Rect(inner.x, rowsTop + index * (SafeZoneRowHeight + SafeZoneRowGap),
                inner.width, SafeZoneRowHeight);
        }

        private bool DrawSafeZoneRow(Rect row, List<string> entries, int index, Map? map,
            bool editable)
        {
            string name = entries[index];
            string label = SafeZoneLabelFor(name, map);
            Area? area = ZoneAssignmentService.ResolveSafeZoneArea(map, name);
            SafeZoneEntryState state = SafeZoneRules.ResolveEntryState(area != null,
                area != null ? area.TrueCount : 0);
            bool hovered = Mouse.IsOver(row) || row.Contains(Event.current.mousePosition);
            if (hovered)
            {
                previewArea = area;
            }
            Widgets.DrawBoxSolid(row, UiColors.Card);
            if (hovered)
            {
                Widgets.DrawHighlight(row);
            }
            Color? borderState = state == SafeZoneEntryState.MissingZone
                ? UiColors.SafeZoneInvalid
                : (Color?)null;
            UiBorder.Draw(row, UiBorderStyle.Standard, false, hovered, borderState);
            WorkPanel.DrawRowText(ZoneManagerRects.SafeZoneRowLabelRect(row), label);
            TooltipHandler.TipRegion(row, SafeZoneRowTooltip(name, map, editable));
            if (row.Contains(Event.current.mousePosition))
            {
                blockWindowDrag = true;
            }
            if (!editable)
            {
                return false;
            }
            if (Event.current.type == EventType.MouseDrag && safeZoneDrag.IsAny)
            {
                Vector2 mouse = Event.current.mousePosition;
                if (safeZoneDrag.UpdateMoved(mouse, UiDragState.DragThreshold)
                    && Mouse.IsOver(row))
                {
                    safeZoneDrag.Hover(new UiDragTarget(index, name,
                        UiDragGhost.IsBefore(row, UiDragAxis.Horizontal, mouse)), mouse);
                    Event.current.Use();
                }
                return false;
            }
            if (!safeZoneDrag.IsAny && Event.current.type == EventType.MouseDown
                && row.Contains(Event.current.mousePosition))
            {
                blockWindowDrag = true;
                if (Event.current.button == 1)
                {
                    Event.current.Use();
                    return true;
                }
                if (Event.current.button == 0)
                {
                    safeZoneDrag.Begin(index, name, Event.current.mousePosition);
                    Event.current.Use();
                }
            }
            return false;
        }

        private static string HomeLabel(Map? map)
        {
            string label = map?.areaManager?.Home?.Label ?? "";
            return label.Length > 0
                ? label
                : T("OrderedWork.Zone.SafeZones.Home", "Home");
        }

        private static string SafeZoneLabelFor(string name, Map? map)
        {
            if (SafeZoneRules.IsHomeKey(name))
            {
                return HomeLabel(map);
            }
            Area? area = ZoneAssignmentService.ResolveSafeZoneArea(map, name);
            if (area != null)
            {
                string areaLabel = (area.Label ?? "").Trim();
                if (areaLabel.Length > 0)
                {
                    return areaLabel;
                }
            }
            return (name ?? "").Trim();
        }

        private static string SafeZoneRowTooltip(string name, Map? map,
            bool editable = true)
        {
            string label = SafeZoneLabelFor(name, map);
            Area? area = ZoneAssignmentService.ResolveSafeZoneArea(map, name);
            int cellCount = area != null ? area.TrueCount : 0;
            SafeZoneEntryState state = SafeZoneRules.ResolveEntryState(area != null,
                cellCount);
            string stateTip;
            switch (state)
            {
                case SafeZoneEntryState.MissingZone:
                    stateTip = string.Format(T(
                        "OrderedWork.Zone.Manager.SafeZoneStateMissingZone",
                        "Missing zone: no area named \"{0}\" exists on this map."),
                        label);
                    break;
                case SafeZoneEntryState.NoSpace:
                    stateTip = string.Format(T(
                        "OrderedWork.Zone.Manager.SafeZoneStateNoSpace",
                        "The area for \"{0}\" on this map has no cells (no space)."),
                        label);
                    break;
                default:
                    stateTip = string.Format(T(
                        "OrderedWork.Zone.Manager.SafeZoneStateOk",
                        "Area \"{0}\" exists on this map ({1} cell(s)); list entry OK."),
                        label, cellCount);
                    break;
            }
            string tooltip = label
                + "\n" + string.Format(T("OrderedWork.Zone.Manager.SafeZoneNameLine",
                    "Stored name: {0}"), name ?? "")
                + "\n" + stateTip
                + "\n" + T("OrderedWork.Zone.Manager.SafeZoneStateTip",
                    "Default = area exists on this map. Red = no area with this name exists on this map.")
                + "\n" + T("OrderedWork.Zone.Manager.SafeZoneDragTip",
                    "Left-drag to reorder; right-click to remove.");
            if (SafeZoneRules.IsHomeKey(name))
            {
                tooltip += "\n" + T("OrderedWork.Zone.SafeZones.HomeTip",
                    "Home is the map's home area; removing it leaves the list empty until you add another zone.");
            }
            if (!editable)
            {
                tooltip += "\n" + SafeZoneScopeTip(SafeZoneEditScope.InheritedReadOnly);
            }
            return tooltip;
        }

        private void ShowSafeZoneCandidatePicker(List<string> entries, int mapId)
        {
            if (mapId < 0)
            {
                return;
            }
            List<ZoneAssignmentService.SafeZoneCandidate> candidates =
                ZoneAssignmentService.SafeZoneCandidates(entries);
            if (candidates.Count == 0)
            {
                return;
            }
            Find.WindowStack.Add(new Dialog_SafeZoneCandidatePicker(candidates,
                delegate(ZoneAssignmentService.SafeZoneCandidate candidate)
                {
                    string name = (candidate.Name ?? "").Trim();
                    if (name.Length == 0
                        || SafeZoneRules.ContainsName(entries, name)
                        || entries.Count >= SafeZoneRules.MaxZones)
                    {
                        return;
                    }
                    entries.Add(name);
                    SaveSafeZones(entries, mapId);
                }));
        }

        private void MoveSafeZoneEntryTo(List<string> entries, int source, int target,
            int mapId)
        {
            if (source < 0 || source >= entries.Count || target < 0 || target >= entries.Count
                || source == target)
            {
                return;
            }
            string moved = entries[source];
            entries.RemoveAt(source);
            entries.Insert(Mathf.Clamp(target, 0, entries.Count), moved);
            SaveSafeZones(entries, mapId);
        }

        private void SaveSafeZones(List<string> entries, int mapId)
        {
            safeZoneDrag.Cancel();
            if (mapId < 0)
            {
                return;
            }
            // R47 S73: linked maps write the shared config; only an unlinked map
            // with an active override writes its isolated block.
            SafeZoneEditScope scope = SafeZoneStore.PrepareMapEdit(mapId);
            bool saved;
            if (scope == SafeZoneEditScope.MapOverride)
            {
                saved = SafeZoneStore.SaveMapOverride(mapId, entries,
                    SafeZoneStore.CopyEffectiveMapEnabled(mapId));
            }
            else if (scope == SafeZoneEditScope.GlobalDefault)
            {
                saved = SafeZoneStore.SaveNames(entries);
            }
            else
            {
                return;
            }
            if (saved)
            {
                safeZoneStoreVersion = SafeZoneStore.Version;
                safeZoneLoaded = false;
                SafeZoneTriggers.Notify(SafeZoneTrigger.Manual, selectedMap);
                return;
            }
            safeZoneLoaded = false;
            ShowTransientWarning(T("OrderedWork.Zone.Manager.SafeZoneSaveFailed",
                "Could not save the safe-zone list."));
        }

        private void SaveSafeZoneEnabled(bool enabled, List<string> entries, int mapId)
        {
            if (mapId < 0)
            {
                return;
            }
            SafeZoneEditScope switchScope = SafeZoneStore.PrepareMapEdit(mapId);
            bool saved;
            if (switchScope == SafeZoneEditScope.MapOverride)
            {
                saved = SafeZoneStore.SaveMapOverride(mapId, entries, enabled);
            }
            else if (switchScope == SafeZoneEditScope.GlobalDefault)
            {
                saved = SafeZoneStore.SaveDefaultEnabled(enabled);
            }
            else
            {
                return;
            }
            if (!saved)
            {
                return;
            }
            safeZoneStoreVersion = SafeZoneStore.Version;
            safeZoneLoaded = false;
            SafeZoneTriggers.Notify(SafeZoneTrigger.Manual, selectedMap);
        }

        private static string SafeZoneScopeTip(SafeZoneEditScope scope)
        {
            switch (scope)
            {
                case SafeZoneEditScope.MapOverride:
                    return T("OrderedWork.Zone.Manager.SafeZoneScopeMapOverride",
                        "Editing: this map's unique config (isolated to this map).");
                case SafeZoneEditScope.GlobalDefault:
                    return T("OrderedWork.Zone.Manager.SafeZoneScopeGlobalDefault",
                        "Editing: shared config (used by every linked map).");
                default:
                    return T("OrderedWork.Zone.Manager.SafeZoneScopeInherited",
                        "No map selected: safe-zone edits are unavailable.");
            }
        }

        private void ShowMapMenu()
        {
            List<FloatMenuOption> options = new List<FloatMenuOption>();
            if (Find.Maps != null)
            {
                foreach (Map map in Find.Maps)
                {
                    Map captured = map;
                    options.Add(new FloatMenuOption(MapLabel(captured), delegate
                    {
                        selectedMap = captured;
                        inlineRenameKey = null;
                        listScroll = Vector2.zero;
                        safeZoneLoaded = false;
                        safeZoneDrag.Cancel();
                        FollowSelectedMapIfNeeded();
                    }));
                }
            }
            Find.WindowStack.Add(new FloatMenu(options));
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

        private static void ShowTransientWarning(string message)
        {
            if (string.IsNullOrEmpty(message))
            {
                return;
            }
            Messages.Message(message, MessageTypeDefOf.RejectInput, false);
        }

        private static ZoneTarget TargetFor(ZoneListEntry entry)
        {
            string name = (entry.Label ?? "").Trim();
            return ZoneTarget.ForArea(entry.AreaId, entry.AreaUniqueId, name, name);
        }

        private static string MapLabel(Map? map)
        {
            return map == null ? "—" : map.ToString();
        }

        private static string T(string key, string fallback)
        {
            return OrderedWorkText.T(key, fallback);
        }
    }

    /// <summary>Unity color conversions shared by the zone list and color picker.</summary>
    internal static class ZoneColorUi
    {
        internal static readonly List<Color> PaletteColors = BuildPaletteColors();

        internal static Color FromHex(string? colorHex)
        {
            if (ZonePolicyRules.TryParseZoneColor(colorHex, out int red, out int green,
                out int blue))
            {
                return new Color(red / 255f, green / 255f, blue / 255f, 1f);
            }
            return new Color(0.65f, 0.65f, 0.65f, 0.18f);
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

    /// <summary>
    /// R48 S80 / R49 S82-S84: modal dialog that assigns one normal zone (or
    /// Unrestricted) to every pawn of the selected map. The primary action follows
    /// the map link (linked map: shared normal zone, linked maps follow; unlinked
    /// map: only this map) using ApplyNormalZoneToAllPawns. The side-by-side
    /// "Unlink & assign all" action calls UnlinkMapAndAssignNormalZoneToAllPawns so a
    /// linked map never changes every linked map unintentionally. Closed via X/Esc.
    /// </summary>
    internal sealed class Dialog_ZoneManagerApplyAllNormalZone : Window
    {
        private const float WarningHeight = 44f;
        private readonly Map map;
        private readonly NormalZoneApplyAllMode mode;
        private readonly Action<Area?, bool> onApply;
        private Area? selectedArea;
        private bool initialSizeComputed;
        private Vector2 computedInitialSize;

        public Dialog_ZoneManagerApplyAllNormalZone(Map map,
            Action<Area?, bool> onApply)
        {
            this.map = map;
            this.onApply = onApply;
            mode = SafeZoneRules.ResolveNormalZoneApplyAllMode(
                SafeZoneStore.HasMapOverride(map.uniqueID));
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
                    float assignWidth = UiPresetDialog.MeasureTextWidth(AssignLabel());
                    float unlinkWidth = UiPresetDialog.MeasureTextWidth(UnlinkLabel());
                    float buttonsWidth = PresetDialogMetrics.ActionRowWidth(
                        new[] { assignWidth, unlinkWidth }, PresetDialogMetrics.Gap);
                    float maxText = Math.Max(
                        UiPresetDialog.MeasureTextWidth(Title()),
                        UiPresetDialog.MeasureTextWidth(MapLine()));
                    maxText = Math.Max(maxText, UiPresetDialog.MeasureTextWidth(WarningText()));
                    maxText = Math.Max(maxText, buttonsWidth);
                    maxText = Math.Max(maxText, UiPresetDialog.MeasureTextWidth(ZoneLabel()));
                    float contentHeight = UiSpacing.CompactRowHeight
                        + PresetDialogMetrics.Gap + WarningHeight
                        + PresetDialogMetrics.Gap + UiSpacing.ControlHeight
                        + PresetDialogMetrics.Gap + UiSpacing.ControlHeight;
                    PresetDialogSize size = PresetDialogMetrics.PromptWindowSize(
                        maxText, contentHeight, StandardMargin, Verse.UI.screenWidth);
                    computedInitialSize = new Vector2(size.Width, size.Height);
                }
                return computedInitialSize;
            }
        }

        public override void DoWindowContents(Rect inRect)
        {
            if (UiPresetDialog.TryConsumeConfirm())
            {
                Apply(false);
                return;
            }
            Text.Font = GameFont.Small;
            UiPresetDialog.DrawFrame(inRect, Title(), null, out Rect content);
            UiRows rows = new UiRows(content, UiSpacing.ControlHeight,
                PresetDialogMetrics.Gap);
            Rect mapRow = rows.Next(UiSpacing.CompactRowHeight);
            WorkPanel.DrawRowText(mapRow, MapLine());
            Rect warningRow = rows.Next(WarningHeight);
            DrawWrappedMessage(warningRow, WarningText());
            Rect zoneRow = rows.Next();
            DrawZoneChoice(zoneRow);
            Rect buttonsRow = rows.Next();
            float[] buttonWidths = PresetDialogMetrics.SideBySideWidths(
                buttonsRow.width, 2, PresetDialogMetrics.Gap);
            Rect assignRect = new Rect(buttonsRow.x, buttonsRow.y, buttonWidths[0],
                buttonsRow.height);
            Rect unlinkRect = new Rect(assignRect.xMax + PresetDialogMetrics.Gap,
                buttonsRow.y, buttonWidths[1], buttonsRow.height);
            if (UiButtonBar.ButtonEllipsis(assignRect, AssignLabel(), true,
                AssignTip()))
            {
                Apply(false);
                return;
            }
            if (UiButtonBar.ButtonEllipsis(unlinkRect, UnlinkLabel(), true,
                UnlinkTip()))
            {
                Apply(true);
            }
        }

        private void DrawZoneChoice(Rect row)
        {
            string label = ZoneLabel();
            float labelWidth = UiSpacing.FitLabelWidth(Text.CalcSize(label).x,
                Mathf.Max(0f, row.width * 0.35f));
            WorkPanel.DrawRowText(new Rect(row.x, row.y, labelWidth, row.height), label);
            Rect buttonRect = new Rect(row.x + labelWidth + UiSpacing.Pad, row.y,
                Mathf.Max(0f, row.width - labelWidth - UiSpacing.Pad), row.height);
            string zoneName = selectedArea != null
                && !string.IsNullOrEmpty(selectedArea.Label)
                ? selectedArea.Label
                : OrderedWorkText.T("OrderedWork.Common.Unrestricted", "Unrestricted");
            if (UiButtonBar.ButtonEllipsis(buttonRect, zoneName, true,
                OrderedWorkText.T("OrderedWork.Zone.Manager.ApplyAllNormalZoneTip",
                    "Click to choose an area of this map, including Unrestricted (none).")))
            {
                Find.WindowStack.Add(new Dialog_ZonePicker(map,
                    OrderedWorkText.T("OrderedWork.Zone.Manager.ApplyAllNormalPickerTitle",
                        "Choose area for all colonists"),
                    delegate(Area? picked)
                    {
                        selectedArea = picked;
                    }));
            }
        }

        private void Apply(bool unlinkOnly)
        {
            Action<Area?, bool> callback = onApply;
            Area? area = selectedArea;
            Close();
            callback?.Invoke(area, unlinkOnly);
        }

        private static void DrawWrappedMessage(Rect row, string message)
        {
            if (string.IsNullOrEmpty(message))
            {
                return;
            }
            TooltipHandler.TipRegion(row, message);
            bool previousWrap = Text.WordWrap;
            Text.WordWrap = true;
            try
            {
                Widgets.Label(UiInset.All(row, UiSpacing.Pad), message);
            }
            finally
            {
                Text.WordWrap = previousWrap;
            }
        }

        private string MapLine()
        {
            return string.Format(OrderedWorkText.T(
                "OrderedWork.Zone.Manager.ApplyAllNormalMap", "Map: {0}"),
                map.ToString());
        }

        private string WarningText()
        {
            return mode == NormalZoneApplyAllMode.SharedLinked
                ? OrderedWorkText.T("OrderedWork.Zone.Manager.ApplyAllNormalLinkedWarning",
                    "Warning: this map is linked to the shared config. \"Assign all\" changes the shared normal zone of every colonist, so every linked map follows. Use \"Unlink & assign all\" to create a per-map override only here.")
                : OrderedWorkText.T("OrderedWork.Zone.Manager.ApplyAllNormalUnlinkedWarning",
                    "This map is unlinked (unique): assigning only changes this map's per-pawn normal-zone overrides; linked maps stay unchanged.");
        }

        private static string AssignLabel()
        {
            return OrderedWorkText.T("OrderedWork.Zone.Manager.ApplyAllNormalAssign",
                "Assign all");
        }

        private string AssignTip()
        {
            return mode == NormalZoneApplyAllMode.SharedLinked
                ? OrderedWorkText.T("OrderedWork.Zone.Manager.ApplyAllNormalAssignSharedTip",
                    "Shared scope: assigns this area to every colonist of this map and changes the shared normal zone, so every linked map follows.")
                : OrderedWorkText.T("OrderedWork.Zone.Manager.ApplyAllNormalAssignMapTip",
                    "This map only: writes per-pawn per-map overrides on this map; linked maps keep their shared normal zone.");
        }

        private static string UnlinkLabel()
        {
            return OrderedWorkText.T("OrderedWork.Zone.Manager.ApplyAllNormalUnlink",
                "Unlink & assign all");
        }

        private string UnlinkTip()
        {
            return mode == NormalZoneApplyAllMode.SharedLinked
                ? OrderedWorkText.T("OrderedWork.Zone.Manager.ApplyAllNormalUnlinkTip",
                    "Unlinks this map and creates per-pawn per-map normal-zone overrides on this map only; linked maps keep their shared normal zone unchanged.")
                : OrderedWorkText.T("OrderedWork.Zone.Manager.ApplyAllNormalUnlinkUnlinkedTip",
                    "This map is already unlinked: this only writes overrides on this map; linked maps stay unchanged.");
        }

        private static string ZoneLabel()
        {
            return OrderedWorkText.T("OrderedWork.Zone.Manager.ApplyAllNormalZoneLabel",
                "Area:");
        }

        private static string Title()
        {
            return OrderedWorkText.T("OrderedWork.Zone.Manager.ApplyAllNormalTitle",
                "Assign Area to All Colonists");
        }
    }

    /// <summary>
    /// Modal safe-delete confirmation: lists affected pawns and lets the player pick
    /// Unrestricted or another zone as the reassignment target before removing the area.
    /// </summary>
    internal sealed class Dialog_ZoneDeleteConfirm : Window
    {
        private readonly Map? map;
        private readonly Area? area;
        private readonly string label;
        private readonly List<string> affectedPawns;
        private readonly Action<Area?> onConfirm;
        private readonly object listScrollOwner = new object();
        private Area? replacement;
        private Vector2 listScroll;
        private bool initialSizeComputed;
        private Vector2 computedInitialSize;

        public Dialog_ZoneDeleteConfirm(Map? map, Area? area, string label,
            List<string>? affectedPawns, Action<Area?> onConfirm)
        {
            this.map = map;
            this.area = area;
            this.label = label ?? "";
            this.affectedPawns = affectedPawns ?? new List<string>();
            this.onConfirm = onConfirm;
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
                    string title = OrderedWorkText.T("OrderedWork.Zone.DeleteTitle", "Delete zone");
                    string message = string.Format(
                        OrderedWorkText.T("OrderedWork.Zone.DeleteConfirm", "Delete zone \"{0}\"?"),
                        label);
                    float maxText = Math.Max(
                        UiPresetDialog.MeasureTextWidth(title, GameFont.Medium),
                        UiPresetDialog.MeasureTextWidth(message));
                    float rowHeight = 22f;
                    float rowGap = UiSpacing.Pad;
                    float listHeight = affectedPawns.Count > 0
                        ? Mathf.Min(160f, affectedPawns.Count * rowHeight
                            + (affectedPawns.Count - 1) * rowGap)
                        : UiSpacing.CompactRowHeight;
                    float contentHeight = PresetDialogMetrics.MessageRowHeight
                        + PresetDialogMetrics.Gap + UiSpacing.CompactRowHeight
                        + PresetDialogMetrics.Gap + listHeight
                        + PresetDialogMetrics.Gap + (area != null ? UiSpacing.ControlHeight
                            + PresetDialogMetrics.Gap : 0f)
                        + PresetDialogMetrics.ActionRowHeight;
                    PresetDialogSize size = PresetDialogMetrics.PromptWindowSize(maxText,
                        contentHeight, StandardMargin, Verse.UI.screenWidth);
                    computedInitialSize = new Vector2(size.Width, size.Height);
                }
                return computedInitialSize;
            }
        }

        public override void DoWindowContents(Rect inRect)
        {
            if (UiPresetDialog.TryConsumeConfirm())
            {
                Confirm();
                return;
            }
            Text.Font = GameFont.Small;
            string title = OrderedWorkText.T("OrderedWork.Zone.DeleteTitle", "Delete zone");
            string message = string.Format(
                OrderedWorkText.T("OrderedWork.Zone.DeleteConfirm", "Delete zone \"{0}\"?"),
                label);
            UiPresetDialog.DrawFrame(inRect, title, null, out Rect content);
            Rect messageRow = new Rect(content.x, content.y, content.width,
                PresetDialogMetrics.MessageRowHeight);
            UiPresetDialog.DrawMessage(messageRow, message);
            Rect headingRow = new Rect(content.x, messageRow.yMax + PresetDialogMetrics.Gap,
                content.width, UiSpacing.CompactRowHeight);
            string heading = string.Format(
                OrderedWorkText.T("OrderedWork.Zone.AffectedPawns", "Affected pawns ({0})"),
                affectedPawns.Count);
            WorkPanel.DrawRowText(headingRow, heading);
            Rect buttonsRow = new Rect(content.x,
                content.yMax - PresetDialogMetrics.ActionRowHeight, content.width,
                PresetDialogMetrics.ActionRowHeight);
            Rect reassignRow = new Rect(content.x,
                buttonsRow.y - PresetDialogMetrics.Gap - UiSpacing.ControlHeight,
                content.width, UiSpacing.ControlHeight);
            float listBottom = area != null
                ? reassignRow.y - UiSpacing.Pad
                : buttonsRow.y - UiSpacing.Pad;
            Rect listRect = new Rect(content.x, headingRow.yMax + UiSpacing.Pad, content.width,
                Mathf.Max(0f, listBottom - headingRow.yMax - UiSpacing.Pad));
            DrawAffectedPawns(listRect);
            if (area != null)
            {
                DrawReassignRow(reassignRow);
            }
            int clicked = UiPresetDialog.DrawActionRow(buttonsRow, new[]
            {
                UiPresetDialog.Button(
                    OrderedWorkText.T("OrderedWork.Common.Cancel", "Cancel"),
                    null, true, null, PresetDialogMetrics.FooterButtonWidth),
                UiPresetDialog.Button(
                    OrderedWorkText.T("OrderedWork.Common.Delete", "Delete"),
                    null, true, UiColors.ConfirmDanger, PresetDialogMetrics.FooterButtonWidth)
            });
            if (clicked == 0)
            {
                Close();
            }
            else if (clicked == 1)
            {
                Confirm();
            }
        }

        private void DrawAffectedPawns(Rect listRect)
        {
            if (affectedPawns.Count == 0)
            {
                UiPresetDialog.DrawMessage(new Rect(listRect.x, listRect.y, listRect.width,
                        UiSpacing.CompactRowHeight),
                    OrderedWorkText.T("OrderedWork.Zone.NoAffectedPawns",
                        "No pawns are using this zone."), true);
                return;
            }
            float rowHeight = 22f;
            float gap = UiSpacing.Pad;
            float contentHeight = affectedPawns.Count * rowHeight
                + (affectedPawns.Count - 1) * gap;
            UiScrollPane.Draw(listRect, ref listScroll, contentHeight, listScrollOwner,
                delegate(Rect view)
                {
                    for (int i = 0; i < affectedPawns.Count; i++)
                    {
                        Rect row = new Rect(0f, i * (rowHeight + gap), view.width, rowHeight);
                        Widgets.DrawBoxSolid(row, UiColors.Card);
                        UiBorder.Draw(row);
                        WorkPanel.DrawRowText(UiInset.All(row, UiSpacing.RowPadding),
                            affectedPawns[i]);
                    }
                });
        }

        private void DrawReassignRow(Rect row)
        {
            string labelText = OrderedWorkText.T("OrderedWork.Zone.ReassignTo", "Reassign to:");
            float labelWidth = UiSpacing.FitLabelWidth(Text.CalcSize(labelText).x,
                Mathf.Max(0f, row.width * 0.5f));
            Rect labelRect = new Rect(row.x, row.y, labelWidth, row.height);
            WorkPanel.DrawRowText(labelRect, labelText);
            Rect buttonRect = new Rect(labelRect.xMax + UiSpacing.Pad, row.y,
                Mathf.Max(0f, row.width - labelWidth - UiSpacing.Pad), row.height);
            bool canReassign = ZonePolicyRules.CanReassignOnDelete(affectedPawns.Count);
            string targetLabel = replacement == null
                ? OrderedWorkText.T("OrderedWork.Common.Unrestricted", "Unrestricted")
                : (replacement.Label ?? "");
            string tip = canReassign
                ? OrderedWorkText.T("OrderedWork.Zone.ReassignTip",
                    "Pawns using this zone are reassigned to this target before the zone is deleted.")
                : OrderedWorkText.T("OrderedWork.Zone.ReassignDisabledTip",
                    "No pawns use this zone, so reassignment is not needed.");
            if (UiButtonBar.ButtonEllipsis(buttonRect, targetLabel, canReassign, tip))
            {
                ShowReassignMenu();
            }
        }

        private void ShowReassignMenu()
        {
            List<FloatMenuOption> options = new List<FloatMenuOption>();
            options.Add(new FloatMenuOption(
                OrderedWorkText.T("OrderedWork.Common.Unrestricted", "Unrestricted"),
                delegate
                {
                    replacement = null;
                }));
            foreach (Area candidate in ZoneAssignmentService.AssignableAreas(map))
            {
                if (candidate == null || candidate == area)
                {
                    continue;
                }
                Area captured = candidate;
                options.Add(new FloatMenuOption(captured.Label ?? "", delegate
                {
                    replacement = captured;
                }));
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private void Confirm()
        {
            onConfirm?.Invoke(replacement);
            Close();
        }
    }
}
