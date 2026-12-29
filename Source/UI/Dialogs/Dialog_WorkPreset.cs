using System;
using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.Config;
using AbysmalOrderedWork.Localization;
using AbysmalOrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI
{
    /// <summary>
    /// Save/load list for named Work presets. Saving captures the current WorkType
    /// and WorkGiver order; loading replaces the pawn's Work policy immediately.
    /// </summary>
    public sealed class Dialog_WorkPreset : Window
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
        private readonly Func<WorkPreset>? capture;
        private readonly Action<WorkPreset>? apply;
        private List<WorkPreset> presets;
        private string presetName = "";
        private WorkPreset? pendingDelete;
        private int selectedIndex = -1;
        private bool closeAfterSave;
        private Vector2 scroll;
        private bool initialSizeComputed;
        private Vector2 computedInitialSize;

        public Dialog_WorkPreset(bool loadMode, Func<WorkPreset>? capture, Action<WorkPreset>? apply,
            string? initialName = null)
        {
            this.loadMode = loadMode;
            this.capture = capture;
            this.apply = apply;
            presetName = initialName ?? "";
            presets = WorkPresetStore.List();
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
                ? AbysmalOrderedWorkText.T("AbysmalOrderedWork.Presets.LoadWork", "Load Work preset")
                : AbysmalOrderedWorkText.T("AbysmalOrderedWork.Presets.SaveWork", "Save Work preset");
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

            WorkPreset? toLoad = null;
            string? toOverwrite = null;
            WorkPreset? toDelete = null;
            if (presets.Count == 0)
            {
                UiPresetDialog.DrawEmptyState(listRect,
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Presets.Empty", "No saved presets."));
            }
            else
            {
                List<WorkPreset> current = presets;
                UiScrollPane.Draw(listRect, ref scroll,
                    Mathf.Max(listRect.height, PresetDialogMetrics.ListContentHeight(current.Count)),
                    this, delegate(Rect view)
                    {
                        for (int i = 0; i < current.Count; i++)
                        {
                            WorkPreset preset = current[i];
                            Rect row = new Rect(0f,
                                i * (PresetDialogMetrics.RowHeight + PresetDialogMetrics.RowGap),
                                view.width, PresetDialogMetrics.RowHeight);
                            string detail = string.IsNullOrWhiteSpace(preset.CreatedUtc)
                                ? AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.Unknown", "unknown")
                                : preset.CreatedUtc;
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
                    WorkPreset deleting = pendingDelete;
                    if (AbysmalOrderedWorkMod.SafeUiAction(
                        delegate { WorkPresetStore.Delete(deleting.Name); }, "Delete work preset"))
                    {
                        pendingDelete = null;
                        selectedIndex = -1;
                        presets = WorkPresetStore.List();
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
                    UiPresetDialog.Button(AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.Save", "Save"),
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

        private void SaveAs(string name)
        {
            if (string.IsNullOrWhiteSpace(name) || capture == null)
            {
                return;
            }
            WorkPreset preset = capture();
            if (preset == null)
            {
                return;
            }
            preset.Name = name.Trim();
            preset.CreatedUtc = DateTime.UtcNow.ToString("o");
            if (WorkPresetStore.Save(preset))
            {
                Messages.Message(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Presets.WorkSavedPrefix", "Work preset saved: ")
                        + preset.Name, MessageTypeDefOf.TaskCompletion, false);
                presets = WorkPresetStore.List();
                closeAfterSave = true;
            }
        }

        private void Load(WorkPreset preset)
        {
            if (preset == null || apply == null)
            {
                return;
            }
            apply(preset);
            Messages.Message(
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Presets.WorkAppliedPrefix", "Work preset applied: ")
                    + preset.Name, MessageTypeDefOf.TaskCompletion, false);
            Close();
        }
    }
}
