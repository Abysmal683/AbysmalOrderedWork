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
        // Addable category filter (R8). Each context allows the categories it can
        // actually offer; the shared bar greys the rest out.
        private EquipmentAddableCategory addableCategory = EquipmentAddableCategory.All;

        private void DrawAvailable(Rect area)
        {
            if (inventoryPicker)
            {
                DrawInventoryCandidates(area);
                return;
            }
            if (weaponPicker)
            {
                DrawWeaponCandidates(area);
                return;
            }

            Widgets.Label(new Rect(area.x, area.y, area.width, UiSpacing.CompactRowHeight), T("AbysmalOrderedWork.Equipment.Editor.Available", "Available"));
            Rect searchRect = new Rect(area.x, area.y + UiSpacing.SectionBodyOffset, area.width, UiSpacing.ControlHeight);
            search = UiSearchField.Draw(searchRect, search, T("AbysmalOrderedWork.Equipment.Editor.SearchTip", "Search apparel."));
            float filterTop = area.y + 50f;
            addableCategory = EquipmentAddableFilterBar.Draw(
                new Rect(area.x, filterTop, area.width, EquipmentAddableFilterBar.Height),
                addableCategory, EquipmentAddableCategory.Apparel, false);
            float listTop = filterTop + EquipmentAddableFilterBar.Height + UiSpacing.Micro;
            Rect list = new Rect(area.x, listTop, area.width, Mathf.Max(0f, area.yMax - listTop));

            bool hasCell = selectedCells.Count > 0;
            List<CellRule> rules = SelectedRules();
            HashSet<string> added = new HashSet<string>(
                rules.SelectMany(rule => rule.Alternatives).Select(value => value.DefName),
                StringComparer.Ordinal);
            string term = (search ?? "").Trim();
            List<ThingDef> candidates = catalog.Footprints.Values
                .Where(footprint => !hasCell || footprint.Cells.Any(selectedCells.Contains))
                .Where(footprint => catalog.AllowedApparel.Contains(footprint.DefName))
                .Where(footprint => !added.Contains(footprint.DefName))
                .Select(footprint => DefDatabase<ThingDef>.GetNamedSilentFail(footprint.DefName))
                .Where(def => def != null)
                .Where(def => EquipmentAddableCategoryRules.Allows(addableCategory,
                    EquipmentAddableCategory.Apparel, def.defName))
                .Where(def => string.IsNullOrEmpty(term)
                    || def.defName.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0
                    || def.label.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0)
                .Where(def => set == null
                    || !EquipmentInventoryRules.HasDef(set, def.defName))
                .OrderBy(def => def.label)
                .ThenBy(def => def.defName, StringComparer.Ordinal)
                .Take(200)
                .ToList();

            UiScrollPane.Draw(list, ref availableScroll, Mathf.Max(list.height, candidates.Count * (UiCard.RowHeight(false) + UiSpacing.Pad) + UiSpacing.Pad), availableScrollOwner, delegate(Rect view)
            {
                UiRows rows = new UiRows(view, UiCard.RowHeight(false), UiSpacing.Pad);
                foreach (ThingDef def in candidates)
                {
                    Rect row = rows.Next();
                    if (Mouse.IsOver(row))
                    {
                        previewDefName = def.defName;
                        metadataState.HoverDefName = def.defName;
                        if (catalog.Footprints.TryGetValue(def.defName, out ApparelFootprint? footprint))
                        {
                            previewCells = new HashSet<ApparelSlotKey>(footprint.AllCells);
                        }
                    }

                    if (Event.current.type == EventType.MouseDown && Event.current.button == 1 && row.Contains(Event.current.mousePosition))
                    {
                        AddAlternative(def.defName);
                        Event.current.Use();
                        break;
                    }
                    if (Event.current.type == EventType.MouseDown && Event.current.button == 0
                        && Event.current.clickCount >= 2 && row.Contains(Event.current.mousePosition))
                    {
                        AddAlternative(def.defName);
                        Event.current.Use();
                        break;
                    }

                    if (DrawCandidateCard(row, def.defName, def.LabelCap.ToString(),
                        Mouse.IsOver(row) ? BuildApparelTooltip(def.defName, null, 0, 0) : null, Mouse.IsOver(row)))
                    {
                        metadataState.SelectedDefName = def.defName;
                    }
                }
            }, true, Mathf.Max(list.width, 280f));
        }

        private void AddAlternative(string defName)
        {
            if (set == null || !catalog.Footprints.TryGetValue(defName, out ApparelFootprint? footprint))
            {
                return;
            }

            if (EquipmentSetEditing.AddByFootprint(set, footprint))
            {
                if (selectedCells.Count == 0)
                {
                    ApparelSlotKey? first = FirstLayoutCell(footprint);
                    if (first.HasValue)
                    {
                        selectedCells.Add(first.Value);
                        SelectTabForCell(first.Value);
                        previewDefName = defName;
                        previewCells = new HashSet<ApparelSlotKey>(footprint.AllCells);
                        EnterCellContext(defName);
                    }
                }
                dirty = true;
                search = "";
            }
        }

        private ApparelSlotKey? FirstLayoutCell(ApparelFootprint footprint)
        {
            if (layout != null)
            {
                foreach (EquipmentViewTab tab in layout.Tabs)
                {
                    foreach (EquipmentViewRow row in tab.Rows)
                    {
                        foreach (ApparelSlotKey cell in row.Cells)
                        {
                            if (footprint.Cells.Contains(cell))
                            {
                                return cell;
                            }
                        }
                    }
                }
            }
            return footprint.Cells.FirstOrDefault();
        }

        /// <summary>
        /// State color of an item: the pinned compare reference is a blue state.
        /// The background never carries it (border-only visual language).
        /// </summary>
        private Color? ItemStateColor(string defName)
        {
            if (metadataState.Compare && string.Equals(metadataState.CompareDefName, defName, StringComparison.Ordinal))
            {
                return UiColors.CompareBlue;
            }
            return null;
        }

        private bool IsSelectedItem(string defName)
        {
            return string.Equals(metadataState.SelectedDefName, defName, StringComparison.Ordinal);
        }

        private void DrawMetadata(Rect area)
        {
            EquipmentMetadataPanel.Draw(area, set, catalog, metadataState, null, effectivePlan,
                SelectEditorDefFromMetadata);
        }
    }

    /// <summary>
    /// General Addable categories (R8): Primary = weapon/primary-equippable,
    /// Clothes/Equipment = apparel, Others = everything else. The def predicates
    /// stay in EquipmentDefRules so the editor and the pawn workspace agree.
    /// </summary>
    [Flags]
    internal enum EquipmentAddableCategory
    {
        None = 0,
        Primary = 1,
        Apparel = 2,
        Other = 4,
        All = Primary | Apparel | Other
    }

    internal static class EquipmentAddableCategoryRules
    {
        public static EquipmentAddableCategory Of(string? defName)
        {
            if (string.IsNullOrWhiteSpace(defName))
            {
                return EquipmentAddableCategory.None;
            }
            if (EquipmentDefRules.IsHandEquippable(defName))
            {
                return EquipmentAddableCategory.Primary;
            }
            return EquipmentDefRules.IsApparel(defName)
                ? EquipmentAddableCategory.Apparel
                : EquipmentAddableCategory.Other;
        }

        /// <summary>Keeps the filter inside the categories the current context offers.</summary>
        public static EquipmentAddableCategory Effective(EquipmentAddableCategory filter,
            EquipmentAddableCategory allowed)
        {
            if (allowed == EquipmentAddableCategory.None)
            {
                return EquipmentAddableCategory.All;
            }
            EquipmentAddableCategory selected = filter & allowed;
            return selected == EquipmentAddableCategory.None ? allowed : selected;
        }

        public static bool Allows(EquipmentAddableCategory filter,
            EquipmentAddableCategory allowed, string? defName)
        {
            EquipmentAddableCategory category = Of(defName);
            return category != EquipmentAddableCategory.None
                && (Effective(filter, allowed) & category) != EquipmentAddableCategory.None;
        }

        public static string Label(EquipmentAddableCategory category, bool compact)
        {
            switch (category)
            {
                case EquipmentAddableCategory.Primary:
                    return compact
                        ? AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Addable.PrimaryShort", "P")
                        : AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Addable.Primary", "Primary");
                case EquipmentAddableCategory.Apparel:
                    return compact
                        ? AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Addable.ApparelShort", "C")
                        : AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Addable.Apparel", "Clothes/Equipment");
                default:
                    return compact
                        ? AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Addable.OtherShort", "O")
                        : AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Addable.Other", "Others");
            }
        }

        public static string Tip(EquipmentAddableCategory category)
        {
            switch (category)
            {
                case EquipmentAddableCategory.Primary:
                    return AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Addable.PrimaryTip",
                        "Weapons and primary-equippable items.");
                case EquipmentAddableCategory.Apparel:
                    return AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Addable.ApparelTip",
                        "Apparel: clothes, armor and wearable equipment.");
                default:
                    return AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Addable.OtherTip",
                        "Everything else: food, medicine, drugs and materials.");
            }
        }
    }

    /// <summary>Three-chip Addable category bar shared by both Addable lists.</summary>
    internal static class EquipmentAddableFilterBar
    {
        public const float Height = 18f;

        public static EquipmentAddableCategory Draw(Rect rect,
            EquipmentAddableCategory filter, EquipmentAddableCategory allowed, bool compact,
            bool exclusive = false)
        {
            EquipmentAddableCategory effective = EquipmentAddableCategoryRules.Effective(filter, allowed);
            EquipmentAddableCategory next = effective;
            EquipmentAddableCategory[] categories =
            {
                EquipmentAddableCategory.Primary,
                EquipmentAddableCategory.Apparel,
                EquipmentAddableCategory.Other
            };
            float gap = UiSpacing.Micro;
            float width = Mathf.Max(0f, (rect.width - gap * 2f) / 3f);
            for (int index = 0; index < categories.Length; index++)
            {
                EquipmentAddableCategory category = categories[index];
                Rect chip = new Rect(rect.x + index * (width + gap), rect.y, width, rect.height);
                bool enabled = (allowed & category) != 0;
                bool selected = (effective & category) != 0;
                if (UiButtonBar.Button(chip, EquipmentAddableCategoryRules.Label(category, compact),
                        enabled, EquipmentAddableCategoryRules.Tip(category),
                        selected ? UiColors.CompareBlue : (Color?)null)
                    && enabled)
                {
                    if (exclusive)
                    {
                        next = selected && effective == category ? allowed : category;
                    }
                    else
                    {
                        next = selected ? next & ~category : next | category;
                    }
                }
            }
            if (next == EquipmentAddableCategory.None)
            {
                next = allowed;
            }
            return next;
        }
    }
}
