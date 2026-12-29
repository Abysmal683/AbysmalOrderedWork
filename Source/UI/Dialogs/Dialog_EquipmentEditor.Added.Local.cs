using System;
using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.Core;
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
        private void DrawLocalRowPreview(Rect card, string defName, CellRule? rule,
            Color? stateColor, bool showDragHandle)
        {
            // R16: preview reads every label/state/color from the live set and
            // effective plan instead of captured drag-start strings.
            string label = DefLabel(defName);
            Color? ruleState = rule != null ? LocalAlternativeColor(rule, defName) : null;
            Color? effectiveState = ruleState ?? stateColor;
            string? primaryDefName = rule != null ? LocalPrimaryDef(rule, defName) : null;
            Color? borderState = ItemStateColor(defName)
                ?? effectiveState
                ?? PieceStateColor(defName);
            UiCardPreview.Draw(card, label, null, ApparelIconResolver.IconOf(defName),
                borderState, IsSelectedItem(defName));
            if (effectiveState.HasValue
                && !string.IsNullOrWhiteSpace(primaryDefName))
            {
                DrawPrimaryBadge(card, primaryDefName, showDragHandle ? 36f : UiSpacing.Pad);
            }
            if (showDragHandle)
            {
                Color previous = GUI.color;
                GUI.color = UiColors.DisabledText;
                Widgets.Label(new Rect(card.xMax - UiSpacing.XLarge,
                    card.y + UiSpacing.Pad, UiSpacing.LargeGap, UiSpacing.CompactRowHeight), "≡");
                GUI.color = previous;
            }
        }

        private static string? ResolveGroupAlternativeDef(InventoryGroup? group, string? key)
        {
            if (group?.Alternatives == null || string.IsNullOrEmpty(key))
            {
                return null;
            }
            return group.Alternatives.Any(value => value != null
                && string.Equals(value.DefName, key, StringComparison.Ordinal))
                ? key : null;
        }

        private EquipmentEntry? ResolveExecutionEntry(string? key)
        {
            if (set?.ExecutionOrder == null || string.IsNullOrEmpty(key))
            {
                return null;
            }
            return set.ExecutionOrder.FirstOrDefault(value => value != null
                && string.Equals(value.Key, key, StringComparison.Ordinal));
        }

        private void ConfirmRemoveCell(CellRule rule)
        {
            if (set == null || rule == null)
            {
                return;
            }

            string cellName = RowLabel(rule.Cell.BodyPartGroupDefName) + " · " + LayerLabel(rule.Cell.ApparelLayerDefName);
            string items = string.Join(", ", rule.Alternatives
                .OrderBy(value => value.Priority)
                .Select(value => DefLabel(value.DefName)));
            Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
                T("AbysmalOrderedWork.Equipment.Editor.RemoveItemConfirm",
                    "Remove this cell and the matching apparel from other cells?") + "\n"
                    + cellName + "\n" + items,
                delegate
                {
                    int removed = EquipmentSetEditing.RemoveTargetAndSharedItems(set, rule.Cell);
                    selectedCells.RemoveWhere(cell => !set.Cells.Any(value => value.Cell == cell));
                    SyncCellContextAfterRemoval();
                    dirty = true;
                    if (removed > 0)
                    {
                        AbysmalOrderedWorkMod.DebugLog("Removed " + removed + " equipment cell(s) for target "
                            + cellName + ".", AbysmalOrderedWorkLogCategory.Equipment);
                    }
                },
                true,
                T("AbysmalOrderedWork.Equipment.Editor.RemoveItemTitle", "Remove sharing cells")));
        }
        private void DrawAddedLocalWeapon(Rect list)
        {
            if (set == null)
            {
                return;
            }

            string term = (addedSearch ?? "").Trim();
            InventoryGroup? hand = HandGroup();
            List<string> alternatives = (hand?.Alternatives ?? new List<InventoryAlternative>())
                .Where(value => value != null)
                .OrderBy(value => value.Priority)
                .Select(value => value.DefName)
                .Where(value => string.IsNullOrEmpty(term)
                    || value.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0
                    || DefLabel(value).IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0)
                .ToList();
            if (alternatives.Count == 0)
            {
                Widgets.Label(list, T("AbysmalOrderedWork.Equipment.Editor.WeaponNoAlternatives", "No weapon alternatives."));
                return;
            }

            if (Event.current.type == EventType.MouseUp
                && addedLocalWeaponDrag.TryComplete(out UiDragResult weaponDrop))
            {
                ApplyAddedLocalWeaponDrop(alternatives, weaponDrop);
            }
            string? weaponSourceDef = ResolveGroupAlternativeDef(hand, addedLocalWeaponDrag.SourceKey);
            bool bodyMode = UiDragGhost.DestinationBodyEnabled;
            int sourceIndex = addedLocalWeaponDrag.SourceIndex;
            int gapIndex = UiDragGhost.GapIndex(addedLocalWeaponDrag, bodyMode);
            bool lift = gapIndex >= 0 && sourceIndex >= 0 && sourceIndex < alternatives.Count;
            int visibleGapIndex = UiDragGap.VisibleGapIndex(gapIndex, sourceIndex);
            int visibleCount = alternatives.Count - (lift ? 1 : 0);
            Texture2D? gapIcon = null;
            string gapLabel = "";
            if (gapIndex >= 0 && weaponSourceDef != null)
            {
                gapIcon = ApparelIconResolver.IconOf(weaponSourceDef);
                gapLabel = DefLabel(weaponSourceDef);
            }
            int slots = UiDragGap.SlotCount(alternatives.Count, gapIndex, sourceIndex);
            UiScrollPane.Draw(list, ref addedScroll,
                Mathf.Max(list.height, slots * (UiCard.RowHeight(false) + UiSpacing.Pad) + UiSpacing.Pad),
                addedScrollOwner,
                delegate(Rect view)
                {
                    UiRows rows = new UiRows(view, UiCard.RowHeight(false), UiSpacing.Pad);
                    for (int i = 0; i < alternatives.Count; i++)
                    {
                        if (UiDragGap.Hidden(i, sourceIndex, gapIndex))
                        {
                            continue;
                        }
                        int visibleIndex = UiDragGap.VisibleIndex(i, sourceIndex, gapIndex);
                        if (gapIndex >= 0 && visibleIndex == visibleGapIndex)
                        {
                            UiDragGhost.DrawDestination(rows.Next(), UiDragAxis.Horizontal,
                                true, true, gapIcon, gapLabel);
                        }
                        string defName = alternatives[i];
                        Rect row = rows.Next();
                        BlockWindowDragOver(row);
                        bool hovered = Mouse.IsOver(row);
                        if ((Event.current.type == EventType.MouseDown && Event.current.button == 1
                                || Event.current.type == EventType.MouseDown && Event.current.button == 0
                                && Event.current.clickCount >= 2)
                            && Mouse.IsOver(row))
                        {
                            if (hand != null)
                            {
                                EquipmentSetEditing.RemoveGroupAlternative(set, hand, defName);
                            }
                            dirty = true;
                            metadataState.SelectedDefName = null;
                            Event.current.Use();
                            break;
                        }

                        if (Event.current.type == EventType.MouseDown && Event.current.button == 0
                            && Mouse.IsOver(row) && !addedLocalWeaponDrag.IsAny)
                        {
                            addedLocalWeaponDrag.Begin(i, defName, Event.current.mousePosition);
                            metadataState.SelectedDefName = defName;
                        }
                        else if (addedLocalWeaponDrag.IsAny && Mouse.IsOver(row))
                        {
                            addedLocalWeaponDrag.Hover(new UiDragTarget(i, defName,
                                    UiDragGhost.IsBefore(row, UiDragAxis.Horizontal,
                                        Event.current.mousePosition)),
                                Event.current.mousePosition);
                        }
                        bool target = addedLocalWeaponDrag.IsTarget(i);
                        // Body mode keeps the target border clean: the opened gap
                        // already marks the destination.
                        bool targetHighlight = target && !bodyMode;
                        if (DrawLocalRow(row, defName, DefLabel(defName),
                            hovered && !addedLocalWeaponDrag.Active ? BuildWeaponTooltip(defName) : null,
                            hovered || targetHighlight, targetHighlight, true)
                            && !addedLocalWeaponDrag.Active)
                        {
                            metadataState.SelectedDefName = defName;
                        }
                        if (targetHighlight)
                        {
                            UiDragGhost.DrawDestination(row, UiDragAxis.Horizontal,
                                addedLocalWeaponDrag.TargetBefore, false);
                        }
                    }
                    if (gapIndex >= 0 && visibleGapIndex == visibleCount)
                    {
                        UiDragGhost.DrawDestination(rows.Next(), UiDragAxis.Horizontal,
                            true, true, gapIcon, gapLabel);
                    }
                }, true, Mathf.Max(list.width, 240f), addedLocalWeaponDrag.IsAny);
            if (addedLocalWeaponDrag.Active && weaponSourceDef != null)
            {
                string sourceDef = weaponSourceDef;
                UiDragGhost.DrawFloating(ApparelIconResolver.IconOf(sourceDef),
                    DefLabel(sourceDef), Event.current.mousePosition,
                    new Vector2(0f, UiCard.RowHeight(false)),
                    delegate(Rect card)
                    {
                        DrawLocalRowPreview(card, sourceDef, null, null, true);
                    });
            }
        }
    }
}