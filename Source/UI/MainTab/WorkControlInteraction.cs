using System;
using System.Collections.Generic;
using System.Linq;
using OrderedWork.Services;
using OrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;

namespace OrderedWork.UI
{
    /// <summary>
    /// Owns Work Control drag state and the palette/card drop actions.
    /// </summary>
    internal sealed class WorkControlInteraction
    {
        private readonly UiDragState cardDrag = new UiDragState("workcontrol-card", slotIndex: true);
        private readonly UiDragState paletteDrag = new UiDragState("workcontrol-palette", slotIndex: true);

        // Drag payloads referenced by the shared index/key state.
        private Pawn? dragPawn;
        private int dragCount;
        private WorkTypeDef? paletteWorkType;
        private Pawn? paletteHoverPawn;

        // R16: clear payload/hover fields whenever the central release poll ends a
        // drag outside the panel, so no stale card/palette preview survives.
        private void PollReleasedDrags()
        {
            if (cardDrag.CancelIfReleased())
            {
                dragPawn = null;
                dragCount = 0;
            }
            if (paletteDrag.CancelIfReleased())
            {
                paletteWorkType = null;
                paletteHoverPawn = null;
            }
        }

        internal bool Dragging
        {
            get
            {
                PollReleasedDrags();
                return cardDrag.IsAny;
            }
        }

        internal Pawn? DragPawn
        {
            get
            {
                PollReleasedDrags();
                return dragPawn;
            }
        }

        internal int DragSourceIndex
        {
            get
            {
                PollReleasedDrags();
                return cardDrag.SourceIndex;
            }
        }

        internal int DragTargetIndex
        {
            get
            {
                PollReleasedDrags();
                return cardDrag.TargetIndex;
            }
        }

        internal int DragCount
        {
            get
            {
                PollReleasedDrags();
                return dragCount;
            }
        }

        internal bool DraggingPalette
        {
            get
            {
                PollReleasedDrags();
                return paletteDrag.IsAny;
            }
        }

        internal WorkTypeDef? PaletteWorkType
        {
            get
            {
                PollReleasedDrags();
                return paletteWorkType;
            }
        }

        internal Pawn? PaletteHoverPawn
        {
            get
            {
                PollReleasedDrags();
                return paletteHoverPawn;
            }
        }

        internal int PaletteDropIndex
        {
            get
            {
                PollReleasedDrags();
                return paletteDrag.TargetIndex >= 0 ? paletteDrag.TargetIndex : 0;
            }
        }

        internal bool IsAnyDragging
        {
            get
            {
                PollReleasedDrags();
                return cardDrag.IsAny || paletteDrag.IsAny;
            }
        }

        internal void BeginPaletteDrag(WorkTypeDef type)
        {
            if (type == null)
            {
                return;
            }
            if (paletteDrag.IsAny)
            {
                paletteDrag.Cancel();
            }
            paletteDrag.Begin(0, type.defName, Event.current.mousePosition);
            paletteWorkType = type;
            paletteHoverPawn = null;
        }

        internal void CancelPaletteDrag()
        {
            paletteDrag.Cancel();
            paletteWorkType = null;
            paletteHoverPawn = null;
        }

        internal void UpdatePaletteDrag(Rect bodyRect, float leftWidth, List<Pawn> colonists, Vector2 gridScroll)
        {
            PollReleasedDrags();
            if (!paletteDrag.IsAny || paletteWorkType == null)
            {
                return;
            }

            Vector2 mouse = Event.current.mousePosition;
            paletteHoverPawn = null;
            int dropIndex = 0;
            string targetKey = "";
            float zoneExtent = OrderedWorkMod.Settings != null
                && OrderedWorkMod.Settings.workControlZoneColumn
                ? WorkControlZoneColumnMetrics.ColumnExtent(true)
                : 0f;
            float laneLeft = bodyRect.x + leftWidth + zoneExtent;

            if (bodyRect.Contains(mouse) && (zoneExtent <= 0f || mouse.x >= laneLeft))
            {
                float contentY = mouse.y - bodyRect.y + gridScroll.y;
                int row = Mathf.FloorToInt(contentY / WorkControlMetrics.RowHeight);
                if (row >= 0 && row < colonists.Count)
                {
                    Pawn hoverPawn = colonists[row];
                    paletteHoverPawn = hoverPawn;
                    int laneCount = WorkControlRows.BuildLane(hoverPawn).types.Count;
                    float contentX = mouse.x - laneLeft + gridScroll.x;
                    dropIndex = WorkControlMetrics.SlotAtX(contentX, laneCount);
                    targetKey = hoverPawn.ThingID ?? "";
                }
            }

            paletteDrag.Hover(new UiDragTarget(dropIndex, targetKey, true), mouse);

            if (Event.current.type == EventType.MouseUp)
            {
                WorkTypeDef? type = paletteWorkType;
                Pawn? hovered = paletteHoverPawn;
                paletteDrag.TryComplete(out UiDragResult paletteDrop);
                int drop = paletteDrop.TargetIndex >= 0 ? paletteDrop.TargetIndex : dropIndex;
                if (hovered != null && type != null)
                {
                    List<Pawn> selected = GetSelectedColonists();
                    List<Pawn> targets;
                    if (selected.Count >= 2 && selected.Contains(hovered))
                    {
                        targets = selected;
                    }
                    else
                    {
                        targets = new List<Pawn> { hovered };
                    }
                    WorkTypePaletteView.ApplyDrop(type, hovered, drop, targets);
                }
                paletteWorkType = null;
                paletteHoverPawn = null;
                Event.current.Use();
            }
        }

