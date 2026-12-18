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
    /// Global zone manager: manages the global ZoneDefinition store and the
    /// matching allowed area on the selected map. Selecting a row never assigns
    /// anything to a pawn; pawn assignment stays in the details Zone module.
    /// </summary>
    public sealed class Dialog_ZoneManager : Window
    {
        private const float RowHeight = 19f;
        private const float RowGap = UiSpacing.Pad;
        private const float SwatchSize = 14f;
        private const float InlineButtonWidth = 58f;
        private const float SafeZoneHeaderHeight = 18f;
        private const float SafeZoneRowHeight = 18f;
        private const float SafeZoneRowGap = 1f;
        private const float SafeZoneAddHeight = 20f;
        private const float SafeZoneSectionHeight = 148f;
        private const float SafeZoneRowButtonWidth = 20f;

        private Map? selectedMap;
        private string search = "";
        private string? selectedKey;
        private string? inlineRenameKey;
        private string inlineRenameText = "";
        private Vector2 listScroll;
        private readonly object listScrollOwner = new object();

        public Dialog_ZoneManager(Map? map = null)
        {
            selectedMap = map ?? Find.CurrentMap;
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

        public override Vector2 InitialSize => new Vector2(660f, 640f);

        public override void DoWindowContents(Rect inRect)
        {
            Text.Font = GameFont.Small;
            string title = T("OrderedWork.Zone.Manager.Title", "Zone Manager");
            UiPresetDialog.DrawFrame(inRect, title, null, out Rect content);

            List<ZoneDefinition> definitions = ZoneDefinitionStore.LoadCached();
            if (!string.IsNullOrEmpty(selectedKey)
                && ZonePolicyRules.FindDefinition(definitions, selectedKey) == null)
            {
                selectedKey = null;
            }
            if (!string.IsNullOrEmpty(inlineRenameKey)
                && ZonePolicyRules.FindDefinition(definitions, inlineRenameKey) == null)
            {
                inlineRenameKey = null;
            }
            ZoneDefinition? selected = ZonePolicyRules.FindDefinition(definitions, selectedKey);
            UiRows rows = new UiRows(content, UiSpacing.ControlHeight, UiSpacing.Pad);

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
                selected = ZonePolicyRules.FindDefinition(definitions, selectedKey);
            }

            float bottomHeight = UiSpacing.ControlHeight * 2f + UiSpacing.Pad;
            Rect actionsTop = new Rect(content.x, content.yMax - bottomHeight, content.width,
                UiSpacing.ControlHeight);
            Rect actionsBottom = new Rect(content.x, content.yMax - UiSpacing.ControlHeight,
                content.width, UiSpacing.ControlHeight);
            Rect safeZoneRect = new Rect(content.x,
                actionsTop.y - UiSpacing.Pad - SafeZoneSectionHeight, content.width,
                SafeZoneSectionHeight);
            Rect listRect = new Rect(content.x, searchRow.yMax + UiSpacing.Pad, content.width,
                Mathf.Max(0f, safeZoneRect.y - UiSpacing.Pad - searchRow.yMax - UiSpacing.Pad));
            DrawZoneList(listRect, definitions, selectedMap, selected);
            DrawSafeZoneSection(safeZoneRect, definitions);
            DrawActionRow(actionsTop, selected, definitions);
            DrawTransformRow(actionsBottom, selected);
        }

        private void DrawZoneList(Rect listRect, List<ZoneDefinition> definitions, Map? map,
            ZoneDefinition? selected)
        {
            if (listRect.height <= 0f)
            {
                return;
            }
            string query = (search ?? "").Trim();
            List<ZoneDefinition> filtered = definitions
                .Where(definition => definition != null)
                .Where(definition => query.Length == 0
                    || (definition.Label ?? "").IndexOf(query,
                        StringComparison.OrdinalIgnoreCase) >= 0
                    || (definition.Key ?? "").IndexOf(query,
                        StringComparison.OrdinalIgnoreCase) >= 0)
                .ToList();
            List<ZonePawnUsage> usages = ZoneAssignmentService.BuildUsages(map);
            float contentHeight = filtered.Count > 0
                ? filtered.Count * RowHeight + (filtered.Count - 1) * RowGap
                : RowHeight;
            UiScrollPane.Draw(listRect, ref listScroll, contentHeight, listScrollOwner,
                delegate(Rect view)
                {
                    if (filtered.Count == 0)
                    {
                        WorkPanel.DrawRowText(new Rect(0f, 0f, view.width, RowHeight),
                            definitions.Count == 0
                                ? T("OrderedWork.Zone.Manager.Empty",
                                    "No zones yet. Type a name and press New.")
                                : T("OrderedWork.Common.NoMatches", "No matches"));
                        return;
                    }
                    for (int i = 0; i < filtered.Count; i++)
                    {
                        Rect row = new Rect(0f, i * (RowHeight + RowGap), view.width, RowHeight);
                        DrawZoneRow(row, filtered[i], map, usages, selected);
                    }
                });
        }

        private void DrawZoneRow(Rect row, ZoneDefinition definition, Map? map,
            List<ZonePawnUsage> usages, ZoneDefinition? selectedDefinition)
        {
            bool selected = selectedDefinition != null
                && string.Equals(selectedDefinition.Key, definition.Key, StringComparison.OrdinalIgnoreCase);
            bool hovered = Mouse.IsOver(row) || row.Contains(Event.current.mousePosition);
            Widgets.DrawBoxSolid(row, UiColors.Card);
            UiBorder.Draw(row, UiBorderStyle.Standard, selected, hovered);

            Rect swatch = new Rect(row.x + UiSpacing.Pad,
                row.y + Mathf.Max(0f, (row.height - SwatchSize) * 0.5f), SwatchSize, SwatchSize);
            Widgets.DrawBoxSolid(swatch, ToColor(definition.ColorHex));
            UiBorder.Draw(swatch);

            Rect inner = UiInset.All(row, UiSpacing.Pad);
            float left = swatch.xMax + UiSpacing.Pad;
            bool renaming = !string.IsNullOrEmpty(inlineRenameKey)
                && string.Equals(inlineRenameKey, definition.Key, StringComparison.OrdinalIgnoreCase);
            if (renaming)
            {
                DrawInlineRename(row, left, definition);
                return;
            }

            Area_Allowed? area = ZoneAssignmentService.ResolveZoneArea(map, definition);
            int used = map != null
                ? ZonePolicyRules.UsedByCount(usages, map.uniqueID, TargetFor(definition, area))
                : 0;
            string countText = used.ToString();
            float countWidth = Mathf.Max(UiSpacing.CompactRowHeight,
                UiSpacing.FitLabelWidth(Text.CalcSize(countText).x, Mathf.Max(0f, row.width * 0.2f)));
            Rect countRect = new Rect(row.xMax - countWidth - UiSpacing.Pad, row.y,
                countWidth, row.height);
            WorkPanel.DrawCellText(countRect, countText, TextAnchor.MiddleRight);
            float labelLeft = Mathf.Max(inner.x, left);
            Rect labelRect = new Rect(labelLeft, row.y,
                Mathf.Max(0f, countRect.x - UiSpacing.Pad - labelLeft), row.height);
            WorkPanel.DrawRowText(labelRect, definition.Label ?? "");
            string tooltip = definition.Label ?? "";
            tooltip += "\n" + string.Format(T("OrderedWork.Zone.UsedByTip", "Used by {0} pawn(s)"),
                used);
            if (area == null)
            {
                tooltip += "\n" + T("OrderedWork.Zone.Manager.MissingArea",
                    "No allowed area with this name exists on this map.");
            }
            tooltip += "\n" + T("OrderedWork.Zone.Manager.SelectTip",
                "Click a zone to select it; selecting never assigns it to a pawn.");
            TooltipHandler.TipRegion(row, tooltip);
            if (Widgets.ButtonInvisible(row))
            {
                selectedKey = definition.Key;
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
            float cancelX = row.xMax - InlineButtonWidth - 1f;
            Rect cancelRect = new Rect(cancelX, row.y + 1f, InlineButtonWidth, row.height - 2f);
            Rect saveRect = new Rect(cancelX - UiSpacing.Pad - InlineButtonWidth, row.y + 1f,
                InlineButtonWidth, row.height - 2f);
            Rect fieldRect = new Rect(textLeft, row.y + 1f,
                Mathf.Max(0f, saveRect.x - UiSpacing.Pad - textLeft), row.height - 2f);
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

        private void DrawActionRow(Rect row, ZoneDefinition? selected, List<ZoneDefinition> definitions)
        {
            Rect[] columns = UiFlex.Columns(row, UiSpacing.Pad, 1f, 1f, 1f);
            string renameLabel = T("OrderedWork.Zone.Rename", "Rename");
            string colorLabel = T("OrderedWork.Zone.Manager.Color", "Color");
            string deleteLabel = T("OrderedWork.Common.Delete", "Delete");
            bool hasSelection = selected != null;
            if (UiButtonBar.ButtonEllipsis(columns[0], renameLabel, hasSelection,
                hasSelection
                    ? T("OrderedWork.Zone.RenameTip", "Rename the selected zone.")
                    : T("OrderedWork.Zone.Manager.SelectZoneTip", "Select a zone first.")))
            {
                inlineRenameKey = selected?.Key;
                inlineRenameText = selected?.Label ?? "";
                GUI.FocusControl(null);
            }
            if (UiButtonBar.ButtonEllipsis(columns[1], colorLabel, hasSelection,
                hasSelection
                    ? T("OrderedWork.Zone.Manager.ColorTip", "Choose the color of the selected zone.")
                    : T("OrderedWork.Zone.Manager.SelectZoneTip", "Select a zone first.")))
            {
                ShowColorMenu(selected);
            }
            Map? map = selectedMap;
            Area_Allowed? area = selected != null
                ? ZoneAssignmentService.ResolveZoneArea(map, selected)
                : null;
            bool canDelete = hasSelection
                && (area != null || !ZoneAssignmentService.IsZoneDefinitionUsedOnAnyMap(selected));
            if (UiButtonBar.ButtonEllipsis(columns[2], deleteLabel, canDelete,
                canDelete
                    ? T("OrderedWork.Zone.DeleteTip",
                        "Delete the selected zone after reassigning affected pawns.")
                    : T("OrderedWork.Zone.OnlyAllowedTip",
                        "Only zones on this map can be deleted here."),
                canDelete ? UiColors.ConfirmDanger : (Color?)null))
            {
                OpenDeleteDialog(selected);
            }
        }

        private void DrawTransformRow(Rect row, ZoneDefinition? selected)
        {
            Rect[] columns = UiFlex.Columns(row, UiSpacing.Pad, 1f, 1f, 1f);
            Map? map = selectedMap;
            Area_Allowed? area = selected != null
                ? ZoneAssignmentService.ResolveZoneArea(map, selected)
                : null;
            bool onCurrentMap = map != null && map == Find.CurrentMap;
            bool canUseArea = area != null && onCurrentMap;
            string disabledTip = DisabledAreaActionTip(selected, area, onCurrentMap);
            if (UiButtonBar.ButtonEllipsis(columns[0],
                T("OrderedWork.Zone.Manager.Expand", "Expand"), canUseArea,
                canUseArea
                    ? T("OrderedWork.Zone.Manager.ExpandTip",
                        "Close the window and activate the vanilla expand-area designator for this zone.")
                    : disabledTip))
            {
                ActivateDesignator(selected, area, true);
            }
            if (UiButtonBar.ButtonEllipsis(columns[1],
                T("OrderedWork.Zone.Manager.Reduce", "Reduce"), canUseArea,
                canUseArea
                    ? T("OrderedWork.Zone.Manager.ReduceTip",
                        "Close the window and activate the vanilla remove-from-area designator for this zone.")
                    : disabledTip))
            {
                ActivateDesignator(selected, area, false);
            }
            if (UiButtonBar.ButtonEllipsis(columns[2],
                T("OrderedWork.Zone.Manager.Invert", "Invert"), canUseArea,
                canUseArea
                    ? T("OrderedWork.Zone.Manager.InvertTip",
                        "Close the window and invert this allowed area. Vanilla has no invert designator, so the area is inverted directly.")
                    : disabledTip))
            {
                if (area != null && ZoneAssignmentService.TryInvertArea(area))
                {
                    Close();
                }
                else
                {
                    ShowTransientWarning(disabledTip);
                }
            }
        }

        private void ActivateDesignator(ZoneDefinition? selected, Area_Allowed? area, bool expand)
        {
            bool onCurrentMap = selectedMap != null && selectedMap == Find.CurrentMap;
            if (area != null && ZoneAssignmentService.TryActivateAreaDesignator(area, expand))
            {
                Close();
                return;
            }
            ShowTransientWarning(DisabledAreaActionTip(selected, area, onCurrentMap));
        }

        private static string DisabledAreaActionTip(ZoneDefinition? zoneSelected, Area_Allowed? area,
            bool onCurrentMap)
        {
            if (zoneSelected == null)
            {
                return T("OrderedWork.Zone.Manager.SelectZoneTip", "Select a zone first.");
            }
            if (area == null)
            {
                return T("OrderedWork.Zone.Manager.MissingArea",
                    "No allowed area with this name exists on this map.");
            }
            if (!onCurrentMap)
            {
                return T("OrderedWork.Zone.Manager.NotCurrentMapTip",
                    "Switch to this map before using expand, reduce or invert.");
            }
            return T("OrderedWork.Zone.Manager.AreaActionUnavailableTip",
                "This action is not available for the selected zone.");
        }

        private void ShowColorMenu(ZoneDefinition? definition)
        {
            if (definition == null)
            {
                return;
            }
            List<FloatMenuOption> options = new List<FloatMenuOption>();
            foreach (string hex in ZonePolicyRules.ColorPalette)
            {
                string color = hex;
                string label = color + (string.Equals(definition.ColorHex, color,
                    StringComparison.OrdinalIgnoreCase) ? " ✓" : "");
                options.Add(new FloatMenuOption(label, delegate
                {
                    if (ZoneAssignmentService.SetZoneColor(definition, color))
                    {
                        selectedKey = definition.Key;
                    }
                }));
            }
            Find.WindowStack.Add(new FloatMenu(options));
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

        private void OpenDeleteDialog(ZoneDefinition? definition)
        {
            if (definition == null)
            {
                return;
            }
            Map? map = selectedMap;
            Area? area = ZoneAssignmentService.ResolveZoneArea(map, definition);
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

        private void DrawSafeZoneSection(Rect rect, List<ZoneDefinition> definitions)
        {
            if (rect.height <= 0f)
            {
                return;
            }
            Widgets.DrawBoxSolid(rect, UiColors.PanelBody);
            UiBorder.Draw(rect);
            Rect inner = UiInset.All(rect, UiSpacing.Pad);
            Rect header = new Rect(inner.x, inner.y, inner.width, SafeZoneHeaderHeight);
            string title = T("OrderedWork.Zone.Manager.SafeZones", "Safe zones");
            WorkPanel.DrawBoldRowText(header, title);
            TooltipHandler.TipRegion(header,
                T("OrderedWork.Zone.Manager.SafeZonesTip",
                    "Global automatic safe-zone order (up to 5). When the current zone becomes unsafe, undrafted free colonists move to the best safe zone. Ties keep this order."));
            List<SafeZoneEntry> entries = SafeZoneStore.CopyCached();
            float rowsTop = header.yMax + UiSpacing.Micro;
            for (int i = 0; i < SafeZoneRules.MaxZones; i++)
            {
                Rect row = new Rect(inner.x,
                    rowsTop + i * (SafeZoneRowHeight + SafeZoneRowGap), inner.width,
                    SafeZoneRowHeight);
                if (i >= entries.Count)
                {
                    continue;
                }
                DrawSafeZoneRow(row, entries, i, definitions);
            }
            Rect addRect = new Rect(inner.x,
                rowsTop + SafeZoneRules.MaxZones * (SafeZoneRowHeight + SafeZoneRowGap)
                    + UiSpacing.Micro, inner.width, SafeZoneAddHeight);
            bool hasAvailableDefinition = HasAvailableDefinition(entries, definitions);
            bool canAdd = entries.Count < SafeZoneRules.MaxZones && hasAvailableDefinition;
            string addLabel = T("OrderedWork.Zone.Manager.SafeZoneAdd", "Add") + " ("
                + entries.Count + "/" + SafeZoneRules.MaxZones + ")";
            string addTip = entries.Count >= SafeZoneRules.MaxZones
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
            List<ZoneDefinition> definitions)
        {
            Widgets.DrawBoxSolid(row, UiColors.Card);
            UiBorder.Draw(row);
            SafeZoneEntry entry = entries[index];
            ZoneDefinition? definition = ZonePolicyRules.FindDefinition(definitions, entry.Key);
            string label = definition != null
                ? (definition.Label ?? entry.Key)
                : string.Format(T("OrderedWork.Zone.Manager.SafeZoneMissing",
                    "Missing zone ({0})"), entry.Key);
            bool enabled = entry.Enabled;
            Widgets.Checkbox(new Vector2(row.x + UiSpacing.Micro,
                row.y + Mathf.Max(0f, (row.height - 16f) * 0.5f)), ref enabled);
            if (enabled != entry.Enabled)
            {
                entries[index].Enabled = enabled;
                SaveSafeZones(entries);
                return;
            }
            float rightWidth = SafeZoneRowButtonWidth * 3f + UiSpacing.Micro * 2f;
            Rect labelRect = new Rect(row.x + 24f, row.y,
                Mathf.Max(0f, row.width - 24f - rightWidth - UiSpacing.Pad), row.height);
            WorkPanel.DrawRowText(labelRect, label);
            TooltipHandler.TipRegion(row, label + "\n"
                + T("OrderedWork.Zone.Manager.SafeZoneEnabledTip",
                    "Enable or disable this safe zone."));
            float buttonX = row.xMax - rightWidth - UiSpacing.Micro;
            Rect upRect = new Rect(buttonX, row.y, SafeZoneRowButtonWidth, row.height);
            Rect downRect = new Rect(buttonX + SafeZoneRowButtonWidth + UiSpacing.Micro, row.y,
                SafeZoneRowButtonWidth, row.height);
            Rect removeRect = new Rect(buttonX + (SafeZoneRowButtonWidth + UiSpacing.Micro) * 2f,
                row.y, SafeZoneRowButtonWidth, row.height);
            if (UiButtonBar.Button(upRect, "↑", index > 0,
                T("OrderedWork.Zone.Manager.SafeZoneMoveUpTip",
                    "Move this safe zone earlier (higher priority on ties).")))
            {
                MoveSafeZoneEntry(entries, index, -1);
                return;
            }
            if (UiButtonBar.Button(downRect, "↓", index < entries.Count - 1,
                T("OrderedWork.Zone.Manager.SafeZoneMoveDownTip",
                    "Move this safe zone later.")))
            {
                MoveSafeZoneEntry(entries, index, 1);
                return;
            }
            if (UiButtonBar.Button(removeRect, "×", true,
                T("OrderedWork.Zone.Manager.SafeZoneRemoveTip",
                    "Remove this safe zone from the global list.")))
            {
                entries.RemoveAt(index);
                SaveSafeZones(entries);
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

        private void MoveSafeZoneEntry(List<SafeZoneEntry> entries, int index, int delta)
        {
            int target = index + delta;
            if (target < 0 || target >= entries.Count)
            {
                return;
            }
            SafeZoneEntry moved = entries[index];
            entries.RemoveAt(index);
            entries.Insert(target, moved);
            SaveSafeZones(entries);
        }

        private void SaveSafeZones(List<SafeZoneEntry> entries)
        {
            if (SafeZoneStore.SaveAll(entries))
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

        private static ZoneTarget TargetFor(ZoneDefinition definition, Area_Allowed? area)
        {
            if (area != null)
            {
                return ZoneTarget.ForArea(area.ID, area.GetUniqueLoadID(), area.Label,
                    definition.Key);
            }
            return ZoneTarget.ForArea(0, "", definition.Label, definition.Key);
        }

        private static Color ToColor(string? colorHex)
        {
            if (ZonePolicyRules.TryParseZoneColor(colorHex, out int red, out int green,
                out int blue))
            {
                return new Color(red / 255f, green / 255f, blue / 255f, 1f);
            }
            return new Color(0.65f, 0.65f, 0.65f, 0.18f);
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
