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
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI
{
    public partial class Dialog_WorkControlDetails
    {
        private void DrawRequiredLocalList(Rect area, List<ExpectedInventoryEntry> entries,
            PawnWorkOrder? entry, EquipmentEffectivePlan? plan)
        {
            // R16: release outside the local list clears the stale source ghost.
            requiredLocalDrag.CancelIfReleased();
            ExpectedInventoryEntry? selected = string.IsNullOrWhiteSpace(selectedRequiredGroupId)
                ? null
                : entries.FirstOrDefault(value => string.Equals(value.SelectionKey,
                    selectedRequiredGroupId, StringComparison.Ordinal));
            if (selected == null)
            {
                Widgets.LabelEllipses(UiSpacing.CompactEmptyState(area),
                    T("AbysmalOrderedWork.Equipment.RequiredPanel.NoGroupSelected",
                        "Select a required group card."));
                return;
            }
            if (Event.current.type == EventType.MouseUp && requiredLocalDrag.IsAny)
            {
                bool moved = requiredLocalDrag.TryComplete(out UiDragResult localDrop);
                if (moved)
                {
                    ApplyRequiredLocalDrop(entry, selected, localDrop);
                }
            }

            const float gap = 2f;
            const float headerHeight = UiSpacing.CompactRowHeight;
            const float metadataLineHeight = 15f;
            const float rowHeight = 30f;
            bool isDraft = selected.IsDraft;
            bool isGhost = string.IsNullOrWhiteSpace(selected.GroupId) && !isDraft;
            PawnInventoryGroup? customGroup = entry != null && !isDraft && !isGhost
                ? FindPawnInventoryGroup(entry, selected.GroupId)
                : null;
            InventoryGroup? setGroup = !isDraft && !isGhost
                ? FindSetInventoryGroup(selected.GroupId, out _)
                : null;
            // N23/N25: own groups and tag/set groups can be reordered by drag
            // (tag order is persisted as a pawn override). A click never leaves
            // a row selected.
            bool canDrag = customGroup != null || setGroup != null;
            if (!canDrag)
            {
                requiredLocalDrag.Cancel();
            }
            if (isDraft)
            {
                UiScrollPane.Draw(area, ref equipmentOverrideScroll,
                    Mathf.Max(area.height, headerHeight + gap + 22f), overridesScrollOwner,
                    delegate(Rect view)
                    {
                        float width = Mathf.Max(40f, view.width - UiSpacing.Pad);
                        UiRows rows = new UiRows(new Rect(view.x, view.y, width, view.height),
                            UiSpacing.CompactRowHeight, gap);
                        Widgets.LabelEllipses(rows.Next(headerHeight),
                            T("AbysmalOrderedWork.Equipment.RequiredPanel.DraftGroup",
                                "New group — pick items in Addable"));
                        Text.Font = GameFont.Tiny;
                        Widgets.LabelEllipses(rows.Next(22f),
                            T("AbysmalOrderedWork.Equipment.RequiredPanel.DraftOpenTip",
                                "New group open: pick its items in Addable."));
                        Text.Font = GameFont.Small;
                    }, true, 0f);
                return;
            }
            HashSet<string>? cleanRequired = CleanRequiredDefs(plan);
            string term = (equipmentOverrideSearch ?? "").Trim();
            List<ExpectedAlternativeState> alternatives = LocalAlternativesFor(
                selected, entry, customGroup, setGroup);
            if (term.Length > 0)
            {
                alternatives = alternatives
                    .Where(alternative => alternative.DefName.IndexOf(term,
                            StringComparison.OrdinalIgnoreCase) >= 0
                        || alternative.Label.IndexOf(term,
                            StringComparison.OrdinalIgnoreCase) >= 0
                        || LocalAlternativeStateLabel(alternative, cleanRequired).IndexOf(term,
                            StringComparison.OrdinalIgnoreCase) >= 0)
                    .ToList();
            }
            string origin = LocalGroupOrigin(selected, customGroup, setGroup);
            List<string> metadataLines = LocalGroupHeaderLines(selected, origin);
            float metadataHeight = metadataLines.Count * metadataLineHeight;
            bool bodyMode = UiDragGhost.DestinationBodyEnabled;
            int sourceIndex = requiredLocalDrag.SourceIndex;
            int gapIndex = canDrag ? UiDragGhost.GapIndex(requiredLocalDrag, bodyMode)
                : UiDragGap.NoGap;
            bool lift = gapIndex >= 0 && sourceIndex >= 0
                && sourceIndex < alternatives.Count;
            int visibleGapIndex = UiDragGap.VisibleGapIndex(gapIndex, sourceIndex);
            int visibleCount = alternatives.Count - (lift ? 1 : 0);
            Texture2D? gapIcon = null;
            string gapLabel = "";
            if (gapIndex >= 0 && requiredLocalDrag.SourceKey != null)
            {
                gapIcon = ApparelIconResolver.IconOf(requiredLocalDrag.SourceKey);
                gapLabel = DefLabel(requiredLocalDrag.SourceKey);
            }
            float contentHeight = headerHeight + metadataHeight + gap * 2f
                + alternatives.Count * (rowHeight + gap) + gap
                + (gapIndex >= 0 && !lift ? rowHeight + gap : 0f);
            UiScrollPane.Draw(area, ref equipmentOverrideScroll,
                Mathf.Max(area.height, contentHeight), overridesScrollOwner,
                delegate(Rect view)
                {
                    float width = Mathf.Max(40f, view.width - UiSpacing.Pad);
                    float y = view.y;
                    Rect header = new Rect(view.x, y, width, headerHeight);
                    const float controlsWidth = 88f;
                    Rect nameRect = new Rect(header.x, header.y,
                        Mathf.Max(0f, header.width - controlsWidth - UiSpacing.Pad), headerHeight);
                    Widgets.LabelEllipses(nameRect, selected.Label);
                    TipIfTruncated(nameRect, selected.Label);
                    int step = UiQuantityStep.Current();
                    Rect minus = new Rect(header.xMax - controlsWidth, header.y, EquipmentUiMetrics.QuantityButtonWidth, 18f);
                    Rect value = new Rect(minus.xMax + UiSpacing.Pad, header.y, 36f, 18f);
                    Rect plus = new Rect(value.xMax + UiSpacing.Pad, header.y, EquipmentUiMetrics.QuantityButtonWidth, 18f);
                    bool canChange = entry != null;
                    bool canMinus = canChange && (!isGhost || selected.Target > 0);
                    if (UiButtonBar.Button(minus, "−", canMinus,
                        T("AbysmalOrderedWork.Equipment.InventoryDecrease",
                            "Decrease the pawn override. Shift x10, Ctrl x100, both x1000."))
                        && canMinus)
                    {
                        AdjustRequiredEntry(entry!, selected, -step);
                        return;
                    }
                    Text.Anchor = TextAnchor.MiddleCenter;
                    Widgets.Label(value, CompactCount(selected.Target));
                    Text.Anchor = TextAnchor.UpperLeft;
                    if (UiButtonBar.Button(plus, "+", canChange,
                        T("AbysmalOrderedWork.Equipment.InventoryIncrease",
                            "Increase the pawn override. Shift x10, Ctrl x100, both x1000."))
                        && canChange)
                    {
                        AdjustRequiredEntry(entry!, selected, step);
                        return;
                    }
                    y += headerHeight + gap;
                    Text.Font = GameFont.Tiny;
                    for (int i = 0; i < metadataLines.Count; i++)
                    {
                        Rect lineRect = new Rect(view.x, y + i * metadataLineHeight, width,
                            metadataLineHeight);
                        Widgets.LabelEllipses(lineRect, metadataLines[i]);
                        TipIfTruncated(lineRect, metadataLines[i]);
                    }
                    Text.Font = GameFont.Small;
                    y += metadataHeight + gap;
                    if (alternatives.Count == 0)
                    {
                        Widgets.LabelEllipses(new Rect(view.x, y, width, UiSpacing.CompactRowHeight),
                            term.Length > 0
                                ? T("AbysmalOrderedWork.Equipment.NoAddableDefs", "No items match.")
                                : T("AbysmalOrderedWork.Equipment.RequiredPanel.NoAlternatives",
                                    "No alternatives yet."));
                        return;
                    }
                    for (int i = 0; i < alternatives.Count; i++)
                    {
                        if (UiDragGap.Hidden(i, sourceIndex, gapIndex))
                        {
                            continue;
                        }
                        ExpectedAlternativeState alternative = alternatives[i];
                        int visibleIndex = UiDragGap.VisibleIndex(i, sourceIndex, gapIndex);
                        if (gapIndex >= 0 && visibleIndex == visibleGapIndex)
                        {
                            UiDragGhost.DrawDestination(
                                new Rect(view.x, y, width, rowHeight),
                                UiDragAxis.Horizontal, true, true, gapIcon, gapLabel);
                            y += rowHeight + gap;
                        }
                        Rect row = new Rect(view.x, y, width, rowHeight);
                        windowDragPriority.BlockOver(row);
                        bool hovered = Mouse.IsOver(row)
                            || row.Contains(Event.current.mousePosition);
                        bool target = canDrag && requiredLocalDrag.IsTarget(i);
                        bool targetHighlight = target && !bodyMode;
                        if (Event.current.type == EventType.MouseDown
                            && Event.current.button == 1 && hovered
                            && !requiredLocalDrag.IsAny)
                        {
                            OpenRequiredLocalRowMenu(entry, selected, alternative,
                                customGroup, setGroup);
                            Event.current.Use();
                            return;
                        }
                        if (hovered && Event.current.type == EventType.MouseDown
                            && Event.current.button == 0 && Event.current.clickCount >= 2
                            && !selected.IsDraft)
                        {
                            // N26: double-click performs the same deactivate/remove
                            // action as the row's right-click menu.
                            requiredLocalDrag.Cancel();
                            ExecuteRequiredLocalRowPrimaryAction(entry, selected,
                                alternative, customGroup, setGroup);
                            Event.current.Use();
                            return;
                        }
                        if (canDrag && Event.current.type == EventType.MouseDown
                            && Event.current.button == 0 && hovered
                            && !requiredLocalDrag.IsAny && !requiredLocalDrag.Active)
                        {
                            requiredLocalDrag.Begin(i, alternative.DefName,
                                Event.current.mousePosition);
                        }
                        else if (canDrag && requiredLocalDrag.IsAny && hovered
                            && i != requiredLocalDrag.SourceIndex)
                        {
                            requiredLocalDrag.Hover(new UiDragTarget(i,
                                    alternative.DefName,
                                    UiDragGhost.IsBefore(row, UiDragAxis.Horizontal,
                                        Event.current.mousePosition)),
                                Event.current.mousePosition);
                            if (Event.current.type == EventType.MouseDrag)
                            {
                                Event.current.Use();
                            }
                        }
                        if (targetHighlight)
                        {
                            UiDragGhost.DrawDestination(row, UiDragAxis.Horizontal,
                                requiredLocalDrag.TargetBefore, false);
                        }
                        DrawRequiredLocalRow(row, alternative, cleanRequired, canDrag,
                            hovered, targetHighlight);
                        y += rowHeight + gap;
                    }
                    if (gapIndex >= 0 && visibleGapIndex == visibleCount)
                    {
                        UiDragGhost.DrawDestination(new Rect(view.x, y, width, rowHeight),
                            UiDragAxis.Horizontal, true, true, gapIcon, gapLabel);
                    }
                }, true, 0f, requiredLocalDrag.IsAny);
            string? localSourceDef = requiredLocalDrag.SourceKey;
            if (requiredLocalDrag.Active && !string.IsNullOrEmpty(localSourceDef))
            {
                UiDragGhost.DrawFloating(ApparelIconResolver.IconOf(localSourceDef),
                    DefLabel(localSourceDef), Event.current.mousePosition,
                    new Vector2(0f, rowHeight),
                    delegate(Rect card)
                    {
                        // R16: rebuild the local row from the live plan/override state
                        // each frame instead of keeping the drag-start snapshot.
                        List<ExpectedAlternativeState> liveAlternatives = LocalAlternativesFor(
                            selected, entry, customGroup, setGroup);
                        ExpectedAlternativeState? live = liveAlternatives.FirstOrDefault(value =>
                            string.Equals(value.DefName, localSourceDef, StringComparison.Ordinal));
                        if (live != null)
                        {
                            DrawRequiredLocalRow(card, live, CleanRequiredDefs(plan),
                                canDrag, false, false);
                        }
                    });
            }
        }

        /// <summary>
        /// N25/N28: the Local list shows the effective alternative order of the
        /// group. Removed tag defs disappear from this list (Addable shows them
        /// red so they can be re-added); added extras are appended in override
        /// order unless a reorder override places them elsewhere.
        /// </summary>
        private List<ExpectedAlternativeState> LocalAlternativesFor(
            ExpectedInventoryEntry selected, PawnWorkOrder? entry,
            PawnInventoryGroup? customGroup, InventoryGroup? setGroup)
        {
            List<InventoryLocalPlanState> planStates = new List<InventoryLocalPlanState>();
            HashSet<string> planNames = new HashSet<string>(StringComparer.Ordinal);
            foreach (ExpectedAlternativeState state in selected.Alternatives)
            {
                if (string.IsNullOrWhiteSpace(state.DefName))
                {
                    continue;
                }
                planNames.Add(state.DefName);
                planStates.Add(new InventoryLocalPlanState
                {
                    DefName = state.DefName,
                    Disabled = state.Disabled,
                    Extra = state.Extra,
                    Available = state.Available,
                    Expected = state.Expected,
                    Priority = state.Priority
                });
            }
            List<InventoryLocalRow> rows;
            if (setGroup != null)
            {
                List<string> addedDefs = GroupAddedDefs(entry, selected.GroupId);
                HashSet<string> removedDefs = GroupRemovedDefs(entry, selected.GroupId);
                List<string> orderDefs = GroupOrderDefs(entry, selected.GroupId);
                Dictionary<string, int> currentCounts =
                    new Dictionary<string, int>(StringComparer.Ordinal);
                IEnumerable<string> candidateDefs =
                    InventoryGroupOverrideRules.EffectiveAlternatives(
                            setGroup.Alternatives, addedDefs, removedDefs, orderDefs)
                        .Select(value => value.DefName);
                foreach (string defName in candidateDefs)
                {
                    if (string.IsNullOrWhiteSpace(defName) || planNames.Contains(defName)
                        || currentCounts.ContainsKey(defName))
                    {
                        continue;
                    }
                    // Removed defs are excluded from the plan, so their current
                    // count is read straight from the pawn's stock.
                    currentCounts[defName] = CurrentDefCount(defName);
                }
                rows = EquipmentInventoryViewRules.BuildSetLocalRows(
                    setGroup.Alternatives, addedDefs, removedDefs, orderDefs,
                    planStates, currentCounts);
            }
            else
            {
                List<string> baseDefs = new List<string>();
                if (customGroup != null)
                {
                    baseDefs = (customGroup.alternatives
                            ?? new List<PawnInventoryAlternative>())
                        .Where(value => value != null
                            && !string.IsNullOrWhiteSpace(value.defName))
                        .OrderBy(value => value.priority)
                        .Select(value => value.defName)
                        .ToList();
                }
                else if (!string.IsNullOrWhiteSpace(selected.DefName))
                {
                    // Phantom/ghost primary: show its single def so it can be
                    // selected and adjusted; + / - create the real pawn-owned
                    // hand group.
                    baseDefs.Add(selected.DefName);
                }
                Dictionary<string, int> currentCounts =
                    new Dictionary<string, int>(StringComparer.Ordinal);
                foreach (string defName in baseDefs)
                {
                    if (string.IsNullOrWhiteSpace(defName) || planNames.Contains(defName)
                        || currentCounts.ContainsKey(defName))
                    {
                        continue;
                    }
                    currentCounts[defName] = CurrentDefCount(defName);
                }
                rows = EquipmentInventoryViewRules.BuildOwnedLocalRows(
                    baseDefs, planStates, currentCounts);
            }
            List<ExpectedAlternativeState> result =
                new List<ExpectedAlternativeState>();
            foreach (InventoryLocalRow row in rows)
            {
                result.Add(new ExpectedAlternativeState
                {
                    DefName = row.DefName,
                    Label = DefLabelOf(row.DefName),
                    Added = row.Added,
                    Removed = row.Removed,
                    Disabled = row.Disabled,
                    Extra = row.Extra,
                    Available = row.Available,
                    Expected = row.Expected,
                    Priority = row.Priority
                });
            }
            return result;
        }

        private int CurrentDefCount(string defName)
        {
            ThingDef? def = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
            if (def == null || pawn == null)
            {
                return 0;
            }
            int carried = EquipmentStockService.CountUsableInventory(pawn, def);
            int equipped = pawn.equipment?.Primary != null
                && string.Equals(pawn.equipment.Primary.def.defName, defName,
                    StringComparison.Ordinal)
                && EquipmentStockService.CanUseByBiocode(pawn, pawn.equipment.Primary)
                    ? 1 : 0;
            return carried + equipped;
        }

        private string LocalAlternativeStateLabel(ExpectedAlternativeState alternative,
            HashSet<string>? cleanRequired)
        {
            InventoryLocalRowState state = EquipmentInventoryViewRules.ClassifyLocalRow(
                alternative.Removed, alternative.Disabled, alternative.Expected,
                alternative.Available, alternative.Added,
                cleanRequired != null && cleanRequired.Contains(alternative.DefName));
            switch (state)
            {
                case InventoryLocalRowState.Deactivated:
                    return alternative.Removed
                        ? T("AbysmalOrderedWork.Equipment.RequiredPanel.StateRemoved",
                            "removed from list")
                        : T("AbysmalOrderedWork.Equipment.GroupState.Disabled", "disabled");
                case InventoryLocalRowState.Active:
                    return T("AbysmalOrderedWork.Equipment.RequiredPanel.StateActive", "active");
                case InventoryLocalRowState.AddedExtra:
                    return T("AbysmalOrderedWork.Equipment.RequiredPanel.StateAdded",
                        "added extra");
                default:
                    return "";
            }
        }

        /// <summary>
        /// N30: one datum per line in the local group header so long set names,
        /// counts and state stay readable; overflow gets its own tooltip.
        /// </summary>
        private List<string> LocalGroupHeaderLines(ExpectedInventoryEntry selected,
            string origin)
        {
            List<string> lines = new List<string>
            {
                origin,
                T("AbysmalOrderedWork.Equipment.RequiredPanel.Expected", "Expected") + ": "
                    + selected.Target,
                T("AbysmalOrderedWork.Equipment.InventoryActual", "Actual") + ": " + selected.Actual
            };
            if (selected.EquipInHand)
            {
                lines.Add(T("AbysmalOrderedWork.Equipment.Editor.GroupHandLabel", "Hand group"));
            }
            if (selected.Deactivated)
            {
                lines.Add(T("AbysmalOrderedWork.Equipment.GroupState.Disabled", "disabled"));
            }
            else if (selected.Extra)
            {
                lines.Add(T("AbysmalOrderedWork.Equipment.GroupState.Extra", "extra"));
            }
            return lines;
        }

        private static void TipIfTruncated(Rect rect, string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }
            if (Text.CalcSize(text).x > rect.width + 0.5f)
            {
                TooltipHandler.TipRegion(rect, text);
            }
        }

        private string LocalGroupOrigin(ExpectedInventoryEntry selected,
            PawnInventoryGroup? customGroup, InventoryGroup? setGroup)
        {
            if (customGroup != null)
            {
                return T("AbysmalOrderedWork.Equipment.RequiredPanel.OriginPawn", "pawn group");
            }
            if (setGroup != null)
            {
                string names = SetNamesLabel(selected.SourceSetIds);
                return string.Format(
                    T("AbysmalOrderedWork.Equipment.RequiredPanel.OriginSet", "set: {0}"),
                    string.IsNullOrEmpty(names) ? "—" : names);
            }
            return T("AbysmalOrderedWork.Equipment.RequiredPanel.OriginEquipped",
                "equipped primary");
        }

        /// <summary>
        /// N23: row content is icon, name and current count only; hover shows the
        /// state and counts, right-click opens info/remove actions.
        /// </summary>
        private void DrawRequiredLocalRow(Rect row, ExpectedAlternativeState alternative,
            HashSet<string>? cleanRequired, bool canDrag, bool hovered, bool target)
        {
            Widgets.DrawBoxSolid(row, UiColors.Card);
            Color? state = RequiredLocalRowState(alternative, cleanRequired);
            UiBorder.Draw(row, UiBorderStyle.Standard, target, hovered, state);
            ThingDef? def = DefDatabase<ThingDef>.GetNamedSilentFail(alternative.DefName);
            Rect icon = new Rect(row.x + UiSpacing.Pad, row.y + 3f, UiSpacing.IconLarge, UiSpacing.IconLarge);
            if (def?.uiIcon != null)
            {
                GUI.DrawTexture(icon, def.uiIcon, ScaleMode.ScaleToFit, true);
            }
            float nameX = icon.xMax + UiSpacing.RowPadding;
            const float countWidth = 34f;
            Widgets.LabelEllipses(new Rect(nameX,
                row.y + Mathf.Max(0f, (row.height - UiSpacing.CompactRowHeight) * 0.5f),
                Mathf.Max(0f, row.xMax - nameX - countWidth - UiSpacing.Pad), UiSpacing.CompactRowHeight), alternative.Label);
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleRight;
            Widgets.LabelEllipses(new Rect(row.xMax - countWidth - UiSpacing.Micro,
                row.y + Mathf.Max(0f, (row.height - 16f) * 0.5f), countWidth, 16f),
                "x" + alternative.Available);
            Text.Anchor = TextAnchor.UpperLeft;
            Text.Font = GameFont.Small;
            string stateLabel = LocalAlternativeStateLabel(alternative, cleanRequired);
            string tooltip = alternative.Label
                + (stateLabel.Length > 0 ? "\n" + stateLabel : "")
                + "\n" + T("AbysmalOrderedWork.Equipment.InventoryActual", "Actual") + ": "
                + alternative.Available
                + "\n" + T("AbysmalOrderedWork.Equipment.InventoryTarget", "Target") + ": "
                + alternative.Expected
                + "\n" + T("AbysmalOrderedWork.Equipment.RequiredPanel.RowActions",
                    "Click to focus. Double-click or right-click to remove.");
            if (canDrag)
            {
                tooltip += "\n" + T("AbysmalOrderedWork.Equipment.RequiredPanel.DragPriorityTip",
                    "Drag to reorder priority.");
            }
            TooltipHandler.TipRegion(row, tooltip);
        }
    }
}
