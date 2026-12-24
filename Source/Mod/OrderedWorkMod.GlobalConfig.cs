using System;
using System.Collections.Generic;
using System.Linq;
using OrderedWork.Config;
using OrderedWork.Core;
using OrderedWork.Services;
using OrderedWork.UI;
using OrderedWork.UI.Layout;
using RimWorld;
using Verse;

namespace OrderedWork
{
    public partial class OrderedWorkMod : Mod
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
            list.Label(ConfigText("OrderedWork.Config.GlobalConfig.Info",
                "Global configuration for this installation only, not the current save. Export writes one portable perfect-copy JSON with every global setting, profile and global library. Import replaces all global configuration after confirmation, keeps a backup and applies the imported profile after restart."));
            list.Label(string.Format(ConfigText(
                    "OrderedWork.Config.GlobalConfig.Path",
                    "Fixed file: {0}"),
                WorkConfigPaths.GlobalConfigPath));
            if (UiButtonBar.Button(list.GetRect(UiSpacing.ControlHeight),
                ConfigText("OrderedWork.Config.GlobalConfig.Export",
                    "Export global config"), true,
                ConfigText("OrderedWork.Config.GlobalConfig.ExportTip",
                    "Write every global setting, WorkType profile and global equipment, schedule, focus and work preset library to the fixed global config file. It never changes live settings or save-local libraries.")))
            {
                RequestExportGlobalConfig();
            }
            if (UiButtonBar.Button(list.GetRect(UiSpacing.ControlHeight),
                ConfigText("OrderedWork.Config.GlobalConfig.Import",
                    "Import global config"), true,
                ConfigText("OrderedWork.Config.GlobalConfig.ImportTip",
                    "Replace all global configuration from the fixed global config file after a destructive confirmation. A backup is written first and the current save and its save-local libraries are never touched.")))
            {
                RequestImportGlobalConfig();
            }
        }

        private void RequestExportGlobalConfig()
        {
            if (!GlobalConfigService.SnapshotFileExists)
            {
                ConfirmExportGlobalConfig();
                return;
            }
            Find.WindowStack.Add(new Dialog_GlobalConfigConfirm(
                ConfigText("OrderedWork.Config.GlobalConfig.ExportConfirmTitle",
                    "Overwrite global config export"),
                string.Format(ConfigText(
                        "OrderedWork.Config.GlobalConfig.ExportConfirmMessage",
                        "A global config export already exists at {0}. Overwrite it with the current global configuration?"),
                    WorkConfigPaths.GlobalConfigPath),
                ConfigText("OrderedWork.Config.GlobalConfig.ExportConfirmButton",
                    "Overwrite export"),
                ConfirmExportGlobalConfig));
        }

        private void ConfirmExportGlobalConfig()
        {
            GlobalConfigExportResult result =
                GlobalConfigService.ExportGlobalConfig(confirmOverwrite: true);
            if (result.Success)
            {
                Messages.Message(string.Format(ConfigText(
                        "OrderedWork.Config.GlobalConfig.ExportSuccess",
                        "Global config exported to {0}."),
                    result.Path), MessageTypeDefOf.TaskCompletion, false);
                return;
            }
            Log.Warning("[Ordered Work] Global config export failed ("
                + result.ErrorCode + "): " + result.Message);
            Messages.Message(GlobalConfigErrorMessage(result.ErrorCode),
                MessageTypeDefOf.RejectInput, false);
        }

        private void RequestImportGlobalConfig()
        {
            GlobalConfigReadResult read =
                GlobalConfigService.ReadGlobalConfigSnapshot();
            if (!read.Success)
            {
                Log.Warning("[Ordered Work] Global config import cancelled ("
                    + read.ErrorCode + "): " + read.Message);
                Messages.Message(GlobalConfigErrorMessage(read.ErrorCode),
                    MessageTypeDefOf.RejectInput, false);
                return;
            }
            Find.WindowStack.Add(new Dialog_GlobalConfigConfirm(
                ConfigText("OrderedWork.Config.GlobalConfig.ImportConfirmTitle",
                    "Import global config (destructive)"),
                string.Format(ConfigText(
                        "OrderedWork.Config.GlobalConfig.ImportConfirmMessage",
                        "Importing replaces ALL global configuration from {0}: every ModSettings value, the global WorkType profiles and the global equipment, schedule, focus and work libraries. The current save and its save-local libraries are never changed. A backup of the current global config is written first. The imported WorkType profile applies after restarting the game."),
                    WorkConfigPaths.GlobalConfigPath),
                ConfigText("OrderedWork.Config.GlobalConfig.ImportConfirmButton",
                    "Import global config"),
                ConfirmImportGlobalConfig));
        }

        private void ConfirmImportGlobalConfig()
        {
            GlobalConfigImportResult result =
                GlobalConfigService.ImportGlobalConfig(confirmImport: true);
            if (!result.Success)
            {
                Log.Warning("[Ordered Work] Global config import failed ("
                    + result.ErrorCode + "): " + result.Message);
                Messages.Message(GlobalConfigErrorMessage(result.ErrorCode),
                    MessageTypeDefOf.RejectInput, false);
                return;
            }
            Messages.Message(ConfigText("OrderedWork.Config.GlobalConfig.ImportSuccess",
                    "Global config imported.") + " "
                + ConfigText("OrderedWork.Config.GlobalConfig.RestartRequired",
                    "Restart the game to apply the imported WorkType profile."),
                MessageTypeDefOf.TaskCompletion, false);
            string warnings = BuildGlobalConfigWarningSummary(result.Warnings);
            if (warnings.Length > 0)
            {
                Log.Warning("[Ordered Work] Global config import warnings: " + warnings);
                Messages.Message(string.Format(ConfigText(
                        "OrderedWork.Config.GlobalConfig.ImportWarnings",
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
                        "OrderedWork.Config.GlobalConfig.MissingDefs",
                        "Missing defs kept as text: {0}"),
                    string.Join(", ", missingDefs)));
            }
            if (missingMods.Count > 0)
            {
                parts.Add(string.Format(ConfigText(
                        "OrderedWork.Config.GlobalConfig.MissingMods",
                        "Missing mods kept as references: {0}"),
                    string.Join(", ", missingMods)));
            }
            return string.Join("; ", parts);
        }

        private static string GlobalConfigErrorMessage(string? code)
        {
            switch (code ?? "")
            {
                case GlobalConfigCode.MissingFile:
                    return ConfigText(
                        "OrderedWork.Config.GlobalConfig.Error.MissingFile",
                        "The global config export file was not found at the fixed path.");
                case GlobalConfigCode.Unreadable:
                    return ConfigText(
                        "OrderedWork.Config.GlobalConfig.Error.Unreadable",
                        "The global config export file could not be read; nothing changed.");
                case GlobalConfigCode.InvalidFormat:
                    return ConfigText(
                        "OrderedWork.Config.GlobalConfig.Error.InvalidFormat",
                        "The global config export is not a valid Ordered Work global config file; nothing changed.");
                case GlobalConfigCode.FutureSchema:
                    return ConfigText(
                        "OrderedWork.Config.GlobalConfig.Error.FutureSchema",
                        "The global config export was written by a newer schema version; nothing changed.");
                case GlobalConfigCode.UnsupportedSchema:
                    return ConfigText(
                        "OrderedWork.Config.GlobalConfig.Error.UnsupportedSchema",
                        "The global config export schema version is not supported; nothing changed.");
                case GlobalConfigCode.MissingSection:
                    return ConfigText(
                        "OrderedWork.Config.GlobalConfig.Error.MissingSection",
                        "The global config export is missing a required section; nothing changed.");
                case GlobalConfigCode.InvalidSection:
                    return ConfigText(
                        "OrderedWork.Config.GlobalConfig.Error.InvalidSection",
                        "A section of the global config export is empty or invalid; nothing changed.");
                case GlobalConfigCode.ConfirmationRequired:
                    return ConfigText(
                        "OrderedWork.Config.GlobalConfig.Error.ConfirmationRequired",
                        "Confirmation is required before overwriting or importing the global config.");
                case GlobalConfigCode.BackupFailed:
                    return ConfigText(
                        "OrderedWork.Config.GlobalConfig.Error.BackupFailed",
                        "The pre-import backup could not be written; nothing changed.");
                case GlobalConfigCode.ExportFailed:
                    return ConfigText(
                        "OrderedWork.Config.GlobalConfig.Error.ExportFailed",
                        "The global config could not be exported. Check the log.");
                case GlobalConfigCode.ImportFailed:
                    return ConfigText(
                        "OrderedWork.Config.GlobalConfig.Error.ImportFailed",
                        "The global config could not be imported. Check the log.");
                default:
                    return ConfigText(
                        "OrderedWork.Config.GlobalConfig.Error.Failed",
                        "The global config operation failed.");
            }
        }
    }
}
