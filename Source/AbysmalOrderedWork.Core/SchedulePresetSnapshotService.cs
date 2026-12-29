using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Abysmal.Framework.Core;

namespace AbysmalOrderedWork.Core
{
    /// <summary>
    /// Backup envelope for scheduler presets, matching the shared
    /// <c>abysmalorderedwork.snapshot</c> envelope shape with kind
    /// <c>schedulePreset</c> (schema 2).
    /// </summary>
    public sealed class ScheduleSnapshotEnvelope
    {
        [JsonPropertyName("format")]
        public string Format { get; set; } = SnapshotEnvelope.CurrentFormat;

        [JsonPropertyName("schemaVersion")]
        public int SchemaVersion { get; set; } = SnapshotEnvelope.CurrentSchemaVersion;

        [JsonPropertyName("exportedUtc")]
        public string ExportedUtc { get; set; } = "";

        [JsonPropertyName("source")]
        public SnapshotSource? Source { get; set; }

        [JsonPropertyName("objects")]
        public List<ScheduleSnapshotObject> Objects { get; set; } =
            new List<ScheduleSnapshotObject>();
    }

    public sealed class ScheduleSnapshotObject
    {
        public const string SchedulePresetKind = "schedulePreset";

        [JsonPropertyName("kind")]
        public string Kind { get; set; } = SchedulePresetKind;

        [JsonPropertyName("schemaVersion")]
        public int SchemaVersion { get; set; } = SchedulePresetData.CurrentSchemaVersion;

        [JsonPropertyName("data")]
        public SchedulePresetData? Data { get; set; }
    }

    public abstract class SchedulePresetTransferResult
    {
        public bool Success { get; set; }
        public string ErrorCode { get; set; } = SnapshotTransferCode.None;
        public string Message { get; set; } = "";
        public SaveNameError NameError { get; set; } = SaveNameError.None;
        public List<SnapshotWarning> Warnings { get; set; } = new List<SnapshotWarning>();
        public string BackupPath { get; set; } = "";
    }

    public sealed class ExportSchedulePresetResult : SchedulePresetTransferResult
    {
        public SchedulePresetData? Preset { get; set; }
        public string GlobalId { get; set; } = "";
        public string GlobalName { get; set; } = "";
        public string Path { get; set; } = "";
        public bool ReplacedExisting { get; set; }
        public string ConflictId { get; set; } = "";
        public string ConflictName { get; set; } = "";
    }

    public sealed class ImportSchedulePresetResult : SchedulePresetTransferResult
    {
        public SchedulePresetData? LocalPreset { get; set; }
        public string GlobalId { get; set; } = "";
        public string GlobalName { get; set; } = "";
    }

    public sealed class ReplaceSchedulePresetResult : SchedulePresetTransferResult
    {
        public SchedulePresetData? LocalPreset { get; set; }
        public string TargetId { get; set; } = "";
        public string TargetName { get; set; } = "";
        public string GlobalId { get; set; } = "";
        public string GlobalName { get; set; } = "";
    }

    public sealed class ScheduleGlobalLibraryListResult
    {
        public bool Success { get; set; } = true;
        public string ErrorCode { get; set; } = SnapshotTransferCode.None;
        public string Message { get; set; } = "";
        public List<SchedulePresetData> Presets { get; set; } =
            new List<SchedulePresetData>();
        public List<GlobalLibraryDiagnostic> Diagnostics { get; set; } =
            new List<GlobalLibraryDiagnostic>();
    }

    /// <summary>
    /// Scheduler version of the snapshot export/import/replace service over the
    /// explicit fixed global scheduler library folder and backups folder. No
    /// RimWorld references, no static caches and no hidden configuration: the
    /// adapter supplies paths, missing-def awareness and cache invalidation.
    /// </summary>
    public sealed class SchedulePresetSnapshotService
    {
        private static readonly JsonSerializerOptions BackupJsonOptions =
            new JsonSerializerOptions
            {
                WriteIndented = true,
                PropertyNameCaseInsensitive = true
            };

        private readonly string libraryDirectory;
        private readonly string backupsDirectory;
        private readonly Action<string>? warning;
        private readonly Func<SchedulePresetData, bool>? saveGlobal;
        private readonly Func<string, bool>? deleteGlobal;
        private readonly SchedulePresetJsonStore libraryStore;

