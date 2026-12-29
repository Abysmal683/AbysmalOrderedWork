using System;
using System.Collections.Generic;
using System.Linq;

namespace AbysmalOrderedWork.Core
{
    /// <summary>One candidate inside a group's local OR list.</summary>
    public sealed class InventoryAlternative
    {
        public string DefName { get; set; } = "";
        public int Priority { get; set; }
    }

    /// <summary>
    /// One required-inventory group: Count items satisfied by any combination of
    /// its priority-ordered alternatives. An EquipInHand group additionally fills
    /// the pawn's hand slot (at most one such group per set).
    /// </summary>
    public sealed class InventoryGroup
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public int Count { get; set; }
        public bool EquipInHand { get; set; }
        public List<InventoryAlternative> Alternatives { get; set; } = new List<InventoryAlternative>();

        public string PrimaryDefName => (Alternatives ?? new List<InventoryAlternative>())
            .Where(alternative => alternative != null
                && !string.IsNullOrWhiteSpace(alternative.DefName))
            .OrderBy(alternative => alternative.Priority)
            .Select(alternative => alternative.DefName)
            .FirstOrDefault() ?? "";

        public void Normalize()
        {
            Id = string.IsNullOrWhiteSpace(Id) ? Guid.NewGuid().ToString("N") : Id.Trim();
            if (Count < 0)
            {
                Count = 0;
            }

            Alternatives = (Alternatives ?? new List<InventoryAlternative>())
                .Where(alternative => alternative != null
                    && !string.IsNullOrWhiteSpace(alternative.DefName))
                .GroupBy(alternative => alternative.DefName.Trim(), StringComparer.Ordinal)
                .Select(group => group.OrderBy(alternative => alternative.Priority).First())
                .OrderBy(alternative => alternative.Priority)
                .ToList();
            for (int index = 0; index < Alternatives.Count; index++)
            {
                Alternatives[index].DefName = Alternatives[index].DefName.Trim();
                Alternatives[index].Priority = index;
            }
        }

