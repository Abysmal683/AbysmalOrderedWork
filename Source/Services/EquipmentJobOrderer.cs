using System;
using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Jobs;
using RimWorld;
using Verse;
using Verse.AI;

namespace AbysmalOrderedWork.Services
{
    /// <summary>Orders concrete jobs without mutating them.</summary>
    internal static class EquipmentJobOrderer
    {
        internal static List<Job> OrderGroundByDistance(Pawn pawn, List<Job> jobs,
            PathCostCache pathCosts)
        {
            List<Job> travel = jobs.Where(IsTravelJob).ToList();
            // Greedy nearest-neighbour route: after each ground item is worn,
            // the next target is measured from that item, not from the original
            // pawn position. Path cost includes walls and reachability.
            // Inventory wear is stationary and cheap. Do it first, then walk
            // the ground route, then leave the remaining jobs in their order.
            List<Job> result = new List<Job>(jobs.Count);
            // Capacity-affecting apparel (for example a backpack) is always
            // prioritized first inside apparel work, regardless of distance.
            List<Job> capacity = new List<Job>();
            List<Job> routeInput = new List<Job>();
            foreach (Job job in travel)
            {
                if (IsCapacityApparelJob(job))
                {
                    capacity.Add(job);
                }
                else
                {
                    routeInput.Add(job);
                }
            }
            result.AddRange(capacity);
            result.AddRange(jobs.Where(job => job != null
                && EquipmentJobDefs.IsInventoryWear(job)));
            // Vanilla Wear without a spawned route target (unspawned apparel
            // with no spawned container) is not a walking job; keep it before
            // the route. Vanilla Wear from an outfit stand or container travels
            // to the container cell and joins the route below.
            result.AddRange(jobs.Where(job => job != null
                && job.def == JobDefOf.Wear && !IsTravelJob(job)));
            List<Job> orderedRoute = NearestNeighbour(pawn, routeInput, pathCosts);
            result.AddRange(orderedRoute);
            result.AddRange(jobs.Where(job => job != null
                && !EquipmentJobDefs.IsInventoryWear(job)
                && job.def != JobDefOf.Wear
                && !IsTravelJob(job)));
            return result;
        }

        private static List<Job> NearestNeighbour(Pawn pawn, List<Job> remaining,
            PathCostCache pathCosts)
        {
            List<Job> route = new List<Job>(remaining.Count);
            IntVec3 current = pawn.Position;
            while (remaining.Count > 0)
            {
                Job best = remaining[0];
                float bestCost = TravelCost(pawn, best, current, pathCosts);
                for (int i = 1; i < remaining.Count; i++)
                {
                    float cost = TravelCost(pawn, remaining[i], current, pathCosts);
                    if (cost < bestCost)
                    {
                        best = remaining[i];
                        bestCost = cost;
                    }
                }
                route.Add(best);
                remaining.Remove(best);
                if (TryRouteTarget(best, out _, out IntVec3 cell))
                {
                    current = cell;
                }
            }
            return route;
        }

        private static float TravelCost(Pawn pawn, Job job, IntVec3 from,
            PathCostCache pathCosts)
        {
            return TryRouteTarget(job, out Thing? target, out _) && target != null
                ? pathCosts.Cost(pawn, target, from)
                : float.MaxValue;
        }

        // A held item is not spawned: container jobs travel to the container
        // building, never to the item. The container is targetB when the job
        // names it (take from container, wear from outfit stand legacy) or the
        // item's ParentHolder building (vanilla JobDefOf.Wear from an outfit
        // stand or apparel source), and the route cell is the container
        // InteractionCell. Unspawned items without a spawned container keep no
        // route cell instead of an invalid one.
        private static bool TryRouteTarget(Job? job, out Thing? target,
            out IntVec3 cell)
        {
            target = null;
            cell = IntVec3.Invalid;
            if (job == null)
            {
                return false;
            }
            Thing? item = job.targetA.Thing;
            Thing? container = job.targetB.Thing
                ?? EquipmentStockService.ContainerThing(item);
            if (!EquipmentRouteRules.TryResolveRouteTarget(
                    container?.Spawned == true, item?.Spawned == true,
                    out bool useContainer))
            {
                return false;
            }
            if (useContainer)
            {
                if (container == null)
                {
                    return false;
                }
                target = container;
                cell = EquipmentStockService.ContainerSearchCell(container);
                return true;
            }
            if (item == null)
            {
                return false;
            }
            target = item;
            cell = item.Position;
            return true;
        }

