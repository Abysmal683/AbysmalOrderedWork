namespace AbysmalOrderedWork.Core
{
    /// <summary>
    /// Pure rules for the Emergency equipment intent: external mods may signal
    /// emergency intent without vanilla draft; effective Emergency is the union
    /// with vanilla draft.
    /// </summary>
    public static class EquipmentEmergencyRules
    {
        public static bool IsEmergencyActive(bool drafted, bool hasExternalIntent)
        {
            return drafted || hasExternalIntent;
        }

        /// <summary>Trims a source token; blank or null tokens are invalid.</summary>
        public static string? NormalizeSource(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return null;
            }
            return raw.Trim();
        }
    }
}
