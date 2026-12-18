using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using OrderedWork.Core;
using Verse;

namespace OrderedWork.Config
{
    /// <summary>
    /// Safe-zone orders stored per map name in the shared OrderedWork config folder.
    /// Each map name owns up to five ZoneDefinition keys; other map names never
    /// inherit an entry, and maps with the same name share the stored list. The cache
    /// avoids per-frame disk reads.
    /// </summary>
    public static class SafeZoneStore
    {
        public const int CurrentSchemaVersion = 2;
        private const string FileName = "safe-zones.json";

        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true
        };

        private static List<SafeZoneMapList>? cached;

        public sealed class SafeZoneConfig
        {
            public int SchemaVersion { get; set; } = CurrentSchemaVersion;
            public List<SafeZoneMapList> Maps { get; set; } = new List<SafeZoneMapList>();
            // Legacy schema 1 global list. Read only for migration; never reused per map.
            public List<SafeZoneEntry> Entries { get; set; } = new List<SafeZoneEntry>();
        }

        public static int Version { get; private set; }

        public static string ConfigPath
        {
            get { return Path.Combine(WorkConfigStore.RootDirectory, FileName); }
        }

        public static List<SafeZoneMapList> LoadAll()
        {
            try
            {
                string path = ConfigPath;
                if (!File.Exists(path))
                {
                    return new List<SafeZoneMapList>();
                }
                SafeZoneConfig? config = JsonSerializer.Deserialize<SafeZoneConfig>(
                    File.ReadAllText(path), JsonOptions);
                if (config == null || config.SchemaVersion < 1
                    || config.SchemaVersion > CurrentSchemaVersion)
                {
                    Log.Warning("[Ordered Work] Ignoring safe-zone config with unsupported schema: "
                        + path);
                    return new List<SafeZoneMapList>();
                }
                if (config.SchemaVersion < 2)
                {
                    return MigrateLegacy(config.Entries);
                }
                return SafeZoneRules.NormalizeMapLists(config.Maps);
            }
            catch (Exception exception)
            {
                Log.Warning("[Ordered Work] Could not read safe-zone config: "
                    + exception.Message);
                return new List<SafeZoneMapList>();
            }
        }

        private static List<SafeZoneMapList> MigrateLegacy(List<SafeZoneEntry>? legacyEntries)
        {
            List<SafeZoneEntry> entries = SafeZoneRules.NormalizeEntries(legacyEntries);
            if (entries.Count == 0)
            {
                return new List<SafeZoneMapList>();
            }
            string mapName = "";
            try
            {
                mapName = SafeZoneRules.NormalizeMapName(Find.CurrentMap?.ToString());
            }
            catch (Exception)
            {
                mapName = "";
            }
            if (mapName.Length == 0)
            {
                // No concrete map name is available: keep the old list unmapped
                // instead of leaking it into every map.
                return new List<SafeZoneMapList>();
            }
            return SafeZoneRules.NormalizeMapLists(new[]
            {
                new SafeZoneMapList { MapName = mapName, Entries = entries }
            });
        }

        public static List<SafeZoneMapList> Load()
        {
            return LoadAll();
        }

        public static List<SafeZoneMapList> LoadCached()
        {
            if (cached != null)
            {
                return cached;
            }
            cached = LoadAll();
            return cached;
        }

        public static List<SafeZoneMapList> CopyCached()
        {
            return SafeZoneRules.NormalizeMapLists(LoadCached());
        }

        public static List<SafeZoneEntry> CopyEntriesForMap(string? mapName)
        {
            return SafeZoneRules.EntriesForMap(LoadCached(), mapName);
        }

        public static void InvalidateCache()
        {
            cached = null;
        }

        public static bool SaveAll(IEnumerable<SafeZoneMapList>? maps)
        {
            SafeZoneConfig config = new SafeZoneConfig
            {
                SchemaVersion = CurrentSchemaVersion,
                Maps = SafeZoneRules.NormalizeMapLists(maps),
                Entries = new List<SafeZoneEntry>()
            };
            try
            {
                string path = ConfigPath;
                string? directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }
                string temp = path + ".tmp";
                File.WriteAllText(temp, JsonSerializer.Serialize(config, JsonOptions));
                if (File.Exists(path))
                {
                    File.Replace(temp, path, null);
                }
                else
                {
                    File.Move(temp, path);
                }
                cached = SafeZoneRules.NormalizeMapLists(config.Maps);
                Version++;
                return true;
            }
            catch (Exception exception)
            {
                Log.Error("[Ordered Work] Could not write safe-zone config: " + exception);
                return false;
            }
        }

        public static bool SaveMapEntries(string? mapName, IEnumerable<SafeZoneEntry>? entries)
        {
            string name = SafeZoneRules.NormalizeMapName(mapName);
            if (name.Length == 0)
            {
                return false;
            }
            List<SafeZoneMapList> maps = SafeZoneRules.WithMapEntries(CopyCached(), name,
                entries);
            return SaveAll(maps);
        }

        public static bool Save(IEnumerable<SafeZoneMapList>? maps)
        {
            return SaveAll(maps);
        }
    }
}
