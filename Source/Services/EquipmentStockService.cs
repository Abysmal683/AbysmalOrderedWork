using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using AbysmalOrderedWork.Core;
using RimWorld;
using Verse;
using Verse.AI;

namespace AbysmalOrderedWork.Services
{
    /// <summary>
    /// RimWorld stock adapter: finds reachable, unforbidden and reservable apparel,
    /// primary equipment or inventory items. It never reserves or mutates a Thing.
    ///
    /// Vanilla keeps items in two storage models and both are searched here:
    /// spawned things (ground, stockpiles and shelves keep items spawned on cells
    /// through SlotGroup/ISlotGroupParent) and buildings that own a ThingOwner
    /// (IThingHolder, enumerated through Map.haulDestinationManager.
    /// AllHaulSourcesListForReading like vanilla JobGiver_OptimizeApparel: outfit
    /// stands, bookcases and DLC/mod containers). For held items the building is
    /// the reach, forbidden, ownership and reservation target, never the item.
    /// </summary>
    internal static class EquipmentStockService
    {
        public static Apparel? FindAvailableApparel(
            Pawn pawn,
            string defName,
            int? searchRadiusOverride,
            bool wholeMap,
            PathCostCache? cache = null,
            EquipmentSearchOrigin? origin = null)
        {
            ThingDef? def = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
            if (def == null || pawn.Map == null)
            {
                return null;
            }

            IEnumerable<Apparel> candidates = GroundThings(pawn, def,
                    searchRadiusOverride, wholeMap, origin)
                .OfType<Apparel>()
                .Where(value => value.Wearer == null)
                .Where(value => PolicyAllows(pawn, value))
                .Where(value => CanUseByBiocode(pawn, value))
                .OrderByDescending(ApparelArmor)
                .ThenByDescending(ApparelComfort)
                .ThenByDescending(ThingQuality)
                .ThenBy(value => cache?.Cost(pawn, value) ?? PathCost(pawn, value));
            return FirstReachable(pawn, candidates);
        }

        /// <summary>
        /// Vanilla held-container search for apparel: any player building that owns
        /// a ThingOwner (outfit stand, kid outfit stand, bookcase or DLC/mod
        /// IHaulSource holder). Reach, forbidden and reservation apply to the
        /// container building because the apparel inside is not spawned.
        /// </summary>
        public static Apparel? FindStoredApparel(Pawn pawn, string defName,
            out Thing? container, int? searchRadiusOverride, bool wholeMap,
            EquipmentSearchOrigin? origin = null, PathCostCache? cache = null)
        {
            container = null;
            ThingDef? def = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
            if (def == null || pawn?.Map == null)
            {
                return null;
            }
            Danger maxDanger = DangerUtility.NormalMaxDanger(pawn);
            Apparel? best = null;
            float bestCost = float.MaxValue;
            foreach (Thing candidate in HeldContainers(pawn))
            {
                if (!CanUseContainer(pawn, candidate, requireRemovalEnabled: true, maxDanger)
                    || !InSearchArea(pawn, ContainerSearchCell(candidate),
                        searchRadiusOverride, wholeMap, origin))
                {
                    continue;
                }
                ThingOwner? held = (candidate as IThingHolder)?.GetDirectlyHeldThings();
                if (held == null)
                {
                    continue;
                }
                foreach (Apparel apparel in held.OfType<Apparel>())
                {
                    if (apparel == null || apparel.Destroyed || apparel.def != def
                        || apparel.Wearer != null || IsForbiddenForEquipment(apparel, pawn)
                        || !PolicyAllows(pawn, apparel)
                        || !CanUseByBiocode(pawn, apparel)
                        || EquipmentDressTracker.IsPendingThing(pawn, apparel))
                    {
                        continue;
                    }
                    int comparison = best == null ? 1 : ApparelComparer.Compare(apparel, best);
                    if (comparison < 0)
                    {
                        continue;
                    }
                    float cost = cache?.Cost(pawn, candidate)
                        ?? PathCost(pawn, candidate);
                    if (comparison == 0 && cost >= bestCost)
                    {
                        continue;
                    }
                    best = apparel;
                    container = candidate;
                    bestCost = cost;
                }
            }
            return best;
        }

