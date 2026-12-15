using System;
using System.Collections.Generic;
using System.Linq;
using OrderedWork.Core;
using OrderedWork.Data;

namespace OrderedWork.Services
{
    /// <summary>
    /// Single translation from persisted pawn overrides to the pure resolver model.
    /// UI badges and execution must use this path so they cannot diverge.
    /// </summary>
    internal static class EquipmentOverridesMapper
    {
        internal const string InventoryGroupKind = EquipmentAssignmentRules.InventoryGroupKind;
        internal const string InventoryGroupAddKind =
            EquipmentAssignmentRules.InventoryGroupAddKind;
        internal const string InventoryGroupRemoveKind =
            EquipmentAssignmentRules.InventoryGroupRemoveKind;
        internal const string InventoryGroupOrderKind =
            EquipmentAssignmentRules.InventoryGroupOrderKind;

        public static EquipmentOverrides Build(PawnWorkOrder? entry)
        {
            EquipmentOverrides result = new EquipmentOverrides();
            if (entry?.equipmentOverrides == null)
            {
                return result;
            }

            Dictionary<string, List<(int Index, string DefName)>> orderRecords =
                new Dictionary<string, List<(int Index, string DefName)>>(StringComparer.Ordinal);
            foreach (PawnEquipmentOverride value in entry.equipmentOverrides)
            {
                if (value == null)
                {
                    continue;
                }

                string kind = (value.kind ?? "").Trim();
                string defName = (value.defName ?? "").Trim();
                string groupId = (value.groupId ?? "").Trim();
                string bodyDefName = (value.bodyDefName ?? "").Trim();
                string bodyPartGroupDefName = (value.bodyPartGroupDefName ?? "").Trim();
                string apparelLayerDefName = (value.apparelLayerDefName ?? "").Trim();
                if (!EquipmentAssignmentRules.IsValidOverride(
                    kind,
                    bodyDefName,
                    bodyPartGroupDefName,
                    apparelLayerDefName,
                    defName,
                    groupId))
                {
                    continue;
                }

                switch (kind)
                {
                    case "forced_apparel":
                        result.ForcedApparel[new ApparelSlotKey(
                            bodyDefName,
                            bodyPartGroupDefName,
                            apparelLayerDefName)] = defName;
                        break;
                    case "primary_equipment":
                        result.PrimaryEquipmentDefName = defName;
                        break;
                    case InventoryGroupKind:
                        result.InventoryGroups[groupId] = value.count;
                        break;
                    case InventoryGroupAddKind:
                        AddGroupDef(result.InventoryGroupAdded, groupId, defName);
                        break;
                    case InventoryGroupRemoveKind:
                        AddGroupDef(result.InventoryGroupRemoved, groupId, defName);
                        break;
                    case InventoryGroupOrderKind:
                        if (!orderRecords.TryGetValue(groupId, out List<(int Index, string DefName)>? records)
                            || records == null)
                        {
                            records = new List<(int Index, string DefName)>();
                            orderRecords[groupId] = records;
                        }
                        records.Add((value.count, defName));
                        break;
                }
            }

            foreach (KeyValuePair<string, List<(int Index, string DefName)>> pair in orderRecords)
            {
                result.InventoryGroupOrder[pair.Key] = pair.Value
                    .OrderBy(item => item.Index)
                    .Select(item => item.DefName)
                    .Distinct(StringComparer.Ordinal)
                    .ToList();
            }

            return result;
        }

        private static void AddGroupDef(Dictionary<string, List<string>> map,
            string groupId, string defName)
        {
            if (string.IsNullOrWhiteSpace(groupId) || string.IsNullOrWhiteSpace(defName))
            {
                return;
            }
            if (!map.TryGetValue(groupId, out List<string>? values) || values == null)
            {
                values = new List<string>();
                map[groupId] = values;
            }
            if (!values.Contains(defName))
            {
                values.Add(defName);
            }
        }
    }
}
