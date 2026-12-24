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
    /// Shared focus transfer UI helpers: localized error text, temporary
    /// reject alerts, failure logging and missing-def warning summaries.
    /// Mirrors the scheduler/equipment transfer helper contract.
    /// </summary>
    internal static class FocusTransferUi
    {
        public static string ErrorKey(string? code)
        {
            switch (code ?? "")
            {
                case SnapshotTransferCode.InvalidSource:
                    return "OrderedWork.Focus.Transfer.Error.InvalidSource";
                case SnapshotTransferCode.InvalidName:
                    return "OrderedWork.Focus.Transfer.Error.InvalidName";
                case SnapshotTransferCode.NameConflict:
                    return "OrderedWork.Focus.Transfer.Error.NameConflict";
                case SnapshotTransferCode.GlobalInvalid:
                    return "OrderedWork.Focus.Transfer.Error.GlobalInvalid";
                case SnapshotTransferCode.UnsupportedSchema:
                    return "OrderedWork.Focus.Transfer.Error.UnsupportedSchema";
                case SnapshotTransferCode.GlobalNotFound:
                    return "OrderedWork.Focus.Transfer.Error.GlobalNotFound";
                case SnapshotTransferCode.LocalUnavailable:
                    return "OrderedWork.Focus.Transfer.Error.LocalUnavailable";
                case SnapshotTransferCode.TargetNotFound:
                    return "OrderedWork.Focus.Transfer.Error.TargetNotFound";
                case SnapshotTransferCode.BackupFailed:
                    return "OrderedWork.Focus.Transfer.Error.BackupFailed";
                case SnapshotTransferCode.DeleteFailed:
                    return "OrderedWork.Focus.Transfer.Error.DeleteFailed";
                default:
                    return "OrderedWork.Focus.Transfer.Error.Failed";
            }
        }

        public static string ErrorMessage(FocusPresetTransferResult? result)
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

        public static void ShowFailure(string operation,
            FocusPresetTransferResult? result)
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
            Log.Warning("[Ordered Work] Focus " + (operation ?? "transfer")
                + " failed (" + (errorCode ?? "") + "): " + (message ?? ""));
        }

        public static void NotifyGlobalLibraryChanged(Action? onChanged)
        {
            LoadedModManager.GetMod<OrderedWorkMod>()?.InvalidateAutoImportUiCaches();
            onChanged?.Invoke();
        }

        public static bool ReportGlobalLibraryRead(
            FocusGlobalLibraryListResult? result, out string notice)
        {
            notice = "";
            if (result == null || !result.Success)
            {
                notice = OrderedWorkText.T(
                    "OrderedWork.Focus.Import.GlobalListFailed",
                    "The global focus preset library could not be read.");
                Messages.Message(notice, MessageTypeDefOf.RejectInput, false);
                Log.Warning("[Ordered Work] Global focus library list failed ("
                    + (result != null ? result.ErrorCode : "") + "): "
                    + (result != null ? result.Message : ""));
                return false;
            }
            if (result.Diagnostics != null && result.Diagnostics.Count > 0)
            {
                notice = string.Format(OrderedWorkText.T(
                    "OrderedWork.Focus.Import.GlobalListInvalid",
                    "Some global focus preset files are unreadable or invalid ({0}); they were skipped."),
                    result.Diagnostics.Count);
                Messages.Message(notice, MessageTypeDefOf.RejectInput, false);
                Log.Warning("[Ordered Work] Global focus library contains "
                    + result.Diagnostics.Count + " unreadable or invalid file(s).");
            }
            return true;
        }

        public static string MissingDefWarning(IEnumerable<SnapshotWarning>? warnings)
        {
            if (warnings == null)
            {
                return "";
            }
            List<string> names = warnings
                .Where(warning => warning != null
                    && string.Equals(warning.Code, SnapshotCode.MissingDef,
                        StringComparison.Ordinal)
                    && !string.IsNullOrWhiteSpace(warning.DefName))
                .Select(warning => warning.DefName!.Trim())
                .Distinct(StringComparer.Ordinal)
                .ToList();
            if (names.Count == 0)
            {
                return "";
            }
            return string.Format(OrderedWorkText.T(
                "OrderedWork.Focus.Import.MissingDefs",
                "Missing defs kept as text: {0}"), string.Join(", ", names));
        }
    }
}
