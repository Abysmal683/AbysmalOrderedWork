using System;
using OrderedWork.Localization;
using OrderedWork.UI.Layout;
using UnityEngine;
using Verse;

namespace OrderedWork.UI
{
    /// <summary>
    /// Blocking destructive confirmation for global config export overwrite and
    /// import. Stops background input and runs the confirmed action only after
    /// the player accepts the warning.
    /// </summary>
    internal sealed class Dialog_GlobalConfigConfirm : Window
    {
        private readonly string title;
        private readonly string message;
        private readonly string confirmLabel;
        private readonly Action onConfirm;
        private bool sizeComputed;
        private Vector2 computedSize;

        public Dialog_GlobalConfigConfirm(string title, string message,
            string confirmLabel, Action onConfirm)
        {
            this.title = title ?? "";
            this.message = message ?? "";
            this.confirmLabel = confirmLabel ?? "";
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
                if (!sizeComputed)
                {
                    sizeComputed = true;
                    float maxText = Math.Max(
                        UiPresetDialog.MeasureTextWidth(title, GameFont.Medium),
                        UiPresetDialog.MeasureTextWidth(confirmLabel));
                    float contentHeight = PresetDialogMetrics.MessageRowHeight * 2f
                        + PresetDialogMetrics.Gap
                        + PresetDialogMetrics.ActionRowHeight;
                    PresetDialogSize size = PresetDialogMetrics.PromptWindowSize(
                        maxText, contentHeight, StandardMargin, Verse.UI.screenWidth,
                        screenHeight: Verse.UI.screenHeight);
                    computedSize = new Vector2(size.Width, size.Height);
                }
                return computedSize;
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
            UiPresetDialog.DrawFrame(inRect, title, null, out Rect content);
            Rect messageRect = new Rect(content.x, content.y, content.width,
                PresetDialogMetrics.MessageRowHeight * 2f);
            Widgets.Label(messageRect, message);
            TooltipHandler.TipRegion(messageRect, message);
            Rect buttons = new Rect(content.x,
                content.yMax - PresetDialogMetrics.ActionRowHeight, content.width,
                PresetDialogMetrics.ActionRowHeight);
            int clicked = UiPresetDialog.DrawActionRow(buttons, new[]
            {
                UiPresetDialog.Button(
                    OrderedWorkText.T("OrderedWork.Common.Cancel", "Cancel"),
                    null, true, null, PresetDialogMetrics.FooterButtonWidth),
                UiPresetDialog.Button(confirmLabel, null, true, UiColors.ConfirmDanger,
                    168f)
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
    }
}
