using System;

namespace AbysmalOrderedWork.Core
{
    /// <summary>
    /// Pure UI snapshot refresh policy. Only view caches use these values; game
    /// logic, jobs, work rules and store TTLs never read them.
    /// </summary>
    public static class UiRefreshRules
    {
        public const int DefaultIntervalTicks = 60;
        public const int MinIntervalTicks = 15;
        public const int MaxIntervalTicks = 250;

        /// <summary>Clamps a tick interval into the supported UI refresh range.</summary>
        public static int ClampInterval(int ticks)
        {
            if (ticks < MinIntervalTicks)
            {
                return MinIntervalTicks;
            }
            if (ticks > MaxIntervalTicks)
            {
                return MaxIntervalTicks;
            }
            return ticks;
        }

        /// <summary>
        /// Resolves a persisted interval: missing (null) or invalid (zero/negative)
        /// values use the default; positive values clamp into the supported range.
        /// </summary>
        public static int ResolveInterval(int? ticks)
        {
            if (!ticks.HasValue || ticks.Value <= 0)
            {
                return DefaultIntervalTicks;
            }
            return ClampInterval(ticks.Value);
        }

        /// <summary>
        /// True while a snapshot captured at <paramref name="lastTick"/> is still
        /// fresh at <paramref name="currentTick"/>. A negative capture tick (never
        /// built) and a backward clock jump (new game or load reset) are stale.
        /// </summary>
        public static bool IsFresh(int lastTick, int currentTick, int intervalTicks)
        {
            if (lastTick < 0 || currentTick < lastTick)
            {
                return false;
            }
            return currentTick - lastTick < ResolveInterval(intervalTicks);
        }

        /// <summary>
        /// Filter/snapshot reuse decision: same signature and still fresh.
        /// </summary>
        public static bool IsSnapshotReusable(string? cachedSignature,
            string? signature, int lastTick, int currentTick, int intervalTicks)
        {
            return cachedSignature != null
                && string.Equals(cachedSignature, signature, StringComparison.Ordinal)
                && IsFresh(lastTick, currentTick, intervalTicks);
        }
    }
}
