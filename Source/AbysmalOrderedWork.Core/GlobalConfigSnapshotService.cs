using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Json;
using Abysmal.Framework.Core;

namespace AbysmalOrderedWork.Core
{
    /// <summary>Structured result codes for the full global config snapshot.</summary>
    public static class GlobalConfigCode
    {
        public const string None = "";
        public const string MissingFile = "missing-file";
        public const string Unreadable = "unreadable";
        public const string InvalidFormat = "invalid-format";
        public const string FutureSchema = "future-schema";
        public const string UnsupportedSchema = "unsupported-schema";
        public const string MissingSection = "missing-section";
        public const string InvalidSection = "invalid-section";
        public const string ConfirmationRequired = "confirmation-required";
        public const string BackupFailed = "backup-failed";
        public const string ExportFailed = "export-failed";
        public const string ImportFailed = "import-failed";
        public const string DeleteFailed = "delete-failed";
        public const string InvalidName = "invalid-name";
        public const string ListFailed = "list-failed";
        public const string MissingMod = "missing-mod";
        public const string MissingActiveProfile = "missing-active-profile";
        public const string UnknownSection = "unknown-section";
    }

    public class GlobalConfigTransferResult
    {
        public bool Success { get; set; }
        public string ErrorCode { get; set; } = GlobalConfigCode.None;
        public string Message { get; set; } = "";
        public string Path { get; set; } = "";
        public List<SnapshotWarning> Warnings { get; set; } =
            new List<SnapshotWarning>();
    }

    public sealed class GlobalConfigReadResult : GlobalConfigTransferResult
    {
        public GlobalConfigSnapshot? Snapshot { get; set; }
    }

    public sealed class GlobalConfigExportResult : GlobalConfigTransferResult
    {
        public bool ReplacedExisting { get; set; }
    }

    public sealed class GlobalConfigImportResult : GlobalConfigTransferResult
    {
        public string BackupPath { get; set; } = "";
        public int ProfileCount { get; set; }
        public int EquipmentSetCount { get; set; }
        public int SchedulePresetCount { get; set; }
        public int FocusPresetCount { get; set; }
        public int WorkPresetCount { get; set; }
    }

    public sealed class GlobalConfigDeleteResult : GlobalConfigTransferResult
    {
        public string BackupPath { get; set; } = "";
    }

    /// <summary>
    /// Apply callbacks supplied by the adapter. Core validates, backs up and
    /// applies all-or-nothing; the adapter owns RimWorld settings, profile files
    /// and the fixed global libraries.
    /// </summary>
    public sealed class GlobalConfigImportOptions
    {
        public bool ConfirmImport { get; set; }
        public GlobalConfigSnapshot? CurrentSnapshot { get; set; }
        public GlobalConfigValidationContext? Context { get; set; }
        public Func<GlobalConfigSettingsData, bool>? ApplySettings { get; set; }
        public Func<GlobalConfigProfilesData, bool>? ApplyProfiles { get; set; }
        public Func<List<EquipmentSet>, bool>? ApplyEquipmentSets { get; set; }
        public Func<List<SchedulePresetData>, bool>? ApplySchedulePresets { get; set; }
        public Func<List<FocusPresetData>, bool>? ApplyFocusPresets { get; set; }
        public Func<List<WorkPresetData>, bool>? ApplyWorkPresets { get; set; }
    }

    /// <summary>
    /// Full global config perfect-copy export/import over the fixed named
    /// snapshot folder and the fixed backups folder. Lists all snapshot files,
    /// returns structured options and never mutates files while listing. No
    /// RimWorld references and no static caches; the adapter supplies
    /// settings/profile/library wiring.
    /// </summary>
    public sealed class GlobalConfigSnapshotService
    {
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true
        };

        private readonly string snapshotsDirectory;
        private readonly string backupsDirectory;
        private readonly Action<string>? warning;
        private readonly Action<string>? error;
        private readonly Func<DateTime>? utcNow;

        public GlobalConfigSnapshotService(
            string snapshotsDirectory,
            string backupsDirectory,
            Action<string>? warning = null,
            Action<string>? error = null,
            Func<DateTime>? utcNow = null)
        {
            this.snapshotsDirectory = snapshotsDirectory ?? "";
            this.backupsDirectory = backupsDirectory ?? "";
            this.warning = warning;
            this.error = error;
            this.utcNow = utcNow;
        }

        public string SnapshotPath
        {
            get
            {
                return GlobalConfigNameRules.TryGetPath(snapshotsDirectory,
                    GlobalConfigNameRules.DefaultName, out _, out string path)
                    ? path
                    : "";
            }
        }

        public string BackupsDirectoryPath
        {
            get { return backupsDirectory; }
        }

