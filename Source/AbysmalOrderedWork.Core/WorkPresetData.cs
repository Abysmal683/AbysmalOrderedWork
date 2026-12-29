using System;
using System.Collections.Generic;
using System.Linq;

namespace AbysmalOrderedWork.Core
{
    /// <summary>
    /// Pure Work preset payload used by the full global config snapshot. The
    /// property names match the existing WorkPreset JSON shape (schema 2) so
    /// global files stay compatible. Unknown defNames are preserved.
    /// </summary>
    public sealed class WorkPresetData
    {
        public const int CurrentSchemaVersion = 2;

        public int SchemaVersion { get; set; } = CurrentSchemaVersion;
        public string Name { get; set; } = "";
        public string CreatedUtc { get; set; } = "";
        public List<string> WorkTypes { get; set; } = new List<string>();
        public Dictionary<string, List<string>> Givers { get; set; } =
            new Dictionary<string, List<string>>(StringComparer.Ordinal);
        public List<string> Mods { get; set; } = new List<string>();
        public Dictionary<string, int> WorkTypeMods { get; set; } =
            new Dictionary<string, int>(StringComparer.Ordinal);
        public Dictionary<string, string> WorkTypeLabels { get; set; } =
            new Dictionary<string, string>(StringComparer.Ordinal);
        public Dictionary<string, int> GiverMods { get; set; } =
            new Dictionary<string, int>(StringComparer.Ordinal);

        public void Normalize()
        {
            if (SchemaVersion <= 0)
            {
                SchemaVersion = CurrentSchemaVersion;
            }
            if (SchemaVersion > CurrentSchemaVersion)
            {
                SchemaVersion = CurrentSchemaVersion;
            }
            Name = (Name ?? "").Trim();
            CreatedUtc = CreatedUtc ?? "";
            WorkTypes = (WorkTypes ?? new List<string>())
                .Where(name => !string.IsNullOrEmpty(name))
                .Distinct(StringComparer.Ordinal)
                .ToList();
            Givers = Givers ?? new Dictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (string key in Givers.Keys.ToList())
            {
                Givers[key] = (Givers[key] ?? new List<string>())
                    .Where(name => !string.IsNullOrEmpty(name))
                    .Distinct(StringComparer.Ordinal)
                    .ToList();
            }
            Mods = (Mods ?? new List<string>())
                .Where(mod => !string.IsNullOrEmpty(mod))
                .ToList();
            WorkTypeMods = WorkTypeMods
                ?? new Dictionary<string, int>(StringComparer.Ordinal);
            WorkTypeLabels = WorkTypeLabels
                ?? new Dictionary<string, string>(StringComparer.Ordinal);
            GiverMods = GiverMods ?? new Dictionary<string, int>(StringComparer.Ordinal);
        }

        public WorkPresetData Clone()
        {
            WorkPresetData copy = new WorkPresetData
            {
                SchemaVersion = SchemaVersion,
                Name = Name ?? "",
                CreatedUtc = CreatedUtc ?? "",
                WorkTypes = WorkTypes != null
                    ? new List<string>(WorkTypes)
                    : new List<string>(),
                Givers = new Dictionary<string, List<string>>(StringComparer.Ordinal),
                Mods = Mods != null ? new List<string>(Mods) : new List<string>(),
                WorkTypeMods = WorkTypeMods != null
                    ? new Dictionary<string, int>(WorkTypeMods, StringComparer.Ordinal)
                    : new Dictionary<string, int>(StringComparer.Ordinal),
                WorkTypeLabels = WorkTypeLabels != null
                    ? new Dictionary<string, string>(WorkTypeLabels, StringComparer.Ordinal)
                    : new Dictionary<string, string>(StringComparer.Ordinal),
                GiverMods = GiverMods != null
                    ? new Dictionary<string, int>(GiverMods, StringComparer.Ordinal)
                    : new Dictionary<string, int>(StringComparer.Ordinal)
            };
            if (Givers != null)
            {
                foreach (KeyValuePair<string, List<string>> pair in Givers)
                {
                    copy.Givers[pair.Key] = pair.Value != null
                        ? new List<string>(pair.Value)
                        : new List<string>();
                }
            }
            copy.Normalize();
            return copy;
        }
    }
}
