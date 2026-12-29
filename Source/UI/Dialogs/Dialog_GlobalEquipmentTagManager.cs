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
    /// Dedicated Config Mod panel for the fixed global equipment-tag library.
    /// New/Edit use the library-mode equipment editor; Delete and Replace content
    /// work only on global library files and never touch the active save.
    /// </summary>
    public sealed class Dialog_GlobalEquipmentTagManager : Window
    {
        private List<EquipmentSet> sets = new List<EquipmentSet>();
        private int selectedIndex = -1;
        private Vector2 scroll;
        private string notice = "";
        private bool refreshPending;
        private bool initialSizeComputed;
        private Vector2 computedInitialSize;

        public Dialog_GlobalEquipmentTagManager()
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
                    PresetDialogSize size = PresetDialogMetrics.PickerWindowSize(
                        sets.Count,
                        PresetDialogMetrics.PickerRowWidth(
                            UiPresetDialog.MeasureMaxLabelWidth(
                                sets.Select(RowText)), null),
                        false,
                        FooterHeight(),
                        StandardMargin,
                        Verse.UI.screenWidth, Verse.UI.screenHeight);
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

        private static string NoDate()
        {
            return AbysmalOrderedWorkText.T("AbysmalOrderedWork.Library.NoDate", "No date");
        }

        private static string RowDate(EquipmentSet set)
        {
            return LibraryRowRules.FormatDate(set.ModifiedUtc, NoDate());
        }

        private static string RowText(EquipmentSet set)
        {
            return LibraryRowRules.RowText(set.Name, set.ModifiedUtc, NoDate());
        }

        private bool HasSelection
        {
            get { return selectedIndex >= 0 && selectedIndex < sets.Count; }
        }

        public override void DoWindowContents(Rect inRect)
        {
            if (refreshPending)
            {
                refreshPending = false;
                RefreshLibrary();
            }
            Text.Font = GameFont.Small;
            string title = AbysmalOrderedWorkText.T("AbysmalOrderedWork.GlobalTag.Manager.Title",
                "Global equipment tags");
            string info = AbysmalOrderedWorkText.T("AbysmalOrderedWork.GlobalTag.Manager.Info",
                "Global library only: these actions edit global tag files and never change the current save. Import or apply the template to affect a save.");
            UiPresetDialog.DrawFrame(inRect, title, info, out Rect content);
            UiPresetDialog.HandleListKeys(sets.Count, ref selectedIndex);

            float footer = FooterHeight();
            Rect listRect = new Rect(content.x, content.y, content.width,
                Mathf.Max(0f, content.height - footer));
            EquipmentSet? toEdit = null;
            if (sets.Count == 0)
            {
                UiPresetDialog.DrawEmptyState(listRect,
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.GlobalTag.Manager.Empty",
                        "No global tags."));
            }
            else
            {
                List<EquipmentSet> current = sets;
                string hint = AbysmalOrderedWorkText.T("AbysmalOrderedWork.GlobalTag.Manager.Hint",
                    "Click to select; double-click or Edit to open.");
                UiScrollPane.Draw(listRect, ref scroll,
                    Mathf.Max(listRect.height,
                        PresetDialogMetrics.ListContentHeight(current.Count)),
                    this, delegate(Rect view)
                    {
                        for (int i = 0; i < current.Count; i++)
                        {
                            EquipmentSet item = current[i];
                            Rect row = new Rect(0f,
                                i * (PresetDialogMetrics.RowHeight + PresetDialogMetrics.RowGap),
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
                selectedIndex = sets.IndexOf(toEdit);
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
                "AbysmalOrderedWork.GlobalTag.Manager.SelectRequired", "Select a global tag first.");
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
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.GlobalTag.Manager.New", "New"),
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.GlobalTag.Manager.NewTip",
                        "Create a new global tag in the library-mode editor."),
                    true, null, 70f),
                UiPresetDialog.Button(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.GlobalTag.Manager.Edit", "Edit"),
                    hasSelection
                        ? AbysmalOrderedWorkText.T("AbysmalOrderedWork.GlobalTag.Manager.EditTip",
                            "Edit the selected global tag in the library-mode editor.")
                        : selectRequired,
                    hasSelection, null, 62f),
                UiPresetDialog.Button(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.GlobalTag.Manager.Delete", "Delete"),
                    hasSelection
                        ? AbysmalOrderedWorkText.T("AbysmalOrderedWork.GlobalTag.Manager.DeleteTip",
                            "Delete the selected global tag from the global library after confirmation.")
                        : selectRequired,
                    hasSelection, null, 62f),
                UiPresetDialog.Button(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.GlobalTag.Manager.Replace",
                        "Replace content"),
                    hasSelection
                        ? AbysmalOrderedWorkText.T("AbysmalOrderedWork.GlobalTag.Manager.ReplaceTip",
                            "Choose a global source tag whose content replaces the selected tag while keeping its name and id.")
                        : selectRequired,
                    hasSelection, null, 132f)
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
        }

        private void OpenNew()
        {
            AbysmalOrderedWorkMod? host = LoadedModManager.GetMod<AbysmalOrderedWorkMod>();
            if (host == null)
            {
                return;
            }
            Find.WindowStack.Add(new Dialog_EquipmentEditor(host, null,
                libraryMode: true, onLibraryChanged: OnLibraryChanged, startNew: true));
        }

        private void OnLibraryChanged()
        {
            refreshPending = true;
        }

        private void EditSelected()
        {
            if (!TryGetSelected(out EquipmentSet? target) || target == null)
            {
                notice = AbysmalOrderedWorkText.T("AbysmalOrderedWork.GlobalTag.Manager.SelectRequired",
                    "Select a global tag first.");
                return;
            }
            if (!EquipmentConfigSnapshotService.TryLoadGlobalTag(target.Id,
                out EquipmentSet? loaded, out string errorCode, out string message)
                || loaded == null)
            {
                notice = EquipmentTransferUi.ErrorMessage(errorCode);
                EquipmentTransferUi.ShowFailure("load", errorCode, message);
                return;
            }
            AbysmalOrderedWorkMod? host = LoadedModManager.GetMod<AbysmalOrderedWorkMod>();
            if (host == null)
            {
                return;
            }
            Find.WindowStack.Add(new Dialog_EquipmentEditor(host, loaded.Id,
                libraryMode: true, onLibraryChanged: OnLibraryChanged));
        }

        private void ConfirmDeleteSelected()
        {
            if (!TryGetSelected(out EquipmentSet? target) || target == null)
            {
                notice = AbysmalOrderedWorkText.T("AbysmalOrderedWork.GlobalTag.Manager.SelectRequired",
                    "Select a global tag first.");
                return;
            }
            EquipmentSet deleting = target;
            Find.WindowStack.Add(new Dialog_GlobalEquipmentTagDeleteConfirm(
                deleting.Name ?? "", delegate { DeleteGlobalTag(deleting); }));
        }

        private void DeleteGlobalTag(EquipmentSet target)
        {
            if (!EquipmentConfigSnapshotService.DeleteGlobalTag(target.Id,
                out string errorCode, out string message))
            {
                notice = EquipmentTransferUi.ErrorMessage(errorCode);
                EquipmentTransferUi.ShowFailure("delete", errorCode, message);
                return;
            }
            EquipmentTransferUi.NotifyGlobalLibraryChanged(null);
            RefreshLibrary();
            Messages.Message(string.Format(AbysmalOrderedWorkText.T(
                    "AbysmalOrderedWork.GlobalTag.Manager.Deleted",
                    "Deleted global tag \"{0}\"."), target.Name ?? ""),
                MessageTypeDefOf.TaskCompletion, false);
        }

        private void OpenReplaceSource()
        {
            if (!TryGetSelected(out EquipmentSet? target) || target == null)
            {
                notice = AbysmalOrderedWorkText.T("AbysmalOrderedWork.GlobalTag.Manager.SelectRequired",
                    "Select a global tag first.");
                return;
            }
            EquipmentSet replaceTarget = target;
            Find.WindowStack.Add(new Dialog_EquipmentGlobalTagPicker(
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.GlobalTag.Replace.SourceTitle",
                    "Global tags to replace content from"),
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.GlobalTag.Replace.Choose", "Replace"),
                delegate(EquipmentSet source)
                {
                    Find.WindowStack.Add(new Dialog_GlobalEquipmentTagReplaceConfirm(
                        replaceTarget.Name ?? "", source.Name ?? "",
                        delegate { ReplaceGlobalTagContent(replaceTarget, source); }));
                }));
        }

        private void ReplaceGlobalTagContent(EquipmentSet target, EquipmentSet source)
        {
            ReplaceEquipmentSetResult result =
                EquipmentConfigSnapshotService.ReplaceGlobalTagContent(
                    target.Id, source.Id, confirmReplace: true);
            if (!result.Success)
            {
                notice = EquipmentTransferUi.ErrorMessage(result);
                EquipmentTransferUi.ShowFailure("replace", result);
                return;
            }
            string warning = EquipmentTransferUi.MissingDefWarning(result.Warnings);
            EquipmentTransferUi.NotifyGlobalLibraryChanged(null);
            RefreshLibrary();
            notice = warning;
            if (!string.IsNullOrEmpty(warning))
            {
                Messages.Message(warning, MessageTypeDefOf.TaskCompletion, false);
            }
            Messages.Message(string.Format(AbysmalOrderedWorkText.T(
                    "AbysmalOrderedWork.GlobalTag.Manager.Replaced",
                    "Replaced the content of global tag \"{0}\" from \"{1}\"."),
                result.TargetName, result.GlobalName),
                MessageTypeDefOf.TaskCompletion, false);
        }

        private void RefreshLibrary()
        {
            string? selectedId = HasSelection ? sets[selectedIndex].Id : null;
            GlobalLibraryListResult result = EquipmentConfigSnapshotService.ListGlobalLibrary();
            EquipmentTransferUi.ReportGlobalLibraryRead(result, out string libraryNotice);
            notice = libraryNotice;
            if (result == null || !result.Success)
            {
                sets = new List<EquipmentSet>();
                selectedIndex = -1;
                return;
            }
            sets = result.Sets ?? new List<EquipmentSet>();
            selectedIndex = string.IsNullOrEmpty(selectedId)
                ? -1
                : sets.FindIndex(set => string.Equals(set.Id, selectedId,
                    StringComparison.Ordinal));
        }

        private bool TryGetSelected(out EquipmentSet? selected)
        {
            if (selectedIndex >= 0 && selectedIndex < sets.Count)
            {
                selected = sets[selectedIndex];
                return true;
            }
            selected = null;
            return false;
        }
    }

    /// <summary>Destructive modal confirmation for deleting one global tag.</summary>
    internal sealed class Dialog_GlobalEquipmentTagDeleteConfirm : Window
    {
        private readonly string targetName;
        private readonly Action onConfirm;
        private bool initialSizeComputed;
        private Vector2 computedInitialSize;

        public Dialog_GlobalEquipmentTagDeleteConfirm(string targetName, Action onConfirm)
        {
            this.targetName = targetName ?? "";
            this.onConfirm = onConfirm;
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
                    string title = Title();
                    string message = Message();
                    float maxText = Math.Max(
                        UiPresetDialog.MeasureTextWidth(title, GameFont.Medium),
                        UiPresetDialog.MeasureTextWidth(message));
                    float contentHeight = PresetDialogMetrics.MessageRowHeight
                        + PresetDialogMetrics.Gap + PresetDialogMetrics.ActionRowHeight;
                    PresetDialogSize size = PresetDialogMetrics.PromptWindowSize(
                        maxText, contentHeight, StandardMargin, Verse.UI.screenWidth,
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
                Confirm();
                return;
            }
            Text.Font = GameFont.Small;
            UiPresetDialog.DrawFrame(inRect, Title(), null, out Rect content);
            Rect messageRect = new Rect(content.x, content.y, content.width,
                PresetDialogMetrics.MessageRowHeight);
            UiPresetDialog.DrawMessage(messageRect, Message());
            Rect buttons = new Rect(content.x,
                content.yMax - PresetDialogMetrics.ActionRowHeight, content.width,
                PresetDialogMetrics.ActionRowHeight);
            int clicked = UiPresetDialog.DrawActionRow(buttons, new[]
            {
                UiPresetDialog.Button(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.Cancel", "Cancel"),
                    null, true, null, PresetDialogMetrics.FooterButtonWidth),
                UiPresetDialog.Button(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.GlobalTag.Delete.ConfirmButton",
                        "Delete global tag"),
                    null, true, UiColors.ConfirmDanger, 128f)
            });
            if (clicked == 0)
            {
                Close();
            }
            else if (clicked == 1)
            {
                Confirm();
            }
        }

        private void Confirm()
        {
            Action callback = onConfirm;
            Close();
            callback?.Invoke();
        }

        private static string Title()
        {
            return AbysmalOrderedWorkText.T("AbysmalOrderedWork.GlobalTag.Delete.ConfirmTitle",
                "Delete global tag");
        }

        private string Message()
        {
            return string.Format(AbysmalOrderedWorkText.T(
                "AbysmalOrderedWork.GlobalTag.Delete.ConfirmMessage",
                "Delete global tag \"{0}\" from the global library? This never changes the current save; any active save keeps its own local copies."),
                targetName);
        }
    }

    /// <summary>
    /// Destructive modal confirmation for replacing one global tag's content
    /// from another global tag while preserving the target's name and id.
    /// </summary>
    internal sealed class Dialog_GlobalEquipmentTagReplaceConfirm : Window
    {
        private readonly string targetName;
        private readonly string sourceName;
        private readonly Action onConfirm;
        private bool initialSizeComputed;
        private Vector2 computedInitialSize;

        public Dialog_GlobalEquipmentTagReplaceConfirm(string targetName,
            string sourceName, Action onConfirm)
        {
            this.targetName = targetName ?? "";
            this.sourceName = sourceName ?? "";
            this.onConfirm = onConfirm;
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
                    string title = Title();
                    string message = Message();
                    float maxText = Math.Max(
                        UiPresetDialog.MeasureTextWidth(title, GameFont.Medium),
                        UiPresetDialog.MeasureTextWidth(message));
                    float contentHeight = PresetDialogMetrics.MessageRowHeight
                        + PresetDialogMetrics.Gap + PresetDialogMetrics.ActionRowHeight;
                    PresetDialogSize size = PresetDialogMetrics.PromptWindowSize(
                        maxText, contentHeight, StandardMargin, Verse.UI.screenWidth,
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
                Confirm();
                return;
            }
            Text.Font = GameFont.Small;
            UiPresetDialog.DrawFrame(inRect, Title(), null, out Rect content);
            Rect messageRect = new Rect(content.x, content.y, content.width,
                PresetDialogMetrics.MessageRowHeight);
            UiPresetDialog.DrawMessage(messageRect, Message());
            Rect buttons = new Rect(content.x,
                content.yMax - PresetDialogMetrics.ActionRowHeight, content.width,
                PresetDialogMetrics.ActionRowHeight);
            int clicked = UiPresetDialog.DrawActionRow(buttons, new[]
            {
                UiPresetDialog.Button(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.Cancel", "Cancel"),
                    null, true, null, PresetDialogMetrics.FooterButtonWidth),
                UiPresetDialog.Button(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.GlobalTag.Replace.ConfirmButton",
                        "Replace content"),
                    null, true, UiColors.ConfirmDanger, 128f)
            });
            if (clicked == 0)
            {
                Close();
            }
            else if (clicked == 1)
            {
                Confirm();
            }
        }

        private void Confirm()
        {
            Action callback = onConfirm;
            Close();
            callback?.Invoke();
        }

        private static string Title()
        {
            return AbysmalOrderedWorkText.T("AbysmalOrderedWork.GlobalTag.Replace.ConfirmTitle",
                "Replace global tag content");
        }

        private string Message()
        {
            return string.Format(AbysmalOrderedWorkText.T(
                "AbysmalOrderedWork.GlobalTag.Replace.ConfirmMessage",
                "Replace the content of global tag \"{0}\" with the content of global tag \"{1}\"? Global tag \"{0}\" keeps its name and id; the current save is not affected."),
                targetName, sourceName);
        }
    }
}
