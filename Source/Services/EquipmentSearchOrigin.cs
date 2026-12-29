using System;
using System.Collections.Generic;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Data;
using RimWorld;
using Verse;
using Verse.AI;

namespace AbysmalOrderedWork.Services
{
    /// <summary>
    /// B6.1 automatic search origin: one local area around the pawn.
    /// Explicit B6.2 anchors will extend this model later.
    /// </summary>
    internal sealed class EquipmentSearchOrigin
    {
        public IntVec3 PawnCenter { get; }
        public IntVec3 TargetCenter { get; }
        public IReadOnlyList<IntVec3> Centers { get; }
        public int Radius { get; }
        public bool WholeMap { get; }
        private readonly HashSet<IntVec3>? areaCells;

        private EquipmentSearchOrigin(Map map, IntVec3 pawnCenter, IntVec3 targetCenter,
            int radius, bool wholeMap, IReadOnlyCollection<IntVec3>? routeCorridor)
        {
            PawnCenter = pawnCenter;
            TargetCenter = targetCenter;
            Radius = Math.Max(1, radius);
            WholeMap = wholeMap;
            Centers = pawnCenter == targetCenter
                ? new[] { pawnCenter }
                : new[] { pawnCenter, targetCenter };
            areaCells = wholeMap ? null : WallAwareArea.Build(map, Centers, Radius);
            if (areaCells != null && routeCorridor != null && routeCorridor.Count > 0)
            {
                areaCells.UnionWith(routeCorridor);
            }
        }

        private EquipmentSearchOrigin(Map map, IReadOnlyList<IntVec3> centers,
            IReadOnlyList<int> radii, IntVec3 pawnCenter, IntVec3 targetCenter,
            bool wholeMap, IReadOnlyCollection<IntVec3>? routeCorridor)
        {
            PawnCenter = pawnCenter;
            TargetCenter = targetCenter;
            Centers = centers;
            Radius = radii.Count > 0 ? Math.Max(1, radii[0]) : 1;
            WholeMap = wholeMap;
            if (wholeMap)
            {
                areaCells = null;
                return;
            }
            List<AreaCenter> points =
                new List<AreaCenter>(centers.Count);
            for (int i = 0; i < centers.Count; i++)
            {
                int radius = i < radii.Count
                    ? Math.Max(1, radii[i])
                    : Radius;
                points.Add(new AreaCenter(centers[i], radius));
            }
            areaCells = WallAwareArea.Build(map, points);
            if (routeCorridor != null && routeCorridor.Count > 0)
            {
                areaCells.UnionWith(routeCorridor);
            }
        }

        internal bool Contains(IntVec3 cell)
        {
            return areaCells == null || areaCells.Contains(cell);
        }

        internal static EquipmentSearchOrigin? FromCenter(Pawn pawn, IntVec3 center,
            int? searchRadiusOverride, bool wholeMap)
        {
            if (pawn?.Map == null)
            {
                return null;
            }
            int radius = searchRadiusOverride
                ?? AbysmalOrderedWorkMod.Settings?.equipmentSearchRadius
                ?? AbysmalOrderedWorkSettings.DefaultEquipmentSearchRadius;
            return Record(pawn, pawn.Position, center, radius, wholeMap);
        }

