using System;
using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI
{
    public sealed partial class Dialog_EquipmentEditor
    {
        private string BuildInventoryAlternativeTooltip(string defName, InventoryGroup group)
        {
            ThingDef? def = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
            string tooltip = def == null
                ? defName
                : def.LabelCap + "\n\n" + def.description;
            tooltip += "\n" + T("AbysmalOrderedWork.Equipment.Quantity", "Quantity") + ": " + group.Count;
            return tooltip + "\n\n" + T("AbysmalOrderedWork.Equipment.Editor.AddedActions",
                "Left-click pin; drag ≡ to reorder; right-click or double-click remove.");
        }

        private void DrawInventoryCandidates(Rect area)
        {
            Widgets.Label(new Rect(area.x, area.y, area.width, UiSpacing.CompactRowHeight),
                T("AbysmalOrderedWork.Equipment.Editor.InventoryCandidates", "Choose inventory item"));
            Rect searchRect = new Rect(area.x, area.y + UiSpacing.SectionBodyOffset, area.width, UiSpacing.ControlHeight);
            inventorySearch = UiSearchField.Draw(searchRect, inventorySearch,
                T("AbysmalOrderedWork.Equipment.Editor.InventorySearchTip", "Search inventory items."));
            float filterTop = area.y + 50f;
            InventoryGroup? targetGroup = ResolveSelectedInventoryGroup();
            bool handGroup = targetGroup?.EquipInHand == true;
            EquipmentAddableCategory allowed = handGroup
                ? EquipmentAddableCategory.Primary
                : EquipmentAddableCategory.All;
            EquipmentAddableCategory filter = handGroup
                ? EquipmentAddableCategory.Primary
                : addableCategory;
            EquipmentAddableCategory nextFilter = EquipmentAddableFilterBar.Draw(
                new Rect(area.x, filterTop, area.width, EquipmentAddableFilterBar.Height),
                filter, allowed, false, true);
            if (!handGroup)
            {
                addableCategory = nextFilter;
            }
            float listTop = filterTop + EquipmentAddableFilterBar.Height + UiSpacing.Micro;
            Rect list = new Rect(area.x, listTop, area.width, Mathf.Max(0f, area.yMax - listTop));
            string term = (inventorySearch ?? "").Trim();
            List<ThingDef> candidates = DefDatabase<ThingDef>.AllDefsListForReading
                .Where(def => def.EverHaulable && !def.IsCorpse)
                .Where(def => EquipmentAddableCategoryRules.Allows(
                    handGroup ? EquipmentAddableCategory.Primary : addableCategory,
                    allowed, def.defName))
                .Where(def => set == null || (!EquipmentInventoryRules.HasDef(set, def.defName)))
                .Where(def => !handGroup || EquipmentInventoryRules.IsHandEquippable(def.defName))
                .Where(def => string.IsNullOrEmpty(term)
                    || def.defName.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0
                    || def.label.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0)
                .OrderBy(def => def.label)
                .ThenBy(def => def.defName, StringComparer.Ordinal)
                .Take(300)
                .ToList();

            UiScrollPane.Draw(list, ref availableScroll, Mathf.Max(list.height, candidates.Count * (UiCard.RowHeight(false) + UiSpacing.Pad) + UiSpacing.Pad), availableScrollOwner,
                delegate(Rect view)
                {
                    UiRows rows = new UiRows(view, UiCard.RowHeight(false), UiSpacing.Pad);
                    foreach (ThingDef def in candidates)
                    {
                        Rect row = rows.Next();
                        BlockWindowDragOver(row);
                        bool hovered = Mouse.IsOver(row);
                        if (Event.current.type == EventType.MouseDown && Event.current.button == 1
                            && Mouse.IsOver(row))
                        {
                            AssignInventory(def.defName);
                            Event.current.Use();
                            break;
                        }
                        if (Event.current.type == EventType.MouseDown && Event.current.button == 0
                            && Event.current.clickCount >= 2 && Mouse.IsOver(row))
                        {
                            AssignInventory(def.defName);
                            Event.current.Use();
                            break;
                        }
                        if (DrawCandidateCard(row, def.defName, def.LabelCap.ToString(),
                            hovered ? BuildInventoryTooltip(def.defName, null) : null, hovered))
                        {
                            metadataState.SelectedDefName = def.defName;
                        }
                    }
                }, true, Mathf.Max(list.width, 280f));
        }

        private string BuildInventoryTooltip(string defName, InventoryGroup? group)
        {
            ThingDef? def = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
            string tooltip = def == null
                ? defName
                : def.LabelCap + "\n\n" + def.description;
            if (group != null)
            {
                tooltip += "\n" + T("AbysmalOrderedWork.Equipment.Quantity", "Quantity")
                    + ": " + group.Count;
                if (group.EquipInHand)
                {
                    tooltip += "\n" + T("AbysmalOrderedWork.Equipment.Editor.GroupHandLabel", "Hand group");
                }
                tooltip += "\n" + T("AbysmalOrderedWork.Equipment.Editor.Alternatives", "Alternatives") + ":";
                foreach (InventoryAlternative alternative in group.Alternatives
                    .Where(value => value != null)
                    .OrderBy(value => value.Priority))
                {
                    tooltip += "\n  " + DefLabel(alternative.DefName)
                        + " — " + AlternativeStateLabel(group, alternative.DefName);
                }
            }
            else if (set != null)
            {
                InventoryGroup? found = set.Inventory.FirstOrDefault(value => value != null
                    && value.Alternatives.Any(alternative =>
                        string.Equals(alternative.DefName, defName, StringComparison.Ordinal)));
                if (found != null)
                {
                    tooltip += "\n" + T("AbysmalOrderedWork.Equipment.Quantity", "Quantity")
                        + ": " + found.Count;
                }
            }
            return tooltip + "\n\n" + (group != null
                ? T("AbysmalOrderedWork.Equipment.Editor.OpenGroupTip",
                    "Click to open the group and edit its alternatives.")
                    + "\n" + T("AbysmalOrderedWork.Equipment.Editor.GroupCellActions",
                        "Double-click toggles primary; right-click opens actions.")
                : T("AbysmalOrderedWork.Equipment.Editor.InventoryTooltip",
                    "Left-click select; double-click or right-click add."));
        }

        /// <summary>
        /// Def state inside a group list (R16): disabled when the resolved plan
        /// deactivated the alternative, extra when the pawn holds surplus copies,
        /// and no label for the default pick. The row state comes from the shared
        /// Core builder so the editor and the pawn tab classify identically.
        /// </summary>
        private string AlternativeStateLabel(InventoryGroup group, string defName)
        {
            InventoryLocalRow? row = GroupLocalRows(group).FirstOrDefault(value =>
                string.Equals(value.DefName, defName, StringComparison.Ordinal));
            if (row == null || (!row.Disabled && !row.Extra))
            {
                return T("AbysmalOrderedWork.Equipment.GroupState.Default", "default");
            }
            return row.Disabled
                ? T("AbysmalOrderedWork.Equipment.GroupState.Disabled", "disabled")
                : T("AbysmalOrderedWork.Equipment.GroupState.Extra", "extra");
        }

        /// <summary>
        /// N25/N28: local rows of one inventory group, built by the same Core row
        /// builder the pawn tab uses so the order and per-def state stay identical.
        /// </summary>
        private List<InventoryLocalRow> GroupLocalRows(InventoryGroup? group)
        {
            if (group == null)
            {
                return new List<InventoryLocalRow>();
            }
            InventoryPlanEntry? entry = effectivePlan?.InventoryEntries.FirstOrDefault(value =>
                value != null
                && string.Equals(value.GroupId, group.Id, StringComparison.Ordinal));
            List<InventoryLocalPlanState> planStates =
                EquipmentInventoryViewRules.BuildPlanStates(entry);
            List<string> baseDefs = (group.Alternatives ?? new List<InventoryAlternative>())
                .Where(value => value != null && !string.IsNullOrWhiteSpace(value.DefName))
                .OrderBy(value => value.Priority)
                .Select(value => value.DefName)
                .ToList();
            return EquipmentInventoryViewRules.BuildOwnedLocalRows(baseDefs, planStates, null);
        }
    }
}
