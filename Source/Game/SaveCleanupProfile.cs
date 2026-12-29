using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace AbysmalOrderedWork.Config
{
    public sealed class WorkConfigCleanupPlan
    {
        public string SelectedProfileName { get; set; } = "";
        public string ProfilePath { get; set; } = "";
        public string PendingPath { get; set; } = "";
        public bool ReferenceAvailable { get; set; }
        public bool ActiveProfileExists { get; set; }
        public bool PendingExists { get; set; }
        public bool NeedsRevert { get; set; }
    }

    public sealed class WorkConfigCleanupResult
    {
        public bool Success { get; set; }
        public bool NoOp { get; set; }
        public string ErrorMessage { get; set; } = "";
        public string ProfileName { get; set; } = "";
        public bool ProfileReverted { get; set; }
        public bool PendingCleared { get; set; }
    }

    /// <summary>
    /// Pure profile comparison and vanilla/reference rebuild rules used by the
    /// approved inside-save cleanup. Only the active structural profile and its
    /// pending edit are targeted; named structural profiles, full global config
    /// profiles and global libraries are never part of the plan.
    /// </summary>
    public static class WorkConfigCleanupRules
    {
        public static WorkConfigProfile? BuildVanillaProfile(
            WorkConfigProfile? reference, string? profileName)
        {
            if (reference == null)
            {
                return null;
            }
            string name = WorkConfigPaths.SanitizeProfile(profileName ?? "default");
            WorkConfigProfile clone = WorkConfigProfileService.CloneForProfile(
                reference, name);
            clone.SchemaVersion = WorkConfigStore.CurrentSchemaVersion;
            List<string> remove = clone.WorkTypes.Keys
                .Where(IsRemovedProfileWorkType)
                .ToList();
            for (int i = 0; i < remove.Count; i++)
            {
                clone.WorkTypes.Remove(remove[i]);
            }
            WorkConfigProfileService.Normalize(clone);
            return clone;
        }

        public static bool MatchesReferenceBaseline(WorkConfigProfile? profile,
            WorkConfigProfile? reference)
        {
            if (profile == null || reference == null
                || profile.WorkTypes == null || reference.WorkTypes == null)
            {
                return false;
            }
            if (profile.WorkTypes.Keys.Any(IsRemovedProfileWorkType))
            {
                return false;
            }
            List<KeyValuePair<string, WorkTypeConfig>> baseline =
                reference.WorkTypes
                    .Where(pair => !IsRemovedProfileWorkType(pair.Key)
                        && pair.Value != null)
                    .OrderBy(pair => pair.Key, StringComparer.Ordinal)
                    .ToList();
            if (profile.WorkTypes.Count != baseline.Count)
            {
                return false;
            }
            for (int i = 0; i < baseline.Count; i++)
            {
                string key = baseline[i].Key;
                WorkTypeConfig expected = baseline[i].Value;
                if (!profile.WorkTypes.TryGetValue(key, out WorkTypeConfig? actual)
                    || actual == null)
                {
                    return false;
                }
                if (actual.Vanilla != expected.Vanilla
                    || !string.Equals(actual.Base ?? "", expected.Base ?? "",
                        StringComparison.Ordinal)
                    || !string.Equals(actual.Label ?? "", expected.Label ?? "",
                        StringComparison.Ordinal)
                    || !string.Equals(actual.ActionWord ?? "", expected.ActionWord ?? "",
                        StringComparison.Ordinal)
                    || !string.Equals(actual.Description ?? "",
                        expected.Description ?? "", StringComparison.Ordinal)
                    || actual.Visible != expected.Visible
                    || actual.Hidden != expected.Hidden
                    || actual.Order != expected.Order
                    || !string.Equals(actual.Mod ?? "", expected.Mod ?? "",
                        StringComparison.Ordinal)
                    || !string.Equals(actual.EquipmentSetId ?? "",
                        expected.EquipmentSetId ?? "", StringComparison.Ordinal))
                {
                    return false;
                }
                if (!GiversMatch(actual.Givers, expected.Givers))
                {
                    return false;
                }
            }
            return true;
        }

        public static bool NeedsRevert(WorkConfigProfile? activeProfile,
            WorkConfigProfile? reference, bool pendingExists)
        {
            return pendingExists || reference == null || activeProfile == null
                || !MatchesReferenceBaseline(activeProfile, reference);
        }

        public static WorkConfigCleanupPlan BuildPlan(string? selectedProfileName,
            WorkConfigProfile? activeProfile, WorkConfigProfile? reference,
            bool pendingExists, string? profilesDirectory)
        {
            string name = WorkConfigPaths.SanitizeProfile(selectedProfileName ?? "default");
            string directory = string.IsNullOrWhiteSpace(profilesDirectory)
                ? ""
                : profilesDirectory!;
            return new WorkConfigCleanupPlan
            {
                SelectedProfileName = name,
                ProfilePath = string.IsNullOrEmpty(directory)
                    ? ""
                    : Path.Combine(directory, name + ".json"),
                PendingPath = string.IsNullOrEmpty(directory)
                    ? ""
                    : Path.Combine(directory, name + ".pending.json"),
                ReferenceAvailable = reference != null,
                ActiveProfileExists = activeProfile != null,
                PendingExists = pendingExists,
                NeedsRevert = NeedsRevert(activeProfile, reference, pendingExists)
            };
        }

        private static bool IsRemovedProfileWorkType(string key)
        {
            return !string.IsNullOrEmpty(key)
                && key.StartsWith("AbysmalOrderedWork_", StringComparison.Ordinal);
        }

        private static bool GiversMatch(List<GiverConfig>? actual,
            List<GiverConfig>? expected)
        {
            List<GiverConfig> left = (actual ?? new List<GiverConfig>())
                .Where(value => value != null)
                .OrderBy(value => value.Order)
                .ThenBy(value => value.DefName ?? "", StringComparer.Ordinal)
                .ToList();
            List<GiverConfig> right = (expected ?? new List<GiverConfig>())
                .Where(value => value != null)
                .OrderBy(value => value.Order)
                .ThenBy(value => value.DefName ?? "", StringComparer.Ordinal)
                .ToList();
            if (left.Count != right.Count)
            {
                return false;
            }
            for (int i = 0; i < left.Count; i++)
            {
                if (left[i].Order != right[i].Order
                    || !string.Equals(left[i].DefName ?? "", right[i].DefName ?? "",
                        StringComparison.Ordinal)
                    || !string.Equals(left[i].Mod ?? "", right[i].Mod ?? "",
                        StringComparison.Ordinal))
                {
                    return false;
                }
            }
            return true;
        }
    }

    /// <summary>
    /// Explicit-path profile file store for cleanup. Runtime callers pass the
    /// existing fixed WorkConfigPaths locations through WorkConfigStore; tests
    /// pass temporary directories. It rewrites only the selected structural
    /// profile atomically and deletes only its validated pending edit; named
    /// profiles, full config profiles and libraries are untouched. Failed
    /// pending deletion rolls the profile rewrite back.
    /// </summary>
    public static class WorkConfigCleanupStore
    {
        private static readonly JsonSerializerOptions JsonOptions =
            new JsonSerializerOptions
            {
                WriteIndented = true,
                PropertyNameCaseInsensitive = true
            };

        public static WorkConfigProfile? LoadProfileFile(string? path)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                {
                    return null;
                }
                WorkConfigProfile? profile = JsonSerializer.Deserialize<WorkConfigProfile>(
                    File.ReadAllText(path!), JsonOptions);
                if (profile == null
                    || profile.SchemaVersion != WorkConfigStore.CurrentSchemaVersion)
                {
                    return null;
                }
                WorkConfigProfileService.Normalize(profile);
                return profile;
            }
            catch
            {
                return null;
            }
        }

        public static bool WriteProfileFile(string? path, WorkConfigProfile? profile)
        {
            if (string.IsNullOrWhiteSpace(path) || profile == null)
            {
                return false;
            }
            profile.SchemaVersion = WorkConfigStore.CurrentSchemaVersion;
            WorkConfigProfileService.Normalize(profile);
            string temp = path! + ".tmp";
            try
            {
                string? directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory!);
                }
                File.WriteAllText(temp,
                    JsonSerializer.Serialize(profile, JsonOptions));
                if (File.Exists(path))
                {
                    File.Replace(temp, path, null);
                }
                else
                {
                    File.Move(temp, path);
                }
                return true;
            }
            catch
            {
                try
                {
                    if (File.Exists(temp))
                    {
                        File.Delete(temp);
                    }
                }
                catch
                {
                    // The original write failure is what the caller reports.
                }
                return false;
            }
        }

        public static WorkConfigCleanupResult RevertActiveProfile(
            WorkConfigProfile? reference, string? selectedProfileName,
            string? profilesDirectory)
        {
            if (reference == null)
            {
                return Failure("Reference profile is missing.");
            }
            if (string.IsNullOrWhiteSpace(profilesDirectory))
            {
                return Failure("Profiles directory is invalid.");
            }
            string normalizedProfiles;
            try
            {
                string raw = profilesDirectory!.Trim();
                if (raw.Contains('\0') || !Path.IsPathRooted(raw))
                {
                    return Failure("Profiles directory must be absolute.");
                }
                normalizedProfiles = Path.TrimEndingDirectorySeparator(
                    Path.GetFullPath(raw));
            }
            catch (Exception exception)
            {
                return Failure(exception.Message);
            }
            string name = WorkConfigPaths.SanitizeProfile(
                selectedProfileName ?? "default");
            string profilePath = Path.Combine(normalizedProfiles, name + ".json");
            string pendingPath = Path.Combine(normalizedProfiles,
                name + ".pending.json");
            string? profileParent = Path.GetDirectoryName(Path.GetFullPath(profilePath));
            string? pendingParent = Path.GetDirectoryName(Path.GetFullPath(pendingPath));
            if (!string.Equals(profileParent, normalizedProfiles,
                    StringComparison.OrdinalIgnoreCase)
                || !string.Equals(pendingParent, normalizedProfiles,
                    StringComparison.OrdinalIgnoreCase))
            {
                return Failure("Profile paths are not direct children of the profiles directory.");
            }

            WorkConfigProfile? active = LoadProfileFile(profilePath);
            bool pendingExists = File.Exists(pendingPath);
            if (!WorkConfigCleanupRules.NeedsRevert(active, reference, pendingExists))
            {
                return new WorkConfigCleanupResult
                {
                    Success = true,
                    NoOp = true,
                    ProfileName = name
                };
            }
            WorkConfigProfile? vanilla = WorkConfigCleanupRules.BuildVanillaProfile(
                reference, name);
            if (vanilla == null)
            {
                return Failure("Could not build the vanilla reference profile.");
            }
            string? oldProfileText = null;
            bool profileExisted = File.Exists(profilePath);
            if (profileExisted)
            {
                try
                {
                    oldProfileText = File.ReadAllText(profilePath);
                }
                catch (Exception exception)
                {
                    return Failure("Could not read the active profile before revert: "
                        + exception.Message);
                }
            }
            try
            {
                Directory.CreateDirectory(normalizedProfiles);
            }
            catch (Exception exception)
            {
                return Failure(exception.Message);
            }
            if (!WriteProfileFile(profilePath, vanilla))
            {
                return Failure("Could not write the vanilla reference profile.");
            }
            if (pendingExists)
            {
                try
                {
                    File.Delete(pendingPath);
                }
                catch (Exception exception)
                {
                    bool rolledBack = oldProfileText != null
                        ? WriteProfileText(profilePath, oldProfileText)
                        : TryDeleteProfile(profilePath, profileExisted);
                    return Failure("Could not clear pending structural edits: "
                        + exception.Message
                        + (rolledBack
                            ? " The active profile was rolled back."
                            : " The active profile rollback also failed."));
                }
            }
            return new WorkConfigCleanupResult
            {
                Success = true,
                NoOp = false,
                ProfileName = name,
                ProfileReverted = true,
                PendingCleared = pendingExists
            };
        }

        private static bool WriteProfileText(string path, string text)
        {
            string temp = path + ".tmp";
            try
            {
                File.WriteAllText(temp, text);
                if (File.Exists(path))
                {
                    File.Replace(temp, path, null);
                }
                else
                {
                    File.Move(temp, path);
                }
                return true;
            }
            catch
            {
                try
                {
                    if (File.Exists(temp))
                    {
                        File.Delete(temp);
                    }
                }
                catch
                {
                    // Rollback failure is reported by the caller.
                }
                return false;
            }
        }

        private static bool TryDeleteProfile(string path, bool existed)
        {
            if (existed)
            {
                return false;
            }
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static WorkConfigCleanupResult Failure(string message)
        {
            return new WorkConfigCleanupResult
            {
                Success = false,
                ErrorMessage = message ?? ""
            };
        }
    }
}
