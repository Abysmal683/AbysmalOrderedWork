using System.Collections.Generic;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Localization;
using AbysmalOrderedWork.UI.Layout;
using Abysmal.Framework.Core;

namespace AbysmalOrderedWork.UI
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
                    return AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.Config.GlobalConfig.Error.MissingFile",
                        "The global config snapshot was not found at the fixed folder; nothing changed.");
                case GlobalConfigCode.Unreadable:
                    return AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.Config.GlobalConfig.Error.Unreadable",
                        "The global config snapshot could not be read; nothing changed.");
                case GlobalConfigCode.InvalidFormat:
                    return AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.Config.GlobalConfig.Error.InvalidFormat",
                        "The file is not a valid Abysmal Ordered Work global config snapshot; nothing changed.");
                case GlobalConfigCode.FutureSchema:
                    return AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.Config.GlobalConfig.Error.FutureSchema",
                        "The global config snapshot was written by a newer schema version; nothing changed.");
                case GlobalConfigCode.UnsupportedSchema:
                    return AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.Config.GlobalConfig.Error.UnsupportedSchema",
                        "The global config snapshot schema version is not supported; nothing changed.");
                case GlobalConfigCode.MissingSection:
                    return AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.Config.GlobalConfig.Error.MissingSection",
                        "The global config snapshot is missing a required section; nothing changed.");
                case GlobalConfigCode.InvalidSection:
                    return AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.Config.GlobalConfig.Error.InvalidSection",
                        "A section of the global config snapshot is empty or invalid; nothing changed.");
                case GlobalConfigCode.InvalidName:
                    return AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.Config.GlobalConfig.Error.InvalidName",
                        "The global config snapshot name is not valid; nothing changed.");
                case GlobalConfigCode.ListFailed:
                    return AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.Config.GlobalConfig.Error.ListFailed",
                        "The fixed global config snapshots folder could not be read. Check the log.");
                case GlobalConfigCode.ConfirmationRequired:
                    return AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.Config.GlobalConfig.Error.ConfirmationRequired",
                        "Confirmation is required before overwriting or importing the global config.");
                case GlobalConfigCode.BackupFailed:
                    return AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.Config.GlobalConfig.Error.BackupFailed",
                        "The pre-import backup could not be written; nothing changed.");
                case GlobalConfigCode.ExportFailed:
                    return AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.Config.GlobalConfig.Error.ExportFailed",
                        "The global config could not be exported. Check the log.");
                case GlobalConfigCode.ImportFailed:
                    return AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.Config.GlobalConfig.Error.ImportFailed",
                        "The global config could not be imported. Check the log.");
                case GlobalConfigCode.DeleteFailed:
                    return AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.Config.GlobalConfig.Error.DeleteFailed",
                        "The config profile could not be deleted. Check the log.");
                default:
                    return AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.Config.GlobalConfig.Error.Failed",
                        "The global config operation failed.");
            }
        }

        public static string NoDate()
        {
            return AbysmalOrderedWorkText.T("AbysmalOrderedWork.Library.NoDate", "No date");
        }

        public static string SnapshotDate(GlobalConfigSnapshotEntry entry)
        {
            return LibraryRowRules.FormatDate(entry == null ? "" : entry.ExportedUtc,
                NoDate());
        }

        public static string SnapshotDetail(GlobalConfigSnapshotEntry entry)
        {
            if (entry == null)
            {
                return "";
            }
            string date = SnapshotDate(entry);
            if (!entry.Valid)
            {
                return date + " · " + AbysmalOrderedWorkText.T(
                    "AbysmalOrderedWork.Config.GlobalConfig.Snapshot.Invalid", "Invalid");
            }
            return date;
        }

        public static string EntryTooltip(GlobalConfigSnapshotEntry entry)
        {
            if (entry == null)
            {
                return "";
            }
            string tip = LibraryRowRules.Tooltip(entry.Name, entry.ExportedUtc,
                NoDate(), null);
            if (!entry.Valid)
            {
                tip += "\n" + AbysmalOrderedWorkText.T(
                    "AbysmalOrderedWork.Config.GlobalConfig.Snapshot.Invalid", "Invalid");
            }
            if (!string.IsNullOrEmpty(entry.Path))
            {
                tip += "\n" + entry.Path;
            }
            return tip;
        }

        public static string ImportTooltip(GlobalConfigSnapshotEntry entry)
        {
            return EntryTooltip(entry) + "\n" + AbysmalOrderedWorkText.T(
                "AbysmalOrderedWork.Config.GlobalConfig.ImportPicker.RowHint",
                "Click or press Enter to import this snapshot.");
        }

        /// <summary>
        /// Localized review/diff lines shown inside the blocking apply
        /// confirmation before any global state changes.
        /// </summary>
        public static List<string> ReviewLines(GlobalConfigReview? review,
            string? restartNotice = null)
        {
            List<string> lines = new List<string>();
            if (review == null)
            {
                return lines;
            }
            lines.Add(string.Format(AbysmalOrderedWorkText.T(
                    "AbysmalOrderedWork.Config.GlobalConfig.Review.Schema",
                    "Format/schema: {0} v{1} (supported {2} v{3})"),
                review.SnapshotFormat, review.SnapshotSchemaVersion,
                review.SupportedFormat, review.SupportedSchemaVersion));
            lines.Add(review.SettingsChanged
                ? string.Format(AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.Config.GlobalConfig.Review.SettingsChanged",
                        "Settings: {0} changed field(s)"),
                    review.ChangedSettingsCount)
                : AbysmalOrderedWorkText.T(
                    "AbysmalOrderedWork.Config.GlobalConfig.Review.SettingsUnchanged",
                    "Settings: unchanged"));
            lines.Add(review.ProfilesChanged
                ? string.Format(AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.Config.GlobalConfig.Review.ProfilesChanged",
                        "WorkType structure profiles: {0} added, {1} removed, {2} changed"),
                    review.ProfilesAdded, review.ProfilesRemoved,
                    review.ProfilesChangedCount)
                : AbysmalOrderedWorkText.T(
                    "AbysmalOrderedWork.Config.GlobalConfig.Review.ProfilesUnchanged",
                    "WorkType structure profiles: unchanged"));
            if (review.ActiveProfileChanged)
            {
                lines.Add(string.Format(AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.Config.GlobalConfig.Review.ActiveProfile",
                        "Active WorkType structure: {0} -> {1}"),
                    review.CurrentActiveProfile, review.SnapshotActiveProfile));
            }
            lines.Add(review.LibrariesChanged
                ? string.Format(AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.Config.GlobalConfig.Review.LibrariesChanged",
                        "Libraries (added/removed/changed): equipment {0}/{1}/{2}, schedule {3}/{4}/{5}, focus {6}/{7}/{8}, work {9}/{10}/{11}"),
                    review.EquipmentSetsAdded, review.EquipmentSetsRemoved,
                    review.EquipmentSetsChanged, review.SchedulePresetsAdded,
                    review.SchedulePresetsRemoved, review.SchedulePresetsChanged,
                    review.FocusPresetsAdded, review.FocusPresetsRemoved,
                    review.FocusPresetsChanged, review.WorkPresetsAdded,
                    review.WorkPresetsRemoved, review.WorkPresetsChanged)
                : AbysmalOrderedWorkText.T(
                    "AbysmalOrderedWork.Config.GlobalConfig.Review.LibrariesUnchanged",
                    "Libraries: unchanged"));
            if (!review.AnyChange)
            {
                lines.Add(AbysmalOrderedWorkText.T(
                    "AbysmalOrderedWork.Config.GlobalConfig.Review.NoChanges",
                    "No changes detected; applying rewrites the same global configuration."));
            }
            if (review.MissingDefs.Count > 0)
            {
                lines.Add(string.Format(AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.Config.GlobalConfig.MissingDefs",
                        "Missing defs kept as text: {0}"),
                    string.Join(", ", review.MissingDefs)));
            }
            if (review.MissingMods.Count > 0)
            {
                lines.Add(string.Format(AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.Config.GlobalConfig.MissingMods",
                        "Missing mods kept as references: {0}"),
                    string.Join(", ", review.MissingMods)));
            }
            if (review.MissingDefs.Count == 0 && review.MissingMods.Count == 0)
            {
                lines.Add(AbysmalOrderedWorkText.T(
                    "AbysmalOrderedWork.Config.GlobalConfig.Review.WarningsNone",
                    "Warnings: none"));
            }
            if (!string.IsNullOrEmpty(restartNotice))
            {
                lines.Add(restartNotice ?? "");
            }
            else if (review.RestartRequired)
            {
                lines.Add(UiRestartNotice.FormatText(
                    UiRestartNotice.WorkTypeStructureProfile));
            }
            else
            {
                lines.Add(AbysmalOrderedWorkText.T(
                    "AbysmalOrderedWork.Config.GlobalConfig.Review.LiveApply",
                    "Settings and libraries apply live; structural WorkType changes apply after restart."));
            }
            return lines;
        }
    }
}
