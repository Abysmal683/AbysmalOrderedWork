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
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI
{
    /// <summary>
    /// User-facing configuration profile manager over the fixed named snapshot
    /// folder. Lists every profile slot (name + date only) refreshed on open and
    /// after mutations, and exposes Save/Update/Apply/Delete/Import/Export/Close.
    /// Apply always opens the review/diff confirmation before any global state
    /// changes; Delete asks for a blocking confirmation and keeps a recoverable
    /// backup copy. Never touches save-local containers.
    /// </summary>
    internal sealed class Dialog_GlobalConfigProfiles : Window
    {
        private readonly Func<GlobalConfigListResult> listSnapshots;
        private readonly Action? onSaveAs;
        private readonly Func<GlobalConfigSnapshotEntry, bool>? onUpdate;
        private readonly Action<GlobalConfigSnapshotEntry>? onApply;
        private readonly Func<GlobalConfigSnapshotEntry, bool>? onDelete;
        private readonly Action? onImport;
        private List<GlobalConfigSnapshotEntry> entries =
            new List<GlobalConfigSnapshotEntry>();
        private int selectedIndex = -1;
        private Vector2 scroll;
        private string notice = "";
        private bool refreshPending;
        private bool initialSizeComputed;
        private Vector2 computedInitialSize;
        private float[]? rowOneWidths;
        private float[]? rowTwoWidths;

        public Dialog_GlobalConfigProfiles(
            Func<GlobalConfigListResult>? listSnapshots = null,
            Action? onSaveAs = null,
            Func<GlobalConfigSnapshotEntry, bool>? onUpdate = null,
            Action<GlobalConfigSnapshotEntry>? onApply = null,
            Func<GlobalConfigSnapshotEntry, bool>? onDelete = null,
            Action? onImport = null)
        {
            this.listSnapshots = listSnapshots
                ?? GlobalConfigService.ListGlobalConfigSnapshots;
            this.onSaveAs = onSaveAs;
            this.onUpdate = onUpdate;
            this.onApply = onApply;
            this.onDelete = onDelete;
            this.onImport = onImport;
            doCloseX = true;
            doCloseButton = false;
            resizeable = false;
            draggable = true;
            closeOnCancel = true;
            doWindowBackground = true;
            drawShadow = true;
            UiWindowPolicy.ApplyWorkspace(this);
            RefreshProfiles();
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
                            entries.Select(entry => entry.Name + " · "
                                + GlobalConfigUi.SnapshotDetail(entry))), null);
                    rowWidth = Math.Max(rowWidth,
                        PresetDialogMetrics.ActionRowWidth(RowOneWidths(),
                            PresetDialogMetrics.Gap));
                    rowWidth = Math.Max(rowWidth,
                        PresetDialogMetrics.ActionRowWidth(RowTwoWidths(),
                            PresetDialogMetrics.Gap));
                    PresetDialogSize size = PresetDialogMetrics.PickerWindowSize(
                        entries.Count, rowWidth, false, FooterHeight(),
                        StandardMargin, Verse.UI.screenWidth, Verse.UI.screenHeight);
                    computedInitialSize = new Vector2(size.Width, size.Height);
                }
                return computedInitialSize;
            }
        }

        private bool HasSelection
        {
            get { return selectedIndex >= 0 && selectedIndex < entries.Count; }
        }

        private static float FooterHeight()
        {
            return PresetDialogMetrics.ActionRowHeight * 2f
                + PresetDialogMetrics.Gap * 4f
                + PresetDialogMetrics.MessageRowHeight * 3f;
        }

        private static string SelectRequiredText()
        {
            return AbysmalOrderedWorkText.T(
                "AbysmalOrderedWork.Config.GlobalConfig.Profiles.SelectRequired",
                "Select a configuration profile first.");
        }

        private float[] RowOneWidths()
        {
            float[]? cached = rowOneWidths;
            if (cached != null)
            {
                return cached;
            }
            cached = new[]
            {
                UiPresetDialog.MeasureActionButtonWidth(AbysmalOrderedWorkText.T(
                    "AbysmalOrderedWork.Config.GlobalConfig.Profiles.SaveCurrent",
                    "Save current as profile"), 130f, 240f),
                UiPresetDialog.MeasureActionButtonWidth(AbysmalOrderedWorkText.T(
                    "AbysmalOrderedWork.Config.GlobalConfig.Profiles.UpdateSelected",
                    "Update selected"), 96f, 220f),
                UiPresetDialog.MeasureActionButtonWidth(AbysmalOrderedWorkText.T(
                    "AbysmalOrderedWork.Config.GlobalConfig.Profiles.ApplySelected",
                    "Apply / Load selected"), 110f, 240f),
                UiPresetDialog.MeasureActionButtonWidth(AbysmalOrderedWorkText.T(
                    "AbysmalOrderedWork.Config.GlobalConfig.Profiles.DeleteSelected",
                    "Delete selected"), 96f, 220f)
            };
            rowOneWidths = cached;
            return cached;
        }

        private float[] RowTwoWidths()
        {
            float[]? cached = rowTwoWidths;
            if (cached != null)
            {
                return cached;
            }
            cached = new[]
            {
                UiPresetDialog.MeasureActionButtonWidth(AbysmalOrderedWorkText.T(
                    "AbysmalOrderedWork.Config.GlobalConfig.Profiles.ImportProfile",
                    "Import profile"), 92f, 220f),
                UiPresetDialog.MeasureActionButtonWidth(AbysmalOrderedWorkText.T(
                    "AbysmalOrderedWork.Config.GlobalConfig.Profiles.ExportProfile",
                    "Export / Save as"), 92f, 220f),
                UiPresetDialog.MeasureActionButtonWidth(AbysmalOrderedWorkText.T(
                    "AbysmalOrderedWork.Config.GlobalConfig.Profiles.Close", "Close"),
                    62f, 160f)
            };
            rowTwoWidths = cached;
            return cached;
        }

        public override void DoWindowContents(Rect inRect)
        {
            if (refreshPending)
            {
                refreshPending = false;
                RefreshProfiles();
            }
            Text.Font = GameFont.Small;
            string title = AbysmalOrderedWorkText.T(
                "AbysmalOrderedWork.Config.GlobalConfig.Profiles.Title", "Config profiles");
            string info = AbysmalOrderedWorkText.T(
                "AbysmalOrderedWork.Config.GlobalConfig.Profiles.Info",
                "Complete global configuration profiles (ModSettings, WorkType structure profiles and global libraries) in the fixed folder only; the current save and save-local libraries are never changed. Apply shows a review/diff first and asks for confirmation; structural WorkType changes apply after restart.");
            UiPresetDialog.DrawFrame(inRect, title, info, out Rect content);
            UiPresetDialog.HandleListKeys(entries.Count, ref selectedIndex);

            float footer = FooterHeight();
            Rect listRect = new Rect(content.x, content.y, content.width,
                Mathf.Max(0f, content.height - footer));
            GlobalConfigSnapshotEntry? toApply = null;
            if (entries.Count == 0)
            {
                UiPresetDialog.DrawEmptyState(listRect, AbysmalOrderedWorkText.T(
                    "AbysmalOrderedWork.Config.GlobalConfig.Profiles.Empty",
                    "No configuration profiles found in the fixed folder."));
            }
            else
            {
                List<GlobalConfigSnapshotEntry> current = entries;
                string hint = AbysmalOrderedWorkText.T(
                    "AbysmalOrderedWork.Config.GlobalConfig.Profiles.Hint",
                    "Click to select; double-click to review and apply.");
                UiScrollPane.Draw(listRect, ref scroll,
                    Mathf.Max(listRect.height,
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
                            string tooltip = GlobalConfigUi.EntryTooltip(entry)
                                + "\n" + hint;
                            PresetRowHit hit = UiPresetDialog.DrawPickerRow(row,
                                index, entry.Name,
                                GlobalConfigUi.SnapshotDetail(entry),
                                index == selectedIndex, tooltip, null, null);
                            if (hit.Kind == PresetRowHitKind.Select)
                            {
                                selectedIndex = index;
                            }
                            else if (hit.Kind == PresetRowHitKind.Activate)
                            {
                                selectedIndex = index;
                                toApply = entry;
                                break;
                            }
                        }
                    });
            }
            if (toApply != null)
            {
                ApplySelected();
                return;
            }

            Rect rowTwo = new Rect(content.x,
                content.yMax - PresetDialogMetrics.ActionRowHeight, content.width,
                PresetDialogMetrics.ActionRowHeight);
            Rect rowOne = new Rect(content.x,
                rowTwo.y - PresetDialogMetrics.Gap
                    - PresetDialogMetrics.ActionRowHeight,
                content.width, PresetDialogMetrics.ActionRowHeight);
            Rect infoRow = new Rect(content.x,
                rowOne.y - PresetDialogMetrics.Gap
                    - PresetDialogMetrics.MessageRowHeight,
                content.width, PresetDialogMetrics.MessageRowHeight);
            Rect noticeRow = new Rect(content.x,
                infoRow.y - PresetDialogMetrics.Gap
                    - PresetDialogMetrics.MessageRowHeight,
                content.width, PresetDialogMetrics.MessageRowHeight);
            Rect warningRow = new Rect(content.x,
                noticeRow.y - PresetDialogMetrics.Gap
                    - PresetDialogMetrics.MessageRowHeight,
                content.width, PresetDialogMetrics.MessageRowHeight);
            UiRestartNotice.Draw(warningRow,
                UiRestartNotice.WorkTypeStructureProfile);
            UiPresetDialog.DrawMessage(infoRow, info);
            string selectRequired = SelectRequiredText();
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
            int clickedOne = UiPresetDialog.DrawActionRow(rowOne, new[]
            {
                UiPresetDialog.Button(AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.Config.GlobalConfig.Profiles.SaveCurrent",
                        "Save current as profile"),
                    AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.Config.GlobalConfig.Profiles.SaveCurrentTip",
                        "Open the named export dialog prefilled to save the current global configuration as a new configuration profile in the fixed folder."),
                    true, null, RowOneWidths()[0]),
                UiPresetDialog.Button(AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.Config.GlobalConfig.Profiles.UpdateSelected",
                        "Update selected"),
                    hasSelection
                        ? AbysmalOrderedWorkText.T(
                            "AbysmalOrderedWork.Config.GlobalConfig.Profiles.UpdateSelectedTip",
                            "Overwrite the selected configuration profile with the current global configuration after confirmation; the previous slot content is kept as a backup.")
                        : selectRequired,
                    hasSelection, null, RowOneWidths()[1]),
                UiPresetDialog.Button(AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.Config.GlobalConfig.Profiles.ApplySelected",
                        "Apply / Load selected"),
                    hasSelection
                        ? AbysmalOrderedWorkText.T(
                            "AbysmalOrderedWork.Config.GlobalConfig.Profiles.ApplySelectedTip",
                            "Review the diff between the current global configuration and the selected profile, then apply it after destructive confirmation.")
                        : selectRequired,
                    hasSelection, null, RowOneWidths()[2]),
                UiPresetDialog.Button(AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.Config.GlobalConfig.Profiles.DeleteSelected",
                        "Delete selected"),
                    hasSelection
                        ? AbysmalOrderedWorkText.T(
                            "AbysmalOrderedWork.Config.GlobalConfig.Profiles.DeleteSelectedTip",
                            "Delete the selected configuration profile after a blocking confirmation; a recoverable copy is written to backups first.")
                        : selectRequired,
                    hasSelection, null, RowOneWidths()[3])
            });
            int clickedTwo = UiPresetDialog.DrawActionRow(rowTwo, new[]
            {
                UiPresetDialog.Button(AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.Config.GlobalConfig.Profiles.ImportProfile",
                        "Import profile"),
                    AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.Config.GlobalConfig.Profiles.ImportProfileTip",
                        "Choose a profile from the fixed folder and review/apply it through the same safe confirmation path."),
                    true, null, RowTwoWidths()[0]),
                UiPresetDialog.Button(AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.Config.GlobalConfig.Profiles.ExportProfile",
                        "Export / Save as"),
                    AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.Config.GlobalConfig.Profiles.ExportProfileTip",
                        "Export the current global configuration as a named .owconfig.json profile in the fixed folder."),
                    true, null, RowTwoWidths()[1]),
                UiPresetDialog.Button(AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.Config.GlobalConfig.Profiles.Close", "Close"),
                    AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.Config.GlobalConfig.Profiles.CloseTip",
                        "Close the configuration profile manager."),
                    true, null, RowTwoWidths()[2])
            });

            if (clickedOne == 0 || clickedTwo == 1)
            {
                SaveAsProfile();
            }
            else if (clickedOne == 1)
            {
                ConfirmUpdateSelected();
            }
            else if (clickedOne == 2)
            {
                ApplySelected();
            }
            else if (clickedOne == 3)
            {
                ConfirmDeleteSelected();
            }
            else if (clickedTwo == 0)
            {
                ImportProfile();
            }
            else if (clickedTwo == 2)
            {
                Close();
            }
        }

        private void RefreshProfiles()
        {
            string? selectedName = HasSelection ? entries[selectedIndex].Name : null;
            GlobalConfigListResult result = listSnapshots();
            if (result == null || !result.Success)
            {
                entries = new List<GlobalConfigSnapshotEntry>();
                selectedIndex = -1;
                notice = GlobalConfigUi.ErrorMessage(result == null
                    ? GlobalConfigCode.ListFailed
                    : result.ErrorCode);
                return;
            }
            entries = new List<GlobalConfigSnapshotEntry>(result.Entries);
            selectedIndex = -1;
            if (!string.IsNullOrEmpty(selectedName))
            {
                for (int index = 0; index < entries.Count; index++)
                {
                    if (string.Equals(entries[index].Name, selectedName,
                        StringComparison.Ordinal))
                    {
                        selectedIndex = index;
                        break;
                    }
                }
            }
            notice = "";
        }

        private bool TryGetSelected(out GlobalConfigSnapshotEntry? entry)
        {
            if (!HasSelection)
            {
                entry = null;
                return false;
            }
            entry = entries[selectedIndex];
            return true;
        }

        private void SaveAsProfile()
        {
            refreshPending = true;
            onSaveAs?.Invoke();
        }

        private void ConfirmUpdateSelected()
        {
            if (!TryGetSelected(out GlobalConfigSnapshotEntry? entry) || entry == null)
            {
                notice = SelectRequiredText();
                return;
            }
            GlobalConfigSnapshotEntry target = entry;
            Find.WindowStack.Add(new Dialog_GlobalConfigConfirm(
                AbysmalOrderedWorkText.T(
                    "AbysmalOrderedWork.Config.GlobalConfig.Profiles.UpdateConfirmTitle",
                    "Update configuration profile"),
                string.Format(AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.Config.GlobalConfig.Profiles.UpdateConfirmMessage",
                        "Overwrite configuration profile \"{0}\" with the current global configuration? The previous slot content is kept as a backup."),
                    target.Name),
                AbysmalOrderedWorkText.T(
                    "AbysmalOrderedWork.Config.GlobalConfig.Profiles.UpdateConfirmButton",
                    "Update profile"),
                delegate { UpdateSelected(target); }));
        }

        private void UpdateSelected(GlobalConfigSnapshotEntry entry)
        {
            bool success = onUpdate != null && onUpdate(entry);
            if (!success)
            {
                notice = GlobalConfigUi.ErrorMessage(GlobalConfigCode.ExportFailed);
                return;
            }
            RefreshProfiles();
            notice = string.Format(AbysmalOrderedWorkText.T(
                    "AbysmalOrderedWork.Config.GlobalConfig.Profiles.Updated",
                    "Updated configuration profile \"{0}\"."),
                entry.Name);
        }

        private void ApplySelected()
        {
            if (!TryGetSelected(out GlobalConfigSnapshotEntry? entry) || entry == null)
            {
                notice = SelectRequiredText();
                return;
            }
            if (!entry.Valid)
            {
                notice = GlobalConfigUi.ErrorMessage(
                    string.IsNullOrEmpty(entry.ErrorCode)
                        ? GlobalConfigCode.InvalidFormat
                        : entry.ErrorCode);
                Messages.Message(notice, MessageTypeDefOf.RejectInput, false);
                return;
            }
            onApply?.Invoke(entry);
        }

        private void ConfirmDeleteSelected()
        {
            if (!TryGetSelected(out GlobalConfigSnapshotEntry? entry) || entry == null)
            {
                notice = SelectRequiredText();
                return;
            }
            GlobalConfigSnapshotEntry target = entry;
            Find.WindowStack.Add(new Dialog_GlobalConfigConfirm(
                AbysmalOrderedWorkText.T(
                    "AbysmalOrderedWork.Config.GlobalConfig.Profiles.DeleteConfirmTitle",
                    "Delete configuration profile"),
                string.Format(AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.Config.GlobalConfig.Profiles.DeleteConfirmMessage",
                        "Delete configuration profile \"{0}\" from the fixed folder? A recoverable copy is written to backups first; the current save and its save-local libraries are never changed."),
                    target.Name),
                AbysmalOrderedWorkText.T(
                    "AbysmalOrderedWork.Config.GlobalConfig.Profiles.DeleteConfirmButton",
                    "Delete profile"),
                delegate { DeleteSelected(target); }));
        }

        private void DeleteSelected(GlobalConfigSnapshotEntry entry)
        {
            bool success = onDelete != null && onDelete(entry);
            if (!success)
            {
                notice = GlobalConfigUi.ErrorMessage(GlobalConfigCode.DeleteFailed);
                return;
            }
            RefreshProfiles();
            notice = string.Format(AbysmalOrderedWorkText.T(
                    "AbysmalOrderedWork.Config.GlobalConfig.Profiles.Deleted",
                    "Deleted configuration profile \"{0}\"."),
                entry.Name);
        }

        private void ImportProfile()
        {
            onImport?.Invoke();
        }
    }
}
