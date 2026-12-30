using System.Collections.Generic;
using System.IO;
using RimWorld;
using Verse;

namespace AbysmalOrderedWork.Config
{
    /// <summary>
    /// Compatibility facade for the global configuration. Paths, serialization and
    /// profile resolution live in their respective services.
    /// </summary>
    public static class WorkConfigStore
    {
        public const int CurrentSchemaVersion = 3;
        private static WorkConfigLoadResult? cachedActive;
        private static WorkConfigProfile? cachedEditing;
        private static string? cachedEditingName;
        private static bool cacheValid;
        private static string? cachedSelectedProfile;
        private static bool selectedProfileCached;
        private static WorkConfigProfile? cachedReference;
        private static bool referenceCached;

        /// <summary>
        /// Monotonic revision bumped whenever a profile/reference write or
        /// invalidation happens, so UI caches can invalidate in O(1).
        /// </summary>
        public static int Revision { get; private set; }

        public static string RootDirectory
        {
            get { return WorkConfigPaths.RootDirectory; }
        }

        public static string ProfilesDirectory
        {
            get { return WorkConfigPaths.ProfilesDirectory; }
        }

        public static string ReferencePath
        {
            get { return WorkConfigPaths.ReferencePath; }
        }

        public static string ProfilePath(string profile)
        {
            return WorkConfigPaths.ProfilePath(profile);
        }

        public static string PendingPath(string profile)
        {
            return WorkConfigPaths.PendingPath(profile);
        }

        public static WorkConfigLoadResult LoadActiveWithFallback(string requested)
        {
            return WorkConfigResolver.LoadActiveWithFallback(requested);
        }

        /// <summary>Cached active profile for read-only UI/tooltip consumers.</summary>
        public static WorkConfigLoadResult LoadCachedActive()
        {
            if (!cacheValid || cachedActive == null)
            {
                cachedActive = WorkConfigResolver.LoadActiveWithFallback(LoadSelectedProfileName());
                cacheValid = true;
            }
            return cachedActive!;
        }

        public static WorkConfigProfile LoadEditingProfile(string selected)
        {
            if (cacheValid && cachedEditing != null && cachedEditingName == selected)
            {
                return cachedEditing;
            }
            cachedEditing = WorkConfigResolver.LoadEditingProfile(selected);
            cachedEditingName = selected;
            cacheValid = true;
            return cachedEditing!;
        }

        public static void InvalidateCache()
        {
            cacheValid = false;
            cachedActive = null;
            cachedEditing = null;
            cachedEditingName = null;
            cachedSelectedProfile = null;
            selectedProfileCached = false;
            cachedReference = null;
            referenceCached = false;
            Revision++;
        }

        public static WorkConfigProfile? LoadPending(string profile)
        {
            return WorkConfigResolver.LoadPending(profile);
        }

        public static bool PromotePending(string profile)
        {
            bool result = WorkConfigResolver.PromotePending(profile);
            InvalidateCache();
            return result;
        }

        public static List<WorkTypeDef> GetOrderedVisibleWorkTypes(WorkConfigProfile profile)
        {
            return WorkConfigProfileService.GetOrderedVisibleWorkTypes(profile);
        }

        public static WorkConfigProfile? TryLoad(string path)
        {
            return WorkConfigSerializer.TryLoad(path);
        }

        public static bool SavePending(WorkConfigProfile profile)
        {
            bool result = WorkConfigSerializer.SavePending(profile);
            InvalidateCache();
            return result;
        }

        public static bool SaveProfile(WorkConfigProfile profile, bool backupExisting)
        {
            bool result = WorkConfigSerializer.SaveProfile(profile, backupExisting);
            InvalidateCache();
            return result;
        }

        public static WorkConfigProfile? LoadReference()
        {
            if (!referenceCached || cachedReference == null)
            {
                cachedReference = WorkConfigSerializer.LoadReference();
                referenceCached = cachedReference != null;
            }
            return cachedReference;
        }

        public static bool EnsureReference()
        {
            bool result = WorkConfigSerializer.EnsureReference();
            InvalidateCache();
            return result;
        }

        public static WorkConfigProfile BuildReferenceProfile(string name)
        {
            return WorkConfigProfileService.BuildReferenceProfile(name);
        }

        public static void Normalize(WorkConfigProfile profile)
        {
            WorkConfigProfileService.Normalize(profile);
        }

        public static string LoadSelectedProfileName()
        {
            if (!selectedProfileCached)
            {
                cachedSelectedProfile = WorkConfigResolver.LoadSelectedProfileName();
                selectedProfileCached = true;
            }
            return cachedSelectedProfile!;
        }

        public static void SaveSelectedProfileName(string profile)
        {
            WorkConfigResolver.SaveSelectedProfileName(profile);
            InvalidateCache();
            cachedSelectedProfile = profile;
            selectedProfileCached = true;
        }

        /// <summary>
        /// Read-only plan for the approved inside-save cleanup: resolves the
        /// selected structural profile, its pending edit and the vanilla
        /// reference without writing any file or touching named profiles,
        /// full config profiles or global libraries.
        /// </summary>
        public static WorkConfigCleanupPlan BuildSaveCleanupPlan()
        {
            string selected = LoadSelectedProfileName();
            WorkConfigProfile? active = TryLoad(WorkConfigPaths.ProfilePath(selected));
            WorkConfigProfile? reference = LoadReference();
            bool pending = File.Exists(WorkConfigPaths.PendingPath(selected));
            return WorkConfigCleanupRules.BuildPlan(selected, active, reference,
                pending, WorkConfigPaths.ProfilesDirectory);
        }

        /// <summary>
        /// Save cleanup profile revert through the existing profile APIs: loads
        /// the reference (bootstrapping only when missing), rewrites only the
        /// selected structural profile to the vanilla reference, clears only its
        /// pending structural edit, re-saves the selected profile name and
        /// invalidates profile caches. Named profiles, full config profiles and
        /// libraries stay untouched. Restart applies the vanilla structure.
        /// </summary>
        public static WorkConfigCleanupResult RevertActiveProfileForSaveCleanup()
        {
            string selected = LoadSelectedProfileName();
            WorkConfigProfile? reference = LoadReference();
            if (reference == null)
            {
                EnsureReference();
                reference = LoadReference();
            }
            if (reference == null)
            {
                return new WorkConfigCleanupResult
                {
                    Success = false,
                    ProfileName = selected,
                    ErrorMessage = "Reference profile is missing."
                };
            }
            WorkConfigCleanupResult result = WorkConfigCleanupStore.RevertActiveProfile(
                reference, selected, WorkConfigPaths.ProfilesDirectory);
            if (!result.Success || result.NoOp)
            {
                return result;
            }
            SaveSelectedProfileName(selected);
            InvalidateCache();
            return result;
        }
    }
}
