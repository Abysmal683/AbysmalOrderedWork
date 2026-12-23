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
        // Lifecycle decisions, changes, records, restores, cancels, queued dress,
        // cleanup/PUAH summaries and failures. Bit value kept for compatibility.
        Equipment = 64,
        // Safe-zone trigger, map summary, assignment, restore and draft-restore logs.
        SafeZone = 128,
        // Anchor selection and search decision summaries (deduped/rate-limited).
        EquipmentSearch = 256,
        // Candidate probes, per-pawn skip lines, plan details and per-pawn SafeZone details.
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
            if (message.IndexOf("[OrderedWork][Plan]", StringComparison.Ordinal) >= 0
                || message.IndexOf("[OrderedWork][PreWork] activeSet",
                    StringComparison.Ordinal) >= 0
                || message.IndexOf("[OrderedWork][WearJob]", StringComparison.Ordinal) >= 0
                || message.IndexOf("[OrderedWork][EquipWeapon]", StringComparison.Ordinal) >= 0
                || message.IndexOf("[OrderedWork][SidearmLock]", StringComparison.Ordinal) >= 0)
            {
                return OrderedWorkLogCategory.EquipmentVerbose;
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

        public void Reset()
        {
            hasValue = false;
            lastKey = "";
            lastTick = int.MinValue;
        }
    }
}