        public InventoryGroup Clone()
        {
            return new InventoryGroup
            {
                Id = Id,
                Count = Count,
                EquipInHand = EquipInHand,
                Alternatives = (Alternatives ?? new List<InventoryAlternative>())
                    .Where(alternative => alternative != null)
                    .Select(alternative => new InventoryAlternative
                    {
                        DefName = alternative.DefName,
                        Priority = alternative.Priority
                    })
                    .ToList()
            };
        }
    }

    /// <summary>
    /// Pure rules for per-pawn, per-group alternative list overrides. A tag/set
    /// group keeps its own list as the baseline; removed defs are excluded from
    /// resolution and added defs are appended after the original priority order.
    /// </summary>
    public static class InventoryGroupOverrideRules
    {
        public static List<string> NormalizeOrder(IEnumerable<string>? order)
        {
            List<string> result = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string raw in order ?? Enumerable.Empty<string>())
            {
                if (string.IsNullOrWhiteSpace(raw))
                {
                    continue;
                }
                string defName = raw.Trim();
                if (seen.Add(defName))
                {
                    result.Add(defName);
                }
            }
            return result;
        }

        public static List<InventoryAlternative> EffectiveAlternatives(
            IEnumerable<InventoryAlternative>? alternatives,
            IEnumerable<string>? added,
            IEnumerable<string>? removed,
            IEnumerable<string>? order = null)
        {
            HashSet<string> removedSet = new HashSet<string>(
                (removed ?? Enumerable.Empty<string>())
                    .Where(value => !string.IsNullOrWhiteSpace(value))
                    .Select(value => value.Trim()),
                StringComparer.Ordinal);
            List<InventoryAlternative> result = new List<InventoryAlternative>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            int priority = 0;
            foreach (InventoryAlternative alternative in
                (alternatives ?? Enumerable.Empty<InventoryAlternative>())
                    .Where(value => value != null
                        && !string.IsNullOrWhiteSpace(value.DefName))
                    .OrderBy(value => value.Priority))
            {
                string defName = alternative.DefName.Trim();
                if (removedSet.Contains(defName) || !seen.Add(defName))
                {
                    continue;
                }
                result.Add(new InventoryAlternative
                {
                    DefName = defName,
                    Priority = priority++
                });
            }
            foreach (string raw in added ?? Enumerable.Empty<string>())
            {
                if (string.IsNullOrWhiteSpace(raw))
                {
                    continue;
                }
                string defName = raw.Trim();
                if (removedSet.Contains(defName) || !seen.Add(defName))
                {
                    continue;
                }
                result.Add(new InventoryAlternative
                {
                    DefName = defName,
                    Priority = priority++
                });
            }

            List<string> normalizedOrder = NormalizeOrder(order);
            if (normalizedOrder.Count > 0)
            {
                Dictionary<string, int> ranks =
                    new Dictionary<string, int>(StringComparer.Ordinal);
                for (int index = 0; index < normalizedOrder.Count; index++)
                {
                    ranks[normalizedOrder[index]] = index;
                }
                result = result
                    .OrderBy(item => ranks.TryGetValue(item.DefName, out int rank)
                        ? rank
                        : int.MaxValue)
                    .ThenBy(item => item.Priority)
                    .ToList();
                for (int index = 0; index < result.Count; index++)
                {
                    result[index].Priority = index;
                }
            }
            return result;
        }

        /// <summary>True when the effective def sequence differs from the baseline order.</summary>
        public static bool ListDiffers(
            IEnumerable<InventoryAlternative>? alternatives,
            IEnumerable<string>? added,
            IEnumerable<string>? removed,
            IEnumerable<string>? order = null)
        {
            List<string> baseline = NormalizeOrder(
                (alternatives ?? Enumerable.Empty<InventoryAlternative>())
                    .Where(value => value != null
                        && !string.IsNullOrWhiteSpace(value.DefName))
                    .OrderBy(value => value.Priority)
                    .Select(value => value.DefName));
            List<string> effective = EffectiveAlternatives(alternatives, added, removed, order)
                .Select(value => value.DefName)
                .ToList();
            return !baseline.SequenceEqual(effective, StringComparer.Ordinal);
        }
    }

    /// <summary>Pure rules for inventory groups shared by editor, planner and tests.</summary>
    public static class EquipmentInventoryRules
    {
        /// <summary>
        /// Def eligibility hook. Core stays dependency free; the game assembly
        /// registers the RimWorld predicate at load time.
        /// </summary>
        public static Func<string, bool> IsHandEquippable { get; set; } = _ => true;

        /// <summary>
        /// Def presence hook. Unknown def names (missing mod) stay tolerated
        /// instead of being treated as definitively non-equippable.
        /// </summary>
        public static Func<string, bool> IsDefResolved { get; set; } = _ => true;

        public static bool IsHandHomogeneous(InventoryGroup? group)
        {
            return group != null
                && group.Alternatives != null
                && group.Alternatives.Count > 0
                && group.Alternatives.All(alternative => alternative != null
                    && IsHandEligibleOrUnresolved(alternative.DefName));
        }

        private static bool IsHandEligibleOrUnresolved(string? defName)
        {
            if (string.IsNullOrWhiteSpace(defName))
            {
                return false;
            }
            string trimmed = defName.Trim();
            return IsHandEquippable(trimmed) || !IsDefResolved(trimmed);
        }

        public static bool CanEquipInHand(EquipmentSet? set, InventoryGroup? group)
        {
            if (set == null || group == null || !IsHandHomogeneous(group))
            {
                return false;
            }

            return !(set.Inventory ?? new List<InventoryGroup>()).Any(other =>
                other != null
                && !ReferenceEquals(other, group)
                && !string.Equals(other.Id, group.Id, StringComparison.Ordinal)
                && other.EquipInHand);
        }

        public static bool HasDef(EquipmentSet? set, string? defName,
            InventoryGroup? except = null)
        {
            if (set?.Inventory == null || string.IsNullOrWhiteSpace(defName))
            {
                return false;
            }

            string trimmed = defName.Trim();
            return set.Inventory.Any(group => group != null
                && !ReferenceEquals(group, except)
                && (group.Alternatives ?? new List<InventoryAlternative>()).Any(alternative =>
                    alternative != null
                    && string.Equals(alternative.DefName, trimmed, StringComparison.Ordinal)));
        }

        public static int Demand(int count, int delta)
        {
            return Math.Max(0, count + delta);
        }

        public static int Available(IEnumerable<InventoryAlternativeState>? alternatives)
        {
            return (alternatives ?? Enumerable.Empty<InventoryAlternativeState>())
                .Where(alternative => alternative != null && alternative.Active)
                .Sum(alternative => Math.Max(0, alternative.Carried)
                    + Math.Max(0, alternative.Equipped));
        }

        public static int Missing(int demand, int available)
        {
            return Math.Max(0, demand - available);
        }

        /// <summary>First-to-pick: the first alternative by local priority that is available.</summary>
        public static InventoryAlternative? PickAlternative(InventoryGroup? group,
            Func<string, bool> isAvailable)
        {
            if (group == null || isAvailable == null)
            {
                return null;
            }

            return (group.Alternatives ?? new List<InventoryAlternative>())
                .Where(alternative => alternative != null
                    && !string.IsNullOrWhiteSpace(alternative.DefName))
                .OrderBy(alternative => alternative.Priority)
                .FirstOrDefault(alternative => isAvailable(alternative.DefName));
        }

        /// <summary>
        /// Upgrade when complete: a carried worse alternative may be replaced by a
        /// better available alternative from the same group.
        /// </summary>
        public static string? PickUpgradeDef(InventoryPlanEntry? entry,
            IEnumerable<string>? carriedDefs, Func<string, bool> isAvailable)
        {
            if (entry == null || isAvailable == null)
            {
                return null;
            }

            List<InventoryAlternativeState> active = entry.Alternatives
                .Where(alternative => alternative != null && alternative.Active
                    && !string.IsNullOrWhiteSpace(alternative.DefName))
                .OrderBy(alternative => alternative.Priority)
                .ToList();
            if (active.Count < 2)
            {
                return null;
            }

            HashSet<string> carried = new HashSet<string>(
                carriedDefs ?? Enumerable.Empty<string>(), StringComparer.Ordinal);
            InventoryAlternativeState? worst = active.LastOrDefault(alternative =>
                carried.Contains(alternative.DefName));
            if (worst == null)
            {
                return null;
            }

            return active
                .Where(alternative => alternative.Priority < worst.Priority
                    && !carried.Contains(alternative.DefName)
                    && isAvailable(alternative.DefName))
                .OrderBy(alternative => alternative.Priority)
                .Select(alternative => alternative.DefName)
                .FirstOrDefault();
        }
    }
}