        public SchedulePresetSnapshotService(
            string libraryDirectory,
            string backupsDirectory,
            Action<string>? warning = null,
            Action<string>? error = null,
            Func<SchedulePresetData, bool>? saveGlobal = null,
            Func<string, bool>? deleteGlobal = null)
        {
            this.libraryDirectory = libraryDirectory ?? "";
            this.backupsDirectory = backupsDirectory ?? "";
            this.warning = warning;
            this.saveGlobal = saveGlobal;
            this.deleteGlobal = deleteGlobal;
            libraryStore = new SchedulePresetJsonStore(this.libraryDirectory, warning, error);
        }

        public string LibraryDirectoryPath
        {
            get { return libraryDirectory; }
        }

        public string BackupsDirectoryPath
        {
            get { return backupsDirectory; }
        }

        public ScheduleGlobalLibraryListResult ListGlobalLibrary()
        {
            return ScanLibrary(emitDiagnostics: true);
        }

        public bool TryLoadGlobalPreset(string? globalId, out SchedulePresetData? preset,
            out string errorCode, out string errorMessage)
        {
            return TryLoadGlobalById(globalId, out preset, out errorCode, out errorMessage);
        }

        /// <summary>
        /// Creates a new global scheduler preset with a fresh id. Scans the whole
        /// fixed global library strictly first, so malformed or unreadable records
        /// abort before any write; trims and validates the exact name via
        /// <see cref="SaveNameRules"/>, rejects duplicate trimmed names and keeps
        /// unknown TimeAssignmentDef defNames with warnings.
        /// </summary>
        public ExportSchedulePresetResult CreateGlobalPreset(
            SchedulePresetData? source,
            string? requestedName = null,
            Func<string, bool>? isDefKnown = null)
        {
            ExportSchedulePresetResult result = new ExportSchedulePresetResult();
            if (source == null)
            {
                return Fail(result, SnapshotTransferCode.InvalidSource,
                    "No schedule preset was provided to export.");
            }
            string rawName = requestedName == null ? source.Name ?? "" : requestedName;
            SaveNameValidation validation = SaveNameRules.Validate(rawName);
            if (!validation.IsValid)
            {
                return FailName(result, validation);
            }
            ScheduleGlobalLibraryListResult scan = ScanLibrary(emitDiagnostics: false);
            if (!scan.Success)
            {
                return Fail(result, scan.ErrorCode, scan.Message);
            }
            if (scan.Diagnostics.Count > 0)
            {
                return Fail(result, SnapshotTransferCode.GlobalInvalid,
                    "Global schedule library contains an unreadable or malformed record: "
                    + scan.Diagnostics[0].Message);
            }
            SchedulePresetData? existingByName = scan.Presets.FirstOrDefault(preset =>
                string.Equals((preset.Name ?? "").Trim(), validation.NormalizedName,
                    StringComparison.Ordinal));
            if (existingByName != null)
            {
                result.ConflictId = existingByName.Id;
                result.ConflictName = existingByName.Name;
                return Fail(result, SnapshotTransferCode.NameConflict,
                    "A global schedule preset named '" + existingByName.Name
                    + "' already exists.");
            }
            HashSet<string> existingIds = new HashSet<string>(
                scan.Presets.Select(preset => preset.Id ?? ""), StringComparer.Ordinal);
            string freshId = Guid.NewGuid().ToString("N");
            while (existingIds.Contains(freshId))
            {
                freshId = Guid.NewGuid().ToString("N");
            }
            SchedulePresetData copy = source.Clone();
            copy.Id = freshId;
            copy.Name = validation.NormalizedName;
            copy.SchemaVersion = SchedulePresetData.CurrentSchemaVersion;
            copy.Normalize();
            result.Warnings.AddRange(CollectMissingDefWarnings(copy, isDefKnown));
            return SaveGlobalRecord(result, copy, replaced: false);
        }

