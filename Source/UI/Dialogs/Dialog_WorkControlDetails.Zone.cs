using System;
using System.Collections.Generic;
using System.Linq;
using OrderedWork.Config;
using OrderedWork.Core;
using OrderedWork.Data;
using OrderedWork.Services;
using OrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;

namespace OrderedWork.UI
{
    public partial class Dialog_WorkControlDetails
    {
        private const float SafeZoneHeaderHeight = 18f;
        private const float SafeZoneRowHeight = 18f;
        private const float SafeZoneGap = 1f;
        private readonly UiDragState pawnSafeZoneDrag = new UiDragState("pawn-safe-zone");
        private Pawn? pawnSafeZoneDragPawn;

        private Map? detailZoneMap;
        private Area? detailZoneArea;
        private bool detailZoneInitialized;
        private bool detailZoneMissing;

        private void DrawZoneModule(Rect moduleRect)
        {
            EnsureZoneState();
            UiPanel.Draw(moduleRect, UiColors.PanelBody, body =>
            {
                GUI.BeginGroup(body);
                try
                {
                    DrawZoneModuleBody(new Rect(0f, 0f, body.width, body.height));
                }
                finally
                {
                    GUI.EndGroup();
                    Text.Font = GameFont.Small;
                }
            });
        }

        private void DrawZoneModuleBody(Rect content)
        {
            Rect[] columns = UiFlex.Columns(new Rect(0f, 0f, content.width, content.height),
                UiSpacing.Small, 1.15f, 1f);
            DrawZoneAssignmentSection(columns[0]);
            DrawPawnSafeZoneSection(columns[1]);
        }

        private void DrawZoneAssignmentSection(Rect area)
        {
            UiRows rows = new UiRows(new Rect(area.x, area.y, area.width, area.height),
                UiSpacing.ControlHeight, UiSpacing.Pad);
            Rect titleRow = rows.Next();
            string title = T("OrderedWork.Zone.ScheduleTitle", "Zone");
            float titleWidth = UiSpacing.FitLabelWidth(Text.CalcSize(title).x,
                Mathf.Max(0f, titleRow.width * 0.30f));
            Rect titleRect = new Rect(titleRow.x, titleRow.y, titleWidth, titleRow.height);
            WorkPanel.DrawBoldRowText(titleRect, title);
            TooltipHandler.TipRegion(titleRect,
                T("OrderedWork.Zone.ScheduleTitleTip",
                    "This pawn's zone restriction for the selected map. Global zone management lives in the Zone Manager."));
            Rect mapRect = new Rect(titleRect.xMax + UiSpacing.Small, titleRow.y,
                Mathf.Max(0f, titleRow.xMax - titleRect.xMax - UiSpacing.Small), titleRow.height);
            if (UiButtonBar.ButtonEllipsis(mapRect, MapLabel(detailZoneMap), detailZoneMap != null,
                T("OrderedWork.Zone.SelectMapTip", "Choose the map whose zones you want to manage.")))
            {
                ShowMapMenu();
            }

            Rect selectorRow = rows.Next();
            const float swatchSize = 16f;
            Rect swatch = new Rect(selectorRow.x,
                selectorRow.y + Mathf.Max(0f, (selectorRow.height - swatchSize) * 0.5f),
                swatchSize, swatchSize);
            if (detailZoneArea == null)
            {
                Widgets.DrawBoxSolid(swatch, new Color(0.65f, 0.65f, 0.65f, 0.18f));
                UiBorder.Draw(swatch);
            }
            else
            {
                Widgets.DrawBoxSolid(swatch, detailZoneArea.Color);
                UiBorder.Draw(swatch);
            }
            string areaLabel = detailZoneArea == null
                ? T("OrderedWork.Common.Unrestricted", "Unrestricted")
                : (detailZoneArea.Label ?? "");
            Rect selectorRect = new Rect(swatch.xMax + UiSpacing.Pad, selectorRow.y,
                Mathf.Max(0f, selectorRow.width - swatchSize - UiSpacing.Pad), selectorRow.height);
            string selectorTip = T("OrderedWork.Zone.SelectAreaTip",
                "Choose the selected pawn's zone on this map. Right-click to clear the restriction.");
            if (Event.current.type == EventType.MouseDown && Event.current.button == 1
                && selectorRect.Contains(Event.current.mousePosition) && detailZoneMap != null)
            {
                AssignSelectedPawnToArea(null);
                Event.current.Use();
            }
            else if (UiButtonBar.ButtonEllipsis(selectorRect, areaLabel, detailZoneMap != null,
                selectorTip))
            {
                ShowAreaMenu();
            }

            Rect bulkRow = rows.Next();
            if (UiButtonBar.ButtonEllipsis(bulkRow,
                T("OrderedWork.Zone.Clipboard", "Clipboard"),
                pawn != null,
                T("OrderedWork.Zone.ClipboardTip",
                    "Copy or paste the full zone configuration of this pawn: per-map zone bindings, per-map own safe-zone lists and enabled override.")))
            {
                OpenZoneClipboardMenu();
            }

            if (ZoneWarningVisible())
            {
                Rect warningRow = rows.Next();
                Color previous = GUI.color;
                GUI.color = UiColors.WarningText;
                WorkPanel.DrawRowText(warningRow,
                    T("OrderedWork.Zone.Warning",
                        "Warning: the saved area no longer exists on this map. The reference is preserved."));
                TooltipHandler.TipRegion(warningRow,
                    T("OrderedWork.Zone.Warning",
                        "Warning: the saved area no longer exists on this map. The reference is preserved."));
                GUI.color = previous;
            }
        }

