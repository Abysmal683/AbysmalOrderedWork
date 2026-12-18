using System;
using System.Collections.Generic;

namespace OrderedWork.Core
{
    /// <summary>
    /// Pure target of a per-map zone assignment: either Unrestricted or one map area.
    /// Areas match by numeric id or by unique load id so a reloaded/rebuilt area still
    /// resolves through its stable identifier.
    /// </summary>
    public readonly struct ZoneTarget
    {
        private readonly int _areaId;
        private readonly string _areaUniqueId;
        private readonly string _areaLabel;
        private readonly bool _unrestricted;

        public int AreaId => _areaId;
        public string AreaUniqueId => _areaUniqueId;
        public string AreaLabel => _areaLabel;
        public bool Unrestricted => _unrestricted;

        private ZoneTarget(bool unrestricted, int areaId, string areaUniqueId, string areaLabel)
        {
            _unrestricted = unrestricted;
            _areaId = areaId;
            _areaUniqueId = areaUniqueId ?? "";
            _areaLabel = areaLabel ?? "";
        }

        public static ZoneTarget UnrestrictedTarget => new ZoneTarget(true, 0, "", "");

        public static ZoneTarget ForArea(int areaId, string? areaUniqueId, string? areaLabel)
        {
            return new ZoneTarget(false, areaId, areaUniqueId ?? "", areaLabel ?? "");
        }

        public bool MatchesArea(int areaId, string? areaUniqueId)
        {
            if (Unrestricted)
            {
                return false;
            }
            if (AreaId != 0 && AreaId == areaId)
            {
                return true;
            }
            return !string.IsNullOrEmpty(AreaUniqueId)
                && string.Equals(AreaUniqueId, areaUniqueId ?? "", StringComparison.Ordinal);
        }
    }

    /// <summary>Core zone binding data (no RimWorld types).</summary>
    public sealed class ZoneBinding
    {
        public int MapUniqueId { get; init; }
        public int AreaId { get; init; }
        public string AreaUniqueId { get; init; } = "";
        public string AreaLabel { get; init; } = "";
        public bool Unrestricted { get; init; }

        public ZoneTarget Target => Unrestricted
            ? ZoneTarget.UnrestrictedTarget
            : ZoneTarget.ForArea(AreaId, AreaUniqueId, AreaLabel);

