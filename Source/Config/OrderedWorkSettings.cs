using System.Collections.Generic;
using OrderedWork.Core;
using Verse;

namespace OrderedWork
{
    public class OrderedWorkSettings : ModSettings
    {
        public const int DefaultEquipmentSearchRadius = 16;
        public const bool DefaultFocusPlanningEnabled = HourFocusStack.DefaultFocusPlanningEnabled;
        public const bool DefaultZoneSystemEnabled = ZoneFeatureRules.DefaultZoneSystemEnabled;
        public const bool DefaultSafeZoneModuleEnabled = ZoneFeatureRules.DefaultSafeZoneModuleEnabled;

        public bool autoRecommendNewColony = true;
        public bool keepDestroyedPawnOrders;
        public bool allowEmptyOrigin;
        public float workControlHeight;
        public bool workControlDragSlotBody = true;
        public bool workControlZoneColumn = ZonePolicyRules.DefaultWorkControlZoneColumn;
        public int workControlZoneColumnVersion;
        public int uiRefreshIntervalTicks = UiRefreshRules.DefaultIntervalTicks;
        public bool focusPlanningEnabled = DefaultFocusPlanningEnabled;
        public int focusPriorityColumns = HourFocusStack.DefaultPriorityColumns;
        public bool prioritizeLowSkillPassion = true;
        public bool equipmentEnabled = true;
        public bool equipmentIdleWholeMap;
        public int equipmentSearchRadius = DefaultEquipmentSearchRadius;
        public int equipmentAnchorSearchMarginPercent;
        public int equipmentAnchorSearchCount = 3;
        public PrimaryControlMode equipmentPrimaryMode = PrimaryControlMode.Secondary;
        // Legacy pre-3-state fields: read only to migrate old configs.
        private bool equipmentAutoPrimary = true;
        private bool equipmentDeferWeaponsToSidearms = true;
        private bool allowMeleeUnarmedHunting;
        public HuntingWeaponMode huntingWeaponMode = HuntingWeaponMode.SearchRanged;
        public bool equipmentAnchorOverlapWarning = true;
        public bool equipmentDebugSearchAreas;
        public bool equipmentApparelDragGap = true;
        public bool lockManualPrimary;
        public int logCategories;public bool skillFilterLevel = true;
        public bool skillFilterPassion = true;
        public bool skillFilterExpertise;
        public bool skillFilterMods = true;
        public List<string> recommendationPins = new List<string> { "Patient", "PatientBedRest", "Firefighter" };
        public List<PassionWeightEntry> passionWeights = new List<PassionWeightEntry>();
        public List<WorkTypeColorEntry> workTypeColors = new List<WorkTypeColorEntry>();
        public List<SkillTintColorEntry> skillTintColors = new List<SkillTintColorEntry>();
        public List<QualityColorEntry> qualityColors = new List<QualityColorEntry>();
        public bool zoneSystemEnabled = DefaultZoneSystemEnabled;
        public bool safeZoneModuleEnabled = DefaultSafeZoneModuleEnabled;
        public bool safeZonesEnabled;
        public int safeZoneDangerWeight = SafeZoneWeights.DefaultDanger;
        public int safeZoneTemperatureWeight = SafeZoneWeights.DefaultTemperature;
        public int safeZoneEnvironmentWeight = SafeZoneWeights.DefaultEnvironment;
        public int safeZoneDistanceWeight = SafeZoneWeights.DefaultDistance;
        public int safeZoneComfortWeight = SafeZoneWeights.DefaultComfort;

        /// <summary>
        /// UI snapshot refresh interval in ticks, resolved and clamped from the
        /// current settings. Only view caches read this; game logic and jobs never do.
        /// </summary>
        public static int UiRefreshIntervalTicks
        {
            get { return ResolveUiRefreshIntervalTicks(OrderedWorkMod.Settings); }
        }

        public static int ResolveUiRefreshIntervalTicks(OrderedWorkSettings? settings)
        {
            return UiRefreshRules.ResolveInterval(
                settings != null ? (int?)settings.uiRefreshIntervalTicks : null);
        }

        /// <summary>
        /// Configured focus priority column count (1..8). Runtime, policy and UI all
        /// read the clamped value so reducing N ignores overflow without deleting it.
        /// </summary>
        public static int FocusPriorityColumns
        {
            get
            {
                OrderedWorkSettings? settings = OrderedWorkMod.Settings;
                return HourFocusStack.ClampPriorityColumns(
                    settings != null ? settings.focusPriorityColumns : HourFocusStack.DefaultPriorityColumns);
            }
        }

