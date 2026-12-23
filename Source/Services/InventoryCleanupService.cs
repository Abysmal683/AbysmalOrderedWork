using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using OrderedWork.Config;
using OrderedWork.Core;
using OrderedWork.Data;
using OrderedWork.Jobs;
using RimWorld;
using Verse;
using Verse.AI;

namespace OrderedWork.Services
{
    /// <summary>
    /// Releases inventory rows that the current equipment plan does not require.
    /// PUAH receives marked items when installed; otherwise one small job drops
    /// every surplus stack locally at the pawn (vanilla-style, no travel).
    /// Required groups, selections, forced pieces and explicit extras stay.
    /// </summary>
    internal static class InventoryCleanupService
    {
        private sealed class Throttle
        {
            public int NextAttemptTick;
            public OrderedWorkLogThrottle SummaryLog = new OrderedWorkLogThrottle();
        }

        private static readonly ConditionalWeakTable<Pawn, Throttle> throttles =
            new ConditionalWeakTable<Pawn, Throttle>();
        private const int CleanupCooldownTicks = 2500;
        private const int SummaryThrottleTicks = 600;
        private const int MaxCleanupItemsPerPass = 16;

        private sealed class RequiredDefs
        {
            public HashSet<string> Defs = new HashSet<string>(StringComparer.Ordinal);
            public bool PreserveTargets;
        }

        private static readonly ConditionalWeakTable<Job, RequiredDefs> requiredByJob =
            new ConditionalWeakTable<Job, RequiredDefs>();

        internal static List<Job> BuildJobs(Pawn pawn, EquipmentPlan plan,
            IReadOnlyList<EquipmentSet> activeSets, WorkTypeDef? activeWork,
            bool ignoreBusy = false,
            IReadOnlyList<Job>? dressJobs = null,
            bool trimExcess = false,
            IReadOnlyCollection<string>? extraWorkOnlyDefs = null,
            IReadOnlyCollection<string>? extraRequiredDefs = null,
            bool ignoreThrottle = false,
            bool allowEmptyPlan = false,
            int maxItems = MaxCleanupItemsPerPass,
            IntVec3? releaseDestination = null)
        {
            List<Job> result = new List<Job>();
            if (!CanRun(pawn, ignoreBusy, ignoreThrottle) || plan == null
                || pawn.inventory?.innerContainer == null)
            {
                return result;
            }
            if (!allowEmptyPlan
                && plan.InventoryEntries.Count == 0
                && string.IsNullOrWhiteSpace(plan.PrimaryEquipmentDefName)
                && plan.Selections.Count == 0)
            {
                return result;
            }

            HashSet<string> required = InventoryCleanupRules.RequiredDefs(plan,
                extraRequiredDefs);

            // Work-only defs (plan WorkType groups, the active/ended WorkType set
            // and explicit extras) are never kept by cleanup; they only flag
            // worn work clothing that a storing wear job moves into inventory
            // before the local drop.
            HashSet<string> workTypeSources = new HashSet<string>(
                activeSets
                    .Where(set => set != null
                        && set.Role == EquipmentSetRole.WorkType)
                    .Select(set => set.Id),
                StringComparer.Ordinal);
            HashSet<string> workTypeDefs = new HashSet<string>(StringComparer.Ordinal);
            foreach (InventoryPlanEntry entry in plan.InventoryEntries)
            {
                if (entry == null || entry.Target <= 0 || entry.Deactivated
                    || !entry.SourceSetIds.Any(workTypeSources.Contains))
                {
                    continue;
                }
                foreach (InventoryAlternativeState alternative in entry.ActiveAlternatives)
                {
                    workTypeDefs.Add(alternative.DefName);
                }
            }
            if (extraWorkOnlyDefs != null)
            {
                foreach (string defName in extraWorkOnlyDefs)
                {
                    if (!string.IsNullOrWhiteSpace(defName))
                    {
                        workTypeDefs.Add(defName);
                    }
                }
            }
            if (activeWork != null)
            {
                foreach (string defName in ResolveConfiguredSetDefs(activeWork.defName,
                    activeSets))
                {
                    if (!string.IsNullOrWhiteSpace(defName))
                    {
                        workTypeDefs.Add(defName);
                    }
                }
            }

            List<Thing> items = pawn.inventory.innerContainer
                .Where(thing => thing != null && thing.def != null
                    && !required.Contains(thing.def.defName))
                .ToList();
            if (trimExcess)
            {
                foreach (Thing trimmedThing in TrimExcessInventory(pawn, plan))
                {
                    if (trimmedThing != null && !items.Contains(trimmedThing))
                    {
                        items.Add(trimmedThing);
                    }
                }
            }
            if (PickUpAndHaulCompat.TryMarkItems(pawn, items))
            {
                MarkAttempt(pawn);
                LogSummary(pawn, "PUAH|" + items.Count,
                    "[InventoryCleanup] pawn="
                    + pawn.LabelShort + " mode=PUAH items=" + items.Count);
                return result;
            }

            // Only target worn pieces that have a queued removal job or are
            // work-only clothing that a storing wear job will move into
            // inventory. Otherwise an unreplaced worn item would be retried
            // forever.
            if (pawn.apparel?.WornApparel != null && dressJobs != null)
            {
                bool anyStoreWear = HasStoreReplacedWearJob(dressJobs);
                foreach (Apparel worn in pawn.apparel.WornApparel)
                {
                    if (worn?.def != null && !required.Contains(worn.def.defName)
                        && (HasRemovalJob(dressJobs, worn)
                            || (anyStoreWear
                                && workTypeDefs.Contains(worn.def.defName))))
                    {
                        items.Add(worn);
                    }
                }
            }
            if (items.Count == 0)
            {
                return result;
            }
            if (maxItems > 0 && items.Count > maxItems)
            {
                items = items.Take(maxItems).ToList();
            }
            MarkAttempt(pawn);

            IntVec3 dropCell = ResolveReleaseDropCell(pawn, activeWork,
                releaseDestination);
            bool stationDrop = dropCell.IsValid;
            Job job = stationDrop
                ? EquipmentJobFactory.CleanInventory(items, dropCell)
                : EquipmentJobFactory.CleanInventory(items);
            RegisterRequired(job, required, trimExcess);
            result.Add(job);
            int workTypeItems = items.Count(item =>
                item?.def != null && workTypeDefs.Contains(item.def.defName));
            string release = stationDrop ? "anchor" : "pawn";
            string summaryKey = "OrderedWork|" + items.Count + "|" + workTypeItems
                + "|" + release
                + (stationDrop ? "|" + dropCell.x + "," + dropCell.z : "");
            LogSummary(pawn, summaryKey,
                "[InventoryCleanup] pawn=" + pawn.LabelShort
                + " mode=OrderedWork items=" + items.Count
                + " workTypeItems=" + workTypeItems
                + " release=" + release
                + (stationDrop
                    ? " cell=" + dropCell.x + "," + dropCell.z : ""));
            return result;
        }

