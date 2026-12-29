using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Json;
using AbysmalOrderedWork.Config;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Data;
using RimWorld;
using Verse;

namespace AbysmalOrderedWork.Services
{
    /// <summary>
    /// RimWorld adapter for the approved inside-save cleanup. It builds a
    /// read-only plan, writes a recoverable backup under the fixed
    /// Config/AbysmalOrderedWork/backups folder before any mutation, releases
    /// mod-managed pawn restrictions through the safe-zone service, reverts the
    /// active structural profile to the vanilla reference, clears only this
    /// save's mod-owned component data/local config blocks and invalidates all
    /// related caches and trackers. The save file, maps, vanilla zones/areas,
    /// timetable, work priorities, items and other mods are never deleted.
    /// </summary>
    public static class SaveCleanupService
    {
        private static readonly SaveCleanupBackend BackupBackend =
            new SaveCleanupBackend();

        private static readonly JsonSerializerOptions SnapshotJsonOptions =
            new JsonSerializerOptions
            {
                WriteIndented = true,
                IncludeFields = true
            };

        public static bool IsEligible
        {
            get { return SaveCleanupRules.IsEligible(Current.Game != null); }
        }

        public static SaveCleanupPlan BuildPlan()
        {
            SaveCleanupPlanInputs inputs = new SaveCleanupPlanInputs
            {
                HasActiveGame = Current.Game != null,
                AbysmalOrderedWorkRoot = WorkConfigPaths.RootDirectory
            };
            if (Current.Game != null)
            {
                ResolveCurrentSaveNames(out string saveName, out string colonyName);
                if (saveName.Length == 0)
                {
                    saveName = colonyName.Length > 0 ? colonyName : "save";
                }
                inputs.SaveName = saveName;
                inputs.ColonyName = colonyName;
                AbysmalOrderedWorkGameComponent? component =
                    Current.Game.GetComponent<AbysmalOrderedWorkGameComponent>();
                if (component != null)
                {
                    inputs.EntryCount = component.entries?.Count ?? 0;
                    inputs.AnchorCount = component.dressingAnchors?.Count ?? 0;
                    inputs.SafeZoneNameCount = component.safeZoneNames?.Count ?? 0;
                    inputs.SafeZoneDefaultEnabled = component.safeZoneDefaultEnabled;
                    inputs.SafeZoneMapOverrideCount =
                        component.safeZoneMapOverrides?.Count ?? 0;
                    inputs.RestoreMemoryCount = CountRestoreMemories(component);
                    SaveEquipmentConfig equipment = component.LocalEquipmentConfig;
                    inputs.EquipmentConfigPresent = true;
                    inputs.EquipmentInitialized = equipment.Initialized;
                    inputs.EquipmentSetCount = equipment.EquipmentSets?.Count ?? 0;
                    inputs.EquipmentAssignmentCount =
                        equipment.WorkTypeEquipmentSetMap?.Count ?? 0;
                    inputs.EquipmentFallbackCount =
                        equipment.WorkTypeClothingTagFallbackMap?.Count ?? 0;
                    SaveScheduleConfig schedule = component.LocalScheduleConfig;
                    inputs.ScheduleConfigPresent = true;
                    inputs.ScheduleInitialized = schedule.Initialized;
                    inputs.SchedulePresetCount = schedule.Presets?.Count ?? 0;
                    SaveFocusConfig focus = component.LocalFocusConfig;
                    inputs.FocusConfigPresent = true;
                    inputs.FocusInitialized = focus.Initialized;
                    inputs.FocusPresetCount = focus.Presets?.Count ?? 0;
                }
                try
                {
                    WorkConfigCleanupPlan profilePlan =
                        WorkConfigStore.BuildSaveCleanupPlan();
                    inputs.ProfileNeedsRevert = profilePlan.NeedsRevert;
                    inputs.PendingProfileExists = profilePlan.PendingExists;
                    inputs.SelectedProfileName = profilePlan.SelectedProfileName;
                }
                catch (Exception exception)
                {
                    Log.Warning("[Abysmal Ordered Work] Save cleanup profile plan read failed: "
                        + exception.Message);
                }
            }
            return SaveCleanupRules.BuildPlan(inputs);
        }

