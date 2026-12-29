using System;
using System.Reflection;
using RimWorld;
using UnityEngine;
using Verse;

namespace AbysmalOrderedWork.UI.Layout
{
    /// <summary>
    /// Shared window policy for Abysmal Ordered Work panels. Workspace panels must stay
    /// non-modal so vanilla camera pan/zoom, time speed/pause and movement keys
    /// behave exactly as they do without a panel open (S3). Small chooser,
    /// preset and confirm pickers intentionally stay modal.
    /// </summary>
    public static class UiWindowPolicy
    {
        public const bool WorkspaceAbsorbInputAroundWindow = false;
        public const bool WorkspaceCloseOnClickedOutside = false;
        public const bool WorkspaceForcePause = false;
        public const bool WorkspacePreventCameraMotion = false;
        public const bool WorkspaceFocusWhenOpened = false;

        private static readonly FieldInfo? GuardControlNameField =
            typeof(QuickSearchWidget).GetField("controlName",
                BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly Rect OffscreenGuardRect =
            new Rect(-10000f, -10000f, 240f, 24f);
        private static QuickSearchWidget? guardWidget;
        private static string? guardControlName;

        /// <summary>
        /// Applies the standard non-blocking workspace flags. Per-window
        /// resizeable/draggable/close flags are preserved.
        /// </summary>
        public static void ApplyWorkspace(Window window)
        {
            if (window == null)
            {
                return;
            }
            window.absorbInputAroundWindow = WorkspaceAbsorbInputAroundWindow;
            window.closeOnClickedOutside = WorkspaceCloseOnClickedOutside;
            window.forcePause = WorkspaceForcePause;
            window.preventCameraMotion = WorkspacePreventCameraMotion;
            window.focusWhenOpened = WorkspaceFocusWhenOpened;
        }

        /// <summary>
        /// Off-screen rect used by the vanilla <see cref="Window.CommonSearchWidget"/>
        /// focus bridge. Returning the shared widget only while a text field owns
        /// keyboard focus makes vanilla key bindings skip camera/time keys without
        /// a Harmony patch or a polling loop.
        /// </summary>
        internal static Rect FocusGuardRect => OffscreenGuardRect;

        /// <summary>
        /// Vanilla focus bridge for workspace panels: the shared QuickSearchWidget
        /// reports the currently focused text control while a text field owns the
        /// keyboard, so vanilla key bindings ignore movement/time keys while typing.
        /// </summary>
        internal static QuickSearchWidget? FocusGuard
        {
            get
            {
                if (GuardControlNameField == null || GUIUtility.keyboardControl == 0)
                {
                    return null;
                }
                Event? current = Event.current;
                if (current != null && current.type == EventType.KeyDown
                    && current.keyCode == KeyCode.Escape)
                {
                    // Let Cancel reach the window/inline-rename handler as before.
                    return null;
                }
                if (guardWidget == null)
                {
                    guardWidget = new QuickSearchWidget();
                    guardControlName = null;
                }
                string focused = GUI.GetNameOfFocusedControl() ?? "";
                if (!string.Equals(focused, guardControlName, StringComparison.Ordinal))
                {
                    GuardControlNameField.SetValue(guardWidget, focused);
                    guardControlName = focused;
                }
                return guardWidget;
            }
        }
    }
}