        /// <summary>
        /// Updates an existing global scheduler preset's content and name while
        /// preserving its id. Strictly scans the library first to abort malformed
        /// libraries and reject name conflicts against every other record.
        /// </summary>
        public ExportSchedulePresetResult UpdateGlobalPreset(
            string? targetGlobalId,
            SchedulePresetData? source,
            string? requestedName = null,
            Func<string, bool>? isDefKnown = null)
        {
            ExportSchedulePresetResult result = new ExportSchedulePresetResult();
            if (source == null)
            {
                return Fail(result, SnapshotTransferCode.InvalidSource,
                    "No schedule preset was provided to export.");
            }
            if (!TryLoadGlobalById(targetGlobalId, out SchedulePresetData? target,
                out string targetCode, out string targetMessage))
            {
                return Fail(result, targetCode, targetMessage);
            }
            string rawName = requestedName == null ? source.Name ?? "" : requestedName;
            SaveNameValidation validation = SaveNameRules.Validate(rawName);
            if (!validation.IsValid)
            {
                return FailName(result, validation);
            }
            ScheduleGlobalLibraryListResult scan = ScanLibrary(emitDiagnostics: false);
            if (!scan.Success)
            {
                return Fail(result, scan.ErrorCode, scan.Message);
            }
            if (scan.Diagnostics.Count > 0)
            {
                return Fail(result, SnapshotTransferCode.GlobalInvalid,
                    "Global schedule library contains an unreadable or malformed record: "
                    + scan.Diagnostics[0].Message);
            }
            string targetId = target!.Id ?? "";
            string newName = validation.NormalizedName;
            SchedulePresetData? conflict = scan.Presets.FirstOrDefault(preset =>
                !string.Equals(preset.Id ?? "", targetId, StringComparison.Ordinal)
                && string.Equals((preset.Name ?? "").Trim(), newName,
                    StringComparison.Ordinal));
            if (conflict != null)
            {
                result.ConflictId = conflict.Id;
                result.ConflictName = conflict.Name;
                return Fail(result, SnapshotTransferCode.NameConflict,
                    "A global schedule preset named '" + conflict.Name
                    + "' already exists.");
            }
            SchedulePresetData copy = source.Clone();
            copy.Id = targetId;
            copy.Name = newName;
            copy.SchemaVersion = SchedulePresetData.CurrentSchemaVersion;
            copy.Normalize();
            result.Warnings.AddRange(CollectMissingDefWarnings(copy, isDefKnown));
            return SaveGlobalRecord(result, copy, replaced: true);
        }

        /// <summary>Deletes one strict-validated global scheduler preset only.</summary>
        public bool DeleteGlobalPreset(string? globalId, out string errorCode,
            out string errorMessage)
        {
            errorCode = SnapshotTransferCode.None;
            errorMessage = "";
            if (!TryLoadGlobalById(globalId, out SchedulePresetData? existing,
                out errorCode, out errorMessage))
            {
                return false;
            }
            string targetId = existing!.Id ?? "";
            bool deleted = deleteGlobal != null
                ? deleteGlobal(targetId)
                : libraryStore.Delete(targetId);
            if (!deleted)
            {
                errorCode = SnapshotTransferCode.DeleteFailed;
                errorMessage = "Could not delete global schedule preset '" + targetId + "'.";
                return false;
            }
            return true;
        }

        /// <summary>
        /// Replaces one global scheduler preset's content with another global
        /// preset while preserving the target's name and id. Requires explicit
        /// confirmation and strict loads of both records.
        /// </summary>
        public ReplaceSchedulePresetResult ReplaceGlobalPresetContent(
            string? targetGlobalId,
            string? sourceGlobalId,
            bool confirmReplace,
            Func<string, bool>? isDefKnown = null)
        {
            ReplaceSchedulePresetResult result = new ReplaceSchedulePresetResult
            {
                TargetId = (targetGlobalId ?? "").Trim()
            };
            if (!confirmReplace)
            {
                return Fail(result, SnapshotTransferCode.ConfirmationRequired,
                    "Replacing global schedule preset content requires confirmation.");
            }
            if (!TryLoadGlobalById(targetGlobalId, out SchedulePresetData? target,
                out string targetCode, out string targetMessage))
            {
                return Fail(result, targetCode, targetMessage);
            }
            result.TargetId = target!.Id ?? "";
            result.TargetName = target.Name ?? "";
            if (!TryLoadGlobalById(sourceGlobalId, out SchedulePresetData? source,
                out string sourceCode, out string sourceMessage))
            {
                return Fail(result, sourceCode, sourceMessage);
            }
            return ReplaceGlobalPresetContent(result, target, source, isDefKnown);
        }