        public static SaveCleanupResult CleanCurrentSave()
        {
            if (Current.Game == null)
            {
                return Failure(SaveCleanupError.NoActiveGame,
                    "Load a colony save before cleaning save data.", "");
            }
            SaveCleanupPlan plan = BuildPlan();
            if (!plan.Eligible)
            {
                return Failure(SaveCleanupError.InvalidBackupDirectory,
                    "The fixed AbysmalOrderedWork backups directory is invalid or the save is not loaded.",
                    plan.BackupsDirectory);
            }
            if (!plan.HasWork)
            {
                Log.Message("[Abysmal Ordered Work] Save cleanup found no mod save data or non-vanilla active profile; no-op.");
                return new SaveCleanupResult
                {
                    Success = true,
                    NoOp = true,
                    BackupDirectory = plan.BackupsDirectory
                };
            }
            AbysmalOrderedWorkGameComponent? component =
                Current.Game.GetComponent<AbysmalOrderedWorkGameComponent>();
            string? savePath = TryResolveCurrentSaveFile();
            string snapshot;
            try
            {
                snapshot = BuildSnapshotJson(plan, component, savePath);
            }
            catch (Exception exception)
            {
                Log.Warning("[Abysmal Ordered Work] Save cleanup snapshot build failed: "
                    + exception.Message);
                return Failure(SaveCleanupError.BackupFailed,
                    exception.Message, plan.BackupsDirectory);
            }
            string backupName = plan.SaveName.Length > 0
                ? plan.SaveName
                : plan.ColonyName.Length > 0 ? plan.ColonyName : "save";
            SaveCleanupBackupResult backup;
            try
            {
                backup = BackupBackend.CreateBackup(WorkConfigPaths.RootDirectory,
                    backupName, snapshot, savePath, DateTime.UtcNow);
            }
            catch (Exception exception)
            {
                backup = new SaveCleanupBackupResult
                {
                    Success = false,
                    Error = SaveCleanupError.BackupFailed,
                    ErrorMessage = exception.Message
                };
            }
            if (!backup.Success)
            {
                SaveCleanupError error = backup.Error == SaveCleanupError.InvalidBackupDirectory
                    ? SaveCleanupError.InvalidBackupDirectory
                    : SaveCleanupError.BackupFailed;
                Log.Warning("[Abysmal Ordered Work] Save cleanup backup failed ("
                    + error + "): " + backup.ErrorMessage);
                return Failure(error, backup.ErrorMessage, plan.BackupsDirectory);
            }

            WorkConfigCleanupResult profileResult;
            try
            {
                profileResult = WorkConfigStore.RevertActiveProfileForSaveCleanup();
            }
            catch (Exception exception)
            {
                profileResult = new WorkConfigCleanupResult
                {
                    Success = false,
                    ErrorMessage = exception.Message
                };
            }
            if (!profileResult.Success)
            {
                Log.Warning("[Abysmal Ordered Work] Save cleanup profile revert failed: "
                    + profileResult.ErrorMessage + " Backup: " + backup.BackupPath);
                return FailureWithBackup(SaveCleanupError.ProfileRevertFailed,
                    profileResult.ErrorMessage, backup);
            }

            int released = 0;
            try
            {
                released = SafeZoneService.ReleaseManagedRestrictionsForSaveCleanup();
                if (component != null)
                {
                    component.ClearSaveDataForCleanup();
                }
                InvalidateAfterSaveCleanup();
            }
            catch (Exception exception)
            {
                Log.Warning("[Abysmal Ordered Work] Save cleanup component mutation failed: "
                    + exception.Message + " Backup: " + backup.BackupPath);
                return FailureWithBackup(SaveCleanupError.CleanupFailed,
                    exception.Message, backup);
            }

            SaveCleanupResult result = new SaveCleanupResult
            {
                Success = true,
                NoOp = false,
                Error = SaveCleanupError.None,
                BackupPath = backup.BackupPath,
                SnapshotPath = backup.SnapshotPath,
                SaveCopyPath = backup.SaveCopyPath,
                BackupDirectory = plan.BackupsDirectory,
                ProfileName = profileResult.ProfileName,
                ProfileReverted = profileResult.ProfileReverted,
                PendingCleared = profileResult.PendingCleared,
                EntriesCleared = plan.EntryCount,
                AnchorsCleared = plan.AnchorCount,
                SafeZoneNamesCleared = plan.SafeZoneNameCount,
                SafeZoneOverridesCleared = plan.SafeZoneMapOverrideCount,
                RestoreMemoriesCleared = plan.RestoreMemoryCount,
                LocalEquipmentSetsCleared = plan.EquipmentSetCount,
                LocalSchedulePresetsCleared = plan.SchedulePresetCount,
                LocalFocusPresetsCleared = plan.FocusPresetCount,
                LocalFallbacksCleared = plan.EquipmentFallbackCount,
                RestrictionsReleased = released
            };
            Log.Message("[Abysmal Ordered Work] Save cleanup completed for '"
                + plan.SaveName + "' (" + plan.ColonyName + "): entries="
                + plan.EntryCount + ", anchors=" + plan.AnchorCount
                + ", restrictionsReleased=" + released + ", profile="
                + result.ProfileName + ", profileReverted=" + result.ProfileReverted
                + ", backup=" + backup.BackupPath);
            return result;
        }

