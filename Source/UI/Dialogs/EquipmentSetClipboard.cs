using System.Collections.Generic;
using AbysmalOrderedWork.Core;

namespace AbysmalOrderedWork.UI
{
    /// <summary>
    /// Session-only clipboard for a pawn's assigned equipment set ids in role
    /// order (Mandatory, Emergency, Principal). Stores only the resolved ids and
    /// the source label; never persists and never retains a pawn/thing.
    /// </summary>
    internal static class EquipmentSetClipboard
    {
        private static EquipmentSetClipboardSnapshot? snapshot;
        private static string sourceLabel = "";

        internal static bool HasValue => snapshot != null;
        internal static string SourceLabel => sourceLabel;
        internal static EquipmentSetClipboardSnapshot? Snapshot => snapshot;

        internal static int Copy(
            string label,
            IEnumerable<string>? mandatory,
            IEnumerable<string>? emergency,
            IEnumerable<string>? principal,
            IEnumerable<string>? existingSetIds)
        {
            EquipmentSetClipboardSnapshot captured =
                EquipmentSetClipboardRules.Capture(mandatory, emergency, principal);
            EquipmentSetClipboardApplyResult resolved =
                EquipmentSetClipboardRules.Filter(captured, existingSetIds);
            snapshot = new EquipmentSetClipboardSnapshot
            {
                Mandatory = new List<string>(resolved.Mandatory),
                Emergency = new List<string>(resolved.Emergency),
                Principal = new List<string>(resolved.Principal)
            };
            sourceLabel = label ?? "";
            return resolved.OmittedCount;
        }

        internal static int Paste(
            IList<string>? mandatory,
            IList<string>? emergency,
            IList<string>? principal,
            IEnumerable<string>? existingSetIds)
        {
            if (snapshot == null)
            {
                return -1;
            }
            return EquipmentSetClipboardRules.Replace(
                mandatory, emergency, principal, snapshot, existingSetIds);
        }
    }
}
