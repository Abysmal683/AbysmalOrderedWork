using System;
using System.Collections.Generic;

namespace AbysmalOrderedWork.Core
{
    /// <summary>
    /// Save-scoped operations over a <see cref="SaveEquipmentConfig"/>. All reads
    /// return independent copies and every mutation bumps the container revision so
    /// UI/cache owners can invalidate deterministically. Pure data: no IO, no
    /// RimWorld references and no static caches.
    /// </summary>
    public sealed class SaveEquipmentConfigLocalStore
    {
        public SaveEquipmentConfigLocalStore(SaveEquipmentConfig? config)
        {
            Config = config ?? new SaveEquipmentConfig();
        }

        public SaveEquipmentConfig Config { get; }

        public int Revision => Config.Revision;

        public List<EquipmentSet> LoadAll()
        {
            return SaveEquipmentConfigRules.LoadSetCopies(Config);
        }

        public EquipmentSet? TryLoadById(string? id)
        {
            return SaveEquipmentConfigRules.FindSetCopy(Config, id);
        }

        public bool Save(EquipmentSet? set)
        {
            return SaveEquipmentConfigRules.UpsertSet(Config, set);
        }

        public bool Delete(string? id)
        {
            return SaveEquipmentConfigRules.DeleteSet(Config, id);
        }

        public string? GetWorkTypeSetId(string? workTypeDefName)
        {
            return SaveEquipmentConfigRules.LookupWorkTypeSetId(Config, workTypeDefName);
        }

        public bool SetWorkTypeSetId(string? workTypeDefName, string? equipmentSetId)
        {
            return SaveEquipmentConfigRules.SetWorkTypeSetId(Config, workTypeDefName,
                equipmentSetId);
        }

        public bool RemoveWorkTypeSetId(string? workTypeDefName)
        {
            return SaveEquipmentConfigRules.RemoveWorkTypeSetId(Config, workTypeDefName);
        }

        public Dictionary<string, string> WorkTypeAssignments()
        {
            return SaveEquipmentConfigRules.NormalizeWorkTypeMap(
                Config.WorkTypeEquipmentSetMap);
        }
    }

    /// <summary>
    /// Small TTL + revision + context cache used by the RimWorld store facade.
    /// The context token keeps entries from ever crossing game/save boundaries.
    /// </summary>
    public sealed class EquipmentSetCache
    {
        public const int TtlTicks = 250;

        private List<EquipmentSet>? cached;
        private int cachedTick = -1;
        private int cachedVersion = -1;
        private object? cachedContext;

        public List<EquipmentSet>? TryGet(int tick, int version, object? context)
        {
            if (cached == null || !ReferenceEquals(cachedContext, context)
                || cachedVersion != version || cachedTick < 0 || tick < cachedTick
                || tick - cachedTick >= TtlTicks)
            {
                return null;
            }
            return cached;
        }

        public void Set(List<EquipmentSet> sets, int tick, int version, object? context)
        {
            cached = sets ?? new List<EquipmentSet>();
            cachedTick = tick;
            cachedVersion = version;
            cachedContext = context;
        }

        public void Invalidate()
        {
            cached = null;
            cachedTick = -1;
            cachedVersion = -1;
            cachedContext = null;
        }
    }
}