        public bool MatchesArea(ZoneTarget target)
        {
            if (Unrestricted || target.Unrestricted)
            {
                return false;
            }
            if (target.MatchesArea(AreaId, AreaUniqueId))
            {
                return true;
            }
            // Legacy/label-only bindings fall back to the saved label as in S4.
            return AreaId == 0 && string.IsNullOrEmpty(AreaUniqueId)
                && !string.IsNullOrEmpty(AreaLabel) && !string.IsNullOrEmpty(target.AreaLabel)
                && string.Equals(AreaLabel, target.AreaLabel, StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <summary>All saved zone bindings of one pawn, used by the bulk assignment rule.</summary>
    public sealed class ZonePawnBindings
    {
        public string PawnId { get; init; } = "";
        public List<ZoneBinding> Bindings { get; init; } = new List<ZoneBinding>();
    }

    /// <summary>
    /// Saved bindings plus the live map restriction of one pawn, used for used-by
    /// counts and safe-delete affected pawn collection.
    /// </summary>
    public sealed class ZonePawnUsage
    {
        public string PawnId { get; init; } = "";
        public List<ZoneBinding> Bindings { get; init; } = new List<ZoneBinding>();
        public bool LiveHasArea { get; set; }
        public int LiveAreaId { get; set; }
        public string LiveAreaUniqueId { get; set; } = "";
    }

    /// <summary>
    /// Pure zone policy rules: one binding per map, target resolution, bulk assignment,
    /// used-by counts and safe-delete reassignment/cleanup. No RimWorld or Unity types.
    /// </summary>
    public static class ZonePolicyRules
    {
        public static ZoneBinding? FindBinding(IReadOnlyList<ZoneBinding>? bindings, int mapUniqueId)
        {
            if (bindings == null)
            {
                return null;
            }
            for (int i = 0; i < bindings.Count; i++)
            {
                ZoneBinding? binding = bindings[i];
                if (binding != null && binding.MapUniqueId == mapUniqueId)
                {
                    return binding;
                }
            }
            return null;
        }

        /// <summary>
        /// Target currently in force for a pawn on one map: the saved binding wins;
        /// without a binding the live map restriction is used; otherwise Unrestricted.
        /// </summary>
        public static ZoneTarget EffectiveTarget(IReadOnlyList<ZoneBinding>? bindings, int mapUniqueId,
            bool liveHasArea, int liveAreaId, string? liveAreaUniqueId)
        {
            ZoneBinding? binding = FindBinding(bindings, mapUniqueId);
            if (binding != null)
            {
                return binding.Target;
            }
            if (liveHasArea)
            {
                return ZoneTarget.ForArea(liveAreaId, liveAreaUniqueId ?? "", "");
            }
            return ZoneTarget.UnrestrictedTarget;
        }

        /// <summary>
        /// Replaces every binding for the map with one binding for the target, keeping
        /// unrelated maps intact and never mutating the input list.
        /// </summary>
        public static List<ZoneBinding> UpsertBinding(IEnumerable<ZoneBinding>? bindings, int mapUniqueId,
            ZoneTarget target)
        {
            List<ZoneBinding> result = new List<ZoneBinding>();
            if (bindings != null)
            {
                foreach (ZoneBinding? binding in bindings)
                {
                    if (binding == null)
                    {
                        continue;
                    }
                    if (mapUniqueId != 0 && binding.MapUniqueId == mapUniqueId)
                    {
                        continue;
                    }
                    result.Add(Copy(binding));
                }
            }
            if (mapUniqueId != 0)
            {
                result.Add(Create(mapUniqueId, target));
            }
            return result;
        }

        /// <summary>
        /// One-shot bulk rule: every pawn (deduplicated by non-empty pawn id) receives
        /// the target on the map while keeping its bindings for other maps.
        /// </summary>
        public static List<ZonePawnBindings> AssignBulk(IEnumerable<ZonePawnBindings>? pawns,
            int mapUniqueId, ZoneTarget target)
        {
            List<ZonePawnBindings> result = new List<ZonePawnBindings>();
            if (pawns == null)
            {
                return result;
            }
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (ZonePawnBindings? pawn in pawns)
            {
                if (pawn == null)
                {
                    continue;
                }
                if (!string.IsNullOrEmpty(pawn.PawnId) && !seen.Add(pawn.PawnId))
                {
                    continue;
                }
                result.Add(new ZonePawnBindings
                {
                    PawnId = pawn.PawnId ?? "",
                    Bindings = UpsertBinding(pawn.Bindings, mapUniqueId, target)
                });
            }
            return result;
        }

        /// <summary>
        /// Counts distinct pawns using the target on the map. A pawn counts when its
        /// saved binding matches or when its live map restriction uses that area.
        /// </summary>
        public static int UsedByCount(IEnumerable<ZonePawnUsage>? usages, int mapUniqueId, ZoneTarget target)
        {
            if (usages == null)
            {
                return 0;
            }
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            int count = 0;
            foreach (ZonePawnUsage? usage in usages)
            {
                if (usage == null || !UsageMatchesTarget(usage, mapUniqueId, target))
                {
                    continue;
                }
                string id = usage.PawnId ?? "";
                if (id.Length == 0 || seen.Add(id))
                {
                    count++;
                }
            }
            return count;
        }

        /// <summary>
        /// Distinct pawn ids affected by deleting an area: saved bindings for that map
        /// plus live pawns whose current map restriction is the area, in input order.
        /// </summary>
        public static List<string> AffectedPawnIds(IEnumerable<ZonePawnUsage>? usages, int mapUniqueId,
            ZoneTarget deletedArea)
        {
            List<string> result = new List<string>();
            if (usages == null || deletedArea.Unrestricted)
            {
                return result;
            }
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (ZonePawnUsage? usage in usages)
            {
                if (usage == null || !UsageUsesArea(usage, mapUniqueId, deletedArea))
                {
                    continue;
                }
                string id = usage.PawnId ?? "";
                if (seen.Add(id))
                {
                    result.Add(id);
                }
            }
            return result;
        }

        /// <summary>
        /// Safe-delete cleanup: every binding for the map that points at the deleted
        /// area becomes one binding for the replacement target. Other bindings and maps
        /// are preserved; the input is never mutated.
        /// </summary>
        public static List<ZoneBinding> ReassignForDelete(IEnumerable<ZoneBinding>? bindings,
            int mapUniqueId, ZoneTarget deletedArea, ZoneTarget replacement)
        {
            List<ZoneBinding> result = new List<ZoneBinding>();
            if (bindings == null)
            {
                return result;
            }
            bool replaced = false;
            foreach (ZoneBinding? binding in bindings)
            {
                if (binding == null)
                {
                    continue;
                }
                if (!deletedArea.Unrestricted
                    && binding.MapUniqueId == mapUniqueId
                    && binding.MatchesArea(deletedArea))
                {
                    if (!replaced)
                    {
                        result.Add(Create(mapUniqueId, replacement));
                        replaced = true;
                    }
                    continue;
                }
                result.Add(Copy(binding));
            }
            return result;
        }

        private static bool UsageMatchesTarget(ZonePawnUsage usage, int mapUniqueId, ZoneTarget target)
        {
            if (target.Unrestricted)
            {
                ZoneBinding? binding = FindBinding(usage.Bindings, mapUniqueId);
                if (binding != null)
                {
                    return binding.Unrestricted;
                }
                return !usage.LiveHasArea;
            }
            return UsageUsesArea(usage, mapUniqueId, target);
        }

        private static bool UsageUsesArea(ZonePawnUsage usage, int mapUniqueId, ZoneTarget area)
        {
            if (area.Unrestricted)
            {
                return false;
            }
            ZoneBinding? binding = FindBinding(usage.Bindings, mapUniqueId);
            if (binding != null && binding.MatchesArea(area))
            {
                return true;
            }
            return usage.LiveHasArea && area.MatchesArea(usage.LiveAreaId, usage.LiveAreaUniqueId);
        }

        private static ZoneBinding Copy(ZoneBinding binding)
        {
            return new ZoneBinding
            {
                MapUniqueId = binding.MapUniqueId,
                AreaId = binding.AreaId,
                AreaUniqueId = binding.AreaUniqueId ?? "",
                AreaLabel = binding.AreaLabel ?? "",
                Unrestricted = binding.Unrestricted
            };
        }

        private static ZoneBinding Create(int mapUniqueId, ZoneTarget target)
        {
            if (target.Unrestricted)
            {
                return new ZoneBinding
                {
                    MapUniqueId = mapUniqueId,
                    AreaId = 0,
                    AreaUniqueId = "",
                    AreaLabel = "",
                    Unrestricted = true
                };
            }
            return new ZoneBinding
            {
                MapUniqueId = mapUniqueId,
                AreaId = target.AreaId,
                AreaUniqueId = target.AreaUniqueId ?? "",
                AreaLabel = target.AreaLabel ?? "",
                Unrestricted = false
            };
        }
    }
}
