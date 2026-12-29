namespace AbysmalOrderedWork.Core
{
    /// <summary>
    /// Pure decision rules for keeping the pawn detail window in sync with the
    /// game's world selection. RimWorld selector access stays in the UI adapter.
    /// </summary>
    public static class DetailSelectionSyncRules
    {
        /// <summary>
        /// True when the detail window should switch to the world-selected pawn:
        /// exactly one selected object, it is a pawn, it is an eligible colonist
        /// (spawned, free and alive) and it differs from the current pawn.
        /// <paramref name="syncSuppressed"/> suppresses following while the detail
        /// window pushes its own selection to the world selector.
        /// </summary>
        public static bool ShouldFollowSelection(bool syncSuppressed, int selectedCount,
            bool selectedIsPawn, bool selectedIsEligibleColonist,
            bool selectedIsCurrentPawn)
        {
            return !syncSuppressed
                && selectedCount == 1
                && selectedIsPawn
                && selectedIsEligibleColonist
                && !selectedIsCurrentPawn;
        }
    }
}
