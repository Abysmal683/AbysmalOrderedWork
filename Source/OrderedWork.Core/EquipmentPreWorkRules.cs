using System;
using System.Collections.Generic;

namespace OrderedWork.Core
{
    /// <summary>
    /// Pure gate for the pre-work equipment hook. It uses def names only so the
    /// decision stays testable without RimWorld types.
    /// </summary>
    public static class EquipmentPreWorkRules
    {
        private static readonly HashSet<string> excludedJobDefs = new HashSet<string>(
            new[]
            {
                "Wear",
                "Equip",
                "TakeInventory",
                "Ingest",
                "LayDown",
                "Goto",
                "Wait",
                "Idle",
                "Flee",
                "AttackMelee",
                "UseVerbOnThing"
            },
            StringComparer.Ordinal);

        public static bool ShouldPrepare(string? workGiverDefName, string? jobDefName, bool playerForced, bool fromQueue, bool emergency)
        {
            if (playerForced)
            {
                return false;
            }

            // Vanilla flags life-at-stake givers with WorkGiverDef.emergency (the
            // "(E)" shown in the Work tab): firefighting, urgent tending,
            // emergency treatment. Dressing must never delay those, so the
            // protocol does not start for them. Combat is unrelated: no combat
            // giver carries this flag.
            if (emergency)
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(workGiverDefName)
                || string.IsNullOrWhiteSpace(jobDefName)
                || excludedJobDefs.Contains(jobDefName))
            {
                return false;
            }

            return true;
        }
    }

    public enum PendingWorkRestoreWorkDecision
    {
        Restore = 0,
        CancelKeepSetup = 1,
        CancelReplace = 2
    }

    /// <summary>
    /// Pure post-work restore rules: grace window, cancellation on the next work
    /// job, map/anchor discard and the state gates that forbid mutation.
    /// </summary>
    public static class PendingWorkRestoreRules
    {
        public const int GraceTicks = 300;

        private static readonly HashSet<string> sleepJobDefNames =
            new HashSet<string>(StringComparer.Ordinal)
            {
                "LayDown",
                "Sleep",
                "Rest"
            };

        private static readonly HashSet<string> eatingJobDefNames =
            new HashSet<string>(StringComparer.Ordinal)
            {
                "Ingest",
                "Eat"
            };

        private static readonly HashSet<string> idleJobDefNames =
            new HashSet<string>(StringComparer.Ordinal)
            {
                "Wait",
                "Wait_MaintainPosture",
                "Wait_Wander",
                "GotoWander",
                "Wander",
                "Stand"
            };

        public static int GraceUntil(int now)
        {
            return now + GraceTicks;
        }

        public static bool GraceElapsed(int now, int graceUntil)
        {
            return now >= graceUntil;
        }

        public static PendingWorkRestoreWorkDecision ResolveWorkStart(
            string? pendingWorkType, string? nextWorkType)
        {
            if (string.IsNullOrWhiteSpace(pendingWorkType)
                || string.IsNullOrWhiteSpace(nextWorkType))
            {
                return PendingWorkRestoreWorkDecision.Restore;
            }
            return string.Equals(pendingWorkType.Trim(), nextWorkType.Trim(),
                StringComparison.Ordinal)
                ? PendingWorkRestoreWorkDecision.CancelKeepSetup
                : PendingWorkRestoreWorkDecision.CancelReplace;
        }

        public static bool ShouldDiscardSession(int sessionMapUniqueId,
            int currentMapUniqueId, bool hasAnchor, bool anchorExists)
        {
            if (sessionMapUniqueId < 0 || currentMapUniqueId < 0
                || sessionMapUniqueId != currentMapUniqueId)
            {
                return true;
            }
            return hasAnchor && !anchorExists;
        }

        public static bool BlocksMutation(bool sleeping, bool downed,
            bool drafted, bool mental, bool shortNeedJob)
        {
            return sleeping || downed || drafted || mental || shortNeedJob;
        }

        public static bool IsSleepJobName(string? jobDefName)
        {
            return !string.IsNullOrWhiteSpace(jobDefName)
                && sleepJobDefNames.Contains(jobDefName);
        }

        public static bool IsEatingJobName(string? jobDefName)
        {
            return !string.IsNullOrWhiteSpace(jobDefName)
                && eatingJobDefNames.Contains(jobDefName);
        }

        public static bool IsIdleJobName(string? jobDefName)
        {
            return string.IsNullOrWhiteSpace(jobDefName)
                || idleJobDefNames.Contains(jobDefName);
        }

        public static int SurplusToRelease(int carried, int equipped, int target)
        {
            int keep = Math.Max(0, target - Math.Max(0, equipped));
            return Math.Max(0, Math.Max(0, carried) - keep);
        }
    }
}
