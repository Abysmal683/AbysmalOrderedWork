using System;
using System.Collections.Generic;
using System.Linq;
using OrderedWork.Core;
using OrderedWork.Jobs;
using RimWorld;
using Verse;
using Verse.AI;

namespace OrderedWork.Services
{
    internal static class EquipmentApparelPlanner
    {
        internal static Job? TryBuildVanillaApparelJob(Pawn pawn, EquipmentPlan plan,
            EquipmentCatalogSnapshot catalog)
        {
            if (plan.Selections.Count == 0)
            {
                return null;
            }
            // The vanilla optimizer can throw when non-apparel inventory is
            // present through a loadout transpiler. It is only an optional
            // free-cell helper, so skip it rather than risk a cast failure.
            if (pawn.inventory?.innerContainer?.Any(value => !(value is Apparel)) == true)
            {
                return null;
            }
            ThinkResult result;
            try
            {
                result = new JobGiver_OptimizeApparel().TryIssueJobPackage(
                    pawn, new JobIssueParams());
            }
            catch (Exception)
            {
                return null;
            }
            Job? job = result.Job;
            if (job == null || job.def != JobDefOf.Wear
                || !(job.targetA.Thing is Apparel apparel)
                || !catalog.Footprints.TryGetValue(apparel.def.defName,
                    out ApparelFootprint? footprint)
                || footprint == null)
            {
                return null;
            }
            foreach (ApparelSlotKey cell in footprint.AllCells)
            {
                if (plan.ByCell.ContainsKey(cell))
                {
                    // Vanilla may only fill cells we did not claim. Never let its
                    // optimizer replace a tag-selected piece.
                    return null;
                }
            }
            EquipmentDiagnostics.Summary("[OrderedWork][VanillaWear] queued "
                + apparel.LabelShort + " for " + pawn.LabelShort);
            return job;
        }

        internal static bool WornBlocksSelection(Pawn pawn, EquipmentSelection selection,
            Apparel candidate, IReadOnlyList<EquipmentSet> activeSets,
            EquipmentCatalogSnapshot catalog)
        {
            if (pawn?.apparel?.WornApparel == null)
            {
                return false;
            }
            (int Rank, int Order) candidatePriority = SelectionPriority(selection, activeSets);
            foreach (Apparel worn in pawn.apparel.WornApparel)
            {
                if (worn?.def == null || !Overlaps(worn, selection, catalog))
                {
                    continue;
                }
                if (IsForced(pawn, worn))
                {
                    return true;
                }
                (int Rank, int Order) wornPriority = WornPriority(worn, activeSets, catalog);
                if (EquipmentDiagnostics.VerboseEnabled)
                {
                    EquipmentDiagnostics.Verbose("[OrderedWork][ApparelProbe] priority candidate="
                        + candidatePriority.Rank + ":" + candidatePriority.Order
                        + " worn=" + wornPriority.Rank + ":" + wornPriority.Order
                        + " candidateDef=" + selection.DefName
                        + " wornDef=" + worn.def.defName
                        + " forced=" + IsForced(pawn, worn));
                }
                // Tag priority is the outer decision. Vanilla outfit clothes
                // have no active-set priority and must not block a higher tag,
                // even when they are the same Def.
                if (candidatePriority.Rank < wornPriority.Rank
                    || (candidatePriority.Rank == wornPriority.Rank
                        && candidatePriority.Order < wornPriority.Order))
                {
                    return false;
                }
                if (candidatePriority.Rank > wornPriority.Rank
                    || (candidatePriority.Rank == wornPriority.Rank
                        && candidatePriority.Order > wornPriority.Order))
                {
                    return true;
                }
                // Equal tag priority: same Def is a quality/material choice;
                // different Defs are allowed to follow the plan order.
                if (string.Equals(candidate.def.defName, worn.def.defName,
                    StringComparison.Ordinal))
                {
                    return !EquipmentStockService.ShouldReplaceApparel(
                        pawn, worn, candidate);
                }
                return false;
            }
            return false;
        }

        private static (int Rank, int Order) SelectionPriority(EquipmentSelection selection,
            IReadOnlyList<EquipmentSet> activeSets)
        {
            EquipmentSet? set = activeSets.FirstOrDefault(value =>
                string.Equals(value.Id, selection.SetId, StringComparison.Ordinal));
            return (EquipmentPriority.Rank(selection.Source), set?.Order ?? 0);
        }

