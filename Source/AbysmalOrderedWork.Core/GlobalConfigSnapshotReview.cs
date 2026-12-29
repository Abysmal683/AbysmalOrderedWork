using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;

namespace AbysmalOrderedWork.Core
{
    /// <summary>
    /// Pure review/diff summary comparing the current global configuration with
    /// a named snapshot before applying it. Reports changed sections, active
    /// profile changes, changed counts, schema/version compatibility and
    /// missing-content warning summaries. Never reads disk and never mutates.
    /// </summary>
    public sealed class GlobalConfigReview
    {
        public const string SectionSettings = "settings";
        public const string SectionProfiles = "profiles";
        public const string SectionLibraries = "libraries";

        public string Name { get; set; } = "";
        public string SnapshotFormat { get; set; } = "";
        public int SnapshotSchemaVersion { get; set; }
        public string SupportedFormat { get; set; } = GlobalConfigSnapshot.CurrentFormat;
        public int SupportedSchemaVersion { get; set; } =
            GlobalConfigSnapshot.CurrentSchemaVersion;
        public bool SchemaSupported { get; set; }

        public bool SettingsChanged { get; set; }
        public int ChangedSettingsCount { get; set; }

        public bool ProfilesChanged { get; set; }
        public bool ActiveProfileChanged { get; set; }
        public string CurrentActiveProfile { get; set; } = "";
        public string SnapshotActiveProfile { get; set; } = "";
        public int ProfilesAdded { get; set; }
        public int ProfilesRemoved { get; set; }
        public int ProfilesChangedCount { get; set; }

        public bool LibrariesChanged { get; set; }
        public int EquipmentSetsAdded { get; set; }
        public int EquipmentSetsRemoved { get; set; }
        public int EquipmentSetsChanged { get; set; }
        public int SchedulePresetsAdded { get; set; }
        public int SchedulePresetsRemoved { get; set; }
        public int SchedulePresetsChanged { get; set; }
        public int FocusPresetsAdded { get; set; }
        public int FocusPresetsRemoved { get; set; }
        public int FocusPresetsChanged { get; set; }
        public int WorkPresetsAdded { get; set; }
        public int WorkPresetsRemoved { get; set; }
        public int WorkPresetsChanged { get; set; }

        public bool AnyChange { get; set; }
        public bool RestartRequired { get; set; }
        public List<string> ChangedSections { get; set; } = new List<string>();
        public List<SnapshotWarning> Warnings { get; set; } =
            new List<SnapshotWarning>();
        public List<string> MissingDefs { get; set; } = new List<string>();
        public List<string> MissingMods { get; set; } = new List<string>();
    }

    /// <summary>
    /// Pure diff/review rules for the full global config snapshot. Compares
    /// normalized clones only; no RimWorld references, no IO and no live state.
    /// </summary>
    public static class GlobalConfigSnapshotReviewRules
    {
        private static readonly JsonSerializerOptions CompareOptions =
            new JsonSerializerOptions
            {
                WriteIndented = false
            };

