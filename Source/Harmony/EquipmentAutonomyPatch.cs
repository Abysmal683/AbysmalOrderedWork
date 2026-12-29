using HarmonyLib;
using AbysmalOrderedWork.Services;
using Verse;

namespace AbysmalOrderedWork.Harmony
{
    [HarmonyPatch(typeof(Pawn), "Tick")]
    internal static class EquipmentAutonomyPatch
    {
        [HarmonyPostfix]
        private static void Postfix(Pawn __instance)
        {
            EquipmentAutonomyService.Tick(__instance);
        }
    }
}
