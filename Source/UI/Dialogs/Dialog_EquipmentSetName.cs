using System;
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
    /// Save / Export dialog for equipment sets. Save persists locally, Export
    /// writes the in-memory normalized set immediately to the fixed global
    /// library without touching the local store, and Save &amp; Export saves
    /// locally first and only then exports. Names use the shared validation
    /// widget (red border, disabled actions until valid/unique).
    /// </summary>
    public sealed class Dialog_EquipmentSetName : Window
    {
        private const float SaveAndExportWidth = 136f;

        private readonly string title;
        private readonly Func<string, EquipmentSet?> onSave;
        private readonly Func<string, bool> isUnique;
        private readonly Func<string, EquipmentSet>? exportSnapshot;
        private readonly bool libraryMode;
        private string name;
        private SaveNameFieldState state;
        private string validationName = "";
        private bool stateInitialized;
        private string error = "";
        private bool initialSizeComputed;
        private Vector2 computedInitialSize;
        private float[]? saveActionWidths;

        public Dialog_EquipmentSetName(string title, string initialName,
            Func<string, EquipmentSet?> onSave, Func<string, bool> isUnique,
            Func<string, EquipmentSet>? exportSnapshot = null,
            bool libraryMode = false)
        {
            this.title = title ?? "";
            this.onSave = onSave;
            this.isUnique = isUnique;
            this.exportSnapshot = exportSnapshot;
            this.libraryMode = libraryMode;
            name = initialName ?? "";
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
                    string errorText = AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.Equipment.Editor.NameExists",
                        "That name already exists.");
                    float actionRowWidth = libraryMode
                        ? PresetDialogMetrics.ActionRowWidth(new[]
                        {
                            PresetDialogMetrics.FooterButtonWidth,
                            PresetDialogMetrics.FooterButtonWidth
                        }, PresetDialogMetrics.Gap)
                        : PresetDialogMetrics.ActionRowWidth(SaveActionWidths(),
                            PresetDialogMetrics.Gap);
                    float maxText = Math.Max(
                        UiPresetDialog.MeasureTextWidth(title, GameFont.Medium),
                        UiPresetDialog.MeasureTextWidth(errorText));
                    maxText = Math.Max(maxText, actionRowWidth);
                    float contentHeight = PresetDialogMetrics.SaveRowHeight
                        + PresetDialogMetrics.Gap + PresetDialogMetrics.ErrorRowHeight
                        + PresetDialogMetrics.Gap + PresetDialogMetrics.ActionRowHeight;
                    PresetDialogSize size = PresetDialogMetrics.PromptWindowSize(
                        maxText, contentHeight, StandardMargin, Verse.UI.screenWidth,
                        maxWidth: PresetDialogMetrics.MaxWindowWidth,
                        screenHeight: Verse.UI.screenHeight);
                    computedInitialSize = new Vector2(size.Width, size.Height);
                }
                return computedInitialSize;
            }
        }

        public override void DoWindowContents(Rect inRect)
        {
            if (UiPresetDialog.TryConsumeConfirm())
            {
                SaveOnly();
                return;
            }

            RefreshValidation();
            Text.Font = GameFont.Small;
            UiPresetDialog.DrawFrame(inRect, title, null, out Rect content);

            Rect fieldRow = new Rect(content.x, content.y, content.width,
                PresetDialogMetrics.SaveRowHeight);
            string previousName = name;
            UiPresetDialog.DrawNameField(fieldRow, ref name,
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Editor.NameLabel", "Name"),
                PresetDialogMetrics.LabelColumnWidth, null, invalid: !state.IsValid);
            if (!string.Equals(previousName, name, StringComparison.Ordinal))
            {
                error = "";
            }
            RefreshValidation();
            if (!state.IsValid)
            {
                error = UiNameField.ErrorMessage(state,
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Editor.NameExists",
                        "That name already exists."));
            }

            Rect errorRow = new Rect(content.x,
                fieldRow.yMax + PresetDialogMetrics.Gap, content.width,
                PresetDialogMetrics.ErrorRowHeight);
            if (!string.IsNullOrEmpty(error))
            {
                Color previousColor = GUI.color;
                GUI.color = UiColors.WarningText;
                WorkPanel.DrawRowText(errorRow, error);
                TooltipHandler.TipRegion(errorRow, error);
                GUI.color = previousColor;
            }

            bool canExport = state.IsValid && exportSnapshot != null;
            bool canUpdate = state.IsValid && exportSnapshot != null;
            Rect buttons = new Rect(content.x,
                content.yMax - PresetDialogMetrics.ActionRowHeight, content.width,
                PresetDialogMetrics.ActionRowHeight);
            if (libraryMode)
            {
                int libraryClicked = UiPresetDialog.DrawActionRow(buttons, new[]
                {
                    UiPresetDialog.Button(
                        AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.Cancel", "Cancel"),
                        null, true, null, PresetDialogMetrics.FooterButtonWidth),
                    UiPresetDialog.Button(
                        AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.Save", "Save"),
                        null, state.IsValid, null, PresetDialogMetrics.FooterButtonWidth)
                });
                if (libraryClicked == 0)
                {
                    Close();
                }
                else if (libraryClicked == 1)
                {
                    SaveOnly();
                }
                return;
            }
            float[] widths = SaveActionWidths();
            int clicked = UiPresetDialog.DrawActionRow(buttons, new[]
            {
                UiPresetDialog.Button(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.Cancel", "Cancel"),
                    null, true, null, widths[0]),
                UiPresetDialog.Button(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.Save", "Save"),
                    null, state.IsValid, null, widths[1]),
                UiPresetDialog.Button(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Export.Action", "Export"),
                    null, canExport, null, widths[2]),
                UiPresetDialog.Button(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Export.SaveAndExport",
                        "Save & Export"),
                    null, canExport, null, widths[3]),
                UiPresetDialog.Button(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Export.UpdateGlobal",
                        "Update global..."),
                    null, canUpdate, null, widths[4])
            });
            if (clicked == 0)
            {
                Close();
            }
            else if (clicked == 1)
            {
                SaveOnly();
            }
            else if (clicked == 2)
            {
                ExportOnly();
            }
            else if (clicked == 3)
            {
                SaveAndExport();
            }
            else if (clicked == 4)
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
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.Cancel", "Cancel"),
                    PresetDialogMetrics.FooterButtonWidth, 160f),
                UiPresetDialog.MeasureActionButtonWidth(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.Save", "Save"),
                    PresetDialogMetrics.FooterButtonWidth, 160f),
                UiPresetDialog.MeasureActionButtonWidth(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Export.Action", "Export"),
                    PresetDialogMetrics.FooterButtonWidth, 160f),
                UiPresetDialog.MeasureActionButtonWidth(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Export.SaveAndExport",
                        "Save & Export"),
                    SaveAndExportWidth, 200f),
                UiPresetDialog.MeasureActionButtonWidth(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Export.UpdateGlobal",
                        "Update global..."),
                    PresetDialogMetrics.FooterButtonWidth, 200f)
            };
            saveActionWidths = cached;
            return cached;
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
            state = SaveNameFieldRules.Evaluate(name, isUnique, allowEmpty: false);
        }

        private void ShowInvalidNameAlert()
        {
            RefreshValidation();
            string message = UiNameField.ErrorMessage(state,
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Editor.NameExists",
                    "That name already exists."));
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
            onSave?.Invoke(state.NormalizedName);
            Close();
        }

        private void ExportOnly()
        {
            RefreshValidation();
            if (!state.IsValid)
            {
                ShowInvalidNameAlert();
                return;
            }
            EquipmentSet? snapshot = BuildExportSnapshot(state.NormalizedName);
            if (snapshot == null)
            {
                string message = AbysmalOrderedWorkText.T(
                    "AbysmalOrderedWork.Equipment.Transfer.Error.InvalidSource",
                    "No equipment set was provided to export.");
                error = message;
                UiNameField.ShowTemporaryNameError(message);
                return;
            }
            ExportSnapshot(snapshot, state.NormalizedName, closeOnSuccess: true);
        }

        private void SaveAndExport()
        {
            RefreshValidation();
            if (!state.IsValid)
            {
                ShowInvalidNameAlert();
                return;
            }
            EquipmentSet? saved = onSave != null ? onSave(state.NormalizedName) : null;
            if (saved == null)
            {
                Close();
                return;
            }
            EquipmentSet snapshot = saved.Clone();
            snapshot.Name = state.NormalizedName;
            snapshot.Normalize();
            Close();
            ExportSnapshot(snapshot, state.NormalizedName, closeOnSuccess: false);
        }

        private void OpenUpdateGlobalFlow()
        {
            RefreshValidation();
            if (!state.IsValid)
            {
                ShowInvalidNameAlert();
                return;
            }
            if (exportSnapshot == null)
            {
                ShowUpdateFailure(SnapshotTransferCode.InvalidSource,
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Transfer.Error.InvalidSource",
                        "No equipment set was provided to export."));
                return;
            }
            Dialog_EquipmentGlobalTagPicker picker = new Dialog_EquipmentGlobalTagPicker(
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Export.UpdateGlobalTitle",
                    "Update existing global tag"),
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Export.UpdateGlobalChoose", "Update"),
                delegate(EquipmentSet target)
                {
                    if (target == null)
                    {
                        return;
                    }
                    Find.WindowStack.Add(new Dialog_EquipmentSetReplaceConfirm(
                        target.Name ?? "", delegate { UpdateGlobal(target); }));
                },
                strictLibrary: true);
            if (picker.Blocked)
            {
                return;
            }
            Find.WindowStack.Add(picker);
        }

        private void UpdateGlobal(EquipmentSet target)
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
                    "A global equipment set id is required.");
                return;
            }
            EquipmentSet? snapshot = BuildExportSnapshot(state.NormalizedName);
            if (snapshot == null)
            {
                ShowUpdateFailure(SnapshotTransferCode.InvalidSource,
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Transfer.Error.InvalidSource",
                        "No equipment set was provided to export."));
                return;
            }
            ExportEquipmentSetResult result = EquipmentConfigSnapshotService.ExportTagToGlobal(
                snapshot, state.NormalizedName, replaceGlobalId: target.Id);
            if (!result.Success)
            {
                ShowUpdateFailure(result.ErrorCode, result.Message);
                return;
            }
            EquipmentTransferUi.NotifyGlobalLibraryChanged(null);
            string warning = EquipmentTransferUi.MissingDefWarning(result.Warnings);
            if (!string.IsNullOrEmpty(warning))
            {
                Messages.Message(warning, MessageTypeDefOf.TaskCompletion, false);
            }
            Messages.Message(string.Format(AbysmalOrderedWorkText.T(
                "AbysmalOrderedWork.Equipment.Export.UpdateGlobalSuccess",
                "Updated global tag \"{0}\"."), result.GlobalName),
                MessageTypeDefOf.TaskCompletion, false);
            error = "";
            Close();
        }

        private void ShowUpdateFailure(string errorCode, string message)
        {
            error = EquipmentTransferUi.ErrorMessage(errorCode);
            EquipmentTransferUi.ShowFailure("update", errorCode, message);
        }

        private EquipmentSet? BuildExportSnapshot(string normalizedName)
        {
            if (exportSnapshot == null)
            {
                return null;
            }
            EquipmentSet? source = exportSnapshot(normalizedName);
            if (source == null)
            {
                return null;
            }
            EquipmentSet snapshot = source.Clone();
            snapshot.Name = normalizedName;
            snapshot.Normalize();
            return snapshot;
        }

        private void ExportSnapshot(EquipmentSet snapshot, string normalizedName,
            bool closeOnSuccess)
        {
            ExportEquipmentSetResult result = EquipmentConfigSnapshotService.ExportTagToGlobal(
                snapshot, normalizedName);
            HandleExportResult(result, snapshot, normalizedName, closeOnSuccess);
        }

        private void HandleExportResult(ExportEquipmentSetResult result, EquipmentSet snapshot,
            string normalizedName, bool closeOnSuccess)
        {
            if (result.Success)
            {
                EquipmentTransferUi.NotifyGlobalLibraryChanged(null);
                Messages.Message(string.Format(AbysmalOrderedWorkText.T(
                    "AbysmalOrderedWork.Equipment.Export.Success", "Exported \"{0}\"."),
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
                Find.WindowStack.Add(new Dialog_EquipmentSetExportConflict(conflictName,
                    delegate
                    {
                        ExportEquipmentSetResult retried =
                            EquipmentConfigSnapshotService.ExportTagToGlobal(
                                snapshot, normalizedName, replaceGlobalId: conflictId);
                        if (retried.Success)
                        {
                            EquipmentTransferUi.NotifyGlobalLibraryChanged(null);
                            Messages.Message(string.Format(AbysmalOrderedWorkText.T(
                                "AbysmalOrderedWork.Equipment.Export.Success",
                                "Exported \"{0}\"."),
                                retried.GlobalName), MessageTypeDefOf.TaskCompletion, false);
                            if (closeOnSuccess)
                            {
                                Close();
                            }
                        }
                        else
                        {
                            EquipmentTransferUi.ShowFailure("export", retried);
                            error = EquipmentTransferUi.ErrorMessage(retried);
                        }
                    }));
                return;
            }
            EquipmentTransferUi.ShowFailure("export", result);
            error = EquipmentTransferUi.ErrorMessage(result);
        }
    }
}
