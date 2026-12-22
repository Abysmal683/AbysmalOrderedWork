using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using OrderedWork.Core;
using OrderedWork.Data;
using Verse;

namespace OrderedWork.Config
{
    /// <summary>
    /// Per-save safe-zone order stored as logical zone names (up to five).
    /// Names live in the save's OrderedWorkGameComponent. The legacy shared JSON
    /// (schema 3 names / schema 2 maps / schema 1 entries) is read only once for
    /// saves without per-save data to migrate into that save, and is never written
    /// again, so different saves no longer share the list.
    /// </summary>
    public static class SafeZoneStore
    {
        // Legacy shared config schema read only for one-time migration.
        public const int CurrentSchemaVersion = 3;
        private const string LegacyFileName = "safe-zones.json";

        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        private static int version;

        public sealed class SafeZoneConfig
        {
            public int SchemaVersion { get; set; } = CurrentSchemaVersion;
            // Schema 3: logical zone names in priority order.
            public List<string>? Names { get; set; }
            // Legacy schema 2 per-map lists; read only for migration.
            public List<SafeZoneMapList>? Maps { get; set; }
            // Legacy schema 1 global entry list; read only for migration.
            public List<SafeZoneEntry>? Entries { get; set; }
        }

        public static int Version => version;

        private static string LegacyConfigPath
        {
            get { return Path.Combine(WorkConfigStore.RootDirectory, LegacyFileName); }
        }

        /// <summary>Bumps the store revision so UI caches refresh after game changes.</summary>
        public static void NotifyGameContextChanged()
        {
            version++;
        }

        /// <summary>
        /// S34: copies the legacy global safe-zone names into the current save once.
        /// The component flag persists with the save, so clearing the list later does
        /// not re-migrate or read another save's data.
        /// </summary>
        public static void EnsureInitialized(OrderedWorkGameComponent? component)
        {
            if (component == null || component.safeZoneNamesInitialized)
            {
                return;
            }
            List<string>? legacy = LoadLegacyStoredNames();
            component.safeZoneNames = SafeZoneRules.ResolveSavedNames(
                false, null, legacy);
            component.safeZoneNamesInitialized = true;
            version++;
        }

        /// <summary>
        /// Legacy stored name list, or null when the legacy file/list is unset
        /// (which resolves to the default [Home] during migration).
        /// </summary>
        private static List<string>? LoadLegacyStoredNames()
        {
            try
            {
                string path = LegacyConfigPath;
                if (!File.Exists(path))
                {
                    return null;
                }
                SafeZoneConfig? config = JsonSerializer.Deserialize<SafeZoneConfig>(
                    File.ReadAllText(path), JsonOptions);
                if (config == null || config.SchemaVersion < 1
                    || config.SchemaVersion > CurrentSchemaVersion)
                {
                    Log.Warning("[Ordered Work] Ignoring legacy safe-zone config with unsupported schema: "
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
                Log.Warning("[Ordered Work] Could not read legacy safe-zone config: "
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

        /// <summary>Effective names for this save: default [Home] when unset, explicit empty stays empty.</summary>
        public static List<string> CopyEffectiveNames()
        {
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            if (component == null)
            {
                return SafeZoneRules.DefaultNames();
            }
            EnsureInitialized(component);
            return SafeZoneRules.ResolveSavedNames(true, component.safeZoneNames, null);
        }

        /// <summary>Stores the normalized safe-zone names in the current save only.</summary>
        public static bool SaveNames(IEnumerable<string>? names)
        {
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            if (component == null)
            {
                return false;
            }
            component.safeZoneNames = SafeZoneRules.NormalizeNames(names);
            component.safeZoneNamesInitialized = true;
            version++;
            return true;
        }

        /// <summary>
        /// Follows an area rename in this save's stored name list; writes only when
        /// the old name is stored.
        /// </summary>
        public static bool RenameName(string? oldName, string? newName)
        {
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            if (component == null)
            {
                return false;
            }
            EnsureInitialized(component);
            string oldTrimmed = (oldName ?? "").Trim();
            string newTrimmed = (newName ?? "").Trim();
            if (oldTrimmed.Length == 0 || newTrimmed.Length == 0
                || string.Equals(oldTrimmed, newTrimmed, StringComparison.OrdinalIgnoreCase)
                || !SafeZoneRules.ContainsName(component.safeZoneNames, oldTrimmed))
            {
                return false;
            }
            return SaveNames(SafeZoneRules.RenameName(component.safeZoneNames,
                oldTrimmed, newTrimmed));
        }
    }
}
