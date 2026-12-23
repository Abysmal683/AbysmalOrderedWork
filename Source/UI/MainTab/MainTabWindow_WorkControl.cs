using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using OrderedWork.Config;
using OrderedWork.Core;
using OrderedWork.Services;
using RimWorld;
using OrderedWork.UI.Layout;
using UnityEngine;
using Verse;

namespace OrderedWork.UI
{
    /// <summary>
    /// Full-screen OrderedWork.Localization.OrderedWorkText.T("OrderedWork.WorkControl.Title", "Work Control") tab: colonist-bar pawn order, a 3-row WorkType palette,
    /// a Pawn/Work search row, and a fixed-name + shared-horizontal-scroll matrix with
    /// thin auto-hiding scrollbars outside the content.
    /// </summary>
    public partial class MainTabWindow_WorkControl : MainTabWindow
    {
        private const float TitleHeight = UiSpacing.RowHeight;
        private const float PaletteHeight = 84f;
        private const float SearchHeight = UiSpacing.ControlHeight;
        private const float HScrollHeight = WorkGridScrollView.Thickness;
        private const float HeaderHeight = UiSpacing.XLarge;
        private const float MinPanelHeight = 360f; // top UI + 4 pawn rows
        private const float DefaultPanelHeightFactor = 0.5f;
        private const float ZoneColumnToggleWidth = 104f;

        private Vector2 gridScroll;
        private Vector2 paletteScroll;
        // Frame until which palette tooltips stay suppressed after opening a right-click menu.
        private int paletteTooltipSuppressFrame = -1;
        private string searchText = "";
        private string workFilterText = "";
        private WorkTypeDef? workFilter;
        private bool invertWorkFilter;
        private bool sortDescending = true;
        private WorkFilterScope workFilterScope = WorkFilterScope.Line;

        /// <summary>Where the active Work filter applies: pawn rows, palette chips, or both.</summary>
        private enum WorkFilterScope
        {
            Line,
            Palette,
            Both
        }

        public override Vector2 RequestedTabSize
        {
            get
            {
                float max = Mathf.Max(MinPanelHeight, Verse.UI.screenHeight - 35f);
                float desired = OrderedWorkMod.Settings != null && OrderedWorkMod.Settings.workControlHeight > 0f
                    ? OrderedWorkMod.Settings.workControlHeight
                    : max * DefaultPanelHeightFactor;
                return new Vector2(Verse.UI.screenWidth, Mathf.Clamp(desired, MinPanelHeight, max));
            }
        }

        private bool resizingPanel;
        private float resizeStartMouseY;
        private float resizeStartHeight;

        private readonly WorkControlInteraction interaction = new WorkControlInteraction();
        private readonly FrameTimingAccumulator frameTiming = new FrameTimingAccumulator();
        private List<Pawn>? cachedFilteredColonists;
        private string? cachedFilterSignature;
        private int cachedFilterTick = -1;

        /// <summary>Quick zone column visibility (R30 S10): settings toggle, off by default, hidden while the zones system is off.</summary>
        private static bool ShowZoneColumn
        {
            get
            {
                return ZoneFeatureRules.ShowWorkControlZoneColumn(
                    OrderedWorkSettings.ZoneSystemEnabled,
                    OrderedWorkMod.Settings != null
                        && OrderedWorkMod.Settings.workControlZoneColumn);
            }
        }

        private static void AddElapsed(ref long phaseStart, ref double accumulator)
        {
            long now = System.Diagnostics.Stopwatch.GetTimestamp();
            accumulator += FrameTimingRules.ElapsedMilliseconds(phaseStart, now,
                System.Diagnostics.Stopwatch.Frequency);
            phaseStart = now;
        }

