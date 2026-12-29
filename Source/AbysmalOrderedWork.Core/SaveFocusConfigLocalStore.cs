using System.Collections.Generic;

namespace AbysmalOrderedWork.Core
{
    /// <summary>
    /// Save-scoped operations over a <see cref="SaveFocusConfig"/>. Reads return
    /// independent copies and mutations bump the container revision so caches
    /// can invalidate deterministically. Pure data: no IO, no RimWorld references
    /// and no static caches.
    /// </summary>
    public sealed class SaveFocusConfigLocalStore
    {
        public SaveFocusConfigLocalStore(SaveFocusConfig? config)
        {
            Config = config ?? new SaveFocusConfig();
        }

        public SaveFocusConfig Config { get; }

        public int Revision
        {
            get { return Config.Revision; }
        }

        public List<FocusPresetData> LoadAll()
        {
            return SaveFocusConfigRules.LoadPresetCopies(Config);
        }

        public FocusPresetData? TryLoadById(string? id)
        {
            return SaveFocusConfigRules.FindPresetCopy(Config, id);
        }

        public bool Save(FocusPresetData? preset)
        {
            return SaveFocusConfigRules.UpsertPreset(Config, preset);
        }

        public bool Delete(string? id)
        {
            return SaveFocusConfigRules.DeletePreset(Config, id);
        }
    }
}
