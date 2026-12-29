using System;
using System.Collections.Generic;
using System.Linq;

namespace AbysmalOrderedWork.Core
{
    /// <summary>
    /// Result of resolving the new-save auto-import selection (Tags) against
    /// the global library and WorkType clothing template.
    /// </summary>
    public sealed class NewSaveAutoImportResult
    {
        public List<string> ImportedTagNames { get; set; } = new List<string>();
        public List<string> ReusedLocalTagNames { get; set; } = new List<string>();
        public List<string> MissingSelectedTagNames { get; set; } = new List<string>();
        public List<string> AppliedWorkTypes { get; set; } = new List<string>();
        public List<string> FallbackWorkTypes { get; set; } = new List<string>();
        public List<string> MissingTemplateTagNames { get; set; } = new List<string>();
    }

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
        /// Returns independent clones of the save-local sets. Edits to a loaded
        /// set never mutate the stored save container until saved explicitly.
        /// </summary>
        public static List<EquipmentSet> LoadSetCopies(SaveEquipmentConfig? config)
        {
            List<EquipmentSet> result = new List<EquipmentSet>();
            if (config?.EquipmentSets == null)
            {
                return result;
            }
            HashSet<string> seenIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (EquipmentSet? set in config.EquipmentSets)
            {
                if (set == null)
                {
                    continue;
                }
                EquipmentSet copy = set.Clone();
                copy.Normalize();
                if (!seenIds.Add(copy.Id))
                {
                    continue;
                }
                result.Add(copy);
            }
            return result
                .OrderBy(set => set.Name ?? "", StringComparer.OrdinalIgnoreCase)
                .ThenBy(set => set.Id ?? "", StringComparer.Ordinal)
                .ToList();
        }

        /// <summary>Returns a cloned save-local set by id, or null when absent.</summary>
        public static EquipmentSet? FindSetCopy(SaveEquipmentConfig? config, string? id)
        {
            string target = (id ?? "").Trim();
            if (config?.EquipmentSets == null || target.Length == 0)
            {
                return null;
            }
            foreach (EquipmentSet? set in config.EquipmentSets)
            {
                if (set != null && string.Equals(set.Id, target, StringComparison.Ordinal))
                {
                    EquipmentSet copy = set.Clone();
                    copy.Normalize();
                    return copy;
                }
            }
            return null;
        }

        /// <summary>
        /// Returns a cloned save-local set whose exact trimmed name matches, or
        /// null when absent. Comparisons are exact ordinal (no case folding).
        /// </summary>
        public static EquipmentSet? FindSetCopyByName(SaveEquipmentConfig? config, string? name)
        {
            string target = (name ?? "").Trim();
            if (config?.EquipmentSets == null || target.Length == 0)
            {
                return null;
            }
            foreach (EquipmentSet? set in config.EquipmentSets)
            {
                if (set != null
                    && string.Equals((set.Name ?? "").Trim(), target, StringComparison.Ordinal))
                {
                    EquipmentSet copy = set.Clone();
                    copy.Normalize();
                    return copy;
                }
            }
            return null;
        }

        /// <summary>
        /// Saves a set into the save-local container: normalizes and stamps the
        /// caller object like the JSON store did, then stores an independent copy
        /// by id (replace or append). Bumps the local revision on every save.
        /// </summary>
        public static bool UpsertSet(SaveEquipmentConfig? config, EquipmentSet? set)
        {
            if (config == null || set == null)
            {
                return false;
            }
            set.Normalize();
            set.SchemaVersion = EquipmentSet.CurrentSchemaVersion;
            set.ModifiedUtc = DateTime.UtcNow.ToString("o");
            EquipmentSet copy = set.Clone();
            copy.Normalize();
            config.EquipmentSets ??= new List<EquipmentSet>();
            for (int index = 0; index < config.EquipmentSets.Count; index++)
            {
                EquipmentSet? existing = config.EquipmentSets[index];
                if (existing != null
                    && string.Equals(existing.Id, copy.Id, StringComparison.Ordinal))
                {
                    config.EquipmentSets[index] = copy;
                    MarkChanged(config);
                    return true;
                }
            }
            config.EquipmentSets.Add(copy);
            MarkChanged(config);
            return true;
        }

