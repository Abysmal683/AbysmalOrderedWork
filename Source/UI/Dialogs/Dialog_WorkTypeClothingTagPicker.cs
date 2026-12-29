using System;
using System.Collections.Generic;
using AbysmalOrderedWork.Config;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Localization;
using AbysmalOrderedWork.UI.Layout;
using UnityEngine;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI
{
    /// <summary>
    /// Single-select picker of existing global library tags for the WorkType
    /// clothing compatibility template. Uses the shared picker rows/scroll and
    /// lists None first, then exact global names (plus a missing stored name as
    /// a warning row); there is no free-typed tag field and no footer actions.
    /// Clicking a row or pressing Enter chooses and closes; Esc/X closes unchanged.
    /// </summary>
    internal sealed class Dialog_WorkTypeClothingTagPicker : Window
    {
        private readonly string title;
        private readonly string noneLabel;
        private readonly string emptyText;
        private readonly string hintText;
        private readonly string? currentName;
        private readonly Action<string?> onPick;
        private List<WorkTypeClothingTagPickerOption> options =
            new List<WorkTypeClothingTagPickerOption>();
        private bool hasReadableGlobals;
        private int selectedIndex = -1;
        private Vector2 scroll;
        private bool initialSizeComputed;
        private Vector2 computedInitialSize;

        public Dialog_WorkTypeClothingTagPicker(string title, string noneLabel,
            string emptyText, string hintText, string? currentName,
            Action<string?> onPick)
        {
            this.title = title ?? "";
            this.noneLabel = noneLabel ?? "";
            this.emptyText = emptyText ?? "";
            this.hintText = hintText ?? "";
            this.currentName = currentName;
            this.onPick = onPick;
            doCloseX = true;
            doCloseButton = false;
            resizeable = false;
            draggable = true;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = false;
            closeOnCancel = true;
            doWindowBackground = true;
            drawShadow = true;
            RefreshLibrary();
        }

        public override Vector2 InitialSize
        {
            get
            {
                if (!initialSizeComputed)
                {
                    initialSizeComputed = true;
                    float maxLabelWidth = UiPresetDialog.MeasureTextWidth(NoneText());
                    for (int index = 0; index < options.Count; index++)
                    {
                        WorkTypeClothingTagPickerOption option = options[index];
                        if (option == null || option.IsNone)
                        {
                            continue;
                        }
                        maxLabelWidth = Mathf.Max(maxLabelWidth,
                            UiPresetDialog.MeasureTextWidth(option.TagName));
                    }
                    PresetDialogSize size = PresetDialogMetrics.PickerWindowSize(
                        options.Count,
                        PresetDialogMetrics.PickerRowWidth(maxLabelWidth, null),
                        false,
                        0f,
                        StandardMargin,
                        Verse.UI.screenWidth, Verse.UI.screenHeight);
                    computedInitialSize = new Vector2(size.Width, size.Height);
                }
                return computedInitialSize;
            }
        }

        public override void DoWindowContents(Rect inRect)
        {
            int rowCount = options.Count;
            if (UiPresetDialog.TryConsumeConfirm() && selectedIndex >= 0
                && selectedIndex < rowCount)
            {
                PickOption(selectedIndex);
                return;
            }

            Text.Font = GameFont.Small;
            UiPresetDialog.DrawFrame(inRect, title, null, out Rect content);
            UiPresetDialog.HandleListKeys(rowCount, ref selectedIndex);

            string noneText = NoneText();
            string? missingTip = null;
            int activatedIndex = -1;
            if (rowCount == 0)
            {
                UiPresetDialog.DrawEmptyState(content, emptyText);
            }
            else
            {
                List<WorkTypeClothingTagPickerOption> current = options;
                UiScrollPane.Draw(content, ref scroll,
                    Mathf.Max(content.height,
                        PresetDialogMetrics.ListContentHeight(current.Count)),
                    this, delegate(Rect view)
                    {
                        for (int index = 0; index < current.Count; index++)
                        {
                            WorkTypeClothingTagPickerOption option = current[index];
                            Rect row = new Rect(0f,
                                index * (PresetDialogMetrics.RowHeight
                                    + PresetDialogMetrics.RowGap),
                                view.width, PresetDialogMetrics.RowHeight);
                            string label = option.IsNone ? noneText : option.TagName;
                            string tooltip;
                            if (option.IsNone)
                            {
                                tooltip = label + "\n"
                                    + (!hasReadableGlobals
                                        && !string.IsNullOrEmpty(emptyText)
                                            ? emptyText
                                            : hintText);
                            }
                            else if (option.IsMissing)
                            {
                                if (missingTip == null)
                                {
                                    missingTip = AbysmalOrderedWorkText.T(
                                        "AbysmalOrderedWork.Config.Rules.WorkTypeClothing.MissingTagTip",
                                        WorkTypeClothingTagRules.MissingTagTooltipText);
                                }
                                tooltip = label + "\n" + missingTip + "\n" + hintText;
                            }
                            else
                            {
                                tooltip = label + "\n" + hintText;
                            }
                            PresetRowHit hit = UiPresetDialog.DrawPickerRow(row, index,
                                label, null, index == selectedIndex, tooltip, null, null);
                            if (hit.Kind == PresetRowHitKind.Select
                                || hit.Kind == PresetRowHitKind.Activate)
                            {
                                selectedIndex = index;
                                activatedIndex = index;
                                break;
                            }
                        }
                    });
            }
            if (activatedIndex >= 0)
            {
                PickOption(activatedIndex);
            }
        }

        private string NoneText()
        {
            return string.IsNullOrWhiteSpace(noneLabel)
                ? AbysmalOrderedWorkText.T("AbysmalOrderedWork.Config.Rules.WorkTypeClothing.None", "None")
                : noneLabel;
        }

        private void RefreshLibrary()
        {
            List<string> libraryNames = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (EquipmentSet set in EquipmentSetStore.LoadLibraryAll())
            {
                string name = (set?.Name ?? "").Trim();
                if (name.Length > 0 && seen.Add(name))
                {
                    libraryNames.Add(name);
                }
            }
            options = WorkTypeClothingTagRules.BuildPickerOptions(libraryNames, currentName);
            hasReadableGlobals = libraryNames.Count > 0;
            selectedIndex = WorkTypeClothingTagRules.InitialPickerSelection(
                options, currentName);
        }

        private void PickOption(int index)
        {
            if (index < 0 || index >= options.Count)
            {
                return;
            }
            Pick(WorkTypeClothingTagRules.ResolvePickerSelection(options, index));
        }

        private void Pick(string? tagName)
        {
            Action<string?> callback = onPick;
            Close();
            callback?.Invoke(tagName);
        }
    }
}
