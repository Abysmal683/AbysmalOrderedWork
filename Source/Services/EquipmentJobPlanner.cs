using System;
using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Data;
using AbysmalOrderedWork.Jobs;
using RimWorld;
using Verse;
using Verse.AI;

namespace AbysmalOrderedWork.Services
{
    /// <summary>
    /// Orchestrates plan -> concrete jobs. Apparel, primary, inventory and
    /// ordering have dedicated planners; concrete Job creation lives in
    /// EquipmentJobFactory.
    /// </summary>
    internal static class EquipmentJobPlanner
    {
        internal static List<Job> BuildDressJobs(
            Pawn pawn,
            PawnWorkOrder? entry,
            EquipmentCatalogSnapshot catalog,
            List<EquipmentSet> sets,
            WorkTypeDef? activeWorkOverride,
            int? searchRadiusOverride,
            bool wholeMap,
            bool storeReplaced,
            out EquipmentPlan plan,
            bool primaryOnly = false,
            Job? sourceJob = null,
            Thing? anchorOverride = null,
            IntVec3? originOverride = null,
            bool explicitPrimaryIntent = false)
        {
            List<Job> jobs = new List<Job>();
            plan = new EquipmentPlan();
            if (!EquipmentExecutionService.CanExecute(pawn, entry))
            {
                return jobs;
            }

            PathCostCache pathCosts = new PathCostCache();
            int count = Math.Max(1, AbysmalOrderedWorkMod.Settings?.equipmentAnchorSearchCount ?? 3);
            IntVec3 workCenter = EquipmentSearchOrigin.WorkCenterFor(pawn, sourceJob);
            if (sourceJob == null && originOverride.HasValue
                && originOverride.Value.IsValid)
            {
                workCenter = originOverride.Value;
            }
            List<Thing> anchors = activeWorkOverride != null
                ? DressingAnchorService.FindBest(pawn, activeWorkOverride, count,
                    pathCosts, workCenter, wholeMap)
                : new List<Thing>();
            if (anchors.Count == 0 && anchorOverride != null
                && anchorOverride.Spawned && anchorOverride.Map == pawn.Map)
            {
                anchors.Add(anchorOverride);
            }
            EquipmentSearchOrigin? searchOrigin;
            if (anchors.Count > 0)
            {
                searchOrigin = EquipmentSearchOrigin.FromAnchors(pawn, anchors,
                    searchRadiusOverride, wholeMap, workCenter);
            }
            else if (originOverride.HasValue && originOverride.Value.IsValid)
            {
                searchOrigin = EquipmentSearchOrigin.FromCenter(pawn,
                    originOverride.Value, searchRadiusOverride, wholeMap);
            }
            else
            {
                searchOrigin = EquipmentSearchOrigin.FromJob(pawn, sourceJob,
                    searchRadiusOverride, wholeMap);
            }
            Func<string, bool> available = defName =>
                EquipmentStockService.IsApparelAvailable(pawn, defName,
                    searchRadiusOverride, wholeMap, searchOrigin);
            EquipmentPlanBuild build = EquipmentPlanBuilder.Build(
                pawn, entry!, catalog, sets, available, activeWorkOverride);
            plan = build.Plan;
            if (plan.Selections.Count == 0
                && string.IsNullOrWhiteSpace(plan.PrimaryEquipmentDefName)
                && !plan.HasInventoryDemand)
            {
                return jobs;
            }

            if (!primaryOnly)
            {
                EquipmentApparelPlanner.BuildApparelJobs(pawn, plan, build.ActiveSets,
                    catalog, searchRadiusOverride, wholeMap, pathCosts, storeReplaced,
                    jobs, searchOrigin);
                Job? vanillaApparel = EquipmentApparelPlanner.TryBuildVanillaApparelJob(
                    pawn, plan, catalog);
                if (vanillaApparel != null)
                {
                    jobs.Add(vanillaApparel);
                }
            }
            // A deferred Equip now intent job is also explicit player intent:
            // BuildCurrentEquipmentJobs rebuilds its plan while that job is current.
            bool explicitIntent = explicitPrimaryIntent
                || string.Equals(pawn.jobs?.curJob?.def?.defName,
                    EquipmentJobDefs.EquipmentIntent, StringComparison.Ordinal);
            EquipmentPrimaryPlanner.BuildPrimaryJobs(pawn, entry!, plan,
                build.ActiveSets, activeWorkOverride, sourceJob,
                searchRadiusOverride, wholeMap, pathCosts, jobs, searchOrigin,
                explicitIntent);
            if (!primaryOnly)
            {
                EquipmentInventoryPlanner.AddInventoryJobs(pawn, plan,
                    searchRadiusOverride, wholeMap, pathCosts, jobs, searchOrigin);
            }
            return EquipmentJobOrderer.OrderGroundByDistance(pawn,
                EquipmentJobOrderer.OrderJobs(plan, jobs), pathCosts);
        }
    }
}