        internal void HandleDrop(Vector2 gridScroll)
        {
            PollReleasedDrags();
            if (!cardDrag.IsAny)
            {
                return;
            }

            Vector2 mouse = Event.current.mousePosition;
            int slot = WorkControlMetrics.SlotAtX(mouse.x, dragCount);
            cardDrag.Hover(new UiDragTarget(slot, "", true), mouse);
            if (Event.current.type != EventType.MouseUp)
            {
                return;
            }

            bool moved = cardDrag.TryComplete(out UiDragResult result);
            Pawn? pawn = dragPawn;
            dragPawn = null;

            int from = result.SourceIndex;
            int targetSlot = result.TargetIndex;
            if (moved && pawn != null && from >= 0 && targetSlot >= 0
                && targetSlot != from + 1)
            {
                List<string> ids = new List<string>(WorkControlRows.BuildLane(pawn).ids);
                if (from < ids.Count)
                {
                    string movedId = ids[from];
                    ids.RemoveAt(from);
                    int insert = targetSlot;
                    if (insert > from)
                    {
                        insert--;
                    }
                    ids.Insert(Mathf.Clamp(insert, 0, ids.Count), movedId);
                    WorkOrderService.SaveAndApply(pawn, ids);
                }
            }
            Event.current.Use();
        }

        internal void BeginCardDrag(Pawn pawn, int index, string key, int count)
        {
            if (cardDrag.IsAny)
            {
                cardDrag.Cancel();
            }
            cardDrag.Begin(index, key, Event.current.mousePosition);
            dragPawn = pawn;
            dragCount = count;
        }

        internal static List<Pawn> GetSelectedColonists()
        {
            if (Find.Selector == null)
            {
                return new List<Pawn>();
            }
            return Find.Selector.SelectedPawns
                .Where(p => p != null && !p.Destroyed && p.IsFreeColonist)
                .ToList();
        }

        /// <summary>
        /// Zone picker for one pawn cell (R30 S11): Unrestricted plus every
        /// assignable area of the pawn's current map, written through the shared
        /// zone assignment service so bindings and live restrictions stay in sync.
        /// </summary>
        internal void OpenZoneMenu(Pawn pawn, Map? map)
        {
            if (pawn == null || map == null)
            {
                return;
            }
            List<FloatMenuOption> options = new List<FloatMenuOption>
            {
                new FloatMenuOption(UnrestrictedLabel(), delegate
                {
                    AssignZoneToPawn(pawn, map, null);
                })
            };
            foreach (Area area in ZoneAssignmentService.AssignableAreas(map))
            {
                Area captured = area;
                options.Add(new FloatMenuOption(captured.Label ?? "", delegate
                {
                    AssignZoneToPawn(pawn, map, captured);
                }));
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }

        /// <summary>
        /// Header zone picker (R30 S12): Unrestricted plus the current map areas,
        /// applied to every colonist of the map through the existing bulk semantics.
        /// </summary>
        internal static void OpenApplyAllZoneMenu(Map? map)
        {
            if (map == null)
            {
                return;
            }
            List<FloatMenuOption> options = new List<FloatMenuOption>
            {
                new FloatMenuOption(UnrestrictedLabel(), delegate
                {
                    ZoneAssignmentService.ApplyToAllPawnsInMap(map, null);
                })
            };
            foreach (Area area in ZoneAssignmentService.AssignableAreas(map))
            {
                Area captured = area;
                options.Add(new FloatMenuOption(captured.Label ?? "", delegate
                {
                    ZoneAssignmentService.ApplyToAllPawnsInMap(map, captured);
                }));
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private void AssignZoneToPawn(Pawn pawn, Map map, Area? area)
        {
            if (paletteDrag.IsAny)
            {
                CancelPaletteDrag();
            }
            ZoneAssignmentService.AssignPawn(pawn, map, area);
        }

        private static string UnrestrictedLabel()
        {
            return OrderedWork.Localization.OrderedWorkText.T(
                "OrderedWork.Common.Unrestricted", "Unrestricted");
        }

        internal static void OpenAddMenu(Pawn pawn, List<string> currentOrder, List<WorkTypeDef> available)
        {
            HashSet<string> inOrder = new HashSet<string>(currentOrder);
            List<FloatMenuOption> options = new List<FloatMenuOption>();

            foreach (WorkTypeDef workType in available)
            {
                if (inOrder.Contains(workType.defName))
                {
                    continue;
                }

                SkillRecord? bestSkill = WorkTypePaletteView.SafeBestSkill(pawn, workType, out _);
                string levelText = bestSkill != null ? bestSkill.Level.ToString() : "-";
                string label = WorkTypePaletteView.DisplayName(workType) + " [" + levelText + "]";

                if (WorkOrderService.IsIncapable(pawn, workType))
                {
                    options.Add(new FloatMenuOption(label + OrderedWork.Localization.OrderedWorkText.T("OrderedWork.WorkControl.IncapableSuffix", " - Incapable"), null));
                    continue;
                }

                WorkTypeDef local = workType;
                options.Add(new FloatMenuOption(label, delegate
                {
                    List<string> updated = WorkOrderService.GetOrder(pawn);
                    if (!updated.Contains(local.defName))
                    {
                        updated.Add(local.defName);
                        WorkOrderService.SaveAndApply(pawn, updated);
                    }
                }));
            }

            if (options.Count == 0)
            {
                options.Add(new FloatMenuOption(OrderedWork.Localization.OrderedWorkText.T("OrderedWork.WorkControl.NothingAdd", "Nothing available to add"), null));
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }
    }
}
