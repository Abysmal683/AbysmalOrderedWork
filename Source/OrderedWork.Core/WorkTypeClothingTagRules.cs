using System;
using System.Collections.Generic;
using System.Linq;

namespace OrderedWork.Core
{
    /// <summary>
    /// One global WorkType clothing compatibility template entry. Names are
    /// exact ordinal identities with outer whitespace trimmed; a tag name may
    /// temporarily not exist in the global tag library and is kept as text.
    /// </summary>
    public sealed class WorkTypeClothingTag
    {
        public string workTypeDefName { get; set; } = "";
        public string tagName { get; set; } = "";

        public WorkTypeClothingTag()
        {
        }

        public WorkTypeClothingTag(string? workTypeDefName, string? tagName)
        {
            this.workTypeDefName = workTypeDefName ?? "";
            this.tagName = tagName ?? "";
        }
    }

    /// <summary>
    /// Result of applying the WorkType clothing template to a save-local
    /// configuration (explicit Apply to current save).
    /// </summary>
    public sealed class WorkTypeClothingApplyResult
    {
        public List<string> AssignedWorkTypes { get; set; } = new List<string>();
        public List<string> ImportedTagNames { get; set; } = new List<string>();
        public List<string> ReusedLocalTagNames { get; set; } = new List<string>();
        public List<string> MissingTagNames { get; set; } = new List<string>();
        public List<string> MissingWorkTypes { get; set; } = new List<string>();
    }

    /// <summary>
    /// Pure rules for the one-tag-per-WorkType global clothing template and the
    /// save-local assignment reconnection: exact names, deterministic one entry
    /// per WorkType, missing global tag names preserved and reported.
    /// </summary>
    public static class WorkTypeClothingTagRules
    {
        public const string MissingTagTooltipText = "no se encontró archivo con dicho nombre";

        /// <summary>
        /// Returns independent normalized entries: trims both names, drops null
        /// entries, empty WorkTypes and empty tags, preserves case/exact missing
        /// tag names and keeps only the first entry per exact WorkType.
        /// </summary>
        public static List<WorkTypeClothingTag> Normalize(
            IEnumerable<WorkTypeClothingTag?>? entries)
        {
            List<WorkTypeClothingTag> result = new List<WorkTypeClothingTag>();
            if (entries == null)
            {
                return result;
            }
            HashSet<string> seenWorkTypes = new HashSet<string>(StringComparer.Ordinal);
            foreach (WorkTypeClothingTag? entry in entries)
            {
                if (entry == null)
                {
                    continue;
                }
                string workType = (entry.workTypeDefName ?? "").Trim();
                string tag = (entry.tagName ?? "").Trim();
                if (workType.Length == 0 || tag.Length == 0)
                {
                    continue;
                }
                if (!seenWorkTypes.Add(workType))
                {
                    continue;
                }
                result.Add(new WorkTypeClothingTag(workType, tag));
            }
            return result;
        }

        /// <summary>Exact WorkType defName lookup; returns the trimmed tag name or null.</summary>
        public static string? LookupTagName(
            IEnumerable<WorkTypeClothingTag?>? entries,
            string? workTypeDefName)
        {
            string target = (workTypeDefName ?? "").Trim();
            if (entries == null || target.Length == 0)
            {
                return null;
            }
            foreach (WorkTypeClothingTag? entry in entries)
            {
                if (entry == null)
                {
                    continue;
                }
                if (!string.Equals((entry.workTypeDefName ?? "").Trim(), target,
                        StringComparison.Ordinal))
                {
                    continue;
                }
                string tag = (entry.tagName ?? "").Trim();
                if (tag.Length > 0)
                {
                    return tag;
                }
            }
            return null;
        }

        /// <summary>
        /// Returns a normalized copy with the WorkType assigned to the given tag,
        /// replacing an existing entry in place, appending a new one, or clearing
        /// when the tag name is blank.
        /// </summary>
        public static List<WorkTypeClothingTag> SetTag(
            IEnumerable<WorkTypeClothingTag?>? entries,
            string? workTypeDefName,
            string? tagName)
        {
            List<WorkTypeClothingTag> normalized = Normalize(entries);
            string workType = (workTypeDefName ?? "").Trim();
            string tag = (tagName ?? "").Trim();
            if (workType.Length == 0)
            {
                return normalized;
            }
            if (tag.Length == 0)
            {
                return ClearTag(normalized, workType);
            }
            int index = normalized.FindIndex(entry =>
                string.Equals(entry.workTypeDefName, workType, StringComparison.Ordinal));
            if (index >= 0)
            {
                normalized[index] = new WorkTypeClothingTag(workType, tag);
            }
            else
            {
                normalized.Add(new WorkTypeClothingTag(workType, tag));
            }
            return normalized;
        }

        /// <summary>Returns a normalized copy without the given WorkType entry.</summary>
        public static List<WorkTypeClothingTag> ClearTag(
            IEnumerable<WorkTypeClothingTag?>? entries,
            string? workTypeDefName)
        {
            List<WorkTypeClothingTag> normalized = Normalize(entries);
            string workType = (workTypeDefName ?? "").Trim();
            if (workType.Length == 0)
            {
                return normalized;
            }
            normalized.RemoveAll(entry =>
                string.Equals(entry.workTypeDefName, workType, StringComparison.Ordinal));
            return normalized;
        }