        private static int CountRestoreMemories(AbysmalOrderedWorkGameComponent component)
        {
            int count = 0;
            if (component.entries == null)
            {
                return 0;
            }
            for (int i = 0; i < component.entries.Count; i++)
            {
                PawnWorkOrder? entry = component.entries[i];
                count += entry?.safeZoneRestore?.Count ?? 0;
            }
            return count;
        }

        private static void ResolveCurrentSaveNames(out string saveName,
            out string colonyName)
        {
            saveName = "";
            colonyName = "";
            try
            {
                Game? game = Current.Game;
                if (game == null)
                {
                    return;
                }
                var world = game.World;
                if (world?.info == null)
                {
                    return;
                }
                saveName = (world.info.FileNameNoExtension ?? "").Trim();
                colonyName = (world.info.name ?? "").Trim();
            }
            catch
            {
                // A new/unsaved colony may not expose world metadata yet.
            }
        }

        private static string? TryResolveCurrentSaveFile()
        {
            try
            {
                Game? game = Current.Game;
                if (game == null)
                {
                    return null;
                }
                var world = game.World;
                string token = (world?.info?.FileNameNoExtension ?? "").Trim();
                if (token.Length == 0)
                {
                    return null;
                }
                string? folder = GenFilePaths.SavedGamesFolderPath;
                if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
                {
                    return null;
                }
                string normalizedFolder = Path.GetFullPath(folder!);
                string prefix = normalizedFolder.EndsWith(
                        Path.DirectorySeparatorChar.ToString(),
                        StringComparison.Ordinal)
                    ? normalizedFolder
                    : normalizedFolder + Path.DirectorySeparatorChar;
                StringComparison comparison = OperatingSystem.IsWindows()
                    ? StringComparison.OrdinalIgnoreCase
                    : StringComparison.Ordinal;
                IEnumerable<FileInfo> files = GenFilePaths.AllSavedGameFiles;
                if (files == null)
                {
                    return null;
                }
                foreach (FileInfo file in files)
                {
                    if (file == null)
                    {
                        continue;
                    }
                    string full = Path.GetFullPath(file.FullName);
                    if (!full.StartsWith(prefix, comparison))
                    {
                        continue;
                    }
                    if (!string.Equals(file.Extension, ".rws",
                            StringComparison.OrdinalIgnoreCase)
                        || !string.Equals(Path.GetFileNameWithoutExtension(file.Name),
                            token, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                    return full;
                }
            }
            catch
            {
                // Fall back to the JSON context snapshot when the save path is
                // unavailable or unreadable; mutation never starts without a backup.
            }
            return null;
        }

        private static string BuildSnapshotJson(SaveCleanupPlan plan,
            AbysmalOrderedWorkGameComponent? component, string? resolvedSavePath)
        {
            WorkConfigCleanupPlan profilePlan = WorkConfigStore.BuildSaveCleanupPlan();
            string selected = profilePlan.SelectedProfileName;
            var snapshot = new
            {
                format = "abysmalorderedwork.savecleanupbackup",
                schemaVersion = 1,
                createdUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture),
                saveName = plan.SaveName,
                colonyName = plan.ColonyName,
                saveFileExposed = !string.IsNullOrEmpty(resolvedSavePath),
                restoreGuidance = "If a .rws save copy was written beside this file, copy it into the RimWorld SavedGames folder under a new name and load it. Without a save copy, use this snapshot to restore AbysmalOrderedWorkGameComponent fields, ModSettings values, active/reference profile and pending structural edits manually before loading with the mod.",
                component = SnapshotComponent(component),
                settings = AbysmalOrderedWorkMod.Settings,
                profile = new
                {
                    selectedProfile = selected,
                    activeProfile = WorkConfigStore.TryLoad(
                        WorkConfigPaths.ProfilePath(selected)),
                    reference = WorkConfigStore.LoadReference(),
                    pendingRaw = SafeReadText(WorkConfigPaths.PendingPath(selected)),
                    namedStructuralProfiles = ListFileNames(
                        WorkConfigPaths.ProfilesDirectory, "*.json",
                        excludePending: true),
                    fullConfigProfiles = ListFileNames(
                        WorkConfigPaths.GlobalConfigDirectory, "*.owconfig.json"),
                    libraries = new
                    {
                        equipmentSets = ListFileNames(
                            Path.Combine(WorkConfigPaths.RootDirectory, "EquipmentSets"),
                            "*.json"),
                        schedules = ListFileNames(
                            Path.Combine(WorkConfigPaths.RootDirectory, "schedules"),
                            "*.json"),
                        focus = ListFileNames(
                            Path.Combine(WorkConfigPaths.RootDirectory, "focus"),
                            "*.json"),
                        workPresets = ListFileNames(
                            Path.Combine(WorkConfigPaths.RootDirectory, "WorkPresets"),
                            "*.json")
                    }
                }
            };
            return JsonSerializer.Serialize(snapshot, SnapshotJsonOptions);
        }

        private static object? SnapshotComponent(AbysmalOrderedWorkGameComponent? component)
        {
            if (component == null)
            {
                return null;
            }
            List<object> entries = new List<object>();
            if (component.entries != null)
            {
                for (int i = 0; i < component.entries.Count; i++)
                {
                    PawnWorkOrder? entry = component.entries[i];
                    if (entry != null)
                    {
                        entries.Add(SnapshotEntry(entry));
                    }
                }
            }
            return new
            {
                entries,
                dressingAnchors = component.dressingAnchors
                    ?? new List<DressingAnchorSettings>(),
                safeZoneNames = component.safeZoneNames ?? new List<string>(),
                safeZoneDefaultEnabled = component.safeZoneDefaultEnabled,
                safeZoneMapOverrides = component.safeZoneMapOverrides
                    ?? new List<SafeZoneMapOverride>(),
                initialized = component.initialized,
                saveEquipmentConfig = component.LocalEquipmentConfig,
                saveScheduleConfig = component.LocalScheduleConfig,
                saveFocusConfig = component.LocalFocusConfig
            };
        }

        private static object SnapshotEntry(PawnWorkOrder entry)
        {
            return new
            {
                pawnId = entry.pawnId,
                policySchemaVersion = entry.policySchemaVersion,
                workTypeOrder = entry.workTypeOrder,
                workOverrides = entry.workOverrides,
                workGiverOrders = entry.workGiverOrders,
                schedulePresetId = entry.schedulePresetId,
                scheduleOverrides = entry.scheduleOverrides,
                hourFocusOverrides = entry.hourFocusOverrides,
                zones = entry.zones,
                hasSharedNormalZone = entry.hasSharedNormalZone,
                sharedNormalZoneUnrestricted = entry.sharedNormalZoneUnrestricted,
                sharedNormalZoneArea = entry.sharedNormalZoneArea,
                safeZoneMapLists = entry.safeZoneMapLists,
                safeZoneRestore = entry.safeZoneRestore,
                mandatoryEquipmentSetIds = entry.mandatoryEquipmentSetIds,
                emergencyEquipmentSetIds = entry.emergencyEquipmentSetIds,
                principalEquipmentSetIds = entry.principalEquipmentSetIds,
                equipmentOverrides = entry.equipmentOverrides,
                inventoryOrder = entry.inventoryOrder,
                inventoryGroups = entry.inventoryGroups,
                pendingWorkRestore = entry.pendingWorkRestore
            };
        }

        private static string SafeReadText(string path)
        {
            try
            {
                return File.Exists(path) ? File.ReadAllText(path) : "";
            }
            catch
            {
                return "";
            }
        }

        private static List<string> ListFileNames(string? directory, string pattern,
            bool excludePending = false)
        {
            List<string> result = new List<string>();
            try
            {
                if (string.IsNullOrEmpty(directory) || !Directory.Exists(directory))
                {
                    return result;
                }
                foreach (string file in Directory.GetFiles(directory!, pattern))
                {
                    string name = Path.GetFileName(file) ?? "";
                    if (excludePending
                        && name.EndsWith(".pending.json", StringComparison.Ordinal))
                    {
                        continue;
                    }
                    if (name.Length > 0)
                    {
                        result.Add(name);
                    }
                }
            }
            catch
            {
                // Snapshot context lists are advisory; cleanup still has the backup.
            }
            result.Sort(StringComparer.Ordinal);
            return result;
        }

        private static void InvalidateAfterSaveCleanup()
        {
            EquipmentDressTracker.ResetAll();
            EquipmentEmergencyService.ResetAll();
            EquipmentTransferTracker.Clear();
            EquipmentCatalogBuilder.Invalidate();
            EquipmentSetStore.NotifyGameContextChanged();
            SchedulePresetStore.NotifyGameContextChanged();
            WorkFocusPresetStore.NotifyGameContextChanged();
            SafeZoneStore.NotifyGameContextChanged();
            HourFocusService.Reset();
            ActiveWorkService.Reset();
            SafeZoneService.Reset();
            WorkOrderService.InvalidateAvailableWorkTypes();
            HiddenWorkTypeService.Invalidate();
        }

        private static SaveCleanupResult Failure(SaveCleanupError error,
            string message, string backupDirectory)
        {
            return new SaveCleanupResult
            {
                Success = false,
                Error = error,
                ErrorMessage = message ?? "",
                BackupDirectory = backupDirectory ?? ""
            };
        }

        private static SaveCleanupResult FailureWithBackup(SaveCleanupError error,
            string message, SaveCleanupBackupResult backup)
        {
            return new SaveCleanupResult
            {
                Success = false,
                Error = error,
                ErrorMessage = message ?? "",
                BackupPath = backup.BackupPath,
                SnapshotPath = backup.SnapshotPath,
                SaveCopyPath = backup.SaveCopyPath,
                BackupDirectory = Path.GetDirectoryName(backup.SnapshotPath) ?? ""
            };
        }
    }
}
