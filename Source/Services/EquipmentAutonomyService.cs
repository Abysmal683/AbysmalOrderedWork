using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using AbysmalOrderedWork.Config;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Data;
using AbysmalOrderedWork.Jobs;
using RimWorld;
using Verse;
using Verse.AI;

namespace AbysmalOrderedWork.Services
{
    /// <summary>
    /// B4.1/B4.2 basic idle autonomy. Runs on a hash interval, never per frame,
    /// never interrupts current work and always uses the existing plan planner.
    /// </summary>
    internal static class EquipmentAutonomyService
    {
        private const int TickInterval = 180;
        private const int ForcedCooldownTicks = 600;
        private const int SuccessCooldownTicks = 600;
        private const int FailureCooldownTicks = 1200;

        private sealed class AutonomyState
        {
            public int NextAllowedTick;
            public AbysmalOrderedWorkLogThrottle QueuedSummary = new AbysmalOrderedWorkLogThrottle();
        }

        private static readonly ConditionalWeakTable<Pawn, AutonomyState> states =
            new ConditionalWeakTable<Pawn, AutonomyState>();

        internal static void Tick(Pawn pawn)
        {
            if (pawn == null || !pawn.Spawned || pawn.Map == null
                || !pawn.IsHashIntervalTick(TickInterval))
            {
                return;
            }
            if (AbysmalOrderedWorkMod.Settings == null
                || !AbysmalOrderedWorkMod.Settings.equipmentEnabled)
            {
                return;
            }

            AutonomyState state = states.GetOrCreateValue(pawn);
            int now = Find.TickManager.TicksGame;
            bool forced = (pawn.jobs?.curJob?.playerForced == true)
                || (pawn.jobs?.jobQueue != null
                    && pawn.jobs.jobQueue.AnyPlayerForced);
            if (forced)
            {
                state.NextAllowedTick = now + ForcedCooldownTicks;
                EquipmentDiagnostics.Verbose("[AbysmalOrderedWork][Autonomy] wait "
                    + pawn.LabelShort + ": player-forced work active");
                return;
            }
            if (state.NextAllowedTick > now)
            {
                return;
            }

            PawnWorkOrder? entry = AbysmalOrderedWorkGameComponent.GetOrCreate()?.GetEntry(pawn);
            if (entry?.pendingWorkRestore?.IsPending == true)
            {
                HandlePendingRestore(pawn, entry, state, now);
                return;
            }

            string? skip = SkipReason(pawn);
            if (skip != null)
            {
                // Per-animal/per-pawn skips stay out of the default summary.
                EquipmentDiagnostics.Verbose("[AbysmalOrderedWork][Autonomy] skip "
                    + pawn.LabelShort + ": " + skip);
                return;
            }

            if (entry == null
                || !EquipmentActionAvailability.HasAssignedSet(pawn, entry))
            {
                return;
            }

            string? workTypeName = ActiveWorkService.GetActiveWorkType(pawn)?.defName;
            EquipmentCycleDecision cycle = EquipmentDressTracker.DecidePlanCycle(
                pawn, workTypeName, now, manualAction: false, out _);
            if (cycle == EquipmentCycleDecision.DeferToPendingPlan)
            {
                state.NextAllowedTick = now + FailureCooldownTicks;
                EquipmentDiagnostics.Verbose("[AbysmalOrderedWork][Autonomy] wait "
                    + pawn.LabelShort + ": equipment plan pending");
                return;
            }
            if (cycle == EquipmentCycleDecision.SkipNoOp)
            {
                state.NextAllowedTick = now + FailureCooldownTicks;
                EquipmentDiagnostics.Verbose("[AbysmalOrderedWork][Autonomy] idle "
                    + pawn.LabelShort + ": same no-op plan cached");
                return;
            }

            try
            {
                EquipmentCatalogSnapshot catalog = EquipmentCatalogBuilder.Build(pawn);
                List<EquipmentSet> sets = EquipmentSetStore.LoadCached();
                EquipmentPlan plan;
                List<Job> jobs = EquipmentExecutionService.BuildDressJobs(
                    pawn, entry, catalog, sets, null, null,
                    wholeMap: AbysmalOrderedWorkMod.Settings?.equipmentIdleWholeMap == true,
                    storeReplaced: false,
                    out plan);
                jobs.AddRange(InventoryCleanupService.BuildJobs(pawn, plan, sets,
                    null, dressJobs: jobs));
                if (jobs.Count == 0)
                {
                    PickUpAndHaulCompat.TryQueueUnload(pawn);
                    EquipmentDressTracker.RememberNoOpPlan(pawn, workTypeName, now,
                        EquipmentCycleRules.NoOpBackoffTicks);
                    state.NextAllowedTick = now + FailureCooldownTicks;
                    EquipmentDiagnostics.Verbose("[AbysmalOrderedWork][Autonomy] idle "
                        + pawn.LabelShort + ": no jobs, retry in "
                        + FailureCooldownTicks + " ticks");
                    return;
                }

                EquipmentDressTracker.Register(pawn, jobs, manual: false);
                EquipmentJobScheduler.EnqueueAutonomous(pawn, jobs);
                PickUpAndHaulCompat.TryQueueUnload(pawn);
                state.NextAllowedTick = now + SuccessCooldownTicks;
                string jobDefs = string.Join(",", jobs.Select(value => value.def.defName));
                string queuedKey = jobs.Count + "|" + jobDefs;
                if (EquipmentDiagnostics.SummaryEnabled
                    && state.QueuedSummary.Allow(queuedKey, now,
                        SuccessCooldownTicks))
                {
                    EquipmentDiagnostics.Summary("[AbysmalOrderedWork][Autonomy] queued "
                        + jobs.Count + " job(s) for " + pawn.LabelShort
                        + ", plan selections=" + plan.Selections.Count
                        + ", defs=" + jobDefs);
                }
            }
            catch (Exception exception)
            {
                state.NextAllowedTick = now + FailureCooldownTicks;
                Log.ErrorOnce("[Abysmal Ordered Work] Autonomous equipment failed: "
                    + exception, 817250);
            }
        }