        private static (int Rank, int Order) WornPriority(Apparel worn,
            IReadOnlyList<EquipmentSet> activeSets, EquipmentCatalogSnapshot catalog)
        {
            (int Rank, int Order) best = (int.MaxValue, 0);
            foreach (EquipmentSet set in activeSets)
            {
                if (set?.Cells == null)
                {
                    continue;
                }
                foreach (CellRule rule in set.Cells)
                {
                    if (rule?.Alternatives == null
                        || !rule.Alternatives.Any(value => value != null
                            && string.Equals(value.DefName, worn.def.defName,
                                StringComparison.Ordinal)))
                    {
                        continue;
                    }
                    (int Rank, int Order) candidate =
                        (EquipmentPriority.Rank(set.Role), set.Order);
                    if (candidate.Rank < best.Rank
                        || (candidate.Rank == best.Rank && candidate.Order < best.Order))
                    {
                        best = candidate;
                    }
                }
            }
            return best;
        }

        /// <summary>
        /// Pending-as-worn: a wear job already selected for the same slot (from
        /// inventory, ground, a container or an outfit stand) owns that slot.
        /// Compare it against the candidate with the worn priority/quality rules
        /// and never queue a second piece for the same slot.
        /// </summary>
        private static bool PendingBlocksSelection(Pawn pawn, EquipmentSelection selection,
            Apparel? candidate, IReadOnlyList<Apparel> pending,
            IReadOnlyList<EquipmentSet> activeSets, EquipmentCatalogSnapshot catalog)
        {
            if (pending == null || pending.Count == 0)
            {
                return false;
            }
            foreach (Apparel item in pending)
            {
                if (item?.def == null || item.Destroyed)
                {
                    continue;
                }
                bool sameDef = string.Equals(item.def.defName, selection.DefName,
                    StringComparison.Ordinal);
                bool overlaps = sameDef || Overlaps(item, selection, catalog);
                if (!EquipmentPendingWearRules.BlocksSlot(sameDef, overlaps))
                {
                    continue;
                }
                (int Rank, int Order) candidatePriority = SelectionPriority(selection, activeSets);
                (int Rank, int Order) pendingPriority = WornPriority(item, activeSets, catalog);
                bool sameCandidateDef = candidate?.def != null
                    && string.Equals(item.def.defName, candidate.def.defName,
                        StringComparison.Ordinal);
                int qualityDelta = candidate == null ? 0 : ApparelComparer.Compare(candidate, item);
                bool pendingDominates = EquipmentPendingWearRules.PendingMatchesOrBeats(
                    candidatePriority.Rank, candidatePriority.Order,
                    pendingPriority.Rank, pendingPriority.Order,
                    sameCandidateDef, qualityDelta);
                if (EquipmentDiagnostics.VerboseEnabled)
                {
                    EquipmentDiagnostics.Verbose("[OrderedWork][ApparelProbe] pendingWorn "
                        + selection.DefName
                        + " pending=" + item.def.defName
                        + " candidatePriority=" + candidatePriority.Rank + ":" + candidatePriority.Order
                        + " pendingPriority=" + pendingPriority.Rank + ":" + pendingPriority.Order
                        + " sameDef=" + sameCandidateDef
                        + " qualityDelta=" + qualityDelta
                        + " pendingDominates=" + pendingDominates);
                }
                return true;
            }
            return false;
        }

        private static bool Overlaps(Apparel worn, EquipmentSelection selection,
            EquipmentCatalogSnapshot catalog)
        {
            if (string.Equals(worn.def.defName, selection.DefName, StringComparison.Ordinal))
            {
                return true;
            }
            return catalog.Footprints.TryGetValue(worn.def.defName, out ApparelFootprint? footprint)
                && footprint != null
                && footprint.AllCells.Any(cell => selection.Cells.Contains(cell));
        }