        public static Apparel? FindInventoryApparel(Pawn pawn, string defName,
            ISet<int>? excluded = null)
        {
            ThingDef? def = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
            if (def == null || pawn?.inventory?.innerContainer == null)
            {
                return null;
            }
            return pawn.inventory.innerContainer.OfType<Apparel>()
                // Inventory content is already held by the pawn; the map
                // forbidden flag is irrelevant here and must not block wearing.
                .Where(value => PolicyAllows(pawn, value))
                .Where(value => CanUseByBiocode(pawn, value))
                .Where(value => !EquipmentDressTracker.IsPendingThing(pawn, value))
                .Where(value => excluded == null || !excluded.Contains(value.thingIDNumber))
                .OrderByDescending(ApparelArmor)
                .ThenByDescending(ApparelComfort)
                .ThenByDescending(ThingQuality)
                .ThenByDescending(ThingDurability)
                .FirstOrDefault(value => value.def == def);
        }

        public static ThingWithComps? FindInventoryEquipment(Pawn pawn, string defName,
            bool qualityFirst = false)
        {
            ThingDef? def = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
            if (def == null || pawn?.inventory?.innerContainer == null)
            {
                return null;
            }
            IEnumerable<ThingWithComps> candidates = pawn.inventory.innerContainer
                .OfType<ThingWithComps>()
                .Where(value => value.def == def && !value.Destroyed)
                .Where(value => CanEquipByBiocode(pawn, value))
                .Where(value => !EquipmentDressTracker.IsPendingThing(pawn, value));
            return qualityFirst
                ? candidates.OrderByDescending(ThingQuality)
                    .ThenByDescending(WeaponDps)
                    .ThenByDescending(WeaponAccuracy)
                    .ThenByDescending(WeaponPenetration)
                    .ThenByDescending(WeaponRange)
                    .FirstOrDefault()
                : candidates.OrderByDescending(WeaponDps)
                    .ThenByDescending(WeaponAccuracy)
                    .ThenByDescending(WeaponPenetration)
                    .ThenByDescending(WeaponRange)
                    .ThenByDescending(ThingQuality)
                    .ThenByDescending(ThingDurability)
                    .FirstOrDefault();
        }

        public static bool IsApparelAvailable(Pawn pawn, string defName,
            int? searchRadiusOverride, bool wholeMap, EquipmentSearchOrigin? origin = null)
        {
            if (pawn == null)
            {
                return false;
            }
            // A worn piece is available for planning: replacing it with a spare
            // is unnecessary, and falling back to it must not be a hole.
            if (pawn.apparel?.WornApparel?.Any(value => value?.def != null
                && string.Equals(value.def.defName, defName, StringComparison.Ordinal)) == true)
            {
                return true;
            }
            // A pending wear/equip target is treated as virtually worn for its
            // def so no second plan reports a hole or queues another piece.
            if (EquipmentDressTracker.HasPendingApparelDef(pawn, defName))
            {
                return true;
            }
            return FindInventoryApparel(pawn, defName) != null
                || FindAvailableApparel(pawn, defName, searchRadiusOverride, wholeMap, origin: origin) != null
                || FindStoredApparel(pawn, defName, out _, searchRadiusOverride,
                    wholeMap, origin) != null;
        }