        public string? PathForName(string? name)
        {
            return GlobalConfigNameRules.TryGetPath(snapshotsDirectory, name,
                out _, out string path)
                ? path
                : null;
        }

        public bool SnapshotExists(string? name)
        {
            string? path = PathForName(name);
            return path != null && File.Exists(path);
        }

        /// <summary>
        /// Lists all snapshot files found in the fixed folder, validates every
        /// one strictly without mutating it, sorts them deterministically and
        /// marks invalid or unreadable entries with their strict result code.
        /// </summary>
        public GlobalConfigListResult List(GlobalConfigValidationContext? context = null)
        {
            GlobalConfigListResult result = new GlobalConfigListResult
            {
                Directory = snapshotsDirectory,
                Path = snapshotsDirectory
            };
            if (snapshotsDirectory.Length == 0)
            {
                return Fail(result, GlobalConfigCode.ListFailed,
                    "The fixed global config snapshots folder is not available.");
            }
            string[] files;
            try
            {
                if (!Directory.Exists(snapshotsDirectory))
                {
                    result.Success = true;
                    result.ErrorCode = GlobalConfigCode.None;
                    result.Message = "";
                    return result;
                }
                files = Directory.GetFiles(snapshotsDirectory);
            }
            catch (Exception exception)
            {
                return Fail(result, GlobalConfigCode.ListFailed,
                    "Could not list the fixed global config snapshots folder: "
                    + exception.Message);
            }
            for (int index = 0; index < files.Length; index++)
            {
                string path = files[index];
                string fileName = System.IO.Path.GetFileName(path) ?? "";
                if (!GlobalConfigNameRules.TryGetDisplayName(fileName,
                    out string displayName))
                {
                    continue;
                }
                GlobalConfigSnapshotEntry entry = new GlobalConfigSnapshotEntry
                {
                    Name = displayName,
                    FileName = fileName,
                    Path = path
                };
                SaveNameValidation validation = SaveNameRules.Validate(displayName);
                bool canonical = validation.IsValid
                    && string.Equals(validation.NormalizedName, displayName,
                        StringComparison.Ordinal);
                if (!canonical)
                {
                    entry.Valid = false;
                    entry.ErrorCode = GlobalConfigCode.InvalidName;
                    entry.Message = validation.IsValid
                        ? "Global config snapshot file name is not a canonical validated name."
                        : "Global config snapshot name is not valid ("
                            + validation.Reason + ").";
                }
                else
                {
                    GlobalConfigReadResult read = ReadPath(path, context,
                        logDiagnostics: false);
                    entry.Valid = read.Success && read.Snapshot != null;
                    entry.ErrorCode = read.ErrorCode;
                    entry.Message = read.Message;
                    if (entry.Valid && read.Snapshot != null)
                    {
                        GlobalConfigSnapshot snapshot = read.Snapshot;
                        entry.ExportedUtc = snapshot.ExportedUtc ?? "";
                        entry.ProfileCount = snapshot.Profiles?.Profiles?.Count ?? 0;
                        entry.EquipmentSetCount = snapshot.EquipmentSets?.Count ?? 0;
                        entry.SchedulePresetCount = snapshot.SchedulePresets?.Count ?? 0;
                        entry.FocusPresetCount = snapshot.FocusPresets?.Count ?? 0;
                        entry.WorkPresetCount = snapshot.WorkPresets?.Count ?? 0;
                    }
                }
                result.Entries.Add(entry);
            }
            result.Entries.Sort(delegate(GlobalConfigSnapshotEntry left,
                GlobalConfigSnapshotEntry right)
            {
                int byName = StringComparer.OrdinalIgnoreCase.Compare(left.Name, right.Name);
                return byName != 0
                    ? byName
                    : StringComparer.Ordinal.Compare(left.FileName, right.FileName);
            });
            for (int index = 0; index < result.Entries.Count; index++)
            {
                GlobalConfigSnapshotEntry entry = result.Entries[index];
                if (!entry.Valid)
                {
                    warning?.Invoke("[Abysmal Ordered Work] Global config snapshot '"
                        + entry.FileName + "' is invalid (" + entry.ErrorCode
                        + "): " + entry.Message);
                }
            }
            result.Success = true;
            result.ErrorCode = GlobalConfigCode.None;
            result.Message = "";
            return result;
        }

        public GlobalConfigExportResult Export(GlobalConfigSnapshot? snapshot,
            bool confirmOverwrite = true)
        {
            return Export(snapshot, GlobalConfigNameRules.DefaultName, confirmOverwrite);
        }

