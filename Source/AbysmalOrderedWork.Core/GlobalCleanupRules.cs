using System;
using System.IO;
using Abysmal.Framework.Core;

namespace AbysmalOrderedWork.Core
{
    public enum GlobalCleanupError
    {
        None = 0,
        ActiveGame = 1,
        InvalidConfigFolder = 2,
        InvalidTarget = 3,
        BackupFailed = 4,
        DeleteFailed = 5
    }

    public sealed class GlobalCleanupPlan
    {
        public string ConfigFolder { get; set; } = "";
        public string AbysmalOrderedWorkPath { get; set; } = "";
        public string ModSettingsPath { get; set; } = "";
        public bool HasActiveGame { get; set; }
        public bool Eligible { get; set; }
        public bool AbysmalOrderedWorkExists { get; set; }
        public bool ModSettingsExists { get; set; }
        public int GlobalFileCount { get; set; }
        public int ProfileCount { get; set; }
        public int LibraryFileCount { get; set; }
        public int BackupCount { get; set; }

        public bool HasTargets => AbysmalOrderedWorkExists || ModSettingsExists;
    }

    public sealed class GlobalCleanupResult
    {
        public bool Success { get; set; }
        public bool NoOp { get; set; }
        public GlobalCleanupError Error { get; set; } = GlobalCleanupError.None;
        public string ErrorMessage { get; set; } = "";
        public string BackupPath { get; set; } = "";
        public string FailedTarget { get; set; } = "";
        public bool AbysmalOrderedWorkDeleted { get; set; }
        public bool ModSettingsDeleted { get; set; }
        public System.Collections.Generic.List<string> RemovedTargets { get; set; } =
            new System.Collections.Generic.List<string>();
    }

    /// <summary>
    /// Pure path, eligibility, backup naming and plan rules for the approved
    /// outside-save global cleanup. No RimWorld or Unity references: only the
    /// fixed Config/AbysmalOrderedWork tree and the fixed ModSettings XML are targets,
    /// and all derived paths are validated as direct children of the config folder.
    /// </summary>
    public static class GlobalCleanupRules
    {
        public const string RootFolderName = "AbysmalOrderedWork";
        public const string ModSettingsFileName = "Mod_AbysmalOrderedWork_AbysmalOrderedWorkMod.xml";
        public const string BackupPrefix = "AbysmalOrderedWork-cleanup-backup-";
        public const string TimestampFormat = "yyyyMMddHHmmssfff";
        public const string BackupPolicyPattern =
            "AbysmalOrderedWork-cleanup-backup-<yyyyMMddHHmmssfff>-<counter>";
        public const int MaxBackupCollisions = 10000;

        public static bool IsEligible(bool hasActiveGame)
        {
            return !hasActiveGame;
        }

        public static bool TryNormalizeConfigFolder(string? configFolder,
            out string normalized, out string error)
        {
            return CleanupPathRules.TryNormalizeRootedDirectory(configFolder,
                "Config folder is empty.",
                "Config folder contains invalid characters.",
                "Config folder must be absolute.",
                "Config folder is invalid.",
                out normalized, out error);
        }

        public static string AbysmalOrderedWorkDirectory(string configFolder)
        {
            return Path.Combine(configFolder, RootFolderName);
        }

        public static string ModSettingsPath(string configFolder)
        {
            return Path.Combine(configFolder, ModSettingsFileName);
        }

        public static bool TryResolveFixedTargets(string? configFolder,
            out string abysmalOrderedWorkDirectory, out string modSettingsPath, out string error)
        {
            abysmalOrderedWorkDirectory = "";
            modSettingsPath = "";
            if (!TryNormalizeConfigFolder(configFolder, out string normalized, out error))
            {
                return false;
            }
            string ordered = AbysmalOrderedWorkDirectory(normalized);
            string settings = ModSettingsPath(normalized);
            if (!IsDirectChild(normalized, ordered)
                || !IsDirectChild(normalized, settings))
            {
                error = "Fixed cleanup targets are not direct children of the config folder.";
                return false;
            }
            abysmalOrderedWorkDirectory = ordered;
            modSettingsPath = settings;
            error = "";
            return true;
        }

        public static string BackupDirectoryName(DateTime utcNow, int counter)
        {
            return BackupPrefix
                + CleanupNameRules.FormatTimestampCounter(utcNow, counter);
        }

        public static string BackupDirectoryPath(string configFolder, DateTime utcNow,
            int counter)
        {
            return Path.Combine(configFolder, BackupDirectoryName(utcNow, counter));
        }

        public static bool IsFixedCleanupTarget(string? configFolder, string? path)
        {
            if (!TryResolveFixedTargets(configFolder, out string ordered, out string settings,
                    out _)
                || string.IsNullOrWhiteSpace(path))
            {
                return false;
            }
            string full;
            try
            {
                full = Path.GetFullPath(path!);
            }
            catch
            {
                return false;
            }
            return string.Equals(full, ordered, CleanupPathRules.PathComparison)
                || string.Equals(full, settings, CleanupPathRules.PathComparison);
        }

        public static bool IsValidBackupDirectoryPath(string? configFolder, string? backupPath)
        {
            if (!TryNormalizeConfigFolder(configFolder, out string normalized, out _)
                || string.IsNullOrWhiteSpace(backupPath))
            {
                return false;
            }
            if (!CleanupPathRules.TryGetDirectChildPath(normalized, backupPath,
                    out _, out string name, out _))
            {
                return false;
            }
            if (!name.StartsWith(BackupPrefix, StringComparison.Ordinal))
            {
                return false;
            }
            string suffix = name.Substring(BackupPrefix.Length);
            int dash = suffix.LastIndexOf('-');
            if (dash <= 0 || dash >= suffix.Length - 1)
            {
                return false;
            }
            string stamp = suffix.Substring(0, dash);
            string counter = suffix.Substring(dash + 1);
            return CleanupNameRules.IsValidTimestampCounter(stamp, counter);
        }

        public static GlobalCleanupPlan BuildPlan(string? configFolder, bool hasActiveGame,
            bool abysmalOrderedWorkExists, bool modSettingsExists, int globalFileCount,
            int profileCount, int libraryFileCount, int backupCount)
        {
            bool valid = TryResolveFixedTargets(configFolder, out string ordered,
                out string settings, out _);
            return new GlobalCleanupPlan
            {
                ConfigFolder = valid
                    ? Path.GetDirectoryName(ordered) ?? ""
                    : "",
                AbysmalOrderedWorkPath = ordered,
                ModSettingsPath = settings,
                HasActiveGame = hasActiveGame,
                Eligible = valid && IsEligible(hasActiveGame),
                AbysmalOrderedWorkExists = valid && abysmalOrderedWorkExists,
                ModSettingsExists = valid && modSettingsExists,
                GlobalFileCount = globalFileCount < 0 ? 0 : globalFileCount,
                ProfileCount = profileCount < 0 ? 0 : profileCount,
                LibraryFileCount = libraryFileCount < 0 ? 0 : libraryFileCount,
                BackupCount = backupCount < 0 ? 0 : backupCount
            };
        }

        private static bool IsDirectChild(string normalizedParent, string child)
        {
            if (!CleanupPathRules.TryGetDirectChildPath(normalizedParent, child,
                    out _, out string name, out _))
            {
                return false;
            }
            return string.Equals(name, RootFolderName, StringComparison.Ordinal)
                || string.Equals(name, ModSettingsFileName, StringComparison.Ordinal);
        }
    }
}
