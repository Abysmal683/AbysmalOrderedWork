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
    /// all 24 TimeAssignmentDef defName slots. Unknown defNames are preserved as
    /// stored text and reported as warnings through the global library backend.
    /// Writes only the fixed global library, never the active save.
    /// </summary>
    public sealed class Dialog_GlobalSchedulePresetEditor : Window
    {
        private readonly bool isNew;
        private readonly Action? onLibraryChanged;
        private readonly HashSet<string> otherNames;
        private SchedulePresetData data;
        private string name;
        private SaveNameFieldState state;
        private string validationName = "";
        private bool stateInitialized;
        private string error = "";
        private string notice = "";
        private Vector2 scroll;
        private bool initialSizeComputed;
        private Vector2 computedInitialSize;
        private float[]? actionWidths;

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
                    float rowWidth = Math.Max(320f,
                        PresetDialogMetrics.ActionRowWidth(ActionWidths(),
                            PresetDialogMetrics.Gap));
                    PresetDialogSize size = PresetDialogMetrics.PickerWindowSize(
                        SchedulePresetData.SlotCount, rowWidth, false, FooterHeight(),
                        StandardMargin, Verse.UI.screenWidth, Verse.UI.screenHeight);
                    computedInitialSize = new Vector2(size.Width, size.Height);
                }
                return computedInitialSize;
            }
        }

        private static float FooterHeight()
        {
            return PresetDialogMetrics.SaveRowHeight + PresetDialogMetrics.Gap
                + PresetDialogMetrics.ErrorRowHeight + PresetDialogMetrics.Gap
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
                ? OrderedWorkText.T("OrderedWork.GlobalSchedule.Editor.NewTitle",
                    "New global schedule preset")
                : OrderedWorkText.T("OrderedWork.GlobalSchedule.Editor.Title",
                    "Edit global schedule preset");
            UiPresetDialog.DrawFrame(inRect, title,
                OrderedWorkText.T("OrderedWork.GlobalSchedule.Editor.Hint",
                    "Click an hour row to choose its assignment."), out Rect content);

            Rect nameRow = new Rect(content.x, content.y, content.width,
                PresetDialogMetrics.SaveRowHeight);
            string previousName = name;
            UiPresetDialog.DrawNameField(nameRow, ref name,
                OrderedWorkText.T("OrderedWork.Schedule.NameLabel", "Name"),
                PresetDialogMetrics.LabelColumnWidth,
                OrderedWorkText.T("OrderedWork.GlobalSchedule.Editor.Hint",
                    "Click an hour row to choose its assignment."),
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

            Rect actionRow = new Rect(content.x,
                content.yMax - PresetDialogMetrics.ActionRowHeight, content.width,
                PresetDialogMetrics.ActionRowHeight);
            Rect messageRow = new Rect(content.x,
                actionRow.y - PresetDialogMetrics.Gap - PresetDialogMetrics.MessageRowHeight,
                content.width, PresetDialogMetrics.MessageRowHeight);
            Rect listRect = new Rect(content.x,
                errorRow.yMax + PresetDialogMetrics.Gap, content.width,
                Mathf.Max(0f, messageRow.y - PresetDialogMetrics.Gap
                    - (errorRow.yMax + PresetDialogMetrics.Gap)));

            int pendingHour = -1;
            if (listRect.height > 0f)
            {
                UiScrollPane.Draw(listRect, ref scroll,
                    Mathf.Max(listRect.height,
                        PresetDialogMetrics.ListContentHeight(SchedulePresetData.SlotCount)),
                    this, delegate(Rect view)
                    {
                        for (int hour = 0; hour < SchedulePresetData.SlotCount; hour++)
                        {
                            Rect row = new Rect(0f,
                                hour * (PresetDialogMetrics.RowHeight
                                    + PresetDialogMetrics.RowGap),
                                view.width, PresetDialogMetrics.RowHeight);
                            string hourLabel = hour.ToString("00") + ":00";
                            string raw = SlotAt(hour);
                            TimeAssignmentDef? def = SchedulePolicyResolver.ResolveDef(raw);
                            string assignment = def != null
                                ? def.LabelCap.ToString()
                                : (raw.Length > 0 ? raw : "—");
                            string tooltip = string.Format(OrderedWorkText.T(
                                    "OrderedWork.GlobalSchedule.Editor.RowTip",
                                    "Hour {0}: {1}. Click to change the assignment."),
                                hourLabel, assignment);
                            if (raw.Length > 0 && def == null)
                            {
                                tooltip += "\n" + string.Format(OrderedWorkText.T(
                                    "OrderedWork.GlobalSchedule.Editor.MissingDef",
                                    "Missing TimeAssignmentDef kept as text: {0}"), raw);
                            }
                            PresetRowHit hit = UiPresetDialog.DrawPickerRow(row, hour,
                                hourLabel, assignment, false, tooltip, null, null);
                            if (hit.Kind == PresetRowHitKind.Select
                                || hit.Kind == PresetRowHitKind.Activate)
                            {
                                pendingHour = hour;
                                break;
                            }
                        }
                    });
            }
            if (pendingHour >= 0)
            {
                OpenAssignmentPicker(pendingHour);
                return;
            }

            string message = string.IsNullOrEmpty(notice)
                ? SchedulePresetPreview.Describe(data)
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

        private string SlotAt(int hour)
        {
            return data.Slots != null && hour >= 0 && hour < data.Slots.Count
                ? (data.Slots[hour] ?? "").Trim()
                : "";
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

        private void OpenAssignmentPicker(int hour)
        {
            Find.WindowStack.Add(new Dialog_GlobalScheduleAssignmentPicker(
                OrderedWorkText.T("OrderedWork.GlobalSchedule.Editor.PickTitle",
                    "Choose time assignment"),
                SlotAt(hour),
                delegate(string defName)
                {
                    if (string.IsNullOrWhiteSpace(defName))
                    {
                        return;
                    }
                    if (data.Slots == null)
                    {
                        data.Slots = SchedulePresetData.NewSlots();
                    }
                    while (data.Slots.Count < SchedulePresetData.SlotCount)
                    {
                        data.Slots.Add("");
                    }
                    data.Slots[hour] = defName.Trim();
                    data.Normalize();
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
    /// Assignment picker for one global schedule hour. Lists live
    /// TimeAssignmentDef defs with the shared picker contract; closing leaves the
    /// stored slot (including unknown defNames) unchanged.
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
                    "Click to select; double-click or Choose to confirm.");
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
                    OrderedWorkText.T("OrderedWork.GlobalSchedule.Editor.PickChoose",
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

        private void Pick(AssignmentOption option)
        {
            Action<string> callback = onPick;
            Close();
            callback?.Invoke(option.DefName);
        }
    }
}
