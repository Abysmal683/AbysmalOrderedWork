using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using OrderedWork.Core;
using OrderedWork.Config;
using OrderedWork.Data;
using RimWorld;
using Verse;
using Verse.AI;

namespace OrderedWork.Services
{
    internal static class EquipmentPreWorkService
    {
        private sealed class PreWorkState
        {
            public int DressBackoffUntil;
            public int PlanWindowStart = int.MinValue;
            public int PlanCount;
            public OrderedWorkLogThrottle BeginLog = new OrderedWorkLogThrottle();
            public OrderedWorkLogThrottle AllowedLog = new OrderedWorkLogThrottle();
            public OrderedWorkLogThrottle NoJobsLog = new OrderedWorkLogThrottle();
            public OrderedWorkLogThrottle QueuedSummary = new OrderedWorkLogThrottle();
        }

        // A dress job that ends without completing (reservation failure,
        // incompletable) must not be rebuilt on the very next tick, and a
        // pawn cannot rebuild the same plan dozens of times per second.
        private const int DressFailureBackoffTicks = 300;
        private const int PlanBudgetWindowTicks = 60;
        private const int MaxPlanBuildsPerWindow = 3;
        private const int PreWorkDiagnosticThrottleTicks = 600;

        private static readonly ConditionalWeakTable<Pawn, PreWorkState> states =
            new ConditionalWeakTable<Pawn, PreWorkState>();

        internal static void NoteWorkEnded(Pawn? pawn, Job? job, JobCondition condition)
        {
            if (pawn == null || job?.workGiverDef?.workType == null
                || pawn.Dead || pawn.Destroyed || !pawn.Spawned || pawn.Map == null
                || OrderedWorkMod.Settings == null
                || !OrderedWorkMod.Settings.equipmentEnabled
                || !pawn.IsColonistPlayerControlled)
            {
                return;
            }
            WorkTypeDef workType = job.workGiverDef.workType;
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            if (component == null)
            {
                return;
            }
            PawnWorkOrder? entry = component.GetEntry(pawn);
            if (!HasEquipmentAssignment(entry, workType))
            {
                return;
            }
            entry ??= component.GetOrCreateEntry(pawn);
            if (entry == null)
            {
                return;
            }
            int now = Find.TickManager?.TicksGame ?? 0;
            IntVec3 workDestination = pawn.Position;
            Thing? anchor = null;
            try
            {
                workDestination = EquipmentSearchOrigin.WorkCenterFor(pawn, job);
            }
            catch (Exception exception)
            {
                LogPostWorkResolutionFailure(pawn, workType, "destination", exception);
            }
            try
            {
                anchor = DressingAnchorService.FindNearestAnchor(pawn, workType,
                    workDestination);
            }
            catch (Exception exception)
            {
                LogPostWorkResolutionFailure(pawn, workType, "anchor", exception);
            }
            PendingWorkRestore pending = new PendingWorkRestore
            {
                workTypeDefName = workType.defName,
                mapUniqueId = pawn.Map.uniqueID,
                sessionId = Guid.NewGuid().ToString("N"),
                anchorThingId = anchor?.thingIDNumber ?? 0,
                hasOrigin = pawn.Position.IsValid,
                originX = pawn.Position.x,
                originZ = pawn.Position.z,
                recordedTick = now,
                graceUntilTick = PendingWorkRestoreRules.GraceUntil(now)
            };
            pending.Normalize();
            entry.pendingWorkRestore = pending;
            entry.orderVersion++;
            EquipmentDiagnostics.Verbose("[OrderedWork][PostWork] record pawn="
                + pawn.LabelShort + " workType=" + workType.defName
                + " map=" + pending.mapUniqueId + " session=" + pending.sessionId
                + " anchor=" + pending.anchorThingId
                + " graceUntil=" + pending.graceUntilTick
                + " condition=" + condition);
        }

