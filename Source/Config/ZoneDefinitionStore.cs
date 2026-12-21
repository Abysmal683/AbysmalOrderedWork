using System;
using System.Collections.Generic;
using System.IO;
using OrderedWork.Core;
using Verse;

namespace OrderedWork.Config
{
    /// <summary>
    /// Legacy read-only zone definitions (key, label, color) from old saves/configs.
    /// New zone identity is per-map RimWorld areas; this store is only read for
    /// backward-compatible key-to-label resolution and schema 1/2 safe-zone migration.
    /// Nothing writes new definitions.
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

        /// <summary>Legacy definition key to label map used only for save migration.</summary>
        public static Dictionary<string, string> LegacyKeyToNameMap()
        {
            Dictionary<string, string> result = new Dictionary<string, string>(
                StringComparer.OrdinalIgnoreCase);
            foreach (ZoneDefinition definition in LoadCached())
            {
                if (definition == null)
                {
                    continue;
                }
                string key = (definition.Key ?? "").Trim();
                string label = (definition.Label ?? "").Trim();
                if (key.Length > 0 && label.Length > 0)
                {
                    result[key] = label;
                }
            }
            return result;
        }

        private static string NormalizeId(string key)
        {
            return AtomicJsonRecordStore<ZoneDefinition>.SanitizeFileName(
                ZonePolicyRules.NormalizeKey(key), Guid.NewGuid().ToString("N"), false);
        }
    }
}
