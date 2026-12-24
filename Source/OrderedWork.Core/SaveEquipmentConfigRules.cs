using System;
using System.Collections.Generic;
using System.Linq;

namespace OrderedWork.Core
{
    /// <summary>
    /// Pure rules for the per-save equipment configuration: deep copy with
    /// normalization, WorkType assignment map operations and the one-time copy
    /// migration/seeding from the global library and active profile. Sources are
    /// never mutated. WorkType keys follow the existing exact defName convention
    /// (ordinal, trimmed), matching <c>WorkConfigProfile.WorkTypes</c>.
    /// </summary>
    public static class SaveEquipmentConfigRules
    {
        public static bool ShouldSeedFromSource(bool initialized)
        {
            return !initialized;
        }

        public static bool ShouldSeedFromSource(SaveEquipmentConfig? config)
        {
            return config == null || !config.Initialized;
        }

        /// <summary>
        /// Deep-copies the source sets and normalizes the copies through
        /// <see cref="EquipmentSet.Normalize"/> semantics. Unknown defNames are
        /// kept because normalization never queries the DefDatabase. Duplicate
        /// set ids are dropped deterministically (first wins).
        /// </summary>
        public static List<EquipmentSet> CopySets(IEnumerable<EquipmentSet>? sourceSets)
        {
            List<EquipmentSet> result = new List<EquipmentSet>();
            if (sourceSets == null)
            {
                return result;
            }
            HashSet<string> seenIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (EquipmentSet? source in sourceSets)
            {
                if (source == null)
                {
                    continue;
                }
                EquipmentSet copy = source.Clone();
                copy.Normalize();
                if (!seenIds.Add(copy.Id))
                {
                    continue;
                }
                result.Add(copy);
            }
            return result;
        }

        /// <summary>
        /// Copies non-empty WorkType assignment links (raw WorkType defName ->
        /// EquipmentSetId, projected from the active global profile).
        /// Only non-blank links are copied; unknown set ids are preserved as text
        /// (no crash, no filtering by the local set list).
        /// </summary>
        public static Dictionary<string, string> CopyWorkTypeMap(
            IDictionary<string, string>? workTypeAssignments)
        {
            return NormalizeWorkTypeMap(workTypeAssignments);
        }

        /// <summary>
        /// Builds a fresh initialized local config copied from the source library
        /// and profile. Used for existing-save migration and new-save seeding
        /// (copy all for now; T10 adds per-system auto-import settings).
        /// </summary>
        public static SaveEquipmentConfig CreateFromSource(
            IEnumerable<EquipmentSet>? sourceSets,
            IDictionary<string, string>? workTypeAssignments,
            bool initialized = true)
        {
            SaveEquipmentConfig config = new SaveEquipmentConfig
            {
                SchemaVersion = SaveEquipmentConfig.CurrentSchemaVersion,
                Initialized = initialized,
                EquipmentSets = CopySets(sourceSets),
                WorkTypeEquipmentSetMap = CopyWorkTypeMap(workTypeAssignments)
            };
            Normalize(config);
            return config;
        }

        /// <summary>
        /// Migration decision rule. A saved config with the marker already set is
        /// kept and normalized in place (never re-synced, even when the global
        /// library/profile changed); an absent or unmarked config is copied once
        /// from the supplied source and marked initialized.
        /// </summary>
        public static SaveEquipmentConfig MigrateIfNeeded(
            SaveEquipmentConfig? saved,
            IEnumerable<EquipmentSet>? sourceSets,
            IDictionary<string, string>? workTypeAssignments)
        {
            if (saved != null && saved.Initialized)
            {
                Normalize(saved);
                return saved;
            }
            return CreateFromSource(sourceSets, workTypeAssignments, initialized: true);
        }

        public static void Normalize(SaveEquipmentConfig? config)
        {
            if (config == null)
            {
                return;
            }
            if (config.SchemaVersion < SaveEquipmentConfig.CurrentSchemaVersion)
            {
                config.SchemaVersion = SaveEquipmentConfig.CurrentSchemaVersion;
            }

            List<EquipmentSet> sets = new List<EquipmentSet>();
            if (config.EquipmentSets != null)
            {
                HashSet<string> seenIds = new HashSet<string>(StringComparer.Ordinal);
                foreach (EquipmentSet? set in config.EquipmentSets)
                {
                    if (set == null)
                    {
                        continue;
                    }
                    set.Normalize();
                    if (seenIds.Add(set.Id))
                    {
                        sets.Add(set);
                    }
                }
            }
            config.EquipmentSets = sets;
            config.WorkTypeEquipmentSetMap = NormalizeWorkTypeMap(config.WorkTypeEquipmentSetMap);
        }

        /// <summary>
        /// Normalizes the assignment map deterministically: keys/values trimmed,
        /// blank entries dropped, entries ordered by ordinal key and collisions
        /// resolved deterministically. The returned map uses ordinal comparison.
        /// </summary>
        public static Dictionary<string, string> NormalizeWorkTypeMap(
            IDictionary<string, string>? map)
        {
            Dictionary<string, string> result =
                new Dictionary<string, string>(StringComparer.Ordinal);
            if (map == null)
            {
                return result;
            }
            List<KeyValuePair<string, string>> sorted = map
                .OrderBy(entry => (entry.Key ?? "").Trim(), StringComparer.Ordinal)
                .ThenBy(entry => entry.Key ?? "", StringComparer.Ordinal)
                .ToList();
            foreach (KeyValuePair<string, string> entry in sorted)
            {
                string workType = (entry.Key ?? "").Trim();
                string setId = (entry.Value ?? "").Trim();
                if (workType.Length == 0 || setId.Length == 0)
                {
                    continue;
                }
                result[workType] = setId;
            }
            return result;
        }

        public static string? LookupWorkTypeSetId(
            SaveEquipmentConfig? config,
            string? workTypeDefName)
        {
            if (config == null)
            {
                return null;
            }
            string workType = (workTypeDefName ?? "").Trim();
            IReadOnlyDictionary<string, string>? map = config.WorkTypeEquipmentSetMap;
            if (map == null || workType.Length == 0)
            {
                return null;
            }
            string? setId;
            if (!map.TryGetValue(workType, out setId) || string.IsNullOrWhiteSpace(setId))
            {
                return null;
            }
            return setId.Trim();
        }

        public static bool SetWorkTypeSetId(
            SaveEquipmentConfig? config,
            string? workTypeDefName,
            string? equipmentSetId)
        {
            if (config == null)
            {
                return false;
            }
            config.WorkTypeEquipmentSetMap ??= new Dictionary<string, string>(
                StringComparer.Ordinal);
            string workType = (workTypeDefName ?? "").Trim();
            if (workType.Length == 0)
            {
                return false;
            }
            string setId = (equipmentSetId ?? "").Trim();
            if (setId.Length == 0)
            {
                return RemoveWorkTypeSetId(config, workType);
            }
            string? existing;
            if (config.WorkTypeEquipmentSetMap.TryGetValue(workType, out existing)
                && string.Equals((existing ?? "").Trim(), setId, StringComparison.Ordinal))
            {
                return false;
            }
            config.WorkTypeEquipmentSetMap[workType] = setId;
            return true;
        }

        public static bool RemoveWorkTypeSetId(
            SaveEquipmentConfig? config,
            string? workTypeDefName)
        {
            string workType = (workTypeDefName ?? "").Trim();
            if (config == null
                || config.WorkTypeEquipmentSetMap == null
                || workType.Length == 0)
            {
                return false;
            }
            return config.WorkTypeEquipmentSetMap.Remove(workType);
        }
    }
}
