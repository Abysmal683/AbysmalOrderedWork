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
    /// Blocking destructive review/confirmation for the approved inside-save
    /// cleanup. Names the current save/colony, lists exactly what will be
    /// cleared and preserved, backup policy and restart requirement before
    /// running the supplied confirmed action through an explicit Cancel/Confirm
    /// action row. It never invokes cleanup or filesystem deletion directly.
    /// </summary>
    internal sealed class Dialog_SaveCleanupConfirm : Window
    {
        private readonly string title;
        private readonly string message;
        private readonly string confirmLabel;
        private readonly Action onConfirm;
        private readonly List<string> reviewLines;
        private Vector2 reviewScroll;
        private bool sizeComputed;
        private Vector2 computedSize;

        public Dialog_SaveCleanupConfirm(string title, string message,
            string confirmLabel, SaveCleanupPlan plan, Action onConfirm)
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
                    float contentHeight = PresetDialogMetrics.MessageRowHeight * 3f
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
                PresetDialogMetrics.MessageRowHeight * 3f);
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

        private static List<string> BuildReviewLines(SaveCleanupPlan plan)
        {
            List<string> lines = new List<string>();
            string saveName = string.IsNullOrEmpty(plan.SaveName)
                ? AbysmalOrderedWorkText.T("AbysmalOrderedWork.Config.SaveCleanup.Unnamed", "(unnamed colony)")
                : plan.SaveName;
            string colonyName = string.IsNullOrEmpty(plan.ColonyName)
                ? AbysmalOrderedWorkText.T("AbysmalOrderedWork.Config.SaveCleanup.Unnamed", "(unnamed colony)")
                : plan.ColonyName;
            lines.Add(string.Format(AbysmalOrderedWorkText.T(
                    ConfigTextCleanup.SaveReviewSaveKey,
                    "Save: {0} ; colony: {1}."),
                saveName, colonyName));
            lines.Add(string.Format(AbysmalOrderedWorkText.T(
                    ConfigTextCleanup.SaveReviewEntriesKey,
                    "Pawn entries/orders/overrides/equipment/inventory/pending restore to clear: {0}; remembered safe-zone restore records: {1}."),
                plan.EntryCount, plan.RestoreMemoryCount));
            lines.Add(string.Format(AbysmalOrderedWorkText.T(
                    ConfigTextCleanup.SaveReviewAnchorsKey,
                    "Dressing anchors to clear: {0}."),
                plan.AnchorCount));
            lines.Add(string.Format(AbysmalOrderedWorkText.T(
                    ConfigTextCleanup.SaveReviewSafeZoneKey,
                    "Safe-zone config to clear: {0} name(s), shared default flag, {1} per-map override(s)."),
                plan.SafeZoneNameCount, plan.SafeZoneMapOverrideCount));
            lines.Add(string.Format(AbysmalOrderedWorkText.T(
                    ConfigTextCleanup.SaveReviewLocalConfigsKey,
                    "Save-local config blocks to reset with initialized markers: equipment {0} set(s)/{1} assignment(s)/{2} fallback(s); schedule {3} preset(s); focus {4} preset(s)."),
                plan.EquipmentSetCount, plan.EquipmentAssignmentCount,
                plan.EquipmentFallbackCount, plan.SchedulePresetCount,
                plan.FocusPresetCount));
            lines.Add(AbysmalOrderedWorkText.T(ConfigTextCleanup.SaveReviewRestrictionsKey,
                "Release mod-managed pawn restrictions: restore the valid remembered vanilla area, otherwise clear the managed restriction to unrestricted; vanilla Area_Allowed/Home zones are never deleted or edited."));
            lines.Add(string.Format(AbysmalOrderedWorkText.T(
                    ConfigTextCleanup.SaveReviewProfileKey,
                    "Revert active structural profile ({0}) to the vanilla reference with no AbysmalOrderedWork splits/custom givers/order/visibility and clear pending structural edits; applies globally on next restart. Named structural profiles, full config profiles and global libraries are preserved."),
                string.IsNullOrEmpty(plan.SelectedProfileName)
                    ? AbysmalOrderedWorkText.T("AbysmalOrderedWork.Config.SaveCleanup.ActiveProfile",
                        "active")
                    : plan.SelectedProfileName));
            lines.Add(string.Format(AbysmalOrderedWorkText.T(
                    ConfigTextCleanup.SaveReviewBackupKey,
                    "Backup first: {0} under fixed Config/AbysmalOrderedWork/backups with collision-free timestamp/counter naming; copies the current save file when its path is exposed and always writes a JSON context snapshot. Backup failure aborts with zero changes."),
                plan.BackupPolicyPattern));
            lines.Add(AbysmalOrderedWorkText.T(ConfigTextCleanup.SaveReviewUnchangedKey,
                "Never deleted or overwritten: the save file, maps, vanilla zones/areas, vanilla timetable and work priorities, items and other mods. Recommend saving a copy and restarting RimWorld so runtime AbysmalOrderedWork_* WorkTypes disappear."));
            if (!plan.HasWork)
            {
                lines.Add(AbysmalOrderedWorkText.T(ConfigTextCleanup.SaveReviewNoOpKey,
                    "No Abysmal Ordered Work save data or non-vanilla active structural profile was found; confirming is a harmless no-op and writes no backup."));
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