        private static void LogPostWorkResolutionFailure(Pawn pawn,
            WorkTypeDef workType, string stage, Exception exception)
        {
            EquipmentDiagnostics.Verbose("[OrderedWork][PostWork] " + stage
                + " resolution failed pawn=" + pawn.LabelShort
                + " workType=" + workType.defName
                + " error=" + exception.GetType().Name + ": "
                + exception.Message);
        }

        private static bool HasEquipmentAssignment(PawnWorkOrder? entry,
            WorkTypeDef workType)
        {
            if (entry != null
                && ((entry.mandatoryEquipmentSetIds?.Count ?? 0) > 0
                    || (entry.emergencyEquipmentSetIds?.Count ?? 0) > 0
                    || (entry.principalEquipmentSetIds?.Count ?? 0) > 0
                    || (entry.inventoryGroups?.Count ?? 0) > 0
                    || (entry.equipmentOverrides?.Count ?? 0) > 0))
            {
                return true;
            }
            if (workType == null)
            {
                return false;
            }
            WorkConfigProfile? profile = WorkConfigStore.LoadCachedActive().Profile;
            return profile != null
                && profile.WorkTypes.TryGetValue(workType.defName, out WorkTypeConfig? config)
                && config != null
                && !string.IsNullOrWhiteSpace(config.EquipmentSetId);
        }

        private static PendingWorkRestore? CancelPendingRestoreOnWork(Pawn? pawn,
            WorkTypeDef? workType)
        {
            if (pawn == null || workType == null)
            {
                return null;
            }
            PawnWorkOrder? entry = OrderedWorkGameComponent.GetOrCreate()?.GetEntry(pawn);
            PendingWorkRestore? pending = entry?.pendingWorkRestore;
            if (entry == null || pending == null || !pending.IsPending)
            {
                return null;
            }
            PendingWorkRestoreWorkDecision decision = PendingWorkRestoreRules
                .ResolveWorkStart(pending.workTypeDefName, workType.defName);
            if (decision == PendingWorkRestoreWorkDecision.Restore)
            {
                return null;
            }
            string previousWork = pending.workTypeDefName;
            string previousSession = pending.sessionId;
            entry.pendingWorkRestore = new PendingWorkRestore();
            entry.orderVersion++;
            EquipmentDiagnostics.Verbose("[OrderedWork][PostWork] cancel pawn="
                + pawn.LabelShort + " previous=" + previousWork
                + " next=" + workType.defName + " decision=" + decision
                + " session=" + previousSession);
            return pending;
        }