        public GlobalConfigExportResult Export(GlobalConfigSnapshot? snapshot, string? name, bool confirmOverwrite)
        {
            GlobalConfigExportResult result = new GlobalConfigExportResult();
            if (snapshot == null)
            {
                return Fail(result, GlobalConfigCode.InvalidSection,
                    "No global config snapshot was provided to export.");
            }
            if (!GlobalConfigNameRules.TryGetPath(snapshotsDirectory, name,
                out _, out string targetPath))
            {
                if (snapshotsDirectory.Length == 0)
                {
                    return Fail(result, GlobalConfigCode.ExportFailed,
                        "The fixed global config snapshots folder is not available.");
                }
                SaveNameValidation validation = GlobalConfigNameRules.Validate(name);
                return Fail(result, GlobalConfigCode.InvalidName,
                    "Global config snapshot name is not valid ("
                    + validation.Reason + ").");
            }
            result.Path = targetPath;
            bool exists = File.Exists(targetPath);
            if (exists && !confirmOverwrite)
            {
                return Fail(result, GlobalConfigCode.ConfirmationRequired,
                    "Overwriting the existing global config export requires confirmation.");
            }

            GlobalConfigSnapshot normalized =
                GlobalConfigSnapshotRules.CloneNormalized(snapshot);
            DateTime now = NowUtc();
            normalized.ExportedUtc = now.ToString("o", CultureInfo.InvariantCulture);
            result.Warnings.AddRange(
                GlobalConfigSnapshotRules.CollectWarnings(normalized, null));

            try
            {
                Directory.CreateDirectory(snapshotsDirectory);
                if (exists)
                {
                    File.Copy(targetPath, targetPath + ".bak", true);
                }
                string json = JsonSerializer.Serialize(normalized, JsonOptions);
                string temp = targetPath + ".tmp";
                File.WriteAllText(temp, json);
                if (exists)
                {
                    File.Replace(temp, targetPath, null);
                }
                else
                {
                    File.Move(temp, targetPath);
                }
                result.Success = true;
                result.ErrorCode = GlobalConfigCode.None;
                result.Message = "";
                result.ReplacedExisting = exists;
                return result;
            }
            catch (Exception exception)
            {
                string message = "Could not write the global config snapshot: "
                    + exception.Message;
                error?.Invoke("[Abysmal Ordered Work] " + message);
                return Fail(result, GlobalConfigCode.ExportFailed, message);
            }
        }

        public GlobalConfigReadResult Read(GlobalConfigValidationContext? context = null)
        {
            return ReadPath(SnapshotPath, context, logDiagnostics: true);
        }

        public GlobalConfigReadResult Read(string? name, GlobalConfigValidationContext? context = null)
        {
            SaveNameValidation validation = GlobalConfigNameRules.Validate(name);
            if (!validation.IsValid)
            {
                GlobalConfigReadResult invalid = new GlobalConfigReadResult();
                return Fail(invalid, GlobalConfigCode.InvalidName,
                    "Global config snapshot name is not valid ("
                    + validation.Reason + ").");
            }
            string? path = PathForName(validation.NormalizedName);
            if (path == null)
            {
                GlobalConfigReadResult missing = new GlobalConfigReadResult();
                return Fail(missing, GlobalConfigCode.Unreadable,
                    "The fixed global config snapshots folder is not available.");
            }
            return ReadPath(path, context, logDiagnostics: true);
        }

