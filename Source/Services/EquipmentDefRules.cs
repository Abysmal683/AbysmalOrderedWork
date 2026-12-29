using System;
using AbysmalOrderedWork.Core;
using RimWorld;
using Verse;

namespace AbysmalOrderedWork.Services
{
    /// <summary>
    /// RimWorld def predicates shared by the editor and the planners. The Core
    /// hook is registered when a game service first touches this type.
    /// </summary>
    internal static class EquipmentDefRules
    {
        static EquipmentDefRules()
        {
            EquipmentInventoryRules.IsHandEquippable = IsHandEquippable;
            EquipmentInventoryRules.IsDefResolved = HasThingDef;
        }

        /// <summary>Forces the static hook registration without calling RimWorld defs.</summary>
        internal static void EnsureRegistered()
        {
        }

        /// <summary>True when the ThingDef currently exists in the DefDatabase.</summary>
        internal static bool HasThingDef(string? defName)
        {
            if (string.IsNullOrWhiteSpace(defName))
            {
                return false;
            }
            return DefDatabase<ThingDef>.GetNamedSilentFail(defName) != null;
        }

        /// <summary>Primary = weapon / primary-equippable item.</summary>
        internal static bool IsHandEquippable(string? defName)
        {
            if (string.IsNullOrWhiteSpace(defName))
            {
                return false;
            }
            ThingDef? def = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
            return def != null
                && def.category == ThingCategory.Item
                && def.equipmentType == EquipmentType.Primary;
        }

        internal static bool IsApparel(string? defName)
        {
            if (string.IsNullOrWhiteSpace(defName))
            {
                return false;
            }
            ThingDef? def = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
            return def != null && def.IsApparel;
        }

        /// <summary>True when the def changes carrying capacity while equipped.</summary>
        internal static bool AffectsCarryingCapacity(ThingDef? def)
        {
            if (def?.equippedStatOffsets == null)
            {
                return false;
            }
            foreach (StatModifier modifier in def.equippedStatOffsets)
            {
                if (modifier?.stat == StatDefOf.CarryingCapacity
                    && Math.Abs(modifier.value) > 0.0001f)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
