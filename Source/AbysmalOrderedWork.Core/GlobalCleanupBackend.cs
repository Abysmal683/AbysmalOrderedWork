using System;
using System.IO;

namespace AbysmalOrderedWork.Core
{
    /// <summary>
    /// Filesystem implementation of the approved outside-save global cleanup.
    /// Fixed target paths and backup naming come only from GlobalCleanupRules;
    /// backup is verified before any fixed target deletion, and failure returns
    /// an explicit error or partial result without claiming success.
    /// </summary>
    public sealed class GlobalCleanupBackend
    {
        private readonly Func<DateTime> utcNow;
        private readonly Action<string, string>? copyFile;
        private readonly Action<string, string>? copyDirectory;
        private readonly Action<string>? deleteDirectory;
        private readonly Action<string>? deleteFile;

        public GlobalCleanupBackend(Func<DateTime>? utcNow = null,
            Action<string, string>? copyFile = null,
            Action<string, string>? copyDirectory = null,
            Action<string>? deleteDirectory = null,
            Action<string>? deleteFile = null)
        {
            this.utcNow = utcNow ?? (() => DateTime.UtcNow);
            this.copyFile = copyFile;
            this.copyDirectory = copyDirectory;
            this.deleteDirectory = deleteDirectory;
            this.deleteFile = deleteFile;
        }

        public static GlobalCleanupPlan Plan(string? configFolder, bool hasActiveGame)
        {
            if (!GlobalCleanupRules.TryResolveFixedTargets(configFolder,
                    out string ordered, out string settings, out _))
            {
                return new GlobalCleanupPlan
                {
                    HasActiveGame = hasActiveGame,
                    Eligible = false
                };
            }
            string normalized = Path.GetDirectoryName(ordered) ?? "";
            bool orderedExists = Directory.Exists(ordered);
            bool settingsExists = File.Exists(settings);
            int orderedFiles = orderedExists ? CountFiles(ordered) : 0;
            int profiles = orderedExists
                ? CountFiles(Path.Combine(ordered, "profiles"))
                : 0;
            int libraries = orderedExists
                ? CountFiles(Path.Combine(ordered, "EquipmentSets"))
                    + CountFiles(Path.Combine(ordered, "schedules"))
                    + CountFiles(Path.Combine(ordered, "focus"))
                    + CountFiles(Path.Combine(ordered, "WorkPresets"))
                : 0;
            int backups = orderedExists
                ? CountFiles(Path.Combine(ordered, "backups"))
                : 0;
            return GlobalCleanupRules.BuildPlan(normalized, hasActiveGame,
                orderedExists, settingsExists,
                orderedFiles + (settingsExists ? 1 : 0),
                profiles, libraries, backups);
        }