        private void DrawPawnSafeZoneSection(Rect area)
        {
            if (!ReferenceEquals(pawnSafeZoneDragPawn, pawn))
            {
                pawnSafeZoneDrag.Cancel();
                pawnSafeZoneDragPawn = pawn;
            }
            pawnSafeZoneDrag.CancelIfReleased();
            PawnWorkOrder? entry = PawnSafeZoneEntry();
            Map? safeZoneMap = detailZoneMap ?? pawn?.Map;
            int safeZoneMapId = safeZoneMap != null
                ? safeZoneMap.uniqueID
                : SafeZoneRules.UnsetMapUniqueId;
            SafeZoneMode mode = SafeZoneStore.ResolvePawnListMode(entry, safeZoneMapId);
            List<string> ownKeys = SafeZoneStore.CopyPawnMapNames(entry, safeZoneMapId);
            List<string> globalNames = SafeZoneStore.CopyEffectiveMapNames(safeZoneMapId);
            bool inheritedDefault = SafeZoneStore.CopyEffectiveMapEnabled(safeZoneMapId);
            float y = area.y;
            Rect header = new Rect(area.x, y, area.width, SafeZoneHeaderHeight);
            string managerLabel = T("OrderedWork.Zone.SafeZones.OpenManager",
                "Open Zone Manager");
            float managerWidth = Mathf.Min(area.width * 0.5f,
                Mathf.Max(96f, Text.CalcSize(managerLabel).x + UiSpacing.Small));
            Rect managerRect = new Rect(area.xMax - managerWidth, y, managerWidth,
                SafeZoneHeaderHeight);
            Rect headerLabel = new Rect(area.x, y,
                Mathf.Max(0f, managerRect.x - UiSpacing.Pad - area.x), SafeZoneHeaderHeight);
            WorkPanel.DrawBoldRowText(headerLabel,
                T("OrderedWork.Zone.SafeZones.Title", "Safe zones"));
            TooltipHandler.TipRegion(headerLabel,
                T("OrderedWork.Zone.SafeZones.TitleTip",
                    "Automatic safe zones for this pawn on the selected map. List mode Inherit/Own controls the zone list (up to 5); enable mode Inherit default/On/Off controls the per-pawn toggle. Inheriting shows the inherited configuration read-only."));
            if (UiButtonBar.ButtonEllipsis(managerRect, managerLabel, true,
                T("OrderedWork.Zone.SafeZones.OpenManagerTip",
                    "Open the Zone Manager window for the selected map.")))
            {
                Find.WindowStack.Add(new Dialog_ZoneManager(safeZoneMap));
            }
            y += SafeZoneHeaderHeight + SafeZoneGap;
            Rect modeRow = new Rect(area.x, y, area.width, SafeZoneRowHeight);
            Rect[] modeColumns = UiFlex.Columns(modeRow, UiSpacing.Micro, 1f, 1f, 1.4f);
            string inheritLabel = (mode == SafeZoneMode.Inherit ? "✓ " : "")
                + T("OrderedWork.Zone.SafeZones.Inherit", "Inherit");
            string ownLabel = (mode == SafeZoneMode.Own ? "✓ " : "")
                + T("OrderedWork.Zone.SafeZones.Own", "Own");
            bool canChangeMode = entry != null && safeZoneMapId >= 0;
            if (UiButtonBar.ButtonEllipsis(modeColumns[0], inheritLabel, canChangeMode,
                T("OrderedWork.Zone.SafeZones.InheritTip",
                    "Inherit the selected map's safe-zone list for this pawn.")))
            {
                SetPawnSafeZoneMode(SafeZoneMode.Inherit, safeZoneMapId);
                return;
            }
            if (UiButtonBar.ButtonEllipsis(modeColumns[1], ownLabel, canChangeMode,
                T("OrderedWork.Zone.SafeZones.OwnTip",
                    "Use this pawn's own safe-zone list for the selected map.")))
            {
                SetPawnSafeZoneMode(SafeZoneMode.Own, safeZoneMapId);
                return;
            }
            if (mode == SafeZoneMode.Own)
            {
                List<ZoneAssignmentService.SafeZoneCandidate> candidates =
                    ZoneAssignmentService.SafeZoneCandidates(ownKeys);
                bool canAdd = entry != null && safeZoneMapId >= 0
                    && ownKeys.Count < SafeZoneRules.MaxZones
                    && candidates.Count > 0;
                string addTip = ownKeys.Count >= SafeZoneRules.MaxZones
                    ? T("OrderedWork.Zone.SafeZones.Max", "Maximum 5 safe zones.")
                    : candidates.Count == 0
                        ? T("OrderedWork.Zone.SafeZones.AllAdded",
                            "Every zone from all maps is already in this pawn's list.")
                        : T("OrderedWork.Zone.SafeZones.AddTip",
                            "Add a zone from any map to this pawn's own safe-zone list.");
                string addLabel = T("OrderedWork.Zone.SafeZones.Add", "Add") + " ("
                    + ownKeys.Count + "/" + SafeZoneRules.MaxZones + ")";
                if (UiButtonBar.ButtonEllipsis(modeColumns[2], addLabel, canAdd, addTip))
                {
                    ShowOwnSafeZonePicker(entry!, ownKeys, safeZoneMapId);
                }
            }
            else
            {
                string inheritedLabel = inheritedDefault
                    ? T("OrderedWork.Zone.SafeZones.Enabled", "On")
                    : T("OrderedWork.Zone.SafeZones.Disabled", "Off");
                Rect inheritedRect = modeColumns[2];
                WorkPanel.DrawRowText(inheritedRect,
                    string.Format(T("OrderedWork.Zone.SafeZones.InheritedState",
                        "Inherited: {0}"), inheritedLabel));
                TooltipHandler.TipRegion(inheritedRect,
                    string.Format(T("OrderedWork.Zone.SafeZones.InheritedStateTip",
                        "Read-only inherited configuration: this map's enabled default (currently {0}). Use the enable control to override it for this pawn."), inheritedLabel));
            }
            y += SafeZoneRowHeight + SafeZoneGap;
            Rect enabledRow = new Rect(area.x, y, area.width, SafeZoneRowHeight);
            Rect[] enabledColumns = UiFlex.Columns(enabledRow, UiSpacing.Micro,
                1.4f, 1f, 1f);
            SafeZoneEnabledOverride enabledOverride = entry != null
                ? SafeZoneRules.NormalizeEnabledOverride(entry.safeZoneEnabledOverride)
                : SafeZoneEnabledOverride.Inherit;
            string inheritDefaultLabel =
                (enabledOverride == SafeZoneEnabledOverride.Inherit ? "✓ " : "")
                + T("OrderedWork.Zone.SafeZones.InheritDefault", "Inherit default");
            string enabledLabel = (enabledOverride == SafeZoneEnabledOverride.On ? "✓ " : "")
                + T("OrderedWork.Zone.SafeZones.Enabled", "On");
            string disabledLabel = (enabledOverride == SafeZoneEnabledOverride.Off ? "✓ " : "")
                + T("OrderedWork.Zone.SafeZones.Disabled", "Off");
            string inheritedDefaultLabel = inheritedDefault
                ? T("OrderedWork.Zone.Manager.SafeZonesSwitchOn", "On")
                : T("OrderedWork.Zone.Manager.SafeZonesSwitchOff", "Off");
            if (UiButtonBar.ButtonEllipsis(enabledColumns[0], inheritDefaultLabel,
                entry != null,
                string.Format(T("OrderedWork.Zone.SafeZones.InheritDefaultTip",
                    "Inherit default: use the selected map's inherited default (currently {0}), which follows the global default unless this map is unique."), inheritedDefaultLabel)))
            {
                SetPawnSafeZoneEnabledOverride(SafeZoneEnabledOverride.Inherit);
                return;
            }
            if (UiButtonBar.ButtonEllipsis(enabledColumns[1], enabledLabel, entry != null,
                T("OrderedWork.Zone.SafeZones.EnabledTip",
                    "Explicitly turn safe zones on for this pawn regardless of the inherited default.")))
            {
                SetPawnSafeZoneEnabledOverride(SafeZoneEnabledOverride.On);
                return;
            }
            if (UiButtonBar.ButtonEllipsis(enabledColumns[2], disabledLabel, entry != null,
                T("OrderedWork.Zone.SafeZones.DisabledTip",
                    "Explicitly turn safe zones off for this pawn regardless of the inherited default.")))
            {
                SetPawnSafeZoneEnabledOverride(SafeZoneEnabledOverride.Off);
                return;
            }
            y += SafeZoneRowHeight + SafeZoneGap;
            int rowSlots = SafeZoneRules.MaxZones;
            if (mode == SafeZoneMode.Inherit)
            {
                if (globalNames.Count == 0)
                {
                    Rect emptyRow = new Rect(area.x, y, area.width, SafeZoneRowHeight);
                    WorkPanel.DrawRowText(emptyRow,
                        T("OrderedWork.Zone.SafeZones.Empty", "No safe zones."));
                }
                else
                {
                    for (int i = 0; i < rowSlots && i < globalNames.Count; i++)
                    {
                        Rect row = new Rect(area.x, y + i * SafeZoneRowHeight,
                            area.width, SafeZoneRowHeight);
                        DrawReadOnlySafeZoneRow(row, globalNames[i], safeZoneMap);
                    }
                }
            }
            else
            {
                if (ownKeys.Count == 0)
                {
                    Rect emptyRow = new Rect(area.x, y, area.width, SafeZoneRowHeight);
                    WorkPanel.DrawRowText(emptyRow,
                        T("OrderedWork.Zone.SafeZones.Empty", "No safe zones."));
                }
                else
                {
                    pawnSafeZoneDrag.CancelIfReleased();
                    float ownRowsTop = y;
                    bool bodyMode = UiDragGhost.DestinationBodyEnabled;
                    int sourceIndex = pawnSafeZoneDrag.IsAny
                        ? pawnSafeZoneDrag.SourceIndex : -1;
                    int gapIndex = UiDragGhost.GapIndex(pawnSafeZoneDrag, bodyMode);
                    int visibleGapIndex = UiDragGap.VisibleGapIndex(gapIndex, sourceIndex);
                    int visibleCount = UiDragGap.VisibleCount(ownKeys.Count, gapIndex,
                        sourceIndex);
                    string dragLabel = sourceIndex >= 0 && sourceIndex < ownKeys.Count
                        ? SafeZoneLabelFor(ownKeys[sourceIndex], safeZoneMap) : "";
                    string dragTip = sourceIndex >= 0 && sourceIndex < ownKeys.Count
                        ? SafeZoneRowTooltip(ownKeys[sourceIndex], safeZoneMap, true) : "";
                    int removeAt = -1;
                    int slot = 0;
                    for (int i = 0; i < ownKeys.Count; i++)
                    {
                        if (UiDragGap.Hidden(i, sourceIndex, gapIndex))
                        {
                            continue;
                        }
                        int visibleIndex = UiDragGap.VisibleIndex(i, sourceIndex, gapIndex);
                        if (gapIndex != UiDragGap.NoGap && visibleIndex == visibleGapIndex)
                        {
                            Rect gapRow = OwnSafeZoneRowRect(area, ownRowsTop, slot);
                            UiDragGhost.DrawDestination(gapRow, UiDragAxis.Horizontal, true,
                                true, null, dragLabel, dragTip);
                            slot++;
                        }
                        Rect row = OwnSafeZoneRowRect(area, ownRowsTop, slot);
                        if (DrawPawnSafeZoneRow(row, ownKeys, i, safeZoneMap))
                        {
                            removeAt = i;
                            break;
                        }
                        if (!bodyMode && pawnSafeZoneDrag.Active
                            && pawnSafeZoneDrag.TargetIndex == i)
                        {
                            UiDragGhost.DrawDestination(row, UiDragAxis.Horizontal,
                                pawnSafeZoneDrag.TargetBefore, false);
                        }
                        slot++;
                    }
                    if (removeAt >= 0 && entry != null)
                    {
                        List<string> updated = new List<string>(ownKeys);
                        updated.RemoveAt(removeAt);
                        SafeZoneStore.SavePawnMapNames(entry, safeZoneMapId, updated);
                        pawnSafeZoneDrag.Cancel();
                        NotifyPawnSafeZoneChanged();
                        return;
                    }
                    if (gapIndex != UiDragGap.NoGap && visibleGapIndex == visibleCount)
                    {
                        Rect gapRow = OwnSafeZoneRowRect(area, ownRowsTop, slot);
                        UiDragGhost.DrawDestination(gapRow, UiDragAxis.Horizontal, true, true,
                            null, dragLabel, dragTip);
                    }
                    if (pawnSafeZoneDrag.IsAny
                        && Event.current.type == EventType.MouseDrag)
                    {
                        Vector2 mouse = Event.current.mousePosition;
                        if (pawnSafeZoneDrag.UpdateMoved(mouse, UiDragState.DragThreshold))
                        {
                            float rowsBottom = ownRowsTop + ownKeys.Count * SafeZoneRowHeight;
                            if (mouse.x < area.x || mouse.x > area.xMax
                                || mouse.y < ownRowsTop || mouse.y > rowsBottom)
                            {
                                pawnSafeZoneDrag.ClearTarget();
                            }
                        }
                    }
                    if (pawnSafeZoneDrag.IsAny && Event.current.type == EventType.MouseUp)
                    {
                        bool completed = pawnSafeZoneDrag.TryComplete(out UiDragResult result);
                        if (completed)
                        {
                            MovePawnSafeZoneTo(entry, ownKeys, result.SourceIndex,
                                result.TargetIndex, safeZoneMapId);
                        }
                        pawnSafeZoneDrag.Cancel();
                        Event.current.Use();
                    }
                    if (pawnSafeZoneDrag.Active && sourceIndex >= 0
                        && sourceIndex < ownKeys.Count)
                    {
                        string label = SafeZoneLabelFor(ownKeys[sourceIndex], safeZoneMap);
                        string tooltip = SafeZoneRowTooltip(ownKeys[sourceIndex],
                            safeZoneMap, true);
                        UiDragGhost.DrawFloating(null, label, Event.current.mousePosition,
                            new Vector2(0f, SafeZoneRowHeight), null, tooltip);
                    }
                }
            }
        }

