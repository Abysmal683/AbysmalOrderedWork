using System;
using System.Collections.Generic;
using System.Linq;
using OrderedWork.Config;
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
        private const float SafeZoneHeaderHeight = 16f;
        private const float SafeZoneRowHeight = 18f;
        private const float SafeZoneGap = 1f;
        private const float SafeZoneRowButtonWidth = 16f;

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
            Rect[] columns = UiFlex.Columns(new Rect(0f, 0f, content.width, content.height),
                UiSpacing.Small, 1.15f, 1f);
            DrawZoneAssignmentSection(columns[0]);
            DrawPawnSafeZoneSection(columns[1], content.height);
        }

        private void DrawZoneAssignmentSection(Rect area)
        {
            UiRows rows = new UiRows(new Rect(area.x, area.y, area.width, area.height),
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

        private void DrawPawnSafeZoneSection(Rect area, float availableHeight)
        {
            PawnWorkOrder? entry = PawnSafeZoneEntry();
            SafeZoneMode mode = entry != null ? entry.safeZoneMode : SafeZoneMode.Inherit;
            List<string> ownKeys = SafeZoneRules.NormalizeKeys(entry?.safeZoneKeys);
            List<ZoneDefinition> definitions = ZoneDefinitionStore.LoadCached();
            List<SafeZoneEntry> global = SafeZoneStore.CopyEntriesForMap(
                SafeZoneService.MapNameFor(detailZoneMap ?? pawn?.Map));
            float y = area.y;
            Rect header = new Rect(area.x, y, area.width, SafeZoneHeaderHeight);
            WorkPanel.DrawBoldRowText(header,
                T("OrderedWork.Zone.SafeZones.Title", "Safe zones"));
            TooltipHandler.TipRegion(header,
                T("OrderedWork.Zone.SafeZones.TitleTip",
                    "Automatic safe zones for this pawn. Inherit uses the global list; Own replaces it with this pawn's list (up to 5)."));
            y += SafeZoneHeaderHeight + SafeZoneGap;
            Rect modeRow = new Rect(area.x, y, area.width, SafeZoneRowHeight);
            Rect[] modeColumns = UiFlex.Columns(modeRow, UiSpacing.Micro, 1f, 1f);
            string inheritLabel = (mode == SafeZoneMode.Inherit ? "✓ " : "")
                + T("OrderedWork.Zone.SafeZones.Inherit", "Inherit global");
            string ownLabel = (mode == SafeZoneMode.Own ? "✓ " : "")
                + T("OrderedWork.Zone.SafeZones.Own", "Own list");
            if (UiButtonBar.ButtonEllipsis(modeColumns[0], inheritLabel, entry != null,
                T("OrderedWork.Zone.SafeZones.InheritTip",
                    "Use the global safe-zone list for this pawn.")))
            {
                SetPawnSafeZoneMode(SafeZoneMode.Inherit);
                return;
            }
            if (UiButtonBar.ButtonEllipsis(modeColumns[1], ownLabel, entry != null,
                T("OrderedWork.Zone.SafeZones.OwnTip",
                    "Use this pawn's own safe-zone list.")))
            {
                SetPawnSafeZoneMode(SafeZoneMode.Own);
                return;
            }
            y += SafeZoneRowHeight + SafeZoneGap;
            int rowSlots = SafeZoneRules.MaxZones;
            if (mode == SafeZoneMode.Inherit)
            {
                List<string> globalKeys = SafeZoneRules.EffectiveKeys(SafeZoneMode.Inherit,
                    null, global);
                if (globalKeys.Count == 0)
                {
                    Rect emptyRow = new Rect(area.x, y, area.width, SafeZoneRowHeight);
                    WorkPanel.DrawRowText(emptyRow,
                        T("OrderedWork.Zone.SafeZones.Empty", "No safe zones."));
                }
                else
                {
                    for (int i = 0; i < rowSlots && i < globalKeys.Count; i++)
                    {
                        Rect row = new Rect(area.x, y + i * SafeZoneRowHeight,
                            area.width, SafeZoneRowHeight);
                        WorkPanel.DrawRowText(UiInset.All(row, UiSpacing.Micro),
                            SafeZoneLabelFor(globalKeys[i], definitions));
                    }
                }
            }
            else
            {
                if (ownKeys.Count == 0)
                {
                    Rect emptyRow = new Rect(area.x, y, area.width, SafeZoneRowHeight);
                    WorkPanel.DrawRowText(emptyRow,
                        T("OrderedWork.Zone.SafeZones.Empty", "No safe zones."));
                }
                else
                {
                    for (int i = 0; i < rowSlots && i < ownKeys.Count; i++)
                    {
                        Rect row = new Rect(area.x, y + i * SafeZoneRowHeight,
                            area.width, SafeZoneRowHeight);
                        DrawPawnSafeZoneRow(row, entry, ownKeys, i, definitions);
                    }
                }
            }
            Rect addRect = new Rect(area.x,
                y + rowSlots * SafeZoneRowHeight + SafeZoneGap, area.width,
                SafeZoneRowHeight);
            if (addRect.yMax > area.y + availableHeight + 0.5f)
            {
                return;
            }
            bool hasDefinition = HasAvailableSafeZoneDefinition(ownKeys, definitions);
            bool canAdd = entry != null && mode == SafeZoneMode.Own
                && ownKeys.Count < SafeZoneRules.MaxZones && hasDefinition;
            string addTip = mode == SafeZoneMode.Inherit
                ? T("OrderedWork.Zone.SafeZones.OwnFirstTip",
                    "Switch to Own list to edit this pawn's safe zones.")
                : ownKeys.Count >= SafeZoneRules.MaxZones
                    ? T("OrderedWork.Zone.SafeZones.Max", "Maximum 5 safe zones.")
                    : definitions.Count == 0
                        ? T("OrderedWork.Zone.SafeZones.NoDefinitions",
                            "Create a zone in the Zone Manager first.")
                        : !hasDefinition
                            ? T("OrderedWork.Zone.SafeZones.AllAdded",
                                "Every zone is already in this pawn's list.")
                            : T("OrderedWork.Zone.SafeZones.AddTip",
                                "Add a zone to this pawn's safe-zone list.");
            string addLabel = T("OrderedWork.Zone.SafeZones.Add", "Add") + " ("
                + ownKeys.Count + "/" + SafeZoneRules.MaxZones + ")";
            if (UiButtonBar.ButtonEllipsis(addRect, addLabel, canAdd, addTip))
            {
                ShowOwnSafeZoneMenu(entry!, ownKeys, definitions);
            }
        }

        private void DrawPawnSafeZoneRow(Rect row, PawnWorkOrder? entry,
            List<string> ownKeys, int index, List<ZoneDefinition> definitions)
        {
            Widgets.DrawBoxSolid(row, UiColors.Card);
            UiBorder.Draw(row);
            float buttonsWidth = SafeZoneRowButtonWidth * 3f + UiSpacing.Micro * 2f;
            Rect labelRect = new Rect(row.x + UiSpacing.Micro, row.y,
                Mathf.Max(0f, row.width - buttonsWidth - UiSpacing.Pad), row.height);
            WorkPanel.DrawRowText(labelRect,
                SafeZoneLabelFor(ownKeys[index], definitions));
            float buttonX = row.xMax - buttonsWidth - UiSpacing.Micro;
            Rect upRect = new Rect(buttonX, row.y + 1f, SafeZoneRowButtonWidth,
                row.height - 2f);
            Rect downRect = new Rect(buttonX + SafeZoneRowButtonWidth + UiSpacing.Micro,
                row.y + 1f, SafeZoneRowButtonWidth, row.height - 2f);
            Rect removeRect = new Rect(
                buttonX + (SafeZoneRowButtonWidth + UiSpacing.Micro) * 2f, row.y + 1f,
                SafeZoneRowButtonWidth, row.height - 2f);
            if (UiButtonBar.Button(upRect, "↑", index > 0,
                T("OrderedWork.Zone.SafeZones.UpTip",
                    "Move this safe zone earlier (higher priority on ties).")))
            {
                MovePawnSafeZone(entry, ownKeys, index, -1);
                return;
            }
            if (UiButtonBar.Button(downRect, "↓", index < ownKeys.Count - 1,
                T("OrderedWork.Zone.SafeZones.DownTip", "Move this safe zone later.")))
            {
                MovePawnSafeZone(entry, ownKeys, index, 1);
                return;
            }
            if (UiButtonBar.Button(removeRect, "×", true,
                T("OrderedWork.Zone.SafeZones.RemoveTip",
                    "Remove this safe zone from this pawn's list.")))
            {
                if (entry != null)
                {
                    List<string> updated = new List<string>(ownKeys);
                    updated.RemoveAt(index);
                    entry.safeZoneKeys = SafeZoneRules.NormalizeKeys(updated);
                    NotifyPawnSafeZoneChanged();
                }
            }
        }

        private PawnWorkOrder? PawnSafeZoneEntry()
        {
            if (pawn == null)
            {
                return null;
            }
            return OrderedWorkGameComponent.GetOrCreate()?.GetOrCreateEntry(pawn);
        }

        private void SetPawnSafeZoneMode(SafeZoneMode mode)
        {
            PawnWorkOrder? entry = PawnSafeZoneEntry();
            if (entry == null || entry.safeZoneMode == mode)
            {
                return;
            }
            entry.safeZoneMode = mode;
            entry.safeZoneKeys = SafeZoneRules.NormalizeKeys(entry.safeZoneKeys);
            NotifyPawnSafeZoneChanged();
        }

        private void MovePawnSafeZone(PawnWorkOrder? entry, List<string> ownKeys, int index,
            int delta)
        {
            if (entry == null || index < 0 || index >= ownKeys.Count)
            {
                return;
            }
            int target = index + delta;
            if (target < 0 || target >= ownKeys.Count)
            {
                return;
            }
            List<string> updated = new List<string>(ownKeys);
            string key = updated[index];
            updated.RemoveAt(index);
            updated.Insert(target, key);
            entry.safeZoneKeys = SafeZoneRules.NormalizeKeys(updated);
            NotifyPawnSafeZoneChanged();
        }

        private void ShowOwnSafeZoneMenu(PawnWorkOrder entry, List<string> ownKeys,
            List<ZoneDefinition> definitions)
        {
            List<FloatMenuOption> options = new List<FloatMenuOption>();
            foreach (ZoneDefinition? definition in definitions)
            {
                if (definition == null)
                {
                    continue;
                }
                bool present = ownKeys.Any(key => string.Equals(key, definition.Key,
                    StringComparison.OrdinalIgnoreCase));
                if (present)
                {
                    continue;
                }
                ZoneDefinition captured = definition;
                options.Add(new FloatMenuOption(captured.Label ?? captured.Key,
                    delegate
                    {
                        List<string> updated = new List<string>(ownKeys) { captured.Key };
                        entry.safeZoneKeys = SafeZoneRules.NormalizeKeys(updated);
                        NotifyPawnSafeZoneChanged();
                    }));
            }
            if (options.Count == 0)
            {
                return;
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private static bool HasAvailableSafeZoneDefinition(List<string> keys,
            List<ZoneDefinition> definitions)
        {
            for (int i = 0; i < definitions.Count; i++)
            {
                ZoneDefinition? definition = definitions[i];
                if (definition == null)
                {
                    continue;
                }
                if (!keys.Any(key => string.Equals(key, definition.Key,
                    StringComparison.OrdinalIgnoreCase)))
                {
                    return true;
                }
            }
            return false;
        }

        private static string SafeZoneLabelFor(string key, List<ZoneDefinition> definitions)
        {
            ZoneDefinition? definition = ZonePolicyRules.FindDefinition(definitions, key);
            if (definition != null)
            {
                return definition.Label ?? key;
            }
            return string.Format(
                T("OrderedWork.Zone.SafeZones.Missing", "Missing zone ({0})"), key);
        }

        private void NotifyPawnSafeZoneChanged()
        {
            SafeZoneTriggers.Notify(SafeZoneTrigger.Manual, pawn?.Map);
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
