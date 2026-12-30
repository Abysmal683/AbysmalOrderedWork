using System;
using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.Config;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.UI;
using AbysmalOrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork
{
    /// <summary>
    /// WorkType order draft plus global recommendation pins. It owns the draft state;
    /// the host supplies section drawing, drag visuals and profile selection.
    /// </summary>
    internal sealed class WorkOrderRulesPanel
    {
        private const float RowHeight = 24f;
        private const float ColorSwatchSize = 18f;
        private const float RowHandleReserve = 28f;
        private const float RowActionGap = 4f;
        private const float ChangedLabelWidth = 60f;
        private const float RowLabelReserve = RowHandleReserve + ColorSwatchSize + RowActionGap + UiSpacing.Pad;

        private readonly List<string> draft = new List<string>();
        private readonly List<string> baseline = new List<string>();
        private bool initialized;
        private bool restorePending;
        private string? cachedProfile;
        private int draftVersion;
        private WorkTypeTabCacheKey? cacheKey;
        private int cachedRowWidthBits;
        private bool rowsBuilt;
        private WorkOrderTabCache cache = new WorkOrderTabCache();

        private sealed class WorkTypeRowCache
        {
            public string DefName = "";
            public WorkTypeDef? Type;
            public string BaseLabel = "";
            public string Tooltip = "";
            public string? TagName;
            public string TagLabel = "";
            public string TagTip = "";
            public Color? TagTint;
            public float TagWidth;
            public string ShownTagLabel = "";
        }

        private sealed class WorkOrderTabCache
        {
            public WorkConfigProfile? Profile;
            public WorkConfigProfile? Reference;
            public List<WorkTypeDef> OrderedTypes = new List<WorkTypeDef>();
            public bool HasHidden;
            public readonly Dictionary<string, WorkTypeRowCache> Rows =
                new Dictionary<string, WorkTypeRowCache>(StringComparer.Ordinal);
            public List<string> ReferenceOrder = new List<string>();
            public int ReferenceOrderDraftVersion = -1;
            public string HiddenSuffix = "";
            public string HiddenHint = "";
            public string SwatchTip = "";
            public string ChangedLabel = "";
            public string NoneTagLabel = "";
            public string TagButtonTip = "";
            public string MissingTagTip = "";
            public string ApplyWorkOrderLabel = "";
            public string ApplyWorkOrderTipOn = "";
            public string ApplyWorkOrderTipOff = "";
            public string CancelWorkOrderLabel = "";
            public string CancelWorkOrderTipOn = "";
            public string CancelWorkOrderTipOff = "";
            public string RestoreWorkOrderLabel = "";
            public string ConfirmRestoreWorkOrderLabel = "";
            public string RestoreWorkOrderTipOn = "";
            public string ConfirmRestoreWorkOrderTipOn = "";
            public string RestoreWorkOrderTipOff = "";
            public string ResetColorsLabel = "";
            public string ResetColorsTip = "";
        }

        internal void Draw(Listing_Standard list, AbysmalOrderedWorkMod host, string activeProfile,
            WorkTypeTabCacheKey key)
        {
            if (cachedProfile != activeProfile)
            {
                cachedProfile = activeProfile;
                initialized = false;
            }
            bool showClothingTags = AutoImportRules.ShowWorkTypeTagButtons(AbysmalOrderedWorkMod.Settings.autoImportTagsMode, AbysmalOrderedWorkMod.Settings.autoImportTagsIncludeWorkTypes);
            float rowWidth = list.ColumnWidth;
            int rowWidthBits = BitConverter.SingleToInt32Bits(rowWidth);
            if (cacheKey == null || !cacheKey.Equals(key) || cachedRowWidthBits != rowWidthBits)
            {
                cacheKey = key;
                cachedRowWidthBits = rowWidthBits;
                cache = BuildCache(activeProfile);
                rowsBuilt = false;
            }
            WorkConfigProfile? profile = cache.Profile;
            WorkConfigProfile? reference = cache.Reference;
            if (!initialized)
            {
                draft.Clear();
                baseline.Clear();
                for (int i = 0; i < cache.OrderedTypes.Count; i++)
                {
                    draft.Add(cache.OrderedTypes[i].defName);
                    baseline.Add(cache.OrderedTypes[i].defName);
                }
                initialized = true;
                draftVersion++;
            }
            if (!rowsBuilt || !RowsMatchDraft())
            {
                BuildRows(host, showClothingTags, rowWidth);
                rowsBuilt = true;
            }
            if (cache.ReferenceOrderDraftVersion != draftVersion)
            {
                cache.ReferenceOrder = BuildReferenceOrder(profile, reference, draft);
                cache.ReferenceOrderDraftVersion = draftVersion;
            }
            List<string> referenceOrder = cache.ReferenceOrder;
            bool hasHidden = cache.HasHidden;
            bool canRestore = reference != null && referenceOrder.Count > 0
                && (!draft.SequenceEqual(referenceOrder) || hasHidden);
            if (!canRestore && restorePending)
            {
                restorePending = false;
            }

            UiRestartNotice.Draw(list, UiRestartNotice.WorkTypeOrder);
            host.BeginReorderDragFrame();
            List<int> existing = new List<int>();
            for (int i = 0; i < draft.Count; i++)
            {
                if (cache.Rows.TryGetValue(draft[i], out WorkTypeRowCache? existingRow)
                    && existingRow.Type != null)
                {
                    existing.Add(i);
                }
            }
            bool bodyMode = UiDragGhost.DestinationBodyEnabled;
            int sourceDraftIndex = host.ReorderSourceIndex(1);
            int targetDraftIndex = host.ReorderTargetIndex(1);
            int visualSource = existing.IndexOf(sourceDraftIndex);
            int visualTarget = existing.IndexOf(targetDraftIndex);
            int gapIndex = bodyMode && visualTarget >= 0 && host.IsReorderDragging(1)
                ? visualTarget + (host.ReorderTargetBefore(1) ? 0 : 1)
                : UiDragGap.NoGap;
            int visibleGapIndex = UiDragGap.VisibleGapIndex(gapIndex, visualSource);
            int visibleCount = UiDragGap.VisibleCount(existing.Count, gapIndex, visualSource);
            string gapLabel = visualSource >= 0 && visualSource < existing.Count
                ? RowLabel(draft, profile, existing[visualSource])
                : "";
            for (int v = 0; v < existing.Count; v++)
            {
                if (UiDragGap.Hidden(v, visualSource, gapIndex))
                {
                    continue;
                }
                int visibleIndex = UiDragGap.VisibleIndex(v, visualSource, gapIndex);
                if (gapIndex != UiDragGap.NoGap && visibleIndex == visibleGapIndex)
                {
                    UiDragGhost.DrawDestination(list.GetRect(UiSpacing.ControlHeight), UiDragAxis.Horizontal,
                        true, true, null, gapLabel);
                }
                int i = existing[v];
                if (!cache.Rows.TryGetValue(draft[i], out WorkTypeRowCache? rowCache)
                    || rowCache.Type == null)
                {
                    continue;
                }
                WorkTypeDef type = rowCache.Type;
                Rect row = list.GetRect(RowHeight);
                UiZebra.Draw(row, i);
                string rowLabel = RowLabel(draft, profile, i);
                bool dragging = host.IsReorderDragging(1);
                Rect swatch = RowSwatchRect(row);
                bool changed = i >= baseline.Count || draft[i] != baseline[i];
                string? tagName = showClothingTags ? rowCache.TagName : null;
                float tagWidth = 0f;
                Rect tagRect = default(Rect);
                string tagLabel = "";
                string shownTagLabel = "";
                string tagTip = "";
                Color? tagTint = null;
                if (showClothingTags)
                {
                    tagLabel = rowCache.TagLabel;
                    tagTip = rowCache.TagTip;
                    tagTint = rowCache.TagTint;
                    tagWidth = rowCache.TagWidth;
                    shownTagLabel = rowCache.ShownTagLabel;
                    tagRect = new Rect(swatch.x - RowActionGap - tagWidth,
                        row.y, tagWidth, row.height);
                }
                float labelReserve = RowLabelReserve
                    + (showClothingTags ? tagWidth + RowActionGap : 0f)
                    + (changed ? ChangedLabelWidth + RowActionGap : 0f);
                AbysmalOrderedWorkMod.DrawReorderRowSurface(row, rowLabel, !dragging && Mouse.IsOver(row), false,
                    labelReserve);
                Widgets.DrawBoxSolid(swatch, WorkTypeColorRegistry.GetColor(type));
                UiBorder.Draw(swatch, UiBorderStyle.Standard, false,
                    !dragging && Mouse.IsOver(swatch));
                bool swatchClicked = false;
                bool swatchRightClick = false;
                if (!dragging)
                {
                    swatchClicked = Widgets.ButtonInvisible(swatch);
                    if (!swatchClicked && Mouse.IsOver(swatch)
                        && Event.current.type == EventType.MouseDown
                        && Event.current.button == 1)
                    {
                        swatchRightClick = true;
                    }
                }
                if (swatchClicked || swatchRightClick)
                {
                    OpenColorPicker(type);
                    Event.current.Use();
                }
                bool swatchHandled = swatchClicked || swatchRightClick;
                bool tagHandled = false;
                if (showClothingTags)
                {
                    if (UiButtonBar.Button(tagRect, shownTagLabel, true, tagTip, tagTint))
                    {
                        host.OpenWorkTypeClothingTagPicker(type, tagName);
                    }
                    tagHandled = tagRect.Contains(Event.current.mousePosition);
                }
                bool rowControlHandled = swatchHandled || tagHandled;
                if (!dragging)
                {
                    TooltipHandler.TipRegion(row, rowCache.Tooltip);
                    TooltipHandler.TipRegion(swatch, cache.SwatchTip);
                }
                if (changed)
                {
                    float changedRight = showClothingTags
                        ? tagRect.x - RowActionGap
                        : swatch.x - RowActionGap;
                    Widgets.Label(new Rect(Mathf.Max(row.x, changedRight - ChangedLabelWidth),
                            row.y, ChangedLabelWidth, UiSpacing.CompactRowHeight),
                        cache.ChangedLabel);
                }
                if (!rowControlHandled && Mouse.IsOver(row)
                    && Event.current.type == EventType.MouseDown && Event.current.button == 1
                    && profile != null
                    && profile.WorkTypes.TryGetValue(type.defName, out WorkTypeConfig? hiddenConfig)
                    && hiddenConfig != null)
                {
                    hiddenConfig.Hidden = !hiddenConfig.Hidden;
                    hiddenConfig.Visible = true;
                    host.CommitProfile(profile);
                    initialized = false;
                    draftVersion++;
                    Event.current.Use();
                }
                if (!rowControlHandled)
                {
                    host.HandleReorderRowInput(1, i, draft[i], row);
                }
                if (!bodyMode && host.IsReorderDragging(1) && host.ReorderTargetIndex(1) == i)
                {
                    UiDragGhost.DrawDestination(row, UiDragAxis.Horizontal,
                        host.ReorderTargetBefore(1), false);
                }
            }
            if (gapIndex != UiDragGap.NoGap && visibleGapIndex == visibleCount)
            {
                UiDragGhost.DrawDestination(list.GetRect(UiSpacing.ControlHeight), UiDragAxis.Horizontal,
                    true, true, null, gapLabel);
            }
            host.EndReorderRows(1, draft.Count, Move);
            if (host.IsReorderDragging(1) && host.ReorderTargetIndex(1) >= 0
                && visualSource >= 0 && visualSource < existing.Count)
            {
                int sourceDraft = existing[visualSource];
                string previewLabel = RowLabel(draft, profile, sourceDraft);
                bool previewChanged = sourceDraft >= baseline.Count || draft[sourceDraft] != baseline[sourceDraft];
                UiDragGhost.DrawFloating(null, previewLabel, Event.current.mousePosition,
                    new Vector2(0f, UiSpacing.ControlHeight),
                    delegate(Rect card)
                    {
                        AbysmalOrderedWorkMod.DrawReorderRowSurface(card, previewLabel, false, true);
                        if (previewChanged)
                        {
                            Widgets.Label(new Rect(card.xMax - 86f, card.y, 60f, UiSpacing.CompactRowHeight),
                                cache.ChangedLabel);
                        }
                    });
            }

            list.Gap(UiSpacing.Pad);
            Rect buttons = list.GetRect(PresetDialogMetrics.ActionRowHeight);
            bool changedOrder = !draft.SequenceEqual(baseline);
            List<PresetDialogButton> actions = new List<PresetDialogButton>
            {
                UiPresetDialog.Button(
                    cache.ApplyWorkOrderLabel,
                    changedOrder ? cache.ApplyWorkOrderTipOn : cache.ApplyWorkOrderTipOff,
                    changedOrder, null, 140f),
                UiPresetDialog.Button(
                    cache.CancelWorkOrderLabel,
                    changedOrder ? cache.CancelWorkOrderTipOn : cache.CancelWorkOrderTipOff,
                    changedOrder, null, 140f),
                UiPresetDialog.Button(
                    restorePending
                        ? cache.ConfirmRestoreWorkOrderLabel
                        : cache.RestoreWorkOrderLabel,
                    canRestore
                        ? (restorePending
                            ? cache.ConfirmRestoreWorkOrderTipOn
                            : cache.RestoreWorkOrderTipOn)
                        : cache.RestoreWorkOrderTipOff,
                    canRestore,
                    restorePending ? UiColors.ConfirmDanger : (Color?)null, 170f)
            };
            if (WorkTypeColorRegistry.HasAnyOverride)
            {
                actions.Add(UiPresetDialog.Button(
                    cache.ResetColorsLabel,
                    cache.ResetColorsTip,
                    true, null, 170f));
            }
            int action = UiPresetDialog.DrawActionRow(buttons, actions);
            if (action == 0)
            {
                Apply(host, activeProfile);
                restorePending = false;
            }
            else if (action == 1)
            {
                draft.Clear();
                draft.AddRange(baseline);
                draftVersion++;
                restorePending = false;
            }
            else if (action == 2)
            {
                if (restorePending)
                {
                    RestoreReference(host, activeProfile);
                    restorePending = false;
                }
                else
                {
                    restorePending = true;
                }
            }
            else if (action == 3)
            {
                WorkTypeColorRegistry.ClearAllOverrides();
            }

            list.Gap(UiSpacing.Pad);
            string hiddenHint = cache.HiddenHint;
            list.Label(hiddenHint);
        }

        private WorkOrderTabCache BuildCache(string activeProfile)
        {
            WorkConfigProfile? profile = WorkConfigStore.LoadEditingProfile(activeProfile);
            WorkConfigProfile? reference = WorkConfigStore.LoadReference();
            WorkOrderTabCache next = new WorkOrderTabCache
            {
                Profile = profile,
                Reference = reference,
                OrderedTypes = WorkConfigStore.GetOrderedVisibleWorkTypes(profile),
                HasHidden = HasHiddenWorkType(profile)
            };
            next.HiddenSuffix = " [" + AbysmalOrderedWorkMod.ConfigText(
                "AbysmalOrderedWork.Config.Rules.HiddenSuffix", "hidden") + "]";
            next.HiddenHint = AbysmalOrderedWorkMod.ConfigText(
                "AbysmalOrderedWork.Config.Rules.HiddenHint",
                "Right-click a WorkType row to mark it hidden or visible. Hidden WorkTypes stay active but are invisible in Work tab and Work Control.");
            next.SwatchTip = AbysmalOrderedWorkMod.ConfigText(
                "AbysmalOrderedWork.Config.Rules.WorkTypeColorSwatchTip",
                "Click the swatch (left or right) to choose this WorkType's color. Use Reset WorkType colors to restore defaults.");
            next.ChangedLabel = AbysmalOrderedWorkMod.ConfigText(
                "AbysmalOrderedWork.Config.Rules.Changed", "Changed");
            next.NoneTagLabel = AbysmalOrderedWorkMod.ConfigText(
                "AbysmalOrderedWork.Config.Rules.WorkTypeClothing.None", "None");
            next.TagButtonTip = AbysmalOrderedWorkMod.ConfigText(
                "AbysmalOrderedWork.Config.Rules.WorkTypeClothing.TagButtonTip",
                "Click to choose one global tag for this WorkType or clear it.");
            next.MissingTagTip = AbysmalOrderedWorkMod.ConfigText(
                "AbysmalOrderedWork.Config.Rules.WorkTypeClothing.MissingTagTip",
                WorkTypeClothingTagRules.MissingTagTooltipText);
            next.ApplyWorkOrderLabel = AbysmalOrderedWorkMod.ConfigText(
                "AbysmalOrderedWork.Config.Rules.ApplyWorkOrder", "Apply work order");
            next.ApplyWorkOrderTipOn = AbysmalOrderedWorkMod.ConfigText(
                "AbysmalOrderedWork.Config.Rules.ApplyWorkOrderTip",
                "Apply the reordered WorkTypes.");
            next.ApplyWorkOrderTipOff = AbysmalOrderedWorkMod.ConfigText(
                "AbysmalOrderedWork.Config.Rules.ApplyWorkOrderNoChanges",
                "No work order changes to apply.");
            next.CancelWorkOrderLabel = AbysmalOrderedWorkMod.ConfigText(
                "AbysmalOrderedWork.Config.Rules.CancelWorkOrder", "Cancel work order");
            next.CancelWorkOrderTipOn = AbysmalOrderedWorkMod.ConfigText(
                "AbysmalOrderedWork.Config.Rules.CancelWorkOrderTip",
                "Discard the work order draft.");
            next.CancelWorkOrderTipOff = AbysmalOrderedWorkMod.ConfigText(
                "AbysmalOrderedWork.Config.Rules.CancelWorkOrderNoChanges",
                "No work order changes to cancel.");
            next.ConfirmRestoreWorkOrderLabel = AbysmalOrderedWorkMod.ConfigText(
                "AbysmalOrderedWork.Config.Rules.ConfirmRestoreWorkOrder", "Confirm restore");
            next.RestoreWorkOrderLabel = AbysmalOrderedWorkMod.ConfigText(
                "AbysmalOrderedWork.Config.Rules.RestoreWorkOrder", "Restore reference order");
            next.ConfirmRestoreWorkOrderTipOn = AbysmalOrderedWorkMod.ConfigText(
                "AbysmalOrderedWork.Config.Rules.ConfirmRestoreWorkOrderTip",
                "Click again to restore the order and visibility from reference.json.");
            next.RestoreWorkOrderTipOn = AbysmalOrderedWorkMod.ConfigText(
                "AbysmalOrderedWork.Config.Rules.RestoreWorkOrderTip",
                "Restore WorkType order and visibility from reference.json.");
            next.RestoreWorkOrderTipOff = AbysmalOrderedWorkMod.ConfigText(
                "AbysmalOrderedWork.Config.Rules.RestoreWorkOrderNoChanges",
                "The current order and visibility already match reference.json.");
            next.ResetColorsLabel = AbysmalOrderedWorkMod.ConfigText(
                "AbysmalOrderedWork.Config.Rules.ResetWorkTypeColors", "Reset WorkType colors");
            next.ResetColorsTip = AbysmalOrderedWorkMod.ConfigText(
                "AbysmalOrderedWork.Config.Rules.ResetWorkTypeColorsTip",
                "Restore every WorkType color override to its default deterministic color.");
            return next;
        }

        private bool RowsMatchDraft()
        {
            if (cache.Rows.Count != draft.Count)
            {
                return false;
            }
            for (int i = 0; i < draft.Count; i++)
            {
                if (!cache.Rows.ContainsKey(draft[i]))
                {
                    return false;
                }
            }
            return true;
        }

        private void BuildRows(AbysmalOrderedWorkMod host, bool showClothingTags, float rowWidth)
        {
            cache.Rows.Clear();
            List<string> clothingGlobalNames = showClothingTags
                ? host.EnsureGlobalTagNamesLoaded()
                : new List<string>();
            List<WorkTypeClothingTag> clothingTemplate = showClothingTags
                ? host.GetWorkTypeClothingTemplate()
                : new List<WorkTypeClothingTag>();
            for (int i = 0; i < draft.Count; i++)
            {
                string defName = draft[i];
                if (cache.Rows.ContainsKey(defName))
                {
                    continue;
                }
                WorkTypeRowCache row = new WorkTypeRowCache { DefName = defName };
                WorkTypeDef? type = DefDatabase<WorkTypeDef>.GetNamedSilentFail(defName);
                row.Type = type;
                row.BaseLabel = type != null ? type.labelShort : defName;
                row.Tooltip = type != null
                    ? AbysmalOrderedWorkMod.WorkTypeTooltip(type.defName)
                    : defName;
                if (showClothingTags && type != null)
                {
                    string? tagName = WorkTypeClothingTagRules.LookupTagName(clothingTemplate, type.defName);
                    row.TagName = tagName;
                    bool missing = tagName != null
                        && !WorkTypeClothingTagRules.TagExists(clothingGlobalNames, tagName);
                    string tagLabel = tagName ?? cache.NoneTagLabel;
                    string tagTip = missing
                        ? cache.MissingTagTip
                        : cache.TagButtonTip;
                    row.TagTint = missing ? UiColors.WarningText : (Color?)null;
                    float maxTagWidth = Mathf.Max(0f, Mathf.Min(
                        WorkTypeClothingTagRules.CompactTagButtonMaxWidth,
                        rowWidth - RowHandleReserve - ColorSwatchSize - RowActionGap));
                    float minTagWidth = Mathf.Min(
                        WorkTypeClothingTagRules.CompactTagButtonMinWidth, maxTagWidth);
                    row.TagWidth = WorkTypeClothingTagRules.CompactTagButtonWidth(
                        UiPresetDialog.MeasureTextWidth(tagLabel), minTagWidth, maxTagWidth);
                    row.TagLabel = tagLabel;
                    row.ShownTagLabel = WorkTypeClothingTagRules.FitCompactTagButtonLabel(
                        tagLabel,
                        Mathf.Max(0f,
                            row.TagWidth - WorkTypeClothingTagRules.CompactTagButtonPadding),
                        delegate(string text)
                        {
                            return UiPresetDialog.MeasureTextWidth(text);
                        });
                    if (row.ShownTagLabel != tagLabel)
                    {
                        tagTip += "\n" + tagLabel;
                    }
                    row.TagTip = tagTip;
                }
                cache.Rows[defName] = row;
            }
        }

        private static bool HasHiddenWorkType(WorkConfigProfile? profile)
        {
            return profile != null && profile.WorkTypes != null
                && profile.WorkTypes.Values.Any(config => config != null && config.Hidden);
        }

        private static Rect RowSwatchRect(Rect row)
        {
            return new Rect(row.xMax - RowHandleReserve - ColorSwatchSize,
                row.y + Mathf.Max(0f, (row.height - ColorSwatchSize) * 0.5f),
                ColorSwatchSize, ColorSwatchSize);
        }

        private static void OpenColorPicker(WorkTypeDef type)
        {
            Color current = WorkTypeColorRegistry.GetColor(type);
            Find.WindowStack.Add(new Dialog_ColorWheelPicker(current,
                delegate(Color color)
                {
                    WorkTypeColorRegistry.SetOverride(type.defName, color);
                }));
        }

        private string RowLabel(List<string> draft, WorkConfigProfile? profile, int index)
        {
            if (index < 0 || index >= draft.Count)
            {
                return "";
            }
            string defName = draft[index];
            string baseLabel = cache.Rows.TryGetValue(defName, out WorkTypeRowCache? row)
                ? row.BaseLabel
                : defName;
            string label = (index + 1) + ". " + baseLabel;
            if (profile != null
                && profile.WorkTypes.TryGetValue(defName, out WorkTypeConfig? rowConfig)
                && rowConfig != null && rowConfig.Hidden)
            {
                label += cache.HiddenSuffix;
            }
            return label;
        }

        private void RestoreReference(AbysmalOrderedWorkMod host, string activeProfile)
        {
            WorkConfigProfile? profile = WorkConfigStore.LoadEditingProfile(activeProfile);
            WorkConfigProfile? reference = WorkConfigStore.LoadReference();
            if (profile == null || reference == null)
            {
                return;
            }

            List<string> restored = BuildReferenceOrder(profile, reference, draft);
            for (int i = 0; i < restored.Count; i++)
            {
                if (profile.WorkTypes.TryGetValue(restored[i], out WorkTypeConfig? config) && config != null)
                {
                    config.Order = i;
                    if (reference.WorkTypes != null
                        && reference.WorkTypes.TryGetValue(restored[i], out WorkTypeConfig? referenceConfig)
                        && referenceConfig != null)
                    {
                        config.Hidden = referenceConfig.Hidden;
                        config.Visible = referenceConfig.Visible;
                    }
                    else
                    {
                        config.Hidden = false;
                    }
                }
            }

            host.CommitProfile(profile);
            draft.Clear();
            draft.AddRange(restored);
            baseline.Clear();
            baseline.AddRange(restored);
            draftVersion++;
            rowsBuilt = false;
            Messages.Message(AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.Rules.OrderRestored",
                "Work type order and visibility restored from reference."), MessageTypeDefOf.TaskCompletion, false);
        }

        private static List<string> BuildReferenceOrder(WorkConfigProfile? profile, WorkConfigProfile? reference, List<string>? current)
        {
            List<string> result = new List<string>();
            if (profile != null && reference != null)
            {
                result.AddRange(reference.WorkTypes
                    .Where(entry => entry.Value != null && profile.WorkTypes.ContainsKey(entry.Key))
                    .OrderBy(entry => entry.Value.Order)
                    .Select(entry => entry.Key));
            }
            foreach (string defName in current ?? new List<string>())
            {
                if (!result.Contains(defName) && profile != null && profile.WorkTypes.ContainsKey(defName))
                {
                    result.Add(defName);
                }
            }
            return result;
        }

        private void Move(int from, int to)
        {
            if (from < 0 || from >= draft.Count || to < 0 || to >= draft.Count || from == to)
            {
                return;
            }
            string value = draft[from];
            draft.RemoveAt(from);
            draft.Insert(to, value);
            draftVersion++;
        }

        private void Apply(AbysmalOrderedWorkMod host, string activeProfile)
        {
            if (cachedProfile != activeProfile)
            {
                cachedProfile = activeProfile;
                initialized = false;
            }
            WorkConfigProfile? profile = WorkConfigStore.LoadEditingProfile(activeProfile);
            if (profile == null)
            {
                return;
            }
            for (int i = 0; i < draft.Count; i++)
            {
                if (profile.WorkTypes.TryGetValue(draft[i], out WorkTypeConfig? config) && config != null)
                {
                    config.Order = i;
                }
            }
            host.CommitProfile(profile);
            baseline.Clear();
            baseline.AddRange(draft);
            Messages.Message(AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.Helpers.OrderApplied", "Work type order applied."), MessageTypeDefOf.TaskCompletion, false);
        }
    }
}
