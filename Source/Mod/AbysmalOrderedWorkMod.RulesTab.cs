using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AbysmalOrderedWork.Config;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Services;
using AbysmalOrderedWork.UI;
using AbysmalOrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork
{
    public partial class AbysmalOrderedWorkMod : Mod
    {
        private sealed class PinRowCache
        {
            public string Id = "";
            public string Label = "";
            public string Tooltip = "";
        }

        private WorkTypeTabCacheKey? pinCacheKey;
        private readonly List<PinRowCache> pinCacheRows = new List<PinRowCache>();
        private string pinCacheDefaultTip = "";

        private void DrawAllowEmptyOriginToggle(Listing_Standard list)
        {
            bool enabled = Settings.allowEmptyOrigin;
            bool previous = enabled;
            UiCheckboxRow.Draw(list,
                ConfigText("AbysmalOrderedWork.Config.Rules.AllowEmpty", "Allow empty origin (Rules-wide)"),
                ref enabled, false,
                ConfigText("AbysmalOrderedWork.Config.Rules.AllowEmptyTip", "Applies to both Split and Merge. Vanilla origins hide; splits delete. Disable to require at least one giver left in the origin."));
            if (enabled == previous)
            {
                return;
            }
            if (!enabled)
            {
                WorkConfigProfile profile = WorkConfigStore.LoadEditingProfile(activeProfileName);
                int empty = profile == null ? 0 : profile.WorkTypes.Values.Count(w => w != null
                    && (w.Givers == null || w.Givers.Count == 0));
                if (empty > 0)
                {
                    Messages.Message(string.Format(
                        ConfigText("AbysmalOrderedWork.Config.Rules.AllowEmptyBlocked",
                            "Cannot disable empty-origin support: {0} WorkTypes have no Givers. Restore them first."),
                        empty), MessageTypeDefOf.RejectInput, false);
                    return;
                }
            }
            Settings.allowEmptyOrigin = enabled;
        }

        private void DrawWorkTypeTab(Listing_Standard list)
        {
            bool previousHideWorkTab = Settings.hideWorkTab;
            UiCheckboxRow.Draw(list,
                ConfigText("AbysmalOrderedWork.Config.Rules.HideWorkTab", "Hide Work main tab"),
                ref Settings.hideWorkTab, false,
                ConfigText("AbysmalOrderedWork.Config.Rules.HideWorkTabTip",
                    "Off (default): the vanilla Work main tab stays visible. On: hides only the vanilla Work main tab button and its main-tab hotkey; the tab, its window and other mods' patches stay intact, and turning this off restores it immediately."));
            if (Settings.hideWorkTab != previousHideWorkTab)
            {
                MainTabVisibilityService.OnHideWorkTabChanged(previousHideWorkTab);
            }
            list.Gap(UiSpacing.RowPadding);

            if (AutoImportRules.ShowWorkTypeTagButtons(Settings.autoImportTagsMode,
                Settings.autoImportTagsIncludeWorkTypes))
            {
                EnsureGlobalTagNamesLoaded();
            }
            WorkTypeTabCacheKey workTypeKey = BuildWorkTypeTabCacheKey(activeProfileName);
            splitMerge.EnsureSplitMergeDefaults(activeProfileName);

            if (DrawSettingsSection(list, SettingsTabs.WorkOrderSection,
                ConfigText("AbysmalOrderedWork.Config.Rules.WorkOrderSection", "Work types and order")))
            {
                list.Label(ConfigText("AbysmalOrderedWork.Config.Rules.WorkOrderInfo",
                    "Work type order (top = first). Drag rows to reorder:"));
                workOrderRulesPanel.Draw(list, this, activeProfileName, workTypeKey);
            }
            list.Gap(UiSpacing.MediumLarge);

            if (DrawSettingsSection(list, SettingsTabs.WorkTypeClothingSection,
                ConfigText("AbysmalOrderedWork.Config.Rules.WorkTypeClothingSection",
                    "WorkTypes and clothing")))
            {
                DrawWorkTypeClothingCompatibility(list);
            }
            list.Gap(UiSpacing.MediumLarge);

            if (DrawSettingsSection(list, SettingsTabs.RecommendationPinsSection,
                ConfigText("AbysmalOrderedWork.Config.Rules.PinsSection", "Recommendation pins")))
            {
                EnsurePinCache(workTypeKey);
                UiCheckboxRow.Draw(list,
                    ConfigText("AbysmalOrderedWork.Config.Rules.PrioritizePassion", "Prioritize low-level passion over work without skill"),
                    ref Settings.prioritizeLowSkillPassion, false,
                    ConfigText("AbysmalOrderedWork.Config.Rules.PrioritizePassionTip", "When on, a low skill with Minor/Major passion can rank above a WorkType without a relevant skill. When off, only level and naturalPriority decide."));
                list.Label(ConfigText("AbysmalOrderedWork.Config.Rules.PinsInfo",
                    "Automatic recommendation pins (top = first). Drag to reorder, right-click to remove:"));
                BeginReorderDragFrame();
                int pinCount = Settings.recommendationPins.Count;
                bool bodyMode = UiDragGhost.DestinationBodyEnabled;
                int sourceIndex = ReorderSourceIndex(6);
                int gapIndex = ReorderGapIndex(6, bodyMode);
                int visibleGapIndex = UiDragGap.VisibleGapIndex(gapIndex, sourceIndex);
                int visibleCount = UiDragGap.VisibleCount(pinCount, gapIndex, sourceIndex);
                string gapLabel = RecommendationPinLabel(sourceIndex);
                int removedPin = -1;
                for (int i = 0; i < pinCount; i++)
                {
                    if (UiDragGap.Hidden(i, sourceIndex, gapIndex))
                    {
                        continue;
                    }
                    int visibleIndex = UiDragGap.VisibleIndex(i, sourceIndex, gapIndex);
                    if (gapIndex != UiDragGap.NoGap && visibleIndex == visibleGapIndex)
                    {
                        UiDragGhost.DrawDestination(list.GetRect(UiSpacing.ControlHeight), UiDragAxis.Horizontal,
                            true, true, null, gapLabel);
                    }
                    string id = Settings.recommendationPins[i];
                    string label = RecommendationPinLabel(i);
                    Rect row = list.GetRect(UiSpacing.ControlHeight);
                    bool dragging = IsReorderDragging(6);
                    DrawReorderRowSurface(row, label, !dragging && Mouse.IsOver(row), false);
                    if (!dragging)
                    {
                        TooltipHandler.TipRegion(row, PinTooltip(i));
                        if (Event.current.type == EventType.MouseDown
                            && Event.current.button == 1 && Mouse.IsOver(row))
                        {
                            removedPin = i;
                            Event.current.Use();
                        }
                    }
                    HandleReorderRowInput(6, i, id, row);
                    if (!bodyMode && IsReorderDragging(6) && ReorderTargetIndex(6) == i)
                    {
                        UiDragGhost.DrawDestination(row, UiDragAxis.Horizontal,
                            ReorderTargetBefore(6), false);
                    }
                }
                if (gapIndex != UiDragGap.NoGap && visibleGapIndex == visibleCount)
                {
                    UiDragGhost.DrawDestination(list.GetRect(UiSpacing.ControlHeight), UiDragAxis.Horizontal,
                        true, true, null, gapLabel);
                }
                if (removedPin >= 0 && removedPin < Settings.recommendationPins.Count)
                {
                    Settings.recommendationPins.RemoveAt(removedPin);
                }
                EndReorderRows(6, Settings.recommendationPins.Count, MoveRecommendationPin);
                int previewSource = ReorderSourceIndex(6);
                if (IsReorderDragging(6) && ReorderTargetIndex(6) >= 0
                    && previewSource >= 0 && previewSource < Settings.recommendationPins.Count)
                {
                    string previewLabel = RecommendationPinLabel(previewSource);
                    UiDragGhost.DrawFloating(null, previewLabel, Event.current.mousePosition,
                        new Vector2(0f, UiSpacing.ControlHeight),
                        delegate(Rect card)
                        {
                            DrawReorderRowSurface(card, previewLabel, false, true);
                        });
                }
                Rect pinButtonRect = list.GetRect(UiSpacing.ControlHeight);
                if (Widgets.ButtonText(pinButtonRect,
                    ConfigText("AbysmalOrderedWork.Config.Rules.AddPin", "Add recommendation pin")))
                {
                    List<WorkTypeDef> candidates = WorkConfigStore.GetOrderedVisibleWorkTypes(
                            WorkConfigStore.LoadEditingProfile(activeProfileName))
                        .Where(w => !Settings.recommendationPins.Contains(w.defName))
                        .ToList();
                    if (candidates.Count > 0)
                    {
                        Find.WindowStack.Add(new WorkTypeDropdownWindow(
                            ConfigText("AbysmalOrderedWork.Config.Rules.AddPinTitle", "Add recommendation pin"),
                            candidates,
                            null,
                            delegate(WorkTypeDef wt)
                            {
                                if (wt != null && !Settings.recommendationPins.Contains(wt.defName))
                                {
                                    Settings.recommendationPins.Add(wt.defName);
                                }
                            }));
                    }
                }
                TooltipHandler.TipRegion(
                    pinButtonRect,
                    pinCacheDefaultTip);
            }
            list.Gap(UiSpacing.MediumLarge);

            if (DrawSettingsSection(list, SettingsTabs.RecommendationWeightsSection,
                ConfigText("AbysmalOrderedWork.Config.Rules.WeightsSection", "Recommendation passion weights")))
            {
                PassionWeightsView.Draw(list, Settings, false);
            }
            list.Gap(UiSpacing.MediumLarge);

            if (DrawSettingsSection(list, SettingsTabs.SplitMergeOrderSection,
                ConfigText("AbysmalOrderedWork.Config.Rules.SplitMergeSection", "Split / Merge / Order")))
            {
                list.Label(ConfigText("AbysmalOrderedWork.Config.Rules.SplitNotice",
                    "Split copies work tags, skills, life stages and mech availability."));
                DrawAllowEmptyOriginToggle(list);
                splitMerge.Draw(list, this, activeProfileName);
            }

            list.Gap(UiSpacing.MediumLarge);

            if (DrawSettingsSection(list, SettingsTabs.SkillTintColorsSection,
                ConfigText("AbysmalOrderedWork.Config.Rules.SkillTintSection", "Skill capacity colors")))
            {
                DrawSkillTintColorsSection(list);
            }

            list.Gap(UiSpacing.MediumLarge);
            list.Label(ConfigText("AbysmalOrderedWork.Config.Rules.NoDelete",
                "No work type or giver is ever deleted. Back up your save before applying."));
        }

        private const float ColorSwatchSize = 18f;
        private const float ColorSwatchRightInset = 6f;
        private const float ColorRowHeight = 24f;

        private static Rect ColorRowSwatchRect(Rect row)
        {
            return new Rect(row.xMax - ColorSwatchRightInset - ColorSwatchSize,
                row.y + Mathf.Max(0f, (row.height - ColorSwatchSize) * 0.5f),
                ColorSwatchSize, ColorSwatchSize);
        }

        private void DrawSkillTintColorsSection(Listing_Standard list)
        {
            list.Label(ConfigText("AbysmalOrderedWork.Config.Rules.SkillTintInfo",
                "Work Control and Work Panel skill/passion border colors. Click a swatch (left or right) to choose its color. Use Reset skill capacity colors to restore defaults. Changes apply live."));
            string[] labelKeys =
            {
                "AbysmalOrderedWork.Config.Rules.SkillTintLowest",
                "AbysmalOrderedWork.Config.Rules.SkillTintLow",
                "AbysmalOrderedWork.Config.Rules.SkillTintMid",
                "AbysmalOrderedWork.Config.Rules.SkillTintHigh",
                "AbysmalOrderedWork.Config.Rules.SkillTintAboveCap"
            };
            string[] labelFallbacks = { "Lowest", "Low", "Mid", "High", "Above cap" };
            for (int stop = SkillTintRules.MinStop; stop <= SkillTintRules.MaxStop; stop++)
            {
                Rect row = list.GetRect(ColorRowHeight);
                UiZebra.Draw(row, stop);
                WorkPanel.DrawRowText(new Rect(row.x, row.y,
                        Mathf.Max(0f, row.width - ColorSwatchSize
                            - ColorSwatchRightInset - UiSpacing.Pad), row.height),
                    ConfigText(labelKeys[stop], labelFallbacks[stop]));
                Rect swatch = ColorRowSwatchRect(row);
                Widgets.DrawBoxSolid(swatch, WorkTypeTintRegistry.GetColor(stop));
                UiBorder.Draw(swatch, UiBorderStyle.Standard, false, Mouse.IsOver(swatch));
                TooltipHandler.TipRegion(swatch, ConfigText(
                    "AbysmalOrderedWork.Config.Rules.SkillTintSwatchTip",
                    "Click the swatch (left or right) to choose this stop's color. Use Reset skill capacity colors to restore defaults."));
                if (Widgets.ButtonInvisible(swatch))
                {
                    OpenSkillTintColorPicker(stop);
                    Event.current.Use();
                }
                else if (Mouse.IsOver(swatch) && Event.current.type == EventType.MouseDown
                    && Event.current.button == 1)
                {
                    OpenSkillTintColorPicker(stop);
                    Event.current.Use();
                }
            }
            if (WorkTypeTintRegistry.HasAnyOverride)
            {
                DrawColorResetButton(list,
                    "AbysmalOrderedWork.Config.Rules.ResetSkillTintColors",
                    "Reset skill capacity colors",
                    "AbysmalOrderedWork.Config.Rules.ResetSkillTintColorsTip",
                    "Restore every skill capacity color to its default color.",
                    WorkTypeTintRegistry.ClearAllOverrides);
            }
        }

        private void DrawColorResetButton(Listing_Standard list, string labelKey,
            string labelFallback, string tipKey, string tipFallback, Action onReset)
        {
            string label = ConfigText(labelKey, labelFallback);
            Rect row = list.GetRect(ColorRowHeight);
            float width = Mathf.Min(row.width,
                Mathf.Max(120f, Text.CalcSize(label).x + UiSpacing.ControlHeight));
            if (UiButtonBar.Button(new Rect(row.x, row.y, width, row.height), label,
                true, ConfigText(tipKey, tipFallback)))
            {
                onReset();
            }
        }

        private static void OpenSkillTintColorPicker(int stop)
        {
            Color current = WorkTypeTintRegistry.GetColor(stop);
            Find.WindowStack.Add(new Dialog_ColorWheelPicker(current,
                delegate(Color color)
                {
                    WorkTypeTintRegistry.SetOverride(stop, color);
                }));
        }

        private void EnsurePinCache(WorkTypeTabCacheKey key)
        {
            if (pinCacheKey != null && pinCacheKey.Equals(key))
            {
                return;
            }
            pinCacheKey = key;
            pinCacheRows.Clear();
            pinCacheDefaultTip = ConfigText("AbysmalOrderedWork.Config.Rules.DefaultPinsTip",
                "Default pins: Patient, PatientBedRest, Firefighter. Pins are global and applied in this order before scoring.");
            if (Settings.recommendationPins == null)
            {
                return;
            }
            for (int i = 0; i < Settings.recommendationPins.Count; i++)
            {
                string id = Settings.recommendationPins[i];
                WorkTypeDef pin = DefDatabase<WorkTypeDef>.GetNamedSilentFail(id);
                pinCacheRows.Add(new PinRowCache
                {
                    Id = id,
                    Label = (i + 1) + ". " + (pin != null ? pin.labelShort : id),
                    Tooltip = WorkTypeTooltip(id)
                });
            }
        }

        private string RecommendationPinLabel(int index)
        {
            if (Settings.recommendationPins == null || index < 0
                || index >= Settings.recommendationPins.Count
                || index >= pinCacheRows.Count)
            {
                return "";
            }
            return pinCacheRows[index].Label;
        }

        private string PinTooltip(int index)
        {
            if (Settings.recommendationPins == null || index < 0
                || index >= Settings.recommendationPins.Count
                || index >= pinCacheRows.Count)
            {
                return "";
            }
            return pinCacheRows[index].Tooltip;
        }
    }
}