        private static Rect OwnSafeZoneRowRect(Rect area, float rowsTop, int index)
        {
            return new Rect(area.x, rowsTop + index * SafeZoneRowHeight, area.width,
                SafeZoneRowHeight);
        }

        private void DrawReadOnlySafeZoneRow(Rect row, string name, Map? map)
        {
            Area? area = ZoneAssignmentService.ResolveSafeZoneArea(map, name);
            Widgets.DrawBoxSolid(row, UiColors.Card);
            Color? borderState = area == null ? UiColors.SafeZoneInvalid : (Color?)null;
            UiBorder.Draw(row, UiBorderStyle.Standard, false, false, borderState);
            Rect labelRect = new Rect(row.x + UiSpacing.Micro, row.y,
                Mathf.Max(0f, row.width - UiSpacing.Micro * 2f), row.height);
            WorkPanel.DrawRowText(labelRect, SafeZoneLabelFor(name, map));
            TooltipHandler.TipRegion(row, SafeZoneRowTooltip(name, map, false));
        }

        private bool DrawPawnSafeZoneRow(Rect row, List<string> ownKeys, int index, Map? map)
        {
            string name = ownKeys[index];
            Area? area = ZoneAssignmentService.ResolveSafeZoneArea(map, name);
            bool hovered = Mouse.IsOver(row) || row.Contains(Event.current.mousePosition);
            Widgets.DrawBoxSolid(row, UiColors.Card);
            if (hovered)
            {
                Widgets.DrawHighlight(row);
            }
            Color? borderState = area == null ? UiColors.SafeZoneInvalid : (Color?)null;
            UiBorder.Draw(row, UiBorderStyle.Standard, false, hovered, borderState);
            Rect labelRect = ZoneManagerRects.SafeZoneRowLabelRect(row);
            WorkPanel.DrawRowText(labelRect, SafeZoneLabelFor(name, map));
            TooltipHandler.TipRegion(row, SafeZoneRowTooltip(name, map, true));
            Rect removeRect = ZoneManagerRects.SafeZoneRowRemoveRect(row);
            bool removeHovered = hovered
                && removeRect.Contains(Event.current.mousePosition);
            if (hovered)
            {
                Color previous = GUI.color;
                GUI.color = removeHovered ? UiColors.ConfirmDanger : UiColors.WarningText;
                TextAnchor previousAnchor = Text.Anchor;
                bool previousWrap = Text.WordWrap;
                Text.Anchor = TextAnchor.MiddleCenter;
                Text.WordWrap = false;
                Widgets.Label(removeRect, "×");
                Text.Anchor = previousAnchor;
                Text.WordWrap = previousWrap;
                GUI.color = previous;
                if (removeHovered)
                {
                    TooltipHandler.TipRegion(removeRect,
                        T("OrderedWork.Zone.Manager.SafeZoneRemoveTip",
                            "Remove from the safe-zone list."));
                }
            }
            if (removeHovered && !pawnSafeZoneDrag.IsAny
                && Event.current.type == EventType.MouseDown
                && Event.current.button == 0)
            {
                Event.current.Use();
                return true;
            }
            if (Event.current.type == EventType.MouseDrag && pawnSafeZoneDrag.IsAny)
            {
                Vector2 mouse = Event.current.mousePosition;
                if (pawnSafeZoneDrag.UpdateMoved(mouse, UiDragState.DragThreshold)
                    && Mouse.IsOver(row))
                {
                    pawnSafeZoneDrag.Hover(new UiDragTarget(index, name,
                        UiDragGhost.IsBefore(row, UiDragAxis.Horizontal, mouse)), mouse);
                    Event.current.Use();
                }
                return false;
            }
            if (!pawnSafeZoneDrag.IsAny && Event.current.type == EventType.MouseDown
                && row.Contains(Event.current.mousePosition))
            {
                if (Event.current.button == 1)
                {
                    Event.current.Use();
                    return true;
                }
                if (Event.current.button == 0)
                {
                    pawnSafeZoneDrag.Begin(index, name, Event.current.mousePosition);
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
                string label = (area.Label ?? "").Trim();
                if (label.Length > 0)
                {
                    return label;
                }
            }
            return (name ?? "").Trim();
        }

        private static string SafeZoneRowTooltip(string name, Map? map, bool canReorder)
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
            string tooltip = label + "\n" + stateTip;
            if (canReorder)
            {
                tooltip += "\n" + T("OrderedWork.Zone.SafeZones.DragTip",
                    "Left-drag to reorder; right-click or hover × to remove.");
            }
            if (SafeZoneRules.IsHomeKey(name))
            {
                tooltip += "\n" + T("OrderedWork.Zone.SafeZones.HomeTip",
                    "Home is the map's home area; removing it leaves the list empty until you add another zone.");
            }
            return tooltip;
        }

