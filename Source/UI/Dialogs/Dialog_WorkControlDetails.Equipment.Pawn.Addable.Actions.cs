using System.Collections.Generic;
using AbysmalOrderedWork.Data;
using AbysmalOrderedWork.Localization;
using AbysmalOrderedWork.Services;
using AbysmalOrderedWork.UI.Layout;
using RimWorld;
using Verse;
using Verse.AI;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI
{
    public partial class Dialog_WorkControlDetails
    {
        private void AddCandidate(Thing copy, AddableCandidate candidate)
        {
            if (!IsAddableThingAvailable(copy))
            {
                equipmentAddCandidates = null;
                Messages.Message(T("AbysmalOrderedWork.Equipment.CopyUnavailable",
                    "That copy is no longer available."), MessageTypeDefOf.RejectInput, false);
                return;
            }
            if (copy.IsForbidden(pawn))
            {
                copy.SetForbidden(false, false);
            }

            bool queued;
            if (addableMode == AddableMode.Primary && copy is ThingWithComps equipment)
            {
                queued = EquipmentExecutionService.EquipPrimaryNow(pawn, equipment, UiKeyBindings.QueueOrder,
                    lockAfterEquip: true);
            }
            else if (addableMode == AddableMode.Inventory && copy.stackCount > 1)
            {
                Find.WindowStack.Add(new Dialog_Slider(
                    amount => string.Format(
                        T("AbysmalOrderedWork.Equipment.TakeXTitle", "Take {0} x {1}"),
                        amount, copy.LabelCap),
                    1, copy.stackCount,
                    amount => CompleteInventoryTake(copy, candidate, amount),
                    copy.stackCount, 1f));
                return;
            }
            else if (addableMode == AddableMode.Inventory)
            {
                queued = EquipmentExecutionService.TakeInventoryNow(pawn, copy, 1,
                    UiKeyBindings.QueueOrder);
            }
            else if (copy is Apparel apparel)
            {
                queued = EquipmentExecutionService.EquipApparelNow(pawn, apparel);
            }
            else
            {
                queued = false;
            }

            FinishAdd(candidate, queued);
        }

        private void CompleteInventoryTake(Thing copy, AddableCandidate candidate,
            int amount)
        {
            bool queued = EquipmentExecutionService.TakeInventoryNow(pawn, copy,
                amount, UiKeyBindings.QueueOrder);
            FinishAdd(candidate, queued);
        }

        private void FinishAdd(AddableCandidate candidate, bool queued)
        {
            if (!queued)
            {
                Messages.Message(T("AbysmalOrderedWork.Equipment.EquipDirectFailed",
                    "Could not queue the equipment job."), MessageTypeDefOf.RejectInput, false);
                return;
            }
            equipmentAddCandidates = null;
            Messages.Message(string.Format(T("AbysmalOrderedWork.Equipment.EquipDirectQueued",
                "Queued {0}."), candidate.Label), MessageTypeDefOf.TaskCompletion, false);
        }

        private void OpenAddableMenu(Thing copy)
        {
            List<FloatMenuOption> options = new List<FloatMenuOption>();
            Thing? container = EquipmentStockService.ContainerThing(copy);
            if (container is Pawn || container is Corpse)
            {
                container = null;
            }
            Thing goTarget = container != null && container.Spawned ? container : copy;
            if (goTarget.Spawned)
            {
                options.Add(new FloatMenuOption(
                    T("AbysmalOrderedWork.Equipment.SearchItem", "Search item"),
                    delegate
                    {
                        Find.CameraDriver?.JumpToCurrentMapLoc(goTarget.PositionHeld);
                        Find.Selector.ClearSelection();
                        Find.Selector.Select(copy.Spawned ? copy : goTarget, true, false);
                    }));
            }
            options.Add(new FloatMenuOption(
                T("AbysmalOrderedWork.Equipment.InfoCard", "Info card"),
                delegate { Find.WindowStack.Add(new Dialog_InfoCard(copy, null)); }));
            CompUsable? usable = copy.TryGetComp<CompUsable>();
            if (usable != null)
            {
                options.Add(new FloatMenuOption(T("AbysmalOrderedWork.Equipment.Use", "Use"), delegate
                {
                    if (!usable.CanBeUsedBy(pawn, true, true).Accepted)
                    {
                        Messages.Message(T("AbysmalOrderedWork.Equipment.UseFailed",
                            "Could not use that item."), MessageTypeDefOf.RejectInput, false);
                        return;
                    }
                    usable.TryStartUseJob(pawn, usable.GetExtraTarget(pawn), true);
                }));
            }
            else if (copy.def.IsIngestible)
            {
                options.Add(new FloatMenuOption(T("AbysmalOrderedWork.Equipment.Consume", "Consume"), delegate
                {
                    Job job = JobMaker.MakeJob(JobDefOf.Ingest, copy);
                    pawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
                }));
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }
    }
}
