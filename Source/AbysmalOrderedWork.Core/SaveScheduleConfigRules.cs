using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace AbysmalOrderedWork.Core
{
    /// <summary>
    /// Result of resolving the new-save scheduler auto-import selection against
    /// the global scheduler library.
    /// </summary>
    public sealed class ScheduleNewSaveAutoImportResult
    {
        public List<string> ImportedNames { get; set; } = new List<string>();
        public List<string> MissingSelectedNames { get; set; } = new List<string>();
    }

    /// <summary>
    /// Pure rules for the per-save scheduler configuration: deep copy with
    /// structural normalization (unknown TimeAssignmentDef defNames are kept),
    /// local preset operations, and the one-time copy migration/seeding from the
    /// global scheduler library. Sources are never mutated.
    /// </summary>
    public static class SaveScheduleConfigRules
    {
        public static bool ShouldSeedFromSource(bool initialized)
        {
            return !initialized;
        }

        public static bool ShouldSeedFromSource(SaveScheduleConfig? config)
        {
            return config == null || !config.Initialized;
        }

        public static List<SchedulePresetData> CopyPresets(
            IEnumerable<SchedulePresetData?>? sourcePresets)
        {
            List<SchedulePresetData> result = new List<SchedulePresetData>();
            if (sourcePresets == null)
            {
                return result;
            }
            HashSet<string> seenIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (SchedulePresetData? source in sourcePresets)
            {
                if (source == null)
                {
                    continue;
                }
                SchedulePresetData copy = source.Clone();
                copy.SchemaVersion = SchedulePresetData.CurrentSchemaVersion;
                if (!seenIds.Add(copy.Id))
                {
                    continue;
                }
                result.Add(copy);
            }
            return result;
        }

        public static List<SchedulePresetData> LoadPresetCopies(SaveScheduleConfig? config)
        {
            return CopyPresets(config?.Presets)
                .OrderBy(preset => preset.Name ?? "", StringComparer.OrdinalIgnoreCase)
                .ThenBy(preset => preset.Id ?? "", StringComparer.Ordinal)
                .ToList();
        }

        public static SchedulePresetData? FindPresetCopy(SaveScheduleConfig? config,
            string? id)
        {
            string target = (id ?? "").Trim();
            if (config?.Presets == null || target.Length == 0)
            {
                return null;
            }
            foreach (SchedulePresetData? preset in config.Presets)
            {
                if (preset != null
                    && string.Equals(preset.Id, target, StringComparison.Ordinal))
                {
                    return preset.Clone();
                }
            }
            return null;
        }

        public static SchedulePresetData? FindPresetCopyByName(SaveScheduleConfig? config,
            string? name)
        {
            string target = (name ?? "").Trim();
            if (config?.Presets == null || target.Length == 0)
            {
                return null;
            }
            foreach (SchedulePresetData? preset in config.Presets)
            {
                if (preset != null
                    && string.Equals((preset.Name ?? "").Trim(), target,
                        StringComparison.Ordinal))
                {
                    return preset.Clone();
                }
            }
            return null;
        }

        public static bool UpsertPreset(SaveScheduleConfig? config,
            SchedulePresetData? preset, DateTime? utcNow = null)
        {
            if (config == null || preset == null)
            {
                return false;
            }
            preset.Normalize();
            preset.SchemaVersion = SchedulePresetData.CurrentSchemaVersion;
            DateTime now = utcNow ?? DateTime.UtcNow;
            preset.ModifiedUtc = now.ToString("yyyy-MM-dd HH:mm",
                CultureInfo.InvariantCulture);
            SchedulePresetData copy = preset.Clone();
            config.Presets ??= new List<SchedulePresetData>();
            for (int index = 0; index < config.Presets.Count; index++)
            {
                SchedulePresetData? existing = config.Presets[index];
                if (existing != null
                    && string.Equals(existing.Id, copy.Id, StringComparison.Ordinal))
                {
                    config.Presets[index] = copy;
                    MarkChanged(config);
                    return true;
                }
            }
            config.Presets.Add(copy);
            MarkChanged(config);
            return true;
        }

        public static bool DeletePreset(SaveScheduleConfig? config, string? id)
        {
            string target = (id ?? "").Trim();
            if (config?.Presets == null || target.Length == 0)
            {
                return false;
            }
            int removed = 0;
            for (int index = config.Presets.Count - 1; index >= 0; index--)
            {
                SchedulePresetData? preset = config.Presets[index];
                if (preset != null
                    && string.Equals(preset.Id, target, StringComparison.Ordinal))
                {
                    config.Presets.RemoveAt(index);
                    removed++;
                }
            }
            if (removed == 0)
            {
                return false;
            }
            MarkChanged(config);
            return true;
        }

        public static SaveScheduleConfig CreateFromSource(
            IEnumerable<SchedulePresetData?>? sourcePresets,
            bool initialized = true)
        {
            SaveScheduleConfig config = new SaveScheduleConfig
            {
                SchemaVersion = SaveScheduleConfig.CurrentSchemaVersion,
                Initialized = initialized,
                Presets = CopyPresets(sourcePresets)
            };
            Normalize(config);
            return config;
        }

        /// <summary>
        /// Migration decision rule. An initialized save config is kept and
        /// normalized in place (never re-synced, even when the global library
        /// changed); an absent or unmarked config is copied once from the
        /// supplied global presets and marked initialized.
        /// </summary>
        public static SaveScheduleConfig MigrateIfNeeded(
            SaveScheduleConfig? saved,
            IEnumerable<SchedulePresetData?>? sourcePresets)
        {
            if (saved != null && saved.Initialized)
            {
                Normalize(saved);
                return saved;
            }
            return CreateFromSource(sourcePresets, initialized: true);
        }

        /// <summary>
        /// Seeds a new save's local scheduler presets per the Scheduler
        /// auto-import settings: None copies nothing; List copies the selected
        /// exact preset names (missing ones reported); All copies every global
        /// preset. Copies preserve ids/names/slots/unknown defNames and never
        /// duplicate existing local ids.
        /// </summary>
        public static ScheduleNewSaveAutoImportResult SeedNewSaveFromAutoImport(
            SaveScheduleConfig? config,
            IEnumerable<SchedulePresetData?>? globalLibrary,
            AutoImportMode mode,
            IEnumerable<string>? selectedNames)
        {
            ScheduleNewSaveAutoImportResult result =
                new ScheduleNewSaveAutoImportResult();
            if (config == null)
            {
                return result;
            }
            Normalize(config);
            List<SchedulePresetData> library = CopyPresets(globalLibrary)
                .OrderBy(preset => preset.Name ?? "", StringComparer.OrdinalIgnoreCase)
                .ThenBy(preset => preset.Id ?? "", StringComparer.Ordinal)
                .ToList();
            List<string> availableNames = new List<string>();
            foreach (SchedulePresetData preset in library)
            {
                string name = (preset.Name ?? "").Trim();
                if (name.Length > 0 && !AutoImportRules.ContainsExact(availableNames, name))
                {
                    availableNames.Add(name);
                }
            }
            List<string> selected = AutoImportRules.ResolveSelection(
                mode, selectedNames, availableNames);
            bool addedAny = false;
            if (AutoImportRules.NormalizeMode(mode) == AutoImportMode.List)
            {
                foreach (string name in selected)
                {
                    if (!AutoImportRules.ContainsExact(availableNames, name))
                    {
                        if (!AutoImportRules.ContainsExact(result.MissingSelectedNames, name))
                        {
                            result.MissingSelectedNames.Add(name);
                        }
                        continue;
                    }
                    SchedulePresetData? source = library.FirstOrDefault(preset =>
                        string.Equals((preset.Name ?? "").Trim(), name,
                            StringComparison.Ordinal));
                    if (source == null)
                    {
                        continue;
                    }
                    if (FindPresetCopy(config, source.Id) != null)
                    {
                        continue;
                    }
                    config.Presets.Add(source.Clone());
                    addedAny = true;
                    if (!AutoImportRules.ContainsExact(result.ImportedNames, name))
                    {
                        result.ImportedNames.Add(name);
                    }
                }
            }
            else if (AutoImportRules.NormalizeMode(mode) == AutoImportMode.All)
            {
                foreach (SchedulePresetData source in library)
                {
                    if (FindPresetCopy(config, source.Id) != null)
                    {
                        continue;
                    }
                    config.Presets.Add(source.Clone());
                    addedAny = true;
                    string name = (source.Name ?? "").Trim();
                    if (name.Length > 0
                        && !AutoImportRules.ContainsExact(result.ImportedNames, name))
                    {
                        result.ImportedNames.Add(name);
                    }
                }
            }
            config.Initialized = true;
            config.SchemaVersion = SaveScheduleConfig.CurrentSchemaVersion;
            if (addedAny)
            {
                MarkChanged(config);
            }
            Normalize(config);
            return result;
        }

        public static void Normalize(SaveScheduleConfig? config)
        {
            if (config == null)
            {
                return;
            }
            if (config.SchemaVersion < SaveScheduleConfig.CurrentSchemaVersion)
            {
                config.SchemaVersion = SaveScheduleConfig.CurrentSchemaVersion;
            }
            List<SchedulePresetData> presets = new List<SchedulePresetData>();
            if (config.Presets != null)
            {
                HashSet<string> seenIds = new HashSet<string>(StringComparer.Ordinal);
                foreach (SchedulePresetData? preset in config.Presets)
                {
                    if (preset == null)
                    {
                        continue;
                    }
                    preset.Normalize();
                    if (seenIds.Add(preset.Id))
                    {
                        presets.Add(preset);
                    }
                }
            }
            config.Presets = presets;
        }

        internal static void MarkChanged(SaveScheduleConfig config)
        {
            config.BumpRevision();
        }
    }
}
