using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AbysmalOrderedWork.Config;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.UI;
using AbysmalOrderedWork.UI.Layout;
using RimWorld;
using Verse;

namespace AbysmalOrderedWork.Services
{
    /// <summary>
    /// RimWorld adapter for the full global config perfect copy (T11). Export
    /// reads only global state (ModSettings, global profiles and the fixed
    /// global libraries) and writes the fixed snapshot file; import validates
    /// first, writes a pre-import backup and replaces global state only. It
    /// never mutates save-local containers or the live DefDatabase.
    /// </summary>
    public static class GlobalConfigService
    {
        private const int LogKey = 817262;

        public static string SnapshotPath
        {
            get
            {
                return Path.Combine(WorkConfigPaths.GlobalConfigDirectory,
                    WorkConfigPaths.GlobalConfigFile);
            }
        }

        public static bool SnapshotFileExists
        {
            get { return File.Exists(SnapshotPath); }
        }

        public static GlobalConfigListResult ListGlobalConfigSnapshots()
        {
            GlobalConfigSnapshotService service = CreateService(
                message => Log.Warning(message));
            GlobalConfigListResult result = service.List();
            if (!result.Success)
            {
                LogFailure("list", result.ErrorCode, result.Message);
            }
            return result;
        }

        public static bool SnapshotExists(string? name)
        {
            GlobalConfigSnapshotService service = CreateService();
            return service.SnapshotExists(name);
        }

        public static GlobalConfigReadResult ReadGlobalConfigSnapshot()
        {
            return ReadGlobalConfigSnapshot(null);
        }

        public static GlobalConfigReadResult ReadGlobalConfigSnapshot(string? name)
        {
            GlobalConfigSnapshotService service = CreateService();
            GlobalConfigReadResult result = name == null
                ? service.Read(BuildContext())
                : service.Read(name, BuildContext());
            if (!result.Success)
            {
                LogFailure("read", result.ErrorCode, result.Message);
            }
            return result;
        }

        public static GlobalConfigExportResult ExportGlobalConfig(bool confirmOverwrite)
        {
            return ExportGlobalConfig(GlobalConfigNameRules.DefaultName, confirmOverwrite);
        }

        public static GlobalConfigExportResult ExportGlobalConfig(string? name, bool confirmOverwrite)
        {
            GlobalConfigSnapshotService service = CreateService();
            GlobalConfigExportResult result = service.Export(CaptureSnapshot(), name,
                confirmOverwrite);
            if (!result.Success)
            {
                LogFailure("export", result.ErrorCode, result.Message);
            }
            return result;
        }

        public static GlobalConfigImportResult ImportGlobalConfig(bool confirmImport)
        {
            return ImportGlobalConfig(GlobalConfigNameRules.DefaultName, confirmImport);
        }

        public static GlobalConfigDeleteResult DeleteGlobalConfig(string? name, bool confirmDelete)
        {
            GlobalConfigSnapshotService service = CreateService();
            GlobalConfigDeleteResult result = service.Delete(name, confirmDelete);
            if (!result.Success)
            {
                LogFailure("delete", result.ErrorCode, result.Message);
            }
            return result;
        }

        /// <summary>
        /// Pure review/diff summary comparing the current global configuration
        /// with a strictly read snapshot. Read/capture happen on demand only when
        /// a review is opened; no per-frame disk reads.
        /// </summary>
        public static GlobalConfigReview BuildGlobalConfigReview(
            GlobalConfigReadResult read, string? name = null)
        {
            if (read == null || !read.Success || read.Snapshot == null)
            {
                return new GlobalConfigReview { Name = (name ?? "").Trim() };
            }
            return GlobalConfigSnapshotReviewRules.Build(CaptureSnapshot(),
                read.Snapshot, BuildContext(), name);
        }

        public static GlobalConfigImportResult ImportGlobalConfig(string? name, bool confirmImport)
        {
            GlobalConfigSnapshotService service = CreateService();
            GlobalConfigImportOptions options = new GlobalConfigImportOptions
            {
                ConfirmImport = confirmImport,
                CurrentSnapshot = CaptureSnapshot(),
                Context = BuildContext(),
                ApplySettings = ApplySettingsSection,
                ApplyProfiles = ApplyProfilesSection,
                ApplyEquipmentSets = ApplyEquipmentSetsSection,
                ApplySchedulePresets = ApplySchedulePresetsSection,
                ApplyFocusPresets = ApplyFocusPresetsSection,
                ApplyWorkPresets = ApplyWorkPresetsSection
            };
            GlobalConfigImportResult result = service.Import(name, options);
            if (result.Success)
            {
                InvalidateAfterImport();
            }
            else
            {
                LogFailure("import", result.ErrorCode, result.Message);
            }
            return result;
        }

        private static GlobalConfigSnapshotService CreateService(
            Action<string>? warning = null)
        {
            return new GlobalConfigSnapshotService(
                WorkConfigPaths.GlobalConfigDirectory,
                WorkConfigPaths.BackupsDirectory, warning);
        }

