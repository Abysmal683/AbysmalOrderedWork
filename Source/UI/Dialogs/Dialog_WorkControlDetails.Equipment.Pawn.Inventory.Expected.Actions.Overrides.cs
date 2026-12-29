using System;
using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Data;
using AbysmalOrderedWork.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace AbysmalOrderedWork.UI
{
    public partial class Dialog_WorkControlDetails
    {
        private bool MoveRequiredAlternative(PawnWorkOrder entry, string groupId,
            string defName, int targetIndex)
        {
            if (entry == null || string.IsNullOrWhiteSpace(groupId)
                || string.IsNullOrWhiteSpace(defName))
            {
                return false;
            }
            PawnInventoryGroup? custom = FindPawnInventoryGroup(entry, groupId);
            if (custom == null)
            {
                return false;
            }
            List<PawnInventoryAlternative> ordered = (custom.alternatives
                ?? new List<PawnInventoryAlternative>())
                .Where(value => value != null)
                .OrderBy(value => value.priority)
                .ToList();
            if (ordered.Count <= 1)
            {
                return false;
            }
            int source = ordered.FindIndex(value => string.Equals(value.defName,
                defName, StringComparison.Ordinal));
            if (source < 0)
            {
                return false;
            }
            if (!EquipmentInventoryViewRules.MoveItem(ordered, source, targetIndex))
            {
                return false;
            }
            for (int index = 0; index < ordered.Count; index++)
            {
                ordered[index].priority = index;
            }
            custom.alternatives = ordered;
            TouchEquipmentOverrides(entry);
            return true;
        }

        private bool RemoveRequiredAlternative(PawnWorkOrder? entry,
            ExpectedInventoryEntry selected, string defName)
        {
            if (entry == null || selected == null || selected.IsDraft
                || string.IsNullOrWhiteSpace(selected.GroupId)
                || string.IsNullOrWhiteSpace(defName))
            {
                return false;
            }
            // Only pawn-owned groups delete alternatives; tag/set lists use the
            // reversible pawn list overrides.
            if (FindPawnInventoryGroup(entry, selected.GroupId) == null)
            {
                return false;
            }
            RemovePawnInventoryAlternative(entry, selected.GroupId, defName);
            if (FindPawnInventoryGroup(entry, selected.GroupId) == null)
            {
                selectedRequiredGroupId = null;
                inventoryOverrideListMode = InventoryOverrideListMode.Global;
                requiredLocalDrag.Cancel();
            }
            return true;
        }

        private void RemoveInventoryGroupOverride(PawnWorkOrder entry, string groupId)
        {
            if (entry == null || string.IsNullOrWhiteSpace(groupId))
            {
                return;
            }
            entry.equipmentOverrides.RemoveAll(value => value != null
                && IsInventoryGroupOverrideKind(value.kind)
                && string.Equals(value.groupId, groupId, StringComparison.Ordinal));
            PawnInventoryGroup? custom = FindPawnInventoryGroup(entry, groupId);
            if (custom != null)
            {
                entry.inventoryGroups.Remove(custom);
                entry.inventoryOrder.RemoveAll(id => string.Equals(id, groupId,
                    StringComparison.Ordinal));
            }
            TouchEquipmentOverrides(entry);
            if (string.Equals(selectedRequiredGroupId, groupId, StringComparison.Ordinal))
            {
                selectedRequiredGroupId = null;
                inventoryOverrideListMode = InventoryOverrideListMode.Global;
                requiredLocalDrag.Cancel();
            }
        }

        private void TouchEquipmentOverrides(PawnWorkOrder entry)
        {
            entry.NormalizePolicy();
            entry.orderVersion++;
            equipmentPawnPlanCache = null;
            equipmentPawnPlanTick = -1;
            InvalidateAddableCache();
        }

        /// <summary>Quick unlock or removal of an Overrides-view row.</summary>
        private void UnlockRequiredRow(PawnWorkOrder? entry, RequiredOverrideRow data)
        {
            if (data == null)
            {
                return;
            }
            switch (data.Kind)
            {
                case RequiredOverrideRowKind.PrimaryLock:
                    if (entry != null)
                    {
                        PrimaryEquipmentPolicy.SetLocked(entry, null);
                        InventoriesChanged();
                    }
                    break;
                case RequiredOverrideRowKind.ForcedApparel:
                    if (data.Apparel != null)
                    {
                        pawn.outfits?.forcedHandler?.SetForced(data.Apparel, false);
                        InventoriesChanged();
                    }
                    break;
                case RequiredOverrideRowKind.CustomGroup:
                case RequiredOverrideRowKind.GroupOverride:
                    if (entry != null)
                    {
                        RemoveInventoryGroupOverride(entry, data.GroupId);
                    }
                    break;
            }
        }

        private void AddPawnInventoryAlternative(PawnWorkOrder entry, string groupId, string defName)
        {
            PawnInventoryGroup? group = FindPawnInventoryGroup(entry, groupId);
            if (group == null || string.IsNullOrWhiteSpace(defName))
            {
                return;
            }
            group.alternatives ??= new List<PawnInventoryAlternative>();
            if (group.alternatives.Any(value => value != null
                && string.Equals(value.defName, defName, StringComparison.Ordinal)))
            {
                return;
            }
            group.alternatives.Add(new PawnInventoryAlternative
            {
                defName = defName,
                priority = group.alternatives.Count
            });
            TouchEquipmentOverrides(entry);
        }

        private void RemovePawnInventoryAlternative(PawnWorkOrder entry, string groupId,
            string defName)
        {
            PawnInventoryGroup? group = FindPawnInventoryGroup(entry, groupId);
            if (group?.alternatives == null)
            {
                return;
            }
            group.alternatives.RemoveAll(value => value != null
                && string.Equals(value.defName, defName, StringComparison.Ordinal));
            if (group.alternatives.Count == 0)
            {
                entry.inventoryGroups.Remove(group);
                entry.inventoryOrder.RemoveAll(id => string.Equals(id, groupId,
                    StringComparison.Ordinal));
            }
            TouchEquipmentOverrides(entry);
            if (FindPawnInventoryGroup(entry, groupId) == null
                && string.Equals(selectedRequiredGroupId, groupId, StringComparison.Ordinal))
            {
                selectedRequiredGroupId = null;
                inventoryOverrideListMode = InventoryOverrideListMode.Global;
                requiredLocalDrag.Cancel();
            }
        }

        /// <summary>N21/N23: defs added to a group's alternative list for this pawn.</summary>
        private List<string> GroupAddedDefs(PawnWorkOrder? entry, string groupId)
        {
            List<string> result = new List<string>();
            if (entry?.equipmentOverrides == null || string.IsNullOrWhiteSpace(groupId))
            {
                return result;
            }
            foreach (PawnEquipmentOverride value in entry.equipmentOverrides)
            {
                if (value == null
                    || !string.Equals(value.kind,
                        EquipmentAssignmentRules.InventoryGroupAddKind,
                        StringComparison.Ordinal)
                    || !string.Equals(value.groupId, groupId, StringComparison.Ordinal)
                    || string.IsNullOrWhiteSpace(value.defName)
                    || result.Contains(value.defName))
                {
                    continue;
                }
                result.Add(value.defName);
            }
            return result;
        }

        /// <summary>N21/N23: defs removed from a group's alternative list for this pawn.</summary>
        private HashSet<string> GroupRemovedDefs(PawnWorkOrder? entry, string groupId)
        {
            HashSet<string> result = new HashSet<string>(StringComparer.Ordinal);
            if (entry?.equipmentOverrides == null || string.IsNullOrWhiteSpace(groupId))
            {
                return result;
            }
            foreach (PawnEquipmentOverride value in entry.equipmentOverrides)
            {
                if (value == null
                    || !string.Equals(value.kind,
                        EquipmentAssignmentRules.InventoryGroupRemoveKind,
                        StringComparison.Ordinal)
                    || !string.Equals(value.groupId, groupId, StringComparison.Ordinal)
                    || string.IsNullOrWhiteSpace(value.defName))
                {
                    continue;
                }
                result.Add(value.defName);
            }
            return result;
        }

        /// <summary>N25: persisted alternative order override for one tag/set group.</summary>
        private List<string> GroupOrderDefs(PawnWorkOrder? entry, string groupId)
        {
            List<string> result = new List<string>();
            if (entry?.equipmentOverrides == null || string.IsNullOrWhiteSpace(groupId))
            {
                return result;
            }
            List<PawnEquipmentOverride> records = entry.equipmentOverrides
                .Where(value => value != null
                    && string.Equals(value.kind,
                        EquipmentAssignmentRules.InventoryGroupOrderKind,
                        StringComparison.Ordinal)
                    && string.Equals(value.groupId, groupId, StringComparison.Ordinal)
                    && !string.IsNullOrWhiteSpace(value.defName))
                .OrderBy(value => value.count)
                .ToList();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (PawnEquipmentOverride value in records)
            {
                string defName = value.defName.Trim();
                if (seen.Add(defName))
                {
                    result.Add(defName);
                }
            }
            return result;
        }

        private void SetGroupOrderOverride(PawnWorkOrder? entry, string groupId,
            IReadOnlyList<string>? orderedDefs)
        {
            if (entry == null || string.IsNullOrWhiteSpace(groupId))
            {
                return;
            }
            entry.equipmentOverrides ??= new List<PawnEquipmentOverride>();
            int removed = entry.equipmentOverrides.RemoveAll(value => value != null
                && string.Equals(value.kind,
                    EquipmentAssignmentRules.InventoryGroupOrderKind,
                    StringComparison.Ordinal)
                && string.Equals(value.groupId, groupId, StringComparison.Ordinal));
            if (orderedDefs != null && orderedDefs.Count > 1)
            {
                HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
                int index = 0;
                foreach (string raw in orderedDefs)
                {
                    if (string.IsNullOrWhiteSpace(raw))
                    {
                        continue;
                    }
                    string defName = raw.Trim();
                    if (!seen.Add(defName))
                    {
                        continue;
                    }
                    entry.equipmentOverrides.Add(new PawnEquipmentOverride
                    {
                        kind = EquipmentAssignmentRules.InventoryGroupOrderKind,
                        groupId = groupId,
                        defName = defName,
                        count = index++
                    });
                }
            }
            else if (removed == 0)
            {
                return;
            }
            TouchEquipmentOverrides(entry);
        }

        private void SetRequiredTagGroupOrder(PawnWorkOrder entry, string groupId,
            InventoryGroup setGroup, List<string> orderedDefs)
        {
            if (entry == null || setGroup == null || orderedDefs == null
                || orderedDefs.Count <= 1)
            {
                SetGroupOrderOverride(entry, groupId, null);
                return;
            }
            List<string> natural = InventoryGroupOverrideRules
                .EffectiveAlternatives(setGroup.Alternatives,
                    GroupAddedDefs(entry, groupId), GroupRemovedDefs(entry, groupId), null)
                .Select(value => value.DefName)
                .ToList();
            bool same = natural.SequenceEqual(orderedDefs, StringComparer.Ordinal);
            SetGroupOrderOverride(entry, groupId, same ? null : orderedDefs);
        }

        /// <summary>
        /// Creates or removes one pawn-scoped list override record. The saved
        /// set/tag is never modified from the pawn workspace.
        /// </summary>
        private void SetGroupDefOverride(PawnWorkOrder entry, string kind, string groupId,
            string defName, bool present)
        {
            if (entry == null || string.IsNullOrWhiteSpace(groupId)
                || string.IsNullOrWhiteSpace(defName))
            {
                return;
            }
            entry.equipmentOverrides ??= new List<PawnEquipmentOverride>();
            int removed = entry.equipmentOverrides.RemoveAll(value => value != null
                && string.Equals(value.kind, kind, StringComparison.Ordinal)
                && string.Equals(value.groupId, groupId, StringComparison.Ordinal)
                && string.Equals(value.defName, defName, StringComparison.Ordinal));
            if (present)
            {
                entry.equipmentOverrides.Add(new PawnEquipmentOverride
                {
                    kind = kind,
                    groupId = groupId,
                    defName = defName
                });
            }
            else if (removed == 0)
            {
                return;
            }
            TouchEquipmentOverrides(entry);
        }

        private bool RemoveOrderRecordForDef(PawnWorkOrder entry, string groupId,
            string defName)
        {
            if (entry?.equipmentOverrides == null || string.IsNullOrWhiteSpace(groupId)
                || string.IsNullOrWhiteSpace(defName))
            {
                return false;
            }
            int removed = entry.equipmentOverrides.RemoveAll(value => value != null
                && string.Equals(value.kind,
                    EquipmentAssignmentRules.InventoryGroupOrderKind,
                    StringComparison.Ordinal)
                && string.Equals(value.groupId, groupId, StringComparison.Ordinal)
                && string.Equals(value.defName, defName, StringComparison.Ordinal));
            if (removed > 0)
            {
                TouchEquipmentOverrides(entry);
                return true;
            }
            return false;
        }

        private void SetRequiredGroupDefAdded(PawnWorkOrder entry, string groupId,
            string defName, bool added)
        {
            if (added && !string.IsNullOrWhiteSpace(defName))
            {
                // N25: adding an already-present base def is a no-op.
                InventoryGroup? setGroup = FindSetInventoryGroup(groupId, out _);
                if (setGroup != null
                    && (setGroup.Alternatives ?? new List<InventoryAlternative>())
                        .Any(value => value != null
                            && string.Equals(value.DefName?.Trim(), defName.Trim(),
                                StringComparison.Ordinal))
                    && !GroupRemovedDefs(entry, groupId).Contains(defName.Trim()))
                {
                    return;
                }
            }
            // N25: an added def always appends at the end of the Local list.
            RemoveOrderRecordForDef(entry, groupId, defName);
            SetGroupDefOverride(entry, EquipmentAssignmentRules.InventoryGroupAddKind,
                groupId, defName, added);
        }

        private void SetRequiredGroupDefRemoved(PawnWorkOrder entry, string groupId,
            string defName, bool removed)
        {
            // N25: re-adding a removed def appends it at the end of the list.
            if (!removed && !string.IsNullOrWhiteSpace(defName)
                && GroupRemovedDefs(entry, groupId).Contains(defName.Trim()))
            {
                InventoryGroup? setGroup = FindSetInventoryGroup(groupId, out _);
                if (setGroup != null)
                {
                    List<string> current = InventoryGroupOverrideRules
                        .EffectiveAlternatives(setGroup.Alternatives,
                            GroupAddedDefs(entry, groupId),
                            GroupRemovedDefs(entry, groupId),
                            GroupOrderDefs(entry, groupId))
                        .Select(value => value.DefName)
                        .ToList();
                    RemoveOrderRecordForDef(entry, groupId, defName);
                    SetGroupDefOverride(entry,
                        EquipmentAssignmentRules.InventoryGroupRemoveKind,
                        groupId, defName, false);
                    if (!current.Contains(defName.Trim()))
                    {
                        current.Add(defName.Trim());
                        SetRequiredTagGroupOrder(entry, groupId, setGroup, current);
                    }
                    return;
                }
            }
            // N25: a removed def leaves the order override so re-adding appends it.
            RemoveOrderRecordForDef(entry, groupId, defName);
            SetGroupDefOverride(entry, EquipmentAssignmentRules.InventoryGroupRemoveKind,
                groupId, defName, removed);
        }

    }
}
