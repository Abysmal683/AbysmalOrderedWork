using System;
using System.Collections.Generic;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Localization;
using AbysmalOrderedWork.UI.Layout;
using UnityEngine;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI
{
    /// <summary>
    /// Blocking destructive review/confirmation for the approved outside-save
    /// global cleanup. Names the fixed targets, backup folder policy, counts
    /// and that saves/vanilla/other mods are never touched before running the
    /// supplied confirmed action through an explicit Cancel/Confirm action row.
    /// </summary>
    internal sealed class Dialog_GlobalCleanupConfirm : Window
    {
        private readonly string title;
        private readonly string message;
        private readonly string confirmLabel;
        private readonly Action onConfirm;
        private readonly List<string> reviewLines;
        private Vector2 reviewScroll;
        private bool sizeComputed;
        private Vector2 computedSize;

        public Dialog_GlobalCleanupConfirm(string title, string message,
            string confirmLabel, GlobalCleanupPlan plan, Action onConfirm)
        {
            this.title = title ?? "";
            this.message = message ?? "";
            this.confirmLabel = confirmLabel ?? "";
            this.onConfirm = onConfirm;
            reviewLines = BuildReviewLines(plan);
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
                    float reviewHeight = 0f;
                    if (reviewLines.Count > 0)
                    {
                        maxText = Math.Max(maxText,
                            UiPresetDialog.MeasureMaxLabelWidth(reviewLines));
                        int visibleLines = Math.Min(reviewLines.Count, 8);
                        reviewHeight = visibleLines
                            * (PresetDialogMetrics.MessageRowHeight
                                + PresetDialogMetrics.Gap);
                    }
                    float contentHeight = PresetDialogMetrics.MessageRowHeight * 2f
                        + (reviewLines.Count > 0
                            ? PresetDialogMetrics.Gap + reviewHeight
                            : 0f)
                        + PresetDialogMetrics.Gap
                        + PresetDialogMetrics.ActionRowHeight;
                    PresetDialogSize size = PresetDialogMetrics.PromptWindowSize(
                        maxText, contentHeight, StandardMargin, Verse.UI.screenWidth,
                        maxWidth: PresetDialogMetrics.MaxWindowWidth,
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
            if (reviewLines.Count > 0)
            {
                float top = messageRect.yMax + PresetDialogMetrics.Gap;
                Rect reviewRect = new Rect(content.x, top, content.width,
                    Mathf.Max(0f, buttons.y - PresetDialogMetrics.Gap - top));
                float rowHeight = PresetDialogMetrics.MessageRowHeight;
                float contentHeight = reviewLines.Count * rowHeight;
                List<string> current = reviewLines;
                UiScrollPane.Draw(reviewRect, ref reviewScroll,
                    Mathf.Max(reviewRect.height, contentHeight), this,
                    delegate(Rect view)
                    {
                        for (int index = 0; index < current.Count; index++)
                        {
                            Rect lineRect = new Rect(0f, index * rowHeight,
                                view.width, rowHeight);
                            UiPresetDialog.DrawMessage(lineRect, current[index]);
                        }
                    });
            }
            int clicked = UiPresetDialog.DrawActionRow(buttons, new[]
            {
                UiPresetDialog.Button(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.Cancel", "Cancel"),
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

        private static List<string> BuildReviewLines(GlobalCleanupPlan plan)
        {
            List<string> lines = new List<string>();
            lines.Add(string.Format(AbysmalOrderedWorkText.T(ConfigTextCleanup.ReviewTargetsKey,
                    "Targets (fixed): {0} ; {1}"),
                plan.AbysmalOrderedWorkPath, plan.ModSettingsPath));
            lines.Add(string.Format(AbysmalOrderedWorkText.T(ConfigTextCleanup.ReviewBackupKey,
                    "Backup first (if targets exist): {0} (collision-free suffix; retained, not in the deleted tree); backup failure aborts with zero deletion."),
                GlobalCleanupRules.BackupPolicyPattern));
            lines.Add(string.Format(AbysmalOrderedWorkText.T(ConfigTextCleanup.ReviewCountsKey,
                    "Found: {0} global file(s), {1} profile(s), {2} library file(s), {3} backup(s)."),
                plan.GlobalFileCount, plan.ProfileCount, plan.LibraryFileCount,
                plan.BackupCount));
            lines.Add(AbysmalOrderedWorkText.T(ConfigTextCleanup.ReviewUnchangedKey,
                "Never touched: colony saves and maps (.rws), vanilla config, other mods, or arbitrary paths."));
            if (!plan.HasTargets)
            {
                lines.Add(AbysmalOrderedWorkText.T(ConfigTextCleanup.ReviewNoTargetsKey,
                    "No global Abysmal Ordered Work files were found; confirming is a harmless no-op and writes no backup."));
            }
            return lines;
        }

        private void Confirm()
        {
            Action callback = onConfirm;
            Close();
            callback?.Invoke();
        }
    }
}
