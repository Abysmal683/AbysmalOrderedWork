using System;
using System.Collections.Generic;

namespace AbysmalOrderedWork.Core
{
    /// <summary>
    /// Pure focus-preset payload used by the save-local focus config, the
    /// global focus library and snapshot transfer. Property names match the
    /// existing WorkFocusPreset JSON shape (schema 1) so global files stay
    /// compatible. Unknown WorkType defNames are preserved: normalize never
    /// queries the DefDatabase and never strips slot names.
    /// </summary>
    public sealed class FocusPresetData
    {
        public const int CurrentSchemaVersion = 1;
        public const int SlotCount = 24;

        public int SchemaVersion { get; set; } = CurrentSchemaVersion;
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string Name { get; set; } = "new focus";
        public string ModifiedUtc { get; set; } = "";
        public List<List<string>> Slots { get; set; } = NewSlots();

        public static List<List<string>> NewSlots()
        {
            List<List<string>> slots = new List<List<string>>(SlotCount);
            for (int i = 0; i < SlotCount; i++)
            {
                slots.Add(new List<string>());
            }
            return slots;
        }

        public void Normalize()
        {
            if (SchemaVersion <= 0)
            {
                SchemaVersion = CurrentSchemaVersion;
            }
            if (string.IsNullOrEmpty(Id))
            {
                Id = Guid.NewGuid().ToString("N");
            }
            if (string.IsNullOrEmpty(Name))
            {
                Name = "new focus";
            }
            if (Slots == null)
            {
                Slots = NewSlots();
            }
            while (Slots.Count < SlotCount)
            {
                Slots.Add(new List<string>());
            }
            if (Slots.Count > SlotCount)
            {
                Slots.RemoveRange(SlotCount, Slots.Count - SlotCount);
            }
            for (int hour = 0; hour < SlotCount; hour++)
            {
                Slots[hour] = HourFocusStack.NormalizeFocus(
                    Slots[hour] ?? new List<string>());
            }
        }

        public FocusPresetData Clone()
        {
            FocusPresetData copy = new FocusPresetData
            {
                SchemaVersion = SchemaVersion,
                Id = Id ?? "",
                Name = Name ?? "",
                ModifiedUtc = ModifiedUtc ?? "",
                Slots = new List<List<string>>(SlotCount)
            };
            for (int hour = 0; hour < SlotCount; hour++)
            {
                List<string> source = Slots != null && hour < Slots.Count
                        && Slots[hour] != null
                    ? Slots[hour]
                    : new List<string>();
                copy.Slots.Add(new List<string>(source));
            }
            copy.Normalize();
            return copy;
        }

        public List<string> FocusAt(int hour)
        {
            if (Slots == null || hour < 0 || hour >= Slots.Count)
            {
                return new List<string>();
            }
            return Slots[hour] ?? new List<string>();
        }
    }
}
