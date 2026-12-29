using System;
using System.Collections.Generic;
using System.IO;
using Abysmal.Framework.Core;

namespace AbysmalOrderedWork.Core
{
    /// <summary>
    /// Fixed named-snapshot contract for the global config: exact shared name
    /// validation and the canonical file name pattern (name + ".owconfig.json").
    /// Pure: no IO and no RimWorld references.
    /// </summary>
    public static class GlobalConfigNameRules
    {
        public const string DefaultName = "global-config";
        public const string FileSuffix = ".owconfig.json";
        public const string SearchPattern = "*.owconfig.json";

        public static SaveNameValidation Validate(string? raw)
        {
            return SaveNameRules.Validate(raw);
        }

        public static bool TryGetFileName(string? raw, out string normalizedName,
            out string fileName)
        {
            SaveNameValidation validation = SaveNameRules.Validate(raw);
            normalizedName = validation.NormalizedName;
            if (!validation.IsValid)
            {
                fileName = "";
                return false;
            }
            fileName = normalizedName + FileSuffix;
            return true;
        }

        public static bool TryGetPath(string? directory, string? raw, out string normalizedName,
            out string path)
        {
            normalizedName = "";
            path = "";
            if (string.IsNullOrEmpty(directory))
            {
                return false;
            }
            if (!TryGetFileName(raw, out normalizedName, out string fileName))
            {
                return false;
            }
            path = Path.Combine(directory!, fileName);
            return true;
        }

        public static bool TryGetDisplayName(string? fileName, out string displayName)
        {
            string value = Path.GetFileName(fileName ?? "");
            if (value.Length > FileSuffix.Length
                && value.EndsWith(FileSuffix, StringComparison.Ordinal))
            {
                displayName = value.Substring(0, value.Length - FileSuffix.Length);
                return true;
            }
            displayName = "";
            return false;
        }
    }

    /// <summary>One snapshot file found in the fixed global config folder.</summary>
    public sealed class GlobalConfigSnapshotEntry
    {
        public string Name { get; set; } = "";
        public string FileName { get; set; } = "";
        public string Path { get; set; } = "";
        public bool Valid { get; set; }
        public string ErrorCode { get; set; } = GlobalConfigCode.None;
        public string Message { get; set; } = "";
        public string ExportedUtc { get; set; } = "";
        public int ProfileCount { get; set; }
        public int EquipmentSetCount { get; set; }
        public int SchedulePresetCount { get; set; }
        public int FocusPresetCount { get; set; }
        public int WorkPresetCount { get; set; }
    }

    /// <summary>
    /// Strict catalog result for every snapshot found in the fixed folder.
    /// Invalid files are included and marked instead of hidden or mutated.
    /// </summary>
    public sealed class GlobalConfigListResult : GlobalConfigTransferResult
    {
        public string Directory { get; set; } = "";
        public List<GlobalConfigSnapshotEntry> Entries { get; set; } =
            new List<GlobalConfigSnapshotEntry>();
    }
}
