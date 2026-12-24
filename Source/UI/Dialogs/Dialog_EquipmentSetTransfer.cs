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
                default:
                    return "OrderedWork.Equipment.Transfer.Error.Failed";
            }
        }

        public static string ErrorMessage(EquipmentSetTransferResult result)
        {
            string key = ErrorKey(result != null ? result.ErrorCode : "");
            string fallback = key.EndsWith("InvalidName", StringComparison.Ordinal)
                ? "The name is not valid."
                : "The operation failed.";
            return OrderedWorkText.T(key, fallback);
        }

        public static void ShowFailure(string operation, EquipmentSetTransferResult result)
        {
            string message = ErrorMessage(result);
            Messages.Message(message, MessageTypeDefOf.RejectInput, false);
            Log.Warning("[Ordered Work] Equipment " + (operation ?? "transfer")
                + " failed (" + (result != null ? result.ErrorCode : "") + "): "
                + (result != null ? result.Message : ""));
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