        private GlobalConfigReadResult ReadPath(string path,
            GlobalConfigValidationContext? context, bool logDiagnostics)
        {
            GlobalConfigReadResult result = new GlobalConfigReadResult
            {
                Path = path
            };
            if (path.Length == 0 || !File.Exists(path))
            {
                return Fail(result, GlobalConfigCode.MissingFile,
                    "Global config snapshot was not found: " + path);
            }
            string json;
            try
            {
                json = File.ReadAllText(path);
            }
            catch (Exception exception)
            {
                string message = "Could not read the global config snapshot: "
                    + exception.Message;
                if (logDiagnostics)
                {
                    warning?.Invoke("[Abysmal Ordered Work] " + message);
                }
                return Fail(result, GlobalConfigCode.Unreadable, message);
            }

            try
            {
                using (JsonDocument document = JsonDocument.Parse(json))
                {
                    JsonElement root = document.RootElement;
                    if (root.ValueKind != JsonValueKind.Object)
                    {
                        return Fail(result, GlobalConfigCode.InvalidFormat,
                            "Global config snapshot is not a JSON object.");
                    }
                    HashSet<string> seenProperties =
                        new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    string? format = null;
                    bool hasSchema = false;
                    int schemaVersion = 0;
                    foreach (JsonProperty property in root.EnumerateObject())
                    {
                        string name = property.Name;
                        if (string.Equals(name, "format", StringComparison.OrdinalIgnoreCase))
                        {
                            seenProperties.Add("format");
                            if (property.Value.ValueKind != JsonValueKind.String)
                            {
                                return Fail(result, GlobalConfigCode.InvalidFormat,
                                    "Global config snapshot format must be a string.");
                            }
                            format = property.Value.GetString();
                        }
                        else if (string.Equals(name, "schemaVersion",
                            StringComparison.OrdinalIgnoreCase))
                        {
                            seenProperties.Add("schemaVersion");
                            if (property.Value.ValueKind != JsonValueKind.Number
                                || !property.Value.TryGetInt32(out schemaVersion))
                            {
                                return Fail(result, GlobalConfigCode.InvalidFormat,
                                    "Global config snapshot schemaVersion must be an integer.");
                            }
                            hasSchema = true;
                        }
                        else if (string.Equals(name, "exportedUtc",
                            StringComparison.OrdinalIgnoreCase))
                        {
                            seenProperties.Add("exportedUtc");
                            if (property.Value.ValueKind != JsonValueKind.String)
                            {
                                return Fail(result, GlobalConfigCode.InvalidFormat,
                                    "Global config snapshot exportedUtc must be a string.");
                            }
                        }
                        else if (string.Equals(name, "source",
                            StringComparison.OrdinalIgnoreCase))
                        {
                            seenProperties.Add("source");
                            if (property.Value.ValueKind != JsonValueKind.Object)
                            {
                                return Fail(result, GlobalConfigCode.InvalidFormat,
                                    "Global config snapshot source must be an object.");
                            }
                        }
                        else if (string.Equals(name, "settings",
                            StringComparison.OrdinalIgnoreCase))
                        {
                            seenProperties.Add("settings");
                            if (property.Value.ValueKind != JsonValueKind.Object)
                            {
                                return Fail(result, GlobalConfigCode.InvalidFormat,
                                    "Global config snapshot settings must be an object.");
                            }
                        }
                        else if (string.Equals(name, "profiles",
                            StringComparison.OrdinalIgnoreCase))
                        {
                            seenProperties.Add("profiles");
                            if (property.Value.ValueKind != JsonValueKind.Object)
                            {
                                return Fail(result, GlobalConfigCode.InvalidFormat,
                                    "Global config snapshot profiles must be an object.");
                            }
                        }
                        else if (IsRequiredArraySection(name))
                        {
                            seenProperties.Add(name);
                            if (property.Value.ValueKind != JsonValueKind.Array)
                            {
                                return Fail(result, GlobalConfigCode.InvalidFormat,
                                    "Global config snapshot " + name
                                    + " must be an array.");
                            }
                        }
                        else
                        {
                            result.Warnings.Add(new SnapshotWarning
                            {
                                Code = GlobalConfigCode.UnknownSection,
                                Kind = "snapshot",
                                DefName = name,
                                Message = "Unknown global config section '" + name
                                    + "' was ignored."
                            });
                        }
                    }

                    if (!seenProperties.Contains("format") || format == null)
                    {
                        return Fail(result, GlobalConfigCode.MissingSection,
                            "Global config snapshot is missing the format tag.");
                    }
                    if (!string.Equals(format, GlobalConfigSnapshot.CurrentFormat,
                        StringComparison.Ordinal))
                    {
                        return Fail(result, GlobalConfigCode.InvalidFormat,
                            "Unsupported global config format '" + format + "'.");
                    }
                    if (!hasSchema)
                    {
                        return Fail(result, GlobalConfigCode.MissingSection,
                            "Global config snapshot is missing schemaVersion.");
                    }
                    if (schemaVersion > GlobalConfigSnapshot.CurrentSchemaVersion)
                    {
                        return Fail(result, GlobalConfigCode.FutureSchema,
                            "Global config schema version " + schemaVersion
                            + " is newer than the supported version "
                            + GlobalConfigSnapshot.CurrentSchemaVersion + ".");
                    }
                    if (schemaVersion <= 0
                        || schemaVersion < GlobalConfigSnapshot.CurrentSchemaVersion)
                    {
                        return Fail(result, GlobalConfigCode.UnsupportedSchema,
                            "Global config schema version " + schemaVersion
                            + " is not supported.");
                    }
                    foreach (string section in new[]
                    {
                        "settings", "profiles", "equipmentSets", "schedulePresets",
                        "focusPresets", "workPresets"
                    })
                    {
                        if (!seenProperties.Contains(section))
                        {
                            return Fail(result, GlobalConfigCode.MissingSection,
                                "Global config snapshot is missing required section '"
                                + section + "'.");
                        }
                    }
                }

                GlobalConfigSnapshot? snapshot =
                    JsonSerializer.Deserialize<GlobalConfigSnapshot>(json, JsonOptions);
                if (snapshot == null)
                {
                    return Fail(result, GlobalConfigCode.InvalidFormat,
                        "Global config snapshot has no content.");
                }
                string? validationError = ValidateSections(snapshot, out string errorCode);
                if (validationError != null)
                {
                    return Fail(result, errorCode, validationError);
                }
                GlobalConfigSnapshotRules.Normalize(snapshot);
                result.Warnings.AddRange(
                    GlobalConfigSnapshotRules.CollectWarnings(snapshot, context));
                if (snapshot.Profiles != null
                    && !ProfilesContain(snapshot.Profiles, snapshot.Profiles.ActiveProfile))
                {
                    result.Warnings.Add(new SnapshotWarning
                    {
                        Code = GlobalConfigCode.MissingActiveProfile,
                        Kind = "profiles",
                        DefName = snapshot.Profiles.ActiveProfile,
                        Message = "Active profile '" + snapshot.Profiles.ActiveProfile
                            + "' is not present in the imported profiles."
                    });
                }
                result.Success = true;
                result.ErrorCode = GlobalConfigCode.None;
                result.Message = "";
                result.Snapshot = snapshot;
                return result;
            }
            catch (JsonException exception)
            {
                string message = "Could not parse the global config snapshot: "
                    + exception.Message;
                if (logDiagnostics)
                {
                    warning?.Invoke("[Abysmal Ordered Work] " + message);
                }
                return Fail(result, GlobalConfigCode.InvalidFormat, message);
            }
            catch (Exception exception)
            {
                string message = "Could not validate the global config snapshot: "
                    + exception.Message;
                if (logDiagnostics)
                {
                    warning?.Invoke("[Abysmal Ordered Work] " + message);
                }
                return Fail(result, GlobalConfigCode.Unreadable, message);
            }
        }

