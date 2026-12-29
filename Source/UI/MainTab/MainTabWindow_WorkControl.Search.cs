using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using AbysmalOrderedWork.Config;
using AbysmalOrderedWork.Services;
using AbysmalOrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI
{
    public partial class MainTabWindow_WorkControl : MainTabWindow
    {
        private void DrawSearchRow(float searchY)
        {
            float x = UiSpacing.Pad;
            Widgets.Label(new Rect(x, searchY, 40f, SearchHeight), AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.WorkControl.Pawn", "Pawn"));
            x += 42f;
            Rect searchField = new Rect(x, searchY, 168f, SearchHeight - UiSpacing.Micro);
            if (Event.current.type == EventType.MouseDown && !searchField.Contains(Event.current.mousePosition))
            {
                GUI.FocusControl(null);
            }
            searchText = Widgets.TextField(searchField, searchText ?? "");
            x += 174f;

            Rect workButton = new Rect(x, searchY, 190f, SearchHeight - UiSpacing.Micro);
            x += 194f;
            string workLabel = !WorkFilterActive
                ? AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.Any", "Any")
                : (workFilter != null ? WorkTypePaletteView.DisplayName(workFilter) : workFilterText);
            if (Widgets.ButtonText(workButton, workLabel))
            {
                Find.WindowStack.Add(new WorkTypeComboWindow(this));
            }
            if (Mouse.IsOver(workButton))
            {
                TooltipHandler.TipRegion(workButton, AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.WorkControl.FilterWorkTypes", "Filter WorkTypes"));
            }

            Rect notRect = new Rect(x, searchY, 64f, SearchHeight - UiSpacing.Micro);
            if (UiButtonBar.Button(notRect, AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.WorkControl.Invert", "Invert"), WorkFilterActive, null,
                invertWorkFilter ? UiColors.ConfirmDanger : (Color?)null))
            {
                invertWorkFilter = !invertWorkFilter;
            }
            if (Mouse.IsOver(notRect))
            {
                TooltipHandler.TipRegion(notRect, AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.WorkControl.InvertTip", "Invert the Work filter where it applies"));
            }
            x += 68f;

            Rect scopeRect = new Rect(x, searchY, 118f, SearchHeight - UiSpacing.Micro);
            if (UiButtonBar.Button(scopeRect, AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.WorkControl.FilterPrefix", "Filter: ") + WorkFilterScopeLabel, WorkFilterActive,
                AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.WorkControl.FilterScopeTip", "Where the Work filter applies: pawn rows, palette, or both")))
            {
                workFilterScope = NextScope(workFilterScope);
            }
            x += 122f;

            Rect clearRect = new Rect(x, searchY, 56f, SearchHeight - UiSpacing.Micro);
            bool canClear = !string.IsNullOrWhiteSpace(searchText)
                || WorkFilterActive
                || invertWorkFilter
                || workFilterScope != WorkFilterScope.Line;
            if (UiButtonBar.Button(clearRect, AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.Clear", "Clear"), canClear, AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.WorkControl.ClearTip", "Clear the Pawn and Work filters")))
            {
                searchText = "";
                workFilterText = "";
                workFilter = null;
                invertWorkFilter = false;
                workFilterScope = WorkFilterScope.Line;
            }

            x += 60f;
            Rect sortRect = new Rect(x, searchY, 56f, SearchHeight - UiSpacing.Micro);
            string sortLabel = sortDescending ? "↑" : "↓";
            if (UiButtonBar.Button(sortRect, sortLabel, true, AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.WorkControl.SortTip", sortDescending ? "Sort descending (click for ascending)" : "Sort ascending (click for descending)"),
                sortDescending ? UiColors.AvailableHighlight : (Color?)null))
            {
                sortDescending = !sortDescending;
            }
        }

        private static WorkFilterScope NextScope(WorkFilterScope scope)
        {
            switch (scope)
            {
                case WorkFilterScope.Line:
                    return WorkFilterScope.Palette;
                case WorkFilterScope.Palette:
                    return WorkFilterScope.Both;
                default:
                    return WorkFilterScope.Line;
            }
        }

        private bool IsCurrentWorkFilter(WorkTypeDef workType)
        {
            if (workType == null)
            {
                return false;
            }
            if (workFilter != null)
            {
                return ReferenceEquals(workFilter, workType)
                    || string.Equals(workFilter.defName, workType.defName, StringComparison.Ordinal);
            }
            return !string.IsNullOrEmpty(workFilterText)
                && string.Equals(workFilterText, workType.defName, StringComparison.Ordinal);
        }

        private bool IsCurrentWorkFilterId(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return false;
            }
            if (workFilter != null)
            {
                return string.Equals(workFilter.defName, id, StringComparison.Ordinal);
            }
            return string.Equals(workFilterText, id, StringComparison.Ordinal);
        }

        private bool MatchesPaletteFilter(WorkTypeDef workType)
        {
            if (!ScopeFiltersPalette)
            {
                return true;
            }
            bool match = IsCurrentWorkFilter(workType);
            return invertWorkFilter ? !match : match;
        }

        private bool MatchesLineWorkFilter(Pawn pawn)
        {
            if (!ScopeFiltersLine)
            {
                return true;
            }

            bool active = false;
            foreach (string id in WorkOrderService.GetOrder(pawn))
            {
                if (IsCurrentWorkFilterId(id))
                {
                    active = true;
                    break;
                }
            }
            return invertWorkFilter ? !active : active;
        }

        /// <summary>
        /// WorkType picker (round 37 S44): shared picker standard with a draggable,
        /// non-resizable content-capped window (up to 10 rows with scroll), search
        /// by name or giver, no default selection, zebra/hover rows and keyboard
        /// Up/Down/Enter. Clicking a row applies the filter immediately.
        /// </summary>
        private sealed class WorkTypeComboWindow : Window
        {
            private readonly MainTabWindow_WorkControl owner;
            private readonly object scrollOwner = new object();
            private Vector2 scroll;
            private string searchText = "";
            private int selectedIndex = -1;
            private static readonly Dictionary<WorkTypeDef, string> tooltipCache = new Dictionary<WorkTypeDef, string>();
            private bool initialSizeComputed;
            private Vector2 computedInitialSize;

            public WorkTypeComboWindow(MainTabWindow_WorkControl owner)
            {
                this.owner = owner;
                doCloseX = true;
                doCloseButton = false;
                closeOnClickedOutside = true;
                absorbInputAroundWindow = true;
                resizeable = false;
                draggable = true;
                closeOnCancel = true;
                doWindowBackground = true;
                drawShadow = true;
            }

            public override Vector2 InitialSize
            {
                get
                {
                    if (!initialSizeComputed)
                    {
                        initialSizeComputed = true;
                        List<WorkTypeDef> workTypes = WorkOrderService.GetAvailableWorkTypes();
                        float maxLabel = UiPresetDialog.MeasureMaxLabelWidth(
                            workTypes.Select(WorkTypePaletteView.DisplayName));
                        maxLabel = Math.Max(maxLabel, UiPresetDialog.MeasureTextWidth(
                            AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T(
                                "AbysmalOrderedWork.WorkControl.Any", "Any")));
                        PresetDialogSize size = PresetDialogMetrics.PickerWindowSize(
                            workTypes.Count + 1,
                            PresetDialogMetrics.PickerRowWidth(maxLabel, null), true, 0f,
                            StandardMargin, Verse.UI.screenWidth, Verse.UI.screenHeight);
                        computedInitialSize = new Vector2(size.Width, size.Height);
                    }
                    return computedInitialSize;
                }
            }

            public override void DoWindowContents(Rect inRect)
            {
                Text.Font = GameFont.Small;
                UiPresetDialog.DrawFrame(inRect,
                    AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.WorkControl.FilterWork", "Filter Work"), null,
                    out Rect content);
                UiRows rows = new UiRows(content, UiSpacing.ControlHeight,
                    PresetDialogMetrics.Gap);
                Rect searchRow = rows.Next();
                string previousSearch = searchText;
                searchText = UiSearchField.Draw(searchRow, searchText,
                    AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.WorkControl.FilterSearchTip",
                        "Search by name or giver"));
                if (!string.Equals(previousSearch, searchText, StringComparison.Ordinal))
                {
                    selectedIndex = -1;
                    scroll = Vector2.zero;
                }

                string term = (searchText ?? "").Trim();
                List<WorkTypeDef> matches = WorkOrderService.GetAvailableWorkTypes()
                    .Where(w => w != null && !owner.IsCurrentWorkFilter(w))
                    .Where(w => string.IsNullOrEmpty(term)
                        || WorkTypePaletteView.DisplayName(w).IndexOf(term,
                            StringComparison.OrdinalIgnoreCase) >= 0
                        || (w.workGiversByPriority != null
                            && w.workGiversByPriority.Any(g => g != null
                                && (g.defName ?? "").IndexOf(term,
                                    StringComparison.OrdinalIgnoreCase) >= 0)))
                    .ToList();
                bool showAny = owner.WorkFilterActive;
                int rowCount = matches.Count + (showAny ? 1 : 0);
                UiPresetDialog.HandleListKeys(rowCount, ref selectedIndex);
                if (UiPresetDialog.TryConsumeConfirm())
                {
                    PickRow(selectedIndex, showAny, matches);
                    return;
                }

                Rect listRect = rows.Remaining;
                if (rowCount == 0)
                {
                    UiPresetDialog.DrawEmptyState(listRect,
                        AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T(
                            "AbysmalOrderedWork.Common.NoMatches", "No matches"));
                    return;
                }
                UiScrollPane.Draw(listRect, ref scroll,
                    Mathf.Max(listRect.height,
                        PresetDialogMetrics.ListContentHeight(rowCount)),
                    scrollOwner, delegate(Rect view)
                    {
                        int offset = 0;
                        if (showAny)
                        {
                            Rect anyRow = RowRect(view, 0);
                            PresetRowHit hit = UiPresetDialog.DrawPickerRow(anyRow, 0,
                                AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T(
                                    "AbysmalOrderedWork.WorkControl.Any", "Any"),
                                null, selectedIndex == 0,
                                AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T(
                                    "AbysmalOrderedWork.WorkControl.AnyTip",
                                    "Clear the Work filter."),
                                null, null);
                            if (hit.Kind == PresetRowHitKind.Select
                                || hit.Kind == PresetRowHitKind.Activate)
                            {
                                Apply(null);
                                return;
                            }
                            offset = 1;
                        }
                        for (int i = 0; i < matches.Count; i++)
                        {
                            WorkTypeDef workType = matches[i];
                            int index = i + offset;
                            Rect row = RowRect(view, index);
                            PresetRowHit hit = UiPresetDialog.DrawPickerRow(row, index,
                                WorkTypePaletteView.DisplayName(workType), null,
                                selectedIndex == index, GetFilterTooltip(workType),
                                null, null);
                            if (hit.Kind == PresetRowHitKind.Select
                                || hit.Kind == PresetRowHitKind.Activate)
                            {
                                Apply(workType);
                                return;
                            }
                        }
                    });
            }

            private static Rect RowRect(Rect view, int index)
            {
                return new Rect(0f,
                    index * (PresetDialogMetrics.RowHeight + PresetDialogMetrics.RowGap),
                    view.width, PresetDialogMetrics.RowHeight);
            }

            private void PickRow(int index, bool showAny, List<WorkTypeDef> matches)
            {
                if (index < 0)
                {
                    return;
                }
                if (showAny && index == 0)
                {
                    Apply(null);
                    return;
                }
                int matchIndex = index - (showAny ? 1 : 0);
                if (matchIndex >= 0 && matchIndex < matches.Count)
                {
                    Apply(matches[matchIndex]);
                }
            }

            private void Apply(WorkTypeDef? workType)
            {
                owner.workFilterText = workType != null ? workType.defName : "";
                owner.workFilter = workType;
                Close(true);
            }

            private static string GetFilterTooltip(WorkTypeDef workType)
            {
                if (workType == null)
                {
                    return "";
                }
                if (tooltipCache.TryGetValue(workType, out string? cached))
                {
                    return cached ?? "";
                }
                StringBuilder builder = new StringBuilder();
                builder.Append(WorkTypePaletteView.DisplayName(workType));
                if (!string.IsNullOrEmpty(workType.description))
                {
                    builder.AppendLine().AppendLine(workType.description);
                }
                List<WorkGiverDef> givers = DefDatabase<WorkGiverDef>.AllDefsListForReading
                    .Where(g => g != null && g.workType == workType)
                    .OrderByDescending(g => g.priorityInType)
                    .ToList();
                builder.AppendLine(AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Palette.WorkGivers", "Work givers:"));
                if (givers.Count == 0)
                {
                    builder.AppendLine(AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Palette.NoneShort", "- none"));
                }
                else
                {
                    foreach (WorkGiverDef giver in givers)
                    {
                        builder.AppendLine("- " + giver.defName);
                    }
                }
                string result = builder.ToString();
                tooltipCache[workType] = result;
                return result;
            }

        }

        private bool IsSearchMatch(Pawn pawn)
        {
            string? term = searchText?.Trim();
            if (string.IsNullOrEmpty(term))
            {
                return true;
            }
            return SearchBlob(pawn).IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string SearchBlob(Pawn pawn)
        {
            string blob = pawn.LabelShort + "\n" + pawn.Label;
            if (pawn.Name != null)
            {
                blob += "\n" + pawn.Name.ToStringFull + "\n" + pawn.Name.ToStringShort;
            }
            blob += "\n" + (string)pawn.NameFullColored;
            if (pawn.story != null)
            {
                blob += "\n" + pawn.story.Title;
            }

            if (pawn.Name is NameTriple triple)
            {
                blob += "\n" + triple.First + "\n" + triple.Nick + "\n" + triple.Last;
            }
            else if (pawn.Name is NameSingle singleName)
            {
                blob += "\n" + singleName.Name;
            }
            return blob;
        }

    }
}