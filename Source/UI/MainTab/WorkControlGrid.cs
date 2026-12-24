using System.Collections.Generic;
using RimWorld;
using OrderedWork.UI.Layout;
using UnityEngine;
using Verse;

namespace OrderedWork.UI
{
    /// <summary>
    /// Owns the matrix viewport, external bars and row loop. Row rendering and
    /// interaction are separate collaborators.
    /// </summary>
    internal static class WorkControlGrid
    {
        internal static void Draw(
            Rect bodyRect,
            Rect namesViewport,
            Rect zoneViewport,
            float zoneColumnWidth,
            Rect laneViewport,
            Rect vTrack,
            Rect hTrack,
            float leftWidth,
            float laneContentWidth,
            float contentHeight,
            List<Pawn> colonists,
            List<WorkTypeDef> available,
            bool autoHide,
            ref Vector2 gridScroll,
            WorkControlInteraction interaction)
        {
            // Explicit tracks keep the horizontal bar above the matrix while the shared
            // core owns wheel priority, auto-hide and the single track visual path.
            Vector2 scroll = gridScroll;
            UiScrollPane.DrawCustom(
                bodyRect,
                ref scroll,
                contentHeight,
                laneContentWidth,
                interaction,
                delegate(Rect viewport, Rect content)
                {
                    UiScrollPane.BeginContentGroup(viewport, content, scroll);
                    try
                    {
                        interaction.HandleDrop(scroll);

                        for (int i = 0; i < colonists.Count; i++)
                        {
                            Pawn pawn = colonists[i];
                            float rowY = i * WorkControlMetrics.RowHeight;
                            Rect rowRect = new Rect(0f, rowY, laneContentWidth, WorkControlMetrics.RowHeight);

                            Widgets.DrawBoxSolid(rowRect, UiColors.PanelBody);
                            if (i % 2 == 1)
                            {
                                Widgets.DrawBoxSolid(rowRect, UiColors.RowZebra);
                            }
                            WorkControlRows.DrawRowState(rowRect, pawn);
                            if (interaction.DraggingPalette && interaction.PaletteHoverPawn == pawn)
                            {
                                UiBorder.DrawHover(rowRect);
                            }

                            WorkControlRows.DrawRowLane(pawn, rowY, available, interaction);
                        }
                    }
                    finally
                    {
                        UiScrollPane.EndContentGroup();
                        Text.Font = GameFont.Small;
                    }

                    WorkControlRows.DrawPawnColumn(colonists, namesViewport, leftWidth, scroll.y, interaction);
                    if (zoneColumnWidth > 0f)
                    {
                        WorkControlRows.DrawZoneColumn(colonists, zoneViewport, zoneColumnWidth,
                            scroll.y, interaction);
                    }
                },
                handleWheel: true,
                autoHide: autoHide,
                allowVertical: true,
                allowHorizontal: true,
                viewportOverride: laneViewport,
                verticalTrackOverride: vTrack,
                horizontalTrackOverride: hTrack,
                wheelAreaOverride: bodyRect);
            gridScroll = scroll;

            WorkControlRows.DrawHeldCard(interaction);
        }
    }
}
