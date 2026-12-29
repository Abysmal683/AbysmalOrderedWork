using System;
using System.Globalization;

namespace AbysmalOrderedWork.Core
{
    /// <summary>
    /// Pure formatting for detail navigation tooltips: append the current bound
    /// key label to the base action label, falling back to the plain label when
    /// the binding or its label is unavailable.
    /// </summary>
    public static class DetailNavigationTooltipRules
    {
        public static string FormatTooltip(string baseLabel, string format, string? keyLabel)
        {
            string key = keyLabel != null ? keyLabel.Trim() : string.Empty;
            if (key.Length == 0 || string.IsNullOrWhiteSpace(format))
            {
                return baseLabel;
            }
            try
            {
                return string.Format(CultureInfo.InvariantCulture, format, baseLabel, key);
            }
            catch (FormatException)
            {
                return baseLabel;
            }
        }
    }
}