        public static bool TryPrepare(Pawn? pawn, Job? newJob, bool fromQueue)
        {
            PendingWorkRestore? previousPending = null;
            PreWorkState? earlyState = pawn != null
                ? states.GetOrCreateValue(pawn) : null;
            if (pawn != null && newJob?.workGiverDef != null)
            {
                PreWorkState logState = earlyState ?? states.GetOrCreateValue(pawn);
                string beginKey = (newJob.workGiverDef.workType?.defName ?? "-")
                    + "|" + newJob.workGiverDef.defName
                    + "|" + newJob.def.defName
                    + "|" + newJob.playerForced
                    + "|" + newJob.workGiverDef.emergency
                    + "|" + fromQueue;
                LogPreWorkVerbose(logState.BeginLog, beginKey,
                    "[OrderedWork][PreWork] begin pawn=" + pawn.LabelShort
                    + " work=" + newJob.workGiverDef.defName
                    + " job=" + newJob.def.defName
                    + " forced=" + newJob.playerForced
                    + " emergency=" + newJob.workGiverDef.emergency
                    + " fromQueue=" + fromQueue);
                if (newJob.workGiverDef.workType != null
                    && OrderedWorkMod.Settings != null
                    && OrderedWorkMod.Settings.equipmentEnabled
                    && pawn.IsColonistPlayerControlled)
                {
                    previousPending = CancelPendingRestoreOnWork(pawn,
                        newJob.workGiverDef.workType);
                }
            }
            if (pawn == null || newJob?.def == null || newJob.workGiverDef == null
                || OrderedWorkMod.Settings == null || !OrderedWorkMod.Settings.equipmentEnabled
                || !pawn.IsColonistPlayerControlled || pawn.Downed || pawn.Drafted || pawn.InMentalState
                || pawn.jobs?.jobQueue == null || pawn.jobs.jobQueue.AnyPlayerForced)
            {
                return false;
            }

            if (!EquipmentPreWorkRules.ShouldPrepare(
                newJob.workGiverDef.defName,
                newJob.def.defName,
                newJob.playerForced,
                fromQueue,
                newJob.workGiverDef.emergency))
            {
                EquipmentDiagnostics.Verbose("[OrderedWork][PreWork] skip pawn=" + pawn.LabelShort
                    + " work=" + newJob.workGiverDef.defName
                    + " job=" + newJob.def.defName
                    + " forced=" + newJob.playerForced);
                return false;
            }

            int now = Find.TickManager?.TicksGame ?? 0;
            PreWorkState state = earlyState ?? states.GetOrCreateValue(pawn);
            string? workTypeName = newJob.workGiverDef.workType?.defName;
            string allowedKey = (newJob.workGiverDef.workType?.defName ?? "-")
                + "|" + newJob.workGiverDef.defName;
            LogPreWorkVerbose(state.AllowedLog, allowedKey,
                "[OrderedWork][PreWork] allowed pawn=" + pawn.LabelShort
                + " work=" + newJob.workGiverDef.defName
                + " workType=" + (newJob.workGiverDef.workType?.defName ?? "-"));
            if (now < state.DressBackoffUntil)
            {
                EquipmentDiagnostics.Verbose("[OrderedWork][PreWork] skip pawn=" + pawn.LabelShort
                    + " work=" + newJob.workGiverDef.defName
                    + " dress backoff=" + (state.DressBackoffUntil - now));
                return false;
            }

            // One plan per cycle: pending equipment jobs from any source own
            // the pawn; the work job waits behind them instead of starting a
            // second plan. StartJob(fromQueue) may still leave its copy queued.
            if (EquipmentDressTracker.HasPendingPlan(pawn))
            {
                pawn.jobs.jobQueue.RemoveAll(pawn, job => ReferenceEquals(job, newJob));
                pawn.jobs.jobQueue.EnqueueLast(newJob, null);
                EquipmentDiagnostics.Verbose("[OrderedWork][PreWork] wait pawn=" + pawn.LabelShort
                    + " work=" + newJob.workGiverDef.defName
                    + " equipment plan pending");
                return true;
            }

            // The work job planned for by the previous attempt starts from the
            // queue after its equipment jobs: it is already dressed for the
            // cycle and must not plan twice.
            if (EquipmentDressTracker.ConsumeCoveredWorkJob(pawn, newJob))
            {
                EquipmentDiagnostics.Verbose("[OrderedWork][PreWork] covered pawn=" + pawn.LabelShort
                    + " work=" + newJob.workGiverDef.defName
                    + " workType=" + (workTypeName ?? "-"));
                return false;
            }

            EquipmentCycleDecision cycle = EquipmentDressTracker.DecidePlanCycle(
                pawn, workTypeName, now, manualAction: false, out string signature);
            if (cycle == EquipmentCycleDecision.SkipNoOp)
            {
                LogPreWorkVerbose(state.NoJobsLog, NoJobsKey(newJob, signature),
                    "[OrderedWork][PreWork] noop pawn=" + pawn.LabelShort
                    + " work=" + newJob.workGiverDef.defName
                    + " workType=" + (workTypeName ?? "-")
                    + " signature=" + signature);
                return false;
            }

            if (!TryConsumePlanBudget(state, now))
            {
                EquipmentDiagnostics.Verbose("[OrderedWork][PreWork] skip pawn=" + pawn.LabelShort
                    + " work=" + newJob.workGiverDef.defName
                    + " plan budget reached");
                return false;
            }

            bool cleanupAttempted = false;
            try
            {
                PawnWorkOrder? entry = OrderedWorkGameComponent.GetOrCreate()?.GetEntry(pawn);
                if (entry == null)
                {
                    return false;
                }

                EquipmentCatalogSnapshot catalog = EquipmentCatalogBuilder.Build(pawn);
                List<EquipmentSet> sets = EquipmentSetStore.LoadCached();
                Thing? sessionAnchor = null;
                IntVec3? sessionOrigin = null;
                if (previousPending != null && pawn.Map != null
                    && previousPending.mapUniqueId == pawn.Map.uniqueID)
                {
                    sessionAnchor = DressingAnchorService.FindAnchorById(pawn.Map,
                        previousPending.anchorThingId);
                    if (previousPending.hasOrigin)
                    {
                        IntVec3 origin = new IntVec3(previousPending.originX, 0,
                            previousPending.originZ);
                        if (origin.IsValid)
                        {
                            sessionOrigin = origin;
                        }
                    }
                }
                EquipmentPlan plan;
                List<Job> jobs = EquipmentExecutionService.BuildDressJobs(
                    pawn,
                    entry,
                    catalog,
                    sets,
                    newJob.workGiverDef.workType,
                    null,
                    false,
                    storeReplaced: false,
                    out plan,
                    sourceJob: newJob,
                    anchorOverride: sessionAnchor,
                    originOverride: sessionOrigin);
                WorkTypeDef? workType = newJob.workGiverDef.workType;
                HashSet<string> nextRequired = EquipmentExecutionService
                    .NextWorkTypeRequiredDefs(pawn, sets, newJob);
                bool transitioning = previousPending != null
                    && PendingWorkRestoreRules.IsDifferentWorkSession(
                        previousPending.workTypeDefName, workType?.defName,
                        previousPending.mapUniqueId,
                        pawn.Map?.uniqueID ?? -1);
                List<string> carriedDefs = pawn.inventory?.innerContainer == null
                    ? new List<string>()
                    : pawn.inventory.innerContainer
                        .Where(thing => thing?.def != null)
                        .Select(thing => thing.def.defName)
                        .ToList();
                bool hasSurplus = InventoryCleanupRules.HasSurplus(plan,
                    carriedDefs, nextRequired);
                bool shouldRelease = EquipmentPreWorkRules
                    .NeedsInventoryReleaseBeforeWork(transitioning, hasSurplus);
                if (jobs.Count == 0 && !shouldRelease)
                {
                    EquipmentDressTracker.RememberNoOpPlan(pawn, workTypeName, now,
                        EquipmentCycleRules.NoOpBackoffTicks);
                    LogNoDressJobs(state, pawn, newJob, workType, plan, signature);
                    return false;
                }

                // Remove the stale queued copy before reserving: its cleanup
                // releases any reservation the job used to hold.
                pawn.jobs.jobQueue.RemoveAll(pawn,
                    job => ReferenceEquals(job, newJob));
                if (!TryReserveWorkTargets(pawn, newJob, out List<LocalTargetInfo> reserved))
                {
                    EquipmentDiagnostics.Verbose("[OrderedWork][PreWork] skip pawn="
                        + pawn.LabelShort + " work=" + newJob.workGiverDef.defName
                        + " target already reserved");
                    return false;
                }
                if (shouldRelease)
                {
                    cleanupAttempted = true;
                    jobs.AddRange(InventoryCleanupService.BuildJobs(pawn, plan,
                        sets, workType, ignoreBusy: true, dressJobs: jobs,
                        trimExcess: true, extraRequiredDefs: nextRequired,
                        releaseDestination: EquipmentSearchOrigin.WorkCenterFor(
                            pawn, newJob)));
                }
                if (jobs.Count == 0)
                {
                    ReleaseWorkTargets(pawn, newJob, reserved);
                    if (cleanupAttempted)
                    {
                        PickUpAndHaulCompat.TryQueueUnload(pawn);
                    }
                    EquipmentDressTracker.RememberNoOpPlan(pawn, workTypeName, now,
                        EquipmentCycleRules.NoOpBackoffTicks);
                    LogNoDressJobs(state, pawn, newJob, workType, plan, signature);
                    return false;
                }

                EquipmentDressTracker.Register(pawn, jobs, manual: false);
                if (fromQueue)
                {
                    pawn.jobs.jobQueue.EnqueueFirst(newJob, null);
                }
                else
                {
                    pawn.jobs.jobQueue.EnqueueLast(newJob, null);
                }
                for (int index = jobs.Count - 1; index >= 0; index--)
                {
                    pawn.jobs.jobQueue.EnqueueFirst(jobs[index], JobTag.Misc);
                }
                // The queued work job is covered by this plan cycle: when it
                // starts from the queue it must not build a second plan.
                EquipmentDressTracker.NoteCoveredWorkJob(pawn, newJob);
                if (cleanupAttempted)
                {
                    PickUpAndHaulCompat.TryQueueUnload(pawn);
                }

                string jobDefs = string.Join(",", jobs.Select(value => value.def.defName));
                EquipmentDiagnostics.Verbose("[OrderedWork][Autonomy] trigger=work-type "
                    + newJob.workGiverDef.defName + " pawn=" + pawn.LabelShort
                    + " radius=" + (OrderedWorkMod.Settings?.equipmentSearchRadius ?? -1)
                    + " wholeMap=false jobs=" + jobs.Count
                    + " queued=" + pawn.jobs.jobQueue.Count
                    + " defs=" + jobDefs);
                string queuedKey = (newJob.workGiverDef.workType?.defName ?? "-")
                    + "|" + newJob.workGiverDef.defName
                    + "|" + jobs.Count + "|" + jobDefs;
                LogPreWorkSummary(state.QueuedSummary, queuedKey,
                    "[OrderedWork][PreWork] queued pawn=" + pawn.LabelShort
                    + " work=" + newJob.workGiverDef.defName
                    + " workType=" + (newJob.workGiverDef.workType?.defName ?? "-")
                    + " jobs=" + jobs.Count
                    + " queued=" + pawn.jobs.jobQueue.Count
                    + " defs=" + jobDefs);
                return true;
            }
            catch (Exception exception)
            {
                state.DressBackoffUntil = now + DressFailureBackoffTicks;
                EquipmentJobScheduler.CancelQueued(pawn);
                pawn.Map?.reservationManager?.ReleaseClaimedBy(pawn, newJob);
                pawn.jobs?.jobQueue?.RemoveAll(pawn, job => ReferenceEquals(job, newJob));
                if (cleanupAttempted)
                {
                    PickUpAndHaulCompat.TryQueueUnload(pawn);
                }
                Log.ErrorOnce("[Ordered Work] Pre-work dressing failed: " + exception, 817239);
                return false;
            }
        }