        public static GlobalConfigReview Build(GlobalConfigSnapshot? current,
            GlobalConfigSnapshot? incoming, GlobalConfigValidationContext? context = null,
            string? name = null)
        {
            GlobalConfigReview review = new GlobalConfigReview
            {
                Name = (name ?? "").Trim()
            };
            if (incoming == null)
            {
                review.SchemaSupported = false;
                return review;
            }
            string rawFormat = incoming.Format ?? "";
            int rawSchemaVersion = incoming.SchemaVersion;
            GlobalConfigSnapshot left =
                GlobalConfigSnapshotRules.CloneNormalized(current);
            GlobalConfigSnapshot right =
                GlobalConfigSnapshotRules.CloneNormalized(incoming);

            review.SnapshotFormat = rawFormat;
            review.SnapshotSchemaVersion = rawSchemaVersion;
            review.SupportedFormat = GlobalConfigSnapshot.CurrentFormat;
            review.SupportedSchemaVersion = GlobalConfigSnapshot.CurrentSchemaVersion;
            review.SchemaSupported = string.Equals(review.SnapshotFormat,
                    review.SupportedFormat, StringComparison.Ordinal)
                && review.SnapshotSchemaVersion == review.SupportedSchemaVersion;

            review.ChangedSettingsCount = CountChangedSettings(left.Settings,
                right.Settings);
            review.SettingsChanged = review.ChangedSettingsCount > 0;

            review.CurrentActiveProfile = left.Profiles?.ActiveProfile ?? "";
            review.SnapshotActiveProfile = right.Profiles?.ActiveProfile ?? "";
            review.ActiveProfileChanged = !string.Equals(review.CurrentActiveProfile,
                review.SnapshotActiveProfile, StringComparison.Ordinal);
            LibraryDiff profileDiff = DiffLibrary(left.Profiles?.Profiles,
                right.Profiles?.Profiles, profile => profile.Profile);
            review.ProfilesAdded = profileDiff.Added;
            review.ProfilesRemoved = profileDiff.Removed;
            review.ProfilesChangedCount = profileDiff.Changed;
            review.ProfilesChanged = review.ActiveProfileChanged
                || profileDiff.Added > 0 || profileDiff.Removed > 0
                || profileDiff.Changed > 0;

            LibraryDiff equipmentDiff = DiffLibrary(left.EquipmentSets,
                right.EquipmentSets, set => set.Id);
            review.EquipmentSetsAdded = equipmentDiff.Added;
            review.EquipmentSetsRemoved = equipmentDiff.Removed;
            review.EquipmentSetsChanged = equipmentDiff.Changed;
            LibraryDiff scheduleDiff = DiffLibrary(left.SchedulePresets,
                right.SchedulePresets, preset => preset.Id);
            review.SchedulePresetsAdded = scheduleDiff.Added;
            review.SchedulePresetsRemoved = scheduleDiff.Removed;
            review.SchedulePresetsChanged = scheduleDiff.Changed;
            LibraryDiff focusDiff = DiffLibrary(left.FocusPresets,
                right.FocusPresets, preset => preset.Id);
            review.FocusPresetsAdded = focusDiff.Added;
            review.FocusPresetsRemoved = focusDiff.Removed;
            review.FocusPresetsChanged = focusDiff.Changed;
            LibraryDiff workDiff = DiffLibrary(left.WorkPresets,
                right.WorkPresets, preset => preset.Name);
            review.WorkPresetsAdded = workDiff.Added;
            review.WorkPresetsRemoved = workDiff.Removed;
            review.WorkPresetsChanged = workDiff.Changed;
            review.LibrariesChanged = equipmentDiff.Any
                || scheduleDiff.Any || focusDiff.Any || workDiff.Any;

            if (review.SettingsChanged)
            {
                review.ChangedSections.Add(GlobalConfigReview.SectionSettings);
            }
            if (review.ProfilesChanged)
            {
                review.ChangedSections.Add(GlobalConfigReview.SectionProfiles);
            }
            if (review.LibrariesChanged)
            {
                review.ChangedSections.Add(GlobalConfigReview.SectionLibraries);
            }
            review.AnyChange = review.SettingsChanged || review.ProfilesChanged
                || review.LibrariesChanged;
            review.RestartRequired = review.ProfilesChanged;

            review.Warnings.AddRange(
                GlobalConfigSnapshotRules.CollectWarnings(right, context));
            if (right.Profiles != null
                && !ProfilesContain(right.Profiles, right.Profiles.ActiveProfile)
                && !review.Warnings.Exists(warning => string.Equals(warning.Code,
                    GlobalConfigCode.MissingActiveProfile, StringComparison.Ordinal)))
            {
                review.Warnings.Add(new SnapshotWarning
                {
                    Code = GlobalConfigCode.MissingActiveProfile,
                    Kind = "profiles",
                    DefName = right.Profiles.ActiveProfile,
                    Message = "Active profile '" + right.Profiles.ActiveProfile
                        + "' is not present in the applied profiles."
                });
            }
            CollectWarningSummary(review);
            return review;
        }

