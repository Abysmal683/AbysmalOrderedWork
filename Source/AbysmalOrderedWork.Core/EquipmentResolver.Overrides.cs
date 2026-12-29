using System;
using System.Collections.Generic;
using System.Linq;

namespace AbysmalOrderedWork.Core
{
    public static partial class EquipmentResolver
    {
        private sealed class InventoryGroupSource
        {
            public InventoryGroup Group = null!;
            public string? SetId;
            public bool IsCustom;
        }

        private static void ApplyForcedOverrides(
            EquipmentResolutionContext context,
            EquipmentPlan plan,
            HashSet<ApparelSlotKey> occupied,
            Dictionary<ApparelSlotKey, EquipmentSelection> reservations)
        {
            foreach (KeyValuePair<ApparelSlotKey, string> forced in context.Overrides.ForcedApparel)
            {
                if (!forced.Key.IsValid || string.IsNullOrWhiteSpace(forced.Value))
                {
                    continue;
                }

                if (!context.Footprints.TryGetValue(forced.Value, out ApparelFootprint? footprint))
                {
                    plan.Conflicts.Add(new EquipmentConflict
                    {
                        Reason = EquipmentConflictReason.MissingFootprint,
                        Source = EquipmentSelectionSource.Forced,
                        Cell = forced.Key,
                        DefName = forced.Value
                    });
                    continue;
                }

                footprint.Normalize();
                EquipmentSelection selection = new EquipmentSelection
                {
                    DefName = forced.Value,
                    Source = EquipmentSelectionSource.Forced,
                    Cells = footprint.Cells.ToList()
                };
                plan.Selections.Add(selection);
                foreach (ApparelSlotKey cell in selection.Cells)
                {
                    occupied.Add(cell);
                    plan.ByCell[cell] = selection;
                    plan.CellStates[cell] = new EquipmentCellState
                    {
                        Kind = EquipmentCellStateKind.Direct,
                        DefName = forced.Value
                    };
                }
                foreach (ApparelSlotKey cell in footprint.BlockedCells)
                {
                    if (!reservations.ContainsKey(cell))
                    {
                        reservations[cell] = selection;
                    }
                    if (!plan.CellStates.TryGetValue(cell, out EquipmentCellState? existingForced) ||
                        existingForced == null ||
                        existingForced.Kind == EquipmentCellStateKind.Hole)
                    {
                        plan.CellStates[cell] = new EquipmentCellState
                        {
                            Kind = EquipmentCellStateKind.Interference,
                            DefName = forced.Value
                        };
                    }
                }
            }
        }

        private static void BuildInventoryPlan(EquipmentResolutionContext context,
            EquipmentPlan plan)
        {
            List<InventoryGroupSource> sources = CollectInventoryGroups(context);
            Dictionary<string, int> deltas = context.Overrides.InventoryGroups
                ?? new Dictionary<string, int>(StringComparer.Ordinal);

            foreach (InventoryGroupSource source in sources)
            {
                InventoryGroup group = source.Group;
                int overrideDelta = deltas.TryGetValue(group.Id, out int value) ? value : 0;
                InventoryPlanEntry entry = new InventoryPlanEntry
                {
                    GroupId = group.Id,
                    Count = group.Count,
                    EquipInHand = group.EquipInHand,
                    FromSets = source.IsCustom ? 0 : group.Count,
                    Delta = source.IsCustom ? group.Count + overrideDelta : overrideDelta,
                    SourceSetIds = source.SetId == null
                        ? new List<string>()
                        : new List<string> { source.SetId }
                };
                entry.Target = Math.Max(0, entry.FromSets + entry.Delta);
                // N20/N21: per-pawn list overrides keep the set contribution intact
                // while excluding removed defs from resolution and appending extras.
                List<InventoryAlternative> effective = InventoryGroupOverrideRules
                    .EffectiveAlternatives(
                        group.Alternatives,
                        context.Overrides.AddedFor(group.Id),
                        context.Overrides.RemovedFor(group.Id),
                        context.Overrides.OrderFor(group.Id));
                foreach (InventoryAlternative alternative in effective)
                {
                    entry.Alternatives.Add(new InventoryAlternativeState
                    {
                        DefName = alternative.DefName,
                        Priority = alternative.Priority,
                        Active = true
                    });
                }
                plan.InventoryEntries.Add(entry);
            }

            // Duplicate claim: in the resolved order the first group claims a def;
            // later groups deactivate it (kept, not deleted). A group left without
            // active alternatives is deactivated and skipped.
            HashSet<string> claimed = new HashSet<string>(StringComparer.Ordinal);
            foreach (InventoryPlanEntry entry in plan.InventoryEntries)
            {
                bool anyActive = false;
                foreach (InventoryAlternativeState alternative in entry.Alternatives
                    .OrderBy(alternative => alternative.Priority))
                {
                    if (claimed.Add(alternative.DefName))
                    {
                        alternative.Active = true;
                        anyActive = true;
                    }
                    else
                    {
                        alternative.Active = false;
                    }
                }
                entry.Deactivated = !anyActive;
                InventoryAlternativeState? top = entry.Alternatives
                    .FirstOrDefault(alternative => alternative.Active)
                    ?? entry.Alternatives.FirstOrDefault();
                entry.DefName = top?.DefName ?? "";
            }

            ResolveHandGroups(context, plan);
        }

