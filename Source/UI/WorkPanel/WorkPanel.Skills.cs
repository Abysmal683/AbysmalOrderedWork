using System;
using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Services;
using AbysmalOrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI
{
    public sealed partial class WorkPanel
    {        private const float SkillBarWidth = 56f;

        private void DrawTopSkills(Rect rect)
        {
            int ticks = Find.TickManager != null ? Find.TickManager.TicksGame : 0;
            if (!UiRefreshRules.IsFresh(skillTooltipCacheTick, ticks,
                AbysmalOrderedWorkSettings.UiRefreshIntervalTicks))
            {
                skillTooltipCache.Clear();
                skillTooltipCacheTick = ticks;
            }
            List<SkillRow> skills = RankedSkills();
            if (skills.Count == 0)
            {
                DrawRowText(RowSlice(new Rect(rect.x, rect.y, rect.width, UiSpacing.CompactRowHeight),
                    rect.x + RowInset, Mathf.Max(0f, rect.width - RowInset * 2f)),
                    AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Skills.None", "No skills."));
                return;
            }
            UiScrollPane.Draw(rect, ref skillsScroll,
                Mathf.Max(rect.height, skills.Count * UiSpacing.CompactRowHeight), this, delegate(Rect view)
            {
                float rowHeight = UiSpacing.CompactRowHeight;
                for (int i = 0; i < skills.Count; i++)
                {
                    SkillRow entry = skills[i];
                    Rect row = new Rect(0f, i * rowHeight, view.width, rowHeight);
                    UiZebra.Draw(row, i);
                    Rect bar = new Rect(row.xMax - RowInset - SkillBarWidth,
                        row.y + Mathf.Max(0f, (rowHeight - UiSpacing.Small) * 0.5f),
                        SkillBarWidth, UiSpacing.Small);
                    Rect level = RowSlice(row, bar.x - UiSpacing.Pad - RowLevelWidth, RowLevelWidth);
                    Rect icon = new Rect(level.x - UiSpacing.Pad - UiSpacing.IconSmall,
                        row.y + Mathf.Max(0f, (rowHeight - UiSpacing.IconSmall) * 0.5f),
                        UiSpacing.IconSmall, UiSpacing.IconSmall);
                    float labelX = row.x + RowInset;
                    Rect label = RowSlice(row, labelX, Mathf.Max(0f, icon.x - UiSpacing.Small - labelX));
                    DrawRowText(label, entry.Label);
                    if (entry.IsExpertise)
                    {
                        DrawExpertiseStar(icon);
                    }
                    else
                    {
                        WorkTypePaletteView.DrawPassionIcon(icon, entry.Passion);
                    }
                    DrawRowText(level, entry.Level.ToString());
                    DrawSkillBar(bar, entry);
                    if (Mouse.IsOver(row)) TooltipHandler.TipRegion(row, SkillTooltip(entry));
                }
            });
        }

        private List<SkillRow> RankedSkills()
        {
            List<SkillRow> candidates = new List<SkillRow>();
            if (pawn.skills == null)
            {
                return candidates;
            }
            foreach (SkillDef? skill in DefDatabase<SkillDef>.AllDefsListForReading)
            {
                if (skill == null)
                {
                    continue;
                }
                SkillRecord? record = pawn.skills.GetSkill(skill);
                if (record == null)
                {
                    continue;
                }
                if (!skillFilter.Mods && skill.modContentPack != null && !skill.modContentPack.IsCoreMod)
                {
                    continue;
                }
                candidates.Add(new SkillRow
                {
                    Label = skill.label,
                    Level = record.Level,
                    Passion = record.passion,
                    XpCurrent = record.xpSinceLastLevel,
                    XpRequired = record.XpRequiredForLevelUp,
                    LearnFactor = record.passion == Passion.Major ? SkillRecord.LearnFactorPassionMajor
                        : record.passion == Passion.Minor ? SkillRecord.LearnFactorPassionMinor
                        : SkillRecord.LearnFactorPassionNone
                });
            }

            if (skillFilter.Expertise && VseExpertiseAdapter.IsAvailable)
            {
                foreach (VseExpertiseAdapter.Row row in VseExpertiseAdapter.GetRows(pawn))
                {
                    SkillRecord? parent = row.ParentSkill != null && pawn.skills != null
                        ? pawn.skills.GetSkill(row.ParentSkill)
                        : null;
                    candidates.Add(new SkillRow
                    {
                        Label = row.Label,
                        Level = row.Level > 0 ? row.Level : (parent != null ? parent.Level : row.Level),
                        Passion = parent != null ? parent.passion : Passion.None,
                        XpCurrent = row.XpCurrent,
                        XpRequired = row.XpRequired,
                        LearnFactor = 1f,
                        IsExpertise = true,
                        Description = row.Description
                    });
                }
            }

            if (skillFilter.Level && skillFilter.Passion)
            {
                return candidates.OrderByDescending(SkillScore)
                    .ThenByDescending(r => r.Level)
                    .ToList();
            }
            if (skillFilter.Level)
            {
                return candidates.OrderByDescending(r => r.Level)
                    .ThenByDescending(r => PassionRank(r.Passion))
                    .ToList();
            }
            if (skillFilter.Passion)
            {
                return candidates
                    .OrderBy(r => PassionSource.IsBadOf(r.Passion) ? 2 : r.Passion == Passion.None ? 1 : 0)
                    .ThenByDescending(SkillScore)
                    .ThenByDescending(r => r.Level)
                    .ToList();
            }
            return candidates.OrderBy(r => r.Label, StringComparer.OrdinalIgnoreCase).ToList();
        }

        private int SkillScore(SkillRow row)
        {
            PassionWeightEntry? entry = PassionWeightPolicy.Find(AbysmalOrderedWorkMod.Settings, row.Passion);
            bool prioritizeLowSkill = AbysmalOrderedWorkMod.Settings == null
                || AbysmalOrderedWorkMod.Settings.prioritizeLowSkillPassion;
            return RecommendationScorePolicy.Score(
                row.Level,
                entry != null,
                entry != null ? entry.level0Score : 0,
                entry != null ? entry.perLevelBonus : 0,
                entry != null ? entry.minLevel : 0,
                prioritizeLowSkill);
        }

        private static void DrawSkillBar(Rect rect, SkillRow row)
        {
            Widgets.DrawBoxSolid(rect, new Color(0.12f, 0.14f, 0.16f, 0.9f));
            float percent = row.XpRequired > 0.01f
                ? Mathf.Clamp01(row.XpCurrent / row.XpRequired)
                : 1f;
            if (percent > 0f)
            {
                Widgets.DrawBoxSolid(new Rect(rect.x, rect.y, rect.width * percent, rect.height),
                    new Color(0.42f, 0.68f, 0.34f, 0.9f));
            }
            UiBorder.Draw(rect);
        }

        private static void DrawExpertiseStar(Rect rect)
        {
            Texture2D star = ContentFinder<Texture2D>.Get("UI/Passion_Expertise", false);
            if (star != null)
            {
                GUI.DrawTexture(rect, star);
            }
            else
            {
                Widgets.Label(rect, "★");
            }
        }

        private string SkillTooltip(SkillRow row)
        {
            string? cached;
            if (skillTooltipCache.TryGetValue(row.Label, out cached))
            {
                return cached;
            }
            if (row.IsExpertise)
            {
                string expertise = row.Label + "\n" + AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Skills.ExpertiseLabel", "Expertise");
                if (!string.IsNullOrEmpty(row.Description)) expertise += "\n" + row.Description;
                expertise += row.XpRequired > 0.01f
                    ? "\n" + AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Skills.Xp", "XP: ") + row.XpCurrent.ToString("0") + " / " + row.XpRequired.ToString("0")
                    : "\n" + AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Skills.XpMax", "XP: max / uncapped");
                skillTooltipCache[row.Label] = expertise;
                return expertise;
            }
            float multiplier = PassionSource.LearnRateOf(row.Passion);
            if (multiplier <= 0f)
            {
                multiplier = row.LearnFactor;
            }
            string result = row.Label
                + "\n" + AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Skills.Passion", "Passion: ") + WorkTypePaletteView.PassionText(row.Passion)
                + "\n" + AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Skills.Learning", "Learning multiplier: x") + multiplier.ToString("0.00")
                + "\n" + AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Skills.Negative", "Negative passion: ") + (PassionSource.IsBadOf(row.Passion) ? AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Skills.Yes", "yes") : AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Skills.No", "no"))
                + (row.XpRequired > 0.01f
                    ? "\n" + AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Skills.Xp", "XP: ") + row.XpCurrent.ToString("0") + " / " + row.XpRequired.ToString("0")
                    : "\n" + AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Skills.XpMax", "XP: max / uncapped"));
            PassionWeightEntry? weight = PassionWeightPolicy.Find(AbysmalOrderedWorkMod.Settings, row.Passion);
            if (weight != null)
            {
                result += "\n" + AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Skills.RecommendationWeight", "Recommendation weight:")
                    + "\n" + AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Skills.LevelZero", "  Level 0: ") + weight.level0Score
                    + "\n" + AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Skills.PerLevel", "  Per level: ") + weight.perLevelBonus
                    + "\n" + AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Skills.MinLevel", "  Min level: ") + weight.minLevel;
            }
            skillTooltipCache[row.Label] = result;
            return result;
        }

        private void ApplySkillFilter(bool level, bool passion, bool expertise, bool mods)
        {
            skillFilter.Apply(level, passion, expertise, mods, AbysmalOrderedWorkMod.Settings);
        }
        private List<SkillRow> RelevantSkills(WorkTypeDef workType)
        {
            List<SkillRow> result = new List<SkillRow>();
            if (workType == null || workType.relevantSkills == null)
            {
                return result;
            }
            foreach (SkillDef skill in workType.relevantSkills)
            {
                if (skill == null)
                {
                    continue;
                }
                SkillRecord? record = pawn.skills != null ? pawn.skills.GetSkill(skill) : null;
                result.Add(new SkillRow
                {
                    Label = skill.label,
                    Level = record != null ? record.Level : 0,
                    Passion = record != null ? record.passion : Passion.None
                });
            }
            return result;
        }

        private SkillRecord? BestSkill(WorkTypeDef? workType)
        {
            SkillRecord? best = null;
            if (workType == null || workType.relevantSkills == null || pawn.skills == null)
            {
                return null;
            }
            foreach (SkillDef skill in workType.relevantSkills)
            {
                SkillRecord? record = skill != null ? pawn.skills.GetSkill(skill) : null;
                if (record != null && (best == null || record.Level > best.Level
                    || (record.Level == best.Level && PassionRank(record.passion) > PassionRank(best.passion))))
                {
                    best = record;
                }
            }
            return best;
        }

        private SkillDef? BestSkillDef(WorkTypeDef? workType)
        {
            SkillDef? best = null;
            int bestLevel = -1;
            if (workType == null || workType.relevantSkills == null || pawn.skills == null)
            {
                return null;
            }
            foreach (SkillDef skill in workType.relevantSkills)
            {
                SkillRecord? record = skill != null ? pawn.skills.GetSkill(skill) : null;
                if (record != null && record.Level > bestLevel)
                {
                    best = skill;
                    bestLevel = record.Level;
                }
            }
            return best;
        }

        private WorkTypeDef? SelectedWorkType()
        {
            return string.IsNullOrEmpty(selectedWorkType)
                ? null
                : DefDatabase<WorkTypeDef>.GetNamedSilentFail(selectedWorkType);
        }

        private static int PassionRank(Passion passion)
        {
            if (passion == Passion.Major) return 2;
            if (passion == Passion.Minor) return 1;
            return 0;
        }
    }
}