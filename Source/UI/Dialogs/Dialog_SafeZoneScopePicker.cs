using System;
using System.Collections.Generic;
using OrderedWork.Core;
using OrderedWork.Localization;
using OrderedWork.UI.Layout;
using UnityEngine;
using Verse;

namespace OrderedWork.UI
{
    /// <summary>
    /// R44 S64 / R47 S74: standard picker dialog for the safe-zone map link/scope
    /// control. It contains the map link toggle (unlink this map or link it back
    /// to the shared config) plus the two-phase reset actions (everything, pawns,
    /// pawn overrides on this map, map overrides). Each reset is disabled while
    /// its layer has nothing to reset. There is no source-map heir list. Clicking
    /// an action closes the dialog and the Zone Manager refreshes from callbacks.
    /// </summary>
    internal sealed class Dialog_SafeZoneScopePicker : Window
    {
        private const float ResetConfirmSeconds = 5f;
        private const float ActionRowHeight = UiSpacing.ControlHeight;

        private readonly List<SafeZoneScopeMenuEntry> actions =
            new List<SafeZoneScopeMenuEntry>();
        private readonly bool hasMap;
        private readonly Action<SafeZoneScopeMenuEntryKind> onAction;
        private SafeZoneScopeMenuEntryKind? armedReset;
        private float armedUntil;
        private bool initialSizeComputed;
        private Vector2 computedInitialSize;