        private PawnWorkOrder? PawnSafeZoneEntry()
        {
            if (pawn == null)
            {
                return null;
            }
            return OrderedWorkGameComponent.GetOrCreate()?.GetOrCreateEntry(pawn);
        }

        private void SetPawnSafeZoneEnabledOverride(SafeZoneEnabledOverride value)
        {
            PawnWorkOrder? entry = PawnSafeZoneEntry();
            if (entry == null)
            {
                return;
            }
            SafeZoneEnabledOverride normalized = SafeZoneRules.NormalizeEnabledOverride(value);
            if (entry.safeZoneEnabledOverride == normalized)
            {
                return;
            }
            entry.safeZoneEnabledOverride = normalized;
            NotifyPawnSafeZoneChanged();
        }

        private void SetPawnSafeZoneMode(SafeZoneMode mode, int mapUniqueId)
        {
            PawnWorkOrder? entry = PawnSafeZoneEntry();
            if (entry == null
                || SafeZoneStore.ResolvePawnListMode(entry, mapUniqueId) == mode)
            {
                return;
            }
            pawnSafeZoneDrag.Cancel();
            SafeZoneStore.SetPawnMapMode(entry, mapUniqueId, mode);
            NotifyPawnSafeZoneChanged();
        }

        private void MovePawnSafeZoneTo(PawnWorkOrder? entry, List<string> ownKeys,
            int source, int target, int mapUniqueId)
        {
            if (entry == null || source < 0 || source >= ownKeys.Count
                || target < 0 || target >= ownKeys.Count || source == target)
            {
                return;
            }
            List<string> updated = new List<string>(ownKeys);
            string name = updated[source];
            updated.RemoveAt(source);
            updated.Insert(Mathf.Clamp(target, 0, updated.Count), name);
            SafeZoneStore.SavePawnMapNames(entry, mapUniqueId, updated);
            NotifyPawnSafeZoneChanged();
        }

