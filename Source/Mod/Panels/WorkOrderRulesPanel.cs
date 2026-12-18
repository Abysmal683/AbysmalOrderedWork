using System;
using System.Collections.Generic;
using System.Linq;
using OrderedWork.Config;
using OrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;

namespace OrderedWork
{
    /// <summary>
    /// WorkType order draft plus global recommendation pins. It owns the draft state;
    /// the host supplies section drawing, drag visuals and profile selection.
    /// </summary>
    internal sealed class WorkOrderRulesPanel
    {
        private readonly List<string> draft = new List<string>();
        private readonly List<string> baseline = new List<string>();
        private bool initialized;
        private bool restorePending;
        private string? cachedProfile;

        internal void Draw(Listing_Standard list, OrderedWorkMod host, string activeProfile)
        {
            if (cachedProfile != activeProfile)
            {
                cachedProfile = activeProfile;
                initialized = false;
            }
            WorkConfigProfile? profile = WorkConfigStore.LoadEditingProfile(activeProfile);
            WorkConfigProfile? reference = WorkConfigStore.LoadReference();
            List<string> referenceOrder = BuildReferenceOrder(profile, reference, draft);
            bool canRestore = reference != null && referenceOrder.Count > 0 && !draft.SequenceEqual(referenceOrder);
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

            host.BeginReorderDragFrame();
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
                    UiDragGhost.DrawDestination(list.GetRect(24f), UiDragAxis.Horizontal,
                        true, true, null, gapLabel);
                }
                int i = existing[v];
                WorkTypeDef? type = DefDatabase<WorkTypeDef>.GetNamedSilentFail(draft[i]);
                if (type == null)
                {
                    continue;
                }
                Rect row = list.GetRect(24f);
                UiZebra.Draw(row, i);
                string rowLabel = RowLabel(draft, profile, i);
                bool dragging = host.IsReorderDragging(1);
                OrderedWorkMod.DrawReorderRowSurface(row, rowLabel, !dragging && Mouse.IsOver(row), false);
                if (!dragging)
                {
                    TooltipHandler.TipRegion(row, OrderedWorkMod.WorkTypeTooltip(type.defName));
                }
                bool changed = i >= baseline.Count || draft[i] != baseline[i];
                if (changed)
                {
                    Widgets.Label(new Rect(row.xMax - 86f, row.y, 60f, 20f),
                        OrderedWorkMod.ConfigText("OrderedWork.Config.Rules.Changed", "Changed"));
                }
                if (Mouse.IsOver(row) && Event.current.type == EventType.MouseDown && Event.current.button == 1
                    && profile.WorkTypes.TryGetValue(type.defName, out WorkTypeConfig? hiddenConfig)
                    && hiddenConfig != null)
                {
                    hiddenConfig.Hidden = !hiddenConfig.Hidden;
                    hiddenConfig.Visible = true;
                    host.CommitProfile(profile);
                    initialized = false;
                    Event.current.Use();
                }
                host.HandleReorderRowInput(1, i, draft[i], row);
                if (!bodyMode && host.IsReorderDragging(1) && host.ReorderTargetIndex(1) == i)
                {
                    UiDragGhost.DrawDestination(row, UiDragAxis.Horizontal,
                        host.ReorderTargetBefore(1), false);
                }
            }
            if (gapIndex != UiDragGap.NoGap && visibleGapIndex == visibleCount)
            {
                UiDragGhost.DrawDestination(list.GetRect(24f), UiDragAxis.Horizontal,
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
                    new Vector2(0f, 24f),
                    delegate(Rect card)
                    {
                        OrderedWorkMod.DrawReorderRowSurface(card, previewLabel, false, true);
                        if (previewChanged)
                        {
                            Widgets.Label(new Rect(card.xMax - 86f, card.y, 60f, 20f),
                                OrderedWorkMod.ConfigText("OrderedWork.Config.Rules.Changed", "Changed"));
                        }
                    });
            }

            list.Gap(UiSpacing.Pad);
            Rect buttons = list.GetRect(PresetDialogMetrics.ActionRowHeight);
            bool changedOrder = !draft.SequenceEqual(baseline);
            int action = UiPresetDialog.DrawActionRow(buttons, new[]
            {
                UiPresetDialog.Button(
                    OrderedWorkMod.ConfigText("OrderedWork.Config.Rules.ApplyWorkOrder", "Apply work order"),
                    changedOrder
                        ? OrderedWorkMod.ConfigText("OrderedWork.Config.Rules.ApplyWorkOrderTip", "Apply the reordered WorkTypes.")
                        : OrderedWorkMod.ConfigText("OrderedWork.Config.Rules.ApplyWorkOrderNoChanges", "No work order changes to apply."),
                    changedOrder, null, 140f),
                UiPresetDialog.Button(
                    OrderedWorkMod.ConfigText("OrderedWork.Config.Rules.CancelWorkOrder", "Cancel work order"),
                    changedOrder
                        ? OrderedWorkMod.ConfigText("OrderedWork.Config.Rules.CancelWorkOrderTip", "Discard the work order draft.")
                        : OrderedWorkMod.ConfigText("OrderedWork.Config.Rules.CancelWorkOrderNoChanges", "No work order changes to cancel."),
                    changedOrder, null, 140f),
                UiPresetDialog.Button(
                    restorePending
                        ? OrderedWorkMod.ConfigText("OrderedWork.Config.Rules.ConfirmRestoreWorkOrder", "Confirm restore")
                        : OrderedWorkMod.ConfigText("OrderedWork.Config.Rules.RestoreWorkOrder", "Restore reference order"),
                    canRestore
                        ? (restorePending
                            ? OrderedWorkMod.ConfigText("OrderedWork.Config.Rules.ConfirmRestoreWorkOrderTip", "Click again to restore the order from reference.json.")
                            : OrderedWorkMod.ConfigText("OrderedWork.Config.Rules.RestoreWorkOrderTip", "Restore WorkType order from reference.json."))
                        : OrderedWorkMod.ConfigText("OrderedWork.Config.Rules.RestoreWorkOrderNoChanges", "The current order already matches reference.json."),
                    canRestore,
                    restorePending ? UiColors.ConfirmDanger : (Color?)null, 170f)
            });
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

            list.Gap(UiSpacing.Pad);
            string hiddenHint = OrderedWorkMod.ConfigText("OrderedWork.Config.Rules.HiddenHint",
                "Right-click a WorkType row to mark it hidden or visible. Hidden WorkTypes stay active but are invisible in Work tab and Work Control.");
            list.Label(hiddenHint);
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
                label += " [" + OrderedWorkMod.ConfigText("OrderedWork.Config.Rules.HiddenSuffix", "hidden") + "]";
            }
            return label;
        }

        private void RestoreReference(OrderedWorkMod host, string activeProfile)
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
                }
            }

            host.CommitProfile(profile);
            draft.Clear();
            draft.AddRange(restored);
            baseline.Clear();
            baseline.AddRange(restored);
            Messages.Message(OrderedWorkMod.ConfigText("OrderedWork.Config.Rules.OrderRestored",
                "Work type order restored from reference."), MessageTypeDefOf.TaskCompletion, false);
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

        private void Apply(OrderedWorkMod host, string activeProfile)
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
            Messages.Message(OrderedWorkMod.ConfigText("OrderedWork.Config.Helpers.OrderApplied", "Work type order applied."), MessageTypeDefOf.TaskCompletion, false);
        }
    }
}