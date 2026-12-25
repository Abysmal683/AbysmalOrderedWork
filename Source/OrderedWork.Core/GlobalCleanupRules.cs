using System;
using System.Globalization;
using System.IO;

namespace OrderedWork.Core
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
        public string OrderedWorkPath { get; set; } = "";
        public string ModSettingsPath { get; set; } = "";
        public bool HasActiveGame { get; set; }
        public bool Eligible { get; set; }
        public bool OrderedWorkExists { get; set; }
        public bool ModSettingsExists { get; set; }
        public int GlobalFileCount { get; set; }
        public int ProfileCount { get; set; }
        public int LibraryFileCount { get; set; }
        public int BackupCount { get; set; }

        public bool HasTargets => OrderedWorkExists || ModSettingsExists;
    }

    public sealed class GlobalCleanupResult
    {
        public bool Success { get; set; }
        public bool NoOp { get; set; }
        public GlobalCleanupError Error { get; set; } = GlobalCleanupError.None;
        public string ErrorMessage { get; set; } = "";
        public string BackupPath { get; set; } = "";
        public string FailedTarget { get; set; } = "";
        public bool OrderedWorkDeleted { get; set; }
        public bool ModSettingsDeleted { get; set; }
        public System.Collections.Generic.List<string> RemovedTargets { get; set; } =
            new System.Collections.Generic.List<string>();
    }

    /// <summary>
    /// Pure path, eligibility, backup naming and plan rules for the approved
    /// outside-save global cleanup. No RimWorld or Unity references: only the
    /// fixed Config/OrderedWork tree and the fixed ModSettings XML are targets,
    /// and all derived paths are validated as direct children of the config folder.
    /// </summary>
    public static class GlobalCleanupRules
    {
        public const string RootFolderName = "OrderedWork";
        public const string ModSettingsFileName = "Mod_OrderedWork_OrderedWorkMod.xml";
        public const string BackupPrefix = "OrderedWork-cleanup-backup-";
        public const string TimestampFormat = "yyyyMMddHHmmssfff";
        public const string BackupPolicyPattern =
            "OrderedWork-cleanup-backup-<yyyyMMddHHmmssfff>-<counter>";
        public const int MaxBackupCollisions = 10000;

        private static StringComparison PathComparison =>
            OperatingSystem.IsWindows()
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;

        public static bool IsEligible(bool hasActiveGame)
        {
            return !hasActiveGame;
        }

        public static bool TryNormalizeConfigFolder(string? configFolder,
            out string normalized, out string error)
        {
            normalized = "";
            error = "";
            if (string.IsNullOrWhiteSpace(configFolder))
            {
                error = "Config folder is empty.";
                return false;
            }
            if (configFolder!.Contains('\0'))
            {
                error = "Config folder contains invalid characters.";
                return false;
            }
            try
            {
                if (!Path.IsPathRooted(configFolder))
                {
                    error = "Config folder must be absolute.";
                    return false;
                }
                string full = Path.GetFullPath(configFolder);
                if (full.Length == 0)
                {
                    error = "Config folder is invalid.";
                    return false;
                }
                normalized = Path.TrimEndingDirectorySeparator(full);
                return true;
            }
            catch (Exception exception)
            {
                error = exception.Message;
                return false;
            }
        }

        public static string OrderedWorkDirectory(string configFolder)
        {
            return Path.Combine(configFolder, RootFolderName);
        }

        public static string ModSettingsPath(string configFolder)
        {
            return Path.Combine(configFolder, ModSettingsFileName);
        }

        public static bool TryResolveFixedTargets(string? configFolder,
            out string orderedWorkDirectory, out string modSettingsPath, out string error)
        {
            orderedWorkDirectory = "";
            modSettingsPath = "";
            if (!TryNormalizeConfigFolder(configFolder, out string normalized, out error))
            {
                return false;
            }
            string ordered = OrderedWorkDirectory(normalized);
            string settings = ModSettingsPath(normalized);
            if (!IsDirectChild(normalized, ordered)
                || !IsDirectChild(normalized, settings))
            {
                error = "Fixed cleanup targets are not direct children of the config folder.";
                return false;
            }
            orderedWorkDirectory = ordered;
            modSettingsPath = settings;
            error = "";
            return true;
        }

        public static string BackupDirectoryName(DateTime utcNow, int counter)
        {
            DateTime stamp = utcNow.Kind == DateTimeKind.Local
                ? utcNow.ToUniversalTime()
                : utcNow;
            int suffix = counter < 0 ? 0 : counter;
            return BackupPrefix
                + stamp.ToString(TimestampFormat, CultureInfo.InvariantCulture)
                + "-" + suffix.ToString(CultureInfo.InvariantCulture);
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
            return string.Equals(full, ordered, PathComparison)
                || string.Equals(full, settings, PathComparison);
        }

        public static bool IsValidBackupDirectoryPath(string? configFolder, string? backupPath)
        {
            if (!TryNormalizeConfigFolder(configFolder, out string normalized, out _)
                || string.IsNullOrWhiteSpace(backupPath))
            {
                return false;
            }
            string full;
            try
            {
                full = Path.GetFullPath(backupPath!);
            }
            catch
            {
                return false;
            }
            string parent = Path.GetDirectoryName(full) ?? "";
            if (!string.Equals(parent, normalized, PathComparison))
            {
                return false;
            }
            string name = Path.GetFileName(full);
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
            if (stamp.Length != TimestampFormat.Length
                || !AllDigits(stamp)
                || !AllDigits(counter))
            {
                return false;
            }
            return DateTime.TryParseExact(stamp, TimestampFormat,
                CultureInfo.InvariantCulture, DateTimeStyles.None, out _);
        }

        public static GlobalCleanupPlan BuildPlan(string? configFolder, bool hasActiveGame,
            bool orderedWorkExists, bool modSettingsExists, int globalFileCount,
            int profileCount, int libraryFileCount, int backupCount)
        {
            bool valid = TryResolveFixedTargets(configFolder, out string ordered,
                out string settings, out _);
            return new GlobalCleanupPlan
            {
                ConfigFolder = valid
                    ? Path.GetDirectoryName(ordered) ?? ""
                    : "",
                OrderedWorkPath = ordered,
                ModSettingsPath = settings,
                HasActiveGame = hasActiveGame,
                Eligible = valid && IsEligible(hasActiveGame),
                OrderedWorkExists = valid && orderedWorkExists,
                ModSettingsExists = valid && modSettingsExists,
                GlobalFileCount = globalFileCount < 0 ? 0 : globalFileCount,
                ProfileCount = profileCount < 0 ? 0 : profileCount,
                LibraryFileCount = libraryFileCount < 0 ? 0 : libraryFileCount,
                BackupCount = backupCount < 0 ? 0 : backupCount
            };
        }

        private static bool IsDirectChild(string normalizedParent, string child)
        {
            try
            {
                string full = Path.GetFullPath(child);
                string? parent = Path.GetDirectoryName(full);
                if (parent == null || !string.Equals(parent, normalizedParent,
                        StringComparison.Ordinal))
                {
                    return false;
                }
                string name = Path.GetFileName(full);
                return string.Equals(name, RootFolderName, StringComparison.Ordinal)
                    || string.Equals(name, ModSettingsFileName, StringComparison.Ordinal);
            }
            catch
            {
                return false;
            }
        }

        private static bool AllDigits(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return false;
            }
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] < '0' || text[i] > '9')
                {
                    return false;
                }
            }
            return true;
        }
    }
}
