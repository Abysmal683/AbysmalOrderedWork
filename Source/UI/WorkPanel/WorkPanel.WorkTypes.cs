using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using OrderedWork.Config;
using OrderedWork.Data;
using OrderedWork.Services;
using OrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;

namespace OrderedWork.UI
{
    public sealed partial class WorkPanel
    {        private void DrawWorkTypesColumn(Rect rect)
        {
            Widgets.DrawBoxSolid(rect, UiColors.PanelBody);
            float innerWidth = Mathf.Max(0f, rect.width - UiSpacing.RowPadding * 2f);
            Rect header = new Rect(rect.x + UiSpacing.RowPadding, rect.y + UiSpacing.RowPadding, innerWidth, 24f);
            string title = OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Work.Types", "Work types");
            Rect titleRect = new Rect(header.x, header.y, Mathf.Max(0f, header.width - 212f), 22f);
            Widgets.LabelEllipses(titleRect, title);
            if (Mouse.IsOver(titleRect)) TooltipHandler.TipRegion(titleRect, title);
            if (UiButtonBar.Button(new Rect(header.xMax - 204f, header.y, 66f, 22f), OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Work.Recommend", "Recom."), true,
                OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Work.RecommendTip", "Apply the existing WorkType recommendation to this pawn immediately. WorkGiver overrides are untouched.")))
            {
                workDraft = WorkOrderService.GetRecommendation(pawn);
                selectedWorkType = workDraft.FirstOrDefault() ?? selectedWorkType;
                LoadSelectedGivers();
                CommitWork();
            }
            if (UiButtonBar.Button(new Rect(header.xMax - 134f, header.y, 62f, 22f), OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Work.Givers", "Givers"),
                selectedWorkType != null, OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Work.GiversTip", "Show or hide the WorkGiver column for the selected WorkType."),
                giversExpanded ? new Color(0.48f, 0.68f, 0.42f, 1f) : (Color?)null))
            {
                giversExpanded = !giversExpanded;
                if (giversExpanded)
                {
                    LoadSelectedGivers();
                }
            }
            if (UiButtonBar.Button(new Rect(header.xMax - 68f, header.y, 62f, 22f), OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Work.Add", "Add"), true,
                OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Work.AddTip", "Add a capable WorkType that is not currently in this pawn's list.")))
            {
                ShowAddWorkTypeMenu();
            }

            float bodyTop = header.yMax + UiSpacing.Pad;
            Rect body = new Rect(rect.x + UiSpacing.RowPadding, bodyTop, innerWidth,
                Mathf.Max(0f, rect.yMax - UiSpacing.RowPadding - bodyTop));
            List<WorkTypeDef> unable = UnableWorkTypes();
            float unableHeight = unable.Count > 0 ? body.height * 0.30f : 0f;
            Rect active = new Rect(body.x, body.y, body.width, body.height - unableHeight - (unableHeight > 0f ? Gap : 0f));
            DrawActiveWorkTypes(active);

            if (unableHeight > 0f)
            {
                Rect unableRect = new Rect(body.x, active.yMax + Gap, body.width, unableHeight);
                Widgets.DrawBoxSolid(new Rect(body.x, active.yMax + UiSpacing.Pad, body.width, UiSpacing.Micro), UiColors.SectionSeparator);
                DrawUnableWorkTypes(unableRect, unable);
            }
        }

        private void DrawActiveWorkTypes(Rect rect)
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
                    Rect rowHandle = new Rect(row.xMax - 24f, row.y + 1f, 20f, 20f);
                    TooltipHandler.TipRegion(rowHandle,
                        OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Work.RightClickRemove", "Right-click to remove this WorkType."));
                    if (hovered) TooltipHandler.TipRegion(row, WorkTypeTooltip(workType, index + 1));
                },
                delegate(int index, Rect row)
                {
                    return new Rect(row.x, row.y, Mathf.Max(20f, row.width - 26f), row.height);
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
            // Keep the last hovered work as the sticky stats preview so the pin
            // button can lock it after the pointer leaves the list.
            if (hoveredWorkType != null)
            {
                state.SetHover(hoveredWorkType);
            }

            if (removeIndex >= 0 && removeIndex < workDraft.Count)
            {
                string removed = workDraft[removeIndex];
                WorkTypeDef removedType = DefDatabase<WorkTypeDef>.GetNamedSilentFail(removed);
                if (state.RemoveWorkType(removed))
                {
                    CommitWork();
                    Messages.Message(OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Work.Removed", "Work type removed: ")
                        + (removedType != null ? removedType.labelShort : removed), MessageTypeDefOf.TaskCompletion, false);
                }
            }
        }

        private void DrawWorkTypeRowSurface(Rect row, int index, WorkTypeDef workType, bool preview, bool hovered)
        {
            if (preview)
            {
                Widgets.DrawBoxSolid(row, UiColors.Card);
            }
            bool selected = selectedWorkType == workType.defName && workList.DraggingIndex != index;
            bool active = ActiveWorkService.IsActive(pawn, workType);
            if (active)
            {
                Widgets.DrawBoxSolid(new Rect(row.x, row.y, UiSpacing.Pad, row.height),
                    new Color(0.55f, 0.88f, 0.42f, 0.95f));
            }
            if (active || selected || hovered)
            {
                UiBorder.Draw(row, UiBorderStyle.Standard, selected, hovered && !preview);
            }
            Widgets.Label(new Rect(row.x + UiSpacing.Pad, row.y + UiSpacing.Pad, 22f, UiSpacing.XLarge), (index + 1).ToString());
            Widgets.LabelEllipses(new Rect(row.x + 26f, row.y + UiSpacing.Pad, Mathf.Max(50f, row.width - 216f), UiSpacing.XLarge), workType.labelShort);
            SkillDef? bestSkill = BestSkillDef(workType);
            SkillRecord? bestRecord = bestSkill != null && pawn.skills != null ? pawn.skills.GetSkill(bestSkill) : null;
            WorkTypePaletteView.DrawPassionIcon(
                new Rect(row.xMax - 190f, row.y + UiSpacing.Pad, 16f, 16f),
                bestRecord != null ? bestRecord.passion : Passion.None);
            Widgets.Label(new Rect(row.xMax - 168f, row.y + UiSpacing.Pad, 24f, UiSpacing.XLarge),
                bestRecord != null ? bestRecord.Level.ToString() : "—");
            if (WorkTypeGiversChanged(workType.defName))
            {
                Widgets.Label(new Rect(row.xMax - 126f, row.y + UiSpacing.Pad, 58f, UiSpacing.XLarge), OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Common.Changed", "Changed"));
            }
            Widgets.Label(new Rect(row.xMax - 24f, row.y + 1f, 20f, 20f), "≡");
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
            Widgets.DrawBoxSolid(rect, UiColors.PanelBody);
            Widgets.Label(new Rect(rect.x + UiSpacing.RowPadding, rect.y + UiSpacing.Pad, rect.width - UiSpacing.MediumLarge, 20f), OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Work.Cannot", "Cannot"));
            Rect list = new Rect(rect.x + UiSpacing.RowPadding, rect.y + 24f, rect.width - UiSpacing.MediumLarge, Mathf.Max(0f, rect.height - 26f));
            if (unable.Count == 0)
            {
                Widgets.Label(list, OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Work.NoLimitations", "No limitations"));
                return;
            }
            UiScrollPane.Draw(list, ref unableScroll, Mathf.Max(list.height, unable.Count * RowHeight), this, delegate(Rect view)
            {
                for (int i = 0; i < unable.Count; i++)
                {
                    Rect row = new Rect(0f, i * RowHeight, view.width, RowHeight - UiSpacing.Micro);
                    UiZebra.Draw(row, i);
                    Widgets.LabelEllipses(new Rect(row.x + UiSpacing.Pad, row.y + UiSpacing.Pad, row.width - UiSpacing.Small, UiSpacing.XLarge), unable[i].labelShort);
                    if (Mouse.IsOver(row)) TooltipHandler.TipRegion(row, WorkTypeTooltip(unable[i], -1));
                }
            });
        }

        private void ShowAddWorkTypeMenu()
        {
            List<WorkTypeDef> candidates = AddableWorkTypes().ToList();
            if (candidates.Count == 0)
            {
                Messages.Message(OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Work.NoAddable", "No capable WorkTypes to add."), MessageTypeDefOf.RejectInput, false);
                return;
            }
            Find.WindowStack.Add(new WorkPanelAddTypeWindow(
                OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Work.AddType", "Add WorkType"),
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
            return workType.labelShort + " · " + (skill != null ? skill.label : OrderedWork.Localization.OrderedWorkText.T("OrderedWork.WorkTypes.SkillFallback", "skill"))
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
                builder.AppendLine(OrderedWork.Localization.OrderedWorkText.T("OrderedWork.WorkTypes.SkillsLabel", "Skills:"));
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
                builder.AppendLine(OrderedWork.Localization.OrderedWorkText.T("OrderedWork.WorkTypes.GiversLabel", "Givers:"));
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

    /// <summary>
    /// Work Panel add-worktype dropdown (R17 S2): consistent panel colors,
    /// compact size capped at ten rows, hover border only (no hover fill),
    /// passion icon instead of passion text and the full WorkType tooltip.
    /// </summary>
    internal sealed class WorkPanelAddTypeWindow : Window
    {
        private const float RowHeight = UiSpacing.ControlHeight;
        private const int MaxVisibleRows = 10;
        private const float HeaderHeight = 24f;

        private readonly string title;
        private readonly List<WorkTypeDef> types;
        private readonly Func<WorkTypeDef, string> label;
        private readonly Func<WorkTypeDef, Passion> passion;
        private readonly Func<WorkTypeDef, string> tooltip;
        private readonly Action<WorkTypeDef> onSelect;
        private Vector2 scroll;

        internal WorkPanelAddTypeWindow(
            string title,
            IEnumerable<WorkTypeDef> types,
            Func<WorkTypeDef, string> label,
            Func<WorkTypeDef, Passion> passion,
            Func<WorkTypeDef, string> tooltip,
            Action<WorkTypeDef> onSelect)
        {
            this.title = title;
            this.types = (types ?? Enumerable.Empty<WorkTypeDef>())
                .Where(type => type != null)
                .ToList();
            this.label = label;
            this.passion = passion;
            this.tooltip = tooltip;
            this.onSelect = onSelect;
            doCloseX = true;
            doCloseButton = false;
            closeOnClickedOutside = true;
            absorbInputAroundWindow = true;
            resizeable = false;
            draggable = true;
        }

        private int VisibleRows
        {
            get { return Mathf.Clamp(types.Count, 1, MaxVisibleRows); }
        }

        public override Vector2 InitialSize
        {
            get
            {
                float height = HeaderHeight + UiSpacing.Pad * 2f
                    + VisibleRows * RowHeight + 32f;
                return new Vector2(UiSpacing.DropdownMaxWidth + 60f, height);
            }
        }

        public override void DoWindowContents(Rect inRect)
        {
            Widgets.DrawBoxSolid(inRect, UiColors.PanelBody);
            Rect header = new Rect(0f, 0f, inRect.width, HeaderHeight);
            Widgets.LabelEllipses(header, title);
            TooltipHandler.TipRegion(header, title);
            Rect viewport = new Rect(0f, header.yMax + UiSpacing.Pad, inRect.width,
                Mathf.Max(0f, inRect.height - header.yMax - UiSpacing.Pad));
            UiScrollPane.Draw(viewport, ref scroll,
                Mathf.Max(viewport.height, types.Count * RowHeight), this, delegate(Rect view)
                {
                    for (int i = 0; i < types.Count; i++)
                    {
                        WorkTypeDef type = types[i];
                        Rect row = new Rect(0f, i * RowHeight, view.width, RowHeight - UiSpacing.Micro);
                        UiZebra.Draw(row, i);
                        bool hovered = Mouse.IsOver(row);
                        if (hovered)
                        {
                            UiBorder.Draw(row, UiBorderStyle.Standard, false, true);
                        }
                        Rect iconRect = new Rect(row.x + UiSpacing.Pad,
                            row.y + Mathf.Max(0f, (row.height - UiSpacing.IconSmall) * 0.5f),
                            UiSpacing.IconSmall, UiSpacing.IconSmall);
                        WorkTypePaletteView.DrawPassionIcon(iconRect, passion(type));
                        Rect textRect = new Rect(iconRect.xMax + UiSpacing.Pad, row.y,
                            Mathf.Max(0f, row.xMax - iconRect.xMax - UiSpacing.Small), row.height);
                        Widgets.LabelEllipses(textRect, label(type));
                        if (hovered)
                        {
                            TooltipHandler.TipRegion(row, tooltip(type));
                        }
                        if (Widgets.ButtonInvisible(row))
                        {
                            onSelect?.Invoke(type);
                            Close(true);
                            return;
                        }
                    }
                });
        }
    }
}