        internal static EquipmentSearchOrigin? FromAnchors(Pawn pawn,
            IReadOnlyList<Thing> anchors, int? searchRadiusOverride, bool wholeMap,
            IntVec3? destinationCenter = null)
        {
            if (pawn?.Map == null || anchors == null || anchors.Count == 0)
            {
                return null;
            }
            int pawnRadius = searchRadiusOverride
                ?? AbysmalOrderedWorkMod.Settings?.equipmentSearchRadius
                ?? AbysmalOrderedWorkSettings.DefaultEquipmentSearchRadius;
            List<IntVec3> centers = new List<IntVec3>(anchors.Count + 1)
            {
                pawn.Position
            };
            List<int> radii = new List<int>(anchors.Count + 1)
            {
                Math.Max(1, pawnRadius)
            };
            foreach (Thing anchor in anchors)
            {
                if (anchor == null)
                {
                    continue;
                }
                WorkDestinationCell anchorCell = SafeInteractionCell(anchor);
                if (!anchorCell.IsValid)
                {
                    anchorCell = SafePositionCell(anchor);
                }
                if (!anchorCell.IsValid)
                {
                    continue;
                }
                centers.Add(new IntVec3(anchorCell.X, 0, anchorCell.Z));
                radii.Add(searchRadiusOverride
                    ?? DressingAnchorService.RadiusFor(anchor));
            }
            IntVec3 destination = destinationCenter.HasValue
                && destinationCenter.Value.IsValid
                ? destinationCenter.Value : pawn.Position;
            if (destination != pawn.Position && !centers.Contains(destination))
            {
                centers.Add(destination);
                radii.Add(Math.Max(1, pawnRadius));
            }
            IntVec3 target = destination != pawn.Position
                ? destination
                : (centers.Count > 1 ? centers[1] : pawn.Position);
            IReadOnlyCollection<IntVec3>? routeCorridor =
                RouteCorridor(pawn, pawn.Position, destination);
            EquipmentSearchOrigin origin = new EquipmentSearchOrigin(pawn.Map,
                centers, radii, pawn.Position, target, wholeMap, routeCorridor);
            List<AreaCenter> debugAreas = new List<AreaCenter>(centers.Count);
            for (int i = 0; i < centers.Count; i++)
            {
                debugAreas.Add(new AreaCenter(centers[i], radii[i]));
            }
            EquipmentSearchDebug.Set(pawn, debugAreas);
            PawnWorkOrder? entry = AbysmalOrderedWorkGameComponent.GetOrCreate()?.GetEntry(pawn);
            if (entry != null)
            {
                entry.equipmentDebugCenter = pawn.Position;
                entry.equipmentDebugSecondCenter = target;
                entry.equipmentDebugRadius = Math.Max(1, pawnRadius);
                entry.equipmentDebugValid = true;
                entry.equipmentDebugSecondValid = target != pawn.Position;
            }
            return origin;
        }

        internal static EquipmentSearchOrigin? FromJob(Pawn pawn, Job? sourceJob,
            int? searchRadiusOverride, bool wholeMap)
        {
            if (pawn?.Map == null)
            {
                return null;
            }
            IntVec3 center = WorkCenterFor(pawn, sourceJob);
            int radius = searchRadiusOverride
                ?? AbysmalOrderedWorkMod.Settings?.equipmentSearchRadius
                ?? AbysmalOrderedWorkSettings.DefaultEquipmentSearchRadius;
            return Record(pawn, pawn.Position, center, radius, wholeMap);
        }

        private static EquipmentSearchOrigin Record(Pawn pawn, IntVec3 pawnCenter,
            IntVec3 targetCenter, int radius, bool wholeMap)
        {
            IReadOnlyCollection<IntVec3>? routeCorridor =
                RouteCorridor(pawn, pawnCenter, targetCenter);
            EquipmentSearchOrigin origin = new EquipmentSearchOrigin(pawn.Map,
                pawnCenter, targetCenter, radius, wholeMap, routeCorridor);
            List<AreaCenter> debugAreas = new List<AreaCenter>
            {
                new AreaCenter(pawnCenter, radius)
            };
            if (targetCenter != pawnCenter)
            {
                debugAreas.Add(new AreaCenter(targetCenter, radius));
            }
            EquipmentSearchDebug.Set(pawn, debugAreas);
            PawnWorkOrder? entry = AbysmalOrderedWorkGameComponent.GetOrCreate()?.GetEntry(pawn);
            if (entry != null)
            {
                entry.equipmentDebugCenter = pawnCenter;
                entry.equipmentDebugSecondCenter = targetCenter;
                entry.equipmentDebugRadius = radius;
                entry.equipmentDebugValid = true;
                entry.equipmentDebugSecondValid = pawnCenter != targetCenter;
            }
            return origin;
        }

        internal static IntVec3 WorkCenterFor(Pawn pawn, Job? job)
        {
            if (pawn == null)
            {
                return IntVec3.Invalid;
            }
            WorkDestination destination = ResolveWorkDestination(pawn, job);
            if (!destination.Cell.IsValid)
            {
                return pawn.Position;
            }
            return new IntVec3(destination.Cell.X, 0, destination.Cell.Z);
        }

