using System;
using System.Collections.Generic;

namespace AbysmalOrderedWork.Core
{
    /// <summary>
    /// Pure edit rules for the global focus preset editor: normalized per-hour
    /// add/move/remove/clear operations plus occupied-hour detection and the first
    /// stored WorkType used for hour coloring. Unknown defNames stay as stored text
    /// and no rule queries the DefDatabase.
    /// </summary>
    public static class FocusPresetEditorRules
    {
        public static List<string> HourFocus(FocusPresetData? data, int hour)
        {
            List<string> raw = new List<string>();
            if (data != null && data.Slots != null && hour >= 0
                && hour < data.Slots.Count && data.Slots[hour] != null)
            {
                foreach (string? value in data.Slots[hour])
                {
                    string trimmed = (value ?? "").Trim();
                    if (trimmed.Length > 0)
                    {
                        raw.Add(trimmed);
                    }
                }
            }
            return HourFocusStack.NormalizeFocus(raw);
        }

        public static bool IsHourOccupied(FocusPresetData? data, int hour)
        {
            return HourFocus(data, hour).Count > 0;
        }

        public static string? FirstFocus(FocusPresetData? data, int hour)
        {
            List<string> focus = HourFocus(data, hour);
            return focus.Count > 0 ? focus[0] : null;
        }

        public static bool Add(FocusPresetData? data, int hour, string? defName)
        {
            if (data == null || hour < 0 || hour >= FocusPresetData.SlotCount
                || string.IsNullOrWhiteSpace(defName))
            {
                return false;
            }
            string value = defName!.Trim();
            List<string> focus = HourFocus(data, hour);
            if (focus.Count >= HourFocusStack.MaxFocus
                || focus.Contains(value))
            {
                return false;
            }
            focus.Add(value);
            SetHour(data, hour, focus);
            return true;
        }

        public static bool RemoveAt(FocusPresetData? data, int hour, int index)
        {
            List<string> focus = HourFocus(data, hour);
            if (data == null || index < 0 || index >= focus.Count)
            {
                return false;
            }
            focus.RemoveAt(index);
            SetHour(data, hour, focus);
            return true;
        }

        public static bool Move(FocusPresetData? data, int hour, int from, int to)
        {
            List<string> focus = HourFocus(data, hour);
            if (data == null || from < 0 || from >= focus.Count
                || to < 0 || to >= focus.Count || from == to)
            {
                return false;
            }
            string moved = focus[from];
            focus.RemoveAt(from);
            focus.Insert(to, moved);
            SetHour(data, hour, focus);
            return true;
        }

        public static bool ClearHour(FocusPresetData? data, int hour)
        {
            if (data == null || hour < 0 || hour >= FocusPresetData.SlotCount
                || HourFocus(data, hour).Count == 0)
            {
                return false;
            }
            SetHour(data, hour, new List<string>());
            return true;
        }

        private static void SetHour(FocusPresetData data, int hour,
            IEnumerable<string> focus)
        {
            if (data.Slots == null)
            {
                data.Slots = FocusPresetData.NewSlots();
            }
            while (data.Slots.Count < FocusPresetData.SlotCount)
            {
                data.Slots.Add(new List<string>());
            }
            if (data.Slots.Count > FocusPresetData.SlotCount)
            {
                data.Slots.RemoveRange(FocusPresetData.SlotCount,
                    data.Slots.Count - FocusPresetData.SlotCount);
            }
            data.Slots[hour] = HourFocusStack.NormalizeFocus(focus);
            data.Normalize();
        }
    }
}
