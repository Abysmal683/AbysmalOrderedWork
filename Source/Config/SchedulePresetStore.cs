using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Data;
using Verse;

namespace AbysmalOrderedWork.Config
{
    /// <summary>
    /// Schedule-preset storage facade. During a loaded game all normal
    /// operations read/write the save-local container in
    /// <see cref="AbysmalOrderedWorkGameComponent"/>; without a loaded game
    /// (menu/tests) they preserve the original global library behavior. The
    /// fixed global library folder/files stay available only through the
    /// explicit *Library methods (migration, export/import backend).
    /// </summary>
    public static class SchedulePresetStore
    {
        private static readonly SchedulePresetJsonStore Store =
            new SchedulePresetJsonStore(
                Path.Combine(WorkConfigStore.RootDirectory, "schedules"),
                message => Log.Warning(message),
                message => Log.Error(message));

        private static readonly SchedulePresetCache Cache = new SchedulePresetCache();
        private static int libraryVersion;

        /// <summary>
        /// Revision used by UI caches. In a loaded game it follows the
        /// save-local container revision (bumped on save/delete/import/migration);
        /// without a loaded game it tracks the global library.
        /// </summary>
        public static int Version
        {
            get
            {
                return TryGetLocalConfig(out SaveScheduleConfig config)
                    ? config.Revision
                    : libraryVersion;
            }
        }

        public static bool UsingLocalScheduleConfig
        {
            get { return TryGetLocalConfig(out _); }
        }

        /// <summary>Fixed global scheduler library folder (library/transfer tooling).</summary>
        public static string LibraryDirectoryPath
        {
            get { return Store.DirectoryPath; }
        }

        public static string LibraryPathFor(string id)
        {
            return Store.PathFor(id);
        }

        /// <summary>Compatibility alias for the global scheduler library folder.</summary>
        public static string DirectoryPath
        {
            get { return Store.DirectoryPath; }
        }

        public static string PathFor(string id)
        {
            return Store.PathFor(id);
        }

        // Explicit global library operations (migration / export-import backend).
        public static List<SchedulePreset> LoadLibraryAll()
        {
            return Store.LoadAll()
                .Select(data => ToPreset(data))
                .Where(preset => preset != null)
                .Select(preset => preset!)
                .ToList();
        }

        public static SchedulePreset? TryLoadLibraryById(string id)
        {
            return ToPreset(Store.TryLoadById(id));
        }

        public static bool SaveLibrary(SchedulePreset? preset)
        {
            SchedulePresetData? data = ToData(preset);
            if (data == null)
            {
                return false;
            }
            bool saved = Store.Save(data);
            if (saved)
            {
                preset!.SchemaVersion = data.SchemaVersion;
                preset.ModifiedUtc = data.ModifiedUtc;
                libraryVersion++;
                InvalidateCache();
            }
            return saved;
        }

        public static bool DeleteLibrary(string id)
        {
            bool deleted = Store.Delete(id);
            if (deleted)
            {
                libraryVersion++;
                InvalidateCache();
            }
            return deleted;
        }

        /// <summary>Save-local container for the schedule transfer backend, or null without a game.</summary>
        public static SaveScheduleConfig? TryGetLocalScheduleConfig()
        {
            return TryGetLocalConfig(out SaveScheduleConfig config) ? config : null;
        }

        /// <summary>Invalidation after the schedule transfer service mutates the save-local container.</summary>
        public static void NotifyLocalChanged()
        {
            InvalidateCache();
        }

        public static void InvalidateCache()
        {
            Cache.Invalidate();
        }

        /// <summary>
        /// Called from the game component lifecycle (constructor, LoadedGame,
        /// StartedNewGame, Cleanup) so a cached list from a previous save can
        /// never leak into the new game context.
        /// </summary>
        public static void NotifyGameContextChanged()
        {
            Cache.Invalidate();
        }

        public static List<SchedulePreset> LoadAll()
        {
            if (TryGetLocalConfig(out SaveScheduleConfig config))
            {
                return new SaveScheduleConfigLocalStore(config).LoadAll()
                    .Select(data => ToPreset(data))
                    .Where(preset => preset != null)
                    .Select(preset => preset!)
                    .ToList();
            }
            return Store.LoadAll()
                .Select(data => ToPreset(data))
                .Where(preset => preset != null)
                .Select(preset => preset!)
                .ToList();
        }

