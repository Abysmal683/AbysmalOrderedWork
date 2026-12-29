using System;
using System.Collections.Generic;
using AbysmalOrderedWork.Core;
using UnityEngine;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI.Layout
{
    /// <summary>Per-row action kinds offered by the shared preset dialog rows.</summary>
    public enum PresetRowAction
    {
        None = 0,
        Load = 1,
        Overwrite = 2,
        Rename = 3,
        Delete = 4,
        Assign = 5
    }

    /// <summary>Width/height pair for a measured preset dialog (no Unity types, testable).</summary>
    public struct PresetDialogSize
    {
        public float Width;
        public float Height;
    }

    /// <summary>Row columns for a preset list row: flexible label card plus right-aligned actions.</summary>
    public struct PresetRowSlots
    {
        public float LabelX;
        public float LabelWidth;
        public float ActionsX;
        public float ActionsWidth;
    }

    /// <summary>
    /// Pure layout rules for the shared save/load preset dialog: compact measured
    /// window size, row columns and right-aligned action bars. No Unity types so
    /// the rules stay testable in the plain test runner.
    /// </summary>
    public static class PresetDialogMetrics
    {
        public const float HeaderHeight = UiSpacing.RowHeight;
        public const float RowHeight = 32f;
        public const float RowGap = UiSpacing.Pad;
        public const float Gap = UiSpacing.Pad;
        public const float BodyPadding = UiSpacing.Medium;
        public const float SaveRowHeight = UiSpacing.RowHeight;
        public const float ActionRowHeight = UiSpacing.RowHeight;
        public const float EmptyStateHeight = 30f;
        public const float WindowMargin = 18f;
        public const float ScrollbarGutter = 20f;
        public const float ScreenMargin = 16f;
        public const float MinWindowWidth = 414f;
        public const float MaxWindowWidth = 720f;
        public const float MinWindowHeight = 150f;
        public const float PickerWindowWidth = 420f;
        public const float PrimaryButtonWidth = 92f;
        public const float FooterButtonWidth = 92f;
        public const float WideActionWidth = 78f;
        public const float CompactActionWidth = 62f;
        public const float CardInset = 6f;
        public const float PickerIconSize = 24f;
        public const float PickerIconRowInset = 8f;
        public const float PickerIconReserve = PickerIconSize + CardInset;
        public const float LabelColumnWidth = 96f;
        public const float LabelRightPadding = 8f;
        public const float ErrorRowHeight = 18f;
        public const float ConfirmBarHeight = 60f;
        public const float MessageRowHeight = 32f;
        public const int LargeVisibleRows = PanelSizeRules.LargeRows;
        public const int CompactVisibleRows = PanelSizeRules.CompactRows;
        public const int MaxVisibleRows = UiSpacing.MaxVisibleRows;

        public static float ActionWidth(PresetRowAction action)
        {
            switch (action)
            {
                case PresetRowAction.Load:
                case PresetRowAction.Overwrite:
                case PresetRowAction.Assign:
                    return WideActionWidth;
                case PresetRowAction.Rename:
                case PresetRowAction.Delete:
                    return CompactActionWidth;
                default:
                    return 0f;
            }
        }

        public static float ActionsWidth(IReadOnlyList<PresetRowAction>? actions, float gap)
        {
            if (actions == null || actions.Count == 0)
            {
                return 0f;
            }
            float total = 0f;
            for (int i = 0; i < actions.Count; i++)
            {
                total += ActionWidth(actions[i]);
            }
            return total + Math.Max(0f, gap) * (actions.Count - 1);
        }

        public static float ActionsWidth(IReadOnlyList<float>? widths, float gap)
        {
            if (widths == null || widths.Count == 0)
            {
                return 0f;
            }
            float total = 0f;
            for (int i = 0; i < widths.Count; i++)
            {
                total += widths[i] > 0f ? widths[i] : 0f;
            }
            return total + Math.Max(0f, gap) * (widths.Count - 1);
        }

        public static int VisibleRows(int count)
        {
            return VisibleRows(count, MaxVisibleRows);
        }

        public static int VisibleRows(int count, int maxVisible)
        {
            if (count <= 0 || maxVisible <= 0)
            {
                return 0;
            }
            return count > maxVisible ? maxVisible : count;
        }

        public static float ListContentHeight(int rowCount)
        {
            return ListContentHeight(rowCount, RowHeight, RowGap);
        }

        public static float ListContentHeight(int rowCount, float rowHeight, float rowGap)
        {
            if (rowCount <= 0)
            {
                return 0f;
            }
            float height = rowHeight > 0f ? rowHeight : RowHeight;
            float gap = rowGap > 0f ? rowGap : 0f;
            return rowCount * height + (rowCount - 1) * gap;
        }

        public static float ListBodyHeight(int rowCount)
        {
            return ListBodyHeight(rowCount, MaxVisibleRows);
        }

        public static float ListBodyHeight(int rowCount, int maxVisible)
        {
            return ListBodyHeight(rowCount, maxVisible, RowHeight, RowGap);
        }

        public static float ListBodyHeight(int rowCount, int maxVisible, float rowHeight,
            float rowGap)
        {
            if (rowCount <= 0)
            {
                return EmptyStateHeight;
            }
            int visible = VisibleRows(rowCount, maxVisible);
            float height = rowHeight > 0f ? rowHeight : RowHeight;
            float gap = rowGap > 0f ? rowGap : 0f;
            return visible * height + (visible > 1 ? (visible - 1) * gap : 0f);
        }

        /// <summary>
        /// Height of a picker window (R35 S36, R36 S37): title header, body
        /// padding, optional search field, optional footer row, outer window
        /// margin and the list capped at MaxVisibleRows (10) with scroll beyond.
        /// </summary>
        public static float PickerWindowHeight(int itemCount, bool hasSearch = true,
            float footerHeight = 0f, float windowMargin = 0f)
        {
            return PickerWindowHeight(itemCount, hasSearch, footerHeight, windowMargin,
                RowHeight, RowGap);
        }

        public static float PickerWindowHeight(int itemCount, bool hasSearch,
            float footerHeight, float windowMargin, float rowHeight, float rowGap)
        {
            float chrome = PickerChromeHeight(hasSearch, footerHeight, windowMargin);
            return chrome + ListBodyHeight(itemCount, MaxVisibleRows, rowHeight, rowGap);
        }

        /// <summary>
        /// Screen-height aware picker height: resolves the shared row cap
        /// (10 large / 5 compact) and clamps the result to the usable screen.
        /// </summary>
        public static float PickerWindowHeight(int itemCount, bool hasSearch,
            float footerHeight, float windowMargin, float screenHeight)
        {
            return PickerWindowHeight(itemCount, hasSearch, footerHeight, windowMargin,
                RowHeight, RowGap, screenHeight);
        }

        public static float PickerWindowHeight(int itemCount, bool hasSearch,
            float footerHeight, float windowMargin, float rowHeight, float rowGap,
            float screenHeight)
        {
            float chrome = PickerChromeHeight(hasSearch, footerHeight, windowMargin);
            float effectiveRowHeight = rowHeight > 0f ? rowHeight : RowHeight;
            float effectiveRowGap = rowGap > 0f ? rowGap : 0f;
            int rowCap = PickerRowCap(screenHeight, hasSearch, footerHeight,
                windowMargin, effectiveRowHeight, effectiveRowGap);
            float height = chrome + ListBodyHeight(itemCount, rowCap,
                effectiveRowHeight, effectiveRowGap);
            if (screenHeight > 0f)
            {
                height = PanelSizeRules.ClampWindowHeight(height, 0f, screenHeight,
                    ScreenMargin);
            }
            return height;
        }

        public static int PickerRowCap(float screenHeight, bool hasSearch,
            float footerHeight, float windowMargin, float rowHeight, float rowGap)
        {
            if (screenHeight <= 0f)
            {
                return MaxVisibleRows;
            }
            float available = PanelSizeRules.UsableExtent(screenHeight, ScreenMargin);
            float chrome = PickerChromeHeight(hasSearch, footerHeight, windowMargin);
            return PanelSizeRules.ResolveRowCap(available, rowHeight, rowGap, chrome);
        }

        private static float PickerChromeHeight(bool hasSearch, float footerHeight,
            float windowMargin)
        {
            float search = hasSearch ? UiSpacing.ControlHeight + Gap : 0f;
            float footer = footerHeight > 0f ? footerHeight + Gap : 0f;
            float margin = windowMargin > 0f ? windowMargin * 2f : 0f;
            return HeaderHeight + BodyPadding * 2f + search + footer + margin;
        }

        /// <summary>
        /// Row width for a picker list row (label card plus right-aligned action
        /// buttons), shared by every list picker window size (R36 S37).
        /// </summary>
        public static float PickerRowWidth(float maxLabelWidth,
            IReadOnlyList<PresetRowAction>? rowActions)
        {
            return PickerRowWidth(maxLabelWidth, rowActions, false);
        }

        public static float PickerRowWidth(float maxLabelWidth,
            IReadOnlyList<PresetRowAction>? rowActions, bool hasIcon)
        {
            float actionsWidth = ActionsWidth(rowActions, Gap);
            float labelPart = maxLabelWidth > 0f
                ? maxLabelWidth + UiSpacing.EllipsisSlack + UiSpacing.EllipsisPadding
                    + LabelRightPadding
                : 0f;
            if (hasIcon)
            {
                labelPart += PickerIconReserve;
            }
            return labelPart + CardInset * 2f
                + (actionsWidth > 0f ? actionsWidth + Gap : 0f);
        }

        /// <summary>
        /// Compact picker window size shared by every picker (R36 S37): width from
        /// the row content capped to the screen, height from PickerWindowHeight so
        /// the list shows up to ten rows and scrolls beyond.
        /// </summary>
        public static PresetDialogSize PickerWindowSize(int rowCount, float rowWidth,
            bool hasSearch, float footerHeight, float windowMargin, float screenWidth)
        {
            return PickerWindowSize(rowCount, rowWidth, hasSearch, footerHeight,
                windowMargin, screenWidth, RowHeight, RowGap);
        }

        public static PresetDialogSize PickerWindowSize(int rowCount, float rowWidth,
            bool hasSearch, float footerHeight, float windowMargin, float screenWidth,
            float rowHeight, float rowGap)
        {
            float scrollbar = rowCount > MaxVisibleRows ? ScrollbarGutter : 0f;
            float contentWidth = (rowWidth > 0f ? rowWidth : 0f)
                + BodyPadding * 2f + scrollbar;
            float maxWidth = MaxWindowWidthForScreen(screenWidth, MaxWindowWidth);
            float width = WindowWidth(contentWidth, windowMargin, MinWindowWidth, maxWidth);
            if (screenWidth > 0f)
            {
                width = PanelSizeRules.ClampWindowWidth(width, MinWindowWidth,
                    screenWidth, ScreenMargin);
            }
            float height = PickerWindowHeight(rowCount, hasSearch, footerHeight,
                windowMargin, rowHeight, rowGap);
            if (height < MinWindowHeight)
            {
                height = MinWindowHeight;
            }
            return new PresetDialogSize { Width = width, Height = height };
        }

        /// <summary>
        /// Screen-height aware picker size: uses the shared 10/5 row cap and
        /// clamps both width and height to the usable screen bounds.
        /// </summary>
        public static PresetDialogSize PickerWindowSize(int rowCount, float rowWidth,
            bool hasSearch, float footerHeight, float windowMargin, float screenWidth,
            float screenHeight)
        {
            return PickerWindowSize(rowCount, rowWidth, hasSearch, footerHeight,
                windowMargin, screenWidth, screenHeight, RowHeight, RowGap);
        }

        public static PresetDialogSize PickerWindowSize(int rowCount, float rowWidth,
            bool hasSearch, float footerHeight, float windowMargin, float screenWidth,
            float screenHeight, float rowHeight, float rowGap)
        {
            float effectiveRowHeight = rowHeight > 0f ? rowHeight : RowHeight;
            float effectiveRowGap = rowGap > 0f ? rowGap : 0f;
            int rowCap = PickerRowCap(screenHeight, hasSearch, footerHeight,
                windowMargin, effectiveRowHeight, effectiveRowGap);
            float scrollbar = rowCount > rowCap ? ScrollbarGutter : 0f;
            float contentWidth = (rowWidth > 0f ? rowWidth : 0f)
                + BodyPadding * 2f + scrollbar;
            float maxWidth = MaxWindowWidthForScreen(screenWidth, MaxWindowWidth);
            float width = WindowWidth(contentWidth, windowMargin, MinWindowWidth, maxWidth);
            if (screenWidth > 0f)
            {
                width = PanelSizeRules.ClampWindowWidth(width, MinWindowWidth,
                    screenWidth, ScreenMargin);
            }
            float height = PickerWindowHeight(rowCount, hasSearch, footerHeight,
                windowMargin, effectiveRowHeight, effectiveRowGap, screenHeight);
            height = PanelSizeRules.ClampWindowHeight(height, MinWindowHeight,
                screenHeight, ScreenMargin);
            return new PresetDialogSize { Width = width, Height = height };
        }

        public static float MaxWindowWidthForScreen(float screenWidth, float maxWidth)
        {
            float cap = maxWidth > 0f ? maxWidth : MaxWindowWidth;
            if (screenWidth <= 0f)
            {
                return cap;
            }
            float available = screenWidth - ScreenMargin * 2f;
            if (available < MinWindowWidth)
            {
                return MinWindowWidth;
            }
            return available < cap ? available : cap;
        }

        public static float WindowWidth(float contentWidth, float windowMargin, float minWidth, float maxWidth)
        {
            float content = contentWidth > 0f ? contentWidth : 0f;
            float margin = windowMargin > 0f ? windowMargin : 0f;
            float width = content + margin * 2f;
            if (maxWidth < minWidth)
            {
                maxWidth = minWidth;
            }
            if (width < minWidth)
            {
                width = minWidth;
            }
            if (width > maxWidth)
            {
                width = maxWidth;
            }
            return width;
        }

        public static PresetDialogSize PromptWindowSize(
            float maxTextWidth,
            float contentHeight,
            float windowMargin,
            float screenWidth,
            float minWidth = MinWindowWidth,
            float maxWidth = 600f,
            float screenHeight = 0f)
        {
            float needed = maxTextWidth > 0f
                ? maxTextWidth + UiSpacing.EllipsisSlack + UiSpacing.EllipsisPadding
                    + LabelRightPadding
                : 0f;
            float contentWidth = needed + BodyPadding * 2f;
            float maxAllowed = MaxWindowWidthForScreen(screenWidth, maxWidth);
            float minAllowed = minWidth < maxAllowed ? minWidth : maxAllowed;
            float width = WindowWidth(contentWidth, windowMargin, minAllowed, maxAllowed);
            if (screenWidth > 0f)
            {
                width = PanelSizeRules.ClampWindowWidth(width, minAllowed,
                    screenWidth, ScreenMargin);
            }
            float height = HeaderHeight + BodyPadding * 2f
                + (contentHeight > 0f ? contentHeight : 0f)
                + (windowMargin > 0f ? windowMargin : 0f) * 2f;
            height = PanelSizeRules.ClampWindowHeight(height, MinWindowHeight,
                screenHeight, ScreenMargin);
            return new PresetDialogSize { Width = width, Height = height };
        }

        public static PresetRowSlots RowSlots(float rowWidth, float actionsWidth, float gap)
        {
            float width = rowWidth > 0f ? rowWidth : 0f;
            float spacing = gap > 0f ? gap : 0f;
            float actions = actionsWidth > 0f ? actionsWidth : 0f;
            if (actions > width)
            {
                actions = width;
            }
            float labelWidth = actions > 0f ? width - actions - spacing : width;
            if (labelWidth < 0f)
            {
                labelWidth = 0f;
                actions = width;
            }
            float actionsX = labelWidth > 0f && actions > 0f
                ? labelWidth + spacing
                : width - actions;
            return new PresetRowSlots
            {
                LabelX = 0f,
                LabelWidth = labelWidth,
                ActionsX = actionsX,
                ActionsWidth = actions
            };
        }

        public static float ActionRowWidth(IReadOnlyList<float>? widths, float gap)
        {
            return ActionsWidth(widths, gap);
        }

        public static float ActionRowStart(float rowWidth, IReadOnlyList<float>? widths, float gap)
        {
            float width = rowWidth > 0f ? rowWidth : 0f;
            float total = ActionRowWidth(widths, gap);
            return total < width ? width - total : 0f;
        }

        public static float[] FitActionWidths(IReadOnlyList<float>? widths, float availableWidth, float gap)
        {
            if (widths == null || widths.Count == 0)
            {
                return new float[0];
            }
            int count = widths.Count;
            float[] result = new float[count];
            float total = 0f;
            for (int i = 0; i < count; i++)
            {
                float width = widths[i] > 0f ? widths[i] : 0f;
                result[i] = width;
                total += width;
            }
            float spacing = gap > 0f ? gap : 0f;
            float gaps = count > 1 ? spacing * (count - 1) : 0f;
            float available = availableWidth > 0f ? availableWidth : 0f;
            if (total > 0f && total + gaps > available)
            {
                float scale = Math.Max(0f, available - gaps) / total;
                if (scale > 1f)
                {
                    scale = 1f;
                }
                for (int i = 0; i < count; i++)
                {
                    result[i] *= scale;
                }
            }
            return result;
        }

        /// <summary>
        /// R3 S4: adaptive action button width from the measured label: keeps the
        /// label whole plus padding, never below minWidth and capped at maxWidth.
        /// </summary>
        public static float FitActionButtonWidth(float measuredTextWidth, float minWidth,
            float maxWidth, float padding)
        {
            float measured = measuredTextWidth > 0f ? measuredTextWidth : 0f;
            float pad = padding > 0f ? padding : 0f;
            float wanted = measured + pad;
            float min = minWidth > 0f ? minWidth : 0f;
            float max = maxWidth > min ? maxWidth : min;
            if (wanted < min)
            {
                wanted = min;
            }
            if (wanted > max)
            {
                wanted = max;
            }
            return wanted;
        }

        /// <summary>R49 S84: equal-width columns for actions placed side by side.</summary>
        public static float[] SideBySideWidths(float rowWidth, int count, float gap)
        {
            if (count <= 0)
            {
                return new float[0];
            }
            float width = rowWidth > 0f ? rowWidth : 0f;
            float spacing = gap > 0f ? gap : 0f;
            float available = width - spacing * (count - 1);
            if (available < 0f)
            {
                available = 0f;
            }
            float each = available / count;
            float[] result = new float[count];
            for (int i = 0; i < count; i++)
            {
                result[i] = each;
            }
            return result;
        }
    }

    /// <summary>Pure selection rules for preset lists (single click selects, double click activates).</summary>
    public static class PresetDialogSelection
    {
        public static int Clamp(int index, int count)
        {
            if (count <= 0)
            {
                return -1;
            }
            if (index < 0)
            {
                return 0;
            }
            return index >= count ? count - 1 : index;
        }

        public static int Move(int current, int count, int delta)
        {
            if (count <= 0)
            {
                return -1;
            }
            if (delta == 0)
            {
                return current < 0 ? -1 : Clamp(current, count);
            }
            int next = current < 0
                ? (delta > 0 ? 0 : count - 1)
                : current + delta;
            if (next < 0)
            {
                next = 0;
            }
            if (next >= count)
            {
                next = count - 1;
            }
            return next;
        }

        public static bool IsActivation(int clickCount)
        {
            return clickCount >= 2;
        }

    }

    /// <summary>
    /// R41 S55: pure single-selection toggle for the Zone Manager zone list.
    /// Clicking a row selects it; clicking the selected row again clears the
    /// selection so the list can stay with no selection.
    /// </summary>
    public static class ZoneListSelection
    {
        public static bool SameKey(string? left, string? right)
        {
            if (string.IsNullOrWhiteSpace(left) || string.IsNullOrWhiteSpace(right))
            {
                return false;
            }
            return string.Equals(left!.Trim(), right!.Trim(),
                StringComparison.OrdinalIgnoreCase);
        }

        public static string? Toggle(string? currentKey, string? clickedKey)
        {
            if (string.IsNullOrWhiteSpace(clickedKey))
            {
                return currentKey;
            }
            if (SameKey(currentKey, clickedKey))
            {
                return null;
            }
            return clickedKey;
        }
    }

    public enum PresetRowHitKind
    {
        None = 0,
        Select = 1,
        Activate = 2
    }

    public struct PresetRowHit
    {
        public PresetRowHitKind Kind;
        public PresetRowAction Action;
    }

    public enum PresetInlineEditKey
    {
        None = 0,
        Accept = 1,
        Cancel = 2
    }

    public struct PresetRowButton
    {
        public PresetRowAction Action;
        public string Label;
        public string? Tooltip;
        public bool Enabled;
        public Color? Tint;
    }

    public struct PresetDialogButton
    {
        public string Label;
        public string? Tooltip;
        public bool Enabled;
        public Color? Tint;
        public float Width;
    }

    /// <summary>
    /// Shared RimWorld-complementary layout used by every save/load preset dialog:
    /// title bar over the plain window background (close X never covered), gray body
    /// panel, measured compact window, name + primary action row, card rows with
    /// hover/selected state, ellipsis + tooltip and right-aligned action buttons.
    /// </summary>
    public static class UiPresetDialog
    {
        public static PresetRowButton RowButton(PresetRowAction action, string label, string? tooltip = null,
            bool enabled = true, Color? tint = null)
        {
            return new PresetRowButton
            {
                Action = action,
                Label = label ?? "",
                Tooltip = tooltip,
                Enabled = enabled,
                Tint = tint
            };
        }

        public static PresetDialogButton Button(string label, string? tooltip = null, bool enabled = true,
            Color? tint = null, float width = 0f)
        {
            return new PresetDialogButton
            {
                Label = label ?? "",
                Tooltip = tooltip,
                Enabled = enabled,
                Tint = tint,
                Width = width
            };
        }

        /// <summary>Removes accents/measurement ambiguity by measuring in the requested font.</summary>
        public static float MeasureTextWidth(string? text, GameFont font = GameFont.Small)
        {
            if (string.IsNullOrEmpty(text))
            {
                return 0f;
            }
            GameFont previousFont = Text.Font;
            bool previousWrap = Text.WordWrap;
            try
            {
                Text.Font = font;
                Text.WordWrap = false;
                return Text.CalcSize(text).x;
            }
            finally
            {
                Text.Font = previousFont;
                Text.WordWrap = previousWrap;
            }
        }

        /// <summary>
        /// R3 S4: action-button width measured from the localized label so a row
        /// with Update global... keeps every label readable within its bounds.
        /// </summary>
        public static float MeasureActionButtonWidth(string? label, float minWidth = 0f,
            float maxWidth = 0f)
        {
            return PresetDialogMetrics.FitActionButtonWidth(MeasureTextWidth(label),
                minWidth, maxWidth, UiSpacing.Medium + UiSpacing.Small);
        }

        public static float MeasureMaxLabelWidth(IEnumerable<string?>? labels)
        {
            if (labels == null)
            {
                return 0f;
            }
            float max = 0f;
            foreach (string? label in labels)
            {
                float width = MeasureTextWidth(label);
                if (width > max)
                {
                    max = width;
                }
            }
            return max;
        }

        /// <summary>Consumes Return/KeypadEnter so the dialog can confirm its primary action.</summary>
        public static bool TryConsumeConfirm()
        {
            Event? current = Event.current;
            if (current == null || current.type != EventType.KeyDown)
            {
                return false;
            }
            if (current.keyCode != KeyCode.Return && current.keyCode != KeyCode.KeypadEnter)
            {
                return false;
            }
            current.Use();
            return true;
        }

        /// <summary>
        /// Pure key decision for an inline edit field (R36 S38): Return/KeypadEnter
        /// accepts and Cancel/Escape cancels, but only while the field owns focus.
        /// </summary>
        public static PresetInlineEditKey InlineEditKey(bool keyDown, bool focused,
            bool acceptKey, bool cancelKey)
        {
            if (!keyDown || !focused)
            {
                return PresetInlineEditKey.None;
            }
            if (acceptKey)
            {
                return PresetInlineEditKey.Accept;
            }
            return cancelKey ? PresetInlineEditKey.Cancel : PresetInlineEditKey.None;
        }

        /// <summary>
        /// Esc cancels an inline rename only while its field is focused; otherwise
        /// the window keeps its normal cancel behavior (R36 S38).
        /// </summary>
        public static bool CancelKeyCancelsInlineEdit(bool editing, bool focused)
        {
            return editing && focused;
        }

        /// <summary>Moves the list selection with Up/Down; consumes the key when handled.</summary>
        public static bool HandleListKeys(int count, ref int selected)
        {
            Event? current = Event.current;
            if (current == null || current.type != EventType.KeyDown || count <= 0)
            {
                return false;
            }
            int delta;
            if (current.keyCode == KeyCode.DownArrow)
            {
                delta = 1;
            }
            else if (current.keyCode == KeyCode.UpArrow)
            {
                delta = -1;
            }
            else
            {
                return false;
            }
            selected = PresetDialogSelection.Move(selected, count, delta);
            current.Use();
            return true;
        }

        /// <summary>
        /// Draws the shared window frame: the title stays on the plain window
        /// background (vanilla close X is never covered) and the body below uses
        /// the standard panel fill. Returns the padded body content rect.
        /// </summary>
        public static void DrawFrame(Rect inRect, string title, string? tooltip, out Rect content)
        {
            Rect header = new Rect(inRect.x, inRect.y, inRect.width, PresetDialogMetrics.HeaderHeight);
            Rect body = new Rect(inRect.x, header.yMax, inRect.width,
                Mathf.Max(0f, inRect.height - PresetDialogMetrics.HeaderHeight));
            Color previousColor = GUI.color;
            GUI.color = Color.white;
            Widgets.DrawBoxSolid(body, UiColors.PanelBody);
            GUI.color = previousColor;
            content = UiInset.All(body, PresetDialogMetrics.BodyPadding);
            float titleWidth = Mathf.Max(0f,
                header.width - UiSpacing.CloseButtonSize - UiSpacing.Small);
            Rect titleRect = new Rect(header.x, header.y, titleWidth, header.height);
            GameFont previousFont = Text.Font;
            try
            {
                Text.Font = GameFont.Medium;
                WorkPanel.DrawRowText(titleRect, title);
                if (!string.IsNullOrEmpty(tooltip) && Mouse.IsOver(titleRect))
                {
                    TooltipHandler.TipRegion(titleRect, tooltip);
                }
            }
            finally
            {
                Text.Font = previousFont;
            }
        }

        public static void DrawMessage(Rect row, string? message, bool dim = false)
        {
            Color previous = GUI.color;
            if (dim)
            {
                GUI.color = UiColors.DisabledText;
            }
            WorkPanel.DrawRowText(row, message ?? "");
            if (!string.IsNullOrEmpty(message))
            {
                TooltipHandler.TipRegion(row, message);
            }
            GUI.color = previous;
        }

        public static void DrawEmptyState(Rect listRect, string message)
        {
            Rect row = new Rect(listRect.x, listRect.y, listRect.width,
                PresetDialogMetrics.EmptyStateHeight);
            DrawMessage(row, message, true);
        }

        /// <summary>Draws an optional label + shared validated name field row (no button).</summary>
        public static void DrawNameField(Rect row, ref string name, string? label, float labelWidth,
            string? tooltip = null, bool invalid = false)
        {
            UiNameField.DrawLabeled(row, ref name, label, labelWidth, tooltip, invalid);
        }

        /// <summary>Draws the standard name input + right-aligned primary action row.</summary>
        public static bool DrawSaveRow(Rect row, ref string name, string? label, float labelWidth,
            string? fieldTooltip, PresetDialogButton button, bool invalid = false)
        {
            float labelPart = !string.IsNullOrEmpty(label) && labelWidth > 0f
                ? labelWidth + UiSpacing.Pad
                : 0f;
            float buttonWidth = button.Width > 0f ? button.Width : PresetDialogMetrics.PrimaryButtonWidth;
            float fieldWidth = Mathf.Max(0f,
                row.width - labelPart - buttonWidth - PresetDialogMetrics.Gap);
            Rect field = new Rect(row.x + labelPart, row.y, fieldWidth, row.height);
            if (!string.IsNullOrEmpty(label) && labelWidth > 0f)
            {
                WorkPanel.DrawRowText(new Rect(row.x, row.y, labelWidth, row.height), label ?? "");
            }
            UiNameField.Draw(field, ref name, fieldTooltip, invalid);
            Rect buttonRect = new Rect(row.x + row.width - buttonWidth, row.y, buttonWidth, row.height);
            return UiButtonBar.ButtonEllipsis(buttonRect, button.Label, button.Enabled, button.Tooltip, button.Tint);
        }

        /// <summary>
        /// Draws one list row: a UiCard label area (fill, hover/selected border,
        /// ellipsis + tooltip) followed by compact right-aligned action buttons.
        /// Single click selects, double click activates, action buttons win when hit.
        /// </summary>
        public static PresetRowHit DrawRow(Rect row, string label, string? detail, bool selected,
            string? tooltip, IReadOnlyList<PresetRowButton>? buttons)
        {
            PresetRowHit hit = default(PresetRowHit);
            IReadOnlyList<PresetRowButton> list = buttons ?? Array.Empty<PresetRowButton>();
            int count = list.Count;
            float actionsWidth = 0f;
            for (int i = 0; i < count; i++)
            {
                actionsWidth += PresetDialogMetrics.ActionWidth(list[i].Action);
            }
            if (count > 1)
            {
                actionsWidth += PresetDialogMetrics.Gap * (count - 1);
            }
            PresetRowSlots slots = PresetDialogMetrics.RowSlots(row.width, actionsWidth,
                PresetDialogMetrics.Gap);
            Rect cardRect = new Rect(row.x + slots.LabelX, row.y, slots.LabelWidth, row.height);
            string? subtitle = string.IsNullOrEmpty(detail) ? null : detail;
            UiCard.Draw(cardRect, label ?? "", subtitle, selected, null, tooltip,
                interactive: false);
            Event? current = Event.current;
            if (current != null && current.type == EventType.MouseDown && current.button == 0
                && cardRect.Contains(current.mousePosition))
            {
                hit.Kind = PresetDialogSelection.IsActivation(current.clickCount)
                    ? PresetRowHitKind.Activate
                    : PresetRowHitKind.Select;
                current.Use();
            }
            float x = row.x + slots.ActionsX;
            for (int i = 0; i < count; i++)
            {
                PresetRowButton button = list[i];
                float width = PresetDialogMetrics.ActionWidth(button.Action);
                Rect buttonRect = new Rect(x, row.y, width, row.height);
                if (UiButtonBar.ButtonEllipsis(buttonRect, button.Label, button.Enabled,
                    button.Tooltip, button.Tint))
                {
                    hit.Kind = PresetRowHitKind.None;
                    hit.Action = button.Action;
                }
                x += width + PresetDialogMetrics.Gap;
            }
            return hit;
        }

        /// <summary>
        /// Draws one picker list row (R36 S37): zebra background, hover/selected
        /// border, ellipsized label (with optional detail) and right-aligned action
        /// buttons. Nothing is selected by default; single click selects, double
        /// click activates and action buttons win when hit.
        /// </summary>
        public static PresetRowHit DrawPickerRow(Rect row, int rowIndex, string label,
            string? detail, bool selected, string? tooltip,
            IReadOnlyList<PresetRowButton>? buttons)
        {
            return DrawPickerRow(row, rowIndex, label, detail, selected, tooltip, null,
                buttons);
        }

        public static PresetRowHit DrawPickerRow(Rect row, int rowIndex, string label,
            string? detail, bool selected, string? tooltip, Texture? icon,
            IReadOnlyList<PresetRowButton>? buttons)
        {
            PresetRowHit hit = default(PresetRowHit);
            UiZebra.Draw(row, rowIndex);
            IReadOnlyList<PresetRowButton> list = buttons ?? Array.Empty<PresetRowButton>();
            int count = list.Count;
            float actionsWidth = 0f;
            for (int i = 0; i < count; i++)
            {
                actionsWidth += PresetDialogMetrics.ActionWidth(list[i].Action);
            }
            if (count > 1)
            {
                actionsWidth += PresetDialogMetrics.Gap * (count - 1);
            }
            PresetRowSlots slots = PresetDialogMetrics.RowSlots(row.width, actionsWidth,
                PresetDialogMetrics.Gap);
            Rect labelRect = new Rect(row.x + slots.LabelX, row.y, slots.LabelWidth, row.height);
            bool hovered = Mouse.IsOver(labelRect)
                || labelRect.Contains(Event.current.mousePosition);
            if (selected || hovered)
            {
                UiBorder.Draw(labelRect, UiBorderStyle.Standard, selected, hovered);
            }
            Rect textRect = new Rect(labelRect.x + PresetDialogMetrics.CardInset, labelRect.y,
                Mathf.Max(0f, labelRect.width - PresetDialogMetrics.CardInset * 2f),
                labelRect.height);
            if (icon != null)
            {
                float iconSize = Mathf.Min(PresetDialogMetrics.PickerIconSize,
                    Mathf.Max(0f, labelRect.height - PresetDialogMetrics.PickerIconRowInset));
                float iconY = labelRect.y + Mathf.Max(0f, (labelRect.height - iconSize) * 0.5f);
                Rect iconRect = new Rect(labelRect.x + PresetDialogMetrics.CardInset, iconY,
                    iconSize, iconSize);
                GUI.DrawTexture(iconRect, icon);
                float textX = iconRect.xMax + PresetDialogMetrics.CardInset;
                textRect = new Rect(textX, labelRect.y,
                    Mathf.Max(0f, labelRect.xMax - PresetDialogMetrics.CardInset - textX),
                    labelRect.height);
            }
            string text = string.IsNullOrEmpty(detail)
                ? (label ?? "")
                : (label ?? "") + " · " + detail;
            WorkPanel.DrawRowText(textRect, text);
            if (!string.IsNullOrEmpty(tooltip))
            {
                TooltipHandler.TipRegion(labelRect, tooltip);
            }
            Event? current = Event.current;
            if (current != null && current.type == EventType.MouseDown && current.button == 0
                && labelRect.Contains(current.mousePosition))
            {
                hit.Kind = PresetDialogSelection.IsActivation(current.clickCount)
                    ? PresetRowHitKind.Activate
                    : PresetRowHitKind.Select;
                current.Use();
            }
            float x = row.x + slots.ActionsX;
            for (int i = 0; i < count; i++)
            {
                PresetRowButton button = list[i];
                float width = PresetDialogMetrics.ActionWidth(button.Action);
                Rect buttonRect = new Rect(x, row.y, width, row.height);
                if (UiButtonBar.ButtonEllipsis(buttonRect, button.Label, button.Enabled,
                    button.Tooltip, button.Tint))
                {
                    hit.Kind = PresetRowHitKind.None;
                    hit.Action = button.Action;
                }
                x += width + PresetDialogMetrics.Gap;
            }
            return hit;
        }

        /// <summary>
        /// R41 S52: two-line picker row (primary label over a secondary detail row)
        /// using the shared picker visual contract: zebra background, hover/selected
        /// border, tooltip and click hit. Used by the safe-zone candidate picker.
        /// </summary>
        public static PresetRowHit DrawPickerRowTwoLine(Rect row, int rowIndex,
            string label, string? detail, bool selected, string? tooltip,
            float lineHeight = UiSpacing.XLarge)
        {
            PresetRowHit hit = default(PresetRowHit);
            UiZebra.Draw(row, rowIndex);
            Rect labelRect = new Rect(row.x, row.y, row.width, row.height);
            bool hovered = Mouse.IsOver(labelRect)
                || labelRect.Contains(Event.current.mousePosition);
            if (selected || hovered)
            {
                UiBorder.Draw(labelRect, UiBorderStyle.Standard, selected, hovered);
            }
            float inset = PresetDialogMetrics.CardInset;
            float textX = labelRect.x + inset;
            float textWidth = Mathf.Max(0f, labelRect.width - inset * 2f);
            float line = lineHeight > 0f ? lineHeight : 18f;
            float firstY = labelRect.y + Mathf.Max(0f,
                (labelRect.height - line * 2f) * 0.5f);
            WorkPanel.DrawRowText(new Rect(textX, firstY, textWidth, line), label ?? "");
            if (!string.IsNullOrEmpty(detail))
            {
                WorkPanel.DrawRowText(
                    new Rect(textX, firstY + line, textWidth, line), detail ?? "");
            }
            if (!string.IsNullOrEmpty(tooltip))
            {
                TooltipHandler.TipRegion(labelRect, tooltip);
            }
            Event? current = Event.current;
            if (current != null && current.type == EventType.MouseDown && current.button == 0
                && labelRect.Contains(current.mousePosition))
            {
                hit.Kind = PresetDialogSelection.IsActivation(current.clickCount)
                    ? PresetRowHitKind.Activate
                    : PresetRowHitKind.Select;
                current.Use();
            }
            return hit;
        }

        /// <summary>Draws right-aligned action buttons, shrinking proportionally if needed.</summary>
        public static int DrawActionRow(Rect row, IReadOnlyList<PresetDialogButton>? buttons)
        {
            if (buttons == null || buttons.Count == 0)
            {
                return -1;
            }
            int count = buttons.Count;
            float[] widths = new float[count];
            for (int i = 0; i < count; i++)
            {
                widths[i] = buttons[i].Width > 0f
                    ? buttons[i].Width
                    : PresetDialogMetrics.PrimaryButtonWidth;
            }
            float[] fitted = PresetDialogMetrics.FitActionWidths(widths, row.width,
                PresetDialogMetrics.Gap);
            float x = row.x + PresetDialogMetrics.ActionRowStart(row.width, fitted,
                PresetDialogMetrics.Gap);
            int clicked = -1;
            for (int i = 0; i < count; i++)
            {
                Rect rect = new Rect(x, row.y, fitted[i], row.height);
                if (UiButtonBar.ButtonEllipsis(rect, buttons[i].Label, buttons[i].Enabled,
                    buttons[i].Tooltip, buttons[i].Tint))
                {
                    clicked = i;
                }
                x += fitted[i] + PresetDialogMetrics.Gap;
            }
            return clicked;
        }

        /// <summary>Draws the shared delete confirmation bar (message + right-aligned buttons).</summary>
        public static void DrawConfirmBar(Rect area, string message, string confirmLabel,
            string cancelLabel, out bool confirmed, out bool cancelled)
        {
            bool didConfirm = false;
            bool didCancel = false;
            UiPanel.Draw(area, UiColors.EmptyColumn, delegate(Rect content)
            {
                Rect messageRect = new Rect(content.x, content.y, content.width,
                    Mathf.Max(0f, content.height - UiSpacing.ControlHeight - PresetDialogMetrics.Gap));
                DrawMessage(messageRect, message);
                Rect buttonsRect = new Rect(content.x, content.yMax - UiSpacing.ControlHeight,
                    content.width, UiSpacing.ControlHeight);
                int clicked = DrawActionRow(buttonsRect, new[]
                {
                    Button(cancelLabel, null, true, null, PresetDialogMetrics.FooterButtonWidth),
                    Button(confirmLabel, null, true, UiColors.ConfirmDanger, 118f)
                });
                didCancel = clicked == 0;
                didConfirm = clicked == 1;
            });
            confirmed = didConfirm;
            cancelled = didCancel;
        }
    }

}
