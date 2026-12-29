using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.Core;
using Verse;

namespace AbysmalOrderedWork.Data
{
    /// <summary>
    /// Scribe adapter for the additive per-save focus configuration block
    /// (<c>saveFocusConfig</c>). The block carries the save-local focus presets,
    /// the one-time migration/seeding marker and the local schema version. Old
    /// saves load an unmarked empty block and are migrated once from the fixed
    /// global focus library by the game component.
    /// </summary>
    public sealed class SaveFocusConfigScribe : IExposable
    {
        public int schemaVersion = SaveFocusConfig.CurrentSchemaVersion;
        public bool initialized;
        public List<ScribedFocusPreset> focusPresets = new List<ScribedFocusPreset>();

        public void ExposeData()
        {
            Scribe_Values.Look(ref schemaVersion, "schemaVersion",
                SaveFocusConfig.CurrentSchemaVersion);
            Scribe_Values.Look(ref initialized, "initialized", false);
            Scribe_Collections.Look(ref focusPresets, "focusPresets", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                EnsureCollections();
            }
        }

        public void EnsureCollections()
        {
            if (focusPresets == null)
            {
                focusPresets = new List<ScribedFocusPreset>();
            }
            for (int i = 0; i < focusPresets.Count; i++)
            {
                focusPresets[i]?.EnsureCollections();
            }
        }

        /// <summary>Populates the Scribe DTO from the pure local focus config.</summary>
        public void Apply(SaveFocusConfig? config)
        {
            SaveFocusConfig source = config ?? new SaveFocusConfig();
            SaveFocusConfigRules.Normalize(source);
            schemaVersion = source.SchemaVersion;
            initialized = source.Initialized;
            focusPresets = (source.Presets ?? new List<FocusPresetData>())
                .Where(preset => preset != null)
                .Select(ScribedFocusPreset.From)
                .ToList();
        }

        /// <summary>Rebuilds and normalizes the pure local config from the DTO.</summary>
        public SaveFocusConfig ToConfig()
        {
            SaveFocusConfig config = new SaveFocusConfig
            {
                SchemaVersion = schemaVersion,
                Initialized = initialized,
                Presets = (focusPresets ?? new List<ScribedFocusPreset>())
                    .Where(preset => preset != null)
                    .Select(preset => preset.ToData())
                    .ToList()
            };
            SaveFocusConfigRules.Normalize(config);
            return config;
        }
    }

    public sealed class ScribedFocusPreset : IExposable
    {
        public int schemaVersion = FocusPresetData.CurrentSchemaVersion;
        public string id = "";
        public string name = "";
        public string modifiedUtc = "";
        public List<ScribedFocusSlot> slots = new List<ScribedFocusSlot>();

        public void ExposeData()
        {
            Scribe_Values.Look(ref schemaVersion, "schemaVersion",
                FocusPresetData.CurrentSchemaVersion);
            Scribe_Values.Look(ref id, "id", "");
            Scribe_Values.Look(ref name, "name", "");
            Scribe_Values.Look(ref modifiedUtc, "modifiedUtc", "");
            Scribe_Collections.Look(ref slots, "slots", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                EnsureCollections();
            }
        }

        public void EnsureCollections()
        {
            if (slots == null)
            {
                slots = new List<ScribedFocusSlot>();
            }
            for (int i = 0; i < slots.Count; i++)
            {
                slots[i]?.EnsureCollections();
            }
        }

        public static ScribedFocusPreset From(FocusPresetData? preset)
        {
            ScribedFocusPreset dto = new ScribedFocusPreset();
            if (preset == null)
            {
                return dto;
            }
            dto.schemaVersion = preset.SchemaVersion;
            dto.id = preset.Id ?? "";
            dto.name = preset.Name ?? "";
            dto.modifiedUtc = preset.ModifiedUtc ?? "";
            dto.slots = new List<ScribedFocusSlot>(FocusPresetData.SlotCount);
            for (int hour = 0; hour < FocusPresetData.SlotCount; hour++)
            {
                List<string> source = preset.Slots != null
                        && hour < preset.Slots.Count
                        && preset.Slots[hour] != null
                    ? preset.Slots[hour]
                    : new List<string>();
                dto.slots.Add(new ScribedFocusSlot
                {
                    workTypeDefNames = new List<string>(source)
                });
            }
            return dto;
        }

        public FocusPresetData ToData()
        {
            FocusPresetData data = new FocusPresetData
            {
                SchemaVersion = schemaVersion,
                Id = id ?? "",
                Name = name ?? "",
                ModifiedUtc = modifiedUtc ?? "",
                Slots = new List<List<string>>(FocusPresetData.SlotCount)
            };
            if (slots != null)
            {
                foreach (ScribedFocusSlot slot in slots)
                {
                    data.Slots.Add(slot != null && slot.workTypeDefNames != null
                        ? new List<string>(slot.workTypeDefNames)
                        : new List<string>());
                }
            }
            data.Normalize();
            return data;
        }
    }

    public sealed class ScribedFocusSlot : IExposable
    {
        public List<string> workTypeDefNames = new List<string>();

        public void ExposeData()
        {
            Scribe_Collections.Look(ref workTypeDefNames, "workTypeDefNames",
                LookMode.Value);
            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                EnsureCollections();
            }
        }

        public void EnsureCollections()
        {
            if (workTypeDefNames == null)
            {
                workTypeDefNames = new List<string>();
            }
        }
    }
}
