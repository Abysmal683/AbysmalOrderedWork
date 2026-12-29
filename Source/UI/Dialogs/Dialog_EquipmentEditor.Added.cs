using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using AbysmalOrderedWork.Config;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Localization;
using AbysmalOrderedWork.Services;
using AbysmalOrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI
{
    public sealed partial class Dialog_EquipmentEditor
    {        private void DrawAdded(Rect area)
        {
            Widgets.Label(new Rect(area.x, area.y, Mathf.Max(0f, area.width - 164f), UiSpacing.CompactRowHeight),
                T("AbysmalOrderedWork.Equipment.Editor.Added", "Added"));
            Rect toggle = new Rect(area.xMax - 78f, area.y, 78f, UiSpacing.CompactRowHeight);
            if (UiButtonBar.Button(toggle, addedGlobal
                    ? T("AbysmalOrderedWork.Equipment.Editor.Global", "Global")
                    : T("AbysmalOrderedWork.Equipment.Editor.Local", "Local")))
            {
                ClearInventoryDragState();
                context.SetAddedGlobal(!context.AddedGlobal);
            }
            if (addedGlobal && set != null)
            {
                Rect groupButton = new Rect(area.xMax - 156f, area.y, 74f, UiSpacing.CompactRowHeight);
                bool grouped = EquipmentSetEditing.IsGroupedByPrimary(set);
                if (UiButtonBar.Button(groupButton, T("AbysmalOrderedWork.Equipment.Editor.Group", "Group"), !grouped,
                    grouped ? T("AbysmalOrderedWork.Equipment.Editor.GroupDone", "Already grouped by primary apparel.") : null))
                {
                    if (EquipmentSetEditing.GroupByPrimary(set))
                    {
                        dirty = true;
                        addedSearch = "";
                    }
                }
            }

            Rect searchRect = new Rect(area.x, area.y + UiSpacing.SectionBodyOffset, area.width, UiSpacing.ControlHeight);
            addedSearch = UiSearchField.Draw(searchRect, addedSearch,
                T("AbysmalOrderedWork.Equipment.Editor.SearchAdded", "Search added apparel."));
            Rect list = new Rect(area.x, area.y + 50f, area.width, Mathf.Max(0f, area.height - 50f));
            if (addedGlobal)
            {
                DrawAddedGlobal(list);
            }
            else
            {
                DrawAddedLocal(list);
            }
        }

        private readonly UiDragState addedGlobalDrag = new UiDragState("global");
        private readonly UiDragState addedLocalCellDrag = new UiDragState("cell");
        private readonly UiDragState addedLocalWeaponDrag = new UiDragState("weapon");
        private readonly UiDragState addedLocalGroupDrag = new UiDragState("group");
        private readonly UiDragState addedLocalGroupHeaderDrag = new UiDragState("group-header");
        private ApparelSlotKey? addedLocalGroupCell;
    }
}