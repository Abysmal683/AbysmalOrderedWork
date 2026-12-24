using System;
using System.Collections.Generic;
using OrderedWork.Config;
using OrderedWork.Core;
using OrderedWork.Services;
using OrderedWork.UI.Layout;
using Verse;

namespace OrderedWork.Data
{
    /// <summary>
    /// Save-scoped store of per-pawn work orders. Kept small: one entry per pawn
    /// that the player has actually edited.
    /// </summary>
    public class OrderedWorkGameComponent : GameComponent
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
        public OrderedWorkGameComponent(Game game) : base()
        {
            UiScrollPane.ResetScrollState();
            HourFocusService.Reset();
            ActiveWorkService.Reset();
            EquipmentCatalogBuilder.Invalidate();
            EquipmentSetStore.NotifyGameContextChanged();
            SafeZoneService.Reset();
        }

        public override void LoadedGame()
        {
            base.LoadedGame();
            UiScrollPane.ResetScrollState();
            EquipmentCatalogBuilder.Invalidate();
            EnsureEquipmentConfigInitialized();
            EquipmentSetStore.NotifyGameContextChanged();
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
            EquipmentCatalogBuilder.Invalidate();
            seedNewGameEquipmentConfig = true;
            try
            {
                EnsureEquipmentConfigInitialized();
            }
            finally
            {
                seedNewGameEquipmentConfig = false;
            }
            EquipmentSetStore.NotifyGameContextChanged();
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
            }
            Scribe_Collections.Look(ref entries, "entries", LookMode.Deep);
            Scribe_Collections.Look(ref dressingAnchors, "dressingAnchors", LookMode.Deep);
            Scribe_Collections.Look(ref safeZoneNames, "safeZoneNames", LookMode.Value);
            Scribe_Values.Look(ref safeZoneDefaultEnabled, "safeZoneDefaultEnabled", false);
            Scribe_Collections.Look(ref safeZoneMapOverrides, "safeZoneMapOverrides",
                LookMode.Deep);
            Scribe_Values.Look(ref initialized, "initialized", false);
            Scribe_Deep.Look(ref scribedEquipmentConfig, "saveEquipmentConfig");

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
                Cleanup();
            }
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
            OrderedWorkSettings settings = OrderedWorkMod.Settings ?? new OrderedWorkSettings();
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
                Log.Warning("[Ordered Work] New-save tag auto-import skipped missing global tags: "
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
            EquipmentCatalogBuilder.Invalidate();
            EquipmentSetStore.NotifyGameContextChanged();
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
            bool keepDestroyed = OrderedWorkMod.Settings != null
                && OrderedWorkMod.Settings.keepDestroyedPawnOrders;
            entries.RemoveAll(e =>
                e == null ||
                e.pawn == null ||
                (!keepDestroyed && e.pawn.Destroyed));
        }

        /// <summary>
        /// Returns the live component, creating one if the game did not auto-register it.
        /// Returns null (and logs) only when no game is loaded or creation fails.
        /// </summary>
        public static OrderedWorkGameComponent GetOrCreate()
        {
            if (Current.Game == null)
            {
                return null!;
            }

            OrderedWorkGameComponent component = Current.Game.GetComponent<OrderedWorkGameComponent>();
            if (component != null)
            {
                return component;
            }

            try
            {
                component = new OrderedWorkGameComponent(Current.Game);
                Current.Game.components.Add(component);
                return component;
            }
            catch (Exception ex)
            {
                Log.Error("[Ordered Work] Could not create OrderedWorkGameComponent: " + ex);
                return null!;
            }
        }
    }
}
