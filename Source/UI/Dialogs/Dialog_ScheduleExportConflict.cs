using System;
using AbysmalOrderedWork.Localization;
using AbysmalOrderedWork.UI.Layout;
using UnityEngine;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI
{
    /// <summary>
    /// Modal confirmation for a scheduler export collision: replaces the
    /// existing global schedule preset content keeping its global name and id,
    /// or cancels without mutation.
    /// </summary>
    internal sealed class Dialog_ScheduleExportConflict : Window
    {
        private readonly string conflictName;
        private readonly Action onConfirm;
        private bool initialSizeComputed;
        private Vector2 computedInitialSize;

        public Dialog_ScheduleExportConflict(string conflictName, Action onConfirm)
        {
            this.conflictName = conflictName ?? "";
            this.onConfirm = onConfirm;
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
                    string message = Message();
                    float maxText = Math.Max(
                        UiPresetDialog.MeasureTextWidth(title, GameFont.Medium),
                        UiPresetDialog.MeasureTextWidth(message));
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

        public override void DoWindowContents(Rect inRect)
        {
            if (UiPresetDialog.TryConsumeConfirm())
            {
                Confirm();
                return;
            }
            Text.Font = GameFont.Small;
            UiPresetDialog.DrawFrame(inRect, Title(), null, out Rect content);
            Rect messageRect = new Rect(content.x, content.y, content.width,
                PresetDialogMetrics.MessageRowHeight);
            UiPresetDialog.DrawMessage(messageRect, Message());
            Rect buttons = new Rect(content.x,
                content.yMax - PresetDialogMetrics.ActionRowHeight, content.width,
                PresetDialogMetrics.ActionRowHeight);
            int clicked = UiPresetDialog.DrawActionRow(buttons, new[]
            {
                UiPresetDialog.Button(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.Cancel", "Cancel"),
                    null, true, null, PresetDialogMetrics.FooterButtonWidth),
                UiPresetDialog.Button(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Schedule.Export.ConflictConfirmButton",
                        "Replace content"),
                    null, true, UiColors.ConfirmDanger, 128f)
            });
            if (clicked == 0)
            {
                Close();
            }
            else if (clicked == 1)
            {
                Confirm();
            }
        }

        private void Confirm()
        {
            Action callback = onConfirm;
            Close();
            callback?.Invoke();
        }

        private static string Title()
        {
            return AbysmalOrderedWorkText.T("AbysmalOrderedWork.Schedule.Export.ConflictTitle",
                "Replace global schedule preset");
        }

        private string Message()
        {
            return string.Format(AbysmalOrderedWorkText.T(
                "AbysmalOrderedWork.Schedule.Export.ConflictMessage",
                "A global schedule preset named \"{0}\" already exists. Replace its content? Its global name and id stay the same."),
                conflictName);
        }
    }
}
