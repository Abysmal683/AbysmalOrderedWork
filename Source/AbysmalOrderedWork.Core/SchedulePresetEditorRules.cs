using System;

namespace AbysmalOrderedWork.Core
{
    /// <summary>
    /// Pure edit rules for the global schedule preset painter: read one hour slot,
    /// paint the brush defName, or reset (erase) that hour to the provided fallback
    /// assignment. Unknown defNames stay as stored text and every edit normalizes the
    /// preset without querying the DefDatabase.
    /// </summary>
    public static class SchedulePresetEditorRules
    {
        public static string SlotName(SchedulePresetData? data, int hour)
        {
            if (data == null || data.Slots == null || hour < 0
                || hour >= data.Slots.Count)
            {
                return "";
            }
            return (data.Slots[hour] ?? "").Trim();
        }

        public static bool Paint(SchedulePresetData? data, int hour, string? defName,
            bool erase, string? fallbackDefName)
        {
            if (data == null || hour < 0 || hour >= SchedulePresetData.SlotCount)
            {
                return false;
            }
            string next = erase
                ? (fallbackDefName ?? "").Trim()
                : (defName ?? "").Trim();
            if (next.Length == 0)
            {
                return false;
            }
            if (data.Slots == null)
            {
                data.Slots = SchedulePresetData.NewSlots();
            }
            while (data.Slots.Count < SchedulePresetData.SlotCount)
            {
                data.Slots.Add("");
            }
            if (data.Slots.Count > SchedulePresetData.SlotCount)
            {
                data.Slots.RemoveRange(SchedulePresetData.SlotCount,
                    data.Slots.Count - SchedulePresetData.SlotCount);
            }
            string current = (data.Slots[hour] ?? "").Trim();
            if (string.Equals(current, next, StringComparison.Ordinal))
            {
                data.Slots[hour] = next;
                return false;
            }
            data.Slots[hour] = next;
            data.Normalize();
            return true;
        }
    }
}
