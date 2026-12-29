using System;
using System.Collections.Generic;
using System.Linq;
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
    /// Dedicated Config Mod panel for the fixed global focus preset library.
    /// New/Edit open the practical focus editor; Delete and Replace content work
    /// only on global library files and never touch the active save.
    /// </summary>
    public sealed class Dialog_GlobalFocusPresetManager : Window
    {
        private List<FocusPresetData> presets = new List<FocusPresetData>();
        private int selectedIndex = -1;
        private Vector2 scroll;
        private string notice = "";
        private bool refreshPending;
        private bool initialSizeComputed;
        private Vector2 computedInitialSize;
        private float[]? actionWidths;

        public Dialog_GlobalFocusPresetManager()
        {
            doCloseX = true;
            doCloseButton = false;
            resizeable = false;
            draggable = true;
            closeOnCancel = true;
            doWindowBackground = true;
            drawShadow = true;
            UiWindowPolicy.ApplyWorkspace(this);
            RefreshLibrary();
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
                            presets.Select(preset => RowText(preset))), null);
                    rowWidth = Math.Max(rowWidth,
                        PresetDialogMetrics.ActionRowWidth(ActionWidths(),
                            PresetDialogMetrics.Gap));
                    PresetDialogSize size = PresetDialogMetrics.PickerWindowSize(
                        presets.Count, rowWidth, false, FooterHeight(),
                        StandardMargin, Verse.UI.screenWidth, Verse.UI.screenHeight);
                    computedInitialSize = new Vector2(size.Width, size.Height);
                }
                return computedInitialSize;
            }
        }

        private static float FooterHeight()
        {
            return PresetDialogMetrics.ActionRowHeight + PresetDialogMetrics.Gap
                + PresetDialogMetrics.MessageRowHeight + PresetDialogMetrics.Gap
                + PresetDialogMetrics.MessageRowHeight;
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
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.GlobalFocus.Manager.New", "New"),
                    70f, 160f),
                UiPresetDialog.MeasureActionButtonWidth(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.GlobalFocus.Manager.Edit", "Edit"),
                    62f, 160f),
                UiPresetDialog.MeasureActionButtonWidth(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.GlobalFocus.Manager.Delete", "Delete"),
                    62f, 160f),
                UiPresetDialog.MeasureActionButtonWidth(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.GlobalFocus.Manager.Replace",
                        "Replace content"),
                    132f, 220f),
                UiPresetDialog.MeasureActionButtonWidth(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.GlobalFocus.Manager.Close", "Close"),
                    62f, 160f)
            };
            actionWidths = cached;
            return cached;
        }

        private static string NoDate()
        {
            return AbysmalOrderedWorkText.T("AbysmalOrderedWork.Library.NoDate", "No date");
        }

        private static string RowDate(FocusPresetData preset)
        {
            return LibraryRowRules.FormatDate(preset.ModifiedUtc, NoDate());
        }

        private static string RowText(FocusPresetData preset)
        {
            return LibraryRowRules.RowText(preset.Name, preset.ModifiedUtc, NoDate());
        }

        private bool HasSelection
        {
            get { return selectedIndex >= 0 && selectedIndex < presets.Count; }
        }

        public override void DoWindowContents(Rect inRect)
        {
            if (refreshPending)
            {
                refreshPending = false;
                RefreshLibrary();
            }
            Text.Font = GameFont.Small;
            string title = AbysmalOrderedWorkText.T("AbysmalOrderedWork.GlobalFocus.Manager.Title",
                "Global focus presets");
            string info = AbysmalOrderedWorkText.T("AbysmalOrderedWork.GlobalFocus.Manager.Info",
                "Global library only: these actions edit global focus preset files and never change the current save. Import or export from the preset dialogs to affect a save.");
            UiPresetDialog.DrawFrame(inRect, title, info, out Rect content);
            UiPresetDialog.HandleListKeys(presets.Count, ref selectedIndex);

            float footer = FooterHeight();
            Rect listRect = new Rect(content.x, content.y, content.width,
                Mathf.Max(0f, content.height - footer));
            FocusPresetData? toEdit = null;
            if (presets.Count == 0)
            {
                UiPresetDialog.DrawEmptyState(listRect,
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.GlobalFocus.Manager.Empty",
                        "No global focus presets."));
            }
            else
            {
                List<FocusPresetData> current = presets;
                string hint = AbysmalOrderedWorkText.T("AbysmalOrderedWork.GlobalFocus.Manager.Hint",
                    "Click to select; double-click or Edit to open.");
                UiScrollPane.Draw(listRect, ref scroll,
                    Mathf.Max(listRect.height,
                        PresetDialogMetrics.ListContentHeight(current.Count)),
                    this, delegate(Rect view)
                    {
                        for (int i = 0; i < current.Count; i++)
                        {
                            FocusPresetData item = current[i];
                            Rect row = new Rect(0f,
                                i * (PresetDialogMetrics.RowHeight
                                    + PresetDialogMetrics.RowGap),
                                view.width, PresetDialogMetrics.RowHeight);
                            string tooltip = LibraryRowRules.Tooltip(item.Name,
                                item.ModifiedUtc, NoDate(), hint);
                            PresetRowHit hit = UiPresetDialog.DrawPickerRow(row, i,
                                item.Name ?? "", RowDate(item), i == selectedIndex,
                                tooltip, null, null);
                            if (hit.Kind == PresetRowHitKind.Select)
                            {
                                selectedIndex = i;
                            }
                            else if (hit.Kind == PresetRowHitKind.Activate)
                            {
                                toEdit = item;
                                break;
                            }
                        }
                    });
            }
            if (toEdit != null)
            {
                selectedIndex = presets.IndexOf(toEdit);
                EditSelected();
                return;
            }

            Rect actionRow = new Rect(content.x,
                content.yMax - PresetDialogMetrics.ActionRowHeight, content.width,
                PresetDialogMetrics.ActionRowHeight);
            Rect infoRow = new Rect(content.x,
                actionRow.y - PresetDialogMetrics.Gap - PresetDialogMetrics.MessageRowHeight,
                content.width, PresetDialogMetrics.MessageRowHeight);
            Rect noticeRow = new Rect(content.x,
                infoRow.y - PresetDialogMetrics.Gap - PresetDialogMetrics.MessageRowHeight,
                content.width, PresetDialogMetrics.MessageRowHeight);
            UiPresetDialog.DrawMessage(infoRow, info);
            string selectRequired = AbysmalOrderedWorkText.T(
                "AbysmalOrderedWork.GlobalFocus.Manager.SelectRequired",
                "Select a global focus preset first.");
            string displayNotice = notice;
            bool dimNotice = string.IsNullOrEmpty(notice);
            if (dimNotice && !HasSelection)
            {
                displayNotice = selectRequired;
            }
            if (!string.IsNullOrEmpty(displayNotice))
            {
                UiPresetDialog.DrawMessage(noticeRow, displayNotice, dimNotice);
            }

            bool hasSelection = HasSelection;
            int clicked = UiPresetDialog.DrawActionRow(actionRow, new[]
            {
                UiPresetDialog.Button(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.GlobalFocus.Manager.New", "New"),
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.GlobalFocus.Manager.NewTip",
                        "Create a new global focus preset in the editor."),
                    true, null, ActionWidths()[0]),
                UiPresetDialog.Button(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.GlobalFocus.Manager.Edit", "Edit"),
                    hasSelection
                        ? AbysmalOrderedWorkText.T("AbysmalOrderedWork.GlobalFocus.Manager.EditTip",
                            "Edit the selected global focus preset in the editor.")
                        : selectRequired,
                    hasSelection, null, ActionWidths()[1]),
                UiPresetDialog.Button(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.GlobalFocus.Manager.Delete", "Delete"),
                    hasSelection
                        ? AbysmalOrderedWorkText.T("AbysmalOrderedWork.GlobalFocus.Manager.DeleteTip",
                            "Delete the selected global focus preset from the global library after confirmation.")
                        : selectRequired,
                    hasSelection, null, ActionWidths()[2]),
                UiPresetDialog.Button(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.GlobalFocus.Manager.Replace",
                        "Replace content"),
                    hasSelection
                        ? AbysmalOrderedWorkText.T("AbysmalOrderedWork.GlobalFocus.Manager.ReplaceTip",
                            "Choose a global source focus preset whose content replaces the selected preset while keeping its name and id.")
                        : selectRequired,
                    hasSelection, null, ActionWidths()[3]),
                UiPresetDialog.Button(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.GlobalFocus.Manager.Close", "Close"),
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.GlobalFocus.Manager.CloseTip",
                        "Close the global focus preset manager."),
                    true, null, ActionWidths()[4])
            });
            if (clicked == 0)
            {
                OpenNew();
            }
            else if (clicked == 1)
            {
                EditSelected();
            }
            else if (clicked == 2)
            {
                ConfirmDeleteSelected();
            }
            else if (clicked == 3)
            {
                OpenReplaceSource();
            }
            else if (clicked == 4)
            {
                Close();
            }
        }

        private void OpenNew()
        {
            Find.WindowStack.Add(new Dialog_GlobalFocusPresetEditor(null,
                isNew: true, onLibraryChanged: OnLibraryChanged,
                existingNames: presets.Select(preset => preset.Name)));
        }

        private void OnLibraryChanged()
        {
            refreshPending = true;
        }

        private void EditSelected()
        {
            if (!TryGetSelected(out FocusPresetData? target) || target == null)
            {
                notice = AbysmalOrderedWorkText.T(
                    "AbysmalOrderedWork.GlobalFocus.Manager.SelectRequired",
                    "Select a global focus preset first.");
                return;
            }
            if (!FocusConfigSnapshotService.TryLoadGlobalPreset(target.Id,
                out FocusPresetData? loaded, out string errorCode, out string message)
                || loaded == null)
            {
                notice = FocusTransferUi.ErrorMessage(errorCode);
                FocusTransferUi.ShowFailure("load", errorCode, message);
                return;
            }
            Find.WindowStack.Add(new Dialog_GlobalFocusPresetEditor(loaded,
                isNew: false, onLibraryChanged: OnLibraryChanged,
                existingNames: presets
                    .Where(preset => !string.Equals(preset.Id, loaded.Id,
                        StringComparison.Ordinal))
                    .Select(preset => preset.Name)));
        }

        private void ConfirmDeleteSelected()
        {
            if (!TryGetSelected(out FocusPresetData? target) || target == null)
            {
                notice = AbysmalOrderedWorkText.T(
                    "AbysmalOrderedWork.GlobalFocus.Manager.SelectRequired",
                    "Select a global focus preset first.");
                return;
            }
            FocusPresetData deleting = target;
            Find.WindowStack.Add(new Dialog_GlobalLibraryConfirm(
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.GlobalFocus.Delete.ConfirmTitle",
                    "Delete global focus preset"),
                string.Format(AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.GlobalFocus.Delete.ConfirmMessage",
                        "Delete global focus preset \"{0}\" from the global library? This never changes the current save; any active save keeps its own local copies."),
                    deleting.Name ?? ""),
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.GlobalFocus.Delete.ConfirmButton",
                    "Delete global focus preset"),
                delegate { DeleteGlobalPreset(deleting); }));
        }

        private void DeleteGlobalPreset(FocusPresetData target)
        {
            if (!FocusConfigSnapshotService.DeleteGlobalPreset(target.Id,
                out string errorCode, out string message))
            {
                notice = FocusTransferUi.ErrorMessage(errorCode);
                FocusTransferUi.ShowFailure("delete", errorCode, message);
                return;
            }
            FocusTransferUi.NotifyGlobalLibraryChanged(null);
            RefreshLibrary();
            Messages.Message(string.Format(AbysmalOrderedWorkText.T(
                    "AbysmalOrderedWork.GlobalFocus.Manager.Deleted",
                    "Deleted global focus preset \"{0}\"."), target.Name ?? ""),
                MessageTypeDefOf.TaskCompletion, false);
        }

        private void OpenReplaceSource()
        {
            if (!TryGetSelected(out FocusPresetData? target) || target == null)
            {
                notice = AbysmalOrderedWorkText.T(
                    "AbysmalOrderedWork.GlobalFocus.Manager.SelectRequired",
                    "Select a global focus preset first.");
                return;
            }
            FocusPresetData replaceTarget = target;
            Dialog_FocusGlobalPresetPicker picker =
                new Dialog_FocusGlobalPresetPicker(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.GlobalFocus.Replace.SourceTitle",
                        "Global focus presets to replace content from"),
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.GlobalFocus.Replace.Choose",
                        "Replace"),
                    delegate(FocusPresetData source)
                    {
                        if (source == null)
                        {
                            return;
                        }
                        Find.WindowStack.Add(new Dialog_GlobalLibraryConfirm(
                            AbysmalOrderedWorkText.T(
                                "AbysmalOrderedWork.GlobalFocus.Replace.ConfirmTitle",
                                "Replace global focus preset content"),
                            string.Format(AbysmalOrderedWorkText.T(
                                    "AbysmalOrderedWork.GlobalFocus.Replace.ConfirmMessage",
                                    "Replace the content of global focus preset \"{0}\" with the content of global focus preset \"{1}\"? Global focus preset \"{0}\" keeps its name and id; the current save is not affected."),
                                replaceTarget.Name ?? "", source.Name ?? ""),
                            AbysmalOrderedWorkText.T(
                                "AbysmalOrderedWork.GlobalFocus.Replace.ConfirmButton",
                                "Replace content"),
                            delegate { ReplaceGlobalPresetContent(replaceTarget, source); }));
                    },
                    strictLibrary: true);
            if (picker.Blocked)
            {
                return;
            }
            Find.WindowStack.Add(picker);
        }

        private void ReplaceGlobalPresetContent(FocusPresetData target,
            FocusPresetData source)
        {
            ReplaceFocusPresetResult result =
                FocusConfigSnapshotService.ReplaceGlobalPresetContent(
                    target.Id, source.Id, confirmReplace: true);
            if (!result.Success)
            {
                notice = FocusTransferUi.ErrorMessage(result);
                FocusTransferUi.ShowFailure("replace", result);
                return;
            }
            string warning = FocusTransferUi.MissingDefWarning(result.Warnings);
            FocusTransferUi.NotifyGlobalLibraryChanged(null);
            RefreshLibrary();
            notice = warning;
            if (!string.IsNullOrEmpty(warning))
            {
                Messages.Message(warning, MessageTypeDefOf.TaskCompletion, false);
            }
            Messages.Message(string.Format(AbysmalOrderedWorkText.T(
                    "AbysmalOrderedWork.GlobalFocus.Manager.Replaced",
                    "Replaced the content of global focus preset \"{0}\" from \"{1}\"."),
                result.TargetName, result.GlobalName),
                MessageTypeDefOf.TaskCompletion, false);
        }

        private void RefreshLibrary()
        {
            string? selectedId = HasSelection ? presets[selectedIndex].Id : null;
            FocusGlobalLibraryListResult result =
                FocusConfigSnapshotService.ListGlobalLibrary();
            FocusTransferUi.ReportGlobalLibraryRead(result, out string libraryNotice);
            notice = libraryNotice;
            if (result == null || !result.Success)
            {
                presets = new List<FocusPresetData>();
                selectedIndex = -1;
                return;
            }
            presets = result.Presets ?? new List<FocusPresetData>();
            selectedIndex = string.IsNullOrEmpty(selectedId)
                ? -1
                : presets.FindIndex(preset => string.Equals(preset.Id, selectedId,
                    StringComparison.Ordinal));
        }

        private bool TryGetSelected(out FocusPresetData? selected)
        {
            if (selectedIndex >= 0 && selectedIndex < presets.Count)
            {
                selected = presets[selectedIndex];
                return true;
            }
            selected = null;
            return false;
        }
    }
}
