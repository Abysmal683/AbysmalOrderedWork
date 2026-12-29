using System;
using System.IO;

namespace AbysmalOrderedWork.Core
{
    public sealed class SaveCleanupBackupResult
    {
        public bool Success { get; set; }
        public SaveCleanupError Error { get; set; } = SaveCleanupError.None;
        public string ErrorMessage { get; set; } = "";
        public string SnapshotPath { get; set; } = "";
        public string SaveCopyPath { get; set; } = "";

        public string BackupPath => !string.IsNullOrEmpty(SaveCopyPath)
            ? SaveCopyPath
            : SnapshotPath;
    }

    /// <summary>
    /// Filesystem implementation of the recoverable backup written before any
    /// inside-save cleanup mutation. Both files live in the fixed
    /// <c>Config/AbysmalOrderedWork/backups</c> folder with collision-free timestamp and
    /// counter names. A context snapshot is always written; when the current
    /// colony save file is resolvable it is copied beside the snapshot. Any
    /// failure removes partial files and aborts with zero cleanup mutation.
    /// </summary>
    public sealed class SaveCleanupBackend
    {
        private readonly Action<string, string>? writeText;
        private readonly Action<string, string>? copyFile;

        public SaveCleanupBackend(Action<string, string>? writeText = null,
            Action<string, string>? copyFile = null)
        {
            this.writeText = writeText;
            this.copyFile = copyFile;
        }

        public SaveCleanupBackupResult CreateBackup(string? abysmalOrderedWorkRoot,
            string? saveName, string? snapshotJson, string? saveSourcePath,
            DateTime utcNow)
        {
            if (!SaveCleanupRules.TryNormalizeBackupsDirectory(abysmalOrderedWorkRoot,
                    out string backupsDirectory, out string directoryError))
            {
                return Failure(SaveCleanupError.InvalidBackupDirectory,
                    directoryError);
            }
            if (string.IsNullOrEmpty(snapshotJson))
            {
                return Failure(SaveCleanupError.BackupFailed,
                    "Backup snapshot content is empty.");
            }
            string? sourcePath = string.IsNullOrWhiteSpace(saveSourcePath)
                ? null
                : saveSourcePath;
            if (sourcePath != null)
            {
                try
                {
                    string sourceFull = Path.GetFullPath(sourcePath);
                    if (!File.Exists(sourceFull) || Directory.Exists(sourceFull))
                    {
                        return Failure(SaveCleanupError.BackupFailed,
                            "Current save file is not readable: " + sourcePath);
                    }
                    sourcePath = sourceFull;
                }
                catch (Exception exception)
                {
                    return Failure(SaveCleanupError.BackupFailed, exception.Message);
                }
            }

            string snapshotPath = "";
            string saveCopyPath = "";
            bool selected = false;
            for (int counter = 0; counter < SaveCleanupRules.MaxBackupCollisions;
                counter++)
            {
                string candidateJson = SaveCleanupRules.BackupFilePath(
                    backupsDirectory, saveName, utcNow, counter,
                    SaveCleanupRules.SnapshotExtension);
                string candidateRws = sourcePath != null
                    ? SaveCleanupRules.BackupFilePath(backupsDirectory, saveName,
                        utcNow, counter, SaveCleanupRules.SaveCopyExtension)
                    : "";
                if (PathExists(candidateJson) || PathExists(candidateRws))
                {
                    continue;
                }
                if (!SaveCleanupRules.IsValidBackupFilePath(backupsDirectory,
                        candidateJson, SaveCleanupRules.SnapshotExtension)
                    || (sourcePath != null
                        && !SaveCleanupRules.IsValidBackupFilePath(backupsDirectory,
                            candidateRws, SaveCleanupRules.SaveCopyExtension)))
                {
                    continue;
                }
                snapshotPath = candidateJson;
                saveCopyPath = candidateRws;
                selected = true;
                break;
            }
            if (!selected)
            {
                return Failure(SaveCleanupError.BackupFailed,
                    "No collision-free backup file name is available.");
            }

            string snapshotTemp = snapshotPath + ".tmp";
            string saveCopyTemp = string.IsNullOrEmpty(saveCopyPath)
                ? ""
                : saveCopyPath + ".tmp";
            try
            {
                if (File.Exists(backupsDirectory))
                {
                    throw new IOException("Backup path is a file, not a directory.");
                }
                Directory.CreateDirectory(backupsDirectory);
                WriteSnapshot(snapshotTemp, snapshotJson);
                if (!File.Exists(snapshotTemp)
                    || new FileInfo(snapshotTemp).Length == 0)
                {
                    throw new IOException("Backup snapshot was not written.");
                }
                File.Move(snapshotTemp, snapshotPath);
                if (!File.Exists(snapshotPath))
                {
                    throw new IOException("Backup snapshot move failed.");
                }

                if (sourcePath != null)
                {
                    CopySave(sourcePath, saveCopyTemp);
                    if (!File.Exists(saveCopyTemp)
                        || new FileInfo(saveCopyTemp).Length == 0)
                    {
                        throw new IOException("Save file copy was not written.");
                    }
                    File.Move(saveCopyTemp, saveCopyPath);
                    if (!File.Exists(saveCopyPath))
                    {
                        throw new IOException("Save file copy move failed.");
                    }
                }
                return new SaveCleanupBackupResult
                {
                    Success = true,
                    Error = SaveCleanupError.None,
                    SnapshotPath = snapshotPath,
                    SaveCopyPath = saveCopyPath
                };
            }
            catch (Exception exception)
            {
                TryDeleteFile(snapshotTemp);
                TryDeleteFile(saveCopyTemp);
                TryDeleteFile(snapshotPath);
                TryDeleteFile(saveCopyPath);
                return Failure(SaveCleanupError.BackupFailed, exception.Message);
            }
        }

        private void WriteSnapshot(string path, string content)
        {
            if (writeText != null)
            {
                writeText(path, content);
            }
            else
            {
                File.WriteAllText(path, content);
            }
        }

        private void CopySave(string source, string destination)
        {
            if (copyFile != null)
            {
                copyFile(source, destination);
            }
            else
            {
                File.Copy(source, destination, false);
            }
        }

        private static void TryDeleteFile(string? path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return;
            }
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch
            {
                // A failed backup reports the original error; a leftover temp
                // file never becomes a final backup name.
            }
        }

        private static bool PathExists(string? path)
        {
            return !string.IsNullOrEmpty(path)
                && (File.Exists(path) || Directory.Exists(path));
        }

        private static SaveCleanupBackupResult Failure(SaveCleanupError error,
            string message)
        {
            return new SaveCleanupBackupResult
            {
                Success = false,
                Error = error,
                ErrorMessage = message ?? ""
            };
        }
    }
}
