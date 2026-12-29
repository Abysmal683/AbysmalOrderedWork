using System.Collections.Generic;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Jobs;
using RimWorld;
using Verse;
using Verse.AI;

namespace AbysmalOrderedWork.Services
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
        /// Vanilla Wear job for an apparel held by an IApparelSource building
        /// (Building_OutfitStand, Building_KidOutfitStand and DLC/mod sources).
        /// Vanilla JobDriver_Wear reserves the apparel's ParentHolder, walks to
        /// its InteractionCell, removes the piece through
        /// IApparelSource.RemoveApparel and wears it with vanilla replacement
        /// (replaced apparel drops on the ground; it is never swapped onto the
        /// stand). This is the same job shape as Building_OutfitStand's own
        /// "Wear" float menu option.
        /// </summary>
        internal static Job WearFromApparelSource(Apparel apparel)
        {
            return JobMaker.MakeJob(JobDefOf.Wear, apparel);
        }

        /// <summary>
        /// Shared apparel source job shape: vanilla Wear for IApparelSource
        /// buildings, take-to-inventory plus inventory Wear for generic
        /// ThingOwner containers, Abysmal Ordered Work inventory/ground wear otherwise.
        /// </summary>
        internal static List<Job> WearJobsForSource(Apparel apparel,
            EquipmentItemSource source, Thing? container, bool store)
        {
            List<Job> jobs = new List<Job>();
            AddWearJobs(jobs, apparel, source, container, store);
            return jobs;
        }

        internal static void AddWearJobs(List<Job> jobs, Apparel apparel,
            EquipmentItemSource source, Thing? container, bool store)
        {
            if (EquipmentContainerRules.UsesVanillaWearJob(source))
            {
                jobs.Add(WearFromApparelSource(apparel));
                return;
            }
            if (EquipmentContainerRules.NeedsTakeStepBeforeWear(source)
                && container != null)
            {
                jobs.Add(TakeFromContainer(apparel, container,
                    apparel.stackCount < 1 ? 1 : apparel.stackCount));
                jobs.Add(Wear(apparel, fromInventory: true, store));
                return;
            }
            jobs.Add(Wear(apparel, source == EquipmentItemSource.Inventory, store));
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
            EquipmentItemSource source = EquipmentStockService.ClassifySource(
                thing, out Thing? container);
            return EquipmentContainerRules.IsHeldSource(source) && container != null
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
            EquipmentItemSource source = EquipmentStockService.ClassifySource(
                equipment, out _);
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
