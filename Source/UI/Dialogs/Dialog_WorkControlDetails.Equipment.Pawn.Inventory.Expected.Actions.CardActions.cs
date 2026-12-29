using System;
using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Data;
using AbysmalOrderedWork.Services;
using AbysmalOrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI
{
    public partial class Dialog_WorkControlDetails
    {
        private void OpenRequiredCardMenu(PawnWorkOrder? entry, ExpectedInventoryEntry item)
        {
            if (item == null)
            {
                return;
            }
            List<FloatMenuOption> options = new List<FloatMenuOption>
            {
                new FloatMenuOption(T("AbysmalOrderedWork.Equipment.InfoCard", "Info card"),
                    item.Def != null
                        ? (Action)delegate
                        {
                            Find.WindowStack.Add(new Dialog_InfoCard(item.Def));
                        }
                        : null),
                new FloatMenuOption(T("AbysmalOrderedWork.Equipment.Editor.Delete", "Delete"),
                    CanDeleteRequiredCard(entry, item)
                        ? (Action)delegate { DeleteRequiredCard(entry, item); }
                        : null),
                new FloatMenuOption(T("AbysmalOrderedWork.Equipment.RequiredPanel.OpenGroup",
                        "Open group"),
                    entry != null && !string.IsNullOrWhiteSpace(item.SelectionKey)
                        ? (Action)delegate
                        {
                            if (item.IsDraft)
                            {
                                EnsureRequiredDraftSelected();
                            }
                            else
                            {
                                ToggleRequiredGroupSelection(entry, item.SelectionKey);
                            }
                        }
                        : null)
            };
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private bool CanDeleteRequiredCard(PawnWorkOrder? entry,
            ExpectedInventoryEntry item)
        {
            if (item.IsDraft)
            {
                return true;
            }
            if (entry == null)
            {
                return false;
            }
            if (!string.IsNullOrWhiteSpace(item.GroupId))
            {
                return FindPawnInventoryGroup(entry, item.GroupId) != null
                    || HasInventoryGroupOverride(entry, item.GroupId);
            }
            return item.IsPrimary && !string.IsNullOrWhiteSpace(item.DefName)
                && PrimaryEquipmentPolicy.IsLocked(entry, item.DefName);
        }

        private void DeleteRequiredCard(PawnWorkOrder? entry, ExpectedInventoryEntry item)
        {
            if (item == null)
            {
                return;
            }
            if (item.IsDraft)
            {
                RemoveRequiredDraftGroup();
                return;
            }
            if (entry == null)
            {
                return;
            }
            if (!string.IsNullOrWhiteSpace(item.GroupId))
            {
                RemoveInventoryGroupOverride(entry, item.GroupId);
                return;
            }
            if (item.IsPrimary && !string.IsNullOrWhiteSpace(item.DefName)
                && PrimaryEquipmentPolicy.IsLocked(entry, item.DefName))
            {
                PrimaryEquipmentPolicy.SetLocked(entry, null);
                InventoriesChanged();
            }
        }

        private void ApplyRequiredLocalDrop(PawnWorkOrder? entry, ExpectedInventoryEntry selected,
            UiDragResult result)
        {
            if (entry == null || selected == null || selected.IsDraft
                || string.IsNullOrWhiteSpace(selected.GroupId)
                || string.IsNullOrWhiteSpace(result.SourceKey)
                || string.IsNullOrWhiteSpace(result.TargetKey)
                || string.Equals(result.SourceKey, result.TargetKey, StringComparison.Ordinal))
            {
                return;
            }
            PawnInventoryGroup? custom = FindPawnInventoryGroup(entry, selected.GroupId);
            if (custom != null)
            {
                List<string> order = (custom.alternatives
                    ?? new List<PawnInventoryAlternative>())
                    .Where(value => value != null && !string.IsNullOrWhiteSpace(value.defName))
                    .OrderBy(value => value.priority)
                    .Select(value => value.defName)
                    .ToList();
                if (order.Count <= 1)
                {
                    return;
                }
                int source = order.IndexOf(result.SourceKey);
                int target = order.IndexOf(result.TargetKey);
                if (source < 0 || target < 0)
                {
                    return;
                }
                int insert = EquipmentInventoryViewRules.MoveTargetIndex(source, target,
                    result.Before, order.Count);
                if (insert < 0 || source == insert)
                {
                    return;
                }
                MoveRequiredAlternative(entry, selected.GroupId, result.SourceKey, insert);
                return;
            }
            InventoryGroup? setGroup = FindSetInventoryGroup(selected.GroupId, out _);
            if (setGroup == null)
            {
                return;
            }
            // N25: tag/set reorder is a pawn-scoped order override; single-row
            // lists and no-op moves never persist an override.
            List<ExpectedAlternativeState> current = LocalAlternativesFor(selected, entry,
                null, setGroup);
            List<string> defs = current
                .Where(value => value != null && !string.IsNullOrWhiteSpace(value.DefName))
                .Select(value => value.DefName)
                .ToList();
            if (defs.Count <= 1)
            {
                return;
            }
            int fromIndex = defs.IndexOf(result.SourceKey);
            int toIndex = defs.IndexOf(result.TargetKey);
            if (fromIndex < 0 || toIndex < 0 || fromIndex == toIndex)
            {
                return;
            }
            int insertAt = EquipmentInventoryViewRules.MoveTargetIndex(fromIndex, toIndex,
                result.Before, defs.Count);
            if (insertAt < 0 || insertAt == fromIndex)
            {
                return;
            }
            string moving = defs[fromIndex];
            defs.RemoveAt(fromIndex);
            defs.Insert(insertAt, moving);
            SetRequiredTagGroupOrder(entry, selected.GroupId, setGroup, defs);
        }

    }
}
