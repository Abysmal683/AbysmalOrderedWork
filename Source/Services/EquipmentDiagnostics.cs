namespace AbysmalOrderedWork.Services
{
    /// <summary>
    /// Equipment logging scopes: Summary (actionable lifecycle events, default),
    /// Search (anchor/search decision summaries) and Verbose (PreWork/PostWork/
    /// Autonomy diagnostics, candidate probes, per-pawn skips, plan traces).
    /// </summary>
    internal static class EquipmentDiagnostics
    {
        private const AbysmalOrderedWorkLogCategory SummaryCategory =
            AbysmalOrderedWorkLogCategory.Equipment;
        private const AbysmalOrderedWorkLogCategory SearchCategory =
            AbysmalOrderedWorkLogCategory.EquipmentSearch;
        private const AbysmalOrderedWorkLogCategory VerboseCategory =
            AbysmalOrderedWorkLogCategory.EquipmentVerbose;

        internal static bool SummaryEnabled =>
            AbysmalOrderedWorkMod.IsLogEnabled(SummaryCategory);

        internal static bool SearchEnabled =>
            AbysmalOrderedWorkMod.IsLogEnabled(SearchCategory);

        internal static bool VerboseEnabled =>
            AbysmalOrderedWorkMod.IsLogEnabled(VerboseCategory);

        internal static void Summary(string message)
        {
            AbysmalOrderedWorkMod.DebugLog(message, SummaryCategory);
        }

        internal static void Search(string message)
        {
            AbysmalOrderedWorkMod.DebugLog(message, SearchCategory);
        }

        internal static void Verbose(string message)
        {
            AbysmalOrderedWorkMod.DebugLog(message, VerboseCategory);
        }

        /// <summary>
        /// Compatibility entry point for legacy call sites. New call sites use
        /// Summary/Search/Verbose explicitly so the scope is never ambiguous.
        /// Legacy trace tags route to verbose inside AbysmalOrderedWorkMod.DebugLog.
        /// </summary>
        internal static void Log(string message)
        {
            AbysmalOrderedWorkMod.DebugLog(message, SummaryCategory);
        }
    }
}