        public override void DoWindowContents(Rect inRect)
        {
            if (!OrderedWorkMod.IsLogEnabled(OrderedWorkLogCategory.WorkControl))
            {
                long ignoredPhaseStart = 0L;
                double ignoredTop = 0d;
                double ignoredPalette = 0d;
                double ignoredGrid = 0d;
                DrawContents(inRect, false, ref ignoredPhaseStart, ref ignoredTop,
                    ref ignoredPalette, ref ignoredGrid);
                return;
            }

            long frameStart = System.Diagnostics.Stopwatch.GetTimestamp();
            long phaseStart = frameStart;
            double topMs = 0d;
            double paletteMs = 0d;
            double gridMs = 0d;
            int tick = Find.TickManager != null ? Find.TickManager.TicksGame : 0;
            try
            {
                DrawContents(inRect, true, ref phaseStart, ref topMs,
                    ref paletteMs, ref gridMs);
            }
            finally
            {
                try
                {
                    long frameEnd = System.Diagnostics.Stopwatch.GetTimestamp();
                    string? summary = frameTiming.AddSample(
                        FrameTimingRules.ElapsedMilliseconds(frameStart, frameEnd,
                            System.Diagnostics.Stopwatch.Frequency),
                        topMs, paletteMs, gridMs, tick);
                    if (summary != null)
                    {
                        OrderedWorkMod.DebugLog(summary, OrderedWorkLogCategory.WorkControl);
                    }
                }
                catch (Exception)
                {
                    // Timing must never break frame drawing.
                }
            }
        }

        private void DrawContents(Rect inRect, bool timing, ref long phaseStart,
            ref double topMs, ref double paletteMs, ref double gridMs)
        {
            // MainTabWindow normally updates its own bottom-anchored rectangle each frame.
            // Our override must do it too, otherwise the resize grip changes only the setting.
            SetInitialSizeAndPosition();
            Widgets.DrawBoxSolid(inRect, UiColors.PanelBody);
            DrawPanelResizeHandle(inRect);
            interaction.PollReleasedDrags();

            if (Find.CurrentMap == null)
            {
                DrawCentered(inRect, OrderedWork.Localization.OrderedWorkText.T("OrderedWork.WorkControl.LoadColony", "Load a colony"));
                return;
            }

            List<Pawn> allColonists = ApplySort(GetColonistsInDisplayOrder());
            WorkOrderService.EnsureColonyInitialized();

            float leftWidth = Mathf.Clamp(inRect.width * UiSpacing.LeftColumnRatio, UiSpacing.LeftColumnMin, UiSpacing.LeftColumnMax);
            float titleY = UiSpacing.Pad;
            float paletteY = titleY + TitleHeight + UiSpacing.Gap;
            float searchY = paletteY + PaletteHeight;
            float hScrollY = searchY + SearchHeight  + UiSpacing.Gap;
            float headerY = hScrollY + HScrollHeight  + UiSpacing.Gap;
            float bodyTop = headerY + HeaderHeight  + UiSpacing.Gap;
            float bodyHeight = Mathf.Max(UiSpacing.MinBodyHeight, inRect.yMax - UiSpacing.Pad - bodyTop);
            Rect bodyRect = new Rect(UiSpacing.Pad, bodyTop, inRect.width - UiSpacing.Pad * UiSpacing.Micro, bodyHeight);
            bool showZoneColumn = ShowZoneColumn;
            float zoneColumnWidth = WorkControlZoneColumnMetrics.ColumnExtent(showZoneColumn);
            Widgets.DrawBoxSolid(
                new Rect(bodyRect.x + leftWidth - 1f, headerY, UiSpacing.Micro, bodyRect.yMax - headerY),
                new Color(0.32f, 0.36f, 0.40f, 1f));
            if (showZoneColumn)
            {
                Widgets.DrawBoxSolid(
                    new Rect(bodyRect.x + leftWidth + zoneColumnWidth - 1f, headerY, UiSpacing.Micro, bodyRect.yMax - headerY),
                    new Color(0.32f, 0.36f, 0.40f, 1f));
            }
            Rect paletteRect = new Rect(UiSpacing.Pad, paletteY, inRect.width - UiSpacing.Pad * UiSpacing.Micro, PaletteHeight);

            // Title + top controls.
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(UiSpacing.Pad, titleY, Mathf.Max(100f, inRect.width - 600f), TitleHeight), OrderedWork.Localization.OrderedWorkText.T("OrderedWork.WorkControl.Title", "Work Control"));
            Text.Font = GameFont.Small;

