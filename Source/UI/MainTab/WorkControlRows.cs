using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using OrderedWork.Data;
using OrderedWork.Services;
using RimWorld;
using UnityEngine;
using Verse;
using OrderedWork.UI.Layout;

namespace OrderedWork.UI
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

            OrderedWorkGameComponent component = OrderedWorkGameComponent.GetOrCreate();
            PawnWorkOrder? entry = component != null ? component.GetEntry(pawn) : null;
            int version = entry != null ? entry.orderVersion : -1;
            int tick = Find.TickManager != null ? Find.TickManager.TicksGame : 0;
            LaneCache? cached;
            if (entry != null && laneCache != null && laneCache.TryGetValue(pawn, out cached)
                && cached.Version == version && cached.Data != null
                && tick - cached.Tick < 60)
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
    }
}