        /// <summary>Focus planning master switch from the current mod settings.</summary>
        public static bool FocusPlanningEnabled
        {
            get
            {
                return ResolveFocusPlanningEnabled(OrderedWorkMod.Settings);
            }
        }

        public static bool ResolveFocusPlanningEnabled(OrderedWorkSettings? settings)
        {
            return HourFocusStack.ResolveFocusPlanningEnabled(
                settings != null ? (bool?)settings.focusPlanningEnabled : null);
        }

        /// <summary>Zones system root switch from the current mod settings.</summary>
        public static bool ZoneSystemEnabled
        {
            get
            {
                return ResolveZoneSystemEnabled(OrderedWorkMod.Settings);
            }
        }

        public static bool ResolveZoneSystemEnabled(OrderedWorkSettings? settings)
        {
            return ZoneFeatureRules.ResolveZoneSystemEnabled(
                settings != null ? (bool?)settings.zoneSystemEnabled : null);
        }

        /// <summary>Safe zones submodule root switch from the current mod settings.</summary>
        public static bool SafeZoneModuleEnabled
        {
            get
            {
                return ResolveSafeZoneModuleEnabled(OrderedWorkMod.Settings);
            }
        }

        public static bool ResolveSafeZoneModuleEnabled(OrderedWorkSettings? settings)
        {
            return ZoneFeatureRules.ResolveSafeZoneModuleEnabled(
                settings != null ? (bool?)settings.safeZoneModuleEnabled : null);
        }

        /// <summary>Safe-zone feature = zones system on AND safe-zone root switch on.</summary>
        public static bool SafeZoneFeatureEnabled
        {
            get
            {
                return ResolveSafeZoneFeatureEnabled(OrderedWorkMod.Settings);
            }
        }

        public static bool ResolveSafeZoneFeatureEnabled(OrderedWorkSettings? settings)
        {
            return ZoneFeatureRules.ResolveSafeZoneFeatureEnabled(
                settings != null ? (bool?)settings.zoneSystemEnabled : null,
                settings != null ? (bool?)settings.safeZoneModuleEnabled : null);
        }

        /// <summary>Clamped safe-zone weights from the current mod settings.</summary>
        public static SafeZoneWeights CurrentSafeZoneWeights
        {
            get
            {
                OrderedWorkSettings? settings = OrderedWorkMod.Settings;
                if (settings == null)
                {
                    return SafeZoneWeights.Default;
                }
                return SafeZoneWeights.Clamped(
                    settings.safeZoneDangerWeight,
                    settings.safeZoneTemperatureWeight,
                    settings.safeZoneEnvironmentWeight,
                    settings.safeZoneDistanceWeight,
                    settings.safeZoneComfortWeight);
            }
        }

