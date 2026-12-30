using System;
using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.Config;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Services;
using AbysmalOrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI
{
    public partial class MainTabWindow_WorkControl : MainTabWindow
    {
        private void DrawTopControls(Rect clothesRect, Rect recommendRect, Rect detailsRect, Rect viewRect)
        {
            List<Pawn> selected = WorkControlInteraction.GetSelectedColonists();
            bool hasSelection = selected.Count > 0;

            bool showEquipment = AbysmalOrderedWorkMod.Settings == null || AbysmalOrderedWorkMod.Settings.equipmentEnabled;
            if (showEquipment)
            {
                if (UiButtonBar.Button(clothesRect, AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Open", "Equipment")))
                {
                    Find.WindowStack.Add(new Dialog_EquipmentEditor(LoadedModManager.GetMod<AbysmalOrderedWorkMod>()));
                }
                if (Mouse.IsOver(clothesRect))
                {
                    TooltipHandler.TipRegion(clothesRect, AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.OpenTip", "Equipment sets and editor"));
                }
            }
            WorkControlZoneColumnMetrics.TopBarZoneControlsLayout(
                clothesRect.x, clothesRect.width, showEquipment,
                clothesRect.width, ZoneColumnToggleWidth, UiSpacing.Gap,
                AbysmalOrderedWorkSettings.ZoneSystemEnabled,
                out float zonesX, out float zonesWidth,
                out float zoneColumnX, out float zoneColumnWidth);
            if (AbysmalOrderedWorkSettings.ZoneSystemEnabled)
            {
                Rect zonesRect = new Rect(zonesX, clothesRect.y, zonesWidth,
                    clothesRect.height);
                if (UiButtonBar.Button(zonesRect, AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Zone.Open", "Zones")))
                {
                    Find.WindowStack.Add(new Dialog_ZoneManager());
                }
                if (Mouse.IsOver(zonesRect))
                {
                    TooltipHandler.TipRegion(zonesRect, AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Zone.OpenTip", "Manage this map's zones"));
                }
                Rect zoneColumnRect = new Rect(zoneColumnX, clothesRect.y,
                    zoneColumnWidth, clothesRect.height);
                bool zoneColumn = AbysmalOrderedWorkMod.Settings != null
                    && AbysmalOrderedWorkMod.Settings.workControlZoneColumn;
                if (UiButtonBar.ButtonEllipsis(zoneColumnRect,
                    AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.WorkControl.ZoneColumn", "Zone column"),
                    true,
                    AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.WorkControl.ZoneColumnTip",
                        "Show or hide the per-pawn zone column in Work Control."),
                    zoneColumn ? UiColors.AvailableHighlight : (Color?)null))
                {
                    if (AbysmalOrderedWorkMod.Settings != null)
                    {
                        AbysmalOrderedWorkMod.Settings.workControlZoneColumn = !zoneColumn;
                    }
                }
            }

            if (UiButtonBar.Button(recommendRect, AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.WorkControl.Recommend", "Recommend"), hasSelection))
            {
                for (int i = 0; i < selected.Count; i++)
                {
                    WorkOrderService.GenerateAndApplyRecommendation(selected[i]);
                }
            }
            if (Mouse.IsOver(recommendRect))
            {
                TooltipHandler.TipRegion(recommendRect, AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.WorkControl.RecommendTip", "Generate recommendation for selected pawn(s)"));
            }

            if (UiButtonBar.Button(detailsRect, AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.WorkControl.Details", "Details"), hasSelection))
            {
                Find.WindowStack.Add(new Dialog_WorkControlDetails(selected[0]));
            }
            if (Mouse.IsOver(detailsRect))
            {
                TooltipHandler.TipRegion(detailsRect, AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.WorkControl.DetailsTip", "More details for the first selected pawn"));
            }

            bool hideWorkTab = MainTabVisibilityRules.IsHidden(MainTabVisibilityRules.WorkDefName,
                AbysmalOrderedWorkSettings.HideWorkTab, AbysmalOrderedWorkSettings.HideScheduleTab);
            if (!hideWorkTab)
            {
                if (Widgets.ButtonText(viewRect, AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.WorkControl.ViewNumeric", "View: Numeric")))
                {
                    MainButtonDef workTab = DefDatabase<MainButtonDef>.GetNamedSilentFail(MainTabVisibilityRules.WorkDefName);
                    if (workTab != null)
                    {
                        Find.MainTabsRoot.ToggleTab(workTab, true);
                    }
                }
                if (Mouse.IsOver(viewRect))
                {
                    TooltipHandler.TipRegion(viewRect, AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.WorkControl.ViewTip", "Open the vanilla Work tab (Numeric view)"));
                }
            }
        }

        private static List<WorkTypeDef> GetPaletteOrder(List<WorkTypeDef> available)
        {
            if (available == null || available.Count == 0)
            {
                return new List<WorkTypeDef>();
            }
            WorkConfigProfile profile = WorkConfigStore.LoadEditingProfile(
                WorkConfigStore.LoadSelectedProfileName());
            List<WorkTypeDef> ordered = WorkConfigStore.GetOrderedVisibleWorkTypes(profile);
            HashSet<string> availableNames = new HashSet<string>(
                available.Where(t => t != null).Select(t => t.defName), StringComparer.Ordinal);
            List<WorkTypeDef> result = ordered
                .Where(t => t != null && availableNames.Contains(t.defName))
                .ToList();
            foreach (WorkTypeDef type in available)
            {
                if (type != null && !result.Contains(type))
                {
                    result.Add(type);
                }
            }
            return result;
        }

        private static List<Pawn> GetColonistsInDisplayOrder()
        {
            Map map = Find.CurrentMap;
            if (map == null)
            {
                return new List<Pawn>();
            }

            List<Pawn>? bar = null;
            try
            {
                bar = Find.ColonistBar != null ? Find.ColonistBar.GetColonistsInOrder() : null;
            }
            catch (Exception)
            {
                bar = null;
            }

            List<Pawn> result = new List<Pawn>();
            if (bar != null)
            {
                foreach (Pawn pawn in bar)
                {
                    if (pawn != null && !pawn.Dead && pawn.IsFreeColonist && pawn.Spawned && pawn.Map == map)
                    {
                        result.Add(pawn);
                    }
                }
            }

            if (result.Count == 0)
            {
                result = map.mapPawns.FreeColonists.Where(p => p != null && !p.Dead).ToList();
            }
            return result;
        }

        private List<Pawn> ApplySort(List<Pawn> source)
        {
            if (source == null || source.Count == 0)
            {
                return source ?? new List<Pawn>();
            }

            if (workFilter != null && workFilter.relevantSkills != null && workFilter.relevantSkills.Count > 0)
            {
                Func<Pawn, int> skillKey = p =>
                {
                    int best = 0;
                    foreach (SkillDef skill in workFilter.relevantSkills)
                    {
                        if (skill == null || p.skills == null)
                        {
                            continue;
                        }
                        SkillRecord record = p.skills.GetSkill(skill);
                        if (record != null && record.Level > best)
                        {
                            best = record.Level;
                        }
                    }
                    return best;
                };
                Func<Pawn, Passion> passionKey = p =>
                {
                    Passion best = Passion.None;
                    foreach (SkillDef skill in workFilter.relevantSkills)
                    {
                        if (skill == null || p.skills == null)
                        {
                            continue;
                        }
                        SkillRecord record = p.skills.GetSkill(skill);
                        if (record != null && record.Level == skillKey(p) && record.passion > best)
                        {
                            best = record.passion;
                        }
                    }
                    return best;
                };

                if (sortDescending)
                {
                    return source.OrderByDescending(p => skillKey(p))
                        .ThenByDescending(p => passionKey(p))
                        .ThenBy(p => p.LabelShort, StringComparer.OrdinalIgnoreCase)
                        .ToList();
                }
                return source.OrderBy(p => skillKey(p))
                    .ThenBy(p => passionKey(p))
                    .ThenBy(p => p.LabelShort, StringComparer.OrdinalIgnoreCase)
                    .ToList();
            }

            // No filter: invert when toggled off.
            if (!sortDescending)
            {
                List<Pawn> reversed = new List<Pawn>(source);
                reversed.Reverse();
                return reversed;
            }
            return new List<Pawn>(source);
        }

        private List<Pawn> GetFilteredColonists(List<Pawn> allColonists, bool filtering)
        {
            int tick = Find.TickManager != null ? Find.TickManager.TicksGame : 0;
            string signature = (searchText ?? "") + "\u001f" + (workFilterText ?? "") + "\u001f"
                + filtering + "\u001f" + invertWorkFilter + "\u001f" + workFilterScope + "\u001f"
                + sortDescending + "\u001f" + allColonists.Count;
            if (cachedFilteredColonists != null
                && UiRefreshRules.IsSnapshotReusable(cachedFilterSignature, signature,
                    cachedFilterTick, tick, AbysmalOrderedWorkSettings.UiRefreshIntervalTicks))
            {
                return cachedFilteredColonists;
            }
            cachedFilteredColonists = filtering
                ? allColonists.Where(p => IsSearchMatch(p) && MatchesLineWorkFilter(p)).ToList()
                : new List<Pawn>(allColonists);
            cachedFilterSignature = signature;
            cachedFilterTick = tick;
            return cachedFilteredColonists;
        }
        private static void DrawCentered(Rect inRect, string message)
        {
            TextAnchor previous = Text.Anchor;
            Text.Anchor = TextAnchor.MiddleCenter;
            Widgets.Label(inRect, message);
            Text.Anchor = previous;
        }
    }
}