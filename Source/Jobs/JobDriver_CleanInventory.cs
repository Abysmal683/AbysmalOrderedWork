using System.Collections.Generic;
using OrderedWork.Services;
using Verse;
using Verse.AI;

namespace OrderedWork.Jobs
{
    /// <summary>
    /// Drops the selected surplus inventory stacks at the pawn's own cell,
    /// vanilla-style, with no travel and no destination reservation. Items that
    /// are no longer in inventory are skipped.
    /// </summary>
    internal sealed class JobDriver_CleanInventory : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return true;
        }

        public override void Notify_Starting()
        {
            base.Notify_Starting();
            if (pawn != null)
            {
                InventoryCleanupService.Revalidate(job, pawn);
            }
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            yield return Toils_General.Do(DropSelected);
        }

        private void DropSelected()
        {
            List<LocalTargetInfo>? targets = job.targetQueueA;
            if (targets == null || pawn.inventory?.innerContainer == null
                || pawn.Map == null)
            {
                EndJobWith(JobCondition.Incompletable);
                return;
            }
            foreach (LocalTargetInfo target in targets)
            {
                Thing thing = target.Thing;
                if (thing == null || thing.Destroyed
                    || !pawn.inventory.innerContainer.Contains(thing))
                {
                    continue;
                }
                pawn.inventory.innerContainer.TryDrop(thing, pawn.Position,
                    pawn.Map, ThingPlaceMode.Near, out _, null, null, false);
            }
        }
    }
}
