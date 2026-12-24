using System;
using System.Collections.Generic;
using OrderedWork.Config;
using OrderedWork.Core;
using OrderedWork.Localization;
using OrderedWork.UI.Layout;
using UnityEngine;
using Verse;

namespace OrderedWork.UI
{
    /// <summary>
    /// Single-select picker of existing global library tags for the WorkType
    /// clothing compatibility template. Lists exact global names only and offers
    /// None/Clear; there is no free-typed tag field.
    /// </summary>
    internal sealed class Dialog_WorkTypeClothingTagPicker : Window
    {
        private readonly string title;
        private readonly string noneLabel;
        private readonly string selectLabel;
        private readonly string emptyText;
        private readonly string hintText;
        private readonly string? currentName;
        private readonly Action<string?> onPick;
        private List<string> names = new List<string>();
        private int selectedIndex = -1;
        private Vector2 scroll;
        private bool initialSizeComputed;
        private Vector2 computedInitialSize;

        public Dialog_WorkTypeClothingTagPicker(string title, string noneLabel,
            string selectLabel, string emptyText, string hintText, string? currentName,
            Action<string?> onPick)
        {
            this.title = title ?? "";
            this.noneLabel = noneLabel ?? "";
            this.selectLabel = selectLabel ?? "";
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
                    PresetDialogSize size = PresetDialogMetrics.PickerWindowSize(
                        names.Count,
                        PresetDialogMetrics.PickerRowWidth(
                            UiPresetDialog.MeasureMaxLabelWidth(names), null),
                        false,
                        PresetDialogMetrics.ActionRowHeight,
                        StandardMargin,
                        Verse.UI.screenWidth, Verse.UI.screenHeight);
                    computedInitialSize = new Vector2(size.Width, size.Height);
                }
                return computedInitialSize;
            }
        }

        public override void DoWindowContents(Rect inRect)
        {
            if (UiPresetDialog.TryConsumeConfirm() && selectedIndex >= 0
                && selectedIndex < names.Count)
            {
                Pick(names[selectedIndex]);
                return;
            }

            Text.Font = GameFont.Small;
            UiPresetDialog.DrawFrame(inRect, title, null, out Rect content);
            UiPresetDialog.HandleListKeys(names.Count, ref selectedIndex);

            Rect listRect = new Rect(content.x, content.y, content.width,
                Mathf.Max(0f, content.height - PresetDialogMetrics.ActionRowHeight));
            string? activated = null;
            if (names.Count == 0)
            {
                UiPresetDialog.DrawEmptyState(listRect, emptyText);
            }
            else
            {
                List<string> current = names;
                UiScrollPane.Draw(listRect, ref scroll,
                    Mathf.Max(listRect.height,
                        PresetDialogMetrics.ListContentHeight(current.Count)),
                    this, delegate(Rect view)
                    {
                        for (int index = 0; index < current.Count; index++)
                        {
                            string name = current[index];
                            Rect row = new Rect(0f,
                                index * (PresetDialogMetrics.RowHeight + PresetDialogMetrics.RowGap),
                                view.width, PresetDialogMetrics.RowHeight);
                            string tooltip = name + "\n" + hintText;
                            PresetRowHit hit = UiPresetDialog.DrawPickerRow(row, index,
                                name, null, index == selectedIndex, tooltip, null, null);
                            if (hit.Kind == PresetRowHitKind.Select)
                            {
                                selectedIndex = index;
                            }
                            else if (hit.Kind == PresetRowHitKind.Activate)
                            {
                                activated = name;
                                break;
                            }
                        }
                    });
            }
            if (activated != null)
            {
                Pick(activated);
                return;
            }

            Rect buttons = new Rect(content.x,
                content.yMax - PresetDialogMetrics.ActionRowHeight, content.width,
                PresetDialogMetrics.ActionRowHeight);
            bool canSelect = selectedIndex >= 0 && selectedIndex < names.Count;
            string noneText = string.IsNullOrWhiteSpace(noneLabel)
                ? OrderedWorkText.T("OrderedWork.Config.Rules.WorkTypeClothing.None", "None")
                : noneLabel;
            string selectText = string.IsNullOrWhiteSpace(selectLabel)
                ? OrderedWorkText.T("OrderedWork.Config.Rules.WorkTypeClothing.Select", "Select")
                : selectLabel;
            int clicked = UiPresetDialog.DrawActionRow(buttons, new[]
            {
                UiPresetDialog.Button(OrderedWorkText.T("OrderedWork.Common.Cancel",
                    "Cancel"), null, true, null, PresetDialogMetrics.FooterButtonWidth),
                UiPresetDialog.Button(noneText, null, true, null,
                    PresetDialogMetrics.FooterButtonWidth),
                UiPresetDialog.Button(selectText, null, canSelect, null,
                    PresetDialogMetrics.FooterButtonWidth)
            });
            if (clicked == 0)
            {
                Close();
            }
            else if (clicked == 1)
            {
                Pick(null);
            }
            else if (clicked == 2 && canSelect)
            {
                Pick(names[selectedIndex]);
            }
        }

        private void RefreshLibrary()
        {
            names = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (EquipmentSet set in EquipmentSetStore.LoadLibraryAll())
            {
                string name = (set?.Name ?? "").Trim();
                if (name.Length > 0 && seen.Add(name))
                {
                    names.Add(name);
                }
            }
            selectedIndex = -1;
            if (!string.IsNullOrWhiteSpace(currentName)
                && !seen.Contains((currentName ?? "").Trim()))
            {
                selectedIndex = -1;
            }
        }

        private void Pick(string? tagName)
        {
            Action<string?> callback = onPick;
            Close();
            callback?.Invoke(tagName);
        }
    }
}
