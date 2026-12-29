using System;
using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Localization;
using AbysmalOrderedWork.Services;
using AbysmalOrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;
using Abysmal.Framework.Core;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI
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

        private static string NoDate()
        {
            return AbysmalOrderedWorkText.T("AbysmalOrderedWork.Library.NoDate", "No date");
        }

        private static string RowDate(FocusPresetData source)
        {
            return LibraryRowRules.FormatDate(source.ModifiedUtc, NoDate());
        }

        private static string RowText(FocusPresetData source)
        {
            return LibraryRowRules.RowText(source.Name, source.ModifiedUtc, NoDate());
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
                                sources.Select(RowText)),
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
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Focus.Import.SourceEmpty",
                        "No readable global focus presets."));
            }
            else
            {
                List<FocusPresetData> current = sources;
                string hint = AbysmalOrderedWorkText.T(
                    "AbysmalOrderedWork.Focus.Import.SelectSourceHint",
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
                            string tooltip = LibraryRowRules.Tooltip(source.Name,
                                source.ModifiedUtc, NoDate(), hint);
                            PresetRowHit hit = UiPresetDialog.DrawPickerRow(row, i,
                                source.Name ?? "", RowDate(source), i == selectedIndex,
                                tooltip, null, null);
                            if (hit.Kind == PresetRowHitKind.Select
                                || hit.Kind == PresetRowHitKind.Activate)
                            {
                                selectedIndex = i;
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
                    content.yMax - PresetDialogMetrics.MessageRowHeight,
                    content.width, PresetDialogMetrics.MessageRowHeight);
                UiPresetDialog.DrawMessage(warningRect, warning);
            }
        }

        private float FooterHeight()
        {
            return string.IsNullOrEmpty(warning)
                ? 0f
                : PresetDialogMetrics.MessageRowHeight + PresetDialogMetrics.Gap;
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
                warning = AbysmalOrderedWorkText.T(
                    "AbysmalOrderedWork.Focus.Import.GlobalListFailed",
                    "The global focus preset library could not be read.");
                Log.Warning("[Abysmal Ordered Work] Global focus library list failed ("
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
                warning = string.Format(AbysmalOrderedWorkText.T(
                    "AbysmalOrderedWork.Focus.Import.GlobalListInvalid",
                    "Some global focus preset files are unreadable or invalid ({0}); they were skipped."),
                    result.Diagnostics.Count);
                Log.Warning("[Abysmal Ordered Work] Global focus library contains "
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
