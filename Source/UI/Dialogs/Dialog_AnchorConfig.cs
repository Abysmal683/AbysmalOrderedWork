using System;
using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Data;
using AbysmalOrderedWork.Localization;
using AbysmalOrderedWork.Services;
using AbysmalOrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI
{
    internal sealed class Dialog_AnchorConfig : Window
    {
        private readonly Thing anchor;
        private readonly bool wasActivated;
        private readonly int originalRadius;
        private readonly List<string> originalWorkTypes;
        private int draftRadius;
        private List<string> draftWorkTypes;
        private string search = "";
        private Vector2 scroll;
        private bool applied;
        private readonly UiDragPriority windowDragPriority = new UiDragPriority();
        private readonly UiDragToggle dragToggle = new UiDragToggle();

        public Dialog_AnchorConfig(Thing anchor, bool wasActivated)
        {
            this.anchor = anchor;
            this.wasActivated = wasActivated;
            DressingAnchorSettings? settings = DressingAnchorService.Get(anchor);
            originalRadius = settings?.radius ?? 0;
            originalWorkTypes = settings?.workTypes != null
                ? new List<string>(settings.workTypes)
                : new List<string>();
            // An anchor with an empty WorkType list applies to every WorkType, so
            // the draft starts with every WorkType selected.
            bool emptyMeansAll = settings != null
                && (settings.workTypes == null || settings.workTypes.Count == 0);
            draftRadius = originalRadius;
            draftWorkTypes = emptyMeansAll
                ? AllWorkTypeNames()
                : new List<string>(originalWorkTypes);
            doCloseX = true;
            draggable = true;
            closeOnAccept = true;
            closeOnCancel = true;
            UiWindowPolicy.ApplyWorkspace(this);
            optionalTitle = T("AbysmalOrderedWork.Equipment.DressingAnchorConfigTitle",
                "Dressing anchor configuration");
        }

        private const float MinWindowWidth = 320f;
        private const float MinWindowHeight = 360f;

        public override Vector2 InitialSize
        {
            get
            {
                PanelWindowSize size = PanelSizeRules.ClampWindowSize(520f, 640f,
                    MinWindowWidth, MinWindowHeight, Verse.UI.screenWidth,
                    Verse.UI.screenHeight, PresetDialogMetrics.ScreenMargin);
                return new Vector2(size.Width, size.Height);
            }
        }

        public override QuickSearchWidget? CommonSearchWidget => UiWindowPolicy.FocusGuard;

        protected override Rect QuickSearchWidgetRect(Rect winRect, Rect inRect)
        {
            return UiWindowPolicy.FocusGuardRect;
        }

        public override void DoWindowContents(Rect inRect)
        {
            DressingAnchorSettings? settings = DressingAnchorService.Get(anchor);
            if (settings == null)
            {
                Close();
                return;
            }

            dragToggle.HandleMouseUp();

            int defaultRadius = AbysmalOrderedWorkMod.Settings?.equipmentSearchRadius
                ?? AbysmalOrderedWorkSettings.DefaultEquipmentSearchRadius;
            int shownRadius = draftRadius > 0 ? draftRadius : defaultRadius;
            Rect sliderRect = new Rect(inRect.x, inRect.y + UiSpacing.Micro, inRect.width, UiSpacing.ControlHeight);
            int nextRadius = Mathf.RoundToInt(Widgets.HorizontalSlider(
                sliderRect,
                shownRadius,
                UiSpacing.Pad,
                80f,
                true,
                string.Format(
                    T("AbysmalOrderedWork.Equipment.DressingAnchorRadiusSlider",
                        "Search radius: {0}"),
                    shownRadius)));
            if (nextRadius != shownRadius)
            {
                draftRadius = nextRadius;
            }
            // Live preview while the draft is open; PostClose restores on cancel.
            settings.radius = draftRadius;

            Rect searchRect = new Rect(inRect.x, sliderRect.yMax + UiSpacing.Pad,
                inRect.width - 90f, 26f);
            search = UiSearchField.Draw(searchRect, search,
                T("AbysmalOrderedWork.Equipment.DressingAnchorWorkTypesSearch",
                    "Search WorkTypes."));
            List<string> allWorkTypeNames = AllWorkTypeNames();
            bool allSelected = allWorkTypeNames.Count > 0 && allWorkTypeNames.All(n => draftWorkTypes.Contains(n));
            Rect toggleAllRect = new Rect(searchRect.xMax + UiSpacing.Pad, searchRect.y, 86f, 26f);
            if (Widgets.ButtonText(toggleAllRect, allSelected
                ? T("AbysmalOrderedWork.Equipment.DressingAnchorToggleNone", "None")
                : T("AbysmalOrderedWork.Equipment.DressingAnchorToggleAll", "All")))
            {
                if (allSelected)
                {
                    draftWorkTypes.Clear();
                }
                else
                {
                    draftWorkTypes = new List<string>(allWorkTypeNames);
                }
            }
            Rect listRect = new Rect(inRect.x, searchRect.yMax + UiSpacing.RowPadding,
                inRect.width,
                Mathf.Max(0f, inRect.height - searchRect.yMax - 74f));
            windowDragPriority.Begin();
            windowDragPriority.BlockOver(listRect);
            Widgets.DrawBoxSolid(listRect, UiColors.PanelBody);
            DrawWorkTypes(listRect, settings);
            draggable = !windowDragPriority.IsBlocked;

            Rect buttons = new Rect(inRect.x, inRect.yMax - 40f,
                inRect.width, 30f);
            float buttonWidth = (buttons.width - UiSpacing.RowPadding) / UiSpacing.Micro;
            if (Widgets.ButtonText(
                new Rect(buttons.x, buttons.y, buttonWidth, 30f),
                T("AbysmalOrderedWork.Equipment.DressingAnchorAccept", "Accept")))
            {
                if (draftWorkTypes.Count == 0)
                {
                    Messages.Message(
                        T("AbysmalOrderedWork.Equipment.DressingAnchorRequireConfig",
                            "Select at least one WorkType."),
                        MessageTypeDefOf.RejectInput,
                        false);
                }
                else
                {
                    Apply(settings);
                }
            }
            if (Widgets.ButtonText(
                new Rect(buttons.x + buttonWidth + UiSpacing.RowPadding, buttons.y,
                    buttonWidth, 30f),
                T("AbysmalOrderedWork.Equipment.DressingAnchorDefault", "Default")))
            {
                draftRadius = 0;
                draftWorkTypes = AllWorkTypeNames();
                settings.radius = 0;
                settings.workTypes = new List<string>(draftWorkTypes);
                applied = true;
                Close();
            }
        }

        public override void PostClose()
        {
            if (applied)
            {
                return;
            }
            DressingAnchorSettings? settings = DressingAnchorService.Get(anchor);
            if (settings != null)
            {
                settings.radius = originalRadius;
                settings.workTypes = new List<string>(originalWorkTypes);
            }
            if (wasActivated && DressingAnchorService.IsAnchor(anchor))
            {
                DressingAnchorService.Toggle(anchor);
            }
        }

        private void DrawWorkTypes(Rect listRect, DressingAnchorSettings settings)
        {
            List<WorkTypeDef> all = DefDatabase<WorkTypeDef>.AllDefsListForReading
                .OrderBy(def => def.labelShort, StringComparer.OrdinalIgnoreCase)
                .ThenBy(def => def.defName, StringComparer.Ordinal)
                .ToList();
            string term = (search ?? "").Trim();
            List<WorkTypeDef> matches = all
                .Where(def => Matches(def, term))
                .ToList();
            if (matches.Count == 0)
            {
                Widgets.Label(listRect, T("AbysmalOrderedWork.Equipment.DressingAnchorWorkTypesNoMatches",
                    "No WorkTypes match."));
                return;
            }

            float contentHeight = matches.Count * 26f + UiSpacing.Small;
            UiScrollPane.Draw(listRect, ref scroll, contentHeight, this,
                delegate(Rect view)
                {
                    UiRows rows = new UiRows(view, 26f, 0f);
                    bool zebra = false;
                    int rowIndex = 0;
                    foreach (WorkTypeDef def in matches)
                    {
                        Rect row = rows.Next();
                        int index = rowIndex++;
                        bool selected = draftWorkTypes.Contains(def.defName);
                        if (zebra)
                        {
                            Widgets.DrawBoxSolid(row, UiColors.RowZebra);
                        }
                        zebra = !zebra;
                        if (Mouse.IsOver(row))
                        {
                            Widgets.DrawHighlight(row);
                            UiBorder.Draw(row);
                        }

                        bool next = selected;
                        bool updated = dragToggle.ProcessRow(index, selected, false, row);
                        if (updated != selected)
                        {
                            SetDraftSelected(all, def.defName, updated);
                        }

                        Widgets.Checkbox(new Vector2(row.x + UiSpacing.Pad, row.y + UiSpacing.Pad),
                            ref next, UiSpacing.XLarge);
                        Widgets.Label(new Rect(row.x + 28f, row.y + UiSpacing.Pad,
                            Mathf.Max(0f, row.width - 32f), 22f),
                            def.labelShort);
                    }
                }, true, 0f);
        }

        private void SetDraftSelected(List<WorkTypeDef> all, string defName,
            bool selected)
        {
            HashSet<string> selectedNames = new HashSet<string>(
                draftWorkTypes, StringComparer.Ordinal);
            if (selected)
            {
                selectedNames.Add(defName);
            }
            else
            {
                selectedNames.Remove(defName);
            }
            draftWorkTypes = all.Where(def => selectedNames.Contains(def.defName))
                .Select(def => def.defName)
                .ToList();
        }

        private void Apply(DressingAnchorSettings settings)
        {
            settings.radius = draftRadius;
            settings.workTypes = new List<string>(draftWorkTypes);
            applied = true;
            Close();
        }

        private static List<string> AllWorkTypeNames()
        {
            return DefDatabase<WorkTypeDef>.AllDefsListForReading
                .Select(def => def.defName)
                .ToList();
        }

        private static bool Matches(WorkTypeDef def, string term)
        {
            if (string.IsNullOrEmpty(term))
            {
                return true;
            }
            string haystack = def.labelShort + " " + def.label + " " + def.defName;
            return haystack.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string T(string key, string fallback)
        {
            return AbysmalOrderedWorkText.T(key, fallback);
        }
    }
}