        public static ThingWithComps? FindAvailableEquipment(
            Pawn pawn,
            string defName,
            int? searchRadiusOverride,
            bool wholeMap,
            PathCostCache? cache = null,
            bool qualityFirst = false,
            EquipmentSearchOrigin? origin = null)
        {
            ThingDef? def = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
            if (def == null || pawn.Map == null)
            {
                return null;
            }

            IEnumerable<ThingWithComps> candidates = GroundThings(pawn, def,
                    searchRadiusOverride, wholeMap, origin)
                .Concat(StoredThings(pawn, def, searchRadiusOverride, wholeMap, origin))
                .OfType<ThingWithComps>()
                .Where(value => CanEquipByBiocode(pawn, value));
            if (qualityFirst)
            {
                return candidates.OrderByDescending(ThingQuality)
                    .ThenByDescending(WeaponDps)
                    .ThenByDescending(WeaponAccuracy)
                    .ThenByDescending(WeaponPenetration)
                    .ThenByDescending(WeaponRange)
                    .ThenBy(value => cache?.Cost(pawn, value) ?? PathCost(pawn, value))
                    .FirstOrDefault(value => ReachableFor(pawn, value));
            }
            return candidates.OrderByDescending(WeaponDps)
                .ThenByDescending(WeaponAccuracy)
                .ThenByDescending(WeaponPenetration)
                .ThenByDescending(WeaponRange)
                .ThenByDescending(ThingQuality)
                .ThenBy(value => cache?.Cost(pawn, value) ?? PathCost(pawn, value))
                .FirstOrDefault(value => ReachableFor(pawn, value));
        }

        internal static bool HasUsableRangedHuntingWeapon(Pawn? pawn)
        {
            ThingWithComps? primary = pawn?.equipment?.Primary;
            return primary?.def != null
                && HuntingWeaponRules.IsUsableRangedHuntingWeapon(
                    HuntingWeaponAdapter.Describe(primary.def));
        }

        /// <summary>
        /// Finds the best usable ranged hunting weapon in pawn inventory,
        /// spawned ground/storage and player buildings that own inventory,
        /// reusing the same search area, forbidden, reachability, reservation,
        /// ownership and biocode gates as the apparel/primary finders. Worn
        /// primary is checked separately through HasUsableRangedHuntingWeapon.
        /// </summary>
        internal static ThingWithComps? FindBestHuntingWeapon(Pawn pawn,
            int? searchRadiusOverride, bool wholeMap, PathCostCache? cache = null,
            EquipmentSearchOrigin? origin = null)
        {
            if (pawn?.Map == null)
            {
                return null;
            }
            ThingWithComps? best = null;
            HuntingWeaponCandidate bestCandidate = default;
            bool found = false;
            void Consider(Thing? thing)
            {
                if (thing == null || thing.Destroyed
                    || thing is not ThingWithComps weapon || weapon.def == null)
                {
                    return;
                }
                if (weapon.def.category != ThingCategory.Item
                    || weapon.def.equipmentType != EquipmentType.Primary)
                {
                    return;
                }
                if (!CanEquipByBiocode(pawn, weapon)
                    || EquipmentDressTracker.IsPendingThing(pawn, weapon))
                {
                    return;
                }
                HuntingWeaponMetadata metadata =
                    HuntingWeaponAdapter.Describe(weapon.def);
                if (!HuntingWeaponRules.IsUsableRangedHuntingWeapon(metadata))
                {
                    return;
                }
                HuntingWeaponCandidate candidate = new HuntingWeaponCandidate(
                    weapon.def.defName, metadata, WeaponComparer.Score(weapon),
                    ThingQuality(weapon));
                if (found && !HuntingWeaponRules.IsBetter(candidate, bestCandidate))
                {
                    return;
                }
                best = weapon;
                bestCandidate = candidate;
                found = true;
            }
            if (pawn.inventory?.innerContainer != null)
            {
                foreach (Thing thing in pawn.inventory.innerContainer)
                {
                    Consider(thing);
                }
            }
            Danger maxDanger = DangerUtility.NormalMaxDanger(pawn);
            foreach (Thing thing in pawn.Map.listerThings
                .ThingsInGroup(ThingRequestGroup.Weapon))
            {
                if (thing == null || !thing.Spawned || thing.Map != pawn.Map
                    || IsForbiddenForEquipment(thing, pawn)
                    || !InSearchArea(pawn, thing.Position, searchRadiusOverride,
                        wholeMap, origin)
                    || !pawn.CanReserve(thing) || !ReachableFor(pawn, thing))
                {
                    continue;
                }
                Consider(thing);
            }
            foreach (Thing container in HeldContainers(pawn))
            {
                if (!CanUseContainer(pawn, container,
                        requireRemovalEnabled: true, maxDanger)
                    || !InSearchArea(pawn, ContainerSearchCell(container),
                        searchRadiusOverride, wholeMap, origin))
                {
                    continue;
                }
                ThingOwner? held = (container as IThingHolder)?
                    .GetDirectlyHeldThings();
                if (held == null)
                {
                    continue;
                }
                foreach (Thing thing in held)
                {
                    if (thing == null || thing.Destroyed || thing.def == null
                        || IsForbiddenForEquipment(thing, pawn))
                    {
                        continue;
                    }
                    Consider(thing);
                }
            }
            return best;
        }

