using System.Collections.Generic;
using OrderedWork.Core;
using RimWorld;
using Verse;

namespace OrderedWork.Data
{
    /// <summary>
    /// One saved per-pawn policy record. <see cref="order"/> is the persisted
    /// per-pawn WorkType order; the sparse override tables are additive.
    /// </summary>
    public class PawnWorkOrder : IExposable
    {
        public const int CurrentPolicySchemaVersion = 9;

        public Pawn pawn = null!;
        public string pawnId = "";
        public int policySchemaVersion = CurrentPolicySchemaVersion;
        // Runtime-only revision used by UI view caches; intentionally not scribed.
        public int orderVersion;

        // Persisted per-pawn WorkType order.
        public List<string> workTypeOrder = new List<string>();
        public List<PawnWorkOverride> workOverrides = new List<PawnWorkOverride>();
        public List<PawnWorkGiverOrder> workGiverOrders = new List<PawnWorkGiverOrder>();

        public string schedulePresetId = "";
        public List<PawnScheduleOverride> scheduleOverrides = new List<PawnScheduleOverride>();
        public List<PawnHourFocusOverride> hourFocusOverrides = new List<PawnHourFocusOverride>();

        public List<PawnZoneBinding> zones = new List<PawnZoneBinding>();
        // R47 S76: shared normal-zone assignment inherited by linked maps (resolved
        // per map by area label). HasSharedNormalZone=false means no shared binding;
        // true with SharedNormalZoneUnrestricted=true means explicit Unrestricted
        // (none), distinct from "no shared binding". `zones` now holds per-map
        // overrides only (unlinked maps, explicit Unrestricted included).
        public bool hasSharedNormalZone;
        public bool sharedNormalZoneUnrestricted;
        public string sharedNormalZoneArea = "";
        // R48 S77: the legacy pawn-wide safe-zone mode/keys/enable override were
        // removed and are no longer scribed or normalized; per-pawn safe-zone
        // overrides live only in the per-map list below.
        // R39: additive per-map safe-zone list overrides (presence = Own for that map).
        public List<PawnSafeZoneList> safeZoneMapLists = new List<PawnSafeZoneList>();
        // S39a: previous allowed area per map while safe mode owns the restriction.
        public List<PawnSafeZoneMemory> safeZoneRestore = new List<PawnSafeZoneMemory>();

        // Equipment assignments are pawn-scoped; WorkType assignment lives in WorkTypeConfig.
        public List<string> mandatoryEquipmentSetIds = new List<string>();
        public List<string> emergencyEquipmentSetIds = new List<string>();
        public List<string> principalEquipmentSetIds = new List<string>();
        public List<PawnEquipmentOverride> equipmentOverrides = new List<PawnEquipmentOverride>();
        // Persisted per-pawn order for the Required inventory view and search.
        // Stores inventory group ids (GUID); legacy def-name entries are dropped.
        public List<string> inventoryOrder = new List<string>();
        // Pawn-owned custom inventory groups created by generic add.
        public List<PawnInventoryGroup> inventoryGroups = new List<PawnInventoryGroup>();

        /// <summary>
        /// Runtime-only: while the current tick is below this value, vanilla SetPriority
        /// capture is ignored for this pawn (post-spawn / post-resurrection settling).
        /// Not scribed.
        /// </summary>
        public int captureSuppressedUntilTick;

        /// <summary>Runtime-only WorkType captured when a queued Equip now intent is created.</summary>
        public WorkTypeDef? equipmentActiveWorkType;

        /// <summary>Runtime flag for a queued Equip now intent limited to the primary.</summary>
        public bool equipmentPrimaryOnlyIntent;

        // Runtime-only B6 debug overlay; never scribed.
        public IntVec3 equipmentDebugCenter;
        public IntVec3 equipmentDebugSecondCenter;
        public int equipmentDebugRadius;
        public bool equipmentDebugValid;
        public bool equipmentDebugSecondValid;

