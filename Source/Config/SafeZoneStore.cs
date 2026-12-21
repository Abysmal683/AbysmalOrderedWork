using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using OrderedWork.Core;
using Verse;

namespace OrderedWork.Config
{
    /// <summary>
    /// Global safe-zone order stored as logical zone names (up to five, schema 3)
    /// in the shared OrderedWork config folder. Schema 1 (global keys) and schema 2
    /// (per-map key lists) migrate to names on load; an absent file means unset
    /// (default Home) while a stored empty name list stays explicit empty.
    /// </summary>
    public static class SafeZoneStore
    {
        public const int CurrentSchemaVersion = 3;
        private const string FileName = "safe-zones.json";

        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        private static bool loaded;
        private static List<string>? storedNames;

        public sealed class SafeZoneConfig
        {
            public int SchemaVersion { get; set; } = CurrentSchemaVersion;
            // Schema 3: global logical zone names in priority order.
            public List<string>? Names { get; set; }
            // Legacy schema 2 per-map lists; read only for migration.
            public List<SafeZoneMapList>? Maps { get; set; }
            // Legacy schema 1 global entry list; read only for migration.
            public List<SafeZoneEntry>? Entries { get; set; }
        }

        public static int Version { get; private set; }

        public static string ConfigPath
        {
            get { return Path.Combine(WorkConfigStore.RootDirectory, FileName); }
        }

        /// <summary>
        /// Stored name list, or null when the file/list is unset (default Home).
        /// </summary>
        private static List<string>? LoadStoredNames()
        {
            try
            {
                string path = ConfigPath;
                if (!File.Exists(path))
                {
                    return null;
                }
                SafeZoneConfig? config = JsonSerializer.Deserialize<SafeZoneConfig>(
                    File.ReadAllText(path), JsonOptions);
                if (config == null || config.SchemaVersion < 1
                    || config.SchemaVersion > CurrentSchemaVersion)
                {
                    Log.Warning("[Ordered Work] Ignoring safe-zone config with unsupported schema: "
                        + path);
                    return null;
                }
                if (config.SchemaVersion == 3)
                {
                    return config.Names == null
                        ? null
                        : SafeZoneRules.NormalizeNames(config.Names);
                }
                Dictionary<string, string> legacyNames =
                    ZoneDefinitionStore.LegacyKeyToNameMap();
                if (config.SchemaVersion == 2)
                {
                    return SafeZoneRules.MigrateMapLists(config.Maps, legacyNames);
                }
                return config.Entries == null
                    ? null
                    : SafeZoneRules.MigrateLegacyNames(
                        EntriesToKeys(config.Entries), legacyNames);
            }
            catch (Exception exception)
            {
                Log.Warning("[Ordered Work] Could not read safe-zone config: "
                    + exception.Message);
                return null;
            }
        }

        private static IEnumerable<string> EntriesToKeys(List<SafeZoneEntry> entries)
        {
            foreach (SafeZoneEntry entry in entries)
            {
                if (entry != null)
                {
                    yield return entry.Key ?? "";
                }
            }
        }

        private static List<string>? CachedStoredNames()
        {
            if (!loaded)
            {
                storedNames = LoadStoredNames();
                loaded = true;
            }
            return storedNames;
        }

        /// <summary>Effective global names: default [Home] when unset, explicit empty stays empty.</summary>
        public static List<string> CopyEffectiveNames()
        {
            return SafeZoneRules.EffectiveNames(CachedStoredNames());
        }

        public static bool SaveNames(IEnumerable<string>? names)
        {
            List<string> normalized = SafeZoneRules.NormalizeNames(names);
            SafeZoneConfig config = new SafeZoneConfig
            {
                SchemaVersion = CurrentSchemaVersion,
                Names = normalized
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
                storedNames = normalized;
                loaded = true;
                Version++;
                return true;
            }
            catch (Exception exception)
            {
                Log.Error("[Ordered Work] Could not write safe-zone config: " + exception);
                return false;
            }
        }

        /// <summary>
        /// Follows an area rename in the stored global name list; writes only when
        /// the old name is stored.
        /// </summary>
        public static bool RenameName(string? oldName, string? newName)
        {
            List<string>? stored = CachedStoredNames();
            string oldTrimmed = (oldName ?? "").Trim();
            string newTrimmed = (newName ?? "").Trim();
            if (stored == null || oldTrimmed.Length == 0 || newTrimmed.Length == 0
                || string.Equals(oldTrimmed, newTrimmed, StringComparison.OrdinalIgnoreCase)
                || !SafeZoneRules.ContainsName(stored, oldTrimmed))
            {
                return false;
            }
            return SaveNames(SafeZoneRules.RenameName(stored, oldTrimmed, newTrimmed));
        }
    }
}
