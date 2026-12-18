using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using OrderedWork.Core;
using Verse;

namespace OrderedWork.Config
{
    /// <summary>
    /// Global safe-zone order stored in the shared OrderedWork config folder.
    /// The list holds up to five ZoneDefinition keys and is normalized on load
    /// and save; the cache avoids per-frame disk reads.
    /// </summary>
    public static class SafeZoneStore
    {
        public const int CurrentSchemaVersion = 1;
        private const string FileName = "safe-zones.json";

        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true
        };

        private static List<SafeZoneEntry>? cached;

        public sealed class SafeZoneConfig
        {
            public int SchemaVersion { get; set; } = CurrentSchemaVersion;
            public List<SafeZoneEntry> Entries { get; set; } = new List<SafeZoneEntry>();
        }

        public static int Version { get; private set; }

        public static string ConfigPath
        {
            get { return Path.Combine(WorkConfigStore.RootDirectory, FileName); }
        }

        public static List<SafeZoneEntry> LoadAll()
        {
            try
            {
                string path = ConfigPath;
                if (!File.Exists(path))
                {
                    return new List<SafeZoneEntry>();
                }
                SafeZoneConfig? config = JsonSerializer.Deserialize<SafeZoneConfig>(
                    File.ReadAllText(path), JsonOptions);
                if (config == null || config.SchemaVersion < 1
                    || config.SchemaVersion > CurrentSchemaVersion)
                {
                    Log.Warning("[Ordered Work] Ignoring safe-zone config with unsupported schema: "
                        + path);
                    return new List<SafeZoneEntry>();
                }
                return SafeZoneRules.NormalizeEntries(config.Entries);
            }
            catch (Exception exception)
            {
                Log.Warning("[Ordered Work] Could not read safe-zone config: "
                    + exception.Message);
                return new List<SafeZoneEntry>();
            }
        }

        public static List<SafeZoneEntry> Load()
        {
            return LoadAll();
        }

        public static List<SafeZoneEntry> LoadCached()
        {
            if (cached != null)
            {
                return cached;
            }
            cached = LoadAll();
            return cached;
        }

        public static List<SafeZoneEntry> CopyCached()
        {
            return SafeZoneRules.NormalizeEntries(LoadCached());
        }

        public static void InvalidateCache()
        {
            cached = null;
        }

        public static bool SaveAll(IEnumerable<SafeZoneEntry>? entries)
        {
            SafeZoneConfig config = new SafeZoneConfig
            {
                SchemaVersion = CurrentSchemaVersion,
                Entries = SafeZoneRules.NormalizeEntries(entries)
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
                cached = SafeZoneRules.NormalizeEntries(config.Entries);
                Version++;
                return true;
            }
            catch (Exception exception)
            {
                Log.Error("[Ordered Work] Could not write safe-zone config: " + exception);
                return false;
            }
        }

        public static bool Save(IEnumerable<SafeZoneEntry>? entries)
        {
            return SaveAll(entries);
        }
    }
}
