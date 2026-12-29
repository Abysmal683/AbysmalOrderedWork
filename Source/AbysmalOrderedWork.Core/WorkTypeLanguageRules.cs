namespace AbysmalOrderedWork.Core
{
    /// <summary>
    /// Pure rules for choosing WorkType display text. Stored profile metadata is
    /// authored text for custom/split WorkTypes; vanilla/live WorkTypes always
    /// follow the active game language from their live def.
    /// </summary>
    public static class WorkTypeLanguageRules
    {
        public static bool ShouldApplyStoredText(bool vanilla)
        {
            return !vanilla;
        }

        public static string ResolveDisplayLabel(
            bool vanilla,
            string? storedLabel,
            string? liveLabel,
            string defName)
        {
            if (vanilla)
            {
                if (!string.IsNullOrWhiteSpace(liveLabel))
                {
                    return liveLabel;
                }
                if (!string.IsNullOrWhiteSpace(storedLabel))
                {
                    return storedLabel;
                }
            }
            else
            {
                if (!string.IsNullOrWhiteSpace(storedLabel))
                {
                    return storedLabel;
                }
                if (!string.IsNullOrWhiteSpace(liveLabel))
                {
                    return liveLabel;
                }
            }
            return string.IsNullOrWhiteSpace(defName) ? "" : defName;
        }
    }
}
