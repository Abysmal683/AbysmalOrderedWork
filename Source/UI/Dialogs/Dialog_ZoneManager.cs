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

        private Map? selectedMap;
        private string search = "";
        private string? selectedKey;
        private string? inlineRenameKey;
        private string inlineRenameText = "";
        private Vector2 listScroll;
        private readonly object listScrollOwner = new object();
        private readonly UiDragState safeZoneDrag = new UiDragState("safe-zone");
        private List<SafeZoneEntry> safeZoneEntries = new List<SafeZoneEntry>();
        private string safeZoneMapKey = "";
        private int safeZoneStoreVersion = -1;
        private bool safeZoneLoaded;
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
            blockWindowDrag = safeZoneDrag.IsAny;
            previewArea = null;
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
            if (selectedArea != null)
            {
                previewArea = selectedArea;
            }

            float actionsHeight = ZoneManagerMetrics.ActionsHeight(content.width);
            Rect actionsRect = new Rect(content.x, content.yMax - actionsHeight, content.width,
                actionsHeight);
            List<SafeZoneEntry> mapSafeZones = EnsureSafeZoneEntries();
            float safeZoneHeight = ZoneManagerMetrics.SafeZoneSectionHeightFor(
                mapSafeZones.Count);
            Rect safeZoneRect = new Rect(content.x,
                actionsRect.y - RowGap - safeZoneHeight, content.width, safeZoneHeight);
            Rect listRect = new Rect(content.x, searchRow.yMax + RowGap, content.width,
                Mathf.Max(0f, safeZoneRect.y - RowGap - searchRow.yMax - RowGap));
            DrawZoneList(listRect, entries, definitions, selectedMap, selected, mapSafeZones);
            DrawSafeZoneSection(safeZoneRect, definitions, mapSafeZones, selectedMap);
            DrawActionButtons(actionsRect, selected, selectedDefinition, selectedArea);
            previewArea?.MarkForDraw();
            draggable = !blockWindowDrag;
        }

        private void DrawZoneList(Rect listRect, List<ZoneListEntry> entries,
            List<ZoneDefinition> definitions, Map? map, ZoneListEntry? selected,
            List<SafeZoneEntry> safeZones)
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
                        DrawZoneRow(row, filtered[i], definitions, map, usages, selected,
                            safeZones);
                    }
                });
        }

        private void DrawZoneRow(Rect row, ZoneListEntry entry,
            List<ZoneDefinition> definitions, Map? map, List<ZonePawnUsage> usages,
            ZoneListEntry? selectedEntry, List<SafeZoneEntry> safeZones)
        {
            bool selected = selectedEntry != null
                && string.Equals(selectedEntry.Key, entry.Key, StringComparison.OrdinalIgnoreCase);
            bool hovered = Mouse.IsOver(row) || row.Contains(Event.current.mousePosition);
            bool hasArea = entry.HasArea;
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
                    OpenZoneMenu(entry, definitions, map, safeZones);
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
            Widgets.DrawBoxSolid(swatch, ZoneColorUi.FromHex(entry.ColorHex));
            UiBorder.Draw(swatch);
            bool canChangeColor = hasArea && ZonePolicyRules.CanColorZone(entry.Kind);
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
            tooltip += "\n" + T("OrderedWork.Zone.Manager.RowActionsTip",
                "Right-click for zone actions; double-click toggles safe-zone membership.");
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
            string renameLabel = T("OrderedWork.Zone.Rename", "Rename");
            string colorLabel = T("OrderedWork.Zone.Manager.Color", "Color");
            string deleteLabel = T("OrderedWork.Common.Delete", "Delete");
            bool canRename = selected != null && selected.HasArea
                && ZonePolicyRules.CanRenameZone(selected.Kind);
            if (UiButtonBar.ButtonEllipsis(slots[0], renameLabel, canRename,
                canRename
                    ? T("OrderedWork.Zone.RenameTip", "Rename the selected zone.")
                    : hasSelection
                        ? T("OrderedWork.Zone.Manager.AreaActionUnavailableTip",
                            "This action is not available for the selected zone.")
                        : T("OrderedWork.Zone.Manager.SelectZoneTip", "Select a zone first.")))
            {
                BeginRename(selected, definition, area);
            }

            bool canChangeColor = selected != null && selected.HasArea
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

            bool canDelete = selected != null && selected.HasArea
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
                OpenDeleteDialog(selected, definition, area);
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

        private void OpenZoneMenu(ZoneListEntry entry, List<ZoneDefinition> definitions,
            Map? map, List<SafeZoneEntry> safeZones)
        {
            Area? area = ZoneAssignmentService.ResolveEntryArea(map, entry);
            ZoneDefinition? definition = entry.HasDefinition
                ? ZonePolicyRules.FindDefinition(definitions, entry.Key)
                : null;
            List<FloatMenuOption> options = new List<FloatMenuOption>();
            if (ZonePolicyRules.CanRenameZone(entry.Kind))
            {
                options.Add(new FloatMenuOption(T("OrderedWork.Zone.Rename", "Rename"),
                    delegate { BeginRename(entry, definition, area); }));
            }
            if (ZonePolicyRules.CanColorZone(entry.Kind))
            {
                options.Add(new FloatMenuOption(T("OrderedWork.Zone.Manager.Color", "Color"),
                    delegate { OpenColorPicker(entry); }));
            }
            if (ZonePolicyRules.CanDeleteZone(entry.Kind))
            {
                options.Add(new FloatMenuOption(T("OrderedWork.Common.Delete", "Delete"),
                    delegate { OpenDeleteDialog(entry, definition, area); }));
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
            string? safeKey = KnownSafeZoneKey(entry, definitions, area);
            bool isSafe = safeKey != null && SafeZoneRules.ContainsKey(safeZones, safeKey);
            options.Add(new FloatMenuOption(isSafe
                ? T("OrderedWork.Zone.Manager.RemoveSafeZone", "Remove safe zone")
                : T("OrderedWork.Zone.Manager.MakeSafeZone", "Make safe zone"),
                delegate { ToggleSafeZoneMembership(entry, map, safeZones); }));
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

        private static string? KnownSafeZoneKey(ZoneListEntry entry,
            List<ZoneDefinition> definitions, Area? area)
        {
            if (entry.Kind == ZoneAreaKind.Home)
            {
                return SafeZoneRules.HomeKey;
            }
            if (entry.HasDefinition && !string.IsNullOrWhiteSpace(entry.Key))
            {
                return entry.Key.Trim();
            }
            if (area != null)
            {
                ZoneDefinition? definition = ZonePolicyRules.FindDefinitionByLabel(
                    definitions, area.Label);
                if (definition != null)
                {
                    return definition.Key;
                }
            }
            return null;
        }

        private void ToggleSafeZoneMembership(ZoneListEntry entry, Map? map,
            List<SafeZoneEntry>? safeZones)
        {
            if (map == null || safeZones == null)
            {
                return;
            }
            Area? area = ZoneAssignmentService.ResolveEntryArea(map, entry);
            string? key = KnownSafeZoneKey(entry, ZoneDefinitionStore.LoadCached(), area);
            if (string.IsNullOrEmpty(key) && area is Area_Allowed)
            {
                ZoneDefinition? promoted = ZoneAssignmentService.EnsureDefinitionForArea(area);
                if (promoted != null)
                {
                    key = promoted.Key;
                }
            }
            if (string.IsNullOrEmpty(key))
            {
                ShowTransientWarning(T("OrderedWork.Zone.Manager.CreateFailedTip",
                    "The zone could not be created."));
                return;
            }
            if (!SafeZoneRules.ContainsKey(safeZones, key)
                && safeZones.Count >= SafeZoneRules.MaxZones)
            {
                ShowTransientWarning(T("OrderedWork.Zone.Manager.SafeZoneMax",
                    "Safe-zone list is full (5 zones)."));
                return;
            }
            List<SafeZoneEntry> updated = SafeZoneRules.ToggleEntry(safeZones, key);
            safeZones.Clear();
            safeZones.AddRange(updated);
            SaveSafeZones(safeZones);
        }

        private void BeginRename(ZoneListEntry? selected, ZoneDefinition? definition,
            Area? area)
        {
            if (selected == null || !ZonePolicyRules.CanRenameZone(selected.Kind))
            {
                return;
            }
            if (definition != null)
            {
                selectedKey = definition.Key;
                inlineRenameKey = definition.Key;
                inlineRenameText = definition.Label ?? "";
                GUI.FocusControl(null);
                return;
            }
            if (!(area is Area_Allowed))
            {
                return;
            }
            ZoneDefinition? promoted = ZoneAssignmentService.EnsureDefinitionForArea(area);
            if (promoted != null)
            {
                selectedKey = promoted.Key;
                inlineRenameKey = promoted.Key;
                inlineRenameText = promoted.Label ?? selected.Label ?? "";
                GUI.FocusControl(null);
            }
            else
            {
                ShowTransientWarning(T("OrderedWork.Zone.Manager.CreateFailedTip",
                    "The zone could not be created."));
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
            if (!selected.HasArea || area == null)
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
            List<ZoneDefinition> definitions = ZoneDefinitionStore.LoadCached();
            ZoneDefinition? definition = entry.HasDefinition
                ? ZonePolicyRules.FindDefinition(definitions, entry.Key)
                : null;
            Area? area = definition == null
                ? ZoneAssignmentService.ResolveEntryArea(selectedMap, entry)
                : null;
            if (definition == null && area is Area_Allowed)
            {
                definition = ZoneAssignmentService.EnsureDefinitionForArea(area);
                if (definition != null)
                {
                    selectedKey = definition.Key;
                    area = null;
                }
            }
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

        private void OpenDeleteDialog(ZoneListEntry? selected,
            ZoneDefinition? definition, Area? area)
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
            string label = definition?.Label ?? selected.Label ?? area.Label ?? "";
            string key = definition?.Key ?? (selected.HasDefinition ? selected.Key : "");
            Find.WindowStack.Add(new Dialog_ZoneDeleteConfirm(map, area, label, affected,
                delegate(Area? replacement)
                {
                    if (map != null)
                    {
                        ZoneAssignmentService.DeleteAreaSafe(map, area, replacement);
                    }
                    if (!string.IsNullOrEmpty(key))
                    {
                        ZoneDefinition? current = ZonePolicyRules.FindDefinition(
                            ZoneDefinitionStore.LoadCached(), key);
                        if (current != null
                            && !ZoneAssignmentService.IsZoneDefinitionUsedOnAnyMap(current))
                        {
                            ZoneDefinitionStore.Delete(current.Key);
                        }
                    }
                    if (string.Equals(selectedKey, selected.Key,
                        StringComparison.OrdinalIgnoreCase)
                        || (!string.IsNullOrEmpty(key)
                            && string.Equals(selectedKey, key,
                                StringComparison.OrdinalIgnoreCase)))
                    {
                        selectedKey = null;
                    }
                    inlineRenameKey = null;
                }));
        }

        private List<SafeZoneEntry> EnsureSafeZoneEntries()
        {
            string mapName = SafeZoneService.MapNameFor(selectedMap);
            int version = SafeZoneStore.Version;
            if (!safeZoneLoaded
                || !string.Equals(safeZoneMapKey, mapName, StringComparison.Ordinal)
                || safeZoneStoreVersion != version)
            {
                safeZoneLoaded = true;
                safeZoneMapKey = mapName;
                safeZoneStoreVersion = version;
                safeZoneDrag.Cancel();
                safeZoneEntries = mapName.Length > 0
                    ? SafeZoneStore.CopyEffectiveEntriesForMap(mapName)
                    : new List<SafeZoneEntry>();
            }
            return safeZoneEntries;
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
                        "Safe-zone order stored per map name (up to 5). Maps without a stored list start with Home. When the current zone becomes unsafe, undrafted free colonists move to the best safe zone. Ties keep this order.")
                    + "\n"
                    + string.Format(T("OrderedWork.Zone.Manager.SafeZoneStoredTip",
                        "Stored under map name \"{0}\"; other map names keep their own list."),
                        displayMap));
            }
            float rowsTop = header.yMax + UiSpacing.Micro;
            int removeAt = -1;
            for (int i = 0; i < entries.Count; i++)
            {
                Rect row = new Rect(inner.x,
                    rowsTop + i * (SafeZoneRowHeight + SafeZoneRowGap), inner.width,
                    SafeZoneRowHeight);
                if (DrawSafeZoneRow(row, entries, i, definitions, map))
                {
                    removeAt = i;
                    break;
                }
            }
            if (removeAt >= 0)
            {
                entries.RemoveAt(removeAt);
                SaveSafeZones(entries);
            }
            HandleSafeZoneDrag(entries, rowsTop);
            Rect addRect = new Rect(inner.x,
                rowsTop + entries.Count * (SafeZoneRowHeight + SafeZoneRowGap)
                    + UiSpacing.Micro, inner.width, SafeZoneAddHeight);
            List<ZoneAssignmentService.SafeZoneCandidate> candidates = mapName.Length > 0
                ? ZoneAssignmentService.SafeZoneCandidates(map, definitions,
                    entries.Select(entry => entry?.Key ?? ""))
                : new List<ZoneAssignmentService.SafeZoneCandidate>();
            bool canAdd = mapName.Length > 0
                && entries.Count < SafeZoneRules.MaxZones && candidates.Count > 0;
            string addLabel = T("OrderedWork.Zone.Manager.SafeZoneAdd", "Add") + " ("
                + entries.Count + "/" + SafeZoneRules.MaxZones + ")";
            string addTip = mapName.Length == 0
                ? T("OrderedWork.Zone.Manager.NoMapTip", "No map is available.")
                : entries.Count >= SafeZoneRules.MaxZones
                    ? T("OrderedWork.Zone.Manager.SafeZoneMax",
                        "Safe-zone list is full (5 zones).")
                    : candidates.Count == 0
                        ? T("OrderedWork.Zone.Manager.SafeZoneAllAdded",
                            "Every zone is already in the safe-zone list.")
                        : T("OrderedWork.Zone.Manager.SafeZoneAddTip",
                            "Add Home or an allowed zone to this map's safe-zone list.");
            if (UiButtonBar.ButtonEllipsis(addRect, addLabel, canAdd, addTip))
            {
                ShowAddSafeZoneMenu(entries, definitions, map);
            }
        }

        private bool DrawSafeZoneRow(Rect row, List<SafeZoneEntry> entries, int index,
            List<ZoneDefinition> definitions, Map? map)
        {
            SafeZoneEntry entry = entries[index];
            bool isHome = SafeZoneRules.IsHomeKey(entry.Key);
            ZoneDefinition? definition = isHome
                ? null
                : ZonePolicyRules.FindDefinition(definitions, entry.Key);
            Area? area = ZoneAssignmentService.ResolveSafeZoneArea(map, entry.Key, definition);
            bool known = isHome || definition != null;
            SafeZoneEntryState state = SafeZoneRules.ResolveEntryState(known,
                area != null, area != null ? area.TrueCount : 0);
            string label = isHome
                ? HomeLabel(map)
                : definition != null
                    ? (definition.Label ?? entry.Key)
                    : string.Format(T("OrderedWork.Zone.Manager.SafeZoneMissing",
                        "Missing zone ({0})"), entry.Key);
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
            Color? borderState = area == null
                ? UiColors.SafeZoneInvalid
                : (Color?)null;
            UiBorder.Draw(row, UiBorderStyle.Standard, false, hovered, borderState);
            Rect labelRect = new Rect(row.x + UiSpacing.RowPadding, row.y,
                Mathf.Max(0f, row.width - UiSpacing.RowPadding * 2f), row.height);
            WorkPanel.DrawRowText(labelRect, label);
            TooltipHandler.TipRegion(row, SafeZoneRowTooltip(entry, label, state,
                area != null ? area.TrueCount : 0, map));
            if (row.Contains(Event.current.mousePosition))
            {
                blockWindowDrag = true;
            }
            if (!safeZoneDrag.IsAny && Event.current.type == EventType.MouseDown
                && row.Contains(Event.current.mousePosition))
            {
                blockWindowDrag = true;
                if (Event.current.button == 1
                    || (Event.current.button == 0 && Event.current.clickCount == 2))
                {
                    Event.current.Use();
                    return true;
                }
                if (Event.current.button == 0)
                {
                    safeZoneDrag.Begin(index, entry.Key ?? index.ToString(),
                        Event.current.mousePosition);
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
                        "No area exists on this map for \"{0}\"."), label);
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
                + "\n" + string.Format(T("OrderedWork.Zone.Manager.SafeZoneKeyLine",
                    "Stored key: {0}"), entry.Key ?? "")
                + "\n" + string.Format(T("OrderedWork.Zone.Manager.SafeZoneStoredTip",
                    "Stored under map name \"{0}\"; other map names keep their own list."),
                    displayMap)
                + "\n" + stateTip
                + "\n" + T("OrderedWork.Zone.Manager.SafeZoneStateTip",
                    "Default = resolved area exists on this map. Red = no assigned area on this map.")
                + "\n" + T("OrderedWork.Zone.Manager.SafeZoneDragTip",
                    "Left-drag to reorder; right-click or double-click to remove.");
            if (SafeZoneRules.IsHomeKey(entry.Key))
            {
                tooltip += "\n" + T("OrderedWork.Zone.SafeZones.HomeTip",
                    "Home is the map's home area; removing it leaves the list empty until you add another zone.");
            }
            return tooltip;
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
            blockWindowDrag = true;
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

        private void ShowAddSafeZoneMenu(List<SafeZoneEntry> entries,
            List<ZoneDefinition> definitions, Map? map)
        {
            List<FloatMenuOption> options = new List<FloatMenuOption>();
            List<ZoneAssignmentService.SafeZoneCandidate> candidates =
                ZoneAssignmentService.SafeZoneCandidates(map, definitions,
                    entries.Select(entry => entry?.Key ?? ""));
            foreach (ZoneAssignmentService.SafeZoneCandidate candidate in candidates)
            {
                ZoneAssignmentService.SafeZoneCandidate captured = candidate;
                options.Add(new FloatMenuOption(captured.Label,
                    delegate
                    {
                        string key = captured.Key;
                        if (captured.Area != null)
                        {
                            ZoneDefinition? created =
                                ZoneAssignmentService.EnsureDefinitionForArea(captured.Area);
                            if (created == null)
                            {
                                ShowTransientWarning(T(
                                    "OrderedWork.Zone.Manager.CreateFailedTip",
                                    "The zone could not be created."));
                                return;
                            }
                            key = created.Key;
                        }
                        if (string.IsNullOrEmpty(key))
                        {
                            return;
                        }
                        for (int i = 0; i < entries.Count; i++)
                        {
                            if (entries[i] != null && string.Equals(entries[i].Key, key,
                                StringComparison.OrdinalIgnoreCase))
                            {
                                return;
                            }
                        }
                        entries.Add(new SafeZoneEntry { Key = key, Enabled = true });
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
            safeZoneLoaded = false;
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
                        safeZoneLoaded = false;
                        safeZoneMapKey = "";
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
