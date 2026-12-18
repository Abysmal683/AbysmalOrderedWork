using System;
using System.Collections.Generic;
using System.Linq;
using OrderedWork.Core;
using OrderedWork.Data;
using OrderedWork.Localization;
using OrderedWork.Services;
using OrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;

namespace OrderedWork.UI
{
    public partial class Dialog_WorkControlDetails
    {
        private const float ZoneListRowHeight = 24f;
        private Map? detailZoneMap;
        private Area? detailZoneArea;
        private Area? detailZoneSelectedArea;
        private bool detailZoneInitialized;
        private bool detailZoneMissing;
        private string detailZoneSearch = "";
        private Vector2 detailZoneListScroll;
        private readonly object zoneListScrollOwner = new object();

        private void DrawZoneModule(Rect moduleRect)
        {
            EnsureZoneState();
            UiPanel.Draw(moduleRect, UiColors.PanelBody, body =>
            {
                GUI.BeginGroup(body);
                try
                {
                    float gap = UiSpacing.Small;
                    float leftWidth = Mathf.Max(0f, (body.width - gap) * 0.5f);
                    Rect left = new Rect(0f, 0f, leftWidth, body.height);
                    Rect right = new Rect(leftWidth + gap, 0f,
                        Mathf.Max(0f, body.width - leftWidth - gap), body.height);
                    DrawZoneSubPanel(left, DrawMapZonesPanel);
                    DrawZoneSubPanel(right, DrawAssignmentPanel);
                }
                finally
                {
                    GUI.EndGroup();
                    Text.Font = GameFont.Small;
                }
            });
        }

        private static void DrawZoneSubPanel(Rect rect, Action<Rect> draw)
        {
            UiPanel.Draw(rect, UiColors.EmptyColumn, inner =>
            {
                GUI.BeginGroup(inner);
                try
                {
                    draw(new Rect(0f, 0f, inner.width, inner.height));
                }
                finally
                {
                    GUI.EndGroup();
                    Text.Font = GameFont.Small;
                }
            });
        }

