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
    /// backward-compatible key-to-label binding resolution. Nothing writes new
    /// definitions. R48 S77: safe-zone migration no longer reads this store.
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

        private static string NormalizeId(string key)
        {
            return AtomicJsonRecordStore<ZoneDefinition>.SanitizeFileName(
                ZonePolicyRules.NormalizeKey(key), Guid.NewGuid().ToString("N"), false);
        }
    }
}