        public Dialog_SafeZoneScopePicker(
            List<SafeZoneScopeMenuEntry> entries,
            bool hasMap,
            Action<SafeZoneScopeMenuEntryKind> onAction)
        {
            this.hasMap = hasMap;
            this.onAction = onAction;
            if (entries != null)
            {
                for (int i = 0; i < entries.Count; i++)
                {
                    SafeZoneScopeMenuEntry? entry = entries[i];
                    if (entry != null)
                    {
                        actions.Add(entry);
                    }
                }
            }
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
                    float maxLabel = UiPresetDialog.MeasureTextWidth(Title());
                    for (int i = 0; i < actions.Count; i++)
                    {
                        maxLabel = Math.Max(maxLabel, UiPresetDialog.MeasureTextWidth(
                            ActionLabel(actions[i], false)));
                        maxLabel = Math.Max(maxLabel, UiPresetDialog.MeasureTextWidth(
                            ActionLabel(actions[i], true)));
                    }
                    float rowWidth = PresetDialogMetrics.PickerRowWidth(maxLabel, null);
                    float contentWidth = rowWidth
                        + PresetDialogMetrics.BodyPadding * 2f;
                    float maxWidth = PresetDialogMetrics.MaxWindowWidthForScreen(
                        Verse.UI.screenWidth, PresetDialogMetrics.MaxWindowWidth);
                    float width = PresetDialogMetrics.WindowWidth(contentWidth,
                        StandardMargin, PresetDialogMetrics.MinWindowWidth, maxWidth);
                    float actionsHeight = actions.Count <= 0
                        ? 0f
                        : actions.Count * ActionRowHeight
                            + (actions.Count - 1) * PresetDialogMetrics.Gap;
                    float height = PresetDialogMetrics.HeaderHeight
                        + PresetDialogMetrics.BodyPadding * 2f + actionsHeight
                        + StandardMargin * 2f;
                    if (height < PresetDialogMetrics.MinWindowHeight)
                    {
                        height = PresetDialogMetrics.MinWindowHeight;
                    }
                    computedInitialSize = new Vector2(width, height);
                }
                return computedInitialSize;
            }
        }

        public override void DoWindowContents(Rect inRect)
        {
            if (armedReset.HasValue && Time.realtimeSinceStartup >= armedUntil)
            {
                armedReset = null;
            }
            Text.Font = GameFont.Small;
            UiPresetDialog.DrawFrame(inRect, Title(), null, out Rect content);
            UiRows rows = new UiRows(content, ActionRowHeight,
                PresetDialogMetrics.Gap);
            for (int i = 0; i < actions.Count; i++)
            {
                SafeZoneScopeMenuEntry entry = actions[i];
                Rect row = rows.Next();
                bool armed = armedReset.HasValue && armedReset.Value == entry.Kind;
                string label = ActionLabel(entry, armed);
                string? tooltip = ActionTooltip(entry, armed);
                Color? tint = entry.Kind == SafeZoneScopeMenuEntryKind.ToggleOverride
                    ? (entry.Selected ? UiColors.SelectionGreen : (Color?)null)
                    : (armed ? UiColors.ConfirmDanger : (Color?)null);
                if (UiButtonBar.ButtonEllipsis(row, label, entry.Enabled, tooltip, tint))
                {
                    HandleActionClick(entry);
                    return;
                }
            }
        }

        private void HandleActionClick(SafeZoneScopeMenuEntry entry)
        {
            if (!entry.Enabled)
            {
                return;
            }
            switch (entry.Kind)
            {
                case SafeZoneScopeMenuEntryKind.ToggleOverride:
                    onAction?.Invoke(entry.Kind);
                    Close();
                    return;
                case SafeZoneScopeMenuEntryKind.ResetAllOverrides:
                case SafeZoneScopeMenuEntryKind.ResetAllPawnOverrides:
                case SafeZoneScopeMenuEntryKind.ResetAllMapOverrides:
                case SafeZoneScopeMenuEntryKind.ResetPawnOverridesOnMap:
                    if (armedReset.HasValue && armedReset.Value == entry.Kind
                        && Time.realtimeSinceStartup < armedUntil)
                    {
                        armedReset = null;
                        onAction?.Invoke(entry.Kind);
                        Close();
                        return;
                    }
                    armedReset = entry.Kind;
                    armedUntil = Time.realtimeSinceStartup + ResetConfirmSeconds;
                    return;
            }
        }

        private string ActionLabel(SafeZoneScopeMenuEntry entry, bool armed)
        {
            switch (entry.Kind)
            {
                case SafeZoneScopeMenuEntryKind.ToggleOverride:
                    if (!hasMap)
                    {
                        return T("OrderedWork.Zone.Manager.ScopeNoMapOption",
                            "No map selected");
                    }
                    return entry.Selected
                        ? T("OrderedWork.Zone.Manager.ScopeDisableOverride",
                            "Link this map to shared config")
                        : T("OrderedWork.Zone.Manager.ScopeEnableOverride",
                            "Unlink this map (unique for this map)");
                case SafeZoneScopeMenuEntryKind.ResetAllOverrides:
                    return armed
                        ? T("OrderedWork.Zone.Manager.SafeZonesResetAllConfirm",
                            "Confirm reset everything")
                        : T("OrderedWork.Zone.Manager.SafeZonesResetAll",
                            "Reset everything");
                case SafeZoneScopeMenuEntryKind.ResetAllPawnOverrides:
                    return armed
                        ? T("OrderedWork.Zone.Manager.SafeZonesResetPawnsConfirm",
                            "Confirm reset all pawn overrides")
                        : T("OrderedWork.Zone.Manager.SafeZonesResetPawns",
                            "Reset all pawn overrides");
                case SafeZoneScopeMenuEntryKind.ResetAllMapOverrides:
                    return armed
                        ? T("OrderedWork.Zone.Manager.SafeZonesResetMapsConfirm",
                            "Confirm reset all map overrides")
                        : T("OrderedWork.Zone.Manager.SafeZonesResetMaps",
                            "Reset all map overrides");
                case SafeZoneScopeMenuEntryKind.ResetPawnOverridesOnMap:
                    return armed
                        ? T("OrderedWork.Zone.Manager.SafeZonesResetPawnMapConfirm",
                            "Confirm reset pawn overrides on this map")
                        : T("OrderedWork.Zone.Manager.SafeZonesResetPawnMap",
                            "Reset pawn overrides on this map");
                default:
                    return "";
            }
        }

        private string? ActionTooltip(SafeZoneScopeMenuEntry entry, bool armed)
        {
            switch (entry.Kind)
            {
                case SafeZoneScopeMenuEntryKind.ResetAllOverrides:
                    if (!entry.Enabled)
                    {
                        return T("OrderedWork.Zone.Manager.ScopeResetDisabledTip",
                            "There is nothing to reset.");
                    }
                    return armed
                        ? T("OrderedWork.Zone.Manager.SafeZonesResetAllArmed",
                            "Click the same reset option again within 5 seconds to reset all map and pawn overrides.")
                        : T("OrderedWork.Zone.Manager.ScopePickerResetTip",
                            "Requires a second click within 5 seconds to confirm.");
                case SafeZoneScopeMenuEntryKind.ResetAllPawnOverrides:
                    if (!entry.Enabled)
                    {
                        return T("OrderedWork.Zone.Manager.ScopeResetDisabledTip",
                            "There is nothing to reset.");
                    }
                    return armed
                        ? T("OrderedWork.Zone.Manager.SafeZonesResetPawnsArmed",
                            "Click the same reset option again within 5 seconds to reset all pawn overrides on every map.")
                        : T("OrderedWork.Zone.Manager.ScopePickerResetTip",
                            "Requires a second click within 5 seconds to confirm.");
                case SafeZoneScopeMenuEntryKind.ResetAllMapOverrides:
                    if (!entry.Enabled)
                    {
                        return T("OrderedWork.Zone.Manager.ScopeResetDisabledTip",
                            "There is nothing to reset.");
                    }
                    return armed
                        ? T("OrderedWork.Zone.Manager.SafeZonesResetMapsArmed",
                            "Click the same reset option again within 5 seconds to reset all map overrides.")
                        : T("OrderedWork.Zone.Manager.ScopePickerResetTip",
                            "Requires a second click within 5 seconds to confirm.");
                case SafeZoneScopeMenuEntryKind.ResetPawnOverridesOnMap:
                    if (!entry.Enabled)
                    {
                        return T("OrderedWork.Zone.Manager.ScopeResetDisabledTip",
                            "There is nothing to reset.");
                    }
                    return armed
                        ? T("OrderedWork.Zone.Manager.SafeZonesResetPawnMapArmed",
                            "Click the same reset option again within 5 seconds to reset every pawn's overrides on this map.")
                        : T("OrderedWork.Zone.Manager.ScopePickerResetTip",
                            "Requires a second click within 5 seconds to confirm.");
                default:
                    return null;
            }
        }

        private static string Title()
        {
            return T("OrderedWork.Zone.Manager.ScopePickerTitle", "Safe zone scope");
        }

        private static string T(string key, string fallback)
        {
            return OrderedWorkText.T(key, fallback);
        }
    }
}
