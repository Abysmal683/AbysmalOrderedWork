using System;
using System.Collections.Generic;

namespace OrderedWork.Core
{
    /// <summary>
    /// Pure keys and formatting for the shared restart-required warning. The UI
    /// layer resolves localized templates/item names and draws the warning; this
    /// type keeps the formatting rules free of RimWorld and Unity references.
    /// </summary>
    public static class ConfigTextRestart
    {
        public const string FormatKey = "OrderedWork.Config.RestartNotice.Format";
        public const string TooltipKey = "OrderedWork.Config.RestartNotice.Tooltip";
        public const string WorkTypeStructureKey =
            "OrderedWork.Config.RestartNotice.Item.WorkTypeStructure";
        public const string WorkTypeStructureProfileKey =
            "OrderedWork.Config.RestartNotice.Item.WorkTypeStructureProfile";
        public const string SplitMergeKey =
            "OrderedWork.Config.RestartNotice.Item.SplitMerge";
        public const string WorkTypeOrderKey =
            "OrderedWork.Config.RestartNotice.Item.WorkTypeOrder";
        public const string GiverOrderKey =
            "OrderedWork.Config.RestartNotice.Item.GiverOrder";

        public static string Format(string? template, string? itemName)
        {
            string text = template ?? "";
            string items = (itemName ?? "").Trim();
            if (items.Length == 0)
            {
                return text.Replace(": {0}", "")
                    .Replace(" {0}", "")
                    .Replace("{0}", "")
                    .Trim();
            }
            return text.Replace("{0}", items);
        }

        public static string JoinItems(params string?[]? items)
        {
            if (items == null || items.Length == 0)
            {
                return "";
            }
            List<string> unique = new List<string>();
            for (int i = 0; i < items.Length; i++)
            {
                string value = (items[i] ?? "").Trim();
                if (value.Length == 0 || unique.Contains(value))
                {
                    continue;
                }
                unique.Add(value);
            }
            return string.Join(", ", unique);
        }
    }
}
