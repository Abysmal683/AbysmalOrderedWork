using System;
using System.Collections.Generic;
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
    /// <summary>
    /// Module-centered Mod settings tabs. Selection and scroll state are session-only;
    /// no field is scribed to <see cref="AbysmalOrderedWorkSettings"/>.
    /// </summary>
    public enum SettingsModuleTab
    {
        General = 0,
        ClothingEquipment = 1,
        WorkType = 2,
        SchedulerFocus = 3,
        ZonesSafeZones = 4,
        AdvancedDiagnostics = 5
    }

    public static class SettingsTabs
    {
        public const int Count = 6;
        public const int DefaultTab = (int)SettingsModuleTab.General;
        public const float ContentBottomPadding = 96f;

        public const string GeneralCoreSection = "general-core";
        public const string GeneralWorkControlSection = "general-work-control";
        public const string GeneralWorkTypeStructureSection = "general-worktype-structure";
        public const string GeneralDangerSection = "general-danger";
        public const string EquipmentSection = "general-equipment";
        public const string EquipmentQualityColorsSection = "equipment-quality-colors";
        public const string TagsAutoImportSection = "equipment-auto-import-tags";
        public const string GlobalTagManagerSection = "equipment-global-tags";
        public const string WorkOrderSection = "work-order";
        public const string WorkTypeClothingSection = "work-type-clothing-tags";
        public const string RecommendationPinsSection = "recommendation-pins";
        public const string RecommendationWeightsSection = "recommendation-weights";
        public const string SplitMergeOrderSection = "split-merge-order";
        public const string SkillTintColorsSection = "skill-capacity-colors";
        public const string SchedulerFocusSection = "scheduler-focus";
        public const string SchedulerAutoImportSection = "scheduler-auto-import";
        public const string SchedulerGlobalPresetsSection = "scheduler-global-presets";
        public const string FocusAutoImportSection = "focus-auto-import";
        public const string FocusGlobalPresetsSection = "focus-global-presets";
        public const string SafeZonesSection = "general-safezones";
        public const string DiagnosticsSection = "general-diagnostics";
        public const string GlobalConfigSection = "general-global-config";
        public const string AdvancedCleanupSection = "advanced-cleanup";

        public static readonly string[] LabelKeys =
        {
            "AbysmalOrderedWork.Config.SettingsTab.General",
            "AbysmalOrderedWork.Config.SettingsTab.ClothingEquipment",
            "AbysmalOrderedWork.Config.SettingsTab.WorkType",
            "AbysmalOrderedWork.Config.SettingsTab.Scheduler",
            "AbysmalOrderedWork.Config.SettingsTab.ZonesSafeZones",
            "AbysmalOrderedWork.Config.SettingsTab.AdvancedDiagnostics"
        };

        public static readonly string[] LabelFallbacks =
        {
            "General",
            "Equipment",
            "WorkType",
            "Scheduler",
            "Zones",
            "Advanced"
        };

        private static readonly string[][] SectionKeysByTab =
        {
            new[]
            {
                GeneralCoreSection,
                GeneralWorkControlSection,
                GeneralWorkTypeStructureSection,
                GeneralDangerSection
            },
            new[]
            {
                EquipmentSection,
                EquipmentQualityColorsSection,
                TagsAutoImportSection,
                GlobalTagManagerSection
            },
            new[]
            {
                WorkOrderSection,
                WorkTypeClothingSection,
                RecommendationPinsSection,
                RecommendationWeightsSection,
                SplitMergeOrderSection,
                SkillTintColorsSection
            },
            new[]
            {
                SchedulerFocusSection,
                SchedulerAutoImportSection,
                SchedulerGlobalPresetsSection,
                FocusAutoImportSection,
                FocusGlobalPresetsSection
            },
            new[] { SafeZonesSection },
            new[] { DiagnosticsSection, GlobalConfigSection, AdvancedCleanupSection }
        };

        public static int ClampTab(int tab)
        {
            return tab < 0 ? 0 : (tab >= Count ? Count - 1 : tab);
        }

        public static string LabelKey(int tab)
        {
            return LabelKeys[ClampTab(tab)];
        }

        public static string LabelFallback(int tab)
        {
            return LabelFallbacks[ClampTab(tab)];
        }

        public static string[] SectionKeys(int tab)
        {
            return (string[])SectionKeysByTab[ClampTab(tab)].Clone();
        }

        public static string[] AllSectionKeys()
        {
            List<string> keys = new List<string>();
            for (int tab = 0; tab < SectionKeysByTab.Length; tab++)
            {
                keys.AddRange(SectionKeysByTab[tab]);
            }
            return keys.ToArray();
        }
    }

    /// <summary>
    /// Per-tab session scroll offsets and measured content heights. Each tab keeps
    /// its own vertical position and height so switching tabs neither inherits
    /// another tab's scroll nor shrinks the scroll body while measuring.
    /// </summary>
    public sealed class SettingsTabScrollState
    {
        private readonly float[] scrollX;
        private readonly float[] scrollY;
        private readonly float[] contentHeights;

        public SettingsTabScrollState(int count = SettingsTabs.Count)
        {
            int safeCount = Math.Max(1, count);
            scrollX = new float[safeCount];
            scrollY = new float[safeCount];
            contentHeights = new float[safeCount];
        }

        private int Index(int tab)
        {
            return tab < 0 ? 0 : (tab >= contentHeights.Length ? contentHeights.Length - 1 : tab);
        }

        public float ScrollX(int tab)
        {
            return scrollX[Index(tab)];
        }

        public float ScrollY(int tab)
        {
            return scrollY[Index(tab)];
        }

        public void StoreScroll(int tab, float x, float y)
        {
            int index = Index(tab);
            scrollX[index] = x;
            scrollY[index] = y;
        }

        public float ResolveContentHeight(int tab, float bodyHeight)
        {
            return Math.Max(bodyHeight, contentHeights[Index(tab)]);
        }

        public void StoreContentHeight(int tab, float contentHeight)
        {
            contentHeights[Index(tab)] = contentHeight;
        }
    }

    public partial class AbysmalOrderedWorkMod : Mod
    {
        private void DrawEquipmentTab(Listing_Standard list)
        {
            UiCheckboxRow.Draw(list,
                ConfigText("AbysmalOrderedWork.Config.General.EquipmentEnabled", "Enable equipment system"),
                ref Settings.equipmentEnabled, false,
                ConfigText("AbysmalOrderedWork.Config.General.EquipmentEnabledTip",
                    "Off: hides the equipment UI and skips equipment jobs. Use this to avoid conflicts with other apparel/loadout mods."));
            list.Gap(UiSpacing.RowPadding);

            if (DrawSettingsSection(list, SettingsTabs.EquipmentSection,
                ConfigText("AbysmalOrderedWork.Config.General.EquipmentSection", "Equipment system")))
            {
                if (Settings.equipmentEnabled)
                {
                    UiCheckboxRow.Draw(list,
                        ConfigText("AbysmalOrderedWork.Config.General.EquipmentIdleWholeMap",
                            "Search whole map outside work"),
                        ref Settings.equipmentIdleWholeMap, false,
                        ConfigText("AbysmalOrderedWork.Config.General.EquipmentIdleWholeMapTip",
                            "On: idle/autonomous equipment search may use the whole map. Off: it stays in the configured local area. Work and anchors always use their local search areas."));
                    DrawSettingsSlider(list, ref Settings.equipmentSearchRadius, 5f, 80f,
                        string.Format(ConfigText("AbysmalOrderedWork.Config.General.EquipmentRadius",
                                "Search radius: {0}"),
                            Settings.equipmentSearchRadius));
                    DrawSettingsSlider(list, ref Settings.equipmentAnchorSearchMarginPercent, 0f, 100f,
                        string.Format(ConfigText(
                                "AbysmalOrderedWork.Config.General.EquipmentAnchorSearchMargin",
                                "Anchor search margin: +{0}% (range {1})"),
                            Settings.equipmentAnchorSearchMarginPercent,
                            Mathf.RoundToInt(
                                Settings.equipmentSearchRadius
                                * (100 + Settings.equipmentAnchorSearchMarginPercent)
                                / 100f)));
                    DrawSettingsSlider(list, ref Settings.equipmentAnchorSearchCount, 1f, 10f,
                        string.Format(ConfigText(
                                "AbysmalOrderedWork.Config.General.EquipmentAnchorSearchCount",
                                "Anchors explored: {0}"),
                            Settings.equipmentAnchorSearchCount));
                    UiCheckboxRow.Draw(list,
                        ConfigText("AbysmalOrderedWork.Config.General.EquipmentAnchorOverlapWarning",
                            "Warn about overlapping dressing anchors"),
                        ref Settings.equipmentAnchorOverlapWarning, false,
                        ConfigText("AbysmalOrderedWork.Config.General.EquipmentAnchorOverlapWarningTip",
                            "Shows a persistent alert when two anchors share a WorkType and are close enough to compete. Turn off to hide the alert."));
                    DrawHuntingWeaponMode(list, ref Settings.huntingWeaponMode);
                    DrawPrimaryControlMode(list, ref Settings.equipmentPrimaryMode);
                    string primaryControlStatus = PrimaryControlStatusText();
                    if (!string.IsNullOrEmpty(primaryControlStatus))
                    {
                        list.Label(primaryControlStatus);
                    }
                    UiCheckboxRow.Draw(list,
                        ConfigText("AbysmalOrderedWork.Config.General.LockManualPrimary",
                            "Lock manually equipped primary"),
                        ref Settings.lockManualPrimary, false,
                        ConfigText("AbysmalOrderedWork.Config.General.LockManualPrimaryTip",
                            "On: manually equipping a primary from Addable or direct equip locks that weapon against automatic primary changes. Off: manual equip leaves the current primary plan unchanged."));
                    UiCheckboxRow.Draw(list,
                        ConfigText("AbysmalOrderedWork.Config.General.EquipmentDragGap",
                            "Show apparel drag slot body"),
                        ref Settings.equipmentApparelDragGap, false,
                        ConfigText("AbysmalOrderedWork.Config.General.EquipmentDragGapTip",
                            "On: show a phantom slot body at the drag destination. Off: show an insertion line only."));
                }
                else
                {
                    list.Label(ConfigText("AbysmalOrderedWork.Config.General.EquipmentSearchDisabled",
                        "Search area is inactive while the equipment system is disabled."));
                }
            }
            list.Gap(UiSpacing.MediumLarge);

            if (DrawSettingsSection(list, SettingsTabs.EquipmentQualityColorsSection,
                ConfigText("AbysmalOrderedWork.Config.General.EquipmentQualityColorsSection",
                    "Quality colors")))
            {
                if (Settings.equipmentEnabled)
                {
                    DrawQualityColorsSection(list);
                }
                else
                {
                    list.Label(ConfigText(
                        "AbysmalOrderedWork.Config.General.EquipmentQualityColorsDisabled",
                        "Quality colors are inactive while the equipment system is disabled."));
                }
            }
            list.Gap(UiSpacing.MediumLarge);

            if (DrawSettingsSection(list, SettingsTabs.TagsAutoImportSection,
                ConfigText("AbysmalOrderedWork.Config.AutoImport.TagsSection",
                    "Tags auto-import on new save")))
            {
                DrawTagsAutoImportSection(list);
            }
            list.Gap(UiSpacing.MediumLarge);

            if (DrawSettingsSection(list, SettingsTabs.GlobalTagManagerSection,
                ConfigText("AbysmalOrderedWork.Config.General.GlobalTagManagerSection",
                    "Global tag library")))
            {
                list.Label(ConfigText("AbysmalOrderedWork.Config.General.GlobalTagManagerInfo",
                    "Create, edit, delete and replace global tags in the fixed global library. Changes never affect an active save until you import a tag or apply the WorkType template."));
                if (UiButtonBar.Button(list.GetRect(UiSpacing.ControlHeight),
                    ConfigText("AbysmalOrderedWork.Config.General.GlobalTagManagerOpen",
                        "Open global tag manager"), true,
                    ConfigText("AbysmalOrderedWork.Config.General.GlobalTagManagerOpenTip",
                        "Open the global equipment tag manager. It works outside or during a game and edits only the global library.")))
                {
                    Find.WindowStack.Add(new Dialog_GlobalEquipmentTagManager());
                }
            }
            list.Gap(UiSpacing.MediumLarge);
        }

        private static readonly List<int> KnownQualitySlots = BuildKnownQualitySlots();
        private static readonly HashSet<int> KnownQualitySlotLookup = new HashSet<int>(KnownQualitySlots);

        private static List<int> BuildKnownQualitySlots()
        {
            List<int> slots = new List<int>();
            foreach (QualityCategory quality in Enum.GetValues(typeof(QualityCategory)))
            {
                slots.Add((int)quality);
            }
            return slots;
        }

        private void DrawQualityColorsSection(Listing_Standard list)
        {
            list.Label(ConfigText("AbysmalOrderedWork.Config.General.EquipmentQualityColorsInfo",
                "Clothing and equipment card quality colors. Click a swatch (left or right) to choose its color. Use Reset quality colors to restore defaults. Changes apply live."));
            List<int> known = new List<int>(KnownQualitySlots);
            List<int> overrideSlots = new List<int>();
            if (Settings.qualityColors != null)
            {
                foreach (QualityColorEntry entry in Settings.qualityColors)
                {
                    if (entry != null)
                    {
                        overrideSlots.Add(entry.quality);
                    }
                }
            }
            List<int> slots = QualityColorRules.MergeSlots(known, overrideSlots);
            for (int index = 0; index < slots.Count; index++)
            {
                int slot = slots[index];
                Rect row = list.GetRect(ColorRowHeight);
                UiZebra.Draw(row, index);
                string label = QualityColorSlotLabel(slot);
                WorkPanel.DrawRowText(new Rect(row.x, row.y,
                        Mathf.Max(0f, row.width - ColorSwatchSize
                            - ColorSwatchRightInset - UiSpacing.Pad), row.height),
                    label);
                Rect swatch = ColorRowSwatchRect(row);
                Widgets.DrawBoxSolid(swatch, QualityColorRegistry.GetColor(slot));
                UiBorder.Draw(swatch, UiBorderStyle.Standard, false, Mouse.IsOver(swatch));
                TooltipHandler.TipRegion(swatch, ConfigText(
                    "AbysmalOrderedWork.Config.General.QualityColorSwatchTip",
                    "Click the swatch (left or right) to choose this quality's color. Use Reset quality colors to restore defaults."));
                if (Widgets.ButtonInvisible(swatch))
                {
                    OpenQualityColorPicker(slot);
                    Event.current.Use();
                }
                else if (Mouse.IsOver(swatch) && Event.current.type == EventType.MouseDown
                    && Event.current.button == 1)
                {
                    OpenQualityColorPicker(slot);
                    Event.current.Use();
                }
            }
            if (QualityColorRegistry.HasAnyOverride)
            {
                DrawColorResetButton(list,
                    "AbysmalOrderedWork.Config.General.ResetQualityColors",
                    "Reset quality colors",
                    "AbysmalOrderedWork.Config.General.ResetQualityColorsTip",
                    "Restore every quality color to its default color.",
                    QualityColorRegistry.ClearAllOverrides);
            }
        }

        private static string QualityColorSlotLabel(int slot)
        {
            if (KnownQualitySlotLookup.Contains(slot))
            {
                return QualityUtility.GetLabel((QualityCategory)slot);
            }
            return string.Format(ConfigText(
                "AbysmalOrderedWork.Config.General.QualityColorSlot", "Quality {0}"), slot);
        }

        private static void OpenQualityColorPicker(int slot)
        {
            Color current = QualityColorRegistry.GetColor(slot);
            Find.WindowStack.Add(new Dialog_ColorWheelPicker(current,
                delegate(Color color)
                {
                    QualityColorRegistry.SetOverride(slot, color);
                }));
        }

        private void DrawSchedulerFocusTab(Listing_Standard list)
        {
            bool previousFocusPlanning = Settings.focusPlanningEnabled;
            UiCheckboxRow.Draw(list,
                ConfigText("AbysmalOrderedWork.Config.General.FocusPlanningEnabled",
                    "Enable focus planning"),
                ref Settings.focusPlanningEnabled, false,
                ConfigText("AbysmalOrderedWork.Config.General.FocusPlanningEnabledTip",
                    "Off: hides the Focus hour row and Focus Priorities/Remaining modules in the Schedule tab, stops hourly focus from being applied and restores active focus overlays to the base work order. Stored focus plans and presets stay saved."));
            ScheduleTabMetrics.SetFocusPlanningVisible(Settings.focusPlanningEnabled);
            if (previousFocusPlanning && !Settings.focusPlanningEnabled)
            {
                HourFocusService.OnFocusPlanningDisabled();
            }
            list.Gap(UiSpacing.RowPadding);

            bool previousHideScheduleTab = Settings.hideScheduleTab;
            UiCheckboxRow.Draw(list,
                ConfigText("AbysmalOrderedWork.Config.SchedulerFocus.HideScheduleTab", "Hide Schedule main tab"),
                ref Settings.hideScheduleTab, false,
                ConfigText("AbysmalOrderedWork.Config.SchedulerFocus.HideScheduleTabTip",
                    "Off (default): the vanilla Schedule main tab stays visible. On: hides only the vanilla Schedule main tab button and its main-tab hotkey; the tab, its window and other mods' patches stay intact, and turning this off restores it immediately."));
            if (Settings.hideScheduleTab != previousHideScheduleTab)
            {
                MainTabVisibilityService.OnHideScheduleTabChanged(previousHideScheduleTab);
            }
            list.Gap(UiSpacing.RowPadding);

            if (DrawSettingsSection(list, SettingsTabs.SchedulerFocusSection,
                ConfigText("AbysmalOrderedWork.Config.SchedulerFocus.Section", "Scheduler / Focus")))
            {
                if (Settings.focusPlanningEnabled)
                {
                    DrawSettingsSlider(list, ref Settings.focusPriorityColumns,
                        HourFocusStack.MinPriorityColumns, HourFocusStack.MaxPriorityColumns,
                        string.Format(ConfigText("AbysmalOrderedWork.Config.General.FocusPriorityColumns",
                                "Focus priority columns: {0}"),
                            HourFocusStack.ClampPriorityColumns(Settings.focusPriorityColumns)));
                    Settings.focusPriorityColumns = HourFocusStack.ClampPriorityColumns(Settings.focusPriorityColumns);
                    list.Label(ConfigText("AbysmalOrderedWork.Config.SchedulerFocus.Note",
                        "Schedule presets and hourly focus editors stay in the pawn Details Schedule tab and their own panels."));
                }
                else
                {
                    list.Label(ConfigText("AbysmalOrderedWork.Config.SchedulerFocus.Inactive",
                        "Focus planning is disabled. Stored focus plans and presets are kept, but hourly focus is not applied and the Schedule Focus modules are hidden."));
                }
            }
            list.Gap(UiSpacing.MediumLarge);

            if (DrawSettingsSection(list, SettingsTabs.SchedulerAutoImportSection,
                ConfigText("AbysmalOrderedWork.Config.AutoImport.SchedulerSection",
                    "Scheduler auto-import on new save")))
            {
                DrawSchedulerAutoImportSection(list);
            }
            list.Gap(UiSpacing.MediumLarge);

            if (DrawSettingsSection(list, SettingsTabs.SchedulerGlobalPresetsSection,
                ConfigText("AbysmalOrderedWork.Config.General.SchedulerGlobalPresetsSection",
                    "Global schedule presets")))
            {
                list.Label(ConfigText("AbysmalOrderedWork.Config.General.SchedulerGlobalPresetsInfo",
                    "Create, edit, delete and replace global schedule presets in the fixed global library. Changes never affect an active save until you import a preset."));
                if (UiButtonBar.Button(list.GetRect(UiSpacing.ControlHeight),
                    ConfigText("AbysmalOrderedWork.Config.General.SchedulerGlobalPresetsOpen",
                        "Open global schedule manager"), true,
                    ConfigText("AbysmalOrderedWork.Config.General.SchedulerGlobalPresetsOpenTip",
                        "Open the global schedule preset manager. It works outside or during a game and edits only the global library.")))
                {
                    Find.WindowStack.Add(new Dialog_GlobalSchedulePresetManager());
                }
            }
            list.Gap(UiSpacing.MediumLarge);

            if (DrawSettingsSection(list, SettingsTabs.FocusAutoImportSection,
                ConfigText("AbysmalOrderedWork.Config.AutoImport.FocusSection",
                    "Focus auto-import on new save")))
            {
                DrawFocusAutoImportSection(list);
            }
            list.Gap(UiSpacing.MediumLarge);

            if (DrawSettingsSection(list, SettingsTabs.FocusGlobalPresetsSection,
                ConfigText("AbysmalOrderedWork.Config.General.FocusGlobalPresetsSection",
                    "Global focus presets")))
            {
                list.Label(ConfigText("AbysmalOrderedWork.Config.General.FocusGlobalPresetsInfo",
                    "Create, edit, delete and replace global focus presets in the fixed global library. Changes never affect an active save until you import a preset."));
                if (UiButtonBar.Button(list.GetRect(UiSpacing.ControlHeight),
                    ConfigText("AbysmalOrderedWork.Config.General.FocusGlobalPresetsOpen",
                        "Open global focus manager"), true,
                    ConfigText("AbysmalOrderedWork.Config.General.FocusGlobalPresetsOpenTip",
                        "Open the global focus preset manager. It works outside or during a game and edits only the global library.")))
                {
                    Find.WindowStack.Add(new Dialog_GlobalFocusPresetManager());
                }
            }
            list.Gap(UiSpacing.MediumLarge);
        }

        private void DrawZonesSafeZonesTab(Listing_Standard list)
        {
            bool previousZoneSystem = Settings.zoneSystemEnabled;
            bool previousSafeZoneModule = Settings.safeZoneModuleEnabled;
            UiCheckboxRow.Draw(list,
                ConfigText("AbysmalOrderedWork.Config.General.ZoneSystemEnabled",
                    "Enable zones system"),
                ref Settings.zoneSystemEnabled, false,
                ConfigText("AbysmalOrderedWork.Config.General.ZoneSystemEnabledTip",
                    "Off: suspends normal and safe zones, hides zone UI entry points, columns and modules and releases managed restrictions without deleting stored zones, bindings or safe-zone config."));
            if (Settings.zoneSystemEnabled != previousZoneSystem)
            {
                ApplyZoneFeatureTransitions(previousZoneSystem,
                    previousSafeZoneModule);
            }
            list.Gap(UiSpacing.RowPadding);

            if (!Settings.zoneSystemEnabled)
            {
                list.Label(ConfigText("AbysmalOrderedWork.Config.General.ZoneSystemInactive",
                    "Zones system is disabled. Normal and safe-zone behavior is suspended and zone UI is hidden; stored zones, bindings and safe-zone config stay saved."));
                list.Gap(UiSpacing.MediumLarge);
                return;
            }

            UiCheckboxRow.Draw(list,
                ConfigText("AbysmalOrderedWork.Config.General.SafeZoneModuleEnabled",
                    "Enable safe zones"),
                ref Settings.safeZoneModuleEnabled, false,
                ConfigText("AbysmalOrderedWork.Config.General.SafeZoneModuleEnabledTip",
                    "Off: normal zones stay active; safe-zone UI, evaluation, triggers and application are suspended and active safe assignments return to their remembered area or normal zone. Stored safe-zone config and lists stay saved."));
            if (Settings.safeZoneModuleEnabled != previousSafeZoneModule)
            {
                ApplyZoneFeatureTransitions(previousZoneSystem,
                    previousSafeZoneModule);
            }
            list.Gap(UiSpacing.RowPadding);

            if (DrawSettingsSection(list, SettingsTabs.SafeZonesSection,
                ConfigText("AbysmalOrderedWork.Config.General.SafeZoneSection", "Safe zones")))
            {
                if (!Settings.safeZoneModuleEnabled)
                {
                    list.Label(ConfigText("AbysmalOrderedWork.Config.General.SafeZoneInactive",
                        "Safe zones are disabled. Normal zones stay active; safe-zone UI and evaluation are paused and active safe assignments are released. Stored safe-zone config and lists stay saved."));
                }
                else
                {
                    bool safeZonesEnabled = SafeZoneStore.CopyDefaultEnabled();
                    bool previousSafeZonesEnabled = safeZonesEnabled;
                    UiCheckboxRow.Draw(list,
                        ConfigText("AbysmalOrderedWork.Config.General.SafeZonesEnabled",
                            "Enable safe zones (inheriting default)"),
                        ref safeZonesEnabled, false,
                        ConfigText("AbysmalOrderedWork.Config.General.SafeZonesEnabledTip",
                            "Inheriting default for new and current pawns without an explicit per-map or per-pawn override. Off: inheriting pawns pause safe-zone evaluations, triggers and restores without deleting the zone lists. Pawns with an explicit Enabled/Disabled override keep their choice."));
                    if (safeZonesEnabled != previousSafeZonesEnabled)
                    {
                        SafeZoneStore.SaveDefaultEnabled(safeZonesEnabled);
                        SafeZoneTriggers.Notify(SafeZoneTrigger.Manual, null);
                    }
                    list.Gap(UiSpacing.RowPadding);
                    list.Label(ConfigText("AbysmalOrderedWork.Config.General.SafeZoneWeightsInfo",
                        "Weights are normalized into a 0..1 safety score (0..100 each)."));
                    DrawSafeZoneWeightSlider(list, ref Settings.safeZoneDangerWeight,
                        string.Format(ConfigText("AbysmalOrderedWork.Config.General.SafeZoneDangerWeight",
                            "Danger weight: {0}"), Settings.safeZoneDangerWeight),
                        ConfigText("AbysmalOrderedWork.Config.General.SafeZoneDangerWeightTip",
                            "Weight of hostile enemies and manhunters near or inside the zone."));
                    DrawSafeZoneWeightSlider(list, ref Settings.safeZoneTemperatureWeight,
                        string.Format(ConfigText("AbysmalOrderedWork.Config.General.SafeZoneTemperatureWeight",
                            "Temperature weight: {0}"), Settings.safeZoneTemperatureWeight),
                        ConfigText("AbysmalOrderedWork.Config.General.SafeZoneTemperatureWeightTip",
                            "Weight of the zone temperature compared with the pawn's comfort range."));
                    DrawSafeZoneWeightSlider(list, ref Settings.safeZoneEnvironmentWeight,
                        string.Format(ConfigText("AbysmalOrderedWork.Config.General.SafeZoneEnvironmentWeight",
                            "Environment weight: {0}"), Settings.safeZoneEnvironmentWeight),
                        ConfigText("AbysmalOrderedWork.Config.General.SafeZoneEnvironmentWeightTip",
                            "Weight of roof cover, light and walkable terrain in the zone."));
                    DrawSafeZoneWeightSlider(list, ref Settings.safeZoneComfortWeight,
                        string.Format(ConfigText("AbysmalOrderedWork.Config.General.SafeZoneComfortWeight",
                            "Comfort weight: {0}"), Settings.safeZoneComfortWeight),
                        ConfigText("AbysmalOrderedWork.Config.General.SafeZoneComfortWeightTip",
                            "Weight of area size and contents (buildings, beds, items and food)."));
                    DrawSafeZoneWeightSlider(list, ref Settings.safeZoneDistanceWeight,
                        string.Format(ConfigText("AbysmalOrderedWork.Config.General.SafeZoneDistanceWeight",
                            "Distance weight: {0}"), Settings.safeZoneDistanceWeight),
                        ConfigText("AbysmalOrderedWork.Config.General.SafeZoneDistanceWeightTip",
                            "Weight of the distance between the pawn and the zone."));
                }
            }
            list.Gap(UiSpacing.MediumLarge);
        }

        private void ApplyZoneFeatureTransitions(bool previousZoneSystem,
            bool previousSafeZoneModule)
        {
            bool zoneNow = Settings.zoneSystemEnabled;
            bool safeModuleNow = Settings.safeZoneModuleEnabled;
            if (previousZoneSystem == zoneNow
                && previousSafeZoneModule == safeModuleNow)
            {
                return;
            }
            ScheduleTabMetrics.SetZoneSystemVisible(
                AbysmalOrderedWorkSettings.ZoneSystemEnabled);
            SafeZoneService.ReconcileFeatureState();
            if (AbysmalOrderedWorkSettings.SafeZoneFeatureEnabled)
            {
                SafeZoneTriggers.Notify(SafeZoneTrigger.Manual, null);
            }
        }

        private void DrawAdvancedDiagnosticsTab(Listing_Standard list)
        {
            if (DrawSettingsSection(list, SettingsTabs.DiagnosticsSection,
                ConfigText("AbysmalOrderedWork.Config.General.DiagnosticsSection", "Diagnostics")))
            {
                list.Label(ConfigText("AbysmalOrderedWork.Config.General.LogCategories", "Log categories (Player.log):"));
                DrawLogCategory(list, "AbysmalOrderedWork.Config.General.LogWorkControl", "Work Control", AbysmalOrderedWorkLogCategory.WorkControl);
                DrawLogCategory(list, "AbysmalOrderedWork.Config.General.LogSchedule", "Schedule / focus", AbysmalOrderedWorkLogCategory.Schedule);
                DrawLogCategory(list, "AbysmalOrderedWork.Config.General.LogStores", "Stores", AbysmalOrderedWorkLogCategory.Stores);
                DrawLogCategory(list, "AbysmalOrderedWork.Config.General.LogPassion", "Passion / VSE", AbysmalOrderedWorkLogCategory.Passion);
                DrawLogCategory(list, "AbysmalOrderedWork.Config.General.LogEquipment",
                    "Equipment lifecycle", AbysmalOrderedWorkLogCategory.Equipment,
                    "AbysmalOrderedWork.Config.General.LogEquipmentTip",
                    "Logs equipment decisions, queued dress jobs, restores, cancels, cleanup/PUAH changes and failures (one summary line per decision).");
                DrawLogCategory(list, "AbysmalOrderedWork.Config.General.LogEquipmentSearch",
                    "Equipment search / anchors", AbysmalOrderedWorkLogCategory.EquipmentSearch,
                    "AbysmalOrderedWork.Config.General.LogEquipmentSearchTip",
                    "Logs anchor selection and search decision summaries (rate-limited, no per-candidate spam).");
                DrawLogCategory(list, "AbysmalOrderedWork.Config.General.LogEquipmentVerbose",
                    "Equipment verbose diagnostics", AbysmalOrderedWorkLogCategory.EquipmentVerbose,
                    "AbysmalOrderedWork.Config.General.LogEquipmentVerboseTip",
                    "Logs candidate probes, per-pawn skips, plan details and verbose safe-zone per-pawn diagnostics. Off by default.");
                DrawLogCategory(list, "AbysmalOrderedWork.Config.General.LogSafeZone", "Safe zones", AbysmalOrderedWorkLogCategory.SafeZone);
                DrawLogCategory(list, "AbysmalOrderedWork.Config.General.LogConfig", "Config mod", AbysmalOrderedWorkLogCategory.Config);
                DrawLogCategory(list, "AbysmalOrderedWork.Config.General.LogHarmony", "Harmony", AbysmalOrderedWorkLogCategory.Harmony);
                list.Label(ConfigText("AbysmalOrderedWork.Config.Diagnostics.VerboseHint",
                    "Verbose diagnostics adds detailed equipment and per-pawn safe-zone output to Player.log; enable only while diagnosing."));
                list.Gap(UiSpacing.Pad);
                UiCheckboxRow.Draw(list,
                    ConfigText("AbysmalOrderedWork.Config.General.EquipmentDebugSearchAreas",
                        "Show dressing search areas"),
                    ref Settings.equipmentDebugSearchAreas, false,
                    ConfigText("AbysmalOrderedWork.Config.General.EquipmentDebugSearchAreasTip",
                        "Draw the work and dressing search radii for debugging."));
                list.Gap(UiSpacing.Pad);
                list.Label(ConfigText("AbysmalOrderedWork.Config.General.DenseInfo",
                    "Technical spike: writes dense rank 1..N to free colonists and logs the result."));
                if (Find.CurrentMap == null)
                {
                    list.Label(ConfigText("AbysmalOrderedWork.Config.General.LoadColony",
                        "Load a colony to run the dense-rank test."));
                }
                else if (UiButtonBar.Button(list.GetRect(UiSpacing.RowHeight),
                    ConfigText("AbysmalOrderedWork.Config.General.DenseButton", "Test dense rank on colonists (log)"), true,
                    ConfigText("AbysmalOrderedWork.Config.General.DenseButtonTip",
                        "Run the dense-rank technical spike.")))
                {
                    ApplyTestDenseRank();
                }
            }
            list.Gap(UiSpacing.MediumLarge);

            if (DrawSettingsSection(list, SettingsTabs.GlobalConfigSection,
                ConfigText("AbysmalOrderedWork.Config.GlobalConfig.Section",
                    "Global configuration")))
            {
                DrawGlobalConfigSection(list);
            }
            list.Gap(UiSpacing.MediumLarge);

            if (DrawSettingsSection(list, SettingsTabs.AdvancedCleanupSection,
                ConfigText(ConfigTextCleanup.SectionKey, "Uninstall cleanup")))
            {
                DrawCleanupSection(list);
            }
            list.Gap(UiSpacing.MediumLarge);
        }
    }
}
