using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OrderedWork.Config;
using OrderedWork.Core;
using OrderedWork.Services;
using OrderedWork.UI;
using OrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;

namespace OrderedWork
{
    public partial class OrderedWorkMod : Mod
    {
        private static void DrawLogCategory(Listing_Standard list, string key, string fallback,
            OrderedWorkLogCategory category, string? tooltipKey = null,
            string? tooltipFallback = null)
        {
            bool enabled = OrderedWorkLogRouting.IsEnabled(Settings.logCategories, category);
            bool previous = enabled;
            if (string.IsNullOrEmpty(tooltipKey))
            {
                list.CheckboxLabeled(ConfigText(key, fallback), ref enabled);
            }
            else
            {
                Rect row = list.GetRect(24f);
                Widgets.CheckboxLabeled(row, ConfigText(key, fallback), ref enabled);
                TooltipHandler.TipRegion(row,
                    ConfigText(tooltipKey!, tooltipFallback ?? ""));
            }
            if (enabled != previous)
            {
                Settings.logCategories = enabled
                    ? Settings.logCategories | (int)category
                    : Settings.logCategories & ~(int)category;
            }
        }

        private static void DrawSafeZoneWeightSlider(Listing_Standard list, ref int value,
            string label, string tooltip)
        {
            value = SafeZoneWeights.Clamp(value);
            Rect row = list.GetRect(UiSpacing.ControlHeight);
            TooltipHandler.TipRegion(row, tooltip);
            value = Mathf.RoundToInt(Widgets.HorizontalSlider(row, value,
                SafeZoneWeights.MinWeight, SafeZoneWeights.MaxWeight, true, label));
            value = SafeZoneWeights.Clamp(value);
        }

        /// <summary>
        /// Shared primary/tool control status for the settings tab and the
        /// Equipment gizmo tooltip. The pure rule owns the decision; this only
        /// maps its flags to localized lines.
        /// </summary>
        internal static string PrimaryControlStatusText()
        {
            PrimaryControlState state =
                SimpleSidearmsCompat.CurrentPrimaryControlState();
            if (state.Conflict)
            {
                return ConfigText("OrderedWork.Equipment.PrimaryControlWarning",
                    "Warning: Ordered Work and Simple Sidearms both manage the primary weapon/tool. Disable Simple Sidearms' own weapon/tool management to avoid conflicts, or switch Automatic primary/tool to Secondary or Off.");
            }
            if (state.Info)
            {
                if (state.AutomaticOff)
                {
                    return ConfigText("OrderedWork.Equipment.PrimaryControlOff",
                        "Automatic primary/tool switching is off: Ordered Work will not change the primary automatically. Equip now and manual equips still work.");
                }
                if (state.SidearmsOwnsPrimary)
                {
                    return ConfigText("OrderedWork.Equipment.PrimaryControlSidearms",
                        "Simple Sidearms owns the primary weapon/tool choice (Secondary mode with Simple Sidearms loaded).");
                }
            }
            return "";
        }

        private static void DrawPrimaryControlMode(Listing_Standard list,
            ref PrimaryControlMode mode)
        {
            list.Label(ConfigText("OrderedWork.Config.General.EquipmentPrimaryMode",
                "Automatic primary/tool: Off / Secondary / Primary"));
            Rect row = list.GetRect(UiSpacing.ControlHeight);
            float gap = UiSpacing.Pad;
            float buttonWidth = Mathf.Max(0f, (row.width - gap * 2f) / 3f);
            DrawPrimaryControlModeButton(new Rect(row.x, row.y, buttonWidth, row.height),
                PrimaryControlMode.Off, ref mode);
            DrawPrimaryControlModeButton(
                new Rect(row.x + buttonWidth + gap, row.y, buttonWidth, row.height),
                PrimaryControlMode.Secondary, ref mode);
            DrawPrimaryControlModeButton(
                new Rect(row.x + (buttonWidth + gap) * 2f, row.y, buttonWidth, row.height),
                PrimaryControlMode.Primary, ref mode);
        }

        private static void DrawPrimaryControlModeButton(Rect rect,
            PrimaryControlMode option, ref PrimaryControlMode mode)
        {
            Color? tint = mode == option ? UiColors.SelectionGreen : (Color?)null;
            if (UiButtonBar.Button(rect, PrimaryControlModeLabel(option), true,
                PrimaryControlModeTooltip(option), tint))
            {
                mode = option;
            }
        }

