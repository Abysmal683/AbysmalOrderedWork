using System;
using System.Collections.Generic;

namespace AbysmalOrderedWork.Core
{
    /// <summary>
    /// Pure schedule-preset payload used by the save-local schedule config, the
    /// global scheduler library and snapshot transfer. Property names match the
    /// existing SchedulePreset JSON shape (schema 2) so global files stay
    /// compatible. Unknown TimeAssignmentDef defNames are preserved: normalize
    /// never queries the DefDatabase and never strips slot names.
    /// </summary>
    public sealed class SchedulePresetData
    {
        public const int CurrentSchemaVersion = 2;
        public const int SlotCount = ScheduleRules.SlotCount;

        public int SchemaVersion { get; set; } = CurrentSchemaVersion;
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string Name { get; set; } = "new schedule";
        public string ModifiedUtc { get; set; } = "";
        public List<string> Slots { get; set; } = NewSlots();
        public List<string> Mods { get; set; } = new List<string>();
        public List<int> SlotMods { get; set; } = NewSlotMods();

        public static List<int> NewSlotMods()
        {
            List<int> mods = new List<int>(SlotCount);
            for (int i = 0; i < SlotCount; i++)
            {
                mods.Add(-1);
            }
            return mods;
        }

        public static List<string> NewSlots()
        {
            List<string> slots = new List<string>(SlotCount);
            for (int i = 0; i < SlotCount; i++)
            {
                slots.Add("");
            }
            return slots;
        }

        public void Normalize()
        {
            if (SchemaVersion < CurrentSchemaVersion)
            {
                SchemaVersion = CurrentSchemaVersion;
            }
            if (string.IsNullOrEmpty(Id))
            {
                Id = Guid.NewGuid().ToString("N");
            }
            if (string.IsNullOrEmpty(Name))
            {
                Name = "new schedule";
            }
            if (Slots == null)
            {
                Slots = NewSlots();
            }
            for (int i = 0; i < Slots.Count; i++)
            {
                if (Slots[i] == null)
                {
                    Slots[i] = "";
                }
            }
            while (Slots.Count < SlotCount)
            {
                Slots.Add("");
            }
            if (Slots.Count > SlotCount)
            {
                Slots.RemoveRange(SlotCount, Slots.Count - SlotCount);
            }
            if (Mods == null)
            {
                Mods = new List<string>();
            }
            for (int i = Mods.Count - 1; i >= 0; i--)
            {
                if (Mods[i] == null)
                {
                    Mods.RemoveAt(i);
                }
            }
            if (SlotMods == null)
            {
                SlotMods = new List<int>();
            }
            while (SlotMods.Count < SlotCount)
            {
                SlotMods.Add(-1);
            }
            if (SlotMods.Count > SlotCount)
            {
                SlotMods.RemoveRange(SlotCount, SlotMods.Count - SlotCount);
            }
        }

        public SchedulePresetData Clone()
        {
            SchedulePresetData copy = new SchedulePresetData
            {
                SchemaVersion = SchemaVersion,
                Id = Id ?? "",
                Name = Name ?? "",
                ModifiedUtc = ModifiedUtc ?? "",
                Slots = Slots != null ? new List<string>(Slots) : NewSlots(),
                Mods = Mods != null ? new List<string>(Mods) : new List<string>(),
                SlotMods = SlotMods != null ? new List<int>(SlotMods) : NewSlotMods()
            };
            copy.Normalize();
            return copy;
        }
    }
}
