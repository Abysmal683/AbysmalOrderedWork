using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using AbysmalOrderedWork.Config;
using AbysmalOrderedWork.Data;
using AbysmalOrderedWork.Services;
using AbysmalOrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI
{
    public sealed partial class WorkPanel
    {        private void DrawGiversColumn(Rect rect)
        {
            UiPanel.Draw(rect, UiColors.PanelBody, delegate(Rect content)
            {
                DrawGiversContent(content);
            });
        }

        private void DrawGiversContent(Rect content)
        {
            if (!giversExpanded)
            {
                DrawStats(content, ref specializedStatsScroll);
                return;
            }
            // R19 S1: the giver list follows the same target as the stats
            // (selection, else the hovered work) so hovering a work while nothing
            // is selected shows and updates its giver rows.
            WorkTypeDef? workType = MetadataWorkType();
            Rect header = new Rect(content.x, content.y, content.width, WorkPanelMetrics.ModuleHeaderHeight);
            string title = workType != null
                ? AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Work.Givers", "Givers") + " · " + workType.labelShort
                : AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Work.Givers", "Givers");
            string titleTip = AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Work.GiversTitleTip",
                "WorkGiver order for the selected or hovered WorkType. Drag rows to reorder.");
            const float resetWidth = 72f;
            const float resetAllWidth = 132f;
            Rect resetAllButton = new Rect(header.xMax - resetAllWidth, header.y, resetAllWidth,
                WorkPanelMetrics.ModuleHeaderHeight);
            Rect resetButton = new Rect(resetAllButton.x - UiSpacing.Pad - resetWidth, header.y, resetWidth,
                WorkPanelMetrics.ModuleHeaderHeight);
            Rect titleRect = new Rect(header.x, header.y,
                Mathf.Max(0f, resetButton.x - header.x - UiSpacing.Small), header.height);
            DrawModuleTitle(titleRect, title, titleTip);
            List<string>? draft = CurrentGiverDraft();
            List<string>? baseline = CurrentGiverBaseline();
            bool changed = draft != null && baseline != null && !SameOrder(draft, baseline);
            if (UiButtonBar.Button(resetButton, AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.Reset", "Reset"), changed && workType != null,
                AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Givers.ResetTip", "Reset this WorkType's giver order to the saved global JSON order.")))
            {
                if (workType != null)
                {
                    giverDrafts[workType.defName] = new List<string>(baseline ?? new List<string>());
                    CommitGivers();
                }
            }
            if (resetAllArmed && Time.realtimeSinceStartup >= resetAllArmedUntil)
            {
                resetAllArmed = false;
            }
            bool hasOverrides = giverDrafts.Any(pair =>
                giverBaselines.TryGetValue(pair.Key, out List<string>? baseline)
                && !SameOrder(pair.Value, baseline));
            string resetAllLabel = resetAllArmed ? AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.ConfirmReset", "Confirm reset") : AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.ResetAll", "Reset all");
            Color? resetTint = resetAllArmed ? new Color(0.86f, 0.30f, 0.26f, 1f) : (Color?)null;
            if (UiButtonBar.Button(resetAllButton, resetAllLabel,
                hasOverrides || resetAllArmed,
                resetAllArmed ? AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Givers.ConfirmResetTip", "Click again within 5 seconds to reset every WorkGiver override.")
                    : AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Givers.ResetAllTip", "Reset every WorkGiver override for this pawn. Requires confirmation."),
                resetTint))
            {
                if (resetAllArmed)
                {
                    WorkGiverOrderService.ResetAll(pawn);
                    giverDrafts.Clear();
                    giverBaselines.Clear();
                    resetAllArmed = false;
                    // Reload every assigned work so a hovered (unselected) work
                    // still has its giver draft after the reset.
                    LoadAllGiverDrafts();
                }
                else
                {
                    resetAllArmed = true;
                    resetAllArmedUntil = Time.realtimeSinceStartup + UiSpacing.Pad;
                }
            }

            Rect body = new Rect(content.x, header.yMax + WorkPanelMetrics.ModuleHeaderGap, content.width,
                Mathf.Max(0f, content.yMax - header.yMax - WorkPanelMetrics.ModuleHeaderGap));
            float statsHeight = WorkPanelMetrics.ExpandedStatsHeight(body.height);
            float listHeight = WorkPanelMetrics.ExpandedListHeight(body.height);
            Rect listRect = new Rect(body.x, body.y, body.width, listHeight);
            Rect statsRect = new Rect(body.x, listRect.yMax + WorkPanelMetrics.ModuleGap, body.width, statsHeight);
            Widgets.DrawBoxSolid(new Rect(body.x, listRect.yMax + UiSpacing.Pad, body.width, UiSpacing.Micro), UiColors.SectionSeparator);
            if (workType == null || draft == null)
            {
                // R18 S2/R19 S1: the stats panel still renders while the giver list
                // is expanded and nothing is selected/hovered, so it follows hover.
                DrawRowText(new Rect(listRect.x + RowInset, listRect.y,
                    Mathf.Max(0f, listRect.width - RowInset * 2f), UiSpacing.CompactRowHeight),
                    AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Work.SelectType", "Select a WorkType."));
                DrawStats(statsRect, ref specializedStatsScroll);
                return;
            }

            giverList.Draw(
                listRect,
                draft.Count,
                delegate(int index, Rect row)
                {
                    if (index < 0 || index >= draft.Count)
                    {
                        return;
                    }
                    string giverName = draft[index];
                    bool hovered = Mouse.IsOver(row);
                    UiZebra.Draw(row, index);
                    DrawGiverRowSurface(row, index, giverName, false, hovered);
                    if (hovered)
                    {
                        // R18 S2: hovering a giver row keeps the stats on the
                        // selected WorkType while the pointer is off the work rows.
                        state.HoverSelectedGiver();
                        TooltipHandler.TipRegion(row, GiverTooltip(giverName));
                    }
                },
                null,
                null,
                MoveGiver,
                CommitGivers,
                GiverRowLabel,
                DrawGiverRowPreview);
            DrawStats(statsRect, ref specializedStatsScroll);
        }

        private void DrawGiverRowSurface(Rect row, int index, string giverName, bool preview, bool hovered)
        {
            if (preview)
            {
                Widgets.DrawBoxSolid(row, UiColors.Card);
            }
            if (hovered && !preview)
            {
                // S3: giver rows are hover-only; they never carry a selected state.
                UiBorder.Draw(row, UiBorderStyle.Standard, false, true);
            }
            // R18 S3: same padded, vertically centered row layout as the work rows.
            Rect handle = RowHandleRect(row);
            Rect changed = RowSlice(row, handle.x - UiSpacing.Pad - RowActionWidth, RowActionWidth);
            Rect indexRect = RowSlice(row, row.x + RowInset, RowIndexWidth);
            float nameX = indexRect.xMax + UiSpacing.Pad;
            Rect nameRect = RowSlice(row, nameX, Mathf.Max(0f, changed.x - UiSpacing.Small - nameX));
            DrawRowText(indexRect, (index + 1).ToString());
            DrawRowText(nameRect, giverName);
            if (GiverChanged(giverName, index))
            {
                DrawRowText(changed, AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.Changed", "Changed"));
            }
            DrawCellText(handle, "≡", TextAnchor.MiddleCenter);
        }

        private string GiverRowLabel(int index)
        {
            List<string>? draft = CurrentGiverDraft();
            if (draft == null || index < 0 || index >= draft.Count)
            {
                return "";
            }
            return (index + 1) + ". " + draft[index];
        }

        private void DrawGiverRowPreview(Rect card, int index)
        {
            List<string>? draft = CurrentGiverDraft();
            if (draft == null || index < 0 || index >= draft.Count)
            {
                return;
            }
            DrawGiverRowSurface(card, index, draft[index], true, false);
        }

        private string GiverTooltip(string giverDefName)
        {
            string? cached;
            if (giverTooltipCache.TryGetValue(giverDefName, out cached))
            {
                return cached;
            }
            WorkGiverDef def = DefDatabase<WorkGiverDef>.GetNamedSilentFail(giverDefName);
            if (def == null)
            {
                return giverDefName;
            }
            StringBuilder builder = new StringBuilder();
            builder.AppendLine(def.LabelCap);
            if (!string.IsNullOrEmpty(def.description))
            {
                builder.AppendLine(def.description);
            }
            if (!string.IsNullOrEmpty(def.verb))
            {
                builder.AppendLine(AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Givers.Verb", "Verb: ") + def.verb);
            }
            if (def.emergency)
            {
                builder.AppendLine(AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Givers.Emergency", "Emergency giver"));
            }
            string result = builder.ToString();
            giverTooltipCache[giverDefName] = result;
            return result;
        }

        private void MoveGiver(int from, int to)
        {
            List<string>? draft = CurrentGiverDraft();
            if (draft == null || from < 0 || from >= draft.Count || to < 0 || to >= draft.Count || from == to)
            {
                return;
            }
            string value = draft[from];
            draft.RemoveAt(from);
            draft.Insert(to, value);
        }

        /// <summary>
        /// R20 S4: load the giver draft for the displayed WorkType (selection,
        /// else hovered work) so expanding Givers works without a selection.
        /// </summary>
        private void LoadSelectedGivers()
        {
            WorkTypeDef? workType = MetadataWorkType() ?? SelectedWorkType();
            if (workType != null)
            {
                LoadGiversFor(workType);
            }
        }

        private void LoadAllGiverDrafts()
        {
            foreach (string workTypeName in workDraft)
            {
                WorkTypeDef workType = DefDatabase<WorkTypeDef>.GetNamedSilentFail(workTypeName);
                if (workType != null)
                {
                    LoadGiversFor(workType);
                }
            }
        }

        private void LoadGiversFor(WorkTypeDef workType)
        {
            List<string>? baseline = WorkGiverOrderService.GetGlobalOrder(pawn, workType);
            giverBaselines[workType.defName] = baseline;
            workTypeTooltipCache.Clear();
            if (!giverDrafts.ContainsKey(workType.defName))
            {
                List<string>? stored = WorkGiverOrderService.GetStoredOrder(pawn, workType);
                List<string> initial = stored != null ? MergeWithBaseline(stored, baseline) : new List<string>(baseline);
                giverDrafts[workType.defName] = initial;
            }
        }

        private List<string> MergeWithBaseline(List<string> stored, List<string> baseline)
        {
            List<string> result = new List<string>(stored ?? new List<string>());
            foreach (string name in baseline)
            {
                if (!result.Contains(name))
                {
                    result.Add(name);
                }
            }
            return result;
        }

        /// <summary>
        /// WorkType whose giver rows are on screen: the selection, else the hovered
        /// work (R19 S1). One owner for rendering, drag and commit so the rows a
        /// user sees are always the rows they edit.
        /// </summary>
        private List<string>? CurrentGiverDraft()
        {
            WorkTypeDef? workType = MetadataWorkType();
            if (workType == null)
            {
                return null;
            }
            List<string>? draft;
            return giverDrafts.TryGetValue(workType.defName, out draft) ? draft : null;
        }

        private List<string>? CurrentGiverBaseline()
        {
            WorkTypeDef? workType = MetadataWorkType();
            if (workType == null)
            {
                return null;
            }
            List<string>? baseline;
            return giverBaselines.TryGetValue(workType.defName, out baseline) ? baseline : null;
        }

        private bool WorkTypeGiversChanged(string defName)
        {
            List<string>? draft;
            List<string>? baseline;
            return giverDrafts.TryGetValue(defName, out draft)
                && giverBaselines.TryGetValue(defName, out baseline)
                && !SameOrder(draft, baseline);
        }

        private bool GiverChanged(string name, int index)
        {
            List<string>? baseline = CurrentGiverBaseline();
            if (baseline == null)
            {
                return false;
            }
            int baselineIndex = baseline.IndexOf(name);
            return baselineIndex != index;
        }

        private void CommitGivers()
        {
            InvalidateTooltips();
            WorkTypeDef? workType = MetadataWorkType();
            if (workType == null)
            {
                return;
            }
            List<string>? draft = CurrentGiverDraft();
            List<string>? baseline = CurrentGiverBaseline();
            if (draft == null || baseline == null)
            {
                return;
            }
            if (SameOrder(draft, baseline))
            {
                WorkGiverOrderService.ResetOrder(pawn, workType);
            }
            else
            {
                WorkGiverOrderService.SaveOrder(pawn, workType, draft);
            }
        }
    }
}