        private static GlobalConfigValidationContext BuildContext()
        {
            GlobalConfigValidationContext context = new GlobalConfigValidationContext
            {
                IsThingDefKnown = name =>
                    DefDatabase<ThingDef>.GetNamedSilentFail(name) != null,
                IsWorkTypeDefKnown = name =>
                    DefDatabase<WorkTypeDef>.GetNamedSilentFail(name) != null,
                IsGiverDefKnown = name =>
                    DefDatabase<WorkGiverDef>.GetNamedSilentFail(name) != null,
                IsTimeAssignmentDefKnown = name =>
                    DefDatabase<TimeAssignmentDef>.GetNamedSilentFail(name) != null,
                IsModKnown = name =>
                    ModLister.GetActiveModWithIdentifier(name, true) != null
            };
            return GlobalConfigSnapshotRules.WithProfileDefinedWorkTypes(
                context, CurrentProfileWorkTypeDefNames())!;
        }

        private static List<string> CurrentProfileWorkTypeDefNames()
        {
            List<string> names = new List<string>();
            try
            {
                WorkConfigProfile? active = WorkConfigStore.LoadCachedActive()?.Profile;
                AddProfileWorkTypeNames(active, names);
                string selected = WorkConfigStore.LoadSelectedProfileName();
                WorkConfigProfile? pending = WorkConfigStore.LoadPending(selected);
                AddProfileWorkTypeNames(pending, names);
            }
            catch (Exception exception)
            {
                Log.Warning("[Abysmal Ordered Work] Could not read profile-defined WorkTypes "
                    + "for global config validation: " + exception.Message);
            }
            return names;
        }

        private static void AddProfileWorkTypeNames(WorkConfigProfile? profile,
            List<string> names)
        {
            if (profile == null || profile.WorkTypes == null)
            {
                return;
            }
            names.AddRange(profile.WorkTypes.Keys);
        }

        private static GlobalConfigSnapshot CaptureSnapshot()
        {
            GlobalConfigSnapshot snapshot = new GlobalConfigSnapshot
            {
                Source = new GlobalConfigSource
                {
                    ModVersion = CurrentModVersion(),
                    GameVersion = VersionControl.CurrentMajor + "."
                        + VersionControl.CurrentMinor,
                    ActiveMods = ActiveModPackageIds()
                },
                Settings = CaptureSettings(AbysmalOrderedWorkMod.Settings
                    ?? new AbysmalOrderedWorkSettings()),
                Profiles = CaptureProfiles(),
                EquipmentSets = EquipmentSetStore.LoadLibraryAll()
                    .Where(set => set != null)
                    .Select(set => set.Clone())
                    .ToList(),
                SchedulePresets = SchedulePresetStore.LoadLibraryAll()
                    .Select(SchedulePresetStore.ToData)
                    .Where(data => data != null)
                    .Select(data => data!.Clone())
                    .ToList(),
                FocusPresets = WorkFocusPresetStore.LoadLibraryAll()
                    .Select(WorkFocusPresetStore.ToData)
                    .Where(data => data != null)
                    .Select(data => data!.Clone())
                    .ToList(),
                WorkPresets = WorkPresetStore.List()
                    .Where(preset => preset != null)
                    .Select(ToWorkPresetData)
                    .ToList()
            };
            GlobalConfigSnapshotRules.Normalize(snapshot);
            return snapshot;
        }

        private static string CurrentModVersion()
        {
            try
            {
                AbysmalOrderedWorkMod? mod = LoadedModManager.GetMod<AbysmalOrderedWorkMod>();
                if (mod != null && mod.Content != null
                    && mod.Content.ModMetaData != null)
                {
                    return mod.Content.ModMetaData.ModVersion ?? "";
                }
            }
            catch (Exception exception)
            {
                Log.Warning("[Abysmal Ordered Work] Could not read the mod version for the "
                    + "global config export: " + exception.Message);
            }
            return "";
        }

        private static List<string> ActiveModPackageIds()
        {
            List<string> result = new List<string>();
            try
            {
                foreach (ModContentPack pack in LoadedModManager.RunningModsListForReading)
                {
                    if (pack != null && !string.IsNullOrWhiteSpace(pack.PackageId))
                    {
                        result.Add(pack.PackageId);
                    }
                }
            }
            catch (Exception exception)
            {
                Log.Warning("[Abysmal Ordered Work] Could not list active mods for the "
                    + "global config export: " + exception.Message);
            }
            return result;
        }

