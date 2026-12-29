using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.Core;
using Verse;

namespace AbysmalOrderedWork.Data
{
    /// <summary>
    /// Scribe adapter for the additive per-save scheduler configuration block
    /// (<c>saveScheduleConfig</c>). The block carries the save-local schedule
    /// presets, the one-time migration/seeding marker and the local schema
    /// version. Old saves load an unmarked empty block and are migrated once
    /// from the fixed global scheduler library by the game component.
    /// </summary>
    public sealed class SaveScheduleConfigScribe : IExposable
    {
        public int schemaVersion = SaveScheduleConfig.CurrentSchemaVersion;
        public bool initialized;
        public List<ScribedSchedulePreset> schedulePresets =
            new List<ScribedSchedulePreset>();

        public void ExposeData()
        {
            Scribe_Values.Look(ref schemaVersion, "schemaVersion",
                SaveScheduleConfig.CurrentSchemaVersion);
            Scribe_Values.Look(ref initialized, "initialized", false);
            Scribe_Collections.Look(ref schedulePresets, "schedulePresets", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                EnsureCollections();
            }
        }

        public void EnsureCollections()
        {
            if (schedulePresets == null)
            {
                schedulePresets = new List<ScribedSchedulePreset>();
            }
        }

        /// <summary>Populates the Scribe DTO from the pure local schedule config.</summary>
        public void Apply(SaveScheduleConfig? config)
        {
            SaveScheduleConfig source = config ?? new SaveScheduleConfig();
            SaveScheduleConfigRules.Normalize(source);
            schemaVersion = source.SchemaVersion;
            initialized = source.Initialized;
            schedulePresets = (source.Presets ?? new List<SchedulePresetData>())
                .Where(preset => preset != null)
                .Select(ScribedSchedulePreset.From)
                .ToList();
        }

        /// <summary>Rebuilds and normalizes the pure local config from the DTO.</summary>
        public SaveScheduleConfig ToConfig()
        {
            SaveScheduleConfig config = new SaveScheduleConfig
            {
                SchemaVersion = schemaVersion,
                Initialized = initialized,
                Presets = (schedulePresets ?? new List<ScribedSchedulePreset>())
                    .Where(preset => preset != null)
                    .Select(preset => preset.ToData())
                    .ToList()
            };
            SaveScheduleConfigRules.Normalize(config);
            return config;
        }
    }

    public sealed class ScribedSchedulePreset : IExposable
    {
        public int schemaVersion = SchedulePresetData.CurrentSchemaVersion;
        public string id = "";
        public string name = "";
        public string modifiedUtc = "";
        public List<string> slots = SchedulePresetData.NewSlots();
        public List<string> mods = new List<string>();
        public List<int> slotMods = SchedulePresetData.NewSlotMods();

        public void ExposeData()
        {
            Scribe_Values.Look(ref schemaVersion, "schemaVersion",
                SchedulePresetData.CurrentSchemaVersion);
            Scribe_Values.Look(ref id, "id", "");
            Scribe_Values.Look(ref name, "name", "");
            Scribe_Values.Look(ref modifiedUtc, "modifiedUtc", "");
            Scribe_Collections.Look(ref slots, "slots", LookMode.Value);
            Scribe_Collections.Look(ref mods, "mods", LookMode.Value);
            Scribe_Collections.Look(ref slotMods, "slotMods", LookMode.Value);
            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                if (slots == null)
                {
                    slots = SchedulePresetData.NewSlots();
                }
                if (mods == null)
                {
                    mods = new List<string>();
                }
                if (slotMods == null)
                {
                    slotMods = SchedulePresetData.NewSlotMods();
                }
            }
        }

        public static ScribedSchedulePreset From(SchedulePresetData? preset)
        {
            ScribedSchedulePreset dto = new ScribedSchedulePreset();
            if (preset == null)
            {
                return dto;
            }
            dto.schemaVersion = preset.SchemaVersion;
            dto.id = preset.Id ?? "";
            dto.name = preset.Name ?? "";
            dto.modifiedUtc = preset.ModifiedUtc ?? "";
            dto.slots = preset.Slots != null
                ? new List<string>(preset.Slots)
                : SchedulePresetData.NewSlots();
            dto.mods = preset.Mods != null
                ? new List<string>(preset.Mods)
                : new List<string>();
            dto.slotMods = preset.SlotMods != null
                ? new List<int>(preset.SlotMods)
                : SchedulePresetData.NewSlotMods();
            return dto;
        }

        public SchedulePresetData ToData()
        {
            SchedulePresetData data = new SchedulePresetData
            {
                SchemaVersion = schemaVersion,
                Id = id ?? "",
                Name = name ?? "",
                ModifiedUtc = modifiedUtc ?? "",
                Slots = slots != null ? new List<string>(slots) : SchedulePresetData.NewSlots(),
                Mods = mods != null ? new List<string>(mods) : new List<string>(),
                SlotMods = slotMods != null
                    ? new List<int>(slotMods)
                    : SchedulePresetData.NewSlotMods()
            };
            data.Normalize();
            return data;
        }
    }
}
