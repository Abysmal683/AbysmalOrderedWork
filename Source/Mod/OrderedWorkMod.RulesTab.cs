using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OrderedWork.Config;
using OrderedWork.Core;
using OrderedWork.Services;
using OrderedWork.UI;
using OrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;

namespace OrderedWork
{
    public partial class OrderedWorkMod : Mod
    {
        private void DrawAllowEmptyOriginToggle(Listing_Standard list)
        {
            bool enabled = Settings.allowEmptyOrigin;
            bool previous = enabled;
            list.CheckboxLabeled(
                ConfigText("OrderedWork.Config.Rules.AllowEmpty", "Allow empty origin (Rules-wide)"),
                ref enabled,
                ConfigText("OrderedWork.Config.Rules.AllowEmptyTip", "Applies to both Split and Merge. Vanilla origins hide; splits delete. Disable to require at least one giver left in the origin."));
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
                        ConfigText("OrderedWork.Config.Rules.AllowEmptyBlocked",
                            "Cannot disable empty-origin support: {0} WorkTypes have no Givers. Restore them first."),
                        empty), MessageTypeDefOf.RejectInput, false);
                    return;
                }
            }
            Settings.allowEmptyOrigin = enabled;
        }

        private void DrawWorkTypeTab(Listing_Standard list)
        {
            splitMerge.EnsureSplitMergeDefaults(activeProfileName);

            list.Label(ConfigText("OrderedWork.Config.Rules.RestartNotice",
                "Ordered Work (Core) - changes apply on restart."));
            list.Gap(UiSpacing.RowPadding);

            if (DrawSettingsSection(list, SettingsTabs.WorkOrderSection,
                ConfigText("OrderedWork.Config.Rules.WorkOrderSection", "Work types and order")))
            {
                list.Label(ConfigText("OrderedWork.Config.Rules.WorkOrderInfo",
                    "Work type order (top = first). Drag rows to reorder:"));
                workOrderRulesPanel.Draw(list, this, activeProfileName);
            }
            list.Gap(UiSpacing.MediumLarge);

            if (DrawSettingsSection(list, SettingsTabs.RecommendationPinsSection,
                ConfigText("OrderedWork.Config.Rules.PinsSection", "Recommendation pins")))
            {
                list.CheckboxLabeled(
                    ConfigText("OrderedWork.Config.Rules.PrioritizePassion", "Prioritize low-level passion over work without skill"),
                    ref Settings.prioritizeLowSkillPassion,
                    ConfigText("OrderedWork.Config.Rules.PrioritizePassionTip", "When on, a low skill with Minor/Major passion can rank above a WorkType without a relevant skill. When off, only level and naturalPriority decide."));
                list.Label(ConfigText("OrderedWork.Config.Rules.PinsInfo",
                    "Automatic recommendation pins (top = first). Drag to reorder:"));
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
                        UiDragGhost.DrawDestination(list.GetRect(24f), UiDragAxis.Horizontal,
                            true, true, null, gapLabel);
                    }
                    string id = Settings.recommendationPins[i];
                    string label = RecommendationPinLabel(i);
                    Rect row = list.GetRect(24f);
                    bool dragging = IsReorderDragging(6);
                    DrawReorderRowSurface(row, label, !dragging && Mouse.IsOver(row), false);
                    if (!dragging)
                    {
                        TooltipHandler.TipRegion(row, WorkTypeTooltip(id));
                    }
                    Rect pinRemove = new Rect(row.xMax - 22f, row.y + 2f, 18f, 20f);
                    if (Widgets.ButtonText(pinRemove, "x"))
                    {
                        removedPin = i;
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
                    UiDragGhost.DrawDestination(list.GetRect(24f), UiDragAxis.Horizontal,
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
                        new Vector2(0f, 24f),
                        delegate(Rect card)
                        {
                            DrawReorderRowSurface(card, previewLabel, false, true);
                            Widgets.Label(new Rect(card.xMax - 22f, card.y + 2f, 18f, 20f), "x");
                        });
                }
                Rect pinButtonRect = list.GetRect(24f);
                if (Widgets.ButtonText(pinButtonRect,
                    ConfigText("OrderedWork.Config.Rules.AddPin", "Add recommendation pin")))
                {
                    List<WorkTypeDef> candidates = WorkConfigStore.GetOrderedVisibleWorkTypes(
                            WorkConfigStore.LoadEditingProfile(activeProfileName))
                        .Where(w => !Settings.recommendationPins.Contains(w.defName))
                        .ToList();
                    if (candidates.Count > 0)
                    {
                        Find.WindowStack.Add(new WorkTypeDropdownWindow(
                            ConfigText("OrderedWork.Config.Rules.AddPinTitle", "Add recommendation pin"),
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
                    ConfigText("OrderedWork.Config.Rules.DefaultPinsTip",
                        "Default pins: Patient, PatientBedRest, Firefighter. Pins are global and applied in this order before scoring."));
            }
            list.Gap(UiSpacing.MediumLarge);

            if (DrawSettingsSection(list, SettingsTabs.RecommendationWeightsSection,
                ConfigText("OrderedWork.Config.Rules.WeightsSection", "Recommendation passion weights")))
            {
                PassionWeightsView.Draw(list, Settings, false);
            }
            list.Gap(UiSpacing.MediumLarge);

            if (DrawSettingsSection(list, SettingsTabs.SplitMergeOrderSection,
                ConfigText("OrderedWork.Config.Rules.SplitMergeSection", "Split / Merge / Order")))
            {
                list.Label(ConfigText("OrderedWork.Config.Rules.SplitNotice",
                    "Split copies work tags, skills, life stages and mech availability."));
                DrawAllowEmptyOriginToggle(list);
                splitMerge.Draw(list, this, activeProfileName);
                list.Label(ConfigText("OrderedWork.Config.Rules.RestartApply",
                    "Split/Merge changes take effect after a restart."));
            }

            list.Gap(UiSpacing.MediumLarge);
            list.Label(ConfigText("OrderedWork.Config.Rules.NoDelete",
                "No work type or giver is ever deleted. Back up your save before applying."));
        }

        private string RecommendationPinLabel(int index)
        {
            if (Settings.recommendationPins == null || index < 0
                || index >= Settings.recommendationPins.Count)
            {
                return "";
            }
            string id = Settings.recommendationPins[index];
            WorkTypeDef pin = DefDatabase<WorkTypeDef>.GetNamedSilentFail(id);
            return (index + 1) + ". " + (pin != null ? pin.labelShort : id);
        }
    }
}