        public ReplaceSchedulePresetResult ReplaceGlobalPresetContent(
            string? targetGlobalId,
            SchedulePresetData? source,
            bool confirmReplace,
            Func<string, bool>? isDefKnown = null)
        {
            ReplaceSchedulePresetResult result = new ReplaceSchedulePresetResult
            {
                TargetId = (targetGlobalId ?? "").Trim()
            };
            if (!confirmReplace)
            {
                return Fail(result, SnapshotTransferCode.ConfirmationRequired,
                    "Replacing global schedule preset content requires confirmation.");
            }
            if (!TryLoadGlobalById(targetGlobalId, out SchedulePresetData? target,
                out string targetCode, out string targetMessage))
            {
                return Fail(result, targetCode, targetMessage);
            }
            result.TargetId = target!.Id ?? "";
            result.TargetName = target.Name ?? "";
            return ReplaceGlobalPresetContent(result, target, source, isDefKnown);
        }

        private ReplaceSchedulePresetResult ReplaceGlobalPresetContent(
            ReplaceSchedulePresetResult result,
            SchedulePresetData target,
            SchedulePresetData? source,
            Func<string, bool>? isDefKnown)
        {
            if (source == null)
            {
                return Fail(result, SnapshotTransferCode.InvalidSource,
                    "No global schedule preset was provided to replace from.");
            }
            result.GlobalId = source.Id ?? "";
            result.GlobalName = source.Name ?? "";
            SchedulePresetData content = source.Clone();
            content.SchemaVersion = SchedulePresetData.CurrentSchemaVersion;
            content.Normalize();
            result.Warnings.AddRange(CollectMissingDefWarnings(content, isDefKnown));
            content.Id = target.Id ?? "";
            content.Name = target.Name ?? "";
            content.Normalize();
            bool saved = saveGlobal != null ? saveGlobal(content) : libraryStore.Save(content);
            if (!saved)
            {
                return Fail(result, SnapshotTransferCode.ReplaceFailed,
                    "Could not save the replaced global schedule preset content.");
            }
            result.Success = true;
            result.ErrorCode = SnapshotTransferCode.None;
            result.Message = "";
            return result;
        }

        public ExportSchedulePresetResult ExportPresetToGlobal(
            SchedulePresetData? source,
            string? requestedName = null,
            string? replaceGlobalId = null,
            Func<string, bool>? isDefKnown = null)
        {
            ExportSchedulePresetResult result = new ExportSchedulePresetResult();
            if (source == null)
            {
                return Fail(result, SnapshotTransferCode.InvalidSource,
                    "No schedule preset was provided to export.");
            }
            string rawName = requestedName == null ? source.Name ?? "" : requestedName;
            SaveNameValidation validation = SaveNameRules.Validate(rawName);
            if (!validation.IsValid)
            {
                return FailName(result, validation);
            }

            SchedulePresetData copy = source.Clone();
            copy.Name = validation.NormalizedName;
            copy.SchemaVersion = SchedulePresetData.CurrentSchemaVersion;
            copy.Normalize();
            result.Warnings.AddRange(CollectMissingDefWarnings(copy, isDefKnown));

            if (!string.IsNullOrWhiteSpace(replaceGlobalId))
            {
                string targetId = replaceGlobalId!.Trim();
                if (!TryLoadGlobalById(targetId, out SchedulePresetData? existing,
                    out string code, out string message))
                {
                    return Fail(result, code, message);
                }
                copy.Id = existing!.Id ?? "";
                copy.Name = existing.Name ?? "";
                return SaveGlobalRecord(result, copy, replaced: true);
            }

            ScheduleGlobalLibraryListResult scan = ScanLibrary(emitDiagnostics: false);
            if (!scan.Success)
            {
                return Fail(result, scan.ErrorCode, scan.Message);
            }
            if (scan.Diagnostics.Count > 0)
            {
                return Fail(result, SnapshotTransferCode.GlobalInvalid,
                    "Global schedule library contains an unreadable or malformed record: "
                    + scan.Diagnostics[0].Message);
            }
            SchedulePresetData? existingById = scan.Presets.FirstOrDefault(preset =>
                string.Equals(preset.Id, copy.Id, StringComparison.Ordinal));
            SchedulePresetData? existingByName = scan.Presets.FirstOrDefault(preset =>
                string.Equals((preset.Name ?? "").Trim(), copy.Name, StringComparison.Ordinal));
            if (existingById == null && existingByName != null)
            {
                result.ConflictId = existingByName.Id;
                result.ConflictName = existingByName.Name;
                return Fail(result, SnapshotTransferCode.NameConflict,
                    "A global schedule preset named '" + existingByName.Name
                    + "' already exists.");
            }
            if (existingById != null && existingByName != null
                && !string.Equals(existingById.Id, existingByName.Id, StringComparison.Ordinal))
            {
                result.ConflictId = existingByName.Id;
                result.ConflictName = existingByName.Name;
                return Fail(result, SnapshotTransferCode.NameConflict,
                    "A different global schedule preset named '" + existingByName.Name
                    + "' already exists.");
            }
            return SaveGlobalRecord(result, copy, replaced: existingById != null);
        }

