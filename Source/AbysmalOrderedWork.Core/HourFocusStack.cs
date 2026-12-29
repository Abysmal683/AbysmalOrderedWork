using System;
using System.Collections.Generic;

namespace AbysmalOrderedWork.Core
{
    /// <summary>
    /// Pure overlay policy for hourly work focus. The pawn's stored order is always
    /// the base; focus only prepends valid entries and never mutates that order.
    /// Storage keeps up to <see cref="MaxFocus"/> entries per hour; the applied
    /// priority count is the configured number of priority columns (1..8), and
    /// entries beyond it stay stored but are ignored until the count grows.
    /// </summary>
    public static class HourFocusStack
    {
        public const int MinPriorityColumns = 1;
        public const int MaxPriorityColumns = 8;
        public const int DefaultPriorityColumns = 3;
        public const int MaxFocus = MaxPriorityColumns;
        public const bool DefaultFocusPlanningEnabled = true;

        /// <summary>
        /// Resolves the persisted focus planning master switch. Missing settings
        /// (legacy configs or no loaded mod) keep focus planning enabled.
        /// </summary>
        public static bool ResolveFocusPlanningEnabled(bool? settingValue)
        {
            return !settingValue.HasValue || settingValue.Value;
        }

        public static int ClampPriorityColumns(int columns)
        {
            if (columns < MinPriorityColumns)
            {
                return MinPriorityColumns;
            }
            if (columns > MaxPriorityColumns)
            {
                return MaxPriorityColumns;
            }
            return columns;
        }

        public static List<string> NormalizeFocus(IEnumerable<string> focus)
        {
            return NormalizeFocus(focus, MaxFocus);
        }

        /// <summary>
        /// Deduplicates and caps the focus list. The storage call passes the default
        /// <see cref="MaxFocus"/>; the applied priority view passes the configured
        /// column count so reducing N ignores overflow without deleting stored entries.
        /// </summary>
        public static List<string> NormalizeFocus(IEnumerable<string> focus, int max)
        {
            List<string> result = new List<string>();
            if (focus == null || max <= 0)
            {
                return result;
            }
            int cap = Math.Min(max, MaxFocus);
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in focus)
            {
                if (string.IsNullOrWhiteSpace(id) || !seen.Add(id))
                {
                    continue;
                }
                result.Add(id);
                if (result.Count >= cap)
                {
                    break;
                }
            }
            return result;
        }

        /// <summary>
        /// One slot per priority column (column i is priority i+1). Missing columns
        /// return an empty string so the UI can draw one cell per configured column.
        /// </summary>
        public static List<string> PriorityColumns(IReadOnlyList<string>? focus, int columns)
        {
            int count = ClampPriorityColumns(columns);
            List<string> applied = NormalizeFocus(Source(focus), count);
            List<string> slots = new List<string>(count);
            for (int i = 0; i < count; i++)
            {
                slots.Add(i < applied.Count ? applied[i] : "");
            }
            return slots;
        }

        /// <summary>
        /// Stored entries beyond the configured columns. They are kept in the save
        /// (degrade gracefully) and ignored until the column count grows again.
        /// </summary>
        public static List<string> OverflowFocus(IReadOnlyList<string>? focus, int columns)
        {
            int count = ClampPriorityColumns(columns);
            List<string> stored = NormalizeFocus(Source(focus));
            List<string> overflow = new List<string>();
            for (int i = count; i < stored.Count; i++)
            {
                overflow.Add(stored[i]);
            }
            return overflow;
        }