        public static List<Thing> FindMapItemsForInventory(
            Pawn pawn,
            ThingDef def,
            int? searchRadiusOverride,
            bool wholeMap,
            PathCostCache? cache = null,
            EquipmentSearchOrigin? origin = null)
        {
            if (pawn.Map == null || pawn.inventory?.innerContainer == null)
            {
                return new List<Thing>();
            }

            return GroundThings(pawn, def, searchRadiusOverride, wholeMap, origin)
                .Concat(StoredThings(pawn, def, searchRadiusOverride, wholeMap, origin))
                .Where(value => value.stackCount > 0)
                .Where(value => CanUseByBiocode(pawn, value))
                .Where(value => pawn.inventory.innerContainer.CanAcceptAnyOf(value, true))
                .Where(value => ReachableFor(pawn, value))
                .OrderByDescending(InventoryArmor)
                .ThenByDescending(InventoryComfort)
                .ThenByDescending(ThingQuality)
                .ThenByDescending(InventoryDurability)
                .ThenByDescending(value => value.MarketValue)
                .ThenBy(value => cache?.Cost(pawn, value) ?? PathCost(pawn, value))
                .ToList();
        }

        /// <summary>
        /// Building that owns a held thing (ThingOwner.Owner). Spawned things and
        /// pawn inventory return null; held items always resolve to the container
        /// that must be reached, checked and reserved.
        /// </summary>
        internal static Thing? ContainerThing(Thing? thing)
        {
            if (thing == null || thing.Spawned)
            {
                return null;
            }
            Thing? container = thing.ParentHolder as Thing;
            while (container != null && container is not Pawn && !container.Spawned)
            {
                container = container.ParentHolder as Thing;
            }
            return container is Pawn ? null : container;
        }

        /// <summary>
        /// Shared item source classification for apparel, primary equipment,
        /// inventory stock and the UI Addable list. Pawn carriers (inventory,
        /// equipment, apparel, carried thing) collapse to Inventory; spawned
        /// map items are Ground; unspawned items owned by a building are
        /// OutfitStand, ApparelSource or Container according to the vanilla
        /// interfaces implemented by that building.
        /// </summary>
        internal static EquipmentItemSource ClassifySource(Thing? thing,
            out Thing? container)
        {
            container = ContainerThing(thing);
            return EquipmentContainerRules.Classify(
                thing?.Spawned == true,
                IsHeldByPawn(thing),
                container is IApparelSource,
                container is Building_OutfitStand);
        }

        internal static bool IsHeldByPawn(Thing? thing)
        {
            if (thing == null)
            {
                return false;
            }
            return thing.ParentHolder is Pawn_InventoryTracker
                || thing.ParentHolder is Pawn_EquipmentTracker
                || thing.ParentHolder is Pawn_ApparelTracker
                || thing.ParentHolder is Pawn_CarryTracker;
        }

        /// <summary>
        /// Vanilla removal gate for a building that owns inventory:
        /// IHaulSource.HaulSourceEnabled and IApparelSource.ApparelSourceEnabled
        /// (allowRemovingItems on Building_OutfitStand).
        /// </summary>
        internal static bool RemovalEnabled(Thing? container)
        {
            if (container is IHaulSource haulSource && !haulSource.HaulSourceEnabled)
            {
                return false;
            }
            if (container is IApparelSource apparelSource
                && !apparelSource.ApparelSourceEnabled)
            {
                return false;
            }
            return true;
        }