        private static void LogNoDressJobs(PreWorkState state, Pawn pawn,
            Job newJob, WorkTypeDef? workType, EquipmentPlan plan, string signature)
        {
            string key = NoJobsKey(newJob, signature);
            LogPreWorkVerbose(state.NoJobsLog, key,
                "[OrderedWork][PreWork] no jobs pawn="
                + pawn.LabelShort + " work=" + newJob.workGiverDef.defName
                + " workType=" + (workType?.defName ?? "-")
                + " selections=" + plan.Selections.Count
                + " defs=" + string.Join(",", plan.Selections.Select(value => value.DefName))
                + " inventory=" + string.Join(",", plan.InventoryEntries.Select(value =>
                    value.DefName + ":" + value.Missing + "/" + value.Target)));
        }

        private static string NoJobsKey(Job newJob, string signature)
        {
            return signature + "|" + newJob.workGiverDef.defName;
        }

        private static void LogPreWorkVerbose(OrderedWorkLogThrottle throttle,
            string key, string message)
        {
            if (!EquipmentDiagnostics.VerboseEnabled)
            {
                return;
            }
            int now = Find.TickManager?.TicksGame ?? 0;
            if (throttle.Allow(key, now, PreWorkDiagnosticThrottleTicks))
            {
                EquipmentDiagnostics.Verbose(message);
            }
        }

