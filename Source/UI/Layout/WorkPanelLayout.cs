using UnityEngine;

namespace OrderedWork.UI.Layout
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
}
