using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using AbysmalOrderedWork.Config;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Localization;
using AbysmalOrderedWork.Services;
using AbysmalOrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI
{
    /// <summary>
    /// Map zone manager: manages the live Home and allowed areas of the selected
    /// map and the shared/per-map safe-zone list. Selecting a row never assigns
    /// anything to a pawn; pawn assignment stays in the details Zone module.
    /// The window skeleton and shared state live here; the zone list, safe-zone
    /// section and map/zone actions live in the partial files.
    /// </summary>
    public sealed partial class Dialog_ZoneManager : Window
    {
        private Map? selectedMap;
        private string search = "";
        private string? selectedKey;
        private string? inlineRenameKey;
        private string inlineRenameText = "";
        private bool inlineRenameFocusPending;
        private Vector2 listScroll;
        private readonly object listScrollOwner = new object();
        private bool followMapView;
        private bool minimized;
        private Rect minimizedRestoreRect;
        private Designator? minimizedDesignator;
        private string minimizedLabel = "";
        private bool resizerConfigured;
        private Vector2 lastWindowSize;
        private bool blockWindowDrag;
        private Area? previewArea;

        public Dialog_ZoneManager(Map? map = null)
        {
            selectedMap = map ?? Find.CurrentMap;
            doCloseX = true;
            doCloseButton = false;
            resizeable = true;
            draggable = true;
            closeOnCancel = true;
            doWindowBackground = true;
            drawShadow = true;
            UiWindowPolicy.ApplyWorkspace(this);
        }

        public override Vector2 InitialSize
        {
            get
            {
                PanelWindowSize size = PanelSizeRules.ClampWindowSize(
                    ZoneManagerMetrics.DefaultWindowWidth,
                    ZoneManagerMetrics.DefaultWindowHeight,
                    ZoneManagerMetrics.MinWindowWidth,
                    ZoneManagerMetrics.MinWindowHeight,
                    Verse.UI.screenWidth, Verse.UI.screenHeight,
                    PresetDialogMetrics.ScreenMargin);
                return new Vector2(size.Width, size.Height);
            }
        }

        private static Vector2 EffectiveMinSize()
        {
            PanelWindowSize size = PanelSizeRules.ClampWindowSize(
                ZoneManagerMetrics.MinWindowWidth, ZoneManagerMetrics.MinWindowHeight,
                ZoneManagerMetrics.MinWindowWidth, ZoneManagerMetrics.MinWindowHeight,
                Verse.UI.screenWidth, Verse.UI.screenHeight,
                PresetDialogMetrics.ScreenMargin);
            return new Vector2(size.Width, size.Height);
        }

        public override QuickSearchWidget? CommonSearchWidget => UiWindowPolicy.FocusGuard;

        protected override Rect QuickSearchWidgetRect(Rect winRect, Rect inRect)
        {
            return UiWindowPolicy.FocusGuardRect;
        }

        public override void PreOpen()
        {
            base.PreOpen();
            GUI.FocusControl(null);
            ConfigureResizer();
        }

        /// <summary>
        /// R39: Enter while the inline rename field is focused commits the rename
        /// and consumes the event so the window does not accept/close.
        /// </summary>
        public override void OnAcceptKeyPressed()
        {
            if (!string.IsNullOrEmpty(inlineRenameKey) && IsInlineRenameFocused())
            {
                CommitInlineRename(ResolveInlineRenameArea());
                if (Event.current != null && Event.current.type == EventType.KeyDown)
                {
                    Event.current.Use();
                }
                return;
            }
            base.OnAcceptKeyPressed();
        }

        public override void OnCancelKeyPressed()
        {
            if (minimized)
            {
                return;
            }
            if (UiPresetDialog.CancelKeyCancelsInlineEdit(
                !string.IsNullOrEmpty(inlineRenameKey), IsInlineRenameFocused()))
            {
                CancelInlineRename();
                if (Event.current != null && Event.current.type == EventType.KeyDown)
                {
                    Event.current.Use();
                }
                return;
            }
            // R41 S55: Esc clears the zone selection before closing the window.
            if (!string.IsNullOrEmpty(selectedKey))
            {
                selectedKey = null;
                inlineRenameKey = null;
                if (Event.current != null && Event.current.type == EventType.KeyDown)
                {
                    Event.current.Use();
                }
                return;
            }
            base.OnCancelKeyPressed();
        }

        private void ConfigureResizer()
        {
            if (resizerConfigured)
            {
                return;
            }
            FieldInfo? field = typeof(Window).GetField("resizer",
                BindingFlags.Instance | BindingFlags.NonPublic);
            WindowResizer? resizer = field != null ? field.GetValue(this) as WindowResizer : null;
            if (resizer != null)
            {
                resizer.minWindowSize = EffectiveMinSize();
                resizerConfigured = true;
            }
        }

        private void EnforceMinimumWindowSize()
        {
            ConfigureResizer();
            Vector2 min = EffectiveMinSize();
            if (!resizerConfigured)
            {
                if (windowRect.width < min.x)
                {
                    windowRect.width = min.x;
                }
                if (windowRect.height < min.y)
                {
                    windowRect.height = min.y;
                }
            }
            if (lastWindowSize != windowRect.size)
            {
                Widgets.mouseOverScrollViewStack.Clear();
                lastWindowSize = windowRect.size;
            }
        }

        public override void DoWindowContents(Rect inRect)
        {
            if (minimized)
            {
                if (IsMinimizedDesignatorFinished())
                {
                    RestoreWindowFromMinimize();
                    return;
                }
                DrawMinimizedContents(inRect);
                return;
            }
            blockWindowDrag = safeZoneDrag.IsAny;
            previewArea = null;
            EnforceMinimumWindowSize();
            if (HandleInlineRenameShortcut())
            {
                return;
            }
            Text.Font = GameFont.Small;
            string title = T("AbysmalOrderedWork.Zone.Manager.Title", "Zone Manager");
            UiPresetDialog.DrawFrame(inRect, title, null, out Rect content);

            UiRows rows = new UiRows(content, UiSpacing.ControlHeight, RowGap);

            Rect mapRow = rows.Next();
            DrawMapRow(mapRow);

            Rect searchRow = rows.Next();
            DrawSearchRow(searchRow);

            List<ZoneAreaInfo> areas = ZoneAssignmentService.DescribeMapAreas(selectedMap);
            List<ZoneListEntry> entries = ZonePolicyRules.BuildZoneList(areas);
            if (!string.IsNullOrEmpty(inlineRenameKey)
                && ZonePolicyRules.FindListEntry(entries, inlineRenameKey) == null)
            {
                inlineRenameKey = null;
            }
            if (!string.IsNullOrEmpty(selectedKey)
                && ZonePolicyRules.FindListEntry(entries, selectedKey) == null)
            {
                selectedKey = null;
            }
            ZoneListEntry? selected = ZonePolicyRules.FindListEntry(entries, selectedKey);
            Area? selectedArea = ZoneAssignmentService.ResolveEntryArea(selectedMap, selected);
            if (selectedArea != null)
            {
                previewArea = selectedArea;
            }

            // R42 S56: map -> search -> zone actions -> zones list -> safe zones.
            float actionsHeight = ZoneManagerMetrics.ActionsHeight(content.width);
            Rect actionsRect = new Rect(content.x, searchRow.yMax + RowGap, content.width,
                actionsHeight);
            List<string> safeZoneNames = EnsureSafeZoneEntries(selectedMap);
            bool showSafeZones = AbysmalOrderedWorkSettings.SafeZoneFeatureEnabled;
            float safeZoneHeight = ZoneManagerMetrics.SafeZoneSectionHeightFor(
                safeZoneNames.Count, showSafeZones);
            Rect safeZoneRect = new Rect(content.x, content.yMax - safeZoneHeight,
                content.width, safeZoneHeight);
            // R48 S80: global apply-to-all normal-zone action row above the list.
            Rect applyAllRect = new Rect(content.x, actionsRect.yMax + RowGap,
                content.width, UiSpacing.ControlHeight);
            float listBottom = ZoneManagerMetrics.ZoneListBottom(content.yMax,
                safeZoneHeight, RowGap, showSafeZones);
            Rect listRect = new Rect(content.x, applyAllRect.yMax + RowGap, content.width,
                Mathf.Max(0f, listBottom - applyAllRect.yMax - RowGap));
            DrawZoneList(listRect, entries, selectedMap, selected, safeZoneNames);
            if (showSafeZones)
            {
                DrawSafeZoneSection(safeZoneRect, safeZoneNames, selectedMap);
            }
            DrawActionButtons(actionsRect, selected, selectedArea);
            DrawApplyAllNormalZoneButton(applyAllRect, selectedMap);
            previewArea?.MarkForDraw();
            draggable = !blockWindowDrag;
        }

        private void BeginMinimize(ZoneListEntry? selected, Designator? designator)
        {
            minimizedDesignator = designator;
            minimizedLabel = selected?.Label ?? "";
            if (minimized)
            {
                return;
            }
            minimized = true;
            minimizedRestoreRect = windowRect;
            resizeable = false;
            float width = PanelSizeRules.ClampWindowWidth(
                ZoneManagerMetrics.MinimizedWidth, 0f, Verse.UI.screenWidth,
                PresetDialogMetrics.ScreenMargin);
            float height = PanelSizeRules.ClampWindowHeight(
                ZoneManagerMetrics.MinimizedHeight, 0f, Verse.UI.screenHeight,
                PresetDialogMetrics.ScreenMargin);
            float x = Mathf.Clamp(minimizedRestoreRect.x, 0f,
                Mathf.Max(0f, Verse.UI.screenWidth - width));
            float y = Mathf.Clamp(minimizedRestoreRect.y, 0f,
                Mathf.Max(0f, Verse.UI.screenHeight - height));
            windowRect = new Rect(x, y, width, height);
        }

        private bool IsMinimizedDesignatorFinished()
        {
            if (minimizedDesignator == null || Find.DesignatorManager == null)
            {
                return true;
            }
            Designator? current = Find.DesignatorManager.SelectedDesignator;
            return !object.ReferenceEquals(current, minimizedDesignator);
        }

        private void RestoreWindowFromMinimize()
        {
            minimized = false;
            minimizedDesignator = null;
            minimizedLabel = "";
            resizeable = true;
            if (minimizedRestoreRect.width > 0f && minimizedRestoreRect.height > 0f)
            {
                Vector2 min = EffectiveMinSize();
                windowRect = new Rect(minimizedRestoreRect.x, minimizedRestoreRect.y,
                    Mathf.Max(minimizedRestoreRect.width, min.x),
                    Mathf.Max(minimizedRestoreRect.height, min.y));
            }
            resizerConfigured = false;
            EnforceMinimumWindowSize();
        }

        private void DrawMinimizedContents(Rect inRect)
        {
            Text.Font = GameFont.Small;
            string status = string.Format(T("AbysmalOrderedWork.Zone.Manager.Minimized",
                "\"{0}\": right-click or Esc to finish; the window returns automatically."),
                string.IsNullOrEmpty(minimizedLabel) ? "—" : minimizedLabel);
            Widgets.DrawBoxSolid(inRect, UiColors.PanelBody);
            UiBorder.Draw(inRect);
            bool previousWrap = Text.WordWrap;
            Text.WordWrap = true;
            try
            {
                Widgets.Label(UiInset.All(inRect, UiSpacing.RowPadding), status);
            }
            finally
            {
                Text.WordWrap = previousWrap;
            }
            TooltipHandler.TipRegion(inRect, status);
        }

        private static void ShowTransientWarning(string message)
        {
            if (string.IsNullOrEmpty(message))
            {
                return;
            }
            Messages.Message(message, MessageTypeDefOf.RejectInput, false);
        }

        private static string T(string key, string fallback)
        {
            return AbysmalOrderedWorkText.T(key, fallback);
        }
    }
}
