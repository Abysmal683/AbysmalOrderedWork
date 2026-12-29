using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.UI.Layout;
using UnityEngine;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI
{
    /// <summary>
    /// Presentation-only mapping shared by every local inventory list (Equipment
    /// Editor group list and pawn Required/Personal lists) so their row states
    /// cannot drift. The pure row state comes from
    /// <see cref="EquipmentInventoryViewRules"/>.
    /// </summary>
    public static class EquipmentListUi
    {
        /// <summary>
        /// N28 local row borders: deactivated = red; active = yellow; added extra
        /// = blue; default = no state color.
        /// </summary>
        public static Color? LocalRowStateColor(InventoryLocalRowState state)
        {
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
