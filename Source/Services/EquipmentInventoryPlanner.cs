using System;
using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.Core;
using RimWorld;
using Verse;
using Verse.AI;

namespace AbysmalOrderedWork.Services
{
    internal static class EquipmentInventoryPlanner
    {
        internal static void AddInventoryJobs(Pawn pawn, EquipmentPlan plan,
            int? searchRadiusOverride, bool wholeMap, PathCostCache pathCosts,
            List<Job> jobs, EquipmentSearchOrigin? searchOrigin = null)
        {
            if (pawn.Drafted || pawn.inventory?.innerContainer == null
                || plan.InventoryEntries.Count == 0)
            {
                return;
            }

            List<EquipmentDressTracker.PendingInventoryJob> pending =
                EquipmentDressTracker.PendingInventory(pawn);
            foreach (InventoryPlanEntry entry in plan.InventoryEntries)
            {
                if (entry == null || entry.Deactivated || entry.Target <= 0)
                {
                    continue;
                }

                // Pending-as-carried: a take job already in flight covers part of
                // the missing count, so no second take is planned for the slot.
                int pendingCount = PendingCountForEntry(entry, pending);
                int missing = Math.Max(0, MissingItemsForPlanner(entry) - pendingCount);
                if (missing > 0)
                {
                    AddFillJobs(pawn, entry, missing, searchRadiusOverride, wholeMap,
                        pathCosts, jobs, searchOrigin);
                }
                if (entry.Missing <= 0 && !entry.EquipInHand && pendingCount == 0)
                {
                    TryScheduleUpgrade(pawn, entry, searchRadiusOverride, wholeMap,
                        pathCosts, jobs, searchOrigin);
                }
            }
        }

        private static int PendingCountForEntry(InventoryPlanEntry entry,
            IReadOnlyList<EquipmentDressTracker.PendingInventoryJob> pending)
        {
            if (entry == null || pending == null || pending.Count == 0)
            {
                return 0;
            }
            int count = 0;
            foreach (EquipmentDressTracker.PendingInventoryJob job in pending)
            {
                string? defName = job?.Thing?.def?.defName;
                if (string.IsNullOrWhiteSpace(defName))
                {
                    continue;
                }
                bool active = entry.ActiveAlternatives.Any(alternative =>
                    string.Equals(alternative.DefName, defName, StringComparison.Ordinal));
                if (active)
                {
                    count += Math.Max(0, job!.Count);
                }
            }
            return count;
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
            List<Job> jobs, EquipmentSearchOrigin? searchOrigin = null)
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
                    pawn, def, searchRadiusOverride, wholeMap, pathCosts, searchOrigin);
                if (EquipmentDiagnostics.VerboseEnabled)
                {
                    EquipmentDiagnostics.Verbose("[InventoryPlan] pawn=" + pawn.LabelShort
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
                    jobs.Add(EquipmentJobFactory.TakeJob(thing, count));
                    remaining -= count;
                }
            }
        }

        /// <summary>
        /// Upgrade when complete: a carried worse alternative may be replaced by a
        /// better available alternative of the same group while demand stays met.
        /// The better item is fetched first, then only the replaced quantity of the
        /// worse stack is released so the group target stays satisfied.
        /// </summary>
        private static void TryScheduleUpgrade(Pawn pawn, InventoryPlanEntry entry,
            int? searchRadiusOverride, bool wholeMap, PathCostCache pathCosts,
            List<Job> jobs, EquipmentSearchOrigin? searchOrigin = null)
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
                    pawn, def, searchRadiusOverride, wholeMap, pathCosts, searchOrigin);
                if (found.Count == 0)
                {
                    continue;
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
                    takes.Add(EquipmentJobFactory.TakeJob(thing, take));
                    remaining -= take;
                }
                int taken = count - remaining;
                int releaseCount = InventoryCleanupRules.ReleaseCountForUpgrade(
                    entry.Carried, entry.Equipped, entry.Target, taken);
                if (taken <= 0 || releaseCount <= 0)
                {
                    continue;
                }
                List<Thing> release = SplitReleaseTargets(pawn, worst.DefName,
                    releaseCount);
                if (release.Count == 0)
                {
                    continue;
                }
                jobs.AddRange(takes);
                jobs.Add(EquipmentJobFactory.CleanInventory(release));
                return;
            }
        }

        private static List<Thing> SplitReleaseTargets(Pawn pawn, string defName,
            int count)
        {
            List<Thing> release = new List<Thing>();
            if (pawn?.inventory?.innerContainer == null || string.IsNullOrWhiteSpace(defName)
                || count <= 0)
            {
                return release;
            }
            int remaining = count;
            foreach (Thing stack in pawn.inventory.innerContainer
                .Where(thing => thing?.def != null && !thing.Destroyed
                    && string.Equals(thing.def.defName, defName, StringComparison.Ordinal))
                .ToList())
            {
                if (remaining <= 0)
                {
                    break;
                }
                int take = Math.Min(remaining, stack.stackCount);
                if (take <= 0)
                {
                    continue;
                }
                if (take >= stack.stackCount)
                {
                    release.Add(stack);
                    remaining -= take;
                    continue;
                }
                Thing split = stack.SplitOff(take);
                if (split == null)
                {
                    continue;
                }
                release.Add(split);
                remaining -= take;
            }
            return remaining <= 0 ? release : new List<Thing>();
        }
    }
}
