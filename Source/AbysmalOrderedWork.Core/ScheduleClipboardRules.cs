using System.Collections.Generic;

namespace AbysmalOrderedWork.Core
{
    /// <summary>
    /// Pure clipboard rules for a colonist's complete 24-hour vanilla timetable.
    /// Snapshots are sanitized with the same fallback as preset load; unknown or
    /// missing assignment defNames resolve safely without touching focus, presets,
    /// zones or WorkType priorities.
    /// </summary>
    public static class ScheduleClipboardRules
    {
        public const int SlotCount = ScheduleRules.SlotCount;

        /// <summary>
        /// Captures up to 24 timetable assignments into a sanitized snapshot.
        /// Null or empty input captures nothing; missing or unknown entries use
        /// the same fallback rules as <see cref="ScheduleRules.SanitizeSlot"/>.
        /// </summary>
        public static List<string> Capture(IEnumerable<string?>? slots,
            IReadOnlyList<string>? available, string? fallback)
        {
            if (slots == null)
            {
                return new List<string>();
            }
            List<string?> source = new List<string?>(slots);
            if (source.Count == 0)
            {
                return new List<string>();
            }
            return ScheduleRules.SanitizeSlots(source, SlotCount, available, fallback);
        }

        /// <summary>
        /// A pasteable snapshot has exactly 24 non-empty assignment names. Unknown
        /// defNames stay valid here and resolve to the sanitized fallback on paste.
        /// </summary>
        public static bool IsValid(IReadOnlyCollection<string?>? slots)
        {
            if (slots == null || slots.Count != SlotCount)
            {
                return false;
            }
            foreach (string? slot in slots)
            {
                if (string.IsNullOrWhiteSpace(slot))
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// Validates a copied snapshot and resolves every hour for immediate
        /// application. Invalid snapshots return null; unknown defNames resolve
        /// to the fallback (Anything, else the first available assignment).
        /// </summary>
        public static List<string>? ResolveForApply(IEnumerable<string?>? slots,
            IReadOnlyList<string>? available, string? fallback)
        {
            if (slots == null)
            {
                return null;
            }
            List<string?> source = new List<string?>(slots);
            if (!IsValid(source))
            {
                return null;
            }
            return ScheduleRules.SanitizeSlots(source, SlotCount, available, fallback);
        }
    }
}