        private static IntVec3 ResolveReleaseDropCell(Pawn pawn,
            WorkTypeDef? workType, IntVec3? releaseDestination)
        {
            if (pawn?.Map == null)
            {
                return IntVec3.Invalid;
            }
            IntVec3 destination = releaseDestination.HasValue
                && releaseDestination.Value.IsValid
                ? releaseDestination.Value : pawn.Position;
            DressingAnchorService.FindReleaseAnchor(pawn, workType, destination,
                out IntVec3 dropCell);
            return dropCell.IsValid ? dropCell : IntVec3.Invalid;
        }

        // The work job may sit in the queue long enough for the inventory to
        // change. Rebuild the captured drop list from the live inventory and
        // keep only what the plan still does not require.
        internal static void Revalidate(Job job, Pawn pawn)
        {
            if (job == null || pawn?.inventory?.innerContainer == null
                || !requiredByJob.TryGetValue(job, out RequiredDefs? required))
            {
                return;
            }
            List<LocalTargetInfo> targets = new List<LocalTargetInfo>();
            if (required.PreserveTargets && job.targetQueueA != null)
            {
                foreach (LocalTargetInfo target in job.targetQueueA)
                {
                    Thing? thing = target.Thing;
                    if (thing != null && !thing.Destroyed
                        && pawn.inventory.innerContainer.Contains(thing)
                        && !targets.Any(value => ReferenceEquals(value.Thing, thing)))
                    {
                        targets.Add(new LocalTargetInfo(thing));
                    }
                }
            }
            foreach (Thing thing in pawn.inventory.innerContainer)
            {
                if (thing?.def == null || required.Defs.Contains(thing.def.defName)
                    || targets.Any(value => ReferenceEquals(value.Thing, thing)))
                {
                    continue;
                }
                targets.Add(new LocalTargetInfo(thing));
            }
            job.targetQueueA = targets;
            EquipmentDiagnostics.Verbose("[InventoryCleanup] revalidated pawn="
                + pawn.LabelShort + " items=" + targets.Count);
        }

