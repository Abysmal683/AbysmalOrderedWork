using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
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
        internal static Action<Pawn, WorkTypeDef, StringBuilder>? PawnSpecificOverrideHook { get; set; }

        internal sealed class LaneData
        {
            public readonly List<WorkTypeDef> types = new List<WorkTypeDef>();
            public readonly List<string> ids = new List<string>();
        }

        private sealed class LaneCache
        {
            public int Version;
            public int Tick;
            public LaneData? Data;
        }

        private sealed class GameLaneCache
        {
            public readonly ConditionalWeakTable<Pawn, LaneCache> Lanes =
                new ConditionalWeakTable<Pawn, LaneCache>();
        }

        // Keyed on the Game instance (weak key) so a new or loaded game never sees
        // lanes cached for the previous one, without retaining a static Game.
        private static readonly ConditionalWeakTable<Game, GameLaneCache> gameLaneCaches =
            new ConditionalWeakTable<Game, GameLaneCache>();

        private static ConditionalWeakTable<Pawn, LaneCache>? LaneCacheFor(Game? game)
        {
            if (game == null)
            {
                return null;
            }
            if (gameLaneCaches.TryGetValue(game, out GameLaneCache? cachedLanes) && cachedLanes != null)
            {
                return cachedLanes.Lanes;
            }
            cachedLanes = new GameLaneCache();
            gameLaneCaches.Add(game, cachedLanes);
            return cachedLanes.Lanes;
        }

        internal static LaneData BuildLane(Pawn pawn)
        {
            ConditionalWeakTable<Pawn, LaneCache>? laneCache = LaneCacheFor(Current.Game);

            AbysmalOrderedWorkGameComponent component = AbysmalOrderedWorkGameComponent.GetOrCreate();
            PawnWorkOrder? entry = component != null ? component.GetEntry(pawn) : null;
            int version = entry != null ? entry.orderVersion : -1;
            int tick = Find.TickManager != null ? Find.TickManager.TicksGame : 0;
            LaneCache? cached;
            if (entry != null && laneCache != null && laneCache.TryGetValue(pawn, out cached)
                && cached.Version == version && cached.Data != null
                && UiRefreshRules.IsFresh(cached.Tick, tick,
                    AbysmalOrderedWorkSettings.UiRefreshIntervalTicks))
            {
                return cached.Data;
            }

            LaneData lane = new LaneData();
            foreach (string id in WorkOrderService.GetOrder(pawn))
            {
                WorkTypeDef? workType = DefDatabase<WorkTypeDef>.GetNamedSilentFail(id);
                if (workType != null)
                {
                    lane.types.Add(workType);
                    lane.ids.Add(id);
                }
            }
            if (entry != null && laneCache != null)
            {
                laneCache.Remove(pawn);
                laneCache.Add(pawn, new LaneCache { Version = version, Tick = tick, Data = lane });
            }
            return lane;
        }

        internal static void DrawRowState(Rect rowRect, Pawn pawn)
        {
            if (Find.Selector != null && Find.Selector.IsSelected(pawn))
            {
                UiBorder.Draw(rowRect, selected: true);
            }
        }

        /// <summary>
        /// Zone currently in force for a pawn on a map (R30 S11): the saved binding
        /// resolves first, like the details Zone module; without a usable binding the
        /// live map restriction is used.
        /// </summary>
        internal static Area? ResolvePawnZoneArea(Pawn pawn, Map map)
        {
            if (pawn == null || map == null)
            {
                return null;
            }
            PawnWorkOrder? entry = AbysmalOrderedWorkGameComponent.GetOrCreate()?.GetEntry(pawn);
            PawnZoneBinding? binding = null;
            if (entry?.zones != null)
            {
                for (int i = 0; i < entry.zones.Count; i++)
                {
                    PawnZoneBinding? candidate = entry.zones[i];
                    if (candidate != null && candidate.mapUniqueId == map.uniqueID)
                    {
                        binding = candidate;
                        break;
                    }
                }
            }
            if (binding != null)
            {
                if (binding.unrestricted)
                {
                    return null;
                }
                Area? resolved = ZoneAssignmentService.ResolveArea(map, binding);
                if (resolved != null)
                {
                    return resolved;
                }
            }
            if (pawn.Map == map && pawn.playerSettings != null)
            {
                return pawn.playerSettings.AreaRestrictionInPawnCurrentMap;
            }
            return null;
        }
    }
}
