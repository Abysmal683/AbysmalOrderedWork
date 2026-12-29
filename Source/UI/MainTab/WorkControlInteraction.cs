using System;
using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Services;
using AbysmalOrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI
{
    /// <summary>
    /// Owns Work Control drag state and the palette/card drop actions.
    /// </summary>
    internal sealed class WorkControlInteraction
    {
        private readonly UiDragState cardDrag = new UiDragState("workcontrol-card", slotIndex: true);
        private readonly UiDragState paletteDrag = new UiDragState("workcontrol-palette", slotIndex: true);
        private readonly UiDragState zonePaintDrag = new UiDragState("workcontrol-zone-paint");

        // Drag payloads referenced by the shared index/key state.
        private Pawn? dragPawn;
        private int dragCount;
        private WorkTypeDef? paletteWorkType;
        private Pawn? paletteHoverPawn;

        // R33 S24 zone column paint state: the source zone stays fixed while the
        // pointer paints every traversed pawn row.
        private Pawn? zonePaintPawn;
        private Map? zonePaintMap;
        private Area? zonePaintArea;
        private int zonePaintStartRow = -1;
        private int zonePaintLastRow = -1;
        private bool zonePaintSoundPlayed;
        private readonly HashSet<int> zonePaintPaintedRows = new HashSet<int>();

        // R16/R34 S30: clear payload/hover fields whenever the central release poll
        // ends a drag outside the panel, so no stale card/palette/paint preview survives.
        internal void PollReleasedDrags()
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
            if (zonePaintDrag.CancelIfReleased())
            {
                ResetZonePaintPayload();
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
                return cardDrag.IsAny || paletteDrag.IsAny || zonePaintDrag.IsAny;
            }
        }

        internal bool ZonePaintActive
        {
            get
            {
                PollReleasedDrags();
                return zonePaintDrag.IsAny && zonePaintDrag.Moved
                    && zonePaintPawn != null;
            }
        }

        internal Area? ZonePaintArea
        {
            get
            {
                PollReleasedDrags();
                return zonePaintArea;
            }
        }

        internal void BeginPaletteDrag(WorkTypeDef type)
        {
            if (type == null)
            {
                return;
            }
            if (zonePaintDrag.IsAny)
            {
                ClearZonePaint();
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
            float zoneExtent = AbysmalOrderedWorkSettings.ZoneSystemEnabled
                && AbysmalOrderedWorkMod.Settings != null
                && AbysmalOrderedWorkMod.Settings.workControlZoneColumn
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
            if (zonePaintDrag.IsAny)
            {
                ClearZonePaint();
            }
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
        /// R33 S24: records a zone-cell press. A release without dragging opens
        /// the picker; crossing the drag threshold paints the source zone across
        /// every traversed pawn row.
        /// </summary>
        internal bool BeginZonePaint(Pawn pawn, Map map, Area? area, int rowIndex)
        {
            if (pawn == null || map == null || rowIndex < 0)
            {
                return false;
            }
            PollReleasedDrags();
            if (IsAnyDragging)
            {
                return false;
            }
            ResetZonePaintPayload();
            zonePaintPawn = pawn;
            zonePaintMap = map;
            zonePaintArea = area;
            zonePaintStartRow = rowIndex;
            zonePaintLastRow = rowIndex;
            zonePaintPaintedRows.Clear();
            zonePaintPaintedRows.Add(rowIndex);
            return zonePaintDrag.Begin(rowIndex, pawn.ThingID ?? "",
                Event.current.mousePosition);
        }

        /// <summary>
        /// R33 S24: drives the active zone paint from the column's local mouse
        /// coordinates, assigning every traversed row continuously and finishing
        /// (or opening the picker for a plain click) on release.
        /// </summary>
        internal void UpdateZonePaint(List<Pawn> colonists, float viewHeight, float scrollY)
        {
            PollReleasedDrags();
            if (!zonePaintDrag.IsAny || zonePaintPawn == null || zonePaintMap == null)
            {
                return;
            }
            if (Find.CurrentMap != zonePaintMap)
            {
                ClearZonePaint();
                return;
            }
            Event? current = Event.current;
            if (current == null)
            {
                return;
            }
            Vector2 mouse = current.mousePosition;
            float rowHeight = WorkControlMetrics.RowHeight;
            Map paintMap = zonePaintMap;
            Area? paintArea = zonePaintArea;
            if (colonists == null)
            {
                return;
            }
            int rowCount = colonists.Count;
            bool moved = zonePaintDrag.UpdateMoved(mouse,
                WorkControlZoneColumnMetrics.PaintDragThreshold);
            if (moved && rowCount > 0)
            {
                int row = WorkControlZoneColumnMetrics.PaintRowAt(mouse.x, mouse.y,
                    scrollY, viewHeight, rowHeight, rowCount);
                if (row >= 0)
                {
                    List<int> traversed = WorkControlZoneColumnMetrics.TraversedRows(
                        zonePaintLastRow, row, rowCount);
                    bool assignedAny = false;
                    foreach (int targetRow in traversed)
                    {
                        if (!zonePaintPaintedRows.Add(targetRow))
                        {
                            continue;
                        }
                        if (targetRow < 0 || targetRow >= colonists.Count)
                        {
                            continue;
                        }
                        Pawn? target = colonists[targetRow];
                        if (target != null && !target.Destroyed)
                        {
                            AssignZoneToPawn(target, paintMap, paintArea,
                                playSound: false);
                            assignedAny = true;
                        }
                    }
                    if (assignedAny && !zonePaintSoundPlayed)
                    {
                        zonePaintSoundPlayed = true;
                        PlayZoneAssignSound();
                    }
                    zonePaintLastRow = row;
                }
            }
            if (current.type != EventType.MouseUp)
            {
                return;
            }
            bool click = !zonePaintDrag.Moved;
            int releaseRow = WorkControlZoneColumnMetrics.CellAt(mouse.x, mouse.y,
                scrollY, viewHeight, rowHeight, rowCount);
            Pawn? sourcePawn = zonePaintPawn;
            Map? sourceMap = zonePaintMap;
            int startRow = zonePaintStartRow;
            ClearZonePaint();
            if (click && sourcePawn != null && sourceMap != null
                && releaseRow == startRow)
            {
                OpenZoneMenu(sourcePawn, sourceMap);
            }
            current.Use();
        }

        private void ClearZonePaint()
        {
            zonePaintDrag.Cancel();
            ResetZonePaintPayload();
        }

        private void ResetZonePaintPayload()
        {
            zonePaintPawn = null;
            zonePaintMap = null;
            zonePaintArea = null;
            zonePaintStartRow = -1;
            zonePaintLastRow = -1;
            zonePaintSoundPlayed = false;
            zonePaintPaintedRows.Clear();
        }

        /// <summary>
        /// Zone picker for one pawn cell (R33 S25): scrollable searchable picker
        /// with Unrestricted plus every assignable area of the current map,
        /// written through the shared zone assignment service.
        /// </summary>
        internal void OpenZoneMenu(Pawn pawn, Map? map)
        {
            if (pawn == null || map == null)
            {
                return;
            }
            Find.WindowStack.Add(new Dialog_ZonePicker(map,
                AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T(
                    "AbysmalOrderedWork.Zone.Picker.Title", "Choose zone"),
                delegate(Area? area)
                {
                    AssignZoneToPawn(pawn, map, area);
                }));
        }

        /// <summary>
        /// Header zone picker (R33 S25): scrollable searchable picker applied to
        /// every colonist of the map through the existing bulk semantics.
        /// </summary>
        internal static void OpenApplyAllZoneMenu(Map? map)
        {
            if (map == null)
            {
                return;
            }
            Find.WindowStack.Add(new Dialog_ZonePicker(map,
                AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T(
                    "AbysmalOrderedWork.Zone.Picker.ApplyAllTitle", "Apply to all colonists"),
                delegate(Area? area)
                {
                    if (ZoneAssignmentService.ApplyToAllPawnsInMap(map, area) > 0)
                    {
                        PlayZoneAssignSound();
                    }
                }));
        }

        private void AssignZoneToPawn(Pawn pawn, Map map, Area? area,
            bool playSound = true)
        {
            if (paletteDrag.IsAny)
            {
                CancelPaletteDrag();
            }
            ZoneAssignmentService.AssignPawn(pawn, map, area);
            if (playSound)
            {
                PlayZoneAssignSound();
            }
        }

        /// <summary>
        /// R34 S30: vanilla allowed-area placement one-shot when it exists; falls back
        /// to a no-op when the SoundDef is missing or undefined.
        /// </summary>
        private static void PlayZoneAssignSound()
        {
            SoundDef? sound = SoundDefOf.Designate_ZoneAdd_AllowedArea;
            if (sound == null || SoundDefHelper.NullOrUndefined(sound))
            {
                return;
            }
            sound.PlayOneShotOnCamera();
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
                    options.Add(new FloatMenuOption(label + AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.WorkControl.IncapableSuffix", " - Incapable"), null));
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
                options.Add(new FloatMenuOption(AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.WorkControl.NothingAdd", "Nothing available to add"), null));
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }
    }
}
