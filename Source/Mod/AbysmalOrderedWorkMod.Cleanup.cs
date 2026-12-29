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
        private bool suppressSettingsWrite;

        /// <summary>
        /// Suppresses RimWorld's settings write after global cleanup so old
        /// in-memory settings are never rewritten over the cleaned state.
        /// </summary>
        public override void WriteSettings()
        {
            if (suppressSettingsWrite)
            {
                return;
            }
            base.WriteSettings();
        }

        /// <summary>
        /// Runs only after a successful non-no-op outside-save global cleanup.
        /// Resets in-memory settings in place and invalidates every global
        /// config, color, template, catalog and auto-import cache; it never
        /// writes or deletes files.
        /// </summary>
        internal void ResetSettingsAfterGlobalCleanup()
        {
            suppressSettingsWrite = true;
            Settings.ResetToDefaults();
            confirmResetAll = false;
            activeProfileName = "default";
            profileNameInitialized = false;
            profileStatus = "";
            InvalidateAutoImportUiCaches();
            WorkConfigStore.InvalidateCache();
            EquipmentSetStore.InvalidateCache();
            EquipmentCatalogBuilder.Invalidate();
            SchedulePresetStore.InvalidateCache();
            WorkFocusPresetStore.InvalidateCache();
            WorkTypeColorRegistry.Invalidate();
            WorkTypeTintRegistry.Invalidate();
            QualityColorRegistry.Invalidate();
            HiddenWorkTypeService.Invalidate();
            PassionWeightPolicy.ResetToDefaults(Settings);
            splitMerge.ResetDrafts();
            ResetEditorUiState();
            dragKind = 0;
            dragIndex = -1;
        }

        internal void DrawCleanupSection(Listing_Standard list)
        {
            list.Label(ConfigText(ConfigTextCleanup.InfoKey,
                "Outside a save only. Cleans only the mod's global installation files in the RimWorld config folder after a recoverable backup. Saves, maps, vanilla config and other mods are never touched. Disable or remove the mod and restart after cleaning."));
            list.Label(string.Format(ConfigText(ConfigTextCleanup.TargetsKey,
                    "Fixed targets: {0} and {1}"),
                WorkConfigPaths.RootDirectory, WorkConfigPaths.ModSettingsPath));
            list.Label(string.Format(ConfigText(ConfigTextCleanup.BackupPolicyKey,
                    "Recoverable backup first: sibling folder {0} in the RimWorld config folder (collision-free timestamp and counter); backup failure aborts with zero deletion."),
                GlobalCleanupRules.BackupPolicyPattern));
            list.Gap(UiSpacing.Pad);
            bool eligible = GlobalCleanupService.IsEligible;
            string label = ConfigText(ConfigTextCleanup.ButtonKey, "Clean global files");
            string tooltip = eligible
                ? ConfigText(ConfigTextCleanup.ButtonTipKey,
                    "Open a blocking review/confirmation naming the fixed targets, backup folder policy and that saves, vanilla config and other mods are never touched. Nothing is deleted until you confirm.")
                : ConfigText(ConfigTextCleanup.DisabledTipKey,
                    "Unload the colony save before cleaning global files to avoid live configuration inconsistency.");
            if (UiButtonBar.Button(list.GetRect(UiSpacing.ControlHeight), label, eligible, tooltip))
            {
                RequestCleanGlobalFiles();
            }
            DrawSaveCleanupSection(list);
        }

        private void RequestCleanGlobalFiles()
        {
            if (!GlobalCleanupService.IsEligible)
            {
                Messages.Message(ConfigText(ConfigTextCleanup.ActiveGameKey,
                        "Cleanup aborted: unload the colony save before cleaning global files."),
                    MessageTypeDefOf.RejectInput, false);
                return;
            }
            GlobalCleanupPlan plan = GlobalCleanupService.BuildPlan();
            if (!plan.Eligible)
            {
                Messages.Message(ConfigText(ConfigTextCleanup.ActiveGameKey,
                        "Cleanup aborted: unload the colony save before cleaning global files."),
                    MessageTypeDefOf.RejectInput, false);
                return;
            }
            Find.WindowStack.Add(new Dialog_GlobalCleanupConfirm(
                ConfigText(ConfigTextCleanup.ConfirmTitleKey,
                    "Clean global files (destructive)"),
                ConfigText(ConfigTextCleanup.ConfirmMessageKey,
                    "Confirm destructive cleanup. Only these fixed targets are backed up and then removed: {0} and {1}. Saves, maps, vanilla config and other mods are never touched. A recoverable backup is written first to a collision-free sibling folder under the RimWorld config folder; backup failure aborts with zero deletion. After cleanup, in-memory settings reset to defaults, caches refresh, and you should disable or remove the mod and exit/restart RimWorld. If Mod_AbysmalOrderedWork_AbysmalOrderedWorkMod.xml is recreated while the mod remains loaded it is harmless, but the files were already cleaned."),
                ConfigText(ConfigTextCleanup.ConfirmButtonKey, "Clean global files"),
                plan,
                ConfirmGlobalCleanup));
        }

        private void ConfirmGlobalCleanup()
        {
            GlobalCleanupResult result = GlobalCleanupService.CleanGlobalFiles();
            if (result.Success && result.NoOp)
            {
                Messages.Message(ConfigText(ConfigTextCleanup.NoOpKey,
                        "No global Abysmal Ordered Work files were found to clean."),
                    MessageTypeDefOf.TaskCompletion, false);
                return;
            }
            if (result.Success)
            {
                Messages.Message(string.Format(ConfigText(ConfigTextCleanup.SuccessKey,
                        "Global files cleaned. Backup: {0}. Settings reset to defaults; disable or remove the mod and exit/restart RimWorld. If Mod_AbysmalOrderedWork_AbysmalOrderedWorkMod.xml is recreated while the mod remains loaded it is harmless."),
                        result.BackupPath),
                    MessageTypeDefOf.TaskCompletion, false);
                return;
            }
            switch (result.Error)
            {
                case GlobalCleanupError.ActiveGame:
                    Messages.Message(ConfigText(ConfigTextCleanup.ActiveGameKey,
                            "Cleanup aborted: unload the colony save before cleaning global files."),
                        MessageTypeDefOf.RejectInput, false);
                    break;
                case GlobalCleanupError.BackupFailed:
                    Messages.Message(string.Format(ConfigText(
                            ConfigTextCleanup.BackupFailedKey,
                            "Cleanup aborted: the recoverable backup could not be written ({0}). Nothing was deleted."),
                            result.ErrorMessage),
                        MessageTypeDefOf.RejectInput, false);
                    break;
                case GlobalCleanupError.DeleteFailed:
                {
                    string removed = result.RemovedTargets != null
                        && result.RemovedTargets.Count > 0
                        ? string.Join(", ", result.RemovedTargets)
                        : ConfigText(ConfigTextCleanup.NoneKey, "none");
                    Messages.Message(string.Format(ConfigText(ConfigTextCleanup.DeleteFailedKey,
                            "Cleanup incomplete. Backup: {0}. Removed: {1}. Failed: {2}. Close RimWorld and remove the remaining fixed target manually; saves and vanilla are untouched."),
                            result.BackupPath, removed, result.FailedTarget),
                        MessageTypeDefOf.RejectInput, false);
                    break;
                }
                case GlobalCleanupError.InvalidConfigFolder:
                case GlobalCleanupError.InvalidTarget:
                    Messages.Message(ConfigText(ConfigTextCleanup.InvalidTargetKey,
                            "Cleanup aborted: the fixed global cleanup targets are invalid or unsupported. Nothing was deleted."),
                        MessageTypeDefOf.RejectInput, false);
                    break;
                default:
                    Messages.Message(string.Format(ConfigText(ConfigTextCleanup.ErrorKey,
                            "Cleanup failed ({0}): {1}"),
                            result.Error, result.ErrorMessage),
                        MessageTypeDefOf.RejectInput, false);
                    break;
            }
        }
    }
}
