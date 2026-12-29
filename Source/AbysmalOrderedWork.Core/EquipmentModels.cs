using System;
using System.Collections.Generic;
using System.Linq;

namespace AbysmalOrderedWork.Core
{
    /// <summary>
    /// Stable identity of one apparel cell: body, body-part group and layer.
    /// UI order, tab names and row grouping must never change this value.
    /// </summary>
    public readonly record struct ApparelSlotKey(
        string BodyDefName,
        string BodyPartGroupDefName,
        string ApparelLayerDefName)
    {
        public bool IsValid =>
            !string.IsNullOrWhiteSpace(BodyDefName) &&
            !string.IsNullOrWhiteSpace(BodyPartGroupDefName) &&
            !string.IsNullOrWhiteSpace(ApparelLayerDefName);
    }

    /// <summary>
    /// All cells a single apparel def can occupy.
    /// </summary>
    public sealed class ApparelFootprint
    {
        public string DefName { get; set; } = "";
        public List<ApparelSlotKey> Cells { get; set; } = new List<ApparelSlotKey>();
        public List<ApparelSlotKey> BlockedCells { get; set; } = new List<ApparelSlotKey>();

        public IEnumerable<ApparelSlotKey> AllCells => Cells.Concat(BlockedCells);

        public void Normalize()
        {
            DefName = (DefName ?? "").Trim();
            Cells = (Cells ?? new List<ApparelSlotKey>())
                .Where(cell => cell.IsValid)
                .Distinct()
                .ToList();
            BlockedCells = (BlockedCells ?? new List<ApparelSlotKey>())
                .Where(cell => cell.IsValid)
                .Where(cell => !Cells.Contains(cell))
                .Distinct()
                .ToList();
        }
    }

    /// <summary>
    /// One candidate inside a cell's local priority list.
    /// </summary>
    public sealed class CellAlternative
    {
        public string DefName { get; set; } = "";
        public int Priority { get; set; }
    }

    /// <summary>
    /// Alternatives for one exact cell. Local priorities are independent per cell.
    /// </summary>
    public sealed class CellRule
    {
        public ApparelSlotKey Cell { get; set; }
        public List<CellAlternative> Alternatives { get; set; } = new List<CellAlternative>();

        public void Normalize()
        {
            Alternatives = (Alternatives ?? new List<CellAlternative>())
                .Where(alternative => alternative != null && !string.IsNullOrWhiteSpace(alternative.DefName))
                .GroupBy(alternative => alternative.DefName.Trim(), StringComparer.Ordinal)
                .Select(group => group.OrderBy(alternative => alternative.Priority).First())
                .OrderBy(alternative => alternative.Priority)
                .ToList();

            foreach (CellAlternative alternative in Alternatives)
            {
                alternative.DefName = alternative.DefName.Trim();
            }
        }
    }

    public enum EquipmentSetRole
    {
        Mandatory = 0,
        Emergency = 1,
        WorkType = 2,
        Principal = 3
    }

    /// <summary>
    /// Resolved state of one alternative inside a resolved inventory group.
    /// Deactivated alternatives were claimed by an earlier group; they are kept
    /// for display but do not contribute demand or availability.
    /// </summary>
    public sealed class InventoryAlternativeState
    {
        public string DefName { get; set; } = "";
        public int Priority { get; set; }
        public bool Active { get; set; } = true;
        public int Carried { get; set; }
        public int Equipped { get; set; }

        public int Available => Math.Max(0, Carried) + Math.Max(0, Equipped);
    }

    /// <summary>
    /// One resolved required-inventory row. UI and execution consume this shape
    /// instead of recomputing set/override arithmetic independently.
    /// </summary>
    public sealed class InventoryPlanEntry
    {
        public string GroupId { get; set; } = "";
        public string DefName { get; set; } = "";
        public int Count { get; set; }
        public int FromSets { get; set; }
        public int Delta { get; set; }
        public int Target { get; set; }
        public int Carried { get; set; }
        public int Equipped { get; set; }
        public bool EquipInHand { get; set; }
        public bool Deactivated { get; set; }
        public bool Forbidden { get; set; }
        public List<InventoryAlternativeState> Alternatives { get; set; } = new List<InventoryAlternativeState>();
        public List<string> SourceSetIds { get; set; } = new List<string>();

        public int Tags => FromSets;
        public int Override => Delta;
        public bool HasDemand => FromSets > 0 || Delta > 0 || Forbidden;
        public int Available => Carried + Equipped;
        public int Missing => Math.Max(0, Target - Available);
        public IEnumerable<InventoryAlternativeState> ActiveAlternatives =>
            (Alternatives ?? new List<InventoryAlternativeState>())
                .Where(alternative => alternative != null && alternative.Active);
        public IEnumerable<InventoryAlternativeState> OrderedAlternatives =>
            (Alternatives ?? new List<InventoryAlternativeState>())
                .Where(alternative => alternative != null)
                .OrderBy(alternative => alternative.Priority);
        public string? BestAvailableDefName => ActiveAlternatives
            .Where(alternative => alternative.Available > 0)
            .OrderBy(alternative => alternative.Priority)
            .Select(alternative => alternative.DefName)
            .FirstOrDefault();
    }

