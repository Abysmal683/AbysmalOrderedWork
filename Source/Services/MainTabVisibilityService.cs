using AbysmalOrderedWork.Core;
using RimWorld;
using Verse;

namespace AbysmalOrderedWork.Services
{
    /// <summary>
    /// Settings-transition helper for the optional vanilla Work/Schedule main-tab
    /// hide switches. Visibility itself is resolved live by the Harmony patches;
    /// this only closes a tab when a switch turns on while that tab is the currently
    /// open tab. Def resolution happens only on that transition, never per frame.
    /// </summary>
    internal static class MainTabVisibilityService
    {
        internal static void OnHideWorkTabChanged(bool previous)
        {
            if (previous == AbysmalOrderedWorkSettings.HideWorkTab)
            {
                return;
            }
            if (AbysmalOrderedWorkSettings.HideWorkTab)
            {
                CloseIfOpen(MainTabVisibilityRules.WorkDefName);
            }
        }

        internal static void OnHideScheduleTabChanged(bool previous)
        {
            if (previous == AbysmalOrderedWorkSettings.HideScheduleTab)
            {
                return;
            }
            if (AbysmalOrderedWorkSettings.HideScheduleTab)
            {
                CloseIfOpen(MainTabVisibilityRules.ScheduleDefName);
            }
        }

        private static void CloseIfOpen(string defName)
        {
            MainButtonDef def = DefDatabase<MainButtonDef>.GetNamedSilentFail(defName);
            if (def == null)
            {
                return;
            }
            MainTabsRoot root = Find.MainTabsRoot;
            if (root == null || root.OpenTab != def)
            {
                return;
            }
            root.ToggleTab(def, false);
        }
    }
}
