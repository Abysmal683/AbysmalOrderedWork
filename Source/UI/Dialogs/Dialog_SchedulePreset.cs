using System;
using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.Config;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Localization;
using AbysmalOrderedWork.Services;
using AbysmalOrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;
using Abysmal.Framework.Core;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI
{
    /// <summary>
    /// Schedule preset list. Load sanitizes the preset and applies all 24 hours
    /// to the pawn timetable immediately; save captures the current live
    /// timetable. T8 adds Save / Export / Save &amp; Export over the fixed global
    /// scheduler library plus Load Import / Import &amp; Replace.
    /// </summary>
    public sealed class Dialog_SchedulePreset : Window
    {
        private const float SaveAndExportWidth = 136f;
        private const float ReplaceActionWidth = 156f;

        private static readonly PresetRowAction[] LoadActions =
        {
            PresetRowAction.Load,
            PresetRowAction.Delete
        };

        private static readonly PresetRowAction[] SaveActions =
        {
            PresetRowAction.Overwrite,
            PresetRowAction.Delete
        };

        private readonly bool loadMode;
        private readonly Func<SchedulePreset>? capture;
        private readonly Action<SchedulePreset>? onLoad;
        private List<SchedulePreset> presets;
        private string presetName = "";
        private SchedulePreset? pendingDelete;
        private int selectedIndex = -1;
        private bool closeAfterSave;
        private Vector2 scroll;
        private bool initialSizeComputed;
        private Vector2 computedInitialSize;
        private string notice = "";
        private string error = "";
        private SaveNameFieldState state;
        private string validationName = "";
        private bool stateInitialized;
        private float[]? saveActionWidths;

        public Dialog_SchedulePreset(bool loadMode, Func<SchedulePreset>? capture,
            Action<SchedulePreset>? onLoad, string? initialName = null)
        {
            this.loadMode = loadMode;
            this.capture = capture;
            this.onLoad = onLoad;
            presetName = initialName ?? "";
            presets = SchedulePresetStore.LoadCached();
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
                    float rowWidth = PresetDialogMetrics.PickerRowWidth(
                        UiPresetDialog.MeasureMaxLabelWidth(
                            presets.Select(preset => preset.Name)),
                        loadMode ? LoadActions : SaveActions);
                    if (!loadMode)
                    {
                        rowWidth = Math.Max(rowWidth,
                            PresetDialogMetrics.ActionRowWidth(SaveActionWidths(),
                                PresetDialogMetrics.Gap));
                    }
                    PresetDialogSize size = PresetDialogMetrics.PickerWindowSize(
                        presets.Count, rowWidth, false, FooterHeight(),
                        StandardMargin, Verse.UI.screenWidth, Verse.UI.screenHeight);
                    computedInitialSize = new Vector2(size.Width, size.Height);
                }
                return computedInitialSize;
            }
        }

        private float FooterHeight()
        {
            if (pendingDelete != null)
            {
                return PresetDialogMetrics.ConfirmBarHeight + PresetDialogMetrics.Gap;
            }
            if (loadMode)
            {
                return PresetDialogMetrics.ActionRowHeight + PresetDialogMetrics.Gap;
            }
            return PresetDialogMetrics.SaveRowHeight + PresetDialogMetrics.Gap
                + PresetDialogMetrics.ErrorRowHeight + PresetDialogMetrics.Gap
                + PresetDialogMetrics.ActionRowHeight + PresetDialogMetrics.Gap;
        }

        public override void DoWindowContents(Rect inRect)
        {
            if (closeAfterSave)
            {
                Close();
                return;
            }
            if (pendingDelete == null && UiPresetDialog.TryConsumeConfirm())
            {
                if (loadMode)
                {
                    LoadSelected();
                }
                else
                {
                    SaveAs(presetName);
                }
                return;
            }

            Text.Font = GameFont.Small;
            string title = loadMode
                ? AbysmalOrderedWorkText.T("AbysmalOrderedWork.Presets.LoadSchedule", "Load schedule preset")
                : AbysmalOrderedWorkText.T("AbysmalOrderedWork.Presets.SaveSchedule", "Save schedule preset");
            UiPresetDialog.DrawFrame(inRect, title, null, out Rect content);
            if (loadMode)
            {
                UiPresetDialog.HandleListKeys(presets.Count, ref selectedIndex);
            }

            float footerHeight = FooterHeight();
            Rect listRect = new Rect(content.x, content.y, content.width,
                Mathf.Max(0f, content.height - footerHeight));

            SchedulePreset? toLoad = null;
            string? toOverwrite = null;
            SchedulePreset? toDelete = null;
            if (presets.Count == 0)
            {
                UiPresetDialog.DrawEmptyState(listRect,
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Presets.Empty", "No saved presets."));
            }
            else
            {
                List<SchedulePreset> current = presets;
                UiScrollPane.Draw(listRect, ref scroll,
                    Mathf.Max(listRect.height, PresetDialogMetrics.ListContentHeight(current.Count)),
                    this, delegate(Rect view)
                    {
                        for (int i = 0; i < current.Count; i++)
                        {
                            SchedulePreset preset = current[i];
                            Rect row = new Rect(0f,
                                i * (PresetDialogMetrics.RowHeight + PresetDialogMetrics.RowGap),
                                view.width, PresetDialogMetrics.RowHeight);
                            string detail = string.IsNullOrWhiteSpace(preset.ModifiedUtc)
                                ? AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.Unknown", "unknown")
                                : preset.ModifiedUtc;
                            bool selected = loadMode
                                ? i == selectedIndex
                                : string.Equals(preset.Name, (presetName ?? "").Trim(),
                                    StringComparison.OrdinalIgnoreCase);
                            string hint = loadMode
                                ? AbysmalOrderedWorkText.T("AbysmalOrderedWork.Presets.LoadRowHint",
                                    "Click to select; double-click or Load to apply.")
                                : AbysmalOrderedWorkText.T("AbysmalOrderedWork.Presets.SaveRowHint",
                                    "Click to use this name; double-click or Overwrite to replace it.");
                            string tooltip = preset.Name + "\n" + detail + "\n" + hint;
                            PresetRowButton[] buttons = loadMode
                                ? new[]
                                {
                                    UiPresetDialog.RowButton(PresetRowAction.Load,
                                        AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.Load", "Load"), hint),
                                    UiPresetDialog.RowButton(PresetRowAction.Delete,
                                        AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.Delete", "Delete"))
                                }
                                : new[]
                                {
                                    UiPresetDialog.RowButton(PresetRowAction.Overwrite,
                                        AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.Overwrite", "Overwrite"), hint),
                                    UiPresetDialog.RowButton(PresetRowAction.Delete,
                                        AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.Delete", "Delete"))
                                };
                            PresetRowHit hit = UiPresetDialog.DrawPickerRow(row, i,
                                preset.Name, detail, selected, tooltip, buttons);
                            if (hit.Action == PresetRowAction.Load)
                            {
                                toLoad = preset;
                            }
                            else if (hit.Action == PresetRowAction.Overwrite)
                            {
                                toOverwrite = preset.Name;
                            }
                            else if (hit.Action == PresetRowAction.Delete)
                            {
                                toDelete = preset;
                            }
                            else if (hit.Kind == PresetRowHitKind.Select)
                            {
                                selectedIndex = i;
                                if (!loadMode)
                                {
                                    presetName = preset.Name;
                                }
                            }
                            else if (hit.Kind == PresetRowHitKind.Activate)
                            {
                                if (loadMode)
                                {
                                    toLoad = preset;
                                }
                                else
                                {
                                    toOverwrite = preset.Name;
                                }
                            }
                            if (toLoad != null || toOverwrite != null || toDelete != null)
                            {
                                break;
                            }
                        }
                    });
            }

            if (toLoad != null)
            {
                Load(toLoad);
                return;
            }
            if (toOverwrite != null)
            {
                SaveAs(toOverwrite);
                return;
            }
            if (toDelete != null)
            {
                pendingDelete = toDelete;
                selectedIndex = -1;
                return;
            }

            if (pendingDelete != null)
            {
                Rect confirmRect = new Rect(content.x,
                    content.yMax - PresetDialogMetrics.ConfirmBarHeight, content.width,
                    PresetDialogMetrics.ConfirmBarHeight);
                string message = string.Format(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Presets.DeleteConfirmName", "Delete '{0}'?"),
                    pendingDelete.Name);
                UiPresetDialog.DrawConfirmBar(confirmRect, message,
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.ConfirmDelete", "Confirm delete"),
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.Cancel", "Cancel"),
                    out bool confirmed, out bool cancelled);
                if (confirmed)
                {
                    SchedulePreset deleting = pendingDelete;
                    if (AbysmalOrderedWorkMod.SafeUiAction(
                        delegate { SchedulePresetStore.Delete(deleting.Id); }, "Delete schedule preset"))
                    {
                        pendingDelete = null;
                        selectedIndex = -1;
                        notice = "";
                        presets = SchedulePresetStore.LoadCached();
                    }
                }
                else if (cancelled)
                {
                    pendingDelete = null;
                }
                return;
            }

            if (loadMode)
            {
                DrawLoadFooter(content);
            }
            else
            {
                DrawSaveFooter(content);
            }
        }

        private void DrawSaveFooter(Rect content)
        {
            RefreshValidation();
            Rect actionRect = new Rect(content.x,
                content.yMax - PresetDialogMetrics.ActionRowHeight, content.width,
                PresetDialogMetrics.ActionRowHeight);
            float errorY = actionRect.y - PresetDialogMetrics.Gap
                - PresetDialogMetrics.ErrorRowHeight;
            Rect errorRect = new Rect(content.x, errorY, content.width,
                PresetDialogMetrics.ErrorRowHeight);
            float nameY = errorY - PresetDialogMetrics.Gap
                - PresetDialogMetrics.SaveRowHeight;
            Rect nameRect = new Rect(content.x, nameY, content.width,
                PresetDialogMetrics.SaveRowHeight);

            string previousName = presetName;
            UiPresetDialog.DrawNameField(nameRect, ref presetName,
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Schedule.NameLabel", "Name"),
                PresetDialogMetrics.LabelColumnWidth, null, invalid: !state.IsValid);
            if (!string.Equals(previousName, presetName, StringComparison.Ordinal))
            {
                error = "";
            }
            RefreshValidation();
            if (!state.IsValid)
            {
                error = UiNameField.ErrorMessage(state, null);
            }
            if (!string.IsNullOrEmpty(error))
            {
                Color previousColor = GUI.color;
                GUI.color = UiColors.WarningText;
                WorkPanel.DrawRowText(errorRect, error);
                TooltipHandler.TipRegion(errorRect, error);
                GUI.color = previousColor;
            }

            bool canExport = state.IsValid && capture != null;
            bool canUpdate = state.IsValid && capture != null;
            float[] widths = SaveActionWidths();
            int clicked = UiPresetDialog.DrawActionRow(actionRect, new[]
            {
                UiPresetDialog.Button(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.Save", "Save"),
                    null, state.IsValid, null, widths[0]),
                UiPresetDialog.Button(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Schedule.Export.Action", "Export"),
                    null, canExport, null, widths[1]),
                UiPresetDialog.Button(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Schedule.Export.SaveAndExport",
                        "Save & Export"),
                    null, canExport, null, widths[2]),
                UiPresetDialog.Button(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Schedule.Export.UpdateGlobal",
                        "Update global..."),
                    null, canUpdate, null, widths[3])
            });
            if (clicked == 0)
            {
                SaveOnly();
            }
            else if (clicked == 1)
            {
                ExportOnly();
            }
            else if (clicked == 2)
            {
                SaveAndExport();
            }
            else if (clicked == 3)
            {
                OpenUpdateGlobalFlow();
            }
        }

        private float[] SaveActionWidths()
        {
            float[]? cached = saveActionWidths;
            if (cached != null)
            {
                return cached;
            }
            cached = new[]
            {
                UiPresetDialog.MeasureActionButtonWidth(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.Save", "Save"),
                    PresetDialogMetrics.FooterButtonWidth, 160f),
                UiPresetDialog.MeasureActionButtonWidth(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Schedule.Export.Action", "Export"),
                    PresetDialogMetrics.FooterButtonWidth, 160f),
                UiPresetDialog.MeasureActionButtonWidth(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Schedule.Export.SaveAndExport",
                        "Save & Export"),
                    SaveAndExportWidth, 200f),
                UiPresetDialog.MeasureActionButtonWidth(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Schedule.Export.UpdateGlobal",
                        "Update global..."),
                    PresetDialogMetrics.FooterButtonWidth, 200f)
            };
            saveActionWidths = cached;
            return cached;
        }

        private void DrawLoadFooter(Rect content)
        {
            Rect actionRow = new Rect(content.x,
                content.yMax - PresetDialogMetrics.ActionRowHeight, content.width,
                PresetDialogMetrics.ActionRowHeight);
            bool hasTarget = selectedIndex >= 0 && selectedIndex < presets.Count;
            string targetHint = AbysmalOrderedWorkText.T(
                "AbysmalOrderedWork.Schedule.Import.TargetRequired",
                "Select a local schedule preset first to replace its content.");
            string importLabel = AbysmalOrderedWorkText.T(
                "AbysmalOrderedWork.Schedule.Import.Action", "Import");
            string replaceLabel = AbysmalOrderedWorkText.T(
                "AbysmalOrderedWork.Schedule.Import.ReplaceAction", "Import & Replace");
            float importWidth = PresetDialogMetrics.FooterButtonWidth;
            Rect replaceRect = new Rect(actionRow.xMax - ReplaceActionWidth, actionRow.y,
                ReplaceActionWidth, actionRow.height);
            Rect importRect = new Rect(replaceRect.x - PresetDialogMetrics.Gap - importWidth,
                actionRow.y, importWidth, actionRow.height);
            Rect messageRect = new Rect(actionRow.x, actionRow.y,
                Mathf.Max(0f, importRect.x - PresetDialogMetrics.Gap - actionRow.x),
                actionRow.height);
            if (!string.IsNullOrEmpty(notice))
            {
                UiPresetDialog.DrawMessage(messageRect, notice);
            }
            else if (!hasTarget)
            {
                UiPresetDialog.DrawMessage(messageRect, targetHint, true);
            }
            bool clickedImport = UiButtonBar.ButtonEllipsis(importRect, importLabel, true,
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Schedule.Import.ImportTip",
                    "Choose a global schedule preset and import it as a new local copy."));
            bool clickedReplace = UiButtonBar.ButtonEllipsis(replaceRect, replaceLabel,
                hasTarget,
                hasTarget
                    ? AbysmalOrderedWorkText.T("AbysmalOrderedWork.Schedule.Import.ReplaceTip",
                        "Choose a global schedule preset whose content will replace the selected local preset.")
                    : targetHint);
            if (clickedImport)
            {
                OpenImportFlow();
            }
            else if (clickedReplace)
            {
                OpenReplaceFlow();
            }
        }

        private void RefreshValidation()
        {
            if (stateInitialized
                && string.Equals(validationName, presetName, StringComparison.Ordinal))
            {
                return;
            }
            validationName = presetName;
            stateInitialized = true;
            state = SaveNameFieldRules.Evaluate(presetName, null, allowEmpty: false);
        }

        private void ShowInvalidNameAlert()
        {
            RefreshValidation();
            string message = UiNameField.ErrorMessage(state, null);
            error = message;
            UiNameField.ShowTemporaryNameError(message);
        }

        private void SaveOnly()
        {
            RefreshValidation();
            if (!state.IsValid)
            {
                ShowInvalidNameAlert();
                return;
            }
            if (SaveCurrent(state.NormalizedName) != null)
            {
                closeAfterSave = true;
            }
        }

        private void ExportOnly()
        {
            RefreshValidation();
            if (!state.IsValid)
            {
                ShowInvalidNameAlert();
                return;
            }
            SchedulePreset? snapshot = BuildExportSnapshot(state.NormalizedName);
            if (snapshot == null)
            {
                string message = AbysmalOrderedWorkText.T(
                    "AbysmalOrderedWork.Schedule.Transfer.Error.InvalidSource",
                    "No schedule preset was provided to export.");
                error = message;
                UiNameField.ShowTemporaryNameError(message);
                return;
            }
            ExportPreset(snapshot, state.NormalizedName, closeOnSuccess: true);
        }

        private void SaveAndExport()
        {
            RefreshValidation();
            if (!state.IsValid)
            {
                ShowInvalidNameAlert();
                return;
            }
            SchedulePreset? saved = SaveCurrent(state.NormalizedName);
            if (saved == null)
            {
                return;
            }
            SchedulePreset? snapshot = SchedulePresetStore.ToPreset(
                SchedulePresetStore.ToData(saved));
            if (snapshot == null)
            {
                return;
            }
            snapshot.Name = state.NormalizedName;
            snapshot.Normalize();
            Close();
            ExportPreset(snapshot, state.NormalizedName, closeOnSuccess: false);
        }

        private void OpenUpdateGlobalFlow()
        {
            RefreshValidation();
            if (!state.IsValid)
            {
                ShowInvalidNameAlert();
                return;
            }
            if (capture == null)
            {
                ShowUpdateFailure(SnapshotTransferCode.InvalidSource,
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Schedule.Transfer.Error.InvalidSource",
                        "No schedule preset was provided to export."));
                return;
            }
            Dialog_ScheduleGlobalPresetPicker picker = new Dialog_ScheduleGlobalPresetPicker(
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Schedule.Export.UpdateGlobalTitle",
                    "Update existing global schedule preset"),
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Schedule.Export.UpdateGlobalChoose", "Update"),
                delegate(SchedulePresetData target)
                {
                    if (target == null)
                    {
                        return;
                    }
                    Find.WindowStack.Add(new Dialog_ScheduleReplaceConfirm(
                        target.Name ?? "", delegate { UpdateGlobal(target); }));
                },
                strictLibrary: true);
            if (picker.Blocked)
            {
                return;
            }
            Find.WindowStack.Add(picker);
        }

        private void UpdateGlobal(SchedulePresetData target)
        {
            RefreshValidation();
            if (!state.IsValid)
            {
                ShowInvalidNameAlert();
                return;
            }
            if (target == null || string.IsNullOrWhiteSpace(target.Id))
            {
                ShowUpdateFailure(SnapshotTransferCode.GlobalNotFound,
                    "A global schedule preset id is required.");
                return;
            }
            SchedulePreset? snapshot = BuildExportSnapshot(state.NormalizedName);
            if (snapshot == null)
            {
                ShowUpdateFailure(SnapshotTransferCode.InvalidSource,
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Schedule.Transfer.Error.InvalidSource",
                        "No schedule preset was provided to export."));
                return;
            }
            ExportSchedulePresetResult result =
                ScheduleConfigSnapshotService.ExportPresetToGlobal(
                    snapshot, state.NormalizedName, replaceGlobalId: target.Id);
            if (!result.Success)
            {
                ShowUpdateFailure(result.ErrorCode, result.Message);
                return;
            }
            ScheduleTransferUi.NotifyGlobalLibraryChanged(null);
            string warning = ScheduleTransferUi.MissingDefWarning(result.Warnings);
            if (!string.IsNullOrEmpty(warning))
            {
                Messages.Message(warning, MessageTypeDefOf.TaskCompletion, false);
            }
            Messages.Message(string.Format(AbysmalOrderedWorkText.T(
                "AbysmalOrderedWork.Schedule.Export.UpdateGlobalSuccess",
                "Updated global schedule preset \"{0}\"."), result.GlobalName),
                MessageTypeDefOf.TaskCompletion, false);
            error = "";
            Close();
        }

        private void ShowUpdateFailure(string errorCode, string message)
        {
            error = ScheduleTransferUi.ErrorMessage(errorCode);
            ScheduleTransferUi.ShowFailure("update", errorCode, message);
        }

        private SchedulePreset? BuildExportSnapshot(string normalizedName)
        {
            if (capture == null)
            {
                return null;
            }
            SchedulePreset? source = capture();
            if (source == null)
            {
                return null;
            }
            SchedulePolicyResolver.SanitizePreset(source);
            SchedulePreset? snapshot = SchedulePresetStore.ToPreset(
                SchedulePresetStore.ToData(source));
            if (snapshot == null)
            {
                return null;
            }
            snapshot.Name = normalizedName;
            snapshot.Normalize();
            return snapshot;
        }

        private SchedulePreset? SaveCurrent(string name)
        {
            if (string.IsNullOrWhiteSpace(name) || capture == null)
            {
                return null;
            }
            SaveNameValidation validation = SaveNameRules.Validate(name);
            if (!validation.IsValid)
            {
                error = UiNameField.ErrorMessage(
                    SaveNameFieldRules.Evaluate(name, null, allowEmpty: false), null);
                UiNameField.ShowTemporaryNameError(error);
                return null;
            }
            SchedulePreset preset = capture();
            if (preset == null)
            {
                return null;
            }
            SchedulePolicyResolver.SanitizePreset(preset);
            preset.Name = validation.NormalizedName;
            if (SchedulePresetStore.Save(preset))
            {
                Messages.Message(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Presets.ScheduleSavedPrefix",
                        "Schedule preset saved: ")
                        + preset.Name, MessageTypeDefOf.TaskCompletion, false);
                presets = SchedulePresetStore.LoadCached();
                notice = "";
                return preset;
            }
            return null;
        }

        private void ExportPreset(SchedulePreset snapshot, string normalizedName,
            bool closeOnSuccess)
        {
            ExportSchedulePresetResult result =
                ScheduleConfigSnapshotService.ExportPresetToGlobal(snapshot,
                    normalizedName);
            HandleExportResult(result, snapshot, normalizedName, closeOnSuccess);
        }

        private void HandleExportResult(ExportSchedulePresetResult result,
            SchedulePreset snapshot, string normalizedName, bool closeOnSuccess)
        {
            if (result.Success)
            {
                ScheduleTransferUi.NotifyGlobalLibraryChanged(null);
                Messages.Message(string.Format(AbysmalOrderedWorkText.T(
                    "AbysmalOrderedWork.Schedule.Export.Success", "Exported \"{0}\"."),
                    result.GlobalName), MessageTypeDefOf.TaskCompletion, false);
                if (closeOnSuccess)
                {
                    Close();
                }
                return;
            }
            if (string.Equals(result.ErrorCode, SnapshotTransferCode.NameConflict,
                StringComparison.Ordinal))
            {
                string conflictName = string.IsNullOrWhiteSpace(result.ConflictName)
                    ? normalizedName
                    : result.ConflictName;
                string conflictId = result.ConflictId;
                Find.WindowStack.Add(new Dialog_ScheduleExportConflict(conflictName,
                    delegate
                    {
                        ExportSchedulePresetResult retried =
                            ScheduleConfigSnapshotService.ExportPresetToGlobal(
                                snapshot, normalizedName, replaceGlobalId: conflictId);
                        if (retried.Success)
                        {
                            ScheduleTransferUi.NotifyGlobalLibraryChanged(null);
                            Messages.Message(string.Format(AbysmalOrderedWorkText.T(
                                "AbysmalOrderedWork.Schedule.Export.Success",
                                "Exported \"{0}\"."),
                                retried.GlobalName), MessageTypeDefOf.TaskCompletion, false);
                            if (closeOnSuccess)
                            {
                                Close();
                            }
                        }
                        else
                        {
                            ScheduleTransferUi.ShowFailure("export", retried);
                            error = ScheduleTransferUi.ErrorMessage(retried);
                        }
                    }));
                return;
            }
            ScheduleTransferUi.ShowFailure("export", result);
            error = ScheduleTransferUi.ErrorMessage(result);
        }

        private void OpenImportFlow()
        {
            notice = "";
            Find.WindowStack.Add(new Dialog_ScheduleGlobalPresetPicker(
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Schedule.Import.SourceTitle",
                    "Global schedule presets"),
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Schedule.Import.Action", "Import"),
                delegate(SchedulePresetData source)
                {
                    OpenImportNameDialog(source);
                }));
        }

        private void OpenImportNameDialog(SchedulePresetData source)
        {
            Find.WindowStack.Add(new Dialog_ScheduleImportName(source.Name ?? "",
                delegate(string? requestedName)
                {
                    ImportPreset(source.Id ?? "", requestedName);
                }));
        }

        private void ImportPreset(string globalId, string? requestedName)
        {
            ImportSchedulePresetResult result =
                ScheduleConfigSnapshotService.ImportPresetFromGlobal(globalId,
                    requestedName);
            if (!result.Success)
            {
                notice = ScheduleTransferUi.ErrorMessage(result);
                ScheduleTransferUi.ShowFailure("import", result);
                return;
            }
            presets = SchedulePresetStore.LoadCached();
            selectedIndex = -1;
            notice = ScheduleTransferUi.MissingDefWarning(result.Warnings);
            if (!string.IsNullOrEmpty(notice))
            {
                Messages.Message(notice, MessageTypeDefOf.TaskCompletion, false);
            }
            Messages.Message(string.Format(AbysmalOrderedWorkText.T(
                "AbysmalOrderedWork.Schedule.Import.Success", "Imported \"{0}\"."),
                result.LocalPreset != null ? result.LocalPreset.Name : result.GlobalName),
                MessageTypeDefOf.TaskCompletion, false);
        }

        private void OpenReplaceFlow()
        {
            if (selectedIndex < 0 || selectedIndex >= presets.Count)
            {
                string hint = AbysmalOrderedWorkText.T(
                    "AbysmalOrderedWork.Schedule.Import.TargetRequired",
                    "Select a local schedule preset first to replace its content.");
                notice = hint;
                Messages.Message(hint, MessageTypeDefOf.RejectInput, false);
                return;
            }
            SchedulePreset target = presets[selectedIndex];
            Find.WindowStack.Add(new Dialog_ScheduleGlobalPresetPicker(
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Schedule.Import.ReplaceSourceTitle",
                    "Global schedule presets to replace content"),
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Schedule.Import.ReplaceChoose", "Replace"),
                delegate(SchedulePresetData source)
                {
                    Find.WindowStack.Add(new Dialog_ScheduleReplaceConfirm(
                        target.Name ?? "", source.Name ?? "",
                        delegate { ReplacePresetContent(target, source); }));
                }));
        }

        private void ReplacePresetContent(SchedulePreset target,
            SchedulePresetData source)
        {
            ReplaceSchedulePresetResult result =
                ScheduleConfigSnapshotService.ReplaceLocalPresetContent(target.Id,
                    source.Id, confirmReplace: true);
            if (!result.Success)
            {
                notice = ScheduleTransferUi.ErrorMessage(result);
                ScheduleTransferUi.ShowFailure("replace", result);
                return;
            }
            presets = SchedulePresetStore.LoadCached();
            selectedIndex = -1;
            notice = ScheduleTransferUi.MissingDefWarning(result.Warnings);
            if (!string.IsNullOrEmpty(notice))
            {
                Messages.Message(notice, MessageTypeDefOf.TaskCompletion, false);
            }
            Messages.Message(string.Format(AbysmalOrderedWorkText.T(
                "AbysmalOrderedWork.Schedule.Import.ReplaceSuccess",
                "Replaced the content of \"{0}\" from \"{1}\"."),
                result.TargetName, result.GlobalName), MessageTypeDefOf.TaskCompletion,
                false);
        }

        private void LoadSelected()
        {
            if (selectedIndex >= 0 && selectedIndex < presets.Count)
            {
                Load(presets[selectedIndex]);
            }
        }

        private void Load(SchedulePreset preset)
        {
            SchedulePolicyResolver.SanitizePreset(preset);
            onLoad?.Invoke(preset);
            Messages.Message(
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Presets.ScheduleLoadedPrefix",
                    "Schedule preset applied: ")
                    + preset.Name, MessageTypeDefOf.TaskCompletion, false);
            Close();
        }

        private void SaveAs(string name)
        {
            SaveNameValidation validation = SaveNameRules.Validate(name);
            if (!validation.IsValid)
            {
                error = UiNameField.ErrorMessage(
                    SaveNameFieldRules.Evaluate(name, null, allowEmpty: false), null);
                UiNameField.ShowTemporaryNameError(error);
                return;
            }
            if (SaveCurrent(validation.NormalizedName) != null)
            {
                closeAfterSave = true;
            }
        }
    }
}
