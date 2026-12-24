using System;
using OrderedWork.Config;
using OrderedWork.Core;
using Verse;

namespace OrderedWork.Services
{
    /// <summary>
    /// T6 RimWorld adapter for equipment-set tag export/import/replace. Uses the
    /// fixed global library folder (<see cref="EquipmentSetStore.LibraryDirectoryPath"/>)
    /// and the fixed backups folder (<see cref="WorkConfigPaths.BackupsDirectory"/>);
    /// the pure service owns validation, naming, backup and file mechanics.
    /// </summary>
    public static class EquipmentConfigSnapshotService
    {
        private const int TransferLogKey = 817260;

        public static GlobalLibraryListResult ListGlobalLibrary()
        {
            EquipmentSetSnapshotService service = CreateService();
            return service.ListGlobalLibrary();
        }

        public static ExportEquipmentSetResult ExportTagToGlobal(
            EquipmentSet? source,
            string? requestedName = null,
            string? replaceGlobalId = null)
        {
            EquipmentSetSnapshotService service = CreateService();
            ExportEquipmentSetResult result = service.ExportTagToGlobal(
                source, requestedName, replaceGlobalId);
            if (!result.Success)
            {
                LogFailure("export", result);
            }
            return result;
        }

        public static ExportEquipmentSetResult ExportTagToGlobal(
            SnapshotEnvelope? snapshot,
            string? requestedName = null,
            string? replaceGlobalId = null)
        {
            EquipmentSetSnapshotService service = CreateService();
            ExportEquipmentSetResult result = service.ExportTagToGlobal(
                snapshot, requestedName, replaceGlobalId);
            if (!result.Success)
            {
                LogFailure("export", result);
            }
            return result;
        }

        public static ImportEquipmentSetResult ImportTagFromGlobal(
            string? globalId,
            string? requestedName = null,
            Func<string, bool>? isDefKnown = null)
        {
            EquipmentSetSnapshotService service = CreateService();
            SaveEquipmentConfig? localConfig =
                EquipmentSetStore.TryGetLocalEquipmentConfig();
            ImportEquipmentSetResult result = service.ImportTagFromGlobal(
                localConfig, globalId, requestedName,
                isDefKnown ?? EquipmentDefRules.HasThingDef);
            if (result.Success)
            {
                EquipmentSetStore.NotifyLocalChanged();
            }
            else
            {
                LogFailure("import", result);
            }
            return result;
        }

        public static ReplaceEquipmentSetResult ReplaceLocalTagContent(
            string? targetLocalId,
            string? globalSourceId,
            bool confirmReplace,
            Func<string, bool>? isDefKnown = null)
        {
            EquipmentSetSnapshotService service = CreateService();
            SaveEquipmentConfig? localConfig =
                EquipmentSetStore.TryGetLocalEquipmentConfig();
            ReplaceEquipmentSetResult result = service.ReplaceLocalTagContent(
                localConfig, targetLocalId, globalSourceId, confirmReplace,
                isDefKnown ?? EquipmentDefRules.HasThingDef);
            CompleteReplace(result);
            return result;
        }

        public static ReplaceEquipmentSetResult ReplaceLocalTagContent(
            string? targetLocalId,
            EquipmentSet? globalSource,
            bool confirmReplace,
            Func<string, bool>? isDefKnown = null)
        {
            EquipmentSetSnapshotService service = CreateService();
            SaveEquipmentConfig? localConfig =
                EquipmentSetStore.TryGetLocalEquipmentConfig();
            ReplaceEquipmentSetResult result = service.ReplaceLocalTagContent(
                localConfig, targetLocalId, globalSource, confirmReplace,
                isDefKnown ?? EquipmentDefRules.HasThingDef);
            CompleteReplace(result);
            return result;
        }

        private static void CompleteReplace(ReplaceEquipmentSetResult result)
        {
            if (result.Success)
            {
                EquipmentSetStore.NotifyLocalChanged();
            }
            else
            {
                LogFailure("replace", result);
            }
        }

        private static EquipmentSetSnapshotService CreateService()
        {
            return new EquipmentSetSnapshotService(
                EquipmentSetStore.LibraryDirectoryPath,
                WorkConfigPaths.BackupsDirectory,
                message => Log.Warning(message),
                message => Log.ErrorOnce(message, TransferLogKey),
                EquipmentSetStore.SaveLibrary);
        }

        private static void LogFailure(string operation, EquipmentSetTransferResult result)
        {
            if (result.Success)
            {
                return;
            }
            string message = "[Ordered Work] Equipment " + operation
                + " failed (" + result.ErrorCode + "): " + result.Message;
            if (result.ErrorCode == SnapshotTransferCode.GlobalInvalid
                || result.ErrorCode == SnapshotTransferCode.UnsupportedSchema
                || result.ErrorCode == SnapshotTransferCode.ExportFailed
                || result.ErrorCode == SnapshotTransferCode.ImportFailed
                || result.ErrorCode == SnapshotTransferCode.ReplaceFailed
                || result.ErrorCode == SnapshotTransferCode.BackupFailed)
            {
                Log.ErrorOnce(message, TransferLogKey);
            }
            else
            {
                Log.Warning(message);
            }
        }
    }
}
