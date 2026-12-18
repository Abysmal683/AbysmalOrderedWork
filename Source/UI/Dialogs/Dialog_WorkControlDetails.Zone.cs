using System.Collections.Generic;
using System.Linq;
using OrderedWork.Core;
using OrderedWork.Data;
using OrderedWork.Services;
using OrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;

namespace OrderedWork.UI
{
    public partial class Dialog_WorkControlDetails
    {
        private Map? detailZoneMap;
        private Area? detailZoneArea;
        private bool detailZoneInitialized;
        private bool detailZoneMissing;

        private void DrawZoneModule(Rect moduleRect)
        {
            EnsureZoneState();
            UiPanel.Draw(moduleRect, UiColors.PanelBody, body =>
            {
                GUI.BeginGroup(body);
                try
                {
                    DrawZoneModuleBody(new Rect(0f, 0f, body.width, body.height));
                }
                finally
                {
                    GUI.EndGroup();
                    Text.Font = GameFont.Small;
                }
            });
        }

        private void DrawZoneModuleBody(Rect content)
        {
            UiRows rows = new UiRows(new Rect(0f, 0f, content.width, content.height),
                UiSpacing.ControlHeight, UiSpacing.Pad);
            Rect titleRow = rows.Next();
            string title = T("OrderedWork.Zone.ScheduleTitle", "Zone");
            float titleWidth = UiSpacing.FitLabelWidth(Text.CalcSize(title).x,
                Mathf.Max(0f, titleRow.width * 0.30f));
            Rect titleRect = new Rect(titleRow.x, titleRow.y, titleWidth, titleRow.height);
            WorkPanel.DrawBoldRowText(titleRect, title);
            TooltipHandler.TipRegion(titleRect,
                T("OrderedWork.Zone.ScheduleTitleTip",
                    "This pawn's zone restriction for the selected map. Global zone management lives in the Zone Manager."));
            Rect mapRect = new Rect(titleRect.xMax + UiSpacing.Small, titleRow.y,
                Mathf.Max(0f, titleRow.xMax - titleRect.xMax - UiSpacing.Small), titleRow.height);
            if (UiButtonBar.ButtonEllipsis(mapRect, MapLabel(detailZoneMap), detailZoneMap != null,
                T("OrderedWork.Zone.SelectMapTip", "Choose the map whose zones you want to manage.")))
            {
                ShowMapMenu();
            }

            Rect selectorRow = rows.Next();
            const float swatchSize = 16f;
            Rect swatch = new Rect(selectorRow.x,
                selectorRow.y + Mathf.Max(0f, (selectorRow.height - swatchSize) * 0.5f),
                swatchSize, swatchSize);
            if (detailZoneArea == null)
            {
                Widgets.DrawBoxSolid(swatch, new Color(0.65f, 0.65f, 0.65f, 0.18f));
                UiBorder.Draw(swatch);
            }
            else
            {
                Widgets.DrawBoxSolid(swatch, detailZoneArea.Color);
                UiBorder.Draw(swatch);
            }
            string areaLabel = detailZoneArea == null
                ? T("OrderedWork.Common.Unrestricted", "Unrestricted")
                : (detailZoneArea.Label ?? "");
            Rect selectorRect = new Rect(swatch.xMax + UiSpacing.Pad, selectorRow.y,
                Mathf.Max(0f, selectorRow.width - swatchSize - UiSpacing.Pad), selectorRow.height);
            string selectorTip = T("OrderedWork.Zone.SelectAreaTip",
                "Choose the selected pawn's zone on this map. Right-click to clear the restriction.");
            if (Event.current.type == EventType.MouseDown && Event.current.button == 1
                && selectorRect.Contains(Event.current.mousePosition) && detailZoneMap != null)
            {
                AssignSelectedPawnToArea(null);
                Event.current.Use();
            }
            else if (UiButtonBar.ButtonEllipsis(selectorRect, areaLabel, detailZoneMap != null,
                selectorTip))
            {
                ShowAreaMenu();
            }

            Rect bulkRow = rows.Next();
            if (UiButtonBar.ButtonEllipsis(bulkRow,
                T("OrderedWork.Zone.ApplyAll", "Apply to all pawns in map"),
                detailZoneMap != null && pawn != null,
                T("OrderedWork.Zone.ApplyAllTip",
                    "Assign the selected pawn's zone to every pawn on this map.")))
            {
                ApplyZoneToAllPawns();
            }

            if (ZoneWarningVisible())
            {
                Rect warningRow = rows.Next();
                Color previous = GUI.color;
                GUI.color = UiColors.WarningText;
                WorkPanel.DrawRowText(warningRow,
                    T("OrderedWork.Zone.Warning",
                        "Warning: the saved area no longer exists on this map. The reference is preserved."));
                TooltipHandler.TipRegion(warningRow,
                    T("OrderedWork.Zone.Warning",
                        "Warning: the saved area no longer exists on this map. The reference is preserved."));
                GUI.color = previous;
            }
        }

