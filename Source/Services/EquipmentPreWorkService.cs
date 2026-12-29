using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Config;
using AbysmalOrderedWork.Data;
using RimWorld;
using Verse;
using Verse.AI;

namespace AbysmalOrderedWork.Services
{
    internal static class EquipmentPreWorkService
    {
        private sealed class PreWorkState
        {
            public int DressBackoffUntil;
            public int PlanWindowStart = int.MinValue;
            public int PlanCount;
            public AbysmalOrderedWorkLogThrottle BeginLog = new AbysmalOrderedWorkLogThrottle();
            public AbysmalOrderedWorkLogThrottle AllowedLog = new AbysmalOrderedWorkLogThrottle();
            public AbysmalOrderedWorkLogThrottle NoJobsLog = new AbysmalOrderedWorkLogThrottle();
            public AbysmalOrderedWorkLogThrottle QueuedSummary = new AbysmalOrderedWorkLogThrottle();
            public AbysmalOrderedWorkLogThrottle HuntSummaryLog = new AbysmalOrderedWorkLogThrottle();
            public AbysmalOrderedWorkLogThrottle HuntVerboseLog = new AbysmalOrderedWorkLogThrottle();
            public string HuntBackoffSignature = "";
            public int HuntBackoffUntil;
            public string HuntNegativeSignature = "";
            public int HuntNegativeTick = -1;
        }

        private enum HuntingHandleResult
        {
            ContinueNormal = 0,
            AllowStart = 1,
            BlockStart = 2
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
                || AbysmalOrderedWorkMod.Settings == null
                || !AbysmalOrderedWorkMod.Settings.equipmentEnabled
                || !pawn.IsColonistPlayerControlled)
            {
                return;
            }
            WorkTypeDef workType = job.workGiverDef.workType;
            AbysmalOrderedWorkGameComponent? component = AbysmalOrderedWorkGameComponent.GetOrCreate();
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
            EquipmentDiagnostics.Verbose("[AbysmalOrderedWork][PostWork] record pawn="
                + pawn.LabelShort + " workType=" + workType.defName
                + " map=" + pending.mapUniqueId + " session=" + pending.sessionId
                + " anchor=" + pending.anchorThingId
                + " graceUntil=" + pending.graceUntilTick
                + " condition=" + condition);
        }

