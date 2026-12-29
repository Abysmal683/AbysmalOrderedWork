using System.Collections.Generic;

namespace AbysmalOrderedWork.Core
{
    /// <summary>
    /// Per-save focus configuration: save-local focus presets plus the one-time
    /// migration/seeding marker and an in-memory revision used for cache
    /// invalidation. Pure data; no IO, no static caches and no global library
    /// references.
    /// </summary>
    public sealed class SaveFocusConfig
    {
        public const int CurrentSchemaVersion = 1;

        public int SchemaVersion { get; set; } = CurrentSchemaVersion;

        /// <summary>
        /// One-time migration/seeding marker. Once true the save-local preset
        /// library is authoritative and never re-syncs from the global library.
        /// </summary>
        public bool Initialized { get; set; }

        /// <summary>
        /// In-memory revision bumped on every local save, delete, import or
        /// migration/seeding change. Not scribed: caches use it for invalidation
        /// during the loaded game and reset with the game context.
        /// </summary>
        public int Revision { get; private set; }

        internal void BumpRevision()
        {
            Revision++;
        }

        public List<FocusPresetData> Presets { get; set; } =
            new List<FocusPresetData>();
    }
}
