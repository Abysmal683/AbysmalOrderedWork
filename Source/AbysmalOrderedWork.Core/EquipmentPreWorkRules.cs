using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace AbysmalOrderedWork.Core
{
    /// <summary>
    /// Pure gate for the pre-work equipment hook. It uses def names only so the
    /// decision stays testable without RimWorld types.
    /// </summary>
    public static class EquipmentPreWorkRules
    {
        private static readonly HashSet<string> excludedJobDefs = new HashSet<string>(
            new[]
            {
                "Wear",
                "Equip",
                "TakeInventory",
                "Ingest",
                "LayDown",
                "Goto",
                "Wait",
                "Idle",
                "Flee",
                "AttackMelee",
                "UseVerbOnThing"
            },
            StringComparer.Ordinal);

        public static bool ShouldPrepare(string? workGiverDefName, string? jobDefName, bool playerForced, bool fromQueue, bool emergency)
        {
            if (playerForced)
            {
                return false;
            }

            // Vanilla flags life-at-stake givers with WorkGiverDef.emergency (the
            // "(E)" shown in the Work tab): firefighting, urgent tending,
            // emergency treatment. Dressing must never delay those, so the
            // protocol does not start for them. Combat is unrelated: no combat
            // giver carries this flag.
            if (emergency)
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(workGiverDefName)
                || string.IsNullOrWhiteSpace(jobDefName)
                || excludedJobDefs.Contains(jobDefName)
                || EquipmentPlanJobRules.IsPlanJobDefName(jobDefName))
            {
                return false;
            }

            return true;
        }

        public static bool NeedsInventoryReleaseBeforeWork(bool transitioningSession,
            bool hasSurplus)
        {
            return transitioningSession || hasSurplus;
        }
    }

    /// <summary>
    /// Def-name rules for the jobs that belong to one equipment plan cycle.
    /// Name-based so the tracker and tests never need a live DefDatabase.
    /// </summary>
    public static class EquipmentPlanJobRules
    {
        private static readonly HashSet<string> planJobDefNames = new HashSet<string>(
            new[]
            {
                "Wear",
                "Equip",
                "TakeInventory",
                "TakeCountToInventory",
                "AbysmalOrderedWork_WearFromInventory_Drop",
                "AbysmalOrderedWork_WearFromInventory_Store",
                "AbysmalOrderedWork_WearFromGround_Drop",
                "AbysmalOrderedWork_WearFromGround_Store",
                "AbysmalOrderedWork_WearFromOutfitStand_Drop",
                "AbysmalOrderedWork_WearFromOutfitStand_Store",
                "AbysmalOrderedWork_EquipmentIntent",
                "AbysmalOrderedWork_EquipFromInventory",
                "AbysmalOrderedWork_TakeFromContainer",
                "AbysmalOrderedWork_CleanInventory",
                "AbysmalOrderedWork_RemoveAllWorn_Drop",
                "AbysmalOrderedWork_RemoveAllWorn_Store"
            },
            StringComparer.Ordinal);

        public static bool IsPlanJobDefName(string? defName)
        {
            return !string.IsNullOrWhiteSpace(defName)
                && planJobDefNames.Contains(defName);
        }

        public static bool HasPendingPlan(bool trackedCurrent, bool trackedQueued,
            bool equipmentJobCurrent, bool equipmentJobQueued)
        {
            return trackedCurrent || trackedQueued
                || equipmentJobCurrent || equipmentJobQueued;
        }
    }

    public enum EquipmentCycleDecision
    {
        StartPlan = 0,
        DeferToPendingPlan = 1,
        SkipNoOp = 2
    }

    /// <summary>
    /// Pure one-plan-per-cycle gate. A pending plan owns the pawn until its
    /// equipment jobs finish. Afterwards a new cycle starts on a different
    /// WorkType, a changed equipment state, an explicit manual action or when
    /// the no-op backoff elapsed; the same workType + state inside the backoff
    /// is skipped so short jobs do not rebuild the same no-op plan.
    /// </summary>
    public static class EquipmentCycleRules
    {
        public const int NoOpBackoffTicks = 600;

        public static string NoOpSignature(string? workTypeDefName,
            string? equipmentStateHash)
        {
            string workType = string.IsNullOrWhiteSpace(workTypeDefName)
                ? "-" : workTypeDefName!.Trim();
            return workType + "|" + (equipmentStateHash ?? "");
        }

        public static int NoOpBackoffUntil(int now, int backoffTicks)
        {
            return now + Math.Max(0, backoffTicks);
        }

        public static bool IsNoOpCovered(string? lastSignature,
            string? currentSignature, int now, int backoffUntil)
        {
            return !string.IsNullOrEmpty(lastSignature)
                && string.Equals(lastSignature, currentSignature, StringComparison.Ordinal)
                && now < backoffUntil;
        }

        public static bool StartsNewCycle(string? cycleWorkType,
            string? workTypeDefName, string? cycleStateHash,
            string? equipmentStateHash)
        {
            return !string.Equals(cycleWorkType ?? "", workTypeDefName ?? "",
                    StringComparison.Ordinal)
                || !string.Equals(cycleStateHash ?? "", equipmentStateHash ?? "",
                    StringComparison.Ordinal);
        }

        public static EquipmentCycleDecision Decide(bool pendingPlan,
            bool manualAction, bool newCycle, bool noOpCovered)
        {
            if (pendingPlan)
            {
                return EquipmentCycleDecision.DeferToPendingPlan;
            }
            if (manualAction || newCycle)
            {
                return EquipmentCycleDecision.StartPlan;
            }
            return noOpCovered
                ? EquipmentCycleDecision.SkipNoOp
                : EquipmentCycleDecision.StartPlan;
        }

        public static string HashState(IEnumerable<string>? tokens)
        {
            if (tokens == null)
            {
                return "empty";
            }
            List<string> sorted = tokens
                .Where(token => !string.IsNullOrWhiteSpace(token))
                .OrderBy(token => token, StringComparer.Ordinal)
                .ToList();
            if (sorted.Count == 0)
            {
                return "empty";
            }
            uint hash = 2166136261;
            foreach (string token in sorted)
            {
                foreach (char value in token)
                {
                    hash ^= value;
                    hash *= 16777619;
                }
                hash ^= '\n';
                hash *= 16777619;
            }
            return hash.ToString("x8", CultureInfo.InvariantCulture);
        }
    }

    /// <summary>
    /// Pure pending-as-worn rules. A pending wear/equip target is treated as if
    /// it were already worn/equipped for its slot: the planner compares tag
    /// priority, Def and quality against it and never queues a second item for
    /// a slot that already has a pending target.
    /// </summary>
    public static class EquipmentPendingWearRules
    {
        public static bool BlocksSlot(bool sameDef, bool footprintOverlaps)
        {
            return sameDef || footprintOverlaps;
        }

        public static bool PendingMatchesOrBeats(int candidateRank, int candidateOrder,
            int pendingRank, int pendingOrder, bool sameDef, int candidateQualityDelta)
        {
            if (candidateRank != pendingRank)
            {
                return candidateRank > pendingRank;
            }
            if (candidateOrder != pendingOrder)
            {
                return candidateOrder > pendingOrder;
            }
            if (!sameDef)
            {
                return false;
            }
            return candidateQualityDelta <= 0;
        }

        /// <summary>
        /// B4 no-downgrade comparison: the candidate is blocked only when the
        /// pending wear/equip target occupies the slot and matches or beats it.
        /// A better candidate is allowed to replace a worse pending target.
        /// </summary>
        public static bool PendingBlocksCandidate(bool sameDef, bool footprintOverlaps,
            int candidateRank, int candidateOrder, int pendingRank, int pendingOrder,
            int candidateQualityDelta)
        {
            return BlocksSlot(sameDef, footprintOverlaps)
                && PendingMatchesOrBeats(candidateRank, candidateOrder,
                    pendingRank, pendingOrder, sameDef, candidateQualityDelta);
        }

        /// <summary>
        /// Worn comparison: a higher-priority candidate may replace worn gear;
        /// a lower-priority candidate is blocked; at equal priority a different
        /// Def follows the plan order while the same Def only upgrades when the
        /// replacement comparison accepts the candidate.
        /// </summary>
        public static bool WornBlocksCandidate(int candidateRank, int candidateOrder,
            int wornRank, int wornOrder, bool sameDef, bool replaceSameDef)
        {
            if (candidateRank < wornRank
                || (candidateRank == wornRank && candidateOrder < wornOrder))
            {
                return false;
            }
            if (candidateRank > wornRank
                || (candidateRank == wornRank && candidateOrder > wornOrder))
            {
                return true;
            }
            return sameDef && !replaceSameDef;
        }
    }

    /// <summary>
    /// Physical source of an apparel, weapon or inventory item. Vanilla uses two
    /// storage models: spawned things (ground, stockpiles and shelves keep their
    /// items spawned on map cells through SlotGroup/ISlotGroupParent) and
    /// buildings that own a ThingOwner (IThingHolder: outfit stands, bookcases
    /// and DLC/mod containers).
    /// </summary>
    public enum EquipmentItemSource
    {
        Ground = 0,
        Inventory = 1,
        OutfitStand = 2,
        ApparelSource = 3,
        Container = 4
    }

    /// <summary>
    /// Pure container extraction rules mirroring the vanilla API contract:
    /// a building that owns inventory is only usable when it is spawned on the
    /// pawn map, player owned, not forbidden for the pawn and allows removing
    /// its contents (IApparelSource.ApparelSourceEnabled / IHaulSource.HaulSourceEnabled).
    /// </summary>
    public static class EquipmentContainerRules
    {
        public static bool CanExtractFromBuilding(bool spawned, bool sameMap,
            bool playerOwned, bool forbidden, bool removalEnabled)
        {
            return spawned && sameMap && playerOwned && !forbidden && removalEnabled;
        }

        public static EquipmentItemSource Classify(bool spawned, bool inPawnInventory,
            bool heldByApparelSource, bool heldByOutfitStand)
        {
            if (spawned)
            {
                return EquipmentItemSource.Ground;
            }
            if (inPawnInventory)
            {
                return EquipmentItemSource.Inventory;
            }
            if (heldByOutfitStand)
            {
                return EquipmentItemSource.OutfitStand;
            }
            return heldByApparelSource
                ? EquipmentItemSource.ApparelSource
                : EquipmentItemSource.Container;
        }

        public static bool IsHeldSource(EquipmentItemSource source)
        {
            return source == EquipmentItemSource.OutfitStand
                || source == EquipmentItemSource.ApparelSource
                || source == EquipmentItemSource.Container;
        }

        /// <summary>
        /// Vanilla JobDriver_Equip handles a spawned weapon, a weapon in pawn
        /// inventory and a weapon held by Building_OutfitStand only; every other
        /// holder needs the take to inventory step before equipping.
        /// </summary>
        public static bool NeedsTakeStepBeforeEquip(EquipmentItemSource source)
        {
            return source == EquipmentItemSource.ApparelSource
                || source == EquipmentItemSource.Container;
        }

        /// <summary>
        /// Vanilla JobDriver_Wear natively handles apparel held by any Thing
        /// implementing IApparelSource (Building_OutfitStand, kid stand and DLC
        /// or mod apparel sources): it reserves the parent holder, walks to its
        /// InteractionCell, calls IApparelSource.RemoveApparel and wears the
        /// piece with vanilla replacement behavior. Abysmal Ordered Work must use the
        /// vanilla Wear job for these sources instead of a custom container wear.
        /// </summary>
        public static bool UsesVanillaWearJob(EquipmentItemSource source)
        {
            return source == EquipmentItemSource.OutfitStand
                || source == EquipmentItemSource.ApparelSource;
        }

        /// <summary>
        /// Generic ThingOwner buildings (bookcase or other IThingHolder without
        /// IApparelSource) need a take-to-inventory job before the inventory
        /// wear job because vanilla Wear only extracts from IApparelSource.
        /// </summary>
        public static bool NeedsTakeStepBeforeWear(EquipmentItemSource source)
        {
            return source == EquipmentItemSource.Container;
        }
    }

    public enum OutfitStandSwapAction
    {
        AutomaticWear = 0,
        ExplicitWear = 1,
        ExplicitEquip = 2,
        ExplicitSwapOutfit = 3
    }

    /// <summary>
    /// Pure swap rules verified against the installed RimWorld/Odyssey assembly.
    /// Building_OutfitStand implements IApparelSource, IHaulSource, IThingHolder,
    /// ISearchableContents, IStoreSettingsParent and IHaulDestination (not
    /// ISlotGroupParent); Building_KidOutfitStand derives from it. Vanilla
    /// JobDriver_Wear and JobDriver_Equip extract one piece and never swap the
    /// replaced item onto the stand: replaced apparel drops on the ground and
    /// the old primary drops through Pawn_EquipmentTracker.MakeRoomFor. Only the
    /// explicit JobDriver_UseOutfitStand action (float menu "Swap outfit" or the
    /// stand gizmo, JobDefOf.UseOutfitStand) transfers the pawn's worn apparel
    /// and held weapon to the stand and puts the stand's compatible set on the
    /// pawn. The automatic apparel optimizer uses JobDefOf.Wear and never swaps.
    /// </summary>
    public static class OutfitStandSwapRules
    {
        public static bool MovesWornApparelToStand(OutfitStandSwapAction action)
        {
            return action == OutfitStandSwapAction.ExplicitSwapOutfit;
        }

        public static bool MovesWornWeaponToStand(OutfitStandSwapAction action)
        {
            return action == OutfitStandSwapAction.ExplicitSwapOutfit;
        }

        public static bool DropsReplacedApparel(OutfitStandSwapAction action)
        {
            return action == OutfitStandSwapAction.AutomaticWear
                || action == OutfitStandSwapAction.ExplicitWear;
        }

        public static OutfitStandSwapAction Resolve(bool explicitAction,
            bool swapOutfit)
        {
            if (swapOutfit)
            {
                return OutfitStandSwapAction.ExplicitSwapOutfit;
            }
            return explicitAction
                ? OutfitStandSwapAction.ExplicitWear
                : OutfitStandSwapAction.AutomaticWear;
        }
    }

    /// <summary>
    /// Pure route-step rules for ordering concrete jobs. A job that travels to a
    /// container building (take from container, wear from stand/container) must
    /// measure the container cell: the held item is not spawned and has no map
    /// cell. A spawned item routes to its own cell, and an unspawned item without
    /// a spawned container has no usable route cell so the caller keeps its
    /// current anchor.
    /// </summary>
    public static class EquipmentRouteRules
    {
        public static bool TryResolveRouteTarget(bool containerSpawned,
            bool itemSpawned, out bool useContainer)
        {
            useContainer = containerSpawned;
            return containerSpawned || itemSpawned;
        }

        /// <summary>
        /// Vanilla JobDefOf.Wear for unspawned apparel held by a spawned building
        /// (outfit stand, kid outfit stand, apparel source or generic container)
        /// travels to the container: the apparel is not on the map and has no
        /// cell. Spawned ground Wear stays a free-cell job and unspawned apparel
        /// without a spawned container has no route target.
        /// </summary>
        public static bool VanillaWearTravelsToContainer(bool itemSpawned,
            bool containerSpawned)
        {
            return !itemSpawned && containerSpawned;
        }
    }

    /// <summary>
    /// 3-state hunting weapon policy persisted as an integer: Vanilla keeps
    /// vanilla hunter rules with no custom fetch, SearchRanged equips a valid
    /// ranged weapon or cancels the hunt with backoff, and MeleeFallback also
    /// allows melee/unarmed hunting when no valid ranged weapon exists.
    /// </summary>
    public enum HuntingWeaponMode
    {
        Vanilla = 0,
        SearchRanged = 1,
        MeleeFallback = 2
    }

    /// <summary>
    /// Def-level weapon metadata used by the pure hunting suitability rules.
    /// The RimWorld adapter fills this from ThingDef verbs, projectiles, comps,
    /// tags and classes only (no ThingMaker and no CompUniqueWeapon probe).
    /// </summary>
    public readonly struct HuntingWeaponMetadata
    {
        public bool IsRanged { get; }
        public bool HasProjectile { get; }
        public float EffectiveRange { get; }
        public bool Explosive { get; }
        public bool Throwable { get; }
        public bool Launcher { get; }
        public bool SingleUse { get; }
        public bool Reloadable { get; }
        public bool Conditional { get; }

        public HuntingWeaponMetadata(bool isRanged, bool hasProjectile,
            float effectiveRange, bool explosive, bool throwable, bool launcher,
            bool singleUse, bool reloadable, bool conditional)
        {
            IsRanged = isRanged;
            HasProjectile = hasProjectile;
            EffectiveRange = effectiveRange;
            Explosive = explosive;
            Throwable = throwable;
            Launcher = launcher;
            SingleUse = singleUse;
            Reloadable = reloadable;
            Conditional = conditional;
        }
    }

    /// <summary>One concrete hunting weapon candidate with its tie-break data.</summary>
    public readonly struct HuntingWeaponCandidate
    {
        public string DefName { get; }
        public HuntingWeaponMetadata Metadata { get; }
        public float Score { get; }
        public int Quality { get; }

        public HuntingWeaponCandidate(string defName, HuntingWeaponMetadata metadata,
            float score, int quality)
        {
            DefName = defName ?? "";
            Metadata = metadata;
            Score = score;
            Quality = quality;
        }
    }

    /// <summary>
    /// Pure hunting weapon suitability and selection (S6): only ordinary,
    /// reliable ranged weapons are eligible; special weapons are excluded
    /// conservatively and selection prioritizes greatest effective range then
    /// score and quality.
    /// </summary>
    public static class HuntingWeaponRules
    {
        public static bool IsUsableRangedHuntingWeapon(HuntingWeaponMetadata metadata)
        {
            return metadata.IsRanged && metadata.HasProjectile
                && metadata.EffectiveRange > 0f
                && !metadata.Explosive && !metadata.Throwable
                && !metadata.Launcher && !metadata.SingleUse
                && !metadata.Reloadable && !metadata.Conditional;
        }

        public static bool IsBetter(HuntingWeaponCandidate candidate,
            HuntingWeaponCandidate current)
        {
            int range = candidate.Metadata.EffectiveRange
                .CompareTo(current.Metadata.EffectiveRange);
            if (range != 0)
            {
                return range > 0;
            }
            int score = candidate.Score.CompareTo(current.Score);
            if (score != 0)
            {
                return score > 0;
            }
            int quality = candidate.Quality.CompareTo(current.Quality);
            if (quality != 0)
            {
                return quality > 0;
            }
            return string.CompareOrdinal(candidate.DefName, current.DefName) < 0;
        }

        public static HuntingWeaponCandidate? SelectBest(
            IEnumerable<HuntingWeaponCandidate>? candidates)
        {
            return TrySelectBest(candidates, out HuntingWeaponCandidate best)
                ? best : (HuntingWeaponCandidate?)null;
        }

        public static bool TrySelectBest(
            IEnumerable<HuntingWeaponCandidate>? candidates,
            out HuntingWeaponCandidate best)
        {
            best = default;
            if (candidates == null)
            {
                return false;
            }
            bool found = false;
            foreach (HuntingWeaponCandidate candidate in candidates)
            {
                if (!IsUsableRangedHuntingWeapon(candidate.Metadata))
                {
                    continue;
                }
                if (!found || IsBetter(candidate, best))
                {
                    best = candidate;
                    found = true;
                }
            }
            return found;
        }
    }

    public enum HuntingDecision
    {
        Vanilla = 0,
        ContinueNormal = 1,
        EquipRanged = 2,
        AllowMeleeFallback = 3,
        AllowForcedHunt = 4,
        CancelHunt = 5
    }

    /// <summary>
    /// Pure 3-state hunting policy state machine, migration and per-pawn
    /// backoff/throttle helpers. No RimWorld types so the decisions stay
    /// deterministic and testable.
    /// </summary>
    public static class HuntingStateRules
    {
        public const int CancelBackoffTicks = 600;
        public const int NegativeSearchThrottleTicks = 300;

        public static HuntingWeaponMode MigrateLegacyMode(
            bool allowMeleeUnarmedHunting)
        {
            return allowMeleeUnarmedHunting
                ? HuntingWeaponMode.MeleeFallback
                : HuntingWeaponMode.SearchRanged;
        }

        public static HuntingWeaponMode NormalizeMode(int value)
        {
            if (value == (int)HuntingWeaponMode.Vanilla)
            {
                return HuntingWeaponMode.Vanilla;
            }
            if (value == (int)HuntingWeaponMode.MeleeFallback)
            {
                return HuntingWeaponMode.MeleeFallback;
            }
            return HuntingWeaponMode.SearchRanged;
        }

        public static bool IsHuntingWorkType(string? workTypeDefName)
        {
            return !string.IsNullOrWhiteSpace(workTypeDefName)
                && string.Equals(workTypeDefName!.Trim(), "Hunting",
                    StringComparison.Ordinal);
        }

        public static bool IsHuntingJob(string? workTypeDefName,
            string? jobDefName)
        {
            return IsHuntingWorkType(workTypeDefName)
                || (!string.IsNullOrWhiteSpace(jobDefName)
                    && string.Equals(jobDefName!.Trim(), "Hunt",
                        StringComparison.Ordinal));
        }

        public static HuntingDecision Decide(HuntingWeaponMode mode,
            bool hasUsableRanged, bool hasRangedCandidate, bool forced)
        {
            if (mode == HuntingWeaponMode.Vanilla)
            {
                return HuntingDecision.Vanilla;
            }
            if (hasUsableRanged)
            {
                return HuntingDecision.ContinueNormal;
            }
            if (hasRangedCandidate)
            {
                return HuntingDecision.EquipRanged;
            }
            if (forced)
            {
                return HuntingDecision.AllowForcedHunt;
            }
            return mode == HuntingWeaponMode.MeleeFallback
                ? HuntingDecision.AllowMeleeFallback
                : HuntingDecision.CancelHunt;
        }

        public static int BackoffUntil(int now, int ticks)
        {
            return now + Math.Max(0, ticks);
        }

        public static bool IsBackoffActive(int now, int backoffUntil)
        {
            return now < backoffUntil;
        }

        public static bool IsBackoffCovered(string? lastSignature,
            string? currentSignature, int now, int backoffUntil)
        {
            return !string.IsNullOrEmpty(lastSignature)
                && string.Equals(lastSignature, currentSignature ?? "",
                    StringComparison.Ordinal)
                && IsBackoffActive(now, backoffUntil);
        }

        public static bool IsThrottled(int lastTick, int now,
            int intervalTicks)
        {
            return lastTick >= 0 && now >= lastTick && intervalTicks > 0
                && now - lastTick < intervalTicks;
        }

        public static bool IsNegativeSearchThrottled(string? lastSignature,
            string? currentSignature, int lastTick, int now,
            int intervalTicks)
        {
            return !string.IsNullOrEmpty(lastSignature)
                && string.Equals(lastSignature, currentSignature ?? "",
                    StringComparison.Ordinal)
                && IsThrottled(lastTick, now, intervalTicks);
        }

        public static string AttemptSignature(string? huntSignature,
            string? weaponStateSignature)
        {
            return (huntSignature ?? "") + "|"
                + (weaponStateSignature ?? "");
        }

        public static bool ShouldSearch(bool backoffActive,
            bool negativeThrottled)
        {
            return !backoffActive && !negativeThrottled;
        }
    }

    /// <summary>
    /// Automatic primary/tool ownership setting:
    /// Off = Abysmal Ordered Work never selects or switches automatically (explicit
    /// player actions still work); Secondary = stay subordinate to another
    /// managing mod (Simple Sidearms owns the hand when loaded); Primary =
    /// Abysmal Ordered Work keeps its own primary/tool choice even with Simple Sidearms
    /// loaded, with a conflict warning.
    /// </summary>
    public enum PrimaryControlMode
    {
        Off = 0,
        Secondary = 1,
        Primary = 2
    }

    /// <summary>Who owns the hand primary weapon/tool for automatic flows.</summary>
    public enum PrimaryControlOwner
    {
        Off = 0,
        AbysmalOrderedWork = 1,
        Sidearms = 2
    }

    public sealed class PrimaryControlState
    {
        internal PrimaryControlState(PrimaryControlMode mode, PrimaryControlOwner owner,
            bool sidearmsLoaded, bool conflict)
        {
            Mode = mode;
            Owner = owner;
            SidearmsLoaded = sidearmsLoaded;
            Conflict = conflict;
        }

        public PrimaryControlMode Mode { get; }
        public PrimaryControlOwner Owner { get; }
        public bool SidearmsLoaded { get; }
        public bool Conflict { get; }
        public bool Warning => Conflict;

        /// <summary>
        /// True when the state has a non-warning status line to show: Off
        /// reports that automatic primary is disabled, and Secondary with
        /// Simple Sidearms loaded reports Sidearms ownership.
        /// </summary>
        public bool Info => !Conflict
            && (Mode == PrimaryControlMode.Off
                || Owner == PrimaryControlOwner.Sidearms);

        public bool AutomaticOff => Mode == PrimaryControlMode.Off;
        public bool SidearmsOwnsPrimary => Owner == PrimaryControlOwner.Sidearms;
        public bool AbysmalOrderedWorkOwnsPrimary => Owner == PrimaryControlOwner.AbysmalOrderedWork;
        public bool AllowAutomaticPrimary => Owner == PrimaryControlOwner.AbysmalOrderedWork;

        /// <summary>
        /// Automatic flows plan primary only when Abysmal Ordered Work owns the hand.
        /// Explicit player actions (Equip now, equip primary, queued intent,
        /// manual equip) still plan when automatic switching is off, but yield
        /// while Simple Sidearms owns the hand in Secondary mode.
        /// </summary>
        public bool ShouldPlanPrimary(bool explicitIntent)
        {
            return Owner == PrimaryControlOwner.AbysmalOrderedWork
                || (Owner == PrimaryControlOwner.Off && explicitIntent);
        }
    }

    /// <summary>
    /// Pure 3-state coordination table between the automatic primary/tool mode
    /// and Simple Sidearms. Simple Sidearms exposes no reliable API for its own
    /// tool/weapon setting, so loaded + Secondary is the documented assumption.
    /// </summary>
    public static class PrimaryControlRules
    {
        public static PrimaryControlState Resolve(PrimaryControlMode mode,
            bool sidearmsLoaded)
        {
            PrimaryControlOwner owner;
            switch (mode)
            {
                case PrimaryControlMode.Off:
                    owner = PrimaryControlOwner.Off;
                    break;
                case PrimaryControlMode.Primary:
                    owner = PrimaryControlOwner.AbysmalOrderedWork;
                    break;
                default:
                    owner = sidearmsLoaded
                        ? PrimaryControlOwner.Sidearms
                        : PrimaryControlOwner.AbysmalOrderedWork;
                    break;
            }
            bool conflict = mode == PrimaryControlMode.Primary && sidearmsLoaded;
            return new PrimaryControlState(mode, owner, sidearmsLoaded, conflict);
        }

        /// <summary>
        /// Derives the new 3-state mode from the legacy pair of booleans:
        /// automatic off -> Off; on + defer on -> Secondary; on + defer off ->
        /// Primary.
        /// </summary>
        public static PrimaryControlMode MigrateLegacyMode(bool autoPrimaryEnabled,
            bool deferToSidearms)
        {
            if (!autoPrimaryEnabled)
            {
                return PrimaryControlMode.Off;
            }
            return deferToSidearms
                ? PrimaryControlMode.Secondary
                : PrimaryControlMode.Primary;
        }

        /// <summary>Clamps a persisted integer mode; unknown values fall back to Secondary.</summary>
        public static PrimaryControlMode NormalizeMode(int value)
        {
            if (value == (int)PrimaryControlMode.Off)
            {
                return PrimaryControlMode.Off;
            }
            if (value == (int)PrimaryControlMode.Primary)
            {
                return PrimaryControlMode.Primary;
            }
            return PrimaryControlMode.Secondary;
        }
    }

    /// <summary>
    /// Map cell coordinate used by the pure WorkDestination resolver. It carries
    /// only the x/z pair so Core stays independent of RimWorld's IntVec3.
    /// </summary>
    public readonly struct WorkDestinationCell : IEquatable<WorkDestinationCell>
    {
        public bool IsValid { get; }
        public int X { get; }
        public int Z { get; }

        private WorkDestinationCell(bool isValid, int x, int z)
        {
            IsValid = isValid;
            X = x;
            Z = z;
        }

        public static WorkDestinationCell Invalid => default;

        public static WorkDestinationCell Of(int x, int z)
        {
            return new WorkDestinationCell(true, x, z);
        }

        public bool Equals(WorkDestinationCell other)
        {
            return IsValid == other.IsValid && X == other.X && Z == other.Z;
        }

        public override bool Equals(object? obj)
        {
            return obj is WorkDestinationCell other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(IsValid, X, Z);
        }

        public static bool operator ==(WorkDestinationCell left, WorkDestinationCell right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(WorkDestinationCell left, WorkDestinationCell right)
        {
            return !left.Equals(right);
        }
    }

    public enum WorkDestinationTargetKind
    {
        None = 0,
        Cell = 1,
        Building = 2,
        Unit = 3,
        Thing = 4,
        Self = 5
    }

    /// <summary>
    /// Adapter-neutral description of one job target. RimWorld jobs expose
    /// targetA/targetB, which are translated to this shape before resolution so
    /// the destination priority is pure and testable.
    /// </summary>
    public readonly struct WorkDestinationTarget
    {
        public WorkDestinationTargetKind Kind { get; }
        public WorkDestinationCell Position { get; }
        public WorkDestinationCell InteractionCell { get; }
        public WorkDestinationCell BedCell { get; }

        private WorkDestinationTarget(WorkDestinationTargetKind kind,
            WorkDestinationCell position, WorkDestinationCell interactionCell,
            WorkDestinationCell bedCell)
        {
            Kind = kind;
            Position = position;
            InteractionCell = interactionCell;
            BedCell = bedCell;
        }

        public static WorkDestinationTarget None => default;

        public static WorkDestinationTarget Self()
        {
            return new WorkDestinationTarget(WorkDestinationTargetKind.Self,
                WorkDestinationCell.Invalid, WorkDestinationCell.Invalid,
                WorkDestinationCell.Invalid);
        }

        public static WorkDestinationTarget Cell(int x, int z)
        {
            return new WorkDestinationTarget(WorkDestinationTargetKind.Cell,
                WorkDestinationCell.Of(x, z), WorkDestinationCell.Invalid,
                WorkDestinationCell.Invalid);
        }

        public static WorkDestinationTarget Building(WorkDestinationCell position,
            WorkDestinationCell interactionCell)
        {
            return new WorkDestinationTarget(WorkDestinationTargetKind.Building,
                position, interactionCell, WorkDestinationCell.Invalid);
        }

        public static WorkDestinationTarget Unit(WorkDestinationCell position,
            WorkDestinationCell bedCell)
        {
            return new WorkDestinationTarget(WorkDestinationTargetKind.Unit,
                position, WorkDestinationCell.Invalid, bedCell);
        }

        public static WorkDestinationTarget Thing(WorkDestinationCell position)
        {
            return new WorkDestinationTarget(WorkDestinationTargetKind.Thing,
                position, WorkDestinationCell.Invalid,
                WorkDestinationCell.Invalid);
        }
    }

    public enum WorkDestinationSource
    {
        PawnFallback = 0,
        Building = 1,
        Unit = 2,
        UnitBed = 3,
        Thing = 4,
        TargetCell = 5
    }

    public readonly struct WorkDestination
    {
        public WorkDestinationCell Cell { get; }
        public WorkDestinationSource Source { get; }
        public bool IsValid => Cell.IsValid;

        internal WorkDestination(WorkDestinationCell cell,
            WorkDestinationSource source)
        {
            Cell = cell;
            Source = source;
        }
    }

    /// <summary>
    /// S2 WorkDestination resolver: the work action destination is the default
    /// reference instead of the pawn cell. Priority: building InteractionCell
    /// (or position), target unit/bed position, spawned thing position, target
    /// cell (work area/giver) and finally the pawn position.
    /// </summary>
    public static class WorkDestinationRules
    {
        public static WorkDestination Resolve(WorkDestinationTarget targetA,
            WorkDestinationTarget targetB, WorkDestinationCell pawnPosition)
        {
            WorkDestination result;
            if (TryBuilding(targetB, out result) || TryBuilding(targetA, out result)
                || TryUnit(targetB, out result) || TryUnit(targetA, out result)
                || TryThing(targetB, out result) || TryThing(targetA, out result)
                || TryCell(targetA, out result) || TryCell(targetB, out result))
            {
                return result;
            }
            return new WorkDestination(pawnPosition.IsValid
                ? pawnPosition : WorkDestinationCell.Invalid,
                WorkDestinationSource.PawnFallback);
        }

        private static bool TryBuilding(WorkDestinationTarget target,
            out WorkDestination result)
        {
            result = default;
            if (target.Kind != WorkDestinationTargetKind.Building)
            {
                return false;
            }
            WorkDestinationCell cell = target.InteractionCell.IsValid
                ? target.InteractionCell : target.Position;
            if (!cell.IsValid)
            {
                return false;
            }
            result = new WorkDestination(cell, WorkDestinationSource.Building);
            return true;
        }

        private static bool TryUnit(WorkDestinationTarget target,
            out WorkDestination result)
        {
            result = default;
            if (target.Kind != WorkDestinationTargetKind.Unit)
            {
                return false;
            }
            if (target.BedCell.IsValid)
            {
                result = new WorkDestination(target.BedCell,
                    WorkDestinationSource.UnitBed);
                return true;
            }
            if (!target.Position.IsValid)
            {
                return false;
            }
            result = new WorkDestination(target.Position,
                WorkDestinationSource.Unit);
            return true;
        }

        private static bool TryThing(WorkDestinationTarget target,
            out WorkDestination result)
        {
            result = default;
            if (target.Kind != WorkDestinationTargetKind.Thing
                || !target.Position.IsValid)
            {
                return false;
            }
            result = new WorkDestination(target.Position,
                WorkDestinationSource.Thing);
            return true;
        }

        private static bool TryCell(WorkDestinationTarget target,
            out WorkDestination result)
        {
            result = default;
            if (target.Kind != WorkDestinationTargetKind.Cell
                || !target.Position.IsValid)
            {
                return false;
            }
            result = new WorkDestination(target.Position,
                WorkDestinationSource.TargetCell);
            return true;
        }
    }

    /// <summary>
    /// S1.2/S1.5/S3.2 anchor station rules: anchors filter by WorkType (empty =
    /// all), qualify through the pawn or the work destination reference, and
    /// serve as the optional local release station when Pick Up and Haul is not
    /// taking the handoff.
    /// </summary>
    public static class AnchorStationRules
    {
        public static bool MatchesWorkType(IReadOnlyList<string>? anchorWorkTypes,
            string? workTypeDefName)
        {
            if (string.IsNullOrWhiteSpace(workTypeDefName))
            {
                return true;
            }
            if (anchorWorkTypes == null || anchorWorkTypes.Count == 0)
            {
                return true;
            }
            string wanted = workTypeDefName!.Trim();
            for (int i = 0; i < anchorWorkTypes.Count; i++)
            {
                string? value = anchorWorkTypes[i];
                if (!string.IsNullOrWhiteSpace(value)
                    && string.Equals(value.Trim(), wanted,
                        StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        public static bool IsAnchorInVision(bool wholeMap,
            float pawnPathDistance, float destinationDistance, float visionRange)
        {
            if (wholeMap)
            {
                return true;
            }
            float range = Math.Max(0f, visionRange);
            if (pawnPathDistance <= range)
            {
                return true;
            }
            return destinationDistance >= 0f && destinationDistance <= range;
        }

        public static bool UseAnchorForRelease(bool puahAvailable,
            bool compatible, bool reachable, bool nearRouteOrDestination,
            bool hasDropCell)
        {
            return !puahAvailable && compatible && reachable
                && nearRouteOrDestination && hasDropCell;
        }

        /// <summary>
        /// B4 route corridor: every cell within the given radius of a valid
        /// route node. Used to union the route between the pawn and the work
        /// objective into the search area alongside pawn, destination and
        /// candidate anchor areas.
        /// </summary>
        public static HashSet<WorkDestinationCell> RouteCorridorCells(
            IReadOnlyList<WorkDestinationCell>? route, int radius)
        {
            HashSet<WorkDestinationCell> cells = new HashSet<WorkDestinationCell>();
            if (route == null || route.Count == 0)
            {
                return cells;
            }
            int r = radius < 0 ? 0 : radius;
            int rSquared = r * r;
            for (int i = 0; i < route.Count; i++)
            {
                WorkDestinationCell node = route[i];
                if (!node.IsValid)
                {
                    continue;
                }
                for (int dx = -r; dx <= r; dx++)
                {
                    for (int dz = -r; dz <= r; dz++)
                    {
                        if (dx * dx + dz * dz > rSquared)
                        {
                            continue;
                        }
                        cells.Add(WorkDestinationCell.Of(node.X + dx, node.Z + dz));
                    }
                }
            }
            return cells;
        }
    }

    public enum PendingWorkRestoreWorkDecision
    {
        Restore = 0,
        CancelKeepSetup = 1,
        CancelReplace = 2
    }

    /// <summary>
    /// Pure post-work restore rules: grace window, cancellation on the next work
    /// job, map/anchor discard and the state gates that forbid mutation.
    /// </summary>
    public static class PendingWorkRestoreRules
    {
        public const int GraceTicks = 300;

        private static readonly HashSet<string> sleepJobDefNames =
            new HashSet<string>(StringComparer.Ordinal)
            {
                "LayDown",
                "Sleep",
                "Rest"
            };

        private static readonly HashSet<string> eatingJobDefNames =
            new HashSet<string>(StringComparer.Ordinal)
            {
                "Ingest",
                "Eat"
            };

        private static readonly HashSet<string> idleJobDefNames =
            new HashSet<string>(StringComparer.Ordinal)
            {
                "Wait",
                "Wait_MaintainPosture",
                "Wait_Wander",
                "GotoWander",
                "Wander",
                "Stand"
            };

        public static int GraceUntil(int now)
        {
            return now + GraceTicks;
        }

        public static bool GraceElapsed(int now, int graceUntil)
        {
            return now >= graceUntil;
        }

        public static PendingWorkRestoreWorkDecision ResolveWorkStart(
            string? pendingWorkType, string? nextWorkType)
        {
            if (string.IsNullOrWhiteSpace(pendingWorkType)
                || string.IsNullOrWhiteSpace(nextWorkType))
            {
                return PendingWorkRestoreWorkDecision.Restore;
            }
            return string.Equals(pendingWorkType.Trim(), nextWorkType.Trim(),
                StringComparison.Ordinal)
                ? PendingWorkRestoreWorkDecision.CancelKeepSetup
                : PendingWorkRestoreWorkDecision.CancelReplace;
        }

        public static bool IsDifferentWorkSession(string? pendingWorkType,
            string? nextWorkType, int pendingMapUniqueId, int currentMapUniqueId)
        {
            if (string.IsNullOrWhiteSpace(pendingWorkType)
                || string.IsNullOrWhiteSpace(nextWorkType))
            {
                return false;
            }
            if (pendingMapUniqueId >= 0 && currentMapUniqueId >= 0
                && pendingMapUniqueId != currentMapUniqueId)
            {
                return true;
            }
            return !string.Equals(pendingWorkType.Trim(), nextWorkType.Trim(),
                StringComparison.Ordinal);
        }

        public static bool ShouldDiscardSession(int sessionMapUniqueId,
            int currentMapUniqueId, bool hasAnchor, bool anchorExists)
        {
            if (sessionMapUniqueId < 0 || currentMapUniqueId < 0
                || sessionMapUniqueId != currentMapUniqueId)
            {
                return true;
            }
            return hasAnchor && !anchorExists;
        }

        public static bool BlocksMutation(bool sleeping, bool downed,
            bool drafted, bool mental, bool shortNeedJob)
        {
            return sleeping || downed || drafted || mental || shortNeedJob;
        }

        /// <summary>
        /// Lifecycle summary is reserved for actionable restore work; clearing
        /// a pending session with no queued jobs stays in verbose diagnostics
        /// so short-job cycles do not flood the default log.
        /// </summary>
        public static bool ShouldLogRestoreSummary(int queuedJobCount)
        {
            return queuedJobCount > 0;
        }

        public static bool IsSleepJobName(string? jobDefName)
        {
            return !string.IsNullOrWhiteSpace(jobDefName)
                && sleepJobDefNames.Contains(jobDefName);
        }

        public static bool IsEatingJobName(string? jobDefName)
        {
            return !string.IsNullOrWhiteSpace(jobDefName)
                && eatingJobDefNames.Contains(jobDefName);
        }

        public static bool IsIdleJobName(string? jobDefName)
        {
            return string.IsNullOrWhiteSpace(jobDefName)
                || idleJobDefNames.Contains(jobDefName);
        }

        public static int SurplusToRelease(int carried, int equipped, int target)
        {
            int keep = Math.Max(0, target - Math.Max(0, equipped));
            return Math.Max(0, Math.Max(0, carried) - keep);
        }
    }

    /// <summary>
    /// Pure cleanup keep/drop rules. Cleanup keeps only what the resolved plan
    /// requires (required inventory groups, selections, primary alternatives and
    /// explicit extra required defs) and releases every other stack locally.
    /// Anchors and storage destinations are never consulted.
    /// </summary>
    public static class InventoryCleanupRules
    {
        public static HashSet<string> RequiredDefs(EquipmentPlan? plan)
        {
            return RequiredDefs(plan, null);
        }

        public static HashSet<string> RequiredDefs(EquipmentPlan? plan,
            IEnumerable<string>? extraRequiredDefs)
        {
            HashSet<string> required = new HashSet<string>(StringComparer.Ordinal);
            if (plan == null)
            {
                return required;
            }
            foreach (InventoryPlanEntry entry in plan.InventoryEntries)
            {
                if (entry == null || entry.Target <= 0 || entry.Deactivated)
                {
                    continue;
                }
                foreach (InventoryAlternativeState alternative in entry.ActiveAlternatives)
                {
                    if (alternative != null && !string.IsNullOrWhiteSpace(alternative.DefName))
                    {
                        required.Add(alternative.DefName);
                    }
                }
            }
            foreach (EquipmentSelection selection in plan.Selections)
            {
                if (!string.IsNullOrWhiteSpace(selection.DefName))
                {
                    required.Add(selection.DefName);
                }
            }
            foreach (string defName in plan.PrimaryEquipmentAlternatives
                ?? new List<string>())
            {
                if (!string.IsNullOrWhiteSpace(defName))
                {
                    required.Add(defName);
                }
            }
            if (!string.IsNullOrWhiteSpace(plan.PrimaryEquipmentDefName))
            {
                required.Add(plan.PrimaryEquipmentDefName);
            }
            if (extraRequiredDefs != null)
            {
                foreach (string defName in extraRequiredDefs)
                {
                    if (!string.IsNullOrWhiteSpace(defName))
                    {
                        required.Add(defName);
                    }
                }
            }
            return required;
        }

        public static bool Keeps(string? defName, ISet<string>? required)
        {
            return !string.IsNullOrWhiteSpace(defName) && required != null
                && required.Contains(defName);
        }

        public static bool HasSurplus(EquipmentPlan? plan,
            IEnumerable<string>? carriedDefNames,
            IEnumerable<string>? extraRequiredDefs = null)
        {
            HashSet<string> required = RequiredDefs(plan, extraRequiredDefs);
            if (carriedDefNames != null)
            {
                foreach (string defName in carriedDefNames)
                {
                    if (!string.IsNullOrWhiteSpace(defName)
                        && !required.Contains(defName))
                    {
                        return true;
                    }
                }
            }
            if (plan == null)
            {
                return false;
            }
            foreach (InventoryPlanEntry entry in plan.InventoryEntries)
            {
                if (entry == null || entry.Deactivated || entry.Target <= 0)
                {
                    continue;
                }
                if (PendingWorkRestoreRules.SurplusToRelease(entry.Carried,
                    entry.Equipped, entry.Target) > 0)
                {
                    return true;
                }
            }
            return false;
        }

        public static int ReleaseCountForUpgrade(int carried, int equipped,
            int target, int taken)
        {
            if (taken <= 0)
            {
                return 0;
            }
            int availableAfter = Math.Max(0, carried) + Math.Max(0, equipped)
                + taken;
            int keep = Math.Max(0, target);
            return Math.Min(taken, Math.Max(0, availableAfter - keep));
        }

        public static List<string> SurplusDefNames(
            IEnumerable<string>? carriedDefNames, ISet<string>? required)
        {
            List<string> surplus = new List<string>();
            if (carriedDefNames == null)
            {
                return surplus;
            }
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string defName in carriedDefNames)
            {
                if (string.IsNullOrWhiteSpace(defName) || Keeps(defName, required))
                {
                    continue;
                }
                if (seen.Add(defName))
                {
                    surplus.Add(defName);
                }
            }
            return surplus;
        }
    }
}
