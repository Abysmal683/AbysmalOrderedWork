using System;
using System.Collections.Generic;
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
        private const float ZoneResetConfirmSeconds = 5f;
        private readonly UiDragState pawnSafeZoneDrag = new UiDragState("pawn-safe-zone");
        private Pawn? pawnSafeZoneDragPawn;

        private Map? detailZoneMap;
        private Area? detailZoneArea;
        private bool detailZoneInitialized;
        private bool detailZoneMissing;
        private bool detailZoneResetArmed;
        private float detailZoneResetUntil;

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
            float titleWidth = UiSpacing.FitLabelWidth(WorkPanel.MeasureBoldWidth(title),
                Mathf.Max(0f, titleRow.width * 0.30f));
            Rect titleRect = new Rect(titleRow.x, titleRow.y, titleWidth, titleRow.height);
            WorkPanel.DrawBoldRowText(titleRect, title);
            TooltipHandler.TipRegion(titleRect,
                T("OrderedWork.Zone.ScheduleTitleTip",
                    "This pawn's zone for the selected map. The normal zone inherits the principal map's zone by name unless overridden here; safe zones use this pawn's per-map override or inherit the map config."));
            Rect mapRect = new Rect(titleRect.xMax + UiSpacing.Small, titleRow.y,
                Mathf.Max(0f, titleRow.xMax - titleRect.xMax - UiSpacing.Small), titleRow.height);
            if (UiButtonBar.ButtonEllipsis(mapRect, MapLabel(detailZoneMap), detailZoneMap != null,
                T("OrderedWork.Zone.SelectMapTip", "Choose the map whose zones you want to manage.")))
            {
                ShowMapMenu();
            }

            ResolveCurrentNormalZone(out NormalZoneResolution resolution,
                out Area? effectiveArea, out bool hasResolution);
            bool missing = hasResolution && !resolution.Unrestricted && effectiveArea == null;
            if (missing && detailZoneMap != null && pawn != null && pawn.Map == detailZoneMap
                && pawn.playerSettings != null)
            {
                effectiveArea = pawn.playerSettings.AreaRestrictionInPawnCurrentMap;
            }
            detailZoneArea = effectiveArea;
            detailZoneMissing = missing;

            Rect selectorRow = rows.Next();
            const float swatchSize = 16f;
            Rect swatch = new Rect(selectorRow.x,
                selectorRow.y + Mathf.Max(0f, (selectorRow.height - swatchSize) * 0.5f),
                swatchSize, swatchSize);
            if (effectiveArea == null)
            {
                Widgets.DrawBoxSolid(swatch, new Color(0.65f, 0.65f, 0.65f, 0.18f));
                UiBorder.Draw(swatch);
            }
            else
            {
                Widgets.DrawBoxSolid(swatch, effectiveArea.Color);
                UiBorder.Draw(swatch);
            }
            string areaLabel = effectiveArea == null
                ? T("OrderedWork.Common.Unrestricted", "Unrestricted")
                : (effectiveArea.Label ?? "");
            string stateLabel;
            string selectorTip;
            switch (resolution.Kind)
            {
                case NormalZoneResolutionKind.Inherited:
                    stateLabel = string.Format(T("OrderedWork.Zone.InheritedZone",
                        "Inherited: {0}"), areaLabel);
                    selectorTip = string.Format(T("OrderedWork.Zone.InheritedZoneTip",
                        "Inherited from principal map {0} by zone name. Click to assign an override for this map."),
                        MapLabel(FindDetailMapById(resolution.SourceMapUniqueId)));
                    break;
                case NormalZoneResolutionKind.Override:
                    stateLabel = string.Format(T("OrderedWork.Zone.OverrideZone",
                        "Own override: {0}"), areaLabel);
                    selectorTip = T("OrderedWork.Zone.OverrideZoneTip",
                        "Per-map override for this map. Click to change the zone, set Unrestricted or return to inherit; right-click returns to inherit.");
                    break;
                case NormalZoneResolutionKind.Principal:
                    stateLabel = string.Format(T("OrderedWork.Zone.PrincipalZone",
                        "Principal: {0}"), areaLabel);
                    selectorTip = T("OrderedWork.Zone.PrincipalZoneTip",
                        "Zone on the principal/source map. Click to change it, set Unrestricted or choose another area.");
                    break;
                default:
                    stateLabel = areaLabel;
                    selectorTip = T("OrderedWork.Zone.NoBindingTip",
                        "No saved zone binding applies on this map; click to assign a zone or a per-map override.");
                    break;
            }
            Rect selectorRect = new Rect(swatch.xMax + UiSpacing.Pad, selectorRow.y,
                Mathf.Max(0f, selectorRow.width - swatchSize - UiSpacing.Pad), selectorRow.height);
            if (Event.current.type == EventType.MouseDown && Event.current.button == 1
                && selectorRect.Contains(Event.current.mousePosition)
                && detailZoneMap != null && resolution.IsOverride)
            {
                Event.current.Use();
                ClearSelectedPawnNormalZoneOverride();
                return;
            }
            if (UiButtonBar.ButtonEllipsis(selectorRect, stateLabel, detailZoneMap != null,
                selectorTip))
            {
                ShowAreaMenu();
            }

            if (detailZoneResetArmed && Time.realtimeSinceStartup >= detailZoneResetUntil)
            {
                detailZoneResetArmed = false;
            }
            Rect bulkRow = rows.Next();
            Rect[] bulkColumns = UiFlex.Columns(bulkRow, UiSpacing.Micro, 1f, 1f);
            if (UiButtonBar.ButtonEllipsis(bulkColumns[0],
                T("OrderedWork.Zone.Clipboard", "Clipboard"),
                pawn != null,
                T("OrderedWork.Zone.ClipboardTip",
                    "Copy or paste the full zone configuration of this pawn: per-map normal zone bindings, per-map own safe-zone lists and per-map enabled overrides.")))
            {
                OpenZoneClipboardMenu();
            }
            string resetLabel = detailZoneResetArmed
                ? T("OrderedWork.Zone.ResetAllOverridesConfirm", "Confirm reset")
                : T("OrderedWork.Zone.ResetAllOverrides", "Reset overrides");
            string resetTip = detailZoneResetArmed
                ? T("OrderedWork.Zone.ResetAllOverridesArmed",
                    "Click the same button again within 5 seconds to reset every zone override of this pawn.")
                : T("OrderedWork.Zone.ResetAllOverridesTip",
                    "Reset this pawn's overrides on every map: normal zone overrides, own safe-zone lists and enabled states.");
            if (UiButtonBar.ButtonEllipsis(bulkColumns[1], resetLabel, pawn != null, resetTip,
                detailZoneResetArmed ? UiColors.ConfirmDanger : (Color?)null))
            {
                if (detailZoneResetArmed)
                {
                    detailZoneResetArmed = false;
                    int reset = SafeZoneService.ResetPawnOverrides(pawn);
                    pawnSafeZoneDrag.Cancel();
                    RefreshZoneAssignmentForMap();
                    NotifyPawnSafeZoneChanged();
                    Messages.Message(string.Format(T("OrderedWork.Zone.ResetDone",
                        "Reset {0} zone override(s) for {1}."), reset, pawn!.LabelShort),
                        MessageTypeDefOf.TaskCompletion, false);
                }
                else
                {
                    detailZoneResetArmed = true;
                    detailZoneResetUntil = Time.realtimeSinceStartup + ZoneResetConfirmSeconds;
                }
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
            bool isOwn = mode == SafeZoneMode.Own;
            List<string> ownKeys = SafeZoneStore.CopyPawnMapNames(entry, safeZoneMapId);
            List<string> effectiveNames = SafeZoneStore.CopyEffectiveMapNames(safeZoneMapId);
            bool inheritedEnabled = SafeZoneStore.CopyEffectiveMapEnabled(safeZoneMapId);
            float y = area.y;
            Rect header = new Rect(area.x, y, area.width, SafeZoneHeaderHeight);
            WorkPanel.DrawBoldRowText(header,
                T("OrderedWork.Zone.SafeZones.Title", "Safe zones"));
            TooltipHandler.TipRegion(header,
                T("OrderedWork.Zone.SafeZones.TitleTip",
                    "Automatic safe zones for this pawn on the selected map. Inherit uses this map's effective safe-zone list and enabled state read-only; Own creates this pawn's per-map override. Click the scope control to toggle the override or reset this pawn's overrides on this map."));
            y += SafeZoneHeaderHeight + SafeZoneGap;
            Rect scopeRow = new Rect(area.x, y, area.width, SafeZoneRowHeight);
            Rect[] scopeColumns = UiFlex.Columns(scopeRow, UiSpacing.Micro, 1.6f, 1f);
            Rect scopeRect = isOwn ? scopeColumns[0] : scopeRow;
            string scopeLabel = isOwn
                ? T("OrderedWork.Zone.SafeZones.Own", "Own")
                : T("OrderedWork.Zone.SafeZones.Inherit", "Inherit");
            string scopeTip = isOwn
                ? T("OrderedWork.Zone.SafeZones.OwnTip",
                    "Own override for this pawn on this map (safe-zone list and enabled state). Click to disable the override and return to inherit, or reset this pawn's overrides on this map.")
                : T("OrderedWork.Zone.SafeZones.InheritTip",
                    "Inherits this map's effective safe-zone list and enabled state read-only. Click to enable this pawn's own override for this map or reset this pawn's overrides on this map.");
            bool canOpenScope = entry != null && safeZoneMapId >= 0;
            if (UiButtonBar.ButtonEllipsis(scopeRect, scopeLabel, canOpenScope, scopeTip,
                isOwn ? UiColors.SelectionGreen : (Color?)null))
            {
                ShowPawnScopePicker(entry!, safeZoneMapId, isOwn);
                return;
            }
            if (isOwn)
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
                if (UiButtonBar.ButtonEllipsis(scopeColumns[1], addLabel, canAdd, addTip))
                {
                    ShowOwnSafeZonePicker(entry!, ownKeys, safeZoneMapId);
                    return;
                }
            }
            y += SafeZoneRowHeight + SafeZoneGap;
            Rect enabledRow = new Rect(area.x, y, area.width, SafeZoneRowHeight);
            if (!isOwn)
            {
                string inheritedOnOff = inheritedEnabled
                    ? T("OrderedWork.Zone.SafeZones.Enabled", "On")
                    : T("OrderedWork.Zone.SafeZones.Disabled", "Off");
                Widgets.DrawBoxSolid(enabledRow, UiColors.Card);
                UiBorder.Draw(enabledRow);
                Rect enabledText = new Rect(enabledRow.x + UiSpacing.Pad, enabledRow.y,
                    Mathf.Max(0f, enabledRow.width - UiSpacing.Pad * 2f), enabledRow.height);
                WorkPanel.DrawRowText(enabledText,
                    string.Format(T("OrderedWork.Zone.SafeZones.InheritedState",
                        "Inherited: {0}"), inheritedOnOff));
                TooltipHandler.TipRegion(enabledRow,
                    string.Format(T("OrderedWork.Zone.SafeZones.InheritedStateTip",
                        "Read-only inherited state: this map's enabled default (currently {0}). Use the scope control to create this pawn's own override."), inheritedOnOff));
            }
            else
            {
                bool enabled = SafeZoneStore.CopyEffectivePawnEnabled(
                    OrderedWorkGameComponent.GetOrCreate(), entry, safeZoneMapId);
                string onOff = enabled
                    ? T("OrderedWork.Zone.SafeZones.Enabled", "On")
                    : T("OrderedWork.Zone.SafeZones.Disabled", "Off");
                string switchLabel = string.Format(T(
                    "OrderedWork.Zone.SafeZones.EnabledSwitch", "Safe zones: {0}"), onOff);
                if (UiButtonBar.ButtonEllipsis(enabledRow, switchLabel, entry != null,
                    T("OrderedWork.Zone.SafeZones.EnabledSwitchTip",
                        "Own safe-zone enabled state for this pawn on this map. Off pauses evaluations, triggers and restores without deleting the list."),
                    enabled ? UiColors.SelectionGreen : (Color?)null))
                {
                    SetPawnSafeZoneEnabledOverride(
                        SafeZoneRules.EnabledOverrideFor(!enabled), safeZoneMapId);
                    return;
                }
            }
            y += SafeZoneRowHeight + SafeZoneGap;
            int rowSlots = SafeZoneRules.MaxZones;
            if (!isOwn)
            {
                if (effectiveNames.Count == 0)
                {
                    Rect emptyRow = new Rect(area.x, y, area.width, SafeZoneRowHeight);
                    WorkPanel.DrawRowText(emptyRow,
                        T("OrderedWork.Zone.SafeZones.Empty", "No safe zones."));
                }
                else
                {
                    for (int i = 0; i < rowSlots && i < effectiveNames.Count; i++)
                    {
                        Rect row = new Rect(area.x, y + i * SafeZoneRowHeight,
                            area.width, SafeZoneRowHeight);
                        DrawReadOnlySafeZoneRow(row, effectiveNames[i], safeZoneMap);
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
                    "Left-drag to reorder; right-click to remove.");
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

        private void SetPawnSafeZoneEnabledOverride(SafeZoneEnabledOverride value,
            int mapUniqueId)
        {
            PawnWorkOrder? entry = PawnSafeZoneEntry();
            if (entry == null)
            {
                return;
            }
            SafeZoneEnabledOverride normalized = SafeZoneRules.NormalizeEnabledOverride(value);
            if (mapUniqueId >= 0)
            {
                if (SafeZoneStore.FindPawnMapList(entry, mapUniqueId) == null)
                {
                    SafeZoneStore.SavePawnMapNames(entry, mapUniqueId,
                        SafeZoneStore.CopyPawnMapNames(entry, mapUniqueId));
                }
                if (SafeZoneStore.ResolvePawnMapEnabledOverride(entry, mapUniqueId)
                        == normalized
                    || !SafeZoneStore.SavePawnMapEnabled(entry, mapUniqueId, normalized))
                {
                    return;
                }
            }
            else
            {
                if (entry.safeZoneEnabledOverride == normalized)
                {
                    return;
                }
                entry.safeZoneEnabledOverride = normalized;
            }
            NotifyPawnSafeZoneChanged();
        }

        private void ShowPawnScopePicker(PawnWorkOrder entry, int mapId, bool hasOwnMode)
        {
            if (mapId < 0)
            {
                return;
            }
            bool hasAnyOverrideOnMap = hasOwnMode
                || SafeZoneStore.HasPawnMapOverride(entry, mapId)
                || ZoneAssignmentService.HasNormalZoneOverrideForMap(entry, mapId);
            List<SafeZoneScopeMenuEntry> entries = SafeZoneRules.BuildPawnScopeMenuEntries(
                true, hasOwnMode, hasAnyOverrideOnMap);
            Find.WindowStack.Add(new Dialog_PawnZoneScopePicker(entries,
                delegate(SafeZoneScopeMenuEntryKind kind)
                {
                    HandlePawnScopeAction(entry, mapId, hasOwnMode, kind);
                }));
        }

        private void HandlePawnScopeAction(PawnWorkOrder entry, int mapId,
            bool hasOwnMode, SafeZoneScopeMenuEntryKind kind)
        {
            pawnSafeZoneDrag.Cancel();
            switch (kind)
            {
                case SafeZoneScopeMenuEntryKind.ToggleOverride:
                    SafeZoneStore.SetPawnMapMode(entry, mapId,
                        hasOwnMode ? SafeZoneMode.Inherit : SafeZoneMode.Own);
                    RefreshZoneAssignmentForMap();
                    NotifyPawnSafeZoneChanged();
                    break;
                case SafeZoneScopeMenuEntryKind.ResetPawnMapOverride:
                    SafeZoneService.ResetPawnOverridesOnMap(pawn, mapId);
                    RefreshZoneAssignmentForMap();
                    NotifyPawnSafeZoneChanged();
                    break;
            }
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
                            : new List<string>(),
                        EnabledOverride = list.enabledOverride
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
            ZoneAssignmentService.ApplyPawnZoneClipboard(pawn, snapshot);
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
            return detailZoneMissing;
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
            ResolveCurrentNormalZone(out NormalZoneResolution resolution,
                out Area? effectiveArea, out bool hasResolution);
            detailZoneArea = effectiveArea;
            detailZoneMissing = hasResolution && !resolution.Unrestricted
                && effectiveArea == null;
            if (detailZoneMissing && pawn.Map == detailZoneMap && pawn.playerSettings != null)
            {
                detailZoneArea = pawn.playerSettings.AreaRestrictionInPawnCurrentMap;
            }
        }

        private void ResolveCurrentNormalZone(out NormalZoneResolution resolution,
            out Area? effectiveArea, out bool hasResolution)
        {
            resolution = new NormalZoneResolution();
            effectiveArea = null;
            hasResolution = false;
            if (detailZoneMap == null || pawn == null)
            {
                return;
            }
            PawnWorkOrder? entry = PawnSafeZoneEntry();
            int principalId = SafeZoneService.ResolveSourceMapUniqueId();
            resolution = ZoneAssignmentService.ResolveEffectiveNormalZone(entry,
                detailZoneMap.uniqueID, principalId);
            effectiveArea = ZoneAssignmentService.ResolveEffectiveNormalArea(detailZoneMap,
                entry, principalId, out hasResolution);
            if (!hasResolution && pawn.Map == detailZoneMap && pawn.playerSettings != null)
            {
                effectiveArea = pawn.playerSettings.AreaRestrictionInPawnCurrentMap;
            }
        }

        private static string MapLabel(Map? map)
        {
            return map == null ? "—" : map.ToString();
        }

        private static Map? FindDetailMapById(int uniqueId)
        {
            if (uniqueId < 0 || Find.Maps == null)
            {
                return null;
            }
            for (int i = 0; i < Find.Maps.Count; i++)
            {
                Map? map = Find.Maps[i];
                if (map != null && map.uniqueID == uniqueId)
                {
                    return map;
                }
            }
            return null;
        }

        private void SetZoneMap(Map map)
        {
            pawnSafeZoneDrag.Cancel();
            detailZoneMap = map;
            detailZoneResetArmed = false;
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
            if (detailZoneMap == null)
            {
                return;
            }
            PawnWorkOrder? entry = PawnSafeZoneEntry();
            int principalId = SafeZoneService.ResolveSourceMapUniqueId();
            NormalZoneResolution resolution = ZoneAssignmentService.ResolveEffectiveNormalZone(
                entry, detailZoneMap.uniqueID, principalId);
            List<FloatMenuOption> options = new List<FloatMenuOption>();
            if (resolution.IsOverride)
            {
                options.Add(new FloatMenuOption(
                    T("OrderedWork.Zone.ReturnToInherit", "Return to inherit"),
                    delegate
                    {
                        ClearSelectedPawnNormalZoneOverride();
                    }));
            }
            options.Add(new FloatMenuOption(
                T("OrderedWork.Common.Unrestricted", "Unrestricted"),
                delegate
                {
                    AssignSelectedPawnToArea(null);
                }));
            foreach (Area area in ZoneAssignmentService.AssignableAreas(detailZoneMap))
            {
                Area captured = area;
                options.Add(new FloatMenuOption(captured.Label ?? "", delegate
                {
                    AssignSelectedPawnToArea(captured);
                }));
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private void ClearSelectedPawnNormalZoneOverride()
        {
            if (pawn == null || detailZoneMap == null)
            {
                return;
            }
            ZoneAssignmentService.ClearNormalZoneOverride(pawn, detailZoneMap.uniqueID);
            RefreshZoneAssignmentForMap();
        }

        private void AssignSelectedPawnToArea(Area? area)
        {
            if (pawn == null || detailZoneMap == null)
            {
                return;
            }
            ZoneAssignmentService.AssignPawn(pawn, detailZoneMap, area);
            RefreshZoneAssignmentForMap();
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
