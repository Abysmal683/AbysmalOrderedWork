using System;
using System.Collections.Generic;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Localization;
using AbysmalOrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;
using Abysmal.Framework.Core;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI
{
    /// <summary>
    /// Modal export dialog for named global config snapshots: prefilled with
    /// the shared default name, validates through the shared name widget and
    /// asks for a blocking target-naming overwrite confirmation when the chosen
    /// file already exists. No footer Cancel button; the primary Export action
    /// or Esc/X close it.
    /// </summary>
    internal sealed class Dialog_GlobalConfigExport : Window
    {
        private readonly string title;
        private readonly string folderPath;
        private readonly List<GlobalConfigSnapshotEntry> existing;
        private readonly Func<string, bool> snapshotExists;
        private readonly Func<string, bool, GlobalConfigExportResult> onExport;
        private string name = GlobalConfigNameRules.DefaultName;
        private SaveNameFieldState state;
        private string validationName = "";
        private bool stateInitialized;
        private string error = "";
        private Vector2 existingScroll;
        private bool sizeComputed;
        private Vector2 computedSize;

        public Dialog_GlobalConfigExport(string title, string folderPath,
            IReadOnlyList<GlobalConfigSnapshotEntry>? existing,
            Func<string, bool> snapshotExists,
            Func<string, bool, GlobalConfigExportResult> onExport)
        {
            this.title = title ?? "";
            this.folderPath = folderPath ?? "";
            this.existing = existing == null
                ? new List<GlobalConfigSnapshotEntry>()
                : new List<GlobalConfigSnapshotEntry>(existing);
            this.snapshotExists = snapshotExists;
            this.onExport = onExport;
            name = GlobalConfigNameRules.DefaultName;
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
                if (!sizeComputed)
                {
                    sizeComputed = true;
                    float maxText = Math.Max(
                        UiPresetDialog.MeasureTextWidth(title, GameFont.Medium),
                        UiPresetDialog.MeasureTextWidth(AbysmalOrderedWorkText.T(
                            "AbysmalOrderedWork.Config.GlobalConfig.ExportDialog.ExistsHint",
                            "A snapshot named \"{0}\" already exists. Exporting will ask to confirm overwrite.")));
                    for (int index = 0; index < existing.Count; index++)
                    {
                        GlobalConfigSnapshotEntry entry = existing[index];
                        maxText = Math.Max(maxText, UiPresetDialog.MeasureTextWidth(
                            LibraryRowRules.RowText(entry.Name, entry.ExportedUtc,
                                GlobalConfigUi.NoDate())));
                    }
                    int visibleRows = existing.Count > 5 ? 5 : existing.Count;
                    float listHeight = existing.Count == 0
                        ? PresetDialogMetrics.EmptyStateHeight
                        : PresetDialogMetrics.ListBodyHeight(visibleRows, 5);
                    float contentHeight = PresetDialogMetrics.SaveRowHeight
                        + PresetDialogMetrics.Gap + PresetDialogMetrics.ErrorRowHeight
                        + PresetDialogMetrics.Gap + PresetDialogMetrics.ErrorRowHeight
                        + PresetDialogMetrics.Gap + PresetDialogMetrics.ErrorRowHeight
                        + PresetDialogMetrics.Gap + listHeight
                        + PresetDialogMetrics.Gap + PresetDialogMetrics.ActionRowHeight;
                    PresetDialogSize size = PresetDialogMetrics.PromptWindowSize(
                        maxText, contentHeight, StandardMargin, Verse.UI.screenWidth,
                        maxWidth: PresetDialogMetrics.MaxWindowWidth,
                        screenHeight: Verse.UI.screenHeight);
                    computedSize = new Vector2(size.Width, size.Height);
                }
                return computedSize;
            }
        }

        public override void DoWindowContents(Rect inRect)
        {
            if (UiPresetDialog.TryConsumeConfirm())
            {
                Submit();
                return;
            }

            RefreshValidation();
            Text.Font = GameFont.Small;
            UiPresetDialog.DrawFrame(inRect, title, folderPath, out Rect content);

            Rect fieldRow = new Rect(content.x, content.y, content.width,
                PresetDialogMetrics.SaveRowHeight);
            string previousName = name;
            string nameHint = AbysmalOrderedWorkText.T(
                "AbysmalOrderedWork.Config.GlobalConfig.ExportDialog.NameHint",
                "The snapshot file is the validated config name plus .owconfig.json in the fixed folder.");
            UiPresetDialog.DrawNameField(fieldRow, ref name,
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Config.GlobalConfig.ExportDialog.NameLabel",
                    "Config name"),
                PresetDialogMetrics.LabelColumnWidth, nameHint,
                invalid: !state.IsValid);
            if (!string.Equals(previousName, name, StringComparison.Ordinal))
            {
                error = "";
            }
            RefreshValidation();
            if (!state.IsValid)
            {
                error = UiNameField.ErrorMessage(state, null);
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

            Rect hintRow = new Rect(content.x,
                errorRow.yMax + PresetDialogMetrics.Gap, content.width,
                PresetDialogMetrics.ErrorRowHeight);
            string hint = "";
            if (state.IsValid)
            {
                if (snapshotExists != null && snapshotExists(state.NormalizedName))
                {
                    hint = string.Format(AbysmalOrderedWorkText.T(
                            "AbysmalOrderedWork.Config.GlobalConfig.ExportDialog.ExistsHint",
                            "A snapshot named \"{0}\" already exists. Exporting will ask to confirm overwrite."),
                        state.NormalizedName);
                }
                else
                {
                    string target = GlobalConfigNameRules.TryGetPath(folderPath,
                        state.NormalizedName, out _, out string path)
                        ? path
                        : state.NormalizedName;
                    hint = string.Format(AbysmalOrderedWorkText.T(
                            "AbysmalOrderedWork.Config.GlobalConfig.ExportDialog.NewHint",
                            "Will write {0}."),
                        target);
                }
            }
            UiPresetDialog.DrawMessage(hintRow, hint, dim: true);

            Rect existingLabel = new Rect(content.x,
                hintRow.yMax + PresetDialogMetrics.Gap, content.width,
                PresetDialogMetrics.ErrorRowHeight);
            UiPresetDialog.DrawMessage(existingLabel, string.Format(AbysmalOrderedWorkText.T(
                    "AbysmalOrderedWork.Config.GlobalConfig.ExportDialog.Existing",
                    "Existing snapshots in {0} (*.owconfig.json)"),
                folderPath), dim: true);

            Rect listRect = new Rect(content.x,
                existingLabel.yMax + PresetDialogMetrics.Gap, content.width,
                Mathf.Max(0f, content.yMax - PresetDialogMetrics.ActionRowHeight
                    - PresetDialogMetrics.Gap - existingLabel.yMax
                    - PresetDialogMetrics.Gap));
            DrawExistingSnapshots(listRect);

            bool canExport = state.IsValid;
            Rect buttons = new Rect(content.x,
                content.yMax - PresetDialogMetrics.ActionRowHeight, content.width,
                PresetDialogMetrics.ActionRowHeight);
            int clicked = UiPresetDialog.DrawActionRow(buttons, new[]
            {
                UiPresetDialog.Button(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Config.GlobalConfig.ExportDialog.Action",
                        "Export"),
                    null, canExport, null, PresetDialogMetrics.PrimaryButtonWidth)
            });
            if (clicked == 0)
            {
                Submit();
            }
        }

        private void DrawExistingSnapshots(Rect rect)
        {
            if (existing.Count == 0)
            {
                UiPresetDialog.DrawEmptyState(rect, string.Format(AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.Config.GlobalConfig.ExportDialog.NoneExisting",
                        "No snapshots found in {0} yet."),
                    folderPath));
                return;
            }
            List<GlobalConfigSnapshotEntry> current = existing;
            UiScrollPane.Draw(rect, ref existingScroll,
                Mathf.Max(rect.height,
                    PresetDialogMetrics.ListContentHeight(current.Count)),
                this, delegate(Rect view)
                {
                    for (int index = 0; index < current.Count; index++)
                    {
                        GlobalConfigSnapshotEntry entry = current[index];
                        Rect row = new Rect(0f,
                            index * (PresetDialogMetrics.RowHeight
                                + PresetDialogMetrics.RowGap),
                            view.width, PresetDialogMetrics.RowHeight);
                        UiZebra.Draw(row, index);
                        string text = entry.Name + " · "
                            + GlobalConfigUi.SnapshotDetail(entry);
                        Color previousColor = GUI.color;
                        if (!entry.Valid)
                        {
                            GUI.color = UiColors.WarningText;
                        }
                        WorkPanel.DrawRowText(new Rect(
                            row.x + PresetDialogMetrics.CardInset, row.y,
                            Mathf.Max(0f, row.width - PresetDialogMetrics.CardInset * 2f),
                            row.height), text);
                        GUI.color = previousColor;
                        TooltipHandler.TipRegion(row, GlobalConfigUi.EntryTooltip(entry));
                    }
                });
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
            state = SaveNameFieldRules.Evaluate(name, null, allowEmpty: false);
        }

        private void Submit()
        {
            RefreshValidation();
            if (!state.IsValid)
            {
                string message = UiNameField.ErrorMessage(state, null);
                error = message;
                UiNameField.ShowTemporaryNameError(message);
                return;
            }
            string normalizedName = state.NormalizedName;
            if (snapshotExists != null && snapshotExists(normalizedName))
            {
                string target = GlobalConfigNameRules.TryGetPath(folderPath,
                    normalizedName, out _, out string path)
                    ? path
                    : normalizedName;
                Find.WindowStack.Add(new Dialog_GlobalConfigConfirm(
                    AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.Config.GlobalConfig.ExportConfirmTitle",
                        "Overwrite global config export"),
                    string.Format(AbysmalOrderedWorkText.T(
                            "AbysmalOrderedWork.Config.GlobalConfig.ExportConfirmMessage",
                            "A global config export already exists at {0}. Overwrite it with the current global configuration?"),
                        target),
                    AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.Config.GlobalConfig.ExportConfirmButton",
                        "Overwrite export"),
                    delegate { PerformExport(normalizedName, true); }));
                return;
            }
            PerformExport(normalizedName, false);
        }

        private void PerformExport(string normalizedName, bool overwriteConfirmed)
        {
            GlobalConfigExportResult? result = onExport != null
                ? onExport(normalizedName, overwriteConfirmed)
                : null;
            if (result != null && result.Success)
            {
                error = "";
                Close();
                return;
            }
            if (result != null)
            {
                error = GlobalConfigUi.ErrorMessage(result.ErrorCode);
            }
        }
    }
}
