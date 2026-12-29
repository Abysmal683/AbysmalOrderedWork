using System;
using System.Collections.Generic;
using System.Linq;

namespace AbysmalOrderedWork.Core
{
    /// <summary>Informational weight range of one inventory group.</summary>
    public sealed class InventoryGroupWeight
    {
        public string GroupId { get; set; } = "";
        public float Min { get; set; }
        public float Max { get; set; }
        public float Average { get; set; }
    }

    /// <summary>
    /// Approximate expected gear weight. Weight is informational only and never
    /// blocks equipment: the game's carrying capacity decides at pickup.
    /// </summary>
    public static class EquipmentWeightCalculator
    {
        public static float ExpectedWeight(IEnumerable<string>? apparelDefNames, string? weaponDefName,
            IEnumerable<InventoryGroup>? inventory, Func<string, float> massOf)
        {
            if (massOf == null)
            {
                return 0f;
            }

            float total = 0f;
            foreach (string defName in (apparelDefNames ?? Enumerable.Empty<string>())
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Distinct(StringComparer.Ordinal))
            {
                total += Math.Max(0f, massOf(defName));
            }

            if (!string.IsNullOrWhiteSpace(weaponDefName))
            {
                total += Math.Max(0f, massOf(weaponDefName));
            }

            foreach (InventoryGroupWeight group in GroupWeights(inventory, massOf))
            {
                total += group.Average;
            }

            return total;
        }

        /// <summary>
        /// Per group: Count x lightest / heaviest / mean alternative.
        /// </summary>
        public static List<InventoryGroupWeight> GroupWeights(
            IEnumerable<InventoryGroup>? inventory, Func<string, float> massOf)
        {
            List<InventoryGroupWeight> result = new List<InventoryGroupWeight>();
            if (massOf == null)
            {
                return result;
            }

            foreach (InventoryGroup group in (inventory ?? Enumerable.Empty<InventoryGroup>())
                .Where(value => value != null))
            {
                List<float> masses = (group.Alternatives ?? new List<InventoryAlternative>())
                    .Where(alternative => alternative != null
                        && !string.IsNullOrWhiteSpace(alternative.DefName))
                    .Select(alternative => Math.Max(0f, massOf(alternative.DefName)))
                    .ToList();
                if (masses.Count == 0)
                {
                    continue;
                }
                int count = Math.Max(0, group.Count);
                result.Add(new InventoryGroupWeight
                {
                    GroupId = group.Id ?? "",
                    Min = masses.Min() * count,
                    Max = masses.Max() * count,
                    Average = (masses.Sum() / masses.Count) * count
                });
            }

            return result;
        }
    }
}
