using System;
using System.Collections.Generic;
using System.IO;
using Abysmal.Framework.Core;

namespace AbysmalOrderedWork.Core
{
    public enum SaveCleanupError
    {
        None = 0,
        NoActiveGame = 1,
        InvalidBackupDirectory = 2,
        BackupFailed = 3,
        ProfileRevertFailed = 4,
        CleanupFailed = 5
    }

    public enum SaveCleanupRestrictionAction
    {
        Keep = 0,
        RestoreRememberedArea = 1,
        ClearUnrestricted = 2
    }

    public sealed class SaveCleanupPlanInputs
    {
        public bool HasActiveGame { get; set; }
        public string? SaveName { get; set; } = "";
        public string? ColonyName { get; set; } = "";
        public string? AbysmalOrderedWorkRoot { get; set; } = "";
        public int EntryCount { get; set; }
        public int AnchorCount { get; set; }
        public int SafeZoneNameCount { get; set; }
        public bool SafeZoneDefaultEnabled { get; set; }
        public int SafeZoneMapOverrideCount { get; set; }
        public int RestoreMemoryCount { get; set; }
        public bool EquipmentConfigPresent { get; set; }
        public bool EquipmentInitialized { get; set; }
        public int EquipmentSetCount { get; set; }
        public int EquipmentAssignmentCount { get; set; }
        public int EquipmentFallbackCount { get; set; }
        public bool ScheduleConfigPresent { get; set; }
        public bool ScheduleInitialized { get; set; }
        public int SchedulePresetCount { get; set; }
        public bool FocusConfigPresent { get; set; }
        public bool FocusInitialized { get; set; }
        public int FocusPresetCount { get; set; }
        public bool ProfileNeedsRevert { get; set; }
        public bool PendingProfileExists { get; set; }
        public string SelectedProfileName { get; set; } = "";
    }

    public sealed class SaveCleanupPlan
    {
        public string SaveName { get; set; } = "";
        public string ColonyName { get; set; } = "";
        public string AbysmalOrderedWorkRoot { get; set; } = "";
        public string BackupsDirectory { get; set; } = "";
        public string BackupPolicyPattern { get; set; } = SaveCleanupRules.BackupPolicyPattern;
        public bool HasActiveGame { get; set; }
        public bool Eligible { get; set; }
        public bool HasModData { get; set; }
        public bool ProfileNeedsRevert { get; set; }
        public bool PendingProfileExists { get; set; }
        public string SelectedProfileName { get; set; } = "";
        public int EntryCount { get; set; }
        public int AnchorCount { get; set; }
        public int SafeZoneNameCount { get; set; }
        public bool SafeZoneDefaultEnabled { get; set; }
        public int SafeZoneMapOverrideCount { get; set; }
        public int RestoreMemoryCount { get; set; }
        public int EquipmentSetCount { get; set; }
        public int EquipmentAssignmentCount { get; set; }
        public int EquipmentFallbackCount { get; set; }
        public int SchedulePresetCount { get; set; }
        public int FocusPresetCount { get; set; }

        public bool HasWork => HasModData || ProfileNeedsRevert;
        public bool IsNoOp => Eligible && !HasWork;
    }

    public sealed class SaveCleanupResult
    {
        public bool Success { get; set; }
        public bool NoOp { get; set; }
        public SaveCleanupError Error { get; set; } = SaveCleanupError.None;
        public string ErrorMessage { get; set; } = "";
        public string BackupPath { get; set; } = "";
        public string SnapshotPath { get; set; } = "";
        public string SaveCopyPath { get; set; } = "";
        public string BackupDirectory { get; set; } = "";
        public string ProfileName { get; set; } = "";
        public bool ProfileReverted { get; set; }
        public bool PendingCleared { get; set; }
        public int EntriesCleared { get; set; }
        public int AnchorsCleared { get; set; }
        public int SafeZoneNamesCleared { get; set; }
        public int SafeZoneOverridesCleared { get; set; }
        public int RestoreMemoriesCleared { get; set; }
        public int LocalEquipmentSetsCleared { get; set; }
        public int LocalSchedulePresetsCleared { get; set; }
        public int LocalFocusPresetsCleared { get; set; }
        public int LocalFallbacksCleared { get; set; }
        public int RestrictionsReleased { get; set; }
    }

