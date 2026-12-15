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
            if (item.IsDraft)
            {
                return null;
            }
            if (item.DeactivatedByOtherGroup)
            {
                return UiColors.DisabledText;
            }
            if (IsEquippedPrimary(item))
            {
                return UiColors.PrimaryState;
            }
            if (overrideReasons.Count > 0)
            {
                return UiColors.Forced;
            }
            return null;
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
            if (item.Override != 0)
            {
                reasons.Add(T("OrderedWork.Equipment.RequiredPanel.OverrideCount",
                    "count override"));
            }
            if (!string.IsNullOrWhiteSpace(item.GroupId))
            {
                if (entry != null && FindPawnInventoryGroup(entry, item.GroupId) != null)
                {
                    reasons.Add(T("OrderedWork.Equipment.RequiredPanel.OverrideCustomGroup",
                        "custom pawn group"));
                }
                PawnEquipmentOverride? countOverride = entry == null
                    ? null : FindInventoryGroupOverride(entry, item.GroupId);
                if (countOverride != null && countOverride.count != 0)
                {
                    reasons.Add(T("OrderedWork.Equipment.RequiredPanel.OverrideSetGroup",
                        "set override"));
                }
                if (HasTagGroupListOverride(entry, item))
                {
                    // N20: a non-pure tag group (list differs from the tag/set list)
                    // is an override too, not only count overrides.
                    reasons.Add(T("OrderedWork.Equipment.RequiredPanel.OverrideList",
                        "list override"));
                }
            }
            if (PrimaryEquipmentPolicy.IsLocked(entry, defName))
            {
                reasons.Add(T("OrderedWork.Equipment.RequiredPanel.OverridePrimaryLock",
                    "primary lock"));
            }
            if (IsForcedApparelDef(defName))
            {
                reasons.Add(T("OrderedWork.Equipment.RequiredPanel.OverrideForcedApparel",
                    "forced apparel"));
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
        /// N20: a tag/set group is non-pure when its resolved alternative list
        /// differs from the set's own list (count and list are both factors).
        /// </summary>
        private bool HasTagGroupListOverride(PawnWorkOrder? entry,
            ExpectedInventoryEntry item)
        {
            if (item == null || string.IsNullOrWhiteSpace(item.GroupId)
                || item.SourceSetIds == null || item.SourceSetIds.Count == 0)
            {
                return false;
            }
            if (entry != null && FindPawnInventoryGroup(entry, item.GroupId) != null)
            {
                return false;
            }
            InventoryGroup? setGroup = FindSetInventoryGroup(item.GroupId, out _);
            if (setGroup == null)
            {
                return false;
            }
            return InventoryGroupOverrideRules.ListDiffers(
                setGroup.Alternatives,
                GroupAddedDefs(entry, item.GroupId),
                GroupRemovedDefs(entry, item.GroupId),
                GroupOrderDefs(entry, item.GroupId));
        }

        /// <summary>
        /// N28 row states, precedence red > yellow > blue > gray: red =
        /// deactivated naturally or forcibly; yellow = active/protected; blue =
        /// added extra; gray = plain default.
        /// </summary>
        private static Color? RequiredLocalRowState(ExpectedAlternativeState alternative,
            HashSet<string>? cleanRequired)
        {
            if (alternative.Removed || alternative.Disabled)
            {
                return UiColors.Forced;
            }
            if (alternative.Expected > 0
                || (alternative.Available > 0 && cleanRequired != null
                    && cleanRequired.Contains(alternative.DefName)))
            {
                return UiColors.PrimaryState;
            }
            if (alternative.Added)
            {
                return UiColors.CompareBlue;
            }
            return null;
        }
    }
}
