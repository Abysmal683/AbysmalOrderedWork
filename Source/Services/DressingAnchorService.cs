using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using OrderedWork.Core;
using OrderedWork.Data;
using OrderedWork.Localization;
using RimWorld;
using Verse;
using Verse.AI;

namespace OrderedWork.Services
{
    internal static class DressingAnchorService
    {
        private const int AnchorSummaryThrottleTicks = 600;

        private sealed class AnchorLogState
        {
            public OrderedWorkLogThrottle Search = new OrderedWorkLogThrottle();
            public OrderedWorkLogThrottle Selected = new OrderedWorkLogThrottle();
        }

        private static readonly ConditionalWeakTable<Pawn, AnchorLogState> logStates =
            new ConditionalWeakTable<Pawn, AnchorLogState>();

        internal static DressingAnchorSettings? Get(Thing? thing)
        {
            if (thing?.Map == null)
            {
                return null;
            }
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            return component?.dressingAnchors?.FirstOrDefault(value =>
                value != null
                && value.thingId == thing.thingIDNumber
                && value.mapUniqueId == thing.Map.uniqueID);
        }

        internal static bool IsAnchor(Thing? thing)
        {
            return Get(thing) != null;
        }

        internal static Thing? FindAnchorById(Map? map, int thingId)
        {
            if (map?.listerBuildings?.allBuildingsColonist == null || thingId <= 0)
            {
                return null;
            }
            foreach (Building building in map.listerBuildings.allBuildingsColonist)
            {
                if (building != null && building.thingIDNumber == thingId
                    && building.Spawned && IsEligible(building)
                    && IsAnchor(building))
                {
                    return building;
                }
            }
            return null;
        }

        internal static int RadiusFor(Thing anchor)
        {
            DressingAnchorSettings? settings = Get(anchor);
            if (settings?.radius > 0)
            {
                return settings.radius;
            }
            return Math.Max(1, OrderedWorkMod.Settings?.equipmentSearchRadius
                ?? OrderedWorkSettings.DefaultEquipmentSearchRadius);
        }

        internal static void SetRadius(Thing anchor, int radius)
        {
            DressingAnchorSettings? settings = Get(anchor);
            if (settings == null)
            {
                return;
            }
            settings.radius = Math.Max(0, Math.Min(80, radius));
        }

        internal static void Toggle(Thing thing)
        {
            if (thing?.Map == null)
            {
                return;
            }
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            if (component == null)
            {
                return;
            }
            component.dressingAnchors ??= new List<DressingAnchorSettings>();
            DressingAnchorSettings? existing = Get(thing);
            if (existing != null)
            {
                component.dressingAnchors.Remove(existing);
                Messages.Message(OrderedWorkText.T(
                    "OrderedWork.Equipment.AnchorRemoved", "Dressing anchor removed."),
                    MessageTypeDefOf.TaskCompletion, false);
                return;
            }
            component.dressingAnchors.Add(new DressingAnchorSettings
            {
                mapUniqueId = thing.Map.uniqueID,
                thingId = thing.thingIDNumber
            });
            Messages.Message(OrderedWorkText.T(
                "OrderedWork.Equipment.AnchorAdded", "Dressing anchor added."),
                MessageTypeDefOf.TaskCompletion, false);
        }

        internal static bool IsEligible(Thing thing)
        {
            // Vanilla storage buildings: ISlotGroupParent (storage buildings and
            // shelves keep items spawned on cells) and IHaulSource containers
            // (Building_OutfitStand, kid outfit stand, Building_Bookcase and
            // DLC/mod equivalents that own a ThingOwner).
            return thing is Building
                && (thing is ISlotGroupParent || thing is IHaulSource)
                && thing is IStoreSettingsParent;
        }