        public override void ExposeData()
        {
            Scribe_Values.Look(ref autoRecommendNewColony, "autoRecommendNewColony", true);
            Scribe_Values.Look(ref keepDestroyedPawnOrders, "keepDestroyedPawnOrders", false);
            Scribe_Values.Look(ref allowEmptyOrigin, "allowEmptyOrigin", false);
            Scribe_Values.Look(ref workControlHeight, "workControlHeight", 0f);
            Scribe_Values.Look(ref workControlDragSlotBody, "workControlDragSlotBody", true);
            Scribe_Values.Look(ref workControlZoneColumn, "workControlZoneColumn",
                ZonePolicyRules.DefaultWorkControlZoneColumn);
            Scribe_Values.Look(ref workControlZoneColumnVersion, "workControlZoneColumnVersion", 0);
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                uiRefreshIntervalTicks = UiRefreshRules.ResolveInterval(uiRefreshIntervalTicks);
            }
            Scribe_Values.Look(ref uiRefreshIntervalTicks, "uiRefreshIntervalTicks",
                UiRefreshRules.DefaultIntervalTicks);
            Scribe_Values.Look(ref focusPlanningEnabled, "focusPlanningEnabled", DefaultFocusPlanningEnabled);
            Scribe_Values.Look(ref focusPriorityColumns, "focusPriorityColumns", HourFocusStack.DefaultPriorityColumns);
            Scribe_Values.Look(ref prioritizeLowSkillPassion, "prioritizeLowSkillPassion", true);
            Scribe_Values.Look(ref equipmentEnabled, "equipmentEnabled", true);
            Scribe_Values.Look(ref equipmentIdleWholeMap, "equipmentIdleWholeMap", false);
            Scribe_Values.Look(ref equipmentSearchRadius, "equipmentSearchRadius",
                DefaultEquipmentSearchRadius);
            Scribe_Values.Look(ref equipmentAnchorSearchMarginPercent,
                "equipmentAnchorSearchMarginPercent", 0);
            Scribe_Values.Look(ref equipmentAnchorSearchCount,
                "equipmentAnchorSearchCount", 3);
            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                int primaryMode = -1;
                Scribe_Values.Look(ref primaryMode, "equipmentPrimaryMode", -1);
                equipmentAutoPrimary = true;
                equipmentDeferWeaponsToSidearms = true;
                Scribe_Values.Look(ref equipmentAutoPrimary,
                    "equipmentAutoPrimary", true);
                Scribe_Values.Look(ref equipmentDeferWeaponsToSidearms,
                    "equipmentDeferWeaponsToSidearms", true);
                equipmentPrimaryMode = primaryMode >= 0
                    ? PrimaryControlRules.NormalizeMode(primaryMode)
                    : PrimaryControlRules.MigrateLegacyMode(equipmentAutoPrimary,
                        equipmentDeferWeaponsToSidearms);
                int huntingMode = -1;
                Scribe_Values.Look(ref huntingMode, "huntingWeaponMode", -1);
                allowMeleeUnarmedHunting = false;
                Scribe_Values.Look(ref allowMeleeUnarmedHunting,
                    "allowMeleeUnarmedHunting", false);
                huntingWeaponMode = huntingMode >= 0
                    ? HuntingStateRules.NormalizeMode(huntingMode)
                    : HuntingStateRules.MigrateLegacyMode(allowMeleeUnarmedHunting);
            }
            else if (Scribe.mode == LoadSaveMode.Saving)
            {
                int primaryMode = (int)equipmentPrimaryMode;
                Scribe_Values.Look(ref primaryMode, "equipmentPrimaryMode",
                    (int)PrimaryControlMode.Secondary, true);
                int huntingMode = (int)huntingWeaponMode;
                Scribe_Values.Look(ref huntingMode, "huntingWeaponMode",
                    (int)HuntingWeaponMode.SearchRanged, true);
            }
            Scribe_Values.Look(ref equipmentAnchorOverlapWarning, "equipmentAnchorOverlapWarning", true);
            Scribe_Values.Look(ref equipmentDebugSearchAreas, "equipmentDebugSearchAreas", false);
            Scribe_Values.Look(ref equipmentApparelDragGap, "equipmentApparelDragGap", true);
            Scribe_Values.Look(ref lockManualPrimary, "lockManualPrimary", false);
            Scribe_Values.Look(ref logCategories, "logCategories", 0);Scribe_Values.Look(ref skillFilterLevel, "skillFilterLevel", true);
            Scribe_Values.Look(ref skillFilterPassion, "skillFilterPassion", true);
            Scribe_Values.Look(ref skillFilterExpertise, "skillFilterExpertise", false);
            Scribe_Values.Look(ref skillFilterMods, "skillFilterMods", true);
            Scribe_Collections.Look(ref recommendationPins, "recommendationPins", LookMode.Value);
            Scribe_Collections.Look(ref passionWeights, "passionWeights", LookMode.Deep);
            Scribe_Collections.Look(ref workTypeColors, "workTypeColors", LookMode.Deep);
            Scribe_Collections.Look(ref skillTintColors, "skillTintColors", LookMode.Deep);
            Scribe_Collections.Look(ref qualityColors, "qualityColors", LookMode.Deep);
            Scribe_Values.Look(ref zoneSystemEnabled, "zoneSystemEnabled", DefaultZoneSystemEnabled);
            Scribe_Values.Look(ref safeZoneModuleEnabled, "safeZoneModuleEnabled", DefaultSafeZoneModuleEnabled);
            Scribe_Values.Look(ref safeZonesEnabled, "safeZonesEnabled", false);
            Scribe_Values.Look(ref safeZoneDangerWeight, "safeZoneDangerWeight", SafeZoneWeights.DefaultDanger);
            Scribe_Values.Look(ref safeZoneTemperatureWeight, "safeZoneTemperatureWeight", SafeZoneWeights.DefaultTemperature);
            Scribe_Values.Look(ref safeZoneEnvironmentWeight, "safeZoneEnvironmentWeight", SafeZoneWeights.DefaultEnvironment);
            Scribe_Values.Look(ref safeZoneDistanceWeight, "safeZoneDistanceWeight", SafeZoneWeights.DefaultDistance);
            Scribe_Values.Look(ref safeZoneComfortWeight, "safeZoneComfortWeight", SafeZoneWeights.DefaultComfort);

            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                if (recommendationPins == null) recommendationPins = new List<string>();
                if (passionWeights == null) passionWeights = new List<PassionWeightEntry>();
                if (workTypeColors == null) workTypeColors = new List<WorkTypeColorEntry>();
                if (skillTintColors == null) skillTintColors = new List<SkillTintColorEntry>();
                if (qualityColors == null) qualityColors = new List<QualityColorEntry>();
                foreach (SkillTintColorEntry entry in skillTintColors)
                {
                    entry?.Normalize();
                }
                foreach (QualityColorEntry entry in qualityColors)
                {
                    entry?.Normalize();
                }
                focusPriorityColumns = HourFocusStack.ClampPriorityColumns(focusPriorityColumns);
                workControlZoneColumn = ZonePolicyRules.ResolveWorkControlZoneColumn(
                    workControlZoneColumn, ref workControlZoneColumnVersion);
                uiRefreshIntervalTicks = UiRefreshRules.ResolveInterval(uiRefreshIntervalTicks);
                safeZoneDangerWeight = SafeZoneWeights.Clamp(safeZoneDangerWeight);
                safeZoneTemperatureWeight = SafeZoneWeights.Clamp(safeZoneTemperatureWeight);
                safeZoneEnvironmentWeight = SafeZoneWeights.Clamp(safeZoneEnvironmentWeight);
                safeZoneDistanceWeight = SafeZoneWeights.Clamp(safeZoneDistanceWeight);
                safeZoneComfortWeight = SafeZoneWeights.Clamp(safeZoneComfortWeight);
            }
        }
    }

    public class PassionWeightEntry : IExposable
    {
        public string defName = "";
        public int level0Score;
        public int perLevelBonus;
        public int minLevel;
        public string level0Buffer = "";
        public string perLevelBuffer = "";
        public string minLevelBuffer = "";

        public void ExposeData()
        {
            Scribe_Values.Look(ref defName, "defName", "");
            Scribe_Values.Look(ref level0Score, "level0Score", 0);
            Scribe_Values.Look(ref perLevelBonus, "perLevelBonus", 0);
            Scribe_Values.Look(ref minLevel, "minLevel", 0);
            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                // Widgets.TextFieldNumeric only seeds a null buffer, so an empty one
                // renders a blank box even though the score above was persisted.
                SyncBuffers();
            }
        }

        /// <summary>
        /// Copies the scores into the edit buffers. Call once whenever a score
        /// changes, never while drawing: a focused field must stay clearable.
        /// </summary>
        public void SyncBuffers()
        {
            level0Buffer = level0Score.ToString();
            perLevelBuffer = perLevelBonus.ToString();
            minLevelBuffer = minLevel.ToString();
        }
    }

    public class WorkTypeColorEntry : IExposable
    {
        public string defName = "";
        public float r;
        public float g;
        public float b;

        public void ExposeData()
        {
            Scribe_Values.Look(ref defName, "defName", "");
            Scribe_Values.Look(ref r, "r");
            Scribe_Values.Look(ref g, "g");
            Scribe_Values.Look(ref b, "b");
        }
    }

    /// <summary>
    /// Optional skill capacity tint override persisted from the Mod Config WorkType tab.
    /// Stop is clamped to the five <see cref="SkillTintRules"/> slots and RGB components
    /// to 0..1 when loaded.
    /// </summary>
    public class SkillTintColorEntry : IExposable
    {
        public int stop;
        public float r;
        public float g;
        public float b;

        public void ExposeData()
        {
            Scribe_Values.Look(ref stop, "stop", 0);
            Scribe_Values.Look(ref r, "r");
            Scribe_Values.Look(ref g, "g");
            Scribe_Values.Look(ref b, "b");
            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                Normalize();
            }
        }

        public void Normalize()
        {
            stop = SkillTintRules.ClampStop(stop);
            r = SkillTintRules.Clamp01(r);
            g = SkillTintRules.Clamp01(g);
            b = SkillTintRules.Clamp01(b);
        }
    }

    /// <summary>
    /// Optional quality color override persisted for the future Mod Config color tool.
    /// Quality is clamped to the seven <see cref="QualityColorRules"/> slots and RGB
    /// components to 0..1 when loaded.
    /// </summary>
    public class QualityColorEntry : IExposable
    {
        public int quality;
        public float r;
        public float g;
        public float b;

        public void ExposeData()
        {
            Scribe_Values.Look(ref quality, "quality", 0);
            Scribe_Values.Look(ref r, "r");
            Scribe_Values.Look(ref g, "g");
            Scribe_Values.Look(ref b, "b");
            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                Normalize();
            }
        }

        public void Normalize()
        {
            quality = QualityColorRules.ClampQuality(quality);
            r = QualityColorRules.Clamp01(r);
            g = QualityColorRules.Clamp01(g);
            b = QualityColorRules.Clamp01(b);
        }
    }
}
