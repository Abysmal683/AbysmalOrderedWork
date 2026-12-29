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
    /// Backup envelope for focus presets, matching the shared
    /// <c>abysmalorderedwork.snapshot</c> envelope shape with kind <c>focusPreset</c>
    /// (schema 1).
    /// </summary>
    public sealed class FocusSnapshotEnvelope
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
        public List<FocusSnapshotObject> Objects { get; set; } =
            new List<FocusSnapshotObject>();
    }

    public sealed class FocusSnapshotObject
    {
        public const string FocusPresetKind = "focusPreset";

        [JsonPropertyName("kind")]
        public string Kind { get; set; } = FocusPresetKind;

        [JsonPropertyName("schemaVersion")]
        public int SchemaVersion { get; set; } = FocusPresetData.CurrentSchemaVersion;

        [JsonPropertyName("data")]
        public FocusPresetData? Data { get; set; }
    }

    public abstract class FocusPresetTransferResult
    {
        public bool Success { get; set; }
        public string ErrorCode { get; set; } = SnapshotTransferCode.None;
        public string Message { get; set; } = "";
        public SaveNameError NameError { get; set; } = SaveNameError.None;
        public List<SnapshotWarning> Warnings { get; set; } = new List<SnapshotWarning>();
        public string BackupPath { get; set; } = "";
    }

    public sealed class ExportFocusPresetResult : FocusPresetTransferResult
    {
        public FocusPresetData? Preset { get; set; }
        public string GlobalId { get; set; } = "";
        public string GlobalName { get; set; } = "";
        public string Path { get; set; } = "";
        public bool ReplacedExisting { get; set; }
        public string ConflictId { get; set; } = "";
        public string ConflictName { get; set; } = "";
    }

    public sealed class ImportFocusPresetResult : FocusPresetTransferResult
    {
        public FocusPresetData? LocalPreset { get; set; }
        public string GlobalId { get; set; } = "";
        public string GlobalName { get; set; } = "";
    }

    public sealed class ReplaceFocusPresetResult : FocusPresetTransferResult
    {
        public FocusPresetData? LocalPreset { get; set; }
        public string TargetId { get; set; } = "";
        public string TargetName { get; set; } = "";
        public string GlobalId { get; set; } = "";
        public string GlobalName { get; set; } = "";
    }

    public sealed class FocusGlobalLibraryListResult
    {
        public bool Success { get; set; } = true;
        public string ErrorCode { get; set; } = SnapshotTransferCode.None;
        public string Message { get; set; } = "";
        public List<FocusPresetData> Presets { get; set; } =
            new List<FocusPresetData>();
        public List<GlobalLibraryDiagnostic> Diagnostics { get; set; } =
            new List<GlobalLibraryDiagnostic>();
    }

    /// <summary>
    /// Focus version of the snapshot export/import/replace service over the
    /// explicit fixed global focus library folder and backups folder. No
    /// RimWorld references, no static caches and no hidden configuration: the
    /// adapter supplies paths, missing-def awareness and cache invalidation.
    /// </summary>
    public sealed class FocusPresetSnapshotService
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
        private readonly Func<FocusPresetData, bool>? saveGlobal;
        private readonly Func<string, bool>? deleteGlobal;
        private readonly FocusPresetJsonStore libraryStore;

        public FocusPresetSnapshotService(
            string libraryDirectory,
            string backupsDirectory,
            Action<string>? warning = null,
            Action<string>? error = null,
            Func<FocusPresetData, bool>? saveGlobal = null,
            Func<string, bool>? deleteGlobal = null)
        {
            this.libraryDirectory = libraryDirectory ?? "";
            this.backupsDirectory = backupsDirectory ?? "";
            this.warning = warning;
            this.saveGlobal = saveGlobal;
            this.deleteGlobal = deleteGlobal;
            libraryStore = new FocusPresetJsonStore(this.libraryDirectory, warning, error);
        }

        public string LibraryDirectoryPath
        {
            get { return libraryDirectory; }
        }

        public string BackupsDirectoryPath
        {
            get { return backupsDirectory; }
        }

        public FocusGlobalLibraryListResult ListGlobalLibrary()
        {
            return ScanLibrary(emitDiagnostics: true);
        }

        public bool TryLoadGlobalPreset(string? globalId, out FocusPresetData? preset,
            out string errorCode, out string errorMessage)
        {
            return TryLoadGlobalById(globalId, out preset, out errorCode, out errorMessage);
        }

        /// <summary>
        /// Creates a new global focus preset with a fresh id. Scans the whole fixed
        /// global library strictly first, validates the exact trimmed name via
        /// <see cref="SaveNameRules"/>, rejects duplicate trimmed names and keeps
        /// unknown WorkTypeDef defNames with warnings.
        /// </summary>
        public ExportFocusPresetResult CreateGlobalPreset(
            FocusPresetData? source,
            string? requestedName = null,
            Func<string, bool>? isDefKnown = null)
        {
            ExportFocusPresetResult result = new ExportFocusPresetResult();
            if (source == null)
            {
                return Fail(result, SnapshotTransferCode.InvalidSource,
                    "No focus preset was provided to export.");
            }
            string rawName = requestedName == null ? source.Name ?? "" : requestedName;
            SaveNameValidation validation = SaveNameRules.Validate(rawName);
            if (!validation.IsValid)
            {
                return FailName(result, validation);
            }
            FocusGlobalLibraryListResult scan = ScanLibrary(emitDiagnostics: false);
            if (!scan.Success)
            {
                return Fail(result, scan.ErrorCode, scan.Message);
            }
            if (scan.Diagnostics.Count > 0)
            {
                return Fail(result, SnapshotTransferCode.GlobalInvalid,
                    "Global focus library contains an unreadable or malformed record: "
                    + scan.Diagnostics[0].Message);
            }
            FocusPresetData? existingByName = scan.Presets.FirstOrDefault(preset =>
                string.Equals((preset.Name ?? "").Trim(), validation.NormalizedName,
                    StringComparison.Ordinal));
            if (existingByName != null)
            {
                result.ConflictId = existingByName.Id;
                result.ConflictName = existingByName.Name;
                return Fail(result, SnapshotTransferCode.NameConflict,
                    "A global focus preset named '" + existingByName.Name
                    + "' already exists.");
            }
            HashSet<string> existingIds = new HashSet<string>(
                scan.Presets.Select(preset => preset.Id ?? ""), StringComparer.Ordinal);
            string freshId = Guid.NewGuid().ToString("N");
            while (existingIds.Contains(freshId))
            {
                freshId = Guid.NewGuid().ToString("N");
            }
            FocusPresetData copy = source.Clone();
            copy.Id = freshId;
            copy.Name = validation.NormalizedName;
            copy.SchemaVersion = FocusPresetData.CurrentSchemaVersion;
            copy.Normalize();
            result.Warnings.AddRange(CollectMissingDefWarnings(copy, isDefKnown));
            return SaveGlobalRecord(result, copy, replaced: false);
        }

        /// <summary>
        /// Updates an existing global focus preset's content and name while
        /// preserving its id. Strictly scans the library first to abort malformed
        /// libraries and reject name conflicts against every other record.
        /// </summary>
        public ExportFocusPresetResult UpdateGlobalPreset(
            string? targetGlobalId,
            FocusPresetData? source,
            string? requestedName = null,
            Func<string, bool>? isDefKnown = null)
        {
            ExportFocusPresetResult result = new ExportFocusPresetResult();
            if (source == null)
            {
                return Fail(result, SnapshotTransferCode.InvalidSource,
                    "No focus preset was provided to export.");
            }
            if (!TryLoadGlobalById(targetGlobalId, out FocusPresetData? target,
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
            FocusGlobalLibraryListResult scan = ScanLibrary(emitDiagnostics: false);
            if (!scan.Success)
            {
                return Fail(result, scan.ErrorCode, scan.Message);
            }
            if (scan.Diagnostics.Count > 0)
            {
                return Fail(result, SnapshotTransferCode.GlobalInvalid,
                    "Global focus library contains an unreadable or malformed record: "
                    + scan.Diagnostics[0].Message);
            }
            string targetId = target!.Id ?? "";
            string newName = validation.NormalizedName;
            FocusPresetData? conflict = scan.Presets.FirstOrDefault(preset =>
                !string.Equals(preset.Id ?? "", targetId, StringComparison.Ordinal)
                && string.Equals((preset.Name ?? "").Trim(), newName,
                    StringComparison.Ordinal));
            if (conflict != null)
            {
                result.ConflictId = conflict.Id;
                result.ConflictName = conflict.Name;
                return Fail(result, SnapshotTransferCode.NameConflict,
                    "A global focus preset named '" + conflict.Name
                    + "' already exists.");
            }
            FocusPresetData copy = source.Clone();
            copy.Id = targetId;
            copy.Name = newName;
            copy.SchemaVersion = FocusPresetData.CurrentSchemaVersion;
            copy.Normalize();
            result.Warnings.AddRange(CollectMissingDefWarnings(copy, isDefKnown));
            return SaveGlobalRecord(result, copy, replaced: true);
        }

        /// <summary>Deletes one strict-validated global focus preset only.</summary>
        public bool DeleteGlobalPreset(string? globalId, out string errorCode,
            out string errorMessage)
        {
            errorCode = SnapshotTransferCode.None;
            errorMessage = "";
            if (!TryLoadGlobalById(globalId, out FocusPresetData? existing,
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
                errorMessage = "Could not delete global focus preset '" + targetId + "'.";
                return false;
            }
            return true;
        }

        /// <summary>
        /// Replaces one global focus preset's content with another global preset
        /// while preserving the target's name and id. Requires explicit
        /// confirmation and strict loads of both records.
        /// </summary>
        public ReplaceFocusPresetResult ReplaceGlobalPresetContent(
            string? targetGlobalId,
            string? sourceGlobalId,
            bool confirmReplace,
            Func<string, bool>? isDefKnown = null)
        {
            ReplaceFocusPresetResult result = new ReplaceFocusPresetResult
            {
                TargetId = (targetGlobalId ?? "").Trim()
            };
            if (!confirmReplace)
            {
                return Fail(result, SnapshotTransferCode.ConfirmationRequired,
                    "Replacing global focus preset content requires confirmation.");
            }
            if (!TryLoadGlobalById(targetGlobalId, out FocusPresetData? target,
                out string targetCode, out string targetMessage))
            {
                return Fail(result, targetCode, targetMessage);
            }
            result.TargetId = target!.Id ?? "";
            result.TargetName = target.Name ?? "";
            if (!TryLoadGlobalById(sourceGlobalId, out FocusPresetData? source,
                out string sourceCode, out string sourceMessage))
            {
                return Fail(result, sourceCode, sourceMessage);
            }
            return ReplaceGlobalPresetContent(result, target, source, isDefKnown);
        }

        public ReplaceFocusPresetResult ReplaceGlobalPresetContent(
            string? targetGlobalId,
            FocusPresetData? source,
            bool confirmReplace,
            Func<string, bool>? isDefKnown = null)
        {
            ReplaceFocusPresetResult result = new ReplaceFocusPresetResult
            {
                TargetId = (targetGlobalId ?? "").Trim()
            };
            if (!confirmReplace)
            {
                return Fail(result, SnapshotTransferCode.ConfirmationRequired,
                    "Replacing global focus preset content requires confirmation.");
            }
            if (!TryLoadGlobalById(targetGlobalId, out FocusPresetData? target,
                out string targetCode, out string targetMessage))
            {
                return Fail(result, targetCode, targetMessage);
            }
            result.TargetId = target!.Id ?? "";
            result.TargetName = target.Name ?? "";
            return ReplaceGlobalPresetContent(result, target, source, isDefKnown);
        }

        private ReplaceFocusPresetResult ReplaceGlobalPresetContent(
            ReplaceFocusPresetResult result,
            FocusPresetData target,
            FocusPresetData? source,
            Func<string, bool>? isDefKnown)
        {
            if (source == null)
            {
                return Fail(result, SnapshotTransferCode.InvalidSource,
                    "No global focus preset was provided to replace from.");
            }
            result.GlobalId = source.Id ?? "";
            result.GlobalName = source.Name ?? "";
            FocusPresetData content = source.Clone();
            content.SchemaVersion = FocusPresetData.CurrentSchemaVersion;
            content.Normalize();
            result.Warnings.AddRange(CollectMissingDefWarnings(content, isDefKnown));
            content.Id = target.Id ?? "";
            content.Name = target.Name ?? "";
            content.Normalize();
            bool saved = saveGlobal != null ? saveGlobal(content) : libraryStore.Save(content);
            if (!saved)
            {
                return Fail(result, SnapshotTransferCode.ReplaceFailed,
                    "Could not save the replaced global focus preset content.");
            }
            result.Success = true;
            result.ErrorCode = SnapshotTransferCode.None;
            result.Message = "";
            return result;
        }

        public ExportFocusPresetResult ExportPresetToGlobal(
            FocusPresetData? source,
            string? requestedName = null,
            string? replaceGlobalId = null,
            Func<string, bool>? isDefKnown = null)
        {
            ExportFocusPresetResult result = new ExportFocusPresetResult();
            if (source == null)
            {
                return Fail(result, SnapshotTransferCode.InvalidSource,
                    "No focus preset was provided to export.");
            }
            string rawName = requestedName == null ? source.Name ?? "" : requestedName;
            SaveNameValidation validation = SaveNameRules.Validate(rawName);
            if (!validation.IsValid)
            {
                return FailName(result, validation);
            }

            FocusPresetData copy = source.Clone();
            copy.Name = validation.NormalizedName;
            copy.SchemaVersion = FocusPresetData.CurrentSchemaVersion;
            copy.Normalize();
            result.Warnings.AddRange(CollectMissingDefWarnings(copy, isDefKnown));

            if (!string.IsNullOrWhiteSpace(replaceGlobalId))
            {
                string targetId = replaceGlobalId!.Trim();
                if (!TryLoadGlobalById(targetId, out FocusPresetData? existing,
                    out string code, out string message))
                {
                    return Fail(result, code, message);
                }
                copy.Id = existing!.Id ?? "";
                copy.Name = existing.Name ?? "";
                return SaveGlobalRecord(result, copy, replaced: true);
            }

            FocusGlobalLibraryListResult scan = ScanLibrary(emitDiagnostics: false);
            if (!scan.Success)
            {
                return Fail(result, scan.ErrorCode, scan.Message);
            }
            if (scan.Diagnostics.Count > 0)
            {
                return Fail(result, SnapshotTransferCode.GlobalInvalid,
                    "Global focus library contains an unreadable or malformed record: "
                    + scan.Diagnostics[0].Message);
            }
            FocusPresetData? existingById = scan.Presets.FirstOrDefault(preset =>
                string.Equals(preset.Id, copy.Id, StringComparison.Ordinal));
            FocusPresetData? existingByName = scan.Presets.FirstOrDefault(preset =>
                string.Equals((preset.Name ?? "").Trim(), copy.Name, StringComparison.Ordinal));
            if (existingById == null && existingByName != null)
            {
                result.ConflictId = existingByName.Id;
                result.ConflictName = existingByName.Name;
                return Fail(result, SnapshotTransferCode.NameConflict,
                    "A global focus preset named '" + existingByName.Name
                    + "' already exists.");
            }
            if (existingById != null && existingByName != null
                && !string.Equals(existingById.Id, existingByName.Id, StringComparison.Ordinal))
            {
                result.ConflictId = existingByName.Id;
                result.ConflictName = existingByName.Name;
                return Fail(result, SnapshotTransferCode.NameConflict,
                    "A different global focus preset named '" + existingByName.Name
                    + "' already exists.");
            }
            return SaveGlobalRecord(result, copy, replaced: existingById != null);
        }

        public ImportFocusPresetResult ImportPresetFromGlobal(
            SaveFocusConfig? localConfig,
            string? globalId,
            string? requestedName = null,
            Func<string, bool>? isDefKnown = null,
            Func<string>? guidFactory = null,
            Func<DateTime>? utcNow = null)
        {
            ImportFocusPresetResult result = new ImportFocusPresetResult
            {
                GlobalId = (globalId ?? "").Trim()
            };
            if (localConfig == null)
            {
                return Fail(result, SnapshotTransferCode.LocalUnavailable,
                    "No save-local focus configuration is available.");
            }
            if (!TryLoadGlobalById(globalId, out FocusPresetData? source,
                out string loadCode, out string loadMessage))
            {
                return Fail(result, loadCode, loadMessage);
            }
            result.GlobalId = source!.Id ?? "";
            result.GlobalName = source.Name ?? "";

            FocusPresetData normalized = source.Clone();
            normalized.SchemaVersion = FocusPresetData.CurrentSchemaVersion;
            normalized.Normalize();
            result.Warnings.AddRange(CollectMissingDefWarnings(normalized, isDefKnown));

            SaveFocusConfigLocalStore localStore = new SaveFocusConfigLocalStore(localConfig);
            List<FocusPresetData> localPresets = localStore.LoadAll();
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
                    ? "Focus preset"
                    : normalized.Name.Trim();
            }
            string finalName = hasExplicitName && !localNames.Contains(baseName)
                ? baseName
                : FocusPresetNaming.ImportedCopyName(baseName, localNames);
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
            FocusPresetData copy = normalized.Clone();
            copy.Id = freshId;
            copy.Name = finalName;
            copy.SchemaVersion = FocusPresetData.CurrentSchemaVersion;
            copy.Normalize();

            List<FocusPresetData> beforePresets = localStore.LoadAll();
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
                        "Could not save the imported focus preset to the save-local store.");
                }
                FocusPresetData? stored = localStore.TryLoadById(freshId);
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
                    "Could not apply the imported focus preset: " + exception.Message);
            }
        }

        public ReplaceFocusPresetResult ReplaceLocalPresetContent(
            SaveFocusConfig? localConfig,
            string? targetLocalId,
            string? globalSourceId,
            bool confirmReplace,
            Func<string, bool>? isDefKnown = null,
            Func<DateTime>? utcNow = null)
        {
            ReplaceFocusPresetResult result = new ReplaceFocusPresetResult
            {
                TargetId = (targetLocalId ?? "").Trim()
            };
            if (!confirmReplace)
            {
                return Fail(result, SnapshotTransferCode.ConfirmationRequired,
                    "Replacing local focus preset content requires confirmation.");
            }
            if (!TryLoadGlobalById(globalSourceId, out FocusPresetData? source,
                out string loadCode, out string loadMessage))
            {
                return Fail(result, loadCode, loadMessage);
            }
            result.GlobalId = source!.Id ?? "";
            result.GlobalName = source.Name ?? "";
            return ReplaceLocalPresetContent(localConfig, targetLocalId, source,
                confirmReplace, isDefKnown, utcNow);
        }

        public ReplaceFocusPresetResult ReplaceLocalPresetContent(
            SaveFocusConfig? localConfig,
            string? targetLocalId,
            FocusPresetData? globalSource,
            bool confirmReplace,
            Func<string, bool>? isDefKnown = null,
            Func<DateTime>? utcNow = null)
        {
            ReplaceFocusPresetResult result = new ReplaceFocusPresetResult
            {
                TargetId = (targetLocalId ?? "").Trim()
            };
            if (!confirmReplace)
            {
                return Fail(result, SnapshotTransferCode.ConfirmationRequired,
                    "Replacing local focus preset content requires confirmation.");
            }
            if (localConfig == null)
            {
                return Fail(result, SnapshotTransferCode.LocalUnavailable,
                    "No save-local focus configuration is available.");
            }
            if (globalSource == null)
            {
                return Fail(result, SnapshotTransferCode.InvalidSource,
                    "No global focus preset was provided to replace from.");
            }
            result.GlobalId = globalSource.Id ?? "";
            result.GlobalName = globalSource.Name ?? "";

            SaveFocusConfigLocalStore localStore = new SaveFocusConfigLocalStore(localConfig);
            FocusPresetData? target = localStore.TryLoadById(targetLocalId);
            if (target == null)
            {
                return Fail(result, SnapshotTransferCode.TargetNotFound,
                    "Local focus preset '" + result.TargetId + "' was not found.");
            }
            result.TargetId = target.Id ?? "";
            result.TargetName = target.Name ?? "";

            FocusPresetData content = globalSource.Clone();
            content.SchemaVersion = FocusPresetData.CurrentSchemaVersion;
            content.Normalize();
            result.Warnings.AddRange(CollectMissingDefWarnings(content, isDefKnown));
            content.Id = target.Id ?? "";
            content.Name = target.Name ?? "";
            content.Normalize();

            List<FocusPresetData> beforePresets = localStore.LoadAll();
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
                        "Could not save the replaced local focus preset content.");
                }
                FocusPresetData? stored = localStore.TryLoadById(target.Id);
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
                    "Could not apply the replaced focus preset content: "
                    + exception.Message);
            }
        }

        private ExportFocusPresetResult SaveGlobalRecord(
            ExportFocusPresetResult result,
            FocusPresetData preset,
            bool replaced)
        {
            bool saved = saveGlobal != null ? saveGlobal(preset) : libraryStore.Save(preset);
            if (!saved)
            {
                return Fail(result, SnapshotTransferCode.ExportFailed,
                    "Could not save the global focus preset record.");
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

        private FocusGlobalLibraryListResult ScanLibrary(bool emitDiagnostics)
        {
            FocusGlobalLibraryListResult result = new FocusGlobalLibraryListResult();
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
                    if (FocusPresetJsonStore.TryReadExact(path,
                        out FocusPresetData? preset, out string fileCode,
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
                result.Message = "Could not read the global focus library: "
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
            out FocusPresetData? preset,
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
                errorMessage = "A global focus preset id is required.";
                return false;
            }
            string path = libraryStore.PathFor(key);
            if (FocusPresetJsonStore.TryReadExact(path, out preset,
                out string fileCode, out string fileMessage) && preset != null)
            {
                return true;
            }
            if (string.Equals(fileCode, "missing", StringComparison.Ordinal))
            {
                errorCode = SnapshotTransferCode.GlobalNotFound;
                errorMessage = "Global focus preset '" + key + "' was not found.";
                return false;
            }
            errorCode = MapFileErrorCode(fileCode);
            errorMessage = fileMessage;
            return false;
        }

        private bool TryWritePreImportBackup(
            List<FocusPresetData> localPresets,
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
                FocusSnapshotEnvelope envelope = new FocusSnapshotEnvelope
                {
                    Format = SnapshotEnvelope.CurrentFormat,
                    SchemaVersion = SnapshotEnvelope.CurrentSchemaVersion,
                    ExportedUtc = utc.ToString("o", CultureInfo.InvariantCulture),
                    Source = new SnapshotSource { Kind = "pre-import-backup" },
                    Objects = localPresets
                        .Where(preset => preset != null)
                        .Select(preset => new FocusSnapshotObject
                        {
                            Kind = FocusSnapshotObject.FocusPresetKind,
                            SchemaVersion = FocusPresetData.CurrentSchemaVersion,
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
            FocusPresetData preset,
            Func<string, bool>? isDefKnown)
        {
            List<SnapshotWarning> warnings = new List<SnapshotWarning>();
            if (preset?.Slots == null || isDefKnown == null)
            {
                return warnings;
            }
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (List<string>? slot in preset.Slots)
            {
                if (slot == null)
                {
                    continue;
                }
                foreach (string? raw in slot)
                {
                    string name = (raw ?? "").Trim();
                    if (name.Length == 0 || !seen.Add(name) || isDefKnown(name))
                    {
                        continue;
                    }
                    warnings.Add(new SnapshotWarning
                    {
                        Code = SnapshotCode.MissingDef,
                        Kind = FocusSnapshotObject.FocusPresetKind,
                        DefName = name,
                        Message = "Missing WorkTypeDef '" + name + "' kept as text."
                    });
                }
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

        private static void RestoreLocal(SaveFocusConfig config,
            List<FocusPresetData> presets)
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
            string message) where T : FocusPresetTransferResult
        {
            result.Success = false;
            result.ErrorCode = code;
            result.Message = message;
            return result;
        }

        private static T FailName<T>(
            T result,
            SaveNameValidation validation) where T : FocusPresetTransferResult
        {
            result.NameError = validation.Error;
            return Fail(result, SnapshotTransferCode.InvalidName,
                "Focus preset name is invalid (" + validation.Reason + ").");
        }
    }
}