        private static void LogPostWorkResolutionFailure(Pawn pawn,
            WorkTypeDef workType, string stage, Exception exception)
        {
            EquipmentDiagnostics.Verbose("[AbysmalOrderedWork][PostWork] " + stage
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
            return !string.IsNullOrWhiteSpace(
                EquipmentSetStore.ResolveWorkTypeSetId(workType.defName));
        }

        private static PendingWorkRestore? CancelPendingRestoreOnWork(Pawn? pawn,
            WorkTypeDef? workType)
        {
            if (pawn == null || workType == null)
            {
                return null;
            }
            PawnWorkOrder? entry = AbysmalOrderedWorkGameComponent.GetOrCreate()?.GetEntry(pawn);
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
            EquipmentDiagnostics.Verbose("[AbysmalOrderedWork][PostWork] cancel pawn="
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
                    "[AbysmalOrderedWork][PreWork] begin pawn=" + pawn.LabelShort
                    + " work=" + newJob.workGiverDef.defName
                    + " job=" + newJob.def.defName
                    + " forced=" + newJob.playerForced
                    + " emergency=" + newJob.workGiverDef.emergency
                    + " fromQueue=" + fromQueue);
                if (newJob.workGiverDef.workType != null
                    && AbysmalOrderedWorkMod.Settings != null
                    && AbysmalOrderedWorkMod.Settings.equipmentEnabled
                    && pawn.IsColonistPlayerControlled)
                {
                    previousPending = CancelPendingRestoreOnWork(pawn,
                        newJob.workGiverDef.workType);
                }
            }
            if (pawn == null || newJob?.def == null || newJob.workGiverDef == null
                || AbysmalOrderedWorkMod.Settings == null || !AbysmalOrderedWorkMod.Settings.equipmentEnabled
                || !pawn.IsColonistPlayerControlled || pawn.Downed || pawn.Drafted || pawn.InMentalState
                || pawn.jobs?.jobQueue == null || pawn.jobs.jobQueue.AnyPlayerForced)
            {
                return false;
            }

            int now = Find.TickManager?.TicksGame ?? 0;
            PreWorkState state = earlyState ?? states.GetOrCreateValue(pawn);
            string? workTypeName = newJob.workGiverDef.workType?.defName;
            HuntingWeaponMode huntingMode = AbysmalOrderedWorkMod.Settings.huntingWeaponMode;
            if (HuntingStateRules.IsHuntingJob(workTypeName, newJob.def.defName))
            {
                if (huntingMode == HuntingWeaponMode.Vanilla)
                {
                    LogHuntingVerbose(state, "vanilla|" + (workTypeName ?? "-")
                        + "|" + pawn.thingIDNumber, pawn, newJob,
                        "no custom hunting fetch");
                }
                else
                {
                    if (now < state.DressBackoffUntil && !newJob.playerForced)
                    {
                        if (huntingMode == HuntingWeaponMode.SearchRanged)
                        {
                            state.HuntBackoffSignature = HuntingAttemptSignature(
                                pawn, huntingMode);
                            state.HuntBackoffUntil = state.DressBackoffUntil;
                            RemoveQueuedCopy(pawn, newJob);
                            LogHuntingVerbose(state,
                                "dress-backoff|" + state.HuntBackoffSignature,
                                pawn, newJob,
                                "dress backoff=" + (state.DressBackoffUntil - now));
                            return true;
                        }
                        EquipmentDiagnostics.Verbose("[AbysmalOrderedWork][PreWork] skip pawn="
                            + pawn.LabelShort + " work=" + newJob.workGiverDef.defName
                            + " dress backoff=" + (state.DressBackoffUntil - now));
                        return false;
                    }
                    if (EquipmentDressTracker.HasPendingPlan(pawn))
                    {
                        pawn.jobs.jobQueue.RemoveAll(pawn,
                            job => ReferenceEquals(job, newJob));
                        pawn.jobs.jobQueue.EnqueueLast(newJob, null);
                        EquipmentDiagnostics.Verbose("[AbysmalOrderedWork][PreWork] wait pawn="
                            + pawn.LabelShort + " work=" + newJob.workGiverDef.defName
                            + " equipment plan pending");
                        return true;
                    }
                    if (EquipmentDressTracker.ConsumeCoveredWorkJob(pawn, newJob))
                    {
                        EquipmentDiagnostics.Verbose("[AbysmalOrderedWork][PreWork] covered pawn="
                            + pawn.LabelShort + " work=" + newJob.workGiverDef.defName
                            + " workType=" + (workTypeName ?? "-"));
                        return false;
                    }
                    HuntingHandleResult hunting = TryHandleHunting(pawn, newJob,
                        fromQueue, state, now, huntingMode);
                    if (hunting == HuntingHandleResult.BlockStart)
                    {
                        return true;
                    }
                    if (hunting == HuntingHandleResult.AllowStart)
                    {
                        return false;
                    }
                }
            }

            if (!EquipmentPreWorkRules.ShouldPrepare(
                newJob.workGiverDef.defName,
                newJob.def.defName,
                newJob.playerForced,
                fromQueue,
                newJob.workGiverDef.emergency))
            {
                EquipmentDiagnostics.Verbose("[AbysmalOrderedWork][PreWork] skip pawn=" + pawn.LabelShort
                    + " work=" + newJob.workGiverDef.defName
                    + " job=" + newJob.def.defName
                    + " forced=" + newJob.playerForced);
                return false;
            }

            string allowedKey = (newJob.workGiverDef.workType?.defName ?? "-")
                + "|" + newJob.workGiverDef.defName;
            LogPreWorkVerbose(state.AllowedLog, allowedKey,
                "[AbysmalOrderedWork][PreWork] allowed pawn=" + pawn.LabelShort
                + " work=" + newJob.workGiverDef.defName
                + " workType=" + (newJob.workGiverDef.workType?.defName ?? "-"));
            if (now < state.DressBackoffUntil)
            {
                EquipmentDiagnostics.Verbose("[AbysmalOrderedWork][PreWork] skip pawn=" + pawn.LabelShort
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
                EquipmentDiagnostics.Verbose("[AbysmalOrderedWork][PreWork] wait pawn=" + pawn.LabelShort
                    + " work=" + newJob.workGiverDef.defName
                    + " equipment plan pending");
                return true;
            }

            // The work job planned for by the previous attempt starts from the
            // queue after its equipment jobs: it is already dressed for the
            // cycle and must not plan twice.
            if (EquipmentDressTracker.ConsumeCoveredWorkJob(pawn, newJob))
            {
                EquipmentDiagnostics.Verbose("[AbysmalOrderedWork][PreWork] covered pawn=" + pawn.LabelShort
                    + " work=" + newJob.workGiverDef.defName
                    + " workType=" + (workTypeName ?? "-"));
                return false;
            }

            EquipmentCycleDecision cycle = EquipmentDressTracker.DecidePlanCycle(
                pawn, workTypeName, now, manualAction: false, out string signature);
            if (cycle == EquipmentCycleDecision.SkipNoOp)
            {
                LogPreWorkVerbose(state.NoJobsLog, NoJobsKey(newJob, signature),
                    "[AbysmalOrderedWork][PreWork] noop pawn=" + pawn.LabelShort
                    + " work=" + newJob.workGiverDef.defName
                    + " workType=" + (workTypeName ?? "-")
                    + " signature=" + signature);
                return false;
            }

            if (!TryConsumePlanBudget(state, now))
            {
                EquipmentDiagnostics.Verbose("[AbysmalOrderedWork][PreWork] skip pawn=" + pawn.LabelShort
                    + " work=" + newJob.workGiverDef.defName
                    + " plan budget reached");
                return false;
            }

            bool cleanupAttempted = false;
            try
            {
                PawnWorkOrder? entry = AbysmalOrderedWorkGameComponent.GetOrCreate()?.GetEntry(pawn);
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
                    EquipmentDiagnostics.Verbose("[AbysmalOrderedWork][PreWork] skip pawn="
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
                EquipmentDiagnostics.Verbose("[AbysmalOrderedWork][Autonomy] trigger=work-type "
                    + newJob.workGiverDef.defName + " pawn=" + pawn.LabelShort
                    + " radius=" + (AbysmalOrderedWorkMod.Settings?.equipmentSearchRadius ?? -1)
                    + " wholeMap=false jobs=" + jobs.Count
                    + " queued=" + pawn.jobs.jobQueue.Count
                    + " defs=" + jobDefs);
                string queuedKey = (newJob.workGiverDef.workType?.defName ?? "-")
                    + "|" + newJob.workGiverDef.defName
                    + "|" + jobs.Count + "|" + jobDefs;
                LogPreWorkSummary(state.QueuedSummary, queuedKey,
                    "[AbysmalOrderedWork][PreWork] queued pawn=" + pawn.LabelShort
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
                Log.ErrorOnce("[Abysmal Ordered Work] Pre-work dressing failed: " + exception, 817239);
                return false;
            }
        }

        private static void LogNoDressJobs(PreWorkState state, Pawn pawn,
            Job newJob, WorkTypeDef? workType, EquipmentPlan plan, string signature)
        {
            string key = NoJobsKey(newJob, signature);
            LogPreWorkVerbose(state.NoJobsLog, key,
                "[AbysmalOrderedWork][PreWork] no jobs pawn="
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

        private static void LogPreWorkVerbose(AbysmalOrderedWorkLogThrottle throttle,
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

        private static void LogPreWorkSummary(AbysmalOrderedWorkLogThrottle throttle,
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

        internal static bool ShouldAllowHuntingStart(Pawn? pawn, bool forced)
        {
            if (pawn?.Map == null || AbysmalOrderedWorkMod.Settings == null
                || !AbysmalOrderedWorkMod.Settings.equipmentEnabled
                || !pawn.IsColonistPlayerControlled)
            {
                return false;
            }
            HuntingWeaponMode mode = AbysmalOrderedWorkMod.Settings.huntingWeaponMode;
            if (mode == HuntingWeaponMode.Vanilla
                || pawn.WorkTagIsDisabled(WorkTags.Hunting)
                || pawn.Map?.designationManager == null
                || !pawn.Map.designationManager.AnySpawnedDesignationOfDef(
                    DesignationDefOf.Hunt)
                || EquipmentStockService.HasUsableRangedHuntingWeapon(pawn))
            {
                return false;
            }
            if (forced || mode == HuntingWeaponMode.MeleeFallback)
            {
                return true;
            }
            PreWorkState state = states.GetOrCreateValue(pawn);
            int now = Find.TickManager?.TicksGame ?? 0;
            string signature = HuntingAttemptSignature(pawn, mode);
            if (HuntingStateRules.IsBackoffCovered(state.HuntBackoffSignature,
                    signature, now, state.HuntBackoffUntil))
            {
                return false;
            }
            if (!string.IsNullOrEmpty(state.HuntBackoffSignature)
                && !string.Equals(state.HuntBackoffSignature, signature,
                    StringComparison.Ordinal))
            {
                state.HuntBackoffSignature = "";
                state.HuntBackoffUntil = 0;
            }
            return true;
        }

        private static HuntingHandleResult TryHandleHunting(Pawn pawn,
            Job newJob, bool fromQueue, PreWorkState state, int now,
            HuntingWeaponMode mode)
        {
            if (EquipmentStockService.HasUsableRangedHuntingWeapon(pawn))
            {
                return HuntingHandleResult.ContinueNormal;
            }
            string signature = HuntingAttemptSignature(pawn, mode);
            if (!newJob.playerForced && mode == HuntingWeaponMode.SearchRanged
                && HuntingStateRules.IsBackoffCovered(state.HuntBackoffSignature,
                    signature, now, state.HuntBackoffUntil))
            {
                RemoveQueuedCopy(pawn, newJob);
                LogHuntingVerbose(state, "backoff|" + signature, pawn, newJob,
                    "backoff=" + Math.Max(0, state.HuntBackoffUntil - now));
                return HuntingHandleResult.BlockStart;
            }
            if (!string.IsNullOrEmpty(state.HuntBackoffSignature)
                && !string.Equals(state.HuntBackoffSignature, signature,
                    StringComparison.Ordinal))
            {
                state.HuntBackoffSignature = "";
                state.HuntBackoffUntil = 0;
            }
            if (mode == HuntingWeaponMode.MeleeFallback
                && HuntingStateRules.IsNegativeSearchThrottled(
                    state.HuntNegativeSignature, signature,
                    state.HuntNegativeTick, now,
                    HuntingStateRules.NegativeSearchThrottleTicks))
            {
                LogHuntingVerbose(state, "throttle|" + signature, pawn, newJob,
                    "negative search throttled");
                return HuntingHandleResult.AllowStart;
            }
            ThingWithComps? candidate = FindHuntingCandidate(pawn, newJob,
                state, signature, now);
            HuntingDecision decision = HuntingStateRules.Decide(mode, false,
                candidate != null, newJob.playerForced);
            switch (decision)
            {
                case HuntingDecision.EquipRanged:
                    if (candidate != null)
                    {
                        ClearHuntingNegative(state);
                        state.HuntBackoffSignature = "";
                        state.HuntBackoffUntil = 0;
                        QueueHuntingEquipAndHunt(pawn, newJob, candidate,
                            fromQueue, state, signature, mode);
                        return HuntingHandleResult.BlockStart;
                    }
                    return HuntingHandleResult.ContinueNormal;
                case HuntingDecision.CancelHunt:
                    state.HuntBackoffSignature = signature;
                    state.HuntBackoffUntil = HuntingStateRules.BackoffUntil(now,
                        HuntingStateRules.CancelBackoffTicks);
                    RemoveQueuedCopy(pawn, newJob);
                    LogHuntingSummary(state, "cancel|" + signature, pawn,
                        newJob, mode, "def=none backoff="
                        + HuntingStateRules.CancelBackoffTicks
                        + " until=" + state.HuntBackoffUntil);
                    LogHuntingVerbose(state, "cancel-verbose|" + signature,
                        pawn, newJob, "no usable ranged weapon in search area");
                    return HuntingHandleResult.BlockStart;
                case HuntingDecision.AllowForcedHunt:
                    LogHuntingSummary(state, "forced|" + signature, pawn,
                        newJob, mode, "def=none forced allow");
                    return HuntingHandleResult.AllowStart;
                case HuntingDecision.AllowMeleeFallback:
                    state.HuntNegativeSignature = signature;
                    state.HuntNegativeTick = now;
                    LogHuntingSummary(state, "melee|" + signature, pawn,
                        newJob, mode, "def=none melee fallback");
                    LogHuntingVerbose(state, "melee-verbose|" + signature,
                        pawn, newJob, "negative throttle="
                        + HuntingStateRules.NegativeSearchThrottleTicks);
                    return HuntingHandleResult.AllowStart;
                default:
                    return HuntingHandleResult.ContinueNormal;
            }
        }

        private static ThingWithComps? FindHuntingCandidate(Pawn pawn,
            Job newJob, PreWorkState state, string signature, int now)
        {
            PathCostCache pathCosts = new PathCostCache();
            IntVec3 workCenter = EquipmentSearchOrigin.WorkCenterFor(pawn, newJob);
            int count = Math.Max(1,
                AbysmalOrderedWorkMod.Settings?.equipmentAnchorSearchCount ?? 3);
            WorkTypeDef? workType = newJob.workGiverDef?.workType
                ?? DefDatabase<WorkTypeDef>.GetNamedSilentFail("Hunting");
            List<Thing> anchors = workType != null
                ? DressingAnchorService.FindBest(pawn, workType, count, pathCosts,
                    workCenter, false)
                : new List<Thing>();
            EquipmentSearchOrigin? origin = anchors.Count > 0
                ? EquipmentSearchOrigin.FromAnchors(pawn, anchors, null, false,
                    workCenter)
                : EquipmentSearchOrigin.FromJob(pawn, newJob, null, false);
            ThingWithComps? best = EquipmentStockService.FindBestHuntingWeapon(
                pawn, null, false, pathCosts, origin);
            string result = best?.def == null
                ? "none"
                : "def=" + best.def.defName + " range="
                    + HuntingWeaponAdapter.Describe(best.def).EffectiveRange
                        .ToString("0.0");
            LogHuntingVerbose(state, "search|" + signature + "|" + result,
                pawn, newJob, result + " anchors=" + anchors.Count);
            return best;
        }

        private static void QueueHuntingEquipAndHunt(Pawn pawn, Job newJob,
            ThingWithComps candidate, bool fromQueue, PreWorkState state,
            string signature, HuntingWeaponMode mode)
        {
            List<Job> equipJobs = new List<Job>();
            EquipmentJobFactory.AddEquipJobs(equipJobs, candidate,
                autonomous: true);
            RemoveQueuedCopy(pawn, newJob);
            EquipmentDressTracker.Register(pawn, equipJobs, manual: false);
            if (fromQueue)
            {
                pawn.jobs.jobQueue.EnqueueFirst(newJob, null);
            }
            else
            {
                pawn.jobs.jobQueue.EnqueueLast(newJob, null);
            }
            for (int index = equipJobs.Count - 1; index >= 0; index--)
            {
                pawn.jobs.jobQueue.EnqueueFirst(equipJobs[index], JobTag.Misc);
            }
            EquipmentDressTracker.NoteCoveredWorkJob(pawn, newJob);
            string range = HuntingWeaponAdapter.Describe(candidate.def)
                .EffectiveRange.ToString("0.0");
            LogHuntingSummary(state,
                "equip|" + signature + "|" + candidate.def.defName, pawn,
                newJob, mode, "def=" + candidate.def.defName + " range="
                + range + " jobs=" + equipJobs.Count);
            LogHuntingVerbose(state,
                "equip-verbose|" + signature + "|" + candidate.def.defName,
                pawn, newJob, "queued equip+hunt jobs=" + equipJobs.Count);
        }

        private static void RemoveQueuedCopy(Pawn pawn, Job newJob)
        {
            pawn.jobs?.jobQueue?.RemoveAll(pawn,
                job => ReferenceEquals(job, newJob));
        }

        private static void ClearHuntingNegative(PreWorkState state)
        {
            state.HuntNegativeSignature = "";
            state.HuntNegativeTick = -1;
        }

        private static string HuntingAttemptSignature(Pawn pawn,
            HuntingWeaponMode mode)
        {
            List<string> huntTokens = new List<string>();
            DesignationManager? manager = pawn.Map?.designationManager;
            if (manager != null)
            {
                foreach (Designation designation in manager.AllDesignations)
                {
                    if (designation == null
                        || designation.def != DesignationDefOf.Hunt)
                    {
                        continue;
                    }
                    Thing? target = designation.target.Thing;
                    if (target != null)
                    {
                        huntTokens.Add("h:" + target.thingIDNumber);
                    }
                    else if (designation.target.Cell.IsValid)
                    {
                        huntTokens.Add("c:" + designation.target.Cell.x + ","
                            + designation.target.Cell.z);
                    }
                }
            }
            List<string> weaponTokens = new List<string>();
            ThingWithComps? primary = pawn.equipment?.Primary;
            if (primary?.def != null)
            {
                weaponTokens.Add("p|" + primary.def.defName + "|"
                    + primary.thingIDNumber);
            }
            if (pawn.inventory?.innerContainer != null)
            {
                foreach (Thing thing in pawn.inventory.innerContainer)
                {
                    if (thing?.def == null)
                    {
                        continue;
                    }
                    if (thing.def.equipmentType != EquipmentType.Primary
                        && !thing.def.IsRangedWeapon)
                    {
                        continue;
                    }
                    weaponTokens.Add("i|" + thing.def.defName + "|"
                        + thing.thingIDNumber + "|" + thing.stackCount);
                }
            }
            string huntState = EquipmentCycleRules.HashState(huntTokens);
            string weaponState = EquipmentCycleRules.HashState(weaponTokens)
                + ":" + (int)mode;
            return HuntingStateRules.AttemptSignature(huntState, weaponState);
        }

        private static void LogHuntingSummary(PreWorkState state, string key,
            Pawn pawn, Job newJob, HuntingWeaponMode mode, string details)
        {
            if (!EquipmentDiagnostics.SummaryEnabled)
            {
                return;
            }
            int now = Find.TickManager?.TicksGame ?? 0;
            if (state.HuntSummaryLog.Allow(key, now,
                HuntingStateRules.CancelBackoffTicks))
            {
                EquipmentDiagnostics.Summary("[AbysmalOrderedWork][Hunting] " + details
                    + " pawn=" + pawn.LabelShort + " mode=" + mode
                    + " work=" + (newJob.workGiverDef?.defName ?? "-")
                    + " forced=" + newJob.playerForced);
            }
        }

        private static void LogHuntingVerbose(PreWorkState state, string key,
            Pawn pawn, Job newJob, string details)
        {
            if (!EquipmentDiagnostics.VerboseEnabled)
            {
                return;
            }
            int now = Find.TickManager?.TicksGame ?? 0;
            if (state.HuntVerboseLog.Allow(key, now,
                PreWorkDiagnosticThrottleTicks))
            {
                EquipmentDiagnostics.Verbose("[AbysmalOrderedWork][Hunting] " + details
                    + " pawn=" + pawn.LabelShort + " work="
                    + (newJob.workGiverDef?.defName ?? "-")
                    + " forced=" + newJob.playerForced);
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
            EquipmentDiagnostics.Summary("[AbysmalOrderedWork][PreWork] dress failed pawn="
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
