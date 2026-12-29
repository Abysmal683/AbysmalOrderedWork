using System;
using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.Data;
using AbysmalOrderedWork.Services;
using RimWorld;
using Verse;

namespace AbysmalOrderedWork.UI
{
    internal static partial class WorkControlRows
    {
        private static void OpenWorkCopyPasteMenu(Pawn pawn)
        {
            List<FloatMenuOption> options = new List<FloatMenuOption>
            {
                new FloatMenuOption(AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.CopyWorkTypes", "Copy WorkTypes"),
                    delegate { CopyForMenu(pawn, true, false); }),
                new FloatMenuOption(AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.CopyGivers", "Copy givers"),
                    delegate { CopyForMenu(pawn, false, true); }),
                new FloatMenuOption(AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.CopyBoth", "Copy WorkTypes + givers"),
                    delegate { CopyForMenu(pawn, true, true); })
            };
            List<Pawn> targets = PasteTargets(pawn);
            string destination = targets.Count == 1
                ? targets[0].LabelShort
                : string.Format(AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.WorkControl.PastePawnCount",
                    "{0} pawns"), targets.Count);
            if (WorkClipboard.HasWorkTypes)
            {
                options.Add(new FloatMenuOption(
                    string.Format(AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.WorkControl.PasteClipboard",
                        "Replace clipboard from {0} to {1}"), WorkClipboard.SourceLabel, destination),
                    delegate { PasteForMenu(pawn, targets, true, false); }));
            }
            if (WorkClipboard.HasGivers)
            {
                options.Add(new FloatMenuOption(
                    string.Format(AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.WorkControl.PasteGivers",
                        "Replace givers from {0} to {1}"), WorkClipboard.SourceLabel, destination),
                    delegate { PasteForMenu(pawn, targets, false, true); }));
            }
            if (WorkClipboard.HasWorkTypes && WorkClipboard.HasGivers)
            {
                options.Add(new FloatMenuOption(
                    string.Format(AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.WorkControl.PasteBoth",
                        "Replace WorkTypes + givers from {0} to {1}"),
                        WorkClipboard.SourceLabel, destination),
                    delegate { PasteForMenu(pawn, targets, true, true); }));
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private static List<Pawn> PasteTargets(Pawn clicked)
        {
            List<Pawn> selected = WorkControlInteraction.GetSelectedColonists();
            if (selected.Count >= 2 && selected.Contains(clicked))
            {
                return selected.Distinct().ToList();
            }
            return new List<Pawn> { clicked };
        }

        private static void CopyForMenu(Pawn source, bool workTypes, bool givers)
        {
            if (workTypes && givers)
            {
                WorkClipboard.CopyBoth(source);
            }
            else if (givers)
            {
                WorkClipboard.CopyGivers(source);
            }
            else
            {
                WorkClipboard.CopyWorkTypes(source);
            }
            Messages.Message(string.Format(
                AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.WorkControl.WorkCopied", "Work clipboard copied from {0}."),
                source.LabelShort), MessageTypeDefOf.TaskCompletion, false);
        }

        private static void PasteForMenu(Pawn clicked, List<Pawn> targets,
            bool workTypes, bool givers)
        {
            int applied = 0;
            Pawn? lastApplied = null;
            foreach (Pawn target in targets)
            {
                bool changed = false;
                if (workTypes)
                {
                    List<string>? paste = WorkClipboard.BuildPasteWorkTypes(target);
                    if (paste != null && paste.Count > 0)
                    {
                        WorkOrderService.SaveAndApply(target, paste);
                        changed = true;
                    }
                }
                if (givers)
                {
                    int count = WorkClipboard.PasteGivers(target,
                        WorkOrderService.GetOrder(target));
                    changed |= count > 0;
                }
                if (changed)
                {
                    applied++;
                    lastApplied = target;
                }
            }
            if (applied == 0)
            {
                Messages.Message(AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.WorkControl.PasteCompatibleNone",
                    "No compatible WorkTypes to replace."), MessageTypeDefOf.RejectInput, false);
                return;
            }
            string destination = applied == 1 && lastApplied != null
                ? lastApplied.LabelShort
                : string.Format(AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.WorkControl.PastePawnCount",
                    "{0} pawns"), applied);
            Messages.Message(string.Format(
                AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.WorkControl.WorkPasted",
                    "Replaced work clipboard from {0} to {1}."),
                WorkClipboard.SourceLabel, destination),
                MessageTypeDefOf.TaskCompletion, false);
        }
    }
}