        private static GlobalConfigSettingsData CaptureSettings(AbysmalOrderedWorkSettings settings)
        {
            GlobalConfigSettingsData data = new GlobalConfigSettingsData
            {
                AutoRecommendNewColony = settings.autoRecommendNewColony,
                KeepDestroyedPawnOrders = settings.keepDestroyedPawnOrders,
                AllowEmptyOrigin = settings.allowEmptyOrigin,
                WorkControlHeight = settings.workControlHeight,
                WorkControlDragSlotBody = settings.workControlDragSlotBody,
                WorkControlZoneColumn = settings.workControlZoneColumn,
                WorkControlZoneColumnVersion = settings.workControlZoneColumnVersion,
                UiRefreshIntervalTicks = settings.uiRefreshIntervalTicks,
                FocusPlanningEnabled = settings.focusPlanningEnabled,
                FocusPriorityColumns = settings.focusPriorityColumns,
                HideWorkTab = settings.hideWorkTab,
                HideScheduleTab = settings.hideScheduleTab,
                PrioritizeLowSkillPassion = settings.prioritizeLowSkillPassion,
                EquipmentEnabled = settings.equipmentEnabled,
                EquipmentIdleWholeMap = settings.equipmentIdleWholeMap,
                EquipmentSearchRadius = settings.equipmentSearchRadius,
                EquipmentAnchorSearchMarginPercent =
                    settings.equipmentAnchorSearchMarginPercent,
                EquipmentAnchorSearchCount = settings.equipmentAnchorSearchCount,
                EquipmentPrimaryMode = (int)PrimaryControlRules.NormalizeMode(
                    (int)settings.equipmentPrimaryMode),
                HuntingWeaponMode = (int)HuntingStateRules.NormalizeMode(
                    (int)settings.huntingWeaponMode),
                EquipmentAnchorOverlapWarning = settings.equipmentAnchorOverlapWarning,
                EquipmentDebugSearchAreas = settings.equipmentDebugSearchAreas,
                EquipmentApparelDragGap = settings.equipmentApparelDragGap,
                LockManualPrimary = settings.lockManualPrimary,
                LogCategories = settings.logCategories,
                SkillFilterLevel = settings.skillFilterLevel,
                SkillFilterPassion = settings.skillFilterPassion,
                SkillFilterExpertise = settings.skillFilterExpertise,
                SkillFilterMods = settings.skillFilterMods,
                RecommendationPins = new List<string>(
                    settings.recommendationPins ?? new List<string>()),
                PassionWeights = new List<GlobalConfigPassionWeightData>(),
                WorkTypeColors = new List<GlobalConfigWorkTypeColorData>(),
                SkillTintColors = new List<GlobalConfigSkillTintColorData>(),
                QualityColors = new List<GlobalConfigQualityColorData>(),
                AutoImportTagsMode = (int)AutoImportRules.NormalizeMode(
                    settings.autoImportTagsMode),
                AutoImportTagsList = new List<string>(
                    settings.autoImportTagsList ?? new List<string>()),
                AutoImportTagsIncludeWorkTypes = settings.autoImportTagsIncludeWorkTypes,
                AutoImportSchedulerMode = (int)AutoImportRules.NormalizeMode(
                    settings.autoImportSchedulerMode),
                AutoImportSchedulerList = new List<string>(
                    settings.autoImportSchedulerList ?? new List<string>()),
                AutoImportFocusMode = (int)AutoImportRules.NormalizeMode(
                    settings.autoImportFocusMode),
                AutoImportFocusList = new List<string>(
                    settings.autoImportFocusList ?? new List<string>()),
                WorkTypeClothingTags = new List<GlobalConfigClothingTagData>(),
                ZoneSystemEnabled = settings.zoneSystemEnabled,
                SafeZoneModuleEnabled = settings.safeZoneModuleEnabled,
                SafeZonesEnabled = settings.safeZonesEnabled,
                SafeZoneDangerWeight = settings.safeZoneDangerWeight,
                SafeZoneTemperatureWeight = settings.safeZoneTemperatureWeight,
                SafeZoneEnvironmentWeight = settings.safeZoneEnvironmentWeight,
                SafeZoneDistanceWeight = settings.safeZoneDistanceWeight,
                SafeZoneComfortWeight = settings.safeZoneComfortWeight
            };
            foreach (PassionWeightEntry? entry in
                settings.passionWeights ?? new List<PassionWeightEntry>())
            {
                if (entry == null)
                {
                    continue;
                }
                data.PassionWeights.Add(new GlobalConfigPassionWeightData
                {
                    DefName = entry.defName ?? "",
                    Level0Score = entry.level0Score,
                    PerLevelBonus = entry.perLevelBonus,
                    MinLevel = entry.minLevel
                });
            }
            foreach (WorkTypeColorEntry? entry in
                settings.workTypeColors ?? new List<WorkTypeColorEntry>())
            {
                if (entry == null)
                {
                    continue;
                }
                data.WorkTypeColors.Add(new GlobalConfigWorkTypeColorData
                {
                    DefName = entry.defName ?? "",
                    R = entry.r,
                    G = entry.g,
                    B = entry.b
                });
            }
            foreach (SkillTintColorEntry? entry in
                settings.skillTintColors ?? new List<SkillTintColorEntry>())
            {
                if (entry == null)
                {
                    continue;
                }
                data.SkillTintColors.Add(new GlobalConfigSkillTintColorData
                {
                    Stop = entry.stop,
                    R = entry.r,
                    G = entry.g,
                    B = entry.b
                });
            }
            foreach (QualityColorEntry? entry in
                settings.qualityColors ?? new List<QualityColorEntry>())
            {
                if (entry == null)
                {
                    continue;
                }
                data.QualityColors.Add(new GlobalConfigQualityColorData
                {
                    Quality = entry.quality,
                    R = entry.r,
                    G = entry.g,
                    B = entry.b
                });
            }
            foreach (WorkTypeClothingTagEntry? entry in
                settings.workTypeClothingTags ?? new List<WorkTypeClothingTagEntry>())
            {
                if (entry == null)
                {
                    continue;
                }
                data.WorkTypeClothingTags.Add(new GlobalConfigClothingTagData
                {
                    WorkTypeDefName = entry.workTypeDefName ?? "",
                    TagName = entry.tagName ?? ""
                });
            }
            data.Normalize();
            return data;
        }