        public void ExposeData()
        {
            Scribe_References.Look(ref pawn, "pawn");
            Scribe_Values.Look(ref pawnId, "pawnId", "");
            Scribe_Values.Look(ref policySchemaVersion, "policySchemaVersion", 1);
            Scribe_Collections.Look(ref workTypeOrder, "workTypeOrder", LookMode.Value);
            Scribe_Collections.Look(ref workOverrides, "workOverrides", LookMode.Deep);
            Scribe_Collections.Look(ref workGiverOrders, "workGiverOrders", LookMode.Deep);
            Scribe_Values.Look(ref schedulePresetId, "schedulePresetId", "");
            Scribe_Collections.Look(ref scheduleOverrides, "scheduleOverrides", LookMode.Deep);
            Scribe_Collections.Look(ref hourFocusOverrides, "hourFocusOverrides", LookMode.Deep);
            Scribe_Collections.Look(ref zones, "zones", LookMode.Deep);
            Scribe_Values.Look(ref hasSharedNormalZone, "hasSharedNormalZone", false);
            Scribe_Values.Look(ref sharedNormalZoneUnrestricted,
                "sharedNormalZoneUnrestricted", false);
            Scribe_Values.Look(ref sharedNormalZoneArea, "sharedNormalZoneArea", "");
            Scribe_Collections.Look(ref safeZoneMapLists, "safeZoneMapLists", LookMode.Deep);
            Scribe_Collections.Look(ref safeZoneRestore, "safeZoneRestore", LookMode.Deep);
            Scribe_Collections.Look(ref mandatoryEquipmentSetIds, "mandatoryEquipmentSetIds", LookMode.Value);
            Scribe_Collections.Look(ref emergencyEquipmentSetIds, "emergencyEquipmentSetIds", LookMode.Value);
            Scribe_Collections.Look(ref principalEquipmentSetIds, "principalEquipmentSetIds", LookMode.Value);
            Scribe_Collections.Look(ref equipmentOverrides, "equipmentOverrides", LookMode.Deep);
            Scribe_Collections.Look(ref inventoryOrder, "inventoryOrder", LookMode.Value);
            Scribe_Collections.Look(ref inventoryGroups, "inventoryGroups", LookMode.Deep);

            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                if (sharedNormalZoneArea == null) sharedNormalZoneArea = "";
                if (workTypeOrder == null) workTypeOrder = new List<string>();
                if (workOverrides == null) workOverrides = new List<PawnWorkOverride>();
                if (workGiverOrders == null) workGiverOrders = new List<PawnWorkGiverOrder>();
                if (scheduleOverrides == null) scheduleOverrides = new List<PawnScheduleOverride>();
                if (hourFocusOverrides == null) hourFocusOverrides = new List<PawnHourFocusOverride>();
                if (safeZoneMapLists == null) safeZoneMapLists = new List<PawnSafeZoneList>();
                if (safeZoneRestore == null) safeZoneRestore = new List<PawnSafeZoneMemory>();
                if (mandatoryEquipmentSetIds == null) mandatoryEquipmentSetIds = new List<string>();
                if (emergencyEquipmentSetIds == null) emergencyEquipmentSetIds = new List<string>();
                if (principalEquipmentSetIds == null) principalEquipmentSetIds = new List<string>();
                if (equipmentOverrides == null) equipmentOverrides = new List<PawnEquipmentOverride>();
                if (inventoryOrder == null) inventoryOrder = new List<string>();
                if (inventoryGroups == null) inventoryGroups = new List<PawnInventoryGroup>();
            }
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                NormalizePolicy();
            }
        }

        public void NormalizePolicy()
        {
            if (pawn != null && string.IsNullOrEmpty(pawnId))
            {
                pawnId = pawn.GetUniqueLoadID();
            }
            if (policySchemaVersion <= 0)
            {
                policySchemaVersion = 1;
            }
            if (workTypeOrder == null) workTypeOrder = new List<string>();
            if (workOverrides == null) workOverrides = new List<PawnWorkOverride>();
            if (workGiverOrders == null) workGiverOrders = new List<PawnWorkGiverOrder>();
            if (scheduleOverrides == null) scheduleOverrides = new List<PawnScheduleOverride>();
            if (hourFocusOverrides == null) hourFocusOverrides = new List<PawnHourFocusOverride>();
            if (zones == null) zones = new List<PawnZoneBinding>();
            if (sharedNormalZoneArea == null) sharedNormalZoneArea = "";
            if (!hasSharedNormalZone)
            {
                sharedNormalZoneUnrestricted = false;
                sharedNormalZoneArea = "";
            }
            else if (sharedNormalZoneUnrestricted)
            {
                sharedNormalZoneArea = "";
            }
            else
            {
                sharedNormalZoneArea = SafeZoneRules.NormalizeSharedAreaName(sharedNormalZoneArea);
                if (sharedNormalZoneArea.Length == 0)
                {
                    hasSharedNormalZone = false;
                }
            }
            if (safeZoneMapLists == null) safeZoneMapLists = new List<PawnSafeZoneList>();
            if (safeZoneRestore == null) safeZoneRestore = new List<PawnSafeZoneMemory>();
            if (mandatoryEquipmentSetIds == null) mandatoryEquipmentSetIds = new List<string>();
            if (emergencyEquipmentSetIds == null) emergencyEquipmentSetIds = new List<string>();
            if (principalEquipmentSetIds == null) principalEquipmentSetIds = new List<string>();
            if (equipmentOverrides == null) equipmentOverrides = new List<PawnEquipmentOverride>();
            if (inventoryOrder == null) inventoryOrder = new List<string>();
            if (inventoryGroups == null) inventoryGroups = new List<PawnInventoryGroup>();

            PolicyValidation.Normalize(workOverrides);
            PolicyValidation.NormalizeWorkGivers(workGiverOrders);
            PolicyValidation.Normalize(scheduleOverrides);
            PolicyValidation.NormalizeHourFocus(hourFocusOverrides);
            PolicyValidation.Normalize(zones);
            PolicyValidation.NormalizeSafeZoneMapLists(safeZoneMapLists);
            PolicyValidation.NormalizeSafeZoneMemories(safeZoneRestore);
            if (policySchemaVersion < CurrentPolicySchemaVersion)
            {
                policySchemaVersion = CurrentPolicySchemaVersion;
            }
            PolicyValidation.NormalizeEquipmentSetIds(mandatoryEquipmentSetIds);
            PolicyValidation.NormalizeEquipmentSetIds(emergencyEquipmentSetIds);
            PolicyValidation.NormalizeEquipmentSetIds(principalEquipmentSetIds);
            PolicyValidation.NormalizeEquipmentOverrides(equipmentOverrides);
            PolicyValidation.NormalizePawnInventoryGroups(inventoryGroups);
            inventoryOrder = EquipmentInventoryOrder.Normalize(inventoryOrder);
        }
    }
}