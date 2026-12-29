using System;
using System.Collections.Generic;
using System.IO;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Data;
using AbysmalOrderedWork.Services;
using Verse;

namespace AbysmalOrderedWork.Config
{
    /// <summary>
    /// Equipment-set storage facade. During a loaded game all normal operations
    /// read/write the save-local container in AbysmalOrderedWorkGameComponent; without a
    /// loaded game (menu/tests) they preserve the original global library behavior.
    /// The global library folder/files stay available only through the explicit
    /// *Library methods (migration, export/import backend).
    /// </summary>
    public static class EquipmentSetStore
    {
        private static readonly EquipmentSetJsonStore Store = new EquipmentSetJsonStore(
            Path.Combine(WorkConfigStore.RootDirectory, "EquipmentSets"),
            message => Log.Warning(message),
            message => Log.Error(message));

        private static readonly EquipmentSetCache Cache = new EquipmentSetCache();
        private static int libraryVersion;

        /// <summary>
        /// Revision used by UI caches. In a loaded game it follows the save-local
        /// container revision (bumped on save/delete/import/map changes); without
        /// a loaded game it tracks the global library.
        /// </summary>
        public static int Version
        {
            get
            {
                return TryGetLocalConfig(out SaveEquipmentConfig config)
                    ? config.Revision
                    : libraryVersion;
            }
        }

        public static bool UsingLocalEquipmentConfig
        {
            get { return TryGetLocalConfig(out _); }
        }

        /// <summary>Global library folder (kept for library/export tooling).</summary>
        public static string LibraryDirectoryPath
        {
            get { return Store.DirectoryPath; }
        }

        public static string LibraryPathFor(string id)
        {
            return Store.PathFor(id);
        }

        /// <summary>Compatibility alias for the global library folder.</summary>
        public static string DirectoryPath
        {
            get { return Store.DirectoryPath; }
        }

        public static string PathFor(string id)
        {
            return Store.PathFor(id);
        }

        // Explicit global library operations (migration / T6 export-import backend).
        public static List<EquipmentSet> LoadLibraryAll()
        {
            return Store.LoadAll();
        }

        public static EquipmentSet? TryLoadLibraryById(string id)
        {
            return Store.TryLoadById(id);
        }

