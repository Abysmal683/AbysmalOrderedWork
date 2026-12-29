using System.Collections.Generic;

namespace AbysmalOrderedWork.Core
{
    /// <summary>
    /// Pure id reference cleanup for equipment set assignment lists owned by a
    /// save (pawn Mandatory/Emergency/Principal role lists).
    /// </summary>
    public static class EquipmentSetReferenceRules
    {
        public static bool RemoveSetId(IList<string>? ids, string? setId)
        {
            string target = (setId ?? "").Trim();
            if (ids == null || target.Length == 0)
            {
                return false;
            }
            bool removed = false;
            for (int index = ids.Count - 1; index >= 0; index--)
            {
                if (string.Equals((ids[index] ?? "").Trim(), target,
                    System.StringComparison.Ordinal))
                {
                    ids.RemoveAt(index);
                    removed = true;
                }
            }
            return removed;
        }
    }
}
