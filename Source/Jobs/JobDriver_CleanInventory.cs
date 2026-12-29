using System.Collections.Generic;
using AbysmalOrderedWork.Services;
using Verse;
using Verse.AI;

namespace AbysmalOrderedWork.Jobs
{
    /// <summary>
    /// Drops the selected surplus inventory stacks locally, either at the
    /// optional anchor station drop cell (targetB) or at the pawn's own cell,
    /// vanilla-style, with no storage routing and no destination reservation.
    /// Items that are no longer in inventory are skipped.
    /// </summary>
    internal sealed class JobDriver_CleanInventory : JobDriver
    {
        private const TargetIndex StationInd = TargetIndex.B;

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
            IntVec3 station = job.targetB.Cell;
            if (station.IsValid && station != pawn.Position)
            {
                yield return Toils_Goto.GotoCell(StationInd, PathEndMode.OnCell);
            }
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
            IntVec3 dropCell = job.targetB.Cell.IsValid
                ? job.targetB.Cell : pawn.Position;
            foreach (LocalTargetInfo target in targets)
            {
                Thing thing = target.Thing;
                if (thing == null || thing.Destroyed
                    || !pawn.inventory.innerContainer.Contains(thing))
                {
                    continue;
                }
                pawn.inventory.innerContainer.TryDrop(thing, dropCell,
                    pawn.Map, ThingPlaceMode.Near, out _, null, null, false);
            }
        }
    }
}
