using System;
using System.Collections.Generic;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Data;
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
        private void DrawPawnInventory(Rect area, PawnWorkOrder? order,
            EquipmentEffectivePlan? plan)
        {
            if (Event.current.type == EventType.MouseDown)
            {
                ClearExpectedDragState();
            }
            if (equipmentInventoryExpectedView)
            {
                DrawExpectedInventory(area, order, plan);
                return;
            }

            List<InventoryEntry> entries = GetInventoryEntries();
            List<EquipmentDressTracker.PendingInventoryJob> pending =
                EquipmentDressTracker.PendingInventory(pawn);
            string? forcedDef = PrimaryEquipmentPolicy.LockedDefName(order);
            string? primaryDef = pawn.equipment?.Primary?.def?.defName;
            HashSet<string>? cleanRequired = CleanRequiredDefs(plan);
            float modeWidth = Mathf.Min(56f, Mathf.Max(0f, area.width));
            Rect viewToggle = new Rect(area.x, area.y, modeWidth, UiSpacing.CompactRowHeight);
            if (UiButtonBar.ButtonEllipsis(viewToggle, T("AbysmalOrderedWork.Equipment.InventoryView.Actual", "Actual"),
                true, T("AbysmalOrderedWork.Equipment.InventoryView.ActualTip",
                    "Show what this pawn is carrying right now.")))
            {
                equipmentInventoryExpectedView = true;
                equipmentInventoryExpectedScroll = Vector2.zero;
                ClearExpectedDragState();
            }
            bool showMore = area.width >= modeWidth + 56f + UiSpacing.Small;
            float moreWidth = showMore ? 56f : 0f;
            Rect more = new Rect(area.xMax - moreWidth, area.y, moreWidth, UiSpacing.CompactRowHeight);
            Rect inventoryHeader = new Rect(area.x + modeWidth + UiSpacing.Pad, area.y,
                Mathf.Max(0f, area.width - modeWidth - moreWidth - UiSpacing.Small), 22f);
            if (inventoryHeader.width > 0f)
            {
                WorkPanel.DrawBoldRowText(inventoryHeader,
                    T("AbysmalOrderedWork.Equipment.Inventory", "Inventory") + " · " + entries.Count
                    + (pending.Count > 0 ? " + " + pending.Count : ""));
                if (Widgets.ButtonInvisible(inventoryHeader))
                {
                    ToggleAddableMode(AddableMode.Inventory);
                }
            }
            if (showMore && UiButtonBar.ButtonEllipsis(more,
                T("AbysmalOrderedWork.Equipment.More", "More"),
                true,
                T("AbysmalOrderedWork.Equipment.MoreTip", "Inventory actions.")))
            {
                OpenInventoryMoreMenu(entries, order, plan);
            }
            Rect list = new Rect(area.x, area.y + UiSpacing.ControlHeight, area.width, Mathf.Max(0f, area.height - UiSpacing.ControlHeight));
            float gridWidth = Mathf.Max(0f, list.width - UiSpacing.Large);
            Rect gridArea = new Rect(0f, 0f, gridWidth, list.height);
            int columns = UiFlowGrid.Columns(gridArea);
            float size = UiFlowGrid.CellSize(gridArea, columns);
            float contentHeight = UiFlowGrid.ContentHeight(entries.Count + pending.Count + 1, columns, size);
            UiScrollPane.Draw(list, ref equipmentInventoryScroll, contentHeight, inventoryScrollOwner,
                delegate(Rect view)
                {
                    DrawInventoryAddTile(UiFlowGrid.Cell(view, 0, columns, size));
                    for (int i = 0; i < pending.Count; i++)
                    {
                        DrawPendingInventoryCard(
                            UiFlowGrid.Cell(view, 1 + i, columns, size), pending[i]);
                    }
                    for (int i = 0; i < entries.Count; i++)
                    {
                        InventoryEntry entry = entries[i];
                        Rect card = UiFlowGrid.Cell(view, 1 + pending.Count + i, columns, size);
                        windowDragPriority.BlockOver(card);
                        Color? cardState = PersonalBorderState(entry, forcedDef, primaryDef,
                            cleanRequired, out string? stateLine);
                        string tooltip = (entry.Kind == InventoryCellKind.Primary
                                ? T("AbysmalOrderedWork.Equipment.PrimaryWeapon", "Primary weapon") + ": "
                                : entry.Carried
                                    ? T("AbysmalOrderedWork.Equipment.Carried", "Carried") + ": "
                                    : "") + entry.Thing.LabelCap + " x" + entry.Count
                            + (stateLine != null ? "\n" + stateLine : "")
                            + "\n" + T("AbysmalOrderedWork.Equipment.Quality", "Quality") + ": "
                            + QualityLabel(entry.Thing)
                            + "\n" + T("AbysmalOrderedWork.Equipment.Metadata.Material", "Material") + ": "
                            + (entry.Thing.Stuff?.LabelCap.ToString() ?? "—")
                            + (entry.Thing.def.useHitPoints
                                ? "\n" + T("AbysmalOrderedWork.Equipment.Durability", "Durability") + ": "
                                    + entry.Thing.HitPoints + "/" + entry.Thing.MaxHitPoints
                                : "")
                            + (string.IsNullOrEmpty(BiocodedLine(entry.Thing))
                                ? ""
                                : "\n" + BiocodedLine(entry.Thing));
                        if (Event.current.type == EventType.MouseDown && Event.current.button == 1
                            && (Mouse.IsOver(card) || card.Contains(Event.current.mousePosition)))
                        {
                            if (entry.Kind == InventoryCellKind.Primary)
                            {
                                PawnWorkOrder? weaponOrder =
                                    AbysmalOrderedWorkGameComponent.GetOrCreate()?.GetEntry(pawn);
                                OpenPrimaryMenu(entry.Thing as ThingWithComps, weaponOrder,
                                    PrimaryEquipmentPolicy.LockedDefName(weaponOrder));
                            }
                            else if (entry.Kind == InventoryCellKind.Carry)
                            {
                                OpenCarryMenu(entry);
                            }
                            else
                            {
                                OpenInventoryMenu(entry);
                            }
                            Event.current.Use();
                            return;
                        }
                        // P2/A5: Personal (Actual) is a read-only printout; cards carry
                        // no selected state, only the "+" cell does.
                        bool hovered = Mouse.IsOver(card) || card.Contains(Event.current.mousePosition);
                        if (hovered)
                        {
                            TooltipHandler.TipRegion(card, tooltip);
                        }
                        Widgets.DrawBoxSolid(card, QualityUi.CardBackground(UiColors.Card, entry.Thing));
                        UiBorder.Draw(card, UiBorderStyle.Standard, false, hovered, cardState);
                        Widgets.ThingIcon(card.ContractedBy(UiSpacing.Pad), entry.Thing, 1f, null, false, 1f, false);
                        Text.Font = GameFont.Tiny;
                        Color previous = GUI.color;
                        GUI.color = UiColors.WarningText;
                        Widgets.Label(new Rect(card.x + UiSpacing.Micro, card.yMax - UiSpacing.LargeGap, 30f, UiSpacing.MediumLarge),
                            "x" + entry.Count);
                        GUI.color = previous;
                        Text.Font = GameFont.Small;
                    }
                });
        }

        /// <summary>
        /// N18 personal border language: yellow = equipped and it is the
        /// forced/locked one; orange = equipped without lock or mismatch; red =
        /// locked/forced, not equipped and available; blue = carried in hand;
        /// near-black = extra (Clean would discard); default gray = inventory default.
        /// Also returns the tooltip line that clarifies the color.
        /// </summary>
        private Color? PersonalBorderState(InventoryEntry entry, string? forcedDef,
            string? primaryDef, HashSet<string>? cleanRequired, out string? stateLine)
        {
            bool isPrimary = entry.Kind == InventoryCellKind.Primary;
            bool isLockedDef = forcedDef != null
                && string.Equals(entry.Thing.def.defName, forcedDef,
                    StringComparison.Ordinal);
            bool primaryIsLockedDef = forcedDef != null
                && string.Equals(primaryDef, forcedDef, StringComparison.Ordinal);
            bool hasCleanRequirement = cleanRequired != null;
            bool cleanProtected = cleanRequired != null
                && cleanRequired.Contains(entry.Thing.def.defName);
            PersonalCardBorderState state = EquipmentInventoryViewRules.ClassifyPersonalCard(
                isPrimary, isLockedDef, entry.Carried, primaryIsLockedDef,
                hasCleanRequirement, cleanProtected);
            switch (state)
            {
                case PersonalCardBorderState.EquippedLocked:
                    stateLine = T("AbysmalOrderedWork.Equipment.PersonalState.EquippedLocked",
                        "Equipped and locked");
                    return UiColors.PrimaryState;
                case PersonalCardBorderState.EquippedUnlocked:
                    stateLine = T("AbysmalOrderedWork.Equipment.PersonalState.EquippedUnlocked",
                        "Equipped without lock");
                    return UiColors.WarningText;
                case PersonalCardBorderState.LockedNotEquipped:
                    stateLine = T("AbysmalOrderedWork.Equipment.PersonalState.LockedNotEquipped",
                        "Locked but not equipped");
                    return UiColors.Forced;
                case PersonalCardBorderState.Carried:
                    // N6: blue only for the thing held in the carry tracker.
                    stateLine = T("AbysmalOrderedWork.Equipment.PersonalState.Carried",
                        "Carried in hand");
                    return UiColors.CompareBlue;
                case PersonalCardBorderState.Extra:
                    stateLine = T("AbysmalOrderedWork.Equipment.PersonalState.Extra",
                        "Extra (Clean would discard)");
                    return UiColors.ExtraDark;
                default:
                    stateLine = null;
                    return null;
            }
        }

        /// <summary>
        /// N18: defs Clean keeps, read from the single source of truth
        /// <see cref="InventoryCleanupService.RequiredDefsFor"/> so the border
        /// language cannot drift from what Clean discards. Null when there is no
        /// resolved plan to compare against, or when Clean would discard nothing.
        /// </summary>
        private static HashSet<string>? CleanRequiredDefs(EquipmentEffectivePlan? plan)
        {
            EquipmentPlan? resolved = plan?.ResolvedPlan;
            if (resolved == null)
            {
                return null;
            }
            // Same early exit as the cleanup service: with nothing required at all
            // it never discards anything, so no item is painted as extra.
            if (resolved.InventoryEntries.Count == 0
                && string.IsNullOrWhiteSpace(resolved.PrimaryEquipmentDefName)
                && resolved.Selections.Count == 0)
            {
                return null;
            }
            return InventoryCleanupService.RequiredDefsFor(resolved);
        }

        private void DrawInventoryAddTile(Rect card)
        {
            Widgets.DrawBoxSolid(card, UiColors.Card);
            bool hovered = Mouse.IsOver(card) || card.Contains(Event.current.mousePosition);
            UiBorder.Draw(card, UiBorderStyle.Standard, addableMode == AddableMode.Inventory, hovered);
            Text.Font = GameFont.Medium;
            Text.Anchor = TextAnchor.MiddleCenter;
            Widgets.Label(card, "+");
            Text.Anchor = TextAnchor.UpperLeft;
            Text.Font = GameFont.Small;
            TooltipHandler.TipRegion(card,
                T("AbysmalOrderedWork.Equipment.AddFromMap", "Add from map"));
            if (Widgets.ButtonInvisible(card))
            {
                ToggleAddableMode(AddableMode.Inventory);
            }
        }

        private void DrawPendingInventoryCard(Rect card,
            EquipmentDressTracker.PendingInventoryJob pending)
        {
            Widgets.DrawBoxSolid(card, UiColors.Card);
            UiBorder.Draw(card);
            Widgets.ThingIcon(card.ContractedBy(UiSpacing.Pad), pending.Thing, 0.35f, null, false, 1f, false);
            Text.Font = GameFont.Tiny;
            Color textColor = GUI.color;
            GUI.color = UiColors.WarningText;
            Widgets.Label(new Rect(card.xMax - 28f, card.yMax - UiSpacing.LargeGap, 26f, UiSpacing.MediumLarge),
                "+" + pending.Count);
            GUI.color = textColor;
            Text.Font = GameFont.Small;
            TooltipHandler.TipRegion(card,
                T("AbysmalOrderedWork.Equipment.Incoming", "Incoming") + ": "
                + pending.Thing.LabelCap + " x" + pending.Count);
        }

    }
}
