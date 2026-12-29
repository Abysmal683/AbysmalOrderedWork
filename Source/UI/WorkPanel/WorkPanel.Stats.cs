using System;
using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.Services;
using AbysmalOrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI
{
    public sealed partial class WorkPanel
    {        private void DrawStats(Rect rect, ref Vector2 scroll)
        {
            statTooltips.Tick();
            DrawStatsHeader(rect);
            Rect body = new Rect(rect.x, rect.y + WorkPanelMetrics.ModuleHeaderHeight + WorkPanelMetrics.ModuleHeaderGap,
                rect.width, Mathf.Max(0f, rect.height - WorkPanelMetrics.ModuleHeaderHeight - WorkPanelMetrics.ModuleHeaderGap));
            WorkTypeDef? selected = MetadataWorkType();
            List<StatDef> selectedStats = selected != null ? StatIndex.GetFor(selected) : new List<StatDef>();
            int contentRows = selectedStats.Count + (selected != null && BestSkillDef(selected) != null ? 1 : 0);
            UiScrollPane.Draw(body, ref scroll, Mathf.Max(body.height, contentRows * UiSpacing.CompactRowHeight + UiSpacing.Pad), statsScrollOwner, delegate(Rect view)
            {
                float y = 0f;
                if (selected == null)
                {
                    DrawRowText(RowSlice(new Rect(0f, y, view.width, UiSpacing.CompactRowHeight), RowInset,
                        view.width - RowInset * 2f), AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Work.SelectType", "Select a WorkType."));
                }
                else
                {
                    List<StatDef> stats = selectedStats;
                    if (stats.Count == 0)
                    {
                        StatDef fallback = RelevantWorkStat(selected);
                        if (fallback != null)
                        {
                            DrawStatLine(view.width, ref y, fallback, SafeStat(fallback), false, 0);
                        }
                    }
                    else
                    {
                        for (int i = 0; i < stats.Count; i++)
                        {
                            DrawStatLine(view.width, ref y, stats[i], SafeStat(stats[i]), false, i);
                        }
                    }

                    SkillDef? skill = BestSkillDef(selected);
                    SkillRecord? record = skill != null && pawn.skills != null ? pawn.skills.GetSkill(skill) : null;
                    if (skill != null && record != null)
                    {
                        Rect skillRow = new Rect(0f, y, view.width, UiSpacing.CompactRowHeight);
                        UiZebra.Draw(skillRow, stats.Count);
                        DrawRowText(RowSlice(skillRow, RowInset, skillRow.width - RowInset * 2f),
                            AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Stats.SkillLabel", "Skill ") + skill.label + ": " + record.Level);
                        if (Mouse.IsOver(skillRow)) TooltipHandler.TipRegion(skillRow, skill.label + ": " + record.Level);
                    }
                }
            });
        }

        /// <summary>
        /// Specialized stats heading with the single Deselect action (R18 S1).
        /// Selecting a work is the only way to fix the stats, so there is no
        /// separate Pin/Unpin action.
        /// </summary>
        private void DrawStatsHeader(Rect rect)
        {
            string title = AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Stats.Specialized", "Specialized stats");
            string titleTip = AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Stats.SpecializedTip",
                "Stats that affect the selected or hovered WorkType.");
            const float buttonWidth = 80f;
            Rect deselect = new Rect(rect.xMax - buttonWidth, rect.y, buttonWidth, WorkPanelMetrics.ModuleHeaderHeight);
            Rect titleRect = new Rect(rect.x, rect.y, Mathf.Max(0f, deselect.x - rect.x - UiSpacing.Small),
                WorkPanelMetrics.ModuleHeaderHeight);
            DrawModuleTitle(titleRect, title, titleTip);
            if (UiButtonBar.ButtonEllipsis(deselect,
                AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Stats.Deselect", "Deselect"),
                state.HasSelection,
                AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Stats.DeselectTip", "Clear the selected WorkType so stats follow hover.")))
            {
                state.Deselect();
            }
        }

        private WorkTypeDef? MetadataWorkType()
        {
            string? name = state.MetadataWorkTypeName;
            return string.IsNullOrEmpty(name)
                ? null
                : DefDatabase<WorkTypeDef>.GetNamedSilentFail(name);
        }

        private void DrawGenericStats(Rect rect)
        {
            statTooltips.Tick();
            string title = AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Stats.Base", "Base stats");
            string titleTip = AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Stats.BaseTip",
                "Base work-related stats and capacities for this pawn.");
            Rect titleRect = new Rect(rect.x, rect.y, rect.width, WorkPanelMetrics.ModuleHeaderHeight);
            DrawModuleTitle(titleRect, title, titleTip);
            Rect body = new Rect(rect.x, rect.y + WorkPanelMetrics.ModuleHeaderHeight + WorkPanelMetrics.ModuleHeaderGap,
                rect.width, Mathf.Max(0f, rect.height - WorkPanelMetrics.ModuleHeaderHeight - WorkPanelMetrics.ModuleHeaderGap));
            UiScrollPane.Draw(body, ref genericStatsScroll, Mathf.Max(body.height, 140f), genericStatsScrollOwner, delegate(Rect view)
            {
                float y = 0f;
                DrawStatLine(view.width, ref y, StatDefOf.WorkSpeedGlobal, SafeStat(StatDefOf.WorkSpeedGlobal), false, 0);
                DrawStatLine(view.width, ref y, StatDefOf.MoveSpeed, SafeStat(StatDefOf.MoveSpeed), false, 1);
                DrawCapacityLine(view.width, ref y, PawnCapacityDefOf.Manipulation, SafeCapacity(PawnCapacityDefOf.Manipulation), 2);
                DrawCapacityLine(view.width, ref y, PawnCapacityDefOf.Sight, SafeCapacity(PawnCapacityDefOf.Sight), 3);
                DrawCapacityLine(view.width, ref y, PawnCapacityDefOf.Consciousness, SafeCapacity(PawnCapacityDefOf.Consciousness), 4);
                DrawStatLine(view.width, ref y, StatDefOf.GlobalLearningFactor, SafeStat(StatDefOf.GlobalLearningFactor), false, 5);
            });
        }

        private void DrawStatLine(float width, ref float y, StatDef stat, float value, bool percent, int index)
        {
            Rect row = new Rect(0f, y, width, UiSpacing.CompactRowHeight);
            UiZebra.Draw(row, index);
            string text = stat != null ? stat.label : AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Stats.Stat", "Stat");
            string amount = percent ? (value * 100f).ToString("0") + "%" : value.ToString("0.##");
            DrawRowText(RowSlice(row, RowInset, row.width - RowInset * 2f), text + ": " + amount);
            if (stat != null && Mouse.IsOver(row))
            {
                TooltipHandler.TipRegion(row, statTooltips.Get(stat));
            }
            y += UiSpacing.CompactRowHeight;
        }

        private static void DrawCapacityLine(float width, ref float y, PawnCapacityDef capacity, float value, int index)
        {
            Rect row = new Rect(0f, y, width, UiSpacing.CompactRowHeight);
            UiZebra.Draw(row, index);
            string label = capacity != null ? capacity.LabelCap.ToString() : AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Stats.Capacity", "Capacity");
            DrawRowText(RowSlice(row, RowInset, row.width - RowInset * 2f),
                string.Format(AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Stats.PercentLine", "{0}: {1}%"),
                label, (value * 100f).ToString("0")));
            if (Mouse.IsOver(row))
            {
                TooltipHandler.TipRegion(row, CapacityTooltip(capacity));
            }
            y += UiSpacing.CompactRowHeight;
        }

        private float SafeStat(StatDef stat)
        {
            if (stat == null)
            {
                return 0f;
            }
            try
            {
                return pawn.GetStatValue(stat);
            }
            catch (Exception)
            {
                return 0f;
            }
        }

        private float SafeCapacity(PawnCapacityDef capacity)
        {
            if (pawn == null || pawn.health == null || pawn.health.capacities == null || capacity == null)
            {
                return 0f;
            }
            try
            {
                return pawn.health.capacities.GetLevel(capacity);
            }
            catch (Exception)
            {
                return 0f;
            }
        }

        private static string CapacityTooltip(PawnCapacityDef? capacity)
        {
            if (capacity == null)
            {
                return AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Stats.Capacity", "Capacity");
            }
            return capacity.LabelCap + "\n" + AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Stats.BodyCapacity", "A body capacity affected by health, injuries, bionics and drugs.");
        }

        private static StatDef RelevantWorkStat(WorkTypeDef workType)
        {
            if (workType != null)
            {
                switch (workType.defName)
                {
                    case "Construction": return StatDefOf.ConstructionSpeed;
                    case "Mining": return StatDefOf.MiningSpeed;
                    case "Growing": return StatDefOf.PlantWorkSpeed;
                    case "Cooking": return StatDefOf.GeneralLaborSpeed;
                    case "Research": return StatDefOf.ResearchSpeed;
                    case "Doctor": return StatDefOf.MedicalTendSpeed;
                    case "Cleaning": return StatDefOf.CleaningSpeed;
                    case "Fishing": return StatDefOf.FishingSpeed;
                }
            }
            return StatDefOf.GeneralLaborSpeed;
        }

        private static StatDef NamedStat(string defName)
        {
            return DefDatabase<StatDef>.GetNamedSilentFail(defName);
        }
    }
}