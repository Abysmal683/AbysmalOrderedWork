using System.Collections.Generic;
using AbysmalOrderedWork.Config;
using AbysmalOrderedWork.Core;
using Verse;

namespace AbysmalOrderedWork.Services
{
    /// <summary>
    /// RimWorld adapter for the approved outside-save global cleanup. The pure
    /// core backend owns fixed target validation, backup-before-delete and
    /// honest partial failure reporting; this adapter supplies the live config
    /// folder and active-game guard, logs every outcome with any backup path,
    /// and resets in-memory state only after a successful non-no-op cleanup.
    /// </summary>
    public static class GlobalCleanupService
    {
        private static readonly GlobalCleanupBackend Backend = new GlobalCleanupBackend();

        public static bool IsEligible
        {
            get { return GlobalCleanupRules.IsEligible(Current.Game != null); }
        }

        public static GlobalCleanupPlan BuildPlan()
        {
            bool activeGame = Current.Game != null;
            return GlobalCleanupBackend.Plan(WorkConfigPaths.ConfigFolderPath, activeGame);
        }

        public static GlobalCleanupResult CleanGlobalFiles()
        {
            GlobalCleanupResult result = Backend.Clean(WorkConfigPaths.ConfigFolderPath,
                Current.Game != null);
            if (!result.Success)
            {
                string backup = string.IsNullOrEmpty(result.BackupPath)
                    ? ""
                    : " Backup: " + result.BackupPath;
                Log.Warning("[Abysmal Ordered Work] Global cleanup failed ("
                    + result.Error + "): " + result.ErrorMessage + backup);
                return result;
            }
            if (result.NoOp)
            {
                Log.Message("[Abysmal Ordered Work] Global cleanup found nothing to clean.");
                return result;
            }
            Log.Message("[Abysmal Ordered Work] Global cleanup completed. Backup: "
                + result.BackupPath + "; removed: "
                + string.Join(", ", result.RemovedTargets));
            LoadedModManager.GetMod<AbysmalOrderedWorkMod>()?.ResetSettingsAfterGlobalCleanup();
            return result;
        }
    }
}
