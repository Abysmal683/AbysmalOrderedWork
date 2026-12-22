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
    /// R46 S70: pawn-scoped scope picker for the Details Zone module. It offers
    /// the per-pawn per-map override toggle (enable copies the effective map
    /// list and enabled state; disable returns to inherit) and a two-phase
    /// reset of this pawn's overrides on the selected map. No global or
    /// cross-pawn actions are exposed here.
    /// </summary>
    internal sealed class Dialog_PawnZoneScopePicker : Window
    {
        private const float ResetConfirmSeconds = 5f;
        private const float ActionRowHeight = UiSpacing.ControlHeight;

        private readonly List<SafeZoneScopeMenuEntry> actions =
            new List<SafeZoneScopeMenuEntry>();
        private readonly Action<SafeZoneScopeMenuEntryKind> onAction;
        private SafeZoneScopeMenuEntryKind? armedReset;
        private float armedUntil;
        private bool initialSizeComputed;
        private Vector2 computedInitialSize;

        public Dialog_PawnZoneScopePicker(
            List<SafeZoneScopeMenuEntry> entries,
            Action<SafeZoneScopeMenuEntryKind> onAction)
        {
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
            if (entry.Kind != SafeZoneScopeMenuEntryKind.ResetPawnMapOverride)
            {
                onAction?.Invoke(entry.Kind);
                Close();
                return;
            }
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
        }

        private static string ActionLabel(SafeZoneScopeMenuEntry entry, bool armed)
        {
            switch (entry.Kind)
            {
                case SafeZoneScopeMenuEntryKind.ToggleOverride:
                    if (!entry.Enabled)
                    {
                        return T("OrderedWork.Zone.Manager.ScopeNoMapOption",
                            "No map selected");
                    }
                    return entry.Selected
                        ? T("OrderedWork.Zone.SafeZones.PawnScopeDisable",
                            "Disable override (inherit)")
                        : T("OrderedWork.Zone.SafeZones.PawnScopeEnable",
                            "Use own override for this map");
                case SafeZoneScopeMenuEntryKind.ResetPawnMapOverride:
                    return armed
                        ? T("OrderedWork.Zone.SafeZones.PawnScopeResetConfirm",
                            "Confirm reset this pawn's overrides on this map")
                        : T("OrderedWork.Zone.SafeZones.PawnScopeReset",
                            "Reset this pawn's overrides on this map");
                default:
                    return "";
            }
        }

        private static string? ActionTooltip(SafeZoneScopeMenuEntry entry, bool armed)
        {
            switch (entry.Kind)
            {
                case SafeZoneScopeMenuEntryKind.ToggleOverride:
                    return T("OrderedWork.Zone.SafeZones.PawnScopeToggleTip",
                        "Enabling copies this map's effective safe-zone list and enabled state into this pawn's own override; disabling links it back to the map config.");
                case SafeZoneScopeMenuEntryKind.ResetPawnMapOverride:
                    if (!entry.Enabled)
                    {
                        return T("OrderedWork.Zone.SafeZones.PawnScopeResetDisabledTip",
                            "This pawn has nothing to reset on this map.");
                    }
                    return armed
                        ? T("OrderedWork.Zone.SafeZones.PawnScopeResetArmed",
                            "Click the same reset option again within 5 seconds to clear this pawn's safe-zone and normal-zone overrides on this map.")
                        : T("OrderedWork.Zone.SafeZones.PawnScopeResetTip",
                            "Requires a second click within 5 seconds to confirm.");
                default:
                    return null;
            }
        }

        private static string Title()
        {
            return T("OrderedWork.Zone.PawnScopePickerTitle",
                "Pawn safe-zone scope");
        }

        private static string T(string key, string fallback)
        {
            return OrderedWorkText.T(key, fallback);
        }
    }
}
