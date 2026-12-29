using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace AbysmalOrderedWork.Jobs
{
    public partial class JobDriver_WearFromInventory
    {
        /// <summary>
        /// Legacy IApparelSource wear defs (old saves) mirror vanilla
        /// JobDriver_Wear: remove through IApparelSource.RemoveApparel, keep
        /// the apparel in pawn inventory for the shared wear toils and stop the
        /// current path. New jobs use vanilla JobDefOf.Wear instead.
        /// </summary>
        private void TakeFromContainer()
        {
            Apparel? target = Apparel;
            IApparelSource? source = target?.ParentHolder as IApparelSource
                ?? job.targetB.Thing as IApparelSource;
            if (target == null || source is not IThingHolder holder)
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
            if (!source.RemoveApparel(target))
            {
                EndJobWith(JobCondition.Incompletable);
                return;
            }
            if (pawn.inventory?.innerContainer?.TryAdd(target) != true)
            {
                MakeRoomForTarget(target);
                if (pawn.inventory?.innerContainer?.TryAdd(target) != true)
                {
                    owner.TryAdd(target, false);
                    EndJobWith(JobCondition.Incompletable);
                    return;
                }
            }
            pawn.pather?.StopDead();
        }

        private void MakeRoomForTarget(Apparel target)
        {
            foreach (Apparel old in pawn.apparel.WornApparel.ToList())
            {
                if (ApparelUtility.CanWearTogether(target.def, old.def,
                    pawn.RaceProps.body))
                {
                    continue;
                }
                if (!job.playerForced && WearEligibility.IsForced(pawn, old))
                {
                    continue;
                }
                ReplaceOldApparel(old);
                if (pawn.jobs?.curJob != job)
                {
                    return;
                }
            }
        }
    }
}
