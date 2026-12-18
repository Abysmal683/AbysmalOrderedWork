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
    /// Global zone manager: manages the global ZoneDefinition store and the
    /// matching allowed area on the selected map. Selecting a row never assigns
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
        private const float SafeZoneAddHeight = ZoneManagerMetrics.SafeZoneAddHeight;
        private const float SafeZoneRowButtonWidth = ZoneManagerMetrics.SafeZoneRowButtonWidth;

        private Map? selectedMap;
        private string search = "";
        private string? selectedKey;
        private string? inlineRenameKey;
        private string inlineRenameText = "";
        private Vector2 listScroll;
        private readonly object listScrollOwner = new object();
        private readonly UiDragState safeZoneDrag = new UiDragState("safe-zone");
        private bool minimized;
        private Rect minimizedRestoreRect;
        private Designator? minimizedDesignator;
        private string minimizedLabel = "";
        private bool resizerConfigured;
        private Vector2 lastWindowSize;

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

        public override void OnCancelKeyPressed()
        {
            if (minimized)
            {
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
            EnforceMinimumWindowSize();
            Text.Font = GameFont.Small;
            string title = T("OrderedWork.Zone.Manager.Title", "Zone Manager");
            UiPresetDialog.DrawFrame(inRect, title, null, out Rect content);

            List<ZoneDefinition> definitions = ZoneDefinitionStore.LoadCached();
            UiRows rows = new UiRows(content, UiSpacing.ControlHeight, RowGap);

            Rect mapRow = rows.Next();
            string mapLabel = T("OrderedWork.Common.Map", "Map");
            float mapLabelWidth = UiSpacing.FitLabelWidth(Text.CalcSize(mapLabel).x,
                Mathf.Max(0f, mapRow.width * 0.35f));
            WorkPanel.DrawRowText(new Rect(mapRow.x, mapRow.y, mapLabelWidth, mapRow.height),
                mapLabel);
            Rect mapButton = new Rect(mapRow.x + mapLabelWidth + UiSpacing.Pad, mapRow.y,
                Mathf.Max(0f, mapRow.width - mapLabelWidth - UiSpacing.Pad), mapRow.height);
            if (UiButtonBar.ButtonEllipsis(mapButton, MapLabel(selectedMap),
                Find.Maps != null && Find.Maps.Count > 0,
                T("OrderedWork.Zone.SelectMapTip", "Choose the map whose zones you want to manage.")))
            {
                ShowMapMenu();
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
            bool canCreate = CanCreate(search, selectedMap, definitions);
            string createTip = canCreate
                ? T("OrderedWork.Zone.NewTip", "Create a new allowed zone on this map.")
                : CreateDisabledTip(search, selectedMap, definitions);
            if (UiButtonBar.ButtonEllipsis(newRect, newLabel, canCreate, createTip))
            {
                CreateZone();
                definitions = ZoneDefinitionStore.LoadCached();
            }

            if (!string.IsNullOrEmpty(inlineRenameKey)
                && ZonePolicyRules.FindDefinition(definitions, inlineRenameKey) == null)
            {
                inlineRenameKey = null;
            }
            List<ZoneAreaInfo> areas = ZoneAssignmentService.DescribeMapAreas(selectedMap);
            List<ZoneListEntry> entries = ZonePolicyRules.MergeZoneList(definitions, areas);
            if (!string.IsNullOrEmpty(selectedKey)
                && ZonePolicyRules.FindListEntry(entries, selectedKey) == null)
            {
                selectedKey = null;
            }
            ZoneListEntry? selected = ZonePolicyRules.FindListEntry(entries, selectedKey);
            ZoneDefinition? selectedDefinition = selected != null && selected.HasDefinition
                ? ZonePolicyRules.FindDefinition(definitions, selected.Key)
                : null;
            Area? selectedArea = ZoneAssignmentService.ResolveEntryArea(selectedMap, selected);

            float actionsHeight = ZoneManagerMetrics.ActionsHeight(content.width);
            Rect actionsRect = new Rect(content.x, content.yMax - actionsHeight, content.width,
                actionsHeight);
            List<SafeZoneEntry> safeZoneEntries = SafeZoneStore.CopyEntriesForMap(
                SafeZoneService.MapNameFor(selectedMap));
            float safeZoneHeight = ZoneManagerMetrics.SafeZoneSectionHeightFor(
                safeZoneEntries.Count);
            Rect safeZoneRect = new Rect(content.x,
                actionsRect.y - RowGap - safeZoneHeight, content.width, safeZoneHeight);
            Rect listRect = new Rect(content.x, searchRow.yMax + RowGap, content.width,
                Mathf.Max(0f, safeZoneRect.y - RowGap - searchRow.yMax - RowGap));
            DrawZoneList(listRect, entries, definitions, selectedMap, selected);
            DrawSafeZoneSection(safeZoneRect, definitions, safeZoneEntries, selectedMap);
            DrawActionButtons(actionsRect, selected, selectedDefinition, selectedArea);
        }

        private void DrawZoneList(Rect listRect, List<ZoneListEntry> entries,
            List<ZoneDefinition> definitions, Map? map, ZoneListEntry? selected)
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
                            definitions.Count == 0 && entries.Count == 0
                                ? T("OrderedWork.Zone.Manager.Empty",
                                    "No zones yet. Type a name and press New.")
                                : T("OrderedWork.Common.NoMatches", "No matches"));
                        return;
                    }
                    for (int i = 0; i < filtered.Count; i++)
                    {
                        Rect row = new Rect(0f, i * (RowHeight + RowGap), view.width, RowHeight);
                        DrawZoneRow(row, filtered[i], definitions, map, usages, selected);
                    }
                });
        }

        private void DrawZoneRow(Rect row, ZoneListEntry entry,
            List<ZoneDefinition> definitions, Map? map, List<ZonePawnUsage> usages,
            ZoneListEntry? selectedEntry)
        {
            bool selected = selectedEntry != null
                && string.Equals(selectedEntry.Key, entry.Key, StringComparison.OrdinalIgnoreCase);
            bool hovered = Mouse.IsOver(row) || row.Contains(Event.current.mousePosition);
            bool hasArea = entry.HasArea;
            Widgets.DrawBoxSolid(row, UiColors.Card);
            UiBorder.Draw(row, UiBorderStyle.Standard, selected, hovered,
                hasArea ? (Color?)null : UiColors.ConfirmDanger);

            Rect swatch = new Rect(row.x + UiSpacing.RowPadding,
                row.y + Mathf.Max(0f, (row.height - SwatchSize) * 0.5f), SwatchSize, SwatchSize);
            Widgets.DrawBoxSolid(swatch, ZoneColorUi.FromHex(entry.ColorHex));
            UiBorder.Draw(swatch);
            bool canChangeColor = entry.HasDefinition || entry.AreaIsAllowed;
            if (canChangeColor && Widgets.ButtonInvisible(swatch))
            {
                OpenColorPicker(entry);
                return;
            }

            Rect inner = UiInset.All(row, UiSpacing.RowPadding);
            float left = swatch.xMax + UiSpacing.Pad;
            bool renaming = entry.HasDefinition && !string.IsNullOrEmpty(inlineRenameKey)
                && string.Equals(inlineRenameKey, entry.Key, StringComparison.OrdinalIgnoreCase);
            if (renaming)
            {
                ZoneDefinition? definition = ZonePolicyRules.FindDefinition(definitions, entry.Key);
                if (definition == null)
                {
                    inlineRenameKey = null;
                }
                else
                {
                    DrawInlineRename(row, left, definition);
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
            if (hasArea)
            {
                tooltip += "\n" + string.Format(T("OrderedWork.Zone.Manager.AreaSizeTip",
                    "Area size on this map: {0} cell(s)"), entry.CellCount);
            }
            else
            {
                tooltip += "\n" + T("OrderedWork.Zone.Manager.MissingArea",
                    "No area exists on this map for this zone.");
            }
            if (canChangeColor)
            {
                tooltip += "\n" + T("OrderedWork.Zone.Manager.ColorSwatchTip",
                    "Click the color swatch to choose a color.");
            }
            tooltip += "\n" + T("OrderedWork.Zone.Manager.SelectTip",
                "Click a zone to select it; selecting never assigns it to a pawn.");
            TooltipHandler.TipRegion(row, tooltip);
            if (Widgets.ButtonInvisible(row))
            {
                selectedKey = entry.Key;
                inlineRenameKey = null;
            }
        }

        private void DrawInlineRename(Rect row, float textLeft, ZoneDefinition definition)
        {
            if (Event.current.type == EventType.KeyDown)
            {
                if (Event.current.keyCode == KeyCode.Return
                    || Event.current.keyCode == KeyCode.KeypadEnter)
                {
                    CommitInlineRename(definition);
                    Event.current.Use();
                    return;
                }
                if (Event.current.keyCode == KeyCode.Escape)
                {
                    inlineRenameKey = null;
                    Event.current.Use();
                    return;
                }
            }
            float fieldHeight = Mathf.Min(UiSpacing.ControlHeight,
                Mathf.Max(0f, row.height - UiSpacing.Pad));
            float fieldY = row.y + Mathf.Max(0f, (row.height - fieldHeight) * 0.5f);
            float cancelX = row.xMax - InlineButtonWidth - UiSpacing.RowPadding;
            Rect cancelRect = new Rect(cancelX, fieldY, InlineButtonWidth, fieldHeight);
            Rect saveRect = new Rect(cancelX - UiSpacing.Pad - InlineButtonWidth, fieldY,
                InlineButtonWidth, fieldHeight);
            Rect fieldRect = new Rect(textLeft, fieldY,
                Mathf.Max(0f, saveRect.x - UiSpacing.Pad - textLeft), fieldHeight);
            inlineRenameText = Widgets.TextField(fieldRect, inlineRenameText);
            if (UiButtonBar.ButtonEllipsis(saveRect,
                T("OrderedWork.Common.Save", "Save"), true, null))
            {
                CommitInlineRename(definition);
                return;
            }
            if (UiButtonBar.ButtonEllipsis(cancelRect,
                T("OrderedWork.Common.Cancel", "Cancel"), true, null))
            {
                inlineRenameKey = null;
            }
        }

        private void DrawActionButtons(Rect row, ZoneListEntry? selected,
            ZoneDefinition? definition, Area? area)
        {
            Rect[] slots = BuildActionSlots(row);
            bool hasSelection = selected != null;
            bool hasDefinition = definition != null;
            string renameLabel = T("OrderedWork.Zone.Rename", "Rename");
            string colorLabel = T("OrderedWork.Zone.Manager.Color", "Color");
            string deleteLabel = T("OrderedWork.Common.Delete", "Delete");
            if (UiButtonBar.ButtonEllipsis(slots[0], renameLabel, hasDefinition,
                hasDefinition
                    ? T("OrderedWork.Zone.RenameTip", "Rename the selected zone.")
                    : hasSelection
                        ? T("OrderedWork.Zone.Manager.AreaActionUnavailableTip",
                            "This action is not available for the selected zone.")
                        : T("OrderedWork.Zone.Manager.SelectZoneTip", "Select a zone first.")))
            {
                inlineRenameKey = definition?.Key;
                inlineRenameText = definition?.Label ?? "";
                GUI.FocusControl(null);
            }

            bool canChangeColor = selected != null
                && (selected.HasDefinition || selected.AreaIsAllowed);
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

            bool canDelete = hasDefinition
                && (area is Area_Allowed
                    || !ZoneAssignmentService.IsZoneDefinitionUsedOnAnyMap(definition));
            if (UiButtonBar.ButtonEllipsis(slots[2], deleteLabel, canDelete,
                canDelete
                    ? T("OrderedWork.Zone.DeleteTip",
                        "Delete the selected zone after reassigning affected pawns.")
                    : T("OrderedWork.Zone.OnlyAllowedTip",
                        "Only zones with a global definition can be deleted here."),
                canDelete ? UiColors.ConfirmDanger : (Color?)null))
            {
                OpenDeleteDialog(definition, area);
            }

            Map? map = selectedMap;
            bool onCurrentMap = map != null && map == Find.CurrentMap;
            bool canUseArea = area is Area_Allowed && onCurrentMap;
            string disabledTip = DisabledAreaActionTip(selected, area, onCurrentMap);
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
                        "Invert this allowed area and refresh its data. Vanilla has no invert designator, so the area is inverted directly.")
                    : disabledTip))
            {
                if (area == null || !ZoneAssignmentService.TryInvertArea(area))
                {
                    ShowTransientWarning(disabledTip);
                }
            }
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
            bool onCurrentMap = selectedMap != null && selectedMap == Find.CurrentMap;
            if (area != null && ZoneAssignmentService.TryActivateAreaDesignator(area, expand,
                    out Designator? designator))
            {
                BeginMinimize(selected, designator);
                return;
            }
            ShowTransientWarning(DisabledAreaActionTip(selected, area, onCurrentMap));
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

        private static string DisabledAreaActionTip(ZoneListEntry? selected, Area? area,
            bool onCurrentMap)
        {
            if (selected == null)
            {
                return T("OrderedWork.Zone.Manager.SelectZoneTip", "Select a zone first.");
            }
            if (!selected.HasArea || area == null)
            {
                return T("OrderedWork.Zone.Manager.MissingArea",
                    "No area exists on this map for this zone.");
            }
            if (!(area is Area_Allowed))
            {
                return T("OrderedWork.Zone.Manager.AreaActionUnavailableTip",
                    "This action is not available for the selected zone.");
            }
            if (!onCurrentMap)
            {
                return T("OrderedWork.Zone.Manager.NotCurrentMapTip",
                    "Switch to this map before using expand, reduce or invert.");
            }
            return T("OrderedWork.Zone.Manager.AreaActionUnavailableTip",
                "This action is not available for the selected zone.");
        }

        private void OpenColorPicker(ZoneListEntry entry)
        {
            List<ZoneDefinition> definitions = ZoneDefinitionStore.LoadCached();
            ZoneDefinition? definition = entry.HasDefinition
                ? ZonePolicyRules.FindDefinition(definitions, entry.Key)
                : null;
            Area? area = definition == null
                ? ZoneAssignmentService.ResolveEntryArea(selectedMap, entry)
                : null;
            Color initial = ZoneColorUi.FromHex(entry.ColorHex);
            Find.WindowStack.Add(new Dialog_ZoneColorPicker(initial, delegate(Color color)
            {
                string hex = ZoneColorUi.ToHex(color);
                if (definition != null)
                {
                    if (ZoneAssignmentService.SetZoneColor(definition, hex))
                    {
                        selectedKey = definition.Key;
                    }
                    return;
                }
                if (ZoneAssignmentService.SetAreaColor(area, hex))
                {
                    selectedKey = entry.Key;
                }
            }));
        }

        private void CreateZone()
        {
            string label = (search ?? "").Trim();
            if (!ZoneAssignmentService.TryCreateZoneDefinition(selectedMap, label,
                out ZoneDefinition? created, out ZoneCreateFailure failure))
            {
                ShowTransientWarning(CreateFailureText(failure));
                return;
            }
            if (created != null)
            {
                selectedKey = created.Key;
                inlineRenameKey = null;
            }
        }

        private void CommitInlineRename(ZoneDefinition? definition)
        {
            string? key = inlineRenameKey;
            inlineRenameKey = null;
            if (definition == null || string.IsNullOrEmpty(key))
            {
                return;
            }
            string newLabel = (inlineRenameText ?? "").Trim();
            if (string.Equals(newLabel, definition.Label ?? "", StringComparison.Ordinal))
            {
                return;
            }
            if (!ZoneAssignmentService.RenameZoneDefinition(definition, newLabel, selectedMap,
                out ZoneRenameFailure failure))
            {
                ShowTransientWarning(RenameFailureText(failure));
                inlineRenameKey = definition.Key;
                inlineRenameText = newLabel;
                return;
            }
            selectedKey = definition.Key;
        }

        private void OpenDeleteDialog(ZoneDefinition? definition, Area? area)
        {
            if (definition == null)
            {
                return;
            }
            Map? map = selectedMap;
            List<string> affected = map != null && area != null
                ? ZoneAssignmentService.AffectedPawnLabels(map, area)
                : new List<string>();
            string label = definition.Label ?? "";
            string key = definition.Key;
            Find.WindowStack.Add(new Dialog_ZoneDeleteConfirm(map, area, label, affected,
                delegate(Area? replacement)
                {
                    if (map != null && area != null)
                    {
                        ZoneAssignmentService.DeleteAreaSafe(map, area, replacement);
                    }
                    ZoneDefinition? current = ZonePolicyRules.FindDefinition(
                        ZoneDefinitionStore.LoadCached(), key);
                    if (current != null
                        && !ZoneAssignmentService.IsZoneDefinitionUsedOnAnyMap(current))
                    {
                        ZoneDefinitionStore.Delete(current.Key);
                    }
                    if (string.Equals(selectedKey, key, StringComparison.OrdinalIgnoreCase))
                    {
                        selectedKey = null;
                    }
                    inlineRenameKey = null;
                }));
        }

        private void DrawSafeZoneSection(Rect rect, List<ZoneDefinition> definitions,
            List<SafeZoneEntry> entries, Map? map)
        {
            if (rect.height <= 0f)
            {
                return;
            }
            Widgets.DrawBoxSolid(rect, UiColors.PanelBody);
            UiBorder.Draw(rect);
            Rect inner = UiInset.All(rect, UiSpacing.Pad);
            Rect header = new Rect(inner.x, inner.y, inner.width, SafeZoneHeaderHeight);
            string mapName = SafeZoneService.MapNameFor(map);
            string displayMap = mapName.Length > 0 ? mapName : "—";
            string title = string.Format(
                T("OrderedWork.Zone.Manager.SafeZonesForMap", "Safe zones — {0}"),
                displayMap);
            WorkPanel.DrawBoldRowText(header, title);
            if (Mouse.IsOver(header))
            {
                TooltipHandler.TipRegion(header,
                    T("OrderedWork.Zone.Manager.SafeZonesTip",
                        "Safe-zone order stored per map name (up to 5). When the current zone becomes unsafe, undrafted free colonists move to the best safe zone. Ties keep this order.")
                    + "\n"
                    + string.Format(T("OrderedWork.Zone.Manager.SafeZoneStoredTip",
                        "Stored under map name \"{0}\"; other map names keep their own list."),
                        displayMap));
            }
            float rowsTop = header.yMax + UiSpacing.Micro;
            for (int i = 0; i < entries.Count; i++)
            {
                Rect row = new Rect(inner.x,
                    rowsTop + i * (SafeZoneRowHeight + SafeZoneRowGap), inner.width,
                    SafeZoneRowHeight);
                DrawSafeZoneRow(row, entries, i, definitions, map);
            }
            HandleSafeZoneDrag(entries, rowsTop);
            Rect addRect = new Rect(inner.x,
                rowsTop + entries.Count * (SafeZoneRowHeight + SafeZoneRowGap)
                    + UiSpacing.Micro, inner.width, SafeZoneAddHeight);
            bool hasAvailableDefinition = HasAvailableDefinition(entries, definitions);
            bool canAdd = mapName.Length > 0
                && entries.Count < SafeZoneRules.MaxZones && hasAvailableDefinition;
            string addLabel = T("OrderedWork.Zone.Manager.SafeZoneAdd", "Add") + " ("
                + entries.Count + "/" + SafeZoneRules.MaxZones + ")";
            string addTip = mapName.Length == 0
                ? T("OrderedWork.Zone.Manager.NoMapTip", "No map is available.")
                : entries.Count >= SafeZoneRules.MaxZones
                    ? T("OrderedWork.Zone.Manager.SafeZoneMax",
                        "Safe-zone list is full (5 zones).")
                    : definitions.Count == 0
                        ? T("OrderedWork.Zone.Manager.SafeZoneNoDefinitions",
                            "Create a zone first.")
                        : !hasAvailableDefinition
                            ? T("OrderedWork.Zone.Manager.SafeZoneAllAdded",
                                "Every zone is already in the safe-zone list.")
                            : T("OrderedWork.Zone.Manager.SafeZoneAddTip",
                                "Add a zone to the global safe-zone list.");
            if (UiButtonBar.ButtonEllipsis(addRect, addLabel, canAdd, addTip))
            {
                ShowAddSafeZoneMenu(entries, definitions);
            }
        }

        private void DrawSafeZoneRow(Rect row, List<SafeZoneEntry> entries, int index,
            List<ZoneDefinition> definitions, Map? map)
        {
            SafeZoneEntry entry = entries[index];
            ZoneDefinition? definition = ZonePolicyRules.FindDefinition(definitions, entry.Key);
            Area? area = definition != null
                ? ZoneAssignmentService.ResolveZoneArea(map, definition)
                : null;
            SafeZoneEntryState state = SafeZoneRules.ResolveEntryState(definition != null,
                area != null, area != null ? area.TrueCount : 0);
            string label = definition != null
                ? (definition.Label ?? entry.Key)
                : string.Format(T("OrderedWork.Zone.Manager.SafeZoneMissing",
                    "Missing zone ({0})"), entry.Key);
            bool hovered = Mouse.IsOver(row) || row.Contains(Event.current.mousePosition);
            Color stateColor = state == SafeZoneEntryState.Ok
                ? UiColors.SafeZoneOk
                : UiColors.SafeZoneInvalid;
            Widgets.DrawBoxSolid(row, UiColors.Card);
            if (hovered)
            {
                Widgets.DrawHighlight(row);
            }
            UiBorderStyle style = new UiBorderStyle
            {
                Default = stateColor,
                Hover = stateColor,
                Selected = stateColor
            };
            UiBorder.Draw(row, style, false, hovered, stateColor);
            if (hovered)
            {
                TooltipHandler.TipRegion(row, SafeZoneRowTooltip(entry, label, state,
                    area != null ? area.TrueCount : 0, map));
            }

            float controlsWidth = SafeZoneRowButtonWidth * 2f + UiSpacing.Micro;
            float availableLabelWidth = Mathf.Max(UiSpacing.CompactRowHeight,
                row.width - UiSpacing.RowPadding - controlsWidth - UiSpacing.Micro * 2f);
            float naturalLabelWidth = Text.CalcSize(label).x + 2f;
            float labelWidth = Mathf.Clamp(naturalLabelWidth, UiSpacing.CompactRowHeight,
                availableLabelWidth);
            float contentX = row.x + UiSpacing.RowPadding;
            Rect labelRect = new Rect(contentX, row.y, labelWidth, row.height);
            WorkPanel.DrawRowText(labelRect, label);
            Rect pickerRect = new Rect(labelRect.xMax + UiSpacing.Micro, row.y,
                SafeZoneRowButtonWidth, row.height);
            Rect removeRect = new Rect(pickerRect.xMax + UiSpacing.Micro, row.y,
                SafeZoneRowButtonWidth, row.height);
            bool overRow = row.Contains(Event.current.mousePosition);
            bool overControls = pickerRect.Contains(Event.current.mousePosition)
                || removeRect.Contains(Event.current.mousePosition);
            if (!safeZoneDrag.IsAny && Event.current.type == EventType.MouseDown && overRow)
            {
                if (Event.current.button == 1)
                {
                    entries.RemoveAt(index);
                    SaveSafeZones(entries);
                    Event.current.Use();
                    return;
                }
                if (Event.current.button == 0 && !overControls)
                {
                    safeZoneDrag.Begin(index, entry.Key ?? index.ToString(),
                        Event.current.mousePosition);
                }
            }
            if (UiButtonBar.Button(pickerRect, "▾", true,
                T("OrderedWork.Zone.Manager.SafeZonePickerTip",
                    "Choose another zone for this entry.")))
            {
                ShowSafeZonePickerMenu(entries, index, definitions);
                return;
            }
            if (UiButtonBar.Button(removeRect, "×", true,
                T("OrderedWork.Zone.Manager.SafeZoneRemoveTip",
                    "Remove this safe zone from this map's list.")))
            {
                entries.RemoveAt(index);
                SaveSafeZones(entries);
            }
        }

        private string SafeZoneRowTooltip(SafeZoneEntry entry, string label,
            SafeZoneEntryState state, int cellCount, Map? map)
        {
            string mapName = SafeZoneService.MapNameFor(map);
            string displayMap = mapName.Length > 0 ? mapName : "—";
            string stateTip;
            switch (state)
            {
                case SafeZoneEntryState.MissingZone:
                    stateTip = string.Format(T(
                        "OrderedWork.Zone.Manager.SafeZoneStateMissingZone",
                        "Missing zone: stored key \"{0}\" has no definition."),
                        entry.Key ?? "");
                    break;
                case SafeZoneEntryState.MissingArea:
                    stateTip = string.Format(T(
                        "OrderedWork.Zone.Manager.SafeZoneStateMissingArea",
                        "No allowed area exists on this map for \"{0}\"."), label);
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
            return label
                + "\n" + string.Format(T("OrderedWork.Zone.Manager.SafeZoneKeyLine",
                    "Stored key: {0}"), entry.Key ?? "")
                + "\n" + string.Format(T("OrderedWork.Zone.Manager.SafeZoneStoredTip",
                    "Stored under map name \"{0}\"; other map names keep their own list."),
                    displayMap)
                + "\n" + stateTip
                + "\n" + T("OrderedWork.Zone.Manager.SafeZoneStateTip",
                    "Blue = resolved area exists and the list is OK. Red = missing zone, no area on this map, or no space.")
                + "\n" + T("OrderedWork.Zone.Manager.SafeZoneDragTip",
                    "Left-drag to reorder; right-click to remove.");
        }

        private void HandleSafeZoneDrag(List<SafeZoneEntry> entries, float rowsTop)
        {
            if (safeZoneDrag.CancelIfReleased())
            {
                return;
            }
            if (!safeZoneDrag.IsAny)
            {
                return;
            }
            Vector2 mouse = Event.current.mousePosition;
            if (Event.current.type == EventType.MouseDrag)
            {
                if (!safeZoneDrag.UpdateMoved(mouse, 4f))
                {
                    return;
                }
                int target = Mathf.FloorToInt((mouse.y - rowsTop)
                    / (SafeZoneRowHeight + SafeZoneRowGap));
                if (target < 0 || target >= entries.Count)
                {
                    safeZoneDrag.ClearTarget();
                }
                else
                {
                    SafeZoneEntry targetEntry = entries[target];
                    safeZoneDrag.Hover(new UiDragTarget(target,
                        targetEntry.Key ?? target.ToString(), false), mouse);
                }
                Event.current.Use();
            }
            else if (Event.current.type == EventType.MouseUp)
            {
                bool completed = safeZoneDrag.TryComplete(out UiDragResult result);
                if (completed)
                {
                    MoveSafeZoneEntryTo(entries, result.SourceIndex, result.TargetIndex);
                }
                safeZoneDrag.Cancel();
                Event.current.Use();
            }
        }

        private static bool HasAvailableDefinition(List<SafeZoneEntry> entries,
            List<ZoneDefinition> definitions)
        {
            for (int i = 0; i < definitions.Count; i++)
            {
                ZoneDefinition? definition = definitions[i];
                if (definition == null)
                {
                    continue;
                }
                bool present = false;
                for (int j = 0; j < entries.Count; j++)
                {
                    if (entries[j] != null && string.Equals(entries[j].Key,
                        definition.Key, StringComparison.OrdinalIgnoreCase))
                    {
                        present = true;
                        break;
                    }
                }
                if (!present)
                {
                    return true;
                }
            }
            return false;
        }

        private void ShowAddSafeZoneMenu(List<SafeZoneEntry> entries,
            List<ZoneDefinition> definitions)
        {
            List<FloatMenuOption> options = new List<FloatMenuOption>();
            foreach (ZoneDefinition? definition in definitions)
            {
                if (definition == null)
                {
                    continue;
                }
                bool present = false;
                for (int i = 0; i < entries.Count; i++)
                {
                    if (entries[i] != null && string.Equals(entries[i].Key,
                        definition.Key, StringComparison.OrdinalIgnoreCase))
                    {
                        present = true;
                        break;
                    }
                }
                if (present)
                {
                    continue;
                }
                ZoneDefinition captured = definition;
                options.Add(new FloatMenuOption(captured.Label ?? captured.Key,
                    delegate
                    {
                        entries.Add(new SafeZoneEntry
                        {
                            Key = captured.Key,
                            Enabled = true
                        });
                        SaveSafeZones(entries);
                    }));
            }
            if (options.Count == 0)
            {
                return;
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private void ShowSafeZonePickerMenu(List<SafeZoneEntry> entries, int index,
            List<ZoneDefinition> definitions)
        {
            if (index < 0 || index >= entries.Count)
            {
                return;
            }
            List<FloatMenuOption> options = new List<FloatMenuOption>();
            foreach (ZoneDefinition? definition in definitions)
            {
                if (definition == null)
                {
                    continue;
                }
                bool presentElsewhere = false;
                for (int i = 0; i < entries.Count; i++)
                {
                    if (i != index && entries[i] != null
                        && string.Equals(entries[i].Key, definition.Key,
                            StringComparison.OrdinalIgnoreCase))
                    {
                        presentElsewhere = true;
                        break;
                    }
                }
                if (presentElsewhere)
                {
                    continue;
                }
                ZoneDefinition captured = definition;
                options.Add(new FloatMenuOption(captured.Label ?? captured.Key,
                    delegate
                    {
                        entries[index].Key = captured.Key;
                        entries[index].Enabled = true;
                        SaveSafeZones(entries);
                    }));
            }
            if (options.Count == 0)
            {
                return;
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private void MoveSafeZoneEntryTo(List<SafeZoneEntry> entries, int source, int target)
        {
            if (source < 0 || source >= entries.Count || target < 0 || target >= entries.Count
                || source == target)
            {
                return;
            }
            SafeZoneEntry moved = entries[source];
            entries.RemoveAt(source);
            entries.Insert(Mathf.Clamp(target, 0, entries.Count), moved);
            SaveSafeZones(entries);
        }

        private void SaveSafeZones(List<SafeZoneEntry> entries)
        {
            safeZoneDrag.Cancel();
            string mapName = SafeZoneService.MapNameFor(selectedMap);
            if (mapName.Length > 0 && SafeZoneStore.SaveMapEntries(mapName, entries))
            {
                SafeZoneTriggers.Notify(SafeZoneTrigger.Manual, selectedMap);
                return;
            }
            ShowTransientWarning(T("OrderedWork.Zone.Manager.SafeZoneSaveFailed",
                "Could not save the safe-zone list."));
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
                        safeZoneDrag.Cancel();
                    }));
                }
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private static bool CanCreate(string search, Map? map, List<ZoneDefinition> definitions)
        {
            string trimmed = (search ?? "").Trim();
            if (map?.areaManager == null || trimmed.Length == 0)
            {
                return false;
            }
            if (!ZonePolicyRules.IsDefinitionLabelAvailable(definitions, trimmed, null))
            {
                return false;
            }
            if (!ZoneAssignmentService.IsAreaLabelAvailable(map, trimmed, null))
            {
                return false;
            }
            return map.areaManager.CanMakeNewAllowed();
        }

        private static string CreateDisabledTip(string search, Map? map,
            List<ZoneDefinition> definitions)
        {
            string trimmed = (search ?? "").Trim();
            if (map?.areaManager == null)
            {
                return T("OrderedWork.Zone.Manager.NoMapTip", "No map is available.");
            }
            if (trimmed.Length == 0)
            {
                return T("OrderedWork.Zone.Manager.TypeNameTip",
                    "Type a new zone name in the search box to enable New.");
            }
            if (!ZonePolicyRules.IsDefinitionLabelAvailable(definitions, trimmed, null)
                || !ZoneAssignmentService.IsAreaLabelAvailable(map, trimmed, null))
            {
                return T("OrderedWork.Zone.Manager.NameExistsTip",
                    "A zone or area with that name already exists.");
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
                case ZoneCreateFailure.AreaLabelConflict:
                    return T("OrderedWork.Zone.Manager.NameExistsTip",
                        "A zone or area with that name already exists.");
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
                case ZoneRenameFailure.AreaLabelConflict:
                    return T("OrderedWork.Zone.Manager.NameExistsTip",
                        "A zone or area with that name already exists.");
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
            string zoneKey = entry.HasDefinition ? entry.Key : "";
            if (entry.HasArea)
            {
                return ZoneTarget.ForArea(entry.AreaId, entry.AreaUniqueId,
                    entry.Label, zoneKey);
            }
            return ZoneTarget.ForArea(0, "", entry.Label, zoneKey);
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
            string targetLabel = replacement == null
                ? OrderedWorkText.T("OrderedWork.Common.Unrestricted", "Unrestricted")
                : (replacement.Label ?? "");
            if (UiButtonBar.ButtonEllipsis(buttonRect, targetLabel, true,
                OrderedWorkText.T("OrderedWork.Zone.ReassignTip",
                    "Pawns using this zone are reassigned to this target before the zone is deleted.")))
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
