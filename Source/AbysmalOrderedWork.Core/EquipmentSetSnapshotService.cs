using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using Abysmal.Framework.Core;

namespace AbysmalOrderedWork.Core
{
    /// <summary>
    /// Structured error codes for equipment-set export/import/replace operations.
    /// </summary>
    public static class SnapshotTransferCode
    {
        public const string None = "";
        public const string InvalidSource = "invalid-source";
        public const string InvalidPayload = "invalid-payload";
        public const string InvalidName = "invalid-name";
        public const string NameConflict = "name-conflict";
        public const string GlobalNotFound = "global-not-found";
        public const string GlobalInvalid = "global-invalid";
        public const string UnsupportedSchema = "unsupported-schema";
        public const string LocalUnavailable = "local-unavailable";
        public const string TargetNotFound = "target-not-found";
        public const string ConfirmationRequired = "confirmation-required";
        public const string BackupFailed = "backup-failed";
        public const string DeleteFailed = "delete-failed";
        public const string ExportFailed = "export-failed";
        public const string ImportFailed = "import-failed";
        public const string ReplaceFailed = "replace-failed";
    }

    public abstract class EquipmentSetTransferResult
    {
        public bool Success { get; set; }
        public string ErrorCode { get; set; } = SnapshotTransferCode.None;
        public string Message { get; set; } = "";
        public SaveNameError NameError { get; set; } = SaveNameError.None;
        public List<SnapshotWarning> Warnings { get; set; } = new List<SnapshotWarning>();
        public string BackupPath { get; set; } = "";
    }

    public sealed class ExportEquipmentSetResult : EquipmentSetTransferResult
    {
        public EquipmentSet? Set { get; set; }
        public string GlobalId { get; set; } = "";
        public string GlobalName { get; set; } = "";
        public string Path { get; set; } = "";
        public bool ReplacedExisting { get; set; }
        public string ConflictId { get; set; } = "";
        public string ConflictName { get; set; } = "";
    }

    public sealed class ImportEquipmentSetResult : EquipmentSetTransferResult
    {
        public EquipmentSet? LocalSet { get; set; }
        public string GlobalId { get; set; } = "";
        public string GlobalName { get; set; } = "";
    }

    public sealed class ReplaceEquipmentSetResult : EquipmentSetTransferResult
    {
        public EquipmentSet? LocalSet { get; set; }
        public string TargetId { get; set; } = "";
        public string TargetName { get; set; } = "";
        public string GlobalId { get; set; } = "";
        public string GlobalName { get; set; } = "";
    }

    public sealed class GlobalLibraryDiagnostic
    {
        public string Path { get; set; } = "";
        public string ErrorCode { get; set; } = "";
        public string Message { get; set; } = "";
    }

    public sealed class GlobalLibraryListResult
    {
        public bool Success { get; set; } = true;
        public string ErrorCode { get; set; } = SnapshotTransferCode.None;
        public string Message { get; set; } = "";
        public List<EquipmentSet> Sets { get; set; } = new List<EquipmentSet>();
        public List<GlobalLibraryDiagnostic> Diagnostics { get; set; } =
            new List<GlobalLibraryDiagnostic>();
    }

    /// <summary>
    /// Pure-ish equipment-set export/import/replace service over explicit fixed
    /// library/backup paths and the save-local container. No RimWorld references,
    /// no static caches and no hidden configuration: the adapter supplies the
    /// global library folder and backups folder, and cache invalidation stays in
    /// the RimWorld store facade.
    /// </summary>
    public sealed class EquipmentSetSnapshotService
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
        private readonly Func<EquipmentSet, bool>? saveGlobal;
        private readonly Func<string, bool>? deleteGlobal;
        private readonly EquipmentSetJsonStore libraryStore;

        public EquipmentSetSnapshotService(
            string libraryDirectory,
            string backupsDirectory,
            Action<string>? warning = null,
            Action<string>? error = null,
            Func<EquipmentSet, bool>? saveGlobal = null,
            Func<string, bool>? deleteGlobal = null)
        {
            this.libraryDirectory = libraryDirectory ?? "";
            this.backupsDirectory = backupsDirectory ?? "";
            this.warning = warning;
            this.saveGlobal = saveGlobal;
            this.deleteGlobal = deleteGlobal;
            libraryStore = new EquipmentSetJsonStore(this.libraryDirectory, warning, error);
        }