    /// <summary>
    /// One saved set. Mandatory/Emergency/Principal may be combined;
    /// WorkType sets are keyed by WorkTypeDefName.
    /// </summary>
    public sealed class EquipmentSet
    {
        public const int CurrentSchemaVersion = 3;
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string Name { get; set; } = "new set";
        public string ModifiedUtc { get; set; } = "";
        public int SchemaVersion { get; set; } = CurrentSchemaVersion;
        public EquipmentSetRole Role { get; set; }
        public int Order { get; set; }
        public string? WorkTypeDefName { get; set; }
        public List<CellRule> Cells { get; set; } = new List<CellRule>();
        public List<InventoryGroup> Inventory { get; set; } = new List<InventoryGroup>();
        public List<EquipmentEntry> ExecutionOrder { get; set; } = new List<EquipmentEntry>();

        public InventoryGroup? HandGroup => (Inventory ?? new List<InventoryGroup>())
            .FirstOrDefault(group => group != null && group.EquipInHand);

        /// <summary>
        /// Deep copy used by snapshots and per-save migrations so callers never
        /// mutate the stored or imported input.
        /// </summary>
        public EquipmentSet Clone()
        {
            return new EquipmentSet
            {
                Id = Id,
                Name = Name,
                ModifiedUtc = ModifiedUtc,
                SchemaVersion = SchemaVersion,
                Role = Role,
                Order = Order,
                WorkTypeDefName = WorkTypeDefName,
                Cells = (Cells ?? new List<CellRule>())
                    .Where(rule => rule != null)
                    .Select(rule => new CellRule
                    {
                        Cell = rule.Cell,
                        Alternatives = (rule.Alternatives ?? new List<CellAlternative>())
                            .Where(alternative => alternative != null)
                            .Select(alternative => new CellAlternative
                            {
                                DefName = alternative.DefName,
                                Priority = alternative.Priority
                            })
                            .ToList()
                    })
                    .ToList(),
                Inventory = (Inventory ?? new List<InventoryGroup>())
                    .Where(group => group != null)
                    .Select(group => group.Clone())
                    .ToList(),
                ExecutionOrder = (ExecutionOrder ?? new List<EquipmentEntry>())
                    .Where(entry => entry != null)
                    .Select(entry => new EquipmentEntry
                    {
                        Kind = entry.Kind,
                        Cell = entry.Cell,
                        GroupId = entry.GroupId
                    })
                    .ToList()
            };
        }

        public void Normalize()
        {
            if (SchemaVersion <= 0)
            {
                SchemaVersion = CurrentSchemaVersion;
            }
            if (string.IsNullOrWhiteSpace(Id))
            {
                Id = Guid.NewGuid().ToString("N");
            }
            Name = string.IsNullOrWhiteSpace(Name) ? "new set" : Name.Trim();
            WorkTypeDefName = string.IsNullOrWhiteSpace(WorkTypeDefName) ? null : WorkTypeDefName.Trim();

            Cells = (Cells ?? new List<CellRule>())
                .Where(rule => rule != null && rule.Cell.IsValid)
                .GroupBy(rule => rule.Cell)
                .Select(group =>
                {
                    CellRule merged = new CellRule { Cell = group.Key };
                    merged.Alternatives = group
                        .SelectMany(rule => rule.Alternatives ?? new List<CellAlternative>())
                        .Where(alternative => alternative != null)
                        .ToList();
                    merged.Normalize();
                    return merged;
                })
                .ToList();
            foreach (CellRule rule in Cells)
            {
                rule.Normalize();
            }

            NormalizeInventory();
            NormalizeExecutionOrder();
        }

        private void NormalizeInventory()
        {
            List<InventoryGroup> groups = new List<InventoryGroup>();
            HashSet<string> seenIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (InventoryGroup group in (Inventory ?? new List<InventoryGroup>())
                .Where(value => value != null))
            {
                group.Normalize();
                if (group.Alternatives.Count == 0)
                {
                    continue;
                }
                if (!seenIds.Add(group.Id))
                {
                    group.Id = Guid.NewGuid().ToString("N");
                    seenIds.Add(group.Id);
                }
                groups.Add(group);
            }

            // Aggressive duplicate rule: a def belongs to one group only; the first
            // occurrence in group order wins and later duplicates are deleted.
            HashSet<string> claimedDefs = new HashSet<string>(StringComparer.Ordinal);
            List<InventoryGroup> uniqueGroups = new List<InventoryGroup>();
            foreach (InventoryGroup group in groups)
            {
                List<InventoryAlternative> kept = group.Alternatives
                    .OrderBy(alternative => alternative.Priority)
                    .Where(alternative => claimedDefs.Add(alternative.DefName))
                    .ToList();
                if (kept.Count == 0)
                {
                    continue;
                }
                for (int index = 0; index < kept.Count; index++)
                {
                    kept[index].Priority = index;
                }
                group.Alternatives = kept;
                uniqueGroups.Add(group);
            }

            // Hand mark: homogeneous alternatives and at most one hand group.
            bool handClaimed = false;
            foreach (InventoryGroup group in uniqueGroups)
            {
                if (!group.EquipInHand)
                {
                    continue;
                }
                if (handClaimed || !EquipmentInventoryRules.IsHandHomogeneous(group))
                {
                    group.EquipInHand = false;
                    continue;
                }
                handClaimed = true;
            }

            Inventory = uniqueGroups;
        }

