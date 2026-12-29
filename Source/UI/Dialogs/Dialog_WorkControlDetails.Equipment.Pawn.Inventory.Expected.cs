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
        private sealed class ExpectedAlternativeState
        {
            public string DefName = "";
            public string Label = "";
            public bool Disabled;
            public bool Extra;
            public bool Removed;
            public bool Added;
            public int Available;
            public int Expected;
            public int Priority;
        }

        private sealed class ExpectedInventoryEntry
        {
            public ThingDef? Def;
            public string DefName = "";
            public string GroupId = "";
            public string Label = "";
            public bool IsDraft;
            public List<ExpectedAlternativeState> Alternatives = new List<ExpectedAlternativeState>();
            public List<string> SourceSetIds = new List<string>();
            public int Sets;
            public int Override;
            public int Target;
            public int Actual;
            public int Equipped;
            public bool HasDemand;
            public bool IsPrimary;
            public bool EquipInHand;
            public bool Deactivated;
            public bool DeactivatedByOtherGroup;
            public bool Extra;

            public string SelectionKey => !string.IsNullOrWhiteSpace(GroupId)
                ? GroupId
                : (IsPrimary && !string.IsNullOrWhiteSpace(DefName)
                    ? RequiredGhostSelectionPrefix + DefName
                    : "");
        }

        private const string RequiredGhostSelectionPrefix = "ghost:";

        /// <summary>N1: Overrides module shows the selected local list or all overrides.</summary>
        private enum InventoryOverrideListMode
        {
            Local,
            Global
        }

        private enum RequiredOverrideRowKind
        {
            Section,
            PrimaryLock,
            ForcedApparel,
            CustomGroup,
            GroupOverride,
            Clean
        }

        private sealed class RequiredOverrideRow
        {
            public RequiredOverrideRowKind Kind;
            public string Label = "";
            public string Detail = "";
            public string Value = "";
            public string Tooltip = "";
            public Color? TextColor;
            public string GroupId = "";
            public Apparel? Apparel;
            public ApparelSlotKey? Cell;
            public string? IconDefName;
            public bool Adjustable;
            public bool Unlockable;
        }

        private bool equipmentInventoryExpectedView;
        private Vector2 equipmentInventoryExpectedScroll;
        private readonly object inventoryExpectedScrollOwner = new object();
        private readonly UiDragState requiredCardDrag = new UiDragState("required-card");
        private readonly UiDragState requiredLocalDrag = new UiDragState("required-local");
        private InventoryOverrideListMode inventoryOverrideListMode = InventoryOverrideListMode.Global;
        private string equipmentOverrideSearch = "";
        private string? selectedRequiredGroupId;
        private string? requiredDraftGroupId;
        private string? requiredCardClickGroupId;

        private void ClearExpectedDragState()
        {
            requiredCardDrag.Cancel();
            requiredLocalDrag.Cancel();
            requiredCardClickGroupId = null;
        }

        private void DrawExpectedInventory(Rect area, PawnWorkOrder? entry,
            EquipmentEffectivePlan? plan)
        {
            // R16: release outside the cards clears the required drag/click payload.
            if (requiredCardDrag.CancelIfReleased())
            {
                requiredCardClickGroupId = null;
            }
            requiredLocalDrag.CancelIfReleased();
            float modeWidth = Mathf.Min(68f, Mathf.Max(0f, area.width * 0.34f));
            Rect viewToggle = new Rect(area.x, area.y, modeWidth, UiSpacing.CompactRowHeight);
            if (UiButtonBar.ButtonEllipsis(viewToggle,
                T("AbysmalOrderedWork.Equipment.InventoryView.Required", "Required"), true,
                T("AbysmalOrderedWork.Equipment.InventoryView.RequiredTip",
                    "Show what the sets and this pawn require the pawn to retain.")))
            {
                LeaveExpectedView();
            }

            if (addableMode != AddableMode.RequiredGroup)
            {
                requiredDraftGroupId = null;
            }
            List<ExpectedInventoryEntry> entries = BuildExpectedInventory(plan);
            if (!string.IsNullOrWhiteSpace(requiredDraftGroupId) && entry != null
                && FindPawnInventoryGroup(entry, requiredDraftGroupId!) != null)
            {
                // The temporary group was filled elsewhere; it is a real group now.
                requiredDraftGroupId = null;
            }
            if (!string.IsNullOrWhiteSpace(selectedRequiredGroupId)
                && !string.Equals(selectedRequiredGroupId, requiredDraftGroupId,
                    StringComparison.Ordinal)
                && !entries.Any(value => string.Equals(value.SelectionKey, selectedRequiredGroupId,
                    StringComparison.Ordinal))
                && (entry == null
                    || (FindPawnInventoryGroup(entry, selectedRequiredGroupId!) == null
                        && FindSetInventoryGroup(selectedRequiredGroupId!, out _) == null)))
            {
                selectedRequiredGroupId = null;
            }
            if (Event.current.type == EventType.MouseDown)
            {
                // N19: a new press starts a new gesture; a pending click from an
                // ignored release never leaks into the next one.
                requiredCardClickGroupId = null;
            }
            if (Event.current.type == EventType.MouseUp && requiredCardDrag.IsAny)
            {
                bool moved = requiredCardDrag.TryComplete(out UiDragResult requiredDrop);
                if (moved && entry != null)
                {
                    MoveExpectedInventoryOrder(entry, requiredDrop);
                    requiredCardClickGroupId = null;
                }
                // A plain click keeps requiredCardClickGroupId: the source card
                // resolves the selection toggle inside the scroll view coordinates.
            }
            if (entry != null && entry.inventoryOrder.Count == 0)
            {
                entry.inventoryOrder = entries
                    .Where(value => !value.IsDraft && !string.IsNullOrWhiteSpace(value.GroupId))
                    .Select(value => value.GroupId)
                    .ToList();
            }
            entries = AppendRequiredDraft(entries, entry);

            Rect header = new Rect(area.x + modeWidth + UiSpacing.Pad, area.y,
                Mathf.Max(0f, area.width - modeWidth - UiSpacing.Small), 22f);
            if (header.width > 0f)
            {
                WorkPanel.DrawBoldRowText(header,
                    T("AbysmalOrderedWork.Equipment.InventoryRequired", "Required inventory") + " · "
                    + entries.Count);
                TooltipHandler.TipRegion(header,
                    T("AbysmalOrderedWork.Equipment.InventoryRequiredTip",
                        "Sets are summed first. The pawn override adjusts that total; Fixed trims surplus only while undrafted."));
            }

            Rect body = new Rect(area.x, area.y + UiSpacing.ControlHeight, area.width,
                Mathf.Max(0f, area.height - UiSpacing.ControlHeight));
            Rect gridRect = body;
            float gridWidth = Mathf.Max(0f, gridRect.width - UiSpacing.Large);
            Rect gridArea = new Rect(0f, 0f, gridWidth, gridRect.height);
            int columns = UiFlowGrid.Columns(gridArea);
            float size = UiFlowGrid.CellSize(gridArea, columns);
            bool bodyMode = UiDragGhost.DestinationBodyEnabled;
            int sourceFlowIndex = requiredCardDrag.SourceIndex;
            int gapIndex = UiDragGhost.GapIndex(requiredCardDrag, bodyMode);
            int visibleGapIndex = UiDragGap.VisibleGapIndex(gapIndex, sourceFlowIndex);
            string? cardSourceKey = requiredCardDrag.SourceKey;
            ExpectedInventoryEntry? dragEntry = string.IsNullOrEmpty(cardSourceKey)
                ? null
                : entries.FirstOrDefault(value =>
                    string.Equals(value.GroupId, cardSourceKey, StringComparison.Ordinal));
            ThingDef? dragDef = dragEntry?.Def;
            string dragLabel = dragEntry != null && !string.IsNullOrWhiteSpace(dragEntry.Label)
                ? dragEntry.Label
                : (dragDef != null ? dragDef.LabelCap.ToString() : "");
            int slots = UiDragGap.SlotCount(entries.Count + 1, gapIndex, sourceFlowIndex);
            float contentHeight = UiFlowGrid.ContentHeight(slots, columns, size);
            UiScrollPane.Draw(gridRect, ref equipmentInventoryExpectedScroll, contentHeight,
                inventoryExpectedScrollOwner, delegate(Rect view)
                {
                    if (gapIndex >= 0)
                    {
                        UiDragGhost.DrawDestination(
                            UiFlowGrid.Cell(view, visibleGapIndex, columns, size),
                            UiDragAxis.Vertical, true, true, dragDef?.uiIcon, dragLabel);
                    }
                    DrawExpectedAddTile(
                        UiFlowGrid.Cell(view, 0, columns, size),
                        entry);
                    for (int i = 0; i < entries.Count; i++)
                    {
                        int flowIndex = 1 + i;
                        if (UiDragGap.Hidden(flowIndex, sourceFlowIndex, gapIndex))
                        {
                            continue;
                        }
                        int visibleFlowIndex = UiDragGap.VisibleIndex(flowIndex,
                            sourceFlowIndex, gapIndex);
                        DrawExpectedInventoryCard(
                            UiFlowGrid.Cell(view,
                                UiDragGap.ShiftedIndex(visibleFlowIndex, visibleGapIndex),
                                columns, size), flowIndex, entries[i], entry);
                    }
                }, true, 0f, requiredCardDrag.IsAny);
            if (Event.current.type == EventType.MouseUp)
            {
                // N19: only the card owning the pending key consumes the release;
                // anything left over is stale.
                requiredCardClickGroupId = null;
            }

            if (requiredCardDrag.Active && dragEntry != null && !string.IsNullOrEmpty(cardSourceKey))
            {
                UiDragGhost.DrawFloating(dragDef?.uiIcon, dragLabel,
                    Event.current.mousePosition, new Vector2(size, size),
                    delegate(Rect card)
                    {
                        // R16: look the dragged group up by key in the live plan
                        // entries each frame so count/state/color/name refresh.
                        ExpectedInventoryEntry? live = entries.FirstOrDefault(value =>
                            string.Equals(value.GroupId, cardSourceKey,
                                StringComparison.Ordinal));
                        if (live == null)
                        {
                            return;
                        }
                        DrawExpectedCardPreview(card, live, entry, live.Def,
                            !string.IsNullOrWhiteSpace(live.Label)
                                ? live.Label
                                : (live.Def != null ? live.Def.LabelCap.ToString() : ""));
                    });
            }
        }
    }
}
