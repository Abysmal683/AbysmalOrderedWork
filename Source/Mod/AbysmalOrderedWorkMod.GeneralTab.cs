using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AbysmalOrderedWork.Config;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Services;
using AbysmalOrderedWork.UI;
using AbysmalOrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork
{
    public partial class AbysmalOrderedWorkMod : Mod
    {
        private static void DrawLogCategory(Listing_Standard list, string key, string fallback,
            AbysmalOrderedWorkLogCategory category, string? tooltipKey = null,
            string? tooltipFallback = null)
        {
            bool enabled = AbysmalOrderedWorkLogRouting.IsEnabled(Settings.logCategories, category);
            bool previous = enabled;
            string? tooltip = string.IsNullOrEmpty(tooltipKey)
                ? null
                : ConfigText(tooltipKey!, tooltipFallback ?? "");
            UiCheckboxRow.Draw(list, ConfigText(key, fallback), ref enabled, false, tooltip);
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
                return ConfigText("AbysmalOrderedWork.Equipment.PrimaryControlWarning",
                    "Warning: Abysmal Ordered Work and Simple Sidearms both manage the primary weapon/tool. Disable Simple Sidearms' own weapon/tool management to avoid conflicts, or switch Automatic primary/tool to Secondary or Off.");
            }
            if (state.Info)
            {
                if (state.AutomaticOff)
                {
                    return ConfigText("AbysmalOrderedWork.Equipment.PrimaryControlOff",
                        "Automatic primary/tool switching is off: Abysmal Ordered Work will not change the primary automatically. Equip now and manual equips still work.");
                }
                if (state.SidearmsOwnsPrimary)
                {
                    return ConfigText("AbysmalOrderedWork.Equipment.PrimaryControlSidearms",
                        "Simple Sidearms owns the primary weapon/tool choice (Secondary mode with Simple Sidearms loaded).");
                }
            }
            return "";
        }

        private static void DrawPrimaryControlMode(Listing_Standard list,
            ref PrimaryControlMode mode)
        {
            list.Label(ConfigText("AbysmalOrderedWork.Config.General.EquipmentPrimaryMode",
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
                        "AbysmalOrderedWork.Config.General.EquipmentPrimaryModeOff", "Off");
                case PrimaryControlMode.Primary:
                    return ConfigText(
                        "AbysmalOrderedWork.Config.General.EquipmentPrimaryModePrimary",
                        "Primary");
                default:
                    return ConfigText(
                        "AbysmalOrderedWork.Config.General.EquipmentPrimaryModeSecondary",
                        "Secondary");
            }
        }

        private static string PrimaryControlModeTooltip(PrimaryControlMode mode)
        {
            switch (mode)
            {
                case PrimaryControlMode.Off:
                    return ConfigText(
                        "AbysmalOrderedWork.Config.General.EquipmentPrimaryModeOffTip",
                        "Off: no automatic primary or work-tool selection or switching anywhere (pre-work, autonomy, restore and plans). Equip now, the equip primary button, queued intent and manual equips still work.");
                case PrimaryControlMode.Primary:
                    return ConfigText(
                        "AbysmalOrderedWork.Config.General.EquipmentPrimaryModePrimaryTip",
                        "Primary: Abysmal Ordered Work keeps its own primary weapon/tool choice even when Simple Sidearms is loaded. Disable Simple Sidearms' own weapon/tool management to avoid conflicts.");
                default:
                    return ConfigText(
                        "AbysmalOrderedWork.Config.General.EquipmentPrimaryModeSecondaryTip",
                        "Secondary: enabled but subordinate to another managing mod. With Simple Sidearms loaded, Simple Sidearms owns the primary weapon/tool choice and Abysmal Ordered Work yields to it. Without Simple Sidearms, Abysmal Ordered Work manages primary normally.");
            }
        }

        private static void DrawHuntingWeaponMode(Listing_Standard list,
            ref HuntingWeaponMode mode)
        {
            list.Label(ConfigText("AbysmalOrderedWork.Config.General.HuntingWeaponMode",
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
                        "AbysmalOrderedWork.Config.General.HuntingWeaponModeVanilla",
                        "Vanilla");
                case HuntingWeaponMode.MeleeFallback:
                    return ConfigText(
                        "AbysmalOrderedWork.Config.General.HuntingWeaponModeMeleeFallback",
                        "Melee fallback");
                default:
                    return ConfigText(
                        "AbysmalOrderedWork.Config.General.HuntingWeaponModeSearchRanged",
                        "Search ranged");
            }
        }

        private static string HuntingWeaponModeTooltip(HuntingWeaponMode mode)
        {
            switch (mode)
            {
                case HuntingWeaponMode.Vanilla:
                    return ConfigText(
                        "AbysmalOrderedWork.Config.General.HuntingWeaponModeVanillaTip",
                        "Vanilla: no custom hunting weapon search. Hunters use vanilla rules and Abysmal Ordered Work only dresses them for the WorkType normally.");
                case HuntingWeaponMode.MeleeFallback:
                    return ConfigText(
                        "AbysmalOrderedWork.Config.General.HuntingWeaponModeMeleeFallbackTip",
                        "Melee fallback: searches for the same valid ranged weapon first; if none is found, allows melee or unarmed hunting.");
                default:
                    return ConfigText(
                        "AbysmalOrderedWork.Config.General.HuntingWeaponModeSearchRangedTip",
                        "Search ranged: finds the valid ranged weapon with the greatest effective range in the search area (inventory, worn, ground, storage, containers and anchors), excluding grenades, launchers, explosive, single-use and conditional weapons. If none is found, cancels the hunt with a per-pawn backoff until the next attempt.");
            }
        }

        private void DrawGeneralTab(Listing_Standard list)
        {
            if (DrawSettingsSection(list, SettingsTabs.GeneralCoreSection,
                ConfigText("AbysmalOrderedWork.Config.General.GeneralSection", "General")))
            {
                string version = Content != null && Content.ModMetaData != null
                    ? Content.ModMetaData.ModVersion
                    : ConfigText("AbysmalOrderedWork.Config.General.Unknown", "unknown");
                list.Label(string.Format(ConfigText("AbysmalOrderedWork.Config.General.Version", "Mod version: {0}"), version));
                list.Gap(UiSpacing.RowPadding);
                UiCheckboxRow.Draw(list,
                    ConfigText("AbysmalOrderedWork.Config.General.AutoRecommend", "Auto recommend new colony"),
                    ref Settings.autoRecommendNewColony, false,
                    ConfigText("AbysmalOrderedWork.Config.General.AutoRecommendTip", "On: new/default colonies and new pawns get a skill recommendation applied. Off: copy the current vanilla order instead; the top Recommend button still works."));
                UiCheckboxRow.Draw(list,
                    ConfigText("AbysmalOrderedWork.Config.General.KeepDestroyed", "Keep orders for destroyed pawns"),
                    ref Settings.keepDestroyedPawnOrders, false,
                    ConfigText("AbysmalOrderedWork.Config.General.KeepDestroyedTip", "Off: remove the pawn entry when the game no longer remembers it. On: keep it for mods that can return fully deleted pawns."));
            }
            list.Gap(UiSpacing.MediumLarge);

            if (DrawSettingsSection(list, SettingsTabs.GeneralWorkControlSection,
                ConfigText("AbysmalOrderedWork.Config.General.WorkControlSection", "Work Control")))
            {
                UiCheckboxRow.Draw(list,
                    ConfigText("AbysmalOrderedWork.Config.General.WorkControlDragGap",
                        "Show Work Control drag slot body"),
                    ref Settings.workControlDragSlotBody, false,
                    ConfigText("AbysmalOrderedWork.Config.General.WorkControlDragGapTip",
                        "On: Work Control card drags open a phantom slot gap at the drop position. Off: show an insertion line only. Independent from the apparel drag setting."));
                UiCheckboxRow.Draw(list,
                    ConfigText("AbysmalOrderedWork.Config.General.WorkControlZoneColumn",
                        "Show Work Control zone column"),
                    ref Settings.workControlZoneColumn, false,
                    ConfigText("AbysmalOrderedWork.Config.General.WorkControlZoneColumnTip",
                        "On: Work Control shows a per-pawn zone column with a zone picker per pawn and an Apply to all header. Off: the default layout without the zone column."));
                Settings.uiRefreshIntervalTicks = UiRefreshRules.ResolveInterval(Settings.uiRefreshIntervalTicks);
                Rect refreshRow = list.GetRect(UiSpacing.ControlHeight);
                TooltipHandler.TipRegion(refreshRow,
                    ConfigText("AbysmalOrderedWork.Config.General.UiRefreshIntervalTip",
                        "Only affects view snapshot cache refresh (Work Control rows, search/filter snapshots, tooltips and detail panels). It never changes game logic, jobs, work rules or store refresh rates."));
                int refreshValue = Mathf.RoundToInt(Widgets.HorizontalSlider(refreshRow,
                    Settings.uiRefreshIntervalTicks,
                    UiRefreshRules.MinIntervalTicks, UiRefreshRules.MaxIntervalTicks, true,
                    string.Format(ConfigText("AbysmalOrderedWork.Config.General.UiRefreshInterval",
                        "UI snapshot refresh interval: {0} ticks"), Settings.uiRefreshIntervalTicks)));
                Settings.uiRefreshIntervalTicks = UiRefreshRules.ClampInterval(refreshValue);
            }
            list.Gap(UiSpacing.MediumLarge);

            if (DrawSettingsSection(list, SettingsTabs.GeneralWorkTypeStructureSection,
                ConfigText("AbysmalOrderedWork.Config.General.WorkTypeStructureSection",
                    "WorkType structure")))
            {
                profilesPanel.Draw(list, Settings, activeProfileName,
                    delegate(string profile) { activeProfileName = profile; },
                    profileStatus,
                    delegate(string message) { profileStatus = message; },
                    PersistLivePending);
            }
            list.Gap(UiSpacing.MediumLarge);

            if (DrawSettingsSection(list, SettingsTabs.GeneralDangerSection,
                ConfigText("AbysmalOrderedWork.Config.General.DangerSection", "Danger zone")))
            {
                UiRestartNotice.Draw(list, UiRestartNotice.WorkTypeStructure);
                list.Label(ConfigText("AbysmalOrderedWork.Config.General.ResetInfo", "Reset the whole mod configuration across all tabs without touching pawn 1..N priorities."));
                if (!confirmResetAll)
                {
                    if (UiButtonBar.Button(list.GetRect(UiSpacing.RowHeight),
                        ConfigText("AbysmalOrderedWork.Config.General.ResetButton", "Reset config mod all"), true,
                        ConfigText("AbysmalOrderedWork.Config.General.ResetTip", "Reset all Abysmal Ordered Work configuration across every settings tab.")))
                    {
                        confirmResetAll = true;
                    }
                }
                else
                {
                    list.Label(ConfigText("AbysmalOrderedWork.Config.General.ResetConfirmInfo", "This resets the whole mod configuration across all tabs: clears UI settings, colors, toggles, passion weights and drafts, and rebuilds the active profile from reference.json. Other profile, pending and reference files are not deleted. Pawn work priorities are not touched."));
                    if (UiButtonBar.Button(list.GetRect(UiSpacing.RowHeight),
                        ConfigText("AbysmalOrderedWork.Config.General.ResetConfirm", "Confirm reset config mod all"), true,
                        ConfigText("AbysmalOrderedWork.Config.General.ResetConfirmTip", "Confirm the full mod configuration reset across all tabs."), UiColors.ConfirmDanger))
                    {
                        ResetAllSettings();
                        confirmResetAll = false;
                    }
                    if (UiButtonBar.Button(list.GetRect(UiSpacing.RowHeight),
                        ConfigText("AbysmalOrderedWork.Config.General.CancelReset", "Cancel reset"), true,
                        ConfigText("AbysmalOrderedWork.Config.General.CancelResetTip", "Cancel the pending configuration reset.")))
                    {
                        confirmResetAll = false;
                    }
                }
            }

            list.Gap(64f);
            list.Label(ConfigText("AbysmalOrderedWork.Config.General.BackupWarning", "No work type or giver is ever deleted. Back up your save before applying."));
        }
    }
}