        internal static Thing? FindNearestAnchor(Pawn pawn,
            WorkTypeDef? workType, IntVec3? destination = null)
        {
            if (pawn?.Map == null)
            {
                return null;
            }
            IntVec3 workCenter = destination.HasValue
                && destination.Value.IsValid
                ? destination.Value : pawn.Position;
            int baseVisionRange = Math.Max(1,
                OrderedWorkMod.Settings?.equipmentSearchRadius
                ?? OrderedWorkSettings.DefaultEquipmentSearchRadius);
            int marginPercent = Math.Max(0, Math.Min(100,
                OrderedWorkMod.Settings?.equipmentAnchorSearchMarginPercent ?? 0));
            float visionRange = baseVisionRange * (100 + marginPercent) / 100f;
            PathCostCache costs = new PathCostCache();
            return FindAnchors(pawn.Map)
                .Where(anchor => MatchesWorkType(Get(anchor), workType))
                .Where(anchor => pawn.CanReach(anchor, PathEndMode.ClosestTouch,
                    Danger.Deadly))
                .Where(anchor =>
                {
                    float pawnDistance = costs.Distance(pawn, anchor);
                    float destinationDistance = workCenter == pawn.Position
                        ? pawnDistance
                        : anchor.Position.DistanceTo(workCenter);
                    return AnchorStationRules.IsAnchorInVision(false,
                        pawnDistance, destinationDistance, visionRange);
                })
                .OrderBy(anchor => costs.Cost(pawn, anchor))
                .FirstOrDefault();
        }

        internal static List<Thing> FindBest(Pawn pawn, WorkTypeDef? workType,
            int max, PathCostCache costs, IntVec3 workCenter, bool wholeMap)
        {
            List<Thing> result = new List<Thing>();
            if (pawn?.Map == null || max <= 0)
            {
                return result;
            }
            if (!workCenter.IsValid)
            {
                workCenter = pawn.Position;
            }
            bool hasRoute = workCenter.IsValid && workCenter != pawn.Position;
            List<IntVec3>? route = hasRoute ? RouteNodes(pawn, workCenter) : null;
            int baseVisionRange = Math.Max(1,
                OrderedWorkMod.Settings?.equipmentSearchRadius
                ?? OrderedWorkSettings.DefaultEquipmentSearchRadius);
            int marginPercent = Math.Max(0, Math.Min(100,
                OrderedWorkMod.Settings?.equipmentAnchorSearchMarginPercent ?? 0));
            float visionRange = baseVisionRange * (100 + marginPercent) / 100f;
            bool verboseCandidates = EquipmentDiagnostics.VerboseEnabled
                && OrderedWorkMod.Settings?.equipmentDebugSearchAreas == true;
            List<Thing> anchors = FindAnchors(pawn.Map);
            AnchorLogState? logState = EquipmentDiagnostics.SearchEnabled
                ? logStates.GetOrCreateValue(pawn) : null;
            int logTick = logState != null
                ? (Find.TickManager?.TicksGame ?? 0) : 0;
            if (logState != null)
            {
                string searchKey = (workType?.defName ?? "-")
                    + "|" + max
                    + "|" + wholeMap
                    + "|" + baseVisionRange
                    + "|" + marginPercent
                    + "|" + hasRoute;
                if (logState.Search.Allow(searchKey, logTick,
                        AnchorSummaryThrottleTicks))
                {
                    EquipmentDiagnostics.Search("[AnchorSearch] pawn=" + pawn.LabelShort
                        + " workType=" + (workType?.defName ?? "-")
                        + " max=" + max
                        + " pawnPos=" + pawn.Position
                        + " workCenter=" + workCenter
                        + " baseVision=" + baseVisionRange
                        + " margin=" + marginPercent + "%"
                        + " visionRange=" + visionRange.ToString("0.##")
                        + " localOnly=" + !wholeMap
                        + " routeNodes=" + (route?.Count ?? 0)
                        + " hasRoute=" + hasRoute);
                }
            }
            List<(Thing Anchor, float Cost, float Score)> scored =
                new List<(Thing Anchor, float Cost, float Score)>();
            foreach (Thing anchor in anchors)
            {
                DressingAnchorSettings? settings = Get(anchor);
                bool matches = MatchesWorkType(settings, workType);
                bool reachable = pawn.CanReach(anchor, PathEndMode.ClosestTouch,
                    Danger.Deadly);
                int anchorRadius = RadiusFor(anchor);
                float pawnDistance = costs.Distance(pawn, anchor);
                float destinationDistance = hasRoute
                    ? anchor.Position.DistanceTo(workCenter) : pawnDistance;
                bool withinVision = AnchorStationRules.IsAnchorInVision(
                    wholeMap, pawnDistance, destinationDistance, visionRange);
                float routeDistance = hasRoute && route != null
                    ? RouteDistance(route, pawn.Position, workCenter,
                        anchor.Position)
                    : -1f;
                float cost = costs.Cost(pawn, anchor);
                float score = ScoreAnchor(cost, anchor, pawn.Position, workCenter,
                    hasRoute, route);
                if (verboseCandidates)
                {
                    EquipmentDiagnostics.Verbose("[AnchorCandidate] pawn="
                        + pawn.LabelShort
                        + " anchor=" + anchor.LabelShort
                        + " pos=" + anchor.Position
                        + " radius=" + anchorRadius
                        + " pawnPathDistance=" + pawnDistance.ToString("0.##")
                        + " destinationDistance=" + destinationDistance.ToString("0.##")
                        + " destinationReference=" + workCenter
                        + " withinVision=" + withinVision
                        + " workTypes=" + (settings?.workTypes == null
                            || settings.workTypes.Count == 0
                                ? "all"
                                : string.Join("|", settings.workTypes))
                        + " matches=" + matches
                        + " reachable=" + reachable
                        + " routeDistance=" + routeDistance.ToString("0.##")
                        + " score=" + score.ToString("0.###")
                        + " accepted=" + (matches && reachable && withinVision));
                }
                if (matches && reachable && withinVision)
                {
                    scored.Add((anchor, cost, score));
                }
            }
            List<Thing> selected = scored
                .OrderByDescending(value => value.Score)
                .ThenBy(value => value.Cost)
                .Take(max)
                .Select(value => value.Anchor)
                .ToList();
            if (logState != null)
            {
                string selectedAnchors = string.Join("|", selected.Select(value =>
                    value.LabelShort + "@" + value.Position));
                string selectedKey = (workType?.defName ?? "-")
                    + "|" + selected.Count + "/" + scored.Count
                    + "|" + selectedAnchors;
                if (logState.Selected.Allow(selectedKey, logTick,
                        AnchorSummaryThrottleTicks))
                {
                    EquipmentDiagnostics.Search("[AnchorSelected] pawn=" + pawn.LabelShort
                        + " count=" + selected.Count + "/" + scored.Count
                        + " anchors=" + selectedAnchors);
                }
            }
            return selected;
        }

