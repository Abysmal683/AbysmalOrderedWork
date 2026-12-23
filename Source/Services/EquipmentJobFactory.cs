using System.Collections.Generic;
using OrderedWork.Core;
using OrderedWork.Jobs;
using RimWorld;
using Verse;
using Verse.AI;

namespace OrderedWork.Services
{
    /// <summary>
    /// Creates concrete RimWorld jobs from a single place. Planning and scheduling
    /// stay outside so the same intent cannot acquire a different JobDef in two
    /// code paths.
    /// </summary>
    internal static class EquipmentJobFactory
    {
        internal const int AutonomousEquipCount = -9999;
        internal static Job Intent()
        {
            return JobMaker.MakeJob(EquipmentJobDefs.Intent);
        }

        internal static Job Wear(Apparel apparel, bool fromInventory, bool store)
        {
            return JobMaker.MakeJob(
                EquipmentJobDefs.ForSource(fromInventory, store), apparel);
        }

        /// <summary>
        /// Wear job for an apparel held by a building that owns inventory
        /// (IApparelSource: outfit stands, DLC/mod containers). The job targets
        /// the apparel inside the container plus the container building, as
        /// vanilla JobDriver_Wear does with its ApparelSource target.
        /// </summary>
        internal static Job WearFromContainer(Apparel apparel, Thing container,
            bool store)
        {
            return JobMaker.MakeJob(EquipmentJobDefs.ForOutfitStand(store),
                apparel, container);
        }

        internal static Job Equip(ThingWithComps weapon, bool fromInventory,
            bool autonomous = false)
        {
            Job job = JobMaker.MakeJob(
                fromInventory ? EquipmentJobDefs.EquipFromInventory : JobDefOf.Equip,
                weapon);
            if (autonomous)
            {
                job.count = AutonomousEquipCount;
            }
            return job;
        }

        internal static Job TakeInventory(Thing thing, int count)
        {
            Job job = JobMaker.MakeJob(JobDefOf.TakeCountToInventory, thing);
            job.count = count;
            return job;
        }

        internal static Job TakeFromContainer(Thing thing, Thing container, int count)
        {
            Job job = JobMaker.MakeJob(EquipmentJobDefs.TakeFromContainer,
                thing, container);
            job.count = count;
            return job;
        }

        internal static Job TakeStack(Thing thing, int count)
        {
            Job job = JobMaker.MakeJob(JobDefOf.TakeInventory, thing);
            job.count = count;
            return job;
        }

        /// <summary>
        /// Take job that matches the physical source: vanilla TakeInventory for
        /// spawned items (ground, stockpiles and shelves keep items spawned) or
        /// the container take job for items held by a building ThingOwner.
        /// </summary>
        internal static Job TakeJob(Thing thing, int count)
        {
            Thing? container = EquipmentStockService.ContainerThing(thing);
            return container != null
                ? TakeFromContainer(thing, container, count)
                : TakeStack(thing, count);
        }

        /// <summary>
        /// Appends the vanilla-consistent equip sequence: a single vanilla Equip
        /// job for spawned weapons and Building_OutfitStand (JobDriver_Equip
        /// reserves the stand and removes the held weapon), or take then equip
        /// from inventory for any other ThingOwner container.
        /// </summary>
        internal static void AddEquipJobs(List<Job> jobs, ThingWithComps equipment,
            bool autonomous)
        {
            Thing? container = EquipmentStockService.ContainerThing(equipment);
            EquipmentItemSource source = EquipmentContainerRules.Classify(
                equipment.Spawned,
                equipment.ParentHolder is Pawn_InventoryTracker,
                container is IApparelSource,
                container is Building_OutfitStand);
            if (EquipmentContainerRules.NeedsTakeStepBeforeEquip(source))
            {
                jobs.Add(TakeJob(equipment, equipment.stackCount < 1 ? 1 : equipment.stackCount));
                jobs.Add(Equip(equipment, fromInventory: true, autonomous: autonomous));
                return;
            }
            jobs.Add(Equip(equipment, source == EquipmentItemSource.Inventory,
                autonomous));
        }

        internal static Job RemoveWorn(Apparel apparel)
        {
            return JobMaker.MakeJob(JobDefOf.RemoveApparel, apparel);
        }

        internal static Job DropPrimary(ThingWithComps primary)
        {
            return JobMaker.MakeJob(JobDefOf.DropEquipment, primary);
        }

        internal static Job CleanInventory(IReadOnlyList<Thing> items,
            IntVec3? dropCell = null)
        {
            Job job = JobMaker.MakeJob(EquipmentJobDefs.CleanInventory);
            job.targetQueueA = new List<LocalTargetInfo>();
            foreach (Thing item in items)
            {
                job.targetQueueA.Add(new LocalTargetInfo(item));
            }
            if (dropCell.HasValue && dropCell.Value.IsValid)
            {
                job.targetB = new LocalTargetInfo(dropCell.Value);
            }
            return job;
        }

    }
}
