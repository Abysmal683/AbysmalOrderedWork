using System;

namespace OrderedWork
{
    [Flags]
    public enum OrderedWorkLogCategory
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

    public enum OrderedWorkLogScope
    {
        Summary = 0,
        Search = 1,
        Verbose = 2
    }

    /// <summary>
    /// Pure log-category routing so equipment, search and verbose scopes never
    /// overlap or depend on settings UI code.
    /// </summary>
    public static class OrderedWorkLogRouting
    {
        public static OrderedWorkLogCategory EquipmentCategory(OrderedWorkLogScope scope)
        {
            switch (scope)
            {
                case OrderedWorkLogScope.Search:
                    return OrderedWorkLogCategory.EquipmentSearch;
                case OrderedWorkLogScope.Verbose:
                    return OrderedWorkLogCategory.EquipmentVerbose;
                default:
                    return OrderedWorkLogCategory.Equipment;
            }
        }

        public static bool IsEnabled(int logCategories, OrderedWorkLogCategory category)
        {
            return category != OrderedWorkLogCategory.None
                && (logCategories & (int)category) == (int)category;
        }

        public static bool SafeZoneSummaryEnabled(int logCategories)
        {
            return IsEnabled(logCategories, OrderedWorkLogCategory.SafeZone);
        }

        public static bool SafeZoneVerboseEnabled(int logCategories)
        {
            return SafeZoneSummaryEnabled(logCategories)
                && IsEnabled(logCategories, OrderedWorkLogCategory.EquipmentVerbose);
        }

        private static readonly string[] VerboseEquipmentTags =
        {
            "[OrderedWork][Plan]",
            "[OrderedWork][PreWork] activeSet",
            "[OrderedWork][PreWork] begin",
            "[OrderedWork][PreWork] allowed",
            "[OrderedWork][PreWork] no-jobs",
            "[OrderedWork][PreWork] no jobs",
            "[OrderedWork][PreWork] noop",
            "[OrderedWork][PreWork] covered",
            "[OrderedWork][PreWork] defer",
            "[OrderedWork][PreWork] wait",
            "[OrderedWork][PreWork] skip",
            "[OrderedWork][PreWork] dress backoff",
            "[OrderedWork][PreWork] plan budget",
            "[OrderedWork][PostWork] record",
            "[OrderedWork][PostWork] cancel",
            "[OrderedWork][PostWork] wait",
            "[OrderedWork][Autonomy] trigger",
            "[OrderedWork][Autonomy] work-type",
            "[OrderedWork][Autonomy] no-job",
            "[OrderedWork][Autonomy] wait",
            "[OrderedWork][Autonomy] skip",
            "[OrderedWork][Autonomy] idle",
            "[OrderedWork][WearJob]",
            "[OrderedWork][EquipWeapon]",
            "[OrderedWork][SidearmLock]"
        };

        /// <summary>
        /// Compatibility classification for legacy equipment call sites that still
        /// use EquipmentDiagnostics.Log. The tags below are probe/trace details and
        /// belong to the opt-in verbose scope; every other legacy line stays in the
        /// lifecycle summary scope.
        /// </summary>
        public static OrderedWorkLogCategory LegacyEquipmentLogCategory(string? message)
        {
            if (string.IsNullOrEmpty(message))
            {
                return OrderedWorkLogCategory.Equipment;
            }
            for (int i = 0; i < VerboseEquipmentTags.Length; i++)
            {
                if (message.IndexOf(VerboseEquipmentTags[i],
                        StringComparison.Ordinal) >= 0)
                {
                    return OrderedWorkLogCategory.EquipmentVerbose;
                }
            }
            return OrderedWorkLogCategory.Equipment;
        }
    }

    /// <summary>
    /// Bounded per-caller dedupe/rate-limit state. A new key emits immediately;
    /// the same key re-emits only after the tick interval has elapsed.
    /// </summary>
    public sealed class OrderedWorkLogThrottle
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
