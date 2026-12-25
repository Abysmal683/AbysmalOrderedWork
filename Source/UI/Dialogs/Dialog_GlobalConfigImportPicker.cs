using System;
using System.Collections.Generic;
using OrderedWork.Core;
using OrderedWork.Localization;
using OrderedWork.UI.Layout;
using UnityEngine;
using Verse;

namespace OrderedWork.UI
{
    /// <summary>
    /// Footer-free modal single-select picker listing every global config
    /// snapshot found in the fixed folder (valid and invalid, with metadata).
    /// Single click or Enter chooses, Esc/X closes; selecting an invalid or
    /// unreadable entry invokes the diagnostic callback and aborts with no
    /// state change while keeping the picker open.
    /// </summary>
    internal sealed class Dialog_GlobalConfigImportPicker : Window
    {
        private readonly string title;
        private readonly string folderPath;
        private readonly List<GlobalConfigSnapshotEntry> entries;
        private readonly Action<GlobalConfigSnapshotEntry> onPick;
        private readonly Action<GlobalConfigSnapshotEntry> onInvalid;
        private int selectedIndex = -1;
        private Vector2 scroll;
        private bool sizeComputed;
        private Vector2 computedSize;

        public Dialog_GlobalConfigImportPicker(string title, string folderPath,
            IReadOnlyList<GlobalConfigSnapshotEntry>? entries,
            Action<GlobalConfigSnapshotEntry> onPick,
            Action<GlobalConfigSnapshotEntry> onInvalid)
        {
            this.title = title ?? "";
            this.folderPath = folderPath ?? "";
            this.entries = entries == null
                ? new List<GlobalConfigSnapshotEntry>()
                : new List<GlobalConfigSnapshotEntry>(entries);
            this.onPick = onPick;
            this.onInvalid = onInvalid;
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
                    float maxLabelWidth = UiPresetDialog.MeasureTextWidth(title,
                        GameFont.Medium);
                    for (int index = 0; index < entries.Count; index++)
                    {
                        GlobalConfigSnapshotEntry entry = entries[index];
                        string text = entry.Name + " · "
                            + (entry.Valid
                                ? GlobalConfigUi.SnapshotDetail(entry)
                                : GlobalConfigUi.InvalidRowLabel(entry));
                        maxLabelWidth = Math.Max(maxLabelWidth,
                            UiPresetDialog.MeasureTextWidth(text));
                    }
                    PresetDialogSize size = PresetDialogMetrics.PickerWindowSize(
                        entries.Count,
                        PresetDialogMetrics.PickerRowWidth(maxLabelWidth, null),
                        false, 0f, StandardMargin, Verse.UI.screenWidth,
                        Verse.UI.screenHeight);
                    computedSize = new Vector2(size.Width, size.Height);
                }
                return computedSize;
            }
        }

        public override void DoWindowContents(Rect inRect)
        {
            if (UiPresetDialog.TryConsumeConfirm())
            {
                Activate(selectedIndex);
                return;
            }

            Text.Font = GameFont.Small;
            string folderHint = string.Format(OrderedWorkText.T(
                    "OrderedWork.Config.GlobalConfig.ImportPicker.FolderHint",
                    "Files in {0} (*.owconfig.json). Invalid files are marked and abort import without changes."),
                folderPath);
            UiPresetDialog.DrawFrame(inRect, title, folderHint, out Rect content);
            UiPresetDialog.HandleListKeys(entries.Count, ref selectedIndex);

            if (entries.Count == 0)
            {
                UiPresetDialog.DrawEmptyState(content, string.Format(OrderedWorkText.T(
                        "OrderedWork.Config.GlobalConfig.ImportPicker.Empty",
                        "No global config snapshots found in {0}."),
                    folderPath));
                return;
            }

            selectedIndex = selectedIndex < 0 || selectedIndex >= entries.Count
                ? -1
                : selectedIndex;
            GlobalConfigSnapshotEntry? chosen = null;
            bool chosenValid = false;
            List<GlobalConfigSnapshotEntry> current = entries;
            UiScrollPane.Draw(content, ref scroll,
                Mathf.Max(content.height,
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
                        string detail = entry.Valid
                            ? GlobalConfigUi.SnapshotDetail(entry)
                            : GlobalConfigUi.InvalidRowLabel(entry);
                        PresetRowHit hit = UiPresetDialog.DrawPickerRow(row, index,
                            entry.Name, detail, index == selectedIndex,
                            GlobalConfigUi.ImportTooltip(entry), null, null);
                        if (hit.Kind == PresetRowHitKind.Select
                            || hit.Kind == PresetRowHitKind.Activate)
                        {
                            selectedIndex = index;
                            chosen = entry;
                            chosenValid = entry.Valid;
                            break;
                        }
                    }
                });
            if (chosen != null)
            {
                if (chosenValid)
                {
                    Pick(chosen);
                }
                else
                {
                    onInvalid?.Invoke(chosen);
                }
            }
        }

        private void Activate(int index)
        {
            if (index < 0 || index >= entries.Count)
            {
                return;
            }
            GlobalConfigSnapshotEntry entry = entries[index];
            if (!entry.Valid)
            {
                onInvalid?.Invoke(entry);
                return;
            }
            Pick(entry);
        }

        private void Pick(GlobalConfigSnapshotEntry entry)
        {
            Action<GlobalConfigSnapshotEntry> callback = onPick;
            Close();
            callback?.Invoke(entry);
        }
    }
}