        /// <summary>
        /// Strictly deletes a named snapshot slot after confirmation. The file is
        /// validated first (invalid/unreadable files abort with zero mutation) and
        /// a recoverable copy of the exact original file is written under the fixed
        /// backups folder before deletion; backup failure aborts without deleting.
        /// </summary>
        public GlobalConfigDeleteResult Delete(string? name, bool confirmDelete)
        {
            GlobalConfigDeleteResult result = new GlobalConfigDeleteResult();
            SaveNameValidation validation = GlobalConfigNameRules.Validate(name);
            if (!validation.IsValid)
            {
                return Fail(result, GlobalConfigCode.InvalidName,
                    "Global config snapshot name is not valid ("
                    + validation.Reason + ").");
            }
            string? path = PathForName(validation.NormalizedName);
            if (path == null)
            {
                return Fail(result, GlobalConfigCode.Unreadable,
                    "The fixed global config snapshots folder is not available.");
            }
            result.Path = path;
            if (!File.Exists(path))
            {
                return Fail(result, GlobalConfigCode.MissingFile,
                    "Global config snapshot was not found: " + path);
            }
            if (!confirmDelete)
            {
                return Fail(result, GlobalConfigCode.ConfirmationRequired,
                    "Deleting the global config snapshot requires confirmation.");
            }
            GlobalConfigReadResult read = ReadPath(path, null, logDiagnostics: true);
            if (!read.Success || read.Snapshot == null)
            {
                return Fail(result, read.ErrorCode, read.Message);
            }
            if (!TryWriteDeleteBackup(path, validation.NormalizedName,
                out string backupPath, out string backupError))
            {
                result.BackupPath = backupPath;
                return Fail(result, GlobalConfigCode.BackupFailed, backupError);
            }
            result.BackupPath = backupPath;
            try
            {
                File.Delete(path);
                result.Success = true;
                result.ErrorCode = GlobalConfigCode.None;
                result.Message = "";
                return result;
            }
            catch (Exception exception)
            {
                string message = "Could not delete the global config snapshot: "
                    + exception.Message;
                error?.Invoke("[Abysmal Ordered Work] " + message);
                return Fail(result, GlobalConfigCode.DeleteFailed, message);
            }
        }

        public GlobalConfigImportResult Import(GlobalConfigImportOptions? options)
        {
            return Import(GlobalConfigNameRules.DefaultName, options);
        }