        private static bool MatchesWorkType(DressingAnchorSettings? settings,
            WorkTypeDef? workType)
        {
            return AnchorStationRules.MatchesWorkType(settings?.workTypes,
                workType?.defName);
        }

        /// <summary>
        /// S1.2/S1.5 local release station: the selected compatible anchor near
        /// the pawn or work destination when it has a free drop cell next to its
        /// InteractionCell. Returns null so the caller drops at the pawn cell.
        /// </summary>
        internal static Thing? FindReleaseAnchor(Pawn pawn, WorkTypeDef? workType,
            IntVec3 destination, out IntVec3 dropCell)
        {
            dropCell = IntVec3.Invalid;
            if (pawn?.Map == null)
            {
                return null;
            }
            if (!destination.IsValid)
            {
                destination = pawn.Position;
            }
            int count = Math.Max(1,
                OrderedWorkMod.Settings?.equipmentAnchorSearchCount ?? 3);
            PathCostCache costs = new PathCostCache();
            List<Thing> anchors = FindBest(pawn, workType, count, costs,
                destination, wholeMap: false);
            foreach (Thing anchor in anchors)
            {
                if (anchor == null || anchor.Map != pawn.Map)
                {
                    continue;
                }
                bool compatible = MatchesWorkType(Get(anchor), workType);
                bool reachable = pawn.CanReach(anchor, PathEndMode.ClosestTouch,
                    Danger.Deadly);
                bool hasDropCell = TryFindReleaseDropCell(pawn, anchor,
                    out IntVec3 cell);
                if (!AnchorStationRules.UseAnchorForRelease(false, compatible,
                        reachable, nearRouteOrDestination: true, hasDropCell))
                {
                    continue;
                }
                dropCell = cell;
                EquipmentDiagnostics.Search("[AnchorRelease] pawn=" + pawn.LabelShort
                    + " workType=" + (workType?.defName ?? "-")
                    + " anchor=" + anchor.LabelShort
                    + " cell=" + cell.x + "," + cell.z);
                return anchor;
            }
            return null;
        }

