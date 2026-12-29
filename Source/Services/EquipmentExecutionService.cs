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
        public static List<Job> BuildDressJobs(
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
            return EquipmentJobPlanner.BuildDressJobs(pawn, entry, catalog, sets,
                activeWorkOverride, searchRadiusOverride, wholeMap, storeReplaced,
                out plan, primaryOnly, sourceJob, anchorOverride, originOverride,
                explicitPrimaryIntent);
        }
        internal static bool CanExecute(Pawn? pawn, PawnWorkOrder? entry)
        {
            return pawn != null && entry != null && pawn.Map != null && pawn.jobs != null
                && AbysmalOrderedWorkMod.Settings != null && AbysmalOrderedWorkMod.Settings.equipmentEnabled;
        }

        internal static void ClearPendingWorkRestore(PawnWorkOrder? entry)
        {
            if (entry?.pendingWorkRestore == null || !entry.pendingWorkRestore.IsPending)
            {
                return;
            }
            entry.pendingWorkRestore.Reset();
            entry.orderVersion++;
        }
    }

    internal enum PostWorkRestoreOutcome
    {
        None = 0,
        Queued = 1,
        Cleared = 2,
        Discarded = 3
    }
}