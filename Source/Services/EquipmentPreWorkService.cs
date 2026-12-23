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
        }

        // A dress job that ends without completing (reservation failure,
        // incompletable) must not be rebuilt on the very next tick, and a
        // pawn cannot rebuild the same plan dozens of times per second.
        private const int DressFailureBackoffTicks = 300;
        private const int PlanBudgetWindowTicks = 60;
        private const int MaxPlanBuildsPerWindow = 3;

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
            Thing? anchor = DressingAnchorService.FindNearestAnchor(pawn, workType);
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
            EquipmentDiagnostics.Log("[OrderedWork][PostWork] record pawn="
                + pawn.LabelShort + " workType=" + workType.defName
                + " map=" + pending.mapUniqueId + " session=" + pending.sessionId
                + " anchor=" + pending.anchorThingId
                + " graceUntil=" + pending.graceUntilTick
                + " condition=" + condition);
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

        private static void CancelPendingRestoreOnWork(Pawn? pawn,
            WorkTypeDef? workType)
        {
            if (pawn == null || workType == null)
            {
                return;
            }
            PawnWorkOrder? entry = OrderedWorkGameComponent.GetOrCreate()?.GetEntry(pawn);
            PendingWorkRestore? pending = entry?.pendingWorkRestore;
            if (entry == null || pending == null || !pending.IsPending)
            {
                return;
            }
            PendingWorkRestoreWorkDecision decision = PendingWorkRestoreRules
                .ResolveWorkStart(pending.workTypeDefName, workType.defName);
            if (decision == PendingWorkRestoreWorkDecision.Restore)
            {
                return;
            }
            string previousWork = pending.workTypeDefName;
            string previousSession = pending.sessionId;
            entry.pendingWorkRestore = new PendingWorkRestore();
            entry.orderVersion++;
            EquipmentDiagnostics.Log("[OrderedWork][PostWork] cancel pawn="
                + pawn.LabelShort + " previous=" + previousWork
                + " next=" + workType.defName + " decision=" + decision
                + " session=" + previousSession);
        }

        public static bool TryPrepare(Pawn? pawn, Job? newJob, bool fromQueue)
        {
            if (pawn != null && newJob?.workGiverDef != null)
            {
                EquipmentDiagnostics.Log("[OrderedWork][PreWork] begin pawn=" + pawn.LabelShort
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
                    CancelPendingRestoreOnWork(pawn, newJob.workGiverDef.workType);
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
                EquipmentDiagnostics.Log("[OrderedWork][PreWork] skip pawn=" + pawn.LabelShort
                    + " work=" + newJob.workGiverDef.defName
                    + " job=" + newJob.def.defName
                    + " forced=" + newJob.playerForced);
                return false;
            }

            EquipmentDiagnostics.Log("[OrderedWork][PreWork] allowed pawn=" + pawn.LabelShort
                + " work=" + newJob.workGiverDef.defName
                + " workType=" + (newJob.workGiverDef.workType?.defName ?? "-"));

            int now = Find.TickManager?.TicksGame ?? 0;
            PreWorkState state = states.GetOrCreateValue(pawn);
            if (now < state.DressBackoffUntil)
            {
                EquipmentDiagnostics.Log("[OrderedWork][PreWork] skip pawn=" + pawn.LabelShort
                    + " work=" + newJob.workGiverDef.defName
                    + " dress backoff=" + (state.DressBackoffUntil - now));
                return false;
            }

            // A dress or cleanup job already queued or running owns the pawn:
            // keep the work job behind it instead of letting work start first.
            // StartJob(fromQueue) may still leave its copy in the queue.
            if (EquipmentDressTracker.HasQueued(pawn)
                || EquipmentDressTracker.HasCurrent(pawn))
            {
                pawn.jobs.jobQueue.RemoveAll(pawn, job => ReferenceEquals(job, newJob));
                pawn.jobs.jobQueue.EnqueueLast(newJob, null);
                EquipmentDiagnostics.Log("[OrderedWork][PreWork] wait pawn=" + pawn.LabelShort
                    + " work=" + newJob.workGiverDef.defName
                    + " equipment already queued");
                return true;
            }

            if (!TryConsumePlanBudget(state, now))
            {
                EquipmentDiagnostics.Log("[OrderedWork][PreWork] skip pawn=" + pawn.LabelShort
                    + " work=" + newJob.workGiverDef.defName
                    + " plan budget reached");
                return false;
            }

            try
            {
                PawnWorkOrder? entry = OrderedWorkGameComponent.GetOrCreate()?.GetEntry(pawn);
                if (entry == null)
                {
                    return false;
                }

                EquipmentCatalogSnapshot catalog = EquipmentCatalogBuilder.Build(pawn);
                List<EquipmentSet> sets = EquipmentSetStore.LoadCached();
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
                    sourceJob: newJob);
                // Inventory cleanup is deliberately absent here. Pre-work is a
                // single dress pass that hands the pawn straight to the work
                // job; releasing non-required inventory belongs to Equip Now,
                // autonomous idle and (pending) session end, per
                // docs/explanation/post-work-cleanup-plan.md.
                if (jobs.Count == 0)
                {
                    EquipmentDiagnostics.Log("[OrderedWork][PreWork] no jobs pawn="
                        + pawn.LabelShort + " work=" + newJob.workGiverDef.defName
                        + " workType=" + (newJob.workGiverDef.workType?.defName ?? "-")
                        + " selections=" + plan.Selections.Count
                        + " defs=" + string.Join(",", plan.Selections.Select(value => value.DefName))
                        + " inventory=" + string.Join(",", plan.InventoryEntries.Select(value =>
                            value.DefName + ":" + value.Missing + "/" + value.Target)));
                    return false;
                }

                // Remove the stale queued copy before reserving: its cleanup
                // releases any reservation the job used to hold.
                pawn.jobs.jobQueue.RemoveAll(pawn,
                    job => ReferenceEquals(job, newJob));
                if (!TryReserveWorkTargets(pawn, newJob, out _))
                {
                    EquipmentDiagnostics.Log("[OrderedWork][PreWork] skip pawn="
                        + pawn.LabelShort + " work=" + newJob.workGiverDef.defName
                        + " target already reserved");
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

                EquipmentDiagnostics.Log("[OrderedWork][Autonomy] trigger=work-type "
                    + newJob.workGiverDef.defName + " pawn=" + pawn.LabelShort
                    + " radius=" + (OrderedWorkMod.Settings?.equipmentSearchRadius ?? -1)
                    + " wholeMap=false jobs=" + jobs.Count
                    + " queued=" + pawn.jobs.jobQueue.Count
                    + " defs=" + string.Join(",", jobs.Select(value => value.def.defName)));
                return true;
            }
            catch (Exception exception)
            {
                state.DressBackoffUntil = now + DressFailureBackoffTicks;
                EquipmentJobScheduler.CancelQueued(pawn);
                pawn.Map?.reservationManager?.ReleaseClaimedBy(pawn, newJob);
                pawn.jobs?.jobQueue?.RemoveAll(pawn, job => ReferenceEquals(job, newJob));
                Log.ErrorOnce("[Ordered Work] Pre-work dressing failed: " + exception, 817239);
                return false;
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
            EquipmentDiagnostics.Log("[OrderedWork][PreWork] dress failed pawn="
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