        private static void LogPreWorkSummary(OrderedWorkLogThrottle throttle,
            string key, string message)
        {
            if (!EquipmentDiagnostics.SummaryEnabled)
            {
                return;
            }
            int now = Find.TickManager?.TicksGame ?? 0;
            if (throttle.Allow(key, now, PreWorkDiagnosticThrottleTicks))
            {
                EquipmentDiagnostics.Summary(message);
            }
        }

        internal static void NoteDressFailed(Pawn? pawn, Job? job, JobCondition condition)
        {
            if (pawn == null || job == null)
            {
                return;
            }
            PreWorkState state = states.GetOrCreateValue(pawn);
            int now = Find.TickManager?.TicksGame ?? 0;
            state.DressBackoffUntil = now + DressFailureBackoffTicks;
            EquipmentDiagnostics.Summary("[OrderedWork][PreWork] dress failed pawn="
                + pawn.LabelShort + " job=" + (job.def?.defName ?? "?")
                + " condition=" + condition
                + " backoff=" + DressFailureBackoffTicks);
        }

        private static bool TryConsumePlanBudget(PreWorkState state, int now)
        {
            if (state.PlanWindowStart == int.MinValue
                || now - state.PlanWindowStart >= PlanBudgetWindowTicks)
            {
                state.PlanWindowStart = now;
                state.PlanCount = 0;
            }
            if (state.PlanCount >= MaxPlanBuildsPerWindow)
            {
                return false;
            }
            state.PlanCount++;
            return true;
        }

