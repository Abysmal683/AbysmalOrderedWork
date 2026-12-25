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
    /// Rows show only the WorkType name, drag-reorder through the shared drag list
    /// and remove on right click from that hour only. Occupied hour cells use the
    /// existing WorkType palette; unknown defNames stay preserved as stored text.
    /// Writes only the fixed global library, never the active save.
    /// </summary>
    public sealed class Dialog_GlobalFocusPresetEditor : Window
    {
        private const int HourColumns = 8;
        private const float HourLabelRowHeight = UiSpacing.ControlHeight;

        private readonly bool isNew;
        private readonly Action? onLibraryChanged;
        private readonly HashSet<string> otherNames;
        private readonly UiDragList hourDragList = new UiDragList();
        private FocusPresetData data;
        private string name;
        private int selectedHour;
        private SaveNameFieldState state;
        private string validationName = "";
        private bool stateInitialized;
        private string error = "";
        private string notice = "";
        private bool initialSizeComputed;
        private Vector2 computedInitialSize;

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
                    const float desiredWidth = 560f;
                    float maxWidth = PresetDialogMetrics.MaxWindowWidthForScreen(
                        Verse.UI.screenWidth, PresetDialogMetrics.MaxWindowWidth);
                    float width = PresetDialogMetrics.WindowWidth(desiredWidth,
                        StandardMargin, PresetDialogMetrics.MinWindowWidth, maxWidth);
                    if (Verse.UI.screenWidth > 0f)
                    {
                        width = PanelSizeRules.ClampWindowWidth(width,
                            PresetDialogMetrics.MinWindowWidth, Verse.UI.screenWidth,
                            PresetDialogMetrics.ScreenMargin);
                    }
                    float contentHeight = PresetDialogMetrics.SaveRowHeight
                        + PresetDialogMetrics.Gap
                        + PresetDialogMetrics.ErrorRowHeight + PresetDialogMetrics.Gap
                        + HourLabelRowHeight + PresetDialogMetrics.Gap
                        + HourGridHeight() + PresetDialogMetrics.Gap
                        + HourFocusStack.MaxFocus * UiDragList.RowHeight
                        + PresetDialogMetrics.Gap + PresetDialogMetrics.MessageRowHeight
                        + PresetDialogMetrics.Gap + PresetDialogMetrics.ActionRowHeight;
                    float height = contentHeight
                        + PresetDialogMetrics.HeaderHeight
                        + PresetDialogMetrics.BodyPadding * 2f
                        + StandardMargin * 2f;
                    height = PanelSizeRules.ClampWindowHeight(height, 340f,
                        Verse.UI.screenHeight, PresetDialogMetrics.ScreenMargin);
                    computedInitialSize = new Vector2(width, height);
                }
                return computedInitialSize;
            }
        }

        private static int HourRows
        {
            get
            {
                return (FocusPresetData.SlotCount + HourColumns - 1) / HourColumns;
            }
        }

        private static float HourGridHeight()
        {
            int rows = HourRows;
            return rows * UiSpacing.RowHeight + Mathf.Max(0, rows - 1) * UiSpacing.Pad;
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
                "Click an hour to edit its ordered WorkType list. Drag rows to reorder; right click removes from that hour.");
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

            Rect hourLabelRect = new Rect(content.x,
                errorRow.yMax + PresetDialogMetrics.Gap, content.width,
                HourLabelRowHeight);
            DrawHourLabelRow(hourLabelRect);

            float gridTop = hourLabelRect.yMax + PresetDialogMetrics.Gap;
            Rect gridRect = new Rect(content.x, gridTop, content.width,
                HourGridHeight());
            DrawHourGrid(gridRect);

            Rect actionRow = new Rect(content.x,
                content.yMax - PresetDialogMetrics.ActionRowHeight, content.width,
                PresetDialogMetrics.ActionRowHeight);
            Rect messageRow = new Rect(content.x,
                actionRow.y - PresetDialogMetrics.Gap - PresetDialogMetrics.MessageRowHeight,
                content.width, PresetDialogMetrics.MessageRowHeight);
            Rect listRect = new Rect(content.x,
                gridRect.yMax + PresetDialogMetrics.Gap, content.width,
                Mathf.Max(0f, messageRow.y - PresetDialogMetrics.Gap
                    - (gridRect.yMax + PresetDialogMetrics.Gap)));
            DrawHourList(listRect);

            string message = string.IsNullOrEmpty(notice)
                ? (preview.Length > 0
                    ? preview
                    : OrderedWorkText.T("OrderedWork.GlobalFocus.Editor.HourEmpty",
                        "No focus entries for this hour."))
                : notice;
            UiPresetDialog.DrawMessage(messageRow, message);

            float saveWidth = UiPresetDialog.MeasureActionButtonWidth(
                OrderedWorkText.T("OrderedWork.Common.Save", "Save"),
                PresetDialogMetrics.FooterButtonWidth, 160f);
            int clicked = UiPresetDialog.DrawActionRow(actionRow, new[]
            {
                UiPresetDialog.Button(
                    OrderedWorkText.T("OrderedWork.Common.Save", "Save"),
                    null, state.IsValid, null, saveWidth)
            });
            if (clicked == 0)
            {
                SavePreset();
            }
        }

        private void DrawHourLabelRow(Rect area)
        {
            string hourText = selectedHour.ToString("00") + ":00";
            string description = FocusPresetPreview.HourDescribe(data, selectedHour);
            string label = string.Format(OrderedWorkText.T(
                    "OrderedWork.GlobalFocus.Editor.HourTip", "Hour {0}: {1}"),
                hourText, description);
            float addWidth = Mathf.Min(Mathf.Max(96f,
                    UiPresetDialog.MeasureTextWidth(OrderedWorkText.T(
                        "OrderedWork.GlobalFocus.Editor.AddWork", "Add work"))
                        + UiSpacing.Medium + UiSpacing.Small),
                area.width * 0.45f);
            Rect labelRect = new Rect(area.x, area.y,
                Mathf.Max(0f, area.width - addWidth - UiSpacing.Small), area.height);
            WorkPanel.DrawBoldRowText(labelRect, label);
            TooltipHandler.TipRegion(labelRect, label);

            List<string> focus = HourFocus(selectedHour);
            bool canAdd = focus.Count < HourFocusStack.MaxFocus;
            string fullTip = string.Format(OrderedWorkText.T(
                    "OrderedWork.GlobalFocus.Editor.PickFull",
                    "This hour already has the maximum of {0} entries."),
                HourFocusStack.MaxFocus);
            Rect addRect = new Rect(area.xMax - addWidth, area.y, addWidth,
                area.height);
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
        }

        private void DrawHourGrid(Rect area)
        {
            float gap = UiSpacing.Pad;
            int rows = HourRows;
            float cellWidth = Mathf.Max(1f,
                (area.width - gap * (HourColumns - 1)) / HourColumns);
            float cellHeight = Mathf.Max(1f,
                (area.height - gap * (rows - 1)) / rows);
            GameFont previousFont = Text.Font;
            try
            {
                for (int hour = 0; hour < FocusPresetData.SlotCount; hour++)
                {
                    int column = hour % HourColumns;
                    int row = hour / HourColumns;
                    Rect cell = new Rect(area.x + column * (cellWidth + gap),
                        area.y + row * (cellHeight + gap), cellWidth, cellHeight);
                    List<string> focus = FocusPresetEditorRules.HourFocus(data, hour);
                    bool occupied = FocusPresetEditorRules.IsHourOccupied(data, hour);
                    Color fill = occupied
                        ? Color.Lerp(UiColors.EmptyColumn, FocusColor(focus[0]), 0.55f)
                        : UiColors.EmptyColumn;
                    if ((row & 1) == 1)
                    {
                        fill = new Color(fill.r * 0.86f, fill.g * 0.86f,
                            fill.b * 0.86f, fill.a);
                    }
                    Widgets.DrawBoxSolid(cell, fill);
                    UiBorder.Draw(cell, UiBorderStyle.Standard,
                        selected: hour == selectedHour, hovered: Mouse.IsOver(cell));
                    string label = occupied
                        ? hour.ToString("00") + " · " + focus.Count
                        : hour.ToString("00");
                    Text.Font = GameFont.Small;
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

        private static Color FocusColor(string defName)
        {
            WorkTypeDef? type = DefDatabase<WorkTypeDef>.GetNamedSilentFail(defName);
            return type != null
                ? WorkTypeColorRegistry.GetColor(type)
                : WorkTypeColorRegistry.HashColor(defName);
        }

        private void DrawHourList(Rect listRect)
        {
            List<string> focus = HourFocus(selectedHour);
            if (focus.Count == 0)
            {
                Rect empty = new Rect(listRect.x, listRect.y, listRect.width,
                    Mathf.Min(listRect.height, PresetDialogMetrics.EmptyStateHeight));
                UiPresetDialog.DrawEmptyState(listRect,
                    OrderedWorkText.T("OrderedWork.GlobalFocus.Editor.HourEmpty",
                        "No focus entries for this hour."));
                if (Event.current != null && Event.current.type == EventType.MouseDown
                    && Event.current.button == 0 && empty.Contains(Event.current.mousePosition))
                {
                    OpenWorkTypePicker(focus);
                    Event.current.Use();
                }
                return;
            }
            int pendingRemove = -1;
            List<string> current = focus;
            hourDragList.Draw(
                listRect,
                current.Count,
                delegate(int index, Rect row)
                {
                    if (!hourDragList.IsDragging && Event.current != null
                        && Event.current.type == EventType.MouseDown
                        && Event.current.button == 1 && Mouse.IsOver(row))
                    {
                        pendingRemove = index;
                        Event.current.Use();
                    }
                    DrawHourFocusRow(row, index, current[index]);
                },
                null,
                null,
                delegate(int from, int to)
                {
                    if (FocusPresetEditorRules.Move(data, selectedHour, from, to))
                    {
                        notice = "";
                    }
                },
                delegate { },
                delegate(int index)
                {
                    return DisplayFocus(current[index]);
                },
                delegate(Rect card, int index)
                {
                    DrawHourFocusRow(card, index, current[index]);
                });
            if (pendingRemove >= 0
                && FocusPresetEditorRules.RemoveAt(data, selectedHour, pendingRemove))
            {
                notice = "";
            }
        }

        private static string DisplayFocus(string defName)
        {
            WorkTypeDef? type = DefDatabase<WorkTypeDef>.GetNamedSilentFail(defName);
            return type != null
                ? WorkTypePaletteView.DisplayName(type)
                : defName;
        }

        private static void DrawHourFocusRow(Rect row, int index, string defName)
        {
            UiZebra.Draw(row, index);
            WorkTypeDef? type = DefDatabase<WorkTypeDef>.GetNamedSilentFail(defName);
            Color color = type != null
                ? WorkTypeColorRegistry.GetColor(type)
                : WorkTypeColorRegistry.HashColor(defName);
            Widgets.DrawBoxSolid(row, new Color(color.r, color.g, color.b, 0.16f));
            UiBorder.Draw(row, UiBorderStyle.Standard, false, Mouse.IsOver(row));
            if (type == null)
            {
                TooltipHandler.TipRegion(row, string.Format(OrderedWorkText.T(
                        "OrderedWork.GlobalFocus.Editor.MissingDef",
                        "Missing WorkTypeDef kept as text: {0}"), defName));
            }
            WorkPanel.DrawRowText(new Rect(row.x + UiSpacing.RowPadding, row.y,
                Mathf.Max(0f, row.width - UiSpacing.RowPadding * 2f), row.height),
                DisplayFocus(defName));
        }

        private List<string> HourFocus(int hour)
        {
            return FocusPresetEditorRules.HourFocus(data, hour);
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
                    if (FocusPresetEditorRules.Add(data, selectedHour, defName))
                    {
                        notice = "";
                    }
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
    /// Clicking a row or pressing Enter picks and closes; Esc/X closes unchanged.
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
                        false, 0f, StandardMargin, Verse.UI.screenWidth,
                        Verse.UI.screenHeight);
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
            Rect listRect = content;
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
                    "Click a row to add it to this hour.");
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
                                activated = option;
                                break;
                            }
                            if (hit.Kind == PresetRowHitKind.Activate)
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
