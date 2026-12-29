using System.Collections.Generic;
using System.Linq;
using System.Text;
using AbysmalOrderedWork.Services;
using AbysmalOrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI
{
    public sealed partial class WorkPanel
    {        private void DrawWorkTypesColumn(Rect rect, bool keepHoverWhenEmpty)
        {
            UiPanel.Draw(rect, UiColors.PanelBody, delegate(Rect content)
            {
                DrawWorkTypesContent(content, keepHoverWhenEmpty);
            });
        }

        private void DrawWorkTypesContent(Rect content, bool keepHoverWhenEmpty)
        {
            WorkTypesHeaderSlots slots = WorkPanelMetrics.WorkTypesHeader(content.width);
            float titleY = content.y;
            Rect titleRect = new Rect(content.x, titleY, slots.TitleWidth, WorkPanelMetrics.ModuleHeaderHeight);
            string title = AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Work.Types", "Work types");
            string titleTip = AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Work.TypesTip",
                "Order the WorkTypes this pawn performs. Drag to reorder, click to select, right-click to remove.");
            DrawModuleTitle(titleRect, title, titleTip);

            Rect loadButton = new Rect(content.x + slots.LoadX, titleY, slots.PresetButtonWidth,
                WorkPanelMetrics.ModuleHeaderHeight);
            Rect saveButton = new Rect(content.x + slots.SaveX, titleY, slots.PresetButtonWidth,
                WorkPanelMetrics.ModuleHeaderHeight);
            if (UiButtonBar.ButtonEllipsis(loadButton,
                AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.Load", "Load"), true,
                AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Work.LoadTip",
                    "Load a named Work preset and replace this pawn's Work policy.")))
            {
                OpenLoadWorkPreset();
            }
            if (UiButtonBar.ButtonEllipsis(saveButton,
                AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.Save", "Save"), true,
                AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Work.SaveTip",
                    "Save this pawn's WorkType and WorkGiver order as a named preset.")))
            {
                OpenSaveWorkPreset();
            }

            float toolbarY = content.y + WorkPanelMetrics.WorkTypesTitleRowHeight + WorkPanelMetrics.ModuleHeaderGap;
            Rect recommendButton = new Rect(content.x + slots.RecommendX, toolbarY, slots.RecommendWidth,
                WorkPanelMetrics.ModuleHeaderHeight);
            Rect giversButton = new Rect(content.x + slots.GiversX, toolbarY, slots.GiversWidth,
                WorkPanelMetrics.ModuleHeaderHeight);
            Rect addButton = new Rect(content.x + slots.AddX, toolbarY, slots.AddWidth,
                WorkPanelMetrics.ModuleHeaderHeight);
            Rect clipboardButton = new Rect(content.x + slots.ClipboardX, toolbarY, slots.ClipboardWidth,
                WorkPanelMetrics.ModuleHeaderHeight);

            if (UiButtonBar.Button(recommendButton, AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Work.Recommend", "Recom."), true,
                AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Work.RecommendTip", "Apply the existing WorkType recommendation to this pawn immediately. WorkGiver overrides are untouched.")))
            {
                workDraft = WorkOrderService.GetRecommendation(pawn);
                selectedWorkType = workDraft.FirstOrDefault() ?? selectedWorkType;
                LoadSelectedGivers();
                CommitWork();
            }
            // R20 S4: the Givers toggle is always enabled, even with nothing
            // selected, so the player can switch between the giver and stats views.
            if (UiButtonBar.Button(giversButton, AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Work.Givers", "Givers"),
                true, AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Work.GiversTip", "Show or hide the WorkGiver column for the selected or hovered WorkType."),
                giversExpanded ? new Color(0.48f, 0.68f, 0.42f, 1f) : (Color?)null))
            {
                state.ToggleGivers();
                if (giversExpanded)
                {
                    LoadSelectedGivers();
                }
            }
            if (UiButtonBar.Button(addButton, AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Work.Add", "Add"), true,
                AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Work.AddTip", "Add a capable WorkType that is not currently in this pawn's list.")))
            {
                ShowAddWorkTypeMenu();
            }
            if (UiButtonBar.ButtonEllipsis(clipboardButton,
                AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.Clipboard", "Clipboard"),
                true,
                AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.ClipboardTip",
                    "Copy or replace WorkType order and giver order independently.")))
            {
                OpenClipboardMenu();
            }

            float bodyTop = toolbarY + WorkPanelMetrics.ModuleHeaderHeight + UiSpacing.Pad;
            Rect body = new Rect(content.x, bodyTop, content.width,
                Mathf.Max(0f, content.yMax - bodyTop));
            List<WorkTypeDef> unable = UnableWorkTypes();
            // R26 S26: the Cannot section grows with its rows up to five and scrolls
            // beyond that instead of taking a fixed share of the body.
            float unableHeight = unable.Count > 0
                ? Mathf.Min(WorkPanelMetrics.UnableSectionHeight(unable.Count), Mathf.Max(0f, body.height - Gap))
                : 0f;
            Rect active = new Rect(body.x, body.y, body.width,
                Mathf.Max(0f, body.height - unableHeight - (unableHeight > 0f ? Gap : 0f)));
            DrawActiveWorkTypes(active, keepHoverWhenEmpty);

            if (unableHeight > 0f)
            {
                Rect unableRect = new Rect(body.x, active.yMax + Gap, body.width, unableHeight);
                Widgets.DrawBoxSolid(new Rect(body.x, active.yMax + UiSpacing.Pad, body.width, UiSpacing.Micro), UiColors.SectionSeparator);
                DrawUnableWorkTypes(unableRect, unable);
            }
        }

        private void DrawActiveWorkTypes(Rect rect, bool keepHoverWhenEmpty)
        {
            int removeIndex = -1;
            string? hoveredWorkType = null;
            workList.Draw(
                rect,
                workDraft.Count,
                delegate(int index, Rect row)
                {
                    if (index < 0 || index >= workDraft.Count)
                    {
                        return;
                    }
                    WorkTypeDef workType = DefDatabase<WorkTypeDef>.GetNamedSilentFail(workDraft[index]);
                    if (workType == null)
                    {
                        return;
                    }
                    bool hovered = Mouse.IsOver(row);
                    if (hovered && !workList.IsDragging)
                    {
                        hoveredWorkType = workType.defName;
                    }
                    UiZebra.Draw(row, index);
                    DrawWorkTypeRowSurface(row, index, workType, false, hovered && !workList.IsDragging);
                    if (Event.current.type == EventType.MouseDown && Event.current.button == 1 && Mouse.IsOver(row))
                    {
                        removeIndex = index;
                        Event.current.Use();
                    }
                    Rect rowHandle = RowHandleRect(row);
                    TooltipHandler.TipRegion(rowHandle,
                        AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Work.RightClickRemove", "Right-click to remove this WorkType."));
                    if (hovered) TooltipHandler.TipRegion(row, WorkTypeTooltip(workType, index + 1));
                },
                delegate(int index, Rect row)
                {
                    return new Rect(row.x, row.y,
                        Mathf.Max(RowIndexWidth, row.width - (RowInset + RowHandleSize + UiSpacing.Pad)), row.height);
                },
                delegate(int index)
                {
                    if (index < 0 || index >= workDraft.Count)
                    {
                        return;
                    }
                    if (state.ToggleSelection(workDraft[index]))
                    {
                        giversExpanded = true;
                        LoadSelectedGivers();
                    }
                },
                MoveWorkType,
                CommitWork,
                WorkTypeRowLabel,
                DrawWorkTypeRowPreview);
            // R18 S2: publish the hover target on every frame, including null when
            // the pointer leaves the rows, so the stats follow hover reliably
            // instead of sticking to the last hovered work. R19 S1: while the
            // pointer is over the giver column the hovered work is kept so the
            // giver list stays visible for it.
            state.SetHover(hoveredWorkType, keepHoverWhenEmpty);

            if (removeIndex >= 0 && removeIndex < workDraft.Count)
            {
                string removed = workDraft[removeIndex];
                WorkTypeDef removedType = DefDatabase<WorkTypeDef>.GetNamedSilentFail(removed);
                if (state.RemoveWorkType(removed))
                {
                    CommitWork();
                    Messages.Message(AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Work.Removed", "Work type removed: ")
                        + (removedType != null ? removedType.labelShort : removed), MessageTypeDefOf.TaskCompletion, false);
                }
            }
        }

        private void DrawWorkTypeRowSurface(Rect row, int index, WorkTypeDef workType, bool preview, bool hovered)
        {
            // R22 S13: tint the whole row with the shared translucent WorkType fill.
            Widgets.DrawBoxSolid(row, WorkTypeColorRules.CardFill(workType));
            bool selected = selectedWorkType == workType.defName && workList.DraggingIndex != index;
            bool active = ActiveWorkService.IsActive(pawn, workType);
            // R24 S19: always draw the colored border like the other WorkType rows. The
            // active state rides the border color and selection only raises its
            // thickness (state+selected precedence), so selecting a row never drops the
            // state color context.
            UiBorder.Draw(row, WorkTypeColorRules.CardStyle(pawn, workType), selected,
                hovered && !preview, active ? UiColors.ActiveState : (Color?)null);

            // R18 S3: 8px internal padding and labels centered over the whole row
            // height, so a hover/selected border never pushes the text toward the
            // bottom edge. Columns are laid out from the right in multiples of 4.
            // R24 S19: the number and level columns are measured with the ellipsis
            // slack (RimWorld elides a label unless its rect is 13 px wider than the text)
            // so two-digit values are drawn whole instead of as "...".
            string indexText = (index + 1).ToString();
            SkillDef? bestSkill = BestSkillDef(workType);
            SkillRecord? bestRecord = bestSkill != null && pawn.skills != null ? pawn.skills.GetSkill(bestSkill) : null;
            string levelText = bestRecord != null ? bestRecord.Level.ToString() : "—";
            float indexWidth = Mathf.Max(RowIndexWidth,
                UiSpacing.FitLabelWidth(Text.CalcSize(indexText).x, RowIndexWidth + UiSpacing.EllipsisSlack * 2f));
            float levelWidth = Mathf.Max(RowLevelWidth,
                UiSpacing.FitLabelWidth(Text.CalcSize(levelText).x, RowLevelWidth + UiSpacing.EllipsisSlack * 2f));
            Rect handle = RowHandleRect(row);
            Rect changed = RowSlice(row, handle.x - UiSpacing.Pad - RowActionWidth, RowActionWidth);
            Rect level = RowSlice(row, changed.x - UiSpacing.Pad - levelWidth, levelWidth);
            Rect passion = new Rect(level.x - UiSpacing.Pad - UiSpacing.IconSmall,
                row.y + Mathf.Max(0f, (row.height - UiSpacing.IconSmall) * 0.5f),
                UiSpacing.IconSmall, UiSpacing.IconSmall);
            Rect indexRect = RowSlice(row, row.x + RowInset, indexWidth);
            float nameX = indexRect.xMax + UiSpacing.Pad;
            Rect nameRect = RowSlice(row, nameX, Mathf.Max(0f, passion.x - UiSpacing.Small - nameX));

            DrawRowText(indexRect, indexText);
            DrawRowText(nameRect, workType.labelShort);
            WorkTypePaletteView.DrawPassionIcon(passion, bestRecord != null ? bestRecord.passion : Passion.None);
            DrawRowText(level, levelText);
            if (WorkTypeGiversChanged(workType.defName))
            {
                DrawRowText(changed, AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.Changed", "Changed"));
            }
            DrawCellText(handle, "≡", TextAnchor.MiddleCenter);
        }

        private string WorkTypeRowLabel(int index)
        {
            if (index < 0 || index >= workDraft.Count)
            {
                return "";
            }
            WorkTypeDef workType = DefDatabase<WorkTypeDef>.GetNamedSilentFail(workDraft[index]);
            return (index + 1) + ". " + (workType != null ? workType.labelShort : workDraft[index]);
        }

        private void DrawWorkTypeRowPreview(Rect card, int index)
        {
            if (index < 0 || index >= workDraft.Count)
            {
                return;
            }
            WorkTypeDef workType = DefDatabase<WorkTypeDef>.GetNamedSilentFail(workDraft[index]);
            if (workType != null)
            {
                DrawWorkTypeRowSurface(card, index, workType, true, false);
            }
        }

        private void DrawUnableWorkTypes(Rect rect, List<WorkTypeDef> unable)
        {
            Rect titleRect = new Rect(rect.x + RowInset, rect.y + UiSpacing.Pad,
                Mathf.Max(0f, rect.width - RowInset * 2f), WorkPanelMetrics.ModuleHeaderHeight);
            DrawModuleTitle(titleRect,
                AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Work.Cannot", "Cannot"),
                AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Work.CannotTip",
                    "WorkTypes this pawn is incapable of performing."));
            float listTop = titleRect.yMax + UiSpacing.Pad;
            Rect list = new Rect(rect.x, listTop, rect.width,
                Mathf.Max(0f, rect.yMax - listTop));
            if (unable.Count == 0)
            {
                DrawRowText(RowSlice(new Rect(list.x, list.y, list.width, UiSpacing.CompactRowHeight),
                    list.x + RowInset, list.width - RowInset * 2f),
                    AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Work.NoLimitations", "No limitations"));
                return;
            }
            UiScrollPane.Draw(list, ref unableScroll, Mathf.Max(list.height, unable.Count * WorkPanelMetrics.UnableRowHeight), this, delegate(Rect view)
            {
                for (int i = 0; i < unable.Count; i++)
                {
                    Rect row = new Rect(0f, i * WorkPanelMetrics.UnableRowHeight, view.width, WorkPanelMetrics.UnableRowHeight);
                    UiZebra.Draw(row, i);
                    DrawRowText(RowSlice(row, RowInset, row.width - RowInset * 2f), unable[i].labelShort);
                    if (Mouse.IsOver(row)) TooltipHandler.TipRegion(row, WorkTypeTooltip(unable[i], -1));
                }
            });
        }

        private void ShowAddWorkTypeMenu()
        {
            List<WorkTypeDef> candidates = AddableWorkTypes().ToList();
            if (candidates.Count == 0)
            {
                Messages.Message(AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Work.NoAddable", "No capable WorkTypes to add."), MessageTypeDefOf.RejectInput, false);
                return;
            }
            Find.WindowStack.Add(new WorkPanelAddTypeWindow(
                AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Work.AddType", "Add WorkType"),
                candidates,
                AddWorkTypeRowLabel,
                AddWorkTypePassion,
                delegate(WorkTypeDef workType) { return WorkTypeTooltip(workType, -1); },
                delegate(WorkTypeDef workType)
                {
                    if (workType == null)
                    {
                        return;
                    }
                    state.AddWorkType(workType.defName);
                    state.SetHover(null);
                    LoadSelectedGivers();
                    CommitWork();
                }));
        }

        private string AddWorkTypeRowLabel(WorkTypeDef workType)
        {
            SkillRecord? record = BestSkill(workType);
            if (record == null)
            {
                return workType.labelShort;
            }
            SkillDef? skill = BestSkillDef(workType);
            return workType.labelShort + " · " + (skill != null ? skill.label : AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.WorkTypes.SkillFallback", "skill"))
                + " " + record.Level;
        }

        private Passion AddWorkTypePassion(WorkTypeDef workType)
        {
            SkillRecord? record = BestSkill(workType);
            return record != null ? record.passion : Passion.None;
        }

        private string WorkTypeTooltip(WorkTypeDef? workType, int rank)
        {
            string? cached;
            if (workType != null && workTypeTooltipCache.TryGetValue(workType.defName, out cached))
            {
                return cached;
            }
            if (workType == null)
            {
                return "";
            }
            StringBuilder builder = new StringBuilder();
            builder.AppendLine(workType.labelShort);
            if (!string.IsNullOrEmpty(workType.description))
            {
                builder.AppendLine(workType.description);
            }
            if (workType.relevantSkills != null && workType.relevantSkills.Count > 0)
            {
                builder.AppendLine(AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.WorkTypes.SkillsLabel", "Skills:"));
                foreach (SkillRow row in RelevantSkills(workType))
                {
                    builder.AppendLine("- " + row.Label + " " + row.Level + " (" + WorkTypePaletteView.PassionText(row.Passion) + ")");
                }
            }

            List<string>? current;
            List<string>? baseline;
            if (!giverDrafts.TryGetValue(workType.defName, out current))
            {
                current = WorkGiverOrderService.GetEffectiveOrder(pawn, workType);
            }
            baseline = giverBaselines.ContainsKey(workType.defName)
                ? giverBaselines[workType.defName]
                : WorkGiverOrderService.GetGlobalOrder(pawn, workType);
            if (current != null && current.Count > 0)
            {
                builder.AppendLine(AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.WorkTypes.GiversLabel", "Givers:"));
                for (int i = 0; i < current.Count; i++)
                {
                    bool overridden = baseline == null
                        || baseline.IndexOf(current[i]) != i;
                    builder.AppendLine((i + 1) + ". " + current[i] + (overridden ? " *" : ""));
                }
            }
            string result = builder.ToString();
            if (workType != null)
            {
                workTypeTooltipCache[workType.defName] = result;
            }
            return result;
        }

        private List<WorkTypeDef> UnableWorkTypes()
        {
            return WorkOrderService.GetAvailableWorkTypes()
                .Where(w => w != null && WorkOrderService.IsIncapable(pawn, w))
                .ToList();
        }

        private IEnumerable<WorkTypeDef> AddableWorkTypes()
        {
            return WorkOrderService.GetAvailableWorkTypes()
                .Where(w => w != null && !WorkOrderService.IsIncapable(pawn, w) && !workDraft.Contains(w.defName));
        }

        private void MoveWorkType(int from, int to)
        {
            if (from < 0 || from >= workDraft.Count || to < 0 || to >= workDraft.Count || from == to)
            {
                return;
            }
            string value = workDraft[from];
            workDraft.RemoveAt(from);
            workDraft.Insert(to, value);
        }
    }
}
