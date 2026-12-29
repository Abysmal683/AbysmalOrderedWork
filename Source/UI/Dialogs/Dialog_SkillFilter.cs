using System;
using RimWorld;
using UnityEngine;
using Verse;
using AbysmalOrderedWork.UI.Layout;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI
{
    /// <summary>
    /// Skill ordering filters on the shared picker standard (round 37 S44):
    /// draggable, non-resizable content-capped window, title-safe frame, zebra
    /// rows with hover border and drag-toggle behavior. No selection is needed.
    /// </summary>
    public sealed class Dialog_SkillFilter : Window
    {
        private readonly Action<bool, bool, bool, bool> apply;
        private readonly bool expertiseAvailable;
        private bool level;
        private bool passion;
        private bool expertise;
        private bool mods;
        private Vector2 scroll;
        private readonly object scrollOwner = new object();
        private bool initialSizeComputed;
        private Vector2 computedInitialSize;

        private readonly UiDragToggle dragToggle = new UiDragToggle();
        private readonly UiDragPriority windowDragPriority = new UiDragPriority();

        public Dialog_SkillFilter(bool level, bool passion, bool expertise, bool mods,
            bool expertiseAvailable, Action<bool, bool, bool, bool> apply)
        {
            this.level = level;
            this.passion = passion;
            this.expertise = expertise;
            this.mods = mods;
            this.expertiseAvailable = expertiseAvailable;
            this.apply = apply;
            doCloseX = true;
            doCloseButton = false;
            resizeable = false;
            draggable = true;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = true;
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
                    string[] labels = OptionLabels();
                    float maxLabel = UiPresetDialog.MeasureMaxLabelWidth(labels)
                        + UiSpacing.ControlHeight;
                    PresetDialogSize size = PresetDialogMetrics.PickerWindowSize(
                        labels.Length,
                        PresetDialogMetrics.PickerRowWidth(maxLabel, null), false, 0f,
                        StandardMargin, Verse.UI.screenWidth, Verse.UI.screenHeight);
                    computedInitialSize = new Vector2(size.Width, size.Height);
                }
                return computedInitialSize;
            }
        }

        private static string[] OptionLabels()
        {
            return new[]
            {
                AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Filter.Level", "Level"),
                AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Filter.Passion", "Passion"),
                AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Filter.Mods", "Include mods"),
                AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Filter.Expertise", "Expertise (VSE)")
            };
        }

        public override void DoWindowContents(Rect inRect)
        {
            windowDragPriority.Begin();
            Text.Font = GameFont.Small;
            UiPresetDialog.DrawFrame(inRect,
                AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Filter.Title", "Skill filters"),
                null, out Rect content);

            bool oldLevel = level;
            bool oldPassion = passion;
            bool oldMods = mods;
            bool oldExpertise = expertise;

            string[] labels = OptionLabels();
            bool[] values = new[] { level, passion, mods, expertise };
            bool[] disabled = new[] { false, false, false, !expertiseAvailable };

            UiScrollPane.Draw(content, ref scroll,
                PresetDialogMetrics.ListContentHeight(labels.Length), scrollOwner,
                delegate(Rect view)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        Rect row = new Rect(0f,
                            i * (PresetDialogMetrics.RowHeight + PresetDialogMetrics.RowGap),
                            view.width, PresetDialogMetrics.RowHeight);
                        UiZebra.Draw(row, i);
                        bool hovered = Mouse.IsOver(row)
                            || row.Contains(Event.current.mousePosition);
                        if (hovered)
                        {
                            UiBorder.Draw(row, UiBorderStyle.Standard, false, true);
                        }
                        windowDragPriority.BlockOver(row);
                        Rect labelRect = new Rect(
                            row.x + PresetDialogMetrics.CardInset,
                            row.y + Mathf.Max(0f,
                                (row.height - UiSpacing.ControlHeight) * 0.5f),
                            Mathf.Max(0f, row.width - PresetDialogMetrics.CardInset * 2f),
                            UiSpacing.ControlHeight);
                        // Draw checkbox with a throwaway value so the checkbox's own
                        // click does not double-toggle; the drag handler owns the state.
                        bool displayed = values[i];
                        Widgets.CheckboxLabeled(labelRect, labels[i], ref displayed, disabled[i]);
                        values[i] = dragToggle.ProcessRow(i, values[i], disabled[i], row);
                        if (!expertiseAvailable && i == 3)
                        {
                            TooltipHandler.TipRegion(row,
                                AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T(
                                    "AbysmalOrderedWork.SkillFilter.ExpertiseUnavailable",
                                    "Expertise will be enabled when the VSE adapter is active."));
                        }
                    }
                });

            level = values[0];
            passion = values[1];
            mods = values[2];
            expertise = values[3];

            dragToggle.HandleMouseUp();

            if (level != oldLevel || passion != oldPassion || mods != oldMods || expertise != oldExpertise)
            {
                apply?.Invoke(level, passion, expertise, mods);
            }

            draggable = !windowDragPriority.IsBlocked;
        }
    }
}
