using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI.Layout
{
    /// <summary>
    /// Shared paint/erase gesture for painted cell grids (scheduler hours and focus
    /// priority cells). A press with a paint button starts the gesture on that cell;
    /// dragging continues it only with the same button and only when the cell
    /// changes. Left paints, right erases (<see cref="UiDragPaintGesture"/>).
    /// Release cleanup goes through <see cref="UiDragState.CancelIfReleased"/> so a
    /// release outside the panel also ends the gesture.
    /// </summary>
    public sealed class UiPaintGesture
    {
        private readonly UiDragState drag;
        private bool active;
        private bool erase;
        private int button = UiDragPaintGesture.LeftButton;
        private int lastCell = -1;

        public UiPaintGesture(string name = "paint")
        {
            drag = new UiDragState(name, slotIndex: true);
        }

        public bool Active => active;
        public bool Erase => erase;
        public int Button => button;
        public int LastCell => lastCell;

        /// <summary>Starts a gesture on a cell. Ignores non-paint buttons and repeated presses.</summary>
        public bool TryDown(int cell, int mouseButton)
        {
            if (active || !UiDragPaintGesture.IsPaintButton(mouseButton))
            {
                return false;
            }
            active = true;
            button = mouseButton;
            erase = UiDragPaintGesture.IsErase(mouseButton);
            lastCell = cell;
            return true;
        }

        /// <summary>Continues an active gesture into a new cell with the same button.</summary>
        public bool TryDrag(int cell, int mouseButton)
        {
            if (!active || mouseButton != button || cell == lastCell)
            {
                return false;
            }
            lastCell = cell;
            return true;
        }

        /// <summary>Ends the gesture on the MouseUp frame; returns true when one was active.</summary>
        public bool End()
        {
            if (!active)
            {
                return false;
            }
            Clear();
            return true;
        }

        /// <summary>
        /// Poll every OnGUI pass: a release outside the panel never reaches MouseUp,
        /// so the gesture is mirrored into the shared drag state, which cancels on
        /// the Repaint pass once the physical button is up.
        /// </summary>
        public bool PollReleased()
        {
            if (!active)
            {
                if (drag.IsAny)
                {
                    drag.Cancel();
                }
                return false;
            }
            if (!drag.IsAny)
            {
                drag.Begin(lastCell, "cell|" + lastCell, Vector2.zero);
            }
            if (!drag.CancelIfReleased(button))
            {
                return false;
            }
            Clear();
            return true;
        }

        public void Reset()
        {
            Clear();
        }

        private void Clear()
        {
            active = false;
            erase = false;
            button = UiDragPaintGesture.LeftButton;
            lastCell = -1;
        }

        /// <summary>
        /// Handles the current IMGUI event for one painted cell and invokes
        /// <paramref name="paint"/> with the cell index and erase flag when the cell
        /// must be painted. Returns true when the event was consumed.
        /// </summary>
        public bool HandleCell(Rect cellRect, int cell, Action<int, bool>? paint)
        {
            Event? current = Event.current;
            if (current == null || paint == null || !Mouse.IsOver(cellRect))
            {
                return false;
            }
            if (current.type == EventType.MouseDown && TryDown(cell, current.button))
            {
                current.Use();
                paint(cell, erase);
                return true;
            }
            if (current.type == EventType.MouseDrag && UiDragPaintGesture.IsPaintButton(current.button))
            {
                bool started = !active && TryDown(cell, current.button);
                if (!started && !TryDrag(cell, current.button))
                {
                    return false;
                }
                current.Use();
                paint(cell, erase);
                return true;
            }
            return false;
        }
    }

    /// <summary>One option of a <see cref="UiPaintPalette"/> float menu.</summary>
    public readonly struct UiPaintSwatch
    {
        public readonly string Label;
        public readonly Color Color;

        public UiPaintSwatch(string label, Color color)
        {
            Label = label;
            Color = color;
        }
    }

    /// <summary>
    /// Shared brush palette control: color swatch plus a label button that opens a
    /// float menu with the available brushes. The scheduler passes assignments and
    /// the focus editor passes the pawn's eligible WorkTypes.
    /// </summary>
    public static class UiPaintPalette
    {
        public static void Draw(Rect rect, Color? swatch, string label, string tooltip,
            IReadOnlyList<UiPaintSwatch> options, Action<int>? onPick)
        {
            float x = rect.x;
            if (swatch.HasValue)
            {
                Widgets.DrawBoxSolid(new Rect(x, rect.y + UiSpacing.Pad, UiSpacing.IconSmall, UiSpacing.IconSmall), swatch.Value);
                x += UiSpacing.IconSmall + UiSpacing.Pad;
            }
            if (UiButtonBar.ButtonEllipsis(new Rect(x, rect.y, Mathf.Max(0f, rect.xMax - x), rect.height), label, true)
                && options != null && options.Count > 0 && onPick != null)
            {
                List<FloatMenuOption> menu = new List<FloatMenuOption>(options.Count);
                for (int i = 0; i < options.Count; i++)
                {
                    int index = i;
                    menu.Add(new FloatMenuOption(options[i].Label, delegate { onPick(index); }));
                }
                Find.WindowStack.Add(new FloatMenu(menu));
            }
            if (!string.IsNullOrEmpty(tooltip))
            {
                TooltipHandler.TipRegion(rect, tooltip);
            }
        }
    }
}