    /// <summary>
    /// Pure eligibility, path, backup naming, plan, local-config clearing and
    /// restriction release rules for the approved inside-save cleanup. No
    /// RimWorld or Unity references: only the fixed
    /// <c>Config/AbysmalOrderedWork/backups</c> folder and this save's mod-owned data
    /// are described. The save file and vanilla map areas are never deletion
    /// targets.
    /// </summary>
    public static class SaveCleanupRules
    {
        public const string BackupFolderName = "backups";
        public const string BackupPrefix = "save-cleanup-";
        public const string TimestampFormat = "yyyyMMddHHmmssfff";
        public const string SnapshotExtension = ".json";
        public const string SaveCopyExtension = ".rws";
        public const string BackupPolicyPattern =
            "Config/AbysmalOrderedWork/backups/save-cleanup-<save>-<yyyyMMddHHmmssfff>-<counter>.json|.rws";
        public const int MaxBackupCollisions = 10000;
        public const int MaxSaveTokenLength = 48;

        public static bool IsEligible(bool hasActiveGame)
        {
            return hasActiveGame;
        }

        public static bool TryNormalizeBackupsDirectory(string? abysmalOrderedWorkRoot,
            out string backupsDirectory, out string error)
        {
            backupsDirectory = "";
            if (!TryNormalizeAbsoluteDirectory(abysmalOrderedWorkRoot, out string root,
                    out error))
            {
                return false;
            }
            string candidate = Path.Combine(root, BackupFolderName);
            if (!CleanupPathRules.TryGetDirectChildPath(root, candidate,
                    out string full, out string name, out string pathError)
                || !string.Equals(name, BackupFolderName, StringComparison.Ordinal))
            {
                error = string.IsNullOrEmpty(pathError)
                    ? "Backup directory is not a direct child of the fixed AbysmalOrderedWork folder."
                    : pathError;
                return false;
            }
            backupsDirectory = full;
            return true;
        }

        public static string SanitizeSaveToken(string? saveName)
        {
            string source = (saveName ?? "").Trim();
            char[] invalid = Path.GetInvalidFileNameChars();
            char[] result = new char[source.Length];
            int length = 0;
            for (int i = 0; i < source.Length; i++)
            {
                char value = source[i];
                bool blocked = char.IsControl(value) || value == '/'
                    || value == '\\' || value == ':' || value == '*'
                    || value == '?' || value == '"' || value == '<'
                    || value == '>' || value == '|'
                    || Array.IndexOf(invalid, value) >= 0;
                result[length++] = blocked ? '_' : value;
            }
            string token = new string(result, 0, length).Trim().TrimEnd('.', ' ');
            if (token.Length > MaxSaveTokenLength)
            {
                token = token.Substring(0, MaxSaveTokenLength).TrimEnd('.', ' ');
            }
            if (token.Length == 0 || token == "." || token == "..")
            {
                return "save";
            }
            return token;
        }

        public static string BackupFileName(string? saveName, DateTime utcNow,
            int counter, string extension)
        {
            string token = SanitizeSaveToken(saveName);
            string normalizedExtension = NormalizeExtension(extension);
            return BackupPrefix + token + "-"
                + CleanupNameRules.FormatTimestampCounter(utcNow, counter)
                + normalizedExtension;
        }

        public static string BackupFilePath(string backupsDirectory, string? saveName,
            DateTime utcNow, int counter, string extension)
        {
            return Path.Combine(backupsDirectory,
                BackupFileName(saveName, utcNow, counter, extension));
        }

        public static bool IsValidBackupFilePath(string? backupsDirectory, string? path,
            string extension)
        {
            if (!TryNormalizeAbsoluteDirectory(backupsDirectory,
                    out string normalizedBackups, out _)
                || !string.Equals(Path.GetFileName(normalizedBackups),
                    BackupFolderName, StringComparison.Ordinal)
                || string.IsNullOrWhiteSpace(path))
            {
                return false;
            }
            if (!CleanupPathRules.TryGetDirectChildPath(normalizedBackups, path,
                    out _, out string name, out _))
            {
                return false;
            }
            string normalizedExtension = NormalizeExtension(extension);
            if (!name.StartsWith(BackupPrefix, StringComparison.Ordinal)
                || !name.EndsWith(normalizedExtension, StringComparison.Ordinal))
            {
                return false;
            }
            string stem = name.Substring(BackupPrefix.Length,
                name.Length - BackupPrefix.Length - normalizedExtension.Length);
            int counterDash = stem.LastIndexOf('-');
            if (counterDash <= 0 || counterDash >= stem.Length - 1)
            {
                return false;
            }
            string counter = stem.Substring(counterDash + 1);
            string beforeCounter = stem.Substring(0, counterDash);
            int stampDash = beforeCounter.LastIndexOf('-');
            if (stampDash <= 0 || stampDash >= beforeCounter.Length - 1)
            {
                return false;
            }
            string token = beforeCounter.Substring(0, stampDash);
            string stamp = beforeCounter.Substring(stampDash + 1);
            if (token.Length == 0 || token.Length > MaxSaveTokenLength
                || !string.Equals(token, SanitizeSaveToken(token),
                    StringComparison.Ordinal)
                || !CleanupNameRules.IsValidTimestampCounter(stamp, counter))
            {
                return false;
            }
            return true;
        }