        /// <summary>
        /// Works done after the prioritized columns: base order entries that are not
        /// in the prioritized focus, in base order. Overflow focus entries are not
        /// prioritized, so they read at their base position.
        /// </summary>
        public static List<string> RemainingWorks(IReadOnlyList<string>? baseOrder, IReadOnlyList<string>? focus,
            int columns, Func<string, bool>? isAvailable = null)
        {
            List<string> remaining = new List<string>();
            if (baseOrder == null)
            {
                return remaining;
            }
            HashSet<string> prioritized = new HashSet<string>(
                NormalizeFocus(Source(focus), ClampPriorityColumns(columns)), StringComparer.Ordinal);
            HashSet<string> emitted = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in baseOrder)
            {
                if (string.IsNullOrWhiteSpace(id) || prioritized.Contains(id))
                {
                    continue;
                }
                if (isAvailable != null && !isAvailable(id))
                {
                    continue;
                }
                if (!emitted.Add(id))
                {
                    continue;
                }
                remaining.Add(id);
            }
            return remaining;
        }

        /// <summary>
        /// Paints one priority cell: the brush becomes priority index+1. Painting a
        /// WorkType that is already focused moves it to that priority; other entries
        /// shift down. The result is clamped to the configured columns.
        /// </summary>
        public static List<string> PaintPriority(IReadOnlyList<string>? focus, int index, string? workType, int columns)
        {
            int count = ClampPriorityColumns(columns);
            List<string> current = NormalizeFocus(Source(focus), count);
            if (string.IsNullOrWhiteSpace(workType))
            {
                return current;
            }
            int slot = Math.Min(Math.Max(index, 0), count - 1);
            current.Remove(workType!);
            if (slot > current.Count)
            {
                slot = current.Count;
            }
            current.Insert(slot, workType!);
            return NormalizeFocus(current, count);
        }

        /// <summary>Erases one priority cell; later priorities shift up.</summary>
        public static List<string> ErasePriority(IReadOnlyList<string>? focus, int index, int columns)
        {
            List<string> current = NormalizeFocus(Source(focus), ClampPriorityColumns(columns));
            if (index >= 0 && index < current.Count)
            {
                current.RemoveAt(index);
            }
            return current;
        }

        /// <summary>
        /// Reorders the applied priority rows (first N stored entries). Moving into
        /// an empty row beyond the current end places the entry last; invalid or
        /// no-op moves return the normalized applied list unchanged.
        /// </summary>
        public static List<string> MovePriority(IReadOnlyList<string>? focus, int from, int to, int columns)
        {
            int count = ClampPriorityColumns(columns);
            List<string> current = NormalizeFocus(Source(focus), count);
            if (from < 0 || from >= current.Count || to < 0 || to >= count || from == to)
            {
                return current;
            }
            string moved = current[from];
            current.RemoveAt(from);
            int target = to > current.Count ? current.Count : to;
            if (target < 0)
            {
                target = 0;
            }
            current.Insert(target, moved);
            return NormalizeFocus(current, count);
        }

        /// <summary>
        /// Appends a WorkType to the next free priority row within the configured
        /// columns. Blank, duplicate and full-column requests return the normalized
        /// applied list unchanged.
        /// </summary>
        public static List<string> AddPriority(IReadOnlyList<string>? focus, string? workType, int columns)
        {
            int count = ClampPriorityColumns(columns);
            List<string> current = NormalizeFocus(Source(focus), count);
            if (string.IsNullOrWhiteSpace(workType) || current.Count >= count)
            {
                return current;
            }
            foreach (string id in current)
            {
                if (string.Equals(id, workType, StringComparison.Ordinal))
                {
                    return current;
                }
            }
            current.Add(workType!);
            return current;
        }

        public static List<string> BuildEffectiveOrder(
            IReadOnlyList<string> baseOrder,
            IReadOnlyList<string> focus,
            Func<string, bool>? isAvailable = null)
        {
            List<string> effective = new List<string>();
            HashSet<string> baseIds = new HashSet<string>(StringComparer.Ordinal);
            if (baseOrder != null)
            {
                foreach (string id in baseOrder)
                {
                    if (!string.IsNullOrWhiteSpace(id))
                    {
                        baseIds.Add(id);
                    }
                }
            }

            List<string> normalizedFocus = NormalizeFocus(focus);
            HashSet<string> emitted = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in normalizedFocus)
            {
                if (!baseIds.Contains(id) || emitted.Contains(id))
                {
                    continue;
                }
                if (isAvailable != null && !isAvailable(id))
                {
                    continue;
                }
                effective.Add(id);
                emitted.Add(id);
            }

            if (baseOrder != null)
            {
                foreach (string id in baseOrder)
                {
                    if (string.IsNullOrWhiteSpace(id) || (isAvailable != null && !isAvailable(id)) || !emitted.Add(id))
                    {
                        continue;
                    }
                    effective.Add(id);
                }
            }

            return effective;
        }

        private static IEnumerable<string> Source(IReadOnlyList<string>? values)
        {
            if (values == null)
            {
                return Array.Empty<string>();
            }
            List<string> copy = new List<string>(values.Count);
            for (int i = 0; i < values.Count; i++)
            {
                copy.Add(values[i]);
            }
            return copy;
        }
    }
}
