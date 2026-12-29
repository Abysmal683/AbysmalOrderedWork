using System;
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
        internal void DrawSaveCleanupSection(Listing_Standard list)
        {
            list.Label(ConfigText(ConfigTextCleanup.SaveInfoKey,
                "Inside a loaded colony save only. Removes Abysmal Ordered Work data from this save after a recoverable backup; the save file, maps, vanilla zones/areas, timetable, work priorities, items and other mods are never deleted or overwritten. Restart RimWorld after cleanup."));
            list.Label(string.Format(ConfigText(ConfigTextCleanup.SaveReviewBackupKey,
                    "Backup first: {0} under fixed Config/AbysmalOrderedWork/backups with collision-free timestamp/counter naming; copies the current save file when its path is exposed and always writes a JSON context snapshot. Backup failure aborts with zero changes."),
                SaveCleanupRules.BackupPolicyPattern));
            list.Gap(UiSpacing.Pad);
            bool eligible = SaveCleanupService.IsEligible;
            string label = ConfigText(ConfigTextCleanup.SaveButtonKey,
                "Remove Abysmal Ordered Work data from this save");
            string tooltip = eligible
                ? ConfigText(ConfigTextCleanup.SaveButtonTipKey,
                    "Open a blocking review/confirmation naming the current save/colony, exact save-data fields to clear, managed restriction release, vanilla/reference profile revert, backup location and restart requirement. Nothing changes until you confirm.")
                : ConfigText(ConfigTextCleanup.SaveDisabledTipKey,
                    "Load a colony save before removing Abysmal Ordered Work data from this save.");
            if (UiButtonBar.Button(list.GetRect(UiSpacing.ControlHeight), label, eligible,
                    tooltip))
            {
                RequestCleanSave();
            }
            UiRestartNotice.Draw(list, UiRestartNotice.SaveCleanup);
        }

        private void RequestCleanSave()
        {
            if (!SaveCleanupService.IsEligible)
            {
                Messages.Message(ConfigText(ConfigTextCleanup.SaveNoActiveGameKey,
                        "Save cleanup aborted: load a colony save before removing Abysmal Ordered Work data from this save."),
                    MessageTypeDefOf.RejectInput, false);
                return;
            }
            SaveCleanupPlan plan = SaveCleanupService.BuildPlan();
            if (!plan.Eligible)
            {
                Messages.Message(plan.HasActiveGame
                        ? ConfigText(ConfigTextCleanup.SaveInvalidBackupKey,
                            "Save cleanup aborted: the fixed backup folder is invalid or unsupported. Nothing was changed.")
                        : ConfigText(ConfigTextCleanup.SaveNoActiveGameKey,
                            "Save cleanup aborted: load a colony save before removing Abysmal Ordered Work data from this save."),
                    MessageTypeDefOf.RejectInput, false);
                return;
            }
            string saveName = string.IsNullOrEmpty(plan.SaveName)
                ? ConfigText("AbysmalOrderedWork.Config.SaveCleanup.Unnamed", "(unnamed colony)")
                : plan.SaveName;
            string colonyName = string.IsNullOrEmpty(plan.ColonyName)
                ? ConfigText("AbysmalOrderedWork.Config.SaveCleanup.Unnamed", "(unnamed colony)")
                : plan.ColonyName;
            Find.WindowStack.Add(new Dialog_SaveCleanupConfirm(
                ConfigText(ConfigTextCleanup.SaveConfirmTitleKey,
                    "Remove Abysmal Ordered Work data from this save (destructive)"),
                string.Format(ConfigText(ConfigTextCleanup.SaveConfirmMessageKey,
                        "Confirm destructive save cleanup for {0} ({1}). Clears only this save's Abysmal Ordered Work component entries, dressing anchors, safe-zone config/restore memory and save-local equipment/schedule/focus libraries/fallbacks; releases mod-managed pawn restrictions to their remembered vanilla area or unrestricted; reverts the active structural WorkType profile to the vanilla reference and clears pending structural edits globally for the next restart. The save file, maps, vanilla zones/areas, vanilla timetable/work priorities, items and other mods are never deleted or overwritten. A recoverable backup is written first under Config/AbysmalOrderedWork/backups; backup failure aborts with zero changes. Save a copy and restart RimWorld after cleanup."),
                    saveName, colonyName),
                ConfigText(ConfigTextCleanup.SaveConfirmButtonKey, "Remove save data"),
                plan,
                ConfirmSaveCleanup));
        }

        private void ConfirmSaveCleanup()
        {
            SaveCleanupResult result = SaveCleanupService.CleanCurrentSave();
            if (result.Success && result.NoOp)
            {
                Messages.Message(ConfigText(ConfigTextCleanup.SaveNoOpKey,
                        "No Abysmal Ordered Work save data or non-vanilla active structural profile was found; nothing changed and no backup was written."),
                    MessageTypeDefOf.TaskCompletion, false);
                return;
            }
            if (result.Success)
            {
                string backup = FormatSaveCleanupBackup(result);
                string restart = UiRestartNotice.FormatText(UiRestartNotice.SaveCleanup);
                Messages.Message(string.Format(ConfigText(ConfigTextCleanup.SaveSuccessKey,
                        "Abysmal Ordered Work data removed from this save. Backup: {0}. Save-local configs are reset and the active structural profile is reverted to reference; save a copy, then restart RimWorld. {1}"),
                        backup, restart),
                    MessageTypeDefOf.TaskCompletion, false);
                return;
            }
            switch (result.Error)
            {
                case SaveCleanupError.NoActiveGame:
                    Messages.Message(ConfigText(ConfigTextCleanup.SaveNoActiveGameKey,
                            "Save cleanup aborted: load a colony save before removing Abysmal Ordered Work data from this save."),
                        MessageTypeDefOf.RejectInput, false);
                    break;
                case SaveCleanupError.InvalidBackupDirectory:
                    Messages.Message(ConfigText(ConfigTextCleanup.SaveInvalidBackupKey,
                            "Save cleanup aborted: the fixed backup folder is invalid or unsupported. Nothing was changed."),
                        MessageTypeDefOf.RejectInput, false);
                    break;
                case SaveCleanupError.BackupFailed:
                    Messages.Message(string.Format(ConfigText(
                            ConfigTextCleanup.SaveBackupFailedKey,
                            "Save cleanup aborted before any change: the recoverable backup could not be written ({0}). Nothing in the save, component, profile or configuration was changed."),
                            result.ErrorMessage),
                        MessageTypeDefOf.RejectInput, false);
                    break;
                case SaveCleanupError.ProfileRevertFailed:
                    Messages.Message(string.Format(ConfigText(
                            ConfigTextCleanup.SaveProfileFailedKey,
                            "Save cleanup stopped: the active structural profile could not be reverted to the reference ({0}). Backup: {1}. Save data was not changed."),
                            result.ErrorMessage,
                            FormatSaveCleanupBackup(result)),
                        MessageTypeDefOf.RejectInput, false);
                    break;
                default:
                    Messages.Message(string.Format(ConfigText(
                            ConfigTextCleanup.SaveFailedKey,
                            "Save cleanup failed ({0}): {1}. Backup: {2}."),
                            result.Error, result.ErrorMessage,
                            FormatSaveCleanupBackup(result)),
                        MessageTypeDefOf.RejectInput, false);
                    break;
            }
        }

        private static string FormatSaveCleanupBackup(SaveCleanupResult result)
        {
            if (string.IsNullOrEmpty(result.BackupPath))
            {
                return ConfigText(ConfigTextCleanup.NoneKey, "none");
            }
            if (string.IsNullOrEmpty(result.SnapshotPath)
                || string.Equals(result.SnapshotPath, result.BackupPath,
                    StringComparison.Ordinal))
            {
                return result.BackupPath;
            }
            return result.BackupPath + " ; " + result.SnapshotPath;
        }
    }
}