        private void DrawMapZonesPanel(Rect content)
        {
            Map? map = detailZoneMap;
            List<Area> allAreas = ZoneAssignmentService.AssignableAreas(map);
            if (detailZoneSelectedArea != null && !allAreas.Contains(detailZoneSelectedArea))
            {
                detailZoneSelectedArea = null;
            }
            if (detailZoneSelectedArea == null && detailZoneArea != null && allAreas.Contains(detailZoneArea))
            {
                detailZoneSelectedArea = detailZoneArea;
            }

            Rect titleRow = new Rect(0f, 0f, content.width, UiSpacing.ControlHeight);
            string title = T("OrderedWork.Zone.MapZones", "Map zones");
            float titleWidth = UiSpacing.FitLabelWidth(Text.CalcSize(title).x,
                Mathf.Max(0f, content.width * 0.45f));
            Rect titleRect = new Rect(titleRow.x, titleRow.y, titleWidth, titleRow.height);
            WorkPanel.DrawRowText(titleRect, title);
            TooltipHandler.TipRegion(titleRect,
                T("OrderedWork.Zone.MapZonesTip",
                    "Zones on this map. Click a row to assign the selected pawn; use Rename and Delete on the selected row."));
            Rect mapRect = new Rect(titleRect.xMax + UiSpacing.Small, titleRow.y,
                Mathf.Max(0f, titleRow.width - titleRect.width - UiSpacing.Small), titleRow.height);
            if (UiButtonBar.ButtonEllipsis(mapRect, MapLabel(map), map != null,
                T("OrderedWork.Zone.SelectMapTip", "Choose the map whose zones you want to manage.")))
            {
                ShowMapMenu();
            }

            Rect searchRow = new Rect(0f, titleRow.yMax + UiSpacing.Pad, content.width,
                UiSpacing.ControlHeight);
            string newLabel = T("OrderedWork.Zone.New", "New");
            float newWidth = Mathf.Max(44f, UiSpacing.FitLabelWidth(Text.CalcSize(newLabel).x, 72f));
            newWidth = Mathf.Min(newWidth, Mathf.Max(0f, content.width * 0.4f));
            Rect newRect = new Rect(searchRow.xMax - newWidth, searchRow.y, newWidth, searchRow.height);
            Rect searchRect = new Rect(searchRow.x, searchRow.y,
                Mathf.Max(0f, searchRow.width - newWidth - UiSpacing.Pad), searchRow.height);
            detailZoneSearch = UiSearchField.Draw(searchRect, detailZoneSearch,
                T("OrderedWork.Zone.SearchTip", "Search zones by name."));
            bool canCreate = map?.areaManager != null && map.areaManager.CanMakeNewAllowed();
            if (UiButtonBar.ButtonEllipsis(newRect, newLabel, canCreate,
                canCreate
                    ? T("OrderedWork.Zone.NewTip", "Create a new allowed zone on this map.")
                    : T("OrderedWork.Zone.MaxZonesTip", "This map has reached the maximum number of allowed zones.")))
            {
                OpenCreateZoneDialog();
            }

            Rect actionsRow = new Rect(0f,
                Mathf.Max(0f, content.height - UiSpacing.ControlHeight),
                content.width, UiSpacing.ControlHeight);
            bool canManage = detailZoneSelectedArea is Area_Allowed;
            float half = Mathf.Max(0f, (content.width - UiSpacing.Pad) * 0.5f);
            Rect renameRect = new Rect(actionsRow.x, actionsRow.y, half, actionsRow.height);
            Rect deleteRect = new Rect(actionsRow.x + half + UiSpacing.Pad, actionsRow.y,
                Mathf.Max(0f, actionsRow.width - half - UiSpacing.Pad), actionsRow.height);
            if (UiButtonBar.ButtonEllipsis(renameRect, T("OrderedWork.Zone.Rename", "Rename"), canManage,
                canManage
                    ? T("OrderedWork.Zone.RenameTip", "Rename the selected allowed zone.")
                    : T("OrderedWork.Zone.OnlyAllowedTip", "Only allowed zones can be renamed or deleted.")))
            {
                OpenRenameZoneDialog();
            }
            if (UiButtonBar.ButtonEllipsis(deleteRect, T("OrderedWork.Common.Delete", "Delete"), canManage,
                canManage
                    ? T("OrderedWork.Zone.DeleteTip",
                        "Delete the selected allowed zone after reassigning affected pawns.")
                    : T("OrderedWork.Zone.OnlyAllowedTip", "Only allowed zones can be renamed or deleted."),
                canManage ? UiColors.ConfirmDanger : (Color?)null))
            {
                OpenDeleteZoneDialog();
            }

            float listTop = searchRow.yMax + UiSpacing.Pad;
            Rect listRect = new Rect(0f, listTop, content.width,
                Mathf.Max(0f, actionsRow.y - UiSpacing.Pad - listTop));
            if (listRect.height <= 0f)
            {
                return;
            }
            List<Area> filtered = FilterZones(allAreas, detailZoneSearch);
            List<ZonePawnUsage> usages = ZoneAssignmentService.BuildUsages(map);
            float rowHeight = ZoneListRowHeight;
            float rowGap = UiSpacing.Pad;
            float listContentHeight = filtered.Count > 0
                ? filtered.Count * rowHeight + (filtered.Count - 1) * rowGap
                : rowHeight;
            UiScrollPane.Draw(listRect, ref detailZoneListScroll, listContentHeight, zoneListScrollOwner,
                delegate(Rect view)
                {
                    if (filtered.Count == 0)
                    {
                        WorkPanel.DrawRowText(new Rect(0f, 0f, view.width, rowHeight),
                            T("OrderedWork.Common.NoMatches", "No matches"));
                        return;
                    }
                    for (int i = 0; i < filtered.Count; i++)
                    {
                        Rect row = new Rect(0f, i * (rowHeight + rowGap), view.width, rowHeight);
                        DrawMapZoneRow(row, filtered[i], usages);
                    }
                });
        }

