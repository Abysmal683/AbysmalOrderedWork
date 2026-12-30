using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace AbysmalOrderedWork.Core
{
    /// <summary>
    /// Portable perfect copy of every global Abysmal Ordered Work configuration value:
    /// ModSettings, global WorkType profiles, and the fixed global libraries.
    /// Never contains save-local state, absolute paths or pawn/map references.
    /// </summary>
    public sealed class GlobalConfigSnapshot
    {
        public const string CurrentFormat = "abysmalorderedwork.globalconfig";
        public const int CurrentSchemaVersion = 1;

        [JsonPropertyName("format")]
        public string Format { get; set; } = CurrentFormat;

        [JsonPropertyName("schemaVersion")]
        public int SchemaVersion { get; set; } = CurrentSchemaVersion;

        [JsonPropertyName("exportedUtc")]
        public string ExportedUtc { get; set; } = "";

        [JsonPropertyName("source")]
        public GlobalConfigSource? Source { get; set; }

        [JsonPropertyName("settings")]
        public GlobalConfigSettingsData? Settings { get; set; }

        [JsonPropertyName("profiles")]
        public GlobalConfigProfilesData? Profiles { get; set; }

        [JsonPropertyName("equipmentSets")]
        public List<EquipmentSet> EquipmentSets { get; set; } = new List<EquipmentSet>();

        [JsonPropertyName("schedulePresets")]
        public List<SchedulePresetData> SchedulePresets { get; set; } =
            new List<SchedulePresetData>();

        [JsonPropertyName("focusPresets")]
        public List<FocusPresetData> FocusPresets { get; set; } =
            new List<FocusPresetData>();

        [JsonPropertyName("workPresets")]
        public List<WorkPresetData> WorkPresets { get; set; } =
            new List<WorkPresetData>();
    }

    /// <summary>Advisory export metadata; never auto-installs mods or reads saves.</summary>
    public sealed class GlobalConfigSource
    {
        [JsonPropertyName("modVersion")]
        public string ModVersion { get; set; } = "";

        [JsonPropertyName("gameVersion")]
        public string GameVersion { get; set; } = "";

        [JsonPropertyName("activeMods")]
        public List<string> ActiveMods { get; set; } = new List<string>();
    }

    /// <summary>
    /// Every persisted global ModSettings value. Property names match the
    /// ModSettings XML Scribe keys; legacy migration-only keys are excluded.
    /// </summary>
    public sealed class GlobalConfigSettingsData
    {
        [JsonPropertyName("autoRecommendNewColony")]
        public bool AutoRecommendNewColony { get; set; } = true;

        [JsonPropertyName("keepDestroyedPawnOrders")]
        public bool KeepDestroyedPawnOrders { get; set; }

        [JsonPropertyName("allowEmptyOrigin")]
        public bool AllowEmptyOrigin { get; set; }

        [JsonPropertyName("workControlHeight")]
        public float WorkControlHeight { get; set; }

        [JsonPropertyName("workControlDragSlotBody")]
        public bool WorkControlDragSlotBody { get; set; } = true;

        [JsonPropertyName("workControlZoneColumn")]
        public bool WorkControlZoneColumn { get; set; } =
            ZonePolicyRules.DefaultWorkControlZoneColumn;

        [JsonPropertyName("workControlZoneColumnVersion")]
        public int WorkControlZoneColumnVersion { get; set; }

        [JsonPropertyName("uiRefreshIntervalTicks")]
        public int UiRefreshIntervalTicks { get; set; } =
            UiRefreshRules.DefaultIntervalTicks;

        [JsonPropertyName("focusPlanningEnabled")]
        public bool FocusPlanningEnabled { get; set; } =
            HourFocusStack.DefaultFocusPlanningEnabled;

        [JsonPropertyName("focusPriorityColumns")]
        public int FocusPriorityColumns { get; set; } =
            HourFocusStack.DefaultPriorityColumns;

        [JsonPropertyName("hideWorkTab")]
        public bool HideWorkTab { get; set; } = MainTabVisibilityRules.DefaultHideWorkTab;

        [JsonPropertyName("hideScheduleTab")]
        public bool HideScheduleTab { get; set; } = MainTabVisibilityRules.DefaultHideScheduleTab;

        [JsonPropertyName("prioritizeLowSkillPassion")]
        public bool PrioritizeLowSkillPassion { get; set; } = true;

        [JsonPropertyName("equipmentEnabled")]
        public bool EquipmentEnabled { get; set; } = true;

        [JsonPropertyName("equipmentIdleWholeMap")]
        public bool EquipmentIdleWholeMap { get; set; }

        [JsonPropertyName("equipmentSearchRadius")]
        public int EquipmentSearchRadius { get; set; } = 16;

        [JsonPropertyName("equipmentAnchorSearchMarginPercent")]
        public int EquipmentAnchorSearchMarginPercent { get; set; }

        [JsonPropertyName("equipmentAnchorSearchCount")]
        public int EquipmentAnchorSearchCount { get; set; } = 3;

        [JsonPropertyName("equipmentPrimaryMode")]
        public int EquipmentPrimaryMode { get; set; } =
            (int)PrimaryControlMode.Secondary;

        [JsonPropertyName("huntingWeaponMode")]
        public int HuntingWeaponMode { get; set; } =
            (int)AbysmalOrderedWork.Core.HuntingWeaponMode.SearchRanged;

        [JsonPropertyName("equipmentAnchorOverlapWarning")]
        public bool EquipmentAnchorOverlapWarning { get; set; } = true;

        [JsonPropertyName("equipmentDebugSearchAreas")]
        public bool EquipmentDebugSearchAreas { get; set; }

        [JsonPropertyName("equipmentApparelDragGap")]
        public bool EquipmentApparelDragGap { get; set; } = true;

        [JsonPropertyName("lockManualPrimary")]
        public bool LockManualPrimary { get; set; }

        [JsonPropertyName("logCategories")]
        public int LogCategories { get; set; }

        [JsonPropertyName("skillFilterLevel")]
        public bool SkillFilterLevel { get; set; } = true;

        [JsonPropertyName("skillFilterPassion")]
        public bool SkillFilterPassion { get; set; } = true;

        [JsonPropertyName("skillFilterExpertise")]
        public bool SkillFilterExpertise { get; set; }

        [JsonPropertyName("skillFilterMods")]
        public bool SkillFilterMods { get; set; } = true;

        [JsonPropertyName("recommendationPins")]
        public List<string> RecommendationPins { get; set; } = new List<string>();

        [JsonPropertyName("passionWeights")]
        public List<GlobalConfigPassionWeightData> PassionWeights { get; set; } =
            new List<GlobalConfigPassionWeightData>();

        [JsonPropertyName("workTypeColors")]
        public List<GlobalConfigWorkTypeColorData> WorkTypeColors { get; set; } =
            new List<GlobalConfigWorkTypeColorData>();

        [JsonPropertyName("skillTintColors")]
        public List<GlobalConfigSkillTintColorData> SkillTintColors { get; set; } =
            new List<GlobalConfigSkillTintColorData>();

        [JsonPropertyName("qualityColors")]
        public List<GlobalConfigQualityColorData> QualityColors { get; set; } =
            new List<GlobalConfigQualityColorData>();

        [JsonPropertyName("autoImportTagsMode")]
        public int AutoImportTagsMode { get; set; } = (int)AutoImportMode.None;

        [JsonPropertyName("autoImportTagsList")]
        public List<string> AutoImportTagsList { get; set; } = new List<string>();

        [JsonPropertyName("autoImportTagsIncludeWorkTypes")]
        public bool AutoImportTagsIncludeWorkTypes { get; set; }

        [JsonPropertyName("autoImportSchedulerMode")]
        public int AutoImportSchedulerMode { get; set; } = (int)AutoImportMode.None;

        [JsonPropertyName("autoImportSchedulerList")]
        public List<string> AutoImportSchedulerList { get; set; } = new List<string>();

        [JsonPropertyName("autoImportFocusMode")]
        public int AutoImportFocusMode { get; set; } = (int)AutoImportMode.None;

        [JsonPropertyName("autoImportFocusList")]
        public List<string> AutoImportFocusList { get; set; } = new List<string>();

        [JsonPropertyName("workTypeClothingTags")]
        public List<GlobalConfigClothingTagData> WorkTypeClothingTags { get; set; } =
            new List<GlobalConfigClothingTagData>();

        [JsonPropertyName("zoneSystemEnabled")]
        public bool ZoneSystemEnabled { get; set; } =
            ZoneFeatureRules.DefaultZoneSystemEnabled;

        [JsonPropertyName("safeZoneModuleEnabled")]
        public bool SafeZoneModuleEnabled { get; set; } =
            ZoneFeatureRules.DefaultSafeZoneModuleEnabled;

        [JsonPropertyName("safeZonesEnabled")]
        public bool SafeZonesEnabled { get; set; }

        [JsonPropertyName("safeZoneDangerWeight")]
        public int SafeZoneDangerWeight { get; set; } = SafeZoneWeights.DefaultDanger;

        [JsonPropertyName("safeZoneTemperatureWeight")]
        public int SafeZoneTemperatureWeight { get; set; } =
            SafeZoneWeights.DefaultTemperature;

        [JsonPropertyName("safeZoneEnvironmentWeight")]
        public int SafeZoneEnvironmentWeight { get; set; } =
            SafeZoneWeights.DefaultEnvironment;

        [JsonPropertyName("safeZoneDistanceWeight")]
        public int SafeZoneDistanceWeight { get; set; } =
            SafeZoneWeights.DefaultDistance;

        [JsonPropertyName("safeZoneComfortWeight")]
        public int SafeZoneComfortWeight { get; set; } =
            SafeZoneWeights.DefaultComfort;

        public void Normalize()
        {
            int zoneColumnVersion = WorkControlZoneColumnVersion;
            WorkControlZoneColumn = ZonePolicyRules.ResolveWorkControlZoneColumn(
                WorkControlZoneColumn, ref zoneColumnVersion);
            WorkControlZoneColumnVersion = zoneColumnVersion;
            UiRefreshIntervalTicks = UiRefreshRules.ResolveInterval(UiRefreshIntervalTicks);
            FocusPriorityColumns =
                HourFocusStack.ClampPriorityColumns(FocusPriorityColumns);
            EquipmentPrimaryMode = (int)PrimaryControlRules.NormalizeMode(
                EquipmentPrimaryMode);
            HuntingWeaponMode = (int)HuntingStateRules.NormalizeMode(HuntingWeaponMode);
            AutoImportTagsMode = (int)AutoImportRules.NormalizeMode(AutoImportTagsMode);
            AutoImportSchedulerMode =
                (int)AutoImportRules.NormalizeMode(AutoImportSchedulerMode);
            AutoImportFocusMode = (int)AutoImportRules.NormalizeMode(AutoImportFocusMode);
            RecommendationPins = NormalizeStrings(RecommendationPins, trim: true);
            AutoImportTagsList = AutoImportRules.NormalizeNames(AutoImportTagsList);
            AutoImportSchedulerList =
                AutoImportRules.NormalizeNames(AutoImportSchedulerList);
            AutoImportFocusList = AutoImportRules.NormalizeNames(AutoImportFocusList);
            PassionWeights = NormalizePassionWeights(PassionWeights);
            WorkTypeColors = NormalizeWorkTypeColors(WorkTypeColors);
            SkillTintColors = NormalizeSkillTintColors(SkillTintColors);
            QualityColors = NormalizeQualityColors(QualityColors);
            WorkTypeClothingTags = NormalizeClothingTags(WorkTypeClothingTags);
            SafeZoneDangerWeight = SafeZoneWeights.Clamp(SafeZoneDangerWeight);
            SafeZoneTemperatureWeight =
                SafeZoneWeights.Clamp(SafeZoneTemperatureWeight);
            SafeZoneEnvironmentWeight =
                SafeZoneWeights.Clamp(SafeZoneEnvironmentWeight);
            SafeZoneDistanceWeight = SafeZoneWeights.Clamp(SafeZoneDistanceWeight);
            SafeZoneComfortWeight = SafeZoneWeights.Clamp(SafeZoneComfortWeight);
        }

        public GlobalConfigSettingsData Clone()
        {
            GlobalConfigSettingsData copy = new GlobalConfigSettingsData
            {
                AutoRecommendNewColony = AutoRecommendNewColony,
                KeepDestroyedPawnOrders = KeepDestroyedPawnOrders,
                AllowEmptyOrigin = AllowEmptyOrigin,
                WorkControlHeight = WorkControlHeight,
                WorkControlDragSlotBody = WorkControlDragSlotBody,
                WorkControlZoneColumn = WorkControlZoneColumn,
                WorkControlZoneColumnVersion = WorkControlZoneColumnVersion,
                UiRefreshIntervalTicks = UiRefreshIntervalTicks,
                FocusPlanningEnabled = FocusPlanningEnabled,
                FocusPriorityColumns = FocusPriorityColumns,
                HideWorkTab = HideWorkTab,
                HideScheduleTab = HideScheduleTab,
                PrioritizeLowSkillPassion = PrioritizeLowSkillPassion,
                EquipmentEnabled = EquipmentEnabled,
                EquipmentIdleWholeMap = EquipmentIdleWholeMap,
                EquipmentSearchRadius = EquipmentSearchRadius,
                EquipmentAnchorSearchMarginPercent = EquipmentAnchorSearchMarginPercent,
                EquipmentAnchorSearchCount = EquipmentAnchorSearchCount,
                EquipmentPrimaryMode = EquipmentPrimaryMode,
                HuntingWeaponMode = HuntingWeaponMode,
                EquipmentAnchorOverlapWarning = EquipmentAnchorOverlapWarning,
                EquipmentDebugSearchAreas = EquipmentDebugSearchAreas,
                EquipmentApparelDragGap = EquipmentApparelDragGap,
                LockManualPrimary = LockManualPrimary,
                LogCategories = LogCategories,
                SkillFilterLevel = SkillFilterLevel,
                SkillFilterPassion = SkillFilterPassion,
                SkillFilterExpertise = SkillFilterExpertise,
                SkillFilterMods = SkillFilterMods,
                RecommendationPins = new List<string>(
                    RecommendationPins ?? new List<string>()),
                PassionWeights = new List<GlobalConfigPassionWeightData>(),
                WorkTypeColors = new List<GlobalConfigWorkTypeColorData>(),
                SkillTintColors = new List<GlobalConfigSkillTintColorData>(),
                QualityColors = new List<GlobalConfigQualityColorData>(),
                AutoImportTagsMode = AutoImportTagsMode,
                AutoImportTagsList = new List<string>(
                    AutoImportTagsList ?? new List<string>()),
                AutoImportTagsIncludeWorkTypes = AutoImportTagsIncludeWorkTypes,
                AutoImportSchedulerMode = AutoImportSchedulerMode,
                AutoImportSchedulerList = new List<string>(
                    AutoImportSchedulerList ?? new List<string>()),
                AutoImportFocusMode = AutoImportFocusMode,
                AutoImportFocusList = new List<string>(
                    AutoImportFocusList ?? new List<string>()),
                WorkTypeClothingTags = new List<GlobalConfigClothingTagData>(),
                ZoneSystemEnabled = ZoneSystemEnabled,
                SafeZoneModuleEnabled = SafeZoneModuleEnabled,
                SafeZonesEnabled = SafeZonesEnabled,
                SafeZoneDangerWeight = SafeZoneDangerWeight,
                SafeZoneTemperatureWeight = SafeZoneTemperatureWeight,
                SafeZoneEnvironmentWeight = SafeZoneEnvironmentWeight,
                SafeZoneDistanceWeight = SafeZoneDistanceWeight,
                SafeZoneComfortWeight = SafeZoneComfortWeight
            };
            foreach (GlobalConfigPassionWeightData? entry in
                PassionWeights ?? new List<GlobalConfigPassionWeightData>())
            {
                if (entry != null)
                {
                    copy.PassionWeights.Add(entry.Clone());
                }
            }
            foreach (GlobalConfigWorkTypeColorData? entry in
                WorkTypeColors ?? new List<GlobalConfigWorkTypeColorData>())
            {
                if (entry != null)
                {
                    copy.WorkTypeColors.Add(entry.Clone());
                }
            }
            foreach (GlobalConfigSkillTintColorData? entry in
                SkillTintColors ?? new List<GlobalConfigSkillTintColorData>())
            {
                if (entry != null)
                {
                    copy.SkillTintColors.Add(entry.Clone());
                }
            }
            foreach (GlobalConfigQualityColorData? entry in
                QualityColors ?? new List<GlobalConfigQualityColorData>())
            {
                if (entry != null)
                {
                    copy.QualityColors.Add(entry.Clone());
                }
            }
            foreach (GlobalConfigClothingTagData? entry in
                WorkTypeClothingTags ?? new List<GlobalConfigClothingTagData>())
            {
                if (entry != null)
                {
                    copy.WorkTypeClothingTags.Add(entry.Clone());
                }
            }
            return copy;
        }

        private static List<string> NormalizeStrings(IEnumerable<string?>? values,
            bool trim)
        {
            List<string> result = new List<string>();
            if (values == null)
            {
                return result;
            }
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string? raw in values)
            {
                string value = trim ? (raw ?? "").Trim() : (raw ?? "");
                if (value.Length > 0 && seen.Add(value))
                {
                    result.Add(value);
                }
            }
            return result;
        }

        private static List<GlobalConfigPassionWeightData> NormalizePassionWeights(
            IEnumerable<GlobalConfigPassionWeightData?>? entries)
        {
            List<GlobalConfigPassionWeightData> result =
                new List<GlobalConfigPassionWeightData>();
            if (entries == null)
            {
                return result;
            }
            foreach (GlobalConfigPassionWeightData? entry in entries)
            {
                if (entry == null || string.IsNullOrWhiteSpace(entry.DefName))
                {
                    continue;
                }
                result.Add(new GlobalConfigPassionWeightData
                {
                    DefName = entry.DefName.Trim(),
                    Level0Score = entry.Level0Score,
                    PerLevelBonus = entry.PerLevelBonus,
                    MinLevel = entry.MinLevel
                });
            }
            return result;
        }

        private static List<GlobalConfigWorkTypeColorData> NormalizeWorkTypeColors(
            IEnumerable<GlobalConfigWorkTypeColorData?>? entries)
        {
            List<GlobalConfigWorkTypeColorData> result =
                new List<GlobalConfigWorkTypeColorData>();
            if (entries == null)
            {
                return result;
            }
            foreach (GlobalConfigWorkTypeColorData? entry in entries)
            {
                if (entry == null || string.IsNullOrWhiteSpace(entry.DefName))
                {
                    continue;
                }
                result.Add(new GlobalConfigWorkTypeColorData
                {
                    DefName = entry.DefName.Trim(),
                    R = SkillTintRules.Clamp01(entry.R),
                    G = SkillTintRules.Clamp01(entry.G),
                    B = SkillTintRules.Clamp01(entry.B)
                });
            }
            return result;
        }

        private static List<GlobalConfigSkillTintColorData> NormalizeSkillTintColors(
            IEnumerable<GlobalConfigSkillTintColorData?>? entries)
        {
            List<GlobalConfigSkillTintColorData> result =
                new List<GlobalConfigSkillTintColorData>();
            if (entries == null)
            {
                return result;
            }
            foreach (GlobalConfigSkillTintColorData? entry in entries)
            {
                if (entry == null)
                {
                    continue;
                }
                result.Add(new GlobalConfigSkillTintColorData
                {
                    Stop = SkillTintRules.ClampStop(entry.Stop),
                    R = SkillTintRules.Clamp01(entry.R),
                    G = SkillTintRules.Clamp01(entry.G),
                    B = SkillTintRules.Clamp01(entry.B)
                });
            }
            return result;
        }

        private static List<GlobalConfigQualityColorData> NormalizeQualityColors(
            IEnumerable<GlobalConfigQualityColorData?>? entries)
        {
            List<GlobalConfigQualityColorData> result =
                new List<GlobalConfigQualityColorData>();
            if (entries == null)
            {
                return result;
            }
            foreach (GlobalConfigQualityColorData? entry in entries)
            {
                if (entry == null)
                {
                    continue;
                }
                result.Add(new GlobalConfigQualityColorData
                {
                    Quality = QualityColorRules.ClampQuality(entry.Quality),
                    R = QualityColorRules.Clamp01(entry.R),
                    G = QualityColorRules.Clamp01(entry.G),
                    B = QualityColorRules.Clamp01(entry.B)
                });
            }
            return result;
        }

        private static List<GlobalConfigClothingTagData> NormalizeClothingTags(
            IEnumerable<GlobalConfigClothingTagData?>? entries)
        {
            List<WorkTypeClothingTag> list = new List<WorkTypeClothingTag>();
            if (entries != null)
            {
                foreach (GlobalConfigClothingTagData? entry in entries)
                {
                    if (entry == null)
                    {
                        continue;
                    }
                    list.Add(new WorkTypeClothingTag(entry.WorkTypeDefName,
                        entry.TagName));
                }
            }
            List<WorkTypeClothingTag> normalized =
                WorkTypeClothingTagRules.Normalize(list);
            List<GlobalConfigClothingTagData> result =
                new List<GlobalConfigClothingTagData>();
            foreach (WorkTypeClothingTag tag in normalized)
            {
                result.Add(new GlobalConfigClothingTagData
                {
                    WorkTypeDefName = tag.workTypeDefName,
                    TagName = tag.tagName
                });
            }
            return result;
        }
    }

    public sealed class GlobalConfigPassionWeightData
    {
        [JsonPropertyName("defName")]
        public string DefName { get; set; } = "";

        [JsonPropertyName("level0Score")]
        public int Level0Score { get; set; }

        [JsonPropertyName("perLevelBonus")]
        public int PerLevelBonus { get; set; }

        [JsonPropertyName("minLevel")]
        public int MinLevel { get; set; }

        public GlobalConfigPassionWeightData Clone()
        {
            return new GlobalConfigPassionWeightData
            {
                DefName = DefName ?? "",
                Level0Score = Level0Score,
                PerLevelBonus = PerLevelBonus,
                MinLevel = MinLevel
            };
        }
    }

    public sealed class GlobalConfigWorkTypeColorData
    {
        [JsonPropertyName("defName")]
        public string DefName { get; set; } = "";

        [JsonPropertyName("r")]
        public float R { get; set; }

        [JsonPropertyName("g")]
        public float G { get; set; }

        [JsonPropertyName("b")]
        public float B { get; set; }

        public GlobalConfigWorkTypeColorData Clone()
        {
            return new GlobalConfigWorkTypeColorData
            {
                DefName = DefName ?? "",
                R = R,
                G = G,
                B = B
            };
        }
    }

    public sealed class GlobalConfigSkillTintColorData
    {
        [JsonPropertyName("stop")]
        public int Stop { get; set; }

        [JsonPropertyName("r")]
        public float R { get; set; }

        [JsonPropertyName("g")]
        public float G { get; set; }

        [JsonPropertyName("b")]
        public float B { get; set; }

        public GlobalConfigSkillTintColorData Clone()
        {
            return new GlobalConfigSkillTintColorData
            {
                Stop = Stop,
                R = R,
                G = G,
                B = B
            };
        }
    }

    public sealed class GlobalConfigQualityColorData
    {
        [JsonPropertyName("quality")]
        public int Quality { get; set; }

        [JsonPropertyName("r")]
        public float R { get; set; }

        [JsonPropertyName("g")]
        public float G { get; set; }

        [JsonPropertyName("b")]
        public float B { get; set; }

        public GlobalConfigQualityColorData Clone()
        {
            return new GlobalConfigQualityColorData
            {
                Quality = Quality,
                R = R,
                G = G,
                B = B
            };
        }
    }

    public sealed class GlobalConfigClothingTagData
    {
        [JsonPropertyName("workTypeDefName")]
        public string WorkTypeDefName { get; set; } = "";

        [JsonPropertyName("tagName")]
        public string TagName { get; set; } = "";

        public GlobalConfigClothingTagData Clone()
        {
            return new GlobalConfigClothingTagData
            {
                WorkTypeDefName = WorkTypeDefName ?? "",
                TagName = TagName ?? ""
            };
        }
    }

    public sealed class GlobalConfigProfilesData
    {
        [JsonPropertyName("activeProfile")]
        public string ActiveProfile { get; set; } = "default";

        [JsonPropertyName("profiles")]
        public List<GlobalConfigProfileData> Profiles { get; set; } =
            new List<GlobalConfigProfileData>();

        public void Normalize()
        {
            ActiveProfile = (ActiveProfile ?? "").Trim();
            List<GlobalConfigProfileData> normalized =
                new List<GlobalConfigProfileData>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (GlobalConfigProfileData? profile in
                Profiles ?? new List<GlobalConfigProfileData>())
            {
                if (profile == null)
                {
                    continue;
                }
                profile.Normalize();
                if (seen.Add(profile.Profile))
                {
                    normalized.Add(profile);
                }
            }
            Profiles = normalized;
            if (ActiveProfile.Length == 0)
            {
                ActiveProfile = Profiles.Count > 0
                    ? Profiles[0].Profile
                    : "default";
            }
        }

        public GlobalConfigProfilesData Clone()
        {
            GlobalConfigProfilesData copy = new GlobalConfigProfilesData
            {
                ActiveProfile = ActiveProfile ?? "default",
                Profiles = new List<GlobalConfigProfileData>()
            };
            foreach (GlobalConfigProfileData? profile in
                Profiles ?? new List<GlobalConfigProfileData>())
            {
                if (profile != null)
                {
                    copy.Profiles.Add(profile.Clone());
                }
            }
            return copy;
        }
    }

    public sealed class GlobalConfigProfileData
    {
        public const int CurrentSchemaVersion = 3;

        [JsonPropertyName("schemaVersion")]
        public int SchemaVersion { get; set; } = CurrentSchemaVersion;

        [JsonPropertyName("profile")]
        public string Profile { get; set; } = "default";

        [JsonPropertyName("createdUtc")]
        public string CreatedUtc { get; set; } = "";

        [JsonPropertyName("mods")]
        public List<GlobalConfigModData> Mods { get; set; } =
            new List<GlobalConfigModData>();

        [JsonPropertyName("workTypes")]
        public Dictionary<string, GlobalConfigWorkTypeData> WorkTypes { get; set; } =
            new Dictionary<string, GlobalConfigWorkTypeData>(StringComparer.Ordinal);

        public void Normalize()
        {
            if (SchemaVersion <= 0)
            {
                SchemaVersion = CurrentSchemaVersion;
            }
            Profile = string.IsNullOrWhiteSpace(Profile) ? "default" : Profile.Trim();
            CreatedUtc = CreatedUtc ?? "";
            List<GlobalConfigModData> mods = new List<GlobalConfigModData>();
            foreach (GlobalConfigModData? mod in Mods ?? new List<GlobalConfigModData>())
            {
                if (mod == null || string.IsNullOrWhiteSpace(mod.PackageId))
                {
                    continue;
                }
                mods.Add(new GlobalConfigModData
                {
                    PackageId = mod.PackageId.Trim(),
                    Name = (mod.Name ?? "").Trim()
                });
            }
            Mods = mods;

            Dictionary<string, GlobalConfigWorkTypeData> workTypes =
                new Dictionary<string, GlobalConfigWorkTypeData>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, GlobalConfigWorkTypeData> pair in
                WorkTypes ?? new Dictionary<string, GlobalConfigWorkTypeData>())
            {
                string key = (pair.Key ?? "").Trim();
                if (key.Length == 0 || pair.Value == null)
                {
                    continue;
                }
                GlobalConfigWorkTypeData workType = pair.Value;
                workType.Normalize();
                workTypes[key] = workType;
            }
            WorkTypes = workTypes;
        }

        public GlobalConfigProfileData Clone()
        {
            GlobalConfigProfileData copy = new GlobalConfigProfileData
            {
                SchemaVersion = SchemaVersion,
                Profile = Profile ?? "default",
                CreatedUtc = CreatedUtc ?? "",
                Mods = new List<GlobalConfigModData>(),
                WorkTypes =
                    new Dictionary<string, GlobalConfigWorkTypeData>(StringComparer.Ordinal)
            };
            foreach (GlobalConfigModData? mod in Mods ?? new List<GlobalConfigModData>())
            {
                if (mod != null)
                {
                    copy.Mods.Add(new GlobalConfigModData
                    {
                        PackageId = mod.PackageId,
                        Name = mod.Name
                    });
                }
            }
            foreach (KeyValuePair<string, GlobalConfigWorkTypeData> pair in
                WorkTypes ?? new Dictionary<string, GlobalConfigWorkTypeData>())
            {
                if (pair.Value != null)
                {
                    copy.WorkTypes[pair.Key] = pair.Value.Clone();
                }
            }
            return copy;
        }
    }

    public sealed class GlobalConfigWorkTypeData
    {
        [JsonPropertyName("vanilla")]
        public bool Vanilla { get; set; }

        [JsonPropertyName("base")]
        public string? Base { get; set; }

        [JsonPropertyName("label")]
        public string Label { get; set; } = "";

        [JsonPropertyName("actionWord")]
        public string ActionWord { get; set; } = "";

        [JsonPropertyName("description")]
        public string Description { get; set; } = "";

        [JsonPropertyName("visible")]
        public bool Visible { get; set; } = true;

        [JsonPropertyName("hidden")]
        public bool Hidden { get; set; }

        [JsonPropertyName("equipmentSetId")]
        public string EquipmentSetId { get; set; } = "";

        [JsonPropertyName("order")]
        public int Order { get; set; }

        [JsonPropertyName("mod")]
        public string Mod { get; set; } = "";

        [JsonPropertyName("givers")]
        public List<GlobalConfigGiverData> Givers { get; set; } =
            new List<GlobalConfigGiverData>();

        public void Normalize()
        {
            Base = string.IsNullOrWhiteSpace(Base) ? null : Base!.Trim();
            Label = Label ?? "";
            ActionWord = ActionWord ?? "";
            Description = Description ?? "";
            EquipmentSetId = (EquipmentSetId ?? "").Trim();
            Mod = (Mod ?? "").Trim();
            List<GlobalConfigGiverData> givers = new List<GlobalConfigGiverData>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (GlobalConfigGiverData? giver in
                Givers ?? new List<GlobalConfigGiverData>())
            {
                if (giver == null || string.IsNullOrEmpty(giver.DefName))
                {
                    continue;
                }
                if (seen.Add(giver.DefName))
                {
                    givers.Add(new GlobalConfigGiverData
                    {
                        DefName = giver.DefName,
                        Order = giver.Order,
                        Mod = giver.Mod ?? ""
                    });
                }
            }
            Givers = givers;
        }

        public GlobalConfigWorkTypeData Clone()
        {
            GlobalConfigWorkTypeData copy = new GlobalConfigWorkTypeData
            {
                Vanilla = Vanilla,
                Base = Base,
                Label = Label ?? "",
                ActionWord = ActionWord ?? "",
                Description = Description ?? "",
                Visible = Visible,
                Hidden = Hidden,
                EquipmentSetId = EquipmentSetId ?? "",
                Order = Order,
                Mod = Mod ?? "",
                Givers = new List<GlobalConfigGiverData>()
            };
            foreach (GlobalConfigGiverData? giver in
                Givers ?? new List<GlobalConfigGiverData>())
            {
                if (giver != null)
                {
                    copy.Givers.Add(new GlobalConfigGiverData
                    {
                        DefName = giver.DefName,
                        Order = giver.Order,
                        Mod = giver.Mod
                    });
                }
            }
            return copy;
        }
    }

    public sealed class GlobalConfigGiverData
    {
        [JsonPropertyName("defName")]
        public string DefName { get; set; } = "";

        [JsonPropertyName("order")]
        public int Order { get; set; }

        [JsonPropertyName("mod")]
        public string Mod { get; set; } = "";
    }

    public sealed class GlobalConfigModData
    {
        [JsonPropertyName("packageId")]
        public string PackageId { get; set; } = "";

        [JsonPropertyName("name")]
        public string Name { get; set; } = "";
    }

    /// <summary>
    /// Optional def/mod knowledge for missing-content warnings. Every predicate
    /// is optional; when a predicate is missing that section reports no warning.
    /// </summary>
    public sealed class GlobalConfigValidationContext
    {
        public Func<string, bool>? IsThingDefKnown { get; set; }
        public Func<string, bool>? IsWorkTypeDefKnown { get; set; }
        public Func<string, bool>? IsGiverDefKnown { get; set; }
        public Func<string, bool>? IsTimeAssignmentDefKnown { get; set; }
        public Func<string, bool>? IsModKnown { get; set; }
    }

    /// <summary>
    /// Pure normalization and warning rules for the full global config snapshot.
    /// Never queries the DefDatabase and never strips unknown def or mod names.
    /// </summary>
    public static class GlobalConfigSnapshotRules
    {
        public static void Normalize(GlobalConfigSettingsData? settings)
        {
            settings?.Normalize();
        }

        public static void Normalize(GlobalConfigSnapshot? snapshot)
        {
            if (snapshot == null)
            {
                return;
            }
            snapshot.Format = GlobalConfigSnapshot.CurrentFormat;
            snapshot.SchemaVersion = GlobalConfigSnapshot.CurrentSchemaVersion;
            snapshot.ExportedUtc = snapshot.ExportedUtc ?? "";
            snapshot.Source = snapshot.Source ?? new GlobalConfigSource();
            snapshot.Source.ModVersion = snapshot.Source.ModVersion ?? "";
            snapshot.Source.GameVersion = snapshot.Source.GameVersion ?? "";
            snapshot.Source.ActiveMods = AutoImportRules.NormalizeNames(
                snapshot.Source.ActiveMods);
            snapshot.Settings = snapshot.Settings ?? new GlobalConfigSettingsData();
            snapshot.Settings.Normalize();
            snapshot.Profiles = snapshot.Profiles ?? new GlobalConfigProfilesData();
            snapshot.Profiles.Normalize();

            List<EquipmentSet> sets = new List<EquipmentSet>();
            foreach (EquipmentSet? set in
                snapshot.EquipmentSets ?? new List<EquipmentSet>())
            {
                if (set == null)
                {
                    continue;
                }
                set.SchemaVersion = EquipmentSet.CurrentSchemaVersion;
                set.Normalize();
                sets.Add(set);
            }
            snapshot.EquipmentSets = sets;

            List<SchedulePresetData> schedules = new List<SchedulePresetData>();
            foreach (SchedulePresetData? preset in
                snapshot.SchedulePresets ?? new List<SchedulePresetData>())
            {
                if (preset == null)
                {
                    continue;
                }
                preset.Normalize();
                schedules.Add(preset);
            }
            snapshot.SchedulePresets = schedules;

            List<FocusPresetData> focuses = new List<FocusPresetData>();
            foreach (FocusPresetData? preset in
                snapshot.FocusPresets ?? new List<FocusPresetData>())
            {
                if (preset == null)
                {
                    continue;
                }
                preset.Normalize();
                focuses.Add(preset);
            }
            snapshot.FocusPresets = focuses;

            List<WorkPresetData> works = new List<WorkPresetData>();
            foreach (WorkPresetData? preset in
                snapshot.WorkPresets ?? new List<WorkPresetData>())
            {
                if (preset == null)
                {
                    continue;
                }
                preset.Normalize();
                works.Add(preset);
            }
            snapshot.WorkPresets = works;
        }

        public static GlobalConfigSnapshot CloneNormalized(GlobalConfigSnapshot? snapshot)
        {
            GlobalConfigSnapshot copy = new GlobalConfigSnapshot
            {
                Format = GlobalConfigSnapshot.CurrentFormat,
                SchemaVersion = GlobalConfigSnapshot.CurrentSchemaVersion,
                ExportedUtc = snapshot?.ExportedUtc ?? "",
                Source = new GlobalConfigSource
                {
                    ModVersion = snapshot?.Source?.ModVersion ?? "",
                    GameVersion = snapshot?.Source?.GameVersion ?? "",
                    ActiveMods = new List<string>(
                        snapshot?.Source?.ActiveMods ?? new List<string>())
                },
                Settings = snapshot?.Settings?.Clone()
                    ?? new GlobalConfigSettingsData(),
                Profiles = snapshot?.Profiles?.Clone()
                    ?? new GlobalConfigProfilesData(),
                EquipmentSets = new List<EquipmentSet>(),
                SchedulePresets = new List<SchedulePresetData>(),
                FocusPresets = new List<FocusPresetData>(),
                WorkPresets = new List<WorkPresetData>()
            };
            foreach (EquipmentSet? set in
                snapshot?.EquipmentSets ?? new List<EquipmentSet>())
            {
                if (set != null)
                {
                    copy.EquipmentSets.Add(set.Clone());
                }
            }
            foreach (SchedulePresetData? preset in
                snapshot?.SchedulePresets ?? new List<SchedulePresetData>())
            {
                if (preset != null)
                {
                    copy.SchedulePresets.Add(preset.Clone());
                }
            }
            foreach (FocusPresetData? preset in
                snapshot?.FocusPresets ?? new List<FocusPresetData>())
            {
                if (preset != null)
                {
                    copy.FocusPresets.Add(preset.Clone());
                }
            }
            foreach (WorkPresetData? preset in
                snapshot?.WorkPresets ?? new List<WorkPresetData>())
            {
                if (preset != null)
                {
                    copy.WorkPresets.Add(preset.Clone());
                }
            }
            Normalize(copy);
            return copy;
        }

        public const string ProfileDefinedWorkTypePrefix = "AbysmalOrderedWork_";

        /// <summary>
        /// Synthetic WorkTypes created by Split/Merge live in the reserved
        /// AbysmalOrderedWork_ namespace and are defined by the profile itself before
        /// the profile is materialized into the live DefDatabase.
        /// </summary>
        public static bool IsProfileDefinedWorkType(string? defName)
        {
            string name = (defName ?? "").Trim();
            return name.Length > ProfileDefinedWorkTypePrefix.Length
                && name.StartsWith(ProfileDefinedWorkTypePrefix,
                    StringComparison.Ordinal);
        }

        public static HashSet<string> CollectProfileDefinedWorkTypes(
            GlobalConfigSnapshot? snapshot)
        {
            HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);
            foreach (GlobalConfigProfileData? profile in snapshot?.Profiles?.Profiles
                ?? new List<GlobalConfigProfileData>())
            {
                if (profile?.WorkTypes == null)
                {
                    continue;
                }
                foreach (string key in profile.WorkTypes.Keys)
                {
                    if (IsProfileDefinedWorkType(key))
                    {
                        names.Add(key.Trim());
                    }
                }
            }
            return names;
        }

        public static HashSet<string> CollectProfileDefinedWorkTypes(
            IEnumerable<string?>? defNames)
        {
            HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);
            if (defNames == null)
            {
                return names;
            }
            foreach (string? defName in defNames)
            {
                if (IsProfileDefinedWorkType(defName))
                {
                    names.Add(defName!.Trim());
                }
            }
            return names;
        }

        /// <summary>
        /// Adds profile-defined synthetic WorkType defNames to the WorkType
        /// knowledge predicate without suppressing genuinely missing external
        /// defs or changing any other predicate. Missing predicates stay absent.
        /// </summary>
        public static GlobalConfigValidationContext? WithProfileDefinedWorkTypes(
            GlobalConfigValidationContext? context, IEnumerable<string?>? defNames)
        {
            if (context == null || context.IsWorkTypeDefKnown == null)
            {
                return context;
            }
            HashSet<string> defined = CollectProfileDefinedWorkTypes(defNames);
            if (defined.Count == 0)
            {
                return context;
            }
            Func<string, bool> existing = context.IsWorkTypeDefKnown;
            return new GlobalConfigValidationContext
            {
                IsThingDefKnown = context.IsThingDefKnown,
                IsWorkTypeDefKnown = name =>
                {
                    string normalized = (name ?? "").Trim();
                    return (normalized.Length > 0 && defined.Contains(normalized))
                        || existing(name ?? "");
                },
                IsGiverDefKnown = context.IsGiverDefKnown,
                IsTimeAssignmentDefKnown = context.IsTimeAssignmentDefKnown,
                IsModKnown = context.IsModKnown
            };
        }

        public static List<SnapshotWarning> CollectWarnings(GlobalConfigSnapshot? snapshot,
            GlobalConfigValidationContext? context)
        {
            List<SnapshotWarning> warnings = new List<SnapshotWarning>();
            if (snapshot == null)
            {
                return warnings;
            }
            GlobalConfigValidationContext? effectiveContext =
                WithProfileDefinedWorkTypes(context,
                    CollectProfileDefinedWorkTypes(snapshot));
            if (effectiveContext == null)
            {
                return warnings;
            }
            context = effectiveContext;
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            CollectModWarnings(snapshot.Source?.ActiveMods, "source", context, warnings,
                seen);

            foreach (EquipmentSet? set in
                snapshot.EquipmentSets ?? new List<EquipmentSet>())
            {
                if (set == null)
                {
                    continue;
                }
                AddDefWarning("equipmentSet", set.WorkTypeDefName,
                    context.IsWorkTypeDefKnown, warnings, seen);
                foreach (CellRule? rule in set.Cells ?? new List<CellRule>())
                {
                    foreach (CellAlternative? alternative in
                        rule?.Alternatives ?? new List<CellAlternative>())
                    {
                        AddDefWarning("equipmentSet", alternative?.DefName,
                            context.IsThingDefKnown, warnings, seen);
                    }
                }
                foreach (InventoryGroup? group in
                    set.Inventory ?? new List<InventoryGroup>())
                {
                    foreach (InventoryAlternative? alternative in
                        group?.Alternatives ?? new List<InventoryAlternative>())
                    {
                        AddDefWarning("equipmentSet", alternative?.DefName,
                            context.IsThingDefKnown, warnings, seen);
                    }
                }
            }

            foreach (SchedulePresetData? preset in
                snapshot.SchedulePresets ?? new List<SchedulePresetData>())
            {
                if (preset?.Slots == null)
                {
                    continue;
                }
                foreach (string? slot in preset.Slots)
                {
                    AddDefWarning("schedulePreset", slot,
                        context.IsTimeAssignmentDefKnown, warnings, seen);
                }
            }

            foreach (FocusPresetData? preset in
                snapshot.FocusPresets ?? new List<FocusPresetData>())
            {
                if (preset?.Slots == null)
                {
                    continue;
                }
                foreach (List<string>? slot in preset.Slots)
                {
                    foreach (string? name in slot ?? new List<string>())
                    {
                        AddDefWarning("focusPreset", name,
                            context.IsWorkTypeDefKnown, warnings, seen);
                    }
                }
            }

            foreach (WorkPresetData? preset in
                snapshot.WorkPresets ?? new List<WorkPresetData>())
            {
                if (preset == null)
                {
                    continue;
                }
                foreach (string? workType in
                    preset.WorkTypes ?? new List<string>())
                {
                    AddDefWarning("workPreset", workType,
                        context.IsWorkTypeDefKnown, warnings, seen);
                }
                foreach (KeyValuePair<string, List<string>> pair in
                    preset.Givers ?? new Dictionary<string, List<string>>())
                {
                    AddDefWarning("workPreset", pair.Key,
                        context.IsWorkTypeDefKnown, warnings, seen);
                    foreach (string? giver in pair.Value ?? new List<string>())
                    {
                        AddDefWarning("workPreset", giver,
                            context.IsGiverDefKnown, warnings, seen);
                    }
                }
                CollectModWarnings(preset.Mods, "workPreset", context, warnings, seen);
            }

            foreach (GlobalConfigProfileData? profile in
                snapshot.Profiles?.Profiles ?? new List<GlobalConfigProfileData>())
            {
                if (profile == null)
                {
                    continue;
                }
                foreach (KeyValuePair<string, GlobalConfigWorkTypeData> pair in
                    profile.WorkTypes
                    ?? new Dictionary<string, GlobalConfigWorkTypeData>())
                {
                    string workType = (pair.Key ?? "").Trim();
                    if (workType.Length == 0)
                    {
                        continue;
                    }
                    if (context.IsWorkTypeDefKnown != null
                        && !context.IsWorkTypeDefKnown(workType))
                    {
                        AddWarning(SnapshotCode.MissingDef, "profile", workType,
                            "Missing WorkTypeDef '" + workType
                            + "' kept as text in profile '" + profile.Profile + "'.",
                            warnings, seen);
                    }
                    foreach (GlobalConfigGiverData? giver in
                        pair.Value?.Givers ?? new List<GlobalConfigGiverData>())
                    {
                        AddDefWarning("profile", giver?.DefName,
                            context.IsGiverDefKnown, warnings, seen);
                    }
                }
                List<string> mods = new List<string>();
                foreach (GlobalConfigModData? mod in
                    profile.Mods ?? new List<GlobalConfigModData>())
                {
                    if (mod != null)
                    {
                        mods.Add(mod.PackageId);
                    }
                }
                CollectModWarnings(mods, "profile", context, warnings, seen);
            }
            return warnings;
        }

        private static void CollectModWarnings(IEnumerable<string?>? mods, string kind,
            GlobalConfigValidationContext context, List<SnapshotWarning> warnings,
            HashSet<string> seen)
        {
            if (mods == null || context.IsModKnown == null)
            {
                return;
            }
            foreach (string? raw in mods)
            {
                string mod = (raw ?? "").Trim();
                if (mod.Length == 0)
                {
                    continue;
                }
                if (!context.IsModKnown(mod))
                {
                    AddWarning(GlobalConfigCode.MissingMod, kind, mod,
                        "Missing mod '" + mod + "' kept as reference.",
                        warnings, seen);
                }
            }
        }

        private static void AddDefWarning(string kind, string? rawName,
            Func<string, bool>? isKnown, List<SnapshotWarning> warnings,
            HashSet<string> seen)
        {
            string name = (rawName ?? "").Trim();
            if (name.Length == 0 || isKnown == null || isKnown(name))
            {
                return;
            }
            AddWarning(SnapshotCode.MissingDef, kind, name,
                "Missing def '" + name + "' kept as text.", warnings, seen);
        }

        private static void AddWarning(string code, string kind, string name,
            string message, List<SnapshotWarning> warnings, HashSet<string> seen)
        {
            string key = code + "|" + kind + "|" + name;
            if (!seen.Add(key))
            {
                return;
            }
            warnings.Add(new SnapshotWarning
            {
                Code = code,
                Kind = kind,
                DefName = name,
                Message = message
            });
        }
    }
}