        private void ShowOwnSafeZonePicker(PawnWorkOrder entry, List<string> ownKeys,
            int mapUniqueId)
        {
            if (mapUniqueId < 0)
            {
                return;
            }
            List<ZoneAssignmentService.SafeZoneCandidate> candidates =
                ZoneAssignmentService.SafeZoneCandidates(ownKeys);
            if (candidates.Count == 0)
            {
                return;
            }
            Find.WindowStack.Add(new Dialog_SafeZoneCandidatePicker(candidates,
                delegate(ZoneAssignmentService.SafeZoneCandidate candidate)
                {
                    string name = (candidate.Name ?? "").Trim();
                    if (name.Length == 0
                        || SafeZoneRules.ContainsName(ownKeys, name)
                        || ownKeys.Count >= SafeZoneRules.MaxZones)
                    {
                        return;
                    }
                    List<string> updated = new List<string>(ownKeys);
                    updated.Add(name);
                    SafeZoneStore.SavePawnMapNames(entry, mapUniqueId, updated);
                    NotifyPawnSafeZoneChanged();
                }));
        }

        private void OpenZoneClipboardMenu()
        {
            List<FloatMenuOption> options = new List<FloatMenuOption>
            {
                new FloatMenuOption(T("OrderedWork.Zone.CopyConfig",
                    "Copy zone config"), delegate { CopyZoneConfig(); })
            };
            if (PawnZoneClipboard.HasValue)
            {
                options.Add(new FloatMenuOption(T("OrderedWork.Zone.PasteConfig",
                    "Paste zone config"), delegate { PasteZoneConfig(); }));
            }
            else
            {
                options.Add(new FloatMenuOption(T("OrderedWork.Zone.PasteConfig",
                    "Paste zone config"), null));
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private void CopyZoneConfig()
        {
            if (pawn == null)
            {
                return;
            }
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            PawnWorkOrder? entry = component?.GetEntry(pawn);
            List<ZoneBinding> bindings = new List<ZoneBinding>();
            if (entry?.zones != null)
            {
                foreach (PawnZoneBinding binding in entry.zones)
                {
                    if (binding == null)
                    {
                        continue;
                    }
                    bindings.Add(new ZoneBinding
                    {
                        MapUniqueId = binding.mapUniqueId,
                        AreaId = binding.areaId,
                        AreaUniqueId = binding.areaUniqueId ?? "",
                        AreaLabel = binding.areaLabel ?? "",
                        Unrestricted = binding.unrestricted,
                        ZoneKey = binding.zoneKey ?? ""
                    });
                }
            }
            List<SafeZoneClipboardList> safeLists = new List<SafeZoneClipboardList>();
            if (entry?.safeZoneMapLists != null)
            {
                foreach (PawnSafeZoneList list in entry.safeZoneMapLists)
                {
                    if (list == null)
                    {
                        continue;
                    }
                    safeLists.Add(new SafeZoneClipboardList
                    {
                        MapUniqueId = list.mapUniqueId,
                        Names = list.names != null
                            ? new List<string>(list.names)
                            : new List<string>()
                    });
                }
            }
            PawnZoneClipboard.Store(SafeZoneRules.CopyClipboardSnapshot(
                pawn.LabelShort, bindings, safeLists,
                entry != null ? entry.safeZoneEnabledOverride
                    : SafeZoneEnabledOverride.Inherit));
            Messages.Message(string.Format(T("OrderedWork.Zone.CopyDone",
                "Zone configuration copied from {0}."), pawn.LabelShort),
                MessageTypeDefOf.TaskCompletion, false);
        }

        private void PasteZoneConfig()
        {
            if (pawn == null)
            {
                return;
            }
            PawnZoneClipboardSnapshot? snapshot = PawnZoneClipboard.Snapshot;
            if (snapshot == null)
            {
                Messages.Message(T("OrderedWork.Zone.ClipboardEmpty",
                    "No copied zone configuration."),
                    MessageTypeDefOf.RejectInput, false);
                return;
            }
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            PawnWorkOrder? entry = component?.GetOrCreateEntry(pawn);
            if (entry == null)
            {
                return;
            }
            pawnSafeZoneDrag.Cancel();
            entry.zones = new List<PawnZoneBinding>();
            foreach (ZoneBinding binding in snapshot.Bindings)
            {
                entry.zones.Add(new PawnZoneBinding
                {
                    mapUniqueId = binding.MapUniqueId,
                    areaId = binding.AreaId,
                    areaUniqueId = binding.AreaUniqueId ?? "",
                    areaLabel = binding.AreaLabel ?? "",
                    unrestricted = binding.Unrestricted,
                    source = PolicySource.Manual,
                    zoneKey = binding.ZoneKey ?? ""
                });
            }
            entry.safeZoneMapLists = new List<PawnSafeZoneList>();
            foreach (SafeZoneClipboardList list in snapshot.SafeLists)
            {
                entry.safeZoneMapLists.Add(new PawnSafeZoneList
                {
                    mapUniqueId = list.MapUniqueId,
                    names = list.Names != null
                        ? new List<string>(list.Names)
                        : new List<string>()
                });
            }
            entry.safeZoneEnabledOverride = SafeZoneRules.NormalizeEnabledOverride(
                snapshot.EnabledOverride);
            entry.safeZoneMode = SafeZoneMode.Inherit;
            entry.safeZoneKeys = new List<string>();
            // Keep safeZoneRestore memories untouched; apply the pasted binding
            // of the pawn's current map to its live area restriction.
            Map? currentMap = pawn.Map;
            if (currentMap != null && pawn.playerSettings != null)
            {
                PawnZoneBinding? binding = entry.zones.FirstOrDefault(z =>
                    z.mapUniqueId == currentMap.uniqueID);
                pawn.playerSettings.AreaRestrictionInPawnCurrentMap =
                    binding != null && !binding.unrestricted
                        ? ZoneAssignmentService.ResolveArea(currentMap, binding)
                        : null;
            }
            RefreshZoneAssignmentForMap();
            NotifyPawnSafeZoneChanged();
            Messages.Message(string.Format(T("OrderedWork.Zone.PasteDone",
                "Zone configuration pasted to {0}."), pawn.LabelShort),
                MessageTypeDefOf.TaskCompletion, false);
        }

        private void NotifyPawnSafeZoneChanged()
        {
            SafeZoneTriggers.Notify(SafeZoneTrigger.Manual, pawn?.Map);
        }

        private bool ZoneWarningVisible()
        {
            if (detailZoneMissing)
            {
                return true;
            }
            if (detailZoneMap == null || pawn == null)
            {
                return false;
            }
            PawnWorkOrder? entry = OrderedWorkGameComponent.GetOrCreate()?.GetEntry(pawn);
            PawnZoneBinding? binding = entry?.zones?.FirstOrDefault(z =>
                z.mapUniqueId == detailZoneMap.uniqueID);
            return binding != null && detailZoneArea == null && !binding.unrestricted;
        }

        private void EnsureZoneState()
        {
            if (detailZoneMap == null)
            {
                detailZoneMap = pawn != null ? pawn.Map : Find.CurrentMap;
            }
            if (detailZoneInitialized)
            {
                return;
            }
            detailZoneInitialized = true;
            RefreshZoneAssignmentForMap();
        }

        private void RefreshZoneAssignmentForMap()
        {
            detailZoneArea = null;
            detailZoneMissing = false;
            if (detailZoneMap == null || pawn == null)
            {
                return;
            }
            PawnWorkOrder? entry = OrderedWorkGameComponent.GetOrCreate()?.GetEntry(pawn);
            PawnZoneBinding? binding = entry?.zones?.FirstOrDefault(z =>
                z.mapUniqueId == detailZoneMap.uniqueID);
            if (binding != null)
            {
                detailZoneArea = ZoneAssignmentService.ResolveArea(detailZoneMap, binding);
                detailZoneMissing = !binding.unrestricted && detailZoneArea == null;
                if (detailZoneMissing && pawn.Map == detailZoneMap && pawn.playerSettings != null)
                {
                    detailZoneArea = pawn.playerSettings.AreaRestrictionInPawnCurrentMap;
                }
            }
            else if (pawn.Map == detailZoneMap && pawn.playerSettings != null)
            {
                detailZoneArea = pawn.playerSettings.AreaRestrictionInPawnCurrentMap;
            }
        }

        private static string MapLabel(Map? map)
        {
            return map == null ? "—" : map.ToString();
        }

        private void SetZoneMap(Map map)
        {
            pawnSafeZoneDrag.Cancel();
            detailZoneMap = map;
            RefreshZoneAssignmentForMap();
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
                        SetZoneMap(captured);
                    }));
                }
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private void ShowAreaMenu()
        {
            List<FloatMenuOption> options = new List<FloatMenuOption>();
            options.Add(new FloatMenuOption(T("OrderedWork.Zone.Clear", "Clear restriction"),
                delegate
                {
                    AssignSelectedPawnToArea(null);
                }));
            if (detailZoneMap != null)
            {
                foreach (Area area in ZoneAssignmentService.AssignableAreas(detailZoneMap))
                {
                    Area captured = area;
                    options.Add(new FloatMenuOption(captured.Label ?? "", delegate
                    {
                        AssignSelectedPawnToArea(captured);
                    }));
                }
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private void AssignSelectedPawnToArea(Area? area)
        {
            if (pawn == null || detailZoneMap == null)
            {
                return;
            }
            ZoneAssignmentService.AssignPawn(pawn, detailZoneMap, area);
            detailZoneArea = area;
            detailZoneMissing = false;
        }
    }

    /// <summary>Session-only clipboard for a pawn's full zone configuration.</summary>
    internal static class PawnZoneClipboard
    {
        private static PawnZoneClipboardSnapshot? snapshot;

        internal static bool HasValue => snapshot != null;

        internal static PawnZoneClipboardSnapshot? Snapshot => snapshot;

        internal static void Store(PawnZoneClipboardSnapshot value)
        {
            snapshot = value;
        }
    }
}
