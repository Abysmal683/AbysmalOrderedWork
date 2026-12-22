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
    /// R44 S64: standard picker dialog for the safe-zone scope/source control.
    /// The action area contains the per-map override toggle plus the two-phase
    /// reset actions (all overrides, pawns only, maps only). Source-map heirs are
    /// listed only while the current map inherits (no override); with an override
    /// the actions stay available and the heir list is omitted. Clicking an
    /// action or map closes the dialog (reset actions require a second click
    /// within five seconds) and the Zone Manager refreshes from the callbacks.
    /// </summary>
    internal sealed class Dialog_SafeZoneScopePicker : Window
    {
        private const float ResetConfirmSeconds = 5f;
        private const float ActionRowHeight = UiSpacing.ControlHeight;
        private const float HeadingHeight = UiSpacing.CompactRowHeight;
        private const float ListRowHeight = PresetDialogMetrics.RowHeight;
        private const float ListRowGap = PresetDialogMetrics.RowGap;

        private readonly List<SafeZoneScopeMenuEntry> actions =
            new List<SafeZoneScopeMenuEntry>();
        private readonly List<SafeZoneScopeEntry> sourceMaps =
            new List<SafeZoneScopeEntry>();
        private readonly bool hasMap;
        private readonly Action<SafeZoneScopeMenuEntryKind> onAction;
        private readonly Action<int> onSelectSourceMap;
        private readonly object scrollOwner = new object();
        private Vector2 scroll;
        private int selectedIndex = -1;
        private SafeZoneScopeMenuEntryKind? armedReset;
        private float armedUntil;
        private bool initialSizeComputed;
        private Vector2 computedInitialSize;

        internal struct SafeZoneScopeEntry
        {
            public int UniqueId;
            public string Label;
            public bool Selected;
        }

        public Dialog_SafeZoneScopePicker(
            List<SafeZoneScopeMenuEntry> entries,
            bool hasMap,
            Func<int, string> mapLabel,
            Action<SafeZoneScopeMenuEntryKind> onAction,
            Action<int> onSelectSourceMap)
        {
            this.hasMap = hasMap;
            this.onAction = onAction;
            this.onSelectSourceMap = onSelectSourceMap;
            if (entries != null)
            {
                for (int i = 0; i < entries.Count; i++)
                {
                    SafeZoneScopeMenuEntry? entry = entries[i];
                    if (entry == null)
                    {
                        continue;
                    }
                    if (entry.Kind == SafeZoneScopeMenuEntryKind.SelectSourceMap)
                    {
                        string label = mapLabel != null ? mapLabel(entry.MapUniqueId) : "";
                        sourceMaps.Add(new SafeZoneScopeEntry
                        {
                            UniqueId = entry.MapUniqueId,
                            Label = label ?? "",
                            Selected = entry.Selected
                        });
                    }
                    else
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
                    for (int i = 0; i < sourceMaps.Count; i++)
                    {
                        string label = sourceMaps[i].Label ?? "";
                        maxLabel = Math.Max(maxLabel,
                            UiPresetDialog.MeasureTextWidth(label));
                        maxLabel = Math.Max(maxLabel,
                            UiPresetDialog.MeasureTextWidth("✓ " + label));
                    }
                    float rowWidth = PresetDialogMetrics.PickerRowWidth(maxLabel, null);
                    float scrollbar = sourceMaps.Count > PresetDialogMetrics.MaxVisibleRows
                        ? PresetDialogMetrics.ScrollbarGutter
                        : 0f;
                    float contentWidth = rowWidth
                        + PresetDialogMetrics.BodyPadding * 2f + scrollbar;
                    float maxWidth = PresetDialogMetrics.MaxWindowWidthForScreen(
                        Verse.UI.screenWidth, PresetDialogMetrics.MaxWindowWidth);
                    float width = PresetDialogMetrics.WindowWidth(contentWidth,
                        StandardMargin, PresetDialogMetrics.MinWindowWidth, maxWidth);
                    float height = PresetDialogMetrics.HeaderHeight
                        + PresetDialogMetrics.BodyPadding * 2f + ContentHeight()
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

        private float ContentHeight()
        {
            float actionsHeight = actions.Count <= 0
                ? 0f
                : actions.Count * ActionRowHeight
                    + (actions.Count - 1) * PresetDialogMetrics.Gap;
            if (sourceMaps.Count == 0)
            {
                return actionsHeight;
            }
            float listHeight = PresetDialogMetrics.ListBodyHeight(sourceMaps.Count,
                PresetDialogMetrics.MaxVisibleRows, ListRowHeight, ListRowGap);
            return actionsHeight + PresetDialogMetrics.Gap + HeadingHeight
                + PresetDialogMetrics.Gap + listHeight;
        }

        public override void DoWindowContents(Rect inRect)
        {
            if (armedReset.HasValue && Time.realtimeSinceStartup >= armedUntil)
            {
                armedReset = null;
            }
            Text.Font = GameFont.Small;
            UiPresetDialog.DrawFrame(inRect, Title(), null, out Rect content);
            if (sourceMaps.Count > 0)
            {
                UiPresetDialog.HandleListKeys(sourceMaps.Count, ref selectedIndex);
                if (UiPresetDialog.TryConsumeConfirm())
                {
                    PickSelectedMap();
                    return;
                }
            }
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
            if (sourceMaps.Count == 0)
            {
                return;
            }
            Rect heading = rows.Next(HeadingHeight);
            WorkPanel.DrawRowText(heading,
                T("OrderedWork.Zone.Manager.ScopePickerInheritFrom", "Source map"));
            Rect listRect = rows.Remaining;
            if (listRect.height <= 0f)
            {
                return;
            }
            UiScrollPane.Draw(listRect, ref scroll,
                Mathf.Max(listRect.height,
                    PresetDialogMetrics.ListContentHeight(sourceMaps.Count,
                        ListRowHeight, ListRowGap)),
                scrollOwner, delegate(Rect view)
                {
                    for (int i = 0; i < sourceMaps.Count; i++)
                    {
                        SafeZoneScopeEntry choice = sourceMaps[i];
                        Rect row = new Rect(0f, i * (ListRowHeight + ListRowGap),
                            view.width, ListRowHeight);
                        string label = (choice.Selected ? "✓ " : "")
                            + (choice.Label ?? "");
                        PresetRowHit hit = UiPresetDialog.DrawPickerRow(row, i,
                            label, null, i == selectedIndex,
                            T("OrderedWork.Zone.Manager.ScopePickerMapTip",
                                "Inherit safe-zone defaults from this map."),
                            null);
                        if (hit.Kind == PresetRowHitKind.Select
                            || hit.Kind == PresetRowHitKind.Activate)
                        {
                            selectedIndex = i;
                            PickMap(choice);
                            return;
                        }
                    }
                }, true, 0f, false);
        }

        private void HandleActionClick(SafeZoneScopeMenuEntry entry)
        {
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

        private void PickSelectedMap()
        {
            if (selectedIndex < 0 || selectedIndex >= sourceMaps.Count)
            {
                return;
            }
            PickMap(sourceMaps[selectedIndex]);
        }

        private void PickMap(SafeZoneScopeEntry choice)
        {
            onSelectSourceMap?.Invoke(choice.UniqueId);
            Close();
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
                    if (!entry.Enabled)
                    {
                        return T("OrderedWork.Zone.Manager.ScopeSourceOverrideDisabled",
                            "Source map cannot use an override");
                    }
                    return entry.Selected
                        ? T("OrderedWork.Zone.Manager.ScopeDisableOverride",
                            "Disable override (inherit)")
                        : T("OrderedWork.Zone.Manager.ScopeEnableOverride",
                            "Use own override for this map");
                case SafeZoneScopeMenuEntryKind.ResetAllOverrides:
                    return armed
                        ? T("OrderedWork.Zone.Manager.SafeZonesResetAllConfirm",
                            "Confirm reset all overrides")
                        : T("OrderedWork.Zone.Manager.SafeZonesResetAll",
                            "Reset all overrides");
                case SafeZoneScopeMenuEntryKind.ResetAllPawnOverrides:
                    return armed
                        ? T("OrderedWork.Zone.Manager.SafeZonesResetPawnsConfirm",
                            "Confirm reset pawns")
                        : T("OrderedWork.Zone.Manager.SafeZonesResetPawns",
                            "Reset pawns");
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
                    return armed
                        ? T("OrderedWork.Zone.Manager.SafeZonesResetAllArmed",
                            "Click the same reset option again within 5 seconds to reset all map and pawn overrides.")
                        : T("OrderedWork.Zone.Manager.ScopePickerResetTip",
                            "Requires a second click within 5 seconds to confirm.");
                case SafeZoneScopeMenuEntryKind.ResetAllPawnOverrides:
                    return armed
                        ? T("OrderedWork.Zone.Manager.SafeZonesResetPawnsArmed",
                            "Click the same reset option again within 5 seconds to reset pawn own lists and enable overrides.")
                        : T("OrderedWork.Zone.Manager.ScopePickerResetTip",
                            "Requires a second click within 5 seconds to confirm.");
                case SafeZoneScopeMenuEntryKind.ResetAllMapOverrides:
                    return armed
                        ? T("OrderedWork.Zone.Manager.SafeZonesResetMapsArmed",
                            "Click the same reset option again within 5 seconds to reset all map overrides.")
                        : T("OrderedWork.Zone.Manager.ScopePickerResetTip",
                            "Requires a second click within 5 seconds to confirm.");
                case SafeZoneScopeMenuEntryKind.ResetPawnOverridesOnMap:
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