        private static List<Area> FilterZones(List<Area> areas, string? search)
        {
            List<Area> result = new List<Area>();
            string query = (search ?? "").Trim();
            foreach (Area area in areas)
            {
                if (area == null)
                {
                    continue;
                }
                if (query.Length == 0
                    || (area.Label ?? "").IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    result.Add(area);
                }
            }
            return result;
        }

        private void DrawMapZoneRow(Rect row, Area area, List<ZonePawnUsage> usages)
        {
            bool selected = ReferenceEquals(detailZoneSelectedArea, area);
            bool hovered = Mouse.IsOver(row) || row.Contains(Event.current.mousePosition);
            Widgets.DrawBoxSolid(row, UiColors.Card);
            UiBorder.Draw(row, UiBorderStyle.Standard, selected, hovered);
            const float swatchSize = 14f;
            Rect swatch = new Rect(row.x + UiSpacing.Pad,
                row.y + Mathf.Max(0f, (row.height - swatchSize) * 0.5f), swatchSize, swatchSize);
            Widgets.DrawBoxSolid(swatch, area.Color);
            UiBorder.Draw(swatch);
            ZoneTarget target = ZoneTarget.ForArea(area.ID, area.GetUniqueLoadID(), area.Label);
            int used = detailZoneMap != null
                ? ZonePolicyRules.UsedByCount(usages, detailZoneMap.uniqueID, target)
                : 0;
            string countText = used.ToString();
            float countWidth = Mathf.Max(UiSpacing.CompactRowHeight,
                UiSpacing.FitLabelWidth(Text.CalcSize(countText).x, Mathf.Max(0f, row.width * 0.25f)));
            Rect countRect = new Rect(row.xMax - countWidth - UiSpacing.Pad, row.y,
                countWidth, row.height);
            WorkPanel.DrawCellText(countRect, countText, TextAnchor.MiddleRight);
            float left = swatch.xMax + UiSpacing.Pad;
            Rect labelRect = new Rect(left, row.y,
                Mathf.Max(0f, countRect.x - UiSpacing.Pad - left), row.height);
            WorkPanel.DrawRowText(labelRect, area.Label ?? "");
            string tooltip = area.Label ?? "";
            tooltip += "\n" + string.Format(T("OrderedWork.Zone.UsedByTip", "Used by {0} pawn(s)"), used);
            tooltip += "\n" + T("OrderedWork.Zone.RowTip",
                "Click to assign this zone to the selected pawn.");
            TooltipHandler.TipRegion(row, tooltip);
            if (Widgets.ButtonInvisible(row))
            {
                detailZoneSelectedArea = area;
                AssignSelectedPawnToArea(area);
            }
        }