        public ImportSchedulePresetResult ImportPresetFromGlobal(
            SaveScheduleConfig? localConfig,
            string? globalId,
            string? requestedName = null,
            Func<string, bool>? isDefKnown = null,
            Func<string>? guidFactory = null,
            Func<DateTime>? utcNow = null)
        {
            ImportSchedulePresetResult result = new ImportSchedulePresetResult
            {
                GlobalId = (globalId ?? "").Trim()
            };
            if (localConfig == null)
            {
                return Fail(result, SnapshotTransferCode.LocalUnavailable,
                    "No save-local schedule configuration is available.");
            }
            if (!TryLoadGlobalById(globalId, out SchedulePresetData? source,
                out string loadCode, out string loadMessage))
            {
                return Fail(result, loadCode, loadMessage);
            }
            result.GlobalId = source!.Id ?? "";
            result.GlobalName = source.Name ?? "";

            SchedulePresetData normalized = source.Clone();
            normalized.SchemaVersion = SchedulePresetData.CurrentSchemaVersion;
            normalized.Normalize();
            result.Warnings.AddRange(CollectMissingDefWarnings(normalized, isDefKnown));

            SaveScheduleConfigLocalStore localStore =
                new SaveScheduleConfigLocalStore(localConfig);
            List<SchedulePresetData> localPresets = localStore.LoadAll();
            HashSet<string> localNames = new HashSet<string>(
                localPresets
                    .Where(preset => !string.IsNullOrWhiteSpace(preset.Name))
                    .Select(preset => preset.Name.Trim()),
                StringComparer.OrdinalIgnoreCase);
            HashSet<string> localIds = new HashSet<string>(
                localPresets.Select(preset => preset.Id), StringComparer.Ordinal);

            bool hasExplicitName = !string.IsNullOrWhiteSpace(requestedName);
            string baseName;
            if (hasExplicitName)
            {
                SaveNameValidation explicitValidation = SaveNameRules.Validate(requestedName);
                if (!explicitValidation.IsValid)
                {
                    return FailName(result, explicitValidation);
                }
                baseName = explicitValidation.NormalizedName;
            }
            else
            {
                baseName = string.IsNullOrWhiteSpace(normalized.Name)
                    ? "Schedule preset"
                    : normalized.Name.Trim();
            }
            string finalName = hasExplicitName && !localNames.Contains(baseName)
                ? baseName
                : SchedulePresetNaming.ImportedCopyName(baseName, localNames);
            SaveNameValidation finalValidation = SaveNameRules.Validate(finalName);
            if (!finalValidation.IsValid)
            {
                return FailName(result, finalValidation);
            }
            finalName = finalValidation.NormalizedName;

            string generatedId = guidFactory != null
                ? guidFactory()
                : Guid.NewGuid().ToString("N");
            string freshId = NextFreshId(generatedId, localIds);
            SchedulePresetData copy = normalized.Clone();
            copy.Id = freshId;
            copy.Name = finalName;
            copy.SchemaVersion = SchedulePresetData.CurrentSchemaVersion;
            copy.Normalize();

            List<SchedulePresetData> beforePresets = localStore.LoadAll();
            DateTime now = utcNow != null ? utcNow() : DateTime.UtcNow;
            if (!TryWritePreImportBackup(beforePresets, now, out string backupPath,
                out string backupError))
            {
                result.BackupPath = backupPath;
                return Fail(result, SnapshotTransferCode.BackupFailed, backupError);
            }
            result.BackupPath = backupPath;

            try
            {
                if (!localStore.Save(copy))
                {
                    return Fail(result, SnapshotTransferCode.ImportFailed,
                        "Could not save the imported schedule preset to the save-local store.");
                }
                SchedulePresetData? stored = localStore.TryLoadById(freshId);
                result.Success = true;
                result.ErrorCode = SnapshotTransferCode.None;
                result.Message = "";
                result.LocalPreset = stored ?? copy.Clone();
                return result;
            }
            catch (Exception exception)
            {
                RestoreLocal(localConfig, beforePresets);
                return Fail(result, SnapshotTransferCode.ImportFailed,
                    "Could not apply the imported schedule preset: " + exception.Message);
            }
        }

