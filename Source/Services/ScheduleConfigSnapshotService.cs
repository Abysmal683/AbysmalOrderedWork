using System;
using AbysmalOrderedWork.Config;
using AbysmalOrderedWork.Core;
using Verse;

namespace AbysmalOrderedWork.Services
{
    /// <summary>
    /// T8 RimWorld adapter for scheduler preset export/import/replace. Uses the
    /// fixed global scheduler library folder
    /// (<see cref="SchedulePresetStore.LibraryDirectoryPath"/>) and the fixed
    /// backups folder (<see cref="WorkConfigPaths.BackupsDirectory"/>); the pure
    /// service owns validation, naming, backup and file mechanics.
    /// </summary>
    public static class ScheduleConfigSnapshotService
    {
        private const int TransferLogKey = 817261;

        public static ScheduleGlobalLibraryListResult ListGlobalLibrary()
        {
            SchedulePresetSnapshotService service = CreateService();
            return service.ListGlobalLibrary();
        }

        public static bool TryLoadGlobalPreset(string? globalId,
            out SchedulePresetData? preset, out string errorCode,
            out string errorMessage)
        {
            SchedulePresetSnapshotService service = CreateService();
            return service.TryLoadGlobalPreset(globalId, out preset, out errorCode,
                out errorMessage);
        }

        public static ExportSchedulePresetResult CreateGlobalPreset(
            SchedulePresetData? source,
            string? requestedName = null)
        {
            SchedulePresetSnapshotService service = CreateService();
            ExportSchedulePresetResult result = service.CreateGlobalPreset(
                source, requestedName, ScheduleDefKnown);
            if (!result.Success)
            {
                LogFailure("create", result);
            }
            return result;
        }

        public static ExportSchedulePresetResult UpdateGlobalPreset(
            string? targetGlobalId,
            SchedulePresetData? source,
            string? requestedName = null)
        {
            SchedulePresetSnapshotService service = CreateService();
            ExportSchedulePresetResult result = service.UpdateGlobalPreset(
                targetGlobalId, source, requestedName, ScheduleDefKnown);
            if (!result.Success)
            {
                LogFailure("update", result);
            }
            return result;
        }

        public static bool DeleteGlobalPreset(string? globalId, out string errorCode,
            out string errorMessage)
        {
            SchedulePresetSnapshotService service = CreateService();
            bool deleted = service.DeleteGlobalPreset(globalId, out errorCode,
                out errorMessage);
            if (!deleted)
            {
                LogFailure("delete", errorCode, errorMessage);
            }
            return deleted;
        }

        public static ReplaceSchedulePresetResult ReplaceGlobalPresetContent(
            string? targetGlobalId,
            string? sourceGlobalId,
            bool confirmReplace)
        {
            SchedulePresetSnapshotService service = CreateService();
            ReplaceSchedulePresetResult result = service.ReplaceGlobalPresetContent(
                targetGlobalId, sourceGlobalId, confirmReplace, ScheduleDefKnown);
            if (!result.Success)
            {
                LogFailure("replace-global", result);
            }
            return result;
        }

        public static ExportSchedulePresetResult ExportPresetToGlobal(
            SchedulePreset? source,
            string? requestedName = null,
            string? replaceGlobalId = null)
        {
            SchedulePresetSnapshotService service = CreateService();
            ExportSchedulePresetResult result = service.ExportPresetToGlobal(
                SchedulePresetStore.ToData(source), requestedName, replaceGlobalId,
                ScheduleDefKnown);
            if (!result.Success)
            {
                LogFailure("export", result);
            }
            return result;
        }

        public static ImportSchedulePresetResult ImportPresetFromGlobal(
            string? globalId,
            string? requestedName = null)
        {
            SchedulePresetSnapshotService service = CreateService();
            SaveScheduleConfig? localConfig =
                SchedulePresetStore.TryGetLocalScheduleConfig();
            ImportSchedulePresetResult result = service.ImportPresetFromGlobal(
                localConfig, globalId, requestedName, ScheduleDefKnown);
            if (result.Success)
            {
                SchedulePresetStore.NotifyLocalChanged();
            }
            else
            {
                LogFailure("import", result);
            }
            return result;
        }

        public static ReplaceSchedulePresetResult ReplaceLocalPresetContent(
            string? targetLocalId,
            string? globalSourceId,
            bool confirmReplace)
        {
            SchedulePresetSnapshotService service = CreateService();
            SaveScheduleConfig? localConfig =
                SchedulePresetStore.TryGetLocalScheduleConfig();
            ReplaceSchedulePresetResult result = service.ReplaceLocalPresetContent(
                localConfig, targetLocalId, globalSourceId, confirmReplace,
                ScheduleDefKnown);
            if (result.Success)
            {
                SchedulePresetStore.NotifyLocalChanged();
            }
            else
            {
                LogFailure("replace", result);
            }
            return result;
        }

        private static bool ScheduleDefKnown(string? defName)
        {
            return SchedulePolicyResolver.ResolveDef(defName) != null;
        }

        private static SchedulePresetSnapshotService CreateService()
        {
            return new SchedulePresetSnapshotService(
                SchedulePresetStore.LibraryDirectoryPath,
                WorkConfigPaths.BackupsDirectory,
                message => Log.Warning(message),
                message => Log.ErrorOnce(message, TransferLogKey),
                data => SchedulePresetStore.SaveLibrary(SchedulePresetStore.ToPreset(data)),
                SchedulePresetStore.DeleteLibrary);
        }

        private static void LogFailure(string operation,
            SchedulePresetTransferResult result)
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
            string text = "[Abysmal Ordered Work] Schedule " + operation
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