        private void DrawAssignmentPanel(Rect content)
        {
            UiRows rows = new UiRows(new Rect(0f, 0f, content.width, content.height),
                UiSpacing.ControlHeight, UiSpacing.Pad);
            Rect titleRow = rows.Next();
            WorkPanel.DrawRowText(titleRow, T("OrderedWork.Zone.Assignment", "Assignment"));
            if (pawn != null)
            {
                TooltipHandler.TipRegion(titleRow, string.Format(
                    T("OrderedWork.Zone.SelectedPawnTip", "Selected pawn: {0}"), PawnLabel(pawn)));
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
            if (UiButtonBar.ButtonEllipsis(selectorRect, areaLabel, detailZoneMap != null,
                T("OrderedWork.Zone.SelectAreaTip", "Choose the selected pawn's zone on this map.")))
            {
                ShowAreaMenu();
            }

            Rect unrestrictedRow = rows.Next();
            if (UiButtonBar.ButtonEllipsis(unrestrictedRow,
                T("OrderedWork.Common.Unrestricted", "Unrestricted"), detailZoneMap != null,
                T("OrderedWork.Zone.UnrestrictedTip",
                    "Clear the selected pawn's zone on this map.")))
            {
                AssignSelectedPawnToArea(null);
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
            detailZoneSelectedArea = detailZoneArea != null
                && ZoneAssignmentService.IsAssignableArea(detailZoneArea)
                ? detailZoneArea
                : FirstAssignableArea(detailZoneMap);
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

        private static Area? FirstAssignableArea(Map? map)
        {
            List<Area> areas = ZoneAssignmentService.AssignableAreas(map);
            return areas.Count > 0 ? areas[0] : null;
        }

        private static string MapLabel(Map? map)
        {
            return map == null ? "—" : map.ToString();
        }

        private void SetZoneMap(Map map)
        {
            detailZoneMap = map;
            detailZoneSearch = "";
            detailZoneListScroll = Vector2.zero;
            RefreshZoneAssignmentForMap();
            detailZoneSelectedArea = detailZoneArea != null
                && ZoneAssignmentService.IsAssignableArea(detailZoneArea)
                ? detailZoneArea
                : FirstAssignableArea(detailZoneMap);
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
            options.Add(new FloatMenuOption(T("OrderedWork.Common.Unrestricted", "Unrestricted"),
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
                        detailZoneSelectedArea = captured;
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
            if (area != null)
            {
                detailZoneSelectedArea = area;
            }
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

        private void OpenCreateZoneDialog()
        {
            if (detailZoneMap == null)
            {
                return;
            }
            Map map = detailZoneMap;
            string pattern = T("OrderedWork.Zone.DefaultName", "Zone {0}");
            string initial = ZoneAssignmentService.SuggestZoneName(map, pattern);
            Find.WindowStack.Add(new Dialog_EquipmentSetName(
                T("OrderedWork.Zone.NewTitle", "New zone"),
                initial,
                delegate(string name)
                {
                    if (ZoneAssignmentService.TryCreateAllowedArea(map, name, out Area_Allowed? created)
                        && created != null)
                    {
                        detailZoneSelectedArea = created;
                    }
                    else
                    {
                        Messages.Message(
                            T("OrderedWork.Zone.MaxZonesTip",
                                "This map has reached the maximum number of allowed zones."),
                            MessageTypeDefOf.RejectInput, false);
                    }
                },
                delegate(string name)
                {
                    return ZoneAssignmentService.IsAreaLabelAvailable(map, name, null);
                }));
        }

        private void OpenRenameZoneDialog()
        {
            if (!(detailZoneSelectedArea is Area_Allowed allowed) || detailZoneMap == null)
            {
                return;
            }
            Map map = detailZoneMap;
            Area_Allowed target = allowed;
            Find.WindowStack.Add(new Dialog_EquipmentSetName(
                T("OrderedWork.Zone.RenameTitle", "Rename zone"),
                target.Label ?? "",
                delegate(string name)
                {
                    ZoneAssignmentService.RenameArea(target, name);
                },
                delegate(string name)
                {
                    return ZoneAssignmentService.IsAreaLabelAvailable(map, name, target);
                }));
        }

        private void OpenDeleteZoneDialog()
        {
            if (!(detailZoneSelectedArea is Area_Allowed allowed) || detailZoneMap == null)
            {
                return;
            }
            Map map = detailZoneMap;
            Area target = allowed;
            List<string> affected = ZoneAssignmentService.AffectedPawnLabels(map, target);
            Find.WindowStack.Add(new Dialog_ZoneDeleteConfirm(map, target, affected,
                delegate(Area? replacement)
                {
                    ZoneAssignmentService.DeleteAreaSafe(map, target, replacement);
                    if (detailZoneMap != map)
                    {
                        return;
                    }
                    RefreshZoneAssignmentForMap();
                    detailZoneSelectedArea = detailZoneArea != null
                        && ZoneAssignmentService.IsAssignableArea(detailZoneArea)
                        ? detailZoneArea
                        : FirstAssignableArea(map);
                }));
        }
    }

    /// <summary>
    /// Modal safe-delete confirmation: lists affected pawns and lets the player pick
    /// Unrestricted or another zone as the reassignment target before removing the area.
    /// </summary>
    internal sealed class Dialog_ZoneDeleteConfirm : Window
    {
        private readonly Map map;
        private readonly Area area;
        private readonly List<string> affectedPawns;
        private readonly Action<Area?> onConfirm;
        private readonly object listScrollOwner = new object();
        private Area? replacement;
        private Vector2 listScroll;
        private bool initialSizeComputed;
        private Vector2 computedInitialSize;

        public Dialog_ZoneDeleteConfirm(Map map, Area area, List<string>? affectedPawns,
            Action<Area?> onConfirm)
        {
            this.map = map;
            this.area = area;
            this.affectedPawns = affectedPawns ?? new List<string>();
            this.onConfirm = onConfirm;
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
                    string title = OrderedWorkText.T("OrderedWork.Zone.DeleteTitle", "Delete zone");
                    string message = string.Format(
                        OrderedWorkText.T("OrderedWork.Zone.DeleteConfirm", "Delete zone \"{0}\"?"),
                        area.Label ?? "");
                    float maxText = Math.Max(
                        UiPresetDialog.MeasureTextWidth(title, GameFont.Medium),
                        UiPresetDialog.MeasureTextWidth(message));
                    float rowHeight = 22f;
                    float rowGap = UiSpacing.Pad;
                    float listHeight = affectedPawns.Count > 0
                        ? Mathf.Min(160f, affectedPawns.Count * rowHeight
                            + (affectedPawns.Count - 1) * rowGap)
                        : UiSpacing.CompactRowHeight;
                    float contentHeight = PresetDialogMetrics.MessageRowHeight
                        + PresetDialogMetrics.Gap + UiSpacing.CompactRowHeight
                        + PresetDialogMetrics.Gap + listHeight
                        + PresetDialogMetrics.Gap + UiSpacing.ControlHeight
                        + PresetDialogMetrics.Gap + PresetDialogMetrics.ActionRowHeight;
                    PresetDialogSize size = PresetDialogMetrics.PromptWindowSize(maxText,
                        contentHeight, StandardMargin, Verse.UI.screenWidth);
                    computedInitialSize = new Vector2(size.Width, size.Height);
                }
                return computedInitialSize;
            }
        }

        public override void DoWindowContents(Rect inRect)
        {
            if (UiPresetDialog.TryConsumeConfirm())
            {
                Confirm();
                return;
            }
            Text.Font = GameFont.Small;
            string title = OrderedWorkText.T("OrderedWork.Zone.DeleteTitle", "Delete zone");
            string message = string.Format(
                OrderedWorkText.T("OrderedWork.Zone.DeleteConfirm", "Delete zone \"{0}\"?"),
                area.Label ?? "");
            UiPresetDialog.DrawFrame(inRect, title, null, out Rect content);
            Rect messageRow = new Rect(content.x, content.y, content.width,
                PresetDialogMetrics.MessageRowHeight);
            UiPresetDialog.DrawMessage(messageRow, message);
            Rect headingRow = new Rect(content.x, messageRow.yMax + PresetDialogMetrics.Gap,
                content.width, UiSpacing.CompactRowHeight);
            string heading = string.Format(
                OrderedWorkText.T("OrderedWork.Zone.AffectedPawns", "Affected pawns ({0})"),
                affectedPawns.Count);
            WorkPanel.DrawRowText(headingRow, heading);
            Rect buttonsRow = new Rect(content.x,
                content.yMax - PresetDialogMetrics.ActionRowHeight, content.width,
                PresetDialogMetrics.ActionRowHeight);
            Rect reassignRow = new Rect(content.x,
                buttonsRow.y - PresetDialogMetrics.Gap - UiSpacing.ControlHeight,
                content.width, UiSpacing.ControlHeight);
            Rect listRect = new Rect(content.x, headingRow.yMax + UiSpacing.Pad, content.width,
                Mathf.Max(0f, reassignRow.y - UiSpacing.Pad - headingRow.yMax - UiSpacing.Pad));
            DrawAffectedPawns(listRect);
            DrawReassignRow(reassignRow);
            int clicked = UiPresetDialog.DrawActionRow(buttonsRow, new[]
            {
                UiPresetDialog.Button(
                    OrderedWorkText.T("OrderedWork.Common.Cancel", "Cancel"),
                    null, true, null, PresetDialogMetrics.FooterButtonWidth),
                UiPresetDialog.Button(
                    OrderedWorkText.T("OrderedWork.Common.Delete", "Delete"),
                    null, true, UiColors.ConfirmDanger, PresetDialogMetrics.FooterButtonWidth)
            });
            if (clicked == 0)
            {
                Close();
            }
            else if (clicked == 1)
            {
                Confirm();
            }
        }

        private void DrawAffectedPawns(Rect listRect)
        {
            if (affectedPawns.Count == 0)
            {
                UiPresetDialog.DrawMessage(new Rect(listRect.x, listRect.y, listRect.width,
                        UiSpacing.CompactRowHeight),
                    OrderedWorkText.T("OrderedWork.Zone.NoAffectedPawns",
                        "No pawns are using this zone."), true);
                return;
            }
            float rowHeight = 22f;
            float gap = UiSpacing.Pad;
            float contentHeight = affectedPawns.Count * rowHeight
                + (affectedPawns.Count - 1) * gap;
            UiScrollPane.Draw(listRect, ref listScroll, contentHeight, listScrollOwner,
                delegate(Rect view)
                {
                    for (int i = 0; i < affectedPawns.Count; i++)
                    {
                        Rect row = new Rect(0f, i * (rowHeight + gap), view.width, rowHeight);
                        Widgets.DrawBoxSolid(row, UiColors.Card);
                        UiBorder.Draw(row);
                        WorkPanel.DrawRowText(UiInset.All(row, UiSpacing.RowPadding),
                            affectedPawns[i]);
                    }
                });
        }

        private void DrawReassignRow(Rect row)
        {
            string labelText = OrderedWorkText.T("OrderedWork.Zone.ReassignTo", "Reassign to:");
            float labelWidth = UiSpacing.FitLabelWidth(Text.CalcSize(labelText).x,
                Mathf.Max(0f, row.width * 0.5f));
            Rect labelRect = new Rect(row.x, row.y, labelWidth, row.height);
            WorkPanel.DrawRowText(labelRect, labelText);
            Rect buttonRect = new Rect(labelRect.xMax + UiSpacing.Pad, row.y,
                Mathf.Max(0f, row.width - labelWidth - UiSpacing.Pad), row.height);
            string targetLabel = replacement == null
                ? OrderedWorkText.T("OrderedWork.Common.Unrestricted", "Unrestricted")
                : (replacement.Label ?? "");
            if (UiButtonBar.ButtonEllipsis(buttonRect, targetLabel, true,
                OrderedWorkText.T("OrderedWork.Zone.ReassignTip",
                    "Pawns using this zone are reassigned to this target before the zone is deleted.")))
            {
                ShowReassignMenu();
            }
        }

        private void ShowReassignMenu()
        {
            List<FloatMenuOption> options = new List<FloatMenuOption>();
            options.Add(new FloatMenuOption(
                OrderedWorkText.T("OrderedWork.Common.Unrestricted", "Unrestricted"),
                delegate
                {
                    replacement = null;
                }));
            foreach (Area candidate in ZoneAssignmentService.AssignableAreas(map))
            {
                if (candidate == null || candidate == area)
                {
                    continue;
                }
                Area captured = candidate;
                options.Add(new FloatMenuOption(captured.Label ?? "", delegate
                {
                    replacement = captured;
                }));
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private void Confirm()
        {
            onConfirm?.Invoke(replacement);
            Close();
        }
    }
}