        public static List<SchedulePreset> LoadCached()
        {
            int tick = Find.TickManager != null ? Find.TickManager.TicksGame : 0;
            if (TryGetLocalConfig(out SaveScheduleConfig config))
            {
                int version = config.Revision;
                List<SchedulePresetData>? localHit = Cache.TryGet(tick, version, config);
                if (localHit != null)
                {
                    return CopyPresets(localHit);
                }
                List<SchedulePresetData> loaded =
                    new SaveScheduleConfigLocalStore(config).LoadAll();
                Cache.Set(loaded, tick, version, config);
                return CopyPresets(loaded);
            }

            List<SchedulePresetData>? libraryHit = Cache.TryGet(tick, libraryVersion, null);
            if (libraryHit != null)
            {
                return CopyPresets(libraryHit);
            }
            List<SchedulePresetData> library = Store.LoadAll();
            Cache.Set(library, tick, libraryVersion, null);
            return CopyPresets(library);
        }

        public static SchedulePreset? TryLoadById(string id)
        {
            if (TryGetLocalConfig(out SaveScheduleConfig config))
            {
                return ToPreset(SaveScheduleConfigRules.FindPresetCopy(config, id));
            }
            return ToPreset(Store.TryLoadById(id));
        }

        public static SchedulePreset? TryLoad(string path)
        {
            return ToPreset(Store.TryLoad(path));
        }

        public static bool Save(SchedulePreset? preset)
        {
            SchedulePresetData? data = ToData(preset);
            if (data == null)
            {
                return false;
            }
            if (TryGetLocalConfig(out SaveScheduleConfig config))
            {
                bool saved = SaveScheduleConfigRules.UpsertPreset(config, data);
                if (saved)
                {
                    preset!.SchemaVersion = data.SchemaVersion;
                    preset.ModifiedUtc = data.ModifiedUtc;
                    NotifyLocalChanged();
                }
                return saved;
            }
            return SaveLibrary(preset);
        }

        public static bool Delete(string id)
        {
            AbysmalOrderedWorkGameComponent? component = LoadedComponent();
            if (component != null)
            {
                bool deleted = component.DeleteLocalSchedulePreset(id);
                if (deleted)
                {
                    NotifyLocalChanged();
                }
                return deleted;
            }
            return DeleteLibrary(id);
        }

        /// <summary>
        /// Converts the Config schedule model into the pure Core payload so the
        /// save-local container, global library store and snapshot service share
        /// one shape. Unknown slot defNames are preserved.
        /// </summary>
        public static SchedulePresetData? ToData(SchedulePreset? preset)
        {
            if (preset == null)
            {
                return null;
            }
            SchedulePresetData data = new SchedulePresetData
            {
                SchemaVersion = preset.SchemaVersion,
                Id = preset.Id ?? "",
                Name = preset.Name ?? "",
                ModifiedUtc = preset.ModifiedUtc ?? "",
                Slots = preset.Slots != null
                    ? new List<string>(preset.Slots)
                    : SchedulePresetData.NewSlots(),
                Mods = preset.Mods != null
                    ? new List<string>(preset.Mods)
                    : new List<string>(),
                SlotMods = preset.SlotMods != null
                    ? new List<int>(preset.SlotMods)
                    : SchedulePresetData.NewSlotMods()
            };
            data.Normalize();
            return data;
        }

        /// <summary>Converts the pure Core payload back into the Config model.</summary>
        public static SchedulePreset? ToPreset(SchedulePresetData? data)
        {
            if (data == null)
            {
                return null;
            }
            SchedulePreset preset = new SchedulePreset
            {
                SchemaVersion = data.SchemaVersion,
                Id = data.Id ?? "",
                Name = data.Name ?? "",
                ModifiedUtc = data.ModifiedUtc ?? "",
                Slots = data.Slots != null
                    ? new List<string>(data.Slots)
                    : SchedulePreset.NewSlots(),
                Mods = data.Mods != null
                    ? new List<string>(data.Mods)
                    : new List<string>(),
                SlotMods = data.SlotMods != null
                    ? new List<int>(data.SlotMods)
                    : SchedulePreset.NewSlotMods()
            };
            preset.Normalize();
            return preset;
        }

        private static List<SchedulePreset> CopyPresets(List<SchedulePresetData> data)
        {
            return data
                .Select(entry => ToPreset(entry.Clone()))
                .Where(preset => preset != null)
                .Select(preset => preset!)
                .ToList();
        }

        private static bool TryGetLocalConfig(out SaveScheduleConfig config)
        {
            AbysmalOrderedWorkGameComponent? component = LoadedComponent();
            if (component == null)
            {
                config = null!;
                return false;
            }
            config = component.LocalScheduleConfig;
            return true;
        }

        private static AbysmalOrderedWorkGameComponent? LoadedComponent()
        {
            if (Current.Game == null)
            {
                return null;
            }
            AbysmalOrderedWorkGameComponent? component =
                Current.Game.GetComponent<AbysmalOrderedWorkGameComponent>();
            if (component == null)
            {
                component = AbysmalOrderedWorkGameComponent.GetOrCreate();
            }
            return component;
        }
    }
}