        public static bool ConfigHasData(SaveEquipmentConfig? config)
        {
            return config != null
                && (!config.Initialized
                    || config.SchemaVersion != SaveEquipmentConfig.CurrentSchemaVersion
                    || (config.EquipmentSets?.Count ?? 0) > 0
                    || (config.WorkTypeEquipmentSetMap?.Count ?? 0) > 0
                    || (config.WorkTypeClothingTagFallbackMap?.Count ?? 0) > 0);
        }

        public static bool ConfigHasData(SaveScheduleConfig? config)
        {
            return config != null
                && (!config.Initialized
                    || config.SchemaVersion != SaveScheduleConfig.CurrentSchemaVersion
                    || (config.Presets?.Count ?? 0) > 0);
        }

        public static bool ConfigHasData(SaveFocusConfig? config)
        {
            return config != null
                && (!config.Initialized
                    || config.SchemaVersion != SaveFocusConfig.CurrentSchemaVersion
                    || (config.Presets?.Count ?? 0) > 0);
        }

        public static bool HasModData(SaveCleanupPlanInputs? inputs)
        {
            if (inputs == null)
            {
                return false;
            }
            bool equipmentData = inputs.EquipmentConfigPresent
                && (!inputs.EquipmentInitialized
                    || inputs.EquipmentSetCount > 0
                    || inputs.EquipmentAssignmentCount > 0
                    || inputs.EquipmentFallbackCount > 0);
            bool scheduleData = inputs.ScheduleConfigPresent
                && (!inputs.ScheduleInitialized || inputs.SchedulePresetCount > 0);
            bool focusData = inputs.FocusConfigPresent
                && (!inputs.FocusInitialized || inputs.FocusPresetCount > 0);
            return inputs.EntryCount > 0 || inputs.AnchorCount > 0
                || inputs.SafeZoneNameCount > 0 || inputs.SafeZoneDefaultEnabled
                || inputs.SafeZoneMapOverrideCount > 0
                || inputs.RestoreMemoryCount > 0
                || equipmentData || scheduleData || focusData;
        }

        public static SaveCleanupPlan BuildPlan(SaveCleanupPlanInputs? inputs)
        {
            SaveCleanupPlanInputs source = inputs ?? new SaveCleanupPlanInputs();
            bool backupsValid = TryNormalizeBackupsDirectory(
                source.AbysmalOrderedWorkRoot, out string backupsDirectory, out _);
            SaveCleanupPlan plan = new SaveCleanupPlan
            {
                SaveName = (source.SaveName ?? "").Trim(),
                ColonyName = (source.ColonyName ?? "").Trim(),
                AbysmalOrderedWorkRoot = (source.AbysmalOrderedWorkRoot ?? "").Trim(),
                BackupsDirectory = backupsDirectory,
                HasActiveGame = source.HasActiveGame,
                Eligible = IsEligible(source.HasActiveGame) && backupsValid,
                HasModData = HasModData(source),
                ProfileNeedsRevert = source.ProfileNeedsRevert
                    || source.PendingProfileExists,
                PendingProfileExists = source.PendingProfileExists,
                SelectedProfileName = (source.SelectedProfileName ?? "").Trim(),
                EntryCount = Math.Max(0, source.EntryCount),
                AnchorCount = Math.Max(0, source.AnchorCount),
                SafeZoneNameCount = Math.Max(0, source.SafeZoneNameCount),
                SafeZoneDefaultEnabled = source.SafeZoneDefaultEnabled,
                SafeZoneMapOverrideCount = Math.Max(0, source.SafeZoneMapOverrideCount),
                RestoreMemoryCount = Math.Max(0, source.RestoreMemoryCount),
                EquipmentSetCount = Math.Max(0, source.EquipmentSetCount),
                EquipmentAssignmentCount = Math.Max(0, source.EquipmentAssignmentCount),
                EquipmentFallbackCount = Math.Max(0, source.EquipmentFallbackCount),
                SchedulePresetCount = Math.Max(0, source.SchedulePresetCount),
                FocusPresetCount = Math.Max(0, source.FocusPresetCount)
            };
            return plan;
        }

