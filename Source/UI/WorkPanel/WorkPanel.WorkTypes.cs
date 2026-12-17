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
    {        private void DrawWorkTypesColumn(Rect rect, bool keepHoverWhenEmpty)
        {
            Widgets.DrawBoxSolid(rect, UiColors.PanelBody);
            float innerWidth = Mathf.Max(0f, rect.width - UiSpacing.RowPadding * 2f);
            Rect header = new Rect(rect.x + UiSpacing.RowPadding, rect.y + UiSpacing.RowPadding, innerWidth,
                UiSpacing.ControlHeight);
            const float buttonWidth = 64f;
            Rect addButton = new Rect(header.xMax - buttonWidth, header.y, buttonWidth, UiSpacing.ControlHeight);
            Rect giversButton = new Rect(addButton.x - UiSpacing.Pad - buttonWidth, header.y, buttonWidth,
                UiSpacing.ControlHeight);
            Rect recommendButton = new Rect(giversButton.x - UiSpacing.Pad - buttonWidth, header.y, buttonWidth,
                UiSpacing.ControlHeight);
            string title = OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Work.Types", "Work types");
            Rect titleRect = new Rect(header.x, header.y,
                Mathf.Max(0f, recommendButton.x - header.x - UiSpacing.Small), header.height);
            DrawRowText(titleRect, title);
            if (Mouse.IsOver(titleRect)) TooltipHandler.TipRegion(titleRect, title);
            if (UiButtonBar.Button(recommendButton, OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Work.Recommend", "Recom."), true,
                OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Work.RecommendTip", "Apply the existing WorkType recommendation to this pawn immediately. WorkGiver overrides are untouched.")))
            {
                workDraft = WorkOrderService.GetRecommendation(pawn);
                selectedWorkType = workDraft.FirstOrDefault() ?? selectedWorkType;
                LoadSelectedGivers();
                CommitWork();
            }
            // R20 S4: the Givers toggle is always enabled, even with nothing
            // selected, so the player can switch between the giver and stats views.
            if (UiButtonBar.Button(giversButton, OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Work.Givers", "Givers"),
                true, OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Work.GiversTip", "Show or hide the WorkGiver column for the selected or hovered WorkType."),
                giversExpanded ? new Color(0.48f, 0.68f, 0.42f, 1f) : (Color?)null))
            {
                state.ToggleGivers();
                if (giversExpanded)
                {
                    LoadSelectedGivers();
                }
            }
            if (UiButtonBar.Button(addButton, OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Work.Add", "Add"), true,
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
                        OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Work.RightClickRemove", "Right-click to remove this WorkType."));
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

            // R18 S3: 8px internal padding and labels centered over the whole row
            // height, so a hover/selected border never pushes the text toward the
            // bottom edge. Columns are laid out from the right in multiples of 4.
            Rect handle = RowHandleRect(row);
            Rect changed = RowSlice(row, handle.x - UiSpacing.Pad - RowActionWidth, RowActionWidth);
            Rect level = RowSlice(row, changed.x - UiSpacing.Pad - RowLevelWidth, RowLevelWidth);
            Rect passion = new Rect(level.x - UiSpacing.Pad - UiSpacing.IconSmall,
                row.y + Mathf.Max(0f, (row.height - UiSpacing.IconSmall) * 0.5f),
                UiSpacing.IconSmall, UiSpacing.IconSmall);
            Rect indexRect = RowSlice(row, row.x + RowInset, RowIndexWidth);
            float nameX = indexRect.xMax + UiSpacing.Pad;
            Rect nameRect = RowSlice(row, nameX, Mathf.Max(0f, passion.x - UiSpacing.Small - nameX));

            DrawRowText(indexRect, (index + 1).ToString());
            DrawRowText(nameRect, workType.labelShort);
            SkillDef? bestSkill = BestSkillDef(workType);
            SkillRecord? bestRecord = bestSkill != null && pawn.skills != null ? pawn.skills.GetSkill(bestSkill) : null;
            WorkTypePaletteView.DrawPassionIcon(passion, bestRecord != null ? bestRecord.passion : Passion.None);
            DrawRowText(level, bestRecord != null ? bestRecord.Level.ToString() : "—");
            if (WorkTypeGiversChanged(workType.defName))
            {
                DrawRowText(changed, OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Common.Changed", "Changed"));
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
            Widgets.DrawBoxSolid(rect, UiColors.PanelBody);
            Rect titleRect = new Rect(rect.x + UiSpacing.RowPadding, rect.y + UiSpacing.Pad,
                Mathf.Max(0f, rect.width - UiSpacing.RowPadding * 2f), UiSpacing.CompactRowHeight);
            DrawRowText(titleRect, OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Work.Cannot", "Cannot"));
            float listTop = titleRect.yMax + UiSpacing.Pad;
            Rect list = new Rect(rect.x + UiSpacing.RowPadding, listTop,
                Mathf.Max(0f, rect.width - UiSpacing.RowPadding * 2f),
                Mathf.Max(0f, rect.yMax - UiSpacing.Pad - listTop));
            if (unable.Count == 0)
            {
                DrawRowText(RowSlice(new Rect(list.x, list.y, list.width, UiSpacing.CompactRowHeight),
                    list.x + RowInset, list.width - RowInset * 2f),
                    OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Work.NoLimitations", "No limitations"));
                return;
            }
            UiScrollPane.Draw(list, ref unableScroll, Mathf.Max(list.height, unable.Count * RowHeight), this, delegate(Rect view)
            {
                for (int i = 0; i < unable.Count; i++)
                {
                    Rect row = new Rect(0f, i * RowHeight, view.width, RowHeight);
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
    /// Pure layout rule for an add-worktype row (R19 S2): the worktype + skill
    /// text keeps its measured width and the passion icon sits right next to the
    /// skill level text, clamped to the row edge when the label is too long.
    /// </summary>
    public static class AddTypeRowLayout
    {
        public static float TextWidth(float availableWidth, float measuredTextWidth, float iconSize, float gap)
        {
            // Plain float math (no UnityEngine helpers) so the rule stays testable
            // without the RimWorld/Unity runtime, matching UiDragCardLayout.
            float maxText = availableWidth - iconSize - gap;
            if (maxText < 0f)
            {
                maxText = 0f;
            }
            if (measuredTextWidth < 0f)
            {
                return 0f;
            }
            return measuredTextWidth > maxText ? maxText : measuredTextWidth;
        }

        public static float IconX(float textX, float availableWidth, float measuredTextWidth, float iconSize, float gap)
        {
            return textX + TextWidth(availableWidth, measuredTextWidth, iconSize, gap) + gap;
        }
    }

    /// <summary>
    /// Work Panel add-worktype dropdown (R17 S2, R19 S2): a small popup with the
    /// shared panel background (UiColors.PanelBody over the standard window
    /// background) and a title header. Rows keep only zebra over the panel
    /// background plus a hover border (no extra per-row fill), with the passion
    /// icon placed right next to the worktype + skill level text and the full
    /// WorkType tooltip. Rows are centered ControlHeight multiples of 4.
    /// </summary>
    internal sealed class WorkPanelAddTypeWindow : Window
    {
        private const float RowHeight = UiSpacing.ControlHeight;
        private const float HeaderHeight = UiSpacing.ControlHeight;
        private const int MaxVisibleRows = 10;
        private const float RowInset = UiSpacing.Small;

        private readonly string title;
        private readonly List<WorkTypeDef> types;
        private readonly Func<WorkTypeDef, string> label;
        private readonly Func<WorkTypeDef, Passion> passion;
        private readonly Func<WorkTypeDef, string> tooltip;
        private readonly Action<WorkTypeDef> onSelect;
        private Vector2 scroll;
        private string search = "";

        internal WorkPanelAddTypeWindow(
            string title,
            IEnumerable<WorkTypeDef> types,
            Func<WorkTypeDef, string> label,
            Func<WorkTypeDef, Passion> passion,
            Func<WorkTypeDef, string> tooltip,
            Action<WorkTypeDef> onSelect)
        {
            this.title = title ?? "";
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
            // R19 S2: restore the shared window/panel background and shadow.
            doWindowBackground = true;
            drawShadow = true;
        }

        private int VisibleRows
        {
            get { return Mathf.Clamp(types.Count, 1, MaxVisibleRows); }
        }

        public override Vector2 InitialSize
        {
            get
            {
                // Window.Margin contracts the content rect by StandardMargin on each
                // side; add it back so the header, search field and visible rows fit
                // without a stray scrollbar.
                float contentHeight = HeaderHeight + UiSpacing.Pad + UiSpacing.ControlHeight
                    + UiSpacing.Pad + VisibleRows * RowHeight + RowInset;
                return new Vector2(UiSpacing.DropdownMaxWidth + 60f, contentHeight + StandardMargin * 2f);
            }
        }

        public override void DoWindowContents(Rect inRect)
        {
            Widgets.DrawBoxSolid(inRect, UiColors.PanelBody);
            Rect header = new Rect(0f, 0f, inRect.width, HeaderHeight);
            WorkPanel.DrawRowText(header, title);
            if (Mouse.IsOver(header))
            {
                TooltipHandler.TipRegion(header, title);
            }
            Rect viewport = new Rect(inRect.x, inRect.y + HeaderHeight + UiSpacing.Pad, inRect.width,
                Mathf.Max(0f, inRect.height - HeaderHeight - UiSpacing.Pad));
            Rect searchRect = new Rect(viewport.x, viewport.y, viewport.width, UiSpacing.ControlHeight);
            search = UiSearchField.Draw(searchRect, search ?? "",
                OrderedWork.Localization.OrderedWorkText.T("OrderedWork.WorkTypes.SearchTip", "Search WorkTypes."));
            Rect listRect = new Rect(inRect.x, searchRect.yMax + UiSpacing.Pad, inRect.width,
                Mathf.Max(0f, inRect.yMax - searchRect.yMax - UiSpacing.Pad));
            List<WorkTypeDef> visible = FilteredTypes();
            if (visible.Count == 0)
            {
                Widgets.Label(new Rect(listRect.x + RowInset, listRect.y,
                    Mathf.Max(0f, listRect.width - RowInset * 2f), RowHeight),
                    OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Common.NoMatches", "No matches"));
                return;
            }
            UiScrollPane.Draw(listRect, ref scroll,
                Mathf.Max(listRect.height, visible.Count * RowHeight), this, delegate(Rect view)
                {
                    for (int i = 0; i < visible.Count; i++)
                    {
                        WorkTypeDef type = visible[i];
                        Rect row = new Rect(0f, i * RowHeight, view.width, RowHeight);
                        // R19 S2: zebra straight over the panel background; hover
                        // adds only the standard border, never another fill.
                        UiZebra.Draw(row, i);
                        bool hovered = Mouse.IsOver(row);
                        if (hovered)
                        {
                            UiBorder.Draw(row, UiBorderStyle.Standard, false, true);
                        }
                        string text = label(type);
                        Rect textArea = WorkPanel.RowSlice(row, row.x + RowInset,
                            Mathf.Max(0f, row.width - RowInset * 2f));
                        GameFont previousFont = Text.Font;
                        Text.Font = GameFont.Small;
                        float measuredWidth = Text.CalcSize(text).x;
                        Text.Font = previousFont;
                        float textWidth = AddTypeRowLayout.TextWidth(textArea.width, measuredWidth,
                            UiSpacing.IconSmall, UiSpacing.Pad);
                        WorkPanel.DrawRowText(WorkPanel.RowSlice(row, textArea.x, textWidth), text);
                        float iconX = AddTypeRowLayout.IconX(textArea.x, textArea.width, measuredWidth,
                            UiSpacing.IconSmall, UiSpacing.Pad);
                        Rect iconRect = new Rect(iconX,
                            row.y + Mathf.Max(0f, (row.height - UiSpacing.IconSmall) * 0.5f),
                            UiSpacing.IconSmall, UiSpacing.IconSmall);
                        WorkTypePaletteView.DrawPassionIcon(iconRect, passion(type));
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

        private List<WorkTypeDef> FilteredTypes()
        {
            if (string.IsNullOrWhiteSpace(search))
            {
                return types;
            }
            string query = search.Trim();
            List<WorkTypeDef> result = new List<WorkTypeDef>();
            for (int i = 0; i < types.Count; i++)
            {
                WorkTypeDef type = types[i];
                if (type == null)
                {
                    continue;
                }
                if (Matches(type.labelShort, query)
                    || Matches(type.label, query)
                    || Matches(type.defName, query)
                    || Matches(label(type), query))
                {
                    result.Add(type);
                }
            }
            return result;
        }

        private static bool Matches(string? value, string query)
        {
            return !string.IsNullOrEmpty(value)
                && value!.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}