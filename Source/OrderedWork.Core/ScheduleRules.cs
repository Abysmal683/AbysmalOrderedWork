using System;
using System.Collections.Generic;

namespace OrderedWork.Core
{
    /// <summary>
    /// Pure schedule rules: every hour needs a non-empty, known TimeAssignmentDef
    /// defName. Anything is the fallback; if anything is unavailable the first
    /// available assignment def is used.
    /// </summary>
    public static class ScheduleRules
    {
        public const int SlotCount = 24;

        public static string SanitizeSlot(string? slot, IReadOnlyList<string>? available, string? fallback)
        {
            if (available == null)
            {
                if (!string.IsNullOrEmpty(slot))
                {
                    return slot;
                }
                return !string.IsNullOrEmpty(fallback) ? fallback! : "";
            }
            if (!string.IsNullOrEmpty(slot) && Contains(available, slot!))
            {
                return slot!;
            }
            if (!string.IsNullOrEmpty(fallback) && Contains(available, fallback!))
            {
                return fallback!;
            }
            for (int i = 0; i < available.Count; i++)
            {
                if (!string.IsNullOrEmpty(available[i]))
                {
                    return available[i];
                }
            }
            return !string.IsNullOrEmpty(fallback) ? fallback! : "";
        }

        public static List<string> SanitizeSlots(IEnumerable<string?>? slots, int slotCount, IReadOnlyList<string>? available, string? fallback)
        {
            if (slotCount < 0)
            {
                slotCount = 0;
            }
            List<string?> source = slots != null ? new List<string?>(slots) : new List<string?>();
            List<string> result = new List<string>(slotCount);
            for (int i = 0; i < slotCount; i++)
            {
                string? slot = i < source.Count ? source[i] : null;
                result.Add(SanitizeSlot(slot, available, fallback));
            }
            return result;
        }

        public static List<string> NormalizePresetSlots(IEnumerable<string?>? slots, IReadOnlyList<string>? available, string? fallback)
        {
            return SanitizeSlots(slots, SlotCount, available, fallback);
        }

        private static bool Contains(IReadOnlyList<string> values, string value)
        {
            for (int i = 0; i < values.Count; i++)
            {
                if (string.Equals(values[i], value, StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
