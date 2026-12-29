using System;
using AbysmalOrderedWork.Localization;
using AbysmalOrderedWork.UI.Layout;
using UnityEngine;
using Verse;
using Abysmal.Framework.Localization;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI
{
    /// <summary>
    /// Optional import name prompt. Prefills the source name; blank keeps the
    /// backend default readable unique suffix on collision. Uses shared name
    /// validation with red border and disabled Import until valid.
    /// </summary>
    internal sealed class Dialog_EquipmentSetImportName : Window
    {
        private readonly Action<string?> onAccept;
        private string name;
        private SaveNameFieldState state;
        private string validationName = "";
        private bool stateInitialized;
        private string error = "";
        private bool initialSizeComputed;
        private Vector2 computedInitialSize;

        public Dialog_EquipmentSetImportName(string initialName, Action<string?> onAccept)
        {
            this.onAccept = onAccept;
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
                    string title = Title();
                    string message = AbysmalFrameworkText.T(
                        "Abysmal.Framework.Name.Error.Empty", "Enter a name.");
                    float maxText = Math.Max(
                        UiPresetDialog.MeasureTextWidth(title, GameFont.Medium),
                        UiPresetDialog.MeasureTextWidth(message));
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

            RefreshValidation();
            Text.Font = GameFont.Small;
            UiPresetDialog.DrawFrame(inRect, Title(), null, out Rect content);

            Rect fieldRow = new Rect(content.x, content.y, content.width,
                PresetDialogMetrics.SaveRowHeight);
            string hint = AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Import.NameTip",
                "Leave blank to use the source name with a readable unique suffix on collision.");
            string previousName = name;
            UiPresetDialog.DrawNameField(fieldRow, ref name,
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Editor.NameLabel", "Name"),
                PresetDialogMetrics.LabelColumnWidth, hint, invalid: !state.IsValid);
            if (!string.Equals(previousName, name, StringComparison.Ordinal))
            {
                error = "";
            }
            RefreshValidation();
            error = state.IsValid ? "" : UiNameField.ErrorMessage(state, "");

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
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.Cancel", "Cancel"),
                    null, true, null, PresetDialogMetrics.FooterButtonWidth),
                UiPresetDialog.Button(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Import.Action", "Import"),
                    null, state.IsValid, null, PresetDialogMetrics.FooterButtonWidth)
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

        private void RefreshValidation()
        {
            if (stateInitialized
                && string.Equals(validationName, name, StringComparison.Ordinal))
            {
                return;
            }
            validationName = name;
            stateInitialized = true;
            state = SaveNameFieldRules.Evaluate(name, null, allowEmpty: true);
        }

        private void Submit()
        {
            RefreshValidation();
            if (!state.IsValid)
            {
                error = UiNameField.ErrorMessage(state, "");
                UiNameField.ShowTemporaryNameError(error);
                return;
            }
            string? requestedName = string.IsNullOrEmpty(state.NormalizedName)
                ? null
                : state.NormalizedName;
            onAccept?.Invoke(requestedName);
            Close();
        }

        private static string Title()
        {
            return AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Import.Title",
                "Import equipment set");
        }
    }
}
