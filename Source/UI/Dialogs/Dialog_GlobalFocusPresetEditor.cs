using System;
using System.Collections.Generic;
using System.Linq;
using OrderedWork.Core;
using OrderedWork.Localization;
using OrderedWork.Services;
using OrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;

namespace OrderedWork.UI
{
    /// <summary>
    /// Practical editor for one global focus preset: exact validated name plus
    /// 24 ordered WorkType lists (up to HourFocusStack.MaxFocus entries per hour).
    /// Unknown defNames stay preserved as stored text and reported as warnings.
    /// Writes only the fixed global library, never the active save.
    /// </summary>
    public sealed class Dialog_GlobalFocusPresetEditor : Window
    {
        private const int HourColumns = 12;

        private readonly bool isNew;
        private readonly Action? onLibraryChanged;
        private readonly HashSet<string> otherNames;
        private FocusPresetData data;
        private string name;
        private int selectedHour;
        private SaveNameFieldState state;
        private string validationName = "";
        private bool stateInitialized;
        private string error = "";
        private string notice = "";
        private Vector2 scroll;
        private bool initialSizeComputed;
        private Vector2 computedInitialSize;
        private float[]? actionWidths;

        public Dialog_GlobalFocusPresetEditor(FocusPresetData? source, bool isNew,
            Action? onLibraryChanged = null, IEnumerable<string>? existingNames = null)
        {
            this.isNew = isNew;
            this.onLibraryChanged = onLibraryChanged;
            otherNames = new HashSet<string>(
                (existingNames ?? Enumerable.Empty<string>())
                    .Where(value => !string.IsNullOrWhiteSpace(value))
                    .Select(value => value.Trim()),
                StringComparer.Ordinal);
            data = source != null
                ? source.Clone()
                : new FocusPresetData
                {
                    Name = FocusPresetNaming.UniqueName(
                        OrderedWorkText.T("OrderedWork.GlobalFocus.Editor.NewDefaultName",
                            "New focus"), existingNames)
                };
            name = data.Name ?? "";
            doCloseX = true;
            doCloseButton = false;
            resizeable = false;
            draggable = true;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = false;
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
                    float rowWidth = Math.Max(360f,
                        PresetDialogMetrics.ActionRowWidth(ActionWidths(),
                            PresetDialogMetrics.Gap));
                    PresetDialogSize size = PresetDialogMetrics.PickerWindowSize(
                        HourFocusStack.MaxFocus, rowWidth, false, FooterHeight(),
                        StandardMargin, Verse.UI.screenWidth, Verse.UI.screenHeight);
                    computedInitialSize = new Vector2(size.Width, size.Height);
                }
                return computedInitialSize;
            }
        }

        private static float FooterHeight()
        {
            float gridHeight = UiSpacing.ControlHeight * 2f + UiSpacing.Pad;
            return PresetDialogMetrics.SaveRowHeight + PresetDialogMetrics.Gap
                + PresetDialogMetrics.ErrorRowHeight + PresetDialogMetrics.Gap
                + gridHeight + PresetDialogMetrics.Gap
                + UiSpacing.ControlHeight + PresetDialogMetrics.Gap
                + PresetDialogMetrics.MessageRowHeight + PresetDialogMetrics.Gap
                + PresetDialogMetrics.ActionRowHeight + PresetDialogMetrics.Gap;
        }

        private float[] ActionWidths()
        {
            float[]? cached = actionWidths;
            if (cached != null)
            {
                return cached;
            }
            cached = new[]
            {
                UiPresetDialog.MeasureActionButtonWidth(
                    OrderedWorkText.T("OrderedWork.Common.Cancel", "Cancel"),
                    PresetDialogMetrics.FooterButtonWidth, 160f),
                UiPresetDialog.MeasureActionButtonWidth(
                    OrderedWorkText.T("OrderedWork.Common.Save", "Save"),
                    PresetDialogMetrics.FooterButtonWidth, 160f)
            };
            actionWidths = cached;
            return cached;
        }

        public override void DoWindowContents(Rect inRect)
        {
            if (UiPresetDialog.TryConsumeConfirm())
            {
                SavePreset();
                return;
            }

            Text.Font = GameFont.Small;
            string title = isNew
                ? OrderedWorkText.T("OrderedWork.GlobalFocus.Editor.NewTitle",
                    "New global focus preset")
                : OrderedWorkText.T("OrderedWork.GlobalFocus.Editor.Title",
                    "Edit global focus preset");
            string hint = OrderedWorkText.T("OrderedWork.GlobalFocus.Editor.Hint",
                "Click an hour to edit its ordered WorkType list.");
            string preview = FocusPresetPreview.Describe(data);
            string titleTip = string.IsNullOrEmpty(preview) ? hint : hint + "\n" + preview;
            UiPresetDialog.DrawFrame(inRect, title, titleTip, out Rect content);

            Rect nameRow = new Rect(content.x, content.y, content.width,
                PresetDialogMetrics.SaveRowHeight);
            string previousName = name;
            UiPresetDialog.DrawNameField(nameRow, ref name,
                OrderedWorkText.T("OrderedWork.Focus.NameLabel", "Name"),
                PresetDialogMetrics.LabelColumnWidth, hint,
                invalid: !state.IsValid);
            if (!string.Equals(previousName, name, StringComparison.Ordinal))
            {
                error = "";
            }
            RefreshValidation();
            if (!state.IsValid)
            {
                error = UiNameField.ErrorMessage(state,
                    OrderedWorkText.T("OrderedWork.Focus.Transfer.Error.NameConflict",
                        "A global focus preset with that name already exists."));
            }

            Rect errorRow = new Rect(content.x,
                nameRow.yMax + PresetDialogMetrics.Gap, content.width,
                PresetDialogMetrics.ErrorRowHeight);
            if (!string.IsNullOrEmpty(error))
            {
                Color previousColor = GUI.color;
                GUI.color = UiColors.WarningText;
                WorkPanel.DrawRowText(errorRow, error);
                TooltipHandler.TipRegion(errorRow, error);
                GUI.color = previousColor;
            }

            float gridTop = errorRow.yMax + PresetDialogMetrics.Gap;
            float gridHeight = UiSpacing.ControlHeight * 2f + UiSpacing.Pad;
            DrawHourGrid(new Rect(content.x, gridTop, content.width, gridHeight));

            Rect hourButtons = new Rect(content.x, gridTop + gridHeight + PresetDialogMetrics.Gap,
                content.width, UiSpacing.ControlHeight);
            DrawHourActions(hourButtons);

            Rect actionRow = new Rect(content.x,
                content.yMax - PresetDialogMetrics.ActionRowHeight, content.width,
                PresetDialogMetrics.ActionRowHeight);
            Rect messageRow = new Rect(content.x,
                actionRow.y - PresetDialogMetrics.Gap - PresetDialogMetrics.MessageRowHeight,
                content.width, PresetDialogMetrics.MessageRowHeight);
            Rect listRect = new Rect(content.x,
                hourButtons.yMax + PresetDialogMetrics.Gap, content.width,
                Mathf.Max(0f, messageRow.y - PresetDialogMetrics.Gap
                    - (hourButtons.yMax + PresetDialogMetrics.Gap)));
            DrawHourList(listRect);

            string hourText = selectedHour.ToString("00") + ":00";
            string message = string.IsNullOrEmpty(notice)
                ? string.Format(OrderedWorkText.T(
                        "OrderedWork.GlobalFocus.Editor.HourTip", "Hour {0}: {1}"),
                    hourText, FocusPresetPreview.HourDescribe(data, selectedHour))
                : notice;
            UiPresetDialog.DrawMessage(messageRow, message);

            int clicked = UiPresetDialog.DrawActionRow(actionRow, new[]
            {
                UiPresetDialog.Button(
                    OrderedWorkText.T("OrderedWork.Common.Cancel", "Cancel"),
                    null, true, null, ActionWidths()[0]),
                UiPresetDialog.Button(
                    OrderedWorkText.T("OrderedWork.Common.Save", "Save"),
                    null, state.IsValid, null, ActionWidths()[1])
            });
            if (clicked == 0)
            {
                Close();
            }
            else if (clicked == 1)
            {
                SavePreset();
            }
        }

        private void DrawHourGrid(Rect area)
        {
            float gap = UiSpacing.Pad;
            float cellWidth = Mathf.Max(1f,
                (area.width - gap * (HourColumns - 1)) / HourColumns);
            float cellHeight = (area.height - gap) * 0.5f;
            GameFont previousFont = Text.Font;
            try
            {
                Text.Font = GameFont.Tiny;
                for (int hour = 0; hour < FocusPresetData.SlotCount; hour++)
                {
                    int column = hour % HourColumns;
                    int row = hour / HourColumns;
                    Rect cell = new Rect(area.x + column * (cellWidth + gap),
                        area.y + row * (cellHeight + gap), cellWidth, cellHeight);
                    List<string> focus = HourFocus(hour);
                    Widgets.DrawBoxSolid(cell, hour == selectedHour
                        ? UiColors.ColumnHeaderBackground
                        : UiColors.EmptyColumn);
                    UiBorder.Draw(cell, UiBorderStyle.Standard,
                        selected: hour == selectedHour, hovered: Mouse.IsOver(cell));
                    string label = focus.Count > 0
                        ? hour.ToString("00") + " " + focus.Count
                        : hour.ToString("00");
                    WorkPanel.DrawCellText(cell, label, TextAnchor.MiddleCenter);
                    string tooltip = string.Format(OrderedWorkText.T(
                            "OrderedWork.GlobalFocus.Editor.HourTip", "Hour {0}: {1}"),
                        hour.ToString("00") + ":00",
                        FocusPresetPreview.HourDescribe(data, hour));
                    TooltipHandler.TipRegion(cell, tooltip);
                    if (Widgets.ButtonInvisible(cell))
                    {
                        selectedHour = hour;
                        notice = "";
                    }
                }
            }
            finally
            {
                Text.Font = previousFont;
            }
        }

        private void DrawHourActions(Rect area)
        {
            float gap = UiSpacing.Pad;
            float[] widths = PresetDialogMetrics.SideBySideWidths(area.width, 2, gap);
            Rect addRect = new Rect(area.x, area.y, widths[0], area.height);
            Rect clearRect = new Rect(area.x + widths[0] + gap, area.y, widths[1],
                area.height);
            List<string> focus = HourFocus(selectedHour);
            bool canAdd = focus.Count < HourFocusStack.MaxFocus;
            string fullTip = string.Format(OrderedWorkText.T(
                    "OrderedWork.GlobalFocus.Editor.PickFull",
                    "This hour already has the maximum of {0} entries."),
                HourFocusStack.MaxFocus);
            if (UiButtonBar.ButtonEllipsis(addRect,
                OrderedWorkText.T("OrderedWork.GlobalFocus.Editor.AddWork", "Add work"),
                canAdd,
                canAdd
                    ? OrderedWorkText.T("OrderedWork.GlobalFocus.Editor.AddTip",
                        "Choose a WorkType to append to the selected hour.")
                    : fullTip))
            {
                OpenWorkTypePicker(focus);
            }
            if (UiButtonBar.ButtonEllipsis(clearRect,
                OrderedWorkText.T("OrderedWork.GlobalFocus.Editor.ClearHour", "Clear hour"),
                focus.Count > 0,
                OrderedWorkText.T("OrderedWork.GlobalFocus.Editor.ClearHourTip",
                    "Remove all WorkTypes from the selected hour.")))
            {
                SetHourFocus(selectedHour, new List<string>());
                notice = "";
            }
        }

        private void DrawHourList(Rect listRect)
        {
            List<string> focus = HourFocus(selectedHour);
            if (focus.Count == 0)
            {
                UiPresetDialog.DrawEmptyState(listRect,
                    OrderedWorkText.T("OrderedWork.GlobalFocus.Editor.HourEmpty",
                        "No focus entries for this hour."));
                return;
            }
            int pendingMoveFrom = -1;
            int pendingMoveTo = -1;
            bool pendingRemove = false;
            int pendingRemoveIndex = -1;
            List<string> current = focus;
            UiScrollPane.Draw(listRect, ref scroll,
                Mathf.Max(listRect.height,
                    PresetDialogMetrics.ListContentHeight(current.Count)),
                this, delegate(Rect view)
                {
                    for (int i = 0; i < current.Count; i++)
                    {
                        string defName = current[i];
                        WorkTypeDef? type = DefDatabase<WorkTypeDef>.GetNamedSilentFail(defName);
                        string display = type != null
                            ? WorkTypePaletteView.DisplayName(type)
                            : defName;
                        string label = (i + 1) + ". " + display;
                        string? detail = type != null
                            && !string.Equals(display, defName, StringComparison.Ordinal)
                            ? defName
                            : null;
                        string tooltip = string.Format(OrderedWorkText.T(
                                "OrderedWork.GlobalFocus.Editor.RowTip",
                                "Hour {0}, priority {1}: {2}."),
                            selectedHour.ToString("00") + ":00", i + 1, display);
                        if (type == null)
                        {
                            tooltip += "\n" + string.Format(OrderedWorkText.T(
                                "OrderedWork.GlobalFocus.Editor.MissingDef",
                                "Missing WorkTypeDef kept as text: {0}"), defName);
                        }
                        Rect row = new Rect(0f,
                            i * (PresetDialogMetrics.RowHeight
                                + PresetDialogMetrics.RowGap),
                            view.width, PresetDialogMetrics.RowHeight);
                        PresetRowButton[] buttons =
                        {
                            UiPresetDialog.RowButton(PresetRowAction.Load,
                                OrderedWorkText.T("OrderedWork.GlobalFocus.Editor.Up", "Up"),
                                OrderedWorkText.T("OrderedWork.GlobalFocus.Editor.UpTip",
                                    "Move this entry up."),
                                enabled: i > 0),
                            UiPresetDialog.RowButton(PresetRowAction.Overwrite,
                                OrderedWorkText.T("OrderedWork.GlobalFocus.Editor.Down", "Down"),
                                OrderedWorkText.T("OrderedWork.GlobalFocus.Editor.DownTip",
                                    "Move this entry down."),
                                enabled: i < current.Count - 1),
                            UiPresetDialog.RowButton(PresetRowAction.Delete,
                                OrderedWorkText.T("OrderedWork.GlobalFocus.Editor.Remove", "Remove"),
                                OrderedWorkText.T("OrderedWork.GlobalFocus.Editor.RemoveTip",
                                    "Remove this entry from the hour."))
                        };
                        PresetRowHit hit = UiPresetDialog.DrawPickerRow(row, i, label,
                            detail, false, tooltip, null, buttons);
                        if (hit.Action == PresetRowAction.Load && i > 0)
                        {
                            pendingMoveFrom = i;
                            pendingMoveTo = i - 1;
                            break;
                        }
                        if (hit.Action == PresetRowAction.Overwrite
                            && i < current.Count - 1)
                        {
                            pendingMoveFrom = i;
                            pendingMoveTo = i + 1;
                            break;
                        }
                        if (hit.Action == PresetRowAction.Delete)
                        {
                            pendingRemove = true;
                            pendingRemoveIndex = i;
                            break;
                        }
                    }
                });
            if (pendingRemove)
            {
                RemoveEntry(pendingRemoveIndex);
            }
            else if (pendingMoveFrom >= 0)
            {
                MoveEntry(pendingMoveFrom, pendingMoveTo);
            }
        }

        private List<string> HourFocus(int hour)
        {
            List<string> result = new List<string>();
            if (data.Slots == null || hour < 0 || hour >= data.Slots.Count
                || data.Slots[hour] == null)
            {
                return result;
            }
            foreach (string? raw in data.Slots[hour])
            {
                string value = (raw ?? "").Trim();
                if (value.Length > 0)
                {
                    result.Add(value);
                }
            }
            return result;
        }

        private void SetHourFocus(int hour, List<string> focus)
        {
            if (data.Slots == null)
            {
                data.Slots = FocusPresetData.NewSlots();
            }
            while (data.Slots.Count < FocusPresetData.SlotCount)
            {
                data.Slots.Add(new List<string>());
            }
            data.Slots[hour] = HourFocusStack.NormalizeFocus(focus);
            data.Normalize();
        }

        private void MoveEntry(int from, int to)
        {
            List<string> focus = HourFocus(selectedHour);
            if (from < 0 || from >= focus.Count || to < 0 || to >= focus.Count
                || from == to)
            {
                return;
            }
            string moved = focus[from];
            focus.RemoveAt(from);
            focus.Insert(to, moved);
            SetHourFocus(selectedHour, focus);
            notice = "";
        }

        private void RemoveEntry(int index)
        {
            List<string> focus = HourFocus(selectedHour);
            if (index < 0 || index >= focus.Count)
            {
                return;
            }
            focus.RemoveAt(index);
            SetHourFocus(selectedHour, focus);
            notice = "";
        }

        private void RefreshValidation()
        {
            if (stateInitialized
                && string.Equals(validationName, name, StringComparison.Ordinal))
            {
                return;
            }
            validationName = name;
            stateInitialized = true;
            state = SaveNameFieldRules.Evaluate(name,
                normalized => !otherNames.Contains(normalized), allowEmpty: false);
        }

        private void ShowInvalidNameAlert()
        {
            RefreshValidation();
            string message = UiNameField.ErrorMessage(state,
                OrderedWorkText.T("OrderedWork.Focus.Transfer.Error.NameConflict",
                    "A global focus preset with that name already exists."));
            error = message;
            UiNameField.ShowTemporaryNameError(message);
        }

        private void OpenWorkTypePicker(List<string> focus)
        {
            if (focus.Count >= HourFocusStack.MaxFocus)
            {
                return;
            }
            Find.WindowStack.Add(new Dialog_GlobalFocusWorkTypePicker(
                OrderedWorkText.T("OrderedWork.GlobalFocus.Editor.PickTitle",
                    "Choose WorkType"),
                focus,
                delegate(string defName)
                {
                    if (string.IsNullOrWhiteSpace(defName))
                    {
                        return;
                    }
                    List<string> next = HourFocus(selectedHour);
                    if (next.Any(existing => string.Equals(existing, defName,
                        StringComparison.Ordinal)))
                    {
                        return;
                    }
                    next.Add(defName.Trim());
                    SetHourFocus(selectedHour, next);
                    notice = "";
                }));
        }

        private void SavePreset()
        {
            RefreshValidation();
            if (!state.IsValid)
            {
                ShowInvalidNameAlert();
                return;
            }
            data.Name = state.NormalizedName;
            data.Normalize();
            ExportFocusPresetResult result = isNew
                ? FocusConfigSnapshotService.CreateGlobalPreset(data, state.NormalizedName)
                : FocusConfigSnapshotService.UpdateGlobalPreset(data.Id, data,
                    state.NormalizedName);
            if (!result.Success)
            {
                error = FocusTransferUi.ErrorMessage(result);
                FocusTransferUi.ShowFailure(isNew ? "create" : "update", result);
                return;
            }
            FocusTransferUi.NotifyGlobalLibraryChanged(onLibraryChanged);
            string warning = FocusTransferUi.MissingDefWarning(result.Warnings);
            if (!string.IsNullOrEmpty(warning))
            {
                Messages.Message(warning, MessageTypeDefOf.TaskCompletion, false);
            }
            Messages.Message(string.Format(isNew
                    ? OrderedWorkText.T("OrderedWork.GlobalFocus.Editor.Created",
                        "Saved global focus preset \"{0}\".")
                    : OrderedWorkText.T("OrderedWork.GlobalFocus.Editor.Saved",
                        "Saved global focus preset \"{0}\"."),
                    result.GlobalName), MessageTypeDefOf.TaskCompletion, false);
            Close();
        }
    }

    /// <summary>
    /// WorkType picker for one global focus hour. Hides entries already present
    /// in the hour and appends the chosen WorkType defName to that hour only.
    /// </summary>
    internal sealed class Dialog_GlobalFocusWorkTypePicker : Window
    {
        private readonly string title;
        private readonly Action<string> onPick;
        private readonly List<WorkTypeOption> options = new List<WorkTypeOption>();
        private int selectedIndex = -1;
        private Vector2 scroll;
        private bool initialSizeComputed;
        private Vector2 computedInitialSize;

        private struct WorkTypeOption
        {
            public string DefName;
            public string Label;
        }

        public Dialog_GlobalFocusWorkTypePicker(string title,
            IEnumerable<string>? excludedDefNames, Action<string> onPick)
        {
            this.title = title ?? "";
            this.onPick = onPick;
            HashSet<string> excluded = new HashSet<string>(
                (excludedDefNames ?? Enumerable.Empty<string>())
                    .Where(value => !string.IsNullOrWhiteSpace(value))
                    .Select(value => value.Trim()),
                StringComparer.Ordinal);
            List<WorkTypeDef> defs = DefDatabase<WorkTypeDef>.AllDefsListForReading
                .Where(def => def != null && !string.IsNullOrEmpty(def.defName)
                    && !excluded.Contains(def.defName))
                .OrderBy(def => WorkTypePaletteView.DisplayName(def),
                    StringComparer.OrdinalIgnoreCase)
                .ThenBy(def => def.defName, StringComparer.Ordinal)
                .ToList();
            for (int i = 0; i < defs.Count; i++)
            {
                options.Add(new WorkTypeOption
                {
                    DefName = defs[i].defName,
                    Label = WorkTypePaletteView.DisplayName(defs[i])
                });
            }
            doCloseX = true;
            doCloseButton = false;
            resizeable = false;
            draggable = true;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = false;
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
                    PresetDialogSize size = PresetDialogMetrics.PickerWindowSize(
                        options.Count,
                        PresetDialogMetrics.PickerRowWidth(
                            UiPresetDialog.MeasureMaxLabelWidth(
                                options.Select(option => option.Label)), null),
                        false, PresetDialogMetrics.ActionRowHeight + PresetDialogMetrics.Gap,
                        StandardMargin, Verse.UI.screenWidth, Verse.UI.screenHeight);
                    computedInitialSize = new Vector2(size.Width, size.Height);
                }
                return computedInitialSize;
            }
        }

        public override void DoWindowContents(Rect inRect)
        {
            if (UiPresetDialog.TryConsumeConfirm() && selectedIndex >= 0
                && selectedIndex < options.Count)
            {
                Pick(options[selectedIndex]);
                return;
            }
            Text.Font = GameFont.Small;
            UiPresetDialog.DrawFrame(inRect, title, null, out Rect content);
            UiPresetDialog.HandleListKeys(options.Count, ref selectedIndex);
            Rect listRect = new Rect(content.x, content.y, content.width,
                Mathf.Max(0f, content.height - PresetDialogMetrics.ActionRowHeight
                    - PresetDialogMetrics.Gap));
            WorkTypeOption? activated = null;
            if (options.Count == 0)
            {
                UiPresetDialog.DrawEmptyState(listRect,
                    OrderedWorkText.T("OrderedWork.GlobalFocus.Editor.PickEmpty",
                        "No WorkTypes available."));
            }
            else
            {
                string hint = OrderedWorkText.T(
                    "OrderedWork.GlobalFocus.Editor.PickHint",
                    "Click to select; double-click or Choose to add.");
                UiScrollPane.Draw(listRect, ref scroll,
                    Mathf.Max(listRect.height,
                        PresetDialogMetrics.ListContentHeight(options.Count)),
                    this, delegate(Rect view)
                    {
                        for (int i = 0; i < options.Count; i++)
                        {
                            WorkTypeOption option = options[i];
                            Rect row = new Rect(0f,
                                i * (PresetDialogMetrics.RowHeight
                                    + PresetDialogMetrics.RowGap),
                                view.width, PresetDialogMetrics.RowHeight);
                            string tooltip = option.Label + "\n" + option.DefName
                                + "\n" + hint;
                            PresetRowHit hit = UiPresetDialog.DrawPickerRow(row, i,
                                option.Label, null, i == selectedIndex, tooltip, null, null);
                            if (hit.Kind == PresetRowHitKind.Select)
                            {
                                selectedIndex = i;
                            }
                            else if (hit.Kind == PresetRowHitKind.Activate)
                            {
                                activated = option;
                                break;
                            }
                        }
                    });
            }
            if (activated.HasValue)
            {
                Pick(activated.Value);
                return;
            }
            Rect buttons = new Rect(content.x,
                content.yMax - PresetDialogMetrics.ActionRowHeight, content.width,
                PresetDialogMetrics.ActionRowHeight);
            bool canPick = selectedIndex >= 0 && selectedIndex < options.Count;
            int clicked = UiPresetDialog.DrawActionRow(buttons, new[]
            {
                UiPresetDialog.Button(
                    OrderedWorkText.T("OrderedWork.Common.Cancel", "Cancel"),
                    null, true, null, PresetDialogMetrics.FooterButtonWidth),
                UiPresetDialog.Button(
                    OrderedWorkText.T("OrderedWork.GlobalFocus.Editor.PickChoose",
                        "Choose"),
                    null, canPick, null, PresetDialogMetrics.FooterButtonWidth)
            });
            if (clicked == 0)
            {
                Close();
            }
            else if (clicked == 1 && canPick)
            {
                Pick(options[selectedIndex]);
            }
        }

        private void Pick(WorkTypeOption option)
        {
            Action<string> callback = onPick;
            Close();
            callback?.Invoke(option.DefName);
        }
    }
}
