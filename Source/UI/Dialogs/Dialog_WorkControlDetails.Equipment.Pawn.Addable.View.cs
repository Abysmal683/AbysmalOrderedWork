using System;
using System.Collections.Generic;
using System.Linq;
using OrderedWork.Localization;
using OrderedWork.Services;
using OrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;

namespace OrderedWork.UI
{
    public partial class Dialog_WorkControlDetails
    {
        private void DrawAddable(Rect area, EquipmentEffectivePlan? plan, EquipmentCatalogSnapshot catalog)
        {
            Rect header = new Rect(area.x, area.y, area.width, 22f);
            float titleWidth = Mathf.Min(area.width, Mathf.Clamp(area.width * 0.38f, 48f, 76f));
            Widgets.LabelEllipses(new Rect(header.x, header.y, titleWidth, header.height),
                T("OrderedWork.Equipment.Addable", "Addable"));
            string context = AddableContextLabel();
            Rect contextRect = new Rect(header.x + titleWidth + 4f, header.y,
                Mathf.Max(0f, header.width - titleWidth - 4f), header.height);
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

            Rect searchRect = new Rect(area.x, area.y + 26f, area.width, 24f);
            equipmentAddSearch = UiSearchField.Draw(searchRect, equipmentAddSearch,
                T("OrderedWork.Equipment.AddSearchTip", "Search apparel, weapons or materials."));

            Rect filterRect = new Rect(area.x, area.y + 52f, area.width,
                EquipmentAddableFilterBar.Height);
            EquipmentAddableCategory nextCategory = EquipmentAddableFilterBar.Draw(filterRect,
                addableCategory, AddableAllowedCategories(), true);
            if (nextCategory != addableCategory)
            {
                addableCategory = nextCategory;
                equipmentAddCandidates = null;
                equipmentAddCacheTick = -1;
                addableScanActive = false;
                addableScanKey = "";
            }

            Rect list = new Rect(area.x, area.y + 72f, area.width, Mathf.Max(0f, area.height - 72f));
            List<AddableCandidate> candidates = GetAddableCandidates(plan, catalog);
            if (!string.IsNullOrWhiteSpace(equipmentAddSearch))
            {
                string search = equipmentAddSearch.Trim();
                candidates = candidates
                    .Where(candidate => candidate.Label.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0
                        || candidate.DefName.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0
                        || candidate.Details.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0)
                    .ToList();
            }
            candidates = candidates
                .Where(candidate => candidate.Available)
                .ToList();
            if (candidates.Count == 0)
            {
                Widgets.Label(list, T("OrderedWork.Equipment.NoAddable", "No available copies."));
                return;
            }

            float rowHeight = 52f;
            UiScrollPane.Draw(list, ref equipmentAddScroll,
                Mathf.Max(list.height, candidates.Count * (rowHeight + 4f) + 4f), addScrollOwner,
                delegate(Rect view)
                {
                    UiRows rows = new UiRows(view, rowHeight, 4f);
                    foreach (AddableCandidate candidate in candidates)
                    {
                        Thing? copy = candidate.AvailableCopy;
                        if (copy == null)
                        {
                            continue;
                        }
                        int freeCount = candidate.FreeCount;
                        Rect row = rows.Next();
                        Widgets.DrawBoxSolid(row, UiColors.Card);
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
                            Mathf.Max(0f, textRight - textX), 20f), candidate.Label);
                        Widgets.LabelEllipses(new Rect(textX, row.y + 22f,
                            Mathf.Max(0f, textRight - textX), 20f), details);
                        Text.Font = GameFont.Tiny;
                        Color previous = GUI.color;
                        if (stored)
                        {
                            Widgets.ThingIcon(new Rect(row.xMax - 50f, row.y + 4f, 16f, 16f),
                                candidate.Container!, 1f, null, false, 1f, false);
                        }
                        GUI.color = UiColors.WarningText;
                        Widgets.Label(new Rect(row.xMax - 30f, row.y + 4f, 26f, UiSpacing.MediumLarge),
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
                                ? "\n" + T("OrderedWork.Equipment.StoredIn", "Stored in")
                                    + ": " + candidate.Container!.LabelCap
                                : "")
                            + "\n" + T("OrderedWork.Equipment.EquipDirect",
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

        private string AddableContextLabel()
        {
            if (addableMode == AddableMode.Primary)
            {
                return T("OrderedWork.Equipment.Weapons", "Weapons");
            }
            if (addableMode == AddableMode.Inventory)
            {
                return T("OrderedWork.Equipment.Inventory", "Inventory");
            }
            if (addableMode == AddableMode.CellFilter)
            {
                return SelectedCellsLabel();
            }
            return T("OrderedWork.Equipment.Apparel", "Apparel");
        }
    }
}
