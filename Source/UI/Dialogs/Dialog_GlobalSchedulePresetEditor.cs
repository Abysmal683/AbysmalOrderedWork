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
    /// Practical editor for one global scheduler preset: exact validated name plus
    /// a 24-hour stacked paint grid using the shared schedule brush, paint gesture
    /// and assignment colors. Left click paints the selected brush, drag paints
    /// across hours and right click resets an hour to the default assignment.
    /// Unknown defNames are preserved as stored text and reported as warnings.
    /// Writes only the fixed global library, never the active save.
    /// </summary>
    public sealed class Dialog_GlobalSchedulePresetEditor : Window
    {
        private const int HourColumns = 8;
        private const float BrushRowHeight = UiSpacing.RowHeight;
        private const float HourCellHeight = 38f;

        private readonly bool isNew;
        private readonly Action? onLibraryChanged;
        private readonly HashSet<string> otherNames;
        private readonly ScheduleBrush brush = new ScheduleBrush();
        private readonly UiPaintGesture paint = new UiPaintGesture("global-schedule-paint");
        private SchedulePresetData data;
        private string name;
        private SaveNameFieldState state;
        private string validationName = "";
        private bool stateInitialized;
        private string error = "";
        private string notice = "";
        private Vector2 gridScroll;
        private bool initialSizeComputed;
        private Vector2 computedInitialSize;

        public Dialog_GlobalSchedulePresetEditor(SchedulePresetData? source, bool isNew,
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
                : new SchedulePresetData
                {
                    Name = SchedulePresetNaming.UniqueName(
                        OrderedWorkText.T("OrderedWork.GlobalSchedule.Editor.NewDefaultName",
                            "New schedule"), existingNames)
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
                        + BrushRowHeight + PresetDialogMetrics.Gap
                        + HourGridHeight() + PresetDialogMetrics.Gap
                        + PresetDialogMetrics.MessageRowHeight + PresetDialogMetrics.Gap
                        + PresetDialogMetrics.ActionRowHeight;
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
                return (SchedulePresetData.SlotCount + HourColumns - 1) / HourColumns;
            }
        }

        private static float HourGridHeight()
        {
            int rows = HourRows;
            return rows * HourCellHeight + Mathf.Max(0, rows - 1) * UiSpacing.Pad;
        }

        public override void DoWindowContents(Rect inRect)
        {
            if (UiPresetDialog.TryConsumeConfirm())
            {
                SavePreset();
                return;
            }
            paint.PollReleased();
            if (Event.current != null && Event.current.type == EventType.MouseUp)
            {
                paint.End();
            }
            brush.Ensure();

            Text.Font = GameFont.Small;
            string title = isNew
                ? OrderedWorkText.T("OrderedWork.GlobalSchedule.Editor.NewTitle",
                    "New global schedule preset")
                : OrderedWorkText.T("OrderedWork.GlobalSchedule.Editor.Title",
                    "Edit global schedule preset");
            string hint = OrderedWorkText.T("OrderedWork.GlobalSchedule.Editor.Hint",
                "Choose an assignment brush, then click or drag over hours to paint. Right click resets an hour to Anything.");
            UiPresetDialog.DrawFrame(inRect, title, hint, out Rect content);

            Rect nameRow = new Rect(content.x, content.y, content.width,
                PresetDialogMetrics.SaveRowHeight);
            string previousName = name;
            UiPresetDialog.DrawNameField(nameRow, ref name,
                OrderedWorkText.T("OrderedWork.Schedule.NameLabel", "Name"),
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
                    OrderedWorkText.T("OrderedWork.Schedule.Transfer.Error.NameConflict",
                        "A global schedule preset with that name already exists."));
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

            Rect brushRow = new Rect(content.x,
                errorRow.yMax + PresetDialogMetrics.Gap, content.width,
                BrushRowHeight);
            DrawBrushRow(brushRow);

            float gridTop = brushRow.yMax + PresetDialogMetrics.Gap;
            Rect gridRect = new Rect(content.x, gridTop, content.width,
                HourGridHeight());
            DrawHourGrid(gridRect);

            Rect actionRow = new Rect(content.x,
                content.yMax - PresetDialogMetrics.ActionRowHeight, content.width,
                PresetDialogMetrics.ActionRowHeight);
            Rect messageRow = new Rect(content.x,
                actionRow.y - PresetDialogMetrics.Gap - PresetDialogMetrics.MessageRowHeight,
                content.width, PresetDialogMetrics.MessageRowHeight);
            string preview = SchedulePresetPreview.Describe(data);
            string message = string.IsNullOrEmpty(notice)
                ? (preview.Length > 0 ? preview : hint)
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

        private void DrawBrushRow(Rect area)
        {
            TimeAssignmentDef? selected = brush.Selected;
            string selectedLabel = selected != null
                ? selected.LabelCap.ToString()
                : OrderedWorkText.T("OrderedWork.GlobalSchedule.Editor.PickEmpty",
                    "No time assignment defs.");
            string brushLabel = string.Format(OrderedWorkText.T(
                    "OrderedWork.GlobalSchedule.Editor.Brush", "Brush: {0}"),
                selectedLabel);
            float swatch = UiSpacing.IconSmall;
            Rect swatchRect = new Rect(area.x, area.y + (area.height - swatch) * 0.5f,
                swatch, swatch);
            Widgets.DrawBoxSolid(swatchRect, selected != null
                ? ScheduleVisuals.AssignmentColor(selected)
                : UiColors.EmptyColumn);
            float buttonWidth = Mathf.Min(220f,
                Mathf.Max(swatch + UiSpacing.Pad + 120f, area.width * 0.5f));
            Rect buttonRect = new Rect(area.x + swatch + UiSpacing.Pad, area.y,
                Mathf.Max(0f, buttonWidth - swatch - UiSpacing.Pad), area.height);
            if (UiButtonBar.ButtonEllipsis(buttonRect, brushLabel, selected != null,
                OrderedWorkText.T("OrderedWork.Schedule.BrushTip",
                    "Active schedule brush. Click or drag over a cell to paint this assignment.")))
            {
                OpenBrushPicker();
            }
        }

        private void DrawHourGrid(Rect area)
        {
            UiScrollPane.Draw(area, ref gridScroll, HourGridHeight(), this,
                delegate(Rect view)
                {
                    float gap = UiSpacing.Pad;
                    float cellWidth = Mathf.Max(1f,
                        (view.width - gap * (HourColumns - 1)) / HourColumns);
                    GameFont previousFont = Text.Font;
                    try
                    {
                        for (int hour = 0; hour < SchedulePresetData.SlotCount; hour++)
                        {
                            int column = hour % HourColumns;
                            int row = hour / HourColumns;
                            Rect cell = new Rect(column * (cellWidth + gap),
                                row * (HourCellHeight + gap), cellWidth, HourCellHeight);
                            string raw = SchedulePresetEditorRules.SlotName(data, hour);
                            TimeAssignmentDef? def = SchedulePolicyResolver.ResolveDef(raw);
                            Color fill = def != null
                                ? ScheduleVisuals.AssignmentColor(def)
                                : UiColors.EmptyColumn;
                            if ((row & 1) == 1)
                            {
                                fill = new Color(fill.r * 0.86f, fill.g * 0.86f,
                                    fill.b * 0.86f, fill.a);
                            }
                            Widgets.DrawBoxSolid(cell, fill);
                            UiBorder.Draw(cell, UiBorderStyle.Standard, false,
                                Mouse.IsOver(cell));
                            Text.Font = GameFont.Tiny;
                            WorkPanel.DrawRowText(new Rect(cell.x + UiSpacing.Micro,
                                cell.y, Mathf.Max(0f, cell.width - UiSpacing.Pad),
                                UiSpacing.CompactRowHeight), hour.ToString("00"));
                            Text.Font = GameFont.Small;
                            string label = def != null
                                ? ScheduleVisuals.ShortLabel(def, cell.width)
                                : (raw.Length > 0 ? raw : "—");
                            WorkPanel.DrawCellText(new Rect(cell.x, cell.y + 10f,
                                cell.width, Mathf.Max(0f, cell.height - 10f)), label,
                                TextAnchor.MiddleCenter);
                            string shown = def != null
                                ? def.LabelCap.ToString()
                                : (raw.Length > 0 ? raw : "—");
                            string tooltip = string.Format(OrderedWorkText.T(
                                    "OrderedWork.GlobalSchedule.Editor.RowTip",
                                    "Hour {0}: {1}. Left click paints the brush; right click resets to the default assignment."),
                                hour.ToString("00") + ":00", shown);
                            if (raw.Length > 0 && def == null)
                            {
                                tooltip += "\n" + string.Format(OrderedWorkText.T(
                                    "OrderedWork.GlobalSchedule.Editor.MissingDef",
                                    "Missing TimeAssignmentDef kept as text: {0}"), raw);
                            }
                            TooltipHandler.TipRegion(cell, tooltip);
                            paint.HandleCell(cell, hour, delegate(int index, bool erase)
                            {
                                if (SchedulePresetEditorRules.Paint(data, index,
                                    erase ? null : brush.Selected?.defName, erase,
                                    SchedulePolicyResolver.FallbackAssignmentDefName()))
                                {
                                    notice = "";
                                }
                            });
                        }
                    }
                    finally
                    {
                        Text.Font = previousFont;
                    }
                });
        }

        private void OpenBrushPicker()
        {
            Find.WindowStack.Add(new Dialog_GlobalScheduleAssignmentPicker(
                OrderedWorkText.T("OrderedWork.GlobalSchedule.Editor.PickTitle",
                    "Choose time assignment"),
                brush.Selected != null ? brush.Selected.defName : "",
                delegate(string defName)
                {
                    TimeAssignmentDef? def = SchedulePolicyResolver.ResolveDef(defName);
                    if (def != null)
                    {
                        brush.Selected = def;
                        notice = "";
                    }
                }));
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
                OrderedWorkText.T("OrderedWork.Schedule.Transfer.Error.NameConflict",
                    "A global schedule preset with that name already exists."));
            error = message;
            UiNameField.ShowTemporaryNameError(message);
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
            ExportSchedulePresetResult result = isNew
                ? ScheduleConfigSnapshotService.CreateGlobalPreset(data, state.NormalizedName)
                : ScheduleConfigSnapshotService.UpdateGlobalPreset(data.Id, data,
                    state.NormalizedName);
            if (!result.Success)
            {
                error = ScheduleTransferUi.ErrorMessage(result);
                ScheduleTransferUi.ShowFailure(isNew ? "create" : "update", result);
                return;
            }
            ScheduleTransferUi.NotifyGlobalLibraryChanged(onLibraryChanged);
            string warning = ScheduleTransferUi.MissingDefWarning(result.Warnings);
            if (!string.IsNullOrEmpty(warning))
            {
                Messages.Message(warning, MessageTypeDefOf.TaskCompletion, false);
            }
            Messages.Message(string.Format(isNew
                    ? OrderedWorkText.T("OrderedWork.GlobalSchedule.Editor.Created",
                        "Saved global schedule preset \"{0}\".")
                    : OrderedWorkText.T("OrderedWork.GlobalSchedule.Editor.Saved",
                        "Saved global schedule preset \"{0}\"."),
                    result.GlobalName), MessageTypeDefOf.TaskCompletion, false);
            Close();
        }
    }

    /// <summary>
    /// Assignment picker for the global schedule brush. Lists live
    /// TimeAssignmentDef defs with the shared picker contract; clicking a row or
    /// pressing Enter chooses and closes while Esc/X closes unchanged. Closing
    /// leaves the stored slots (including unknown defNames) unchanged.
    /// </summary>
    internal sealed class Dialog_GlobalScheduleAssignmentPicker : Window
    {
        private readonly string title;
        private readonly Action<string> onPick;
        private readonly List<AssignmentOption> options = new List<AssignmentOption>();
        private int selectedIndex = -1;
        private Vector2 scroll;
        private bool initialSizeComputed;
        private Vector2 computedInitialSize;

        private struct AssignmentOption
        {
            public string DefName;
            public string Label;
        }

        public Dialog_GlobalScheduleAssignmentPicker(string title, string currentDefName,
            Action<string> onPick)
        {
            this.title = title ?? "";
            this.onPick = onPick;
            BuildOptions(currentDefName);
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

        private void BuildOptions(string currentDefName)
        {
            List<TimeAssignmentDef> defs = DefDatabase<TimeAssignmentDef>
                .AllDefsListForReading
                .Where(def => def != null)
                .OrderBy(def => def.LabelCap.ToString(), StringComparer.OrdinalIgnoreCase)
                .ToList();
            string current = (currentDefName ?? "").Trim();
            if (current.Length > 0 && SchedulePolicyResolver.ResolveDef(current) == null)
            {
                options.Add(new AssignmentOption
                {
                    DefName = current,
                    Label = current
                });
            }
            for (int i = 0; i < defs.Count; i++)
            {
                options.Add(new AssignmentOption
                {
                    DefName = defs[i].defName ?? "",
                    Label = defs[i].LabelCap.ToString()
                });
            }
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
            AssignmentOption? activated = null;
            if (options.Count == 0)
            {
                UiPresetDialog.DrawEmptyState(listRect,
                    OrderedWorkText.T("OrderedWork.GlobalSchedule.Editor.PickEmpty",
                        "No time assignment defs."));
            }
            else
            {
                string hint = OrderedWorkText.T(
                    "OrderedWork.GlobalSchedule.Editor.PickHint",
                    "Click a row to choose the brush.");
                UiScrollPane.Draw(listRect, ref scroll,
                    Mathf.Max(listRect.height,
                        PresetDialogMetrics.ListContentHeight(options.Count)),
                    this, delegate(Rect view)
                    {
                        for (int i = 0; i < options.Count; i++)
                        {
                            AssignmentOption option = options[i];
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

        private void Pick(AssignmentOption option)
        {
            Action<string> callback = onPick;
            Close();
            callback?.Invoke(option.DefName);
        }
    }
}
