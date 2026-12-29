using System;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Localization;
using UnityEngine;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI.Layout
{
    /// <summary>
    /// Shared restart-required warning row: localized exact message, warning
    /// color and explanatory tooltip for every Config Mod control backed by
    /// structural WorkType changes or configuration profile applies.
    /// </summary>
    public static class UiRestartNotice
    {
        public static string WorkTypeStructure
        {
            get
            {
                return AbysmalOrderedWorkText.T(ConfigTextRestart.WorkTypeStructureKey,
                    "WorkType structure");
            }
        }

        public static string WorkTypeStructureProfile
        {
            get
            {
                return AbysmalOrderedWorkText.T(
                    ConfigTextRestart.WorkTypeStructureProfileKey,
                    "WorkType structure profile");
            }
        }

        public static string SplitMerge
        {
            get
            {
                return AbysmalOrderedWorkText.T(ConfigTextRestart.SplitMergeKey,
                    "Split/Merge");
            }
        }

        public static string WorkTypeOrder
        {
            get
            {
                return AbysmalOrderedWorkText.T(ConfigTextRestart.WorkTypeOrderKey,
                    "WorkType order and visibility");
            }
        }

        public static string GiverOrder
        {
            get
            {
                return AbysmalOrderedWorkText.T(ConfigTextRestart.GiverOrderKey,
                    "WorkType giver order");
            }
        }

        public static string SaveCleanup
        {
            get
            {
                return AbysmalOrderedWorkText.T(ConfigTextCleanup.SaveRestartItemKey,
                    "Uninstall save cleanup");
            }
        }

        public static string FormatText(string itemName)
        {
            string template = AbysmalOrderedWorkText.T(ConfigTextRestart.FormatKey,
                "Restart required to apply configuration: {0}.");
            return ConfigTextRestart.Format(template, itemName);
        }

        public static string FormatItems(params string?[]? items)
        {
            return FormatText(ConfigTextRestart.JoinItems(items));
        }

        public static void Draw(Listing_Standard list, string itemName,
            string? tooltip = null)
        {
            Draw(list.GetRect(UiSpacing.ControlHeight), itemName, tooltip);
        }

        public static void Draw(Rect row, string itemName, string? tooltip = null)
        {
            DrawMessage(row, FormatText(itemName), tooltip);
        }

        public static void DrawMessage(Rect row, string? message,
            string? tooltip = null)
        {
            Color previous = GUI.color;
            GUI.color = UiColors.WarningText;
            WorkPanel.DrawRowText(row, message ?? "");
            GUI.color = previous;
            string tip = !string.IsNullOrEmpty(tooltip)
                ? tooltip
                : AbysmalOrderedWorkText.T(ConfigTextRestart.TooltipKey,
                    "Restart is required to apply this structural configuration (WorkType structure, splits/merges, order, visibility, givers or configuration profiles). Live settings apply immediately.");
            TooltipHandler.TipRegion(row, tip ?? "");
        }
    }
}