            Rect viewRect = new Rect(inRect.xMax - UiSpacing.Pad - UiSpacing.ControlWidthWide, titleY  + UiSpacing.Gap, UiSpacing.ControlWidthWide, UiSpacing.ControlHeight);
            Rect detailsRect = new Rect(viewRect.x - UiSpacing.Gap - 80f, titleY  + UiSpacing.Gap, 80f, UiSpacing.ControlHeight);
            Rect recommendRect = new Rect(detailsRect.x - UiSpacing.Gap - 98f, titleY  + UiSpacing.Gap, 98f, UiSpacing.ControlHeight);
            Rect clothesRect = new Rect(recommendRect.x - UiSpacing.Gap - 80f, titleY  + UiSpacing.Gap, 80f, UiSpacing.ControlHeight);
            DrawTopControls(clothesRect, recommendRect, detailsRect, viewRect);
            if (timing)
            {
                AddElapsed(ref phaseStart, ref topMs);
            }

            List<WorkTypeDef> available = WorkOrderService.GetAvailableWorkTypes();
            List<WorkTypeDef> paletteTypes = GetPaletteOrder(available)
                .Where(MatchesPaletteFilter)
                .ToList();
            bool autoHide = OrderedWorkMod.Settings == null || OrderedWorkMod.Settings.autoHideScrollbars;
            bool showPaletteScrollbar = !autoHide
                || Mouse.IsOver(paletteRect)
                || WorkGridScrollView.IsDragging
                || WorkGridScrollView.RecentlyScrolled;

            // 3-row WorkType palette (top).
            WorkTypePaletteView.DrawPalette(
                paletteRect,
                ref paletteScroll,
                paletteTypes,
                interaction.PaletteWorkType,
                showPaletteScrollbar,
                interaction.IsAnyDragging,
                ref paletteTooltipSuppressFrame,
                interaction.BeginPaletteDrag,
                WorkControlInteraction.GetSelectedColonists());
            if (timing)
            {
                AddElapsed(ref phaseStart, ref paletteMs);
            }

            // Search row below the palette, above the matrix.
            DrawSearchRow(searchY);

            bool filtering = !string.IsNullOrWhiteSpace(searchText) || ScopeFiltersLine;
            List<Pawn> colonists = GetFilteredColonists(allColonists, filtering);

            if (filtering)
            {
                TextAnchor previousMatchAnchor = Text.Anchor;
                Text.Anchor = TextAnchor.MiddleRight;
                Widgets.Label(
                    new Rect(inRect.xMax - UiSpacing.Pad - 180f, searchY, 180f, SearchHeight),
                    colonists.Count + (colonists.Count == 1 ? OrderedWork.Localization.OrderedWorkText.T("OrderedWork.WorkControl.Match", " match") : OrderedWork.Localization.OrderedWorkText.T("OrderedWork.WorkControl.Matches", " matches")));
                Text.Anchor = previousMatchAnchor;
            }

            interaction.UpdatePaletteDrag(bodyRect, leftWidth, colonists, gridScroll);

