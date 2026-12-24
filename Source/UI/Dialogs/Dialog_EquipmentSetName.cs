using System;
using OrderedWork.Localization;
using OrderedWork.UI.Layout;
using UnityEngine;
using Verse;

namespace OrderedWork.UI
{
    /// <summary>
    /// Name-only dialog for New and Save As. Names never edit inline in the editor.
    /// </summary>
    public sealed class Dialog_EquipmentSetName : Window
    {
        private readonly string title;
        private readonly Action<string> onAccept;
        private readonly Func<string, bool> isUnique;
        private string name;
        private string error = "";
        private bool initialSizeComputed;
        private Vector2 computedInitialSize;

        public Dialog_EquipmentSetName(string title, string initialName, Action<string> onAccept,
            Func<string, bool> isUnique)
        {
            this.title = title ?? "";
            this.onAccept = onAccept;
            this.isUnique = isUnique;
            name = initialName ?? "";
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
                    string errorText = OrderedWorkText.T("OrderedWork.Equipment.Editor.NameExists",
                        "That name already exists.");
                    float maxText = Math.Max(
                        UiPresetDialog.MeasureTextWidth(title, GameFont.Medium),
                        UiPresetDialog.MeasureTextWidth(errorText));
                    float contentHeight = PresetDialogMetrics.SaveRowHeight
                        + PresetDialogMetrics.Gap + PresetDialogMetrics.ErrorRowHeight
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
                Submit();
                return;
            }

            Text.Font = GameFont.Small;
            UiPresetDialog.DrawFrame(inRect, title, null, out Rect content);

            Rect fieldRow = new Rect(content.x, content.y, content.width,
                PresetDialogMetrics.SaveRowHeight);
            string previousName = name;
            UiPresetDialog.DrawNameField(fieldRow, ref name,
                OrderedWorkText.T("OrderedWork.Equipment.Editor.NameLabel", "Name"),
                PresetDialogMetrics.LabelColumnWidth);
            if (!string.Equals(previousName, name, StringComparison.Ordinal))
            {
                error = "";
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

            Rect buttons = new Rect(content.x,
                content.yMax - PresetDialogMetrics.ActionRowHeight, content.width,
                PresetDialogMetrics.ActionRowHeight);
            int clicked = UiPresetDialog.DrawActionRow(buttons, new[]
            {
                UiPresetDialog.Button(
                    OrderedWorkText.T("OrderedWork.Common.Cancel", "Cancel"),
                    null, true, null, PresetDialogMetrics.FooterButtonWidth),
                UiPresetDialog.Button(
                    OrderedWorkText.T("OrderedWork.Common.Save", "Save"),
                    null, !string.IsNullOrWhiteSpace(name), null, PresetDialogMetrics.FooterButtonWidth)
            });
            if (clicked == 0)
            {
                Close();
            }
            else if (clicked == 1)
            {
                Submit();
            }
        }

        private void Submit()
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return;
            }
            string trimmed = name.Trim();
            if (!isUnique(trimmed))
            {
                error = OrderedWorkText.T("OrderedWork.Equipment.Editor.NameExists",
                    "That name already exists.");
                return;
            }
            onAccept(trimmed);
            Close();
        }
    }
}