        private static void HandlePendingRestore(Pawn pawn, PawnWorkOrder entry,
            AutonomyState state, int now)
        {
            PendingWorkRestore pending = entry.pendingWorkRestore;
            if (pending == null || !pending.IsPending)
            {
                return;
            }
            if (!pawn.IsColonistPlayerControlled || pawn.Dead || pawn.Destroyed
                || !pawn.Spawned || pawn.MapHeld == null)
            {
                EquipmentExecutionService.ClearPendingWorkRestore(entry);
                return;
            }
            if (EquipmentDressTracker.HasPendingPlan(pawn))
            {
                EquipmentDiagnostics.Verbose("[AbysmalOrderedWork][PostWork] wait equipment busy pawn="
                    + pawn.LabelShort);
                return;
            }
            if (HasActiveOrQueuedWork(pawn))
            {
                EquipmentDiagnostics.Verbose("[AbysmalOrderedWork][PostWork] wait work active pawn="
                    + pawn.LabelShort);
                return;
            }
            bool hasAnchor = pending.anchorThingId > 0;
            bool anchorExists = !hasAnchor
                || AnchorExists(pawn.MapHeld, pending.anchorThingId);
            if (PendingWorkRestoreRules.ShouldDiscardSession(pending.mapUniqueId,
                pawn.MapHeld.uniqueID, hasAnchor, anchorExists))
            {
                EquipmentExecutionService.ClearPendingWorkRestore(entry);
                EquipmentDiagnostics.Summary("[AbysmalOrderedWork][PostWork] discard pawn="
                    + pawn.LabelShort + " map=" + pending.mapUniqueId
                    + " currentMap=" + pawn.MapHeld.uniqueID
                    + " anchor=" + pending.anchorThingId
                    + " anchorExists=" + anchorExists);
                return;
            }
            string? jobDefName = pawn.jobs?.curJob?.def?.defName;
            bool sleeping = PendingWorkRestoreRules.IsSleepJobName(jobDefName);
            bool trackedEquipmentJob = pawn.jobs?.curJob != null
                && EquipmentDressTracker.IsTracked(pawn, pawn.jobs.curJob);
            bool idle = pawn.jobs?.curJob == null || trackedEquipmentJob
                || PendingWorkRestoreRules.IsIdleJobName(jobDefName);
            bool shortNeedJob = !sleeping && !idle
                && pawn.jobs?.curJob?.workGiverDef == null;
            if (PendingWorkRestoreRules.BlocksMutation(sleeping, pawn.Downed,
                pawn.Drafted, pawn.InMentalState, shortNeedJob))
            {
                if (PendingWorkRestoreRules.IsEatingJobName(jobDefName))
                {
                    pending.graceUntilTick = PendingWorkRestoreRules.GraceUntil(now);
                    entry.orderVersion++;
                }
                EquipmentDiagnostics.Verbose("[AbysmalOrderedWork][PostWork] wait pawn="
                    + pawn.LabelShort + " sleeping=" + sleeping
                    + " shortNeed=" + shortNeedJob + " downed=" + pawn.Downed
                    + " drafted=" + pawn.Drafted + " mental=" + pawn.InMentalState
                    + " job=" + (jobDefName ?? "-"));
                return;
            }
            if (!PendingWorkRestoreRules.GraceElapsed(now, pending.graceUntilTick))
            {
                return;
            }
            try
            {
                EquipmentExecutionService.RestoreAfterWork(pawn, entry, pending, now);
                state.NextAllowedTick = now + SuccessCooldownTicks;
            }
            catch (Exception exception)
            {
                state.NextAllowedTick = now + FailureCooldownTicks;
                Log.ErrorOnce("[Abysmal Ordered Work] Post-work restore failed: " + exception,
                    817251);
            }
        }