        private static List<InventoryGroupSource> CollectInventoryGroups(
            EquipmentResolutionContext context)
        {
            List<InventoryGroupSource> baseOrder = new List<InventoryGroupSource>();
            HashSet<string> seenIds = new HashSet<string>(StringComparer.Ordinal);

            foreach (InventoryGroup group in context.PawnInventoryGroups)
            {
                InventoryGroup copy = NormalizedCopy(group);
                if (copy.Alternatives.Count == 0 || !seenIds.Add(copy.Id))
                {
                    continue;
                }
                baseOrder.Add(new InventoryGroupSource
                {
                    Group = copy,
                    SetId = null,
                    IsCustom = true
                });
            }

            foreach (EquipmentSet set in OrderedSets(context))
            {
                foreach (InventoryGroup group in OrderedGroups(set))
                {
                    InventoryGroup copy = NormalizedCopy(group);
                    if (copy.Alternatives.Count == 0 || !seenIds.Add(copy.Id))
                    {
                        continue;
                    }
                    baseOrder.Add(new InventoryGroupSource
                    {
                        Group = copy,
                        SetId = set.Id,
                        IsCustom = false
                    });
                }
            }

            List<string> saved = EquipmentInventoryOrder.Normalize(context.InventoryGroupOrder);
            if (saved.Count == 0)
            {
                return baseOrder;
            }

            Dictionary<string, InventoryGroupSource> byId =
                new Dictionary<string, InventoryGroupSource>(StringComparer.Ordinal);
            foreach (InventoryGroupSource source in baseOrder)
            {
                byId[source.Group.Id] = source;
            }

            List<InventoryGroupSource> ordered = new List<InventoryGroupSource>(baseOrder.Count);
            HashSet<string> added = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in saved)
            {
                if (byId.TryGetValue(id, out InventoryGroupSource? found) && added.Add(id))
                {
                    ordered.Add(found);
                }
            }
            foreach (InventoryGroupSource source in baseOrder)
            {
                if (added.Add(source.Group.Id))
                {
                    ordered.Add(source);
                }
            }
            return ordered;
        }

        private static IEnumerable<InventoryGroup> OrderedGroups(EquipmentSet set)
        {
            List<InventoryGroup> groups = (set.Inventory ?? new List<InventoryGroup>())
                .Where(group => group != null)
                .ToList();
            Dictionary<string, InventoryGroup> byId =
                new Dictionary<string, InventoryGroup>(StringComparer.Ordinal);
            foreach (InventoryGroup group in groups)
            {
                if (!string.IsNullOrWhiteSpace(group.Id) && !byId.ContainsKey(group.Id))
                {
                    byId[group.Id] = group;
                }
            }
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in EquipmentInventoryOrder.GroupIds(set))
            {
                if (byId.TryGetValue(id, out InventoryGroup? group) && seen.Add(id))
                {
                    yield return group;
                }
            }
            foreach (InventoryGroup group in groups)
            {
                if (seen.Add(group.Id))
                {
                    yield return group;
                }
            }
        }

        private static InventoryGroup NormalizedCopy(InventoryGroup group)
        {
            InventoryGroup copy = group.Clone();
            copy.Normalize();
            return copy;
        }

        private static void ResolveHandGroups(EquipmentResolutionContext context,
            EquipmentPlan plan)
        {
            string? forcedDef = string.IsNullOrWhiteSpace(
                context.Overrides.PrimaryEquipmentDefName)
                ? null
                : context.Overrides.PrimaryEquipmentDefName!.Trim();
            List<InventoryPlanEntry> handEntries = plan.InventoryEntries
                .Where(entry => entry.EquipInHand && !entry.Deactivated)
                .ToList();
            foreach (InventoryPlanEntry hand in handEntries)
            {
                foreach (string setId in hand.SourceSetIds)
                {
                    if (!plan.PrimaryContributorSetIds.Contains(setId))
                    {
                        plan.PrimaryContributorSetIds.Add(setId);
                    }
                }
            }

            if (forcedDef != null)
            {
                plan.PrimaryEquipmentDefName = forcedDef;
                plan.PrimaryEquipmentAlternatives.Add(forcedDef);
                foreach (InventoryPlanEntry hand in handEntries)
                {
                    if (hand.ActiveAlternatives.Any(alternative =>
                        string.Equals(alternative.DefName, forcedDef, StringComparison.Ordinal)))
                    {
                        plan.PrimaryOwnerSetId = hand.SourceSetIds.FirstOrDefault();
                        break;
                    }
                }
            }

            foreach (InventoryPlanEntry hand in handEntries)
            {
                List<InventoryAlternativeState> active = hand.ActiveAlternatives
                    .OrderBy(alternative => alternative.Priority)
                    .ToList();
                foreach (InventoryAlternativeState alternative in active)
                {
                    if (!plan.PrimaryEquipmentAlternatives.Contains(alternative.DefName))
                    {
                        plan.PrimaryEquipmentAlternatives.Add(alternative.DefName);
                    }
                }
                if (plan.PrimaryEquipmentDefName == null && active.Count > 0)
                {
                    plan.PrimaryEquipmentDefName = active[0].DefName;
                    plan.PrimaryOwnerSetId = hand.SourceSetIds.FirstOrDefault();
                }
            }
        }
    }
}
