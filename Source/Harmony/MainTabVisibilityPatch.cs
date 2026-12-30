using AbysmalOrderedWork.Core;
using HarmonyLib;
using RimWorld;

namespace AbysmalOrderedWork.Patches
{
    /// <summary>
    /// Presentation-only visibility override for the optional vanilla Work/Schedule
    /// main-tab hide switches. Reads settings per call and never mutates defs or windows;
    /// turning a switch off makes both patches no-ops immediately.
    /// </summary>
    [HarmonyPatch(typeof(MainButtonWorker), nameof(MainButtonWorker.Visible), MethodType.Getter)]
    internal static class Patch_MainButtonWorker_Visible
    {
        private static void Postfix(MainButtonWorker __instance, ref bool __result)
        {
            if (!__result || __instance == null || __instance.def == null)
            {
                return;
            }
            if (MainTabVisibilityRules.IsHidden(__instance.def.defName,
                AbysmalOrderedWorkSettings.HideWorkTab,
                AbysmalOrderedWorkSettings.HideScheduleTab))
            {
                __result = false;
            }
        }
    }

    /// <summary>
    /// Per-tab silent hotkey suppression: the vanilla main-tab hotkey loop calls
    /// <see cref="MainButtonWorker.InterfaceTryActivate"/> without checking visibility,
    /// so return false when the pure rule says this def is currently hidden.
    /// Programmatic <c>MainTabsRoot.ToggleTab</c> stays untouched for other mods.
    /// </summary>
    [HarmonyPatch(typeof(MainButtonWorker), nameof(MainButtonWorker.InterfaceTryActivate))]
    internal static class Patch_MainButtonWorker_InterfaceTryActivate
    {
        private static bool Prefix(MainButtonWorker __instance)
        {
            if (__instance == null || __instance.def == null)
            {
                return true;
            }
            return !MainTabVisibilityRules.IsHidden(__instance.def.defName,
                AbysmalOrderedWorkSettings.HideWorkTab,
                AbysmalOrderedWorkSettings.HideScheduleTab);
        }
    }
}
