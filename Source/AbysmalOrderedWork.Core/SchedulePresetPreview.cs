using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace AbysmalOrderedWork.Core
{
    /// <summary>
    /// Pure review preview for stored global scheduler presets: all 24 hours
    /// summarized as consecutive defName runs. Unknown or empty slots stay
    /// visible as stored text so the manager and editor can review them.
    /// </summary>
    public static class SchedulePresetPreview
    {
        public const string EmptySlotLabel = "—";

        public static string Describe(SchedulePresetData? preset)
        {
            if (preset == null || preset.Slots == null || preset.Slots.Count == 0)
            {
                return "";
            }
            List<string> slots = new List<string>(SchedulePresetData.SlotCount);
            for (int hour = 0; hour < SchedulePresetData.SlotCount; hour++)
            {
                string raw = hour < preset.Slots.Count
                    ? (preset.Slots[hour] ?? "").Trim()
                    : "";
                slots.Add(raw.Length == 0 ? EmptySlotLabel : raw);
            }
            StringBuilder builder = new StringBuilder();
            int index = 0;
            while (index < slots.Count)
            {
                string value = slots[index];
                int start = index;
                while (index + 1 < slots.Count
                    && string.Equals(slots[index + 1], value, System.StringComparison.Ordinal))
                {
                    index++;
                }
                if (builder.Length > 0)
                {
                    builder.Append(" · ");
                }
                builder.Append(start.ToString("00", CultureInfo.InvariantCulture));
                if (index != start)
                {
                    builder.Append('-');
                    builder.Append(index.ToString("00", CultureInfo.InvariantCulture));
                }
                builder.Append(' ').Append(value);
                index++;
            }
            return builder.ToString();
        }
    }
}
