using System;
using System.Globalization;
using OrderedWork.Core;
using OrderedWork.Localization;

namespace OrderedWork.UI
{
    /// <summary>
    /// Shared localized helpers for the named global config snapshot dialogs:
    /// structured error messages, row metadata and row tooltips.
    /// </summary>
    public static class GlobalConfigUi
    {
        public static string ErrorMessage(string? code)
        {
            switch (code ?? "")
            {
                case GlobalConfigCode.MissingFile:
                    return OrderedWorkText.T(
                        "OrderedWork.Config.GlobalConfig.Error.MissingFile",
                        "The global config snapshot was not found at the fixed folder; nothing changed.");
                case GlobalConfigCode.Unreadable:
                    return OrderedWorkText.T(
                        "OrderedWork.Config.GlobalConfig.Error.Unreadable",
                        "The global config snapshot could not be read; nothing changed.");
                case GlobalConfigCode.InvalidFormat:
                    return OrderedWorkText.T(
                        "OrderedWork.Config.GlobalConfig.Error.InvalidFormat",
                        "The file is not a valid Ordered Work global config snapshot; nothing changed.");
                case GlobalConfigCode.FutureSchema:
                    return OrderedWorkText.T(
                        "OrderedWork.Config.GlobalConfig.Error.FutureSchema",
                        "The global config snapshot was written by a newer schema version; nothing changed.");
                case GlobalConfigCode.UnsupportedSchema:
                    return OrderedWorkText.T(
                        "OrderedWork.Config.GlobalConfig.Error.UnsupportedSchema",
                        "The global config snapshot schema version is not supported; nothing changed.");
                case GlobalConfigCode.MissingSection:
                    return OrderedWorkText.T(
                        "OrderedWork.Config.GlobalConfig.Error.MissingSection",
                        "The global config snapshot is missing a required section; nothing changed.");
                case GlobalConfigCode.InvalidSection:
                    return OrderedWorkText.T(
                        "OrderedWork.Config.GlobalConfig.Error.InvalidSection",
                        "A section of the global config snapshot is empty or invalid; nothing changed.");
                case GlobalConfigCode.InvalidName:
                    return OrderedWorkText.T(
                        "OrderedWork.Config.GlobalConfig.Error.InvalidName",
                        "The global config snapshot name is not valid; nothing changed.");
                case GlobalConfigCode.ListFailed:
                    return OrderedWorkText.T(
                        "OrderedWork.Config.GlobalConfig.Error.ListFailed",
                        "The fixed global config snapshots folder could not be read. Check the log.");
                case GlobalConfigCode.ConfirmationRequired:
                    return OrderedWorkText.T(
                        "OrderedWork.Config.GlobalConfig.Error.ConfirmationRequired",
                        "Confirmation is required before overwriting or importing the global config.");
                case GlobalConfigCode.BackupFailed:
                    return OrderedWorkText.T(
                        "OrderedWork.Config.GlobalConfig.Error.BackupFailed",
                        "The pre-import backup could not be written; nothing changed.");
                case GlobalConfigCode.ExportFailed:
                    return OrderedWorkText.T(
                        "OrderedWork.Config.GlobalConfig.Error.ExportFailed",
                        "The global config could not be exported. Check the log.");
                case GlobalConfigCode.ImportFailed:
                    return OrderedWorkText.T(
                        "OrderedWork.Config.GlobalConfig.Error.ImportFailed",
                        "The global config could not be imported. Check the log.");
                default:
                    return OrderedWorkText.T(
                        "OrderedWork.Config.GlobalConfig.Error.Failed",
                        "The global config operation failed.");
            }
        }

        public static string SnapshotDetail(GlobalConfigSnapshotEntry entry)
        {
            if (entry == null)
            {
                return "";
            }
            if (!entry.Valid)
            {
                string code = string.IsNullOrEmpty(entry.ErrorCode)
                    ? GlobalConfigCode.InvalidFormat
                    : entry.ErrorCode;
                return string.Format(OrderedWorkText.T(
                        "OrderedWork.Config.GlobalConfig.Snapshot.Invalid",
                        "Invalid: {0}"),
                    ErrorMessage(code));
            }
            return string.Format(OrderedWorkText.T(
                    "OrderedWork.Config.GlobalConfig.Snapshot.Meta",
                    "{0} · {1} profiles · {2} sets · {3} schedules · {4} focus · {5} work"),
                FormatDate(entry.ExportedUtc), entry.ProfileCount, entry.EquipmentSetCount,
                entry.SchedulePresetCount, entry.FocusPresetCount, entry.WorkPresetCount);
        }

        public static string EntryTooltip(GlobalConfigSnapshotEntry entry)
        {
            if (entry == null)
            {
                return "";
            }
            string tip = (entry.Name ?? "") + "\n" + SnapshotDetail(entry);
            if (!string.IsNullOrEmpty(entry.Path))
            {
                tip += "\n" + entry.Path;
            }
            if (!entry.Valid && !string.IsNullOrEmpty(entry.Message))
            {
                tip += "\n" + entry.Message;
            }
            return tip;
        }

        public static string ImportTooltip(GlobalConfigSnapshotEntry entry)
        {
            return EntryTooltip(entry) + "\n" + OrderedWorkText.T(
                "OrderedWork.Config.GlobalConfig.ImportPicker.RowHint",
                "Click or press Enter to import this snapshot.");
        }

        public static string InvalidRowLabel(GlobalConfigSnapshotEntry entry)
        {
            string code = entry == null || string.IsNullOrEmpty(entry.ErrorCode)
                ? GlobalConfigCode.InvalidFormat
                : entry.ErrorCode;
            return string.Format(OrderedWorkText.T(
                    "OrderedWork.Config.GlobalConfig.ImportPicker.Invalid",
                    "Invalid: {0}"),
                ErrorMessage(code));
        }

        private static string FormatDate(string? exportedUtc)
        {
            string raw = (exportedUtc ?? "").Trim();
            if (raw.Length > 0
                && DateTime.TryParse(raw, CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind, out DateTime parsed))
            {
                return parsed.ToLocalTime().ToString("yyyy-MM-dd HH:mm",
                    CultureInfo.InvariantCulture);
            }
            return OrderedWorkText.T(
                "OrderedWork.Config.GlobalConfig.Snapshot.NoDate", "No date");
        }
    }
}