        internal static bool ConflictsWithForced(Pawn pawn, EquipmentSelection selection,
            EquipmentCatalogSnapshot catalog)
        {
            if (pawn == null)
            {
                return false;
            }
            IEnumerable<Apparel> forced = pawn.outfits?.forcedHandler?.ForcedApparel
                ?? Enumerable.Empty<Apparel>();
            foreach (Apparel item in forced.Concat(pawn.apparel?.WornApparel ?? new List<Apparel>()))
            {
                if (item?.def == null || !IsForced(pawn, item))
                {
                    continue;
                }
                if (string.Equals(item.def.defName, selection.DefName, StringComparison.Ordinal))
                {
                    return true;
                }
                if (catalog.Footprints.TryGetValue(item.def.defName, out ApparelFootprint? footprint)
                    && footprint != null
                    && footprint.AllCells.Any(cell => selection.Cells.Contains(cell)))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool IsForced(Pawn pawn, Apparel apparel)
        {
            return pawn.outfits?.forcedHandler?.ForcedApparel?.Contains(apparel) == true
                || pawn.outfits?.forcedHandler?.IsForced(apparel) == true;
        }

        internal static void BuildApparelJobs(Pawn pawn, EquipmentPlan plan,
            IReadOnlyList<EquipmentSet> activeSets, EquipmentCatalogSnapshot catalog,
            int? searchRadiusOverride, bool wholeMap, PathCostCache pathCosts,
            bool storeReplaced, List<Job> jobs,
            EquipmentSearchOrigin? searchOrigin = null)
        {
            HashSet<int> usedTargets = new HashSet<int>();
            List<Apparel> pending = EquipmentDressTracker.PendingApparel(pawn);
            foreach (EquipmentSelection selection in plan.Selections)
            {
                if (ConflictsWithForced(pawn, selection, catalog))
                {
                    if (EquipmentDiagnostics.VerboseEnabled)
                    {
                        EquipmentDiagnostics.Verbose("[OrderedWork][ApparelProbe] blockedByForced "
                            + selection.DefName);
                    }
                    continue;
                }
                Apparel? inventory = EquipmentStockService.FindInventoryApparel(
                    pawn, selection.DefName, usedTargets);
                Apparel? ground = EquipmentStockService.FindAvailableApparel(
                    pawn, selection.DefName, searchRadiusOverride, wholeMap, pathCosts,
                    searchOrigin);
                Apparel? stored = EquipmentStockService.FindStoredApparel(
                    pawn, selection.DefName, out Thing? container, searchRadiusOverride,
                    wholeMap, searchOrigin, pathCosts);
                Apparel? apparel = EquipmentCandidateSelector.Best(inventory, ground);
                if (stored != null
                    && (apparel == null || ApparelComparer.Compare(stored, apparel) > 0))
                {
                    apparel = stored;
                }
                bool fromInventory = apparel != null && ReferenceEquals(apparel, inventory);
                bool fromContainer = apparel != null && ReferenceEquals(apparel, stored)
                    && container != null;
                EquipmentItemSource source = apparel == null
                    ? EquipmentItemSource.Ground
                    : fromContainer
                        ? EquipmentStockService.ClassifySource(apparel, out _)
                        : fromInventory
                            ? EquipmentItemSource.Inventory
                            : EquipmentItemSource.Ground;
                if (EquipmentDiagnostics.VerboseEnabled)
                {
                    EquipmentDiagnostics.Verbose("[OrderedWork][EquipProbe] selection="
                        + selection.DefName
                        + " set=" + selection.SetId
                        + " priority=" + selection.Source
                        + " source=" + source
                        + " inventoryQ=" + ApparelComparer.Quality(inventory)
                        + " storedQ=" + ApparelComparer.Quality(stored)
                        + " groundQ=" + ApparelComparer.Quality(ground));
                }
                if (apparel == null || usedTargets.Contains(apparel.thingIDNumber))
                {
                    continue;
                }
                if (PendingBlocksSelection(pawn, selection, apparel, pending,
                    activeSets, catalog))
                {
                    continue;
                }
                if (WornBlocksSelection(
                    pawn, selection, apparel, activeSets, catalog))
                {
                    EquipmentDiagnostics.Verbose("[OrderedWork][ApparelProbe] blockedByWorn "
                        + selection.DefName + " worn=" + apparel.LabelShort);
                    continue;
                }
                if (!WearEligibility.CanWear(pawn, apparel, playerForced: false))
                {
                    EquipmentDiagnostics.Verbose("[OrderedWork][ApparelProbe] eligibilityRejected "
                        + selection.DefName);
                    continue;
                }
                usedTargets.Add(apparel.thingIDNumber);
                EquipmentJobFactory.AddWearJobs(jobs, apparel, source,
                    fromContainer ? container : null, storeReplaced);
            }
        }
    }
}
