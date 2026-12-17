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
    {        private void DrawGiversColumn(Rect rect)
        {
            Widgets.DrawBoxSolid(rect, UiColors.PanelBody);
            float innerWidth = Mathf.Max(0f, rect.width - UiSpacing.RowPadding * 2f);
            if (!giversExpanded)
            {
                DrawStats(new Rect(rect.x + UiSpacing.RowPadding, rect.y + UiSpacing.RowPadding, innerWidth,
                    Mathf.Max(0f, rect.height - UiSpacing.RowPadding * 2f)),
                    ref specializedStatsScroll);
                return;
            }
            WorkTypeDef? workType = SelectedWorkType();
            Rect header = new Rect(rect.x + UiSpacing.RowPadding, rect.y + UiSpacing.RowPadding, innerWidth, 24f);
            string title = workType != null
                ? OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Work.Givers", "Givers") + " · " + workType.labelShort
                : OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Work.Givers", "Givers");
            Rect titleRect = new Rect(header.x, header.y, Mathf.Max(0f, header.width - 218f), 22f);
            Widgets.LabelEllipses(titleRect, title);
            if (Mouse.IsOver(titleRect)) TooltipHandler.TipRegion(titleRect, title);
            List<string>? draft = CurrentGiverDraft();
            List<string>? baseline = CurrentGiverBaseline();
            bool changed = draft != null && baseline != null && !SameOrder(draft, baseline);
            if (UiButtonBar.Button(new Rect(header.xMax - 212f, header.y, 70f, 22f), OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Common.Reset", "Reset"), changed && workType != null,
                OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Givers.ResetTip", "Reset this WorkType's giver order to the saved global JSON order.")))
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
            string resetAllLabel = resetAllArmed ? OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Common.ConfirmReset", "Confirm reset") : OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Common.ResetAll", "Reset all");
            Color? resetTint = resetAllArmed ? new Color(0.86f, 0.30f, 0.26f, 1f) : (Color?)null;
            if (UiButtonBar.Button(new Rect(header.xMax - 138f, header.y, 132f, 22f), resetAllLabel,
                hasOverrides || resetAllArmed,
                resetAllArmed ? OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Givers.ConfirmResetTip", "Click again within 5 seconds to reset every WorkGiver override.")
                    : OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Givers.ResetAllTip", "Reset every WorkGiver override for this pawn. Requires confirmation."),
                resetTint))
            {
                if (resetAllArmed)
                {
                    WorkGiverOrderService.ResetAll(pawn);
                    giverDrafts.Clear();
                    giverBaselines.Clear();
                    resetAllArmed = false;
                    LoadSelectedGivers();
                }
                else
                {
                    resetAllArmed = true;
                    resetAllArmedUntil = Time.realtimeSinceStartup + UiSpacing.Pad;
                }
            }

            Rect body = new Rect(rect.x + UiSpacing.RowPadding, header.yMax + UiSpacing.Pad, innerWidth,
                Mathf.Max(0f, rect.yMax - UiSpacing.RowPadding - (header.yMax + UiSpacing.Pad)));
            if (workType == null || draft == null)
            {
                Widgets.Label(body, OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Work.SelectType", "Select a WorkType."));
                return;
            }

            float statsHeight = Mathf.Clamp(body.height * 0.30f, 96f, 180f);
            Rect listRect = new Rect(body.x, body.y, body.width, Mathf.Max(0f, body.height - statsHeight - Gap));
            Rect statsRect = new Rect(body.x, listRect.yMax + Gap, body.width, statsHeight);
            Widgets.DrawBoxSolid(new Rect(body.x, listRect.yMax + UiSpacing.Pad, body.width, UiSpacing.Micro), UiColors.SectionSeparator);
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
                    if (hovered) TooltipHandler.TipRegion(row, GiverTooltip(giverName));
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
            Widgets.Label(new Rect(row.x + UiSpacing.Pad, row.y + UiSpacing.Pad, 22f, UiSpacing.XLarge), (index + 1).ToString());
            Widgets.LabelEllipses(new Rect(row.x + 26f, row.y + UiSpacing.Pad, Mathf.Max(50f, row.width - 104f), UiSpacing.XLarge), giverName);
            if (GiverChanged(giverName, index))
            {
                Widgets.Label(new Rect(row.xMax - 82f, row.y + UiSpacing.Pad, 58f, UiSpacing.XLarge), OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Common.Changed", "Changed"));
            }
            Widgets.Label(new Rect(row.xMax - 20f, row.y + UiSpacing.Pad, UiSpacing.XLarge, UiSpacing.XLarge), "≡");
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
                builder.AppendLine(OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Givers.Verb", "Verb: ") + def.verb);
            }
            if (def.emergency)
            {
                builder.AppendLine(OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Givers.Emergency", "Emergency giver"));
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

        private void LoadSelectedGivers()
        {
            WorkTypeDef? workType = SelectedWorkType();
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

        private List<string>? CurrentGiverDraft()
        {
            WorkTypeDef? workType = SelectedWorkType();
            if (workType == null)
            {
                return null;
            }
            List<string>? draft;
            return giverDrafts.TryGetValue(workType.defName, out draft) ? draft : null;
        }

        private List<string>? CurrentGiverBaseline()
        {
            WorkTypeDef? workType = SelectedWorkType();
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
            WorkTypeDef? workType = SelectedWorkType();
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