        /// <summary>
        /// Vanilla ownership/forbidden/removal gate for a building that owns
        /// inventory. Player-owned buildings only; removal is gated only when
        /// the caller requires it (automatic search/hauling vs explicit actions).
        /// </summary>
        internal static bool CanUseContainer(Pawn pawn, Thing? container,
            bool requireRemovalEnabled)
        {
            if (pawn?.Map == null || container == null || container is Pawn)
            {
                return false;
            }
            return EquipmentContainerRules.CanExtractFromBuilding(
                container.Spawned,
                container.Map == pawn.Map,
                container.Faction == Faction.OfPlayer,
                IsForbiddenForEquipment(container, pawn),
                requireRemovalEnabled ? RemovalEnabled(container) : true);
        }

        internal static bool CanUseStoredContainer(Pawn pawn, Thing? container,
            bool requireRemovalEnabled, bool requireReserve,
            Danger maxDanger = Danger.Deadly)
        {
            if (!CanUseContainer(pawn, container, requireRemovalEnabled)
                || container == null)
            {
                return false;
            }
            if (!pawn.CanReach(container, ContainerPathEndMode(container), maxDanger))
            {
                return false;
            }
            return !requireReserve || pawn.CanReserve(container);
        }

        internal static bool CanUseContainer(Pawn pawn, Thing? container,
            bool requireRemovalEnabled, Danger maxDanger)
        {
            return CanUseStoredContainer(pawn, container, requireRemovalEnabled,
                requireReserve: true, maxDanger);
        }

        internal static PathEndMode ContainerPathEndMode(Thing container)
        {
            return container.InteractionCell.IsValid
                ? PathEndMode.InteractionCell
                : PathEndMode.ClosestTouch;
        }

        private static IEnumerable<Thing> GroundThings(Pawn pawn, ThingDef def,
            int? searchRadiusOverride, bool wholeMap, EquipmentSearchOrigin? origin)
        {
            return pawn.Map.listerThings.ThingsOfDef(def)
                .Where(value => value.Spawned && !IsForbiddenForEquipment(value, pawn))
                .Where(value => !EquipmentDressTracker.IsPendingThing(pawn, value))
                .Where(value => InSearchArea(pawn, value.Position, searchRadiusOverride,
                    wholeMap, origin))
                .Where(value => pawn.CanReserve(value));
        }

        /// <summary>
        /// Items inside buildings that own a ThingOwner, enumerated the vanilla
        /// way (Map.haulDestinationManager.AllHaulSourcesListForReading). Reach,
        /// forbidden and reservation are evaluated on the container building.
        /// </summary>
        private static IEnumerable<Thing> StoredThings(Pawn pawn, ThingDef def,
            int? searchRadiusOverride, bool wholeMap, EquipmentSearchOrigin? origin)
        {
            Danger maxDanger = DangerUtility.NormalMaxDanger(pawn);
            foreach (Thing container in HeldContainers(pawn))
            {
                if (!CanUseContainer(pawn, container, requireRemovalEnabled: true, maxDanger)
                    || !InSearchArea(pawn, ContainerSearchCell(container),
                        searchRadiusOverride, wholeMap, origin))
                {
                    continue;
                }
                ThingOwner? held = (container as IThingHolder)?.GetDirectlyHeldThings();
                if (held == null)
                {
                    continue;
                }
                foreach (Thing thing in held)
                {
                    if (thing == null || thing.Destroyed || thing.def != def
                        || IsForbiddenForEquipment(thing, pawn)
                        || EquipmentDressTracker.IsPendingThing(pawn, thing))
                    {
                        continue;
                    }
                    yield return thing;
                }
            }
        }

        private static IEnumerable<Thing> HeldContainers(Pawn pawn)
        {
            HaulDestinationManager? manager = pawn?.Map?.haulDestinationManager;
            if (manager == null)
            {
                yield break;
            }
            foreach (IHaulSource source in manager.AllHaulSourcesListForReading)
            {
                if (source is Thing container && source is IThingHolder)
                {
                    yield return container;
                }
            }
        }