        private static bool ApplySettingsSection(GlobalConfigSettingsData data)
        {
            AbysmalOrderedWorkSettings? settings = AbysmalOrderedWorkMod.Settings;
            if (settings == null || data == null)
            {
                return false;
            }
            data.Normalize();
            bool previousFocus = settings.focusPlanningEnabled;
            bool previousHideWorkTab = settings.hideWorkTab;
            bool previousHideScheduleTab = settings.hideScheduleTab;
            bool previousZone = settings.zoneSystemEnabled;
            bool previousSafeZone = settings.safeZoneModuleEnabled;

            settings.autoRecommendNewColony = data.AutoRecommendNewColony;
            settings.keepDestroyedPawnOrders = data.KeepDestroyedPawnOrders;
            settings.allowEmptyOrigin = data.AllowEmptyOrigin;
            settings.workControlHeight = data.WorkControlHeight;
            settings.workControlDragSlotBody = data.WorkControlDragSlotBody;
            settings.workControlZoneColumn = data.WorkControlZoneColumn;
            settings.workControlZoneColumnVersion = data.WorkControlZoneColumnVersion;
            settings.uiRefreshIntervalTicks = data.UiRefreshIntervalTicks;
            settings.focusPlanningEnabled = data.FocusPlanningEnabled;
            settings.focusPriorityColumns = data.FocusPriorityColumns;
            settings.hideWorkTab = data.HideWorkTab;
            settings.hideScheduleTab = data.HideScheduleTab;
            settings.prioritizeLowSkillPassion = data.PrioritizeLowSkillPassion;
            settings.equipmentEnabled = data.EquipmentEnabled;
            settings.equipmentIdleWholeMap = data.EquipmentIdleWholeMap;
            settings.equipmentSearchRadius = data.EquipmentSearchRadius;
            settings.equipmentAnchorSearchMarginPercent =
                data.EquipmentAnchorSearchMarginPercent;
            settings.equipmentAnchorSearchCount = data.EquipmentAnchorSearchCount;
            settings.equipmentPrimaryMode =
                PrimaryControlRules.NormalizeMode(data.EquipmentPrimaryMode);
            settings.huntingWeaponMode =
                HuntingStateRules.NormalizeMode(data.HuntingWeaponMode);
            settings.equipmentAnchorOverlapWarning = data.EquipmentAnchorOverlapWarning;
            settings.equipmentDebugSearchAreas = data.EquipmentDebugSearchAreas;
            settings.equipmentApparelDragGap = data.EquipmentApparelDragGap;
            settings.lockManualPrimary = data.LockManualPrimary;
            settings.logCategories = data.LogCategories;
            settings.skillFilterLevel = data.SkillFilterLevel;
            settings.skillFilterPassion = data.SkillFilterPassion;
            settings.skillFilterExpertise = data.SkillFilterExpertise;
            settings.skillFilterMods = data.SkillFilterMods;
            settings.recommendationPins = new List<string>(
                data.RecommendationPins ?? new List<string>());
            settings.passionWeights = new List<PassionWeightEntry>();
            foreach (GlobalConfigPassionWeightData entry in
                data.PassionWeights ?? new List<GlobalConfigPassionWeightData>())
            {
                if (entry == null)
                {
                    continue;
                }
                PassionWeightEntry mapped = new PassionWeightEntry
                {
                    defName = entry.DefName ?? "",
                    level0Score = entry.Level0Score,
                    perLevelBonus = entry.PerLevelBonus,
                    minLevel = entry.MinLevel
                };
                mapped.SyncBuffers();
                settings.passionWeights.Add(mapped);
            }
            settings.workTypeColors = new List<WorkTypeColorEntry>();
            foreach (GlobalConfigWorkTypeColorData entry in
                data.WorkTypeColors ?? new List<GlobalConfigWorkTypeColorData>())
            {
                if (entry == null)
                {
                    continue;
                }
                settings.workTypeColors.Add(new WorkTypeColorEntry
                {
                    defName = entry.DefName ?? "",
                    r = entry.R,
                    g = entry.G,
                    b = entry.B
                });
            }
            settings.skillTintColors = new List<SkillTintColorEntry>();
            foreach (GlobalConfigSkillTintColorData entry in
                data.SkillTintColors ?? new List<GlobalConfigSkillTintColorData>())
            {
                if (entry == null)
                {
                    continue;
                }
                settings.skillTintColors.Add(new SkillTintColorEntry
                {
                    stop = entry.Stop,
                    r = entry.R,
                    g = entry.G,
                    b = entry.B
                });
            }
            settings.qualityColors = new List<QualityColorEntry>();
            foreach (GlobalConfigQualityColorData entry in
                data.QualityColors ?? new List<GlobalConfigQualityColorData>())
            {
                if (entry == null)
                {
                    continue;
                }
                settings.qualityColors.Add(new QualityColorEntry
                {
                    quality = entry.Quality,
                    r = entry.R,
                    g = entry.G,
                    b = entry.B
                });
            }
            settings.autoImportTagsMode =
                AutoImportRules.NormalizeMode(data.AutoImportTagsMode);
            settings.autoImportTagsList = new List<string>(
                data.AutoImportTagsList ?? new List<string>());
            settings.autoImportTagsIncludeWorkTypes =
                data.AutoImportTagsIncludeWorkTypes;
            settings.autoImportSchedulerMode =
                AutoImportRules.NormalizeMode(data.AutoImportSchedulerMode);
            settings.autoImportSchedulerList = new List<string>(
                data.AutoImportSchedulerList ?? new List<string>());
            settings.autoImportFocusMode =
                AutoImportRules.NormalizeMode(data.AutoImportFocusMode);
            settings.autoImportFocusList = new List<string>(
                data.AutoImportFocusList ?? new List<string>());
            settings.workTypeClothingTags = new List<WorkTypeClothingTagEntry>();
            foreach (GlobalConfigClothingTagData entry in
                data.WorkTypeClothingTags ?? new List<GlobalConfigClothingTagData>())
            {
                if (entry == null)
                {
                    continue;
                }
                settings.workTypeClothingTags.Add(new WorkTypeClothingTagEntry
                {
                    workTypeDefName = entry.WorkTypeDefName ?? "",
                    tagName = entry.TagName ?? ""
                });
            }
            settings.zoneSystemEnabled = data.ZoneSystemEnabled;
            settings.safeZoneModuleEnabled = data.SafeZoneModuleEnabled;
            settings.safeZonesEnabled = data.SafeZonesEnabled;
            settings.safeZoneDangerWeight = data.SafeZoneDangerWeight;
            settings.safeZoneTemperatureWeight = data.SafeZoneTemperatureWeight;
            settings.safeZoneEnvironmentWeight = data.SafeZoneEnvironmentWeight;
            settings.safeZoneDistanceWeight = data.SafeZoneDistanceWeight;
            settings.safeZoneComfortWeight = data.SafeZoneComfortWeight;

            WorkTypeColorRegistry.Invalidate();
            WorkTypeTintRegistry.Invalidate();
            QualityColorRegistry.Invalidate();
            ScheduleTabMetrics.SetFocusPlanningVisible(settings.focusPlanningEnabled);
            if (previousFocus && !settings.focusPlanningEnabled)
            {
                HourFocusService.OnFocusPlanningDisabled();
            }
            MainTabVisibilityService.OnHideWorkTabChanged(previousHideWorkTab);
            MainTabVisibilityService.OnHideScheduleTabChanged(previousHideScheduleTab);
            ScheduleTabMetrics.SetZoneSystemVisible(
                AbysmalOrderedWorkSettings.ZoneSystemEnabled);
            if (previousZone != settings.zoneSystemEnabled
                || previousSafeZone != settings.safeZoneModuleEnabled)
            {
                SafeZoneService.ReconcileFeatureState();
                if (AbysmalOrderedWorkSettings.SafeZoneFeatureEnabled)
                {
                    SafeZoneTriggers.Notify(SafeZoneTrigger.Manual, null);
                }
            }
            return true;
        }