        internal static bool TryFindReleaseDropCell(Pawn pawn, Thing anchor,
            out IntVec3 cell)
        {
            cell = IntVec3.Invalid;
            if (pawn?.Map == null || anchor?.Map != pawn.Map)
            {
                return false;
            }
            IntVec3 preferred = anchor.InteractionCell.IsValid
                ? anchor.InteractionCell : anchor.Position;
            if (IsUsableDropCell(pawn, preferred))
            {
                cell = preferred;
                return true;
            }
            foreach (IntVec3 candidate in anchor.OccupiedRect().ExpandedBy(1).Cells
                .OrderBy(value => value.DistanceTo(preferred)))
            {
                if (IsUsableDropCell(pawn, candidate))
                {
                    cell = candidate;
                    return true;
                }
            }
            return false;
        }

        private static bool IsUsableDropCell(Pawn pawn, IntVec3 cell)
        {
            return cell.IsValid && cell.InBounds(pawn.Map)
                && cell.Standable(pawn.Map)
                && pawn.CanReach(cell, PathEndMode.OnCell, Danger.Deadly);
        }

        private static float ScoreAnchor(float cost, Thing anchor,
            IntVec3 pawnPosition, IntVec3 workCenter, bool hasRoute,
            IReadOnlyList<IntVec3>? route)
        {
            if (cost >= float.MaxValue)
            {
                return float.MinValue;
            }
            float pathScore = 1f / (1f + cost / 20f);
            float routeScore = hasRoute
                ? 1f / (1f + RouteDistance(route, pawnPosition, workCenter,
                    anchor.Position) / 12f)
                : 1f;
            float targetScore = 1f / (1f
                + anchor.Position.DistanceTo(workCenter) / 20f);
            int storedDefs = CountDistinctApparelDefs(anchor);
            float stockScore = Math.Min(storedDefs, 6) / 6f;
            return pathScore * 2.5f + routeScore * 2.5f + targetScore * 1.5f
                + stockScore * 1.5f;
        }

        private static float RouteDistance(IReadOnlyList<IntVec3>? route,
            IntVec3 start, IntVec3 end, IntVec3 point)
        {
            if (route != null && route.Count > 0)
            {
                float best = float.MaxValue;
                foreach (IntVec3 cell in route)
                {
                    float distance = point.DistanceTo(cell);
                    if (distance < best)
                    {
                        best = distance;
                    }
                }
                return best;
            }
            return SegmentDistance(start, end, point);
        }

        private static List<IntVec3>? RouteNodes(Pawn pawn, IntVec3 target)
        {
            if (pawn?.Map == null || !target.IsValid)
            {
                return null;
            }
            PawnPath path = pawn.Map.pathFinder.FindPathNow(
                pawn.Position, new LocalTargetInfo(target), pawn, null,
                PathEndMode.ClosestTouch);
            try
            {
                return path.Found
                    ? new List<IntVec3>(path.NodesReversed)
                    : null;
            }
            finally
            {
                path.ReleaseToPool();
            }
        }

