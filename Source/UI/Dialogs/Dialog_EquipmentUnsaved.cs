using System;
using AbysmalOrderedWork.Localization;
using AbysmalOrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;

namespace AbysmalOrderedWork.UI
{
    internal sealed class Dialog_EquipmentUnsaved : Window
    {
        private readonly Func<bool> save;
        private readonly Action discard;
        private readonly Action cancel;
        private readonly Action completed;
        private bool initialSizeComputed;
        private Vector2 computedInitialSize;

        public Dialog_EquipmentUnsaved(Func<bool> save, Action discard, Action cancel, Action completed)
        {
            this.save = save;
            this.discard = discard;
            this.cancel = cancel;
            this.completed = completed;
            doCloseX = false;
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
                    string title = AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Editor.UnsavedTitle",
                        "Unsaved changes");
                    string hint = AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Editor.UnsavedHint",
                        "Save this set, discard the changes, or cancel.");
                    float maxText = Math.Max(
                        UiPresetDialog.MeasureTextWidth(title, GameFont.Medium),
                        UiPresetDialog.MeasureTextWidth(hint));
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

        public override bool OnCloseRequest()
        {
            cancel?.Invoke();
            return true;
        }

        public override void DoWindowContents(Rect inRect)
        {
            if (UiPresetDialog.TryConsumeConfirm())
            {
                ConfirmSave();
                return;
            }

            Text.Font = GameFont.Small;
            UiPresetDialog.DrawFrame(inRect,
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Editor.UnsavedTitle", "Unsaved changes"),
                null, out Rect content);
            Rect hintRect = new Rect(content.x, content.y, content.width,
                PresetDialogMetrics.MessageRowHeight);
            UiPresetDialog.DrawMessage(hintRect,
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Editor.UnsavedHint",
                    "Save this set, discard the changes, or cancel."));

            Rect buttons = new Rect(content.x,
                content.yMax - PresetDialogMetrics.ActionRowHeight, content.width,
                PresetDialogMetrics.ActionRowHeight);
            int clicked = UiPresetDialog.DrawActionRow(buttons, new[]
            {
                UiPresetDialog.Button(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.Cancel", "Cancel"),
                    null, true, null, PresetDialogMetrics.FooterButtonWidth),
                UiPresetDialog.Button(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Editor.Discard", "Discard"),
                    null, true, null, PresetDialogMetrics.FooterButtonWidth),
                UiPresetDialog.Button(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.Save", "Save"),
                    null, true, null, PresetDialogMetrics.FooterButtonWidth)
            });
            if (clicked == 0)
            {
                cancel?.Invoke();
                Close();
            }
            else if (clicked == 1)
            {
                discard?.Invoke();
                completed?.Invoke();
                Close();
            }
            else if (clicked == 2)
            {
                ConfirmSave();
            }
        }

        private void ConfirmSave()
        {
            if (save != null && save())
            {
                completed?.Invoke();
                Close();
            }
        }
    }
}
