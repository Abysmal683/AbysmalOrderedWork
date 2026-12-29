using System;
using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Localization;
using RimWorld;
using Verse;

namespace AbysmalOrderedWork.UI
{
    /// <summary>
    /// Shared scheduler transfer UI helpers: localized error text, temporary
    /// reject alerts, failure logging and missing-def warning summaries.
    /// Mirrors the equipment transfer helper contract for scheduler presets.
    /// </summary>
    internal static class ScheduleTransferUi
    {
        public static string ErrorKey(string? code)
        {
            switch (code ?? "")
            {
                case SnapshotTransferCode.InvalidSource:
                    return "AbysmalOrderedWork.Schedule.Transfer.Error.InvalidSource";
                case SnapshotTransferCode.InvalidName:
                    return "AbysmalOrderedWork.Schedule.Transfer.Error.InvalidName";
                case SnapshotTransferCode.NameConflict:
                    return "AbysmalOrderedWork.Schedule.Transfer.Error.NameConflict";
                case SnapshotTransferCode.GlobalInvalid:
                    return "AbysmalOrderedWork.Schedule.Transfer.Error.GlobalInvalid";
                case SnapshotTransferCode.UnsupportedSchema:
                    return "AbysmalOrderedWork.Schedule.Transfer.Error.UnsupportedSchema";
                case SnapshotTransferCode.GlobalNotFound:
                    return "AbysmalOrderedWork.Schedule.Transfer.Error.GlobalNotFound";
                case SnapshotTransferCode.LocalUnavailable:
                    return "AbysmalOrderedWork.Schedule.Transfer.Error.LocalUnavailable";
                case SnapshotTransferCode.TargetNotFound:
                    return "AbysmalOrderedWork.Schedule.Transfer.Error.TargetNotFound";
                case SnapshotTransferCode.BackupFailed:
                    return "AbysmalOrderedWork.Schedule.Transfer.Error.BackupFailed";
                case SnapshotTransferCode.DeleteFailed:
                    return "AbysmalOrderedWork.Schedule.Transfer.Error.DeleteFailed";
                default:
                    return "AbysmalOrderedWork.Schedule.Transfer.Error.Failed";
            }
        }

        public static string ErrorMessage(SchedulePresetTransferResult? result)
        {
            return ErrorMessage(result != null ? result.ErrorCode : "");
        }

        public static string ErrorMessage(string? code)
        {
            string key = ErrorKey(code);
            string fallback = key.EndsWith("InvalidName", StringComparison.Ordinal)
                ? "The name is not valid."
                : "The operation failed.";
            return AbysmalOrderedWorkText.T(key, fallback);
        }

        public static void ShowFailure(string operation,
            SchedulePresetTransferResult? result)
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
            Log.Warning("[Abysmal Ordered Work] Schedule " + (operation ?? "transfer")
                + " failed (" + (errorCode ?? "") + "): " + (message ?? ""));
        }

        public static bool ReportGlobalLibraryRead(
            ScheduleGlobalLibraryListResult? result, out string notice)
        {
            notice = "";
            if (result == null || !result.Success)
            {
                notice = AbysmalOrderedWorkText.T(
                    "AbysmalOrderedWork.Schedule.Import.GlobalListFailed",
                    "The global schedule preset library could not be read.");
                Messages.Message(notice, MessageTypeDefOf.RejectInput, false);
                Log.Warning("[Abysmal Ordered Work] Global schedule library list failed ("
                    + (result != null ? result.ErrorCode : "") + "): "
                    + (result != null ? result.Message : ""));
                return false;
            }
            if (result.Diagnostics != null && result.Diagnostics.Count > 0)
            {
                notice = string.Format(AbysmalOrderedWorkText.T(
                    "AbysmalOrderedWork.Schedule.Import.GlobalListInvalid",
                    "Some global schedule preset files are unreadable or invalid ({0}); they were skipped."),
                    result.Diagnostics.Count);
                Messages.Message(notice, MessageTypeDefOf.RejectInput, false);
                Log.Warning("[Abysmal Ordered Work] Global schedule library contains "
                    + result.Diagnostics.Count + " unreadable or invalid file(s).");
            }
            return true;
        }

        public static void NotifyGlobalLibraryChanged(Action? onChanged)
        {
            LoadedModManager.GetMod<AbysmalOrderedWorkMod>()?.InvalidateAutoImportUiCaches();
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
            return string.Format(AbysmalOrderedWorkText.T(
                "AbysmalOrderedWork.Schedule.Import.MissingDefs",
                "Missing defs kept as text: {0}"), string.Join(", ", names));
        }
    }
}
