using System.Collections.Generic;
using OrderedWork.Services;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace OrderedWork.Jobs
{
    /// <summary>
    /// Takes an item out of a building that owns a ThingOwner (outfit stand,
    /// bookcase, DLC/mod container). Mirrors the vanilla container extraction
    /// contract: the container building is reserved and used as the travel
    /// target, the item stays unspawned, and the building gates removal
    /// (IHaulSource.HaulSourceEnabled / IApparelSource.ApparelSourceEnabled).
    /// </summary>
    internal sealed class JobDriver_TakeFromContainer : JobDriver
    {
        private const TargetIndex ThingInd = TargetIndex.A;
        private const TargetIndex ContainerInd = TargetIndex.B;

        private Thing TargetThing => job.targetA.Thing;

        private Thing? Container => job.targetB.Thing;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            Thing? container = Container;
            return container != null && container.Spawned
                && container is IThingHolder
                && StillHeld()
                && RemovalEnabled(container)
                && pawn.Reserve(container, job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(ContainerInd);
            this.FailOn(() => !StillHeld());
            Thing? container = Container;
            PathEndMode pathEnd = container != null
                ? EquipmentStockService.ContainerPathEndMode(container)
                : PathEndMode.ClosestTouch;
            yield return Toils_Goto.GotoThing(ContainerInd, pathEnd)
                .FailOnDespawnedNullOrForbidden(ContainerInd);
            Toil take = Toils_General.Do(Take);
            yield return take;
        }

        private static bool RemovalEnabled(Thing container)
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

        private bool StillHeld()
        {
            Thing? target = TargetThing;
            return target != null && !target.Destroyed
                && Container is IThingHolder holder
                && holder.GetDirectlyHeldThings()?.Contains(target) == true;
        }

        private void Take()
        {
            Thing target = TargetThing;
            if (target == null || Container is not IThingHolder holder
                || !RemovalEnabled(Container!))
            {
                EndJobWith(JobCondition.Incompletable);
                return;
            }
            ThingOwner? owner = holder.GetDirectlyHeldThings();
            if (owner == null || !owner.Contains(target))
            {
                EndJobWith(JobCondition.Incompletable);
                return;
            }

            int count = Mathf.Clamp(job.count, 1, target.stackCount);
            Thing taken = count >= target.stackCount ? target : target.SplitOff(count);
            if (ReferenceEquals(taken, target))
            {
                owner.Remove(target);
            }
            if (pawn.inventory?.innerContainer?.TryAdd(taken) != true)
            {
                if (!ReferenceEquals(taken, target) && owner.Contains(target))
                {
                    target.TryAbsorbStack(taken, true);
                }
                EndJobWith(JobCondition.Incompletable);
                return;
            }
            pawn.pather?.StopDead();
        }
    }
}
