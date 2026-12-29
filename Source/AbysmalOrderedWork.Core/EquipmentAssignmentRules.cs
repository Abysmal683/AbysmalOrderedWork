using System;
using System.Collections.Generic;
using System.Linq;

namespace AbysmalOrderedWork.Core
{
    /// <summary>
    /// Pure normalization rules shared by pawn equipment assignments.
    /// Keeps the Verse-facing policy model thin and testable.
    /// </summary>
    public static class EquipmentAssignmentRules
    {
        /// <summary>Pawn override kind: per-group count delta.</summary>
        public const string InventoryGroupKind = "inventoryGroup";
        /// <summary>Pawn override kind: def added to one group's alternative list.</summary>
        public const string InventoryGroupAddKind = "inventoryGroupAdd";
        /// <summary>Pawn override kind: def removed from one group's alternative list.</summary>
        public const string InventoryGroupRemoveKind = "inventoryGroupRemove";
        /// <summary>Pawn override kind: one def's position in the group's alternative order.</summary>
        public const string InventoryGroupOrderKind = "inventoryGroupOrder";

        public static bool IsInventoryGroupListKind(string? kind)
        {
            string trimmed = (kind ?? "").Trim();
            return string.Equals(trimmed, InventoryGroupAddKind, StringComparison.Ordinal)
                || string.Equals(trimmed, InventoryGroupRemoveKind, StringComparison.Ordinal)
                || string.Equals(trimmed, InventoryGroupOrderKind, StringComparison.Ordinal);
        }

        public static string GroupAlternativeKey(string kind, string groupId, string defName)
        {
            return (kind ?? "").Trim() + "|" + (groupId ?? "").Trim() + "|"
                + (defName ?? "").Trim();
        }

        public static List<string> NormalizeSetIds(IEnumerable<string>? values)
        {
            return (values ?? Enumerable.Empty<string>())
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Select(value => value.Trim())
                .Distinct(StringComparer.Ordinal)
                .ToList();
        }

        public static bool IsValidOverride(
            string? kind,
            string? defName,
            string? groupId = null)
        {
            if (string.IsNullOrWhiteSpace(kind))
            {
                return false;
            }
            string trimmedKind = kind.Trim();
            if (string.Equals(trimmedKind, InventoryGroupKind, StringComparison.Ordinal))
            {
                return !string.IsNullOrWhiteSpace(groupId);
            }
            if (IsInventoryGroupListKind(trimmedKind))
            {
                return !string.IsNullOrWhiteSpace(groupId)
                    && !string.IsNullOrWhiteSpace(defName);
            }
            return !string.IsNullOrWhiteSpace(defName);
        }

        public static string OverrideKey(string kind, string defName)
        {
            return kind + "|" + defName;
        }
    }
}