        private static float SegmentDistance(IntVec3 start, IntVec3 end,
            IntVec3 point)
        {
            float sx = start.x;
            float sz = start.z;
            float ex = end.x;
            float ez = end.z;
            float px = point.x;
            float pz = point.z;
            float dx = ex - sx;
            float dz = ez - sz;
            float lengthSquared = dx * dx + dz * dz;
            if (lengthSquared <= 0.0001f)
            {
                float ox = px - sx;
                float oz = pz - sz;
                return (float)Math.Sqrt(ox * ox + oz * oz);
            }
            float t = ((px - sx) * dx + (pz - sz) * dz) / lengthSquared;
            t = Math.Max(0f, Math.Min(1f, t));
            float closestX = sx + dx * t;
            float closestZ = sz + dz * t;
            float vx = px - closestX;
            float vz = pz - closestZ;
            return (float)Math.Sqrt(vx * vx + vz * vz);
        }

        private static int CountDistinctApparelDefs(Thing anchor)
        {
            HashSet<string> defs = new HashSet<string>(StringComparer.Ordinal);
            if (anchor is IThingHolder holder)
            {
                ThingOwner? held = holder.GetDirectlyHeldThings();
                if (held != null)
                {
                    foreach (Thing thing in held)
                    {
                        if (thing != anchor)
                        {
                            AddApparelDef(defs, thing);
                        }
                    }
                }
            }
            foreach (IntVec3 cell in anchor.OccupiedRect().Cells)
            {
                foreach (Thing thing in anchor.Map.thingGrid.ThingsListAt(cell))
                {
                    if (thing != anchor)
                    {
                        AddApparelDef(defs, thing);
                    }
                }
            }
            return defs.Count;
        }

        private static void AddApparelDef(HashSet<string> defs, Thing thing)
        {
            if (thing is Apparel apparel)
            {
                defs.Add(apparel.def.defName);
            }
        }

        internal static List<Thing> FindOverlappingAnchors()
        {
            List<Thing> anchors = FindAnchors();
            HashSet<Thing> overlapping = new HashSet<Thing>();
            for (int i = 0; i < anchors.Count; i++)
            {
                for (int j = i + 1; j < anchors.Count; j++)
                {
                    Thing left = anchors[i];
                    Thing right = anchors[j];
                    if (left.Map != right.Map
                        || !SharesWorkType(left, right)
                        || !IsCloseEnough(left, right))
                    {
                        continue;
                    }
                    overlapping.Add(left);
                    overlapping.Add(right);
                }
            }
            return overlapping
                .OrderBy(thing => thing.Map?.uniqueID ?? 0)
                .ThenBy(thing => thing.thingIDNumber)
                .ToList();
        }

        internal static List<Thing> FindAnchors(Map? onlyMap = null)
        {
            List<Thing> result = new List<Thing>();
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            if (component?.dressingAnchors == null || Find.Maps == null)
            {
                return result;
            }
            foreach (DressingAnchorSettings settings in component.dressingAnchors)
            {
                if (settings == null || settings.thingId <= 0)
                {
                    continue;
                }
                if (onlyMap != null && settings.mapUniqueId != onlyMap.uniqueID)
                {
                    continue;
                }
                Map? map = onlyMap ?? Find.Maps.FirstOrDefault(value =>
                    value != null && value.uniqueID == settings.mapUniqueId);
                if (map?.listerBuildings == null)
                {
                    continue;
                }
                Building? anchor = map.listerBuildings.allBuildingsColonist
                    .FirstOrDefault(value =>
                        value != null
                        && value.thingIDNumber == settings.thingId
                        && IsEligible(value));
                if (anchor != null)
                {
                    result.Add(anchor);
                }
            }
            return result;
        }

        internal static string AnchorGroupLabel(Thing anchor)
        {
            if (anchor is IStorageGroupMember member
                && member.Group != null)
            {
                string? label = member.Group.RenamableLabel;
                if (string.IsNullOrWhiteSpace(label))
                {
                    label = member.Group.BaseLabel;
                }
                if (string.IsNullOrWhiteSpace(label))
                {
                    label = member.Group.GroupingLabel;
                }
                if (!string.IsNullOrWhiteSpace(label))
                {
                    return label;
                }
            }
            return anchor.LabelCap;
        }

