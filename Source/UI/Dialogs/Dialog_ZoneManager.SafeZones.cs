using System;
using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.Config;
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
    public sealed partial class Dialog_ZoneManager
    {
        private const float SafeZoneHeaderHeight = ZoneManagerMetrics.SafeZoneHeaderHeight;
        private const float SafeZoneRowHeight = ZoneManagerMetrics.SafeZoneRowHeight;
        private const float SafeZoneRowGap = ZoneManagerMetrics.SafeZoneRowGap;

        private readonly UiDragState safeZoneDrag = new UiDragState("safe-zone");
        private List<string> safeZoneNames = new List<string>();
        private int safeZoneStoreVersion = -1;
        private int safeZoneMapId = -1;
        private bool safeZoneLoaded;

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
            if (map == null || safeZones == null
                || !AbysmalOrderedWorkSettings.SafeZoneFeatureEnabled)
            {
                return;
            }
            int mapId = map.uniqueID;
            Area? area = ZoneAssignmentService.ResolveEntryArea(map, entry);
            string name = SafeZoneNameFor(entry, area);
            if (name.Length == 0)
            {
                ShowTransientWarning(T("AbysmalOrderedWork.Zone.Manager.InvalidNameTip",
                    "Enter a valid zone name."));
                return;
            }
            if (!SafeZoneRules.ContainsName(safeZones, name)
                && safeZones.Count >= SafeZoneRules.MaxZones)
            {
                ShowTransientWarning(T("AbysmalOrderedWork.Zone.Manager.SafeZoneMax",
                    "Safe-zone list is full (5 zones)."));
                return;
            }
            List<string> updated = SafeZoneRules.ToggleName(safeZones, name);
            safeZones.Clear();
            safeZones.AddRange(updated);
            SaveSafeZones(safeZones, mapId);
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
            if (rect.height <= 0f || !AbysmalOrderedWorkSettings.SafeZoneFeatureEnabled)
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
            string scopeTip = ZoneUiText.ScopeTip(scope);
            SafeZoneScopeControlState scopeState = SafeZoneRules.ResolveScopeControlState(
                hasMap, isUnique);
            string scopeLabel = SafeZoneRules.ScopeControlLabel(scopeState,
                T("AbysmalOrderedWork.Zone.Manager.ScopeShared", "Shared"),
                T("AbysmalOrderedWork.Zone.Manager.ScopeOverride", "Unique for this map"),
                T("AbysmalOrderedWork.Zone.Manager.ScopeUnavailable", "No map"));
            string scopeControlTip;
            switch (scopeState)
            {
                case SafeZoneScopeControlState.Override:
                    scopeControlTip = T("AbysmalOrderedWork.Zone.Manager.ScopeOverrideTip",
                        "Unique for this map: this map uses its own safe-zone list and enabled default; edits stay isolated. Click to open the scope picker to link it back to the shared config or reset overrides.");
                    break;
                case SafeZoneScopeControlState.Inherits:
                    scopeControlTip = T("AbysmalOrderedWork.Zone.Manager.ScopeSharedTip",
                        "Shared (linked): this map uses the shared safe-zone list and enabled default; edits change the shared config for every linked map. Click to open the scope picker to unlink this map or reset overrides.");
                    break;
                default:
                    scopeControlTip = T("AbysmalOrderedWork.Zone.Manager.SafeZoneScopeInherited",
                        "No map selected: safe-zone edits are unavailable.");
                    break;
            }
            List<ZoneAssignmentService.SafeZoneCandidate> candidates =
                ZoneAssignmentService.SafeZoneCandidates(entries);
            bool canAdd = hasMap && entries.Count < SafeZoneRules.MaxZones
                && candidates.Count > 0;
            string addLabel = T("AbysmalOrderedWork.Zone.Manager.SafeZoneAdd", "Add") + " ("
                + entries.Count + "/" + SafeZoneRules.MaxZones + ")";
            string addTip = map == null
                ? T("AbysmalOrderedWork.Zone.Manager.NoMapTip", "No map is available.")
                : entries.Count >= SafeZoneRules.MaxZones
                    ? T("AbysmalOrderedWork.Zone.Manager.SafeZoneMax",
                        "Safe-zone list is full (5 zones).")
                    : candidates.Count == 0
                        ? T("AbysmalOrderedWork.Zone.Manager.SafeZoneAllAdded",
                            "Every zone from all maps is already in the safe-zone list.")
                        : T("AbysmalOrderedWork.Zone.Manager.SafeZoneAddTip",
                            "Add a safe zone from any map to the edited safe-zone list.")
                            + "\n" + scopeTip;
            bool safeZonesEnabled = hasMap
                ? SafeZoneStore.CopyEffectiveMapEnabled(mapId)
                : SafeZoneStore.CopyDefaultEnabled();
            string onOffLabel = safeZonesEnabled
                ? T("AbysmalOrderedWork.Zone.Manager.SafeZonesSwitchOn", "On")
                : T("AbysmalOrderedWork.Zone.Manager.SafeZonesSwitchOff", "Off");
            SafeZoneEditScope enabledScope = SafeZoneRules.ResolveEnabledSwitchScope(
                isUnique);
            string switchMapLabel = ZoneUiText.MapLabel(map);
            string switchLabel = string.Format(T(
                "AbysmalOrderedWork.Zone.Manager.SafeZonesDefaultLabel",
                "Safe zones: {0}"), onOffLabel);
            string switchTip = enabledScope == SafeZoneEditScope.MapOverride
                ? string.Format(T("AbysmalOrderedWork.Zone.Manager.SafeZonesSwitchTipMap",
                    "Edits {0}'s per-map override enabled default. On: inheriting pawns on this map use safe zones. Off: they pause evaluations, triggers and restores without deleting zone lists. Explicit per-pawn overrides keep their value."),
                    switchMapLabel)
                : string.Format(T("AbysmalOrderedWork.Zone.Manager.SafeZonesSwitchTip",
                    "Edits the global default enabled value shared by every inheriting map and pawn (current panel map: {0}). On: inheriting maps and pawns use safe zones. Off: they pause evaluations, triggers and restores without deleting zone lists. Explicit per-map and per-pawn overrides keep their value."),
                    switchMapLabel);
            Rect header = new Rect(inner.x, inner.y, inner.width, SafeZoneHeaderHeight);
            string title = T("AbysmalOrderedWork.Zone.Manager.SafeZonesTitle", "Safe zones");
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
                T("AbysmalOrderedWork.Zone.Manager.SafeZonesTip",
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
                ? ZoneUiText.SafeZoneLabelFor(entries[sourceIndex], map) : "";
            string dragTip = sourceIndex >= 0 && sourceIndex < entries.Count
                ? ZoneUiText.ManagerSafeZoneTooltip(entries[sourceIndex], map, editable) : "";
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
                string label = ZoneUiText.SafeZoneLabelFor(entries[sourceIndex], map);
                string tooltip = ZoneUiText.ManagerSafeZoneTooltip(entries[sourceIndex], map, editable);
                UiDragGhost.DrawFloating(null, label, Event.current.mousePosition,
                    new Vector2(0f, SafeZoneRowHeight), null, tooltip);
            }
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
                    "AbysmalOrderedWork.Zone.Manager.SafeZonesResetDone",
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
            string label = ZoneUiText.SafeZoneLabelFor(name, map);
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
            TooltipHandler.TipRegion(row, ZoneUiText.ManagerSafeZoneTooltip(name, map, editable));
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
            ShowTransientWarning(T("AbysmalOrderedWork.Zone.Manager.SafeZoneSaveFailed",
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
    }

    /// <summary>
    /// Shared zone UI text formatting: map/home labels, safe-zone list row labels
    /// and the row tooltips used by the Zone Manager and the details Zone module.
    /// </summary>
    internal static class ZoneUiText
    {
        internal static string MapLabel(Map? map)
        {
            return map == null ? "—" : map.ToString();
        }

        internal static string HomeLabel(Map? map)
        {
            string label = map?.areaManager?.Home?.Label ?? "";
            return label.Length > 0
                ? label
                : AbysmalOrderedWorkText.T("AbysmalOrderedWork.Zone.SafeZones.Home", "Home");
        }

        internal static string SafeZoneLabelFor(string name, Map? map)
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

        internal static string ScopeTip(SafeZoneEditScope scope)
        {
            switch (scope)
            {
                case SafeZoneEditScope.MapOverride:
                    return AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.Zone.Manager.SafeZoneScopeMapOverride",
                        "Editing: this map's unique config (isolated to this map).");
                case SafeZoneEditScope.GlobalDefault:
                    return AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.Zone.Manager.SafeZoneScopeGlobalDefault",
                        "Editing: shared config (used by every linked map).");
                default:
                    return AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.Zone.Manager.SafeZoneScopeInherited",
                        "No map selected: safe-zone edits are unavailable.");
            }
        }

        /// <summary>Zone Manager safe-zone row tooltip: stored name, state legend and scope.</summary>
        internal static string ManagerSafeZoneTooltip(string name, Map? map,
            bool editable = true)
        {
            string label = SafeZoneLabelFor(name, map);
            Area? area = ZoneAssignmentService.ResolveSafeZoneArea(map, name);
            int cellCount = area != null ? area.TrueCount : 0;
            SafeZoneEntryState state = SafeZoneRules.ResolveEntryState(area != null,
                cellCount);
            string tooltip = label
                + "\n" + string.Format(AbysmalOrderedWorkText.T(
                    "AbysmalOrderedWork.Zone.Manager.SafeZoneNameLine", "Stored name: {0}"),
                    name ?? "")
                + "\n" + SafeZoneStateTip(state, label, cellCount)
                + "\n" + AbysmalOrderedWorkText.T("AbysmalOrderedWork.Zone.Manager.SafeZoneStateTip",
                    "Default = area exists on this map. Red = no area with this name exists on this map.")
                + "\n" + DragTipLine();
            tooltip += HomeTipLine(name);
            if (!editable)
            {
                tooltip += "\n" + ScopeTip(SafeZoneEditScope.InheritedReadOnly);
            }
            return tooltip;
        }

        /// <summary>Details Zone module pawn safe-zone row tooltip: label, state and Home note.</summary>
        internal static string PawnSafeZoneTooltip(string name, Map? map, bool canReorder)
        {
            string label = SafeZoneLabelFor(name, map);
            Area? area = ZoneAssignmentService.ResolveSafeZoneArea(map, name);
            int cellCount = area != null ? area.TrueCount : 0;
            SafeZoneEntryState state = SafeZoneRules.ResolveEntryState(area != null,
                cellCount);
            string tooltip = label
                + "\n" + SafeZoneStateTip(state, label, cellCount);
            if (canReorder)
            {
                tooltip += "\n" + DragTipLine();
            }
            return tooltip + HomeTipLine(name);
        }

        private static string SafeZoneStateTip(SafeZoneEntryState state, string label,
            int cellCount)
        {
            switch (state)
            {
                case SafeZoneEntryState.MissingZone:
                    return string.Format(AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.Zone.Manager.SafeZoneStateMissingZone",
                        "Missing zone: no area named \"{0}\" exists on this map."),
                        label);
                case SafeZoneEntryState.NoSpace:
                    return string.Format(AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.Zone.Manager.SafeZoneStateNoSpace",
                        "The area for \"{0}\" on this map has no cells (no space)."),
                        label);
                default:
                    return string.Format(AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.Zone.Manager.SafeZoneStateOk",
                        "Area \"{0}\" exists on this map ({1} cell(s)); list entry OK."),
                        label, cellCount);
            }
        }

        private static string DragTipLine()
        {
            return AbysmalOrderedWorkText.T("AbysmalOrderedWork.Zone.SafeZones.DragTip",
                "Left-drag to reorder; right-click to remove.");
        }

        private static string HomeTipLine(string? name)
        {
            return SafeZoneRules.IsHomeKey(name)
                ? "\n" + AbysmalOrderedWorkText.T("AbysmalOrderedWork.Zone.SafeZones.HomeTip",
                    "Home is the map's home area; removing it leaves the list empty until you add another zone.")
                : "";
        }
    }
}
