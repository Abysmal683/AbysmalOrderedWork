using System;
using System.Collections.Generic;
using AbysmalOrderedWork.Config;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Data;
using AbysmalOrderedWork.Services;
using AbysmalOrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI
{
    public partial class Dialog_WorkControlDetails
    {
        private const float SafeZoneHeaderHeight = 18f;
        private const float SafeZoneRowHeight = 18f;
        private const float SafeZoneGap = 1f;
        private readonly UiDragState pawnSafeZoneDrag = new UiDragState("pawn-safe-zone");
        private Pawn? pawnSafeZoneDragPawn;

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
            float y = area.y;
            Rect header = new Rect(area.x, y, area.width, SafeZoneHeaderHeight);
            WorkPanel.DrawBoldRowText(header,
                T("AbysmalOrderedWork.Zone.SafeZones.Title", "Safe zones"));
            TooltipHandler.TipRegion(header,
                T("AbysmalOrderedWork.Zone.SafeZones.TitleTip",
                    "Automatic safe zones for this pawn on the selected map. Without an override this pawn inherits the map's effective safe-zone list and enabled state. The Own override switch creates this pawn's per-map override; when it is on, the Safe zones switch enables or disables safe zones for this map. Reset overrides in the Zone column resets every override of this pawn."));
            y += SafeZoneHeaderHeight + SafeZoneGap;
            // R48 S79: the safe-zone inheritance toggle is a switch instead of a
            // button panel. Own shows the Own switch and the safe-zones enable switch
            // side by side; Inherit shows only the Own switch across the row. The
            // per-map reset button is gone: Reset overrides resets the whole pawn.
            Rect scopeRow = new Rect(area.x, y, area.width, SafeZoneRowHeight);
            bool canToggleOwn = entry != null && safeZoneMapId >= 0 && pawn != null;
            string ownSwitchLabel = SafeZoneRules.FormatSwitchLabel(
                T("AbysmalOrderedWork.Zone.SafeZones.OwnSwitch", "Own override: {0}"),
                isOwn,
                T("AbysmalOrderedWork.Zone.Manager.SafeZonesSwitchOn", "On"),
                T("AbysmalOrderedWork.Zone.Manager.SafeZonesSwitchOff", "Off"));
            string ownSwitchTip = isOwn
                ? T("AbysmalOrderedWork.Zone.SafeZones.OwnSwitchOnTip",
                    "Own override active for this map: this pawn uses its own safe-zone list and enabled state. Click to inherit the map's config again.")
                : T("AbysmalOrderedWork.Zone.SafeZones.OwnSwitchOffTip",
                    "Inheriting the map's safe-zone config. Click to copy it into this pawn's own override for this map.");
            Rect ownRect = scopeRow;
            Rect? enableRect = null;
            if (isOwn)
            {
                Rect[] scopeColumns = UiFlex.Columns(scopeRow, UiSpacing.Micro, 1f, 1f);
                ownRect = scopeColumns[0];
                enableRect = scopeColumns[1];
            }
            if (UiButtonBar.ButtonEllipsis(ownRect, ownSwitchLabel, canToggleOwn,
                ownSwitchTip, isOwn ? UiColors.SelectionGreen : (Color?)null))
            {
                SafeZoneStore.SetPawnMapMode(entry!, safeZoneMapId,
                    SafeZoneRules.TogglePawnSafeZoneMode(isOwn));
                pawnSafeZoneDrag.Cancel();
                RefreshZoneAssignmentForMap();
                NotifyPawnSafeZoneChanged();
                return;
            }
            if (enableRect.HasValue)
            {
                bool enabled = SafeZoneStore.CopyEffectivePawnEnabled(
                    AbysmalOrderedWorkGameComponent.GetOrCreate(), entry, safeZoneMapId);
                string onOff = enabled
                    ? T("AbysmalOrderedWork.Zone.SafeZones.Enabled", "On")
                    : T("AbysmalOrderedWork.Zone.SafeZones.Disabled", "Off");
                string switchLabel = string.Format(T(
                    "AbysmalOrderedWork.Zone.SafeZones.EnabledSwitch", "Safe zones: {0}"),
                    onOff);
                if (UiButtonBar.ButtonEllipsis(enableRect.Value, switchLabel,
                    entry != null,
                    T("AbysmalOrderedWork.Zone.SafeZones.EnabledSwitchTip",
                        "Own safe-zone enabled state for this pawn on this map. Off pauses evaluations, triggers and restores without deleting the list."),
                    enabled ? UiColors.SelectionGreen : (Color?)null))
                {
                    SetPawnSafeZoneEnabledOverride(
                        SafeZoneRules.EnabledOverrideFor(!enabled), safeZoneMapId);
                    return;
                }
            }
            y += SafeZoneRowHeight + SafeZoneGap;
            if (isOwn)
            {
                List<ZoneAssignmentService.SafeZoneCandidate> candidates =
                    ZoneAssignmentService.SafeZoneCandidates(ownKeys);
                bool canAdd = entry != null && safeZoneMapId >= 0
                    && ownKeys.Count < SafeZoneRules.MaxZones
                    && candidates.Count > 0;
                string addTip = ownKeys.Count >= SafeZoneRules.MaxZones
                    ? T("AbysmalOrderedWork.Zone.SafeZones.Max", "Maximum 5 safe zones.")
                    : candidates.Count == 0
                        ? T("AbysmalOrderedWork.Zone.SafeZones.AllAdded",
                            "Every zone from all maps is already in this pawn's list.")
                        : T("AbysmalOrderedWork.Zone.SafeZones.AddTip",
                            "Add a zone from any map to this pawn's own safe-zone list.");
                string addLabel = T("AbysmalOrderedWork.Zone.SafeZones.Add", "Add") + " ("
                    + ownKeys.Count + "/" + SafeZoneRules.MaxZones + ")";
                Rect addRow = new Rect(area.x, y, area.width, SafeZoneRowHeight);
                if (UiButtonBar.ButtonEllipsis(addRow, addLabel, canAdd, addTip))
                {
                    ShowOwnSafeZonePicker(entry!, ownKeys, safeZoneMapId);
                    return;
                }
                y += SafeZoneRowHeight + SafeZoneGap;
            }
            int rowSlots = SafeZoneRules.MaxZones;
            if (!isOwn)
            {
                if (effectiveNames.Count == 0)
                {
                    Rect emptyRow = new Rect(area.x, y, area.width, SafeZoneRowHeight);
                    WorkPanel.DrawRowText(emptyRow,
                        T("AbysmalOrderedWork.Zone.SafeZones.Empty", "No safe zones."));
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
                        T("AbysmalOrderedWork.Zone.SafeZones.Empty", "No safe zones."));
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
                        ? ZoneUiText.SafeZoneLabelFor(ownKeys[sourceIndex], safeZoneMap) : "";
                    string dragTip = sourceIndex >= 0 && sourceIndex < ownKeys.Count
                        ? ZoneUiText.PawnSafeZoneTooltip(ownKeys[sourceIndex], safeZoneMap, true) : "";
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
                        string label = ZoneUiText.SafeZoneLabelFor(ownKeys[sourceIndex], safeZoneMap);
                        string tooltip = ZoneUiText.PawnSafeZoneTooltip(ownKeys[sourceIndex],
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
            WorkPanel.DrawRowText(labelRect, ZoneUiText.SafeZoneLabelFor(name, map));
            TooltipHandler.TipRegion(row, ZoneUiText.PawnSafeZoneTooltip(name, map, false));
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
            WorkPanel.DrawRowText(labelRect, ZoneUiText.SafeZoneLabelFor(name, map));
            TooltipHandler.TipRegion(row, ZoneUiText.PawnSafeZoneTooltip(name, map, true));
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

        private PawnWorkOrder? PawnSafeZoneEntry()
        {
            if (pawn == null)
            {
                return null;
            }
            return AbysmalOrderedWorkGameComponent.GetOrCreate()?.GetOrCreateEntry(pawn);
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
            if (mapUniqueId < 0)
            {
                return;
            }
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

        private void NotifyPawnSafeZoneChanged()
        {
            SafeZoneTriggers.Notify(SafeZoneTrigger.Manual, pawn?.Map);
        }
    }
}