            // Column header.
            Widgets.Label(new Rect(bodyRect.x, headerY, leftWidth - 6f, HeaderHeight), OrderedWork.Localization.OrderedWorkText.T("OrderedWork.WorkControl.Pawn", "Pawn"));
            float zoneHeaderWidth = Mathf.Min(zoneColumnWidth, Mathf.Max(0f, bodyRect.width - leftWidth));
            if (showZoneColumn && zoneHeaderWidth > 0f)
            {
                Rect zoneHeaderRect = new Rect(
                    bodyRect.x + leftWidth + WorkControlZoneColumnMetrics.HeaderInset, headerY,
                    Mathf.Max(0f, zoneHeaderWidth - WorkControlZoneColumnMetrics.HeaderInset * 2f),
                    HeaderHeight);
                if (UiButtonBar.ButtonEllipsis(zoneHeaderRect,
                    OrderedWork.Localization.OrderedWorkText.T("OrderedWork.WorkControl.ZoneApplyAll", "Apply to all"),
                    Find.CurrentMap != null,
                    OrderedWork.Localization.OrderedWorkText.T("OrderedWork.WorkControl.ZoneApplyAllTip",
                        "Assign the chosen zone to every colonist of the current map.")))
                {
                    WorkControlInteraction.OpenApplyAllZoneMenu(Find.CurrentMap);
                }
            }
            Widgets.Label(new Rect(
                    bodyRect.x + leftWidth + zoneHeaderWidth + UiSpacing.Pad, headerY,
                    Mathf.Max(0f, bodyRect.width - leftWidth - zoneHeaderWidth - UiSpacing.Pad), HeaderHeight),
                OrderedWork.Localization.OrderedWorkText.T("OrderedWork.WorkControl.Hint", "Work (left = highest). Drag to reorder, right-click remove, + add."));

            if (colonists.Count == 0)
            {
                interaction.CancelPaletteDrag();
                string emptyMessage = allColonists.Count == 0
                    ? OrderedWork.Localization.OrderedWorkText.T("OrderedWork.WorkControl.NoColonists", "No free colonists")
                    : filtering
                        ? OrderedWork.Localization.OrderedWorkText.T("OrderedWork.WorkControl.NoMatch", "No pawns match")
                        : OrderedWork.Localization.OrderedWorkText.T("OrderedWork.WorkControl.NoColonists", "No free colonists");
                DrawCentered(bodyRect, emptyMessage);
                if (timing)
                {
                    AddElapsed(ref phaseStart, ref topMs);
                }
                return;
            }

            int maxLane = 0;
            foreach (Pawn pawn in colonists)
            {
                maxLane = Mathf.Max(maxLane, WorkControlRows.BuildLane(pawn).types.Count);
            }
            if (timing)
            {
                AddElapsed(ref phaseStart, ref topMs);
            }

            float vThickness = WorkGridScrollView.Thickness;
            Rect gridViewport = new Rect(
                bodyRect.x,
                bodyRect.y,
                Mathf.Max(0f, bodyRect.width - vThickness),
                bodyRect.height);
            Rect namesViewport = new Rect(bodyRect.x, bodyRect.y, leftWidth, bodyRect.height);
            float visibleZoneWidth = Mathf.Min(zoneColumnWidth, Mathf.Max(0f, gridViewport.width - leftWidth));
            Rect zoneViewport = new Rect(bodyRect.x + leftWidth, bodyRect.y,
                visibleZoneWidth, bodyRect.height);
            Rect laneViewport = new Rect(
                bodyRect.x + leftWidth + visibleZoneWidth,
                bodyRect.y,
                Mathf.Max(0f, gridViewport.width - leftWidth - visibleZoneWidth),
                bodyRect.height);
            Rect vTrack = new Rect(bodyRect.xMax - vThickness, bodyRect.y, vThickness, bodyRect.height);
            Rect hTrack = new Rect(
                bodyRect.x + leftWidth + visibleZoneWidth,
                hScrollY,
                Mathf.Max(0f, gridViewport.width - leftWidth - visibleZoneWidth),
                HScrollHeight);

            float laneContentWidth = Mathf.Max(laneViewport.width, (maxLane + 1) * (WorkControlMetrics.CardWidth + WorkControlMetrics.CardGap) + WorkControlMetrics.CardGap);
            float rowsHeight = colonists.Count * WorkControlMetrics.RowHeight;
            float contentHeight = Mathf.Max(bodyRect.height, rowsHeight);

