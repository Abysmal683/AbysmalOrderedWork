using System;
using System.Collections.Generic;
using System.Reflection;
using System.Linq;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI
{
    /// <summary>
    /// Advanced per-pawn panel. Sections share the pawn header and expose schedule,
    /// zone and equipment editing without replacing vanilla tabs.
    /// </summary>
    public partial class Dialog_WorkControlDetails : Window
    {
        private enum DetailTab
        {
            Work,
            Schedule,
            Equipment
        }

        private Pawn pawn;
        private bool syncingDetailSelection;
        private List<Pawn> detailPawns = new List<Pawn>();
        private int detailPawnIndex;
        private DetailTab detailTab;
        private Vector2 detailTabScroll;
        private readonly UiDragPriority windowDragPriority = new UiDragPriority();
        private WorkPanel? workPanel;

        public Dialog_WorkControlDetails(Pawn pawn)
        {
            this.pawn = pawn;
            detailPawns = BuildDetailPawnList(pawn);
            detailPawnIndex = Mathf.Max(0, detailPawns.IndexOf(pawn));
            doCloseX = true;
            doCloseButton = false;
            resizeable = true;
            draggable = false;
            UiWindowPolicy.ApplyWorkspace(this);
        }

        /// <summary>Opens this pawn's detail window directly on the Equipment tab.</summary>
        public static void OpenEquipment(Pawn pawn)
        {
            if (pawn == null || pawn.Destroyed)
            {
                return;
            }
            Dialog_WorkControlDetails dialog = new Dialog_WorkControlDetails(pawn);
            dialog.detailTab = DetailTab.Equipment;
            Find.WindowStack.Add(dialog);
        }


        public override Vector2 InitialSize
        {
            get
            {
                PanelWindowSize size = PanelSizeRules.ClampWindowSize(
                    ScheduleTabMetrics.DefaultWindowWidth,
                    ScheduleTabMetrics.DefaultWindowHeight,
                    ScheduleTabMetrics.MinWindowWidth,
                    ScheduleTabMetrics.MinWindowHeight,
                    Verse.UI.screenWidth, Verse.UI.screenHeight,
                    PresetDialogMetrics.ScreenMargin);
                return new Vector2(size.Width, size.Height);
            }
        }

        private static Vector2 EffectiveMinSize()
        {
            PanelWindowSize size = PanelSizeRules.ClampWindowSize(
                ScheduleTabMetrics.MinWindowWidth, ScheduleTabMetrics.MinWindowHeight,
                ScheduleTabMetrics.MinWindowWidth, ScheduleTabMetrics.MinWindowHeight,
                Verse.UI.screenWidth, Verse.UI.screenHeight,
                PresetDialogMetrics.ScreenMargin);
            return new Vector2(size.Width, size.Height);
        }

        public override QuickSearchWidget? CommonSearchWidget => UiWindowPolicy.FocusGuard;

        protected override Rect QuickSearchWidgetRect(Rect winRect, Rect inRect)
        {
            return UiWindowPolicy.FocusGuardRect;
        }

        private bool resizerConfigured;

        private void ConfigureResizer()
        {
            if (resizerConfigured)
            {
                return;
            }
            FieldInfo? field = typeof(Window).GetField("resizer", BindingFlags.Instance | BindingFlags.NonPublic);
            WindowResizer? resizer = field != null ? field.GetValue(this) as WindowResizer : null;
            if (resizer != null)
            {
                resizer.minWindowSize = EffectiveMinSize();
                resizerConfigured = true;
            }
        }

        private Vector2 lastWindowSize;

        private void EnforceMinimumWindowSize()
        {
            ConfigureResizer();
            Vector2 min = EffectiveMinSize();
            if (!resizerConfigured)
            {
                if (windowRect.width < min.x) windowRect.width = min.x;
                if (windowRect.height < min.y) windowRect.height = min.y;
            }
            if (lastWindowSize != windowRect.size)
            {
                Widgets.mouseOverScrollViewStack.Clear();
                lastWindowSize = windowRect.size;
            }
        }

        public override void PreOpen()
        {
            base.PreOpen();
            GUI.FocusControl(null);
            ConfigureResizer();
        }

        public override void DoWindowContents(Rect inRect)
        {
            EnforceMinimumWindowSize();
            windowDragPriority.Begin();
            draggable = false;
            SyncDetailPawnToWorldSelection();
            if (workPanel == null && pawn != null)
            {
                workPanel = new WorkPanel(pawn);
            }
            if (pawn == null || pawn.Destroyed)
            {
                Widgets.Label(inRect, AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Main.PawnUnavailable", "Pawn unavailable."));
                return;
            }
            ScheduleTabMetrics.SetZoneSystemVisible(
                AbysmalOrderedWorkSettings.ZoneSystemEnabled);

            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(0f, 0f, inRect.width - 160f, 30f), PawnLabel(pawn));
            DrawPawnNavigation(inRect);
            // Panel lock removed: drag is now suppressed only when the pointer is over a module.
            if (workPanel == null && pawn != null)
            {
                workPanel = new WorkPanel(pawn);
            }
            Text.Font = GameFont.Small;

            Rect tabRow = new Rect(0f, 64f, inRect.width, UiSpacing.RowHeight);
            List<DetailTab> tabs = new List<DetailTab>
            {
                DetailTab.Work,
                DetailTab.Schedule
            };
            if (AbysmalOrderedWorkMod.Settings == null || AbysmalOrderedWorkMod.Settings.equipmentEnabled)
            {
                tabs.Add(DetailTab.Equipment);
            }
            if (!tabs.Contains(detailTab))
            {
                detailTab = DetailTab.Work;
            }
            string[] tabLabels = tabs.Select(tab => tab switch
            {
                DetailTab.Work => AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Tab.Work", "Work"),
                DetailTab.Schedule => AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Schedule.Title", "Schedule"),
                _ => AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Tab.Equipment", "Equipment")
            }).ToArray();
            int selectedTabIndex = Mathf.Max(0, tabs.IndexOf(detailTab));
            OrderedTabStrip.Draw(tabRow, tabLabels, selectedTabIndex,
                delegate(int index)
                {
                    detailTab = tabs[index];
                    detailTabScroll = Vector2.zero;
                });

            Rect content = new Rect(UiSpacing.MediumLarge, tabRow.yMax + UiSpacing.Small,
                inRect.width - UiSpacing.MediumLarge * 2f,
                Mathf.Max(0f, inRect.yMax - tabRow.yMax - UiSpacing.Small - UiSpacing.MediumLarge));

            switch (detailTab)
            {
                case DetailTab.Work:
                    workPanel?.Draw(content);
                    if (workPanel != null && workPanel.IsMouseOverModule)
                    {
                        windowDragPriority.Block();
                    }
                    break;
                case DetailTab.Schedule:
                    windowDragPriority.BlockOver(content);
                    DrawScrollableTab(content, DrawScheduleTab,
                        ScheduleTabMetrics.MinContentWidth, ScheduleTabMetrics.MinContentHeight);
                    break;
                case DetailTab.Equipment:
                    DrawEquipmentTab(content);
                    break;
                default:
                    workPanel?.Draw(content);
                    break;
            }
            draggable = !windowDragPriority.IsBlocked && !assignedSetDrag.IsAny;
        }

        private static List<Pawn> BuildDetailPawnList(Pawn? current)
        {
            List<Pawn> result = new List<Pawn>();
            try
            {
                if (Find.ColonistBar != null)
                {
                    foreach (Pawn pawn in Find.ColonistBar.GetColonistsInOrder())
                    {
                        if (IsDetailColonist(pawn))
                        {
                            result.Add(pawn);
                        }
                    }
                }
            }
            catch (Exception)
            {
                result.Clear();
            }
            if (result.Count == 0 && Find.CurrentMap != null)
            {
                result.AddRange(Find.CurrentMap.mapPawns.FreeColonists.Where(p => p != null && !p.Dead));
            }
            if (current != null && !result.Contains(current))
            {
                result.Add(current);
            }
            return result;
        }

        private static bool IsDetailColonist(Pawn? candidate)
        {
            return candidate != null && !candidate.Dead && candidate.IsFreeColonist && candidate.Spawned;
        }

        private void SyncDetailPawnToWorldSelection()
        {
            if (syncingDetailSelection)
            {
                return;
            }
            List<object>? selectedObjects = Find.Selector.SelectedObjects;
            int selectedCount = selectedObjects != null ? selectedObjects.Count : 0;
            Pawn? selectedPawn = Find.Selector.SingleSelectedThing as Pawn;
            if (!DetailSelectionSyncRules.ShouldFollowSelection(
                    syncingDetailSelection,
                    selectedCount,
                    selectedPawn != null,
                    IsDetailColonist(selectedPawn),
                    ReferenceEquals(selectedPawn, pawn)))
            {
                return;
            }
            ApplyPawn(selectedPawn!, selectWorld: false);
        }

        private void DrawPawnNavigation(Rect inRect)
        {
            GameFont previousFont = Text.Font;
            try
            {
                Text.Font = GameFont.Small;
                string findLabel = AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T(
                    "AbysmalOrderedWork.Main.Find", "Find");
                float findWidth = DetailsHeaderMetrics.FindButtonWidth(
                    UiPresetDialog.MeasureTextWidth(findLabel, GameFont.Small));
                float stepWidth = DetailsHeaderMetrics.StepButtonWidth(Mathf.Max(
                    UiPresetDialog.MeasureTextWidth("<", GameFont.Small),
                    UiPresetDialog.MeasureTextWidth(">", GameFont.Small)));
                float height = DetailsHeaderMetrics.NavigationHeight;
                float rightEdge = inRect.xMax - DetailsHeaderMetrics.RightInset;
                Rect right = new Rect(rightEdge - stepWidth, 0f, stepWidth, height);
                Rect left = new Rect(right.x - DetailsHeaderMetrics.StepGap - stepWidth,
                    0f, stepWidth, height);
                Rect search = new Rect(left.x - DetailsHeaderMetrics.SearchStepGap - findWidth,
                    0f, findWidth, height);
                if (Widgets.ButtonText(search, findLabel))
                {
                    Find.WindowStack.Add(new Dialog_PawnPicker(detailPawns, SetPawn));
                }
                if (Widgets.ButtonText(left, "<"))
                {
                    StepPawn(-1);
                }
                if (Widgets.ButtonText(right, ">"))
                {
                    StepPawn(1);
                }
                string hotkeyFormat = AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T(
                    "AbysmalOrderedWork.Main.HotkeyTip", "{0} (hotkey: {1})");
                string previousTooltip = DetailNavigationTooltipRules.FormatTooltip(
                    AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Main.Previous", "Previous colonist"),
                    hotkeyFormat,
                    UiKeyBindings.BoundKeyLabel(KeyBindingDefOf.PreviousColonist));
                string nextTooltip = DetailNavigationTooltipRules.FormatTooltip(
                    AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Main.Next", "Next colonist"),
                    hotkeyFormat,
                    UiKeyBindings.BoundKeyLabel(KeyBindingDefOf.NextColonist));
                TooltipHandler.TipRegion(left, previousTooltip);
                TooltipHandler.TipRegion(right, nextTooltip);
                TooltipHandler.TipRegion(search, AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Main.SearchTip", "Search another colonist without closing details"));
            }
            finally
            {
                Text.Font = previousFont;
            }
        }

        private void StepPawn(int delta)
        {
            if (detailPawns == null || detailPawns.Count == 0)
            {
                return;
            }
            int next = (detailPawnIndex + delta + detailPawns.Count) % detailPawns.Count;
            SetPawn(detailPawns[next]);
        }

        private void SetPawn(Pawn selected)
        {
            ApplyPawn(selected, selectWorld: true);
        }

        private void ApplyPawn(Pawn selected, bool selectWorld)
        {
            if (selected == null || selected == pawn || selected.Dead)
            {
                return;
            }
            pawn = selected!;
            detailPawns = BuildDetailPawnList(pawn);
            detailPawnIndex = Mathf.Max(0, detailPawns.IndexOf(pawn));
            workPanel = null;
            ResetScheduleEditor();
            ResetFocusEditor();
            ResetEquipmentViewState();
            detailZoneMap = null;
            detailZoneInitialized = false;
            detailZoneMissing = false;
            detailZoneResetArmed = false;
            detailZoneResetUntil = 0f;
            detailTabScroll = Vector2.zero;
            if (!selectWorld)
            {
                return;
            }
            syncingDetailSelection = true;
            try
            {
                Find.Selector.ClearSelection();
                Find.Selector.Select(pawn, true, false);
            }
            finally
            {
                syncingDetailSelection = false;
            }
        }
        private void DrawScrollableTab(Rect content, System.Action<Rect> draw, float minWidth, float minHeight)
        {
            UiScrollPane.Draw(content, ref detailTabScroll, minHeight, this,
                delegate(Rect view) { draw(view); }, contentWidth: minWidth);
        }


        private static string PawnLabel(Pawn pawn)
        {
            string label = pawn.NameFullColored;
            return string.IsNullOrEmpty(label) ? pawn.LabelShort : label;
        }
    }
}