        // Single source of truth for the defs Clean keeps: every active
        // alternative of a required group plus selections and primary
        // alternatives. Returns an empty set when there is nothing to keep.
        internal static HashSet<string> RequiredDefsFor(EquipmentPlan? plan)
        {
            return InventoryCleanupRules.RequiredDefs(plan);
        }

        /// <summary>
        /// Defs belonging to the configured WorkType set: cells, inventory
        /// groups and hand alternatives. Used to recognise ended-work
        /// clothing/tools even when the WorkType tag is excluded from the
        /// restore plan.
        /// </summary>
        internal static HashSet<string> ResolveConfiguredSetDefs(string? workTypeDefName,
            IReadOnlyList<EquipmentSet>? sets)
        {
            HashSet<string> defs = new HashSet<string>(StringComparer.Ordinal);
            if (string.IsNullOrWhiteSpace(workTypeDefName) || sets == null)
            {
                return defs;
            }
            WorkConfigProfile? profile = WorkConfigStore.LoadCachedActive().Profile;
            if (profile == null
                || !profile.WorkTypes.TryGetValue(workTypeDefName, out WorkTypeConfig? config)
                || config == null
                || string.IsNullOrWhiteSpace(config.EquipmentSetId))
            {
                return defs;
            }
            EquipmentSet? set = sets.FirstOrDefault(value => value != null
                && string.Equals(value.Id, config.EquipmentSetId, StringComparison.Ordinal));
            if (set == null)
            {
                return defs;
            }
            foreach (CellRule rule in set.Cells ?? new List<CellRule>())
            {
                if (rule?.Alternatives == null) continue;
                foreach (CellAlternative alternative in rule.Alternatives)
                {
                    if (alternative != null && !string.IsNullOrWhiteSpace(alternative.DefName))
                    {
                        defs.Add(alternative.DefName);
                    }
                }
            }
            foreach (InventoryGroup group in set.Inventory ?? new List<InventoryGroup>())
            {
                if (group?.Alternatives == null) continue;
                foreach (InventoryAlternative alternative in group.Alternatives)
                {
                    if (alternative != null && !string.IsNullOrWhiteSpace(alternative.DefName))
                    {
                        defs.Add(alternative.DefName);
                    }
                }
            }
            foreach (string defName in EquipmentInventoryOrder.HandAlternatives(set))
            {
                if (!string.IsNullOrWhiteSpace(defName))
                {
                    defs.Add(defName);
                }
            }
            return defs;
        }

        private static void RegisterRequired(Job job, HashSet<string> required,
            bool preserveTargets = false)
        {
            if (job == null || required == null)
            {
                return;
            }
            if (requiredByJob.TryGetValue(job, out _))
            {
                return;
            }
            requiredByJob.Add(job, new RequiredDefs
            {
                Defs = required,
                PreserveTargets = preserveTargets
            });
        }