        internal static IntVec3 ContainerSearchCell(Thing container)
        {
            return container.InteractionCell.IsValid
                ? container.InteractionCell
                : container.PositionHeld;
        }

        private static bool ReachableFor(Pawn pawn, Thing thing)
        {
            Thing target = ContainerThing(thing) ?? thing;
            if (!target.Spawned)
            {
                return false;
            }
            return pawn.CanReach(target,
                ContainerThing(thing) != null
                    ? ContainerPathEndMode(target)
                    : PathEndMode.ClosestTouch,
                DangerUtility.NormalMaxDanger(pawn));
        }

        private static T? FirstReachable<T>(Pawn pawn, IEnumerable<T> candidates)
            where T : Thing
        {
            foreach (T candidate in candidates)
            {
                if (pawn.CanReach(candidate, PathEndMode.ClosestTouch,
                    DangerUtility.NormalMaxDanger(pawn)))
                {
                    return candidate;
                }
            }
            return null;
        }

        private static int ThingQuality(Thing thing)
        {
            return thing.TryGetQuality(out QualityCategory quality) ? (int)quality : 0;
        }


        private static float InventoryDurability(Thing thing)
        {
            return thing is Apparel || thing?.def?.IsWeapon == true
                ? ThingDurability(thing)
                : 0f;
        }

        private static float ThingDurability(Thing thing)
        {
            return thing != null && thing.def.useHitPoints && thing.MaxHitPoints > 0
                ? (float)thing.HitPoints / thing.MaxHitPoints : 0f;
        }

        internal static bool IsBetterWeapon(ThingWithComps candidate, ThingWithComps current)
        {
            return WeaponComparer.IsBetter(candidate, current);
        }

        private static float WeaponDps(ThingWithComps weapon) => WeaponComparer.Dps(weapon);

        private static float WeaponAccuracy(ThingWithComps weapon) => WeaponComparer.Accuracy(weapon);

        private static float WeaponPenetration(ThingWithComps weapon) => WeaponComparer.Penetration(weapon);

        private static float WeaponRange(ThingWithComps weapon) => WeaponComparer.Range(weapon);

        internal static float WeaponScore(ThingWithComps weapon) => WeaponComparer.Score(weapon);

        internal static bool ShouldReplaceApparel(Pawn pawn, Apparel current, Apparel candidate)
        {
            if (candidate == null) return false;
            if (current == null) return true;
            bool currentAllowed = PolicyAllows(pawn, current);
            bool candidateAllowed = PolicyAllows(pawn, candidate);
            if (currentAllowed != candidateAllowed) return !currentAllowed;
            if (!candidateAllowed) return false;
            int result = ApparelComparer.Compare(candidate, current);
            if (EquipmentDiagnostics.VerboseEnabled)
            {
                EquipmentDiagnostics.Verbose("[AbysmalOrderedWork][ApparelCompare] current="
                    + current.def.defName + " q=" + ApparelComparer.Quality(current)
                    + " armor=" + ApparelComparer.Armor(current).ToString("0.###")
                    + " comfort=" + ApparelComparer.Comfort(current).ToString("0.###")
                    + " candidate=" + candidate.def.defName
                    + " q=" + ApparelComparer.Quality(candidate)
                    + " armor=" + ApparelComparer.Armor(candidate).ToString("0.###")
                    + " comfort=" + ApparelComparer.Comfort(candidate).ToString("0.###")
                    + " result=" + result);
            }
            return result > 0;
        }

        private static float InventoryArmor(Thing thing) => ApparelComparer.InventoryArmor(thing);

        private static float InventoryComfort(Thing thing) => ApparelComparer.InventoryComfort(thing);

        private static float ApparelArmor(Apparel apparel) => ApparelComparer.Armor(apparel);

        private static float ApparelComfort(Apparel apparel) => ApparelComparer.Comfort(apparel);
        internal static float PathCost(Pawn pawn, Thing thing)
        {
            return pawn == null ? float.MaxValue : PathCost(pawn, thing, pawn.Position);
        }