        private void NormalizeExecutionOrder()
        {
            ExecutionOrder = (ExecutionOrder ?? new List<EquipmentEntry>())
                .Where(entry => entry != null)
                .Select(entry => { entry.Normalize(); return entry; })
                .Where(entry => entry.Kind == EquipmentEntryKind.ApparelCell
                    || (entry.Kind == EquipmentEntryKind.InventoryGroup
                        && !string.IsNullOrWhiteSpace(entry.GroupId)
                        && Inventory.Any(group => group != null
                            && string.Equals(group.Id, entry.GroupId, StringComparison.Ordinal))))
                .GroupBy(entry => entry.Key, StringComparer.Ordinal)
                .Select(group => group.First())
                .ToList();
            HashSet<string> ordered = new HashSet<string>(
                ExecutionOrder.Select(entry => entry.Key), StringComparer.Ordinal);
            foreach (CellRule rule in Cells)
            {
                if (rule.Alternatives.Count == 0)
                {
                    continue;
                }
                EquipmentEntry entry = new EquipmentEntry
                {
                    Kind = EquipmentEntryKind.ApparelCell,
                    Cell = rule.Cell
                };
                if (ordered.Add(entry.Key))
                {
                    ExecutionOrder.Add(entry);
                }
            }
            foreach (InventoryGroup group in Inventory)
            {
                EquipmentEntry entry = new EquipmentEntry
                {
                    Kind = EquipmentEntryKind.InventoryGroup,
                    GroupId = group.Id
                };
                if (ordered.Add(entry.Key))
                {
                    ExecutionOrder.Add(entry);
                }
            }
        }
    }

    /// <summary>
    /// Absolute per-pawn overrides. They never mutate the saved set.
    /// </summary>
    public sealed class EquipmentOverrides
    {
        public Dictionary<ApparelSlotKey, string> ForcedApparel { get; set; } =
            new Dictionary<ApparelSlotKey, string>();
        public string? PrimaryEquipmentDefName { get; set; }
        // Group id -> count delta.
        public Dictionary<string, int> InventoryGroups { get; set; } =
            new Dictionary<string, int>(StringComparer.Ordinal);
        // Group id -> defs added to that group's alternative list (pawn scope).
        public Dictionary<string, List<string>> InventoryGroupAdded { get; set; } =
            new Dictionary<string, List<string>>(StringComparer.Ordinal);
        // Group id -> defs removed from that group's alternative list (pawn scope).
        public Dictionary<string, List<string>> InventoryGroupRemoved { get; set; } =
            new Dictionary<string, List<string>>(StringComparer.Ordinal);
        // Group id -> def order override for that group's alternative list (pawn scope).
        public Dictionary<string, List<string>> InventoryGroupOrder { get; set; } =
            new Dictionary<string, List<string>>(StringComparer.Ordinal);

        public bool IsEmpty =>
            ForcedApparel.Count == 0 &&
            string.IsNullOrWhiteSpace(PrimaryEquipmentDefName) &&
            (InventoryGroups == null || InventoryGroups.Count == 0) &&
            (InventoryGroupAdded == null || InventoryGroupAdded.Count == 0) &&
            (InventoryGroupRemoved == null || InventoryGroupRemoved.Count == 0) &&
            (InventoryGroupOrder == null || InventoryGroupOrder.Count == 0);

        public IReadOnlyList<string> AddedFor(string groupId)
        {
            return InventoryGroupAdded != null && !string.IsNullOrWhiteSpace(groupId)
                && InventoryGroupAdded.TryGetValue(groupId, out List<string>? values)
                && values != null
                    ? values
                    : Array.Empty<string>();
        }

        public IReadOnlyList<string> RemovedFor(string groupId)
        {
            return InventoryGroupRemoved != null && !string.IsNullOrWhiteSpace(groupId)
                && InventoryGroupRemoved.TryGetValue(groupId, out List<string>? values)
                && values != null
                    ? values
                    : Array.Empty<string>();
        }

        public IReadOnlyList<string> OrderFor(string groupId)
        {
            return InventoryGroupOrder != null && !string.IsNullOrWhiteSpace(groupId)
                && InventoryGroupOrder.TryGetValue(groupId, out List<string>? values)
                && values != null
                    ? values
                    : Array.Empty<string>();
        }

        public bool HasGroupListOverride(string groupId)
        {
            return AddedFor(groupId).Count > 0 || RemovedFor(groupId).Count > 0
                || OrderFor(groupId).Count > 0;
        }
    }
}
