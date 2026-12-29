using System;
using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Data;
using RimWorld;
using UnityEngine;
using Verse;

namespace AbysmalOrderedWork.Services
{
    /// <summary>
    /// RimWorld adapter for zone policy: map area APIs, saved PawnZoneBinding updates
    /// and live pawn restrictions. No per-tick or per-frame work; called from UI actions
    /// and draw-time read helpers only.
    /// </summary>
    public enum ZoneCreateFailure
    {
        None,
        NoMap,
        InvalidLabel,
        DuplicateLabel,
        MaxZones
    }

    public enum ZoneRenameFailure
    {
        None,
        NotFound,
        InvalidLabel,
        DuplicateLabel
    }

    public static partial class ZoneAssignmentService
    {
        private const string AreaDefaultLabelKey = "AreaDefaultLabel";
        public static bool IsAssignableArea(Area? area)
        {
            return area is Area_Allowed || area is Area_Home;
        }

        public static ZoneAreaKind KindOf(Area? area)
        {
            if (area is Area_Home)
            {
                return ZoneAreaKind.Home;
            }
            return area is Area_Allowed ? ZoneAreaKind.Allowed : ZoneAreaKind.Technical;
        }

        public static List<Area> AssignableAreas(Map? map)
        {
            List<Area> result = new List<Area>();
            foreach (Area area in CollectMapAreas(map))
            {
                if (area != null && IsAssignableArea(area))
                {
                    result.Add(area);
                }
            }
            result.Sort((a, b) => string.Compare(a.Label ?? "", b.Label ?? "",
                StringComparison.OrdinalIgnoreCase));
            return result;
        }

        /// <summary>
        /// Describes every area of a map for the zone manager list: allowed areas,
        /// Home and the default map zones, with label, color and current cell count.
        /// </summary>
        public static List<ZoneAreaInfo> DescribeMapAreas(Map? map)
        {
            List<ZoneAreaInfo> result = new List<ZoneAreaInfo>();
            foreach (Area area in CollectMapAreas(map))
            {
                ZoneAreaInfo? info = DescribeArea(area);
                if (info != null)
                {
                    result.Add(info);
                }
            }
            return result;
        }

        /// <summary>Describes one map area with its label, color and cell count.</summary>
        public static ZoneAreaInfo? DescribeArea(Area? area)
        {
            if (area == null)
            {
                return null;
            }
            return new ZoneAreaInfo
            {
                AreaId = area.ID,
                AreaUniqueId = area.GetUniqueLoadID() ?? "",
                Label = area.Label ?? area.InspectLabel ?? "",
                ColorHex = ToColorHex(area.Color),
                CellCount = area.TrueCount,
                AreaIsAllowed = area is Area_Allowed,
                Kind = KindOf(area)
            };
        }

        public static List<Area> CollectMapAreas(Map? map)
        {
            List<Area> result = new List<Area>();
            AreaManager? manager = map?.areaManager;
            if (manager == null)
            {
                return result;
            }
            HashSet<Area> seen = new HashSet<Area>();
            if (manager.AllAreas != null)
            {
                foreach (Area area in manager.AllAreas)
                {
                    if (IsAssignableArea(area))
                    {
                        AddArea(result, seen, area);
                    }
                }
            }
            if (manager.Home is Area_Home)
            {
                AddArea(result, seen, manager.Home);
            }
            return result;
        }


        private static void AddArea(List<Area> areas, HashSet<Area> seen, Area? area)
        {
            if (area != null && seen.Add(area))
            {
                areas.Add(area);
            }
        }

        internal static bool IsUsablePawn(Pawn? pawn)
        {
            return pawn != null && !pawn.Dead && pawn.playerSettings != null;
        }

        private static bool MatchesAreaIdentity(Area? area, int areaId,
            string? areaUniqueId)
        {
            if (area == null)
            {
                return false;
            }
            if (areaId != 0 && area.ID == areaId)
            {
                return true;
            }
            return !string.IsNullOrEmpty(areaUniqueId)
                && string.Equals(area.GetUniqueLoadID(), areaUniqueId,
                    StringComparison.Ordinal);
        }

        private static PawnZoneBinding ToPawnBinding(ZoneBinding binding)
        {
            return new PawnZoneBinding
            {
                mapUniqueId = binding.MapUniqueId,
                areaId = binding.AreaId,
                areaUniqueId = binding.AreaUniqueId ?? "",
                areaLabel = binding.AreaLabel ?? "",
                unrestricted = binding.Unrestricted,
                zoneKey = binding.ZoneKey ?? ""
            };
        }