        private static GlobalConfigProfilesData CaptureProfiles()
        {
            GlobalConfigProfilesData data = new GlobalConfigProfilesData
            {
                ActiveProfile = WorkConfigStore.LoadSelectedProfileName()
            };
            List<string> names = new List<string>();
            try
            {
                if (Directory.Exists(WorkConfigPaths.ProfilesDirectory))
                {
                    foreach (string path in Directory.GetFiles(
                        WorkConfigPaths.ProfilesDirectory, "*.json"))
                    {
                        string name = Path.GetFileNameWithoutExtension(path) ?? "";
                        if (name.EndsWith(".pending", StringComparison.Ordinal)
                            || name.Length == 0
                            || names.Contains(name))
                        {
                            continue;
                        }
                        names.Add(name);
                    }
                }
            }
            catch (Exception exception)
            {
                Log.Warning("[Abysmal Ordered Work] Could not list profiles for the global "
                    + "config export: " + exception.Message);
            }
            if (names.Count == 0 || !names.Contains(data.ActiveProfile))
            {
                names.Add(data.ActiveProfile);
            }
            names.Sort(StringComparer.Ordinal);
            foreach (string name in names)
            {
                WorkConfigProfile? profile = WorkConfigStore.LoadPending(name)
                    ?? WorkConfigSerializer.TryLoad(WorkConfigPaths.ProfilePath(name));
                if (profile == null)
                {
                    profile = WorkConfigProfileService.BuildReferenceProfile(name);
                }
                data.Profiles.Add(ToProfileData(profile, name));
            }
            data.Normalize();
            return data;
        }