        public GlobalConfigImportResult Import(string? name, GlobalConfigImportOptions? options)
        {
            GlobalConfigImportResult result = new GlobalConfigImportResult();
            if (options == null)
            {
                return Fail(result, GlobalConfigCode.InvalidSection,
                    "No global config import options were provided.");
            }
            SaveNameValidation validation = GlobalConfigNameRules.Validate(name);
            if (!validation.IsValid)
            {
                return Fail(result, GlobalConfigCode.InvalidName,
                    "Global config snapshot name is not valid ("
                    + validation.Reason + ").");
            }
            string? path = PathForName(validation.NormalizedName);
            if (path == null)
            {
                return Fail(result, GlobalConfigCode.Unreadable,
                    "The fixed global config snapshots folder is not available.");
            }
            result.Path = path;
            GlobalConfigReadResult read = Read(validation.NormalizedName, options.Context);
            result.Warnings.AddRange(read.Warnings);
            if (!read.Success || read.Snapshot == null)
            {
                return Fail(result, read.ErrorCode, read.Message);
            }
            if (!options.ConfirmImport)
            {
                return Fail(result, GlobalConfigCode.ConfirmationRequired,
                    "Importing the global config snapshot requires confirmation.");
            }

            GlobalConfigSnapshot incoming = read.Snapshot;
            GlobalConfigSnapshot current =
                GlobalConfigSnapshotRules.CloneNormalized(options.CurrentSnapshot);
            DateTime now = NowUtc();
            if (!TryWriteBackup(current, now, out string backupPath,
                out string backupError))
            {
                result.BackupPath = backupPath;
                return Fail(result, GlobalConfigCode.BackupFailed, backupError);
            }
            result.BackupPath = backupPath;

            if (!ApplySnapshot(incoming, options, out string failedSection,
                out string applyError))
            {
                bool rolledBack = ApplySnapshot(current, options,
                    out string rollbackSection, out string rollbackError);
                string message = "Could not apply the global config snapshot ("
                    + failedSection + "): " + applyError;
                message += rolledBack
                    ? " The previous global config was restored."
                    : " Rollback also failed (" + rollbackSection + "): "
                        + rollbackError;
                return Fail(result, GlobalConfigCode.ImportFailed, message);
            }

            result.Success = true;
            result.ErrorCode = GlobalConfigCode.None;
            result.Message = "";
            result.ProfileCount = incoming.Profiles?.Profiles?.Count ?? 0;
            result.EquipmentSetCount = incoming.EquipmentSets?.Count ?? 0;
            result.SchedulePresetCount = incoming.SchedulePresets?.Count ?? 0;
            result.FocusPresetCount = incoming.FocusPresets?.Count ?? 0;
            result.WorkPresetCount = incoming.WorkPresets?.Count ?? 0;
            return result;
        }

        private static bool ApplySnapshot(GlobalConfigSnapshot snapshot,
            GlobalConfigImportOptions options, out string failedSection,
            out string failure)
        {
            failedSection = "";
            failure = "";
            try
            {
                if (options.ApplySettings != null)
                {
                    failedSection = "settings";
                    if (!options.ApplySettings(snapshot.Settings
                        ?? new GlobalConfigSettingsData()))
                    {
                        failure = "The settings section was rejected.";
                        return false;
                    }
                }
                if (options.ApplyProfiles != null)
                {
                    failedSection = "profiles";
                    if (!options.ApplyProfiles(snapshot.Profiles
                        ?? new GlobalConfigProfilesData()))
                    {
                        failure = "The profiles section was rejected.";
                        return false;
                    }
                }
                if (options.ApplyEquipmentSets != null)
                {
                    failedSection = "equipmentSets";
                    if (!options.ApplyEquipmentSets(snapshot.EquipmentSets
                        ?? new List<EquipmentSet>()))
                    {
                        failure = "The equipment set library was rejected.";
                        return false;
                    }
                }
                if (options.ApplySchedulePresets != null)
                {
                    failedSection = "schedulePresets";
                    if (!options.ApplySchedulePresets(snapshot.SchedulePresets
                        ?? new List<SchedulePresetData>()))
                    {
                        failure = "The global schedule library was rejected.";
                        return false;
                    }
                }
                if (options.ApplyFocusPresets != null)
                {
                    failedSection = "focusPresets";
                    if (!options.ApplyFocusPresets(snapshot.FocusPresets
                        ?? new List<FocusPresetData>()))
                    {
                        failure = "The global focus library was rejected.";
                        return false;
                    }
                }
                if (options.ApplyWorkPresets != null)
                {
                    failedSection = "workPresets";
                    if (!options.ApplyWorkPresets(snapshot.WorkPresets
                        ?? new List<WorkPresetData>()))
                    {
                        failure = "The global work preset library was rejected.";
                        return false;
                    }
                }
                failedSection = "";
                return true;
            }
            catch (Exception exception)
            {
                failure = exception.Message;
                return false;
            }
        }