        internal static float PathCost(Pawn pawn, Thing thing, IntVec3 from)
        {
            if (pawn?.Map == null || thing == null
                || !from.IsValid)
            {
                return 0f;
            }
            // Held items are reached through the container building.
            Thing target = ContainerThing(thing) ?? thing;
            if (!target.Spawned || from == target.Position)
            {
                return 0f;
            }
            PawnPath path = pawn.Map.pathFinder.FindPathNow(
                from, new LocalTargetInfo(target), pawn, null,
                PathEndMode.ClosestTouch);
            try
            {
                return path.Found ? path.TotalCost : float.MaxValue;
            }
            finally
            {
                path.ReleaseToPool();
            }
        }

        private static bool IsForbiddenForEquipment(Thing thing, Pawn? pawn)
        {
            return pawn != null
                ? ForbidUtility.IsForbidden(thing, pawn)
                : ForbidUtility.IsForbidden(thing, Faction.OfPlayer);
        }

        internal static bool CanEquipByBiocode(Pawn pawn, ThingWithComps thing)
        {
            return CanUseByBiocode(pawn, thing);
        }

        internal static bool CanUseByBiocode(Pawn pawn, Thing thing)
        {
            CompBiocodable? biocode = thing?.TryGetComp<CompBiocodable>();
            return biocode == null || !biocode.Biocoded || biocode.CodedPawn == pawn;
        }

        internal static int CountUsableInventory(Pawn pawn, ThingDef def)
        {
            if (pawn?.inventory?.innerContainer == null || def == null)
            {
                return 0;
            }
            return pawn.inventory.innerContainer
                .Where(thing => thing?.def == def && CanUseByBiocode(pawn, thing))
                .Sum(thing => thing.stackCount);
        }

        private static bool PolicyAllows(Pawn pawn, Thing thing)
        {
            ApparelPolicy? policy = pawn?.outfits?.CurrentApparelPolicy;
            return policy?.filter == null || policy.filter.Allows(thing);
        }

        private static bool InSearchArea(Pawn pawn, IntVec3 cell, int? searchRadiusOverride,
            bool wholeMap, EquipmentSearchOrigin? origin = null)
        {
            if (wholeMap || AbysmalOrderedWorkMod.Settings == null)
            {
                return true;
            }

            int radius = origin?.Radius
                ?? searchRadiusOverride
                ?? AbysmalOrderedWorkMod.Settings.equipmentSearchRadius;
            if (origin != null)
            {
                return origin.Contains(cell);
            }
            return cell.DistanceTo(SearchCenter(pawn)) <= radius;
        }

        private static IntVec3 SearchCenter(Pawn pawn)
        {
            if (pawn == null)
            {
                return IntVec3.Invalid;
            }
            IntVec3 center = pawn.CurJob != null
                ? EquipmentSearchOrigin.WorkCenterFor(pawn, pawn.CurJob)
                : pawn.Position;
            return center.IsValid ? center : pawn.Position;
        }
    }

