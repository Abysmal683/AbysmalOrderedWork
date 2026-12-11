using System;
using RimWorld;
using UnityEngine;
using Verse;
using OrderedWork.UI.Layout;

namespace OrderedWork.UI
{
    /// <summary>Small checkbox menu for the skill ordering filters.</summary>
    public sealed class Dialog_SkillFilter : Window
    {
        private readonly Action<bool, bool, bool, bool> apply;
        private readonly bool expertiseAvailable;
        private bool level;
        private bool passion;
        private bool expertise;
        private bool mods;

        private bool dragging;
        private bool dragValue;
        private int lastDragIndex = -1;

        private bool windowDragBlocked;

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
        }

        public override Vector2 InitialSize
        {
            get { return new Vector2(270f, 210f); }
        }

        public override void DoWindowContents(Rect inRect)
        {
            windowDragBlocked = false;
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(0f, 0f, inRect.width, 28f), OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Filter.Title", "Skill filters"));
            Text.Font = GameFont.Small;

            bool oldLevel = level;
            bool oldPassion = passion;
            bool oldMods = mods;
            bool oldExpertise = expertise;

            string[] labels = new[]
            {
                OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Filter.Level", "Level"),
                OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Filter.Passion", "Passion"),
                OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Filter.Mods", "Include mods"),
                OrderedWork.Localization.OrderedWorkText.T("OrderedWork.Filter.Expertise", "Expertise (VSE)")
            };
            bool[] values = new[] { level, passion, mods, expertise };
            bool[] disabled = new[] { false, false, false, !expertiseAvailable };

            float y = 38f;
            const float rowH = 24f;
            Rect optionsRect = new Rect(8f, 38f, inRect.width - 16f, 4 * (rowH + 4f));
            Widgets.DrawBoxSolid(optionsRect, UiColors.PanelBody);
            for (int i = 0; i < 4; i++)
            {
                Rect row = new Rect(8f, y, inRect.width - 16f, rowH);
                if (i % 2 == 1)
                {
                    Widgets.DrawBoxSolid(row, UiColors.RowZebra);
                }
                if (Mouse.IsOver(row))
                {
                    windowDragBlocked = true;
                }

                // Draw checkbox with a throwaway value so the checkbox's own
                // click does not double-toggle; the drag handler owns the state.
                bool displayed = values[i];
                Widgets.CheckboxLabeled(row, labels[i], ref displayed, disabled[i]);
                if (Mouse.IsOver(row))
                {
                    Widgets.DrawHighlight(row);
                }

                if (Event.current.type == EventType.MouseDown && Event.current.button == 0 && Mouse.IsOver(row) && !disabled[i])
                {
                    dragging = true;
                    dragValue = !values[i];
                    lastDragIndex = i;
                    values[i] = dragValue;
                    Event.current.Use();
                }
                else if (dragging && lastDragIndex != i && Mouse.IsOver(row) && !disabled[i])
                {
                    lastDragIndex = i;
                    values[i] = dragValue;
                }

                if (!expertiseAvailable && i == 3)
                {
                    TooltipHandler.TipRegion(row,
                        OrderedWork.Localization.OrderedWorkText.T("OrderedWork.SkillFilter.ExpertiseUnavailable", "Expertise will be enabled when the VSE adapter is active."));
                }

                y += rowH + 4f;
            }

            level = values[0];
            passion = values[1];
            mods = values[2];
            expertise = values[3];

            if (Event.current.type == EventType.MouseUp)
            {
                dragging = false;
                lastDragIndex = -1;
            }

            if (level != oldLevel || passion != oldPassion || mods != oldMods || expertise != oldExpertise)
            {
                apply?.Invoke(level, passion, expertise, mods);
            }

            draggable = !windowDragBlocked;
        }
    }
}
