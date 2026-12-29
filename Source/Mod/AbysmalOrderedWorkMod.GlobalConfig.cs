using System;
using System.Collections.Generic;
using AbysmalOrderedWork.Config;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Services;
using AbysmalOrderedWork.UI;
using AbysmalOrderedWork.UI.Layout;
using RimWorld;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork
{
    public partial class AbysmalOrderedWorkMod : Mod
    {
        /// <summary>
        /// Called after a successful global config import: refreshes the
        /// session profile/edit state and auto-import name caches. The imported
        /// profile applies to defs only after restarting the game.
        /// </summary>
        internal void NotifyGlobalConfigImported()
        {
            activeProfileName = WorkConfigStore.LoadSelectedProfileName();
            profileNameInitialized = true;
            InvalidateAutoImportUiCaches();
            splitMerge.ResetDrafts();
            ResetEditorUiState();
        }

        internal void DrawGlobalConfigSection(Listing_Standard list)
        {
            list.Label(ConfigText("AbysmalOrderedWork.Config.GlobalConfig.Info",
                "Global configuration for this installation only, not the current save. Export writes one named portable perfect-copy JSON snapshot per config in the fixed folder with every global setting, profile and global library. Import lists every snapshot found there and replaces all global configuration from the chosen valid snapshot after confirmation, keeps a backup and applies the imported profile after restart."));
            list.Label(string.Format(ConfigText(
                    "AbysmalOrderedWork.Config.GlobalConfig.Path",
                    "Fixed folder: {0} (*.owconfig.json)"),
                WorkConfigPaths.GlobalConfigDirectory));
            UiRestartNotice.Draw(list, UiRestartNotice.WorkTypeStructureProfile);
            if (UiButtonBar.Button(list.GetRect(UiSpacing.ControlHeight),
                ConfigText("AbysmalOrderedWork.Config.GlobalConfig.OpenProfiles",
                    "Open config profile manager"), true,
                ConfigText("AbysmalOrderedWork.Config.GlobalConfig.OpenProfilesTip",
                    "List every named configuration profile in the fixed folder and Save, Update, Review/Apply, Delete, Import or Export them. Apply always shows a review/diff and asks for confirmation; the current save is never touched.")))
            {
                RequestOpenGlobalConfigProfiles();
            }
            if (UiButtonBar.Button(list.GetRect(UiSpacing.ControlHeight),
                ConfigText("AbysmalOrderedWork.Config.GlobalConfig.Export",
                    "Export config profile"), true,
                ConfigText("AbysmalOrderedWork.Config.GlobalConfig.ExportTip",
                    "Choose a snapshot name prefilled as global-config and write every global setting, WorkType profile and global equipment, schedule, focus and work preset library to that named .owconfig.json file in the fixed folder. Overwriting an existing snapshot asks first. It never changes live settings or save-local libraries.")))
            {
                RequestExportGlobalConfig();
            }
            if (UiButtonBar.Button(list.GetRect(UiSpacing.ControlHeight),
                ConfigText("AbysmalOrderedWork.Config.GlobalConfig.Import",
                    "Import config profile"), true,
                ConfigText("AbysmalOrderedWork.Config.GlobalConfig.ImportTip",
                    "List every global config snapshot found in the fixed folder, choose a valid one and replace all global configuration after a destructive confirmation. A backup is written first and the current save and its save-local libraries are never touched.")
                + " " + ConfigText("AbysmalOrderedWork.Config.GlobalConfig.RestartRequired",
                    "Restart the game to apply the imported WorkType structure.")))
            {
                RequestImportGlobalConfig();
            }
        }

        private void RequestOpenGlobalConfigProfiles()
        {
            Find.WindowStack.Add(new Dialog_GlobalConfigProfiles(
                GlobalConfigService.ListGlobalConfigSnapshots,
                RequestExportGlobalConfig,
                UpdateGlobalConfigProfile,
                RequestApplyGlobalConfigProfile,
                DeleteGlobalConfigProfile,
                RequestImportGlobalConfig));
        }

        private bool UpdateGlobalConfigProfile(GlobalConfigSnapshotEntry entry)
        {
            if (entry == null)
            {
                return false;
            }
            GlobalConfigExportResult result = ExportGlobalConfigTo(entry.Name, true);
            return result.Success;
        }

        private bool DeleteGlobalConfigProfile(GlobalConfigSnapshotEntry entry)
        {
            if (entry == null)
            {
                return false;
            }
            GlobalConfigDeleteResult result =
                GlobalConfigService.DeleteGlobalConfig(entry.Name, true);
            if (result.Success)
            {
                Messages.Message(string.Format(ConfigText(
                        "AbysmalOrderedWork.Config.GlobalConfig.Profiles.Deleted",
                        "Deleted configuration profile \"{0}\"."),
                    entry.Name) + " " + result.BackupPath,
                    MessageTypeDefOf.TaskCompletion, false);
                return true;
            }
            Log.Warning("[Abysmal Ordered Work] Config profile delete failed ("
                + result.ErrorCode + "): " + result.Message);
            Messages.Message(GlobalConfigUi.ErrorMessage(result.ErrorCode),
                MessageTypeDefOf.RejectInput, false);
            return false;
        }

        private void RequestExportGlobalConfig()
        {
            GlobalConfigListResult list = GlobalConfigService.ListGlobalConfigSnapshots();
            if (!list.Success)
            {
                Log.Warning("[Abysmal Ordered Work] Global config export cancelled ("
                    + list.ErrorCode + "): " + list.Message);
                Messages.Message(GlobalConfigUi.ErrorMessage(list.ErrorCode),
                    MessageTypeDefOf.RejectInput, false);
                return;
            }
            Find.WindowStack.Add(new Dialog_GlobalConfigExport(
                ConfigText("AbysmalOrderedWork.Config.GlobalConfig.ExportDialog.Title",
                    "Export global config"),
                WorkConfigPaths.GlobalConfigDirectory,
                list.Entries,
                GlobalConfigService.SnapshotExists,
                ExportGlobalConfigTo));
        }

        private GlobalConfigExportResult ExportGlobalConfigTo(string name,
            bool overwriteConfirmed)
        {
            GlobalConfigExportResult result =
                GlobalConfigService.ExportGlobalConfig(name, overwriteConfirmed);
            if (result.Success)
            {
                Messages.Message(string.Format(ConfigText(
                        "AbysmalOrderedWork.Config.GlobalConfig.ExportSuccess",
                        "Global config exported to {0}."),
                    result.Path), MessageTypeDefOf.TaskCompletion, false);
                return result;
            }
            Log.Warning("[Abysmal Ordered Work] Global config export failed ("
                + result.ErrorCode + "): " + result.Message);
            Messages.Message(GlobalConfigUi.ErrorMessage(result.ErrorCode),
                MessageTypeDefOf.RejectInput, false);
            return result;
        }

        private void RequestImportGlobalConfig()
        {
            GlobalConfigListResult list = GlobalConfigService.ListGlobalConfigSnapshots();
            if (!list.Success)
            {
                Log.Warning("[Abysmal Ordered Work] Global config import cancelled ("
                    + list.ErrorCode + "): " + list.Message);
                Messages.Message(GlobalConfigUi.ErrorMessage(list.ErrorCode),
                    MessageTypeDefOf.RejectInput, false);
                return;
            }
            Find.WindowStack.Add(new Dialog_GlobalConfigImportPicker(
                ConfigText("AbysmalOrderedWork.Config.GlobalConfig.ImportPicker.Title",
                    "Import global config"),
                WorkConfigPaths.GlobalConfigDirectory,
                list.Entries,
                RequestImportSnapshotConfirm,
                ReportInvalidImportSnapshot));
        }

        private void ReportInvalidImportSnapshot(GlobalConfigSnapshotEntry entry)
        {
            string code = entry == null || string.IsNullOrEmpty(entry.ErrorCode)
                ? GlobalConfigCode.InvalidFormat
                : entry.ErrorCode;
            string path = entry == null ? "" : entry.Path;
            string message = entry == null ? "" : entry.Message;
            Log.Warning("[Abysmal Ordered Work] Global config import aborted (" + code
                + "): " + message + " [" + path + "]");
            Messages.Message(GlobalConfigUi.ErrorMessage(code),
                MessageTypeDefOf.RejectInput, false);
        }

        private void RequestImportSnapshotConfirm(GlobalConfigSnapshotEntry entry)
        {
            RequestApplyGlobalConfigProfile(entry);
        }

        private void RequestApplyGlobalConfigProfile(GlobalConfigSnapshotEntry entry)
        {
            if (entry == null)
            {
                return;
            }
            GlobalConfigReadResult read =
                GlobalConfigService.ReadGlobalConfigSnapshot(entry.Name);
            if (!read.Success)
            {
                Log.Warning("[Abysmal Ordered Work] Config profile apply cancelled ("
                    + read.ErrorCode + "): " + read.Message);
                Messages.Message(GlobalConfigUi.ErrorMessage(read.ErrorCode),
                    MessageTypeDefOf.RejectInput, false);
                return;
            }
            GlobalConfigReview review =
                GlobalConfigService.BuildGlobalConfigReview(read, entry.Name);
            string? restartNotice = review.RestartRequired
                ? UiRestartNotice.FormatText(UiRestartNotice.WorkTypeStructureProfile)
                : null;
            Find.WindowStack.Add(new Dialog_GlobalConfigConfirm(
                ConfigText("AbysmalOrderedWork.Config.GlobalConfig.ImportConfirmTitle",
                    "Apply configuration profile (destructive)"),
                string.Format(ConfigText(
                        "AbysmalOrderedWork.Config.GlobalConfig.ImportConfirmMessage",
                        "Applying configuration profile \"{0}\" replaces ALL global configuration: every ModSettings value, the global WorkType structure profiles and the global equipment, schedule, focus and work libraries. The current save and its save-local libraries are never changed. A backup of the current global configuration is written first. Structural WorkType changes apply after restarting the game."),
                    entry.Path),
                ConfigText("AbysmalOrderedWork.Config.GlobalConfig.ImportConfirmButton",
                    "Apply configuration profile"),
                delegate { ConfirmImportGlobalConfig(entry.Name); },
                review,
                restartNotice));
        }

        private void ConfirmImportGlobalConfig(string name)
        {
            GlobalConfigImportResult result =
                GlobalConfigService.ImportGlobalConfig(name, confirmImport: true);
            if (!result.Success)
            {
                Log.Warning("[Abysmal Ordered Work] Global config import failed ("
                    + result.ErrorCode + "): " + result.Message);
                Messages.Message(GlobalConfigUi.ErrorMessage(result.ErrorCode),
                    MessageTypeDefOf.RejectInput, false);
                return;
            }
            Messages.Message(ConfigText("AbysmalOrderedWork.Config.GlobalConfig.ImportSuccess",
                    "Global config imported.") + " "
                + UiRestartNotice.FormatText(UiRestartNotice.WorkTypeStructureProfile),
                MessageTypeDefOf.TaskCompletion, false);
            string warnings = BuildGlobalConfigWarningSummary(result.Warnings);
            if (warnings.Length > 0)
            {
                Log.Warning("[Abysmal Ordered Work] Global config import warnings: " + warnings);
                Messages.Message(string.Format(ConfigText(
                        "AbysmalOrderedWork.Config.GlobalConfig.ImportWarnings",
                        "Global config import warnings: {0}"),
                    warnings), MessageTypeDefOf.TaskCompletion, false);
            }
        }

        private static string BuildGlobalConfigWarningSummary(
            IEnumerable<SnapshotWarning>? warnings)
        {
            if (warnings == null)
            {
                return "";
            }
            SortedSet<string> missingDefs =
                new SortedSet<string>(StringComparer.Ordinal);
            SortedSet<string> missingMods =
                new SortedSet<string>(StringComparer.Ordinal);
            foreach (SnapshotWarning warning in warnings)
            {
                if (warning == null || string.IsNullOrWhiteSpace(warning.DefName))
                {
                    continue;
                }
                string name = warning.DefName!.Trim();
                if (string.Equals(warning.Code, SnapshotCode.MissingDef,
                    StringComparison.Ordinal))
                {
                    missingDefs.Add(name);
                }
                else if (string.Equals(warning.Code, GlobalConfigCode.MissingMod,
                    StringComparison.Ordinal))
                {
                    missingMods.Add(name);
                }
            }
            List<string> parts = new List<string>();
            if (missingDefs.Count > 0)
            {
                parts.Add(string.Format(ConfigText(
                        "AbysmalOrderedWork.Config.GlobalConfig.MissingDefs",
                        "Missing defs kept as text: {0}"),
                    string.Join(", ", missingDefs)));
            }
            if (missingMods.Count > 0)
            {
                parts.Add(string.Format(ConfigText(
                        "AbysmalOrderedWork.Config.GlobalConfig.MissingMods",
                        "Missing mods kept as references: {0}"),
                    string.Join(", ", missingMods)));
            }
            return string.Join("; ", parts);
        }
    }
}