        private bool ZoneWarningVisible()
        {
            if (detailZoneMissing)
            {
                return true;
            }
            if (detailZoneMap == null || pawn == null)
            {
                return false;
            }
            PawnWorkOrder? entry = OrderedWorkGameComponent.GetOrCreate()?.GetEntry(pawn);
            PawnZoneBinding? binding = entry?.zones?.FirstOrDefault(z =>
                z.mapUniqueId == detailZoneMap.uniqueID);
            return binding != null && detailZoneArea == null && !binding.unrestricted;
        }

        private void EnsureZoneState()
        {
            if (detailZoneMap == null)
            {
                detailZoneMap = pawn != null ? pawn.Map : Find.CurrentMap;
            }
            if (detailZoneInitialized)
            {
                return;
            }
            detailZoneInitialized = true;
            RefreshZoneAssignmentForMap();
        }

        private void RefreshZoneAssignmentForMap()
        {
            detailZoneArea = null;
            detailZoneMissing = false;
            if (detailZoneMap == null || pawn == null)
            {
                return;
            }
            PawnWorkOrder? entry = OrderedWorkGameComponent.GetOrCreate()?.GetEntry(pawn);
            PawnZoneBinding? binding = entry?.zones?.FirstOrDefault(z =>
                z.mapUniqueId == detailZoneMap.uniqueID);
            if (binding != null)
            {
                detailZoneArea = ZoneAssignmentService.ResolveArea(detailZoneMap, binding);
                detailZoneMissing = !binding.unrestricted && detailZoneArea == null;
                if (detailZoneMissing && pawn.Map == detailZoneMap && pawn.playerSettings != null)
                {
                    detailZoneArea = pawn.playerSettings.AreaRestrictionInPawnCurrentMap;
                }
            }
            else if (pawn.Map == detailZoneMap && pawn.playerSettings != null)
            {
                detailZoneArea = pawn.playerSettings.AreaRestrictionInPawnCurrentMap;
            }
        }

        private static string MapLabel(Map? map)
        {
            return map == null ? "—" : map.ToString();
        }

        private void SetZoneMap(Map map)
        {
            detailZoneMap = map;
            RefreshZoneAssignmentForMap();
        }

        private void ShowMapMenu()
        {
            List<FloatMenuOption> options = new List<FloatMenuOption>();
            if (Find.Maps != null)
            {
                foreach (Map map in Find.Maps)
                {
                    Map captured = map;
                    options.Add(new FloatMenuOption(MapLabel(captured), delegate
                    {
                        SetZoneMap(captured);
                    }));
                }
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private void ShowAreaMenu()
        {
            List<FloatMenuOption> options = new List<FloatMenuOption>();
            options.Add(new FloatMenuOption(T("OrderedWork.Zone.Clear", "Clear restriction"),
                delegate
                {
                    AssignSelectedPawnToArea(null);
                }));
            if (detailZoneMap != null)
            {
                foreach (Area area in ZoneAssignmentService.AssignableAreas(detailZoneMap))
                {
                    Area captured = area;
                    options.Add(new FloatMenuOption(captured.Label ?? "", delegate
                    {
                        AssignSelectedPawnToArea(captured);
                    }));
                }
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private void AssignSelectedPawnToArea(Area? area)
        {
            if (pawn == null || detailZoneMap == null)
            {
                return;
            }
            ZoneAssignmentService.AssignPawn(pawn, detailZoneMap, area);
            detailZoneArea = area;
            detailZoneMissing = false;
        }

        private void ApplyZoneToAllPawns()
        {
            if (detailZoneMap == null)
            {
                return;
            }
            Map map = detailZoneMap;
            Area? target = detailZoneArea;
            ZoneAssignmentService.ApplyToAllPawnsInMap(map, target);
            if (pawn != null && pawn.Map == map)
            {
                detailZoneArea = target;
                detailZoneMissing = false;
            }
        }
    }
}
