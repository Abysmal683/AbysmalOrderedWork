namespace OrderedWork.Services
{
    /// <summary>
    /// Equipment logging scopes: Summary (actionable lifecycle events, default),
    /// Search (anchor/search decision summaries) and Verbose (PreWork/PostWork/
    /// Autonomy diagnostics, candidate probes, per-pawn skips, plan traces).
    /// </summary>
    internal static class EquipmentDiagnostics
    {
        private const OrderedWorkLogCategory SummaryCategory =
            OrderedWorkLogCategory.Equipment;
        private const OrderedWorkLogCategory SearchCategory =
            OrderedWorkLogCategory.EquipmentSearch;
        private const OrderedWorkLogCategory VerboseCategory =
            OrderedWorkLogCategory.EquipmentVerbose;

        internal static bool SummaryEnabled =>
            OrderedWorkMod.IsLogEnabled(SummaryCategory);

        internal static bool SearchEnabled =>
            OrderedWorkMod.IsLogEnabled(SearchCategory);

        internal static bool VerboseEnabled =>
            OrderedWorkMod.IsLogEnabled(VerboseCategory);

        internal static void Summary(string message)
        {
            OrderedWorkMod.DebugLog(message, SummaryCategory);
        }

        internal static void Search(string message)
        {
            OrderedWorkMod.DebugLog(message, SearchCategory);
        }

        internal static void Verbose(string message)
        {
            OrderedWorkMod.DebugLog(message, VerboseCategory);
        }

        /// <summary>
        /// Compatibility entry point for legacy call sites. New call sites use
        /// Summary/Search/Verbose explicitly so the scope is never ambiguous.
        /// Legacy trace tags route to verbose inside OrderedWorkMod.DebugLog.
        /// </summary>
        internal static void Log(string message)
        {
            OrderedWorkMod.DebugLog(message, SummaryCategory);
        }
    }
}
