using System;
using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.Config;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Data;
using AbysmalOrderedWork.Jobs;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace AbysmalOrderedWork.Services
{
    internal static partial class EquipmentExecutionService
    {
        public static int EquipNow(
            Pawn pawn,
            PawnWorkOrder? entry,
            EquipmentCatalogSnapshot catalog,
            List<EquipmentSet> sets,
            int? searchRadiusOverride = null,
            bool wholeMap = false,
            bool queue = false,
            bool primaryOnly = false)
        {
            if (!CanExecute(pawn, entry))
            {
                return -1;
            }

            // Capture the active WorkType and work destination before interrupting
            // or queueing: the current job is the only source in Equip now.
            WorkTypeDef? activeWork = ActiveWorkService.GetActiveWorkType(pawn);
            Job? activeJob = pawn.jobs?.curJob;
            IntVec3 workDestination = EquipmentSearchOrigin.WorkCenterFor(pawn,
                activeJob);
            bool effectiveWholeMap = wholeMap
                || (activeWork == null
                    && AbysmalOrderedWorkMod.Settings?.equipmentIdleWholeMap == true);
            if (queue)
            {
                Job intent = EquipmentJobFactory.Intent();
                intent.count = searchRadiusOverride.HasValue
                    ? searchRadiusOverride.Value + 1 : 0;
                intent.playerForced = effectiveWholeMap;
                if (entry != null)
                {
                    entry.equipmentActiveWorkType = activeWork;
                }
                EquipmentDressTracker.Register(pawn, new[] { intent });
                pawn.jobs!.jobQueue.EnqueueLast(intent, JobTag.Misc);
                return 1;
            }

            try
            {
                int cancelled = EquipmentJobScheduler.CancelAll(pawn);
                EquipmentJobScheduler.StopCurrentWork(pawn);
                EquipmentDiagnostics.Summary("Equip now " + pawn.LabelShort + ": cancelled "
                    + cancelled + " previous ordered job(s).");
                EquipmentDiagnostics.Verbose("[AbysmalOrderedWork][EquipProbe] " + pawn.LabelShort
                    + " activeWork=" + (activeWork?.defName ?? "-")
                    + " cancelled=" + cancelled
                    + " worn=" + (pawn.apparel?.WornApparel?.Count ?? 0)
                    + " inventory=" + (pawn.inventory?.innerContainer?.Count ?? 0));
                EquipmentPlan plan;
                List<Job> jobs = BuildDressJobs(
                    pawn,
                    entry,
                    catalog,
                    sets,
                    activeWork,
                    searchRadiusOverride,
                    wholeMap,
                    storeReplaced: true,
                    out plan,
                    primaryOnly,
                    sourceJob: activeJob,
                    explicitPrimaryIntent: true);
                jobs.AddRange(InventoryCleanupService.BuildJobs(pawn, plan,
                    sets, activeWork, dressJobs: jobs,
                    releaseDestination: workDestination));
                if (jobs.Count == 0)
                {
                    if (plan.Selections.Count == 0 && string.IsNullOrWhiteSpace(plan.PrimaryEquipmentDefName)
                        && !plan.HasInventoryDemand)
                    {
                        EquipmentDiagnostics.Summary("No active equipment plan for "
                            + pawn.LabelShort
                            + "; vanilla behavior remains in control.");
                        return -1;
                    }
                    PickUpAndHaulCompat.TryQueueUnload(pawn);
                    return 0;
                }

                // Register before the first job starts: StartJob can reenter
                // pre-work, which must see the pending plan and not plan twice.
                EquipmentDressTracker.Register(pawn, jobs);
                bool first = true;
                foreach (Job job in jobs)
                {
                    EquipmentJobScheduler.Queue(pawn, job, ref first, true);
                }
                PickUpAndHaulCompat.TryQueueUnload(pawn);

                if (plan.MandatoryUncovered.Count > 0)
                {
                    EquipmentDiagnostics.Summary("Equip now for " + pawn.LabelShort
                        + ": mandatory coverage uncovered: "
                        + string.Join(", ", plan.MandatoryUncovered.Select(cell => cell.ToString()))
                        + ".");
                }

                EquipmentDiagnostics.Summary("Equip now for " + pawn.LabelShort + ": queued "
                    + jobs.Count + " job(s), conflicts " + plan.Conflicts.Count + ".");
                return jobs.Count;
            }
            catch (Exception exception)
            {
                Log.ErrorOnce("[Abysmal Ordered Work] Equip now failed: " + exception, 817237);
                return -1;
            }
        }
        internal static PostWorkRestoreOutcome RestoreAfterWork(Pawn pawn,
            PawnWorkOrder entry, PendingWorkRestore pending, int now)
        {
            if (pawn == null || entry == null || pending == null || !pending.IsPending)
            {
                return PostWorkRestoreOutcome.None;
            }
            if (!CanExecute(pawn, entry) || pawn.MapHeld == null)
            {
                ClearPendingWorkRestore(entry);
                return PostWorkRestoreOutcome.Discarded;
            }
            try
            {
                EquipmentCatalogSnapshot catalog = EquipmentCatalogBuilder.Build(pawn);
                List<EquipmentSet> sets = EquipmentSetStore.LoadCached();
                EquipmentPlan plan;
                // The ended WorkType tag is deliberately excluded by passing no
                // active WorkType while the pawn is in a non-work state, so the
                // normal/Mandatory/Emergency/Principal plan and primary restore.
                Map map = pawn.MapHeld;
                Thing? sessionAnchor = pending.mapUniqueId == map.uniqueID
                    ? DressingAnchorService.FindAnchorById(map, pending.anchorThingId)
                    : null;
                IntVec3? sessionOrigin = null;
                if (pending.mapUniqueId == map.uniqueID && pending.hasOrigin)
                {
                    IntVec3 origin = new IntVec3(pending.originX, 0,
                        pending.originZ);
                    if (origin.IsValid)
                    {
                        sessionOrigin = origin;
                    }
                }
                List<Job> jobs = BuildDressJobs(pawn, entry, catalog, sets,
                    activeWorkOverride: null,
                    searchRadiusOverride: null,
                    wholeMap: AbysmalOrderedWorkMod.Settings?.equipmentIdleWholeMap == true,
                    storeReplaced: false,
                    out plan,
                    anchorOverride: sessionAnchor,
                    originOverride: sessionOrigin);
                WorkTypeDef? endedWorkType = DefDatabase<WorkTypeDef>
                    .GetNamedSilentFail(pending.workTypeDefName);
                HashSet<string> workOnlyDefs = InventoryCleanupService
                    .ResolveConfiguredSetDefs(pending.workTypeDefName, sets);
                HashSet<string> nextRequired = NextWorkTypeRequiredDefs(pawn, sets);
                jobs.AddRange(InventoryCleanupService.BuildJobs(pawn, plan, sets,
                    endedWorkType, ignoreBusy: true, dressJobs: jobs,
                    trimExcess: true,
                    extraWorkOnlyDefs: workOnlyDefs,
                    extraRequiredDefs: nextRequired,
                    ignoreThrottle: true,
                    allowEmptyPlan: true,
                    maxItems: int.MaxValue,
                    releaseDestination: sessionAnchor != null
                        ? (IntVec3?)sessionAnchor.Position : null));
                if (jobs.Count > 0)
                {
                    EquipmentDressTracker.Register(pawn, jobs, manual: false);
                    EquipmentJobScheduler.EnqueueAutonomous(pawn, jobs);
                }
                else
                {
                    EquipmentDressTracker.RememberNoOpPlan(pawn, null, now,
                        EquipmentCycleRules.NoOpBackoffTicks);
                }
                ClearPendingWorkRestore(entry);
                PickUpAndHaulCompat.TryQueueUnload(pawn);
                string restoreDetails = " pawn=" + pawn.LabelShort
                    + " workType=" + pending.workTypeDefName
                    + " session=" + pending.sessionId
                    + " jobs=" + jobs.Count
                    + " selections=" + plan.Selections.Count
                    + " inventory=" + plan.InventoryEntries.Count
                    + " now=" + now;
                if (PendingWorkRestoreRules.ShouldLogRestoreSummary(jobs.Count))
                {
                    EquipmentDiagnostics.Summary("[AbysmalOrderedWork][PostWork] restore"
                        + restoreDetails);
                }
                else
                {
                    EquipmentDiagnostics.Verbose("[AbysmalOrderedWork][PostWork] cleared"
                        + restoreDetails);
                }
                return jobs.Count > 0
                    ? PostWorkRestoreOutcome.Queued
                    : PostWorkRestoreOutcome.Cleared;
            }
            catch (Exception exception)
            {
                Log.ErrorOnce("[Abysmal Ordered Work] Post-work restore failed: " + exception,
                    817250);
                return PostWorkRestoreOutcome.None;
            }
        }

        internal static HashSet<string> NextWorkTypeRequiredDefs(Pawn pawn,
            List<EquipmentSet> sets, Job? skipJob = null)
        {
            HashSet<string> required = new HashSet<string>(StringComparer.Ordinal);
            if (pawn?.jobs?.jobQueue == null || sets == null)
            {
                return required;
            }
            foreach (QueuedJob queued in pawn.jobs.jobQueue)
            {
                if (skipJob != null && ReferenceEquals(queued?.job, skipJob))
                {
                    continue;
                }
                WorkTypeDef? workType = queued?.job?.workGiverDef?.workType;
                if (workType == null)
                {
                    continue;
                }
                foreach (string defName in InventoryCleanupService
                    .ResolveConfiguredSetDefs(workType.defName, sets))
                {
                    if (!string.IsNullOrWhiteSpace(defName))
                    {
                        required.Add(defName);
                    }
                }
                break;
            }
            return required;
        }

        public static bool EquipApparelNow(Pawn pawn, Apparel apparel)
        {
            if (pawn == null || pawn.jobs == null || apparel == null
                || apparel.Destroyed || apparel.Wearer != null || pawn.Map == null
                || !WearEligibility.CanWear(pawn, apparel, playerForced: true)
                || ForbidUtility.IsForbidden(apparel, pawn))
            {
                return false;
            }

            try
            {
                // A held apparel is reached through the building that owns it;
                // vanilla float menu checks the apparel and resolves its
                // PositionHeld to that container building. IApparelSource
                // buildings use vanilla JobDefOf.Wear directly (the same path
                // vanilla uses for outfit stands), generic ThingOwner
                // containers take-then-wear, and pawn/ground sources use the
                // Abysmal Ordered Work wear driver.
                EquipmentItemSource source = EquipmentStockService.ClassifySource(
                    apparel, out Thing? container);
                bool fromInventory = source == EquipmentItemSource.Inventory;
                if (container != null)
                {
                    if (!EquipmentStockService.CanUseStoredContainer(pawn,
                            container, requireRemovalEnabled: false,
                            requireReserve: false))
                    {
                        return false;
                    }
                }
                else if (!fromInventory
                    && (!apparel.Spawned || apparel.Map != pawn.Map
                        || !pawn.CanReach(apparel, PathEndMode.ClosestTouch,
                            Danger.Deadly)))
                {
                    return false;
                }

                EquipmentJobScheduler.StopCurrentWork(pawn);
                List<Job> jobs = EquipmentJobFactory.WearJobsForSource(apparel,
                    source, container, store: true);
                if (jobs.Count == 0)
                {
                    return false;
                }
                foreach (Job job in jobs)
                {
                    job.playerForced = true;
                }
                EquipmentDressTracker.Register(pawn, jobs);
                if (jobs.Count == 1)
                {
                    EquipmentJobScheduler.StartOrQueue(pawn, jobs[0], false);
                }
                else
                {
                    pawn.jobs.StartJob(jobs[0], JobCondition.InterruptForced);
                    for (int i = 1; i < jobs.Count; i++)
                    {
                        pawn.jobs.jobQueue.EnqueueLast(jobs[i], JobTag.Misc);
                    }
                }
                return true;
            }
            catch (Exception exception)
            {
                Log.ErrorOnce("[Abysmal Ordered Work] Direct apparel equip failed: " + exception, 817239);
                return false;
            }
        }
        public static bool EquipPrimaryNow(Pawn pawn, ThingWithComps equipment, bool queue = false,
            bool lockAfterEquip = false)
        {
            if (pawn == null || pawn.jobs == null || pawn.equipment == null || equipment == null
                || equipment.Destroyed || pawn.Map == null
                || equipment.def.equipmentType != EquipmentType.Primary
                || ForbidUtility.IsForbidden(equipment, pawn))
            {
                return false;
            }
            EquipmentItemSource source = EquipmentStockService.ClassifySource(
                equipment, out Thing? container);
            if (container != null)
            {
                if (!EquipmentStockService.CanUseStoredContainer(pawn, container,
                        requireRemovalEnabled: false, requireReserve: false))
                {
                    return false;
                }
                // Vanilla JobDriver_Equip reserves Building_OutfitStand and
                // removes the held weapon itself, so the stand uses the single
                // vanilla Equip job below. Every other ThingOwner building
                // (including generic IApparelSource buildings) is emptied first
                // and then equipped from inventory.
                if (EquipmentContainerRules.NeedsTakeStepBeforeEquip(source))
                {
                    return EquipPrimaryFromContainer(pawn, equipment, container, queue,
                        lockAfterEquip);
                }
            }
            else if (source == EquipmentItemSource.Inventory
                || !equipment.Spawned || equipment.Map != pawn.Map
                || !pawn.CanReach(equipment, PathEndMode.ClosestTouch, Danger.Deadly))
            {
                return false;
            }

            try
            {
                if (!queue)
                {
                    EquipmentJobScheduler.StopCurrentWork(pawn);
                }
                Job job = EquipmentJobFactory.Equip(equipment, false);
                EquipmentDressTracker.Register(pawn, new[] { job });
                EquipmentJobScheduler.StartOrQueue(pawn, job, queue);
                if (lockAfterEquip)
                {
                    PrimaryEquipmentPolicy.TryLockManualEquip(pawn, equipment);
                }
                return true;
            }
            catch (Exception exception)
            {
                Log.ErrorOnce("[Abysmal Ordered Work] Direct equipment equip failed: " + exception, 817240);
                return false;
            }
        }
        private static bool EquipPrimaryFromContainer(Pawn pawn, ThingWithComps equipment,
            Thing container, bool queue, bool lockAfterEquip)
        {
            if (container == null || !container.Spawned
                || container is not IThingHolder holder
                || holder.GetDirectlyHeldThings()?.Contains(equipment) != true)
            {
                return false;
            }
            try
            {
                if (!queue)
                {
                    EquipmentJobScheduler.StopCurrentWork(pawn);
                }
                Job take = EquipmentJobFactory.TakeFromContainer(equipment, container,
                    equipment.stackCount);
                Job equip = EquipmentJobFactory.Equip(equipment, true);
                equip.playerForced = lockAfterEquip;
                EquipmentDressTracker.Register(pawn, new[] { take, equip });
                if (queue)
                {
                    pawn.jobs.jobQueue.EnqueueLast(take, JobTag.Misc);
                    pawn.jobs.jobQueue.EnqueueLast(equip, JobTag.Misc);
                }
                else
                {
                    pawn.jobs.StartJob(take, JobCondition.InterruptForced);
                    pawn.jobs.jobQueue.EnqueueLast(equip, JobTag.Misc);
                }
                return true;
            }
            catch (Exception exception)
            {
                Log.ErrorOnce("[Abysmal Ordered Work] Stored primary equip failed: " + exception,
                    817241);
                return false;
            }
        }
        public static bool EquipFromInventory(Pawn pawn, ThingWithComps weapon, bool queue = false,
            bool lockAfterEquip = false)
        {
            if (pawn?.inventory?.innerContainer == null || pawn.equipment == null || weapon == null
                || weapon.Destroyed || weapon.def.equipmentType != EquipmentType.Primary
                || !pawn.inventory.innerContainer.Contains(weapon)
                || !EquipmentStockService.CanEquipByBiocode(pawn, weapon))
            {
                return false;
            }
            try
            {
                if (!queue)
                {
                    EquipmentJobScheduler.StopCurrentWork(pawn);
                }
                Job job = EquipmentJobFactory.Equip(weapon, true);
                job.playerForced = lockAfterEquip;
                EquipmentDressTracker.Register(pawn, new[] { job });
                EquipmentJobScheduler.StartOrQueue(pawn, job, queue);
                return true;
            }
            catch (Exception exception)
            {
                Log.ErrorOnce("[Abysmal Ordered Work] Equip from inventory failed: " + exception, 817242);
                return false;
            }
        }
    }
}