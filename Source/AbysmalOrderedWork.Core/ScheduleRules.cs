using System;
using System.Collections.Generic;

namespace AbysmalOrderedWork.Core
{
    /// <summary>Pure RGB value for the 24h current-hour gradient (0..1 channels).</summary>
    public readonly struct ScheduleHourColor
    {
        private readonly float r;
        private readonly float g;
        private readonly float b;

        public float R => r;
        public float G => g;
        public float B => b;

        public ScheduleHourColor(float r, float g, float b)
        {
            this.r = r;
            this.g = g;
            this.b = b;
        }
    }

    /// <summary>
    /// Pure schedule rules: every hour needs a non-empty, known TimeAssignmentDef
    /// defName. Anything is the fallback; if anything is unavailable the first
    /// available assignment def is used.
    /// </summary>
    public static class ScheduleRules
    {
        public const int SlotCount = 24;

        private readonly struct HourStop
        {
            public readonly float Hour;
            public readonly float R;
            public readonly float G;
            public readonly float B;

            public HourStop(float hour, float r, float g, float b)
            {
                Hour = hour;
                R = r;
                G = g;
                B = b;
            }
        }

        private static readonly HourStop[] HourStops =
        {
            new HourStop(0f, 0.16f, 0.18f, 0.46f),
            new HourStop(5f, 0.34f, 0.22f, 0.58f),
            new HourStop(7f, 0.96f, 0.58f, 0.26f),
            new HourStop(12f, 1.00f, 0.90f, 0.46f),
            new HourStop(17f, 0.96f, 0.56f, 0.26f),
            new HourStop(19f, 0.42f, 0.24f, 0.60f),
            new HourStop(24f, 0.16f, 0.18f, 0.46f)
        };

        /// <summary>
        /// Smooth 24h indicator color: night blue/violet, morning orange/yellow,
        /// day yellow, evening orange, then back to night blue/violet. Linear
        /// interpolation between fixed stops; wraps hours and tolerates NaN/Infinity.
        /// </summary>
        public static ScheduleHourColor HourColor(float hour)
        {
            if (float.IsNaN(hour) || float.IsInfinity(hour))
            {
                hour = 0f;
            }
            hour %= 24f;
            if (hour < 0f)
            {
                hour += 24f;
            }
            for (int i = 0; i < HourStops.Length - 1; i++)
            {
                HourStop start = HourStops[i];
                HourStop end = HourStops[i + 1];
                if (hour <= end.Hour || i == HourStops.Length - 2)
                {
                    float span = end.Hour - start.Hour;
                    float t = span <= 0f ? 0f : (hour - start.Hour) / span;
                    if (t < 0f)
                    {
                        t = 0f;
                    }
                    else if (t > 1f)
                    {
                        t = 1f;
                    }
                    return new ScheduleHourColor(
                        Lerp(start.R, end.R, t),
                        Lerp(start.G, end.G, t),
                        Lerp(start.B, end.B, t));
                }
            }
            HourStop last = HourStops[HourStops.Length - 1];
            return new ScheduleHourColor(last.R, last.G, last.B);
        }

        private static float Lerp(float start, float end, float t)
        {
            float value = start + (end - start) * t;
            if (value < 0f)
            {
                return 0f;
            }
            if (value > 1f)
            {
                return 1f;
            }
            return value;
        }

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
