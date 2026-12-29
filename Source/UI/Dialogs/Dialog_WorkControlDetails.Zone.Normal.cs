using System;
using System.Collections.Generic;
using AbysmalOrderedWork.Config;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Data;
using AbysmalOrderedWork.Services;
using AbysmalOrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI
{
    public partial class Dialog_WorkControlDetails
    {
        private void DrawZoneAssignmentSection(Rect area)
        {
            UiRows rows = new UiRows(new Rect(area.x, area.y, area.width, area.height),
                UiSpacing.ControlHeight, UiSpacing.Pad);
            Rect titleRow = rows.Next();
            string title = T("AbysmalOrderedWork.Zone.ScheduleTitle", "Zone");
            float titleWidth = UiSpacing.FitLabelWidth(WorkPanel.MeasureBoldWidth(title),
                Mathf.Max(0f, titleRow.width * 0.30f));
            Rect titleRect = new Rect(titleRow.x, titleRow.y, titleWidth, titleRow.height);
            WorkPanel.DrawBoldRowText(titleRect, title);
            TooltipHandler.TipRegion(titleRect,
                T("AbysmalOrderedWork.Zone.ScheduleTitleTip",
                    "This pawn's zone for the selected map. The normal zone is linked to the pawn's shared area by name unless overridden for this map; safe zones use this pawn's per-map override or the linked map config."));
            float mapWidth = ZoneManagerMetrics.DetailsMapButtonWidth(titleRow.width,
                titleWidth);
            Rect mapRect = new Rect(titleRect.xMax + UiSpacing.Small, titleRow.y,
                mapWidth, titleRow.height);
            if (UiButtonBar.ButtonEllipsis(mapRect, ZoneUiText.MapLabel(detailZoneMap), detailZoneMap != null,
                T("AbysmalOrderedWork.Zone.SelectMapTip", "Choose the map whose zones you want to manage.")))
            {
                ShowMapMenu();
            }
            PawnWorkOrder? normalEntry = PawnSafeZoneEntry();
            int normalMapId = detailZoneMap != null
                ? detailZoneMap.uniqueID
                : SafeZoneRules.UnsetMapUniqueId;
            bool hasNormalMap = detailZoneMap != null;
            bool normalLinked = hasNormalMap
                && ZoneAssignmentService.IsNormalZoneLinked(normalEntry, normalMapId);

            ResolveCurrentNormalZone(out NormalZoneResolution resolution,
                out Area? effectiveArea, out bool hasResolution);
            bool missing = hasResolution && !resolution.Unrestricted && effectiveArea == null;
            if (missing && detailZoneMap != null && pawn != null && pawn.Map == detailZoneMap
                && pawn.playerSettings != null)
            {
                effectiveArea = pawn.playerSettings.AreaRestrictionInPawnCurrentMap;
            }
            detailZoneMissing = missing;

            Rect selectorRow = rows.Next();
            const float swatchSize = UiSpacing.IconSmall;
            Rect swatch = new Rect(selectorRow.x,
                selectorRow.y + Mathf.Max(0f, (selectorRow.height - swatchSize) * 0.5f),
                swatchSize, swatchSize);
            Widgets.DrawBoxSolid(swatch,
                effectiveArea == null ? ZoneColorUi.UnrestrictedSwatch : effectiveArea.Color);
            UiBorder.Draw(swatch);
            string areaLabel = effectiveArea == null
                ? T("AbysmalOrderedWork.Common.Unrestricted", "Unrestricted")
                : (effectiveArea.Label ?? "");
            string stateLabel;
            string selectorTip;
            switch (resolution.Kind)
            {
                case NormalZoneResolutionKind.Shared:
                    stateLabel = string.Format(T("AbysmalOrderedWork.Zone.LinkedZone",
                        "Linked: {0}"), areaLabel);
                    selectorTip = T("AbysmalOrderedWork.Zone.LinkedZoneTip",
                        "Linked to this pawn's shared normal zone: resolves the shared area by name on this map. Click to assign a unique override for this map.");
                    break;
                case NormalZoneResolutionKind.Override:
                    stateLabel = string.Format(T("AbysmalOrderedWork.Zone.OverrideZone",
                        "Unique for this map: {0}"), areaLabel);
                    selectorTip = T("AbysmalOrderedWork.Zone.OverrideZoneTip",
                        "Unique override for this map. Click to change the zone, set Unrestricted or link back to the shared normal zone; right-click links back to the shared normal zone.");
                    break;
                default:
                    stateLabel = areaLabel;
                    selectorTip = T("AbysmalOrderedWork.Zone.NoBindingTip",
                        "No saved zone binding applies on this map; click to assign the shared zone or a unique override for this map.");
                    break;
            }
            Rect selectorRect = new Rect(swatch.xMax + UiSpacing.Pad, selectorRow.y,
                Mathf.Max(0f, selectorRow.width - swatchSize - UiSpacing.Pad), selectorRow.height);
            if (Event.current.type == EventType.MouseDown && Event.current.button == 1
                && selectorRect.Contains(Event.current.mousePosition)
                && detailZoneMap != null && resolution.IsOverride)
            {
                Event.current.Use();
                ClearSelectedPawnNormalZoneOverride();
                return;
            }
            if (UiButtonBar.ButtonEllipsis(selectorRect, stateLabel, detailZoneMap != null,
                selectorTip))
            {
                ShowAreaMenu();
            }

            // R48 S79: the normal-zone link/override toggle is a switch row.
            // B3: the Zones button sits horizontally beside the override switch.
            bool normalOverride = SafeZoneRules.ResolveNormalZoneOverrideSwitch(
                hasNormalMap, normalLinked);
            Rect normalSwitchRow = rows.Next();
            ZoneManagerMetrics.DetailsZoneRowWidths(normalSwitchRow.width,
                out float normalSwitchWidth, out float zonesButtonWidth,
                out float zonesRowGap);
            Rect[] normalSwitchColumns = UiFlex.Columns(normalSwitchRow, zonesRowGap,
                Mathf.Max(0.0001f, normalSwitchWidth),
                Mathf.Max(0.0001f, zonesButtonWidth));
            Rect normalSwitchRect = normalSwitchColumns[0];
            Rect zonesButtonRect = normalSwitchColumns[1];
            string normalSwitchLabel = SafeZoneRules.FormatSwitchLabel(
                T("AbysmalOrderedWork.Zone.NormalLinkSwitch", "Unique for this map: {0}"),
                normalOverride,
                T("AbysmalOrderedWork.Zone.Manager.SafeZonesSwitchOn", "On"),
                T("AbysmalOrderedWork.Zone.Manager.SafeZonesSwitchOff", "Off"));
            string normalSwitchTip = !hasNormalMap
                ? T("AbysmalOrderedWork.Zone.Manager.NoMapTip", "No map is available.")
                : normalOverride
                    ? T("AbysmalOrderedWork.Zone.NormalLinkUnlinkedTip",
                        "Unique for this map: this pawn has a per-map normal-zone override on this map. Click to link back to the shared normal zone.")
                    : T("AbysmalOrderedWork.Zone.NormalLinkLinkedTip",
                        "Linked to this pawn's shared normal zone: inherits the shared area by name on this map. Click to unlink and create a per-map override copying the current assignment.");
            if (UiButtonBar.ButtonEllipsis(normalSwitchRect, normalSwitchLabel,
                hasNormalMap && pawn != null, normalSwitchTip,
                normalOverride ? UiColors.SelectionGreen : (Color?)null))
            {
                ZoneAssignmentService.ToggleNormalZoneLink(pawn, normalMapId);
                RefreshZoneAssignmentForMap();
                return;
            }
            if (UiButtonBar.ButtonEllipsis(zonesButtonRect,
                T("AbysmalOrderedWork.Zone.Open", "Zones"),
                hasNormalMap && pawn != null,
                T("AbysmalOrderedWork.Zone.OpenTip", "Manage this map's zones")))
            {
                Find.WindowStack.Add(new Dialog_ZoneManager(detailZoneMap));
            }

            if (detailZoneResetArmed && Time.realtimeSinceStartup >= detailZoneResetUntil)
            {
                detailZoneResetArmed = false;
            }
            bool canResetPawn = pawn != null && SafeZoneService.PawnHasOverrides(pawn);
            if (!canResetPawn)
            {
                detailZoneResetArmed = false;
            }
            Rect bulkRow = rows.Next();
            Rect[] bulkColumns = UiFlex.Columns(bulkRow, UiSpacing.Micro, 1f, 1f);
            if (UiButtonBar.ButtonEllipsis(bulkColumns[0],
                T("AbysmalOrderedWork.Zone.Clipboard", "Clipboard"),
                pawn != null,
                T("AbysmalOrderedWork.Zone.ClipboardTip",
                    "Copy or replace the full zone configuration of this pawn: per-map normal zone bindings, per-map own safe-zone lists and per-map enabled overrides.")))
            {
                OpenZoneClipboardMenu();
            }
            string resetLabel = detailZoneResetArmed
                ? T("AbysmalOrderedWork.Zone.ResetAllOverridesConfirm", "Confirm reset")
                : T("AbysmalOrderedWork.Zone.ResetAllOverrides", "Reset overrides");
            string resetTip = !canResetPawn
                ? T("AbysmalOrderedWork.Zone.ResetAllOverridesDisabledTip",
                    "This pawn has no zone overrides to reset.")
                : detailZoneResetArmed
                    ? T("AbysmalOrderedWork.Zone.ResetAllOverridesArmed",
                        "Click the same button again within 5 seconds to reset every zone override of this pawn.")
                    : T("AbysmalOrderedWork.Zone.ResetAllOverridesTip",
                        "Reset this pawn's overrides on every map: normal zone overrides, own safe-zone lists and enabled states.");
            if (UiButtonBar.ButtonEllipsis(bulkColumns[1], resetLabel, canResetPawn, resetTip,
                detailZoneResetArmed ? UiColors.ConfirmDanger : (Color?)null))
            {
                if (detailZoneResetArmed)
                {
                    detailZoneResetArmed = false;
                    int reset = SafeZoneService.ResetPawnOverrides(pawn);
                    pawnSafeZoneDrag.Cancel();
                    RefreshZoneAssignmentForMap();
                    NotifyPawnSafeZoneChanged();
                    Messages.Message(string.Format(T("AbysmalOrderedWork.Zone.ResetDone",
                        "Reset {0} zone override(s) for {1}."), reset, pawn!.LabelShort),
                        MessageTypeDefOf.TaskCompletion, false);
                }
                else
                {
                    detailZoneResetArmed = true;
                    detailZoneResetUntil = Time.realtimeSinceStartup + ZoneResetConfirmSeconds;
                }
            }

            if (detailZoneMissing)
            {
                Rect warningRow = rows.Next();
                string warning = T("AbysmalOrderedWork.Zone.Warning",
                    "Warning: the saved area no longer exists on this map. The reference is preserved.");
                Color previous = GUI.color;
                GUI.color = UiColors.WarningText;
                UiPresetDialog.DrawMessage(warningRow, warning);
                GUI.color = previous;
            }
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
            detailZoneMissing = false;
            if (detailZoneMap == null || pawn == null)
            {
                return;
            }
            ResolveCurrentNormalZone(out NormalZoneResolution resolution,
                out Area? effectiveArea, out bool hasResolution);
            detailZoneMissing = hasResolution && !resolution.Unrestricted
                && effectiveArea == null;
        }

        private void ResolveCurrentNormalZone(out NormalZoneResolution resolution,
            out Area? effectiveArea, out bool hasResolution)
        {
            resolution = new NormalZoneResolution();
            effectiveArea = null;
            hasResolution = false;
            if (detailZoneMap == null || pawn == null)
            {
                return;
            }
            PawnWorkOrder? entry = PawnSafeZoneEntry();
            resolution = ZoneAssignmentService.ResolveEffectiveNormalZone(entry,
                detailZoneMap.uniqueID);
            effectiveArea = ZoneAssignmentService.ResolveEffectiveNormalArea(detailZoneMap,
                entry, out hasResolution);
            if (!hasResolution && pawn.Map == detailZoneMap && pawn.playerSettings != null)
            {
                effectiveArea = pawn.playerSettings.AreaRestrictionInPawnCurrentMap;
            }
        }

        private void SetZoneMap(Map map)
        {
            pawnSafeZoneDrag.Cancel();
            detailZoneMap = map;
            detailZoneResetArmed = false;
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
                    options.Add(new FloatMenuOption(ZoneUiText.MapLabel(captured), delegate
                    {
                        SetZoneMap(captured);
                    }));
                }
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private void ShowAreaMenu()
        {
            if (detailZoneMap == null)
            {
                return;
            }
            PawnWorkOrder? entry = PawnSafeZoneEntry();
            NormalZoneResolution resolution = ZoneAssignmentService.ResolveEffectiveNormalZone(
                entry, detailZoneMap.uniqueID);
            List<FloatMenuOption> options = new List<FloatMenuOption>();
            if (resolution.IsOverride)
            {
                options.Add(new FloatMenuOption(
                    T("AbysmalOrderedWork.Zone.ReturnToShared", "Link to shared zone"),
                    delegate
                    {
                        ClearSelectedPawnNormalZoneOverride();
                    }));
            }
            options.Add(new FloatMenuOption(
                T("AbysmalOrderedWork.Common.Unrestricted", "Unrestricted"),
                delegate
                {
                    AssignSelectedPawnToArea(null);
                }));
            foreach (Area area in ZoneAssignmentService.AssignableAreas(detailZoneMap))
            {
                Area captured = area;
                options.Add(new FloatMenuOption(captured.Label ?? "", delegate
                {
                    AssignSelectedPawnToArea(captured);
                }));
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private void ClearSelectedPawnNormalZoneOverride()
        {
            if (pawn == null || detailZoneMap == null)
            {
                return;
            }
            ZoneAssignmentService.ClearNormalZoneOverride(pawn, detailZoneMap.uniqueID);
            RefreshZoneAssignmentForMap();
        }

        private void AssignSelectedPawnToArea(Area? area)
        {
            if (pawn == null || detailZoneMap == null)
            {
                return;
            }
            ZoneAssignmentService.AssignPawn(pawn, detailZoneMap, area);
            RefreshZoneAssignmentForMap();
        }
    }
}
