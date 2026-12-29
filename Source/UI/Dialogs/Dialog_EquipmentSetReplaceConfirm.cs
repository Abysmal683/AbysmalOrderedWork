using System;
using AbysmalOrderedWork.Localization;
using AbysmalOrderedWork.UI.Layout;
using UnityEngine;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI
{
    /// <summary>
    /// Destructive modal confirmation for Import & Replace: names the local
    /// target and the global source and blocks background input before applying.
    /// </summary>
    internal sealed class Dialog_EquipmentSetReplaceConfirm : Window
    {
        private readonly string targetName;
        private readonly string sourceName;
        private readonly Action onConfirm;
        private readonly bool updateGlobal;
        private bool initialSizeComputed;
        private Vector2 computedInitialSize;

        public Dialog_EquipmentSetReplaceConfirm(string targetName, string sourceName,
            Action onConfirm) : this(targetName, sourceName, onConfirm, false)
        {
        }

        public Dialog_EquipmentSetReplaceConfirm(string targetName, Action onConfirm)
            : this(targetName, "", onConfirm, true)
        {
        }

        private Dialog_EquipmentSetReplaceConfirm(string targetName, string sourceName,
            Action onConfirm, bool updateGlobal)
        {
            this.targetName = targetName ?? "";
            this.sourceName = sourceName ?? "";
            this.onConfirm = onConfirm;
            this.updateGlobal = updateGlobal;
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
                    updateGlobal
                        ? AbysmalOrderedWorkText.T(
                            "AbysmalOrderedWork.Equipment.Export.UpdateGlobalConfirmButton",
                            "Update global")
                        : AbysmalOrderedWorkText.T(
                            "AbysmalOrderedWork.Equipment.Import.ReplaceConfirmButton",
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

        private string Title()
        {
            return updateGlobal
                ? AbysmalOrderedWorkText.T(
                    "AbysmalOrderedWork.Equipment.Export.UpdateGlobalConfirmTitle",
                    "Update global tag")
                : AbysmalOrderedWorkText.T(
                    "AbysmalOrderedWork.Equipment.Import.ReplaceConfirmTitle",
                    "Replace local tag content");
        }

        private string Message()
        {
            if (updateGlobal)
            {
                return string.Format(AbysmalOrderedWorkText.T(
                    "AbysmalOrderedWork.Equipment.Export.UpdateGlobalConfirmMessage",
                    "Replace the content of global tag \"{0}\" with the current equipment set? The global tag keeps its name and id, and the current save is not changed."),
                    targetName);
            }
            return string.Format(AbysmalOrderedWorkText.T(
                "AbysmalOrderedWork.Equipment.Import.ReplaceConfirmMessage",
                "Replace the content of local tag \"{0}\" with the content of global tag \"{1}\"? The local tag keeps its name and id. Pawns and WorkTypes linked to it will resolve the imported content immediately."),
                targetName, sourceName);
        }
    }
}
