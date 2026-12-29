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
    /// Named 24-hour focus preset list. Focus presets are independent from
    /// schedule presets and contain only ordered WorkType defNames. T9 adds
    /// Save / Export / Save &amp; Export over the fixed global focus library plus
    /// Load Import / Import &amp; Replace.
    /// </summary>
    public sealed class Dialog_FocusPreset : Window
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
        private readonly Func<WorkFocusPreset>? capture;
        private readonly Func<WorkFocusPreset, bool>? onLoad;
        private List<WorkFocusPreset> presets;
        private string presetName = "";
        private WorkFocusPreset? pendingDelete;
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

        public Dialog_FocusPreset(bool loadMode, Func<WorkFocusPreset>? capture,
            Func<WorkFocusPreset, bool>? onLoad, string? initialName = null)
        {
            this.loadMode = loadMode;
            this.capture = capture;
            this.onLoad = onLoad;
            presetName = initialName ?? "";
            presets = WorkFocusPresetStore.LoadCached();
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
                ? AbysmalOrderedWorkText.T("AbysmalOrderedWork.ScheduleFocus.LoadPreset", "Load focus preset")
                : AbysmalOrderedWorkText.T("AbysmalOrderedWork.ScheduleFocus.SavePreset", "Save focus preset");
            UiPresetDialog.DrawFrame(inRect, title, null, out Rect content);
            if (loadMode)
            {
                UiPresetDialog.HandleListKeys(presets.Count, ref selectedIndex);
            }

            float footerHeight = FooterHeight();
            Rect listRect = new Rect(content.x, content.y, content.width,
                Mathf.Max(0f, content.height - footerHeight));

            WorkFocusPreset? toLoad = null;
            string? toOverwrite = null;
            WorkFocusPreset? toDelete = null;
            if (presets.Count == 0)
            {
                UiPresetDialog.DrawEmptyState(listRect,
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Presets.Empty", "No saved presets."));
            }
            else
            {
                List<WorkFocusPreset> current = presets;
                UiScrollPane.Draw(listRect, ref scroll,
                    Mathf.Max(listRect.height, PresetDialogMetrics.ListContentHeight(current.Count)),
                    this, delegate(Rect view)
                    {
                        for (int i = 0; i < current.Count; i++)
                        {
                            WorkFocusPreset preset = current[i];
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
                    WorkFocusPreset deleting = pendingDelete;
                    if (AbysmalOrderedWorkMod.SafeUiAction(
                        delegate { WorkFocusPresetStore.Delete(deleting.Id); }, "Delete focus preset"))
                    {
                        pendingDelete = null;
                        selectedIndex = -1;
                        notice = "";
                        presets = WorkFocusPresetStore.LoadCached();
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
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Focus.NameLabel", "Name"),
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
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Focus.Export.Action", "Export"),
                    null, canExport, null, widths[1]),
                UiPresetDialog.Button(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Focus.Export.SaveAndExport",
                        "Save & Export"),
                    null, canExport, null, widths[2]),
                UiPresetDialog.Button(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Focus.Export.UpdateGlobal",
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
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Focus.Export.Action", "Export"),
                    PresetDialogMetrics.FooterButtonWidth, 160f),
                UiPresetDialog.MeasureActionButtonWidth(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Focus.Export.SaveAndExport",
                        "Save & Export"),
                    SaveAndExportWidth, 200f),
                UiPresetDialog.MeasureActionButtonWidth(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Focus.Export.UpdateGlobal",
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
                "AbysmalOrderedWork.Focus.Import.TargetRequired",
                "Select a local focus preset first to replace its content.");
            string importLabel = AbysmalOrderedWorkText.T(
                "AbysmalOrderedWork.Focus.Import.Action", "Import");
            string replaceLabel = AbysmalOrderedWorkText.T(
                "AbysmalOrderedWork.Focus.Import.ReplaceAction", "Import & Replace");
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
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Focus.Import.ImportTip",
                    "Choose a global focus preset and import it as a new local copy."));
            bool clickedReplace = UiButtonBar.ButtonEllipsis(replaceRect, replaceLabel,
                hasTarget,
                hasTarget
                    ? AbysmalOrderedWorkText.T("AbysmalOrderedWork.Focus.Import.ReplaceTip",
                        "Choose a global focus preset whose content will replace the selected local preset.")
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
            WorkFocusPreset? snapshot = BuildExportSnapshot(state.NormalizedName);
            if (snapshot == null)
            {
                string message = AbysmalOrderedWorkText.T(
                    "AbysmalOrderedWork.Focus.Transfer.Error.InvalidSource",
                    "No focus preset was provided to export.");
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
            WorkFocusPreset? saved = SaveCurrent(state.NormalizedName);
            if (saved == null)
            {
                return;
            }
            WorkFocusPreset? snapshot = WorkFocusPresetStore.ToPreset(
                WorkFocusPresetStore.ToData(saved));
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
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Focus.Transfer.Error.InvalidSource",
                        "No focus preset was provided to export."));
                return;
            }
            Dialog_FocusGlobalPresetPicker picker = new Dialog_FocusGlobalPresetPicker(
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Focus.Export.UpdateGlobalTitle",
                    "Update existing global focus preset"),
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Focus.Export.UpdateGlobalChoose", "Update"),
                delegate(FocusPresetData target)
                {
                    if (target == null)
                    {
                        return;
                    }
                    Find.WindowStack.Add(new Dialog_FocusReplaceConfirm(
                        target.Name ?? "", delegate { UpdateGlobal(target); }));
                },
                strictLibrary: true);
            if (picker.Blocked)
            {
                return;
            }
            Find.WindowStack.Add(picker);
        }

        private void UpdateGlobal(FocusPresetData target)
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
                    "A global focus preset id is required.");
                return;
            }
            WorkFocusPreset? snapshot = BuildExportSnapshot(state.NormalizedName);
            if (snapshot == null)
            {
                ShowUpdateFailure(SnapshotTransferCode.InvalidSource,
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Focus.Transfer.Error.InvalidSource",
                        "No focus preset was provided to export."));
                return;
            }
            ExportFocusPresetResult result =
                FocusConfigSnapshotService.ExportPresetToGlobal(
                    snapshot, state.NormalizedName, replaceGlobalId: target.Id);
            if (!result.Success)
            {
                ShowUpdateFailure(result.ErrorCode, result.Message);
                return;
            }
            LoadedModManager.GetMod<AbysmalOrderedWorkMod>()?.InvalidateAutoImportUiCaches();
            string warning = FocusTransferUi.MissingDefWarning(result.Warnings);
            if (!string.IsNullOrEmpty(warning))
            {
                Messages.Message(warning, MessageTypeDefOf.TaskCompletion, false);
            }
            Messages.Message(string.Format(AbysmalOrderedWorkText.T(
                "AbysmalOrderedWork.Focus.Export.UpdateGlobalSuccess",
                "Updated global focus preset \"{0}\"."), result.GlobalName),
                MessageTypeDefOf.TaskCompletion, false);
            error = "";
            Close();
        }

        private void ShowUpdateFailure(string errorCode, string message)
        {
            error = FocusTransferUi.ErrorMessage(errorCode);
            FocusTransferUi.ShowFailure("update", errorCode, message);
        }

        private WorkFocusPreset? BuildExportSnapshot(string normalizedName)
        {
            if (capture == null)
            {
                return null;
            }
            WorkFocusPreset? source = capture();
            if (source == null)
            {
                return null;
            }
            WorkFocusPreset? snapshot = WorkFocusPresetStore.ToPreset(
                WorkFocusPresetStore.ToData(source));
            if (snapshot == null)
            {
                return null;
            }
            snapshot.Name = normalizedName;
            snapshot.Normalize();
            return snapshot;
        }

        private WorkFocusPreset? SaveCurrent(string name)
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
            WorkFocusPreset? preset = capture();
            if (preset == null)
            {
                return null;
            }
            WorkFocusPreset? existing = presets
                .FirstOrDefault(value => value != null
                    && string.Equals(value.Name, validation.NormalizedName,
                        StringComparison.OrdinalIgnoreCase));
            preset.Id = existing != null ? existing.Id : Guid.NewGuid().ToString("N");
            preset.Name = validation.NormalizedName;
            preset.Normalize();
            if (WorkFocusPresetStore.Save(preset))
            {
                Messages.Message(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.ScheduleFocus.PresetSaved",
                        "Focus preset saved: ") + preset.Name,
                    MessageTypeDefOf.TaskCompletion, false);
                presets = WorkFocusPresetStore.LoadCached();
                notice = "";
                return preset;
            }
            return null;
        }

        private void ExportPreset(WorkFocusPreset snapshot, string normalizedName,
            bool closeOnSuccess)
        {
            ExportFocusPresetResult result =
                FocusConfigSnapshotService.ExportPresetToGlobal(snapshot,
                    normalizedName);
            HandleExportResult(result, snapshot, normalizedName, closeOnSuccess);
        }

        private void HandleExportResult(ExportFocusPresetResult result,
            WorkFocusPreset snapshot, string normalizedName, bool closeOnSuccess)
        {
            if (result.Success)
            {
                LoadedModManager.GetMod<AbysmalOrderedWorkMod>()?.InvalidateAutoImportUiCaches();
                Messages.Message(string.Format(AbysmalOrderedWorkText.T(
                    "AbysmalOrderedWork.Focus.Export.Success", "Exported \"{0}\"."),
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
                Find.WindowStack.Add(new Dialog_FocusExportConflict(conflictName,
                    delegate
                    {
                        ExportFocusPresetResult retried =
                            FocusConfigSnapshotService.ExportPresetToGlobal(
                                snapshot, normalizedName, replaceGlobalId: conflictId);
                        if (retried.Success)
                        {
                            LoadedModManager.GetMod<AbysmalOrderedWorkMod>()?.InvalidateAutoImportUiCaches();
                            Messages.Message(string.Format(AbysmalOrderedWorkText.T(
                                "AbysmalOrderedWork.Focus.Export.Success",
                                "Exported \"{0}\"."),
                                retried.GlobalName), MessageTypeDefOf.TaskCompletion, false);
                            if (closeOnSuccess)
                            {
                                Close();
                            }
                        }
                        else
                        {
                            FocusTransferUi.ShowFailure("export", retried);
                            error = FocusTransferUi.ErrorMessage(retried);
                        }
                    }));
                return;
            }
            FocusTransferUi.ShowFailure("export", result);
            error = FocusTransferUi.ErrorMessage(result);
        }

        private void OpenImportFlow()
        {
            notice = "";
            Find.WindowStack.Add(new Dialog_FocusGlobalPresetPicker(
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Focus.Import.SourceTitle",
                    "Global focus presets"),
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Focus.Import.Action", "Import"),
                delegate(FocusPresetData source)
                {
                    OpenImportNameDialog(source);
                }));
        }

        private void OpenImportNameDialog(FocusPresetData source)
        {
            Find.WindowStack.Add(new Dialog_FocusImportName(source.Name ?? "",
                delegate(string? requestedName)
                {
                    ImportPreset(source.Id ?? "", requestedName);
                }));
        }

        private void ImportPreset(string globalId, string? requestedName)
        {
            ImportFocusPresetResult result =
                FocusConfigSnapshotService.ImportPresetFromGlobal(globalId,
                    requestedName);
            if (!result.Success)
            {
                notice = FocusTransferUi.ErrorMessage(result);
                FocusTransferUi.ShowFailure("import", result);
                return;
            }
            presets = WorkFocusPresetStore.LoadCached();
            selectedIndex = -1;
            notice = FocusTransferUi.MissingDefWarning(result.Warnings);
            if (!string.IsNullOrEmpty(notice))
            {
                Messages.Message(notice, MessageTypeDefOf.TaskCompletion, false);
            }
            Messages.Message(string.Format(AbysmalOrderedWorkText.T(
                "AbysmalOrderedWork.Focus.Import.Success", "Imported \"{0}\"."),
                result.LocalPreset != null ? result.LocalPreset.Name : result.GlobalName),
                MessageTypeDefOf.TaskCompletion, false);
        }

        private void OpenReplaceFlow()
        {
            if (selectedIndex < 0 || selectedIndex >= presets.Count)
            {
                string hint = AbysmalOrderedWorkText.T(
                    "AbysmalOrderedWork.Focus.Import.TargetRequired",
                    "Select a local focus preset first to replace its content.");
                notice = hint;
                Messages.Message(hint, MessageTypeDefOf.RejectInput, false);
                return;
            }
            WorkFocusPreset target = presets[selectedIndex];
            Find.WindowStack.Add(new Dialog_FocusGlobalPresetPicker(
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Focus.Import.ReplaceSourceTitle",
                    "Global focus presets to replace content"),
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Focus.Import.ReplaceChoose", "Replace"),
                delegate(FocusPresetData source)
                {
                    Find.WindowStack.Add(new Dialog_FocusReplaceConfirm(
                        target.Name ?? "", source.Name ?? "",
                        delegate { ReplacePresetContent(target, source); }));
                }));
        }

        private void ReplacePresetContent(WorkFocusPreset target,
            FocusPresetData source)
        {
            ReplaceFocusPresetResult result =
                FocusConfigSnapshotService.ReplaceLocalPresetContent(target.Id,
                    source.Id, confirmReplace: true);
            if (!result.Success)
            {
                notice = FocusTransferUi.ErrorMessage(result);
                FocusTransferUi.ShowFailure("replace", result);
                return;
            }
            presets = WorkFocusPresetStore.LoadCached();
            selectedIndex = -1;
            notice = FocusTransferUi.MissingDefWarning(result.Warnings);
            if (!string.IsNullOrEmpty(notice))
            {
                Messages.Message(notice, MessageTypeDefOf.TaskCompletion, false);
            }
            Messages.Message(string.Format(AbysmalOrderedWorkText.T(
                "AbysmalOrderedWork.Focus.Import.ReplaceSuccess",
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

        private void Load(WorkFocusPreset preset)
        {
            onLoad?.Invoke(preset);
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
