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
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI
{
    /// <summary>
    /// Load/store manager for equipment sets. New and delete live here, not in the editor header.
    /// T7 adds Import and Import &amp; Replace over the fixed global library backend.
    /// </summary>
    public sealed class Dialog_EquipmentSetLoad : Window
    {
        private const float ReplaceActionWidth = 156f;

        private static readonly PresetRowAction[] RowActions =
        {
            PresetRowAction.Load,
            PresetRowAction.Delete
        };

        private readonly Action<EquipmentSet> onLoad;
        private readonly Action<string>? onDeleted;
        private readonly Action<EquipmentSet>? onUpdated;
        private readonly bool libraryMode;
        private readonly Action? onLibraryChanged;
        private List<EquipmentSet> sets;
        private EquipmentSet? pendingDelete;
        private int selectedIndex = -1;
        private string newSetName = "";
        private string notice = "";
        private Vector2 scroll;
        private bool initialSizeComputed;
        private Vector2 computedInitialSize;

        public Dialog_EquipmentSetLoad(Action<EquipmentSet> onLoad,
            Action<string>? onDeleted = null, Action<EquipmentSet>? onUpdated = null,
            bool libraryMode = false, Action? onLibraryChanged = null)
        {
            this.onLoad = onLoad;
            this.onDeleted = onDeleted;
            this.onUpdated = onUpdated;
            this.libraryMode = libraryMode;
            this.onLibraryChanged = onLibraryChanged;
            sets = LoadSets(out string libraryNotice);
            notice = libraryNotice;
            newSetName = UniqueNewSetName();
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
                        sets.Count,
                        PresetDialogMetrics.PickerRowWidth(
                            UiPresetDialog.MeasureMaxLabelWidth(
                                sets.Select(set => set.Name)),
                            RowActions),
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
                + PresetDialogMetrics.SaveRowHeight + PresetDialogMetrics.Gap;
        }

        public override void DoWindowContents(Rect inRect)
        {
            if (pendingDelete == null && UiPresetDialog.TryConsumeConfirm())
            {
                if (selectedIndex >= 0 && selectedIndex < sets.Count)
                {
                    Load(sets[selectedIndex]);
                }
                else
                {
                    OpenNameDialog();
                }
                return;
            }

            Text.Font = GameFont.Small;
            string title = libraryMode
                ? AbysmalOrderedWorkText.T("AbysmalOrderedWork.GlobalTag.LoadTitle",
                    "Global equipment tags")
                : AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Editor.LoadTitle",
                    "Equipment sets");
            UiPresetDialog.DrawFrame(inRect, title, null, out Rect content);
            UiPresetDialog.HandleListKeys(sets.Count, ref selectedIndex);

            float footerHeight = pendingDelete != null
                ? PresetDialogMetrics.ConfirmBarHeight + PresetDialogMetrics.Gap
                : FooterHeight();
            Rect listRect = new Rect(content.x, content.y, content.width,
                Mathf.Max(0f, content.height - footerHeight));

            EquipmentSet? toLoad = null;
            EquipmentSet? toDelete = null;
            if (sets.Count == 0)
            {
                UiPresetDialog.DrawEmptyState(listRect,
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Editor.NoSet", "No equipment set."));
            }
            else
            {
                List<EquipmentSet> current = sets;
                UiScrollPane.Draw(listRect, ref scroll,
                    Mathf.Max(listRect.height, PresetDialogMetrics.ListContentHeight(current.Count)),
                    this, delegate(Rect view)
                    {
                        for (int i = 0; i < current.Count; i++)
                        {
                            EquipmentSet item = current[i];
                            Rect row = new Rect(0f,
                                i * (PresetDialogMetrics.RowHeight + PresetDialogMetrics.RowGap),
                                view.width, PresetDialogMetrics.RowHeight);
                            string hint = AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Editor.SelectSetHint",
                                "Click to select; double-click or Load to open.");
                            string tooltip = item.Name + "\n" + hint;
                            PresetRowButton[] buttons =
                            {
                                UiPresetDialog.RowButton(PresetRowAction.Load,
                                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.Load", "Load"), hint),
                                UiPresetDialog.RowButton(PresetRowAction.Delete,
                                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.Delete", "Delete"))
                            };
                            PresetRowHit hit = UiPresetDialog.DrawPickerRow(row, i, item.Name,
                                null, i == selectedIndex, tooltip, buttons);
                            if (hit.Action == PresetRowAction.Load)
                            {
                                toLoad = item;
                            }
                            else if (hit.Action == PresetRowAction.Delete)
                            {
                                toDelete = item;
                            }
                            else if (hit.Kind == PresetRowHitKind.Select)
                            {
                                selectedIndex = i;
                            }
                            else if (hit.Kind == PresetRowHitKind.Activate)
                            {
                                toLoad = item;
                            }
                            if (toLoad != null || toDelete != null)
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
                string deleteConfirm = libraryMode
                    ? string.Format(AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.GlobalTag.Load.DeleteConfirm",
                        "Delete global tag \"{0}\"? Current save copies are untouched."),
                        pendingDelete.Name ?? "")
                    : AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Editor.DeleteConfirm",
                        "Delete this set?");
                UiPresetDialog.DrawConfirmBar(confirmRect, deleteConfirm,
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.ConfirmDelete", "Confirm delete"),
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.Cancel", "Cancel"),
                    out bool confirmed, out bool cancelled);
                if (confirmed)
                {
                    EquipmentSet? deleting = pendingDelete;
                    if (deleting != null)
                    {
                        if (libraryMode)
                        {
                            if (!DeleteGlobalSet(deleting))
                            {
                                pendingDelete = null;
                                return;
                            }
                        }
                        else
                        {
                            AbysmalOrderedWorkMod? host = LoadedModManager.GetMod<AbysmalOrderedWorkMod>();
                            if (host != null)
                            {
                                host.DeleteEquipmentSet(deleting.Id);
                            }
                            else
                            {
                                EquipmentSetStore.Delete(deleting.Id);
                            }
                        }
                        onDeleted?.Invoke(deleting.Id);
                    }
                    pendingDelete = null;
                    selectedIndex = -1;
                    notice = "";
                    sets = LoadSets(out string deleteNotice);
                    if (libraryMode)
                    {
                        notice = deleteNotice;
                    }
                }
                else if (cancelled)
                {
                    pendingDelete = null;
                }
                return;
            }

            Rect actionRow = new Rect(content.x,
                content.yMax - PresetDialogMetrics.SaveRowHeight - PresetDialogMetrics.Gap
                    - PresetDialogMetrics.ActionRowHeight,
                content.width, PresetDialogMetrics.ActionRowHeight);
            bool hasTarget = selectedIndex >= 0 && selectedIndex < sets.Count;
            bool clickedImport = false;
            bool clickedReplace = false;
            if (libraryMode)
            {
                string message = !string.IsNullOrEmpty(notice)
                    ? notice
                    : AbysmalOrderedWorkText.T("AbysmalOrderedWork.GlobalTag.LoadInfo",
                        "Global library only: Load opens a global tag and Delete removes it from the global library. Current save copies are untouched.");
                UiPresetDialog.DrawMessage(actionRow, message,
                    string.IsNullOrEmpty(notice));
            }
            else
            {
                string targetHint = AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Import.TargetRequired",
                    "Select a local set first to replace its content.");
                string importLabel = AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Import.Action", "Import");
                string replaceLabel = AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Import.ReplaceAction",
                    "Import & Replace");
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
                clickedImport = UiButtonBar.ButtonEllipsis(importRect, importLabel, true,
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Import.ImportTip",
                        "Choose a global tag and import it as a new local copy."));
                clickedReplace = UiButtonBar.ButtonEllipsis(replaceRect, replaceLabel,
                    hasTarget,
                    hasTarget
                        ? AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Import.ReplaceTip",
                            "Choose a global tag whose content will replace the selected local set.")
                        : targetHint);
            }

            Rect saveRect = new Rect(content.x,
                content.yMax - PresetDialogMetrics.SaveRowHeight, content.width,
                PresetDialogMetrics.SaveRowHeight);
            bool clickedNew = UiPresetDialog.DrawSaveRow(saveRect, ref newSetName,
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Editor.NameLabel", "Name"),
                PresetDialogMetrics.LabelColumnWidth,
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Editor.NewSetNameTip",
                    "Name for the new equipment set."),
                UiPresetDialog.Button(AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Editor.New", "New"),
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.NewSetHint",
                        "Create and assign a new set here.")));
            if (clickedImport)
            {
                OpenImportFlow();
                return;
            }
            if (clickedReplace)
            {
                OpenReplaceFlow();
                return;
            }
            if (clickedNew)
            {
                OpenNameDialog();
            }
        }

        private List<EquipmentSet> LoadSets(out string libraryNotice)
        {
            libraryNotice = "";
            if (!libraryMode)
            {
                return EquipmentSetStore.LoadAll();
            }
            GlobalLibraryListResult result = EquipmentConfigSnapshotService.ListGlobalLibrary();
            EquipmentTransferUi.ReportGlobalLibraryRead(result, out libraryNotice);
            return result?.Sets ?? new List<EquipmentSet>();
        }

        private bool DeleteGlobalSet(EquipmentSet deleting)
        {
            if (!EquipmentConfigSnapshotService.DeleteGlobalTag(deleting.Id,
                out string errorCode, out string message))
            {
                notice = EquipmentTransferUi.ErrorMessage(errorCode);
                EquipmentTransferUi.ShowFailure("delete", errorCode, message);
                return false;
            }
            EquipmentTransferUi.NotifyGlobalLibraryChanged(onLibraryChanged);
            return true;
        }

        private string UniqueNewSetName()
        {
            string baseName = AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Editor.NewDefaultName",
                "New equipment");
            return EquipmentSetNaming.UniqueName(
                baseName, sets.Select(item => item.Name));
        }

        private void OpenNameDialog()
        {
            string initialName = string.IsNullOrWhiteSpace(newSetName)
                ? UniqueNewSetName()
                : newSetName.Trim();
            string title = libraryMode
                ? AbysmalOrderedWorkText.T("AbysmalOrderedWork.GlobalTag.Editor.NewTitle",
                    "New global tag")
                : AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Editor.NewTitle",
                    "New equipment set");
            Find.WindowStack.Add(new Dialog_EquipmentSetName(
                title,
                initialName,
                delegate(string name)
                {
                    EquipmentSet created = new EquipmentSet { Name = name, Role = EquipmentSetRole.Principal };
                    if (libraryMode)
                    {
                        ExportEquipmentSetResult result =
                            EquipmentConfigSnapshotService.ExportTagToGlobal(created, name);
                        if (!result.Success)
                        {
                            notice = EquipmentTransferUi.ErrorMessage(result);
                            EquipmentTransferUi.ShowFailure("save", result);
                            return null;
                        }
                        EquipmentTransferUi.NotifyGlobalLibraryChanged(onLibraryChanged);
                    }
                    else if (!EquipmentSetStore.Save(created))
                    {
                        return null;
                    }
                    onLoad(created);
                    Close();
                    return created;
                },
                IsUniqueName,
                libraryMode
                    ? (Func<string, EquipmentSet>?)null
                    : delegate(string name)
                    {
                        return new EquipmentSet { Name = name, Role = EquipmentSetRole.Principal };
                    },
                libraryMode: libraryMode));
        }

        private void OpenImportFlow()
        {
            notice = "";
            OpenSourcePicker(
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Import.SourceTitle", "Global tags"),
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Import.Action", "Import"),
                delegate(EquipmentSet source)
                {
                    OpenImportNameDialog(source);
                });
        }

        private void OpenReplaceFlow()
        {
            if (selectedIndex < 0 || selectedIndex >= sets.Count)
            {
                string hint = AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Import.TargetRequired",
                    "Select a local set first to replace its content.");
                notice = hint;
                Messages.Message(hint, MessageTypeDefOf.RejectInput, false);
                return;
            }
            EquipmentSet target = sets[selectedIndex];
            OpenSourcePicker(
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Import.ReplaceSourceTitle",
                    "Global tags to replace content"),
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Import.ReplaceChoose", "Replace"),
                delegate(EquipmentSet source)
                {
                    Find.WindowStack.Add(new Dialog_EquipmentSetReplaceConfirm(
                        target.Name ?? "", source.Name ?? "",
                        delegate { ReplaceContent(target, source); }));
                });
        }

        private void OpenSourcePicker(string title, string confirmLabel,
            Action<EquipmentSet> onPick)
        {
            Find.WindowStack.Add(new Dialog_EquipmentGlobalTagPicker(title, confirmLabel,
                onPick));
        }

        private void OpenImportNameDialog(EquipmentSet source)
        {
            Find.WindowStack.Add(new Dialog_EquipmentSetImportName(source.Name ?? "",
                delegate(string? requestedName)
                {
                    ImportSource(source.Id ?? "", requestedName);
                }));
        }

        private void ImportSource(string globalId, string? requestedName)
        {
            ImportEquipmentSetResult result =
                EquipmentConfigSnapshotService.ImportTagFromGlobal(globalId, requestedName);
            if (!result.Success)
            {
                notice = EquipmentTransferUi.ErrorMessage(result);
                EquipmentTransferUi.ShowFailure("import", result);
                return;
            }
            sets = EquipmentSetStore.LoadAll();
            selectedIndex = -1;
            notice = EquipmentTransferUi.MissingDefWarning(result.Warnings);
            if (!string.IsNullOrEmpty(notice))
            {
                Messages.Message(notice, MessageTypeDefOf.TaskCompletion, false);
            }
            Messages.Message(string.Format(AbysmalOrderedWorkText.T(
                "AbysmalOrderedWork.Equipment.Import.Success", "Imported \"{0}\"."),
                result.LocalSet != null ? result.LocalSet.Name : result.GlobalName),
                MessageTypeDefOf.TaskCompletion, false);
        }

        private void ReplaceContent(EquipmentSet target, EquipmentSet source)
        {
            ReplaceEquipmentSetResult result =
                EquipmentConfigSnapshotService.ReplaceLocalTagContent(
                    target.Id, source.Id, confirmReplace: true);
            if (!result.Success)
            {
                notice = EquipmentTransferUi.ErrorMessage(result);
                EquipmentTransferUi.ShowFailure("replace", result);
                return;
            }
            sets = EquipmentSetStore.LoadAll();
            selectedIndex = -1;
            notice = EquipmentTransferUi.MissingDefWarning(result.Warnings);
            if (!string.IsNullOrEmpty(notice))
            {
                Messages.Message(notice, MessageTypeDefOf.TaskCompletion, false);
            }
            Messages.Message(string.Format(AbysmalOrderedWorkText.T(
                "AbysmalOrderedWork.Equipment.Import.ReplaceSuccess",
                "Replaced the content of \"{0}\" from \"{1}\"."),
                result.TargetName, result.GlobalName), MessageTypeDefOf.TaskCompletion, false);
            if (result.LocalSet != null)
            {
                onUpdated?.Invoke(result.LocalSet);
            }
        }

        private void Load(EquipmentSet item)
        {
            onLoad(item);
            Close();
        }

        private bool IsUniqueName(string name)
        {
            return !sets.Any(item =>
                string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase));
        }
    }
}
