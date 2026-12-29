using System;
using System.Collections.Generic;
using System.Linq;

namespace AbysmalOrderedWork.Core
{
    /// <summary>
    /// Readable unique names for focus presets, mirroring the shared
    /// equipment-set/schedule naming contract (" (Imported)", " (Imported 2)"...).
    /// </summary>
    public static class FocusPresetNaming
    {
        private const string DefaultBaseName = "Focus preset";

        public static string UniqueName(string? baseName, IEnumerable<string>? existingNames)
        {
            string root = string.IsNullOrWhiteSpace(baseName)
                ? DefaultBaseName
                : baseName!.Trim();
            HashSet<string> existing = ToNameSet(existingNames);
            if (!existing.Contains(root))
            {
                return root;
            }
            for (int i = 2; i < 1000; i++)
            {
                string candidate = root + " " + i;
                if (!existing.Contains(candidate))
                {
                    return candidate;
                }
            }
            string suffix = Guid.NewGuid().ToString("N");
            return root + " " + suffix[..6];
        }

        public static string ImportedCopyName(string? baseName, IEnumerable<string>? existingNames)
        {
            string root = string.IsNullOrWhiteSpace(baseName)
                ? DefaultBaseName
                : baseName!.Trim();
            HashSet<string> existing = ToNameSet(existingNames);
            string candidate = root + " (Imported)";
            if (!existing.Contains(candidate))
            {
                return candidate;
            }
            for (int i = 2; i < 1000; i++)
            {
                candidate = root + " (Imported " + i + ")";
                if (!existing.Contains(candidate))
                {
                    return candidate;
                }
            }
            string suffix = Guid.NewGuid().ToString("N");
            return root + " (Imported " + suffix[..6] + ")";
        }

        private static HashSet<string> ToNameSet(IEnumerable<string>? names)
        {
            return new HashSet<string>(
                (names ?? Enumerable.Empty<string>())
                    .Where(name => !string.IsNullOrWhiteSpace(name))
                    .Select(name => name!.Trim()),
                StringComparer.OrdinalIgnoreCase);
        }
    }
}
