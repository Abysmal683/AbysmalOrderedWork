using System.Collections.Generic;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Data;
using AbysmalOrderedWork.Services;
using UnityEngine;
using Verse;

namespace AbysmalOrderedWork.UI
{
    public partial class Dialog_WorkControlDetails
    {
        private enum AddableMode
        {
            Wear,
            Primary,
            Inventory,
            CellFilter,
            RequiredGroup
        }

        /// <summary>
        /// N24: dot mark of a Required-group candidate relative to the target group.
        /// </summary>
        private enum AddableGroupMark
        {
            None = 0,
            InGroup = 1,
            AddedExtra = 2,
            RemovedFromGroup = 3,
            Deactivated = 4
        }

        private sealed class AddableCandidate
        {
            public string DefName = "";
            public string Label = "";
            public string Details = "";
            public string Tooltip = "";
            public Thing? Thing;
            public readonly List<Thing> Copies = new List<Thing>();
            public int Count;
            public bool IsWeapon;
            public bool IsForbidden;
            public bool Available;
            public AddableGroupMark GroupMark;
            public Thing? AvailableCopy;
            public int FreeCount;
            public EquipmentCandidateColor Color;
            public List<ApparelSlotKey> Cells = new List<ApparelSlotKey>();
            public Thing? Container;
        }

        private AddableMode addableMode = AddableMode.Wear;
        private EquipmentAddableCategory addableCategory = EquipmentAddableCategory.All;
        private string equipmentAddSearch = "";
        private Vector2 equipmentAddScroll;
        private readonly object addScrollOwner = new object();
        private List<AddableCandidate>? equipmentAddCandidates;
        private int equipmentAddCacheTick = -1;
        private string equipmentAddCacheKey = "";
        private Pawn? equipmentAddCachePawn;
        private EquipmentEffectivePlan? equipmentAddCachePlan;
        private List<Thing>? addableScanThings;
        private int addableScanIndex;
        private bool addableScanActive;
        private string addableScanKey = "";
        private Dictionary<string, AddableCandidate>? addableScanGroups;
        private EquipmentEffectivePlan? addableScanPlan;
        private EquipmentCatalogSnapshot? addableScanCatalog;

        private void ToggleAddableMode(AddableMode mode)
        {
            SetAddableMode(addableMode == mode ? AddableMode.Wear : mode);
        }

        private void SetAddableMode(AddableMode mode)
        {
            addableMode = mode;
            if (mode == AddableMode.RequiredGroup)
            {
                // N2: every Required group context starts from All, never a
                // category left behind by a previous apparel/weapon context.
                addableCategory = EquipmentAddableCategory.All;
            }
            if (mode != AddableMode.CellFilter)
            {
                selectedPawnCells.Clear();
            }
            if (mode != AddableMode.RequiredGroup)
            {
                requiredDraftGroupId = null;
            }
            InvalidateAddableCache();
        }

        /// <summary>
        /// N27: any override, set or plan change invalidates both the cached
        /// candidate list and an in-flight map scan so dots refresh immediately.
        /// </summary>
        private void InvalidateAddableCache()
        {
            equipmentAddCandidates = null;
            equipmentAddCacheTick = -1;
            equipmentAddCacheKey = "";
            equipmentAddCachePlan = null;
            addableScanActive = false;
            addableScanKey = "";
            addableScanThings = null;
            addableScanGroups = null;
        }

        /// <summary>
        /// Addable categories the current context can offer (R8). The shared bar
        /// greys out the rest instead of hiding them.
        /// </summary>
        private EquipmentAddableCategory AddableAllowedCategories()
        {
            switch (addableMode)
            {
                case AddableMode.Primary:
                    return EquipmentAddableCategory.Primary;
                case AddableMode.Wear:
                case AddableMode.CellFilter:
                    return EquipmentAddableCategory.Apparel;
                default:
                    return EquipmentAddableCategory.All;
            }
        }

        private EquipmentAddableCategory EffectiveAddableCategory()
        {
            return EquipmentAddableCategoryRules.Effective(addableCategory,
                AddableAllowedCategories());
        }
    }
}
