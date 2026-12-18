using System;
using System.Collections.Generic;
using System.IO;
using OrderedWork.Core;
using Verse;

namespace OrderedWork.Config
{
    /// <summary>
    /// Global zone definitions (logical key, label and color). One JSON file per
    /// definition under the shared OrderedWork config folder; the atomic record
    /// store owns file mechanics, schema gating and normalization.
    /// </summary>
    public static class ZoneDefinitionStore
    {
        private static readonly AtomicJsonRecordStore<ZoneDefinition> Store =
            new AtomicJsonRecordStore<ZoneDefinition>(
                Path.Combine(WorkConfigStore.RootDirectory, "zones"),
                definition => definition.SchemaVersion,
                1,
                ZoneDefinition.CurrentSchemaVersion,
                definition => definition.Normalize(),
                definition =>
                {
                    definition.SchemaVersion = ZoneDefinition.CurrentSchemaVersion;
                    definition.ModifiedUtc = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm");
                },
                (definition, path) =>
                {
                    if (string.IsNullOrEmpty(definition.ModifiedUtc))
                    {
                        definition.ModifiedUtc = File.GetLastWriteTime(path).ToString("yyyy-MM-dd HH:mm");
                    }
                },
                definition => definition.Key,
                NormalizeId,
                definition => definition.Label,
                false,
                message => Log.Warning(message),
                message => Log.Error(message));

        private static List<ZoneDefinition>? cached;
        private static int cachedTick = -1;

        public static int Version { get; private set; }

        public static string DirectoryPath
        {
            get { return Store.DirectoryPath; }
        }

        public static string PathFor(string key)
        {
            return Store.PathFor(key);
        }

        public static List<ZoneDefinition> LoadAll()
        {
            return Store.LoadAll();
        }

        public static List<ZoneDefinition> LoadCached()
        {
            int tick = Find.TickManager != null ? Find.TickManager.TicksGame : 0;
            if (cached != null && cachedTick >= 0 && tick >= cachedTick && tick - cachedTick < 250)
            {
                return cached;
            }
            cached = Store.LoadAll();
            cachedTick = tick;
            return cached;
        }

        public static void InvalidateCache()
        {
            cached = null;
            cachedTick = -1;
        }

        public static ZoneDefinition? TryLoadByKey(string key)
        {
            return Store.TryLoadById(key);
        }

        public static bool Save(ZoneDefinition? definition)
        {
            if (definition == null)
            {
                return false;
            }
            bool saved = Store.Save(definition);
            if (saved)
            {
                InvalidateCache();
                Version++;
            }
            return saved;
        }

        public static bool Delete(string key)
        {
            bool deleted = Store.Delete(key);
            if (deleted)
            {
                InvalidateCache();
                Version++;
            }
            return deleted;
        }

        private static string NormalizeId(string key)
        {
            return AtomicJsonRecordStore<ZoneDefinition>.SanitizeFileName(
                ZonePolicyRules.NormalizeKey(key), Guid.NewGuid().ToString("N"), false);
        }
    }
}