        /// <summary>
        /// Exact ordinal tag existence against the available global tag names;
        /// outer whitespace is trimmed and case variants stay distinct.
        /// </summary>
        public static bool TagExists(
            IEnumerable<string>? availableTagNames,
            string? tagName)
        {
            string target = (tagName ?? "").Trim();
            if (availableTagNames == null || target.Length == 0)
            {
                return false;
            }
            foreach (string raw in availableTagNames)
            {
                if (string.Equals((raw ?? "").Trim(), target, StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Entries whose exact tag name is absent from the global tag names.</summary>
        public static List<WorkTypeClothingTag> FindMissing(
            IEnumerable<WorkTypeClothingTag?>? entries,
            IEnumerable<string>? availableTagNames)
        {
            List<WorkTypeClothingTag> missing = new List<WorkTypeClothingTag>();
            foreach (WorkTypeClothingTag entry in Normalize(entries))
            {
                if (!TagExists(availableTagNames, entry.tagName))
                {
                    missing.Add(entry);
                }
            }
            return missing;
        }

        /// <summary>
        /// Applies the global one-tag-per-WorkType template to the save-local
        /// config using the existing local copy/map methods. For each template
        /// entry the exact global tag name resolves against the global library:
        /// an existing local copy is reused by exact name or matching id, else
        /// the global set is copied once preserving its id; the local WorkType
        /// assignment is set/replaced and any dangling fallback cleared. Missing
        /// global names are reported, clear the template-covered assignment and
        /// keep an exact-name fallback; non-template WorkTypes stay untouched.
        /// </summary>
        public static WorkTypeClothingApplyResult ApplyTemplateToSave(
            SaveEquipmentConfig? config,
            IEnumerable<EquipmentSet>? globalLibrary,
            IEnumerable<WorkTypeClothingTag?>? template)
        {
            WorkTypeClothingApplyResult result = new WorkTypeClothingApplyResult();
            if (config == null)
            {
                return result;
            }
            SaveEquipmentConfigRules.Normalize(config);
            List<EquipmentSet> library = SaveEquipmentConfigRules.CopySets(globalLibrary)
                .OrderBy(set => set.Name ?? "", StringComparer.OrdinalIgnoreCase)
                .ThenBy(set => set.Id ?? "", StringComparer.Ordinal)
                .ToList();
            List<WorkTypeClothingTag> entries = Normalize(template);
            foreach (WorkTypeClothingTag entry in entries)
            {
                EquipmentSet? global = FindLibraryByName(library, entry.tagName);
                if (global == null)
                {
                    SaveEquipmentConfigRules.RemoveWorkTypeSetId(config,
                        entry.workTypeDefName);
                    SaveEquipmentConfigRules.SetWorkTypeTagFallback(config,
                        entry.workTypeDefName, entry.tagName);
                    if (!result.MissingTagNames.Contains(entry.tagName))
                    {
                        result.MissingTagNames.Add(entry.tagName);
                    }
                    if (!result.MissingWorkTypes.Contains(entry.workTypeDefName))
                    {
                        result.MissingWorkTypes.Add(entry.workTypeDefName);
                    }
                    continue;
                }
                EquipmentSet? local = SaveEquipmentConfigRules.FindSetCopyByName(config,
                    entry.tagName);
                string? localId = local?.Id;
                if (local == null)
                {
                    EquipmentSet? byId = SaveEquipmentConfigRules.FindSetCopy(config,
                        global.Id);
                    if (byId != null)
                    {
                        localId = byId.Id;
                        local = byId;
                    }
                }
                if (local != null && !string.IsNullOrWhiteSpace(localId))
                {
                    if (!result.ReusedLocalTagNames.Contains(entry.tagName))
                    {
                        result.ReusedLocalTagNames.Add(entry.tagName);
                    }
                }
                else
                {
                    EquipmentSet copy = global.Clone();
                    copy.Normalize();
                    SaveEquipmentConfigRules.UpsertSet(config, copy);
                    localId = copy.Id;
                    if (!result.ImportedTagNames.Contains(entry.tagName))
                    {
                        result.ImportedTagNames.Add(entry.tagName);
                    }
                }
                SaveEquipmentConfigRules.SetWorkTypeSetId(config,
                    entry.workTypeDefName, localId);
                SaveEquipmentConfigRules.RemoveWorkTypeTagFallback(config,
                    entry.workTypeDefName);
                result.AssignedWorkTypes.Add(entry.workTypeDefName);
            }
            return result;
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

        /// <summary>Distinct missing exact tag names, in template order.</summary>
        public static List<string> FindMissingTagNames(
            IEnumerable<WorkTypeClothingTag?>? entries,
            IEnumerable<string>? availableTagNames)
        {
            List<string> missing = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (WorkTypeClothingTag entry in Normalize(entries))
            {
                if (!TagExists(availableTagNames, entry.tagName) && seen.Add(entry.tagName))
                {
                    missing.Add(entry.tagName);
                }
            }
            return missing;
        }
    }
}
