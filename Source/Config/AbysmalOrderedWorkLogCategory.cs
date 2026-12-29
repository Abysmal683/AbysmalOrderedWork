using System;

namespace AbysmalOrderedWork
{
    [Flags]
    public enum AbysmalOrderedWorkLogCategory
    {
        None = 0,
        WorkControl = 1,
        Schedule = 2,
        Stores = 4,
        Passion = 8,
        Config = 16,
        Harmony = 32,
        // Actionable lifecycle events only: queued dress/cleanup jobs, PUAH
        // mark/handoff, restore queued/discarded, failures/backoff and errors.
        // Bit value kept for compatibility.
        Equipment = 64,
        // Safe-zone trigger, map summary, assignment, restore and draft-restore logs.
        SafeZone = 128,
        // Anchor selection and search decision summaries (deduped/rate-limited).
        EquipmentSearch = 256,
        // PreWork/PostWork/Autonomy diagnostics, candidate probes, per-pawn skip
        // lines, plan details and per-pawn SafeZone details.
        EquipmentVerbose = 512,
        All = WorkControl | Schedule | Stores | Passion | Config | Harmony
            | Equipment | SafeZone | EquipmentSearch | EquipmentVerbose
    }

    public enum AbysmalOrderedWorkLogScope
    {
        Summary = 0,
        Search = 1,
        Verbose = 2
    }

    /// <summary>
    /// Pure log-category routing so equipment, search and verbose scopes never
    /// overlap or depend on settings UI code.
    /// </summary>
    public static class AbysmalOrderedWorkLogRouting
    {
        public static AbysmalOrderedWorkLogCategory EquipmentCategory(AbysmalOrderedWorkLogScope scope)
        {
            switch (scope)
            {
                case AbysmalOrderedWorkLogScope.Search:
                    return AbysmalOrderedWorkLogCategory.EquipmentSearch;
                case AbysmalOrderedWorkLogScope.Verbose:
                    return AbysmalOrderedWorkLogCategory.EquipmentVerbose;
                default:
                    return AbysmalOrderedWorkLogCategory.Equipment;
            }
        }

        public static bool IsEnabled(int logCategories, AbysmalOrderedWorkLogCategory category)
        {
            return category != AbysmalOrderedWorkLogCategory.None
                && (logCategories & (int)category) == (int)category;
        }

        public static bool SafeZoneSummaryEnabled(int logCategories)
        {
            return IsEnabled(logCategories, AbysmalOrderedWorkLogCategory.SafeZone);
        }

        public static bool SafeZoneVerboseEnabled(int logCategories)
        {
            return SafeZoneSummaryEnabled(logCategories)
                && IsEnabled(logCategories, AbysmalOrderedWorkLogCategory.EquipmentVerbose);
        }

        private static readonly string[] VerboseEquipmentTags =
        {
            "[AbysmalOrderedWork][Plan]",
            "[AbysmalOrderedWork][PreWork] activeSet",
            "[AbysmalOrderedWork][PreWork] begin",
            "[AbysmalOrderedWork][PreWork] allowed",
            "[AbysmalOrderedWork][PreWork] no-jobs",
            "[AbysmalOrderedWork][PreWork] no jobs",
            "[AbysmalOrderedWork][PreWork] noop",
            "[AbysmalOrderedWork][PreWork] covered",
            "[AbysmalOrderedWork][PreWork] defer",
            "[AbysmalOrderedWork][PreWork] wait",
            "[AbysmalOrderedWork][PreWork] skip",
            "[AbysmalOrderedWork][PreWork] dress backoff",
            "[AbysmalOrderedWork][PreWork] plan budget",
            "[AbysmalOrderedWork][PostWork] record",
            "[AbysmalOrderedWork][PostWork] cancel",
            "[AbysmalOrderedWork][PostWork] wait",
            "[AbysmalOrderedWork][Autonomy] trigger",
            "[AbysmalOrderedWork][Autonomy] work-type",
            "[AbysmalOrderedWork][Autonomy] no-job",
            "[AbysmalOrderedWork][Autonomy] wait",
            "[AbysmalOrderedWork][Autonomy] skip",
            "[AbysmalOrderedWork][Autonomy] idle",
            "[AbysmalOrderedWork][WearJob]",
            "[AbysmalOrderedWork][EquipWeapon]",
            "[AbysmalOrderedWork][SidearmLock]"
        };

        /// <summary>
        /// Compatibility classification for legacy equipment call sites that still
        /// use EquipmentDiagnostics.Log. The tags below are probe/trace details and
        /// belong to the opt-in verbose scope; every other legacy line stays in the
        /// lifecycle summary scope.
        /// </summary>
        public static AbysmalOrderedWorkLogCategory LegacyEquipmentLogCategory(string? message)
        {
            if (string.IsNullOrEmpty(message))
            {
                return AbysmalOrderedWorkLogCategory.Equipment;
            }
            for (int i = 0; i < VerboseEquipmentTags.Length; i++)
            {
                if (message.IndexOf(VerboseEquipmentTags[i],
                        StringComparison.Ordinal) >= 0)
                {
                    return AbysmalOrderedWorkLogCategory.EquipmentVerbose;
                }
            }
            return AbysmalOrderedWorkLogCategory.Equipment;
        }
    }

    /// <summary>
    /// Bounded per-caller dedupe/rate-limit state. A new key emits immediately;
    /// the same key re-emits only after the tick interval has elapsed.
    /// </summary>
    public sealed class AbysmalOrderedWorkLogThrottle
    {
        private string lastKey = "";
        private int lastTick = int.MinValue;
        private bool hasValue;

        public bool Allow(string? key, int tick, int minIntervalTicks)
        {
            string normalized = key ?? "";
            if (!hasValue || tick < lastTick)
            {
                hasValue = true;
                lastKey = normalized;
                lastTick = tick;
                return true;
            }
            if (string.Equals(lastKey, normalized, StringComparison.Ordinal)
                && tick - lastTick < Math.Max(0, minIntervalTicks))
            {
                return false;
            }
            lastKey = normalized;
            lastTick = tick;
            return true;
        }
    }
}