            WorkControlGrid.Draw(bodyRect, namesViewport, zoneViewport, visibleZoneWidth, laneViewport, vTrack, hTrack,
                leftWidth, laneContentWidth, contentHeight, colonists, available, autoHide,
                ref gridScroll, interaction);
            if (timing)
            {
                AddElapsed(ref phaseStart, ref gridMs);
            }
        }

        /// <summary>Top grip: drag up to grow the panel, down to shrink it; 4 pawn rows minimum.</summary>
        private void DrawPanelResizeHandle(Rect inRect)
        {
            Rect handle = new Rect(inRect.center.x - UiSpacing.ResizeGripWidth * 0.5f, 0f, UiSpacing.ResizeGripWidth, UiSpacing.ResizeGripHeight);
            Widgets.DrawBoxSolid(handle, new Color(0.32f, 0.36f, 0.40f, 1f));
            Widgets.DrawBoxSolid(new Rect(handle.x + 20f, handle.y + 4f, 120f, UiSpacing.Micro), new Color(0.62f, 0.68f, 0.72f, 1f));
            TooltipHandler.TipRegion(handle, OrderedWork.Localization.OrderedWorkText.T("OrderedWork.WorkControl.ResizeTip", "Drag to resize Work Control (minimum: 4 pawn rows)"));

            Event current = Event.current;
            if (current.type == EventType.MouseDown && current.button == 0 && handle.Contains(current.mousePosition))
            {
                resizingPanel = true;
                resizeStartMouseY = Verse.UI.MousePositionOnUIInverted.y;
                resizeStartHeight = windowRect.height;
                current.Use();
                return;
            }

            if (!resizingPanel)
            {
                return;
            }

            // Poll the physical mouse button so the drag survives leaving the tab/window;
            // waiting for MouseDrag/MouseUp events only inside the window is what cut it off.
            if (!Input.GetMouseButton(0))
            {
                OrderedWorkMod.DebugLog("[Resize] up saved="
                    + (OrderedWorkMod.Settings != null ? OrderedWorkMod.Settings.workControlHeight : -1f), OrderedWorkLogCategory.WorkControl);
                resizingPanel = false;
                return;
            }

            if (OrderedWorkMod.Settings != null)
            {
                float max = Mathf.Max(MinPanelHeight, Verse.UI.screenHeight - 35f);
                float newHeight = resizeStartHeight + (resizeStartMouseY - Verse.UI.MousePositionOnUIInverted.y);
                OrderedWorkMod.Settings.workControlHeight = Mathf.Clamp(newHeight, MinPanelHeight, max);
            }
            if (current.type != EventType.Repaint && current.type != EventType.Layout)
            {
                current.Use();
            }
        }


        private string WorkFilterScopeLabel
        {
            get
            {
                switch (workFilterScope)
                {
                    case WorkFilterScope.Palette:
                        return OrderedWork.Localization.OrderedWorkText.T("OrderedWork.WorkControl.Scope.Palette", "Palette");
                    case WorkFilterScope.Both:
                        return OrderedWork.Localization.OrderedWorkText.T("OrderedWork.WorkControl.Scope.Both", "Both");
                    default:
                        return OrderedWork.Localization.OrderedWorkText.T("OrderedWork.WorkControl.Scope.Line", "Line");
                }
            }
        }


        private bool WorkFilterActive
        {
            get { return workFilter != null || !string.IsNullOrEmpty(workFilterText); }
        }

        private bool ScopeFiltersLine
        {
            get
            {
                return WorkFilterActive
                    && (workFilterScope == WorkFilterScope.Line || workFilterScope == WorkFilterScope.Both);
            }
        }

        private bool ScopeFiltersPalette
        {
            get
            {
                return WorkFilterActive
                    && (workFilterScope == WorkFilterScope.Palette || workFilterScope == WorkFilterScope.Both);
            }
        }






























    }
}
