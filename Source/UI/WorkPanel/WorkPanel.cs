using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using OrderedWork.Config;
using OrderedWork.Core;
using OrderedWork.Data;
using OrderedWork.Services;
using OrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;

namespace OrderedWork.UI
{
    /// <summary>
    /// Self-contained Work editor. It can be hosted by the current detail dialog now and
    /// by a future grid cell without changing the editor itself.
    /// </summary>
    public sealed partial class WorkPanel
    {
        private const float Gap = UiSpacing.Small;

        // R18 S3 row metrics: every fixed size is a multiple of 4 (UiSpacing).
        // Labels are centered over the whole row height so hover/selected borders
        // can never push the text toward the bottom edge.
        private const float RowInset = UiSpacing.Small;              // 8: horizontal row padding
        private const float RowHandleSize = UiSpacing.IconMedium;    // 20: drag handle glyph box
        private const float RowIndexWidth = UiSpacing.CompactRowHeight; // 20: row number column
        private const float RowLevelWidth = UiSpacing.ControlHeight; // 24: skill level column
        private const float RowActionWidth = 60f;                    // "Changed" tag column
        private const float FilterButtonWidth = 76f;
        private const float ExpertiseButtonWidth = 72f;

        private readonly Pawn pawn;
        private bool initialized;
        private readonly WorkEditorState state = new WorkEditorState();

        private List<string> workDraft
        {
            get { return state.WorkDraft; }
            set { state.WorkDraft = value ?? new List<string>(); }
        }

        private string? selectedWorkType
        {
            get { return state.SelectedWorkType; }
            set { state.SelectedWorkType = value; }
        }

        private bool giversExpanded
        {
            get { return state.GiversExpanded; }
            set { state.GiversExpanded = value; }
        }

        private Dictionary<string, List<string>> giverDrafts
        {
            get { return state.GiverDrafts; }
        }

        private Dictionary<string, List<string>> giverBaselines
        {
            get { return state.GiverBaselines; }
        }

        private Vector2 unableScroll;
        private Vector2 skillsScroll;
        private Vector2 genericStatsScroll;
        private Vector2 stackedScroll;
        private Vector2 specializedStatsScroll;
        private readonly WorkSkillFilter skillFilter = new WorkSkillFilter();
        private readonly UiDragList workList = new UiDragList();
        private readonly UiDragList giverList = new UiDragList();
        private readonly Dictionary<string, string> workTypeTooltipCache =
            new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> giverTooltipCache =
            new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> skillTooltipCache =
            new Dictionary<string, string>(StringComparer.Ordinal);
        private int skillTooltipCacheTick = -1;
        private readonly StatTooltipService statTooltips;
        private readonly object statsScrollOwner = new object();
        private readonly object genericStatsScrollOwner = new object();
        public bool IsMouseOverModule { get; private set; }
        private bool resetAllArmed;
        private float resetAllArmedUntil;

        public WorkPanel(Pawn pawn)
        {
            this.pawn = pawn;
            statTooltips = new StatTooltipService(pawn);
        }