        public GlobalCleanupResult Clean(string? configFolder, bool hasActiveGame)
        {
            if (!GlobalCleanupRules.TryResolveFixedTargets(configFolder,
                    out string ordered, out string settings, out string targetError))
            {
                return Failure(GlobalCleanupError.InvalidConfigFolder, targetError);
            }
            if (!GlobalCleanupRules.IsEligible(hasActiveGame))
            {
                return Failure(GlobalCleanupError.ActiveGame,
                    "Unload the colony save before cleaning global files.");
            }
            if (IsReparsePoint(ordered) || IsReparsePoint(settings))
            {
                return Failure(GlobalCleanupError.InvalidTarget,
                    "Fixed cleanup target is a reparse point.");
            }
            bool orderedExists = Directory.Exists(ordered);
            bool settingsExists = File.Exists(settings);
            if (!orderedExists && File.Exists(ordered))
            {
                return Failure(GlobalCleanupError.InvalidTarget,
                    "Fixed AbysmalOrderedWork tree target is not a directory.");
            }
            if (!settingsExists && Directory.Exists(settings))
            {
                return Failure(GlobalCleanupError.InvalidTarget,
                    "Fixed ModSettings target is not a file.");
            }
            if (!orderedExists && !settingsExists)
            {
                return new GlobalCleanupResult
                {
                    Success = true,
                    NoOp = true,
                    Error = GlobalCleanupError.None
                };
            }

            string normalized = Path.GetDirectoryName(ordered) ?? "";
            DateTime now = utcNow();
            string? backupPath = null;
            for (int counter = 0; counter < GlobalCleanupRules.MaxBackupCollisions;
                counter++)
            {
                string candidate = GlobalCleanupRules.BackupDirectoryPath(normalized,
                    now, counter);
                if (!PathExists(candidate)
                    && GlobalCleanupRules.IsValidBackupDirectoryPath(normalized, candidate))
                {
                    backupPath = candidate;
                    break;
                }
            }
            if (string.IsNullOrEmpty(backupPath))
            {
                return Failure(GlobalCleanupError.BackupFailed,
                    "No collision-free backup directory name is available.");
            }

            try
            {
                Directory.CreateDirectory(backupPath);
                if (orderedExists)
                {
                    string backupOrdered = Path.Combine(backupPath,
                        GlobalCleanupRules.RootFolderName);
                    if (copyDirectory != null)
                    {
                        copyDirectory(ordered, backupOrdered);
                    }
                    else
                    {
                        CopyDirectoryTree(ordered, backupOrdered);
                    }
                    if (!Directory.Exists(backupOrdered))
                    {
                        throw new IOException("Backup tree was not created.");
                    }
                }
                if (settingsExists)
                {
                    string backupSettings = Path.Combine(backupPath,
                        GlobalCleanupRules.ModSettingsFileName);
                    if (copyFile != null)
                    {
                        copyFile(settings, backupSettings);
                    }
                    else
                    {
                        File.Copy(settings, backupSettings, false);
                    }
                    if (!File.Exists(backupSettings))
                    {
                        throw new IOException("Backup settings file was not created.");
                    }
                }
            }
            catch (Exception exception)
            {
                RemovePartialBackup(normalized, backupPath);
                return Failure(GlobalCleanupError.BackupFailed, exception.Message);
            }

            GlobalCleanupResult result = new GlobalCleanupResult
            {
                Success = true,
                BackupPath = backupPath,
                Error = GlobalCleanupError.None
            };
            if (orderedExists)
            {
                try
                {
                    EnsureFixedTarget(normalized, ordered);
                    if (deleteDirectory != null)
                    {
                        deleteDirectory(ordered);
                    }
                    else
                    {
                        Directory.Delete(ordered, true);
                    }
                    result.AbysmalOrderedWorkDeleted = true;
                    result.RemovedTargets.Add(ordered);
                }
                catch (Exception exception)
                {
                    result.Success = false;
                    result.Error = GlobalCleanupError.DeleteFailed;
                    result.ErrorMessage = exception.Message;
                    result.FailedTarget = ordered;
                    return result;
                }
            }
            if (settingsExists)
            {
                try
                {
                    EnsureFixedTarget(normalized, settings);
                    if (deleteFile != null)
                    {
                        deleteFile(settings);
                    }
                    else
                    {
                        File.Delete(settings);
                    }
                    result.ModSettingsDeleted = true;
                    result.RemovedTargets.Add(settings);
                }
                catch (Exception exception)
                {
                    result.Success = false;
                    result.Error = GlobalCleanupError.DeleteFailed;
                    result.ErrorMessage = exception.Message;
                    result.FailedTarget = settings;
                    return result;
                }
            }
            return result;
        }

        private static GlobalCleanupResult Failure(GlobalCleanupError error, string message)
        {
            return new GlobalCleanupResult
            {
                Success = false,
                NoOp = false,
                Error = error,
                ErrorMessage = message ?? ""
            };
        }

        private static void EnsureFixedTarget(string configFolder, string path)
        {
            if (!GlobalCleanupRules.IsFixedCleanupTarget(configFolder, path))
            {
                throw new InvalidOperationException(
                    "Refusing to delete a path outside fixed cleanup targets.");
            }
        }

        private static void CopyDirectoryTree(string source, string destination)
        {
            Directory.CreateDirectory(destination);
            foreach (string directory in Directory.EnumerateDirectories(source, "*",
                SearchOption.AllDirectories))
            {
                string relative = Path.GetRelativePath(source, directory);
                Directory.CreateDirectory(Path.Combine(destination, relative));
            }
            foreach (string file in Directory.EnumerateFiles(source, "*",
                SearchOption.AllDirectories))
            {
                string relative = Path.GetRelativePath(source, file);
                string target = Path.Combine(destination, relative);
                string? parent = Path.GetDirectoryName(target);
                if (!string.IsNullOrEmpty(parent))
                {
                    Directory.CreateDirectory(parent);
                }
                File.Copy(file, target, false);
            }
        }

        private static void RemovePartialBackup(string configFolder, string backupPath)
        {
            try
            {
                if (GlobalCleanupRules.IsValidBackupDirectoryPath(configFolder, backupPath)
                    && Directory.Exists(backupPath))
                {
                    Directory.Delete(backupPath, true);
                }
            }
            catch
            {
                // A failed backup is reported; a leftover empty shell is harmless.
            }
        }

        private static bool IsReparsePoint(string path)
        {
            try
            {
                if (!File.Exists(path) && !Directory.Exists(path))
                {
                    return false;
                }
                return (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0;
            }
            catch
            {
                return false;
            }
        }

        private static bool PathExists(string path)
        {
            return File.Exists(path) || Directory.Exists(path);
        }

        private static int CountFiles(string directory)
        {
            if (!Directory.Exists(directory))
            {
                return 0;
            }
            try
            {
                return Directory.GetFiles(directory, "*", SearchOption.AllDirectories).Length;
            }
            catch
            {
                return 0;
            }
        }
    }
}
