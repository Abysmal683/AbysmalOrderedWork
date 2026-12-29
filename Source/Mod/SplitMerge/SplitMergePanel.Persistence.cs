using AbysmalOrderedWork.Config;
using RimWorld;
using Verse;

namespace AbysmalOrderedWork
{
    internal sealed partial class SplitMergePanel
    {
        private void RevertMerge(string defName)
        {
            WorkConfigProfile? profile = LoadEditingProfile();
            WorkConfigProfile? reference = WorkConfigStore.LoadReference();
            if (profile == null || reference == null || !WorkConfigReconciler.RevertMerge(profile, reference, defName))
            {
                return;
            }
            host.CommitProfile(profile);
            Messages.Message(string.Format(AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.SplitMerge.MergeReverted",
                "Merge reverted for {0}."), defName), MessageTypeDefOf.TaskCompletion, false);
            mergePendingRevert = "";
        }

        private void RevertOrder(string defName)
        {
            WorkConfigProfile? profile = LoadEditingProfile();
            WorkConfigProfile? reference = WorkConfigStore.LoadReference();
            if (profile == null || reference == null || !WorkConfigReconciler.RevertOrder(profile, reference, defName))
            {
                return;
            }
            host.CommitProfile(profile);
            Messages.Message(string.Format(AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.SplitMerge.OrderReverted",
                "Giver order restored for {0}."), defName), MessageTypeDefOf.TaskCompletion, false);
            orderPendingRevert = "";
        }
    }
}