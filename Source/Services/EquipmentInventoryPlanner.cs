using System;
using System.Collections.Generic;
using System.Linq;
using OrderedWork.Core;
using RimWorld;
using Verse;
using Verse.AI;

namespace OrderedWork.Services
{
    internal static class EquipmentInventoryPlanner
    {
        internal static void AddInventoryJobs(Pawn pawn, EquipmentPlan plan,
            int? searchRadiusOverride, bool wholeMap, PathCostCache pathCosts,
            List<Job> jobs)
        {
            if (pawn.Drafted || pawn.inventory?.innerContainer == null
                || plan.InventoryEntries.Count == 0)
            {
                return;
            }

            foreach (InventoryPlanEntry entry in plan.InventoryEntries)
            {
                if (entry == null || entry.Deactivated || entry.Target <= 0)
                {
                    continue;
                }

                int missing = MissingItemsForPlanner(entry);
                if (missing > 0)
                {
                    AddFillJobs(pawn, entry, missing, searchRadiusOverride, wholeMap,
                        pathCosts, jobs);
                }
                if (entry.Missing <= 0 && !entry.EquipInHand)
                {
                    TryScheduleUpgrade(pawn, entry, searchRadiusOverride, wholeMap,
                        pathCosts, jobs);
                }
            }
        }

        private static int MissingItemsForPlanner(InventoryPlanEntry entry)
        {
            if (!entry.EquipInHand)
            {
                return entry.Missing;
            }
            // The primary planner owns the hand slot: when the pawn has nothing
            // usable it will fetch one item; inventory only fetches spares.
            int handFetch = entry.Available == 0 && entry.Missing > 0 ? 1 : 0;
            return Math.Max(0, entry.Missing - handFetch);
        }

        private static void AddFillJobs(Pawn pawn, InventoryPlanEntry entry, int missing,
            int? searchRadiusOverride, bool wholeMap, PathCostCache pathCosts,
            List<Job> jobs)
        {
            int remaining = missing;
            foreach (InventoryAlternativeState alternative in entry.ActiveAlternatives
                .OrderBy(alternative => alternative.Priority))
            {
                if (remaining <= 0)
                {
                    break;
                }
                ThingDef? def = DefDatabase<ThingDef>.GetNamedSilentFail(alternative.DefName);
                if (def == null)
                {
                    continue;
                }
                List<Thing> found = EquipmentStockService.FindMapItemsForInventory(
                    pawn, def, searchRadiusOverride, wholeMap, pathCosts);
                if (EquipmentDiagnostics.Enabled)
                {
                    EquipmentDiagnostics.Log("[InventoryPlan] pawn=" + pawn.LabelShort
                        + " group=" + entry.GroupId + " def=" + def.defName
                        + " target=" + entry.Target + " missing=" + missing
                        + " remaining=" + remaining + " candidates=" + found.Count);
                }
                foreach (Thing thing in found)
                {
                    if (remaining <= 0)
                    {
                        break;
                    }
                    int count = Math.Min(remaining, thing.stackCount);
                    if (count <= 0
                        || !pawn.inventory.innerContainer.CanAcceptAnyOf(thing, true))
                    {
                        continue;
                    }
                    jobs.Add(EquipmentJobFactory.TakeStack(thing, count));
                    remaining -= count;
                }
            }
        }

        /// <summary>
        /// Upgrade when complete: a carried worse alternative may be replaced by a
        /// better available alternative of the same group while demand stays met.
        /// The better item is fetched first, then the worse stack is released.
        /// </summary>
        private static void TryScheduleUpgrade(Pawn pawn, InventoryPlanEntry entry,
            int? searchRadiusOverride, bool wholeMap, PathCostCache pathCosts,
            List<Job> jobs)
        {
            List<InventoryAlternativeState> active = entry.ActiveAlternatives
                .OrderBy(alternative => alternative.Priority)
                .ToList();
            if (active.Count < 2)
            {
                return;
            }
            HashSet<string> carriedDefs = new HashSet<string>(
                active.Where(alternative => alternative.Carried > 0)
                    .Select(alternative => alternative.DefName),
                StringComparer.Ordinal);
            if (carriedDefs.Count == 0)
            {
                return;
            }
            InventoryAlternativeState? worst = active.LastOrDefault(alternative =>
                carriedDefs.Contains(alternative.DefName));
            if (worst == null)
            {
                return;
            }

            foreach (InventoryAlternativeState better in active
                .Where(alternative => alternative.Priority < worst.Priority
                    && !carriedDefs.Contains(alternative.DefName)))
            {
                ThingDef? def = DefDatabase<ThingDef>.GetNamedSilentFail(better.DefName);
                if (def == null)
                {
                    continue;
                }
                List<Thing> found = EquipmentStockService.FindMapItemsForInventory(
                    pawn, def, searchRadiusOverride, wholeMap, pathCosts);
                if (found.Count == 0)
                {
                    continue;
                }
                Thing? worseThing = pawn.inventory.innerContainer
                    .FirstOrDefault(thing => thing?.def != null
                        && string.Equals(thing.def.defName, worst.DefName,
                            StringComparison.Ordinal));
                if (worseThing == null)
                {
                    return;
                }
                int count = Math.Min(worst.Carried, found.Sum(thing => thing.stackCount));
                if (count <= 0)
                {
                    continue;
                }
                int remaining = count;
                List<Job> takes = new List<Job>();
                foreach (Thing thing in found)
                {
                    if (remaining <= 0)
                    {
                        break;
                    }
                    int take = Math.Min(remaining, thing.stackCount);
                    if (take <= 0
                        || !pawn.inventory.innerContainer.CanAcceptAnyOf(thing, true))
                    {
                        continue;
                    }
                    takes.Add(EquipmentJobFactory.TakeStack(thing, take));
                    remaining -= take;
                }
                int taken = count - remaining;
                if (taken <= 0)
                {
                    continue;
                }
                jobs.AddRange(takes);
                jobs.Add(EquipmentJobFactory.CleanInventory(
                    new CleanupDestination(pawn.Position, null),
                    new List<Thing> { worseThing }));
                return;
            }
        }
    }
}