        public static bool SaveLibrary(EquipmentSet? set)
        {
            bool saved = Store.Save(set);
            if (saved)
            {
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

        /// <summary>T6: save-local container for the export/import backend, or null without a game.</summary>
        public static SaveEquipmentConfig? TryGetLocalEquipmentConfig()
        {
            return TryGetLocalConfig(out SaveEquipmentConfig config) ? config : null;
        }

        /// <summary>T6: invalidation after the transfer service mutates the save-local container.</summary>
        public static void NotifyLocalChanged()
        {
            NotifyLocalMutation();
        }

        public static List<EquipmentSet> LoadAll()
        {
            if (TryGetLocalConfig(out SaveEquipmentConfig config))
            {
                return new SaveEquipmentConfigLocalStore(config).LoadAll();
            }
            return Store.LoadAll();
        }

        public static List<EquipmentSet> LoadCached()
        {
            int tick = Find.TickManager != null ? Find.TickManager.TicksGame : 0;
            if (TryGetLocalConfig(out SaveEquipmentConfig config))
            {
                int version = config.Revision;
                List<EquipmentSet>? localHit = Cache.TryGet(tick, version, config);
                if (localHit != null)
                {
                    return localHit;
                }
                List<EquipmentSet> loaded = new SaveEquipmentConfigLocalStore(config).LoadAll();
                Cache.Set(loaded, tick, version, config);
                return loaded;
            }

            List<EquipmentSet>? libraryHit = Cache.TryGet(tick, libraryVersion, null);
            if (libraryHit != null)
            {
                return libraryHit;
            }
            List<EquipmentSet> library = Store.LoadAll();
            Cache.Set(library, tick, libraryVersion, null);
            return library;
        }

        public static void InvalidateCache()
        {
            Cache.Invalidate();
        }

        /// <summary>
        /// Called from the game component lifecycle (constructor, LoadedGame,
        /// StartedNewGame) so a cached list from a previous save can never leak
        /// into the new game context.
        /// </summary>
        public static void NotifyGameContextChanged()
        {
            Cache.Invalidate();
        }

        public static EquipmentSet? TryLoadById(string id)
        {
            if (TryGetLocalConfig(out SaveEquipmentConfig config))
            {
                return new SaveEquipmentConfigLocalStore(config).TryLoadById(id);
            }
            return Store.TryLoadById(id);
        }

        public static EquipmentSet? TryLoad(string path)
        {
            return Store.TryLoad(path);
        }

        public static bool Save(EquipmentSet? set)
        {
            if (TryGetLocalConfig(out SaveEquipmentConfig config))
            {
                bool saved = new SaveEquipmentConfigLocalStore(config).Save(set);
                if (saved)
                {
                    NotifyLocalMutation();
                }
                return saved;
            }

            bool librarySaved = Store.Save(set);
            if (librarySaved)
            {
                libraryVersion++;
                InvalidateCache();
            }
            return librarySaved;
        }

        public static bool Delete(string id)
        {
            AbysmalOrderedWorkGameComponent? component = LoadedComponent();
            if (component != null)
            {
                bool deleted = component.DeleteLocalEquipmentSet(id);
                if (deleted)
                {
                    NotifyLocalMutation();
                }
                return deleted;
            }

            bool libraryDeleted = Store.Delete(id);
            if (libraryDeleted)
            {
                libraryVersion++;
                InvalidateCache();
            }
            return libraryDeleted;
        }

        public static string? ResolveWorkTypeSetId(string? workTypeDefName)
        {
            if (TryGetLocalConfig(out SaveEquipmentConfig config))
            {
                return SaveEquipmentConfigRules.ResolveWorkTypeSetId(config,
                    workTypeDefName);
            }
            string workType = (workTypeDefName ?? "").Trim();
            if (workType.Length == 0)
            {
                return null;
            }
            WorkConfigProfile? profile = WorkConfigStore.LoadCachedActive()?.Profile;
            if (profile?.WorkTypes == null
                || !profile.WorkTypes.TryGetValue(workType, out WorkTypeConfig? workConfig)
                || workConfig == null || string.IsNullOrWhiteSpace(workConfig.EquipmentSetId))
            {
                return null;
            }
            return workConfig.EquipmentSetId.Trim();
        }

        public static Dictionary<string, string> GetWorkTypeSetAssignments()
        {
            if (TryGetLocalConfig(out SaveEquipmentConfig config))
            {
                return SaveEquipmentConfigRules.ResolveWorkTypeAssignments(config);
            }
            WorkConfigProfile? profile = WorkConfigStore.LoadCachedActive()?.Profile;
            return profile?.EquipmentSetAssignments()
                ?? new Dictionary<string, string>(StringComparer.Ordinal);
        }

        public static bool SetLocalWorkTypeSetId(string? workTypeDefName,
            string? equipmentSetId)
        {
            if (!TryGetLocalConfig(out SaveEquipmentConfig config))
            {
                return false;
            }
            bool changed = SaveEquipmentConfigRules.SetWorkTypeSetId(config,
                workTypeDefName, equipmentSetId);
            if (changed)
            {
                NotifyLocalMutation();
            }
            return changed;
        }

        private static void NotifyLocalMutation()
        {
            InvalidateCache();
            EquipmentCatalogBuilder.Invalidate();
        }

        private static bool TryGetLocalConfig(out SaveEquipmentConfig config)
        {
            AbysmalOrderedWorkGameComponent? component = LoadedComponent();
            if (component == null)
            {
                config = null!;
                return false;
            }
            config = component.LocalEquipmentConfig;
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
