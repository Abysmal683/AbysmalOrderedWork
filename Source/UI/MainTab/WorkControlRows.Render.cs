using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Data;
using AbysmalOrderedWork.Services;
using RimWorld;
using UnityEngine;
using Verse;
using AbysmalOrderedWork.UI.Layout;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI
{
    internal static partial class WorkControlRows
    {
        internal static void DrawPawnColumn(List<Pawn> colonists, Rect viewport,
            float leftWidth, float scrollY, WorkControlInteraction interaction)
        {
            GUI.BeginGroup(viewport);
            try
            {
                for (int i = 0; i < colonists.Count; i++)
                {
                    float y = i * WorkControlMetrics.RowHeight - scrollY;
                    if (y + WorkControlMetrics.RowHeight < 0f || y > viewport.height)
                    {
                        continue;
                    }

                    Pawn pawn = colonists[i];
                    Rect rowRect = new Rect(0f, y, leftWidth, WorkControlMetrics.RowHeight);

                    Widgets.DrawBoxSolid(rowRect, UiColors.PanelBody);
                    if (i % 2 == 1)
                    {
                        Widgets.DrawBoxSolid(rowRect, UiColors.RowZebra);
                    }
                    DrawRowState(rowRect, pawn);

                    float portraitSize = Mathf.Min(32f, WorkControlMetrics.RowHeight - UiSpacing.RowPadding);
                    Rect portraitRect = new Rect(UiSpacing.Pad, y + (WorkControlMetrics.RowHeight - portraitSize) / UiSpacing.Micro, portraitSize, portraitSize);
                    RenderTexture portrait = PortraitsCache.Get(pawn, new Vector2(portraitSize, portraitSize), Rot4.South);
                    if (portrait != null)
                    {
                        GUI.DrawTexture(portraitRect, portrait);
                    }

                    float infoWidth = leftWidth >= 170f ? 46f : 0f;
                    float textX = portraitRect.xMax + UiSpacing.Pad;
                    float textWidth = Mathf.Max(16f, leftWidth - textX - infoWidth - WorkControlMetrics.ColumnGutter - UiSpacing.Micro);
                    string? title = pawn.story != null ? pawn.story.Title : null;

                    TextAnchor previous = Text.Anchor;
                    Text.Anchor = TextAnchor.MiddleLeft;
                    bool previousWrap = Text.WordWrap;
                    Text.WordWrap = false;

                    if (!string.IsNullOrEmpty(title))
                    {
                        Widgets.LabelEllipses(new Rect(textX, y, textWidth, WorkControlMetrics.RowHeight / UiSpacing.Micro), PawnLabel(pawn));

                        GameFont previousFont = Text.Font;
                        Color previousColor = GUI.color;
                        Text.Font = GameFont.Tiny;
                        GUI.color = new Color(0.75f, 0.75f, 0.75f);
                        Widgets.LabelEllipses(new Rect(textX, y + WorkControlMetrics.RowHeight / UiSpacing.Micro, textWidth, WorkControlMetrics.RowHeight / UiSpacing.Micro), title);
                        GUI.color = previousColor;
                        Text.Font = previousFont;
                    }
                    else
                    {
                        Widgets.LabelEllipses(new Rect(textX, y, textWidth, WorkControlMetrics.RowHeight), PawnLabel(pawn));
                    }
                    Text.WordWrap = previousWrap;
                    Text.Anchor = previous;

                    if (infoWidth > 0f)
                    {
                        GameFont previousInfoFont = Text.Font;
                        Color previousInfoColor = GUI.color;
                        TextAnchor previousInfoAnchor = Text.Anchor;
                        Text.Font = GameFont.Tiny;
                        Text.Anchor = TextAnchor.MiddleRight;
                        GUI.color = new Color(0.72f, 0.72f, 0.72f);
                        Rect infoRect = new Rect(leftWidth - infoWidth - WorkControlMetrics.ColumnGutter - UiSpacing.Micro, y, infoWidth, WorkControlMetrics.RowHeight);
                        Widgets.Label(new Rect(infoRect.x, y, infoRect.width, WorkControlMetrics.RowHeight / UiSpacing.Micro),
                            pawn.ageTracker != null ? pawn.ageTracker.AgeBiologicalYears + AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.YearsShort", "y") : "");
                        Widgets.Label(new Rect(infoRect.x, y + WorkControlMetrics.RowHeight / UiSpacing.Micro, infoRect.width, WorkControlMetrics.RowHeight / UiSpacing.Micro), HealthShort(pawn));
                        GUI.color = previousInfoColor;
                        Text.Anchor = previousInfoAnchor;
                        Text.Font = previousInfoFont;
                    }

                    if (!interaction.IsAnyDragging && Mouse.IsOver(rowRect))
                    {
                        TooltipHandler.TipRegion(rowRect, PawnTooltip(pawn));
                    }

                    Rect nameRect = new Rect(0f, y, leftWidth, WorkControlMetrics.RowHeight);
                    if (Event.current.type == EventType.MouseDown
                        && Event.current.button == 1
                        && nameRect.Contains(Event.current.mousePosition))
                    {
                        OpenWorkCopyPasteMenu(pawn);
                        Event.current.Use();
                    }
                    else if (Event.current.type == EventType.MouseDown
                        && Event.current.button == 0
                        && nameRect.Contains(Event.current.mousePosition))
                    {
                        bool shift = UiKeyBindings.SelectMultiple;
                        if (Event.current.clickCount == 2)
                        {
                            Find.Selector.ClearSelection();
                            Find.Selector.Select(pawn, true, false);
                            if (pawn.Spawned && pawn.Map != null)
                            {
                                CameraJumper.TryJump(pawn.Position, pawn.Map);
                            }
                            Find.MainTabsRoot.EscapeCurrentTab(true);
                        }
                        else if (shift)
                        {
                            if (Find.Selector.IsSelected(pawn))
                            {
                                Find.Selector.Deselect(pawn);
                            }
                            else
                            {
                                Find.Selector.Select(pawn, true, false);
                            }
                        }
                        else if (Find.Selector.IsSelected(pawn))
                        {
                            Find.Selector.Deselect(pawn);
                        }
                        else
                        {
                            Find.Selector.ClearSelection();
                            Find.Selector.Select(pawn, true, false);
                        }
                        Event.current.Use();
                    }
                }
            }
            finally
            {
                GUI.EndGroup();
            }
        }
        /// <summary>
        /// Draws the quick zone column (R30 S10-S12): one cell per pawn row aligned
        /// with the pawn names and work lanes. Uses its own clipped group, so cell
        /// clicks never conflict with row select or card drag.
        /// </summary>
        internal static void DrawZoneColumn(List<Pawn> colonists, Rect viewport,
            float columnWidth, float scrollY, WorkControlInteraction interaction)
        {
            if (columnWidth <= 0f || viewport.width <= 0f || viewport.height <= 0f)
            {
                return;
            }
            GUI.BeginGroup(viewport);
            try
            {
                Map? map = Find.CurrentMap;
                interaction.UpdateZonePaint(colonists, viewport.height, scrollY);
                for (int i = 0; i < colonists.Count; i++)
                {
                    if (!WorkControlZoneColumnMetrics.RowVisible(i, scrollY,
                        viewport.height, WorkControlMetrics.RowHeight))
                    {
                        continue;
                    }
                    Pawn pawn = colonists[i];
                    float rowY = i * WorkControlMetrics.RowHeight - scrollY;
                    Rect rowRect = new Rect(0f, rowY, columnWidth, WorkControlMetrics.RowHeight);
                    Widgets.DrawBoxSolid(rowRect, UiColors.PanelBody);
                    if (i % 2 == 1)
                    {
                        Widgets.DrawBoxSolid(rowRect, UiColors.RowZebra);
                    }
                    DrawRowState(rowRect, pawn);

                    Rect cellRect = new Rect(
                        WorkControlZoneColumnMetrics.CellInset,
                        WorkControlZoneColumnMetrics.CellY(i, scrollY,
                            WorkControlMetrics.RowHeight),
                        Mathf.Max(0f, columnWidth - WorkControlZoneColumnMetrics.CellInset * 2f),
                        WorkControlZoneColumnMetrics.CellHeight);
                    DrawZoneCell(pawn, map, cellRect, i, interaction);
                }
            }
            finally
            {
                GUI.EndGroup();
                Text.Font = GameFont.Small;
            }
        }

        private static void DrawZoneCell(Pawn pawn, Map? map,
            Rect cellRect, int rowIndex, WorkControlInteraction interaction)
        {
            if (pawn == null || map == null)
            {
                return;
            }
            Area? area = ResolvePawnZoneArea(pawn, map);
            ZoneColumnCell cell = area == null
                ? ZonePolicyRules.UnrestrictedCell()
                : ZonePolicyRules.ColumnCellForArea(area.Label,
                    ZoneAssignmentService.ToColorHex(area.Color), area.ID,
                    area.GetUniqueLoadID());
            string label = cell.Unrestricted
                ? AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.Unrestricted", "Unrestricted")
                : cell.Label;
            bool active = !interaction.IsAnyDragging;
            bool hovered = active && Mouse.IsOver(cellRect);

            Widgets.DrawBoxSolid(cellRect, UiColors.Card);
            UiBorder.Draw(cellRect, UiBorderStyle.Standard, false, hovered);

            float swatchSize = WorkControlZoneColumnMetrics.SwatchSize;
            Rect swatchRect = new Rect(
                cellRect.x + WorkControlZoneColumnMetrics.CellPadding,
                cellRect.y + Mathf.Max(0f, (cellRect.height - swatchSize) * 0.5f),
                swatchSize, swatchSize);
            Widgets.DrawBoxSolid(swatchRect, cell.Unrestricted
                ? new Color(0.65f, 0.65f, 0.65f, 0.18f)
                : ZoneColorUi.FromHex(cell.ColorHex));
            UiBorder.Draw(swatchRect);

            float labelX = swatchRect.xMax + WorkControlZoneColumnMetrics.SwatchGap;
            Rect labelRect = new Rect(labelX, cellRect.y,
                Mathf.Max(0f, cellRect.xMax - WorkControlZoneColumnMetrics.CellPadding - labelX),
                cellRect.height);
            TextAnchor previousAnchor = Text.Anchor;
            bool previousWrap = Text.WordWrap;
            Text.Anchor = TextAnchor.MiddleLeft;
            Text.WordWrap = false;
            Widgets.LabelEllipses(labelRect, label);
            Text.WordWrap = previousWrap;
            Text.Anchor = previousAnchor;

            if (active && Mouse.IsOver(cellRect))
            {
                TooltipHandler.TipRegion(cellRect, string.Format(
                    AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.WorkControl.ZoneCellTip",
                        "{0} — click to choose this pawn's zone on the current map."),
                    label));
            }
            if (active && Event.current.type == EventType.MouseDown
                && Event.current.button == 0
                && cellRect.Contains(Event.current.mousePosition))
            {
                if (interaction.BeginZonePaint(pawn, map, area, rowIndex))
                {
                    Event.current.Use();
                }
            }
        }

        internal static void DrawRowLane(Pawn pawn, float rowY, List<WorkTypeDef> available,
            WorkControlInteraction interaction)
        {
            LaneData lane = BuildLane(pawn);
            float cardY = rowY + (WorkControlMetrics.RowHeight - WorkControlMetrics.CardHeight) / UiSpacing.Micro;
            int removeIndex = -1;
            int ghostIndex = UiDragGap.NoGap;
            int draggedIndex = -1;
            bool hideDragged = false;
            WorkTypeDef? draggedType = null;

            // Work Control drag preview: phantom slot gap when the Work Control
            // setting is on, insertion line (no gap) when off. Body mode lifts the
            // dragged source card; line mode keeps it visible with a plain line.
            bool bodyMode = UiDragGhost.WorkControlDestinationBodyEnabled;

            if (interaction.DraggingPalette && interaction.PaletteHoverPawn == pawn && interaction.PaletteWorkType != null)
            {
                draggedIndex = lane.ids.IndexOf(interaction.PaletteWorkType.defName);
                draggedType = interaction.PaletteWorkType;
                hideDragged = bodyMode && draggedIndex >= 0;
                ghostIndex = bodyMode
                    ? UiDragLane.VisibleGhostIndex(interaction.PaletteDropIndex, draggedIndex)
                    : interaction.PaletteDropIndex;
            }
            else if (interaction.Dragging && interaction.DragPawn == pawn
                && interaction.DragSourceIndex >= 0 && interaction.DragTargetIndex >= 0)
            {
                draggedIndex = interaction.DragSourceIndex;
                draggedType = draggedIndex < lane.types.Count ? lane.types[draggedIndex] : null;
                hideDragged = bodyMode;
                ghostIndex = bodyMode
                    ? UiDragLane.VisibleGhostIndex(interaction.DragTargetIndex, draggedIndex)
                    : interaction.DragTargetIndex;
            }
            string? ghostLabel = draggedType != null ? WorkTypePaletteView.DisplayName(draggedType) : null;
            int visible = 0;
            bool ghostDrawn = false;

            for (int i = 0; i < lane.types.Count; i++)
            {
                if (hideDragged && i == draggedIndex)
                {
                    continue;
                }

                if (bodyMode && ghostIndex != UiDragGap.NoGap && visible == ghostIndex && !ghostDrawn)
                {
                    UiDragGhost.DrawDestination(CardRect(ghostIndex, cardY), UiDragAxis.Vertical,
                        true, true, null, ghostLabel);
                    ghostDrawn = true;
                }

                Rect cardRect = CardRect(UiDragLane.SlotFor(visible, ghostIndex, bodyMode), cardY);
                if (!bodyMode && ghostIndex != UiDragGap.NoGap && visible == ghostIndex)
                {
                    UiDragGhost.DrawDestination(cardRect, UiDragAxis.Vertical, true, false);
                }

                DrawCard(pawn, cardRect, lane.types[i], lane.ids, i, ref removeIndex, interaction);
                visible++;
            }

            if (bodyMode && ghostIndex != UiDragGap.NoGap && !ghostDrawn)
            {
                UiDragGhost.DrawDestination(CardRect(ghostIndex, cardY), UiDragAxis.Vertical,
                    true, true, null, ghostLabel);
            }

            Rect addRect = CardRect(UiDragLane.SlotCount(visible, ghostIndex, bodyMode), cardY);
            if (!bodyMode && ghostIndex != UiDragGap.NoGap && visible == ghostIndex)
            {
                UiDragGhost.DrawDestination(addRect, UiDragAxis.Vertical, true, false);
            }
            if (Widgets.ButtonText(addRect, "+"))
            {
                WorkControlInteraction.OpenAddMenu(pawn, lane.ids, available);
            }

            if (removeIndex >= 0 && removeIndex < lane.ids.Count)
            {
                List<string> reduced = new List<string>(lane.ids);
                reduced.RemoveAt(removeIndex);
                WorkOrderService.SaveAndApply(pawn, reduced);
            }
        }

        private static Rect CardRect(int slot, float cardY)
        {
            return new Rect(
                WorkControlMetrics.CardGap + slot * (WorkControlMetrics.CardWidth + WorkControlMetrics.CardGap),
                cardY, WorkControlMetrics.CardWidth, WorkControlMetrics.CardHeight);
        }

        /// <summary>
        /// Draws the full card surface (background tint, skill/passion border,
        /// active marker, passion icon, level and name). Shared by lane cards and
        /// the floating drag preview so the ghost mirrors the resulting card.
        /// </summary>
        internal static void DrawCardSurface(Rect cardRect, Pawn? pawn, WorkTypeDef workType,
            bool incapable, bool active, bool hovered)
        {
            if (workType == null)
            {
                return;
            }

            Widgets.DrawBoxSolid(cardRect, WorkTypeColorRules.CardFill(workType));
            UiBorderStyle style = WorkTypeColorRules.CardStyle(pawn, workType);
            UiBorder.Draw(cardRect, style, false, hovered);
            if (active)
            {
                Widgets.DrawBoxSolid(new Rect(cardRect.x + UiSpacing.Pad, cardRect.y + UiSpacing.Pad, 4f, 4f),
                    new Color(0.55f, 0.88f, 0.42f, 1f));
            }

            Passion passion = Passion.None;
            SkillRecord? bestSkill = pawn != null
                ? WorkTypePaletteView.SafeBestSkill(pawn, workType, out passion)
                : null;
            int level = bestSkill != null ? bestSkill.Level : -1;

            float x = cardRect.x + UiSpacing.RowPadding;
            if (level >= 0)
            {
                WorkTypePaletteView.PassionVisual visual = WorkTypePaletteView.ResolvePassionVisual(passion);
                if (visual.Texture != null)
                {
                    WorkTypePaletteView.DrawPassionIcon(
                        new Rect(x, cardRect.y + (cardRect.height - WorkTypePaletteView.PassionIconSize) / UiSpacing.Micro, WorkTypePaletteView.PassionIconSize, WorkTypePaletteView.PassionIconSize),
                        visual);
                    x += WorkTypePaletteView.PassionIconSize + UiSpacing.Micro;
                }

                GameFont previousFont = Text.Font;
                Text.Font = GameFont.Tiny;
                Widgets.Label(new Rect(x, cardRect.y + (cardRect.height - 16f) / UiSpacing.Micro, 22f, 16f), level.ToString());
                Text.Font = previousFont;
                x += 22f;
            }

            float rightReserve = incapable ? 16f : 0f;
            if (incapable)
            {
                Color previousColor = GUI.color;
                GameFont previousFont = Text.Font;
                Text.Font = GameFont.Tiny;
                GUI.color = new Color(1f, 0.38f, 0.32f, 1f);
                Widgets.Label(new Rect(cardRect.xMax - 16f,
                    cardRect.y + (cardRect.height - 16f) / UiSpacing.Micro, 12f, 16f), "×");
                GUI.color = previousColor;
                Text.Font = previousFont;
            }

            bool previousWrap = Text.WordWrap;
            Text.WordWrap = false;
            Widgets.LabelEllipses(
                new Rect(x, cardRect.y + (cardRect.height - UiSpacing.CompactRowHeight) / UiSpacing.Micro,
                    Mathf.Max(UiSpacing.Medium, cardRect.xMax - x - UiSpacing.RowPadding - rightReserve), UiSpacing.CompactRowHeight),
                WorkTypePaletteView.DisplayName(workType));
            Text.WordWrap = previousWrap;
        }

        private static void DrawCard(Pawn pawn, Rect cardRect, WorkTypeDef workType, List<string> laneIds,
            int index, ref int removeIndex, WorkControlInteraction interaction)
        {
            bool hovered = !interaction.IsAnyDragging && Mouse.IsOver(cardRect);
            DrawCardSurface(cardRect, pawn, workType,
                WorkOrderService.IsIncapable(pawn, workType),
                ActiveWorkService.IsActive(pawn, workType), hovered);

            if (!interaction.IsAnyDragging && Mouse.IsOver(cardRect))
            {
                TooltipHandler.TipRegion(cardRect, LaneTooltip(pawn, workType));
            }

            // No delete button: right-click removes the card through the same
            // remove path; a plain left press starts the reorder drag.
            if (!interaction.IsAnyDragging
                && Event.current.type == EventType.MouseDown
                && cardRect.Contains(Event.current.mousePosition))
            {
                if (UiDragCardGesture.IsRemove(Event.current.button, Event.current.clickCount))
                {
                    removeIndex = index;
                    Event.current.Use();
                    return;
                }
                if (UiDragCardGesture.IsDragStart(Event.current.button, Event.current.clickCount))
                {
                    interaction.BeginCardDrag(pawn, index, laneIds[index], laneIds.Count);
                    Event.current.Use();
                    return;
                }
            }

            if (Widgets.ButtonInvisible(cardRect))
            {
                // Click only; reordering is driven by drag events.
            }
        }

        internal static void DrawHeldCard(WorkControlInteraction interaction)
        {
            Vector2 mouse = Event.current.mousePosition;
            if (interaction.ZonePaintActive)
            {
                Area? area = interaction.ZonePaintArea;
                string zoneLabel = area != null
                    ? area.Label ?? ""
                    : AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.Common.Unrestricted", "Unrestricted");
                string tip = string.Format(
                    AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.WorkControl.ZonePaintTip",
                        "Zone: {0} — drag across rows to assign."),
                    zoneLabel);
                UiDragGhost.DrawFloating(null, zoneLabel, mouse,
                    new Vector2(0f, WorkControlZoneColumnMetrics.CellHeight), null, tip);
                return;
            }
            if (interaction.DraggingPalette && interaction.PaletteWorkType != null)
            {
                bool incapable = interaction.PaletteHoverPawn != null
                    && WorkOrderService.IsIncapable(interaction.PaletteHoverPawn, interaction.PaletteWorkType);
                bool laneSized = interaction.PaletteHoverPawn != null;
                WorkTypePaletteView.DrawDragCard(mouse, interaction.PaletteWorkType,
                    interaction.PaletteHoverPawn, incapable, laneSized);
                return;
            }

            if (interaction.Dragging && interaction.DragPawn != null && interaction.DragSourceIndex >= 0)
            {
                LaneData lane = BuildLane(interaction.DragPawn);
                if (interaction.DragSourceIndex < lane.types.Count)
                {
                    WorkTypeDef draggedType = lane.types[interaction.DragSourceIndex];
                    WorkTypePaletteView.DrawDragCard(mouse, draggedType,
                        interaction.DragPawn,
                        WorkOrderService.IsIncapable(interaction.DragPawn, draggedType), true);
                }
            }
        }

        private static string LaneTooltip(Pawn pawn, WorkTypeDef workType)
        {
            StringBuilder builder = new StringBuilder();
            builder.Append(WorkTypePaletteView.DisplayName(workType));
            if (!string.IsNullOrEmpty(workType.description))
            {
                builder.AppendLine().AppendLine(workType.description);
            }

            List<WorkGiverDef> givers = DefDatabase<WorkGiverDef>.AllDefsListForReading
                .Where(g => g.workType == workType)
                .OrderByDescending(g => g.priorityInType)
                .ToList();
            builder.AppendLine();
            builder.AppendLine(AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Palette.WorkGivers", "Work givers:"));
            if (givers.Count == 0)
            {
                builder.AppendLine(AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Palette.NoneShort", "- none"));
            }
            else
            {
                foreach (WorkGiverDef giver in givers)
                {
                    builder.AppendLine("- " + giver.defName);
                }
            }

            Passion passion;
            SkillRecord? bestSkill = WorkTypePaletteView.SafeBestSkill(pawn, workType, out passion);
            builder.AppendLine();
            builder.AppendLine(AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.WorkControl.Skill", "Skill: ") + (bestSkill != null ? bestSkill.def.label : "—"));
            builder.AppendLine(AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.WorkControl.Passion", "Passion: ") + WorkTypePaletteView.PassionText(bestSkill != null ? passion : Passion.None));
            builder.AppendLine(AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.WorkControl.Level", "Level: ") + (bestSkill != null ? bestSkill.Level.ToString() : "—"));

            int rank = WorkOrderService.GetOrder(pawn).IndexOf(workType.defName) + 1;
            builder.AppendLine(AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.WorkControl.Priority", "Priority: ") + (rank > 0 ? rank.ToString() : AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.WorkControl.Off", "Off")));
            if (ActiveWorkService.IsActive(pawn, workType))
            {
                builder.AppendLine(AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.ActiveNow", "Active now"));
            }
            builder.AppendLine(AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.WorkControl.RemoveHint", "Right-click to remove."));

            PawnSpecificOverrideHook?.Invoke(pawn, workType, builder);
            return builder.ToString();
        }

        private static string HealthShort(Pawn pawn)
        {
            if (pawn == null || pawn.health == null)
            {
                return "";
            }
            if (pawn.health.State == PawnHealthState.Dead)
            {
                return AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Status.Dead", "Dead");
            }
            if (pawn.health.State == PawnHealthState.Down)
            {
                return AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Status.Down", "Down");
            }
            float percent = pawn.health.summaryHealth != null
                ? pawn.health.summaryHealth.SummaryHealthPercent
                : 1f;
            return percent < 0.999f ? Mathf.RoundToInt(percent * 100f) + "%" : AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Status.Ok", "OK");
        }

        private static string PawnTooltip(Pawn pawn)
        {
            string text = pawn.Name != null ? pawn.Name.ToStringFull : pawn.LabelShort;
            if (pawn.ageTracker != null)
            {
                text += "\n" + AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.WorkControl.Age", "Age: ") + pawn.ageTracker.AgeBiologicalYears + AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.YearsShort", "y");
            }
            if (pawn.story != null && !string.IsNullOrEmpty(pawn.story.Title))
            {
                text += "\n" + AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.WorkControl.TitleLabel", "Title: ") + pawn.story.Title;
            }
            string health = HealthShort(pawn);
            if (!string.IsNullOrEmpty(health))
            {
                text += "\n" + AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.WorkControl.Health", "Health: ") + health;
            }
            text += "\n" + AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.WorkControl.WorkTypes", "Work types: ") + WorkOrderService.GetOrder(pawn).Count;
            return text;
        }

        private static string PawnLabel(Pawn pawn)
        {
            string label = pawn.NameFullColored;
            return string.IsNullOrEmpty(label) ? pawn.LabelShort : label;
        }
    }
}