        private static GlobalConfigProfileData ToProfileData(WorkConfigProfile profile,
            string name)
        {
            GlobalConfigProfileData data = new GlobalConfigProfileData
            {
                SchemaVersion = GlobalConfigProfileData.CurrentSchemaVersion,
                Profile = string.IsNullOrWhiteSpace(name)
                    ? (string.IsNullOrWhiteSpace(profile.Profile)
                        ? "default"
                        : profile.Profile.Trim())
                    : name.Trim(),
                CreatedUtc = profile.CreatedUtc ?? "",
                Mods = new List<GlobalConfigModData>(),
                WorkTypes = new Dictionary<string, GlobalConfigWorkTypeData>(
                    StringComparer.Ordinal)
            };
            foreach (WorkConfigMod? mod in profile.Mods ?? new List<WorkConfigMod>())
            {
                if (mod == null)
                {
                    continue;
                }
                data.Mods.Add(new GlobalConfigModData
                {
                    PackageId = mod.PackageId ?? "",
                    Name = mod.Name ?? ""
                });
            }
            foreach (KeyValuePair<string, WorkTypeConfig> pair in
                profile.WorkTypes ?? new Dictionary<string, WorkTypeConfig>())
            {
                WorkTypeConfig? workType = pair.Value;
                if (workType == null)
                {
                    continue;
                }
                GlobalConfigWorkTypeData mapped = new GlobalConfigWorkTypeData
                {
                    Vanilla = workType.Vanilla,
                    Base = workType.Base,
                    Label = workType.Label ?? "",
                    ActionWord = workType.ActionWord ?? "",
                    Description = workType.Description ?? "",
                    Visible = workType.Visible,
                    Hidden = workType.Hidden,
                    EquipmentSetId = workType.EquipmentSetId ?? "",
                    Order = workType.Order,
                    Mod = workType.Mod ?? "",
                    Givers = new List<GlobalConfigGiverData>()
                };
                foreach (GiverConfig? giver in
                    workType.Givers ?? new List<GiverConfig>())
                {
                    if (giver == null)
                    {
                        continue;
                    }
                    mapped.Givers.Add(new GlobalConfigGiverData
                    {
                        DefName = giver.DefName ?? "",
                        Order = giver.Order,
                        Mod = giver.Mod ?? ""
                    });
                }
                data.WorkTypes[pair.Key] = mapped;
            }
            data.Normalize();
            return data;
        }

        private static WorkConfigProfile ToProfileModel(GlobalConfigProfileData data,
            string name)
        {
            WorkConfigProfile profile = new WorkConfigProfile
            {
                SchemaVersion = WorkConfigStore.CurrentSchemaVersion,
                Profile = string.IsNullOrWhiteSpace(name) ? "default" : name.Trim(),
                CreatedUtc = data.CreatedUtc ?? "",
                Mods = new List<WorkConfigMod>(),
                WorkTypes = new Dictionary<string, WorkTypeConfig>(
                    StringComparer.Ordinal)
            };
            foreach (GlobalConfigModData? mod in
                data.Mods ?? new List<GlobalConfigModData>())
            {
                if (mod == null)
                {
                    continue;
                }
                profile.Mods.Add(new WorkConfigMod
                {
                    PackageId = mod.PackageId ?? "",
                    Name = mod.Name ?? ""
                });
            }
            foreach (KeyValuePair<string, GlobalConfigWorkTypeData> pair in
                data.WorkTypes ?? new Dictionary<string, GlobalConfigWorkTypeData>())
            {
                GlobalConfigWorkTypeData? workType = pair.Value;
                if (workType == null)
                {
                    continue;
                }
                WorkTypeConfig mapped = new WorkTypeConfig
                {
                    Vanilla = workType.Vanilla,
                    Base = workType.Base,
                    Label = workType.Label ?? "",
                    ActionWord = workType.ActionWord ?? "",
                    Description = workType.Description ?? "",
                    Visible = workType.Visible,
                    Hidden = workType.Hidden,
                    EquipmentSetId = workType.EquipmentSetId ?? "",
                    Order = workType.Order,
                    Mod = workType.Mod ?? "",
                    Givers = new List<GiverConfig>()
                };
                foreach (GlobalConfigGiverData? giver in
                    workType.Givers ?? new List<GlobalConfigGiverData>())
                {
                    if (giver == null)
                    {
                        continue;
                    }
                    mapped.Givers.Add(new GiverConfig
                    {
                        DefName = giver.DefName ?? "",
                        Order = giver.Order,
                        Mod = giver.Mod ?? ""
                    });
                }
                profile.WorkTypes[pair.Key] = mapped;
            }
            WorkConfigProfileService.Normalize(profile);
            return profile;
        }

        private static bool ApplyProfilesSection(GlobalConfigProfilesData data)
        {
            if (data == null)
            {
                return false;
            }
            data.Normalize();
            if (data.Profiles.Count == 0)
            {
                return false;
            }
            try
            {
                HashSet<string> incomingNames = new HashSet<string>(StringComparer.Ordinal);
                foreach (GlobalConfigProfileData entry in data.Profiles)
                {
                    string name = WorkConfigPaths.SanitizeProfile(entry.Profile);
                    incomingNames.Add(name);
                    WorkConfigProfile profile = ToProfileModel(entry, name);
                    if (!WorkConfigSerializer.SaveProfile(profile, true))
                    {
                        return false;
                    }
                }
                if (Directory.Exists(WorkConfigPaths.ProfilesDirectory))
                {
                    foreach (string path in Directory.GetFiles(
                        WorkConfigPaths.ProfilesDirectory, "*.json"))
                    {
                        string fileName = Path.GetFileNameWithoutExtension(path) ?? "";
                        if (fileName.Length == 0
                            || fileName.EndsWith(".pending", StringComparison.Ordinal)
                            || incomingNames.Contains(fileName))
                        {
                            continue;
                        }
                        File.Delete(path);
                    }
                }
                string activeName = WorkConfigPaths.SanitizeProfile(data.ActiveProfile);
                GlobalConfigProfileData? activeEntry = data.Profiles
                    .FirstOrDefault(entry => string.Equals(
                        WorkConfigPaths.SanitizeProfile(entry.Profile), activeName,
                        StringComparison.Ordinal));
                if (activeEntry == null)
                {
                    activeEntry = data.Profiles[0];
                    activeName = WorkConfigPaths.SanitizeProfile(activeEntry.Profile);
                }
                WorkConfigProfile activeProfile = ToProfileModel(activeEntry, activeName);
                if (!WorkConfigStore.SavePending(activeProfile))
                {
                    return false;
                }
                WorkConfigStore.SaveSelectedProfileName(activeName);
                if (!File.Exists(WorkConfigPaths.ActiveProfilePath))
                {
                    return false;
                }
                WorkConfigStore.InvalidateCache();
                return true;
            }
            catch (Exception exception)
            {
                Log.Warning("[Abysmal Ordered Work] Could not apply the imported global "
                    + "profiles: " + exception.Message);
                return false;
            }
        }