        public void Draw(Rect area)
        {
            IsMouseOverModule = false;
            if (pawn == null || pawn.Destroyed)
            {
                Widgets.Label(area, OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Main.PawnUnavailable", "Pawn unavailable."));
                return;
            }
            EnsureInitialized();

            WorkPanelRects layout = WorkPanelLayout.Build(area, giversExpanded);
            if (layout.Stacked)
            {
                if (Mouse.IsOver(layout.WorkTypes)) IsMouseOverModule = true;
                DrawStacked(layout);
                return;
            }
            if (Mouse.IsOver(layout.WorkTypes)) IsMouseOverModule = true;
            if (Mouse.IsOver(layout.Givers)) IsMouseOverModule = true;
            if (Mouse.IsOver(layout.Metadata)) IsMouseOverModule = true;
            // R19 S1: the givers column follows the same target as the stats, so
            // hovering the work list must not clear the hover target while the
            // pointer is over the givers column (its rows stay visible/usable).
            DrawWorkTypesColumn(layout.WorkTypes, Mouse.IsOver(layout.Givers));
            DrawGiversColumn(layout.Givers);
            DrawMetadataColumn(layout.Metadata);
        }

        private void EnsureInitialized()
        {
            if (initialized)
            {
                return;
            }
            initialized = true;
            skillFilter.Load(OrderedWorkMod.Settings);
            workDraft = WorkOrderService.GetOrder(pawn) ?? new List<string>();
            // R18 S2: no auto-selection on open, so the specialized stats follow
            // hover from the first frame instead of freezing on the first work.
            selectedWorkType = null;
            state.SetHover(null);
            giverDrafts.Clear();
            giverBaselines.Clear();
            LoadAllGiverDrafts();
        }

        private void Reload()
        {
            initialized = false;
            EnsureInitialized();
        }






        private void DrawMetadataColumn(Rect rect)
        {
            UiPanel.Draw(rect, UiColors.PanelBody, DrawMetadataContent);
        }

        private void DrawMetadataContent(Rect content)
        {
            float skillsSectionHeight = WorkPanelMetrics.SkillsSectionHeight(content.height);
            Rect skillsSection = new Rect(content.x, content.y, content.width, skillsSectionHeight);
            Rect statsSection = new Rect(content.x, skillsSection.yMax + WorkPanelMetrics.MetadataSectionGap,
                content.width, WorkPanelMetrics.BaseStatsHeight(content.height));

            bool hasVse = VseExpertiseAdapter.IsAvailable;
            string skillsTitle = OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Skills.Title", "Skills");
            string skillsTip = OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Skills.TitleTip",
                "This pawn's skills, sorted and filtered for overview.");
            Rect skillsHeader = new Rect(skillsSection.x, skillsSection.y, skillsSection.width,
                WorkPanelMetrics.ModuleHeaderHeight);
            Rect filter = new Rect(skillsHeader.xMax - FilterButtonWidth, skillsHeader.y, FilterButtonWidth,
                WorkPanelMetrics.ModuleHeaderHeight);
            Rect expertiseButton = new Rect(filter.x - UiSpacing.Pad - ExpertiseButtonWidth, skillsHeader.y,
                ExpertiseButtonWidth, WorkPanelMetrics.ModuleHeaderHeight);
            float titleRight = hasVse ? expertiseButton.x : filter.x;
            Rect skillsTitleRect = new Rect(skillsHeader.x, skillsHeader.y,
                Mathf.Max(0f, titleRight - skillsHeader.x - UiSpacing.Small), skillsHeader.height);
            DrawModuleTitle(skillsTitleRect, skillsTitle, skillsTip);
            if (hasVse)
            {
                if (UiButtonBar.Button(expertiseButton, OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Skills.Expertise", "Expertise"), true,
                    OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Skills.OpenExpertise", "Open the VSE expertise interface for this pawn.")))
                {
                    VseExpertiseAdapter.OpenPanel(pawn);
                }
            }
            if (UiButtonBar.Button(filter, OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Skills.Filter", "Filter"), true,
                OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Skills.OpenFilters", "Open skill filters.")))
            {
                Find.WindowStack.Add(new Dialog_SkillFilter(
                    skillFilter.Level, skillFilter.Passion, skillFilter.Expertise, skillFilter.Mods,
                    hasVse, ApplySkillFilter));
            }
            Rect skillsBody = new Rect(skillsSection.x, skillsHeader.yMax + WorkPanelMetrics.ModuleHeaderGap,
                skillsSection.width,
                Mathf.Max(0f, skillsSection.yMax - skillsHeader.yMax - WorkPanelMetrics.ModuleHeaderGap));
            DrawTopSkills(skillsBody);
            Widgets.DrawBoxSolid(new Rect(content.x, skillsSection.yMax + UiSpacing.Pad, content.width, UiSpacing.Micro),
                UiColors.SectionSeparator);
            DrawGenericStats(statsSection);
        }

        internal static void DrawModuleTitle(Rect rect, string title, string tooltip)
        {
            DrawBoldRowText(rect, title);
            if (Mouse.IsOver(rect) && !string.IsNullOrEmpty(tooltip))
            {
                TooltipHandler.TipRegion(rect, tooltip);
            }
        }

        internal static void DrawBoldRowText(Rect row, string text)
        {
            TextAnchor previousAnchor = Text.Anchor;
            bool previousWrap = Text.WordWrap;
            GUIStyle style = Text.CurFontStyle;
            FontStyle previousStyle = style.fontStyle;
            try
            {
                style.fontStyle = FontStyle.Bold;
                Text.Anchor = TextAnchor.MiddleLeft;
                Text.WordWrap = false;
                Widgets.LabelEllipses(row, text);
            }
            finally
            {
                style.fontStyle = previousStyle;
                Text.WordWrap = previousWrap;
                Text.Anchor = previousAnchor;
            }
        }

        /// <summary>
        /// Measures a bold row label with the same font style used by
        /// <see cref="DrawBoldRowText"/> so allocation width matches the render
        /// (R45 S66: bold is wider than the normal style, notably in Spanish).
        /// </summary>
        internal static float MeasureBoldWidth(string? text)
        {
            return MeasureTextWidth(text, FontStyle.Bold);
        }

        /// <summary>
        /// Measures a row label with the normal font style used by
        /// <see cref="DrawRowText"/>.
        /// </summary>
        internal static float MeasureRowWidth(string? text)
        {
            return MeasureTextWidth(text, FontStyle.Normal);
        }

        private static float MeasureTextWidth(string? text, FontStyle fontStyle)
        {
            if (string.IsNullOrEmpty(text))
            {
                return 0f;
            }
            GUIStyle style = Text.CurFontStyle;
            FontStyle previousStyle = style.fontStyle;
            bool previousWrap = Text.WordWrap;
            try
            {
                style.fontStyle = fontStyle;
                Text.WordWrap = false;
                return Text.CalcSize(text).x;
            }
            finally
            {
                style.fontStyle = previousStyle;
                Text.WordWrap = previousWrap;
            }
        }

        /// <summary>
        /// Full row height slice for a centered row label: horizontal padding is
        /// owned by the caller, vertical centering comes from MiddleLeft anchoring
        /// over the whole row height (R18 S3).
        /// </summary>
        internal static Rect RowSlice(Rect row, float x, float width)
        {
            return new Rect(x, row.y, Mathf.Max(0f, width), row.height);
        }

        internal static void DrawRowText(Rect row, string text)
        {
            DrawCellText(row, text, TextAnchor.MiddleLeft);
        }

        internal static void DrawCellText(Rect cell, string text, TextAnchor anchor)
        {
            TextAnchor previousAnchor = Text.Anchor;
            bool previousWrap = Text.WordWrap;
            Text.Anchor = anchor;
            Text.WordWrap = false;
            Widgets.LabelEllipses(cell, text);
            Text.WordWrap = previousWrap;
            Text.Anchor = previousAnchor;
        }

        private static Rect RowHandleRect(Rect row)
        {
            return new Rect(row.xMax - RowInset - RowHandleSize,
                row.y + Mathf.Max(0f, (row.height - RowHandleSize) * 0.5f),
                RowHandleSize, RowHandleSize);
        }
















        private void DrawStacked(WorkPanelRects layout)
        {
            // Section heights come from WorkPanelLayout so the stacked mouse-over
            // rects and the scrolled content stay aligned.
            float workHeight = WorkPanelMetrics.StackedWorkHeight;
            float giversHeight = WorkPanelMetrics.StackedGiversHeight;
            float metadataHeight = WorkPanelMetrics.StackedMetadataHeight;
            float gap = WorkPanelMetrics.ModuleGap;
            Rect viewport = layout.Body;
            float trackWidth = WorkGridScrollView.Thickness;
            Rect contentViewport = new Rect(viewport.x, viewport.y,
                Mathf.Max(0f, viewport.width - trackWidth - UiSpacing.Pad), viewport.height);
            Rect track = new Rect(viewport.xMax - trackWidth, viewport.y, trackWidth, viewport.height);
            Rect view = new Rect(0f, 0f, contentViewport.width,
                workHeight + gap + giversHeight + gap + metadataHeight);
            WorkGridScrollView.HandleVertical(track, contentViewport, view, ref stackedScroll, this);
            Widgets.BeginScrollView(contentViewport, ref stackedScroll, view, false);
            try
            {
                Rect workRect = new Rect(0f, 0f, view.width, workHeight);
                Rect giversRect = new Rect(0f, workHeight + gap, view.width, giversHeight);
                DrawWorkTypesColumn(workRect, Mouse.IsOver(giversRect));
                DrawGiversColumn(giversRect);
                DrawMetadataColumn(new Rect(0f, workHeight + gap + giversHeight + gap, view.width, metadataHeight));
            }
            finally
            {
                Widgets.EndScrollView();
            }
            WorkGridScrollView.DrawVertical(track, contentViewport, view, ref stackedScroll);
        }
































        private struct SkillRow
        {
            public string Label;
            public int Level;
            public Passion Passion;
            public float XpCurrent;
            public float XpRequired;
            public float LearnFactor;
            public bool IsExpertise;
            public string Description;
        }
    }
}