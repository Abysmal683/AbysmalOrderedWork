using System;
using System.Collections.Generic;
using System.Linq;
using OrderedWork.Config;
using OrderedWork.Core;
using OrderedWork.UI.Layout;
using UnityEngine;
using Verse;

namespace OrderedWork
{
    public partial class OrderedWorkMod : Mod
    {
        private const int AutoImportLibraryCacheMs = 1000;

        private List<string> cachedGlobalTagNames = new List<string>();
        private List<string> cachedSchedulerPresetNames = new List<string>();
        private List<string> cachedFocusPresetNames = new List<string>();
        private int globalTagNamesLoadedAt = int.MinValue;
        private int presetNamesLoadedAt = int.MinValue;

        internal void InvalidateAutoImportUiCaches()
        {
            globalTagNamesLoadedAt = int.MinValue;
            presetNamesLoadedAt = int.MinValue;
        }

        private List<string> EnsureGlobalTagNamesLoaded(bool force = false)
        {
            int now = Environment.TickCount;
            if (!force
                && globalTagNamesLoadedAt != int.MinValue
                && unchecked(now - globalTagNamesLoadedAt) < AutoImportLibraryCacheMs)
            {
                return cachedGlobalTagNames;
            }
            globalTagNamesLoadedAt = now;
            cachedGlobalTagNames = DistinctExactNames(
                EquipmentSetStore.LoadLibraryAll().Select(set => set?.Name));
            return cachedGlobalTagNames;
        }

        private void EnsureAutoImportPresetNamesLoaded(bool force = false)
        {
            int now = Environment.TickCount;
            if (!force
                && presetNamesLoadedAt != int.MinValue
                && unchecked(now - presetNamesLoadedAt) < AutoImportLibraryCacheMs)
            {
                return;
            }
            presetNamesLoadedAt = now;
            // Explicit global library list: in-game SchedulePresetStore.LoadAll returns
            // the save-local presets, while auto-import reads the fixed global library.
            cachedSchedulerPresetNames = DistinctExactNames(
                SchedulePresetStore.LoadLibraryAll().Select(preset => preset?.Name));
            // Explicit global library list: in-game WorkFocusPresetStore.LoadAll returns
            // the save-local presets, while auto-import reads the fixed global library.
            cachedFocusPresetNames = DistinctExactNames(
                WorkFocusPresetStore.LoadLibraryAll().Select(preset => preset?.Name));
        }

        private static List<string> DistinctExactNames(IEnumerable<string?>? names)
        {
            List<string> result = new List<string>();
            if (names == null)
            {
                return result;
            }
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string? raw in names)
            {
                string name = (raw ?? "").Trim();
                if (name.Length > 0 && seen.Add(name))
                {
                    result.Add(name);
                }
            }
            return result;
        }

        internal void DrawAutoImportSection(Listing_Standard list)
        {
            list.Label(ConfigText("OrderedWork.Config.AutoImport.Info",
                "Global settings for the whole installation; applies to new saves only. Choose what each system imports automatically from the global libraries. Manual import and Apply to current save stay available."));
            EnsureGlobalTagNamesLoaded();
            EnsureAutoImportPresetNamesLoaded();

            AutoImportMode tagsMode = AutoImportRules.NormalizeMode(Settings.autoImportTagsMode);
            DrawAutoImportSystem(list,
                ConfigText("OrderedWork.Config.AutoImport.TagsTitle", "Tags (clothes)"),
                ref tagsMode, Settings.autoImportTagsList, cachedGlobalTagNames, true);
            Settings.autoImportTagsMode = AutoImportRules.NormalizeMode(tagsMode);
            list.Gap(UiSpacing.RowPadding);

            AutoImportMode schedulerMode =
                AutoImportRules.NormalizeMode(Settings.autoImportSchedulerMode);
            DrawAutoImportSystem(list,
                ConfigText("OrderedWork.Config.AutoImport.SchedulerTitle", "Scheduler presets"),
                ref schedulerMode, Settings.autoImportSchedulerList,
                cachedSchedulerPresetNames, false);
            Settings.autoImportSchedulerMode = AutoImportRules.NormalizeMode(schedulerMode);
            list.Gap(UiSpacing.RowPadding);

            AutoImportMode focusMode =
                AutoImportRules.NormalizeMode(Settings.autoImportFocusMode);
            DrawAutoImportSystem(list,
                ConfigText("OrderedWork.Config.AutoImport.FocusTitle", "Focus presets"),
                ref focusMode, Settings.autoImportFocusList, cachedFocusPresetNames, false);
            Settings.autoImportFocusMode = AutoImportRules.NormalizeMode(focusMode);
            list.Gap(UiSpacing.RowPadding);

            list.Label(ConfigText("OrderedWork.Config.AutoImport.PendingSystemsNote",
                "Scheduler and Focus auto-import now apply on new saves along with Tags; manual import stays available."));
        }