        public string LibraryDirectoryPath => libraryDirectory;

        public string BackupsDirectoryPath => backupsDirectory;

        public GlobalLibraryListResult ListGlobalLibrary()
        {
            return ScanLibrary(emitDiagnostics: true);
        }

        public bool TryLoadGlobalTag(string? globalId, out EquipmentSet? set,
            out string errorCode, out string errorMessage)
        {
            return TryLoadGlobalById(globalId, out set, out errorCode, out errorMessage);
        }

        public bool DeleteGlobalTag(string? globalId, out string errorCode,
            out string errorMessage)
        {
            errorCode = SnapshotTransferCode.None;
            errorMessage = "";
            if (!TryLoadGlobalById(globalId, out EquipmentSet? existing, out errorCode,
                out errorMessage))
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
                errorMessage = "Could not delete global equipment set '" + targetId + "'.";
                return false;
            }
            return true;
        }

        public ReplaceEquipmentSetResult ReplaceGlobalTagContent(
            string? targetGlobalId,
            string? sourceGlobalId,
            bool confirmReplace,
            Func<string, bool>? isDefKnown = null)
        {
            ReplaceEquipmentSetResult result = new ReplaceEquipmentSetResult
            {
                TargetId = (targetGlobalId ?? "").Trim()
            };
            if (!confirmReplace)
            {
                return Fail(result, SnapshotTransferCode.ConfirmationRequired,
                    "Replacing global equipment set content requires confirmation.");
            }
            if (!TryLoadGlobalById(targetGlobalId, out EquipmentSet? target,
                out string targetCode, out string targetMessage))
            {
                return Fail(result, targetCode, targetMessage);
            }
            result.TargetId = target!.Id ?? "";
            result.TargetName = target.Name ?? "";
            if (!TryLoadGlobalById(sourceGlobalId, out EquipmentSet? source,
                out string sourceCode, out string sourceMessage))
            {
                return Fail(result, sourceCode, sourceMessage);
            }
            return ReplaceGlobalTagContent(result, target, source, isDefKnown);
        }

        public ReplaceEquipmentSetResult ReplaceGlobalTagContent(
            string? targetGlobalId,
            EquipmentSet? source,
            bool confirmReplace,
            Func<string, bool>? isDefKnown = null)
        {
            ReplaceEquipmentSetResult result = new ReplaceEquipmentSetResult
            {
                TargetId = (targetGlobalId ?? "").Trim()
            };
            if (!confirmReplace)
            {
                return Fail(result, SnapshotTransferCode.ConfirmationRequired,
                    "Replacing global equipment set content requires confirmation.");
            }
            if (!TryLoadGlobalById(targetGlobalId, out EquipmentSet? target,
                out string targetCode, out string targetMessage))
            {
                return Fail(result, targetCode, targetMessage);
            }
            result.TargetId = target!.Id ?? "";
            result.TargetName = target.Name ?? "";
            return ReplaceGlobalTagContent(result, target, source, isDefKnown);
        }

        private ReplaceEquipmentSetResult ReplaceGlobalTagContent(
            ReplaceEquipmentSetResult result,
            EquipmentSet target,
            EquipmentSet? source,
            Func<string, bool>? isDefKnown)
        {
            if (source == null)
            {
                return Fail(result, SnapshotTransferCode.InvalidSource,
                    "No global equipment set was provided to replace from.");
            }
            result.GlobalId = source.Id ?? "";
            result.GlobalName = source.Name ?? "";
            SnapshotValidationResult validation = ValidateSet(source, isDefKnown);
            result.Warnings.AddRange(validation.Warnings);
            if (!validation.IsValid || validation.Sets.Count == 0)
            {
                return Fail(result, SnapshotTransferCode.GlobalInvalid,
                    FirstValidationMessage(validation, "Global equipment set is invalid."));
            }
            EquipmentSet content = validation.Sets[0].Clone();
            content.Id = target.Id ?? "";
            content.Name = target.Name ?? "";
            content.Normalize();
            content.SchemaVersion = EquipmentSet.CurrentSchemaVersion;
            bool saved = saveGlobal != null
                ? saveGlobal(content)
                : libraryStore.Save(content);
            if (!saved)
            {
                return Fail(result, SnapshotTransferCode.ReplaceFailed,
                    "Could not save the replaced global equipment set content.");
            }
            result.Success = true;
            result.ErrorCode = SnapshotTransferCode.None;
            result.Message = "";
            return result;
        }

        public ExportEquipmentSetResult ExportTagToGlobal(
            SnapshotEnvelope? snapshot,
            string? requestedName = null,
            string? replaceGlobalId = null)
        {
            ExportEquipmentSetResult result = new ExportEquipmentSetResult();
            SnapshotValidationResult validation = EquipmentSetSnapshotRules.Validate(snapshot);
            result.Warnings.AddRange(validation.Warnings);
            if (!validation.IsValid || validation.Sets.Count == 0)
            {
                string message = validation.Errors.Count > 0
                    ? string.Join(" ", validation.Errors.Select(error => error.Message))
                    : "Snapshot has no equipment set to export.";
                return Fail(result, SnapshotTransferCode.InvalidPayload, message);
            }
            if (validation.Sets.Count > 1)
            {
                result.Warnings.Add(new SnapshotWarning
                {
                    Code = SnapshotCode.MultipleReplaceIgnored,
                    Count = validation.Sets.Count - 1,
                    Message = "Only the first equipment set in the snapshot was exported."
                });
            }
            ExportEquipmentSetResult exported = ExportTagToGlobal(
                validation.Sets[0], requestedName, replaceGlobalId);
            List<SnapshotWarning> snapshotWarnings = result.Warnings;
            exported.Warnings.InsertRange(0, snapshotWarnings);
            return exported;
        }

        public ExportEquipmentSetResult ExportTagToGlobal(
            EquipmentSet? source,
            string? requestedName = null,
            string? replaceGlobalId = null)
        {
            ExportEquipmentSetResult result = new ExportEquipmentSetResult();
            if (source == null)
            {
                return Fail(result, SnapshotTransferCode.InvalidSource,
                    "No equipment set was provided to export.");
            }
            string rawName = requestedName == null
                ? source.Name ?? ""
                : requestedName;
            SaveNameValidation validation = SaveNameRules.Validate(rawName);
            if (!validation.IsValid)
            {
                return FailName(result, validation);
            }

            EquipmentSet copy = source.Clone();
            copy.Name = validation.NormalizedName;
            copy.Normalize();
            copy.SchemaVersion = EquipmentSet.CurrentSchemaVersion;

            if (!string.IsNullOrWhiteSpace(replaceGlobalId))
            {
                string targetId = replaceGlobalId!.Trim();
                if (!TryLoadGlobalById(targetId, out EquipmentSet? existing,
                    out string code, out string message))
                {
                    return Fail(result, code, message);
                }
                copy.Id = existing!.Id;
                copy.Name = existing.Name;
                return SaveGlobalRecord(result, copy, replaced: true);
            }

            GlobalLibraryListResult scan = ScanLibrary(emitDiagnostics: false);
            if (!scan.Success)
            {
                return Fail(result, scan.ErrorCode, scan.Message);
            }
            if (scan.Diagnostics.Count > 0)
            {
                GlobalLibraryDiagnostic first = scan.Diagnostics[0];
                return Fail(result, SnapshotTransferCode.GlobalInvalid,
                    "Global library contains an unreadable or malformed record: "
                    + first.Message);
            }

            EquipmentSet? existingById = scan.Sets.FirstOrDefault(set =>
                string.Equals(set.Id, copy.Id, StringComparison.Ordinal));
            EquipmentSet? existingByName = scan.Sets.FirstOrDefault(set =>
                string.Equals((set.Name ?? "").Trim(), copy.Name, StringComparison.Ordinal));

            if (existingById == null && existingByName != null)
            {
                result.ConflictId = existingByName.Id;
                result.ConflictName = existingByName.Name;
                return Fail(result, SnapshotTransferCode.NameConflict,
                    "A global equipment set named '" + existingByName.Name
                    + "' already exists.");
            }
            if (existingById != null && existingByName != null
                && !string.Equals(existingById.Id, existingByName.Id, StringComparison.Ordinal))
            {
                result.ConflictId = existingByName.Id;
                result.ConflictName = existingByName.Name;
                return Fail(result, SnapshotTransferCode.NameConflict,
                    "A different global equipment set named '" + existingByName.Name
                    + "' already exists.");
            }
            return SaveGlobalRecord(result, copy, replaced: existingById != null);
        }

        public ImportEquipmentSetResult ImportTagFromGlobal(
            SaveEquipmentConfig? localConfig,
            string? globalId,
            string? requestedName = null,
            Func<string, bool>? isDefKnown = null,
            Func<string>? guidFactory = null,
            Func<DateTime>? utcNow = null)
        {
            ImportEquipmentSetResult result = new ImportEquipmentSetResult
            {
                GlobalId = (globalId ?? "").Trim()
            };
            if (localConfig == null)
            {
                return Fail(result, SnapshotTransferCode.LocalUnavailable,
                    "No save-local equipment configuration is available.");
            }
            if (!TryLoadGlobalById(globalId, out EquipmentSet? source,
                out string loadCode, out string loadMessage))
            {
                return Fail(result, loadCode, loadMessage);
            }
            result.GlobalId = source!.Id ?? "";
            result.GlobalName = source.Name ?? "";

            SnapshotValidationResult validation = ValidateSet(source, isDefKnown);
            result.Warnings.AddRange(validation.Warnings);
            if (!validation.IsValid || validation.Sets.Count == 0)
            {
                return Fail(result, SnapshotTransferCode.GlobalInvalid,
                    FirstValidationMessage(validation, "Global equipment set is invalid."));
            }
            EquipmentSet normalized = validation.Sets[0];

            SaveEquipmentConfigLocalStore localStore =
                new SaveEquipmentConfigLocalStore(localConfig);
            List<EquipmentSet> localSets = localStore.LoadAll();
            HashSet<string> localNames = new HashSet<string>(
                localSets
                    .Where(set => !string.IsNullOrWhiteSpace(set.Name))
                    .Select(set => set.Name.Trim()),
                StringComparer.OrdinalIgnoreCase);
            HashSet<string> localIds = new HashSet<string>(
                localSets.Select(set => set.Id), StringComparer.Ordinal);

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
                    ? "Equipment set"
                    : normalized.Name.Trim();
            }

            string finalName = hasExplicitName && !localNames.Contains(baseName)
                ? baseName
                : EquipmentSetNaming.ImportedCopyName(baseName, localNames);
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
            EquipmentSet copy = normalized.Clone();
            copy.Id = freshId;
            copy.Name = finalName;
            copy.Normalize();
            copy.SchemaVersion = EquipmentSet.CurrentSchemaVersion;

            List<EquipmentSet> beforeSets = localStore.LoadAll();
            Dictionary<string, string> beforeMap =
                new Dictionary<string, string>(StringComparer.Ordinal);
            if (localConfig.WorkTypeEquipmentSetMap != null)
            {
                foreach (KeyValuePair<string, string> entry in
                    localConfig.WorkTypeEquipmentSetMap)
                {
                    beforeMap[entry.Key] = entry.Value;
                }
            }

            DateTime now = utcNow != null ? utcNow() : DateTime.UtcNow;
            if (!TryWritePreImportBackup(beforeSets, now, out string backupPath,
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
                        "Could not save the imported equipment set to the save-local store.");
                }
                EquipmentSet? stored = localStore.TryLoadById(copy.Id);
                result.Success = true;
                result.ErrorCode = SnapshotTransferCode.None;
                result.Message = "";
                result.LocalSet = stored ?? copy.Clone();
                return result;
            }
            catch (Exception exception)
            {
                RestoreLocal(localConfig, beforeSets, beforeMap);
                return Fail(result, SnapshotTransferCode.ImportFailed,
                    "Could not apply the imported equipment set: " + exception.Message);
            }
        }

        public ReplaceEquipmentSetResult ReplaceLocalTagContent(
            SaveEquipmentConfig? localConfig,
            string? targetLocalId,
            string? globalSourceId,
            bool confirmReplace,
            Func<string, bool>? isDefKnown = null,
            Func<DateTime>? utcNow = null)
        {
            ReplaceEquipmentSetResult result = new ReplaceEquipmentSetResult
            {
                TargetId = (targetLocalId ?? "").Trim()
            };
            if (!confirmReplace)
            {
                return Fail(result, SnapshotTransferCode.ConfirmationRequired,
                    "Replacing local equipment set content requires confirmation.");
            }
            if (!TryLoadGlobalById(globalSourceId, out EquipmentSet? source,
                out string loadCode, out string loadMessage))
            {
                return Fail(result, loadCode, loadMessage);
            }
            result.GlobalId = source!.Id ?? "";
            result.GlobalName = source.Name ?? "";
            return ReplaceLocalTagContent(localConfig, targetLocalId, source,
                confirmReplace, isDefKnown, utcNow);
        }

        public ReplaceEquipmentSetResult ReplaceLocalTagContent(
            SaveEquipmentConfig? localConfig,
            string? targetLocalId,
            EquipmentSet? globalSource,
            bool confirmReplace,
            Func<string, bool>? isDefKnown = null,
            Func<DateTime>? utcNow = null)
        {
            ReplaceEquipmentSetResult result = new ReplaceEquipmentSetResult
            {
                TargetId = (targetLocalId ?? "").Trim()
            };
            if (!confirmReplace)
            {
                return Fail(result, SnapshotTransferCode.ConfirmationRequired,
                    "Replacing local equipment set content requires confirmation.");
            }
            if (localConfig == null)
            {
                return Fail(result, SnapshotTransferCode.LocalUnavailable,
                    "No save-local equipment configuration is available.");
            }
            if (globalSource == null)
            {
                return Fail(result, SnapshotTransferCode.InvalidSource,
                    "No global equipment set was provided to replace from.");
            }
            result.GlobalId = globalSource.Id ?? "";
            result.GlobalName = globalSource.Name ?? "";

            SaveEquipmentConfigLocalStore localStore =
                new SaveEquipmentConfigLocalStore(localConfig);
            EquipmentSet? target = localStore.TryLoadById(targetLocalId);
            if (target == null)
            {
                return Fail(result, SnapshotTransferCode.TargetNotFound,
                    "Local equipment set '" + result.TargetId + "' was not found.");
            }
            result.TargetId = target.Id ?? "";
            result.TargetName = target.Name ?? "";

            SnapshotValidationResult validation = ValidateSet(globalSource, isDefKnown);
            result.Warnings.AddRange(validation.Warnings);
            if (!validation.IsValid || validation.Sets.Count == 0)
            {
                return Fail(result, SnapshotTransferCode.GlobalInvalid,
                    FirstValidationMessage(validation, "Global equipment set is invalid."));
            }

            EquipmentSet content = validation.Sets[0].Clone();
            content.Id = target.Id ?? "";
            content.Name = target.Name ?? "";
            content.Normalize();
            content.SchemaVersion = EquipmentSet.CurrentSchemaVersion;

            List<EquipmentSet> beforeSets = localStore.LoadAll();
            Dictionary<string, string> beforeMap =
                new Dictionary<string, string>(StringComparer.Ordinal);
            if (localConfig.WorkTypeEquipmentSetMap != null)
            {
                foreach (KeyValuePair<string, string> entry in
                    localConfig.WorkTypeEquipmentSetMap)
                {
                    beforeMap[entry.Key] = entry.Value;
                }
            }

            DateTime now = utcNow != null ? utcNow() : DateTime.UtcNow;
            if (!TryWritePreImportBackup(beforeSets, now, out string backupPath,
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
                        "Could not save the replaced local equipment set content.");
                }
                EquipmentSet? stored = localStore.TryLoadById(target.Id);
                result.Success = true;
                result.ErrorCode = SnapshotTransferCode.None;
                result.Message = "";
                result.LocalSet = stored ?? content.Clone();
                return result;
            }
            catch (Exception exception)
            {
                RestoreLocal(localConfig, beforeSets, beforeMap);
                return Fail(result, SnapshotTransferCode.ReplaceFailed,
                    "Could not apply the replaced equipment set content: "
                    + exception.Message);
            }
        }

        private ExportEquipmentSetResult SaveGlobalRecord(
            ExportEquipmentSetResult result,
            EquipmentSet set,
            bool replaced)
        {
            bool saved = saveGlobal != null ? saveGlobal(set) : libraryStore.Save(set);
            if (!saved)
            {
                return Fail(result, SnapshotTransferCode.ExportFailed,
                    "Could not save the global equipment set record.");
            }
            result.Success = true;
            result.ErrorCode = SnapshotTransferCode.None;
            result.Message = "";
            result.Set = set.Clone();
            result.GlobalId = set.Id ?? "";
            result.GlobalName = set.Name ?? "";
            result.Path = libraryStore.PathFor(set.Id ?? "");
            result.ReplacedExisting = replaced;
            return result;
        }

        private GlobalLibraryListResult ScanLibrary(bool emitDiagnostics)
        {
            GlobalLibraryListResult result = new GlobalLibraryListResult();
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
                    if (EquipmentSetJsonStore.TryReadExact(path, out EquipmentSet? set,
                        out string fileCode, out string fileMessage) && set != null)
                    {
                        result.Sets.Add(set);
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
                result.Message = "Could not read the global equipment library: "
                    + exception.Message;
                return result;
            }
            result.Sets = result.Sets
                .OrderBy(set => set.Name ?? "", StringComparer.OrdinalIgnoreCase)
                .ThenBy(set => set.Id ?? "", StringComparer.Ordinal)
                .ToList();
            return result;
        }

        private bool TryLoadGlobalById(
            string? globalId,
            out EquipmentSet? set,
            out string errorCode,
            out string errorMessage)
        {
            set = null;
            errorCode = SnapshotTransferCode.None;
            errorMessage = "";
            string key = (globalId ?? "").Trim();
            if (key.Length == 0)
            {
                errorCode = SnapshotTransferCode.GlobalNotFound;
                errorMessage = "A global equipment set id is required.";
                return false;
            }
            string path = libraryStore.PathFor(key);
            if (EquipmentSetJsonStore.TryReadExact(path, out set,
                out string fileCode, out string fileMessage) && set != null)
            {
                return true;
            }
            if (string.Equals(fileCode, "missing", StringComparison.Ordinal))
            {
                errorCode = SnapshotTransferCode.GlobalNotFound;
                errorMessage = "Global equipment set '" + key + "' was not found.";
                return false;
            }
            errorCode = MapFileErrorCode(fileCode);
            errorMessage = fileMessage;
            return false;
        }

        private bool TryWritePreImportBackup(
            List<EquipmentSet> localSets,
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
                SnapshotEnvelope envelope = new SnapshotEnvelope
                {
                    Format = SnapshotEnvelope.CurrentFormat,
                    SchemaVersion = SnapshotEnvelope.CurrentSchemaVersion,
                    ExportedUtc = utc.ToString("o", CultureInfo.InvariantCulture),
                    Source = new SnapshotSource { Kind = "pre-import-backup" },
                    Objects = localSets
                        .Where(set => set != null)
                        .Select(set => new SnapshotObject
                        {
                            Kind = SnapshotObject.EquipmentSetKind,
                            SchemaVersion = EquipmentSet.CurrentSchemaVersion,
                            Data = set.Clone()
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

        private static SnapshotValidationResult ValidateSet(
            EquipmentSet source,
            Func<string, bool>? isDefKnown)
        {
            SnapshotEnvelope envelope = new SnapshotEnvelope
            {
                Format = SnapshotEnvelope.CurrentFormat,
                SchemaVersion = SnapshotEnvelope.CurrentSchemaVersion,
                ExportedUtc = "",
                Objects = new List<SnapshotObject>
                {
                    new SnapshotObject
                    {
                        Kind = SnapshotObject.EquipmentSetKind,
                        SchemaVersion = source.SchemaVersion,
                        Data = source.Clone()
                    }
                }
            };
            return isDefKnown != null
                ? EquipmentSetSnapshotRules.Validate(envelope, isDefKnown)
                : EquipmentSetSnapshotRules.Validate(envelope);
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

        private static void RestoreLocal(
            SaveEquipmentConfig config,
            List<EquipmentSet> sets,
            Dictionary<string, string> map)
        {
            config.EquipmentSets = sets
                .Where(set => set != null)
                .Select(set => set.Clone())
                .ToList();
            config.WorkTypeEquipmentSetMap =
                new Dictionary<string, string>(map, StringComparer.Ordinal);
        }

        private static string FirstValidationMessage(
            SnapshotValidationResult validation,
            string fallback)
        {
            return validation.Errors.Count > 0
                ? string.Join(" ", validation.Errors.Select(error => error.Message))
                : fallback;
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
            string message) where T : EquipmentSetTransferResult
        {
            result.Success = false;
            result.ErrorCode = code;
            result.Message = message;
            return result;
        }

        private static T FailName<T>(
            T result,
            SaveNameValidation validation) where T : EquipmentSetTransferResult
        {
            result.NameError = validation.Error;
            return Fail(result, SnapshotTransferCode.InvalidName,
                "Equipment set name is invalid (" + validation.Reason + ").");
        }
    }
}
