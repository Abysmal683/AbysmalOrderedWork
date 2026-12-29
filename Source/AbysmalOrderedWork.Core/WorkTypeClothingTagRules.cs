using System;
using System.Collections.Generic;
using System.Linq;

namespace AbysmalOrderedWork.Core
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
    /// One row of the WorkType clothing tag picker list: None first, then
    /// existing exact global tag names, plus a stored-but-missing current name
    /// kept visible as a warning row so it can be replaced.
    /// </summary>
    public sealed class WorkTypeClothingTagPickerOption
    {
        public bool IsNone { get; set; }
        public string TagName { get; set; } = "";
        public bool IsMissing { get; set; }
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
    /// Pure two-phase confirmation state for clearing all WorkType clothing
    /// template assignments: the first click arms it and a second click within
    /// <see cref="DefaultConfirmSeconds"/> consumes it; expiry, reset or an
    /// outside click disarms it again.
    /// </summary>
    public sealed class WorkTypeClothingClearConfirmState
    {
        public const float DefaultConfirmSeconds = 5f;

        private float armedUntil;

        public bool Armed { get; private set; }

        public bool IsArmed(float now)
        {
            if (Armed && now >= armedUntil)
            {
                Reset();
            }
            return Armed;
        }

        public void Arm(float now, float duration = DefaultConfirmSeconds)
        {
            Armed = true;
            armedUntil = now + (duration > 0f ? duration : DefaultConfirmSeconds);
        }

        public bool TryConsume(float now)
        {
            if (!IsArmed(now))
            {
                return false;
            }
            Reset();
            return true;
        }

        public void Reset()
        {
            Armed = false;
            armedUntil = 0f;
        }
    }

    /// <summary>
    /// Pure rules for the one-tag-per-WorkType global clothing template and the
    /// save-local assignment reconnection: exact names, deterministic one entry
    /// per WorkType, missing global tag names preserved and reported.
    /// </summary>
    public static class WorkTypeClothingTagRules
    {
        public const string MissingTagTooltipText = "no se encontró archivo con dicho nombre";
        public const float CompactTagButtonMinWidth = 72f;
        public const float CompactTagButtonMaxWidth = 180f;
        public const float CompactTagButtonPadding = 16f;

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

        /// <summary>True when the normalized template contains at least one assignment.</summary>
        public static bool HasAssignments(IEnumerable<WorkTypeClothingTag?>? entries)
        {
            return Normalize(entries).Count > 0;
        }

        /// <summary>
        /// Returns an empty normalized template; the input entries are never
        /// mutated and global tag libraries or save-local maps are untouched.
        /// </summary>
        public static List<WorkTypeClothingTag> ClearAllTags(
            IEnumerable<WorkTypeClothingTag?>? entries)
        {
            return Normalize(null);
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

        /// <summary>
        /// Width for the compact WorkType clothing tag button: the measured label
        /// plus horizontal padding, clamped to a readable minimum/maximum so it
        /// stays text-sized without fighting the WorkType name. Never exceeds
        /// <paramref name="maxWidth"/> even when the requested minimum is larger.
        /// </summary>
        public static float CompactTagButtonWidth(float measuredLabelWidth,
            float minWidth, float maxWidth)
        {
            if (maxWidth <= 0f)
            {
                return 0f;
            }
            float max = maxWidth;
            float min = minWidth > 0f ? minWidth : 0f;
            if (min > max)
            {
                min = max;
            }
            float measured = measuredLabelWidth > 0f ? measuredLabelWidth : 0f;
            float wanted = measured + CompactTagButtonPadding;
            if (wanted < min)
            {
                return min;
            }
            return wanted > max ? max : wanted;
        }

        /// <summary>
        /// Returns the full label while it fits or the longest prefix plus "..."
        /// that fits the available text width; the measurement delegate lets the
        /// caller supply the live UI font measurement.
        /// </summary>
        public static string FitCompactTagButtonLabel(string? label,
            float availableWidth, Func<string, float>? measure)
        {
            if (string.IsNullOrEmpty(label) || availableWidth <= 0f || measure == null)
            {
                return "";
            }
            if (measure(label) <= availableWidth)
            {
                return label;
            }
            const string ellipsis = "...";
            if (measure(ellipsis) > availableWidth)
            {
                return "";
            }
            for (int length = label.Length - 1; length > 0; length--)
            {
                string candidate = string.Concat(label.AsSpan(0, length), ellipsis);
                if (measure(candidate) <= availableWidth)
                {
                    return candidate;
                }
            }
            return ellipsis;
        }

        /// <summary>
        /// Builds picker rows: None first, then distinct existing exact global
        /// tag names in library order, and finally the current stored name as a
        /// warning row when it is missing from the global library.
        /// </summary>
        public static List<WorkTypeClothingTagPickerOption> BuildPickerOptions(
            IEnumerable<string?>? availableTagNames, string? currentTagName)
        {
            List<WorkTypeClothingTagPickerOption> options =
                new List<WorkTypeClothingTagPickerOption>
                {
                    new WorkTypeClothingTagPickerOption { IsNone = true }
                };
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            if (availableTagNames != null)
            {
                foreach (string? raw in availableTagNames)
                {
                    string name = (raw ?? "").Trim();
                    if (name.Length > 0 && seen.Add(name))
                    {
                        options.Add(new WorkTypeClothingTagPickerOption { TagName = name });
                    }
                }
            }
            string current = (currentTagName ?? "").Trim();
            if (current.Length > 0 && !seen.Contains(current))
            {
                options.Add(new WorkTypeClothingTagPickerOption
                {
                    TagName = current,
                    IsMissing = true
                });
            }
            return options;
        }

        /// <summary>
        /// Initial picker selection: the current exact tag row (including a
        /// missing warning row), or None when the current tag is blank/unknown.
        /// </summary>
        public static int InitialPickerSelection(
            IReadOnlyList<WorkTypeClothingTagPickerOption>? options,
            string? currentTagName)
        {
            if (options == null || options.Count == 0)
            {
                return -1;
            }
            string current = (currentTagName ?? "").Trim();
            if (current.Length > 0)
            {
                for (int index = 0; index < options.Count; index++)
                {
                    WorkTypeClothingTagPickerOption? option = options[index];
                    if (option == null || option.IsNone)
                    {
                        continue;
                    }
                    if (string.Equals((option.TagName ?? "").Trim(), current,
                            StringComparison.Ordinal))
                    {
                        return index;
                    }
                }
            }
            for (int index = 0; index < options.Count; index++)
            {
                if (options[index] != null && options[index].IsNone)
                {
                    return index;
                }
            }
            return 0;
        }

        /// <summary>
        /// Resolves a picker row index to the selected tag name, with null for
        /// the None row (clear) and for invalid indexes.
        /// </summary>
        public static string? ResolvePickerSelection(
            IReadOnlyList<WorkTypeClothingTagPickerOption>? options, int index)
        {
            if (options == null || index < 0 || index >= options.Count)
            {
                return null;
            }
            WorkTypeClothingTagPickerOption? option = options[index];
            if (option == null || option.IsNone)
            {
                return null;
            }
            string name = (option.TagName ?? "").Trim();
            return name.Length == 0 ? (string?)null : name;
        }
    }
}
