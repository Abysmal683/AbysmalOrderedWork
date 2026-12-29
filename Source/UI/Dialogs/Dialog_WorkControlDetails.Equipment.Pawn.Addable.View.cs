using System;
using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.Data;
using AbysmalOrderedWork.Localization;
using AbysmalOrderedWork.Services;
using AbysmalOrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI
{
    public partial class Dialog_WorkControlDetails
    {
        private void DrawAddable(Rect area, EquipmentEffectivePlan? plan, EquipmentCatalogSnapshot catalog)
        {
            Rect header = new Rect(area.x, area.y, area.width, 22f);
            float titleWidth = Mathf.Min(area.width, Mathf.Clamp(area.width * 0.38f, 48f, 76f));
            WorkPanel.DrawBoldRowText(new Rect(header.x, header.y, titleWidth, header.height),
                T("AbysmalOrderedWork.Equipment.Addable", "Addable"));
            string context = AddableContextLabel();
            Rect contextRect = new Rect(header.x + titleWidth + UiSpacing.Pad, header.y,
                Mathf.Max(0f, header.width - titleWidth - UiSpacing.Pad), header.height);
            Text.Anchor = TextAnchor.MiddleRight;
            Color contextColor = GUI.color;
            if (addableMode == AddableMode.CellFilter)
            {
                GUI.color = UiColors.WarningText;
            }
            Widgets.LabelEllipses(contextRect, context);
            GUI.color = contextColor;
            Text.Anchor = TextAnchor.UpperLeft;
            TooltipHandler.TipRegion(contextRect, context);

            Rect searchRect = new Rect(area.x, area.y + 26f, area.width, UiSpacing.ControlHeight);
            equipmentAddSearch = UiSearchField.Draw(searchRect, equipmentAddSearch,
                T("AbysmalOrderedWork.Equipment.AddSearchTip", "Search apparel, weapons or materials."));

            Rect filterRect = new Rect(area.x, area.y + 52f, area.width,
                EquipmentAddableFilterBar.Height);
            EquipmentAddableCategory nextCategory = DrawAddableCategoryBar(filterRect,
                addableCategory, AddableAllowedCategories());
            if (nextCategory != addableCategory)
            {
                addableCategory = nextCategory;
                InvalidateAddableCache();
            }

            Rect list = new Rect(area.x, area.y + 72f, area.width, Mathf.Max(0f, area.height - 72f));
            List<AddableCandidate> candidates = GetAddableCandidates(plan, catalog);
            if (!string.IsNullOrWhiteSpace(equipmentAddSearch))
            {
                string search = equipmentAddSearch.Trim();
                bool matchDetails = addableMode != AddableMode.RequiredGroup;
                candidates = candidates
                    .Where(candidate => candidate.Label.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0
                        || candidate.DefName.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0
                        || (matchDetails && candidate.Details.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0))
                    .ToList();
            }
            candidates = candidates
                .Where(candidate => candidate.Available)
                .ToList();
            if (candidates.Count == 0)
            {
                Widgets.Label(list, AddableEmptyLabel());
                return;
            }

            float rowHeight = 52f;
            UiScrollPane.Draw(list, ref equipmentAddScroll,
                Mathf.Max(list.height, candidates.Count * (rowHeight + UiSpacing.RowGap) + UiSpacing.RowGap), addScrollOwner,
                delegate(Rect view)
                {
                    UiRows rows = new UiRows(view, rowHeight, UiSpacing.RowGap);
                    foreach (AddableCandidate candidate in candidates)
                    {
                        if (addableMode == AddableMode.RequiredGroup)
                        {
                            DrawRequiredGroupCandidateRow(rows.Next(), candidate);
                            continue;
                        }
                        Thing? copy = candidate.AvailableCopy;
                        if (copy == null)
                        {
                            continue;
                        }
                        int freeCount = candidate.FreeCount;
                        Rect row = rows.Next();
                        Widgets.DrawBoxSolid(row, QualityUi.CardBackground(UiColors.Card, copy));
                        UiBorder.Draw(row);
                        bool hovered = Mouse.IsOver(row) || row.Contains(Event.current.mousePosition);
                        if (hovered)
                        {
                            UiBorder.DrawHover(row);
                        }
                        Rect icon = new Rect(row.x + UiSpacing.Pad, row.y + UiSpacing.Pad, 40f, row.height - UiSpacing.Medium);
                        Widgets.ThingIcon(icon, copy, 1f, null, false, 1f, false);
                        float textX = icon.xMax + 7f;
                        bool stored = candidate.Container != null;
                        float textRight = row.xMax - (stored ? 54f : 34f);
                        string details = candidate.Details;
                        Widgets.LabelEllipses(new Rect(textX, row.y + UiSpacing.Pad,
                            Mathf.Max(0f, textRight - textX), UiSpacing.CompactRowHeight), candidate.Label);
                        if (copy.TryGetQuality(out QualityCategory copyQuality))
                        {
                            QualityUi.DrawLabel(new Rect(textX, row.y + 22f,
                                Mathf.Max(0f, textRight - textX), UiSpacing.CompactRowHeight), details, copyQuality, true);
                        }
                        else
                        {
                            Widgets.LabelEllipses(new Rect(textX, row.y + 22f,
                                Mathf.Max(0f, textRight - textX), UiSpacing.CompactRowHeight), details);
                        }
                        Text.Font = GameFont.Tiny;
                        Color previous = GUI.color;
                        if (stored)
                        {
                            Widgets.ThingIcon(new Rect(row.xMax - 50f, row.y + UiSpacing.Pad, UiSpacing.IconSmall, UiSpacing.IconSmall),
                                candidate.Container!, 1f, null, false, 1f, false);
                        }
                        GUI.color = UiColors.WarningText;
                        Widgets.Label(new Rect(row.xMax - 30f, row.y + UiSpacing.Pad, 26f, UiSpacing.MediumLarge),
                            "x" + freeCount);
                        if (candidate.IsForbidden || copy.IsForbidden(pawn))
                        {
                            GUI.color = UiColors.WarningText;
                            Widgets.Label(new Rect(row.xMax - 30f, row.yMax - 15f, 26f, UiSpacing.MediumLarge), "F");
                        }
                        GUI.color = previous;
                        Text.Font = GameFont.Small;

                        if (string.IsNullOrEmpty(candidate.Tooltip))
                        {
                            candidate.Tooltip = AddableTooltip(copy);
                        }
                        string tooltip = candidate.Tooltip
                            + (stored
                                ? "\n" + T("AbysmalOrderedWork.Equipment.StoredIn", "Stored in")
                                    + ": " + candidate.Container!.LabelCap
                                : "")
                            + "\n" + T("AbysmalOrderedWork.Equipment.EquipDirect",
                                "Click to use this exact copy.");
                        TooltipHandler.TipRegion(row, tooltip);

                        if (Event.current.type == EventType.MouseDown && Event.current.button == 1
                            && (Mouse.IsOver(row) || row.Contains(Event.current.mousePosition)))
                        {
                            OpenAddableMenu(copy);
                            Event.current.Use();
                            return;
                        }
                        if (Widgets.ButtonInvisible(row))
                        {
                            AddCandidate(copy, candidate);
                        }
                    }
                });
        }

        private static string AddableTooltip(Thing thing)
        {
            string text = thing.LabelCap.ToString();
            if (thing is Book book)
            {
                if (!string.IsNullOrWhiteSpace(book.DescriptionDetailed))
                {
                    text += "\n\n" + book.DescriptionDetailed;
                }
                string inspect = book.GetInspectString();
                if (!string.IsNullOrWhiteSpace(inspect))
                {
                    text += "\n\n" + inspect;
                }
                return text;
            }
            return text + "\n" + ThingDetails(thing);
        }

        /// <summary>
        /// P1: the workspace Addable chips use expressive, context-aware text
        /// (Hand weapons / Apparel / Other items) instead of the editor's P/C/O.
        /// </summary>
        private string AddableCategoryLabel(EquipmentAddableCategory category)
        {
            switch (category)
            {
                case EquipmentAddableCategory.Primary:
                    return T("AbysmalOrderedWork.Equipment.Addable.HandWeapons", "Hand weapons");
                case EquipmentAddableCategory.Apparel:
                    return T("AbysmalOrderedWork.Equipment.Apparel", "Apparel");
                default:
                    return T("AbysmalOrderedWork.Equipment.Addable.OtherItems", "Other items");
            }
        }

        private EquipmentAddableCategory DrawAddableCategoryBar(Rect rect,
            EquipmentAddableCategory filter, EquipmentAddableCategory allowed)
        {
            EquipmentAddableCategory effective =
                EquipmentAddableCategoryRules.Effective(filter, allowed);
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
                if (UiButtonBar.Button(chip, AddableCategoryLabel(category), enabled,
                        EquipmentAddableCategoryRules.Tip(category),
                        selected ? UiColors.CompareBlue : (Color?)null)
                    && enabled)
                {
                    next = selected && effective == category ? allowed : category;
                }
            }
            if (next == EquipmentAddableCategory.None)
            {
                next = allowed;
            }
            return next;
        }

        private string AddableEmptyLabel()
        {
            if (addableMode == AddableMode.RequiredGroup)
            {
                PawnWorkOrder? entry = AbysmalOrderedWorkGameComponent.GetOrCreate()?.GetEntry(pawn);
                return RequiredAddableTargetGroupId(entry) == null
                    ? T("AbysmalOrderedWork.Equipment.RequiredPanel.NoGroupTarget",
                        "Select a required group or press + in Required.")
                    : T("AbysmalOrderedWork.Equipment.NoAddableDefs", "No items match.");
            }
            return T("AbysmalOrderedWork.Equipment.NoAddable", "No available copies.");
        }

        private void DrawRequiredGroupCandidateRow(Rect row, AddableCandidate candidate)
        {
            Widgets.DrawBoxSolid(row, UiColors.Card);
            bool hovered = Mouse.IsOver(row) || row.Contains(Event.current.mousePosition);
            UiBorder.Draw(row, UiBorderStyle.Standard, false, hovered);
            ThingDef? def = DefDatabase<ThingDef>.GetNamedSilentFail(candidate.DefName);
            Rect icon = new Rect(row.x + UiSpacing.Pad, row.y + UiSpacing.Pad, 40f,
                row.height - UiSpacing.Medium);
            if (def?.uiIcon != null)
            {
                GUI.DrawTexture(icon, def.uiIcon, ScaleMode.ScaleToFit, true);
            }
            float textX = icon.xMax + 7f;
            const float markWidth = 16f;
            float textWidth = Mathf.Max(0f, row.xMax - textX - UiSpacing.RowPadding - markWidth);
            Widgets.LabelEllipses(new Rect(textX, row.y + UiSpacing.Pad, textWidth, UiSpacing.CompactRowHeight),
                candidate.Label);
            Widgets.LabelEllipses(new Rect(textX, row.y + 22f, textWidth, UiSpacing.CompactRowHeight),
                candidate.Details);
            // N24: every candidate shows a dot: yellow = in this group, blue = added
            // extra, red = removed from the original tag list, gray = elsewhere.
            Color previousMark = GUI.color;
            GUI.color = AddableGroupMarkColor(candidate.GroupMark);
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.UpperRight;
            Widgets.Label(new Rect(row.xMax - 16f, row.y + UiSpacing.Pad, 12f, 16f), "●");
            Text.Anchor = TextAnchor.UpperLeft;
            Text.Font = GameFont.Small;
            GUI.color = previousMark;
            string markLabel = AddableGroupMarkLabel(candidate.GroupMark);
            string tooltip = candidate.Tooltip
                + (markLabel.Length > 0 ? "\n" + markLabel : "")
                + "\n" + (candidate.GroupMark == AddableGroupMark.RemovedFromGroup
                    ? T("AbysmalOrderedWork.Equipment.Addable.ReaddTip",
                        "Click to re-add this item to the group.")
                    : candidate.GroupMark == AddableGroupMark.InGroup
                        || candidate.GroupMark == AddableGroupMark.AddedExtra
                        ? T("AbysmalOrderedWork.Equipment.Addable.RemoveFromGroupTip",
                            "Click to remove this item from the group.")
                        : candidate.GroupMark == AddableGroupMark.Deactivated
                            ? T("AbysmalOrderedWork.Equipment.Addable.ToggleGroupTip",
                                "Click to toggle this item in the group.")
                            : T("AbysmalOrderedWork.Equipment.Addable.AddToGroupTip",
                                "Click to add this item to the group."));
            TooltipHandler.TipRegion(row, tooltip);
            if (Widgets.ButtonInvisible(row))
            {
                ToggleRequiredGroupDef(candidate.DefName);
            }
        }

        private static Color AddableGroupMarkColor(AddableGroupMark mark)
        {
            switch (mark)
            {
                case AddableGroupMark.InGroup:
                    return UiColors.PrimaryState;
                case AddableGroupMark.AddedExtra:
                    return UiColors.CompareBlue;
                case AddableGroupMark.RemovedFromGroup:
                case AddableGroupMark.Deactivated:
                    return UiColors.Forced;
                default:
                    return UiColors.DisabledText;
            }
        }

        private string AddableGroupMarkLabel(AddableGroupMark mark)
        {
            switch (mark)
            {
                case AddableGroupMark.InGroup:
                    return T("AbysmalOrderedWork.Equipment.Addable.DotInGroup", "In this group");
                case AddableGroupMark.AddedExtra:
                    return T("AbysmalOrderedWork.Equipment.Addable.DotAddedExtra",
                        "Added extra to this group");
                case AddableGroupMark.RemovedFromGroup:
                    return T("AbysmalOrderedWork.Equipment.Addable.DotRemoved",
                        "Removed from the original list (re-addable)");
                case AddableGroupMark.Deactivated:
                    return T("AbysmalOrderedWork.Equipment.Addable.DotDeactivated",
                        "Deactivated by a higher-priority group or copy");
                default:
                    return T("AbysmalOrderedWork.Equipment.Addable.DotNone", "Not in a group");
            }
        }

        private string AddableContextLabel()
        {
            if (addableMode == AddableMode.RequiredGroup)
            {
                return string.IsNullOrWhiteSpace(requiredDraftGroupId)
                    ? T("AbysmalOrderedWork.Equipment.Addable.RequiredGroup", "Required group")
                    : T("AbysmalOrderedWork.Equipment.Addable.RequiredGroupDraft", "New group");
            }
            if (addableMode == AddableMode.Primary)
            {
                return T("AbysmalOrderedWork.Equipment.Weapons", "Weapons");
            }
            if (addableMode == AddableMode.Inventory)
            {
                return T("AbysmalOrderedWork.Equipment.Inventory", "Inventory");
            }
            if (addableMode == AddableMode.CellFilter)
            {
                return SelectedCellsLabel();
            }
            return T("AbysmalOrderedWork.Equipment.Apparel", "Apparel");
        }
    }
}
