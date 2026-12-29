using System.Collections.Generic;
using UnityEngine;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI.Layout
{
    /// <summary>
    /// Single source of truth for the Work panel geometry. Draw and input use these rects.
    /// </summary>
    public sealed class WorkPanelRects
    {
        public bool Stacked;
        public Rect Body;
        public Rect WorkTypes;
        public Rect Givers;
        public Rect Metadata;
    }

    /// <summary>
    /// Pure offsets (relative to the work-types module content origin) for the
    /// module title row (title + preset load/save) and its action toolbar.
    /// </summary>
    public sealed class WorkTypesHeaderSlots
    {
        public float TitleWidth;
        public float PresetButtonWidth;
        public float LoadX;
        public float SaveX;
        public float RecommendX;
        public float RecommendWidth;
        public float GiversX;
        public float GiversWidth;
        public float AddX;
        public float AddWidth;
        public float ClipboardX;
        public float ClipboardWidth;
    }

    /// <summary>
    /// Pure Work panel metrics and section math (no Unity types, so it stays
    /// testable in the plain test runner).
    /// </summary>
    public static class WorkPanelMetrics
    {
        // R23 S1: module frames use UiPanel's standard padding/background.
        public const float ModulePadding = UiPanel.Padding;
        public const float ModuleHeaderHeight = UiSpacing.ControlHeight;
        public const float ModuleHeaderGap = UiSpacing.Pad;
        public const float ModuleGap = UiSpacing.Small;
        public const float StackThreshold = 940f;

        // Work types module: title row (bold title + Load/Save) over an action toolbar.
        public const float PresetButtonWidth = 64f;
        public const float ActionButtonWidth = 64f;
        public const float ClipboardButtonWidth = 96f;
        public const float WorkTypesTitleRowHeight = ModuleHeaderHeight;
        public const float WorkTypesToolbarHeight = ModuleHeaderHeight;
        public const float WorkTypesHeaderHeight = WorkTypesTitleRowHeight + ModuleHeaderGap + WorkTypesToolbarHeight;

        // Column proportions (R23 S1): the left module is wide enough for its
        // two-row header without clipping the preset buttons.
        public const float LeftColumnRatio = 0.32f;
        public const float LeftColumnMin = 320f;
        public const float LeftColumnMax = 420f;
        public const float MiddleColumnRatio = 0.33f;
        public const float MiddleColumnMin = 300f;
        public const float MiddleColumnMax = 440f;
        public const float MetadataColumnMin = 260f;

        // Metadata module split between skills and base stats.
        public const float MetadataSectionGap = UiSpacing.Small;
        public const float MinSkillsSectionHeight = 160f;
        public const float MaxSkillsSectionHeight = 440f;

        // Expanded givers module split between the giver list and specialized stats.
        public const float MinExpandedStatsHeight = 96f;
        public const float MaxExpandedStatsHeight = 180f;

        // Stacked layout section heights are shared with DrawStacked so the
        // mouse-over rects and drawn backgrounds always match.
        public const float StackedWorkHeight = 392f;
        public const float StackedGiversHeight = 304f;
        public const float StackedMetadataHeight = 372f;

        // Cannot (incapacities) section: grows with the list up to 5 rows, then scrolls.
        public const int MaxUnableVisibleRows = 5;
        public const float UnableRowHeight = 24f;

        /// <summary>
        /// Height of the Cannot section (title band plus rows) for the given list size:
        /// grows dynamically up to <see cref="MaxUnableVisibleRows"/> rows and stays capped
        /// beyond that so the shared scroll pane handles the overflow.
        /// </summary>
        public static float UnableSectionHeight(int count)
        {
            if (count <= 0)
            {
                return 0f;
            }
            int rows = count > MaxUnableVisibleRows ? MaxUnableVisibleRows : count;
            return UiSpacing.Pad + ModuleHeaderHeight + UiSpacing.Pad + rows * UnableRowHeight;
        }

        public static void ColumnWidths(float bodyWidth, out float left, out float middle, out float metadata)
        {
            if (bodyWidth < 0f)
            {
                bodyWidth = 0f;
            }
            left = Clamp(bodyWidth * LeftColumnRatio, LeftColumnMin, LeftColumnMax);
            middle = Clamp(bodyWidth * MiddleColumnRatio, MiddleColumnMin, MiddleColumnMax);
            metadata = bodyWidth - left - middle - ModuleGap * 2f;
            if (metadata < MetadataColumnMin)
            {
                metadata = MetadataColumnMin;
            }
        }

        public static WorkTypesHeaderSlots WorkTypesHeader(float contentWidth)
        {
            if (contentWidth < 0f)
            {
                contentWidth = 0f;
            }
            WorkTypesHeaderSlots slots = new WorkTypesHeaderSlots
            {
                PresetButtonWidth = PresetButtonWidth
            };
            slots.SaveX = Max(0f, contentWidth - PresetButtonWidth);
            slots.LoadX = Max(0f, slots.SaveX - ModuleHeaderGap - PresetButtonWidth);
            slots.TitleWidth = Max(0f, slots.LoadX - ModuleHeaderGap);
            slots.RecommendX = 0f;
            slots.RecommendWidth = ActionButtonWidth;
            slots.GiversX = slots.RecommendX + slots.RecommendWidth + ModuleHeaderGap;
            slots.GiversWidth = ActionButtonWidth;
            slots.AddX = slots.GiversX + slots.GiversWidth + ModuleHeaderGap;
            slots.AddWidth = ActionButtonWidth;
            slots.ClipboardX = slots.AddX + slots.AddWidth + ModuleHeaderGap;
            float toolbarWidthLeft = contentWidth - slots.ClipboardX;
            slots.ClipboardWidth = Min(ClipboardButtonWidth, Max(0f, toolbarWidthLeft));
            return slots;
        }

        public static float SkillsSectionHeight(float contentHeight)
        {
            if (contentHeight < 0f)
            {
                contentHeight = 0f;
            }
            float available = Max(0f, contentHeight - MetadataSectionGap);
            float desired = Clamp(contentHeight * 0.58f, MinSkillsSectionHeight, MaxSkillsSectionHeight);
            return Min(desired, available);
        }

        public static float BaseStatsHeight(float contentHeight)
        {
            if (contentHeight < 0f)
            {
                contentHeight = 0f;
            }
            return Max(0f, contentHeight - SkillsSectionHeight(contentHeight) - MetadataSectionGap);
        }

        public static float ExpandedStatsHeight(float bodyHeight)
        {
            if (bodyHeight < 0f)
            {
                bodyHeight = 0f;
            }
            float available = Max(0f, bodyHeight - ModuleGap);
            float desired = Clamp(bodyHeight * 0.30f, MinExpandedStatsHeight, MaxExpandedStatsHeight);
            return Min(desired, available);
        }

        public static float ExpandedListHeight(float bodyHeight)
        {
            if (bodyHeight < 0f)
            {
                bodyHeight = 0f;
            }
            return Max(0f, bodyHeight - ExpandedStatsHeight(bodyHeight) - ModuleGap);
        }

        private static float Clamp(float value, float min, float max)
        {
            if (value < min)
            {
                return min;
            }
            if (value > max)
            {
                return max;
            }
            return value;
        }

        private static float Min(float a, float b)
        {
            return a < b ? a : b;
        }

        private static float Max(float a, float b)
        {
            return a > b ? a : b;
        }
    }

    public static class WorkPanelLayout
    {
        public static WorkPanelRects Build(Rect area, bool giversExpanded)
        {
            WorkPanelRects result = new WorkPanelRects();
            // R23 S1: the redundant top "Work" title band is gone; the modules
            // start at the provided content area.
            result.Body = new Rect(area.x, area.y, area.width, Mathf.Max(0f, area.height));
            result.Stacked = result.Body.width < WorkPanelMetrics.StackThreshold;

            if (result.Stacked)
            {
                result.WorkTypes = new Rect(result.Body.x, result.Body.y, result.Body.width, WorkPanelMetrics.StackedWorkHeight);
                result.Givers = new Rect(result.Body.x, result.WorkTypes.yMax + WorkPanelMetrics.ModuleGap, result.Body.width,
                    WorkPanelMetrics.StackedGiversHeight);
                result.Metadata = new Rect(result.Body.x, result.Givers.yMax + WorkPanelMetrics.ModuleGap, result.Body.width,
                    WorkPanelMetrics.StackedMetadataHeight);
                return result;
            }

            WorkPanelMetrics.ColumnWidths(result.Body.width, out float leftWidth, out float middleWidth, out float metadataWidth);
            result.WorkTypes = new Rect(result.Body.x, result.Body.y, leftWidth, result.Body.height);
            result.Givers = new Rect(result.WorkTypes.xMax + WorkPanelMetrics.ModuleGap, result.Body.y, middleWidth, result.Body.height);
            result.Metadata = new Rect(result.Givers.xMax + WorkPanelMetrics.ModuleGap, result.Body.y, metadataWidth, result.Body.height);
            return result;
        }
    }

    /// <summary>
    /// R44 S65: allocated widths for the safe-zone header title and unified
    /// scope control, produced by <see cref="ZoneManagerMetrics.AllocateSafeZoneHeaderWidths"/>.
    /// Pure data so the allocation rule is testable without Unity.
    /// </summary>
    public struct SafeZoneHeaderWidths
    {
        public float TitleWidth;
        public float ScopeControlWidth;
    }

    /// <summary>
    /// Pure layout metrics (px) for the Zone Manager window (R29 S5/S6/S9): reduced
    /// base size, roomier list rows and inline rename, six actions in one row when
    /// there is width and two rows of three when narrow, plus the collapsed bar size
    /// used while the vanilla area designator is active.
    /// </summary>
    public static class ZoneManagerMetrics
    {
        public const float DefaultWindowWidth = 560f;
        public const float DefaultWindowHeight = 540f;
        public const float MinWindowWidth = 460f;
        public const float MinWindowHeight = 420f;

        public const float RowHeight = 28f;
        public const float RowGap = 6f;
        public const float SwatchSize = 18f;
        public const float InlineButtonWidth = 64f;

        public const int SafeZoneRows = 5;
        // Single header/control row (title + unified scope control +
        // Add + enable switch); rows sit directly below it.
        public const float SafeZoneHeaderHeight = 22f;
        public const float SafeZoneRowHeight = 20f;
        public const float SafeZoneRowGap = 1f;
        public const float SafeZoneTitleMinWidth = 56f;
        public const float SafeZoneAddMaxRatio = 0.24f;
        public const float SafeZoneSwitchMaxRatio = 0.36f;
        public const float MapSelectorMinWidth = 120f;
        public const float DetailsZoneActionButtonWidth = 80f;
        public const float DetailsZoneActionGap = UiSpacing.Small;
        public const float SafeZoneSectionHeight = UiSpacing.Pad * 2f
            + SafeZoneHeaderHeight
            + SafeZoneRows * (SafeZoneRowHeight + SafeZoneRowGap);

        public static float SafeZoneSectionHeightFor(int entryCount)
        {
            int rows = entryCount < 0 ? 0 : (entryCount > SafeZoneRows ? SafeZoneRows : entryCount);
            return UiSpacing.Pad * 2f
                + SafeZoneHeaderHeight
                + rows * (SafeZoneRowHeight + SafeZoneRowGap);
        }

        /// <summary>
        /// Safe-zone section height, or 0 while the safe-zone submodule is hidden,
        /// so the map layout stays compact without a reserved gap.
        /// </summary>
        public static float SafeZoneSectionHeightFor(int entryCount, bool safeZoneVisible)
        {
            return safeZoneVisible ? SafeZoneSectionHeightFor(entryCount) : 0f;
        }

        /// <summary>
        /// Bottom edge of the zone list inside the Zone Manager content. When the
        /// safe-zone section is hidden the list uses the full content bottom with
        /// no leftover gap; when visible it stops one gap above the section.
        /// </summary>
        public static float ZoneListBottom(float contentBottom, float safeZoneHeight,
            float rowGap, bool safeZoneVisible)
        {
            if (!safeZoneVisible)
            {
                return contentBottom;
            }
            float height = safeZoneHeight > 0f ? safeZoneHeight : 0f;
            float gap = rowGap > 0f ? rowGap : 0f;
            return contentBottom - height - gap;
        }

        /// <summary>
        /// R44 S65: full preferred width of the safe-zone section title: measured
        /// text plus the ellipsis slack so the title renders complete when it fits.
        /// </summary>
        public static float SafeZoneTitlePreferredWidth(float measuredTitleWidth)
        {
            if (measuredTitleWidth <= 0f)
            {
                return 0f;
            }
            return measuredTitleWidth + UiSpacing.EllipsisSlack + UiSpacing.EllipsisPadding;
        }

        /// <summary>
        /// R44 S65: full preferred width of the unified scope control text, including
        /// its horizontal text inset and the ellipsis slack.
        /// </summary>
        public static float SafeZoneScopePreferredWidth(float measuredScopeTextWidth)
        {
            if (measuredScopeTextWidth <= 0f)
            {
                return 0f;
            }
            return measuredScopeTextWidth + UiSpacing.EllipsisSlack
                + UiSpacing.EllipsisPadding + UiSpacing.Pad * 2f;
        }

        /// <summary>
        /// R44 S65: allocates the safe-zone header width between the title and the
        /// unified scope control. The control keeps its complete text when the
        /// header has room for it, shrinking the title only down to its minimum;
        /// once the control fits completely, any extra space recovers the title up to its full
        /// preferred width. Add/switch keep their measured widths. Pure float math
        /// for the plain test runner.
        /// </summary>
        public static SafeZoneHeaderWidths AllocateSafeZoneHeaderWidths(
            float headerWidth, float measuredTitleWidth,
            float measuredScopeTextWidth, float addWidth, float switchWidth)
        {
            SafeZoneHeaderWidths result = default(SafeZoneHeaderWidths);
            if (headerWidth <= 0f)
            {
                return result;
            }
            float add = addWidth > 0f ? addWidth : 0f;
            float toggle = switchWidth > 0f ? switchWidth : 0f;
            float available = headerWidth - add - toggle
                - UiSpacing.Pad * 3f;
            if (available <= 0f)
            {
                return result;
            }
            float titlePreferred = SafeZoneTitlePreferredWidth(measuredTitleWidth);
            float titleMinimum = SafeZoneTitleMinWidth;
            if (titleMinimum > titlePreferred)
            {
                titleMinimum = titlePreferred;
            }
            float scopePreferred = SafeZoneScopePreferredWidth(measuredScopeTextWidth);
            float titleWidth;
            if (titlePreferred + scopePreferred <= available)
            {
                titleWidth = titlePreferred;
            }
            else if (titleMinimum + scopePreferred <= available)
            {
                titleWidth = available - scopePreferred;
            }
            else
            {
                titleWidth = titleMinimum < available ? titleMinimum : available;
            }
            result.TitleWidth = titleWidth > 0f ? titleWidth : 0f;
            result.ScopeControlWidth = available - result.TitleWidth;
            return result;
        }

        /// <summary>
        /// R43 S63 / R48 S78: follow-map-view switch keeps its full measured label
        /// while leaving the map selector its minimum usable width. The map row has
        /// no link check any more; map safe-zone config stays behind the scope picker.
        /// </summary>
        public static float MapRowFollowWidth(float rowWidth, float mapLabelWidth,
            float measuredFollowWidth)
        {
            float available = rowWidth - mapLabelWidth
                - UiSpacing.Pad * 3f - MapSelectorMinWidth;
            if (available < 0f)
            {
                available = 0f;
            }
            float wanted = UiSpacing.FitLabelWidth(measuredFollowWidth,
                rowWidth > 0f ? rowWidth : 0f);
            return wanted < available ? wanted : available;
        }

        public static float MapRowMapButtonWidth(float rowWidth, float mapLabelWidth,
            float followWidth)
        {
            float width = rowWidth - mapLabelWidth
                - UiSpacing.Pad * 3f - followWidth;
            return width > 0f ? width : 0f;
        }

        /// <summary>R48 S79: Details Zone map selector width beside the measured title.</summary>
        public static float DetailsMapButtonWidth(float rowWidth, float titleWidth)
        {
            float width = rowWidth - titleWidth - UiSpacing.Small - UiSpacing.Pad;
            return width > 0f ? width : 0f;
        }

        /// <summary>
        /// B3: the Details normal-zone override switch shares its row horizontally
        /// with the Zones button. The switch keeps the flexible remainder and the
        /// button keeps its measured width up to 35% on very narrow rows, so the
        /// two never overlap or leave an empty slot.
        /// </summary>
        public static void DetailsZoneRowWidths(float rowWidth,
            out float switchWidth, out float actionWidth, out float gap)
        {
            switchWidth = 0f;
            actionWidth = 0f;
            gap = 0f;
            if (rowWidth <= 0f)
            {
                return;
            }
            gap = rowWidth > DetailsZoneActionGap ? DetailsZoneActionGap : 0f;
            float available = rowWidth - gap;
            if (available <= 0f)
            {
                available = 0f;
            }
            if (available <= 0f)
            {
                return;
            }
            float maxAction = available * 0.35f;
            actionWidth = DetailsZoneActionButtonWidth < maxAction
                ? DetailsZoneActionButtonWidth : maxAction;
            switchWidth = available - actionWidth;
            if (switchWidth < 0f)
            {
                switchWidth = 0f;
            }
        }

        public const int ActionCount = 6;
        public const float ActionButtonMinWidth = 78f;
        public const float ActionGap = UiSpacing.Pad;

        public const float MinimizedWidth = 440f;
        public const float MinimizedHeight = 96f;

        public static float ListContentHeight(int count)
        {
            if (count <= 0)
            {
                return RowHeight;
            }
            return count * RowHeight + (count - 1) * RowGap;
        }

        public static int ActionRowCount(float contentWidth)
        {
            if (contentWidth <= 0f)
            {
                return 2;
            }
            float oneRow = ActionButtonMinWidth * ActionCount
                + ActionGap * (ActionCount - 1);
            return contentWidth >= oneRow ? 1 : 2;
        }

        public static float ActionsHeight(float contentWidth)
        {
            int rows = ActionRowCount(contentWidth);
            return rows * UiSpacing.ControlHeight + (rows - 1) * ActionGap;
        }
    }

    /// <summary>
    /// Rect-level geometry for Zone Manager safe-zone controls (kept separate from
    /// the pure float metrics so tests can exercise the metrics without Unity).
    /// </summary>
    internal static class ZoneManagerRects
    {
        /// <summary>S62: unified map link/scope control header geometry.</summary>
        public struct SafeZoneHeaderLayout
        {
            public Rect Title;
            public Rect ScopeControl;
            public Rect Add;
            public Rect Switch;
        }

        /// <summary>Row swatch rect: left inset, vertically centered inside the row.</summary>
        public static Rect RowSwatchRect(Rect row, float size)
        {
            return new Rect(row.x + UiSpacing.RowPadding,
                row.y + Mathf.Max(0f, (row.height - size) * 0.5f), size, size);
        }

        public static Rect SafeZoneRowLabelRect(Rect row)
        {
            return new Rect(row.x + UiSpacing.RowPadding, row.y,
                Mathf.Max(0f, row.width - UiSpacing.RowPadding * 2f), row.height);
        }

        /// <summary>
        /// R43 S62/S63: allocates the single safe-zone header row around the title,
        /// the unified map link/scope control (flexible remaining width), Add and
        /// the enable switch.
        /// </summary>
        public static SafeZoneHeaderLayout SafeZoneHeaderSlots(Rect header,
            float titleWidth, float addWidth, float switchWidth)
        {
            SafeZoneHeaderLayout result = default(SafeZoneHeaderLayout);
            float gap = UiSpacing.Pad;
            float x = header.x;
            float title = Mathf.Clamp(titleWidth, 0f, Mathf.Max(0f, header.width));
            result.Title = new Rect(x, header.y, title, header.height);
            x += title + gap;
            float toggle = Mathf.Clamp(switchWidth, 0f,
                Mathf.Max(0f, header.xMax - x));
            result.Switch = new Rect(header.xMax - toggle, header.y, toggle, header.height);
            float add = Mathf.Clamp(addWidth, 0f,
                Mathf.Max(0f, result.Switch.x - gap - x));
            result.Add = new Rect(result.Switch.x - gap - add, header.y, add,
                header.height);
            float controlRight = result.Add.x - gap;
            float control = Mathf.Max(0f, controlRight - x);
            result.ScopeControl = new Rect(x, header.y, control, header.height);
            return result;
        }
    }

    /// <summary>
    /// Pure layout metrics (px) for the Schedule tab mosaic: Schedule hours on top,
    /// the Focus module (priorities + actions column) below and the Zone module at
    /// the bottom (R24 S18). The numbers are chosen so the whole tab fits the
    /// default 1100x720 window without scrolling and still stays resizable:
    /// the tab scrolls only when the viewport drops below <see cref="MinContentHeight"/>.
    /// With focus planning disabled the Focus hour row and Focus module are hidden
    /// and the Zone module uses the freed space. No Unity types, so it stays
    /// testable in the plain test runner.
    /// </summary>
    /// <summary>
    /// Pure slots for the Schedule hours title row (R26 S25): the title shares one row
    /// with the Load/Save buttons and the assignment brush, measured so nothing overlaps
    /// or squeezes. Relative to the module content origin.
    /// </summary>
    public sealed class ScheduleHoursTitleSlots
    {
        public float TitleWidth;
        public float LoadX;
        public float LoadWidth;
        public float SaveX;
        public float SaveWidth;
        public float ClipboardX;
        public float ClipboardWidth;
        public float BrushX;
        public float BrushWidth;
    }

    public static class ScheduleTabMetrics
    {
        /// <summary>Scrollbar track (16) plus the gap (4) reserved around the tab view.</summary>
        public const float ScrollGutter = 20f;
        public const float ModuleGap = UiSpacing.Small;
        /// <summary>Title row (title + Load/Save + brush) over the hour grid (R26 S25).</summary>
        public const float HoursModuleHeight = 136f;
        public const float FocusHourRowHeight = 26f;
        public const float FocusRowSeparatorHeight = UiSpacing.Pad + UiSpacing.Micro;
        /// <summary>Hours module without the Focus hour row or its separator.</summary>
        public const float HoursModuleHeightNoFocus =
            HoursModuleHeight - FocusHourRowHeight - FocusRowSeparatorHeight;
        public const float FocusModuleHeight = 212f;
        public const float ZoneMinHeight = 160f;
        /// <summary>Zone content: title band, info, map, area, manage zones and the warning row.</summary>
        public const float ZoneContentHeight = 148f;
        public const float MinContentWidth = 860f;
        /// <summary>
        /// Runtime focus visibility mirrored from the persisted focus planning master
        /// switch by the settings and Schedule tab. Kept in the layout type so the
        /// metrics stay loadable by the plain test runner without RimWorld types.
        /// </summary>
        public static bool FocusPlanningVisible { get; private set; } = true;
        /// <summary>
        /// Runtime zones-system visibility mirrored from the persisted master
        /// switch by the settings and Schedule tab. When off the Schedule tab
        /// hides the Zone module and reserves no gap or minimum height for it.
        /// </summary>
        public static bool ZoneSystemVisible { get; private set; } = true;

        public static void SetFocusPlanningVisible(bool visible)
        {
            FocusPlanningVisible = visible;
        }

        public static void SetZoneSystemVisible(bool visible)
        {
            ZoneSystemVisible = visible;
        }

        /// <summary>
        /// Minimum Schedule tab content height. Focus planning ON keeps the original
        /// focus-on baseline; OFF removes the Focus module and Focus hour row.
        /// </summary>
        public static float MinContentHeight =>
            MinContentHeightFor(FocusPlanningVisible, ZoneSystemVisible);
        /// <summary>
        /// Content height the Schedule tab receives at the default window: the focus-on
        /// minimum content plus the scroll gutter, so the default window stays stable
        /// and the tab fits without scrolling (R26 S27).
        /// </summary>
        public static float DefaultContentHeight => MinContentHeightFor(true) + ScrollGutter;
        /// <summary>View height after the scroll gutter at the default window size.</summary>
        public static float DefaultViewportHeight => DefaultContentHeight - ScrollGutter;

        public static float MinContentHeightFor(bool focusVisible)
        {
            return MinContentHeightFor(focusVisible, true);
        }

        public static float MinContentHeightFor(bool focusVisible, bool zonesVisible)
        {
            if (!zonesVisible)
            {
                float gaps = ModuleGap * (focusVisible ? 1f : 0f);
                return HoursModuleHeightFor(focusVisible)
                    + FocusModuleHeightFor(focusVisible) + gaps;
            }
            if (focusVisible)
            {
                return HoursModuleHeight + FocusModuleHeight + ZoneMinHeight + ModuleGap * 2f;
            }
            return HoursModuleHeightNoFocus + ZoneMinHeight + ModuleGap;
        }

        // Parent detail window metrics (R26 S27): the window frame keeps the vanilla
        // 18 px margin per side plus the header/tab rows (64 + 28), top gap (8), side
        // insets (12 per side) and bottom inset (12).
        public const float WindowMargin = 18f;
        public const float HeaderChrome = 64f + UiSpacing.RowHeight;
        public const float WindowChromeWidth = WindowMargin * 2f + UiSpacing.MediumLarge * 2f;
        public const float WindowChromeHeight = WindowMargin * 2f + HeaderChrome
            + UiSpacing.Small + UiSpacing.MediumLarge;
        public const float DefaultWindowWidth = 1100f;
        public static float DefaultWindowHeight => DefaultContentHeight + WindowChromeHeight;
        /// <summary>Minimum width that fits the Schedule tab viewport without horizontal scrolling.</summary>
        public const float MinWindowWidth = MinContentWidth + ScrollGutter + WindowChromeWidth;
        /// <summary>Minimum height keeps vertical resize room; shorter content scrolls.</summary>
        public const float MinWindowHeight = 560f;

        public const float FocusHeaderHeight = 24f;
        public const float FocusColumnHeaderHeight = 20f;
        /// <summary>Priority row slot height (matches UiDragList.RowHeight).</summary>
        public const float FocusRowHeight = 24f;
        public const float FocusActionRowHeight = UiSpacing.ControlHeight;

        // Schedule hours title row controls (R26 S25).
        public const float HoursButtonWidth = 64f;
        public const float HoursClipboardWidth = 96f;
        public const float HoursBrushMinWidth = 96f;
        public const float HoursBrushMaxWidth = 240f;

        /// <summary>Window width available to the tab content (after the window margin and side insets).</summary>
        public static float WindowContentWidth(float windowWidth)
        {
            float width = windowWidth - WindowChromeWidth;
            return width > 0f ? width : 0f;
        }

        /// <summary>Window height available to the tab content (after margin, header/tab rows and insets).</summary>
        public static float WindowContentHeight(float windowHeight)
        {
            float height = windowHeight - WindowChromeHeight;
            return height > 0f ? height : 0f;
        }

        /// <summary>Viewport width inside the Schedule tab scroller for the given window width.</summary>
        public static float WindowViewportWidth(float windowWidth)
        {
            float width = WindowContentWidth(windowWidth) - ScrollGutter;
            return width > 0f ? width : 0f;
        }

        /// <summary>Viewport height inside the Schedule tab scroller for the given window height.</summary>
        public static float WindowViewportHeight(float windowHeight)
        {
            float height = WindowContentHeight(windowHeight) - ScrollGutter;
            return height > 0f ? height : 0f;
        }

        /// <summary>
        /// Measures the Schedule hours title row: the title sits left with the Load/Save
        /// buttons, the schedule Clipboard button and the brush beside it. The title keeps
        /// its measured width plus the ellipsis slack while there is room; otherwise it
        /// yields width (eliding) so the controls never overlap. The brush drops first,
        /// then the Clipboard button, then Load/Save when the row is too narrow.
        /// </summary>
        public static ScheduleHoursTitleSlots HoursTitleRow(float contentWidth, float measuredTitleWidth)
        {
            ScheduleHoursTitleSlots slots = new ScheduleHoursTitleSlots();
            if (contentWidth <= 0f)
            {
                return slots;
            }
            float titleGap = UiSpacing.Small;
            float loadSaveWidth = HoursButtonWidth * 2f + UiSpacing.Pad;
            float allButtonsWidth = loadSaveWidth + UiSpacing.Pad + HoursClipboardWidth;
            bool showClipboard = true;
            float buttonsWidth = allButtonsWidth;
            float titleMax = contentWidth - (titleGap + buttonsWidth + titleGap + HoursBrushMinWidth);
            if (titleMax <= 0f)
            {
                // Not enough room for title + all buttons + brush: drop the brush first.
                titleMax = contentWidth - (titleGap + allButtonsWidth);
                if (titleMax <= 0f)
                {
                    // Still not enough room: drop the Clipboard button before Load/Save.
                    showClipboard = false;
                    buttonsWidth = loadSaveWidth;
                    titleMax = contentWidth - (titleGap + buttonsWidth);
                    if (titleMax <= 0f)
                    {
                        // Not even title + Load/Save fit: keep only the fitted title.
                        slots.TitleWidth = UiSpacing.FitLabelWidth(measuredTitleWidth, contentWidth);
                        return slots;
                    }
                }
            }
            float titleWidth = UiSpacing.FitLabelWidth(measuredTitleWidth, titleMax);
            slots.TitleWidth = titleWidth;
            float x = titleWidth > 0f ? titleWidth + titleGap : 0f;
            if (x + buttonsWidth > contentWidth)
            {
                // A long title yields width instead of pushing the buttons out.
                titleWidth = contentWidth - titleGap - buttonsWidth;
                if (titleWidth < 0f)
                {
                    titleWidth = 0f;
                }
                slots.TitleWidth = UiSpacing.FitLabelWidth(measuredTitleWidth, titleWidth);
                x = slots.TitleWidth > 0f ? slots.TitleWidth + titleGap : 0f;
            }
            slots.LoadX = x;
            slots.LoadWidth = HoursButtonWidth;
            slots.SaveX = x + HoursButtonWidth + UiSpacing.Pad;
            slots.SaveWidth = HoursButtonWidth;
            float nextX = slots.SaveX + HoursButtonWidth + UiSpacing.Pad;
            if (showClipboard)
            {
                slots.ClipboardX = nextX;
                slots.ClipboardWidth = HoursClipboardWidth;
                nextX += HoursClipboardWidth;
            }
            float brushX = nextX + titleGap;
            float brushSpace = contentWidth - brushX;
            if (brushSpace >= HoursBrushMinWidth)
            {
                slots.BrushX = brushX;
                slots.BrushWidth = brushSpace < HoursBrushMaxWidth ? brushSpace : HoursBrushMaxWidth;
            }
            return slots;
        }
        public static float HoursModuleHeightFor(bool focusVisible)
        {
            return focusVisible ? HoursModuleHeight : HoursModuleHeightNoFocus;
        }

        public static float FocusModuleHeightFor(bool focusVisible)
        {
            return focusVisible ? FocusModuleHeight : 0f;
        }

        /// <summary>Height left for the Zone module with focus planning enabled.</summary>
        public static float ZoneModuleHeight(float contentHeight)
        {
            return ZoneModuleHeight(contentHeight, true);
        }

        /// <summary>
        /// Height left for the Zone module once Schedule hours and (when visible)
        /// Focus are placed. With focus hidden the Zone module receives the freed
        /// Focus space and the gap between the removed modules.
        /// </summary>
        public static float ZoneModuleHeight(float contentHeight, bool focusVisible)
        {
            return ZoneModuleHeight(contentHeight, focusVisible, true);
        }

        /// <summary>
        /// Height left for the Zone module once Schedule hours and (when visible)
        /// Focus are placed. With focus hidden the Zone module receives the freed
        /// Focus space and the gap between the removed modules. With zones hidden
        /// the module is not drawn and takes no height.
        /// </summary>
        public static float ZoneModuleHeight(float contentHeight, bool focusVisible,
            bool zonesVisible)
        {
            if (!zonesVisible)
            {
                return 0f;
            }
            float gaps = ModuleGap * (focusVisible ? 2f : 1f);
            float rest = contentHeight - HoursModuleHeightFor(focusVisible)
                - FocusModuleHeightFor(focusVisible) - gaps;
            return rest < ZoneMinHeight ? ZoneMinHeight : rest;
        }

        /// <summary>
        /// Panel height the Focus module needs to show the given priority rows inside
        /// the priority list and the given action buttons inside the actions column.
        /// </summary>
        public static float FocusContentHeight(int priorityRows, int actionButtons)
        {
            int rows = priorityRows < 0 ? 0 : priorityRows;
            int buttons = actionButtons < 0 ? 0 : actionButtons;
            float list = FocusHeaderHeight + UiSpacing.Pad + FocusColumnHeaderHeight
                + UiSpacing.Pad + rows * FocusRowHeight;
            float actions = FocusHeaderHeight + UiSpacing.Pad
                + buttons * (FocusActionRowHeight + UiSpacing.Pad);
            return (list > actions ? list : actions) + UiPanel.Padding * 2f;
        }
    }

    /// <summary>
    /// Pure numbering rule for the Focus rows (R24 S15/S17): the prioritized rows
    /// are the numbered list 1..N and the remaining rows continue that same list
    /// after the prioritized N, like the Work tab row numbers.
    /// </summary>
    public static class FocusRowNumbers
    {
        public static int Priority(int index)
        {
            return (index < 0 ? 0 : index) + 1;
        }

        public static int Remaining(int priorityColumns, int index)
        {
            return (priorityColumns < 0 ? 0 : priorityColumns) + (index < 0 ? 0 : index) + 1;
        }
    }

    /// <summary>
    /// Pure layout metrics (px) for the Work Control quick zone column (R30 S10-S12):
    /// a compact per-pawn column placed between the pawn names and the work lanes.
    /// Hidden by default, so its extent is 0 and every existing metric is unchanged.
    /// </summary>
    public static class WorkControlZoneColumnMetrics
    {
        public const float ColumnWidth = 128f;
        public const float CellInset = 2f;
        public const float CellHeight = 30f;
        public const float CellPadding = 4f;
        public const float SwatchSize = 16f;
        public const float SwatchGap = 4f;
        public const float HeaderInset = 2f;
        public const float PaintDragThreshold = 4f;

        /// <summary>Width the column takes from the lane area: 0 while hidden.</summary>
        public static float ColumnExtent(bool visible)
        {
            return visible ? ColumnWidth : 0f;
        }

        /// <summary>
        /// B3 follow-up: lays out the direct Zones button and the zone-column
        /// toggle together beside the Equipment slot. With equipment visible the
        /// Zones button sits to its left and the toggle to the left of Zones;
        /// when equipment is hidden Zones occupies that slot clamped to its width
        /// and the toggle sits to the left with the same gap, so nothing overlaps
        /// Recommend or the Equipment control.
        /// </summary>
        public static void TopBarZoneControlsLayout(float equipmentSlotX,
            float equipmentSlotWidth, bool equipmentVisible,
            float zonesButtonWidth, float toggleWidth, float gap,
            out float zonesX, out float zonesWidth,
            out float toggleX, out float toggleShownWidth)
        {
            TopBarZoneControlsLayout(equipmentSlotX, equipmentSlotWidth,
                equipmentVisible, zonesButtonWidth, toggleWidth, gap, true,
                out zonesX, out zonesWidth, out toggleX, out toggleShownWidth);
        }

        /// <summary>
        /// Same layout gated by the zones-system switch: while zones are off no
        /// Zones button or zone-column toggle is laid out, leaving every slot zero.
        /// </summary>
        public static void TopBarZoneControlsLayout(float equipmentSlotX,
            float equipmentSlotWidth, bool equipmentVisible,
            float zonesButtonWidth, float toggleWidth, float gap,
            bool zonesVisible,
            out float zonesX, out float zonesWidth,
            out float toggleX, out float toggleShownWidth)
        {
            if (!zonesVisible)
            {
                zonesX = equipmentSlotX;
                zonesWidth = 0f;
                toggleX = equipmentSlotX;
                toggleShownWidth = 0f;
                return;
            }
            float slotWidth = equipmentSlotWidth > 0f ? equipmentSlotWidth : 0f;
            if (slotWidth <= 0f)
            {
                zonesX = equipmentSlotX;
                zonesWidth = 0f;
                toggleX = equipmentSlotX;
                toggleShownWidth = 0f;
                return;
            }
            float spacing = gap > 0f ? gap : 0f;
            float wantedZones = zonesButtonWidth > 0f ? zonesButtonWidth : 0f;
            zonesWidth = wantedZones < slotWidth ? wantedZones : slotWidth;
            zonesX = equipmentVisible
                ? equipmentSlotX - spacing - zonesWidth
                : equipmentSlotX + slotWidth - zonesWidth;
            float wantedToggle = toggleWidth > 0f ? toggleWidth : 0f;
            toggleShownWidth = wantedToggle;
            toggleX = zonesX - spacing - toggleShownWidth;
        }

        /// <summary>Lane content origin x inside the body for the toggle state.</summary>
        public static float LaneX(float leftWidth, bool visible)
        {
            return leftWidth + ColumnExtent(visible);
        }

        /// <summary>Cell rect y in column-local coordinates for one row.</summary>
        public static float CellY(int rowIndex, float scrollY, float rowHeight)
        {
            return rowIndex * rowHeight - scrollY + (rowHeight - CellHeight) * 0.5f;
        }

        /// <summary>True when the row still overlaps the column viewport.</summary>
        public static bool RowVisible(int rowIndex, float scrollY, float viewHeight, float rowHeight)
        {
            float rowY = rowIndex * rowHeight - scrollY;
            return rowY + rowHeight > 0f && rowY < viewHeight;
        }

        /// <summary>Width left for the zone label after swatch, paddings and insets.</summary>
        public static float LabelWidth(float columnWidth)
        {
            float width = columnWidth - CellInset * 2f - CellPadding * 2f
                - SwatchSize - SwatchGap;
            return width > 0f ? width : 0f;
        }

        /// <summary>
        /// Row whose zone cell contains the point in column-local coordinates, or -1
        /// when the point lies in the inset/gap or outside the rows, so clicks on a gap
        /// never assign a zone.
        /// </summary>
        public static int CellAt(float localX, float localY, float scrollY,
            float viewHeight, float rowHeight, int rowCount)
        {
            if (rowCount <= 0 || viewHeight <= 0f || rowHeight <= 0f)
            {
                return -1;
            }
            if (localX < CellInset || localX > ColumnWidth - CellInset)
            {
                return -1;
            }
            if (localY < 0f || localY > viewHeight)
            {
                return -1;
            }
            int row = (int)System.Math.Floor((localY + scrollY) / rowHeight);
            if (row < 0 || row >= rowCount)
            {
                return -1;
            }
            float cellY = CellY(row, scrollY, rowHeight);
            return localY >= cellY && localY <= cellY + CellHeight ? row : -1;
        }

        /// <summary>
        /// Row whose full band contains the point in column-local coordinates for
        /// drag painting (R33 S24). Unlike <see cref="CellAt"/>, the row gaps count too
        /// so a drag across rows paints continuously; outside the column is -1.
        /// </summary>
        public static int PaintRowAt(float localX, float localY, float scrollY,
            float viewHeight, float rowHeight, int rowCount)
        {
            if (rowCount <= 0 || viewHeight <= 0f || rowHeight <= 0f)
            {
                return -1;
            }
            if (localX < 0f || localX > ColumnWidth)
            {
                return -1;
            }
            if (localY < 0f || localY > viewHeight)
            {
                return -1;
            }
            int row = (int)System.Math.Floor((localY + scrollY) / rowHeight);
            return row >= 0 && row < rowCount ? row : -1;
        }

        /// <summary>
        /// Every row crossed between two paint rows (inclusive, clamped to the
        /// existing rows), so a fast drag skipping rows paints every passthrough pawn.
        /// </summary>
        public static List<int> TraversedRows(int fromRow, int toRow, int rowCount)
        {
            List<int> rows = new List<int>();
            if (rowCount <= 0 || (fromRow < 0 && toRow < 0))
            {
                return rows;
            }
            int start = fromRow >= 0 ? fromRow : toRow;
            int end = toRow >= 0 ? toRow : start;
            if (start > end)
            {
                int swap = start;
                start = end;
                end = swap;
            }
            if (start < 0)
            {
                start = 0;
            }
            if (end >= rowCount)
            {
                end = rowCount - 1;
            }
            if (start >= rowCount || end < 0)
            {
                return rows;
            }
            for (int row = start; row <= end; row++)
            {
                rows.Add(row);
            }
            return rows;
        }
    }

    /// <summary>
    /// Pure metrics for the Details header navigation (Find / previous / next).
    /// Labels are measured in the small font so the buttons keep their normalized
    /// height/size and localized labels fit cleanly.
    /// </summary>
    public static class DetailsHeaderMetrics
    {
        public const float NavigationHeight = UiSpacing.ControlHeight;
        public const float FindMinWidth = 68f;
        public const float StepMinWidth = 26f;
        public const float SearchStepGap = UiSpacing.Micro;
        public const float StepGap = UiSpacing.Pad;
        public const float RightInset = 26f;

        public static float FindButtonWidth(float measuredLabelWidth)
        {
            if (measuredLabelWidth <= 0f)
            {
                return FindMinWidth;
            }
            float wanted = measuredLabelWidth + UiSpacing.Pad * 2f + UiSpacing.Micro;
            return wanted < FindMinWidth ? FindMinWidth : wanted;
        }

        public static float StepButtonWidth(float measuredLabelWidth)
        {
            if (measuredLabelWidth <= 0f)
            {
                return StepMinWidth;
            }
            float wanted = measuredLabelWidth + UiSpacing.Pad * 2f;
            return wanted < StepMinWidth ? StepMinWidth : wanted;
        }
    }
}