        public ReplaceSchedulePresetResult ReplaceLocalPresetContent(
            SaveScheduleConfig? localConfig,
            string? targetLocalId,
            string? globalSourceId,
            bool confirmReplace,
            Func<string, bool>? isDefKnown = null,
            Func<DateTime>? utcNow = null)
        {
            ReplaceSchedulePresetResult result = new ReplaceSchedulePresetResult
            {
                TargetId = (targetLocalId ?? "").Trim()
            };
            if (!confirmReplace)
            {
                return Fail(result, SnapshotTransferCode.ConfirmationRequired,
                    "Replacing local schedule preset content requires confirmation.");
            }
            if (!TryLoadGlobalById(globalSourceId, out SchedulePresetData? source,
                out string loadCode, out string loadMessage))
            {
                return Fail(result, loadCode, loadMessage);
            }
            result.GlobalId = source!.Id ?? "";
            result.GlobalName = source.Name ?? "";
            return ReplaceLocalPresetContent(localConfig, targetLocalId, source,
                confirmReplace, isDefKnown, utcNow);
        }

        public ReplaceSchedulePresetResult ReplaceLocalPresetContent(
            SaveScheduleConfig? localConfig,
            string? targetLocalId,
            SchedulePresetData? globalSource,
            bool confirmReplace,
            Func<string, bool>? isDefKnown = null,
            Func<DateTime>? utcNow = null)
        {
            ReplaceSchedulePresetResult result = new ReplaceSchedulePresetResult
            {
                TargetId = (targetLocalId ?? "").Trim()
            };
            if (!confirmReplace)
            {
                return Fail(result, SnapshotTransferCode.ConfirmationRequired,
                    "Replacing local schedule preset content requires confirmation.");
            }
            if (localConfig == null)
            {
                return Fail(result, SnapshotTransferCode.LocalUnavailable,
                    "No save-local schedule configuration is available.");
            }
            if (globalSource == null)
            {
                return Fail(result, SnapshotTransferCode.InvalidSource,
                    "No global schedule preset was provided to replace from.");
            }
            result.GlobalId = globalSource.Id ?? "";
            result.GlobalName = globalSource.Name ?? "";

            SaveScheduleConfigLocalStore localStore =
                new SaveScheduleConfigLocalStore(localConfig);
            SchedulePresetData? target = localStore.TryLoadById(targetLocalId);
            if (target == null)
            {
                return Fail(result, SnapshotTransferCode.TargetNotFound,
                    "Local schedule preset '" + result.TargetId + "' was not found.");
            }
            result.TargetId = target.Id ?? "";
            result.TargetName = target.Name ?? "";

            SchedulePresetData content = globalSource.Clone();
            content.SchemaVersion = SchedulePresetData.CurrentSchemaVersion;
            content.Normalize();
            result.Warnings.AddRange(CollectMissingDefWarnings(content, isDefKnown));
            content.Id = target.Id ?? "";
            content.Name = target.Name ?? "";
            content.Normalize();

            List<SchedulePresetData> beforePresets = localStore.LoadAll();
            DateTime now = utcNow != null ? utcNow() : DateTime.UtcNow;
            if (!TryWritePreImportBackup(beforePresets, now, out string backupPath,
                out string backupError))
            {
                result.BackupPath = backupPath;
                return Fail(result, SnapshotTransferCode.BackupFailed, backupError);
            }
            result.BackupPath = backupPath;

            try
            {
                if (!localStore.Save(content))
                {
                    return Fail(result, SnapshotTransferCode.ReplaceFailed,
                        "Could not save the replaced local schedule preset content.");
                }
                SchedulePresetData? stored = localStore.TryLoadById(target.Id);
                result.Success = true;
                result.ErrorCode = SnapshotTransferCode.None;
                result.Message = "";
                result.LocalPreset = stored ?? content.Clone();
                return result;
            }
            catch (Exception exception)
            {
                RestoreLocal(localConfig, beforePresets);
                return Fail(result, SnapshotTransferCode.ReplaceFailed,
                    "Could not apply the replaced schedule preset content: "
                    + exception.Message);
            }
        }

