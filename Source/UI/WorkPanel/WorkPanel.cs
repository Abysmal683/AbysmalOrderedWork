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
        private const float RowHeight = 24f;
        private const float HeaderHeight = 32f;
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
            if (Mouse.IsOver(layout.Header)) IsMouseOverModule = true;
            DrawHeader(layout.Header);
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
            Widgets.DrawBoxSolid(rect, UiColors.PanelBody);
            float innerWidth = Mathf.Max(0f, rect.width - UiSpacing.RowPadding * 2f);
            float innerHeight = Mathf.Max(0f, rect.height - UiSpacing.RowPadding * 2f);
            float skillsHeight = Mathf.Clamp(innerHeight * 0.58f, 152f, 420f);
            Rect skills = new Rect(rect.x + UiSpacing.RowPadding, rect.y + UiSpacing.RowPadding, innerWidth, skillsHeight);
            Rect stats = new Rect(rect.x + UiSpacing.RowPadding, skills.yMax + UiSpacing.RowPadding, innerWidth,
                Mathf.Max(0f, innerHeight - skillsHeight - UiSpacing.RowPadding));

            bool hasVse = VseExpertiseAdapter.IsAvailable;
            string skillsTitle = OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Skills.Title", "Skills");
            Rect filter = new Rect(skills.xMax - FilterButtonWidth, skills.y, FilterButtonWidth, UiSpacing.CompactRowHeight);
            Rect expertiseButton = new Rect(filter.x - UiSpacing.Pad - ExpertiseButtonWidth, skills.y,
                ExpertiseButtonWidth, UiSpacing.CompactRowHeight);
            float titleRight = hasVse ? expertiseButton.x : filter.x;
            Rect skillsTitleRect = new Rect(skills.x, skills.y,
                Mathf.Max(0f, titleRight - skills.x - UiSpacing.Small), UiSpacing.CompactRowHeight);
            DrawRowText(skillsTitleRect, skillsTitle);
            if (Mouse.IsOver(skillsTitleRect)) TooltipHandler.TipRegion(skillsTitleRect, skillsTitle);
            if (hasVse)
            {
                if (Widgets.ButtonText(expertiseButton, OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Skills.Expertise", "Expertise")))
                {
                    VseExpertiseAdapter.OpenPanel(pawn);
                }
                TooltipHandler.TipRegion(expertiseButton, OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Skills.OpenExpertise", "Open the VSE expertise interface for this pawn."));
            }
            if (Widgets.ButtonText(filter, OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Skills.Filter", "Filter")))
            {
                Find.WindowStack.Add(new Dialog_SkillFilter(
                    skillFilter.Level, skillFilter.Passion, skillFilter.Expertise, skillFilter.Mods,
                    hasVse, ApplySkillFilter));
            }
            TooltipHandler.TipRegion(filter, OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Skills.OpenFilters", "Open skill filters."));
            DrawTopSkills(skills);
            Widgets.DrawBoxSolid(new Rect(rect.x + UiSpacing.RowPadding, skills.yMax + UiSpacing.Micro, innerWidth, UiSpacing.Micro),
                UiColors.SectionSeparator);
            DrawGenericStats(stats);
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
            // Section heights mirror WorkPanelLayout.Build so the stacked mouse-over
            // rects and the scrolled content stay aligned.
            const float workHeight = 330f;
            const float giversHeight = 260f;
            const float metadataHeight = 300f;
            const float gap = UiSpacing.Small;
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
                Widgets.DrawBoxSolid(new Rect(0f, workHeight + UiSpacing.Pad, view.width, UiSpacing.Micro), UiColors.SectionSeparator);
                DrawGiversColumn(giversRect);
                Widgets.DrawBoxSolid(new Rect(0f, workHeight + gap + giversHeight + UiSpacing.Pad, view.width, UiSpacing.Micro), UiColors.SectionSeparator);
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