        public static bool ClearSaveEquipmentConfig(SaveEquipmentConfig? config)
        {
            if (config == null)
            {
                return false;
            }
            bool changed = !config.Initialized
                || config.SchemaVersion != SaveEquipmentConfig.CurrentSchemaVersion
                || (config.EquipmentSets?.Count ?? 0) > 0
                || (config.WorkTypeEquipmentSetMap?.Count ?? 0) > 0
                || (config.WorkTypeClothingTagFallbackMap?.Count ?? 0) > 0;
            if (config.EquipmentSets == null)
            {
                config.EquipmentSets = new List<EquipmentSet>();
            }
            else
            {
                config.EquipmentSets.Clear();
            }
            if (config.WorkTypeEquipmentSetMap == null)
            {
                config.WorkTypeEquipmentSetMap =
                    new Dictionary<string, string>(StringComparer.Ordinal);
            }
            else
            {
                config.WorkTypeEquipmentSetMap.Clear();
            }
            if (config.WorkTypeClothingTagFallbackMap == null)
            {
                config.WorkTypeClothingTagFallbackMap =
                    new Dictionary<string, string>(StringComparer.Ordinal);
            }
            else
            {
                config.WorkTypeClothingTagFallbackMap.Clear();
            }
            config.SchemaVersion = SaveEquipmentConfig.CurrentSchemaVersion;
            config.Initialized = true;
            if (changed)
            {
                SaveEquipmentConfigRules.MarkChanged(config);
            }
            return changed;
        }

        public static bool ClearSaveScheduleConfig(SaveScheduleConfig? config)
        {
            if (config == null)
            {
                return false;
            }
            bool changed = !config.Initialized
                || config.SchemaVersion != SaveScheduleConfig.CurrentSchemaVersion
                || (config.Presets?.Count ?? 0) > 0;
            if (config.Presets == null)
            {
                config.Presets = new List<SchedulePresetData>();
            }
            else
            {
                config.Presets.Clear();
            }
            config.SchemaVersion = SaveScheduleConfig.CurrentSchemaVersion;
            config.Initialized = true;
            if (changed)
            {
                SaveScheduleConfigRules.MarkChanged(config);
            }
            return changed;
        }

        public static bool ClearSaveFocusConfig(SaveFocusConfig? config)
        {
            if (config == null)
            {
                return false;
            }
            bool changed = !config.Initialized
                || config.SchemaVersion != SaveFocusConfig.CurrentSchemaVersion
                || (config.Presets?.Count ?? 0) > 0;
            if (config.Presets == null)
            {
                config.Presets = new List<FocusPresetData>();
            }
            else
            {
                config.Presets.Clear();
            }
            config.SchemaVersion = SaveFocusConfig.CurrentSchemaVersion;
            config.Initialized = true;
            if (changed)
            {
                SaveFocusConfigRules.MarkChanged(config);
            }
            return changed;
        }

        public static bool ClearLocalConfigs(SaveEquipmentConfig? equipment,
            SaveScheduleConfig? schedule, SaveFocusConfig? focus)
        {
            bool changed = ClearSaveEquipmentConfig(equipment);
            changed |= ClearSaveScheduleConfig(schedule);
            changed |= ClearSaveFocusConfig(focus);
            return changed;
        }

        public static SaveCleanupRestrictionAction DecideRestrictionRelease(
            bool hasRestoreMemory, bool memoryHadArea, bool rememberedAreaResolved,
            bool currentMatchesManagedArea)
        {
            if (hasRestoreMemory)
            {
                return memoryHadArea && rememberedAreaResolved
                    ? SaveCleanupRestrictionAction.RestoreRememberedArea
                    : SaveCleanupRestrictionAction.ClearUnrestricted;
            }
            return currentMatchesManagedArea
                ? SaveCleanupRestrictionAction.ClearUnrestricted
                : SaveCleanupRestrictionAction.Keep;
        }

        private static bool TryNormalizeAbsoluteDirectory(string? path,
            out string normalized, out string error)
        {
            return CleanupPathRules.TryNormalizeRootedDirectory(path,
                "Directory is empty.",
                "Directory contains invalid characters.",
                "Directory must be absolute.",
                "Directory is invalid.",
                out normalized, out error);
        }

        private static string NormalizeExtension(string? extension)
        {
            string value = (extension ?? "").Trim().ToLowerInvariant();
            if (value == SaveCopyExtension)
            {
                return SaveCopyExtension;
            }
            return SnapshotExtension;
        }
    }
}