        private static bool HasActiveOrQueuedWork(Pawn pawn)
        {
            if (pawn.CurJob?.workGiverDef != null)
            {
                return true;
            }
            if (pawn.jobs?.jobQueue == null)
            {
                return false;
            }
            foreach (QueuedJob queued in pawn.jobs.jobQueue)
            {
                if (queued?.job?.workGiverDef != null)
                {
                    return true;
                }
            }
            return false;
        }

        private static bool AnchorExists(Map? map, int thingId)
        {
            return DressingAnchorService.FindAnchorById(map, thingId) != null;
        }

        private static string? SkipReason(Pawn pawn)
        {
            if (!pawn.IsColonistPlayerControlled) return "not-player-colonist";
            if (pawn.Dead) return "dead";
            if (pawn.Downed) return "downed";
            if (pawn.Drafted) return "drafted";
            if (pawn.InMentalState) return "mental";
            if (pawn.jobs?.jobQueue == null) return "no-job-queue";
            bool workQueued = false;
            foreach (QueuedJob queued in pawn.jobs.jobQueue)
            {
                if (queued?.job?.workGiverDef != null)
                {
                    workQueued = true;
                    break;
                }
            }
            if (workQueued) return "work-queued";
            if (EquipmentDressTracker.HasPendingPlan(pawn)) return "equipment-pending";
            if (pawn.jobs.curJob?.workGiverDef != null)
            {
                // Autonomy must not replace a work tool with the idle/tag
                // primary between individual work actions.
                return "work-active";
            }
            string? jobDefName = pawn.jobs.curJob?.def?.defName;
            if (PendingWorkRestoreRules.IsSleepJobName(jobDefName))
            {
                return "sleeping";
            }
            if (pawn.jobs.curJob != null
                && !PendingWorkRestoreRules.IsIdleJobName(jobDefName))
            {
                return "need-job";
            }
            return null;
        }
    }
}
