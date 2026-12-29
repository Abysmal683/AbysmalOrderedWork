using System;
using System.Collections.Generic;
using AbysmalOrderedWork.UI.Layout;
using UnityEngine;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI
{
    /// <summary>
    /// Pure selection rules for the auto-import add picker: only library names
    /// that are not already selected are offered, exact ordinal identity with
    /// outer whitespace trimmed and first-seen order preserved.
    /// </summary>
    public static class AutoImportItemPickerRules
    {
        public static List<string> AvailableToAdd(
            IReadOnlyList<string>? available,
            IEnumerable<string>? selected)
        {
            List<string> result = new List<string>();
            HashSet<string> blocked = new HashSet<string>(StringComparer.Ordinal);
            if (selected != null)
            {
                foreach (string raw in selected)
                {
                    string name = (raw ?? "").Trim();
                    if (name.Length > 0)
                    {
                        blocked.Add(name);
                    }
                }
            }
            if (available == null)
            {
                return result;
            }
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string raw in available)
            {
                string name = (raw ?? "").Trim();
                if (name.Length == 0 || blocked.Contains(name) || !seen.Add(name))
                {
                    continue;
                }
                result.Add(name);
            }
            return result;
        }
    }

    /// <summary>
    /// Standard compact picker for adding one available global library item to
    /// an auto-import Lista selection. Reuses the shared picker rows, zebra,
    /// scroll and keyboard conventions and shares no footer buttons: clicking a
    /// row or pressing Enter adds the item and closes; Esc or the close X closes
    /// without changes.
    /// </summary>
    internal sealed class Dialog_AutoImportItemPicker : Window
    {
        private readonly string title;
        private readonly string emptyText;
        private readonly string hintText;
        private readonly List<string> items;
        private readonly Action<string> onPick;
        private int selectedIndex = -1;
        private Vector2 scroll;
        private bool initialSizeComputed;
        private Vector2 computedInitialSize;

        public Dialog_AutoImportItemPicker(string title, string emptyText, string hintText,
            IReadOnlyList<string>? items, Action<string> onPick)
        {
            this.title = title ?? "";
            this.emptyText = emptyText ?? "";
            this.hintText = hintText ?? "";
            this.items = items == null ? new List<string>() : new List<string>(items);
            this.onPick = onPick;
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
                    float maxLabelWidth = 0f;
                    for (int index = 0; index < items.Count; index++)
                    {
                        maxLabelWidth = Mathf.Max(maxLabelWidth,
                            UiPresetDialog.MeasureTextWidth(items[index]));
                    }
                    PresetDialogSize size = PresetDialogMetrics.PickerWindowSize(
                        items.Count,
                        PresetDialogMetrics.PickerRowWidth(maxLabelWidth, null),
                        false,
                        0f,
                        StandardMargin,
                        Verse.UI.screenWidth, Verse.UI.screenHeight);
                    computedInitialSize = new Vector2(size.Width, size.Height);
                }
                return computedInitialSize;
            }
        }

        public override void DoWindowContents(Rect inRect)
        {
            int rowCount = items.Count;
            if (UiPresetDialog.TryConsumeConfirm() && selectedIndex >= 0
                && selectedIndex < rowCount)
            {
                Pick(items[selectedIndex]);
                return;
            }

            Text.Font = GameFont.Small;
            UiPresetDialog.DrawFrame(inRect, title, null, out Rect content);
            UiPresetDialog.HandleListKeys(rowCount, ref selectedIndex);

            string? activated = null;
            if (rowCount == 0)
            {
                UiPresetDialog.DrawEmptyState(content, emptyText);
            }
            else
            {
                List<string> current = items;
                UiScrollPane.Draw(content, ref scroll,
                    Mathf.Max(content.height,
                        PresetDialogMetrics.ListContentHeight(current.Count)),
                    this, delegate(Rect view)
                    {
                        for (int index = 0; index < current.Count; index++)
                        {
                            string item = current[index];
                            Rect row = new Rect(0f,
                                index * (PresetDialogMetrics.RowHeight
                                    + PresetDialogMetrics.RowGap),
                                view.width, PresetDialogMetrics.RowHeight);
                            string tooltip = item + "\n" + hintText;
                            PresetRowHit hit = UiPresetDialog.DrawPickerRow(row, index,
                                item, null, index == selectedIndex, tooltip, null, null);
                            if (hit.Kind == PresetRowHitKind.Select
                                || hit.Kind == PresetRowHitKind.Activate)
                            {
                                selectedIndex = index;
                                activated = item;
                                break;
                            }
                        }
                    });
            }
            if (activated != null)
            {
                Pick(activated);
            }
        }

        private void Pick(string item)
        {
            Action<string> callback = onPick;
            Close();
            callback?.Invoke(item);
        }
    }
}