        private void DrawAutoImportSystem(Listing_Standard list, string title,
            ref AutoImportMode mode, List<string> selected,
            IReadOnlyList<string> available, bool tagsSystem)
        {
            list.Label(title);
            Rect row = list.GetRect(UiSpacing.ControlHeight);
            float gap = UiSpacing.Pad;
            float[] widths = PresetDialogMetrics.SideBySideWidths(row.width, 3, gap);
            AutoImportMode[] options =
            {
                AutoImportMode.None,
                AutoImportMode.List,
                AutoImportMode.All
            };
            for (int index = 0; index < options.Length; index++)
            {
                AutoImportMode option = options[index];
                Rect rect = new Rect(row.x + (widths[index] + gap) * index,
                    row.y, widths[index], row.height);
                Color? tint = mode == option ? UiColors.SelectionGreen : (Color?)null;
                if (UiButtonBar.Button(rect, AutoImportModeLabel(option), true,
                    AutoImportModeTooltip(option), tint))
                {
                    mode = option;
                }
            }

            if (tagsSystem)
            {
                if (mode == AutoImportMode.List)
                {
                    Rect includeRow = list.GetRect(UiSpacing.ControlHeight);
                    TooltipHandler.TipRegion(includeRow,
                        ConfigText("OrderedWork.Config.AutoImport.IncludeWorkTypeTagsTip",
                            "Under Lista, also import the exact global tags referenced by the WorkType clothing template and seed their assignments on a new save."));
                    bool include = Settings.autoImportTagsIncludeWorkTypes;
                    Widgets.CheckboxLabeled(includeRow,
                        ConfigText("OrderedWork.Config.AutoImport.IncludeWorkTypeTags",
                            "Include tags assigned to WorkTypes"),
                        ref include);
                    Settings.autoImportTagsIncludeWorkTypes = include;
                }
                if (mode == AutoImportMode.None)
                {
                    list.Label(ConfigText("OrderedWork.Config.AutoImport.NoneWorkTypeNotice",
                        "The WorkType tag option requires Lista or Todo. With Ninguno, no tags or WorkType assignments are imported automatically."));
                }
                else
                {
                    list.Label(ConfigText("OrderedWork.Config.AutoImport.WorkTypeNotice",
                        "WorkType clothing tags are auto-imported and applied on a new save only with Lista (Include tags assigned to WorkTypes) or Todo. With Ninguno nothing automatic enters the save; use Apply to current save in the WorkType tab for an open save."));
                }
            }

            list.Label(ConfigText("OrderedWork.Config.AutoImport.ListLabel",
                "Items imported in Lista:"));
            bool editable = mode == AutoImportMode.List;
            string disabledTip = ConfigText("OrderedWork.Config.AutoImport.ListDisabledTip",
                "Switch this system to Lista to edit the selected items; checked marks are kept.");
            List<string> items = BuildAutoImportItems(available, selected);
            if (items.Count == 0)
            {
                list.Label(ConfigText("OrderedWork.Config.AutoImport.EmptyList",
                    "No items in the global library."));
                return;
            }
            foreach (string item in items)
            {
                bool isSelected = AutoImportRules.ContainsExact(selected, item);
                bool next = DrawAutoImportCheckbox(list, item, isSelected, editable,
                    editable ? null : disabledTip);
                if (editable && next != isSelected)
                {
                    List<string> updated = AutoImportRules.ToggleSelectedName(selected,
                        item, next);
                    selected.Clear();
                    selected.AddRange(updated);
                }
            }
        }

        private static bool DrawAutoImportCheckbox(Listing_Standard list, string label,
            bool value, bool editable, string? tooltip)
        {
            Rect row = list.GetRect(UiSpacing.ControlHeight);
            if (!string.IsNullOrEmpty(tooltip))
            {
                TooltipHandler.TipRegion(row, tooltip);
            }
            bool disabled = !editable;
            bool displayed = value;
            Widgets.CheckboxLabeled(row, label, ref displayed, disabled);
            return editable && displayed != value ? displayed : value;
        }

        private static List<string> BuildAutoImportItems(IReadOnlyList<string>? available,
            IEnumerable<string>? selected)
        {
            List<string> result = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            if (available != null)
            {
                foreach (string raw in available)
                {
                    string name = (raw ?? "").Trim();
                    if (name.Length > 0 && seen.Add(name))
                    {
                        result.Add(name);
                    }
                }
            }
            foreach (string name in AutoImportRules.NormalizeNames(selected))
            {
                if (seen.Add(name))
                {
                    result.Add(name);
                }
            }
            return result;
        }

        private static string AutoImportModeLabel(AutoImportMode mode)
        {
            switch (mode)
            {
                case AutoImportMode.List:
                    return ConfigText("OrderedWork.Config.AutoImport.ModeList", "List");
                case AutoImportMode.All:
                    return ConfigText("OrderedWork.Config.AutoImport.ModeAll", "All");
                default:
                    return ConfigText("OrderedWork.Config.AutoImport.ModeNone", "None");
            }
        }

        private static string AutoImportModeTooltip(AutoImportMode mode)
        {
            switch (mode)
            {
                case AutoImportMode.List:
                    return ConfigText("OrderedWork.Config.AutoImport.ModeListTip",
                        "Import only the checked list items; WorkType tags can be included under Tags.");
                case AutoImportMode.All:
                    return ConfigText("OrderedWork.Config.AutoImport.ModeAllTip",
                        "Import every global library item automatically.");
                default:
                    return ConfigText("OrderedWork.Config.AutoImport.ModeNoneTip",
                        "No automatic import for new saves.");
            }
        }
    }
}
