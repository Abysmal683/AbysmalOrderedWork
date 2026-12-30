using System;
using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.Config;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.UI;
using AbysmalOrderedWork.UI.Layout;
using UnityEngine;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork
{
    public partial class AbysmalOrderedWorkMod : Mod
    {
        private const int AutoImportLibraryCacheMs = 1000;

        private List<string> cachedGlobalTagNames = new List<string>();
        private List<string> cachedSchedulerPresetNames = new List<string>();
        private List<string> cachedFocusPresetNames = new List<string>();
        private int globalTagNamesLoadedAt = int.MinValue;
        private int globalTagNamesRevision;
        private int presetNamesLoadedAt = int.MinValue;
        internal int GlobalTagNamesRevision { get { return globalTagNamesRevision; } }
        private int autoImportTagsSelectedIndex = -1;
        private int autoImportSchedulerSelectedIndex = -1;
        private int autoImportFocusSelectedIndex = -1;

        internal void InvalidateAutoImportUiCaches()
        {
            globalTagNamesLoadedAt = int.MinValue;
            presetNamesLoadedAt = int.MinValue;
        }

        internal List<string> EnsureGlobalTagNamesLoaded(bool force = false)
        {
            int now = Environment.TickCount;
            if (!force
                && globalTagNamesLoadedAt != int.MinValue
                && unchecked(now - globalTagNamesLoadedAt) < AutoImportLibraryCacheMs)
            {
                return cachedGlobalTagNames;
            }
            globalTagNamesLoadedAt = now;
            List<string> loaded = DistinctExactNames(
                EquipmentSetStore.LoadLibraryAll().Select(set => set?.Name));
            if (!loaded.SequenceEqual(cachedGlobalTagNames, StringComparer.Ordinal))
            {
                cachedGlobalTagNames = loaded;
                globalTagNamesRevision++;
            }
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

        private static void DrawAutoImportInfo(Listing_Standard list)
        {
            list.Label(ConfigText("AbysmalOrderedWork.Config.AutoImport.Info",
                "Global settings for the whole installation; applies to new saves only. Choose what each system imports automatically from the global libraries. Manual import and Apply to current save stay available."));
        }

        internal void DrawTagsAutoImportSection(Listing_Standard list)
        {
            DrawAutoImportInfo(list);
            EnsureGlobalTagNamesLoaded();
            AutoImportMode tagsMode = AutoImportRules.NormalizeMode(Settings.autoImportTagsMode);
            DrawAutoImportSystem(list,
                ConfigText("AbysmalOrderedWork.Config.AutoImport.TagsTitle", "Tags (clothes)"),
                ref tagsMode, Settings.autoImportTagsList, cachedGlobalTagNames, true,
                ref autoImportTagsSelectedIndex);
            Settings.autoImportTagsMode = AutoImportRules.NormalizeMode(tagsMode);
            list.Gap(UiSpacing.RowPadding);
        }

        internal void DrawSchedulerAutoImportSection(Listing_Standard list)
        {
            DrawAutoImportInfo(list);
            EnsureAutoImportPresetNamesLoaded();
            AutoImportMode schedulerMode =
                AutoImportRules.NormalizeMode(Settings.autoImportSchedulerMode);
            DrawAutoImportSystem(list,
                ConfigText("AbysmalOrderedWork.Config.AutoImport.SchedulerTitle", "Scheduler presets"),
                ref schedulerMode, Settings.autoImportSchedulerList,
                cachedSchedulerPresetNames, false, ref autoImportSchedulerSelectedIndex);
            Settings.autoImportSchedulerMode = AutoImportRules.NormalizeMode(schedulerMode);
            list.Gap(UiSpacing.RowPadding);
        }

        internal void DrawFocusAutoImportSection(Listing_Standard list)
        {
            DrawAutoImportInfo(list);
            EnsureAutoImportPresetNamesLoaded();
            AutoImportMode focusMode =
                AutoImportRules.NormalizeMode(Settings.autoImportFocusMode);
            DrawAutoImportSystem(list,
                ConfigText("AbysmalOrderedWork.Config.AutoImport.FocusTitle", "Focus presets"),
                ref focusMode, Settings.autoImportFocusList, cachedFocusPresetNames, false,
                ref autoImportFocusSelectedIndex);
            Settings.autoImportFocusMode = AutoImportRules.NormalizeMode(focusMode);
            list.Gap(UiSpacing.RowPadding);
        }

        private void DrawAutoImportSystem(Listing_Standard list, string title,
            ref AutoImportMode mode, List<string> selected,
            IReadOnlyList<string> available, bool tagsSystem, ref int selectedIndex)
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
                    bool include = Settings.autoImportTagsIncludeWorkTypes;
                    UiCheckboxRow.Draw(list,
                        ConfigText("AbysmalOrderedWork.Config.AutoImport.IncludeWorkTypeTags",
                            "Include tags assigned to WorkTypes"),
                        ref include, false,
                        ConfigText("AbysmalOrderedWork.Config.AutoImport.IncludeWorkTypeTagsTip",
                            "Under Lista, also import the exact global tags referenced by the WorkType clothing template and seed their assignments on a new save."));
                    Settings.autoImportTagsIncludeWorkTypes = include;
                }
                if (mode == AutoImportMode.None)
                {
                    list.Label(ConfigText("AbysmalOrderedWork.Config.AutoImport.NoneWorkTypeNotice",
                        "The WorkType tag option requires Lista or Todo. With Ninguno, no tags or WorkType assignments are imported automatically."));
                }
                else
                {
                    list.Label(ConfigText("AbysmalOrderedWork.Config.AutoImport.WorkTypeNotice",
                        "WorkType clothing tags are auto-imported and applied on a new save only with Lista (Include tags assigned to WorkTypes) or Todo. With Ninguno nothing automatic enters the save; use Apply to current save in the WorkType tab for an open save."));
                }
            }

            bool editable = mode == AutoImportMode.List;
            string disabledTip = ConfigText("AbysmalOrderedWork.Config.AutoImport.ListDisabledTip",
                "Switch this system to Lista to edit the selected items; selected items are kept.");
            string listLabel = ConfigText("AbysmalOrderedWork.Config.AutoImport.ListLabel",
                "Items imported in Lista:");
            string addLabel = ConfigText("AbysmalOrderedWork.Config.AutoImport.Add", "Add...");
            Rect headerRow = list.GetRect(UiSpacing.ControlHeight);
            float addWidth = Mathf.Min(headerRow.width,
                Mathf.Max(72f,
                    UiPresetDialog.MeasureTextWidth(addLabel) + UiSpacing.Medium * 2f));
            Rect addRect = new Rect(headerRow.xMax - addWidth, headerRow.y,
                addWidth, headerRow.height);
            WorkPanel.DrawRowText(new Rect(headerRow.x, headerRow.y,
                Mathf.Max(0f, headerRow.width - addWidth - UiSpacing.Pad),
                headerRow.height), listLabel);
            string addTip = editable
                ? ConfigText("AbysmalOrderedWork.Config.AutoImport.AddTip",
                    "Add an item from the global library to this Lista selection.")
                : disabledTip;
            if (UiButtonBar.Button(addRect, addLabel, editable, addTip))
            {
                List<string> candidates =
                    AutoImportItemPickerRules.AvailableToAdd(available, selected);
                Find.WindowStack.Add(new Dialog_AutoImportItemPicker(
                    ConfigText("AbysmalOrderedWork.Config.AutoImport.PickerTitle",
                        "Add item to Lista selection"),
                    ConfigText("AbysmalOrderedWork.Config.AutoImport.PickerEmpty",
                        "No unselected items are available in the global library."),
                    ConfigText("AbysmalOrderedWork.Config.AutoImport.PickerHint",
                        "Click a row or press Enter to add it; Esc closes without changes."),
                    candidates,
                    delegate(string added)
                    {
                        List<string> updated = AutoImportRules.ToggleSelectedName(selected, added, true);
                        selected.Clear();
                        selected.AddRange(updated);
                    }));
            }

            List<string> items = AutoImportRules.NormalizeNames(selected);
            if (items.Count == 0)
            {
                list.Label(ConfigText("AbysmalOrderedWork.Config.AutoImport.EmptyList",
                    "No items selected. Use Add to choose from the global library."));
                selectedIndex = -1;
                return;
            }
            if (selectedIndex >= items.Count)
            {
                selectedIndex = items.Count - 1;
            }
            string rowTip = editable
                ? ConfigText("AbysmalOrderedWork.Config.AutoImport.RemoveTip",
                    "Right-click to remove this item from the Lista selection only. It does not delete the global library item.")
                : disabledTip;
            int removeIndex = -1;
            for (int index = 0; index < items.Count; index++)
            {
                string item = items[index];
                Rect itemRow = list.GetRect(PresetDialogMetrics.RowHeight);
                PresetRowHit hit = UiPresetDialog.DrawPickerRow(itemRow, index, item,
                    null, index == selectedIndex, rowTip, null, null);
                if (hit.Kind == PresetRowHitKind.Select)
                {
                    selectedIndex = index;
                }
                if (editable && Event.current.type == EventType.MouseDown
                    && Event.current.button == 1 && Mouse.IsOver(itemRow))
                {
                    List<string> updated = AutoImportRules.ToggleSelectedName(selected, item, false);
                    selected.Clear();
                    selected.AddRange(updated);
                    Event.current.Use();
                    removeIndex = index;
                    break;
                }
            }
            if (removeIndex >= 0)
            {
                selectedIndex = Mathf.Min(selectedIndex, selected.Count - 1);
            }
        }

        private static string AutoImportModeLabel(AutoImportMode mode)
        {
            switch (mode)
            {
                case AutoImportMode.List:
                    return ConfigText("AbysmalOrderedWork.Config.AutoImport.ModeList", "List");
                case AutoImportMode.All:
                    return ConfigText("AbysmalOrderedWork.Config.AutoImport.ModeAll", "All");
                default:
                    return ConfigText("AbysmalOrderedWork.Config.AutoImport.ModeNone", "None");
            }
        }

        private static string AutoImportModeTooltip(AutoImportMode mode)
        {
            switch (mode)
            {
                case AutoImportMode.List:
                    return ConfigText("AbysmalOrderedWork.Config.AutoImport.ModeListTip",
                        "Import only the selected Lista items; WorkType tags can be included under Tags.");
                case AutoImportMode.All:
                    return ConfigText("AbysmalOrderedWork.Config.AutoImport.ModeAllTip",
                        "Import every global library item automatically.");
                default:
                    return ConfigText("AbysmalOrderedWork.Config.AutoImport.ModeNoneTip",
                        "No automatic import for new saves.");
            }
        }
    }
}
