using AbysmalOrderedWork.Config;
using AbysmalOrderedWork.Data;
using RimWorld;
using Verse;

namespace AbysmalOrderedWork.Services
{
    /// <summary>Cheap UI availability checks. Never builds a plan or catalog.</summary>
    internal static class EquipmentActionAvailability
    {
        internal static bool HasAssignedSet(Pawn pawn, PawnWorkOrder? entry)
        {
            if (entry != null
                && (entry.mandatoryEquipmentSetIds.Count > 0
                    || entry.emergencyEquipmentSetIds.Count > 0
                    || entry.principalEquipmentSetIds.Count > 0))
            {
                return true;
            }

            WorkTypeDef? activeWork = ActiveWorkService.GetActiveWorkType(pawn);
            return activeWork != null
                && !string.IsNullOrWhiteSpace(
                    EquipmentSetStore.ResolveWorkTypeSetId(activeWork.defName));
        }
    }
}
