using System;
using System.IO;
using System.Linq;
using AbysmalOrderedWork.Core;
using RimWorld;
using Verse;

namespace AbysmalOrderedWork.Config
{
    /// <summary>
    /// Filesystem layout for the global configuration. No loading or writing belongs here.
    /// </summary>
    public static class WorkConfigPaths
    {
        public const string ActiveProfileFile = "active-profile.txt";
        public const string ReferenceFile = "reference.json";
        public const string RootDirectoryName = "AbysmalOrderedWork";
        public const string ModSettingsFile = "Mod_AbysmalOrderedWork_AbysmalOrderedWorkMod.xml";
        public const string GlobalConfigExtension = GlobalConfigNameRules.FileSuffix;
        public const string GlobalConfigFile = GlobalConfigNameRules.DefaultName
            + GlobalConfigNameRules.FileSuffix;

        public static string ConfigFolderPath
        {
            get { return GenFilePaths.ConfigFolderPath; }
        }

        public static string RootDirectory
        {
            get { return Path.Combine(ConfigFolderPath, RootDirectoryName); }
        }

        /// <summary>
        /// Fixed ModSettings XML name RimWorld writes for this Mod type
        /// (LoadedModManager.GetSettingsFilename uses the content folder name
        /// and the Mod class name). Never configurable and never a directory.
        /// </summary>
        public static string ModSettingsPath
        {
            get { return Path.Combine(ConfigFolderPath, ModSettingsFile); }
        }

        public static string ProfilesDirectory
        {
            get { return Path.Combine(RootDirectory, "profiles"); }
        }

        public static string BackupsDirectory
        {
            get { return Path.Combine(RootDirectory, "backups"); }
        }

        public static string ActiveProfilePath
        {
            get { return Path.Combine(RootDirectory, ActiveProfileFile); }
        }

        /// <summary>
        /// Fixed folder holding every named portable perfect-copy global
        /// configuration snapshot (name + ".owconfig.json"). The folder and the
        /// legacy default file name are never configurable.
        /// </summary>
        public static string GlobalConfigDirectory
        {
            get { return RootDirectory; }
        }

        /// <summary>
        /// Fixed default/legacy portable perfect-copy snapshot path. Named
        /// snapshots live beside it in <see cref="GlobalConfigDirectory"/>.
        /// </summary>
        public static string GlobalConfigPath
        {
            get { return Path.Combine(GlobalConfigDirectory, GlobalConfigFile); }
        }

        public static string ReferencePath
        {
            get { return Path.Combine(RootDirectory, ReferenceFile); }
        }

        public static string ProfilePath(string profile)
        {
            return Path.Combine(ProfilesDirectory, SanitizeProfile(profile) + ".json");
        }

        public static string PendingPath(string profile)
        {
            return Path.Combine(ProfilesDirectory, SanitizeProfile(profile) + ".pending.json");
        }

        public static string BackupPath(string profile)
        {
            return Path.Combine(BackupsDirectory,
                SanitizeProfile(profile) + "." + DateTime.UtcNow.ToString("yyyyMMddHHmmss") + ".json");
        }

        public static string SanitizeProfile(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return "default";
            }
            char[] invalid = Path.GetInvalidFileNameChars();
            return new string(name.Trim().Select(c => invalid.Contains(c) ? '_' : c).ToArray());
        }
    }
}
