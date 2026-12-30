using System;

namespace AbysmalOrderedWork.Core
{
    /// <summary>
    /// Pure presentation rules for the optional vanilla main-tab hide switches.
    /// Only the exact defNames <see cref="WorkDefName"/> and <see cref="ScheduleDefName"/>
    /// can ever be hidden; both switches default off and are independent.
    /// </summary>
    public static class MainTabVisibilityRules
    {
        public const bool DefaultHideWorkTab = false;
        public const bool DefaultHideScheduleTab = false;
        public const string WorkDefName = "Work";
        public const string ScheduleDefName = "Schedule";

        public static bool ResolveHideWorkTab(bool? settingValue)
        {
            return settingValue.HasValue && settingValue.Value;
        }

        public static bool ResolveHideScheduleTab(bool? settingValue)
        {
            return settingValue.HasValue && settingValue.Value;
        }

        public static bool IsHidableTab(string defName)
        {
            return string.Equals(defName, WorkDefName, StringComparison.Ordinal)
                || string.Equals(defName, ScheduleDefName, StringComparison.Ordinal);
        }

        public static bool IsHidden(string defName, bool hideWorkTab, bool hideScheduleTab)
        {
            if (string.IsNullOrEmpty(defName))
            {
                return false;
            }
            if (string.Equals(defName, WorkDefName, StringComparison.Ordinal))
            {
                return hideWorkTab;
            }
            if (string.Equals(defName, ScheduleDefName, StringComparison.Ordinal))
            {
                return hideScheduleTab;
            }
            return false;
        }
    }
}
