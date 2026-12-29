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
    {
        private InventoryGroup? HandGroup()
        {
            return set?.Inventory?.FirstOrDefault(group => group != null && group.EquipInHand);
        }

        private string? HandPrimaryDef()
        {
            return HandGroup()?.PrimaryDefName;
        }

        private void DrawWeapon(Rect area)
        {
            Widgets.Label(new Rect(area.x, area.y, area.width, UiSpacing.CompactRowHeight),
                T("AbysmalOrderedWork.Equipment.Editor.WeaponTitle", "Weapon / Tool"));
            if (set == null)
            {
                Widgets.Label(new Rect(area.x, area.y + UiSpacing.ControlHeight, area.width, UiSpacing.CompactRowHeight),
                    T("AbysmalOrderedWork.Equipment.Editor.NoSet", "No equipment set."));
                return;
            }

            InventoryGroup? hand = HandGroup();
            string? primary = hand?.PrimaryDefName;
            Rect card = new Rect(area.x, area.y + UiSpacing.ControlHeight, area.width, Mathf.Max(48f, area.height - UiSpacing.RowHeight));
            bool hovered = Mouse.IsOver(card);
            string label = string.IsNullOrWhiteSpace(primary)
                ? T("AbysmalOrderedWork.Equipment.Editor.WeaponEmpty", "No primary weapon or tool")
                : DefLabel(primary);
            string? tooltip = hovered
                ? (string.IsNullOrWhiteSpace(primary)
                    ? T("AbysmalOrderedWork.Equipment.Editor.WeaponHint", "Click to choose a primary equipment item.")
                    : BuildWeaponTooltip(primary))
                : null;

            if (Event.current.type == EventType.MouseDown && Event.current.button == 1 && card.Contains(Event.current.mousePosition))
            {
                if (hand != null)
                {
                    EquipmentSetEditing.RemoveInventoryGroup(set, hand.Id);
                }
                ClearWeaponContextAfterRemoval();
                dirty = true;
                Event.current.Use();
                return;
            }

            if (UiCard.Draw(card, label,
                string.IsNullOrWhiteSpace(primary)
                    ? T("AbysmalOrderedWork.Equipment.Editor.WeaponHint", "Click to choose a primary equipment item.")
                    : T("AbysmalOrderedWork.Equipment.Editor.WeaponPrimary", "Primary equipment"),
                weaponPicker,
                string.IsNullOrWhiteSpace(primary) ? null : ApparelIconResolver.IconOf(primary),
                tooltip))
            {
                EquipmentEntry? weaponEntry = hand == null
                    ? null
                    : set.ExecutionOrder?.FirstOrDefault(entry =>
                        entry != null && entry.Kind == EquipmentEntryKind.InventoryGroup
                        && string.Equals(entry.GroupId, hand.Id, StringComparison.Ordinal));
                ToggleWeaponContext(weaponEntry, primary);
                Event.current.Use();
            }
        }

        private void DrawWeaponCandidates(Rect area)
        {
            Widgets.Label(new Rect(area.x, area.y, area.width, UiSpacing.CompactRowHeight),
                T("AbysmalOrderedWork.Equipment.Editor.WeaponCandidates", "Choose weapon / tool"));
            Rect searchRect = new Rect(area.x, area.y + UiSpacing.SectionBodyOffset, area.width, UiSpacing.ControlHeight);
            weaponSearch = UiSearchField.Draw(searchRect, weaponSearch,
                T("AbysmalOrderedWork.Equipment.Editor.WeaponSearchTip", "Search weapons and tools."));
            float filterTop = area.y + 50f;
            addableCategory = EquipmentAddableFilterBar.Draw(
                new Rect(area.x, filterTop, area.width, EquipmentAddableFilterBar.Height),
                addableCategory, EquipmentAddableCategory.Primary, false);
            float listTop = filterTop + EquipmentAddableFilterBar.Height + UiSpacing.Micro;
            Rect list = new Rect(area.x, listTop, area.width, Mathf.Max(0f, area.yMax - listTop));
            string term = (weaponSearch ?? "").Trim();
            List<ThingDef> candidates = DefDatabase<ThingDef>.AllDefsListForReading
                .Where(def => def.equipmentType == EquipmentType.Primary && def.category == ThingCategory.Item)
                .Where(def => EquipmentAddableCategoryRules.Allows(addableCategory,
                    EquipmentAddableCategory.Primary, def.defName))
                .Where(def => string.IsNullOrEmpty(term)
                    || def.defName.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0
                    || def.label.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0)
                .Where(def => set == null || !EquipmentInventoryRules.HasDef(set, def.defName))
                .OrderBy(def => def.label)
                .ThenBy(def => def.defName, StringComparer.Ordinal)
                .Take(300)
                .ToList();

            UiScrollPane.Draw(list, ref availableScroll, Mathf.Max(list.height, candidates.Count * (UiCard.RowHeight(false) + UiSpacing.RowGap) + UiSpacing.RowGap), availableScrollOwner,
                delegate(Rect view)
                {
                    UiRows rows = new UiRows(view, UiCard.RowHeight(false), UiSpacing.RowGap);
                    foreach (ThingDef def in candidates)
                    {
                        Rect row = rows.Next();
                        bool hovered = Mouse.IsOver(row);
                        if ((Event.current.type == EventType.MouseDown && Event.current.button == 1
                                || Event.current.type == EventType.MouseDown && Event.current.button == 0
                                && Event.current.clickCount >= 2)
                            && row.Contains(Event.current.mousePosition))
                        {
                            AssignWeapon(def.defName);
                            Event.current.Use();
                            break;
                        }

                        if (DrawCandidateCard(row, def.defName, def.LabelCap.ToString(),
                            hovered ? BuildWeaponTooltip(def.defName) : null, hovered))
                        {
                            metadataState.SelectedDefName = def.defName;
                        }
                    }
                }, true, Mathf.Max(list.width, 280f));
        }

        private void AssignWeapon(string defName)
        {
            if (set == null)
            {
                return;
            }
            InventoryGroup? hand = HandGroup();
            if (hand == null)
            {
                hand = EquipmentSetEditing.AddInventoryGroup(set, defName, 1, equipInHand: true);
                if (hand == null)
                {
                    return;
                }
            }
            else if (!EquipmentSetEditing.AddGroupAlternative(set, hand, defName))
            {
                return;
            }
            EquipmentSetEditing.EnsureExecutionEntry(set, hand.Id);
            context.SelectWeapon("group:" + hand.Id);
            weaponSearch = "";
            metadataState.SelectedDefName = defName;
            dirty = true;
        }

        private string BuildWeaponTooltip(string defName)
        {
            string action = string.IsNullOrWhiteSpace(HandPrimaryDef())
                ? T("AbysmalOrderedWork.Equipment.Editor.WeaponTooltipChoose", "Click to choose this primary equipment.")
                : T("AbysmalOrderedWork.Equipment.Editor.WeaponTooltipClear", "Left-click choose; right-click clear.");
            return EquipmentItemDetails.WeaponTooltip(defName, action);
        }
    }
}