        private bool TryWriteBackup(GlobalConfigSnapshot current, DateTime utcNow,
            out string backupPath, out string failure)
        {
            backupPath = "";
            failure = "";
            try
            {
                DateTime utc = utcNow.ToUniversalTime();
                string stamp = utc.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
                string fileName = "global-config-" + stamp + ".owconfig.json";
                backupPath = Path.Combine(backupsDirectory, fileName);
                int suffix = 2;
                while (File.Exists(backupPath))
                {
                    backupPath = Path.Combine(backupsDirectory,
                        "global-config-" + stamp + "-" + suffix + ".owconfig.json");
                    suffix++;
                }
                GlobalConfigSnapshot backup =
                    GlobalConfigSnapshotRules.CloneNormalized(current);
                backup.ExportedUtc = utc.ToString("o", CultureInfo.InvariantCulture);
                Directory.CreateDirectory(backupsDirectory);
                string json = JsonSerializer.Serialize(backup, JsonOptions);
                string temp = backupPath + ".tmp";
                File.WriteAllText(temp, json);
                File.Move(temp, backupPath);
                return true;
            }
            catch (Exception exception)
            {
                failure = "Could not write the pre-import backup: "
                    + exception.Message;
                return false;
            }
        }

        private bool TryWriteDeleteBackup(string sourcePath, string normalizedName,
            out string backupPath, out string failure)
        {
            backupPath = "";
            failure = "";
            try
            {
                DateTime utc = NowUtc().ToUniversalTime();
                string stamp = utc.ToString("yyyyMMddHHmmssfff",
                    CultureInfo.InvariantCulture);
                string baseName = "global-config-deleted-" + normalizedName + "-"
                    + stamp;
                backupPath = Path.Combine(backupsDirectory,
                    baseName + ".owconfig.json");
                int suffix = 2;
                while (File.Exists(backupPath))
                {
                    backupPath = Path.Combine(backupsDirectory,
                        baseName + "-" + suffix + ".owconfig.json");
                    suffix++;
                }
                Directory.CreateDirectory(backupsDirectory);
                byte[] content = File.ReadAllBytes(sourcePath);
                string temp = backupPath + ".tmp";
                File.WriteAllBytes(temp, content);
                File.Move(temp, backupPath);
                return true;
            }
            catch (Exception exception)
            {
                failure = "Could not write the pre-delete backup: "
                    + exception.Message;
                return false;
            }
        }