        private ExportSchedulePresetResult SaveGlobalRecord(
            ExportSchedulePresetResult result,
            SchedulePresetData preset,
            bool replaced)
        {
            bool saved = saveGlobal != null ? saveGlobal(preset) : libraryStore.Save(preset);
            if (!saved)
            {
                return Fail(result, SnapshotTransferCode.ExportFailed,
                    "Could not save the global schedule preset record.");
            }
            result.Success = true;
            result.ErrorCode = SnapshotTransferCode.None;
            result.Message = "";
            result.Preset = preset.Clone();
            result.GlobalId = preset.Id ?? "";
            result.GlobalName = preset.Name ?? "";
            result.Path = libraryStore.PathFor(preset.Id ?? "");
            result.ReplacedExisting = replaced;
            return result;
        }

        private ScheduleGlobalLibraryListResult ScanLibrary(bool emitDiagnostics)
        {
            ScheduleGlobalLibraryListResult result = new ScheduleGlobalLibraryListResult();
            try
            {
                if (!Directory.Exists(libraryDirectory))
                {
                    return result;
                }
                foreach (string path in Directory.GetFiles(libraryDirectory, "*.json"))
                {
                    if (!string.Equals(Path.GetExtension(path), ".json",
                        StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                    if (SchedulePresetJsonStore.TryReadExact(path,
                        out SchedulePresetData? preset, out string fileCode,
                        out string fileMessage) && preset != null)
                    {
                        result.Presets.Add(preset);
                        continue;
                    }
                    string code = MapFileErrorCode(fileCode);
                    GlobalLibraryDiagnostic diagnostic = new GlobalLibraryDiagnostic
                    {
                        Path = path,
                        ErrorCode = code,
                        Message = fileMessage
                    };
                    result.Diagnostics.Add(diagnostic);
                    if (emitDiagnostics)
                    {
                        warning?.Invoke("[Abysmal Ordered Work] " + fileMessage);
                    }
                }
            }
            catch (Exception exception)
            {
                result.Success = false;
                result.ErrorCode = SnapshotTransferCode.GlobalInvalid;
                result.Message = "Could not read the global schedule library: "
                    + exception.Message;
                return result;
            }
            result.Presets = result.Presets
                .OrderBy(preset => preset.Name ?? "", StringComparer.OrdinalIgnoreCase)
                .ThenBy(preset => preset.Id ?? "", StringComparer.Ordinal)
                .ToList();
            return result;
        }

        private bool TryLoadGlobalById(
            string? globalId,
            out SchedulePresetData? preset,
            out string errorCode,
            out string errorMessage)
        {
            preset = null;
            errorCode = SnapshotTransferCode.None;
            errorMessage = "";
            string key = (globalId ?? "").Trim();
            if (key.Length == 0)
            {
                errorCode = SnapshotTransferCode.GlobalNotFound;
                errorMessage = "A global schedule preset id is required.";
                return false;
            }
            string path = libraryStore.PathFor(key);
            if (SchedulePresetJsonStore.TryReadExact(path, out preset,
                out string fileCode, out string fileMessage) && preset != null)
            {
                return true;
            }
            if (string.Equals(fileCode, "missing", StringComparison.Ordinal))
            {
                errorCode = SnapshotTransferCode.GlobalNotFound;
                errorMessage = "Global schedule preset '" + key + "' was not found.";
                return false;
            }
            errorCode = MapFileErrorCode(fileCode);
            errorMessage = fileMessage;
            return false;
        }

        private bool TryWritePreImportBackup(
            List<SchedulePresetData> localPresets,
            DateTime utcNow,
            out string backupPath,
            out string error)
        {
            backupPath = "";
            error = "";
            try
            {
                DateTime utc = utcNow.ToUniversalTime();
                string stamp = utc.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
                string fileName = "import-" + stamp + ".owcfg.json";
                backupPath = Path.Combine(backupsDirectory, fileName);
                int suffix = 2;
                while (File.Exists(backupPath))
                {
                    backupPath = Path.Combine(backupsDirectory,
                        "import-" + stamp + "-" + suffix + ".owcfg.json");
                    suffix++;
                }
                Directory.CreateDirectory(backupsDirectory);
                ScheduleSnapshotEnvelope envelope = new ScheduleSnapshotEnvelope
                {
                    Format = SnapshotEnvelope.CurrentFormat,
                    SchemaVersion = SnapshotEnvelope.CurrentSchemaVersion,
                    ExportedUtc = utc.ToString("o", CultureInfo.InvariantCulture),
                    Source = new SnapshotSource { Kind = "pre-import-backup" },
                    Objects = localPresets
                        .Where(preset => preset != null)
                        .Select(preset => new ScheduleSnapshotObject
                        {
                            Kind = ScheduleSnapshotObject.SchedulePresetKind,
                            SchemaVersion = SchedulePresetData.CurrentSchemaVersion,
                            Data = preset.Clone()
                        })
                        .ToList()
                };
                string json = JsonSerializer.Serialize(envelope, BackupJsonOptions);
                string temp = backupPath + ".tmp";
                File.WriteAllText(temp, json);
                File.Move(temp, backupPath);
                return true;
            }
            catch (Exception exception)
            {
                error = "Could not write the pre-import backup: " + exception.Message;
                return false;
            }
        }

        private static List<SnapshotWarning> CollectMissingDefWarnings(
            SchedulePresetData preset,
            Func<string, bool>? isDefKnown)
        {
            List<SnapshotWarning> warnings = new List<SnapshotWarning>();
            if (preset?.Slots == null || isDefKnown == null)
            {
                return warnings;
            }
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string? raw in preset.Slots)
            {
                string name = (raw ?? "").Trim();
                if (name.Length == 0 || !seen.Add(name) || isDefKnown(name))
                {
                    continue;
                }
                warnings.Add(new SnapshotWarning
                {
                    Code = SnapshotCode.MissingDef,
                    Kind = ScheduleSnapshotObject.SchedulePresetKind,
                    DefName = name,
                    Message = "Missing TimeAssignmentDef '" + name + "' kept as text."
                });
            }
            return warnings;
        }

        private static string NextFreshId(string? generated, HashSet<string> localIds)
        {
            string candidate = (generated ?? "").Trim();
            if (candidate.Length == 0 || localIds.Contains(candidate))
            {
                candidate = Guid.NewGuid().ToString("N");
            }
            return candidate;
        }

        private static void RestoreLocal(SaveScheduleConfig config,
            List<SchedulePresetData> presets)
        {
            config.Presets = presets
                .Where(preset => preset != null)
                .Select(preset => preset.Clone())
                .ToList();
        }

        private static string MapFileErrorCode(string fileCode)
        {
            return string.Equals(fileCode, "unsupported-schema", StringComparison.Ordinal)
                ? SnapshotTransferCode.UnsupportedSchema
                : SnapshotTransferCode.GlobalInvalid;
        }

        private static T Fail<T>(
            T result,
            string code,
            string message) where T : SchedulePresetTransferResult
        {
            result.Success = false;
            result.ErrorCode = code;
            result.Message = message;
            return result;
        }

        private static T FailName<T>(
            T result,
            SaveNameValidation validation) where T : SchedulePresetTransferResult
        {
            result.NameError = validation.Error;
            return Fail(result, SnapshotTransferCode.InvalidName,
                "Schedule preset name is invalid (" + validation.Reason + ").");
        }
    }
}
