using System;
using AbysmalOrderedWork.Config;
using AbysmalOrderedWork.Core;
using RimWorld;
using Verse;

namespace AbysmalOrderedWork.Services
{
    /// <summary>
    /// T9 RimWorld adapter for focus preset export/import/replace. Uses the fixed
    /// global focus library folder (<see cref="WorkFocusPresetStore.LibraryDirectoryPath"/>)
    /// and the fixed backups folder (<see cref="WorkConfigPaths.BackupsDirectory"/>);
    /// the pure service owns validation, naming, backup and file mechanics.
    /// </summary>
    public static class FocusConfigSnapshotService
    {
        private const int TransferLogKey = 817262;

        public static FocusGlobalLibraryListResult ListGlobalLibrary()
        {
            FocusPresetSnapshotService service = CreateService();
            return service.ListGlobalLibrary();
        }

        public static bool TryLoadGlobalPreset(string? globalId,
            out FocusPresetData? preset, out string errorCode,
            out string errorMessage)
        {
            FocusPresetSnapshotService service = CreateService();
            return service.TryLoadGlobalPreset(globalId, out preset, out errorCode,
                out errorMessage);
        }

        public static ExportFocusPresetResult CreateGlobalPreset(
            FocusPresetData? source,
            string? requestedName = null)
        {
            FocusPresetSnapshotService service = CreateService();
            ExportFocusPresetResult result = service.CreateGlobalPreset(
                source, requestedName, FocusDefKnown);
            if (!result.Success)
            {
                LogFailure("create", result);
            }
            return result;
        }

        public static ExportFocusPresetResult UpdateGlobalPreset(
            string? targetGlobalId,
            FocusPresetData? source,
            string? requestedName = null)
        {
            FocusPresetSnapshotService service = CreateService();
            ExportFocusPresetResult result = service.UpdateGlobalPreset(
                targetGlobalId, source, requestedName, FocusDefKnown);
            if (!result.Success)
            {
                LogFailure("update", result);
            }
            return result;
        }

        public static bool DeleteGlobalPreset(string? globalId, out string errorCode,
            out string errorMessage)
        {
            FocusPresetSnapshotService service = CreateService();
            bool deleted = service.DeleteGlobalPreset(globalId, out errorCode,
                out errorMessage);
            if (!deleted)
            {
                LogFailure("delete", errorCode, errorMessage);
            }
            return deleted;
        }

        public static ReplaceFocusPresetResult ReplaceGlobalPresetContent(
            string? targetGlobalId,
            string? sourceGlobalId,
            bool confirmReplace)
        {
            FocusPresetSnapshotService service = CreateService();
            ReplaceFocusPresetResult result = service.ReplaceGlobalPresetContent(
                targetGlobalId, sourceGlobalId, confirmReplace, FocusDefKnown);
            if (!result.Success)
            {
                LogFailure("replace-global", result);
            }
            return result;
        }

        public static ExportFocusPresetResult ExportPresetToGlobal(
            WorkFocusPreset? source,
            string? requestedName = null,
            string? replaceGlobalId = null)
        {
            FocusPresetSnapshotService service = CreateService();
            ExportFocusPresetResult result = service.ExportPresetToGlobal(
                WorkFocusPresetStore.ToData(source), requestedName, replaceGlobalId,
                FocusDefKnown);
            if (!result.Success)
            {
                LogFailure("export", result);
            }
            return result;
        }

        public static ImportFocusPresetResult ImportPresetFromGlobal(
            string? globalId,
            string? requestedName = null)
        {
            FocusPresetSnapshotService service = CreateService();
            SaveFocusConfig? localConfig =
                WorkFocusPresetStore.TryGetLocalFocusConfig();
            ImportFocusPresetResult result = service.ImportPresetFromGlobal(
                localConfig, globalId, requestedName, FocusDefKnown);
            if (result.Success)
            {
                WorkFocusPresetStore.NotifyLocalChanged();
            }
            else
            {
                LogFailure("import", result);
            }
            return result;
        }

        public static ReplaceFocusPresetResult ReplaceLocalPresetContent(
            string? targetLocalId,
            string? globalSourceId,
            bool confirmReplace)
        {
            FocusPresetSnapshotService service = CreateService();
            SaveFocusConfig? localConfig =
                WorkFocusPresetStore.TryGetLocalFocusConfig();
            ReplaceFocusPresetResult result = service.ReplaceLocalPresetContent(
                localConfig, targetLocalId, globalSourceId, confirmReplace,
                FocusDefKnown);
            if (result.Success)
            {
                WorkFocusPresetStore.NotifyLocalChanged();
            }
            else
            {
                LogFailure("replace", result);
            }
            return result;
        }

        private static bool FocusDefKnown(string? defName)
        {
            return DefDatabase<WorkTypeDef>.GetNamedSilentFail(defName) != null;
        }

        private static FocusPresetSnapshotService CreateService()
        {
            return new FocusPresetSnapshotService(
                WorkFocusPresetStore.LibraryDirectoryPath,
                WorkConfigPaths.BackupsDirectory,
                message => Log.Warning(message),
                message => Log.ErrorOnce(message, TransferLogKey),
                data => WorkFocusPresetStore.SaveLibrary(WorkFocusPresetStore.ToPreset(data)),
                WorkFocusPresetStore.DeleteLibrary);
        }

        private static void LogFailure(string operation,
            FocusPresetTransferResult result)
        {
            if (result.Success)
            {
                return;
            }
            LogFailure(operation, result.ErrorCode, result.Message);
        }

        private static void LogFailure(string operation, string? errorCode,
            string? message)
        {
            string code = errorCode ?? "";
            string text = "[Abysmal Ordered Work] Focus " + operation
                + " failed (" + code + "): " + (message ?? "");
            if (code == SnapshotTransferCode.GlobalInvalid
                || code == SnapshotTransferCode.UnsupportedSchema
                || code == SnapshotTransferCode.ExportFailed
                || code == SnapshotTransferCode.ImportFailed
                || code == SnapshotTransferCode.ReplaceFailed
                || code == SnapshotTransferCode.DeleteFailed
                || code == SnapshotTransferCode.BackupFailed)
            {
                Log.ErrorOnce(text, TransferLogKey);
            }
            else
            {
                Log.Warning(text);
            }
        }
    }
}
