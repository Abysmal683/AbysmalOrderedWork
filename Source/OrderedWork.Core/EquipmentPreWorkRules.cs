using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace OrderedWork.Core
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
                "OrderedWork_WearFromInventory_Drop",
                "OrderedWork_WearFromInventory_Store",
                "OrderedWork_WearFromGround_Drop",
                "OrderedWork_WearFromGround_Store",
                "OrderedWork_WearFromOutfitStand_Drop",
                "OrderedWork_WearFromOutfitStand_Store",
                "OrderedWork_EquipmentIntent",
                "OrderedWork_EquipFromInventory",
                "OrderedWork_TakeFromContainer",
                "OrderedWork_CleanInventory",
                "OrderedWork_RemoveAllWorn_Drop",
                "OrderedWork_RemoveAllWorn_Store"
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
        /// Vanilla JobDriver_Equip handles a spawned weapon and a weapon held by
        /// Building_OutfitStand only; every other holder needs the take to
        /// inventory step before equipping.
        /// </summary>
        public static bool NeedsTakeStepBeforeEquip(EquipmentItemSource source)
        {
            return source == EquipmentItemSource.ApparelSource
                || source == EquipmentItemSource.Container;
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
    }

    /// <summary>
    /// Who owns the hand primary weapon/tool for automatic flows. Ordered Work
    /// can switch it, Simple Sidearms can own it while defer is on, or automatic
    /// switching can be off (explicit player actions still work).
    /// </summary>
    public enum PrimaryControlOwner
    {
        Off = 0,
        Order = 1,
        Sidearms = 2
    }

    public sealed class PrimaryControlState
    {
        internal PrimaryControlState(PrimaryControlOwner owner,
            bool autoPrimaryEnabled, bool deferToSidearms, bool sidearmsLoaded,
            bool conflict)
        {
            Owner = owner;
            AutoPrimaryEnabled = autoPrimaryEnabled;
            DeferToSidearms = deferToSidearms;
            SidearmsLoaded = sidearmsLoaded;
            Conflict = conflict;
        }

        public PrimaryControlOwner Owner { get; }
        public bool AutoPrimaryEnabled { get; }
        public bool DeferToSidearms { get; }
        public bool SidearmsLoaded { get; }
        public bool Conflict { get; }
        public bool Warning => Conflict;
        public bool AutoPrimaryDisabled => !AutoPrimaryEnabled;
        public bool SidearmsOwnsPrimary => Owner == PrimaryControlOwner.Sidearms;
        public bool OrderedWorkOwnsPrimary => Owner == PrimaryControlOwner.Order;
        public bool AllowAutomaticPrimary => Owner == PrimaryControlOwner.Order;

        /// <summary>
        /// Automatic flows plan primary only when Ordered Work owns the hand.
        /// Explicit player actions (Equip now, equip primary, manual equip) still
        /// plan when automatic switching is off, but never when Sidearms owns it.
        /// </summary>
        public bool ShouldPlanPrimary(bool explicitIntent)
        {
            return Owner == PrimaryControlOwner.Order
                || (Owner == PrimaryControlOwner.Off && explicitIntent);
        }
    }

    /// <summary>
    /// Pure coordination table between the automatic primary/tool toggle and the
    /// Simple Sidearms defer setting. Simple Sidearms exposes no reliable API for
    /// its own tool/weapon setting, so loaded + defer is the documented assumption.
    /// </summary>
    public static class PrimaryControlRules
    {
        public static PrimaryControlState Resolve(bool autoPrimaryEnabled,
            bool deferToSidearms, bool sidearmsLoaded)
        {
            bool sidearmsOwns = sidearmsLoaded && deferToSidearms;
            PrimaryControlOwner owner = sidearmsOwns
                ? PrimaryControlOwner.Sidearms
                : autoPrimaryEnabled
                    ? PrimaryControlOwner.Order
                    : PrimaryControlOwner.Off;
            bool conflict = sidearmsLoaded && autoPrimaryEnabled && !deferToSidearms;
            return new PrimaryControlState(owner, autoPrimaryEnabled,
                deferToSidearms, sidearmsLoaded, conflict);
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
