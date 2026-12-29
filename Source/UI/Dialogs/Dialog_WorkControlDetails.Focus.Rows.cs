using System.Collections.Generic;
using System.Linq;
using System.Text;
using AbysmalOrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI
{
    public partial class Dialog_WorkControlDetails
    {
        private void DrawFocusPriorities(Rect area, List<string> columnsFocus)
        {
            Rect header = new Rect(area.x, area.y, area.width, ScheduleTabMetrics.FocusColumnHeaderHeight);
            string title = T("AbysmalOrderedWork.ScheduleFocus.Priorities", "Priorities");
            int used = 0;
            for (int i = 0; i < columnsFocus.Count; i++)
            {
                if (!string.IsNullOrEmpty(columnsFocus[i]))
                {
                    used++;
                }
            }
            // R25 S21: the Add work button moved to the first slot of the actions column,
            // so the Priorities header uses the whole width for its title/tooltip.
            float labelsWidth = Mathf.Max(0f, header.width);
            Rect titleRect = new Rect(header.x, header.y,
                UiSpacing.FitLabelWidth(WorkPanel.MeasureBoldWidth(title), labelsWidth), header.height);
            WorkPanel.DrawBoldRowText(titleRect, title);
            TooltipHandler.TipRegion(new Rect(header.x, header.y, labelsWidth, header.height),
                T("AbysmalOrderedWork.ScheduleFocus.PrioritiesTip",
                    "Drag rows to reorder priorities · Right click a row to remove focus · Right click an hour cell: clear hour"));

            Rect listRect = new Rect(area.x, header.yMax + UiSpacing.Pad, area.width,
                Mathf.Max(0f, area.yMax - header.yMax - UiSpacing.Pad));
            if (listRect.height <= 0f || used <= 0)
            {
                return;
            }
            focusPriorityList.Draw(
                listRect,
                used,
                delegate(int index, Rect row)
                {
                    string defName = index >= 0 && index < columnsFocus.Count ? columnsFocus[index] : "";
                    if (string.IsNullOrEmpty(defName))
                    {
                        return;
                    }
                    if (!focusPriorityList.IsDragging
                        && Event.current.type == EventType.MouseDown
                        && Event.current.button == 1
                        && Mouse.IsOver(row))
                    {
                        EraseFocusPriority(index);
                        Event.current.Use();
                    }
                    DrawFocusPriorityRowSurface(row, index, defName, false);
                },
                (index, row) => row,
                null,
                MoveFocusPriority,
                delegate { },
                delegate(int index)
                {
                    string defName = index >= 0 && index < columnsFocus.Count ? columnsFocus[index] : "";
                    return FocusPriorityLabel(index, defName);
                },
                delegate(Rect card, int index)
                {
                    string defName = index >= 0 && index < columnsFocus.Count ? columnsFocus[index] : "";
                    DrawFocusPriorityRowSurface(card, index, defName, true);
                });
        }

        private string FocusPriorityLabel(int index, string defName)
        {
            if (string.IsNullOrEmpty(defName))
            {
                return "—";
            }
            WorkTypeDef? type = DefDatabase<WorkTypeDef>.GetNamedSilentFail(defName);
            string name = type != null ? WorkTypePaletteView.DisplayName(type) : defName;
            return FocusRowNumbers.Priority(index) + ". " + name;
        }

        private void DrawFocusPriorityRowSurface(Rect row, int index, string defName, bool preview)
        {
            if (string.IsNullOrEmpty(defName))
            {
                return;
            }
            WorkTypeDef? type = DefDatabase<WorkTypeDef>.GetNamedSilentFail(defName);
            Widgets.DrawBoxSolid(row, type != null
                ? WorkTypeColorRules.CardFill(type)
                : WorkTypeColorRules.CardFill(defName));
            UiBorderStyle style = WorkTypeColorRules.CardStyle(pawn, type);
            bool hovered = !preview && Mouse.IsOver(row);
            UiBorder.Draw(row, style, false, hovered);

            const float handleWidth = UiSpacing.IconMedium;
            const float passionSize = UiSpacing.IconSmall;
            string indexText = FocusRowNumbers.Priority(index).ToString();
            SkillRecord? skill = WorkTypePaletteView.SafeBestSkill(pawn, type, out Passion passion);
            string levelText = skill != null ? skill.Level.ToString() : "—";
            // Measured columns: RimWorld elides a label unless its rect is 13 px wider
            // than the text, so the number and level columns are sized from the text.
            float indexWidth = Mathf.Max(UiSpacing.CompactRowHeight,
                UiSpacing.FitLabelWidth(Text.CalcSize(indexText).x, row.width * 0.25f));
            float levelWidth = Mathf.Max(UiSpacing.ControlHeight,
                UiSpacing.FitLabelWidth(Text.CalcSize(levelText).x, row.width * 0.25f));
            float right = row.xMax - UiSpacing.Pad;
            Rect handle = new Rect(right - handleWidth, row.y, handleWidth, row.height);
            right = handle.x - UiSpacing.Pad;
            Rect levelRect = new Rect(right - levelWidth, row.y, levelWidth, row.height);
            right = levelRect.x - UiSpacing.Pad;
            Rect passionRect = new Rect(right - passionSize,
                row.y + Mathf.Max(0f, (row.height - passionSize) * 0.5f), passionSize, passionSize);
            float left = row.x + UiSpacing.RowPadding;
            // R24 S15: the rows read as a numbered list 1..N (Work tab style).
            Rect indexRect = WorkPanel.RowSlice(row, left, indexWidth);
            left = indexRect.xMax + UiSpacing.Pad;
            Rect nameRect = WorkPanel.RowSlice(row, left,
                Mathf.Max(0f, passionRect.x - UiSpacing.Small - left));

            WorkPanel.DrawRowText(indexRect, indexText);
            WorkPanel.DrawCellText(handle, "≡", TextAnchor.MiddleCenter);
            string label = type != null ? WorkTypePaletteView.DisplayName(type) : defName;
            WorkPanel.DrawRowText(nameRect, label);
            WorkPanel.DrawRowText(levelRect, levelText);
            WorkTypePaletteView.DrawPassionIcon(passionRect, passion);
            if (!preview && hovered)
            {
                string tooltip = string.Format(T("AbysmalOrderedWork.ScheduleFocus.CellTip",
                        "Priority {0}: {1} · Drag to reorder · Right click: remove"),
                        FocusRowNumbers.Priority(index), label)
                    + "\n" + T("AbysmalOrderedWork.ScheduleFocus.Passion", "Passion") + ": "
                    + (WorkTypePaletteView.PassionText(passion) ?? "")
                    + " · " + T("AbysmalOrderedWork.ScheduleFocus.Level", "Level") + ": " + levelText;
                TooltipHandler.TipRegion(row, tooltip);
            }
        }

        private void DrawFocusRemaining(Rect area, int columns, List<string> remaining, List<string> overflow)
        {
            Rect header = new Rect(area.x, area.y, area.width, ScheduleTabMetrics.FocusColumnHeaderHeight);
            WorkPanel.DrawBoldRowText(header,
                T("AbysmalOrderedWork.ScheduleFocus.Remaining", "Remaining after prioritized"));
            if (overflow.Count > 0)
            {
                List<string> names = overflow.Select(id =>
                {
                    WorkTypeDef type = DefDatabase<WorkTypeDef>.GetNamedSilentFail(id);
                    return type != null ? WorkTypePaletteView.DisplayName(type) : id;
                }).ToList();
                TooltipHandler.TipRegion(header, string.Format(
                    T("AbysmalOrderedWork.ScheduleFocus.OverflowTip", "Stored but ignored ({0} columns): {1}"),
                    columns, string.Join(", ", names)));
            }
            float noticeHeight = overflow.Count > 0 ? UiSpacing.CompactRowHeight + UiSpacing.Pad : 0f;
            Rect listRect = new Rect(area.x, header.yMax + UiSpacing.Pad, area.width,
                Mathf.Max(0f, area.yMax - header.yMax - UiSpacing.Pad - noticeHeight));
            if (listRect.height > 0f)
            {
                if (remaining.Count == 0)
                {
                    WorkPanel.DrawRowText(new Rect(listRect.x, listRect.y, listRect.width, UiSpacing.CompactRowHeight), "—");
                }
                else
                {
                    float rowHeight = FocusRemainingRowHeight;
                    float gap = UiSpacing.Pad;
                    float contentHeight = remaining.Count * (rowHeight + gap);
                    UiScrollPane.Draw(listRect, ref detailFocusRemainingScroll, contentHeight, focusRemainingScrollOwner,
                        delegate(Rect view)
                        {
                            for (int i = 0; i < remaining.Count; i++)
                            {
                                string id = remaining[i];
                                WorkTypeDef? type = DefDatabase<WorkTypeDef>.GetNamedSilentFail(id);
                                Rect row = new Rect(0f, i * (rowHeight + gap), view.width, rowHeight);
                                DrawFocusRemainingRow(row, FocusRowNumbers.Remaining(columns, i), id, type);
                            }
                        });
                }
            }
            if (overflow.Count > 0)
            {
                List<string> names = overflow.Select(id =>
                {
                    WorkTypeDef type = DefDatabase<WorkTypeDef>.GetNamedSilentFail(id);
                    return type != null ? WorkTypePaletteView.DisplayName(type) : id;
                }).ToList();
                Rect noticeRect = new Rect(area.x, area.yMax - UiSpacing.CompactRowHeight,
                    area.width, UiSpacing.CompactRowHeight);
                Widgets.LabelEllipses(noticeRect,
                    string.Format(T("AbysmalOrderedWork.ScheduleFocus.Overflow",
                        "{0} stored focus entries beyond the {1} priority columns are ignored until the column count grows."),
                        overflow.Count, columns));
                TooltipHandler.TipRegion(noticeRect,
                    string.Format(T("AbysmalOrderedWork.ScheduleFocus.OverflowTip", "Stored but ignored ({0} columns): {1}"),
                        columns, string.Join(", ", names)));
            }
        }

        private void DrawFocusRemainingRow(Rect row, int number, string id, WorkTypeDef? type)
        {
            Widgets.DrawBoxSolid(row, type != null
                ? WorkTypeColorRules.CardFill(type)
                : WorkTypeColorRules.CardFill(id));
            bool hovered = Mouse.IsOver(row);
            UiBorder.Draw(row, WorkTypeColorRules.CardStyle(pawn, type), false, hovered);

            // R24 S17: Work tab row distribution (number | name | ... | passion | level),
            // the full available width for the name (elides only when it truly runs out),
            // only the skill level (no skill name) and a richer hover tooltip.
            string numberText = number.ToString();
            SkillRecord? skill = WorkTypePaletteView.SafeBestSkill(pawn, type, out Passion passion);
            string levelText = skill != null ? skill.Level.ToString() : "—";
            float indexWidth = Mathf.Max(UiSpacing.CompactRowHeight,
                UiSpacing.FitLabelWidth(Text.CalcSize(numberText).x, row.width * 0.25f));
            float levelWidth = Mathf.Max(UiSpacing.ControlHeight,
                UiSpacing.FitLabelWidth(Text.CalcSize(levelText).x, row.width * 0.25f));
            float right = row.xMax - UiSpacing.RowPadding;
            Rect levelRect = WorkPanel.RowSlice(row, right - levelWidth, levelWidth);
            right = levelRect.x - UiSpacing.Pad;
            Rect passionRect = new Rect(right - UiSpacing.IconSmall,
                row.y + Mathf.Max(0f, (row.height - UiSpacing.IconSmall) * 0.5f),
                UiSpacing.IconSmall, UiSpacing.IconSmall);
            float left = row.x + UiSpacing.RowPadding;
            Rect indexRect = WorkPanel.RowSlice(row, left, indexWidth);
            left = indexRect.xMax + UiSpacing.Pad;
            Rect nameRect = WorkPanel.RowSlice(row, left,
                Mathf.Max(0f, passionRect.x - UiSpacing.Small - left));

            WorkPanel.DrawRowText(indexRect, numberText);
            WorkPanel.DrawRowText(nameRect, type != null ? WorkTypePaletteView.DisplayName(type) : id);
            WorkTypePaletteView.DrawPassionIcon(passionRect, passion);
            WorkPanel.DrawRowText(levelRect, levelText);
            if (hovered)
            {
                TooltipHandler.TipRegion(row, type != null ? FocusWorkTypeTooltip(type, number) : id);
            }
        }

        private string FocusWorkTypeTooltip(WorkTypeDef type)
        {
            return FocusWorkTypeTooltip(type, 0);
        }

        private string FocusWorkTypeTooltip(WorkTypeDef type, int position)
        {
            if (type == null)
            {
                return "";
            }
            StringBuilder builder = new StringBuilder();
            // R24 S17: the remaining rows show the numbered order position in the tooltip.
            if (position > 0)
            {
                builder.Append(position).Append(". ");
            }
            builder.Append(WorkTypePaletteView.DisplayName(type));
            if (!string.IsNullOrEmpty(type.description))
            {
                builder.AppendLine().AppendLine(type.description);
            }
            SkillRecord? skill = WorkTypePaletteView.SafeBestSkill(pawn, type, out Passion passion);
            string skillLabel = skill != null
                ? skill.def.label
                : T("AbysmalOrderedWork.WorkTypes.SkillFallback", "skill");
            string level = skill != null ? skill.Level.ToString() : "—";
            builder.AppendLine();
            builder.Append(T("AbysmalOrderedWork.ScheduleFocus.Level", "Level")).Append(": ")
                .Append(level).Append(" (").Append(skillLabel).Append(")");
            builder.AppendLine();
            builder.Append(T("AbysmalOrderedWork.ScheduleFocus.Passion", "Passion")).Append(": ")
                .Append(WorkTypePaletteView.PassionText(passion) ?? "");
            builder.AppendLine();
            // R24 S17: richer tooltip: every relevant skill with its level and passion.
            if (type.relevantSkills != null && type.relevantSkills.Count > 1
                && pawn != null && pawn.skills != null)
            {
                builder.AppendLine(T("AbysmalOrderedWork.WorkTypes.SkillsLabel", "Skills:"));
                for (int i = 0; i < type.relevantSkills.Count; i++)
                {
                    SkillDef? skillDef = type.relevantSkills[i];
                    if (skillDef == null)
                    {
                        continue;
                    }
                    SkillRecord? record = pawn.skills.GetSkill(skillDef);
                    if (record == null)
                    {
                        continue;
                    }
                    builder.AppendLine("- " + record.def.label + " " + record.Level + " ("
                        + (WorkTypePaletteView.PassionText(record.passion) ?? "") + ")");
                }
            }
            builder.AppendLine(T("AbysmalOrderedWork.Palette.WorkGivers", "Work givers:"));
            List<WorkGiverDef> givers = DefDatabase<WorkGiverDef>.AllDefsListForReading
                .Where(g => g != null && g.workType == type)
                .OrderByDescending(g => g.priorityInType)
                .ToList();
            if (givers.Count == 0)
            {
                builder.AppendLine(T("AbysmalOrderedWork.Palette.NoneShort", "- none"));
            }
            else
            {
                for (int i = 0; i < givers.Count; i++)
                {
                    builder.AppendLine("- " + givers[i].defName);
                }
            }
            return builder.ToString();
        }
    }
}
