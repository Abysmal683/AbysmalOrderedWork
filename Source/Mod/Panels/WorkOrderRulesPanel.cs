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

        internal void Draw(Listing_Standard list, AbysmalOrderedWorkMod host, string activeProfile)
        {
            if (cachedProfile != activeProfile)
            {
                cachedProfile = activeProfile;
                initialized = false;
            }
            WorkConfigProfile? profile = WorkConfigStore.LoadEditingProfile(activeProfile);
            WorkConfigProfile? reference = WorkConfigStore.LoadReference();
            List<string> referenceOrder = BuildReferenceOrder(profile, reference, draft);
            bool hasHidden = HasHiddenWorkType(profile);
            bool canRestore = reference != null && referenceOrder.Count > 0
                && (!draft.SequenceEqual(referenceOrder) || hasHidden);
            if (!canRestore && restorePending)
            {
                restorePending = false;
            }
            List<WorkTypeDef> orderedTypes = WorkConfigStore.GetOrderedVisibleWorkTypes(profile);
            if (!initialized)
            {
                draft.Clear();
                baseline.Clear();
                for (int i = 0; i < orderedTypes.Count; i++)
                {
                    draft.Add(orderedTypes[i].defName);
                    baseline.Add(orderedTypes[i].defName);
                }
                initialized = true;
            }

            UiRestartNotice.Draw(list, UiRestartNotice.WorkTypeOrder);
            host.BeginReorderDragFrame();
            bool showClothingTags = AbysmalOrderedWorkMod.Settings.autoImportTagsIncludeWorkTypes;
            List<string> clothingGlobalNames = showClothingTags
                ? host.EnsureGlobalTagNamesLoaded()
                : new List<string>();
            List<WorkTypeClothingTag> clothingTemplate = showClothingTags
                ? host.GetWorkTypeClothingTemplate()
                : new List<WorkTypeClothingTag>();
            List<int> existing = new List<int>();
            for (int i = 0; i < draft.Count; i++)
            {
                if (DefDatabase<WorkTypeDef>.GetNamedSilentFail(draft[i]) != null)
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
                WorkTypeDef? type = DefDatabase<WorkTypeDef>.GetNamedSilentFail(draft[i]);
                if (type == null)
                {
                    continue;
                }
                Rect row = list.GetRect(RowHeight);
                UiZebra.Draw(row, i);
                string rowLabel = RowLabel(draft, profile, i);
                bool dragging = host.IsReorderDragging(1);
                Rect swatch = RowSwatchRect(row);
                bool changed = i >= baseline.Count || draft[i] != baseline[i];
                string? tagName = showClothingTags
                    ? WorkTypeClothingTagRules.LookupTagName(clothingTemplate, type.defName)
                    : null;
                float tagWidth = 0f;
                Rect tagRect = default(Rect);
                string tagLabel = "";
                string shownTagLabel = "";
                string tagTip = "";
                Color? tagTint = null;
                if (showClothingTags)
                {
                    bool missing = tagName != null
                        && !WorkTypeClothingTagRules.TagExists(clothingGlobalNames, tagName);
                    tagLabel = tagName ?? AbysmalOrderedWorkMod.ConfigText(
                        "AbysmalOrderedWork.Config.Rules.WorkTypeClothing.None", "None");
                    tagTip = missing
                        ? AbysmalOrderedWorkMod.ConfigText(
                            "AbysmalOrderedWork.Config.Rules.WorkTypeClothing.MissingTagTip",
                            WorkTypeClothingTagRules.MissingTagTooltipText)
                        : AbysmalOrderedWorkMod.ConfigText(
                            "AbysmalOrderedWork.Config.Rules.WorkTypeClothing.TagButtonTip",
                            "Click to choose one global tag for this WorkType or clear it.");
                    tagTint = missing ? UiColors.WarningText : (Color?)null;
                    float maxTagWidth = Mathf.Max(0f, Mathf.Min(
                        WorkTypeClothingTagRules.CompactTagButtonMaxWidth,
                        swatch.x - RowActionGap - row.x));
                    float minTagWidth = Mathf.Min(
                        WorkTypeClothingTagRules.CompactTagButtonMinWidth, maxTagWidth);
                    tagWidth = WorkTypeClothingTagRules.CompactTagButtonWidth(
                        UiPresetDialog.MeasureTextWidth(tagLabel), minTagWidth, maxTagWidth);
                    tagRect = new Rect(swatch.x - RowActionGap - tagWidth,
                        row.y, tagWidth, row.height);
                    shownTagLabel = WorkTypeClothingTagRules.FitCompactTagButtonLabel(
                        tagLabel,
                        Mathf.Max(0f,
                            tagWidth - WorkTypeClothingTagRules.CompactTagButtonPadding),
                        delegate(string text)
                        {
                            return UiPresetDialog.MeasureTextWidth(text);
                        });
                    if (shownTagLabel != tagLabel)
                    {
                        tagTip += "\n" + tagLabel;
                    }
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
                    TooltipHandler.TipRegion(row, AbysmalOrderedWorkMod.WorkTypeTooltip(type.defName));
                    TooltipHandler.TipRegion(swatch, AbysmalOrderedWorkMod.ConfigText(
                        "AbysmalOrderedWork.Config.Rules.WorkTypeColorSwatchTip",
                        "Click the swatch (left or right) to choose this WorkType's color. Use Reset WorkType colors to restore defaults."));
                }
                if (changed)
                {
                    float changedRight = showClothingTags
                        ? tagRect.x - RowActionGap
                        : swatch.x - RowActionGap;
                    Widgets.Label(new Rect(Mathf.Max(row.x, changedRight - ChangedLabelWidth),
                            row.y, ChangedLabelWidth, UiSpacing.CompactRowHeight),
                        AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.Rules.Changed", "Changed"));
                }
                if (!rowControlHandled && Mouse.IsOver(row)
                    && Event.current.type == EventType.MouseDown && Event.current.button == 1
                    && profile.WorkTypes.TryGetValue(type.defName, out WorkTypeConfig? hiddenConfig)
                    && hiddenConfig != null)
                {
                    hiddenConfig.Hidden = !hiddenConfig.Hidden;
                    hiddenConfig.Visible = true;
                    host.CommitProfile(profile);
                    initialized = false;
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
                                AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.Rules.Changed", "Changed"));
                        }
                    });
            }

            list.Gap(UiSpacing.Pad);
            Rect buttons = list.GetRect(PresetDialogMetrics.ActionRowHeight);
            bool changedOrder = !draft.SequenceEqual(baseline);
            List<PresetDialogButton> actions = new List<PresetDialogButton>
            {
                UiPresetDialog.Button(
                    AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.Rules.ApplyWorkOrder", "Apply work order"),
                    changedOrder
                        ? AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.Rules.ApplyWorkOrderTip", "Apply the reordered WorkTypes.")
                        : AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.Rules.ApplyWorkOrderNoChanges", "No work order changes to apply."),
                    changedOrder, null, 140f),
                UiPresetDialog.Button(
                    AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.Rules.CancelWorkOrder", "Cancel work order"),
                    changedOrder
                        ? AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.Rules.CancelWorkOrderTip", "Discard the work order draft.")
                        : AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.Rules.CancelWorkOrderNoChanges", "No work order changes to cancel."),
                    changedOrder, null, 140f),
                UiPresetDialog.Button(
                    restorePending
                        ? AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.Rules.ConfirmRestoreWorkOrder", "Confirm restore")
                        : AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.Rules.RestoreWorkOrder", "Restore reference order"),
                    canRestore
                        ? (restorePending
                            ? AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.Rules.ConfirmRestoreWorkOrderTip", "Click again to restore the order and visibility from reference.json.")
                            : AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.Rules.RestoreWorkOrderTip", "Restore WorkType order and visibility from reference.json."))
                        : AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.Rules.RestoreWorkOrderNoChanges", "The current order and visibility already match reference.json."),
                    canRestore,
                    restorePending ? UiColors.ConfirmDanger : (Color?)null, 170f)
            };
            if (WorkTypeColorRegistry.HasAnyOverride)
            {
                actions.Add(UiPresetDialog.Button(
                    AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.Rules.ResetWorkTypeColors", "Reset WorkType colors"),
                    AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.Rules.ResetWorkTypeColorsTip", "Restore every WorkType color override to its default deterministic color."),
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
            string hiddenHint = AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.Rules.HiddenHint",
                "Right-click a WorkType row to mark it hidden or visible. Hidden WorkTypes stay active but are invisible in Work tab and Work Control.");
            list.Label(hiddenHint);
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

        private static string RowLabel(List<string> draft, WorkConfigProfile? profile, int index)
        {
            if (index < 0 || index >= draft.Count)
            {
                return "";
            }
            WorkTypeDef? type = DefDatabase<WorkTypeDef>.GetNamedSilentFail(draft[index]);
            string label = (index + 1) + ". " + (type != null ? type.labelShort : draft[index]);
            if (profile != null
                && profile.WorkTypes.TryGetValue(draft[index], out WorkTypeConfig? rowConfig)
                && rowConfig != null && rowConfig.Hidden)
            {
                label += " [" + AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.Rules.HiddenSuffix", "hidden") + "]";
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
            Messages.Message(AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.Rules.OrderRestored",
                "Work type order and visibility restored from reference."), MessageTypeDefOf.TaskCompletion, false);
        }

        private static List<string> BuildReferenceOrder(WorkConfigProfile profile, WorkConfigProfile? reference, List<string>? current)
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