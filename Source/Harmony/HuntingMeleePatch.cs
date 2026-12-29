using HarmonyLib;
using AbysmalOrderedWork.Services;
using RimWorld;
using Verse;

namespace AbysmalOrderedWork.Harmony
{
    /// <summary>
    /// Compatibility patch for the hunting 3-state policy. In Vanilla mode it
    /// has no effect. In SearchRanged/MeleeFallback it lets a hunt start when
    /// vanilla skips because the pawn has no usable ranged weapon (for example
    /// a special weapon), so pre-work can search/equip or apply the configured
    /// cancel/fallback policy. A per-pawn hunt backoff keeps SearchRanged from
    /// looping; explicit player-forced hunts are respected.
    /// </summary>
    [HarmonyPatch(typeof(WorkGiver_HunterHunt),
        nameof(WorkGiver_HunterHunt.ShouldSkip))]
    internal static class HuntingMeleePatch
    {
        [HarmonyPostfix]
        private static void Postfix(Pawn pawn, bool forced, ref bool __result)
        {
            if (!__result
                || !EquipmentPreWorkService.ShouldAllowHuntingStart(pawn, forced))
            {
                return;
            }
            __result = false;
        }
    }
}
