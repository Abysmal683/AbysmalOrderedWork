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
    /// PUAH receives marked items when installed; otherwise a small job drops
    /// selected stacks at one destination.
    /// </summary>
    internal static class InventoryCleanupService
    {
        private sealed class Throttle
        {
            public int NextAttemptTick;
        }

        private static readonly ConditionalWeakTable<Pawn, Throttle> throttles =
            new ConditionalWeakTable<Pawn, Throttle>();
        private const int CleanupCooldownTicks = 2500;
        private const int MaxCleanupItemsPerPass = 16;

        private sealed class RequiredDefs
        {
            public HashSet<string> Defs = new HashSet<string>(StringComparer.Ordinal);
            public HashSet<string> WorkTypeDefs = new HashSet<string>(StringComparer.Ordinal);
            public bool AcceptsWorkTypeItems;
            public bool AcceptsOtherItems;
            public bool PreserveTargets;
        }

        private static readonly ConditionalWeakTable<Job, RequiredDefs> requiredByJob =
            new ConditionalWeakTable<Job, RequiredDefs>();

        internal static List<Job> BuildJobs(Pawn pawn, EquipmentPlan plan,
            IReadOnlyList<EquipmentSet> activeSets, WorkTypeDef? activeWork,
            PathCostCache? costs = null, bool ignoreBusy = false,
            IReadOnlyList<Job>? dressJobs = null,
            bool trimExcess = false,
            IReadOnlyCollection<string>? extraWorkOnlyDefs = null,
            IReadOnlyCollection<string>? extraRequiredDefs = null,
            IntVec3? origin = null,
            bool ignoreThrottle = false,
            bool allowEmptyPlan = false,
            int maxItems = MaxCleanupItemsPerPass)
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

            HashSet<string> required = RequiredDefsFor(plan);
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

            IntVec3 groundCell = origin.HasValue && origin.Value.IsValid
                && pawn.Map != null && origin.Value.InBounds(pawn.Map)
                ? origin.Value : pawn.Position;
            List<Thing> items = pawn.inventory.innerContainer
                .Where(thing => thing != null && thing.def != null
                    && !required.Contains(thing.def.defName))
                .ToList();
            if (trimExcess)
            {
                foreach (Thing trimmedThing in TrimExcessInventory(pawn, plan, groundCell))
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
                EquipmentDiagnostics.Log("[InventoryCleanup] pawn="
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

            Thing? workAnchor = workTypeDefs.Count > 0
                ? DressingAnchorService.FindNearestAnchor(pawn, activeWork)
                : null;
            Thing? releaseAnchor = DressingAnchorService
                .FindNearestReleaseAnchor(pawn);
            Dictionary<CleanupDestination, List<Thing>> groups =
                new Dictionary<CleanupDestination, List<Thing>>();
            HashSet<IntVec3> assignedCells = new HashSet<IntVec3>();
            int keptWorkItems = 0;
            foreach (Thing item in items)
            {
                bool workTypeItem = workTypeDefs.Contains(item.def.defName);
                CleanupDestination? storageDestination;
                CleanupDestination destination;
                if (workTypeItem)
                {
                    if (workAnchor == null)
                    {
                        // WorkType defs are never thrown on the ground.
                        keptWorkItems++;
                        continue;
                    }
                    storageDestination = FindStorageDestination(pawn, item,
                        workAnchor, DressingAnchorService.RadiusFor(workAnchor),
                        costs, assignedCells)
                        ?? FindStorageDestination(pawn, item, null, 0f, costs,
                            assignedCells, groundCell);
                    destination = storageDestination
                        ?? new CleanupDestination(origin.HasValue
                            ? groundCell : AnchorCell(workAnchor), null);
                }
                else if (releaseAnchor != null)
                {
                    storageDestination = FindStorageDestination(pawn, item,
                        releaseAnchor,
                        DressingAnchorService.RadiusFor(releaseAnchor), costs,
                        assignedCells)
                        ?? FindStorageDestination(pawn, item, null, 0f, costs,
                            assignedCells, groundCell);
                    destination = storageDestination
                        ?? new CleanupDestination(origin.HasValue
                            ? groundCell : AnchorCell(releaseAnchor), null);
                }
                else
                {
                    storageDestination = FindStorageDestination(pawn, item,
                        null, 0f, costs, assignedCells, groundCell);
                    destination = storageDestination
                        ?? new CleanupDestination(groundCell, null);
                }
                if (storageDestination.HasValue)
                {
                    assignedCells.Add(storageDestination.Value.Cell);
                }
                if (EquipmentDiagnostics.Enabled)
                {
                    EquipmentDiagnostics.Log("[CleanupDestination] pawn="
                        + pawn.LabelShort + " item=" + item.def.defName
                        + " workType=" + workTypeItem
                        + " storage=" + (storageDestination.HasValue
                            ? storageDestination.Value.Cell.ToString()
                            : "ground")
                        + " container=" + (storageDestination?.Container?.LabelShort
                            ?? "none")
                        + " dest=" + destination.Cell);
                }
                if (!groups.TryGetValue(destination, out List<Thing>? group))
                {
                    group = new List<Thing>();
                    groups[destination] = group;
                }
                group.Add(item);
            }
            foreach (KeyValuePair<CleanupDestination, List<Thing>> group in groups)
            {
                Job job = EquipmentJobFactory.CleanInventory(group.Key,
                    group.Value);
                bool acceptsWork = group.Value.Any(item => item?.def != null
                    && workTypeDefs.Contains(item.def.defName));
                bool acceptsOther = group.Value.Any(item => item?.def != null
                    && !workTypeDefs.Contains(item.def.defName));
                RegisterRequired(job, required, workTypeDefs, acceptsWork,
                    acceptsOther, trimExcess);
                result.Add(job);
            }
            EquipmentDiagnostics.Log("[InventoryCleanup] pawn=" + pawn.LabelShort
                + " mode=OrderedWork items=" + items.Count
                + " destinations=" + groups.Count
                + " workTypeItems=" + items.Count(item =>
                    workTypeDefs.Contains(item.def.defName))
                + " keptWorkItems=" + keptWorkItems);
            return result;
        }

        private static IntVec3 AnchorCell(Thing anchor)
        {
            return anchor.InteractionCell.IsValid
                ? anchor.InteractionCell
                : anchor.Position;
        }

        internal static void MarkForPickUpAndHaul(Pawn pawn, EquipmentPlan plan)
        {
            if (pawn?.inventory?.innerContainer == null || plan == null
                || !PickUpAndHaulCompat.IsAvailableFor(pawn))
            {
                return;
            }
            HashSet<string> required = RequiredDefsFor(plan);
            List<Thing> items = pawn.inventory.innerContainer
                .Where(thing => thing?.def != null
                    && !required.Contains(thing.def.defName))
                .ToList();
            if (items.Count == 0)
            {
                return;
            }
            if (PickUpAndHaulCompat.TryMarkItems(pawn, items))
            {
                MarkAttempt(pawn);
                EquipmentDiagnostics.Log("[InventoryCleanup] pawn="
                    + pawn.LabelShort + " mode=PUAH-preWork items=" + items.Count);
            }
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
                bool workItem = required.WorkTypeDefs.Contains(thing.def.defName);
                if (workItem ? required.AcceptsWorkTypeItems
                    : required.AcceptsOtherItems)
                {
                    targets.Add(new LocalTargetInfo(thing));
                }
            }
            job.targetQueueA = targets;
            EquipmentDiagnostics.Log("[InventoryCleanup] revalidated pawn="
                + pawn.LabelShort + " items=" + targets.Count);
        }

        // Single source of truth for the defs Clean keeps: every active
        // alternative of a required group plus selections and primary
        // alternatives. Returns an empty set when there is nothing to keep.
        internal static HashSet<string> RequiredDefsFor(EquipmentPlan? plan)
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
                    required.Add(alternative.DefName);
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
                required.Add(defName);
            }
            if (!string.IsNullOrWhiteSpace(plan.PrimaryEquipmentDefName))
            {
                required.Add(plan.PrimaryEquipmentDefName);
            }
            return required;
        }

        /// <summary>
        /// Defs belonging to the configured WorkType set: cells, inventory
        /// groups and hand alternatives. Used to route ended-work clothing/tools
        /// to the work anchor even when the WorkType tag is excluded from the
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
            HashSet<string> workTypeDefs, bool acceptsWork,
            bool acceptsOther, bool preserveTargets = false)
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
                WorkTypeDefs = workTypeDefs,
                AcceptsWorkTypeItems = acceptsWork,
                AcceptsOtherItems = acceptsOther,
                PreserveTargets = preserveTargets
            });
        }

        private static CleanupDestination? FindStorageDestination(Pawn pawn,
            Thing item, Thing? centerAnchor, float radius, PathCostCache? costs,
            ISet<IntVec3> assigned, IntVec3? preference = null)
        {
            if (pawn?.Map == null || item == null)
            {
                return null;
            }
            PathCostCache pathCosts = costs ?? new PathCostCache();
            foreach (IHaulDestination destination in pawn.Map.haulDestinationManager
                .AllHaulDestinationsListForReading
                .Where(value => value != null && value.Accepts(item))
                .OrderBy(value => preference.HasValue
                    ? value.Position.DistanceTo(preference.Value)
                    : pathCosts.Cost(pawn, value.Position)))
            {
                if (destination is ISlotGroupParent parent)
                {
                    SlotGroup? group = parent.GetSlotGroup();
                    if (group?.Settings == null || group.CellsList == null)
                    {
                        continue;
                    }
                    foreach (IntVec3 cell in group.CellsList)
                    {
                        if (assigned.Contains(cell)
                            || (centerAnchor != null
                                && centerAnchor.Position.DistanceTo(cell) > radius)
                            || !pawn.CanReach(cell, PathEndMode.OnCell,
                                Danger.Deadly)
                            || !CellCanAccept(pawn.Map, group, item, cell))
                        {
                            continue;
                        }
                        return new CleanupDestination(cell, null);
                    }
                }
                else if (destination is Thing thing
                    && thing is IThingHolder holder)
                {
                    ThingOwner? owner = holder.GetDirectlyHeldThings();
                    if (owner == null || !owner.CanAcceptAnyOf(item, false))
                    {
                        continue;
                    }
                    IntVec3 cell = thing is Building building
                        && building.InteractionCell.IsValid
                        ? building.InteractionCell
                        : thing.Position;
                    if (assigned.Contains(cell)
                        || (centerAnchor != null
                            && thing.Position.DistanceTo(centerAnchor.Position) > radius)
                        || !pawn.CanReach(cell, PathEndMode.OnCell, Danger.Deadly))
                    {
                        continue;
                    }
                    return new CleanupDestination(cell, thing);
                }
            }
            return null;
        }

        private static bool CellCanAccept(Map map, SlotGroup group,
            Thing item, IntVec3 cell)
        {
            if (group?.Settings == null
                || !group.Settings.AllowedToAccept(item))
            {
                return false;
            }
            foreach (Thing occupant in map.thingGrid.ThingsListAt(cell))
            {
                if (occupant == null || occupant == item)
                {
                    continue;
                }
                if (!occupant.CanStackWith(item)
                    || occupant.stackCount >= occupant.def.stackLimit)
                {
                    return false;
                }
            }
            return true;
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

        private static List<Thing> TrimExcessInventory(Pawn pawn, EquipmentPlan plan,
            IntVec3 groundCell)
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
                        IntVec3 dropCell = groundCell.IsValid && pawn.MapHeld != null
                            && groundCell.InBounds(pawn.MapHeld)
                            ? groundCell : pawn.PositionHeld;
                        if (pawn.MapHeld != null
                            && GenPlace.TryPlaceThing(surplusThing, dropCell,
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