        private static string? ValidateSections(GlobalConfigSnapshot snapshot,
            out string errorCode)
        {
            errorCode = GlobalConfigCode.None;
            if (snapshot.Settings == null)
            {
                errorCode = GlobalConfigCode.InvalidSection;
                return "Global config snapshot settings section is empty.";
            }
            if (snapshot.Profiles == null || snapshot.Profiles.Profiles == null)
            {
                errorCode = GlobalConfigCode.InvalidSection;
                return "Global config snapshot profiles section is empty.";
            }
            if (snapshot.Profiles.Profiles.Count == 0)
            {
                errorCode = GlobalConfigCode.InvalidSection;
                return "Global config snapshot profiles section has no profiles.";
            }
            foreach (GlobalConfigProfileData? profile in snapshot.Profiles.Profiles)
            {
                if (profile == null)
                {
                    errorCode = GlobalConfigCode.InvalidSection;
                    return "Global config snapshot has an empty profile entry.";
                }
                if (profile.SchemaVersion > GlobalConfigProfileData.CurrentSchemaVersion)
                {
                    errorCode = GlobalConfigCode.FutureSchema;
                    return "Profile schema version " + profile.SchemaVersion
                        + " is newer than the supported version "
                        + GlobalConfigProfileData.CurrentSchemaVersion + ".";
                }
                if (profile.SchemaVersion < GlobalConfigProfileData.CurrentSchemaVersion)
                {
                    errorCode = GlobalConfigCode.UnsupportedSchema;
                    return "Profile schema version " + profile.SchemaVersion
                        + " is not supported; expected "
                        + GlobalConfigProfileData.CurrentSchemaVersion + ".";
                }
            }
            if (snapshot.EquipmentSets == null)
            {
                errorCode = GlobalConfigCode.InvalidSection;
                return "Global config snapshot equipmentSets section is missing.";
            }
            foreach (EquipmentSet? set in snapshot.EquipmentSets)
            {
                if (set == null)
                {
                    errorCode = GlobalConfigCode.InvalidSection;
                    return "Global config snapshot has an empty equipment set entry.";
                }
                if (set.SchemaVersion > EquipmentSet.CurrentSchemaVersion)
                {
                    errorCode = GlobalConfigCode.FutureSchema;
                    return "Equipment set schema version " + set.SchemaVersion
                        + " is newer than the supported version "
                        + EquipmentSet.CurrentSchemaVersion + ".";
                }
                if (set.SchemaVersion < EquipmentSet.CurrentSchemaVersion)
                {
                    errorCode = GlobalConfigCode.UnsupportedSchema;
                    return "Equipment set schema version " + set.SchemaVersion
                        + " is not supported; expected "
                        + EquipmentSet.CurrentSchemaVersion + ".";
                }
            }
            if (snapshot.SchedulePresets == null)
            {
                errorCode = GlobalConfigCode.InvalidSection;
                return "Global config snapshot schedulePresets section is missing.";
            }
            foreach (SchedulePresetData? preset in snapshot.SchedulePresets)
            {
                if (preset == null)
                {
                    errorCode = GlobalConfigCode.InvalidSection;
                    return "Global config snapshot has an empty schedule preset entry.";
                }
                if (preset.SchemaVersion > SchedulePresetData.CurrentSchemaVersion)
                {
                    errorCode = GlobalConfigCode.FutureSchema;
                    return "Schedule preset schema version " + preset.SchemaVersion
                        + " is newer than the supported version "
                        + SchedulePresetData.CurrentSchemaVersion + ".";
                }
                if (preset.SchemaVersion < 1)
                {
                    errorCode = GlobalConfigCode.UnsupportedSchema;
                    return "Schedule preset schema version " + preset.SchemaVersion
                        + " is not supported.";
                }
            }
            if (snapshot.FocusPresets == null)
            {
                errorCode = GlobalConfigCode.InvalidSection;
                return "Global config snapshot focusPresets section is missing.";
            }
            foreach (FocusPresetData? preset in snapshot.FocusPresets)
            {
                if (preset == null)
                {
                    errorCode = GlobalConfigCode.InvalidSection;
                    return "Global config snapshot has an empty focus preset entry.";
                }
                if (preset.SchemaVersion > FocusPresetData.CurrentSchemaVersion)
                {
                    errorCode = GlobalConfigCode.FutureSchema;
                    return "Focus preset schema version " + preset.SchemaVersion
                        + " is newer than the supported version "
                        + FocusPresetData.CurrentSchemaVersion + ".";
                }
                if (preset.SchemaVersion < 1)
                {
                    errorCode = GlobalConfigCode.UnsupportedSchema;
                    return "Focus preset schema version " + preset.SchemaVersion
                        + " is not supported.";
                }
            }
            if (snapshot.WorkPresets == null)
            {
                errorCode = GlobalConfigCode.InvalidSection;
                return "Global config snapshot workPresets section is missing.";
            }
            HashSet<string> workNames = new HashSet<string>(StringComparer.Ordinal);
            foreach (WorkPresetData? preset in snapshot.WorkPresets)
            {
                if (preset == null)
                {
                    errorCode = GlobalConfigCode.InvalidSection;
                    return "Global config snapshot has an empty work preset entry.";
                }
                if (preset.SchemaVersion > WorkPresetData.CurrentSchemaVersion)
                {
                    errorCode = GlobalConfigCode.FutureSchema;
                    return "Work preset schema version " + preset.SchemaVersion
                        + " is newer than the supported version "
                        + WorkPresetData.CurrentSchemaVersion + ".";
                }
                if (preset.SchemaVersion < 1)
                {
                    errorCode = GlobalConfigCode.UnsupportedSchema;
                    return "Work preset schema version " + preset.SchemaVersion
                        + " is not supported.";
                }
                string name = (preset.Name ?? "").Trim();
                if (name.Length == 0)
                {
                    errorCode = GlobalConfigCode.InvalidSection;
                    return "Global config snapshot has a work preset without a name.";
                }
                if (!workNames.Add(name))
                {
                    errorCode = GlobalConfigCode.InvalidSection;
                    return "Global config snapshot has a duplicate work preset name '"
                        + name + "'.";
                }
            }
            return null;
        }

        private static bool IsRequiredArraySection(string name)
        {
            return string.Equals(name, "equipmentSets", StringComparison.OrdinalIgnoreCase)
                || string.Equals(name, "schedulePresets", StringComparison.OrdinalIgnoreCase)
                || string.Equals(name, "focusPresets", StringComparison.OrdinalIgnoreCase)
                || string.Equals(name, "workPresets", StringComparison.OrdinalIgnoreCase);
        }

        private static bool ProfilesContain(GlobalConfigProfilesData profiles,
            string activeProfile)
        {
            foreach (GlobalConfigProfileData profile in profiles.Profiles)
            {
                if (string.Equals(profile.Profile, activeProfile,
                    StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        private DateTime NowUtc()
        {
            DateTime now = utcNow != null ? utcNow() : DateTime.UtcNow;
            return now.Kind == DateTimeKind.Utc ? now : now.ToUniversalTime();
        }

        private static T Fail<T>(T result, string code, string message)
            where T : GlobalConfigTransferResult
        {
            result.Success = false;
            result.ErrorCode = code;
            result.Message = message;
            return result;
        }
    }
}
