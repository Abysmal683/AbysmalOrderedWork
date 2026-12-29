using System;
using System.Collections.Generic;

namespace AbysmalOrderedWork.Core
{
    public enum EquipmentEntryKind
    {
        ApparelCell = 0,
        InventoryGroup = 1
    }

    /// <summary>
    /// One ordered execution entry. Apparel cells and inventory groups (including
    /// the hand group) share this representation so the global list has one order.
    /// Internal group alternatives are never listed here.
    /// </summary>
    public sealed class EquipmentEntry
    {
        public EquipmentEntryKind Kind { get; set; }
        public ApparelSlotKey Cell { get; set; }
        public string GroupId { get; set; } = "";

        public string Key
        {
            get
            {
                switch (Kind)
                {
                    case EquipmentEntryKind.ApparelCell:
                        return "cell:" + Cell.BodyDefName + "|" + Cell.BodyPartGroupDefName + "|" + Cell.ApparelLayerDefName;
                    default:
                        return "group:" + (GroupId ?? "");
                }
            }
        }

        public void Normalize()
        {
            GroupId = (GroupId ?? "").Trim();
            if (Kind != EquipmentEntryKind.ApparelCell
                && Kind != EquipmentEntryKind.InventoryGroup)
            {
                Kind = EquipmentEntryKind.InventoryGroup;
                GroupId = "";
            }
            if (Kind == EquipmentEntryKind.ApparelCell && !Cell.IsValid)
            {
                Kind = EquipmentEntryKind.InventoryGroup;
                GroupId = "";
                Cell = default;
            }
            if (Kind == EquipmentEntryKind.InventoryGroup)
            {
                Cell = default;
            }
        }
    }
}
