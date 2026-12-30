using System;
using System.Collections.Generic;

namespace AbysmalOrderedWork.Core
{
    /// <summary>
    /// New-save auto-import mode per importable system. Values match the
    /// segmented Ninguno / Lista / Todo control; unknown stored values fall
    /// back to <see cref="None"/>.
    /// </summary>
    public enum AutoImportMode
    {
        None = 0,
        List = 1,
        All = 2
    }

    /// <summary>
    /// Pure resolution of the per-system auto-import selection. Names are exact
    /// ordinal identities with outer whitespace trimmed (no case folding), and
    /// null/empty collections resolve safely to an empty selection.
    /// </summary>
    public static class AutoImportRules
    {
        public const AutoImportMode DefaultMode = AutoImportMode.None;

        public static AutoImportMode NormalizeMode(AutoImportMode mode)
        {
            return mode == AutoImportMode.None
                || mode == AutoImportMode.List
                || mode == AutoImportMode.All
                ? mode
                : AutoImportMode.None;
        }

        public static AutoImportMode NormalizeMode(int value)
        {
            switch (value)
            {
                case (int)AutoImportMode.List:
                    return AutoImportMode.List;
                case (int)AutoImportMode.All:
                    return AutoImportMode.All;
                default:
                    return AutoImportMode.None;
            }
        }

        /// <summary>
        /// Config Mod shows the WorkType clothing include checkbox only while
        /// the Tags system is in <see cref="AutoImportMode.List"/> mode.
        /// </summary>
        public static bool ShowIncludeWorkTypesOption(AutoImportMode mode)
        {
            return NormalizeMode(mode) == AutoImportMode.List;
        }

        /// <summary>
        /// Per-WorkType clothing tag buttons show when Tags auto-import is All,
        /// or when it is List with the include WorkType tags option on.
        /// </summary>
        public static bool ShowWorkTypeTagButtons(AutoImportMode mode, bool includeWorkTypes)
        {
            AutoImportMode normalized = NormalizeMode(mode);
            return normalized == AutoImportMode.All
                || (normalized == AutoImportMode.List && includeWorkTypes);
        }

        /// <summary>
        /// Trims outer whitespace, drops null/empty names and removes exact
        /// duplicates while preserving first-seen order and case variants.
        /// </summary>
        public static List<string> NormalizeNames(IEnumerable<string?>? names)
        {
            List<string> result = new List<string>();
            if (names == null)
            {
                return result;
            }
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string? raw in names)
            {
                string name = (raw ?? "").Trim();
                if (name.Length == 0)
                {
                    continue;
                }
                if (seen.Add(name))
                {
                    result.Add(name);
                }
            }
            return result;
        }

        /// <summary>Exact ordinal name membership; outer whitespace is trimmed.</summary>
        public static bool ContainsExact(IEnumerable<string>? names, string? name)
        {
            string target = (name ?? "").Trim();
            if (names == null || target.Length == 0)
            {
                return false;
            }
            foreach (string raw in names)
            {
                if (string.Equals((raw ?? "").Trim(), target, StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Returns a normalized selection list with the exact name added or
        /// removed; checked marks for other names are preserved.
        /// </summary>
        public static List<string> ToggleSelectedName(
            IEnumerable<string>? selectedNames,
            string? name,
            bool selected)
        {
            List<string> normalized = NormalizeNames(selectedNames);
            string target = (name ?? "").Trim();
            if (target.Length == 0)
            {
                return normalized;
            }
            if (selected)
            {
                if (!ContainsExact(normalized, target))
                {
                    normalized.Add(target);
                }
                return normalized;
            }
            normalized.RemoveAll(value => string.Equals(value, target, StringComparison.Ordinal));
            return normalized;
        }

        /// <summary>
        /// Resolves what a new save imports for one system:
        /// None ignores every input; List keeps the selected names and, when
        /// requested, unions the extra required names (WorkType tags) by exact
        /// name; All returns every available name and treats extra required
        /// names as already included when available.
        /// </summary>
        public static List<string> ResolveSelection(
            AutoImportMode mode,
            IEnumerable<string>? selectedNames,
            IEnumerable<string>? allAvailableNames,
            IEnumerable<string>? extraRequiredNames = null,
            bool includeWorkTypeTags = false)
        {
            switch (NormalizeMode(mode))
            {
                case AutoImportMode.List:
                    List<string> selected = NormalizeNames(selectedNames);
                    if (!includeWorkTypeTags)
                    {
                        return selected;
                    }
                    HashSet<string> seen = new HashSet<string>(selected, StringComparer.Ordinal);
                    foreach (string extra in NormalizeNames(extraRequiredNames))
                    {
                        if (seen.Add(extra))
                        {
                            selected.Add(extra);
                        }
                    }
                    return selected;
                case AutoImportMode.All:
                    return NormalizeNames(allAvailableNames);
                default:
                    return new List<string>();
            }
        }
    }
}