        private static bool CanRun(Pawn pawn, bool ignoreBusy, bool ignoreThrottle)
        {
            if (pawn == null || pawn.Dead || pawn.Downed || pawn.Drafted
                || pawn.InMentalState || pawn.jobs?.jobQueue == null)
            {
                return false;
            }
            int now = Find.TickManager?.TicksGame ?? 0;
            if (!ignoreThrottle
                && throttles.TryGetValue(pawn, out Throttle? throttle)
                && now < throttle.NextAttemptTick)
            {
                return false;
            }
            if (pawn.jobs.curJob?.playerForced == true
                || pawn.jobs.jobQueue.AnyPlayerForced)
            {
                return false;
            }
            if (!ignoreBusy)
            {
                if (pawn.jobs.curJob != null
                    && pawn.jobs.curJob.workGiverDef != null)
                {
                    return false;
                }
                foreach (QueuedJob queued in pawn.jobs.jobQueue)
                {
                    if (queued?.job?.workGiverDef != null)
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        private static void LogSummary(Pawn pawn, string key, string message)
        {
            if (pawn == null || !EquipmentDiagnostics.SummaryEnabled)
            {
                return;
            }
            int now = Find.TickManager?.TicksGame ?? 0;
            Throttle throttle = throttles.GetOrCreateValue(pawn);
            if (throttle.SummaryLog.Allow(key, now, SummaryThrottleTicks))
            {
                EquipmentDiagnostics.Summary(message);
            }
        }

        private static void MarkAttempt(Pawn pawn)
        {
            if (pawn == null)
            {
                return;
            }
            int now = Find.TickManager?.TicksGame ?? 0;
            Throttle throttle = throttles.GetOrCreateValue(pawn);
            throttle.NextAttemptTick = now + CleanupCooldownTicks;
        }

        private static bool HasRemovalJob(IReadOnlyList<Job> dressJobs,
            Apparel worn)
        {
            foreach (Job job in dressJobs)
            {
                if (job?.def == JobDefOf.RemoveApparel
                    && job.targetA.Thing == worn)
                {
                    return true;
                }
            }
            return false;
        }

        private static bool HasStoreReplacedWearJob(IReadOnlyList<Job> dressJobs)
        {
            foreach (Job job in dressJobs)
            {
                if (job != null && EquipmentJobDefs.IsWearJob(job)
                    && EquipmentJobDefs.StoresReplaced(job))
                {
                    return true;
                }
            }
            return false;
        }

        private static List<Thing> TrimExcessInventory(Pawn pawn, EquipmentPlan plan)
        {
            List<Thing> trimmed = new List<Thing>();
            if (pawn?.inventory?.innerContainer == null || plan?.InventoryEntries == null)
            {
                return trimmed;
            }
            foreach (InventoryPlanEntry entry in plan.InventoryEntries)
            {
                if (entry == null || entry.Deactivated || entry.Target <= 0)
                {
                    continue;
                }
                List<InventoryAlternativeState> active = entry.ActiveAlternatives
                    .OrderByDescending(alternative => alternative.Priority)
                    .ToList();
                if (active.Count == 0)
                {
                    continue;
                }
                HashSet<string> activeDefs = new HashSet<string>(
                    active.Select(alternative => alternative.DefName)
                        .Where(value => !string.IsNullOrWhiteSpace(value)),
                    StringComparer.Ordinal);
                int liveCarried = 0;
                foreach (Thing thing in pawn.inventory.innerContainer)
                {
                    if (thing?.def != null && !thing.Destroyed
                        && activeDefs.Contains(thing.def.defName)
                        && EquipmentStockService.CanUseByBiocode(pawn, thing))
                    {
                        liveCarried += thing.stackCount;
                    }
                }
                int surplus = PendingWorkRestoreRules.SurplusToRelease(
                    liveCarried, entry.Equipped, entry.Target);
                if (surplus <= 0)
                {
                    continue;
                }
                foreach (InventoryAlternativeState alternative in active)
                {
                    if (surplus <= 0)
                    {
                        break;
                    }
                    List<Thing> stacks = pawn.inventory.innerContainer
                        .Where(thing => thing?.def != null && !thing.Destroyed
                            && string.Equals(thing.def.defName, alternative.DefName,
                                StringComparison.Ordinal)
                            && EquipmentStockService.CanUseByBiocode(pawn, thing))
                        .ToList();
                    foreach (Thing stack in stacks)
                    {
                        if (surplus <= 0)
                        {
                            break;
                        }
                        int take = Math.Min(surplus, stack.stackCount);
                        if (take <= 0)
                        {
                            continue;
                        }
                        if (take >= stack.stackCount)
                        {
                            if (!trimmed.Contains(stack))
                            {
                                trimmed.Add(stack);
                            }
                            surplus -= stack.stackCount;
                            continue;
                        }
                        Thing surplusThing = stack.SplitOff(take);
                        if (surplusThing == null)
                        {
                            continue;
                        }
                        if (pawn.inventory.innerContainer.TryAdd(surplusThing, false))
                        {
                            if (!trimmed.Contains(surplusThing))
                            {
                                trimmed.Add(surplusThing);
                            }
                            surplus -= take;
                            continue;
                        }
                        if (pawn.MapHeld != null
                            && GenPlace.TryPlaceThing(surplusThing, pawn.PositionHeld,
                                pawn.MapHeld, ThingPlaceMode.Near))
                        {
                            ForbidUtility.SetForbidden(surplusThing, false, false);
                            surplus -= take;
                            continue;
                        }
                        stack.TryAbsorbStack(surplusThing, true);
                    }
                }
            }
            return trimmed;
        }
    }
}