        private static void CollectWarningSummary(GlobalConfigReview review)
        {
            SortedSet<string> missingDefs =
                new SortedSet<string>(StringComparer.Ordinal);
            SortedSet<string> missingMods =
                new SortedSet<string>(StringComparer.Ordinal);
            foreach (SnapshotWarning warning in review.Warnings)
            {
                if (warning == null || string.IsNullOrWhiteSpace(warning.DefName))
                {
                    continue;
                }
                string defName = warning.DefName.Trim();
                if (string.Equals(warning.Code, SnapshotCode.MissingDef,
                    StringComparison.Ordinal))
                {
                    missingDefs.Add(defName);
                }
                else if (string.Equals(warning.Code, GlobalConfigCode.MissingMod,
                    StringComparison.Ordinal))
                {
                    missingMods.Add(defName);
                }
            }
            review.MissingDefs = new List<string>(missingDefs);
            review.MissingMods = new List<string>(missingMods);
        }

        private static bool ProfilesContain(GlobalConfigProfilesData profiles,
            string activeProfile)
        {
            foreach (GlobalConfigProfileData? profile in profiles.Profiles
                ?? new List<GlobalConfigProfileData>())
            {
                if (profile != null && string.Equals(profile.Profile, activeProfile,
                    StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        private static int CountChangedSettings(GlobalConfigSettingsData? left,
            GlobalConfigSettingsData? right)
        {
            if (left == null && right == null)
            {
                return 0;
            }
            if (left == null || right == null)
            {
                return 1;
            }
            using JsonDocument leftDocument =
                JsonDocument.Parse(JsonSerializer.Serialize(left, CompareOptions));
            using JsonDocument rightDocument =
                JsonDocument.Parse(JsonSerializer.Serialize(right, CompareOptions));
            Dictionary<string, string> leftValues =
                new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (JsonProperty property in leftDocument.RootElement.EnumerateObject())
            {
                leftValues[property.Name] = property.Value.GetRawText();
            }
            int changed = 0;
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (JsonProperty property in rightDocument.RootElement.EnumerateObject())
            {
                seen.Add(property.Name);
                if (!leftValues.TryGetValue(property.Name, out string? oldValue)
                    || !string.Equals(oldValue, property.Value.GetRawText(),
                        StringComparison.Ordinal))
                {
                    changed++;
                }
            }
            foreach (string propertyName in leftValues.Keys)
            {
                if (!seen.Contains(propertyName))
                {
                    changed++;
                }
            }
            return changed;
        }

        private sealed class LibraryDiff
        {
            public int Added;
            public int Removed;
            public int Changed;

            public bool Any
            {
                get { return Added > 0 || Removed > 0 || Changed > 0; }
            }
        }

        private static LibraryDiff DiffLibrary<T>(IEnumerable<T?>? left,
            IEnumerable<T?>? right, Func<T, string?> keySelector)
            where T : class
        {
            Dictionary<string, T> leftMap = ToMap(left, keySelector);
            Dictionary<string, T> rightMap = ToMap(right, keySelector);
            LibraryDiff diff = new LibraryDiff();
            foreach (KeyValuePair<string, T> pair in rightMap)
            {
                if (!leftMap.TryGetValue(pair.Key, out T? oldValue))
                {
                    diff.Added++;
                }
                else if (!string.Equals(Serialize(oldValue), Serialize(pair.Value),
                    StringComparison.Ordinal))
                {
                    diff.Changed++;
                }
            }
            foreach (string key in leftMap.Keys)
            {
                if (!rightMap.ContainsKey(key))
                {
                    diff.Removed++;
                }
            }
            return diff;
        }

        private static Dictionary<string, T> ToMap<T>(IEnumerable<T?>? items,
            Func<T, string?> keySelector)
            where T : class
        {
            Dictionary<string, T> map = new Dictionary<string, T>(StringComparer.Ordinal);
            if (items == null)
            {
                return map;
            }
            int index = 0;
            foreach (T? item in items)
            {
                if (item == null)
                {
                    continue;
                }
                string key = (keySelector(item) ?? "").Trim();
                if (key.Length == 0)
                {
                    key = "#" + (index++).ToString(CultureInfo.InvariantCulture);
                }
                map[key] = item;
            }
            return map;
        }

        private static string Serialize<T>(T value)
        {
            return JsonSerializer.Serialize(value, CompareOptions);
        }
    }
}