        private static string PrimaryControlModeLabel(PrimaryControlMode mode)
        {
            switch (mode)
            {
                case PrimaryControlMode.Off:
                    return ConfigText(
                        "OrderedWork.Config.General.EquipmentPrimaryModeOff", "Off");
                case PrimaryControlMode.Primary:
                    return ConfigText(
                        "OrderedWork.Config.General.EquipmentPrimaryModePrimary",
                        "Primary");
                default:
                    return ConfigText(
                        "OrderedWork.Config.General.EquipmentPrimaryModeSecondary",
                        "Secondary");
            }
        }

        private static string PrimaryControlModeTooltip(PrimaryControlMode mode)
        {
            switch (mode)
            {
                case PrimaryControlMode.Off:
                    return ConfigText(
                        "OrderedWork.Config.General.EquipmentPrimaryModeOffTip",
                        "Off: no automatic primary or work-tool selection or switching anywhere (pre-work, autonomy, restore and plans). Equip now, the equip primary button, queued intent and manual equips still work.");
                case PrimaryControlMode.Primary:
                    return ConfigText(
                        "OrderedWork.Config.General.EquipmentPrimaryModePrimaryTip",
                        "Primary: Ordered Work keeps its own primary weapon/tool choice even when Simple Sidearms is loaded. Disable Simple Sidearms' own weapon/tool management to avoid conflicts.");
                default:
                    return ConfigText(
                        "OrderedWork.Config.General.EquipmentPrimaryModeSecondaryTip",
                        "Secondary: enabled but subordinate to another managing mod. With Simple Sidearms loaded, Simple Sidearms owns the primary weapon/tool choice and Ordered Work yields to it. Without Simple Sidearms, Ordered Work manages primary normally.");
            }
        }

        private static void DrawHuntingWeaponMode(Listing_Standard list,
            ref HuntingWeaponMode mode)
        {
            list.Label(ConfigText("OrderedWork.Config.General.HuntingWeaponMode",
                "Hunting policy: Vanilla / Search ranged / Melee fallback"));
            Rect row = list.GetRect(UiSpacing.ControlHeight);
            float gap = UiSpacing.Pad;
            float buttonWidth = Mathf.Max(0f, (row.width - gap * 2f) / 3f);
            DrawHuntingWeaponModeButton(new Rect(row.x, row.y, buttonWidth, row.height),
                HuntingWeaponMode.Vanilla, ref mode);
            DrawHuntingWeaponModeButton(
                new Rect(row.x + buttonWidth + gap, row.y, buttonWidth, row.height),
                HuntingWeaponMode.SearchRanged, ref mode);
            DrawHuntingWeaponModeButton(
                new Rect(row.x + (buttonWidth + gap) * 2f, row.y, buttonWidth, row.height),
                HuntingWeaponMode.MeleeFallback, ref mode);
        }

        private static void DrawHuntingWeaponModeButton(Rect rect,
            HuntingWeaponMode option, ref HuntingWeaponMode mode)
        {
            Color? tint = mode == option ? UiColors.SelectionGreen : (Color?)null;
            if (UiButtonBar.Button(rect, HuntingWeaponModeLabel(option), true,
                HuntingWeaponModeTooltip(option), tint))
            {
                mode = option;
            }
        }

        private static string HuntingWeaponModeLabel(HuntingWeaponMode mode)
        {
            switch (mode)
            {
                case HuntingWeaponMode.Vanilla:
                    return ConfigText(
                        "OrderedWork.Config.General.HuntingWeaponModeVanilla",
                        "Vanilla");
                case HuntingWeaponMode.MeleeFallback:
                    return ConfigText(
                        "OrderedWork.Config.General.HuntingWeaponModeMeleeFallback",
                        "Melee fallback");
                default:
                    return ConfigText(
                        "OrderedWork.Config.General.HuntingWeaponModeSearchRanged",
                        "Search ranged");
            }
        }

