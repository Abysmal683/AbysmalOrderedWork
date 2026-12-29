using System;
using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Data;
using AbysmalOrderedWork.Localization;
using AbysmalOrderedWork.Services;
using AbysmalOrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI
{
    public partial class Dialog_WorkControlDetails
    {        private void DrawPawnWeapons(Rect area, EquipmentCatalogSnapshot catalog,
            List<EquipmentSet> sets)
        {
            UiRows rows = new UiRows(area, 22f, UiSpacing.RowGap);
            Rect header = rows.Next(22f);
            float equipWidth = Mathf.Min(header.width,
                Mathf.Clamp(header.width * 0.42f, 56f, 112f));
            WorkPanel.DrawBoldRowText(new Rect(header.x, header.y,
                Mathf.Max(20f, header.width - equipWidth - UiSpacing.Pad), header.height),
                T("AbysmalOrderedWork.Equipment.WeaponsEquipables", "Primary hand"));
            PawnWorkOrder? weaponOrder = AbysmalOrderedWorkGameComponent.GetOrCreate()?.GetEntry(pawn);

            ThingWithComps? primary = pawn.equipment?.Primary;
            ThingWithComps? pending = EquipmentDressTracker.PendingEquip(pawn).FirstOrDefault();
            ThingWithComps? display = primary ?? pending;
            string? forcedDef = PrimaryEquipmentPolicy.LockedDefName(weaponOrder);
            bool primaryForced = forcedDef != null
                && display != null
                && string.Equals(forcedDef, display.def.defName, StringComparison.Ordinal);
            bool primaryMismatch = forcedDef != null && !primaryForced;
            Rect primaryEquip = new Rect(header.xMax - equipWidth, header.y,
                equipWidth, UiSpacing.CompactRowHeight);
            if (UiButtonBar.ButtonEllipsis(primaryEquip,
                T("AbysmalOrderedWork.Equipment.EquipPrimary", "Equip"),
                weaponOrder != null,
                T("AbysmalOrderedWork.Equipment.EquipPrimaryTip",
                    "Builds only primary weapon jobs. Apparel and inventory are untouched.")))
            {
                int result = EquipmentExecutionService.EquipNow(pawn, weaponOrder,
                    catalog, sets, queue: UiKeyBindings.QueueOrder, primaryOnly: true);
                if (result > 0)
                {
                    Messages.Message(string.Format(
                        T("AbysmalOrderedWork.Equipment.EquipQueued", "Queued {0} equipment job(s)."),
                        result), MessageTypeDefOf.TaskCompletion, false);
                }
                else if (result == 0)
                {
                    Messages.Message(T("AbysmalOrderedWork.Equipment.PrimaryEquipNothing",
                        "No primary equipment change."), MessageTypeDefOf.RejectInput, false);
                }
                else
                {
                    Messages.Message(T("AbysmalOrderedWork.Equipment.EquipNothing",
                        "No active equipment plan."), MessageTypeDefOf.RejectInput, false);
                }
            }
            Rect card = rows.Next(Mathf.Min(UiCard.RowHeight(true), Mathf.Max(44f, rows.Remaining.height)));
            Widgets.DrawBoxSolid(card, QualityUi.CardBackground(UiColors.Card, display));
            bool primarySelected = addableMode == AddableMode.Primary;
            bool hovered = Mouse.IsOver(card) || card.Contains(Event.current.mousePosition);
            Color? primaryState = primaryForced
                ? UiColors.Forced
                : (primaryMismatch ? UiColors.WarningText : (Color?)null);
            UiBorder.Draw(card, UiBorderStyle.Standard, primarySelected, hovered, primaryState);
            if (primaryForced)
            {
                Color gold = new Color(0.82f, 0.64f, 0.24f);
                float lx = card.xMax - 11f;
                float ly = card.y + 2f;
                Widgets.DrawBoxSolid(new Rect(lx + 1f, ly + 4f, 8f, 5f), gold);
                Widgets.DrawBoxSolid(new Rect(lx + 1f, ly + 1f, 2f, 4f), gold);
                Widgets.DrawBoxSolid(new Rect(lx + 7f, ly + 1f, 2f, 4f), gold);
                Widgets.DrawBoxSolid(new Rect(lx + 1f, ly + 1f, 8f, 2f), gold);
            }

            Rect iconRect = new Rect(card.x + UiSpacing.RowPadding, card.y + UiSpacing.Pad, 38f,
                Mathf.Max(34f, card.height - UiSpacing.Medium));
            if (primary != null)
            {
                Widgets.ThingIcon(iconRect, primary, 1f, null, false, 1f, false);
            }
            else if (pending != null)
            {
                Widgets.ThingIcon(iconRect, pending, 0.35f, null, false, 1f, false);
            }

            Rect ghostRect = new Rect(card.xMax - 38f, card.y + UiSpacing.RowPadding, 32f,
                Mathf.Max(UiSpacing.RowHeight, card.height - UiSpacing.MediumLarge));
            if (primary != null && pending != null)
            {
                Widgets.ThingIcon(ghostRect, pending, 0.35f, null, false, 1f, false);
            }

            float textX = iconRect.xMax + UiSpacing.Small;
            float textRight = primary != null ? ghostRect.x : card.xMax - UiSpacing.RowPadding;
            float textWidth = Mathf.Max(0f, textRight - textX - UiSpacing.Pad);
            string quality = QualityLabel(display);
            string durability = display != null
                ? display.HitPoints + "/" + display.MaxHitPoints
                : "—";
            if (display != null && display.TryGetQuality(out QualityCategory primaryQuality))
            {
                QualityUi.DrawLabel(new Rect(textX, card.y + UiSpacing.Pad, textWidth, 22f), quality,
                    primaryQuality);
            }
            else
            {
                Widgets.Label(new Rect(textX, card.y + UiSpacing.Pad, textWidth, 22f), quality);
            }
            Widgets.Label(new Rect(textX, card.y + UiSpacing.ControlHeight, textWidth, UiSpacing.CompactRowHeight), durability);

            string tooltip = T("AbysmalOrderedWork.Equipment.PrimaryWeapon", "Primary weapon")
                + ": " + (primary?.LabelCap.ToString() ?? T("AbysmalOrderedWork.Equipment.None", "None"));
            if (primary != null)
            {
                tooltip += "\n" + T("AbysmalOrderedWork.Equipment.Quality", "Quality") + ": "
                    + QualityLabel(primary)
                    + "\n" + T("AbysmalOrderedWork.Equipment.Metadata.Material", "Material") + ": "
                    + (primary.Stuff?.LabelCap.ToString() ?? "—")
                    + "\n" + T("AbysmalOrderedWork.Equipment.Durability", "Durability") + ": "
                    + primary.HitPoints + "/" + primary.MaxHitPoints
                    + (string.IsNullOrEmpty(BiocodedLine(primary))
                        ? ""
                        : "\n" + BiocodedLine(primary));
            }
            if (pending != null)
            {
                tooltip += "\n" + T("AbysmalOrderedWork.Equipment.Equipping", "Equipping") + ": "
                    + pending.LabelCap;
            }
            if (forcedDef != null)
            {
                tooltip += "\n" + T("AbysmalOrderedWork.Equipment.PrimaryForced", "Forced primary")
                    + ": " + DefLabel(forcedDef);
            }
            TooltipHandler.TipRegion(card, tooltip);

            if (Event.current.type == EventType.MouseDown && Event.current.button == 1
                && (Mouse.IsOver(card) || card.Contains(Event.current.mousePosition)))
            {
                OpenPrimaryMenu(display, weaponOrder, forcedDef);
                Event.current.Use();
                return;
            }
            if (Widgets.ButtonInvisible(card))
            {
                ToggleAddableMode(AddableMode.Primary);
            }
        }

        private void OpenPrimaryMenu(ThingWithComps? primary,
            PawnWorkOrder? entry, string? forcedDef)
        {
            List<FloatMenuOption> options = new List<FloatMenuOption>();
            if (entry != null)
            {
                string? thisDef = primary?.def?.defName;
                bool hasForced = !string.IsNullOrWhiteSpace(forcedDef);
                bool thisForced = hasForced && thisDef != null
                    && string.Equals(forcedDef, thisDef, StringComparison.Ordinal);
                if (thisDef != null && !thisForced)
                {
                    options.Add(new FloatMenuOption(
                        T("AbysmalOrderedWork.Equipment.ForcePrimary", "Force primary"),
                        delegate { SetPrimaryForced(entry, thisDef, true); }));
                }
                if (hasForced)
                {
                    // N8: always offer Unforce when any weapon is forced; when a
                    // different weapon is forced both Force and Unforce appear.
                    options.Add(new FloatMenuOption(
                        T("AbysmalOrderedWork.Equipment.UnforcePrimary", "Unforce primary"),
                        delegate { SetPrimaryForced(entry, forcedDef!, false); }));
                }
            }
            if (primary != null)
            {
                options.Add(new FloatMenuOption(
                    T("AbysmalOrderedWork.Equipment.MovePrimaryToInventory", "Move to inventory"),
                    delegate
                    {
                        if (!EquipmentExecutionService.DropPrimary(pawn, true))
                        {
                            Messages.Message(T("AbysmalOrderedWork.Equipment.PrimaryActionFailed",
                                "Could not move the primary weapon."), MessageTypeDefOf.RejectInput, false);
                        }
                    }));
                options.Add(new FloatMenuOption(
                    T("AbysmalOrderedWork.Equipment.InfoCard", "Info card"),
                    delegate
                    {
                        Find.WindowStack.Add(new Dialog_InfoCard(primary, null));
                    }));
                options.Add(new FloatMenuOption(
                    T("AbysmalOrderedWork.Equipment.DropPrimary", "Drop on the ground"),
                    delegate
                    {
                        if (!EquipmentExecutionService.DropPrimary(pawn, false))
                        {
                            Messages.Message(T("AbysmalOrderedWork.Equipment.PrimaryActionFailed",
                                "Could not drop the primary weapon."), MessageTypeDefOf.RejectInput, false);
                        }
                    }));
            }
            else
            {
                options.Add(new FloatMenuOption(T("AbysmalOrderedWork.Equipment.None", "None"), null));
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private void SetPrimaryForced(PawnWorkOrder entry, string defName, bool forced)
        {
            PrimaryEquipmentPolicy.SetLocked(entry, forced ? defName : null);
            InventoriesChanged();
        }

    }
}
