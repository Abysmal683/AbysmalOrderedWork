using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Json;

namespace OrderedWork.Core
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
    /// Full global config perfect-copy export/import over one fixed JSON file
    /// and the fixed backups folder. No RimWorld references and no static
    /// caches; the adapter supplies settings/profile/library wiring.
    /// </summary>
    public sealed class GlobalConfigSnapshotService
    {
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true
        };

        private readonly string snapshotPath;
        private readonly string backupsDirectory;
        private readonly Action<string>? warning;
        private readonly Action<string>? error;
        private readonly Func<DateTime>? utcNow;

        public GlobalConfigSnapshotService(
            string snapshotPath,
            string backupsDirectory,
            Action<string>? warning = null,
            Action<string>? error = null,
            Func<DateTime>? utcNow = null)
        {
            this.snapshotPath = snapshotPath ?? "";
            this.backupsDirectory = backupsDirectory ?? "";
            this.warning = warning;
            this.error = error;
            this.utcNow = utcNow;
        }

        public string SnapshotPath
        {
            get { return snapshotPath; }
        }

        public string BackupsDirectoryPath
        {
            get { return backupsDirectory; }
        }

        public GlobalConfigExportResult Export(GlobalConfigSnapshot? snapshot,
            bool confirmOverwrite = true)
        {
            GlobalConfigExportResult result = new GlobalConfigExportResult
            {
                Path = snapshotPath
            };
            if (snapshot == null)
            {
                return Fail(result, GlobalConfigCode.InvalidSection,
                    "No global config snapshot was provided to export.");
            }
            if (snapshotPath.Length == 0)
            {
                return Fail(result, GlobalConfigCode.ExportFailed,
                    "The fixed global config snapshot path is not available.");
            }
            bool exists = File.Exists(snapshotPath);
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
                string? directory = System.IO.Path.GetDirectoryName(snapshotPath);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }
                if (exists)
                {
                    File.Copy(snapshotPath, snapshotPath + ".bak", true);
                }
                string json = JsonSerializer.Serialize(normalized, JsonOptions);
                string temp = snapshotPath + ".tmp";
                File.WriteAllText(temp, json);
                if (exists)
                {
                    File.Replace(temp, snapshotPath, null);
                }
                else
                {
                    File.Move(temp, snapshotPath);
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
                error?.Invoke("[Ordered Work] " + message);
                return Fail(result, GlobalConfigCode.ExportFailed, message);
            }
        }

        public GlobalConfigReadResult Read(GlobalConfigValidationContext? context = null)
        {
            GlobalConfigReadResult result = new GlobalConfigReadResult
            {
                Path = snapshotPath
            };
            if (snapshotPath.Length == 0 || !File.Exists(snapshotPath))
            {
                return Fail(result, GlobalConfigCode.MissingFile,
                    "Global config snapshot was not found: " + snapshotPath);
            }
            string json;
            try
            {
                json = File.ReadAllText(snapshotPath);
            }
            catch (Exception exception)
            {
                string message = "Could not read the global config snapshot: "
                    + exception.Message;
                warning?.Invoke("[Ordered Work] " + message);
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
                warning?.Invoke("[Ordered Work] " + message);
                return Fail(result, GlobalConfigCode.InvalidFormat, message);
            }
            catch (Exception exception)
            {
                string message = "Could not validate the global config snapshot: "
                    + exception.Message;
                warning?.Invoke("[Ordered Work] " + message);
                return Fail(result, GlobalConfigCode.Unreadable, message);
            }
        }

        public GlobalConfigImportResult Import(GlobalConfigImportOptions? options)
        {
            GlobalConfigImportResult result = new GlobalConfigImportResult
            {
                Path = snapshotPath
            };
            if (options == null)
            {
                return Fail(result, GlobalConfigCode.InvalidSection,
                    "No global config import options were provided.");
            }
            GlobalConfigReadResult read = Read(options.Context);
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
