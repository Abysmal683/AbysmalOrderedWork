using System.Collections.Generic;

namespace AbysmalOrderedWork.Core
{
    /// <summary>
    /// Small TTL + revision + context cache for the scheduler preset list. The
    /// context token keeps cached lists from crossing game/save boundaries and
    /// the revision invalidates on every local or global library mutation.
    /// </summary>
    public sealed class SchedulePresetCache
    {
        public const int TtlTicks = 250;

        private List<SchedulePresetData>? cached;
        private int cachedTick = -1;
        private int cachedVersion = -1;
        private object? cachedContext;

        public List<SchedulePresetData>? TryGet(int tick, int version, object? context)
        {
            if (cached == null || !ReferenceEquals(cachedContext, context)
                || cachedVersion != version || cachedTick < 0 || tick < cachedTick
                || tick - cachedTick >= TtlTicks)
            {
                return null;
            }
            return cached;
        }

        public void Set(List<SchedulePresetData> presets, int tick, int version,
            object? context)
        {
            cached = presets ?? new List<SchedulePresetData>();
            cachedTick = tick;
            cachedVersion = version;
            cachedContext = context;
        }

        public void Invalidate()
        {
            cached = null;
            cachedTick = -1;
            cachedVersion = -1;
            cachedContext = null;
        }
    }
}
