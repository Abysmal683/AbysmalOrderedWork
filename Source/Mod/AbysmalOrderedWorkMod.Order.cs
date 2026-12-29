using AbysmalOrderedWork.Config;
using Verse;

namespace AbysmalOrderedWork
{
    public partial class AbysmalOrderedWorkMod : Mod
    {
        private void PersistLivePending()
        {
            if (Settings == null || string.IsNullOrEmpty(activeProfileName))
            {
                return;
            }
            WorkConfigProfile captured = WorkConfigProfileBuilder.Capture(Settings, activeProfileName);
            WorkConfigStore.SavePending(captured);
        }
    }
}