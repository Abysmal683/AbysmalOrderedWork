using UnityEngine;
using RimWorld;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI.Layout
{
    /// <summary>
    /// Search field gadget with the shared inset and a placeholder tooltip.
    /// Use this instead of raw Widgets.TextField rectangles in list panels.
    /// </summary>
    public static class UiSearchField
    {
        /// <summary>
        /// Esc clears the search focus, unless another named field owns the
        /// keyboard focus (e.g. the Zone Manager inline rename field, R36 S38).
        /// </summary>
        public static bool ShouldHandleCancel(bool cancelKeyDown, string? focusedControlName)
        {
            return cancelKeyDown && string.IsNullOrEmpty(focusedControlName);
        }

        public static string Draw(Rect rect, string value, string? tooltip = null)
        {
            if (!string.IsNullOrEmpty(tooltip))
            {
                TooltipHandler.TipRegion(rect, tooltip);
            }
            if (Event.current.type == EventType.MouseDown
                && !rect.Contains(Event.current.mousePosition))
            {
                GUI.FocusControl(null);
            }
            if (Event.current.type == EventType.KeyDown
                && UiKeyBindings.IsEvent(Event.current, KeyBindingDefOf.Cancel)
                && ShouldHandleCancel(true, GUI.GetNameOfFocusedControl()))
            {
                GUI.FocusControl(null);
                Event.current.Use();
            }
            return Widgets.TextField(rect, value ?? "");
        }
    }
}
