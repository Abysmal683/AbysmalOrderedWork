using System;
using System.Collections.Generic;
using System.Linq;
using OrderedWork.Core;
using OrderedWork.Data;
using OrderedWork.Jobs;
using OrderedWork.Services;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace OrderedWork.UI
{
    public partial class Dialog_WorkControlDetails
    {
        private bool IsAddableThingAvailable(Thing thing)
        {
            Thing? container = EquipmentStockService.ContainerThing(thing);
            bool stored = container != null;
            if (thing == null || thing.Destroyed || thing is Corpse
                || thing is Pawn || thing is Building
                || (!stored && (!thing.Spawned || thing.Map != pawn.Map))
                || thing.ParentHolder is Pawn_InventoryTracker
                || thing.ParentHolder is Pawn_EquipmentTracker
                || thing.ParentHolder is Pawn_ApparelTracker
                || pawn.inventory.innerContainer.Contains(thing))
            {
                return false;
            }
            if (stored
                && (!EquipmentStockService.CanUseContainer(pawn, container,
                        requireRemovalEnabled: false)
                    || !pawn.CanReach(container!,
                        EquipmentStockService.ContainerPathEndMode(container!),
                        Danger.Deadly)
                    || !pawn.CanReserve(container!)))
            {
                return false;
            }
            if (thing is Apparel apparel && apparel.Wearer != null)
            {
                return false;
            }
            if (EquipmentDressTracker.PendingApparel(pawn).Any(value => value == thing)
                || EquipmentDressTracker.PendingEquip(pawn).Any(value => value == thing)
                || EquipmentDressTracker.PendingInventory(pawn).Any(value => value.Thing == thing)
                || HasQueuedTakeFromContainer(thing))
            {
                return false;
            }
            return stored || (pawn.CanReserve(thing)
                && pawn.CanReach(thing, PathEndMode.ClosestTouch, Danger.Deadly));
        }

        /// <summary>
        /// A held inventory stack is fetched by OrderedWork_TakeFromContainer,
        /// which EquipmentDressTracker.PendingInventory does not report; check
        /// the live job and queue so a queued take is not offered twice.
        /// </summary>
        private bool HasQueuedTakeFromContainer(Thing thing)
        {
            if (pawn?.jobs == null || thing == null)
            {
                return false;
            }
            if (IsTakeFromContainerJob(pawn.jobs.curJob, thing))
            {
                return true;
            }
            if (pawn.jobs.jobQueue == null)
            {
                return false;
            }
            foreach (QueuedJob queued in pawn.jobs.jobQueue)
            {
                if (IsTakeFromContainerJob(queued?.job, thing))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool IsTakeFromContainerJob(Job? job, Thing thing)
        {
            if (job == null || !EquipmentJobDefs.IsTakeFromContainer(job))
            {
                return false;
            }
            return job.targetA.Thing == thing;
        }

        private List<AddableCandidate> GetAddableCandidates(EquipmentEffectivePlan? plan,
            EquipmentCatalogSnapshot catalog)
        {
            int tick = Find.TickManager != null ? Find.TickManager.TicksGame : 0;
            if (addableMode == AddableMode.RequiredGroup)
            {
                return GetRequiredGroupCandidates(plan, tick);
            }
            string cellKey = string.Join(",", selectedPawnCells
                .OrderBy(cell => cell.BodyDefName, StringComparer.Ordinal)
                .ThenBy(cell => cell.BodyPartGroupDefName, StringComparer.Ordinal)
                .ThenBy(cell => cell.ApparelLayerDefName, StringComparer.Ordinal)
                .Select(cell => cell.BodyDefName + ":" + cell.BodyPartGroupDefName + ":"
                    + cell.ApparelLayerDefName));
            string cacheKey = addableMode + "|" + (int)EffectiveAddableCategory() + "|" + cellKey;
            if (equipmentAddCandidates != null && equipmentAddCachePawn == pawn
                && equipmentAddCacheKey == cacheKey
                && ReferenceEquals(equipmentAddCachePlan, plan)
                && tick - equipmentAddCacheTick < 300)
            {
                return equipmentAddCandidates;
            }

            if (!addableScanActive || addableScanKey != cacheKey)
            {
                StartAddableScan(plan, catalog, cacheKey);
            }
            ProcessAddableScan();
            return equipmentAddCandidates ?? new List<AddableCandidate>();
        }

        /// <summary>
        /// P6/A3: while a temporary or pawn-owned required group is open the
        /// workspace Addable lists candidate defs (one row per ThingDef, like the
        /// editor Available list), not map copies.
        /// </summary>
        private List<AddableCandidate> GetRequiredGroupCandidates(
            EquipmentEffectivePlan? plan, int tick)
        {
            PawnWorkOrder? entry = OrderedWorkGameComponent.GetOrCreate()?.GetEntry(pawn);
            string target = RequiredAddableTargetGroupId(entry) ?? "";
            string cacheKey = "requiredGroup|" + target + "|" + (int)EffectiveAddableCategory()
                + "|" + (entry?.orderVersion ?? -1);
            if (equipmentAddCandidates != null && equipmentAddCacheKey == cacheKey
                && ReferenceEquals(equipmentAddCachePlan, plan)
                && tick - equipmentAddCacheTick < 300)
            {
                return equipmentAddCandidates;
            }
            List<AddableCandidate> result = new List<AddableCandidate>();
            if (target.Length > 0)
            {
                PawnInventoryGroup? custom = entry == null
                    ? null : FindPawnInventoryGroup(entry, target);
                InventoryGroup? setGroup = custom == null
                    ? FindSetInventoryGroup(target, out _)
                    : null;
                // N22: a hand group only offers hand-equippable weapons.
                bool equipInHand = custom != null
                    ? custom.equipInHand : setGroup != null && setGroup.EquipInHand;
                HashSet<string> baseDefs = new HashSet<string>(StringComparer.Ordinal);
                if (custom != null)
                {
                    foreach (PawnInventoryAlternative alternative in custom.alternatives
                        ?? new List<PawnInventoryAlternative>())
                    {
                        if (alternative != null
                            && !string.IsNullOrWhiteSpace(alternative.defName))
                        {
                            baseDefs.Add(alternative.defName);
                        }
                    }
                }
                else if (setGroup?.Alternatives != null)
                {
                    foreach (InventoryAlternative alternative in setGroup.Alternatives)
                    {
                        if (alternative != null
                            && !string.IsNullOrWhiteSpace(alternative.DefName))
                        {
                            baseDefs.Add(alternative.DefName);
                        }
                    }
                }
                // N24: blue = added extra to the group; red = removed from the
                // original tag list (re-addable); gray = another group has it.
                HashSet<string> addedDefs = new HashSet<string>(
                    GroupAddedDefs(entry, target), StringComparer.Ordinal);
                HashSet<string> removedDefs = GroupRemovedDefs(entry, target);
                HashSet<string> otherGroupDefs = OtherGroupDefs(plan, target);
                InventoryPlanEntry? targetPlanEntry = plan?.InventoryEntries?
                    .FirstOrDefault(value => value != null
                        && string.Equals(value.GroupId, target, StringComparison.Ordinal));
                Dictionary<string, bool> activeByDef = new Dictionary<string, bool>(
                    StringComparer.Ordinal);
                foreach (InventoryAlternativeState alternative in targetPlanEntry?.Alternatives
                    ?? new List<InventoryAlternativeState>())
                {
                    if (alternative != null && !string.IsNullOrWhiteSpace(alternative.DefName))
                    {
                        activeByDef[alternative.DefName] = alternative.Active;
                    }
                }
                EquipmentAddableCategory allowed = AddableAllowedCategories();
                foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
                {
                    if (def == null || def.IsCorpse
                        || (def.category != ThingCategory.Item && !def.EverHaulable))
                    {
                        continue;
                    }
                    EquipmentAddableCategory category = EquipmentAddableCategoryRules.Of(def.defName);
                    if (category == EquipmentAddableCategory.None
                        || !EquipmentAddableCategoryRules.Allows(addableCategory, allowed,
                            def.defName))
                    {
                        continue;
                    }
                    if (equipInHand && !EquipmentInventoryRules.IsHandEquippable(def.defName))
                    {
                        continue;
                    }
                    // N28: red = deactivated naturally or forcibly (removed from
                    // the list or claimed by a higher-priority group/copy);
                    // yellow = active in this group's base list; blue = added
                    // extra; gray = default/not in the group. Red wins first.
                    bool removed = removedDefs.Contains(def.defName);
                    bool inBase = baseDefs.Contains(def.defName);
                    bool added = addedDefs.Contains(def.defName);
                    bool inTarget = !removed && (inBase || added);
                    bool hasState = activeByDef.TryGetValue(def.defName, out bool activeState);
                    bool activeInTarget = inTarget && (targetPlanEntry == null
                        || (hasState ? activeState : !targetPlanEntry.Deactivated));
                    bool higherActive = !inTarget
                        && otherGroupDefs.Contains(def.defName);
                    AddableGroupMark mark = AddableGroupMark.None;
                    if (removed)
                    {
                        mark = AddableGroupMark.RemovedFromGroup;
                    }
                    else if ((inTarget && !activeInTarget) || higherActive)
                    {
                        mark = AddableGroupMark.Deactivated;
                    }
                    else if (inBase && activeInTarget)
                    {
                        mark = AddableGroupMark.InGroup;
                    }
                    else if (added && activeInTarget)
                    {
                        mark = AddableGroupMark.AddedExtra;
                    }
                    result.Add(new AddableCandidate
                    {
                        DefName = def.defName,
                        Label = def.LabelCap.ToString(),
                        Details = AddableCategoryLabel(category),
                        Tooltip = def.LabelCap.ToString() + "\n\n" + def.description,
                        Available = true,
                        GroupMark = mark,
                        Color = plan?.EvaluateCandidate(def.defName).Color
                            ?? EquipmentCandidateColor.Gray
                    });
                }
                result = result
                    .OrderBy(candidate => candidate.Label, StringComparer.OrdinalIgnoreCase)
                    .ThenBy(candidate => candidate.DefName, StringComparer.Ordinal)
                    .ToList();
            }
            equipmentAddCandidates = result;
            equipmentAddCachePawn = pawn;
            equipmentAddCachePlan = plan;
            equipmentAddCacheKey = cacheKey;
            equipmentAddCacheTick = tick;
            return result;
        }

        /// <summary>
        /// N24/V2: defs actively claimed by another higher-priority group of this
        /// pawn's resolved plan, used for the gray "in another group with higher
        /// priority" dot. Inactive or lower-priority alternatives do not count.
        /// </summary>
        private HashSet<string> OtherGroupDefs(EquipmentEffectivePlan? plan,
            string targetGroupId)
        {
            HashSet<string> result = new HashSet<string>(StringComparer.Ordinal);
            List<InventoryPlanEntry>? entries = plan?.InventoryEntries;
            if (entries == null || entries.Count == 0)
            {
                return result;
            }
            int targetIndex = entries.FindIndex(planEntry => planEntry != null
                && string.Equals(planEntry.GroupId, targetGroupId, StringComparison.Ordinal));
            int limit = targetIndex >= 0 ? targetIndex : entries.Count;
            for (int index = 0; index < limit; index++)
            {
                InventoryPlanEntry planEntry = entries[index];
                if (planEntry == null
                    || string.Equals(planEntry.GroupId, targetGroupId,
                        StringComparison.Ordinal))
                {
                    continue;
                }
                foreach (InventoryAlternativeState alternative in planEntry.Alternatives
                    ?? new List<InventoryAlternativeState>())
                {
                    if (alternative != null && alternative.Active
                        && !string.IsNullOrWhiteSpace(alternative.DefName))
                    {
                        result.Add(alternative.DefName);
                    }
                }
            }
            return result;
        }

        private void StartAddableScan(EquipmentEffectivePlan? plan,
            EquipmentCatalogSnapshot catalog, string cacheKey)
        {
            ThingRequestGroup group = addableMode == AddableMode.Primary
                ? ThingRequestGroup.Weapon
                : addableMode == AddableMode.Inventory
                    ? ThingRequestGroup.HaulableEver
                    : ThingRequestGroup.Apparel;
            List<Thing> source = pawn.Map?.listerThings?.ThingsInGroup(group)
                ?? new List<Thing>();
            if (pawn.Map?.haulDestinationManager != null)
            {
                // Vanilla held-inventory buildings: the same
                // Map.haulDestinationManager.AllHaulSourcesListForReading list
                // JobGiver_OptimizeApparel reads (IHaulSource + IThingHolder:
                // outfit stands, bookcases, DLC/mod containers). Player-owned
                // only; no full-map AllThings scan, no enemy/neutral stock and
                // no pawn/corpse/shuttle holder scan.
                foreach (IHaulSource haulSource in pawn.Map.haulDestinationManager
                    .AllHaulSourcesListForReading)
                {
                    if (haulSource is not Thing holderThing
                        || haulSource is not IThingHolder holder)
                    {
                        continue;
                    }
                    if (!EquipmentStockService.CanUseContainer(pawn, holderThing,
                            requireRemovalEnabled: false))
                    {
                        continue;
                    }
                    ThingOwner? held = holder.GetDirectlyHeldThings();
                    if (held != null)
                    {
                        source.AddRange(held);
                    }
                }
            }
            addableScanThings = source
                .Where(thing => thing != null)
                .GroupBy(thing => thing.thingIDNumber)
                .Select(group => group.First())
                .ToList();
            addableScanIndex = 0;
            addableScanActive = true;
            addableScanKey = cacheKey;
            addableScanGroups = new Dictionary<string, AddableCandidate>(StringComparer.Ordinal);
            addableScanPlan = plan;
            addableScanCatalog = catalog;
            if (equipmentAddCacheKey != cacheKey)
            {
                equipmentAddCandidates = new List<AddableCandidate>();
            }
            equipmentAddCandidates ??= new List<AddableCandidate>();
        }

        private void ProcessAddableScan()
        {
            if (!addableScanActive || addableScanThings == null || addableScanGroups == null)
            {
                return;
            }
            const int batch = 32;
            int end = Mathf.Min(addableScanThings.Count, addableScanIndex + batch);
            for (; addableScanIndex < end; addableScanIndex++)
            {
                ScanAddableThing(addableScanThings[addableScanIndex]);
            }
            if (addableScanIndex < addableScanThings.Count)
            {
                // Keep the last completed list visible while the next batch
                // scans; replacing it with a partial list causes flicker.
                return;
            }
            foreach (AddableCandidate candidate in addableScanGroups.Values)
            {
                candidate.Available = false;
                candidate.AvailableCopy = null;
                candidate.FreeCount = 0;
                foreach (Thing copy in candidate.Copies)
                {
                    if (!IsAddableThingAvailable(copy))
                    {
                        continue;
                    }
                    candidate.Available = true;
                    if (candidate.AvailableCopy == null)
                    {
                        candidate.AvailableCopy = copy;
                    }
                    candidate.FreeCount += copy.stackCount;
                }
            }
            equipmentAddCandidates = addableScanGroups.Values
                .OrderBy(candidate => CandidateRank(candidate.Color))
                .ThenBy(candidate => candidate.Label, StringComparer.OrdinalIgnoreCase)
                .Take(400)
                .ToList();
            equipmentAddCachePawn = pawn;
            equipmentAddCachePlan = addableScanPlan;
            equipmentAddCacheKey = addableScanKey;
            equipmentAddCacheTick = Find.TickManager != null ? Find.TickManager.TicksGame : 0;
            addableScanActive = false;
            addableScanThings = null;
            addableScanGroups = null;
        }

        private void ScanAddableThing(Thing? thing)
        {
            Thing? container = EquipmentStockService.ContainerThing(thing);
            bool stored = container != null;
            if (thing == null || thing.Destroyed || thing is Corpse
                || thing is Pawn || thing is Building
                || (!stored && (!thing.Spawned || thing.Map != pawn.Map))
                || thing.ParentHolder is Pawn_InventoryTracker
                || thing.ParentHolder is Pawn_EquipmentTracker
                || thing.ParentHolder is Pawn_ApparelTracker
                || pawn.inventory.innerContainer.Contains(thing)
                || (thing is Apparel worn && worn.Wearer != null))
            {
                return;
            }
            if (stored
                && (!EquipmentStockService.CanUseContainer(pawn, container,
                        requireRemovalEnabled: false)
                    || !pawn.CanReach(container!,
                        EquipmentStockService.ContainerPathEndMode(container!),
                        Danger.Deadly)))
            {
                return;
            }
            if (!stored && (!pawn.CanReserve(thing)
                || !pawn.CanReach(thing, PathEndMode.ClosestTouch, Danger.Deadly)))
            {
                return;
            }

            bool isWeapon = thing is ThingWithComps equipment
                && equipment.def.equipmentType == EquipmentType.Primary;
            if (addableMode == AddableMode.Primary && !isWeapon)
            {
                return;
            }
            if (addableMode == AddableMode.Wear || addableMode == AddableMode.CellFilter)
            {
                if (!(thing is Apparel))
                {
                    return;
                }
            }
            if (!EquipmentAddableCategoryRules.Allows(addableCategory,
                AddableAllowedCategories(), thing.def.defName))
            {
                return;
            }

            List<ApparelSlotKey> cells = new List<ApparelSlotKey>();
            if (thing is Apparel
                && addableScanCatalog!.Footprints.TryGetValue(thing.def.defName,
                    out ApparelFootprint? footprint)
                && footprint != null)
            {
                cells.AddRange(footprint.Cells);
            }
            if (addableMode == AddableMode.CellFilter
                && (selectedPawnCells.Count == 0 || !cells.Any(selectedPawnCells.Contains)))
            {
                return;
            }
            if (addableMode == AddableMode.Wear && !(thing is Apparel))
            {
                return;
            }

            Thing? storedContainer = container;
            if (storedContainer is Pawn || storedContainer is Corpse)
            {
                storedContainer = null;
            }
            string identity = AddableIdentity(thing);
            if (!addableScanGroups!.TryGetValue(identity, out AddableCandidate? candidate))
            {
                string bookTitle = thing is Book book ? book.Title : "";
                candidate = new AddableCandidate
                {
                    DefName = thing.def.defName,
                    Label = string.IsNullOrWhiteSpace(bookTitle)
                        ? thing.LabelCap.ToString() : bookTitle,
                    Details = QualityLabel(thing),
                    Tooltip = "",
                    Thing = thing,
                    IsWeapon = isWeapon,
                    IsForbidden = thing.IsForbidden(pawn),
                    Color = addableScanPlan?.EvaluateCandidate(thing.def.defName).Color
                        ?? EquipmentCandidateColor.Gray,
                    Cells = cells,
                    Container = storedContainer
                };
                addableScanGroups[identity] = candidate;
            }
            if (candidate.Copies.Any(value => value.thingIDNumber == thing.thingIDNumber))
            {
                return;
            }
            candidate.Copies.Add(thing);
            candidate.Count += thing.stackCount;
            candidate.IsForbidden |= thing.IsForbidden(pawn);
        }

        private static string AddableIdentity(Thing thing)
        {
            string quality = thing.TryGetQuality(out QualityCategory qualityCategory)
                ? QualityUtility.GetLabel(qualityCategory)
                : "";
            string bookTitle = thing is Book book ? book.Title : "";
            return thing.def.defName + "|" + (thing.Stuff?.defName ?? "") + "|"
                + (thing.StyleDef?.defName ?? "") + "|"
                + (thing.OverrideGraphicIndex?.ToString() ?? "") + "|" + quality + "|"
                + bookTitle + "|" + thing.HitPoints + "|" + thing.stackCount;
        }

        private static int CandidateRank(EquipmentCandidateColor color)
        {
            return color switch
            {
                EquipmentCandidateColor.Green => 0,
                EquipmentCandidateColor.Blue => 1,
                EquipmentCandidateColor.Yellow => 2,
                _ => 3
            };
        }
    }
}
