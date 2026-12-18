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
            string title = OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Work.Types", "Work types");
            string titleTip = OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Work.TypesTip",
                "Order the WorkTypes this pawn performs. Drag to reorder, click to select, right-click to remove.");
            DrawModuleTitle(titleRect, title, titleTip);

            Rect loadButton = new Rect(content.x + slots.LoadX, titleY, slots.PresetButtonWidth,
                WorkPanelMetrics.ModuleHeaderHeight);
            Rect saveButton = new Rect(content.x + slots.SaveX, titleY, slots.PresetButtonWidth,
                WorkPanelMetrics.ModuleHeaderHeight);
            if (UiButtonBar.ButtonEllipsis(loadButton,
                OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Common.Load", "Load"), true,
                OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Work.LoadTip",
                    "Load a named Work preset and replace this pawn's Work policy.")))
            {
                OpenLoadWorkPreset();
            }
            if (UiButtonBar.ButtonEllipsis(saveButton,
                OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Common.Save", "Save"), true,
                OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Work.SaveTip",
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
            if (UiButtonBar.ButtonEllipsis(clipboardButton,
                OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Common.Clipboard", "Clipboard"),
                true,
                OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Common.ClipboardTip",
                    "Copy or paste WorkType order and giver order independently.")))
            {
                OpenClipboardMenu();
            }

            float bodyTop = toolbarY + WorkPanelMetrics.ModuleHeaderHeight + UiSpacing.Pad;
            Rect body = new Rect(content.x, bodyTop, content.width,
                Mathf.Max(0f, content.yMax - bodyTop));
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
            Rect titleRect = new Rect(rect.x + RowInset, rect.y + UiSpacing.Pad,
                Mathf.Max(0f, rect.width - RowInset * 2f), WorkPanelMetrics.ModuleHeaderHeight);
            DrawModuleTitle(titleRect,
                OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Work.Cannot", "Cannot"),
                OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Work.CannotTip",
                    "WorkTypes this pawn is incapable of performing."));
            float listTop = titleRect.yMax + UiSpacing.Pad;
            Rect list = new Rect(rect.x, listTop, rect.width,
                Mathf.Max(0f, rect.yMax - listTop));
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
    /// Pure layout rule for an add-worktype row (R19 S2, R24 S14): the worktype +
    /// skill text uses the whole text area left of the passion icon so it is never
    /// elided while there is space, and the icon sits right next to the measured
    /// text, clamped to the row edge when the label is too long.
    /// </summary>
    public static class AddTypeRowLayout
    {
        public const float MinWindowWidth = 460f;
        public const float MaxWindowWidth = 900f;
        public const float ScreenMargin = 16f;
        public const float EllipsisPadding = UiSpacing.EllipsisPadding;

        /// <summary>
        /// Window width for the add-worktype popup (R22 S11): grow with the widest
        /// measured row label plus its chrome so labels are never clipped by a narrow
        /// fixed popup, and keep a generous minimum so the list uses the available area.
        /// </summary>
        public static float WindowWidth(float maxLabelWidth, float chromeWidth)
        {
            return WindowWidth(maxLabelWidth, chromeWidth, MinWindowWidth, MaxWindowWidth);
        }

        public static float WindowWidth(float maxLabelWidth, float chromeWidth, float minWidth, float maxWidth)
        {
            if (minWidth < 0f)
            {
                minWidth = 0f;
            }
            if (maxWidth < minWidth)
            {
                maxWidth = minWidth;
            }
            float label = maxLabelWidth > 0f ? maxLabelWidth : 0f;
            float chrome = chromeWidth > 0f ? chromeWidth : 0f;
            float width = label + chrome;
            if (width < minWidth)
            {
                width = minWidth;
            }
            if (width > maxWidth)
            {
                width = maxWidth;
            }
            return width;
        }

        /// <summary>
        /// Largest popup width that fits the screen (R24 S14): the old 760 px cap is
        /// raised and the width is additionally limited to the available screen width
        /// so long localized rows fit instead of eliding while the screen has room.
        /// A non-positive screen width (no UI yet) falls back to the fixed cap.
        /// </summary>
        public static float MaxWindowWidthForScreen(float screenWidth)
        {
            if (screenWidth <= 0f)
            {
                return MaxWindowWidth;
            }
            float available = screenWidth - ScreenMargin * 2f;
            if (available < MinWindowWidth)
            {
                return MinWindowWidth;
            }
            return available < MaxWindowWidth ? available : MaxWindowWidth;
        }

        /// <summary>
        /// Width of one measured row's real content (R24 S14): the label kept whole
        /// (with the RimWorld ellipsis slack) followed by the gap and the passion icon.
        /// </summary>
        public static float ContentWidth(float maxLabelWidth, float iconSize, float gap)
        {
            float label = maxLabelWidth > 0f ? maxLabelWidth : 0f;
            float icon = iconSize > 0f ? iconSize : 0f;
            float spacing = gap > 0f ? gap : 0f;
            return label + UiSpacing.EllipsisSlack + EllipsisPadding + icon + spacing;
        }

        /// <summary>
        /// Width of the label rect: the whole text area left of the icon, so the
        /// label is only elided when it truly runs out of space (R24 S14).
        /// </summary>
        public static float TextWidth(float availableWidth, float measuredTextWidth, float iconSize, float gap)
        {
            // Plain float math (no UnityEngine helpers) so the rule stays testable
            // without the RimWorld/Unity runtime, matching UiDragCardLayout.
            if (measuredTextWidth < 0f)
            {
                return 0f;
            }
            float icon = iconSize > 0f ? iconSize : 0f;
            float spacing = gap > 0f ? gap : 0f;
            float maxText = availableWidth - icon - spacing;
            return maxText > 0f ? maxText : 0f;
        }

        /// <summary>X of the passion icon: right after the visible label, clamped to the row.</summary>
        public static float IconX(float textX, float availableWidth, float measuredTextWidth, float iconSize, float gap)
        {
            float icon = iconSize > 0f ? iconSize : 0f;
            float spacing = gap > 0f ? gap : 0f;
            float maxText = availableWidth - icon - spacing;
            if (maxText < 0f)
            {
                maxText = 0f;
            }
            float label = measuredTextWidth > 0f ? measuredTextWidth : 0f;
            if (label > maxText)
            {
                label = maxText;
            }
            return textX + label + spacing;
        }
    }

    /// <summary>
    /// Work Panel add-worktype dropdown (R17 S2, R19 S2, R22 S11): a popup with
    /// the shared gray panel background below the normal window title bar (so the
    /// vanilla close X is never covered by the fill). Its width is measured from
    /// the widest row label so labels fit comfortably, with a generous minimum.
    /// Rows keep only zebra over the panel background plus a hover border (no
    /// extra per-row fill), with the passion icon placed right next to the
    /// worktype + skill level text and the full WorkType tooltip.
    /// </summary>
    internal sealed class WorkPanelAddTypeWindow : Window
    {
        private const float RowHeight = UiSpacing.RowHeight;
        private const float HeaderHeight = UiSpacing.RowHeight;
        private const int MaxVisibleRows = 12;
        private const float RowInset = UiSpacing.Small;

        private readonly string title;
        private readonly List<WorkTypeDef> types;
        private readonly Func<WorkTypeDef, string> label;
        private readonly Func<WorkTypeDef, Passion> passion;
        private readonly Func<WorkTypeDef, string> tooltip;
        private readonly Action<WorkTypeDef> onSelect;
        private Vector2 scroll;
        private string search = "";
        private bool initialSizeComputed;
        private Vector2 computedInitialSize;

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
                if (!initialSizeComputed)
                {
                    initialSizeComputed = true;
                    computedInitialSize = ComputeInitialSize();
                }
                return computedInitialSize;
            }
        }

        private Vector2 ComputeInitialSize()
        {
            // R24 S14: measure the real row content (label + passion icon) in the same
            // font the rows draw in, and open the popup wide enough to keep labels
            // whole instead of truncating them with "..." while space is wasted.
            GameFont previousFont = Text.Font;
            bool previousWrap = Text.WordWrap;
            Text.Font = GameFont.Small;
            Text.WordWrap = false;
            float maxLabelWidth = 0f;
            try
            {
                for (int i = 0; i < types.Count; i++)
                {
                    string text = label != null ? label(types[i]) : "";
                    if (string.IsNullOrEmpty(text))
                    {
                        continue;
                    }
                    float labelWidth = Text.CalcSize(text).x;
                    if (labelWidth > maxLabelWidth)
                    {
                        maxLabelWidth = labelWidth;
                    }
                }
            }
            finally
            {
                Text.Font = previousFont;
                Text.WordWrap = previousWrap;
            }

            // Content row: label kept whole (measured text + ellipsis slack) plus the
            // gap and the passion icon. Chrome: window margins, row insets and the
            // scrollbar gutter plus a little slack so a vertical bar never clips a row.
            float rowWidth = AddTypeRowLayout.ContentWidth(maxLabelWidth,
                UiSpacing.IconSmall, UiSpacing.Pad);
            float chrome = StandardMargin * 2f + RowInset * 2f + WorkGridScrollView.Thickness
                + UiSpacing.Pad + UiSpacing.Small;
            float width = AddTypeRowLayout.WindowWidth(rowWidth, chrome, AddTypeRowLayout.MinWindowWidth,
                AddTypeRowLayout.MaxWindowWidthForScreen(Verse.UI.screenWidth));
            // R24 S14/S18: the visible rows fill the list exactly, so a short list gets
            // no vertical bar (and no wasted 20 px gutter) that would clip the labels.
            float contentHeight = HeaderHeight + UiSpacing.Pad + UiSpacing.ControlHeight
                + UiSpacing.Pad + VisibleRows * RowHeight;
            return new Vector2(width, contentHeight + StandardMargin * 2f);
        }

        public override void DoWindowContents(Rect inRect)
        {
            // R22 S11: keep the title bar on the normal window background so the
            // vanilla close X is never covered; the gray panel fill starts below it.
            Rect header = new Rect(0f, 0f, Mathf.Max(0f, inRect.width - UiSpacing.CloseButtonSize - UiSpacing.Small), HeaderHeight);
            Rect body = new Rect(inRect.x, inRect.y + HeaderHeight, inRect.width,
                Mathf.Max(0f, inRect.height - HeaderHeight));
            Widgets.DrawBoxSolid(body, UiColors.PanelBody);
            GameFont previousFont = Text.Font;
            try
            {
                Text.Font = GameFont.Medium;
                WorkPanel.DrawRowText(header, title);
                if (Mouse.IsOver(header))
                {
                    TooltipHandler.TipRegion(header, title);
                }
                Text.Font = GameFont.Small;
                Rect searchRect = new Rect(body.x + RowInset, body.y + UiSpacing.Pad,
                    Mathf.Max(0f, body.width - RowInset * 2f), UiSpacing.ControlHeight);
                search = UiSearchField.Draw(searchRect, search ?? "",
                    OrderedWork.Localization.OrderedWorkText.T("OrderedWork.WorkTypes.SearchTip", "Search WorkTypes."));
                Rect listRect = new Rect(body.x, searchRect.yMax + UiSpacing.Pad, body.width,
                    Mathf.Max(0f, body.yMax - searchRect.yMax - UiSpacing.Pad));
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
                        bool previousWrap = Text.WordWrap;
                        Text.WordWrap = false;
                        try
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
                                float measuredWidth = Text.CalcSize(text).x;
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
                        }
                        finally
                        {
                            Text.WordWrap = previousWrap;
                        }
                    });
            }
            finally
            {
                Text.Font = previousFont;
            }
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