        private static IReadOnlyCollection<IntVec3>? RouteCorridor(Pawn pawn,
            IntVec3 start, IntVec3 target)
        {
            if (pawn?.Map == null || !start.IsValid || !target.IsValid
                || start == target)
            {
                return null;
            }
            List<IntVec3>? nodes;
            try
            {
                nodes = DressingAnchorService.RouteNodes(pawn, target);
            }
            catch (Exception)
            {
                return null;
            }
            if (nodes == null || nodes.Count == 0)
            {
                return null;
            }
            List<WorkDestinationCell> path =
                new List<WorkDestinationCell>(nodes.Count);
            foreach (IntVec3 node in nodes)
            {
                if (node.IsValid)
                {
                    path.Add(WorkDestinationCell.Of(node.x, node.z));
                }
            }
            if (path.Count == 0)
            {
                return null;
            }
            HashSet<WorkDestinationCell> corridor =
                AnchorStationRules.RouteCorridorCells(path, 1);
            if (corridor.Count == 0)
            {
                return null;
            }
            HashSet<IntVec3> result = new HashSet<IntVec3>();
            foreach (WorkDestinationCell cell in corridor)
            {
                result.Add(new IntVec3(cell.X, 0, cell.Z));
            }
            return result;
        }

        internal static WorkDestination ResolveWorkDestination(Pawn pawn, Job? job)
        {
            if (pawn == null)
            {
                return default;
            }
            WorkDestinationCell pawnCell = pawn.Position.IsValid
                ? WorkDestinationCell.Of(pawn.Position.x, pawn.Position.z)
                : WorkDestinationCell.Invalid;
            return WorkDestinationRules.Resolve(
                SafeTargetFor(pawn, job?.targetA ?? default),
                SafeTargetFor(pawn, job?.targetB ?? default), pawnCell);
        }

        private static WorkDestinationTarget SafeTargetFor(Pawn pawn,
            LocalTargetInfo target)
        {
            try
            {
                return TargetFor(pawn, target);
            }
            catch (Exception)
            {
                // WorkDestination runs inside job/equipment prefixes; an
                // unexpected target getter failure degrades to no target
                // instead of aborting EndCurrentJob or job start.
                return WorkDestinationTarget.None;
            }
        }

        private static WorkDestinationCell SafePositionCell(Thing? thing)
        {
            if (thing == null || !thing.Spawned || thing.Map == null)
            {
                return WorkDestinationCell.Invalid;
            }
            IntVec3 position = thing.Position;
            if (!position.IsValid || !position.InBounds(thing.Map))
            {
                return WorkDestinationCell.Invalid;
            }
            return WorkDestinationCell.Of(position.x, position.z);
        }

        // Frames/blueprints and modded building defs can make vanilla
        // Thing.get_InteractionCell -> ThingUtility.InteractionCellWhenAt throw
        // (NullReferenceException); resolve Invalid so the destination falls
        // back to the building position.
        private static WorkDestinationCell SafeInteractionCell(Thing? thing)
        {
            if (thing == null || !thing.Spawned || thing.Map == null
                || thing.def == null || thing.def.IsBlueprint
                || thing.def.IsFrame || thing.def.building == null)
            {
                return WorkDestinationCell.Invalid;
            }
            try
            {
                IntVec3 interaction = thing.InteractionCell;
                if (!interaction.IsValid || !interaction.InBounds(thing.Map))
                {
                    return WorkDestinationCell.Invalid;
                }
                return WorkDestinationCell.Of(interaction.x, interaction.z);
            }
            catch (NullReferenceException)
            {
                return WorkDestinationCell.Invalid;
            }
            catch (UnityEngine.MissingReferenceException)
            {
                return WorkDestinationCell.Invalid;
            }
        }

        private static WorkDestinationTarget TargetFor(Pawn pawn,
            LocalTargetInfo target)
        {
            Thing? thing = target.Thing;
            if (thing is Building building)
            {
                WorkDestinationCell position = SafePositionCell(building);
                WorkDestinationCell interaction = position.IsValid
                    ? SafeInteractionCell(building)
                    : WorkDestinationCell.Invalid;
                return WorkDestinationTarget.Building(position, interaction);
            }
            if (thing is Pawn other)
            {
                if (ReferenceEquals(other, pawn))
                {
                    return WorkDestinationTarget.Self();
                }
                WorkDestinationCell position = SafePositionCell(other);
                WorkDestinationCell bedCell = WorkDestinationCell.Invalid;
                if (other.Spawned && other.Map != null && other.InBed()
                    && other.CurrentBed() is Building_Bed bed)
                {
                    bedCell = SafePositionCell(bed);
                }
                return WorkDestinationTarget.Unit(position, bedCell);
            }
            if (thing != null)
            {
                return WorkDestinationTarget.Thing(SafePositionCell(thing));
            }
            if (target.Cell.IsValid)
            {
                return WorkDestinationTarget.Cell(target.Cell.x, target.Cell.z);
            }
            return WorkDestinationTarget.None;
        }
    }
}