        /// <summary>
        /// Deletes a save-local set and clears every WorkType map link that points
        /// to it. Missing ids and absent maps are a safe no-op.
        /// </summary>
        public static bool DeleteSet(SaveEquipmentConfig? config, string? id)
        {
            string target = (id ?? "").Trim();
            if (config == null || target.Length == 0)
            {
                return false;
            }
            int removed = 0;
            if (config.EquipmentSets != null)
            {
                for (int index = config.EquipmentSets.Count - 1; index >= 0; index--)
                {
                    EquipmentSet? set = config.EquipmentSets[index];
                    if (set != null
                        && string.Equals(set.Id, target, StringComparison.Ordinal))
                    {
                        config.EquipmentSets.RemoveAt(index);
                        removed++;
                    }
                }
            }
            if (removed == 0)
            {
                return false;
            }
            ClearWorkTypeAssignmentsForSet(config, target);
            MarkChanged(config);
            return true;
        }

        /// <summary>
        /// Clears WorkType map entries whose value equals the given set id.
        /// Returns how many entries were removed (does not bump on its own).
        /// </summary>
        public static int ClearWorkTypeAssignmentsForSet(SaveEquipmentConfig? config,
            string? setId)
        {
            string target = (setId ?? "").Trim();
            if (config?.WorkTypeEquipmentSetMap == null || target.Length == 0)
            {
                return 0;
            }
            List<string> keys = config.WorkTypeEquipmentSetMap
                .Where(entry => string.Equals((entry.Value ?? "").Trim(), target,
                    StringComparison.Ordinal))
                .Select(entry => entry.Key)
                .ToList();
            foreach (string key in keys)
            {
                config.WorkTypeEquipmentSetMap.Remove(key);
            }
            return keys.Count;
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

        /// <summary>
        /// Seeds a new save's local equipment config per the per-system Tags
        /// auto-import settings: None copies nothing, List copies the selected
        /// names and optionally unions exact WorkType template tag names, All
        /// copies all global tags; matching copies preserve ids and deduplicate
        /// by exact name/id. WorkType template entries whose tag resolves to an
        /// included local copy seed the local map; missing/not-included entries
        /// leave no assignment and keep an exact-name dangling fallback.
        /// </summary>
        public static NewSaveAutoImportResult SeedNewSaveFromAutoImport(
            SaveEquipmentConfig? config,
            IEnumerable<EquipmentSet>? globalLibrary,
            AutoImportMode tagsMode,
            IEnumerable<string>? selectedTagNames,
            bool includeWorkTypeTags,
            IEnumerable<WorkTypeClothingTag?>? template)
        {
            NewSaveAutoImportResult result = new NewSaveAutoImportResult();
            if (config == null)
            {
                return result;
            }
            Normalize(config);
            List<EquipmentSet> library = PrepareLibrarySets(globalLibrary);
            List<string> availableNames = new List<string>();
            foreach (EquipmentSet set in library)
            {
                string name = (set.Name ?? "").Trim();
                if (name.Length > 0 && !AutoImportRules.ContainsExact(availableNames, name))
                {
                    availableNames.Add(name);
                }
            }
            List<WorkTypeClothingTag> templateEntries =
                WorkTypeClothingTagRules.Normalize(template);
            List<string> templateNames = templateEntries
                .Select(entry => entry.tagName)
                .ToList();
            List<string> selectedNames = AutoImportRules.ResolveSelection(
                tagsMode, selectedTagNames, availableNames, templateNames,
                includeWorkTypeTags);
            foreach (string name in selectedNames)
            {
                if (!WorkTypeClothingTagRules.TagExists(availableNames, name)
                    && !AutoImportRules.ContainsExact(result.MissingSelectedTagNames, name))
                {
                    result.MissingSelectedTagNames.Add(name);
                }
            }
            foreach (string name in selectedNames)
            {
                EquipmentSet? source = FindLibraryByName(library, name);
                if (source == null)
                {
                    continue;
                }
                if (FindSetCopyByName(config, name) != null
                    || FindSetCopy(config, source.Id) != null)
                {
                    if (!AutoImportRules.ContainsExact(result.ReusedLocalTagNames, name))
                    {
                        result.ReusedLocalTagNames.Add(name);
                    }
                    continue;
                }
                EquipmentSet copy = source.Clone();
                copy.Normalize();
                UpsertSet(config, copy);
                if (!AutoImportRules.ContainsExact(result.ImportedTagNames, name))
                {
                    result.ImportedTagNames.Add(name);
                }
            }
            foreach (WorkTypeClothingTag entry in templateEntries)
            {
                EquipmentSet? local = FindSetCopyByName(config, entry.tagName);
                bool included = AutoImportRules.ContainsExact(selectedNames, entry.tagName);
                if (local != null && included)
                {
                    SetWorkTypeSetId(config, entry.workTypeDefName, local.Id);
                    RemoveWorkTypeTagFallback(config, entry.workTypeDefName);
                    result.AppliedWorkTypes.Add(entry.workTypeDefName);
                    continue;
                }
                RemoveWorkTypeSetId(config, entry.workTypeDefName);
                SetWorkTypeTagFallback(config, entry.workTypeDefName, entry.tagName);
                result.FallbackWorkTypes.Add(entry.workTypeDefName);
                if (!WorkTypeClothingTagRules.TagExists(availableNames, entry.tagName)
                    && !AutoImportRules.ContainsExact(result.MissingTemplateTagNames,
                        entry.tagName))
                {
                    result.MissingTemplateTagNames.Add(entry.tagName);
                }
            }
            config.Initialized = true;
            config.SchemaVersion = SaveEquipmentConfig.CurrentSchemaVersion;
            Normalize(config);
            return result;
        }

        private static List<EquipmentSet> PrepareLibrarySets(
            IEnumerable<EquipmentSet>? globalLibrary)
        {
            return CopySets(globalLibrary)
                .OrderBy(set => set.Name ?? "", StringComparer.OrdinalIgnoreCase)
                .ThenBy(set => set.Id ?? "", StringComparer.Ordinal)
                .ToList();
        }

        private static EquipmentSet? FindLibraryByName(
            List<EquipmentSet> library,
            string? name)
        {
            string target = (name ?? "").Trim();
            if (target.Length == 0)
            {
                return null;
            }
            foreach (EquipmentSet set in library)
            {
                if (string.Equals((set.Name ?? "").Trim(), target, StringComparison.Ordinal))
                {
                    return set;
                }
            }
            return null;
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
            config.WorkTypeClothingTagFallbackMap =
                NormalizeFallbackMap(config.WorkTypeClothingTagFallbackMap);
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

        /// <summary>
        /// Normalizes the exact-name fallback map deterministically: trimmed
        /// keys/values, blank entries dropped and ordinal key ordering.
        /// </summary>
        public static Dictionary<string, string> NormalizeFallbackMap(
            IDictionary<string, string>? map)
        {
            return NormalizeWorkTypeMap(map);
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
            Dictionary<string, string>? map = config.WorkTypeEquipmentSetMap;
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
            bool changed = false;
            string? existing;
            if (!config.WorkTypeEquipmentSetMap.TryGetValue(workType, out existing)
                || !string.Equals((existing ?? "").Trim(), setId, StringComparison.Ordinal))
            {
                config.WorkTypeEquipmentSetMap[workType] = setId;
                changed = true;
            }
            bool fallbackRemoved = RemoveFallbackEntry(config, workType);
            if (changed || fallbackRemoved)
            {
                MarkChanged(config);
            }
            return changed;
        }

        public static bool RemoveWorkTypeSetId(
            SaveEquipmentConfig? config,
            string? workTypeDefName)
        {
            string workType = (workTypeDefName ?? "").Trim();
            if (config == null || workType.Length == 0)
            {
                return false;
            }
            bool removed = config.WorkTypeEquipmentSetMap != null
                && config.WorkTypeEquipmentSetMap.Remove(workType);
            bool fallbackRemoved = RemoveFallbackEntry(config, workType);
            if (removed || fallbackRemoved)
            {
                MarkChanged(config);
            }
            return removed;
        }

        public static string? LookupWorkTypeTagFallback(
            SaveEquipmentConfig? config,
            string? workTypeDefName)
        {
            string workType = (workTypeDefName ?? "").Trim();
            if (config?.WorkTypeClothingTagFallbackMap == null || workType.Length == 0)
            {
                return null;
            }
            string? tagName;
            if (!config.WorkTypeClothingTagFallbackMap.TryGetValue(workType, out tagName)
                || string.IsNullOrWhiteSpace(tagName))
            {
                return null;
            }
            return tagName.Trim();
        }

        public static bool SetWorkTypeTagFallback(
            SaveEquipmentConfig? config,
            string? workTypeDefName,
            string? tagName)
        {
            if (config == null)
            {
                return false;
            }
            config.WorkTypeClothingTagFallbackMap ??=
                new Dictionary<string, string>(StringComparer.Ordinal);
            string workType = (workTypeDefName ?? "").Trim();
            if (workType.Length == 0)
            {
                return false;
            }
            string tag = (tagName ?? "").Trim();
            if (tag.Length == 0)
            {
                return RemoveWorkTypeTagFallback(config, workType);
            }
            string? existing;
            if (config.WorkTypeClothingTagFallbackMap.TryGetValue(workType, out existing)
                && string.Equals((existing ?? "").Trim(), tag, StringComparison.Ordinal))
            {
                return false;
            }
            config.WorkTypeClothingTagFallbackMap[workType] = tag;
            MarkChanged(config);
            return true;
        }

        public static bool RemoveWorkTypeTagFallback(
            SaveEquipmentConfig? config,
            string? workTypeDefName)
        {
            string workType = (workTypeDefName ?? "").Trim();
            if (config?.WorkTypeClothingTagFallbackMap == null || workType.Length == 0)
            {
                return false;
            }
            bool removed = config.WorkTypeClothingTagFallbackMap.Remove(workType);
            if (removed)
            {
                MarkChanged(config);
            }
            return removed;
        }

        private static bool RemoveFallbackEntry(SaveEquipmentConfig config, string workType)
        {
            return config.WorkTypeClothingTagFallbackMap != null
                && config.WorkTypeClothingTagFallbackMap.Remove(workType);
        }

        /// <summary>
        /// Resolves a WorkType's local set id: the T5 map link wins when present;
        /// otherwise an exact-name fallback resolves against a local set created
        /// later (manual import or recreated tag), yielding null while missing.
        /// </summary>
        public static string? ResolveWorkTypeSetId(
            SaveEquipmentConfig? config,
            string? workTypeDefName)
        {
            string workType = (workTypeDefName ?? "").Trim();
            if (config == null || workType.Length == 0)
            {
                return null;
            }
            string? mapped = LookupWorkTypeSetId(config, workType);
            if (!string.IsNullOrWhiteSpace(mapped))
            {
                return mapped;
            }
            string? fallback = LookupWorkTypeTagFallback(config, workType);
            if (string.IsNullOrWhiteSpace(fallback))
            {
                return null;
            }
            EquipmentSet? local = FindSetCopyByName(config, fallback);
            return local?.Id;
        }

        /// <summary>
        /// Returns the normalized WorkType assignment map plus any exact-name
        /// fallback entries reconnected to an existing local set; non-template
        /// and unknown map values stay untouched.
        /// </summary>
        public static Dictionary<string, string> ResolveWorkTypeAssignments(
            SaveEquipmentConfig? config)
        {
            Dictionary<string, string> result = NormalizeWorkTypeMap(
                config?.WorkTypeEquipmentSetMap);
            if (config == null)
            {
                return result;
            }
            Dictionary<string, string> fallbacks =
                NormalizeWorkTypeMap(config.WorkTypeClothingTagFallbackMap);
            foreach (KeyValuePair<string, string> entry in fallbacks)
            {
                if (result.ContainsKey(entry.Key))
                {
                    continue;
                }
                EquipmentSet? local = FindSetCopyByName(config, entry.Value);
                if (local != null && !string.IsNullOrWhiteSpace(local.Id))
                {
                    result[entry.Key] = local.Id;
                }
            }
            return NormalizeWorkTypeMap(result);
        }

        internal static void MarkChanged(SaveEquipmentConfig config)
        {
            config.BumpRevision();
        }
    }
}