        private static bool SameArea(Area? left, Area? right)
        {
            if (ReferenceEquals(left, right))
            {
                return true;
            }
            if (left == null || right == null)
            {
                return false;
            }
            if (left.ID != 0 && left.ID == right.ID)
            {
                return true;
            }
            return string.Equals(left.GetUniqueLoadID(), right.GetUniqueLoadID(),
                StringComparison.Ordinal);
        }

        private static string EntryKey(PawnWorkOrder entry)
        {
            return entry.pawn != null ? entry.pawn.GetUniqueLoadID() : (entry.pawnId ?? "");
        }

        private static void AddPawn(List<Pawn> pawns, Dictionary<string, Pawn> pawnById, Pawn? pawn)
        {
            if (!IsUsablePawn(pawn))
            {
                return;
            }
            string id = pawn!.GetUniqueLoadID();
            if (string.IsNullOrEmpty(id) || pawnById.ContainsKey(id))
            {
                return;
            }
            pawnById[id] = pawn;
            pawns.Add(pawn);
        }

        private static void FillLive(ZonePawnUsage usage, Pawn pawn)
        {
            Area? live = pawn.playerSettings != null
                ? pawn.playerSettings.AreaRestrictionInPawnCurrentMap
                : null;
            if (live == null)
            {
                usage.LiveHasArea = false;
                usage.LiveAreaId = 0;
                usage.LiveAreaUniqueId = "";
                return;
            }
            usage.LiveHasArea = true;
            usage.LiveAreaId = live.ID;
            usage.LiveAreaUniqueId = live.GetUniqueLoadID();
        }

        private static ZoneTarget ToTarget(Area? area)
        {
            if (area == null)
            {
                return ZoneTarget.UnrestrictedTarget;
            }
            string name = (area.Label ?? "").Trim();
            return ZoneTarget.ForArea(area.ID, area.GetUniqueLoadID(), name, name);
        }

        private static ZoneBinding ToCore(PawnZoneBinding binding)
        {
            return new ZoneBinding
            {
                MapUniqueId = binding.mapUniqueId,
                AreaId = binding.areaId,
                AreaUniqueId = binding.areaUniqueId ?? "",
                AreaLabel = binding.areaLabel ?? "",
                Unrestricted = binding.unrestricted,
                ZoneKey = binding.zoneKey ?? ""
            };
        }

        private static List<ZoneBinding> ToCoreBindings(List<PawnZoneBinding>? zones)
        {
            List<ZoneBinding> result = new List<ZoneBinding>();
            if (zones == null)
            {
                return result;
            }
            foreach (PawnZoneBinding binding in zones)
            {
                if (binding != null)
                {
                    result.Add(ToCore(binding));
                }
            }
            return result;
        }

        private static void ApplyBindings(PawnWorkOrder entry, List<ZoneBinding> bindings, PolicySource source)
        {
            if (entry.zones == null)
            {
                entry.zones = new List<PawnZoneBinding>();
            }
            List<PawnZoneBinding> existing = entry.zones.Where(b => b != null).ToList();
            List<PawnZoneBinding> result = new List<PawnZoneBinding>(bindings.Count);
            foreach (ZoneBinding binding in bindings)
            {
                PawnZoneBinding? prior = existing.FirstOrDefault(b => b.mapUniqueId == binding.MapUniqueId);
                if (prior != null && SameBindingTarget(prior, binding))
                {
                    prior.areaLabel = binding.AreaLabel ?? "";
                    prior.zoneKey = binding.ZoneKey ?? "";
                    result.Add(prior);
                    continue;
                }
                result.Add(new PawnZoneBinding
                {
                    mapUniqueId = binding.MapUniqueId,
                    areaId = binding.AreaId,
                    areaUniqueId = binding.AreaUniqueId ?? "",
                    areaLabel = binding.AreaLabel ?? "",
                    unrestricted = binding.Unrestricted,
                    source = source,
                    zoneKey = binding.ZoneKey ?? ""
                });
            }
            entry.zones.Clear();
            entry.zones.AddRange(result);
        }

        private static bool SameBindingTarget(PawnZoneBinding prior, ZoneBinding binding)
        {
            if (prior.unrestricted != binding.Unrestricted)
            {
                return false;
            }
            if (binding.Unrestricted)
            {
                return true;
            }
            if (prior.areaId != binding.AreaId)
            {
                return false;
            }
            if (!string.Equals(prior.zoneKey ?? "", binding.ZoneKey ?? "",
                StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
            return string.Equals(prior.areaUniqueId ?? "", binding.AreaUniqueId ?? "",
                StringComparison.Ordinal);
        }
    }
}
