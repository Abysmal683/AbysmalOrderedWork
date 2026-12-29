using System;
using System.Collections.Generic;

namespace AbysmalOrderedWork.Core
{
    /// <summary>
    /// Per-save equipment configuration: save-local equipment sets plus the
    /// WorkType defName -> equipment set id assignment map. Pure data; no IO,
    /// no static caches and no references to the global library.
    /// </summary>
    public sealed class SaveEquipmentConfig
    {
        public const int CurrentSchemaVersion = 1;

        public int SchemaVersion { get; set; } = CurrentSchemaVersion;

        /// <summary>
        /// One-time migration/seeding marker. Once true the save-local copy is
        /// authoritative and is never re-synced from the global library.
        /// </summary>
        public bool Initialized { get; set; }

        /// <summary>
        /// In-memory revision bumped on every local save, delete, import or
        /// WorkType map change. Not scribed: caches use it for invalidation
        /// during the loaded game and reset with the game context.
        /// </summary>
        public int Revision { get; private set; }

        internal void BumpRevision()
        {
            Revision++;
        }

        public List<EquipmentSet> EquipmentSets { get; set; } = new List<EquipmentSet>();

        public Dictionary<string, string> WorkTypeEquipmentSetMap { get; set; } =
            new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>
        /// Additive save-local exact-name fallback for WorkType clothing tags
        /// that were missing or not included when the template was seeded or
        /// applied. While no local set with the exact name exists it resolves to
        /// nothing; it reconnects automatically when a local copy with the exact
        /// name is imported or recreated. Explicit map assignments/clears remove
        /// the fallback through the T5 map methods.
        /// </summary>
        public Dictionary<string, string> WorkTypeClothingTagFallbackMap { get; set; } =
            new Dictionary<string, string>(StringComparer.Ordinal);
    }
}
