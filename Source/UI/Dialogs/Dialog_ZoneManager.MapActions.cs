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
        /// <summary>Map selector and follow-map-view switch row of the header.</summary>
        private void DrawMapRow(Rect mapRow)
        {
            string mapLabel = T("AbysmalOrderedWork.Common.Map", "Map");
            float mapLabelWidth = UiSpacing.FitLabelWidth(Text.CalcSize(mapLabel).x,
                Mathf.Max(0f, mapRow.width * 0.35f));
            WorkPanel.DrawRowText(new Rect(mapRow.x, mapRow.y, mapLabelWidth, mapRow.height),
                mapLabel);
            string followOnOff = followMapView
                ? T("AbysmalOrderedWork.Zone.Manager.SafeZonesSwitchOn", "On")
                : T("AbysmalOrderedWork.Zone.Manager.SafeZonesSwitchOff", "Off");
            string followLabel = string.Format(T(
                "AbysmalOrderedWork.Zone.Manager.FollowMapLabel", "Follow map view: {0}"),
                followOnOff);
            float followWidth = ZoneManagerMetrics.MapRowFollowWidth(mapRow.width,
                mapLabelWidth, Text.CalcSize(followLabel).x);
            Rect followRect = new Rect(mapRow.xMax - followWidth, mapRow.y, followWidth,
                mapRow.height);
            float mapButtonWidth = ZoneManagerMetrics.MapRowMapButtonWidth(
                mapRow.width, mapLabelWidth, followWidth);
            Rect mapButton = new Rect(mapRow.x + mapLabelWidth + UiSpacing.Pad, mapRow.y,
                mapButtonWidth, mapRow.height);
            if (UiButtonBar.ButtonEllipsis(mapButton, ZoneUiText.MapLabel(selectedMap),
                Find.Maps != null && Find.Maps.Count > 0,
                T("AbysmalOrderedWork.Zone.SelectMapTip", "Choose the map whose zones you want to manage.")))
            {
                ShowMapMenu();
            }
            if (UiButtonBar.ButtonEllipsis(followRect, followLabel, true,
                T("AbysmalOrderedWork.Zone.Manager.FollowMapTip",
                    "When on, selecting another map in this panel moves the game view/camera to that map. Turning it on jumps to the currently selected panel map when it is not already the current map. Off leaves the camera untouched."),
                followMapView ? UiColors.SelectionGreen : (Color?)null))
            {
                ToggleFollowMapView();
            }
        }

        private void DrawActionButtons(Rect row, ZoneListEntry? selected, Area? area)
        {
            Rect[] slots = BuildActionSlots(row);
            bool hasSelection = selected != null;
            string renameLabel = T("AbysmalOrderedWork.Zone.Rename", "Rename");
            string colorLabel = T("AbysmalOrderedWork.Zone.Manager.Color", "Color");
            string deleteLabel = T("AbysmalOrderedWork.Common.Delete", "Delete");
            bool canRename = selected != null && area != null
                && ZonePolicyRules.CanRenameZone(selected.Kind);
            if (UiButtonBar.ButtonEllipsis(slots[0], renameLabel, canRename,
                canRename
                    ? T("AbysmalOrderedWork.Zone.RenameTip", "Rename the selected zone.")
                    : hasSelection
                        ? T("AbysmalOrderedWork.Zone.Manager.AreaActionUnavailableTip",
                            "This action is not available for the selected zone.")
                        : T("AbysmalOrderedWork.Zone.Manager.SelectZoneTip", "Select a zone first.")))
            {
                BeginRename(selected, area);
            }

            bool canChangeColor = selected != null && area != null
                && ZonePolicyRules.CanColorZone(selected.Kind);
            if (UiButtonBar.ButtonEllipsis(slots[1], colorLabel, canChangeColor,
                canChangeColor
                    ? T("AbysmalOrderedWork.Zone.Manager.ColorTip",
                        "Choose the color of the selected zone.")
                    : hasSelection
                        ? T("AbysmalOrderedWork.Zone.Manager.AreaActionUnavailableTip",
                            "This action is not available for the selected zone.")
                        : T("AbysmalOrderedWork.Zone.Manager.SelectZoneTip", "Select a zone first.")))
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
                    ? T("AbysmalOrderedWork.Zone.DeleteTip",
                        "Delete the selected zone after reassigning affected pawns.")
                    : hasSelection
                        ? T("AbysmalOrderedWork.Zone.OnlyAllowedTip",
                            "Only allowed zones can be deleted; Home cannot be deleted.")
                        : T("AbysmalOrderedWork.Zone.Manager.SelectZoneTip", "Select a zone first."),
                canDelete ? UiColors.ConfirmDanger : (Color?)null))
            {
                OpenDeleteDialog(selected, area);
            }

            bool canUseArea = ZoneAssignmentService.CanUseAreaActions(area);
            string disabledTip = DisabledAreaActionTip(selected, area);
            if (UiButtonBar.ButtonEllipsis(slots[3],
                T("AbysmalOrderedWork.Zone.Manager.Expand", "Expand"), canUseArea,
                canUseArea
                    ? T("AbysmalOrderedWork.Zone.Manager.ExpandTip",
                        "Minimize the window while the vanilla expand-area designator is active; it returns automatically when the action ends.")
                    : disabledTip))
            {
                ActivateDesignator(selected, area, true);
            }
            if (UiButtonBar.ButtonEllipsis(slots[4],
                T("AbysmalOrderedWork.Zone.Manager.Reduce", "Reduce"), canUseArea,
                canUseArea
                    ? T("AbysmalOrderedWork.Zone.Manager.ReduceTip",
                        "Minimize the window while the vanilla remove-from-area designator is active; it returns automatically when the action ends.")
                    : disabledTip))
            {
                ActivateDesignator(selected, area, false);
            }
            if (UiButtonBar.ButtonEllipsis(slots[5],
                T("AbysmalOrderedWork.Zone.Manager.Invert", "Invert"), canUseArea,
                canUseArea
                    ? T("AbysmalOrderedWork.Zone.Manager.InvertTip",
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
                options.Add(new FloatMenuOption(T("AbysmalOrderedWork.Zone.Rename", "Rename"),
                    delegate { BeginRename(entry, area); }));
            }
            if (ZonePolicyRules.CanColorZone(entry.Kind))
            {
                options.Add(new FloatMenuOption(T("AbysmalOrderedWork.Zone.Manager.Color", "Color"),
                    delegate { OpenColorPicker(entry); }));
            }
            if (ZonePolicyRules.CanDeleteZone(entry.Kind))
            {
                options.Add(new FloatMenuOption(T("AbysmalOrderedWork.Common.Delete", "Delete"),
                    delegate { OpenDeleteDialog(entry, area); }));
            }
            if (area != null && ZonePolicyRules.CanUseAreaActions(entry.Kind))
            {
                options.Add(new FloatMenuOption(
                    T("AbysmalOrderedWork.Zone.Manager.Expand", "Expand"),
                    delegate { ActivateDesignator(entry, area, true); }));
                options.Add(new FloatMenuOption(
                    T("AbysmalOrderedWork.Zone.Manager.Reduce", "Reduce"),
                    delegate { ActivateDesignator(entry, area, false); }));
                options.Add(new FloatMenuOption(
                    T("AbysmalOrderedWork.Zone.Manager.Invert", "Invert"),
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
            if (map != null && AbysmalOrderedWorkSettings.SafeZoneFeatureEnabled)
            {
                options.Add(new FloatMenuOption(isSafe
                    ? T("AbysmalOrderedWork.Zone.Manager.RemoveSafeZone", "Remove safe zone")
                    : T("AbysmalOrderedWork.Zone.Manager.MakeSafeZone", "Make safe zone"),
                    delegate { ToggleSafeZoneMembership(entry, map, safeZones); }));
            }
            if (area != null && map != null)
            {
                Area capturedArea = area;
                options.Add(new FloatMenuOption(
                    T("AbysmalOrderedWork.Zone.Manager.AssignAll", "Assign to all pawns in map"),
                    delegate { ZoneAssignmentService.ApplyToAllPawnsInMap(map, capturedArea); }));
            }
            if (options.Count == 0)
            {
                return;
            }
            Find.WindowStack.Add(new FloatMenu(options));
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

        private static string DisabledAreaActionTip(ZoneListEntry? selected, Area? area)
        {
            if (selected == null)
            {
                return T("AbysmalOrderedWork.Zone.Manager.SelectZoneTip", "Select a zone first.");
            }
            if (area == null)
            {
                return T("AbysmalOrderedWork.Zone.Manager.MissingArea",
                    "No area exists on this map for this zone.");
            }
            if (!ZonePolicyRules.CanUseAreaActions(ZoneAssignmentService.KindOf(area)))
            {
                return T("AbysmalOrderedWork.Zone.Manager.AreaActionUnavailableTip",
                    "This action is not available for the selected zone.");
            }
            if (!ZoneAssignmentService.CanUseAreaActions(area))
            {
                return T("AbysmalOrderedWork.Zone.Manager.NotCurrentMapTip",
                    "Switch to this map before using expand, reduce or invert.");
            }
            return T("AbysmalOrderedWork.Zone.Manager.AreaActionUnavailableTip",
                "This action is not available for the selected zone.");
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
            string label = T("AbysmalOrderedWork.Zone.Manager.ApplyAllNormal",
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
                return T("AbysmalOrderedWork.Zone.Manager.NoMapTip", "No map is available.");
            }
            string scopeTip = SafeZoneRules.ApplyAllNormalZoneAffectsLinkedMaps(
                SafeZoneStore.HasMapOverride(map.uniqueID))
                ? T("AbysmalOrderedWork.Zone.Manager.ApplyAllNormalLinkedTip",
                    "This map is linked to the shared config: assigning changes the shared normal zone of every colonist, so every linked map follows. Use \"Unlink & assign all\" to create a per-map override only here.")
                : T("AbysmalOrderedWork.Zone.Manager.ApplyAllNormalUnlinkedTip",
                    "This map is unlinked (unique): assigning only changes this map's per-pawn normal-zone overrides; linked maps stay unchanged.");
            return T("AbysmalOrderedWork.Zone.Manager.ApplyAllNormalTip",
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
                ShowTransientWarning(T("AbysmalOrderedWork.Zone.Manager.ApplyAllNormalNoPawns",
                    "No pawns were updated."));
                return;
            }
            string zoneLabel = area != null && !string.IsNullOrEmpty(area.Label)
                ? area.Label
                : T("AbysmalOrderedWork.Common.Unrestricted", "Unrestricted");
            SafeZoneTriggers.Notify(SafeZoneTrigger.Manual, map);
            Messages.Message(string.Format(T("AbysmalOrderedWork.Zone.Manager.ApplyAllNormalDone",
                "Assigned {0} to {1} pawn(s) on {2}."), zoneLabel, count,
                ZoneUiText.MapLabel(map)), MessageTypeDefOf.TaskCompletion, false);
        }

        private void ShowMapMenu()
        {
            List<FloatMenuOption> options = new List<FloatMenuOption>();
            if (Find.Maps != null)
            {
                foreach (Map map in Find.Maps)
                {
                    Map captured = map;
                    options.Add(new FloatMenuOption(ZoneUiText.MapLabel(captured), delegate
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
                        maxText, contentHeight, StandardMargin, Verse.UI.screenWidth,
                        screenHeight: Verse.UI.screenHeight);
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
                : AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.Unrestricted", "Unrestricted");
            if (UiButtonBar.ButtonEllipsis(buttonRect, zoneName, true,
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Zone.Manager.ApplyAllNormalZoneTip",
                    "Click to choose an area of this map, including Unrestricted (none).")))
            {
                Find.WindowStack.Add(new Dialog_ZonePicker(map,
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Zone.Manager.ApplyAllNormalPickerTitle",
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
            return string.Format(AbysmalOrderedWorkText.T(
                "AbysmalOrderedWork.Zone.Manager.ApplyAllNormalMap", "Map: {0}"),
                map.ToString());
        }

        private string WarningText()
        {
            return mode == NormalZoneApplyAllMode.SharedLinked
                ? AbysmalOrderedWorkText.T("AbysmalOrderedWork.Zone.Manager.ApplyAllNormalLinkedWarning",
                    "Warning: this map is linked to the shared config. \"Assign all\" changes the shared normal zone of every colonist, so every linked map follows. Use \"Unlink & assign all\" to create a per-map override only here.")
                : AbysmalOrderedWorkText.T("AbysmalOrderedWork.Zone.Manager.ApplyAllNormalUnlinkedWarning",
                    "This map is unlinked (unique): assigning only changes this map's per-pawn normal-zone overrides; linked maps stay unchanged.");
        }

        private static string AssignLabel()
        {
            return AbysmalOrderedWorkText.T("AbysmalOrderedWork.Zone.Manager.ApplyAllNormalAssign",
                "Assign all");
        }

        private string AssignTip()
        {
            return mode == NormalZoneApplyAllMode.SharedLinked
                ? AbysmalOrderedWorkText.T("AbysmalOrderedWork.Zone.Manager.ApplyAllNormalAssignSharedTip",
                    "Shared scope: assigns this area to every colonist of this map and changes the shared normal zone, so every linked map follows.")
                : AbysmalOrderedWorkText.T("AbysmalOrderedWork.Zone.Manager.ApplyAllNormalAssignMapTip",
                    "This map only: writes per-pawn per-map overrides on this map; linked maps keep their shared normal zone.");
        }

        private static string UnlinkLabel()
        {
            return AbysmalOrderedWorkText.T("AbysmalOrderedWork.Zone.Manager.ApplyAllNormalUnlink",
                "Unlink & assign all");
        }

        private string UnlinkTip()
        {
            return mode == NormalZoneApplyAllMode.SharedLinked
                ? AbysmalOrderedWorkText.T("AbysmalOrderedWork.Zone.Manager.ApplyAllNormalUnlinkTip",
                    "Unlinks this map and creates per-pawn per-map normal-zone overrides on this map only; linked maps keep their shared normal zone unchanged.")
                : AbysmalOrderedWorkText.T("AbysmalOrderedWork.Zone.Manager.ApplyAllNormalUnlinkUnlinkedTip",
                    "This map is already unlinked: this only writes overrides on this map; linked maps stay unchanged.");
        }

        private static string ZoneLabel()
        {
            return AbysmalOrderedWorkText.T("AbysmalOrderedWork.Zone.Manager.ApplyAllNormalZoneLabel",
                "Area:");
        }

        private static string Title()
        {
            return AbysmalOrderedWorkText.T("AbysmalOrderedWork.Zone.Manager.ApplyAllNormalTitle",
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
                    string title = AbysmalOrderedWorkText.T("AbysmalOrderedWork.Zone.DeleteTitle", "Delete zone");
                    string message = string.Format(
                        AbysmalOrderedWorkText.T("AbysmalOrderedWork.Zone.DeleteConfirm", "Delete zone \"{0}\"?"),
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
                        contentHeight, StandardMargin, Verse.UI.screenWidth,
                        screenHeight: Verse.UI.screenHeight);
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
            string title = AbysmalOrderedWorkText.T("AbysmalOrderedWork.Zone.DeleteTitle", "Delete zone");
            string message = string.Format(
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Zone.DeleteConfirm", "Delete zone \"{0}\"?"),
                label);
            UiPresetDialog.DrawFrame(inRect, title, null, out Rect content);
            Rect messageRow = new Rect(content.x, content.y, content.width,
                PresetDialogMetrics.MessageRowHeight);
            UiPresetDialog.DrawMessage(messageRow, message);
            Rect headingRow = new Rect(content.x, messageRow.yMax + PresetDialogMetrics.Gap,
                content.width, UiSpacing.CompactRowHeight);
            string heading = string.Format(
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Zone.AffectedPawns", "Affected pawns ({0})"),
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
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.Cancel", "Cancel"),
                    null, true, null, PresetDialogMetrics.FooterButtonWidth),
                UiPresetDialog.Button(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.Delete", "Delete"),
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
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Zone.NoAffectedPawns",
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
            string labelText = AbysmalOrderedWorkText.T("AbysmalOrderedWork.Zone.ReassignTo", "Reassign to:");
            float labelWidth = UiSpacing.FitLabelWidth(Text.CalcSize(labelText).x,
                Mathf.Max(0f, row.width * 0.5f));
            Rect labelRect = new Rect(row.x, row.y, labelWidth, row.height);
            WorkPanel.DrawRowText(labelRect, labelText);
            Rect buttonRect = new Rect(labelRect.xMax + UiSpacing.Pad, row.y,
                Mathf.Max(0f, row.width - labelWidth - UiSpacing.Pad), row.height);
            bool canReassign = ZonePolicyRules.CanReassignOnDelete(affectedPawns.Count);
            string targetLabel = replacement == null
                ? AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.Unrestricted", "Unrestricted")
                : (replacement.Label ?? "");
            string tip = canReassign
                ? AbysmalOrderedWorkText.T("AbysmalOrderedWork.Zone.ReassignTip",
                    "Pawns using this zone are reassigned to this target before the zone is deleted.")
                : AbysmalOrderedWorkText.T("AbysmalOrderedWork.Zone.ReassignDisabledTip",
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
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.Unrestricted", "Unrestricted"),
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
