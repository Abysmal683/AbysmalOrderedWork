using System;
using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.Config;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Services;
using AbysmalOrderedWork.UI.Layout;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.Data
{
    /// <summary>
    /// Save-scoped store of per-pawn work orders. Kept small: one entry per pawn
    /// that the player has actually edited.
    /// </summary>
    public class AbysmalOrderedWorkGameComponent : GameComponent
    {
        public List<PawnWorkOrder> entries = new List<PawnWorkOrder>();
        public List<DressingAnchorSettings> dressingAnchors = new List<DressingAnchorSettings>();
        // R34/R48: save-scoped shared safe-zone name list (up to 5); unset resolves
        // to the default [Home]. R48 S77: no legacy migration flag remains.
        public List<string> safeZoneNames = SafeZoneRules.DefaultNames();
        // R39: per-save shared safe-zone enabled default.
        public bool safeZoneDefaultEnabled;
        // R39: optional per-map override blocks; absence inherits the shared default.
        public List<SafeZoneMapOverride> safeZoneMapOverrides = new List<SafeZoneMapOverride>();
        public bool initialized;
        // T4: per-save equipment configuration (local sets + WorkType -> set map).
        private SaveEquipmentConfig localEquipmentConfig = new SaveEquipmentConfig();
        private SaveEquipmentConfigScribe scribedEquipmentConfig = new SaveEquipmentConfigScribe();
        private bool seedNewGameEquipmentConfig;
        // T8: per-save scheduler configuration (local schedule presets).
        private SaveScheduleConfig localScheduleConfig = new SaveScheduleConfig();
        private SaveScheduleConfigScribe scribedScheduleConfig = new SaveScheduleConfigScribe();
        private bool seedNewGameScheduleConfig;
        // T9: per-save focus configuration (local focus presets).
        private SaveFocusConfig localFocusConfig = new SaveFocusConfig();
        private SaveFocusConfigScribe scribedFocusConfig = new SaveFocusConfigScribe();
        private bool seedNewGameFocusConfig;

        /// <summary>T5 accessor: save-local equipment sets.</summary>
        public List<EquipmentSet> LocalEquipmentSets => LocalEquipmentConfig.EquipmentSets;

        /// <summary>T5 accessor: save-local WorkType defName -> equipment set id map.</summary>
        public Dictionary<string, string> WorkTypeEquipmentSetMap =>
            LocalEquipmentConfig.WorkTypeEquipmentSetMap;

        public SaveEquipmentConfig LocalEquipmentConfig
        {
            get
            {
                if (localEquipmentConfig == null)
                {
                    localEquipmentConfig = new SaveEquipmentConfig();
                }
                return localEquipmentConfig;
            }
        }

        public bool EquipmentConfigInitialized => LocalEquipmentConfig.Initialized;

        /// <summary>T8 accessor: save-local scheduler presets.</summary>
        public List<SchedulePresetData> LocalSchedulePresets => LocalScheduleConfig.Presets;

        public SaveScheduleConfig LocalScheduleConfig
        {
            get
            {
                if (localScheduleConfig == null)
                {
                    localScheduleConfig = new SaveScheduleConfig();
                }
                return localScheduleConfig;
            }
        }

        public bool ScheduleConfigInitialized => LocalScheduleConfig.Initialized;

        /// <summary>T9 accessor: save-local focus presets.</summary>
        public List<FocusPresetData> LocalFocusPresets => LocalFocusConfig.Presets;

        public SaveFocusConfig LocalFocusConfig
        {
            get
            {
                if (localFocusConfig == null)
                {
                    localFocusConfig = new SaveFocusConfig();
                }
                return localFocusConfig;
            }
        }

        public bool FocusConfigInitialized => LocalFocusConfig.Initialized;

        /// <summary>
        /// T9: deletes a save-local focus preset. Focus presets are referenced
        /// only by their preset dialog, so deletion never touches pawn data or
        /// the global library.
        /// </summary>
        public bool DeleteLocalFocusPreset(string? id)
        {
            return SaveFocusConfigRules.DeletePreset(LocalFocusConfig, id);
        }

        /// <summary>
        /// T8: deletes a save-local schedule preset. Pawn schedulePresetId links
        /// are left untouched; a dangling link resolves as unlinked at read time
        /// without crashing or deleting pawn data. Never touches the global library.
        /// </summary>
        public bool DeleteLocalSchedulePreset(string? id)
        {
            return SaveScheduleConfigRules.DeletePreset(LocalScheduleConfig, id);
        }

        /// <summary>
        /// T5: deletes a save-local set and clears its WorkType map and pawn role
        /// references consistently. Never touches the global library.
        /// </summary>
        public bool DeleteLocalEquipmentSet(string? id)
        {
            SaveEquipmentConfig config = LocalEquipmentConfig;
            if (!SaveEquipmentConfigRules.DeleteSet(config, id))
            {
                return false;
            }
            if (entries != null)
            {
                foreach (PawnWorkOrder entry in entries)
                {
                    if (entry == null)
                    {
                        continue;
                    }
                    bool changed = EquipmentSetReferenceRules.RemoveSetId(
                        entry.mandatoryEquipmentSetIds, id) |
                        EquipmentSetReferenceRules.RemoveSetId(
                            entry.emergencyEquipmentSetIds, id) |
                        EquipmentSetReferenceRules.RemoveSetId(
                            entry.principalEquipmentSetIds, id);
                    if (changed)
                    {
                        entry.NormalizePolicy();
                        entry.orderVersion++;
                    }
                }
            }
            return true;
        }

        // RimWorld instantiates GameComponents with Activator.CreateInstance(type, game),
        // so the subclass must expose a (Game) constructor. Verse.GameComponent itself only
        // has a protected parameterless constructor, so it is called implicitly here.
        public AbysmalOrderedWorkGameComponent(Game game) : base()
        {
            UiScrollPane.ResetScrollState();
            HourFocusService.Reset();
            ActiveWorkService.Reset();
            EquipmentEmergencyService.ResetAll();
            EquipmentCatalogBuilder.Invalidate();
            EquipmentSetStore.NotifyGameContextChanged();
            SchedulePresetStore.NotifyGameContextChanged();
            WorkFocusPresetStore.NotifyGameContextChanged();
            SafeZoneService.Reset();
        }

        public override void LoadedGame()
        {
            base.LoadedGame();
            UiScrollPane.ResetScrollState();
            EquipmentEmergencyService.ResetAll();
            EquipmentCatalogBuilder.Invalidate();
            EnsureEquipmentConfigInitialized();
            EnsureScheduleConfigInitialized();
            EnsureFocusConfigInitialized();
            EquipmentSetStore.NotifyGameContextChanged();
            SchedulePresetStore.NotifyGameContextChanged();
            WorkFocusPresetStore.NotifyGameContextChanged();
            DressingAnchorService.Reconcile(this);
            SafeZoneService.Reset();
            SafeZoneStore.EnsureInitialized(this);
            SafeZoneStore.NotifyGameContextChanged();
            RevalidateHiddenLayer();
            SafeZoneTriggers.Notify(SafeZoneTrigger.Load, null);
        }

        public override void StartedNewGame()
        {
            base.StartedNewGame();
            UiScrollPane.ResetScrollState();
            EquipmentEmergencyService.ResetAll();
            EquipmentCatalogBuilder.Invalidate();
            seedNewGameEquipmentConfig = true;
            seedNewGameScheduleConfig = true;
            seedNewGameFocusConfig = true;
            try
            {
                EnsureEquipmentConfigInitialized();
                EnsureScheduleConfigInitialized();
                EnsureFocusConfigInitialized();
            }
            finally
            {
                seedNewGameEquipmentConfig = false;
                seedNewGameScheduleConfig = false;
                seedNewGameFocusConfig = false;
            }
            EquipmentSetStore.NotifyGameContextChanged();
            SchedulePresetStore.NotifyGameContextChanged();
            WorkFocusPresetStore.NotifyGameContextChanged();
            SafeZoneService.Reset();
            SafeZoneStore.EnsureInitialized(this);
            SafeZoneStore.NotifyGameContextChanged();
            RevalidateHiddenLayer();
            SafeZoneTriggers.Notify(SafeZoneTrigger.Spawn, null);
        }

        private static void RevalidateHiddenLayer()
        {
            HiddenWorkTypeService.Invalidate();
            WorkOrderService.InvalidateAvailableWorkTypes();
            if (Find.Maps == null)
            {
                return;
            }
            foreach (Map map in Find.Maps)
            {
                if (map == null || map.mapPawns == null)
                {
                    continue;
                }
                foreach (Pawn pawn in map.mapPawns.FreeColonists)
                {
                    HiddenWorkTypeService.RefreshPawn(pawn);
                }
            }
        }

        public override void ExposeData()
        {
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                SyncEquipmentConfigToScribe();
                SyncScheduleConfigToScribe();
                SyncFocusConfigToScribe();
            }
            Scribe_Collections.Look(ref entries, "entries", LookMode.Deep);
            Scribe_Collections.Look(ref dressingAnchors, "dressingAnchors", LookMode.Deep);
            Scribe_Collections.Look(ref safeZoneNames, "safeZoneNames", LookMode.Value);
            Scribe_Values.Look(ref safeZoneDefaultEnabled, "safeZoneDefaultEnabled", false);
            Scribe_Collections.Look(ref safeZoneMapOverrides, "safeZoneMapOverrides",
                LookMode.Deep);
            Scribe_Values.Look(ref initialized, "initialized", false);
            Scribe_Deep.Look(ref scribedEquipmentConfig, "saveEquipmentConfig");
            Scribe_Deep.Look(ref scribedScheduleConfig, "saveScheduleConfig");
            Scribe_Deep.Look(ref scribedFocusConfig, "saveFocusConfig");

            if (Scribe.mode == LoadSaveMode.LoadingVars && entries == null)
            {
                entries = new List<PawnWorkOrder>();
            }
            if (Scribe.mode == LoadSaveMode.LoadingVars && dressingAnchors == null)
            {
                dressingAnchors = new List<DressingAnchorSettings>();
            }
            if (Scribe.mode == LoadSaveMode.LoadingVars && safeZoneMapOverrides == null)
            {
                safeZoneMapOverrides = new List<SafeZoneMapOverride>();
            }
            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                if (scribedEquipmentConfig == null)
                {
                    scribedEquipmentConfig = new SaveEquipmentConfigScribe();
                }
                scribedEquipmentConfig.EnsureCollections();
                if (scribedScheduleConfig == null)
                {
                    scribedScheduleConfig = new SaveScheduleConfigScribe();
                }
                scribedScheduleConfig.EnsureCollections();
                if (scribedFocusConfig == null)
                {
                    scribedFocusConfig = new SaveFocusConfigScribe();
                }
                scribedFocusConfig.EnsureCollections();
                // R48 S77: a missing shared list resolves to the default [Home]; a
                // stored explicit empty list stays empty.
                safeZoneNames = safeZoneNames == null
                    ? SafeZoneRules.DefaultNames()
                    : SafeZoneRules.NormalizeNames(safeZoneNames);
                PolicyValidation.NormalizeSafeZoneMapOverrides(safeZoneMapOverrides);
            }
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                LoadEquipmentConfigFromScribe();
                LoadScheduleConfigFromScribe();
                LoadFocusConfigFromScribe();
                Cleanup();
            }
        }

        /// <summary>
        /// Inside-save cleanup: clears this save's mod-owned component data, safe-zone
        /// configuration and save-local config blocks, marks local configs initialized
        /// so the one-load migration cannot re-import global libraries, and syncs the
        /// Scribe DTOs. Vanilla areas, pawn state, timetable and work priorities are
        /// never touched here.
        /// </summary>
        public void ClearSaveDataForCleanup()
        {
            if (entries != null)
            {
                entries.Clear();
            }
            if (dressingAnchors != null)
            {
                dressingAnchors.Clear();
            }
            safeZoneNames = new List<string>();
            safeZoneDefaultEnabled = false;
            if (safeZoneMapOverrides != null)
            {
                safeZoneMapOverrides.Clear();
            }
            initialized = true;
            SaveCleanupRules.ClearSaveEquipmentConfig(LocalEquipmentConfig);
            SaveCleanupRules.ClearSaveScheduleConfig(LocalScheduleConfig);
            SaveCleanupRules.ClearSaveFocusConfig(LocalFocusConfig);
            SyncEquipmentConfigToScribe();
            SyncScheduleConfigToScribe();
            SyncFocusConfigToScribe();
        }

        private void LoadEquipmentConfigFromScribe()
        {
            if (scribedEquipmentConfig == null)
            {
                scribedEquipmentConfig = new SaveEquipmentConfigScribe();
            }
            localEquipmentConfig = scribedEquipmentConfig.ToConfig();
            scribedEquipmentConfig.Apply(localEquipmentConfig);
        }

        private void SyncEquipmentConfigToScribe()
        {
            if (localEquipmentConfig == null)
            {
                localEquipmentConfig = new SaveEquipmentConfig();
            }
            if (scribedEquipmentConfig == null)
            {
                scribedEquipmentConfig = new SaveEquipmentConfigScribe();
            }
            scribedEquipmentConfig.Apply(localEquipmentConfig);
        }

        private void LoadScheduleConfigFromScribe()
        {
            if (scribedScheduleConfig == null)
            {
                scribedScheduleConfig = new SaveScheduleConfigScribe();
            }
            localScheduleConfig = scribedScheduleConfig.ToConfig();
            scribedScheduleConfig.Apply(localScheduleConfig);
        }

        private void SyncScheduleConfigToScribe()
        {
            if (localScheduleConfig == null)
            {
                localScheduleConfig = new SaveScheduleConfig();
            }
            if (scribedScheduleConfig == null)
            {
                scribedScheduleConfig = new SaveScheduleConfigScribe();
            }
            scribedScheduleConfig.Apply(localScheduleConfig);
        }

        private void LoadFocusConfigFromScribe()
        {
            if (scribedFocusConfig == null)
            {
                scribedFocusConfig = new SaveFocusConfigScribe();
            }
            localFocusConfig = scribedFocusConfig.ToConfig();
            scribedFocusConfig.Apply(localFocusConfig);
        }

        private void SyncFocusConfigToScribe()
        {
            if (localFocusConfig == null)
            {
                localFocusConfig = new SaveFocusConfig();
            }
            if (scribedFocusConfig == null)
            {
                scribedFocusConfig = new SaveFocusConfigScribe();
            }
            scribedFocusConfig.Apply(localFocusConfig);
        }

        /// <summary>
        /// T8 one-time copy migration/seeding for the save-local scheduler
        /// config. Only reads the fixed global scheduler library while the
        /// marker is absent; initialized saves never re-sync. Called from game
        /// lifecycle hooks only.
        /// </summary>
        private void EnsureScheduleConfigInitialized()
        {
            if (localScheduleConfig == null)
            {
                localScheduleConfig = new SaveScheduleConfig();
            }
            if (!SaveScheduleConfigRules.ShouldSeedFromSource(localScheduleConfig))
            {
                return;
            }
            if (seedNewGameScheduleConfig)
            {
                SeedNewSaveScheduleConfig();
                return;
            }
            List<SchedulePresetData> source = LoadGlobalSchedulePresets();
            localScheduleConfig = SaveScheduleConfigRules.CreateFromSource(
                source,
                initialized: true);
            SyncScheduleConfigToScribe();
        }

        /// <summary>
        /// T8 new-save seeding: honors the Scheduler auto-import settings
        /// (None/List/All + selected list) once on StartedNewGame; existing
        /// saves keep the one-time copy-all migration above.
        /// </summary>
        private void SeedNewSaveScheduleConfig()
        {
            AbysmalOrderedWorkSettings settings = AbysmalOrderedWorkMod.Settings ?? new AbysmalOrderedWorkSettings();
            List<SchedulePresetData> source = LoadGlobalSchedulePresets();
            SaveScheduleConfig seeded = new SaveScheduleConfig
            {
                SchemaVersion = SaveScheduleConfig.CurrentSchemaVersion,
                Initialized = true
            };
            ScheduleNewSaveAutoImportResult result =
                SaveScheduleConfigRules.SeedNewSaveFromAutoImport(
                    seeded,
                    source,
                    AutoImportRules.NormalizeMode(settings.autoImportSchedulerMode),
                    settings.autoImportSchedulerList);
            if (result.MissingSelectedNames.Count > 0)
            {
                Log.Warning("[Abysmal Ordered Work] New-save schedule auto-import skipped missing global schedule presets: "
                    + string.Join(", ", result.MissingSelectedNames));
            }
            localScheduleConfig = seeded;
            SyncScheduleConfigToScribe();
        }

        private static List<SchedulePresetData> LoadGlobalSchedulePresets()
        {
            List<SchedulePresetData> result = new List<SchedulePresetData>();
            foreach (SchedulePreset preset in SchedulePresetStore.LoadLibraryAll())
            {
                SchedulePresetData? data = SchedulePresetStore.ToData(preset);
                if (data != null)
                {
                    result.Add(data);
                }
            }
            return result;
        }

        /// <summary>
        /// T9 one-time copy migration/seeding for the save-local focus config.
        /// Only reads the fixed global focus library while the marker is absent;
        /// initialized saves never re-sync. Called from lifecycle hooks only.
        /// </summary>
        private void EnsureFocusConfigInitialized()
        {
            if (localFocusConfig == null)
            {
                localFocusConfig = new SaveFocusConfig();
            }
            if (!SaveFocusConfigRules.ShouldSeedFromSource(localFocusConfig))
            {
                return;
            }
            if (seedNewGameFocusConfig)
            {
                SeedNewSaveFocusConfig();
                return;
            }
            List<FocusPresetData> source = LoadGlobalFocusPresets();
            localFocusConfig = SaveFocusConfigRules.CreateFromSource(
                source,
                initialized: true);
            SyncFocusConfigToScribe();
        }

        /// <summary>
        /// T9 new-save seeding: honors the Focus auto-import settings
        /// (None/List/All + selected list) once on StartedNewGame; existing
        /// saves keep the one-time copy-all migration above.
        /// </summary>
        private void SeedNewSaveFocusConfig()
        {
            AbysmalOrderedWorkSettings settings = AbysmalOrderedWorkMod.Settings ?? new AbysmalOrderedWorkSettings();
            List<FocusPresetData> source = LoadGlobalFocusPresets();
            SaveFocusConfig seeded = new SaveFocusConfig
            {
                SchemaVersion = SaveFocusConfig.CurrentSchemaVersion,
                Initialized = true
            };
            FocusNewSaveAutoImportResult result =
                SaveFocusConfigRules.SeedNewSaveFromAutoImport(
                    seeded,
                    source,
                    AutoImportRules.NormalizeMode(settings.autoImportFocusMode),
                    settings.autoImportFocusList);
            if (result.MissingSelectedNames.Count > 0)
            {
                Log.Warning("[Abysmal Ordered Work] New-save focus auto-import skipped missing global focus presets: "
                    + string.Join(", ", result.MissingSelectedNames));
            }
            localFocusConfig = seeded;
            SyncFocusConfigToScribe();
        }

        private static List<FocusPresetData> LoadGlobalFocusPresets()
        {
            List<FocusPresetData> result = new List<FocusPresetData>();
            foreach (WorkFocusPreset preset in WorkFocusPresetStore.LoadLibraryAll())
            {
                FocusPresetData? data = WorkFocusPresetStore.ToData(preset);
                if (data != null)
                {
                    result.Add(data);
                }
            }
            return result;
        }

        /// <summary>
        /// One-time copy migration/seeding for the save-local equipment config.
        /// Only reads the global library/active profile while the marker is absent;
        /// initialized saves never re-sync. Called from game lifecycle hooks only.
        /// </summary>
        private void EnsureEquipmentConfigInitialized()
        {
            if (localEquipmentConfig == null)
            {
                localEquipmentConfig = new SaveEquipmentConfig();
            }
            if (!SaveEquipmentConfigRules.ShouldSeedFromSource(localEquipmentConfig))
            {
                return;
            }
            if (seedNewGameEquipmentConfig)
            {
                SeedNewSaveEquipmentConfig();
                return;
            }
            List<EquipmentSet> sourceSets = EquipmentSetStore.LoadLibraryAll();
            WorkConfigLoadResult activeProfile = WorkConfigStore.LoadCachedActive();
            Dictionary<string, string> assignments =
                activeProfile?.Profile?.EquipmentSetAssignments()
                ?? new Dictionary<string, string>();
            localEquipmentConfig = SaveEquipmentConfigRules.CreateFromSource(
                sourceSets,
                assignments,
                initialized: true);
            SyncEquipmentConfigToScribe();
        }

        /// <summary>
        /// T10/Batch 3a new-save seeding: only Tags auto-import is honored today
        /// (Scheduler/Focus settings persist for later per-save stores). Reads the
        /// global library and current ModSettings once on StartedNewGame; existing
        /// saves keep the one-time copy-all migration above.
        /// </summary>
        private void SeedNewSaveEquipmentConfig()
        {
            AbysmalOrderedWorkSettings settings = AbysmalOrderedWorkMod.Settings ?? new AbysmalOrderedWorkSettings();
            List<EquipmentSet> sourceSets = EquipmentSetStore.LoadLibraryAll();
            List<WorkTypeClothingTag> template = new List<WorkTypeClothingTag>();
            if (settings.workTypeClothingTags != null)
            {
                foreach (WorkTypeClothingTagEntry entry in settings.workTypeClothingTags)
                {
                    if (entry != null)
                    {
                        template.Add(new WorkTypeClothingTag(entry.workTypeDefName,
                            entry.tagName));
                    }
                }
            }
            SaveEquipmentConfig seeded = new SaveEquipmentConfig
            {
                SchemaVersion = SaveEquipmentConfig.CurrentSchemaVersion,
                Initialized = true
            };
            NewSaveAutoImportResult result = SaveEquipmentConfigRules.SeedNewSaveFromAutoImport(
                seeded,
                sourceSets,
                AutoImportRules.NormalizeMode(settings.autoImportTagsMode),
                settings.autoImportTagsList,
                settings.autoImportTagsIncludeWorkTypes,
                template);
            if (result.MissingSelectedTagNames.Count > 0
                || result.MissingTemplateTagNames.Count > 0)
            {
                List<string> missing = new List<string>(result.MissingSelectedTagNames);
                foreach (string name in result.MissingTemplateTagNames)
                {
                    if (!AutoImportRules.ContainsExact(missing, name))
                    {
                        missing.Add(name);
                    }
                }
                Log.Warning("[Abysmal Ordered Work] New-save tag auto-import skipped missing global tags: "
                    + string.Join(", ", missing));
            }
            localEquipmentConfig = seeded;
            SyncEquipmentConfigToScribe();
        }

        /// <summary>
        /// Initializes the colony as soon as a map exists, even if the vanilla Work tab is
        /// opened first. Idempotent: EnsureColonyInitialized returns once initialized is set.
        /// </summary>
        public override void GameComponentTick()
        {
            if (!initialized && Find.CurrentMap != null)
            {
                WorkOrderService.EnsureColonyInitialized();
            }
            if (Find.TickManager != null && Find.TickManager.TicksGame % 2500 == 0)
            {
                HourFocusService.OnHourBoundary();
                DressingAnchorService.PruneMissingMaps();
            }
            if (Find.TickManager != null && Find.TickManager.TicksGame % 250 == 0)
            {
                SafeZoneService.Tick();
            }
            EquipmentTransferTracker.Tick();
        }

        public PawnWorkOrder? GetEntry(Pawn? pawn)
        {
            if (pawn == null || entries == null)
            {
                return null;
            }
            for (int i = 0; i < entries.Count; i++)
            {
                PawnWorkOrder entry = entries[i];
                if (entry != null && entry.pawn == pawn)
                {
                    return entry;
                }
            }
            return null;
        }

        public PawnWorkOrder? GetOrCreateEntry(Pawn? pawn)
        {
            if (pawn == null)
            {
                return null;
            }
            PawnWorkOrder? entry = GetEntry(pawn);
            if (entry == null)
            {
                entry = new PawnWorkOrder { pawn = pawn, pawnId = pawn.GetUniqueLoadID() };
                if (entries == null)
                {
                    entries = new List<PawnWorkOrder>();
                }
                entries.Add(entry);
            }
            entry.NormalizePolicy();
            return entry;
        }

        public void SetOrder(Pawn pawn, List<string> order)
        {
            if (pawn == null)
            {
                return;
            }
            if (entries == null)
            {
                entries = new List<PawnWorkOrder>();
            }

            PawnWorkOrder? entry = GetEntry(pawn);
            if (entry == null)
            {
                entry = new PawnWorkOrder { pawn = pawn };
                entries.Add(entry);
            }
            entry.workTypeOrder = order != null ? new List<string>(order) : new List<string>();
            entry.orderVersion++;
        }

        /// <summary>
        /// Drops null entries and entries whose pawn was destroyed. Dead (but not destroyed)
        /// pawns keep their order so a resurrection can reapply it.
        /// </summary>
        public void Cleanup()
        {
            HourFocusService.Reset();
            ActiveWorkService.Reset();
            EquipmentEmergencyService.ResetAll();
            EquipmentCatalogBuilder.Invalidate();
            EquipmentSetStore.NotifyGameContextChanged();
            SchedulePresetStore.NotifyGameContextChanged();
            WorkFocusPresetStore.NotifyGameContextChanged();
            DressingAnchorService.Reconcile(this);
            PolicyValidation.NormalizeSafeZoneMapOverrides(safeZoneMapOverrides);
            if (entries == null)
            {
                return;
            }
            for (int i = 0; i < entries.Count; i++)
            {
                PawnWorkOrder entry = entries[i];
                if (entry == null || entry.safeZoneRestore == null)
                {
                    continue;
                }
                if (entry.pawn == null || entry.pawn.Dead || entry.pawn.Destroyed)
                {
                    entry.safeZoneRestore.Clear();
                }
            }
            bool keepDestroyed = AbysmalOrderedWorkMod.Settings != null
                && AbysmalOrderedWorkMod.Settings.keepDestroyedPawnOrders;
            entries.RemoveAll(e =>
                e == null ||
                e.pawn == null ||
                (!keepDestroyed && e.pawn.Destroyed));
        }

        /// <summary>
        /// Returns the live component, creating one if the game did not auto-register it.
        /// Returns null (and logs) only when no game is loaded or creation fails.
        /// </summary>
        public static AbysmalOrderedWorkGameComponent GetOrCreate()
        {
            if (Current.Game == null)
            {
                return null!;
            }

            AbysmalOrderedWorkGameComponent component = Current.Game.GetComponent<AbysmalOrderedWorkGameComponent>();
            if (component != null)
            {
                return component;
            }

            try
            {
                component = new AbysmalOrderedWorkGameComponent(Current.Game);
                Current.Game.components.Add(component);
                return component;
            }
            catch (Exception ex)
            {
                Log.Error("[Abysmal Ordered Work] Could not create AbysmalOrderedWorkGameComponent: " + ex);
                return null!;
            }
        }
    }
}
