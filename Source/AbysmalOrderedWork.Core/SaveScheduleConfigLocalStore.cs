using System.Collections.Generic;

namespace AbysmalOrderedWork.Core
{
    /// <summary>
    /// Save-scoped operations over a <see cref="SaveScheduleConfig"/>. Reads
    /// return independent copies and mutations bump the container revision so
    /// caches can invalidate deterministically. Pure data: no IO, no RimWorld
    /// references and no static caches.
    /// </summary>
    public sealed class SaveScheduleConfigLocalStore
    {
        public SaveScheduleConfigLocalStore(SaveScheduleConfig? config)
        {
            Config = config ?? new SaveScheduleConfig();
        }

        public SaveScheduleConfig Config { get; }

        public int Revision
        {
            get { return Config.Revision; }
        }

        public List<SchedulePresetData> LoadAll()
        {
            return SaveScheduleConfigRules.LoadPresetCopies(Config);
        }

        public SchedulePresetData? TryLoadById(string? id)
        {
            return SaveScheduleConfigRules.FindPresetCopy(Config, id);
        }

        public bool Save(SchedulePresetData? preset)
        {
            return SaveScheduleConfigRules.UpsertPreset(Config, preset);
        }

        public bool Delete(string? id)
        {
            return SaveScheduleConfigRules.DeletePreset(Config, id);
        }
    }
}
