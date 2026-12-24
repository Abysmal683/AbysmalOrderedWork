using System;
using System.Collections.Generic;
using System.Linq;
using OrderedWork.Core;
using OrderedWork.Localization;
using OrderedWork.Services;
using OrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;

namespace OrderedWork.UI
{
    /// <summary>
    /// Source picker for Focus Import and Import &amp; Replace. Refreshes the
    /// fixed global focus library through the snapshot backend on open, lists
    /// readable presets with the shared picker visuals/scroll and alerts/logs
    /// invalid files.
    /// </summary>
    internal sealed class Dialog_FocusGlobalPresetPicker : Window
    {
        private readonly string title;
        private readonly string confirmLabel;
        private readonly Action<FocusPresetData> onPick;
        private readonly bool strictLibrary;
        private bool blocked;
        private List<FocusPresetData> sources = new List<FocusPresetData>();
        private string warning = "";
        private int selectedIndex = -1;
        private Vector2 scroll;
        private bool initialSizeComputed;
        private Vector2 computedInitialSize;

        public bool Blocked => blocked;

        public Dialog_FocusGlobalPresetPicker(string title, string confirmLabel,
            Action<FocusPresetData> onPick, bool strictLibrary = false)
        {
            this.title = title ?? "";
            this.confirmLabel = confirmLabel ?? "";
            this.onPick = onPick;
            this.strictLibrary = strictLibrary;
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
                    float footer = FooterHeight();
                    PresetDialogSize size = PresetDialogMetrics.PickerWindowSize(
                        sources.Count,
                        PresetDialogMetrics.PickerRowWidth(
                            UiPresetDialog.MeasureMaxLabelWidth(
                                sources.Select(source => source.Name)),
                            null),
                        false,
                        footer,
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
                && selectedIndex < sources.Count)
            {
                Pick(sources[selectedIndex]);
                return;
            }

            Text.Font = GameFont.Small;
            UiPresetDialog.DrawFrame(inRect, title, null, out Rect content);
            UiPresetDialog.HandleListKeys(sources.Count, ref selectedIndex);

            float footer = FooterHeight();
            Rect listRect = new Rect(content.x, content.y, content.width,
                Mathf.Max(0f, content.height - footer));
            FocusPresetData? activated = null;
            if (sources.Count == 0)
            {
                UiPresetDialog.DrawEmptyState(listRect,
                    OrderedWorkText.T("OrderedWork.Focus.Import.SourceEmpty",
                        "No readable global focus presets."));
            }
            else
            {
                List<FocusPresetData> current = sources;
                string hint = OrderedWorkText.T(
                    "OrderedWork.Focus.Import.SelectSourceHint",
                    "Click to select; double-click or the action button to choose.");
                UiScrollPane.Draw(listRect, ref scroll,
                    Mathf.Max(listRect.height,
                        PresetDialogMetrics.ListContentHeight(current.Count)),
                    this, delegate(Rect view)
                    {
                        for (int i = 0; i < current.Count; i++)
                        {
                            FocusPresetData source = current[i];
                            Rect row = new Rect(0f,
                                i * (PresetDialogMetrics.RowHeight + PresetDialogMetrics.RowGap),
                                view.width, PresetDialogMetrics.RowHeight);
                            string tooltip = (source.Name ?? "") + "\n" + hint;
                            PresetRowHit hit = UiPresetDialog.DrawPickerRow(row, i,
                                source.Name ?? "", null, i == selectedIndex, tooltip,
                                null, null);
                            if (hit.Kind == PresetRowHitKind.Select)
                            {
                                selectedIndex = i;
                            }
                            else if (hit.Kind == PresetRowHitKind.Activate)
                            {
                                activated = source;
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

            if (!string.IsNullOrEmpty(warning))
            {
                Rect warningRect = new Rect(content.x,
                    content.yMax - PresetDialogMetrics.ActionRowHeight
                        - PresetDialogMetrics.MessageRowHeight - PresetDialogMetrics.Gap,
                    content.width, PresetDialogMetrics.MessageRowHeight);
                UiPresetDialog.DrawMessage(warningRect, warning);
            }

            Rect buttons = new Rect(content.x,
                content.yMax - PresetDialogMetrics.ActionRowHeight, content.width,
                PresetDialogMetrics.ActionRowHeight);
            bool canPick = selectedIndex >= 0 && selectedIndex < sources.Count;
            int clicked = UiPresetDialog.DrawActionRow(buttons, new[]
            {
                UiPresetDialog.Button(
                    OrderedWorkText.T("OrderedWork.Common.Cancel", "Cancel"),
                    null, true, null, PresetDialogMetrics.FooterButtonWidth),
                UiPresetDialog.Button(confirmLabel, null, canPick, null, 118f)
            });
            if (clicked == 0)
            {
                Close();
            }
            else if (clicked == 1 && canPick)
            {
                Pick(sources[selectedIndex]);
            }
        }

        private float FooterHeight()
        {
            float height = PresetDialogMetrics.ActionRowHeight;
            if (!string.IsNullOrEmpty(warning))
            {
                height += PresetDialogMetrics.MessageRowHeight + PresetDialogMetrics.Gap;
            }
            return height;
        }

        private void RefreshLibrary()
        {
            FocusGlobalLibraryListResult result =
                FocusConfigSnapshotService.ListGlobalLibrary();
            sources = result.Presets ?? new List<FocusPresetData>();
            warning = "";
            blocked = false;
            if (!result.Success)
            {
                warning = OrderedWorkText.T(
                    "OrderedWork.Focus.Import.GlobalListFailed",
                    "The global focus preset library could not be read.");
                Log.Warning("[Ordered Work] Global focus library list failed ("
                    + result.ErrorCode + "): " + result.Message);
                Messages.Message(warning, MessageTypeDefOf.RejectInput, false);
                if (strictLibrary)
                {
                    blocked = true;
                    sources = new List<FocusPresetData>();
                }
                return;
            }
            if (result.Diagnostics != null && result.Diagnostics.Count > 0)
            {
                warning = string.Format(OrderedWorkText.T(
                    "OrderedWork.Focus.Import.GlobalListInvalid",
                    "Some global focus preset files are unreadable or invalid ({0}); they were skipped."),
                    result.Diagnostics.Count);
                Log.Warning("[Ordered Work] Global focus library contains "
                    + result.Diagnostics.Count + " unreadable or invalid file(s).");
                Messages.Message(warning, MessageTypeDefOf.RejectInput, false);
                if (strictLibrary)
                {
                    blocked = true;
                    sources = new List<FocusPresetData>();
                }
            }
        }

        private void Pick(FocusPresetData source)
        {
            if (source == null)
            {
                return;
            }
            Action<FocusPresetData> callback = onPick;
            Close();
            callback?.Invoke(source);
        }
    }
}
