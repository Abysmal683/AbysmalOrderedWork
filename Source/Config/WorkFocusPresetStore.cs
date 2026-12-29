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
    /// Focus-preset storage facade. During a loaded game all normal operations
    /// read/write the save-local container in
    /// <see cref="AbysmalOrderedWorkGameComponent"/>; without a loaded game
    /// (menu/tests) they preserve the original global library behavior. The
    /// fixed global library folder/files stay available only through the
    /// explicit *Library methods (migration, export/import backend).
    /// </summary>
    public static class WorkFocusPresetStore
    {
        private static readonly FocusPresetJsonStore Store =
            new FocusPresetJsonStore(
                Path.Combine(WorkConfigStore.RootDirectory, "focus"),
                message => Log.Warning(message),
                message => Log.Error(message));

        private static readonly FocusPresetCache Cache = new FocusPresetCache();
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
                return TryGetLocalConfig(out SaveFocusConfig config)
                    ? config.Revision
                    : libraryVersion;
            }
        }

        public static bool UsingLocalFocusConfig
        {
            get { return TryGetLocalConfig(out _); }
        }

        /// <summary>Fixed global focus library folder (library/transfer tooling).</summary>
        public static string LibraryDirectoryPath
        {
            get { return Store.DirectoryPath; }
        }

        public static string LibraryPathFor(string id)
        {
            return Store.PathFor(id);
        }

        /// <summary>Compatibility alias for the global focus library folder.</summary>
        public static string DirectoryPath
        {
            get { return Store.DirectoryPath; }
        }

        public static string PathFor(string id)
        {
            return Store.PathFor(id);
        }

        // Explicit global library operations (migration / export-import backend).
        public static List<WorkFocusPreset> LoadLibraryAll()
        {
            return Store.LoadAll()
                .Select(data => ToPreset(data))
                .Where(preset => preset != null)
                .Select(preset => preset!)
                .ToList();
        }

        public static WorkFocusPreset? TryLoadLibraryById(string id)
        {
            return ToPreset(Store.TryLoadById(id));
        }

        public static bool SaveLibrary(WorkFocusPreset? preset)
        {
            FocusPresetData? data = ToData(preset);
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

        /// <summary>Save-local container for the focus transfer backend, or null without a game.</summary>
        public static SaveFocusConfig? TryGetLocalFocusConfig()
        {
            return TryGetLocalConfig(out SaveFocusConfig config) ? config : null;
        }

        /// <summary>Invalidation after the focus transfer service mutates the save-local container.</summary>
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

        public static List<WorkFocusPreset> LoadAll()
        {
            if (TryGetLocalConfig(out SaveFocusConfig config))
            {
                return new SaveFocusConfigLocalStore(config).LoadAll()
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

        public static List<WorkFocusPreset> LoadCached()
        {
            int tick = Find.TickManager != null ? Find.TickManager.TicksGame : 0;
            if (TryGetLocalConfig(out SaveFocusConfig config))
            {
                int version = config.Revision;
                List<FocusPresetData>? localHit = Cache.TryGet(tick, version, config);
                if (localHit != null)
                {
                    return CopyPresets(localHit);
                }
                List<FocusPresetData> loaded =
                    new SaveFocusConfigLocalStore(config).LoadAll();
                Cache.Set(loaded, tick, version, config);
                return CopyPresets(loaded);
            }

            List<FocusPresetData>? libraryHit = Cache.TryGet(tick, libraryVersion, null);
            if (libraryHit != null)
            {
                return CopyPresets(libraryHit);
            }
            List<FocusPresetData> library = Store.LoadAll();
            Cache.Set(library, tick, libraryVersion, null);
            return CopyPresets(library);
        }

        public static WorkFocusPreset? TryLoadById(string id)
        {
            if (TryGetLocalConfig(out SaveFocusConfig config))
            {
                return ToPreset(SaveFocusConfigRules.FindPresetCopy(config, id));
            }
            return ToPreset(Store.TryLoadById(id));
        }

        public static WorkFocusPreset? TryLoad(string path)
        {
            return ToPreset(Store.TryLoad(path));
        }

        public static bool Save(WorkFocusPreset preset)
        {
            FocusPresetData? data = ToData(preset);
            if (data == null)
            {
                return false;
            }
            if (TryGetLocalConfig(out SaveFocusConfig config))
            {
                bool saved = SaveFocusConfigRules.UpsertPreset(config, data);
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
                bool deleted = component.DeleteLocalFocusPreset(id);
                if (deleted)
                {
                    NotifyLocalChanged();
                }
                return deleted;
            }
            return DeleteLibrary(id);
        }

        /// <summary>
        /// Converts the Config focus model into the pure Core payload so the
        /// save-local container, global library store and snapshot service share
        /// one shape. Unknown WorkType defNames are preserved.
        /// </summary>
        public static FocusPresetData? ToData(WorkFocusPreset? preset)
        {
            if (preset == null)
            {
                return null;
            }
            List<List<string>> slots = new List<List<string>>(FocusPresetData.SlotCount);
            for (int hour = 0; hour < FocusPresetData.SlotCount; hour++)
            {
                List<string> source = preset.Slots != null
                        && hour < preset.Slots.Count
                        && preset.Slots[hour] != null
                    ? preset.Slots[hour]
                    : new List<string>();
                slots.Add(new List<string>(source));
            }
            FocusPresetData data = new FocusPresetData
            {
                SchemaVersion = preset.SchemaVersion,
                Id = preset.Id ?? "",
                Name = preset.Name ?? "",
                ModifiedUtc = preset.ModifiedUtc ?? "",
                Slots = slots
            };
            data.Normalize();
            return data;
        }

        /// <summary>Converts the pure Core payload back into the Config model.</summary>
        public static WorkFocusPreset? ToPreset(FocusPresetData? data)
        {
            if (data == null)
            {
                return null;
            }
            List<List<string>> slots = new List<List<string>>(FocusPresetData.SlotCount);
            for (int hour = 0; hour < FocusPresetData.SlotCount; hour++)
            {
                List<string> source = data.Slots != null
                        && hour < data.Slots.Count
                        && data.Slots[hour] != null
                    ? data.Slots[hour]
                    : new List<string>();
                slots.Add(new List<string>(source));
            }
            WorkFocusPreset preset = new WorkFocusPreset
            {
                SchemaVersion = data.SchemaVersion,
                Id = data.Id ?? "",
                Name = data.Name ?? "",
                ModifiedUtc = data.ModifiedUtc ?? "",
                Slots = slots
            };
            preset.Normalize();
            return preset;
        }

        private static List<WorkFocusPreset> CopyPresets(List<FocusPresetData> data)
        {
            return data
                .Select(entry => ToPreset(entry.Clone()))
                .Where(preset => preset != null)
                .Select(preset => preset!)
                .ToList();
        }

        private static bool TryGetLocalConfig(out SaveFocusConfig config)
        {
            AbysmalOrderedWorkGameComponent? component = LoadedComponent();
            if (component == null)
            {
                config = null!;
                return false;
            }
            config = component.LocalFocusConfig;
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
