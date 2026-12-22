using System;
using System.Collections.Generic;
using OrderedWork.Config;
using OrderedWork.Core;
using OrderedWork.Services;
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
        // S34: save-scoped safe-zone name list (up to 5). The initialized flag marks
        // that legacy global names were already migrated into this save once.
        public List<string> safeZoneNames = new List<string>();
        public bool safeZoneNamesInitialized;
        // R39: per-save global default enabled (per-save replacement for the legacy mod setting).
        public bool safeZoneDefaultEnabled;
        public bool safeZoneDefaultEnabledInitialized;
        // R39 legacy: retired with the R47 S73 linked maps model. Kept only so
        // old saves scribe cleanly; no longer read for source-map selection and
        // cleared by SafeZoneStore.EnsureInitialized migration.
        public int safeZoneSourceMapUniqueId = SafeZoneRules.UnsetMapUniqueId;
        public bool safeZoneSourceMapSentinelMigrated = true;
        // R39: optional per-map override blocks; absence inherits the global default.
        public List<SafeZoneMapOverride> safeZoneMapOverrides = new List<SafeZoneMapOverride>();
        public bool initialized;

        // RimWorld instantiates GameComponents with Activator.CreateInstance(type, game),
        // so the subclass must expose a (Game) constructor. Verse.GameComponent itself only
        // has a protected parameterless constructor, so it is called implicitly here.
        public OrderedWorkGameComponent(Game game) : base()
        {
            HourFocusService.Reset();
            ActiveWorkService.Reset();
            EquipmentCatalogBuilder.Invalidate();
            SafeZoneService.Reset();
        }

        public override void LoadedGame()
        {
            base.LoadedGame();
            EquipmentCatalogBuilder.Invalidate();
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
            EquipmentCatalogBuilder.Invalidate();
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
            Scribe_Collections.Look(ref entries, "entries", LookMode.Deep);
            Scribe_Collections.Look(ref dressingAnchors, "dressingAnchors", LookMode.Deep);
            Scribe_Collections.Look(ref safeZoneNames, "safeZoneNames", LookMode.Value);
            Scribe_Values.Look(ref safeZoneNamesInitialized, "safeZoneNamesInitialized", false);
            Scribe_Values.Look(ref safeZoneDefaultEnabled, "safeZoneDefaultEnabled", false);
            Scribe_Values.Look(ref safeZoneDefaultEnabledInitialized,
                "safeZoneDefaultEnabledInitialized", false);
            Scribe_Values.Look(ref safeZoneSourceMapUniqueId,
                "safeZoneSourceMapUniqueId", SafeZoneRules.UnsetMapUniqueId);
            Scribe_Values.Look(ref safeZoneSourceMapSentinelMigrated,
                "safeZoneSourceMapSentinelMigrated", false);
            Scribe_Collections.Look(ref safeZoneMapOverrides, "safeZoneMapOverrides",
                LookMode.Deep);
            Scribe_Values.Look(ref initialized, "initialized", false);

            if (Scribe.mode == LoadSaveMode.LoadingVars && entries == null)
            {
                entries = new List<PawnWorkOrder>();
            }
            if (Scribe.mode == LoadSaveMode.LoadingVars && dressingAnchors == null)
            {
                dressingAnchors = new List<DressingAnchorSettings>();
            }
            if (Scribe.mode == LoadSaveMode.LoadingVars && safeZoneNames == null)
            {
                safeZoneNames = new List<string>();
            }
            if (Scribe.mode == LoadSaveMode.LoadingVars && safeZoneMapOverrides == null)
            {
                safeZoneMapOverrides = new List<SafeZoneMapOverride>();
            }
            if (Scribe.mode == LoadSaveMode.LoadingVars && safeZoneNamesInitialized)
            {
                safeZoneNames = SafeZoneRules.NormalizeNames(safeZoneNames);
            }
            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                if (!safeZoneSourceMapSentinelMigrated)
                {
                    // Legacy saves stored 0 as the unset sentinel; a positive stored
                    // id is kept so the normal-zone migration can read the old
                    // principal map before the field is retired.
                    if (safeZoneSourceMapUniqueId <= 0)
                    {
                        safeZoneSourceMapUniqueId = SafeZoneRules.UnsetMapUniqueId;
                    }
                    safeZoneSourceMapSentinelMigrated = true;
                }
                else if (safeZoneSourceMapUniqueId < 0)
                {
                    safeZoneSourceMapUniqueId = SafeZoneRules.UnsetMapUniqueId;
                }
                PolicyValidation.NormalizeSafeZoneMapOverrides(safeZoneMapOverrides);
            }
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                Cleanup();
            }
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
