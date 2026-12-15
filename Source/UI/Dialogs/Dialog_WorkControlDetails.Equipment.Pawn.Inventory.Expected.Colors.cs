using System;
using System.Collections.Generic;
using System.Linq;
using OrderedWork.Core;
using OrderedWork.Data;
using OrderedWork.Localization;
using OrderedWork.Services;
using OrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;

namespace OrderedWork.UI
{
    public partial class Dialog_WorkControlDetails
    {
        /// <summary>
        /// N16 border language (precedence high to low): deactivated = DisabledText;
        /// yellow = only the primary actually equipped in hand right now;
        /// red = any override of any kind below yellow; default gray = pure.
        /// </summary>
        private Color? ExpectedCardBorderState(ExpectedInventoryEntry item,
            List<string> overrideReasons)
        {
            RequiredCardBorderState state = EquipmentInventoryViewRules.ClassifyRequiredCard(
                item.IsDraft, item.DeactivatedByOtherGroup, IsEquippedPrimary(item),
                overrideReasons.Count > 0);
            switch (state)
            {
                case RequiredCardBorderState.Deactivated:
                    return UiColors.DisabledText;
                case RequiredCardBorderState.EquippedPrimary:
                    return UiColors.PrimaryState;
                case RequiredCardBorderState.Override:
                    return UiColors.Forced;
                default:
                    return null;
            }
        }

        /// <summary>
        /// N16: true only when this card's def is the primary equipped in hand
        /// right now (phantom or group entry), never from plan/hand-equippable flags.
        /// </summary>
        private bool IsEquippedPrimary(ExpectedInventoryEntry item)
        {
            string? equippedDef = pawn?.equipment?.Primary?.def?.defName;
            return !string.IsNullOrWhiteSpace(equippedDef) && item.Def != null
                && string.Equals(item.Def.defName, equippedDef, StringComparison.Ordinal);
        }

        /// <summary>
        /// N16: every override that applies to a Required card. Drives the red
        /// border and the tooltip line naming them.
        /// </summary>
        private List<string> RequiredOverrideReasons(ExpectedInventoryEntry item,
            PawnWorkOrder? entry)
        {
            List<string> reasons = new List<string>();
            if (item.IsDraft || item.Def == null)
            {
                return reasons;
            }
            string defName = item.Def.defName;
            bool hasCustomPawnGroup = false;
            int groupCountOverride = 0;
            InventoryGroup? setGroup = null;
            List<string> addedDefs = new List<string>();
            HashSet<string> removedDefs = new HashSet<string>(StringComparer.Ordinal);
            List<string> orderDefs = new List<string>();
            if (!string.IsNullOrWhiteSpace(item.GroupId))
            {
                hasCustomPawnGroup = entry != null
                    && FindPawnInventoryGroup(entry, item.GroupId) != null;
                if (entry != null)
                {
                    PawnEquipmentOverride? countOverride =
                        FindInventoryGroupOverride(entry, item.GroupId);
                    groupCountOverride = countOverride?.count ?? 0;
                }
                setGroup = FindSetInventoryGroup(item.GroupId, out _);
                addedDefs = GroupAddedDefs(entry, item.GroupId);
                removedDefs = GroupRemovedDefs(entry, item.GroupId);
                orderDefs = GroupOrderDefs(entry, item.GroupId);
            }
            InventoryOverrideReason reasonSet =
                EquipmentInventoryViewRules.ClassifyOverrideReasons(
                    new InventoryOverrideReasonInput
                    {
                        IsDraft = item.IsDraft,
                        HasDef = item.Def != null,
                        ItemOverride = item.Override,
                        GroupId = item.GroupId,
                        HasCustomPawnGroup = hasCustomPawnGroup,
                        GroupCountOverride = groupCountOverride,
                        SourceSetCount = item.SourceSetIds?.Count ?? 0,
                        HasSetGroup = setGroup != null,
                        SetGroupAlternatives = setGroup?.Alternatives,
                        GroupAddedDefs = addedDefs,
                        GroupRemovedDefs = removedDefs,
                        GroupOrderDefs = orderDefs,
                        PrimaryLocked = PrimaryEquipmentPolicy.IsLocked(entry, defName),
                        ForcedApparel = IsForcedApparelDef(defName)
                    });
            foreach (InventoryOverrideReason reason in
                EquipmentInventoryViewRules.OrderedOverrideReasons(reasonSet))
            {
                switch (reason)
                {
                    case InventoryOverrideReason.CountOverride:
                        reasons.Add(T("OrderedWork.Equipment.RequiredPanel.OverrideCount",
                            "count override"));
                        break;
                    case InventoryOverrideReason.CustomPawnGroup:
                        reasons.Add(T("OrderedWork.Equipment.RequiredPanel.OverrideCustomGroup",
                            "custom pawn group"));
                        break;
                    case InventoryOverrideReason.SetOverride:
                        reasons.Add(T("OrderedWork.Equipment.RequiredPanel.OverrideSetGroup",
                            "set override"));
                        break;
                    case InventoryOverrideReason.ListOverride:
                        // N20: a non-pure tag group (list differs from the tag/set
                        // list) is an override too, not only count overrides.
                        reasons.Add(T("OrderedWork.Equipment.RequiredPanel.OverrideList",
                            "list override"));
                        break;
                    case InventoryOverrideReason.PrimaryLock:
                        reasons.Add(T("OrderedWork.Equipment.RequiredPanel.OverridePrimaryLock",
                            "primary lock"));
                        break;
                    case InventoryOverrideReason.ForcedApparel:
                        reasons.Add(T("OrderedWork.Equipment.RequiredPanel.OverrideForcedApparel",
                            "forced apparel"));
                        break;
                }
            }
            return reasons;
        }

        private bool IsForcedApparelDef(string defName)
        {
            foreach (Apparel apparel in pawn?.outfits?.forcedHandler?.ForcedApparel
                ?? new List<Apparel>())
            {
                if (apparel?.def != null && string.Equals(apparel.def.defName, defName,
                    StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// N28 row states, precedence red > yellow > blue > gray: red =
        /// deactivated naturally or forcibly; yellow = active/protected; blue =
        /// added extra; gray = plain default.
        /// </summary>
        private static Color? RequiredLocalRowState(ExpectedAlternativeState alternative,
            HashSet<string>? cleanRequired)
        {
            InventoryLocalRowState state = EquipmentInventoryViewRules.ClassifyLocalRow(
                alternative.Removed, alternative.Disabled, alternative.Expected,
                alternative.Available, alternative.Added,
                cleanRequired != null && cleanRequired.Contains(alternative.DefName));
            switch (state)
            {
                case InventoryLocalRowState.Deactivated:
                    return UiColors.Forced;
                case InventoryLocalRowState.Active:
                    return UiColors.PrimaryState;
                case InventoryLocalRowState.AddedExtra:
                    return UiColors.CompareBlue;
                default:
                    return null;
            }
        }
    }
}