        private static string HuntingWeaponModeTooltip(HuntingWeaponMode mode)
        {
            switch (mode)
            {
                case HuntingWeaponMode.Vanilla:
                    return ConfigText(
                        "OrderedWork.Config.General.HuntingWeaponModeVanillaTip",
                        "Vanilla: no custom hunting weapon search. Hunters use vanilla rules and Ordered Work only dresses them for the WorkType normally.");
                case HuntingWeaponMode.MeleeFallback:
                    return ConfigText(
                        "OrderedWork.Config.General.HuntingWeaponModeMeleeFallbackTip",
                        "Melee fallback: searches for the same valid ranged weapon first; if none is found, allows melee or unarmed hunting.");
                default:
                    return ConfigText(
                        "OrderedWork.Config.General.HuntingWeaponModeSearchRangedTip",
                        "Search ranged: finds the valid ranged weapon with the greatest effective range in the search area (inventory, worn, ground, storage, containers and anchors), excluding grenades, launchers, explosive, single-use and conditional weapons. If none is found, cancels the hunt with a per-pawn backoff until the next attempt.");
            }
        }

        private void DrawGeneralTab(Listing_Standard list)
        {
            if (DrawSettingsSection(list, "general-core",
                ConfigText("OrderedWork.Config.General.GeneralSection", "General")))
            {
                list.Label(ConfigText("OrderedWork.Config.General.RestartNotice",
                    "Ordered Work (Core) - changes apply on restart."));
                string version = Content != null && Content.ModMetaData != null
                    ? Content.ModMetaData.ModVersion
                    : ConfigText("OrderedWork.Config.General.Unknown", "unknown");
                list.Label(string.Format(ConfigText("OrderedWork.Config.General.Version", "Mod version: {0}"), version));
                list.Gap(UiSpacing.RowPadding);
                list.CheckboxLabeled(
                    ConfigText("OrderedWork.Config.General.AutoRecommend", "Auto recommend new colony"),
                    ref Settings.autoRecommendNewColony,
                    ConfigText("OrderedWork.Config.General.AutoRecommendTip", "On: new/default colonies and new pawns get a skill recommendation applied. Off: copy the current vanilla order instead; the top Recommend button still works."));
                list.CheckboxLabeled(
                    ConfigText("OrderedWork.Config.General.KeepDestroyed", "Keep orders for destroyed pawns"),
                    ref Settings.keepDestroyedPawnOrders,
                    ConfigText("OrderedWork.Config.General.KeepDestroyedTip", "Off: remove the pawn entry when the game no longer remembers it. On: keep it for mods that can return fully deleted pawns."));
            }
            list.Gap(UiSpacing.MediumLarge);

            if (DrawSettingsSection(list, "general-work-control",
                ConfigText("OrderedWork.Config.General.WorkControlSection", "Work Control")))
            {
                list.CheckboxLabeled(
                    ConfigText("OrderedWork.Config.General.AutoHideScrollbars", "Auto-hide scrollbars"),
                    ref Settings.autoHideScrollbars,
                    ConfigText("OrderedWork.Config.General.AutoHideScrollbarsTip", "Show Work Control scrollbars only while hovering or scrolling, so the matrix keeps its space."));
                list.CheckboxLabeled(
                    ConfigText("OrderedWork.Config.General.WorkControlDragGap",
                        "Show Work Control drag slot body"),
                    ref Settings.workControlDragSlotBody,
                    ConfigText("OrderedWork.Config.General.WorkControlDragGapTip",
                        "On: Work Control card drags open a phantom slot gap at the drop position. Off: show an insertion line only. Independent from the apparel drag setting."));
                list.CheckboxLabeled(
                    ConfigText("OrderedWork.Config.General.WorkControlZoneColumn",
                        "Show Work Control zone column"),
                    ref Settings.workControlZoneColumn,
                    ConfigText("OrderedWork.Config.General.WorkControlZoneColumnTip",
                        "On: Work Control shows a per-pawn zone column with a zone picker per pawn and an Apply to all header. Off: the default layout without the zone column."));
                DrawSettingsSlider(list, ref Settings.focusPriorityColumns,
                    HourFocusStack.MinPriorityColumns, HourFocusStack.MaxPriorityColumns,
                    string.Format(ConfigText("OrderedWork.Config.General.FocusPriorityColumns",
                        "Focus priority columns: {0}"),
                        HourFocusStack.ClampPriorityColumns(Settings.focusPriorityColumns)));
                Settings.focusPriorityColumns = HourFocusStack.ClampPriorityColumns(Settings.focusPriorityColumns);
            }
            list.Gap(UiSpacing.MediumLarge);

            if (DrawSettingsSection(list, "general-safezones",
                ConfigText("OrderedWork.Config.General.SafeZoneSection", "Safe zones")))
            {
                bool safeZonesEnabled = SafeZoneStore.CopyDefaultEnabled();
                bool previousSafeZonesEnabled = safeZonesEnabled;
                list.CheckboxLabeled(
                    ConfigText("OrderedWork.Config.General.SafeZonesEnabled",
                        "Enable safe zones (global default)"),
                    ref safeZonesEnabled,
                    ConfigText("OrderedWork.Config.General.SafeZonesEnabledTip",
                        "Default for new and current inheriting pawns. Off: inheriting pawns pause safe-zone evaluations, triggers and restores without deleting the zone lists. Pawns with an explicit Enabled/Disabled override keep their choice."));
                if (safeZonesEnabled != previousSafeZonesEnabled)
                {
                    SafeZoneStore.SaveDefaultEnabled(safeZonesEnabled);
                    SafeZoneTriggers.Notify(SafeZoneTrigger.Manual, null);
                }
                list.Label(ConfigText("OrderedWork.Config.General.SafeZoneWeightsInfo",
                    "Weights are normalized into a 0..1 safety score (0..100 each)."));
                DrawSafeZoneWeightSlider(list, ref Settings.safeZoneDangerWeight,
                    string.Format(ConfigText("OrderedWork.Config.General.SafeZoneDangerWeight",
                        "Danger weight: {0}"), Settings.safeZoneDangerWeight),
                    ConfigText("OrderedWork.Config.General.SafeZoneDangerWeightTip",
                        "Weight of hostile enemies and manhunters near or inside the zone."));
                DrawSafeZoneWeightSlider(list, ref Settings.safeZoneTemperatureWeight,
                    string.Format(ConfigText("OrderedWork.Config.General.SafeZoneTemperatureWeight",
                        "Temperature weight: {0}"), Settings.safeZoneTemperatureWeight),
                    ConfigText("OrderedWork.Config.General.SafeZoneTemperatureWeightTip",
                        "Weight of the zone temperature compared with the pawn's comfort range."));
                DrawSafeZoneWeightSlider(list, ref Settings.safeZoneEnvironmentWeight,
                    string.Format(ConfigText("OrderedWork.Config.General.SafeZoneEnvironmentWeight",
                        "Environment weight: {0}"), Settings.safeZoneEnvironmentWeight),
                    ConfigText("OrderedWork.Config.General.SafeZoneEnvironmentWeightTip",
                        "Weight of roof cover, light and walkable terrain in the zone."));
                DrawSafeZoneWeightSlider(list, ref Settings.safeZoneComfortWeight,
                    string.Format(ConfigText("OrderedWork.Config.General.SafeZoneComfortWeight",
                        "Comfort weight: {0}"), Settings.safeZoneComfortWeight),
                    ConfigText("OrderedWork.Config.General.SafeZoneComfortWeightTip",
                        "Weight of area size and contents (buildings, beds, items and food)."));
                DrawSafeZoneWeightSlider(list, ref Settings.safeZoneDistanceWeight,
                    string.Format(ConfigText("OrderedWork.Config.General.SafeZoneDistanceWeight",
                        "Distance weight: {0}"), Settings.safeZoneDistanceWeight),
                    ConfigText("OrderedWork.Config.General.SafeZoneDistanceWeightTip",
                        "Weight of the distance between the pawn and the zone."));
            }
            list.Gap(UiSpacing.MediumLarge);

            if (DrawSettingsSection(list, "general-equipment",
                ConfigText("OrderedWork.Config.General.EquipmentSection", "Equipment system")))
            {
                list.CheckboxLabeled(
                    ConfigText("OrderedWork.Config.General.EquipmentEnabled", "Enable equipment system"),
                    ref Settings.equipmentEnabled,
                    ConfigText("OrderedWork.Config.General.EquipmentEnabledTip", "Off: hides the equipment UI and skips equipment jobs. Use this to avoid conflicts with other apparel/loadout mods."));
                if (Settings.equipmentEnabled)
                {
                    list.CheckboxLabeled(
                        ConfigText("OrderedWork.Config.General.EquipmentIdleWholeMap",
                            "Search whole map outside work"),
                        ref Settings.equipmentIdleWholeMap,
                        ConfigText("OrderedWork.Config.General.EquipmentIdleWholeMapTip",
                            "On: idle/autonomous equipment search may use the whole map. Off: it stays in the configured local area. Work and anchors always use their local search areas."));
                    DrawSettingsSlider(list, ref Settings.equipmentSearchRadius, 5f, 80f,
                        string.Format(ConfigText("OrderedWork.Config.General.EquipmentRadius", "Search radius: {0}"),
                            Settings.equipmentSearchRadius));
                    DrawSettingsSlider(list, ref Settings.equipmentAnchorSearchMarginPercent, 0f, 100f,
                        string.Format(ConfigText(
                            "OrderedWork.Config.General.EquipmentAnchorSearchMargin",
                            "Anchor search margin: +{0}% (range {1})"),
                            Settings.equipmentAnchorSearchMarginPercent,
                            Mathf.RoundToInt(
                                Settings.equipmentSearchRadius
                                * (100 + Settings.equipmentAnchorSearchMarginPercent)
                                / 100f)));
                    DrawSettingsSlider(list, ref Settings.equipmentAnchorSearchCount, 1f, 10f,
                        string.Format(ConfigText(
                            "OrderedWork.Config.General.EquipmentAnchorSearchCount",
                            "Anchors explored: {0}"),
                            Settings.equipmentAnchorSearchCount));
                    list.CheckboxLabeled(
                        ConfigText("OrderedWork.Config.General.EquipmentAnchorOverlapWarning",
                            "Warn about overlapping dressing anchors"),
                        ref Settings.equipmentAnchorOverlapWarning,
                        ConfigText("OrderedWork.Config.General.EquipmentAnchorOverlapWarningTip",
                            "Shows a persistent alert when two anchors share a WorkType and are close enough to compete. Turn off to hide the alert."));
                    list.CheckboxLabeled(
                        ConfigText("OrderedWork.Config.General.EquipmentDebugSearchAreas",
                            "Show dressing search areas"),
                        ref Settings.equipmentDebugSearchAreas,
                        ConfigText("OrderedWork.Config.General.EquipmentDebugSearchAreasTip",
                            "Draw the work and dressing search radii for debugging."));
                    DrawHuntingWeaponMode(list, ref Settings.huntingWeaponMode);
                    DrawPrimaryControlMode(list, ref Settings.equipmentPrimaryMode);
                    string primaryControlStatus = PrimaryControlStatusText();
                    if (!string.IsNullOrEmpty(primaryControlStatus))
                    {
                        list.Label(primaryControlStatus);
                    }
                    list.CheckboxLabeled(
                        ConfigText("OrderedWork.Config.General.LockManualPrimary",
                            "Lock manually equipped primary"),
                        ref Settings.lockManualPrimary,
                        ConfigText("OrderedWork.Config.General.LockManualPrimaryTip",
                            "On: manually equipping a primary from Addable or direct equip locks that weapon against automatic primary changes. Off: manual equip leaves the current primary plan unchanged."));
                    list.CheckboxLabeled(
                        ConfigText("OrderedWork.Config.General.EquipmentDragGap",
                            "Show apparel drag slot body"),
                        ref Settings.equipmentApparelDragGap,
                        ConfigText("OrderedWork.Config.General.EquipmentDragGapTip",
                            "On: show a phantom slot body at the drag destination. Off: show an insertion line only."));
                }
                else
                {
                    list.Label(ConfigText("OrderedWork.Config.General.EquipmentSearchDisabled",
                        "Search area is inactive while the equipment system is disabled."));
                }
            }
            list.Gap(UiSpacing.MediumLarge);

            if (DrawSettingsSection(list, "general-profiles",
                ConfigText("OrderedWork.Config.General.ProfilesSection", "Profiles")))
            {
                profilesPanel.Draw(list, Settings, activeProfileName,
                    delegate(string profile) { activeProfileName = profile; },
                    profileStatus,
                    delegate(string message) { profileStatus = message; },
                    PersistLivePending);
            }
            list.Gap(UiSpacing.MediumLarge);

            if (DrawSettingsSection(list, "general-diagnostics",
                ConfigText("OrderedWork.Config.General.DiagnosticsSection", "Diagnostics")))
            {
                list.Label(ConfigText("OrderedWork.Config.General.LogCategories", "Log categories (Player.log):"));
                DrawLogCategory(list, "OrderedWork.Config.General.LogWorkControl", "Work Control", OrderedWorkLogCategory.WorkControl);
                DrawLogCategory(list, "OrderedWork.Config.General.LogSchedule", "Schedule / focus", OrderedWorkLogCategory.Schedule);
                DrawLogCategory(list, "OrderedWork.Config.General.LogStores", "Stores", OrderedWorkLogCategory.Stores);
                DrawLogCategory(list, "OrderedWork.Config.General.LogPassion", "Passion / VSE", OrderedWorkLogCategory.Passion);
                DrawLogCategory(list, "OrderedWork.Config.General.LogEquipment",
                    "Equipment lifecycle", OrderedWorkLogCategory.Equipment,
                    "OrderedWork.Config.General.LogEquipmentTip",
                    "Logs equipment decisions, queued dress jobs, restores, cancels, cleanup/PUAH changes and failures (one summary line per decision).");
                DrawLogCategory(list, "OrderedWork.Config.General.LogEquipmentSearch",
                    "Equipment search / anchors", OrderedWorkLogCategory.EquipmentSearch,
                    "OrderedWork.Config.General.LogEquipmentSearchTip",
                    "Logs anchor selection and search decision summaries (rate-limited, no per-candidate spam).");
                DrawLogCategory(list, "OrderedWork.Config.General.LogEquipmentVerbose",
                    "Equipment verbose diagnostics", OrderedWorkLogCategory.EquipmentVerbose,
                    "OrderedWork.Config.General.LogEquipmentVerboseTip",
                    "Logs candidate probes, per-pawn skips, plan details and verbose safe-zone per-pawn diagnostics. Off by default.");
                DrawLogCategory(list, "OrderedWork.Config.General.LogSafeZone", "Safe zones", OrderedWorkLogCategory.SafeZone);
                DrawLogCategory(list, "OrderedWork.Config.General.LogConfig", "Config mod", OrderedWorkLogCategory.Config);
                DrawLogCategory(list, "OrderedWork.Config.General.LogHarmony", "Harmony", OrderedWorkLogCategory.Harmony);
                list.Gap(UiSpacing.Pad);
                list.Label(ConfigText("OrderedWork.Config.General.DenseInfo", "Technical spike: writes dense rank 1..N to free colonists and logs the result."));
                if (Find.CurrentMap == null)
                {
                    list.Label(ConfigText("OrderedWork.Config.General.LoadColony", "Load a colony to run the dense-rank test."));
                }
                else if (UiButtonBar.Button(list.GetRect(28f),
                    ConfigText("OrderedWork.Config.General.DenseButton", "Test dense rank on colonists (log)"), true,
                    ConfigText("OrderedWork.Config.General.DenseButtonTip", "Run the dense-rank technical spike.")))
                {
                    ApplyTestDenseRank();
                }
            }
            list.Gap(UiSpacing.MediumLarge);

            if (DrawSettingsSection(list, "general-danger",
                ConfigText("OrderedWork.Config.General.DangerSection", "Danger zone")))
            {
                list.Label(ConfigText("OrderedWork.Config.General.ResetInfo", "Reset the mod configuration without touching pawn 1..N priorities."));
                if (!confirmResetAll)
                {
                    if (UiButtonBar.Button(list.GetRect(28f),
                        ConfigText("OrderedWork.Config.General.ResetButton", "Reset config mod all"), true,
                        ConfigText("OrderedWork.Config.General.ResetTip", "Reset all Ordered Work configuration.")))
                    {
                        confirmResetAll = true;
                    }
                }
                else
                {
                    list.Label(ConfigText("OrderedWork.Config.General.ResetConfirmInfo", "This clears UI settings, colors, toggles, passion weights and drafts, and rebuilds the active profile from reference.json. Other profile, pending and reference files are not deleted. Pawn work priorities are not touched."));
                    if (UiButtonBar.Button(list.GetRect(28f),
                        ConfigText("OrderedWork.Config.General.ResetConfirm", "Confirm reset config mod all"), true,
                        ConfigText("OrderedWork.Config.General.ResetConfirmTip", "Confirm the full configuration reset."), UiColors.ConfirmDanger))
                    {
                        ResetAllSettings();
                        confirmResetAll = false;
                    }
                    if (UiButtonBar.Button(list.GetRect(28f),
                        ConfigText("OrderedWork.Config.General.CancelReset", "Cancel reset"), true,
                        ConfigText("OrderedWork.Config.General.CancelResetTip", "Cancel the pending configuration reset.")))
                    {
                        confirmResetAll = false;
                    }
                }
            }

            list.Gap(64f);
            list.Label(ConfigText("OrderedWork.Config.General.BackupWarning", "No work type or giver is ever deleted. Back up your save before applying."));
        }
    }
}
