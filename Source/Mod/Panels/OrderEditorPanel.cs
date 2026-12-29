using System;
using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.Config;
using AbysmalOrderedWork.UI;
using AbysmalOrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork
{
    /// <summary>
    /// Giver-order draft and diff. The host owns profile selection and shared status.
    /// </summary>
    internal sealed class OrderEditorPanel
    {
        private List<string> draft = new List<string>();
        private List<string> initial = new List<string>();
        private string draftType = "";
        private bool initialized;
        private float scroll;
        private readonly object scrollOwner = new object();

        internal void Reset()
        {
            initialized = false;
            draft.Clear();
            initial.Clear();
            draftType = "";
            scroll = 0f;
        }

        internal void Draw(Listing_Standard list, AbysmalOrderedWorkMod host, string activeProfile,
            Func<string> getSelected, Action<string> setSelected, Action<string> setStatus)
        {
            string selected = getSelected();
            UiRestartNotice.Draw(list, UiRestartNotice.GiverOrder);
            WorkConfigLoadResult active = WorkConfigStore.LoadCachedActive();
            if (active == null || active.ResolvedProfile != activeProfile)
            {
                active = WorkConfigStore.LoadActiveWithFallback(activeProfile);
            }
            WorkConfigProfile? reference = WorkConfigStore.LoadReference();
            if (active == null || active.Profile == null || string.IsNullOrEmpty(selected))
            {
                list.Label(AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.Order.SelectPrompt", "Choose a WorkType below to compare its giver order."));
                return;
            }
            WorkTypeConfig? current;
            if (!active.Profile.WorkTypes.TryGetValue(selected, out current) || current == null)
            {
                list.Label(AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.Order.NotInProfile", "Selected WorkType is not in the active profile."));
                return;
            }
            if (!initialized || draftType != selected)
            {
                draft = (current.Givers ?? new List<GiverConfig>())
                    .Where(g => g != null).OrderBy(g => g.Order).Select(g => g.DefName).ToList();
                initial = new List<string>(draft);
                draftType = selected;
                initialized = true;
            }

            List<string> referenceGivers = initial.Count > 0 ? new List<string>(initial) : draft.ToList();
            string workLabel = DefDatabase<WorkTypeDef>.GetNamedSilentFail(selected)?.labelShort ?? selected;
            list.Label(string.Format(AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.Order.Header",
                "Giver order — {0}: origin = reference, destination = draft."), workLabel));

            host.BeginReorderDragFrame();
            bool bodyMode = UiDragGhost.DestinationBodyEnabled;
            int sourceIndex = host.ReorderSourceIndex(5);
            int gapIndex = host.ReorderGapIndex(5, bodyMode);
            int visibleGapIndex = UiDragGap.VisibleGapIndex(gapIndex, sourceIndex);
            int visibleCount = UiDragGap.VisibleCount(draft.Count, gapIndex, sourceIndex);
            int draftSlots = UiDragGap.SlotCount(draft.Count, gapIndex, sourceIndex);
            const int VisibleRows = 10;
            const float RowHeight = 24f;
            int rowCount = Mathf.Max(referenceGivers.Count, draftSlots);
            int visibleRows = Mathf.Min(rowCount, VisibleRows);
            Rect columns = list.GetRect(28f + visibleRows * RowHeight);
            Rect scrollOuter = new Rect(columns.x, columns.y + RowHeight, columns.width,
                visibleRows * RowHeight);
            Vector2 scrollVector = new Vector2(0f, scroll);
            UiScrollPane.DrawCustom(scrollOuter, ref scrollVector, rowCount * RowHeight, 0f,
                scrollOwner, delegate(Rect viewport, Rect content)
                {
                    float columnWidth = (viewport.width - UiSpacing.MediumLarge) * 0.5f;
                    Rect left = new Rect(viewport.x, viewport.y, columnWidth, viewport.height);
                    Rect right = new Rect(left.xMax + UiSpacing.MediumLarge, viewport.y, columnWidth,
                        viewport.height);
                    Widgets.DrawBoxSolid(left, UiColors.ColumnBackground);
                    Widgets.DrawBoxSolid(right, UiColors.ColumnBackground);
                    Widgets.Label(new Rect(left.x, columns.y, left.width, 22f), AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.Order.Origin", "Origin (last applied)"));
                    Widgets.Label(new Rect(right.x, columns.y, right.width, 22f), AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.Order.Destination", "Destination (current)"));

                    float viewTop = scrollVector.y;
                    float viewBottom = scrollVector.y + viewport.height;
                    float rightX = columnWidth + UiSpacing.MediumLarge;
                    UiScrollPane.BeginContentGroup(viewport, content, scrollVector);
                    try
                    {
                        for (int i = 0; i < referenceGivers.Count; i++)
                        {
                            float y = i * RowHeight;
                            if (y + RowHeight <= viewTop || y >= viewBottom)
                            {
                                continue;
                            }
                            Rect row = new Rect(0f, y, columnWidth, 22f);
                            UiZebra.Draw(row, i);
                            Widgets.DrawBoxSolid(row, new Color(0.20f, 0.25f, 0.30f, 0.45f));
                            Widgets.LabelEllipses(new Rect(row.x + UiSpacing.Pad, row.y,
                                row.width - UiSpacing.Small, row.height), (i + 1) + ". " + referenceGivers[i]);
                        }

                        int slot = 0;
                        for (int i = 0; i < draft.Count; i++)
                        {
                            if (UiDragGap.Hidden(i, sourceIndex, gapIndex))
                            {
                                continue;
                            }
                            int visibleIndex = UiDragGap.VisibleIndex(i, sourceIndex, gapIndex);
                            if (gapIndex != UiDragGap.NoGap && visibleIndex == visibleGapIndex)
                            {
                                float gapY = slot * RowHeight;
                                if (gapY + RowHeight > viewTop && gapY < viewBottom)
                                {
                                    UiDragGhost.DrawDestination(new Rect(rightX, gapY, columnWidth, 22f),
                                        UiDragAxis.Horizontal, true, true, null, RowLabel(sourceIndex));
                                }
                                slot++;
                            }
                            float y = slot * RowHeight;
                            if (y + RowHeight > viewTop && y < viewBottom)
                            {
                                Rect row = new Rect(rightX, y, columnWidth, 22f);
                                UiZebra.Draw(row, i);
                                bool dragging = host.IsReorderDragging(5);
                                AbysmalOrderedWorkMod.DrawReorderRowSurface(row, RowLabel(i),
                                    !dragging && Mouse.IsOver(row), false);
                                host.HandleReorderRowInput(5, i, draft[i], row);
                                if (!bodyMode && host.IsReorderDragging(5) && host.ReorderTargetIndex(5) == i)
                                {
                                    UiDragGhost.DrawDestination(row, UiDragAxis.Horizontal,
                                        host.ReorderTargetBefore(5), false);
                                }
                            }
                            slot++;
                        }
                        if (gapIndex != UiDragGap.NoGap && visibleGapIndex == visibleCount)
                        {
                            float gapY = slot * RowHeight;
                            if (gapY + RowHeight > viewTop && gapY < viewBottom)
                            {
                                UiDragGhost.DrawDestination(new Rect(rightX, gapY, columnWidth, 22f),
                                    UiDragAxis.Horizontal, true, true, null, RowLabel(sourceIndex));
                            }
                        }
                        host.EndReorderRows(5, draft.Count, MoveDraft);
                    }
                    finally
                    {
                        UiScrollPane.EndContentGroup();
                    }

                    if (host.IsReorderDragging(5) && host.ReorderTargetIndex(5) >= 0
                        && sourceIndex >= 0 && sourceIndex < draft.Count)
                    {
                        string previewLabel = RowLabel(sourceIndex);
                        UiDragGhost.DrawFloating(null, previewLabel, Event.current.mousePosition,
                            new Vector2(0f, UiSpacing.ControlHeight),
                            delegate(Rect card)
                            {
                                AbysmalOrderedWorkMod.DrawReorderRowSurface(card, previewLabel, false, true);
                            });
                    }
                });
            scroll = scrollVector.y;

            Rect buttons = list.GetRect(PresetDialogMetrics.ActionRowHeight);
            bool changed = !draft.SequenceEqual(initial);
            int action = UiPresetDialog.DrawActionRow(buttons, new[]
            {
                UiPresetDialog.Button(
                    AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.Order.Apply", "Apply giver order"),
                    null, changed, null, 138f),
                UiPresetDialog.Button(
                    AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.Order.Cancel", "Cancel giver order"),
                    null, changed, null, 138f)
            });
            if (action == 0)
            {
                Apply(host, active.Profile, selected, setStatus);
            }
            else if (action == 1)
            {
                draft = new List<string>(initial);
                initialized = true;
            }
        }

        private string RowLabel(int index)
        {
            if (index < 0 || index >= draft.Count)
            {
                return "";
            }
            return (index + 1) + ". " + draft[index];
        }

        private void MoveDraft(int from, int to)
        {
            if (from < 0 || from >= draft.Count || to < 0 || to >= draft.Count || from == to)
            {
                return;
            }
            string value = draft[from];
            draft.RemoveAt(from);
            draft.Insert(to, value);
        }

        private void Apply(AbysmalOrderedWorkMod host, WorkConfigProfile profile, string selected, Action<string> setStatus)
        {
            if (profile == null || string.IsNullOrEmpty(selected)
                || !profile.WorkTypes.TryGetValue(selected, out WorkTypeConfig? current)
                || current == null)
            {
                return;
            }
            current.Givers = current.Givers ?? new List<GiverConfig>();
            for (int i = 0; i < draft.Count; i++)
            {
                GiverConfig giver = current.Givers.FirstOrDefault(g => g != null && g.DefName == draft[i]);
                if (giver != null)
                {
                    giver.Order = i;
                }
            }
            current.Givers = current.Givers.OrderBy(g => g.Order).ToList();
            host.CommitProfile(profile);
            setStatus(string.Format(AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.GiverOrder.Applied",
                "Giver order for {0} applied."), selected));
            Messages.Message(string.Format(AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.GiverOrder.Saved",
                "Giver order saved for {0}."), selected), MessageTypeDefOf.TaskCompletion, false);
            initialized = false;
        }
    }
}