        private static bool TryReserveWorkTargets(Pawn? pawn, Job? job,
            out List<LocalTargetInfo> reserved)
        {
            reserved = new List<LocalTargetInfo>();
            if (pawn?.Map?.reservationManager == null || job == null)
            {
                return false;
            }
            try
            {
                foreach (LocalTargetInfo target in WorkTargets(job))
                {
                    if (!target.HasThing || target.Thing == null
                        || reserved.Any(value => value.Thing == target.Thing))
                    {
                        continue;
                    }
                    if (!pawn.Reserve(target, job, 1, -1, null, false))
                    {
                        ReleaseWorkTargets(pawn, job, reserved);
                        reserved.Clear();
                        return false;
                    }
                    reserved.Add(target);
                }
                return true;
            }
            catch
            {
                ReleaseWorkTargets(pawn, job, reserved);
                reserved.Clear();
                return false;
            }
        }

        // Vanilla Release logs an error for targets this pawn/job never
        // reserved, so only the targets captured during reservation may be
        // released here, each one exactly once.
        private static void ReleaseWorkTargets(Pawn? pawn, Job? job,
            List<LocalTargetInfo> reserved)
        {
            if (pawn?.Map?.reservationManager == null || job == null)
            {
                return;
            }
            foreach (LocalTargetInfo target in reserved)
            {
                if (target.HasThing && target.Thing != null)
                {
                    pawn.Map.reservationManager.Release(target, pawn, job);
                }
            }
        }

        private static IEnumerable<LocalTargetInfo> WorkTargets(Job? job)
        {
            if (job == null)
            {
                yield break;
            }
            yield return job.targetA;
            yield return job.targetB;
        }
    }
}
