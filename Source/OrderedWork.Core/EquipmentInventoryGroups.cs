using System;
using System.Collections.Generic;
using System.Linq;

namespace OrderedWork.Core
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

    /// <summary>Pure rules for inventory groups shared by editor, planner and tests.</summary>
    public static class EquipmentInventoryRules
    {
        /// <summary>
        /// Def eligibility hook. Core stays dependency free; the game assembly
        /// registers the RimWorld predicate at load time.
        /// </summary>
        public static Func<string, bool> IsHandEquippable { get; set; } = _ => true;

        public static bool IsHandHomogeneous(InventoryGroup? group)
        {
            return group != null
                && group.Alternatives != null
                && group.Alternatives.Count > 0
                && group.Alternatives.All(alternative => alternative != null
                    && !string.IsNullOrWhiteSpace(alternative.DefName)
                    && IsHandEquippable(alternative.DefName.Trim()));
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
