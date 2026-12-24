using System;
using System.Collections.Generic;
using System.Linq;
using OrderedWork.Config;
using OrderedWork.Localization;
using OrderedWork.Services;
using OrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;

namespace OrderedWork.UI
{
    /// <summary>
    /// Schedule preset list. Load sanitizes the preset and applies all 24 hours to
    /// the pawn timetable immediately; save captures the current live timetable.
    /// </summary>
    public sealed class Dialog_SchedulePreset : Window
    {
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

        public Dialog_SchedulePreset(bool loadMode, Func<SchedulePreset>? capture,
            Action<SchedulePreset>? onLoad, string? initialName = null)
        {
            this.loadMode = loadMode;
            this.capture = capture;
            this.onLoad = onLoad;
            presetName = initialName ?? "";
            presets = SchedulePresetStore.LoadAll();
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
                        presets.Count,
                        PresetDialogMetrics.PickerRowWidth(
                            UiPresetDialog.MeasureMaxLabelWidth(
                                presets.Select(preset => preset.Name)),
                            loadMode ? LoadActions : SaveActions),
                        false,
                        loadMode ? 0f : PresetDialogMetrics.SaveRowHeight,
                        StandardMargin,
                        Verse.UI.screenWidth, Verse.UI.screenHeight);
                    computedInitialSize = new Vector2(size.Width, size.Height);
                }
                return computedInitialSize;
            }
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
                ? OrderedWorkText.T("OrderedWork.Presets.LoadSchedule", "Load schedule preset")
                : OrderedWorkText.T("OrderedWork.Presets.SaveSchedule", "Save schedule preset");
            UiPresetDialog.DrawFrame(inRect, title, null, out Rect content);
            if (loadMode)
            {
                UiPresetDialog.HandleListKeys(presets.Count, ref selectedIndex);
            }

            float footerHeight = pendingDelete != null
                ? PresetDialogMetrics.ConfirmBarHeight + PresetDialogMetrics.Gap
                : (!loadMode ? PresetDialogMetrics.SaveRowHeight + PresetDialogMetrics.Gap : 0f);
            Rect listRect = new Rect(content.x, content.y, content.width,
                Mathf.Max(0f, content.height - footerHeight));

            SchedulePreset? toLoad = null;
            string? toOverwrite = null;
            SchedulePreset? toDelete = null;
            if (presets.Count == 0)
            {
                UiPresetDialog.DrawEmptyState(listRect,
                    OrderedWorkText.T("OrderedWork.Presets.Empty", "No saved presets."));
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
                                ? OrderedWorkText.T("OrderedWork.Common.Unknown", "unknown")
                                : preset.ModifiedUtc;
                            bool selected = loadMode
                                ? i == selectedIndex
                                : string.Equals(preset.Name, (presetName ?? "").Trim(),
                                    StringComparison.OrdinalIgnoreCase);
                            string hint = loadMode
                                ? OrderedWorkText.T("OrderedWork.Presets.LoadRowHint",
                                    "Click to select; double-click or Load to apply.")
                                : OrderedWorkText.T("OrderedWork.Presets.SaveRowHint",
                                    "Click to use this name; double-click or Overwrite to replace it.");
                            string tooltip = preset.Name + "\n" + detail + "\n" + hint;
                            PresetRowButton[] buttons = loadMode
                                ? new[]
                                {
                                    UiPresetDialog.RowButton(PresetRowAction.Load,
                                        OrderedWorkText.T("OrderedWork.Common.Load", "Load"), hint),
                                    UiPresetDialog.RowButton(PresetRowAction.Delete,
                                        OrderedWorkText.T("OrderedWork.Common.Delete", "Delete"))
                                }
                                : new[]
                                {
                                    UiPresetDialog.RowButton(PresetRowAction.Overwrite,
                                        OrderedWorkText.T("OrderedWork.Common.Overwrite", "Overwrite"), hint),
                                    UiPresetDialog.RowButton(PresetRowAction.Delete,
                                        OrderedWorkText.T("OrderedWork.Common.Delete", "Delete"))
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
                    OrderedWorkText.T("OrderedWork.Presets.DeleteConfirmName", "Delete '{0}'?"),
                    pendingDelete.Name);
                UiPresetDialog.DrawConfirmBar(confirmRect, message,
                    OrderedWorkText.T("OrderedWork.Common.ConfirmDelete", "Confirm delete"),
                    OrderedWorkText.T("OrderedWork.Common.Cancel", "Cancel"),
                    out bool confirmed, out bool cancelled);
                if (confirmed)
                {
                    SchedulePreset deleting = pendingDelete;
                    if (OrderedWorkMod.SafeUiAction(
                        delegate { SchedulePresetStore.Delete(deleting.Id); }, "Delete schedule preset"))
                    {
                        pendingDelete = null;
                        selectedIndex = -1;
                        presets = SchedulePresetStore.LoadAll();
                    }
                }
                else if (cancelled)
                {
                    pendingDelete = null;
                }
                return;
            }

            if (!loadMode)
            {
                Rect saveRect = new Rect(content.x,
                    content.yMax - PresetDialogMetrics.SaveRowHeight, content.width,
                    PresetDialogMetrics.SaveRowHeight);
                bool canSave = !string.IsNullOrWhiteSpace(presetName);
                bool clicked = UiPresetDialog.DrawSaveRow(saveRect, ref presetName, null, 0f, null,
                    UiPresetDialog.Button(OrderedWorkText.T("OrderedWork.Common.Save", "Save"),
                        null, canSave));
                if (clicked)
                {
                    SaveAs(presetName);
                }
            }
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
                OrderedWorkText.T("OrderedWork.Presets.ScheduleLoadedPrefix", "Schedule preset applied: ")
                    + preset.Name, MessageTypeDefOf.TaskCompletion, false);
            Close();
        }

        private void SaveAs(string name)
        {
            if (string.IsNullOrWhiteSpace(name) || capture == null)
            {
                return;
            }
            SchedulePreset preset = capture();
            if (preset == null)
            {
                return;
            }
            SchedulePolicyResolver.SanitizePreset(preset);
            preset.Name = name.Trim();
            if (SchedulePresetStore.Save(preset))
            {
                Messages.Message(
                    OrderedWorkText.T("OrderedWork.Presets.ScheduleSavedPrefix", "Schedule preset saved: ")
                        + preset.Name, MessageTypeDefOf.TaskCompletion, false);
                presets = SchedulePresetStore.LoadAll();
                closeAfterSave = true;
            }
        }
    }
}