    /// <summary>
    /// Safe def-only weapon metadata adapter for hunting suitability. It reads
    /// ThingDef verbs/projectiles/comps/tags/classes without ThingMaker or
    /// CompUniqueWeapon inspection so special DLC/mod weapons are excluded
    /// conservatively.
    /// </summary>
    internal static class HuntingWeaponAdapter
    {
        internal static HuntingWeaponMetadata Describe(ThingDef? def)
        {
            if (def == null)
            {
                return default;
            }
            VerbProperties? verb = RangedVerb(def);
            ProjectileProperties? projectile = verb?.defaultProjectile?.projectile;
            bool hasProjectile = projectile != null;
            float range = 0f;
            if (verb != null && hasProjectile)
            {
                float multiplier = 1f;
                try
                {
                    multiplier = def.GetStatValueAbstract(
                        StatDefOf.RangedWeapon_RangeMultiplier);
                }
                catch (Exception)
                {
                    multiplier = 1f;
                }
                if (float.IsNaN(multiplier) || multiplier <= 0f)
                {
                    multiplier = 1f;
                }
                range = Math.Max(0f, verb.range) * multiplier;
            }
            string verbName = verb?.verbClass?.Name ?? "";
            bool explosive = HasCompKeyword(def, "Explosive")
                || (projectile != null && projectile.explosionRadius > 0f)
                || (verb != null && verb.CausesExplosion);
            bool grenadeLike = HasCompKeyword(def, "Throwable")
                || HasTagContaining(def.weaponTags, "Grenade")
                || HasCategoryContaining(def.thingCategories, "Grenade");
            bool throwable = grenadeLike;
            bool launcher = HasTagContaining(def.weaponTags, "Launcher")
                || HasTagContaining(def.weaponTags, "Rocket")
                || HasNameContaining(def, "Launcher")
                || HasNameContaining(def, "Rocket")
                || (!grenadeLike
                    && (verbName.Contains("LaunchProjectile")
                        || verbName.Contains("Bombardment")));
            bool singleUse = HasCompKeyword(def, "SingleUse")
                || HasTagContaining(def.weaponTags, "SingleUse")
                || HasTagListContaining(def.thingSetMakerTags, "SingleUse")
                || verbName.Contains("OneUse");
            bool reloadable = HasCompKeyword(def, "Reloadable")
                || HasCompKeyword(def, "Charged")
                || (verb != null && (verb.consumeFuelPerShot > 0f
                    || verb.consumeFuelPerBurst > 0f));
            bool conditional = HasCompKeyword(def, "Ability")
                || HasCompKeyword(def, "Targeter")
                || (verb != null && (verb.onlyManualCast
                    || verb.ForcedMissRadius > 0f
                    || verb.targetParams?.canTargetLocations == true))
                || (projectile != null
                    && (projectile.damageDef == null
                            && (verb == null || verb.beamDamageDef == null)
                        || projectile.spawnsThingDef != null
                        || projectile.spawnsPawnKind != null));
            if (verb != null && (verb.verbClass == null
                || !typeof(Verb_Shoot).IsAssignableFrom(verb.verbClass)))
            {
                conditional = true;
            }
            return new HuntingWeaponMetadata(def.IsRangedWeapon,
                hasProjectile, range, explosive, throwable, launcher, singleUse,
                reloadable, conditional);
        }

        private static VerbProperties? RangedVerb(ThingDef def)
        {
            if (def.Verbs == null)
            {
                return null;
            }
            foreach (VerbProperties verb in def.Verbs)
            {
                if (verb?.defaultProjectile?.projectile != null)
                {
                    return verb;
                }
            }
            foreach (VerbProperties verb in def.Verbs)
            {
                if (verb != null && verb.Ranged)
                {
                    return verb;
                }
            }
            return null;
        }

        private static bool HasCompKeyword(ThingDef def, string keyword)
        {
            if (def.comps == null)
            {
                return false;
            }
            foreach (CompProperties comp in def.comps)
            {
                if (comp == null)
                {
                    continue;
                }
                Type? type = comp.GetType();
                while (type != null && type != typeof(object))
                {
                    if (type.Name.IndexOf(keyword,
                            StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return true;
                    }
                    type = type.BaseType;
                }
            }
            return false;
        }

        private static bool HasTagContaining(IEnumerable<string>? tags,
            string keyword)
        {
            return HasTagListContaining(tags, keyword);
        }

        private static bool HasTagListContaining(IEnumerable<string>? tags,
            string keyword)
        {
            if (tags == null)
            {
                return false;
            }
            foreach (string tag in tags)
            {
                if (!string.IsNullOrEmpty(tag) && tag.IndexOf(keyword,
                        StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }
            return false;
        }

        private static bool HasCategoryContaining(
            IEnumerable<ThingCategoryDef>? categories, string keyword)
        {
            if (categories == null)
            {
                return false;
            }
            foreach (ThingCategoryDef category in categories)
            {
                if (category?.defName != null && category.defName.IndexOf(keyword,
                        StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }
            return false;
        }

        private static bool HasNameContaining(ThingDef def, string keyword)
        {
            return !string.IsNullOrEmpty(def.defName)
                && def.defName.IndexOf(keyword,
                    StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