        private static bool ApplyEquipmentSetsSection(List<EquipmentSet> sets)
        {
            try
            {
                List<EquipmentSet> incoming = (sets ?? new List<EquipmentSet>())
                    .Where(set => set != null)
                    .Select(set =>
                    {
                        EquipmentSet copy = set.Clone();
                        copy.SchemaVersion = EquipmentSet.CurrentSchemaVersion;
                        copy.Normalize();
                        return copy;
                    })
                    .ToList();
                HashSet<string> incomingIds = new HashSet<string>(
                    incoming.Select(set => set.Id ?? ""), StringComparer.Ordinal);
                List<EquipmentSet> existing = EquipmentSetStore.LoadLibraryAll();
                foreach (EquipmentSet? old in existing)
                {
                    if (old == null)
                    {
                        continue;
                    }
                    string id = old.Id ?? "";
                    if (id.Length == 0 || incomingIds.Contains(id))
                    {
                        continue;
                    }
                    if (!EquipmentSetStore.DeleteLibrary(id))
                    {
                        return false;
                    }
                }
                foreach (EquipmentSet set in incoming)
                {
                    if (!EquipmentSetStore.SaveLibrary(set))
                    {
                        return false;
                    }
                }
                EquipmentSetStore.InvalidateCache();
                EquipmentCatalogBuilder.Invalidate();
                return true;
            }
            catch (Exception exception)
            {
                Log.Warning("[Abysmal Ordered Work] Could not apply the imported global "
                    + "equipment sets: " + exception.Message);
                return false;
            }
        }

        private static bool ApplySchedulePresetsSection(List<SchedulePresetData> presets)
        {
            try
            {
                List<SchedulePresetData> incoming =
                    (presets ?? new List<SchedulePresetData>())
                        .Where(preset => preset != null)
                        .Select(preset => preset.Clone())
                        .ToList();
                HashSet<string> incomingIds = new HashSet<string>(
                    incoming.Select(preset => preset.Id ?? ""), StringComparer.Ordinal);
                List<SchedulePreset> existing = SchedulePresetStore.LoadLibraryAll();
                foreach (SchedulePreset? old in existing)
                {
                    if (old == null)
                    {
                        continue;
                    }
                    string id = old.Id ?? "";
                    if (id.Length == 0 || incomingIds.Contains(id))
                    {
                        continue;
                    }
                    if (!SchedulePresetStore.DeleteLibrary(id))
                    {
                        return false;
                    }
                }
                foreach (SchedulePresetData preset in incoming)
                {
                    SchedulePreset? mapped = SchedulePresetStore.ToPreset(preset);
                    if (mapped == null || !SchedulePresetStore.SaveLibrary(mapped))
                    {
                        return false;
                    }
                }
                SchedulePresetStore.InvalidateCache();
                return true;
            }
            catch (Exception exception)
            {
                Log.Warning("[Abysmal Ordered Work] Could not apply the imported global "
                    + "schedule presets: " + exception.Message);
                return false;
            }
        }

        private static bool ApplyFocusPresetsSection(List<FocusPresetData> presets)
        {
            try
            {
                List<FocusPresetData> incoming =
                    (presets ?? new List<FocusPresetData>())
                        .Where(preset => preset != null)
                        .Select(preset => preset.Clone())
                        .ToList();
                HashSet<string> incomingIds = new HashSet<string>(
                    incoming.Select(preset => preset.Id ?? ""), StringComparer.Ordinal);
                List<WorkFocusPreset> existing = WorkFocusPresetStore.LoadLibraryAll();
                foreach (WorkFocusPreset? old in existing)
                {
                    if (old == null)
                    {
                        continue;
                    }
                    string id = old.Id ?? "";
                    if (id.Length == 0 || incomingIds.Contains(id))
                    {
                        continue;
                    }
                    if (!WorkFocusPresetStore.DeleteLibrary(id))
                    {
                        return false;
                    }
                }
                foreach (FocusPresetData preset in incoming)
                {
                    WorkFocusPreset? mapped = WorkFocusPresetStore.ToPreset(preset);
                    if (mapped == null || !WorkFocusPresetStore.SaveLibrary(mapped))
                    {
                        return false;
                    }
                }
                WorkFocusPresetStore.InvalidateCache();
                return true;
            }
            catch (Exception exception)
            {
                Log.Warning("[Abysmal Ordered Work] Could not apply the imported global "
                    + "focus presets: " + exception.Message);
                return false;
            }
        }

