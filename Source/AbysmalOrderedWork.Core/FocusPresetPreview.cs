using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace AbysmalOrderedWork.Core
{
    /// <summary>
    /// Pure review preview for stored global focus presets: non-empty hours in
    /// order with their ordered WorkType defNames. Missing defNames stay visible
    /// as stored text.
    /// </summary>
    public static class FocusPresetPreview
    {
        public const string EmptyHourLabel = "—";

        public static string Describe(FocusPresetData? preset)
        {
            if (preset == null || preset.Slots == null)
            {
                return "";
            }
            StringBuilder builder = new StringBuilder();
            for (int hour = 0; hour < FocusPresetData.SlotCount; hour++)
            {
                List<string> focus = NormalizedHour(preset, hour);
                if (focus.Count == 0)
                {
                    continue;
                }
                if (builder.Length > 0)
                {
                    builder.Append(" · ");
                }
                builder.Append(hour.ToString("00", CultureInfo.InvariantCulture));
                builder.Append(' ');
                builder.Append(string.Join(" > ", focus));
            }
            return builder.ToString();
        }

        public static string HourDescribe(FocusPresetData? preset, int hour)
        {
            if (preset == null || hour < 0 || hour >= FocusPresetData.SlotCount)
            {
                return EmptyHourLabel;
            }
            List<string> focus = NormalizedHour(preset, hour);
            if (focus.Count == 0)
            {
                return EmptyHourLabel;
            }
            return string.Join(" > ", focus);
        }

        private static List<string> NormalizedHour(FocusPresetData preset, int hour)
        {
            List<string> result = new List<string>();
            if (preset.Slots == null || hour < 0 || hour >= preset.Slots.Count
                || preset.Slots[hour] == null)
            {
                return result;
            }
            foreach (string? raw in preset.Slots[hour])
            {
                string value = (raw ?? "").Trim();
                if (value.Length > 0)
                {
                    result.Add(value);
                }
            }
            return result;
        }
    }
}