        internal static string WorkTypeSummary(Thing anchor)
        {
            DressingAnchorSettings? settings = Get(anchor);
            List<string>? workTypes = settings?.workTypes;
            if (workTypes == null || workTypes.Count == 0)
            {
                return OrderedWorkText.T(
                    "OrderedWork.Alert.DressingAnchorOverlap.AllWorkTypes",
                    "all WorkTypes");
            }
            if (workTypes.Count >= DefDatabase<WorkTypeDef>
                .AllDefsListForReading.Count)
            {
                return OrderedWorkText.T(
                    "OrderedWork.Alert.DressingAnchorOverlap.AllWorkTypes",
                    "all WorkTypes");
            }
            return string.Join(", ", workTypes.Select(WorkTypeLabel));
        }

        private static string WorkTypeLabel(string defName)
        {
            WorkTypeDef? workType = DefDatabase<WorkTypeDef>.GetNamedSilentFail(defName);
            return workType != null ? workType.labelShort : defName;
        }

        private static bool SharesWorkType(Thing left, Thing right)
        {
            DressingAnchorSettings? leftSettings = Get(left);
            DressingAnchorSettings? rightSettings = Get(right);
            List<string>? leftTypes = leftSettings?.workTypes;
            List<string>? rightTypes = rightSettings?.workTypes;
            bool leftAll = leftTypes == null || leftTypes.Count == 0;
            bool rightAll = rightTypes == null || rightTypes.Count == 0;
            if (leftAll || rightAll)
            {
                return true;
            }
            return leftTypes != null && rightTypes != null
                && leftTypes.Any(rightTypes.Contains);
        }

        private static bool IsCloseEnough(Thing left, Thing right)
        {
            Region? leftRegion = AnchorRegion(left);
            Region? rightRegion = AnchorRegion(right);
            if (leftRegion == null || leftRegion != rightRegion)
            {
                return false;
            }
            float overlapDistance = RadiusFor(left) + RadiusFor(right);
            return left.Position.DistanceTo(right.Position) <= overlapDistance;
        }

        private static Region? AnchorRegion(Thing anchor)
        {
            if (anchor?.Map == null)
            {
                return null;
            }
            Region? region = anchor.Position.GetRegion(
                anchor.Map, RegionType.Set_Passable);
            if (region != null)
            {
                return region;
            }
            IntVec3 cell = anchor.InteractionCell.IsValid
                ? anchor.InteractionCell
                : anchor.Position;
            return cell.GetRegion(anchor.Map, RegionType.Set_Passable);
        }

        internal static void Reconcile(OrderedWorkGameComponent? component = null)
        {
            component ??= OrderedWorkGameComponent.GetOrCreate();
            if (component?.dressingAnchors == null
                || Find.Maps == null
                || Find.Maps.Count == 0)
            {
                return;
            }

            component.dressingAnchors.RemoveAll(value => value == null || value.thingId <= 0);
            HashSet<int> liveMaps = new HashSet<int>(Find.Maps
                .Where(map => map != null)
                .Select(map => map.uniqueID));
            component.dressingAnchors.RemoveAll(value =>
                value.mapUniqueId == DressingAnchorSettings.UnknownMapId
                || !liveMaps.Contains(value.mapUniqueId));

            HashSet<long> seen = new HashSet<long>();
            component.dressingAnchors.RemoveAll(value =>
                !seen.Add(AnchorKey(value.mapUniqueId, value.thingId)));
        }

        internal static void PruneMissingMaps()
        {
            OrderedWorkGameComponent? component = OrderedWorkGameComponent.GetOrCreate();
            if (component?.dressingAnchors == null
                || Find.Maps == null
                || Find.Maps.Count == 0)
            {
                return;
            }

            HashSet<int> liveMaps = new HashSet<int>(Find.Maps
                .Where(map => map != null)
                .Select(map => map.uniqueID));
            component.dressingAnchors.RemoveAll(value =>
                value == null
                || value.thingId <= 0
                || value.mapUniqueId == DressingAnchorSettings.UnknownMapId
                || !liveMaps.Contains(value.mapUniqueId));
        }

        private static long AnchorKey(int mapUniqueId, int thingId)
        {
            return ((long)mapUniqueId << 32) ^ (uint)thingId;
        }
    }
}