        private static bool IsCapacityApparelJob(Job? job)
        {
            if (job?.targetA.Thing is not Apparel apparel
                || !EquipmentJobDefs.IsWearJob(job))
            {
                return false;
            }
            return EquipmentDefRules.AffectsCarryingCapacity(apparel.def);
        }

        private static bool IsTravelJob(Job? job)
        {
            if (EquipmentJobDefs.IsOutfitStandWear(job)
                || EquipmentJobDefs.IsTakeFromContainer(job))
            {
                return job?.targetB.Thing?.Spawned == true;
            }
            if (job?.def == JobDefOf.Wear)
            {
                // Vanilla Wear from an outfit stand, apparel source or held
                // container travels to the container building: the apparel is
                // unspawned and has no map cell of its own.
                Thing? apparel = job.targetA.Thing;
                Thing? heldContainer = job.targetB.Thing
                    ?? EquipmentStockService.ContainerThing(apparel);
                if (EquipmentRouteRules.VanillaWearTravelsToContainer(
                        apparel?.Spawned == true, heldContainer?.Spawned == true))
                {
                    return true;
                }
            }
            if (job?.targetA.Thing?.Spawned != true)
            {
                return false;
            }
            return EquipmentJobDefs.IsGroundWear(job)
                || job.def == JobDefOf.Wear
                || job.def == JobDefOf.Equip
                || job.def == JobDefOf.TakeInventory
                || job.def == JobDefOf.TakeCountToInventory;
        }
        internal static List<Job> OrderJobs(EquipmentPlan plan, List<Job> jobs)
        {
            if (plan.ExecutionOrder.Count == 0 || jobs.Count < 2)
            {
                return jobs;
            }

            List<Job> ordered = new List<Job>(jobs.Count);
            HashSet<Job> used = new HashSet<Job>();
            foreach (EquipmentEntry entry in plan.ExecutionOrder)
            {
                Job? match = null;
                if (entry.Kind == EquipmentEntryKind.ApparelCell
                    && plan.ByCell.TryGetValue(entry.Cell, out EquipmentSelection? selection))
                {
                    match = jobs.FirstOrDefault(job => EquipmentJobDefs.IsWearJob(job)
                        && job.targetA.Thing?.def.defName == selection.DefName);
                }
                else if (entry.Kind == EquipmentEntryKind.InventoryGroup)
                {
                    InventoryPlanEntry? group = plan.InventoryEntries.FirstOrDefault(value =>
                        value != null && string.Equals(value.GroupId, entry.GroupId,
                            StringComparison.Ordinal));
                    if (group != null)
                    {
                        HashSet<string> defs = new HashSet<string>(
                            group.ActiveAlternatives.Select(value => value.DefName),
                            StringComparer.Ordinal);
                        match = group.EquipInHand
                            ? jobs.FirstOrDefault(job => EquipmentJobDefs.IsEquipJob(job)
                                && job.targetA.Thing?.def != null
                                && defs.Contains(job.targetA.Thing.def.defName))
                            : jobs.FirstOrDefault(job => (job.def == JobDefOf.TakeInventory
                                    || job.def == JobDefOf.TakeCountToInventory
                                    || EquipmentJobDefs.IsTakeFromContainer(job))
                                && job.targetA.Thing?.def != null
                                && defs.Contains(job.targetA.Thing.def.defName));
                    }
                }

                if (match != null && used.Add(match))
                {
                    ordered.Add(match);
                }
            }
            foreach (Job job in jobs)
            {
                if (used.Add(job))
                {
                    ordered.Add(job);
                }
            }
            return ordered;
        }
    }
}