        private static bool ApplyWorkPresetsSection(List<WorkPresetData> presets)
        {
            try
            {
                List<WorkPresetData> incoming = (presets ?? new List<WorkPresetData>())
                    .Where(preset => preset != null)
                    .Select(preset => preset.Clone())
                    .ToList();
                HashSet<string> incomingNames = new HashSet<string>(
                    incoming.Select(preset => (preset.Name ?? "").Trim()),
                    StringComparer.Ordinal);
                List<WorkPreset> existing = WorkPresetStore.List();
                foreach (WorkPreset? old in existing)
                {
                    if (old == null)
                    {
                        continue;
                    }
                    string name = (old.Name ?? "").Trim();
                    if (name.Length == 0 || incomingNames.Contains(name))
                    {
                        continue;
                    }
                    if (!WorkPresetStore.Delete(name))
                    {
                        return false;
                    }
                }
                foreach (WorkPresetData preset in incoming)
                {
                    WorkPreset mapped = ToWorkPresetModel(preset);
                    if (!WorkPresetStore.Save(mapped))
                    {
                        return false;
                    }
                }
                return true;
            }
            catch (Exception exception)
            {
                Log.Warning("[Abysmal Ordered Work] Could not apply the imported global "
                    + "work presets: " + exception.Message);
                return false;
            }
        }

        private static WorkPresetData ToWorkPresetData(WorkPreset preset)
        {
            WorkPresetData data = new WorkPresetData
            {
                SchemaVersion = preset.SchemaVersion,
                Name = preset.Name ?? "",
                CreatedUtc = preset.CreatedUtc ?? "",
                WorkTypes = new List<string>(
                    preset.WorkTypes ?? new List<string>()),
                Givers = new Dictionary<string, List<string>>(StringComparer.Ordinal),
                Mods = new List<string>(preset.Mods ?? new List<string>()),
                WorkTypeMods = new Dictionary<string, int>(
                    preset.WorkTypeMods ?? new Dictionary<string, int>(),
                    StringComparer.Ordinal),
                WorkTypeLabels = new Dictionary<string, string>(
                    preset.WorkTypeLabels ?? new Dictionary<string, string>(),
                    StringComparer.Ordinal),
                GiverMods = new Dictionary<string, int>(
                    preset.GiverMods ?? new Dictionary<string, int>(),
                    StringComparer.Ordinal)
            };
            foreach (KeyValuePair<string, List<string>> pair in
                preset.Givers ?? new Dictionary<string, List<string>>())
            {
                data.Givers[pair.Key] = new List<string>(
                    pair.Value ?? new List<string>());
            }
            data.Normalize();
            return data;
        }

        private static WorkPreset ToWorkPresetModel(WorkPresetData data)
        {
            WorkPreset preset = new WorkPreset
            {
                SchemaVersion = WorkPresetData.CurrentSchemaVersion,
                Name = (data.Name ?? "").Trim(),
                CreatedUtc = data.CreatedUtc ?? "",
                WorkTypes = new List<string>(data.WorkTypes ?? new List<string>()),
                Givers = new Dictionary<string, List<string>>(StringComparer.Ordinal),
                Mods = new List<string>(data.Mods ?? new List<string>()),
                WorkTypeMods = new Dictionary<string, int>(
                    data.WorkTypeMods ?? new Dictionary<string, int>(),
                    StringComparer.Ordinal),
                WorkTypeLabels = new Dictionary<string, string>(
                    data.WorkTypeLabels ?? new Dictionary<string, string>(),
                    StringComparer.Ordinal),
                GiverMods = new Dictionary<string, int>(
                    data.GiverMods ?? new Dictionary<string, int>(),
                    StringComparer.Ordinal)
            };
            foreach (KeyValuePair<string, List<string>> pair in
                data.Givers ?? new Dictionary<string, List<string>>())
            {
                preset.Givers[pair.Key] = new List<string>(
                    pair.Value ?? new List<string>());
            }
            return preset;
        }

        private static void InvalidateAfterImport()
        {
            WorkConfigStore.InvalidateCache();
            EquipmentSetStore.InvalidateCache();
            EquipmentCatalogBuilder.Invalidate();
            SchedulePresetStore.InvalidateCache();
            WorkFocusPresetStore.InvalidateCache();
            WorkTypeColorRegistry.Invalidate();
            WorkTypeTintRegistry.Invalidate();
            QualityColorRegistry.Invalidate();
            LoadedModManager.GetMod<AbysmalOrderedWorkMod>()?.NotifyGlobalConfigImported();
        }

        private static void LogFailure(string operation, string? errorCode,
            string? message)
        {
            string code = errorCode ?? "";
            string text = "[Abysmal Ordered Work] Global config " + operation
                + " failed (" + code + "): " + (message ?? "");
            if (code == GlobalConfigCode.MissingFile
                || code == GlobalConfigCode.Unreadable
                || code == GlobalConfigCode.BackupFailed
                || code == GlobalConfigCode.ExportFailed
                || code == GlobalConfigCode.ImportFailed
                || code == GlobalConfigCode.DeleteFailed)
            {
                Log.ErrorOnce(text, LogKey);
            }
            else
            {
                Log.Warning(text);
            }
        }
    }
}
