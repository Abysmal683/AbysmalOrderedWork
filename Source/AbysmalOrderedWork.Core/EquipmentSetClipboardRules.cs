using System.Collections.Generic;

namespace AbysmalOrderedWork.Core
{
    /// <summary>
    /// Clipboard snapshot of a pawn's assigned equipment set ids in role order.
    /// Only role lists and order are captured; WorkType assignments, set
    /// definitions, local library contents and inventory overrides are out of scope.
    /// </summary>
    public sealed class EquipmentSetClipboardSnapshot
    {
        public List<string> Mandatory { get; set; } = new List<string>();
        public List<string> Emergency { get; set; } = new List<string>();
        public List<string> Principal { get; set; } = new List<string>();
    }

    /// <summary>Resolved replacement lists after filtering missing local set ids.</summary>
    public sealed class EquipmentSetClipboardApplyResult
    {
        public List<string> Mandatory { get; set; } = new List<string>();
        public List<string> Emergency { get; set; } = new List<string>();
        public List<string> Principal { get; set; } = new List<string>();
        public int OmittedCount { get; set; }
    }

    /// <summary>
    /// Pure clipboard rules for pawn equipment role assignment lists
    /// (Mandatory, Emergency, Principal). Capture preserves order and normalizes
    /// ids; filter and replace resolve only ids still present in the local set list,
    /// skip missing/dangling ids and report how many were omitted. An empty
    /// snapshot role list clears the matching target role list on replace.
    /// </summary>
    public static class EquipmentSetClipboardRules
    {
        public static EquipmentSetClipboardSnapshot Capture(
            IEnumerable<string>? mandatory,
            IEnumerable<string>? emergency,
            IEnumerable<string>? principal)
        {
            return new EquipmentSetClipboardSnapshot
            {
                Mandatory = EquipmentAssignmentRules.NormalizeSetIds(mandatory),
                Emergency = EquipmentAssignmentRules.NormalizeSetIds(emergency),
                Principal = EquipmentAssignmentRules.NormalizeSetIds(principal)
            };
        }

        public static EquipmentSetClipboardApplyResult Filter(
            EquipmentSetClipboardSnapshot? snapshot,
            IEnumerable<string>? existingSetIds)
        {
            EquipmentSetClipboardApplyResult result = new EquipmentSetClipboardApplyResult();
            if (snapshot == null)
            {
                return result;
            }
            HashSet<string> existing = new HashSet<string>(
                EquipmentAssignmentRules.NormalizeSetIds(existingSetIds),
                System.StringComparer.Ordinal);
            int omitted = 0;
            result.Mandatory = ResolveList(snapshot.Mandatory, existing, ref omitted);
            result.Emergency = ResolveList(snapshot.Emergency, existing, ref omitted);
            result.Principal = ResolveList(snapshot.Principal, existing, ref omitted);
            result.OmittedCount = omitted;
            return result;
        }

        public static int Replace(
            IList<string>? mandatory,
            IList<string>? emergency,
            IList<string>? principal,
            EquipmentSetClipboardSnapshot? snapshot,
            IEnumerable<string>? existingSetIds)
        {
            if (snapshot == null)
            {
                return 0;
            }
            EquipmentSetClipboardApplyResult resolved = Filter(snapshot, existingSetIds);
            Apply(mandatory, resolved.Mandatory);
            Apply(emergency, resolved.Emergency);
            Apply(principal, resolved.Principal);
            return resolved.OmittedCount;
        }

        private static List<string> ResolveList(
            IEnumerable<string>? ids,
            HashSet<string> existing,
            ref int omitted)
        {
            List<string> result = new List<string>();
            foreach (string id in EquipmentAssignmentRules.NormalizeSetIds(ids))
            {
                if (existing.Contains(id))
                {
                    result.Add(id);
                }
                else
                {
                    omitted++;
                }
            }
            return result;
        }

        private static void Apply(IList<string>? target, List<string> values)
        {
            if (target == null)
            {
                return;
            }
            target.Clear();
            foreach (string value in values)
            {
                target.Add(value);
            }
        }
    }
}
