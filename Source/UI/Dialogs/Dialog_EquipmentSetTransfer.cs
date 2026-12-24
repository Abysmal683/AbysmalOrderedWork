using System;
using System.Collections.Generic;
using System.Linq;
using OrderedWork.Core;
using OrderedWork.Localization;
using RimWorld;
using Verse;

namespace OrderedWork.UI
{
    /// <summary>
    /// Shared transfer UI helpers: localized error text, temporary reject
    /// alerts, failure logging and missing-def warning summaries.
    /// </summary>
    internal static class EquipmentTransferUi
    {
        public static string ErrorKey(string? code)
        {
            switch (code ?? "")
            {
                case SnapshotTransferCode.InvalidName:
                    return "OrderedWork.Equipment.Transfer.Error.InvalidName";
                case SnapshotTransferCode.NameConflict:
                    return "OrderedWork.Equipment.Transfer.Error.NameConflict";
                case SnapshotTransferCode.GlobalInvalid:
                    return "OrderedWork.Equipment.Transfer.Error.GlobalInvalid";
                case SnapshotTransferCode.UnsupportedSchema:
                    return "OrderedWork.Equipment.Transfer.Error.UnsupportedSchema";
                case SnapshotTransferCode.GlobalNotFound:
                    return "OrderedWork.Equipment.Transfer.Error.GlobalNotFound";
                case SnapshotTransferCode.LocalUnavailable:
                    return "OrderedWork.Equipment.Transfer.Error.LocalUnavailable";
                case SnapshotTransferCode.TargetNotFound:
                    return "OrderedWork.Equipment.Transfer.Error.TargetNotFound";
                case SnapshotTransferCode.BackupFailed:
                    return "OrderedWork.Equipment.Transfer.Error.BackupFailed";
                case SnapshotTransferCode.DeleteFailed:
                    return "OrderedWork.Equipment.Transfer.Error.DeleteFailed";
                default:
                    return "OrderedWork.Equipment.Transfer.Error.Failed";
            }
        }

        public static string ErrorMessage(EquipmentSetTransferResult result)
        {
            return ErrorMessage(result != null ? result.ErrorCode : "");
        }

        public static string ErrorMessage(string? code)
        {
            string key = ErrorKey(code);
            string fallback = key.EndsWith("InvalidName", StringComparison.Ordinal)
                ? "The name is not valid."
                : "The operation failed.";
            return OrderedWorkText.T(key, fallback);
        }

        public static void ShowFailure(string operation, EquipmentSetTransferResult result)
        {
            if (result == null)
            {
                ShowFailure(operation, "", "");
                return;
            }
            ShowFailure(operation, result.ErrorCode, result.Message);
        }

        public static void ShowFailure(string operation, string? errorCode,
            string? message)
        {
            string resultMessage = ErrorMessage(errorCode);
            Messages.Message(resultMessage, MessageTypeDefOf.RejectInput, false);
            Log.Warning("[Ordered Work] Equipment " + (operation ?? "transfer")
                + " failed (" + (errorCode ?? "") + "): " + (message ?? ""));
        }

        public static bool ReportGlobalLibraryRead(GlobalLibraryListResult? result,
            out string notice)
        {
            notice = "";
            if (result == null || !result.Success)
            {
                notice = OrderedWorkText.T("OrderedWork.Equipment.Import.GlobalListFailed",
                    "The global tag library could not be read.");
                Messages.Message(notice, MessageTypeDefOf.RejectInput, false);
                Log.Warning("[Ordered Work] Global tag library list failed ("
                    + (result != null ? result.ErrorCode : "") + "): "
                    + (result != null ? result.Message : ""));
                return false;
            }
            if (result.Diagnostics != null && result.Diagnostics.Count > 0)
            {
                notice = string.Format(OrderedWorkText.T(
                    "OrderedWork.Equipment.Import.GlobalListInvalid",
                    "Some global tag files are unreadable or invalid ({0}); they were skipped."),
                    result.Diagnostics.Count);
                Messages.Message(notice, MessageTypeDefOf.RejectInput, false);
                Log.Warning("[Ordered Work] Global tag library contains "
                    + result.Diagnostics.Count + " unreadable or invalid file(s).");
            }
            return true;
        }

        public static void NotifyGlobalLibraryChanged(Action? onChanged)
        {
            LoadedModManager.GetMod<OrderedWorkMod>()?.InvalidateAutoImportUiCaches();
            onChanged?.Invoke();
        }

        public static string MissingDefWarning(IEnumerable<SnapshotWarning>? warnings)
        {
            if (warnings == null)
            {
                return "";
            }
            List<string> names = warnings
                .Where(warning => warning != null
                    && string.Equals(warning.Code, SnapshotCode.MissingDef, StringComparison.Ordinal)
                    && !string.IsNullOrWhiteSpace(warning.DefName))
                .Select(warning => warning.DefName!.Trim())
                .Distinct(StringComparer.Ordinal)
                .ToList();
            if (names.Count == 0)
            {
                return "";
            }
            return string.Format(OrderedWorkText.T("OrderedWork.Equipment.Import.MissingDefs",
                "Missing defs kept as text: {0}"), string.Join(", ", names));
        }
    }
}
