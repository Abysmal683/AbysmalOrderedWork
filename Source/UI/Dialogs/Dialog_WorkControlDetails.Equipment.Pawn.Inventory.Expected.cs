using System;
using System.Collections.Generic;
using System.Linq;
using OrderedWork.Core;
using OrderedWork.Data;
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
        private sealed class ExpectedAlternativeState
        {
            public string Label = "";
            public bool Disabled;
            public bool Extra;
            public int Available;
            public int Priority;
        }

        private sealed class ExpectedInventoryEntry
        {
            public ThingDef Def = null!;
            public string GroupId = "";
            public string Label = "";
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
            public bool Extra;
        }

        /// <summary>Two views of the Required panel (P5/A1).</summary>
        private enum RequiredPanelView
        {
            Group,
            Overrides
        }

        private enum RequiredOverrideRowKind
        {
            Section,
            PrimaryLock,
            ForcedApparel,
            HandGroup,
            CustomGroup,
            GroupOverride,
            Clean
        }

        private sealed class RequiredOverrideRow
        {
            public RequiredOverrideRowKind Kind;
            public string Label = "";
            public string Value = "";
            public string Tooltip = "";
            public Color? TextColor;
            public string GroupId = "";
            public Apparel? Apparel;
            public bool Adjustable;
            public bool Unlockable;
            public bool EditOnClick;
        }

        private bool equipmentInventoryExpectedView;
        private Vector2 equipmentInventoryExpectedScroll;
        private readonly object inventoryExpectedScrollOwner = new object();
        private readonly UiDragState requiredCardDrag = new UiDragState("required-card");
        private RequiredPanelView requiredPanelView = RequiredPanelView.Group;
        private string? selectedRequiredGroupId;
        private string? requiredDraftGroupId;
        private string? requiredCardClickGroupId;
        private Vector2 equipmentRequiredPanelScroll;
        private readonly object requiredPanelScrollOwner = new object();

        private void ClearExpectedDragState()
        {
            requiredCardDrag.Cancel();
            requiredCardClickGroupId = null;
        }

        private void DrawExpectedInventory(Rect area, PawnWorkOrder? entry,
            EquipmentEffectivePlan? plan)
        {
            float modeWidth = Mathf.Min(68f, Mathf.Max(0f, area.width * 0.34f));
            Rect viewToggle = new Rect(area.x, area.y, modeWidth, 20f);
            if (UiButtonBar.ButtonEllipsis(viewToggle,
                T("OrderedWork.Equipment.InventoryView.Required", "Required"), true,
                T("OrderedWork.Equipment.InventoryView.RequiredTip",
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
                && !entries.Any(value => string.Equals(value.GroupId, selectedRequiredGroupId,
                    StringComparison.Ordinal))
                && (entry == null
                    || FindPawnInventoryGroup(entry, selectedRequiredGroupId!) == null))
            {
                selectedRequiredGroupId = null;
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
                    .Where(value => !string.IsNullOrWhiteSpace(value.GroupId))
                    .Select(value => value.GroupId)
                    .ToList();
            }

            float buttonWidth = Mathf.Clamp(area.width * 0.2f, 26f, 72f);
            Rect overridesButton = new Rect(area.xMax - buttonWidth, area.y, buttonWidth, 20f);
            Rect groupButton = new Rect(overridesButton.x - buttonWidth - 2f, area.y,
                buttonWidth, 20f);
            if (UiButtonBar.ButtonEllipsis(groupButton,
                T("OrderedWork.Equipment.RequiredPanel.GroupView", "Group / Local"), true,
                T("OrderedWork.Equipment.RequiredPanel.GroupViewTip",
                    "Alternatives, states and counts of the selected required group."),
                requiredPanelView == RequiredPanelView.Group ? UiColors.CompareBlue : (Color?)null))
            {
                requiredPanelView = RequiredPanelView.Group;
            }
            if (UiButtonBar.ButtonEllipsis(overridesButton,
                T("OrderedWork.Equipment.RequiredPanel.OverridesView", "Overrides"), true,
                T("OrderedWork.Equipment.RequiredPanel.OverridesViewTip",
                    "Every lock and pawn override, with quick unlock and adjust."),
                requiredPanelView == RequiredPanelView.Overrides
                    ? UiColors.CompareBlue : (Color?)null))
            {
                requiredPanelView = RequiredPanelView.Overrides;
            }
            Rect header = new Rect(area.x + modeWidth + 4f, area.y,
                Mathf.Max(0f, groupButton.x - area.x - modeWidth - 8f), 22f);
            if (header.width > 0f)
            {
                Widgets.LabelEllipses(header,
                    T("OrderedWork.Equipment.InventoryRequired", "Required inventory") + " · "
                    + entries.Count);
                TooltipHandler.TipRegion(header,
                    T("OrderedWork.Equipment.InventoryRequiredTip",
                        "Sets are summed first. The pawn override adjusts that total; Fixed trims surplus only while undrafted."));
            }

            Rect body = new Rect(area.x, area.y + 24f, area.width,
                Mathf.Max(0f, area.height - 24f));
            const float gap = 4f;
            float panelHeight = Mathf.Clamp(body.height * 0.44f, 46f, 160f);
            if (body.height - panelHeight - gap < UiFlowGrid.MinCellSize)
            {
                panelHeight = Mathf.Max(0f, body.height - UiFlowGrid.MinCellSize - gap);
            }
            Rect gridRect = new Rect(body.x, body.y, body.width,
                Mathf.Max(0f, body.height - panelHeight - (panelHeight > 0f ? gap : 0f)));
            float gridWidth = Mathf.Max(0f, gridRect.width - 16f);
            Rect gridArea = new Rect(0f, 0f, gridWidth, gridRect.height);
            int columns = UiFlowGrid.Columns(gridArea);
            float size = UiFlowGrid.CellSize(gridArea, columns);
            float contentHeight = UiFlowGrid.ContentHeight(entries.Count + 1, columns, size);
            UiScrollPane.Draw(gridRect, ref equipmentInventoryExpectedScroll, contentHeight,
                inventoryExpectedScrollOwner, delegate(Rect view)
                {
                    DrawExpectedAddTile(UiFlowGrid.Cell(view, 0, columns, size), entry);
                    for (int i = 0; i < entries.Count; i++)
                    {
                        DrawExpectedInventoryCard(
                            UiFlowGrid.Cell(view, 1 + i, columns, size), 1 + i,
                            entries[i], entry);
                    }
                }, true, 0f, false, requiredCardDrag.IsAny);

            if (panelHeight > 0f)
            {
                DrawRequiredPanel(new Rect(body.x, gridRect.yMax + gap, body.width, panelHeight),
                    entries, entry);
            }

            if (requiredCardDrag.Active && requiredCardDrag.SourceKey != null)
            {
                ThingDef? dragDef = DefDatabase<ThingDef>.GetNamedSilentFail(
                    requiredCardDrag.SourceKey);
                if (dragDef != null)
                {
                    UiDragGhost.DrawFloating(dragDef.uiIcon, dragDef.LabelCap.ToString(),
                        Event.current.mousePosition);
                }
            }
        }

        private List<ExpectedInventoryEntry> BuildExpectedInventory(EquipmentEffectivePlan? plan)
        {
            List<ExpectedInventoryEntry> result = new List<ExpectedInventoryEntry>();
            if (plan == null)
            {
                return result;
            }

            foreach (InventoryPlanEntry item in plan.InventoryEntries)
            {
                if (item == null || string.IsNullOrEmpty(item.DefName))
                {
                    continue;
                }
                ThingDef? def = DefDatabase<ThingDef>.GetNamedSilentFail(item.DefName);
                bool isPrimary = item.EquipInHand || item.Equipped > 0
                    || string.Equals(plan.PrimaryEquipmentDefName, item.DefName,
                        StringComparison.Ordinal);
                if (def == null || (!item.HasDemand && !isPrimary))
                {
                    continue;
                }
                result.Add(new ExpectedInventoryEntry
                {
                    Def = def,
                    GroupId = item.GroupId,
                    Label = def.LabelCap.ToString(),
                    Alternatives = BuildAlternativeStates(item),
                    SourceSetIds = item.SourceSetIds != null
                        ? new List<string>(item.SourceSetIds)
                        : new List<string>(),
                    Sets = item.Tags,
                    Override = item.Override,
                    Target = item.Target,
                    Actual = item.Carried + item.Equipped,
                    Equipped = item.Equipped,
                    HasDemand = item.HasDemand,
                    IsPrimary = isPrimary,
                    EquipInHand = item.EquipInHand,
                    Deactivated = item.Deactivated,
                    Extra = item.Target > 0 && item.Carried + item.Equipped > item.Target
                });
            }
            string? primaryDef = plan.PrimaryEquipmentDefName
                ?? pawn.equipment?.Primary?.def?.defName;
            if (!string.IsNullOrWhiteSpace(primaryDef)
                && !result.Any(value => string.Equals(value.Def.defName, primaryDef,
                    StringComparison.Ordinal)))
            {
                ThingDef? primaryThing = DefDatabase<ThingDef>.GetNamedSilentFail(primaryDef);
                if (primaryThing != null)
                {
                    bool equipped = string.Equals(pawn.equipment?.Primary?.def?.defName,
                        primaryDef, StringComparison.Ordinal);
                    result.Add(new ExpectedInventoryEntry
                    {
                        Def = primaryThing,
                        Label = primaryThing.LabelCap.ToString(),
                        Sets = 0,
                        Target = 0,
                        Actual = equipped ? 1 : 0,
                        Equipped = equipped ? 1 : 0,
                        HasDemand = false,
                        IsPrimary = true,
                        EquipInHand = true
                    });
                }
            }
            return result;
        }

        private static string DefLabelOf(string defName)
        {
            ThingDef? def = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
            return def == null ? defName : def.LabelCap.ToString();
        }

        /// <summary>
        /// Per-def state of the group list (R16): disabled when the resolution
        /// deactivated the alternative, extra when the pawn holds surplus copies,
        /// no label for the default pick.
        /// </summary>
        private static List<ExpectedAlternativeState> BuildAlternativeStates(InventoryPlanEntry item)
        {
            List<ExpectedAlternativeState> result = new List<ExpectedAlternativeState>();
            int remaining = Math.Max(0, item.Target);
            foreach (InventoryAlternativeState alternative in item.OrderedAlternatives)
            {
                if (alternative == null || string.IsNullOrWhiteSpace(alternative.DefName))
                {
                    continue;
                }
                ExpectedAlternativeState state = new ExpectedAlternativeState
                {
                    Label = DefLabelOf(alternative.DefName),
                    Priority = alternative.Priority,
                    Available = Math.Max(0, alternative.Carried)
                        + Math.Max(0, alternative.Equipped)
                };
                if (!alternative.Active)
                {
                    state.Disabled = true;
                }
                else
                {
                    int available = state.Available;
                    int used = Math.Min(remaining, available);
                    remaining -= used;
                    state.Extra = available > used;
                }
                result.Add(state);
            }
            return result;
        }

        private string AlternativeStateSuffix(ExpectedAlternativeState alternative)
        {
            return " — " + AlternativeStateLabel(alternative);
        }

        /// <summary>R16 states: disabled, extra or the plain default pick.</summary>
        private string AlternativeStateLabel(ExpectedAlternativeState alternative)
        {
            if (alternative.Disabled)
            {
                return T("OrderedWork.Equipment.GroupState.Disabled", "disabled");
            }
            if (alternative.Extra)
            {
                return T("OrderedWork.Equipment.GroupState.Extra", "extra");
            }
            return T("OrderedWork.Equipment.GroupState.Default", "default");
        }

        private void DrawExpectedAddTile(Rect card, PawnWorkOrder? entry)
        {
            Widgets.DrawBoxSolid(card, UiColors.Card);
            bool hovered = Mouse.IsOver(card) || card.Contains(Event.current.mousePosition);
            bool draftOpen = !string.IsNullOrWhiteSpace(requiredDraftGroupId);
            UiBorder.Draw(card, UiBorderStyle.Standard, draftOpen, hovered);
            Text.Font = GameFont.Medium;
            Text.Anchor = TextAnchor.MiddleCenter;
            Widgets.Label(card, "+");
            Text.Anchor = TextAnchor.UpperLeft;
            Text.Font = GameFont.Small;
            TooltipHandler.TipRegion(card, draftOpen
                ? T("OrderedWork.Equipment.RequiredPanel.DraftOpenTip",
                    "New group open: pick its items in Addable.")
                : T("OrderedWork.Equipment.InventoryAddRequiredTip",
                    "Create a new required group and pick its items in Addable."));
            if (Widgets.ButtonInvisible(card) && entry != null)
            {
                BeginRequiredDraftGroup(entry);
            }
        }

        private void DrawExpectedInventoryCard(Rect card, int index,
            ExpectedInventoryEntry item, PawnWorkOrder? entry)
        {
            windowDragPriority.BlockOver(card);
            Widgets.DrawBoxSolid(card, UiColors.Card);
            bool hovered = Mouse.IsOver(card);
            bool dragTarget = requiredCardDrag.IsTarget(index);
            bool selected = !string.IsNullOrWhiteSpace(item.GroupId)
                && string.Equals(selectedRequiredGroupId, item.GroupId, StringComparison.Ordinal);
            string name = item.Label;
            bool showGhost = item.IsPrimary && item.Target <= 0;
            Color? cardState = item.Deactivated
                ? UiColors.WarningText
                : item.EquipInHand && !string.IsNullOrWhiteSpace(item.GroupId)
                    ? UiColors.Forced
                    : showGhost ? UiColors.PrimaryState : (Color?)null;
            UiBorder.Draw(card, UiBorderStyle.Standard, selected || dragTarget, hovered,
                cardState);

            Rect icon = new Rect(card.x + 4f, card.y + 16f,
                Mathf.Max(0f, card.width - UiSpacing.Small), Mathf.Max(0f, card.height - 34f));
            if (item.Def.uiIcon != null)
            {
                // R12: a deactivated group uses the disabled treatment (dim, no
                // border change).
                Color iconColor = GUI.color;
                if (item.Deactivated)
                {
                    GUI.color = UiColors.DisabledText;
                }
                GUI.DrawTexture(icon, item.Def.uiIcon, ScaleMode.ScaleToFit, true);
                GUI.color = iconColor;
            }
            if (!requiredCardDrag.Active)
            {
                string alternativesLine = item.Alternatives.Count > 0
                    ? "\n" + T("OrderedWork.Equipment.Editor.Alternatives", "Alternatives") + ":"
                        + "\n  " + string.Join("\n  ", item.Alternatives
                            .Select(alternative => alternative.Label + AlternativeStateSuffix(alternative)))
                    : "";
                TooltipHandler.TipRegion(card, name + alternativesLine
                + (item.EquipInHand
                    ? "\n" + T("OrderedWork.Equipment.Editor.GroupHandLabel", "Hand group")
                    : "")
                + (item.Deactivated
                    ? "\n" + T("OrderedWork.Equipment.GroupState.Disabled", "disabled")
                    : item.Extra
                        ? "\n" + T("OrderedWork.Equipment.GroupState.Extra", "extra")
                        : "")
                + "\n" + T("OrderedWork.Equipment.InventorySets", "Sets") + ": " + item.Sets
                + "\n" + T("OrderedWork.Equipment.InventoryOverride", "Override") + ": "
                    + (item.Override >= 0 ? "+" : "") + item.Override
                + "\n" + T("OrderedWork.Equipment.InventoryTarget", "Target") + ": " + item.Target
                + "\n" + T("OrderedWork.Equipment.InventoryActual", "Actual") + ": " + item.Actual
                + "\n" + T("OrderedWork.Equipment.InventoryEquipped", "Equipped") + ": "
                    + item.Equipped
                + "\n" + T("OrderedWork.Equipment.Quantity", "Quantity") + ": "
                    + T("OrderedWork.Equipment.QuantityStepTip",
                        "Shift x10 · Ctrl x100 · Ctrl+Shift x1000.")
                + "\n" + (item.IsPrimary
                    ? T("OrderedWork.Equipment.InventoryPrimaryMarker",
                        "G: primary ghost with a zero target. The equipped primary counts toward the target.")
                    : T("OrderedWork.Equipment.InventoryMode.FixedTip",
                        "Fixed: keeps the exact target while undrafted and trims surplus."))
                + "\n" + T("OrderedWork.Equipment.InventoryOpenGroupTip",
                    "Click to select this group and show its alternatives in the panel below. Click the selected card again to deselect.")
                + BiocodedForDef(item.Def));
            }

            if (Event.current.type == EventType.MouseUp
                && !string.IsNullOrWhiteSpace(requiredCardClickGroupId))
            {
                string pending = requiredCardClickGroupId!;
                bool onCard = string.Equals(pending, item.GroupId, StringComparison.Ordinal)
                    && card.Contains(Event.current.mousePosition);
                requiredCardClickGroupId = null;
                if (onCard && entry != null)
                {
                    ToggleRequiredGroupSelection(entry, pending);
                }
            }

            Rect modeRect = new Rect(card.x + UiSpacing.Micro, card.y + UiSpacing.Micro, UiSpacing.XLarge, UiSpacing.LargeGap);
            Color previous = GUI.color;
            if (showGhost)
            {
                GUI.color = UiColors.WarningText;
                Widgets.DrawBoxSolid(modeRect, UiColors.WarningText);
                GUI.color = Color.black;
                Text.Font = GameFont.Tiny;
                Text.Anchor = TextAnchor.MiddleCenter;
                Widgets.Label(modeRect, "G");
                Text.Anchor = TextAnchor.UpperLeft;
            }
            GUI.color = previous;
            Text.Font = GameFont.Small;

            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.UpperRight;
            Color countColor = GUI.color;
            GUI.color = item.Deactivated
                ? UiColors.DisabledText
                : item.Actual < item.Target
                    ? UiColors.WarningText
                    : UiColors.SelectionGreen;
            if (item.Target > 0)
            {
                Widgets.Label(new Rect(card.xMax - 32f, card.y + 1f, 30f, UiSpacing.LargeGap),
                    CompactCount(item.Target));
            }
            GUI.color = countColor;
            Text.Anchor = TextAnchor.UpperLeft;
            Text.Font = GameFont.Small;

            Rect minus = new Rect(card.x + 4f, card.yMax - 19f, 19f, 16f);
            Rect plus = new Rect(card.xMax - 23f, card.yMax - 19f, 19f, 16f);
            bool overControls = (showGhost && Mouse.IsOver(modeRect))
                || Mouse.IsOver(minus) || Mouse.IsOver(plus);
            if (Event.current.type == EventType.MouseDown && Event.current.button == 0
                && Mouse.IsOver(card) && !overControls && entry != null
                && !string.IsNullOrWhiteSpace(item.GroupId)
                && !requiredCardDrag.IsAny)
            {
                requiredCardClickGroupId = item.GroupId;
                requiredCardDrag.Begin(index, item.GroupId,
                    Event.current.mousePosition);
            }
            else if (requiredCardDrag.IsAny && Mouse.IsOver(card)
                && index != requiredCardDrag.SourceIndex
                && !string.IsNullOrWhiteSpace(item.GroupId))
            {
                requiredCardDrag.Hover(new UiDragTarget(index, item.GroupId,
                        Event.current.mousePosition.x < card.center.x),
                    Event.current.mousePosition);
                if (Event.current.type == EventType.MouseDrag)
                {
                    Event.current.Use();
                }
            }
            if (dragTarget)
            {
                UiDragGhost.DrawInsertion(card, UiDragAxis.Vertical, requiredCardDrag.TargetBefore);
            }

            int step = UiQuantityStep.Current();
            if (UiButtonBar.Button(minus, "−", entry != null,
                T("OrderedWork.Equipment.InventoryDecrease",
                    "Decrease the pawn override. Shift x10, Ctrl x100, both x1000."))
                && entry != null)
            {
                AdjustInventoryGroup(entry, item.GroupId, -step);
            }
            if (UiButtonBar.Button(plus, "+", entry != null,
                T("OrderedWork.Equipment.InventoryIncrease",
                    "Increase the pawn override. Shift x10, Ctrl x100, both x1000."))
                && entry != null)
            {
                AdjustInventoryGroup(entry, item.GroupId, step);
            }

            if (Event.current.type == EventType.MouseDown && Event.current.button == 1
                && (Mouse.IsOver(card))
                && entry != null)
            {
                Find.WindowStack.Add(new FloatMenu(new List<FloatMenuOption>
                {
                    new FloatMenuOption(
                        T("OrderedWork.Equipment.RequiredPanel.EditGroup", "Edit group"),
                        !string.IsNullOrWhiteSpace(item.GroupId)
                            ? (Action)delegate { OpenGroupEditorFor(entry, item.GroupId); }
                            : null),
                    new FloatMenuOption(
                        T("OrderedWork.Equipment.RemoveInventoryOverride",
                            "Remove pawn override"),
                        delegate { RemoveInventoryGroupOverride(entry, item.GroupId); }),
                    new FloatMenuOption(T("OrderedWork.Equipment.InfoCard", "Info card"),
                        delegate
                        {
                            Find.WindowStack.Add(new Dialog_InfoCard(item.Def));
                        })
                }));
                Event.current.Use();
            }
            // Register the card as a GUI control so the parent Window's whole-panel
            // drag cannot steal the pointer. The return value is intentionally unused.
            Widgets.ButtonInvisible(card);
        }

        private void DrawRequiredPanel(Rect area, List<ExpectedInventoryEntry> entries,
            PawnWorkOrder? entry)
        {
            if (area.width < 40f || area.height < 16f)
            {
                return;
            }
            Widgets.DrawBoxSolid(area, UiColors.ColumnBackground);
            UiBorder.Draw(area);
            Rect body = UiInset.All(area, 3f);
            if (requiredPanelView == RequiredPanelView.Overrides)
            {
                DrawRequiredOverridesPanel(body, entries, entry);
            }
            else
            {
                DrawRequiredGroupPanel(body, entries, entry);
            }
        }

        private void DrawRequiredGroupPanel(Rect area, List<ExpectedInventoryEntry> entries,
            PawnWorkOrder? entry)
        {
            bool draft = !string.IsNullOrWhiteSpace(requiredDraftGroupId);
            ExpectedInventoryEntry? selected = string.IsNullOrWhiteSpace(selectedRequiredGroupId)
                ? null
                : entries.FirstOrDefault(value => string.Equals(value.GroupId,
                    selectedRequiredGroupId, StringComparison.Ordinal));
            if (selected == null && !draft)
            {
                Widgets.LabelEllipses(new Rect(area.x + 2f, area.y + 2f,
                    Mathf.Max(0f, area.width - 4f), 20f),
                    T("OrderedWork.Equipment.RequiredPanel.NoGroupSelected",
                        "Select a required group card."));
                return;
            }

            const float rowHeight = 20f;
            const float gap = 2f;
            List<ExpectedAlternativeState> alternatives = selected?.Alternatives
                ?? new List<ExpectedAlternativeState>();
            float contentHeight = 22f + gap + (selected != null ? rowHeight + gap : 0f)
                + Mathf.Max(1, alternatives.Count) * (rowHeight + gap);
            UiScrollPane.Draw(area, ref equipmentRequiredPanelScroll,
                Mathf.Max(area.height, contentHeight), requiredPanelScrollOwner,
                delegate(Rect view)
                {
                    UiRows rows = new UiRows(view, rowHeight, gap);
                    Rect header = rows.Next(22f);
                    string title = selected != null
                        ? selected.Label
                        : T("OrderedWork.Equipment.RequiredPanel.DraftGroup",
                            "New group — pick items in Addable");
                    float editWidth = selected != null && entry != null
                        ? Mathf.Min(72f, Mathf.Max(0f, header.width * 0.5f))
                        : 0f;
                    Rect editButton = new Rect(header.xMax - editWidth, header.y, editWidth, 20f);
                    Widgets.LabelEllipses(new Rect(header.x, header.y,
                        Mathf.Max(0f, header.width - editWidth - 4f), 20f), title);
                    if (editWidth > 0f && UiButtonBar.ButtonEllipsis(editButton,
                        T("OrderedWork.Equipment.RequiredPanel.EditGroup", "Edit group"), true,
                        T("OrderedWork.Equipment.RequiredPanel.EditGroupTip",
                            "Open this group: set groups open their set editor, pawn-owned groups edit their alternatives.")))
                    {
                        OpenGroupEditorFor(entry!, selected!.GroupId);
                    }
                    if (selected != null)
                    {
                        Rect info = rows.Next();
                        Widgets.LabelEllipses(info, GroupContextLine(selected));
                        TooltipHandler.TipRegion(info, GroupContextTooltip(selected));
                    }
                    if (alternatives.Count == 0)
                    {
                        Widgets.LabelEllipses(rows.Next(),
                            T("OrderedWork.Equipment.RequiredPanel.NoAlternatives",
                                "No alternatives yet."));
                        return;
                    }
                    for (int i = 0; i < alternatives.Count; i++)
                    {
                        DrawRequiredAlternativeRow(rows.Next(), i, alternatives[i]);
                    }
                });
        }

        private void DrawRequiredAlternativeRow(Rect row, int index,
            ExpectedAlternativeState alternative)
        {
            Color previous = GUI.color;
            if (alternative.Disabled)
            {
                GUI.color = UiColors.DisabledText;
            }
            else if (alternative.Extra)
            {
                GUI.color = UiColors.WarningText;
            }
            string state = AlternativeStateLabel(alternative);
            string label = "#" + (index + 1) + "  " + alternative.Label + "  ·  " + state;
            Text.Anchor = TextAnchor.MiddleRight;
            Widgets.LabelEllipses(new Rect(row.xMax - 40f, row.y, 40f, row.height),
                "x" + alternative.Available);
            Text.Anchor = TextAnchor.UpperLeft;
            Widgets.LabelEllipses(new Rect(row.x, row.y, Mathf.Max(0f, row.width - 44f),
                row.height), label);
            GUI.color = previous;
            string tip = alternative.Label + " · " + state + " x" + alternative.Available;
            TooltipHandler.TipRegion(row, tip);
        }

        private void DrawRequiredOverridesPanel(Rect area, List<ExpectedInventoryEntry> entries,
            PawnWorkOrder? entry)
        {
            List<RequiredOverrideRow> rows = BuildRequiredOverrideRows(entries, entry);
            const float rowHeight = 22f;
            const float gap = 2f;
            float contentHeight = 0f;
            foreach (RequiredOverrideRow row in rows)
            {
                contentHeight += (row.Kind == RequiredOverrideRowKind.Section ? 18f : rowHeight) + gap;
            }
            UiScrollPane.Draw(area, ref equipmentRequiredPanelScroll,
                Mathf.Max(area.height, contentHeight), requiredPanelScrollOwner,
                delegate(Rect view)
                {
                    UiRows cursor = new UiRows(view, rowHeight, gap);
                    foreach (RequiredOverrideRow row in rows)
                    {
                        if (row.Kind == RequiredOverrideRowKind.Section)
                        {
                            Widgets.Label(cursor.Next(18f), row.Label);
                            continue;
                        }
                        DrawRequiredOverrideRow(cursor.Next(), row, entry);
                    }
                });
        }

        private List<RequiredOverrideRow> BuildRequiredOverrideRows(
            List<ExpectedInventoryEntry> entries, PawnWorkOrder? entry)
        {
            List<RequiredOverrideRow> rows = new List<RequiredOverrideRow>();
            rows.Add(new RequiredOverrideRow
            {
                Kind = RequiredOverrideRowKind.Section,
                Label = T("OrderedWork.Equipment.RequiredPanel.Locks", "Locks")
            });
            string? primaryLock = PrimaryEquipmentPolicy.LockedDefName(entry);
            if (!string.IsNullOrWhiteSpace(primaryLock))
            {
                rows.Add(new RequiredOverrideRow
                {
                    Kind = RequiredOverrideRowKind.PrimaryLock,
                    Label = string.Format(
                        T("OrderedWork.Equipment.RequiredPanel.PrimaryLock", "Primary: {0}"),
                        DefLabelOf(primaryLock!)),
                    Value = T("OrderedWork.Equipment.Forced", "Forced / locked"),
                    Tooltip = T("OrderedWork.Equipment.RequiredPanel.PrimaryLockTip",
                        "The primary weapon is locked. Unlock to let the plan choose again."),
                    TextColor = UiColors.Forced,
                    Unlockable = true
                });
            }
            foreach (Apparel apparel in (pawn.outfits?.forcedHandler?.ForcedApparel
                ?? new List<Apparel>()))
            {
                if (apparel == null)
                {
                    continue;
                }
                rows.Add(new RequiredOverrideRow
                {
                    Kind = RequiredOverrideRowKind.ForcedApparel,
                    Label = apparel.LabelCap.ToString(),
                    Value = T("OrderedWork.Equipment.Forced", "Forced / locked"),
                    Tooltip = T("OrderedWork.Equipment.RequiredPanel.ForcedTip",
                        "Locked garment. Unlock to release it."),
                    TextColor = UiColors.Forced,
                    Apparel = apparel,
                    Unlockable = true
                });
            }
            foreach (ExpectedInventoryEntry item in entries)
            {
                if (!item.EquipInHand || item.Deactivated
                    || string.IsNullOrWhiteSpace(item.GroupId))
                {
                    continue;
                }
                bool custom = entry != null
                    && FindPawnInventoryGroup(entry, item.GroupId) != null;
                rows.Add(new RequiredOverrideRow
                {
                    Kind = RequiredOverrideRowKind.HandGroup,
                    Label = string.Format(
                        T("OrderedWork.Equipment.RequiredPanel.HandGroup", "Hand group: {0}"),
                        item.Label),
                    Value = T("OrderedWork.Equipment.Editor.GroupHandLabel", "Hand group"),
                    Tooltip = custom
                        ? T("OrderedWork.Equipment.RequiredPanel.HandUnlockTip",
                            "Unlock this hand group.")
                        : T("OrderedWork.Equipment.RequiredPanel.HandEditTip",
                            "Open the set editor to change this hand group."),
                    TextColor = UiColors.Forced,
                    GroupId = item.GroupId,
                    Unlockable = custom,
                    EditOnClick = !custom
                });
            }
            if (rows.Count == 1)
            {
                rows.Add(new RequiredOverrideRow
                {
                    Kind = RequiredOverrideRowKind.Clean,
                    Label = T("OrderedWork.Equipment.RequiredPanel.NoLocks", "No locks."),
                    TextColor = UiColors.DisabledText
                });
            }

            rows.Add(new RequiredOverrideRow
            {
                Kind = RequiredOverrideRowKind.Section,
                Label = T("OrderedWork.Equipment.RequiredPanel.Overrides", "Pawn overrides")
            });
            int overrideStart = rows.Count;
            if (entry?.inventoryGroups != null)
            {
                foreach (PawnInventoryGroup group in entry.inventoryGroups.ToList())
                {
                    if (group == null || string.IsNullOrWhiteSpace(group.id))
                    {
                        continue;
                    }
                    rows.Add(new RequiredOverrideRow
                    {
                        Kind = RequiredOverrideRowKind.CustomGroup,
                        Label = string.Format(
                            T("OrderedWork.Equipment.RequiredPanel.CustomGroup",
                                "Custom group: {0}"), PawnGroupLabel(group)),
                        Value = "x" + group.count,
                        Tooltip = T("OrderedWork.Equipment.RequiredPanel.CustomGroupTip",
                            "Pawn custom group. Adjust its count, click to edit its alternatives or right-click to remove it."),
                        GroupId = group.id,
                        Adjustable = true,
                        Unlockable = true,
                        EditOnClick = true
                    });
                }
            }
            if (entry?.equipmentOverrides != null)
            {
                foreach (PawnEquipmentOverride value in entry.equipmentOverrides.ToList())
                {
                    if (value == null || !string.Equals(value.kind,
                            EquipmentOverridesMapper.InventoryGroupKind, StringComparison.Ordinal)
                        || value.count == 0
                        || entry.inventoryGroups.Any(group => group != null
                            && string.Equals(group.id, value.groupId, StringComparison.Ordinal)))
                    {
                        continue;
                    }
                    ExpectedInventoryEntry? planEntry = entries.FirstOrDefault(item =>
                        string.Equals(item.GroupId, value.groupId, StringComparison.Ordinal));
                    rows.Add(new RequiredOverrideRow
                    {
                        Kind = RequiredOverrideRowKind.GroupOverride,
                        Label = string.Format(
                            T("OrderedWork.Equipment.RequiredPanel.GroupOverride",
                                "Group override: {0}"),
                            planEntry != null ? planEntry.Label : value.groupId),
                        Value = (value.count > 0 ? "+" : "") + value.count,
                        Tooltip = T("OrderedWork.Equipment.RequiredPanel.GroupOverrideTip",
                            "Adjust this group override, click to edit the group or right-click to remove the override."),
                        GroupId = value.groupId,
                        Adjustable = true,
                        Unlockable = true,
                        EditOnClick = true
                    });
                }
            }
            if (rows.Count == overrideStart)
            {
                rows.Add(new RequiredOverrideRow
                {
                    Kind = RequiredOverrideRowKind.Clean,
                    Label = T("OrderedWork.Equipment.RequiredPanel.NoOverrides",
                        "No pawn overrides."),
                    TextColor = UiColors.DisabledText
                });
            }

            rows.Add(new RequiredOverrideRow
            {
                Kind = RequiredOverrideRowKind.Section,
                Label = T("OrderedWork.Equipment.RequiredPanel.Clean", "No override")
            });
            int cleanStart = rows.Count;
            foreach (ExpectedInventoryEntry item in entries)
            {
                if (string.IsNullOrWhiteSpace(item.GroupId))
                {
                    continue;
                }
                if (item.EquipInHand && !item.Deactivated)
                {
                    continue;
                }
                if (entry != null && FindPawnInventoryGroup(entry, item.GroupId) != null)
                {
                    continue;
                }
                if (HasInventoryGroupOverride(entry, item.GroupId))
                {
                    continue;
                }
                rows.Add(new RequiredOverrideRow
                {
                    Kind = RequiredOverrideRowKind.Clean,
                    Label = item.Label,
                    Value = GroupSourceLine(item),
                    Tooltip = GroupContextTooltip(item),
                    TextColor = item.Deactivated ? UiColors.DisabledText : (Color?)null
                });
            }
            if (rows.Count == cleanStart)
            {
                rows.Add(new RequiredOverrideRow
                {
                    Kind = RequiredOverrideRowKind.Clean,
                    Label = T("OrderedWork.Equipment.RequiredPanel.NoCleanEntries",
                        "No set-only entries."),
                    TextColor = UiColors.DisabledText
                });
            }
            return rows;
        }

        private void DrawRequiredOverrideRow(Rect row, RequiredOverrideRow data,
            PawnWorkOrder? entry)
        {
            bool hasGroup = entry != null && !string.IsNullOrWhiteSpace(data.GroupId);
            bool editable = hasGroup && data.EditOnClick;
            bool adjustable = hasGroup && data.Adjustable;
            const float buttonWidth = 22f;
            const float buttonGap = 2f;
            float reserved = 0f;
            if (adjustable)
            {
                reserved += (buttonWidth + buttonGap) * 2f;
            }
            if (data.Unlockable)
            {
                reserved += buttonWidth + buttonGap;
            }
            float buttonsX = row.xMax - reserved;
            bool drawActions = row.width > reserved + 24f;
            Rect minus = new Rect(buttonsX, row.y + 2f, buttonWidth, row.height - 4f);
            Rect plus = new Rect(minus.xMax + buttonGap, row.y + 2f, buttonWidth, row.height - 4f);
            Rect unlock = adjustable
                ? new Rect(plus.xMax + buttonGap, row.y + 2f, buttonWidth, row.height - 4f)
                : new Rect(buttonsX, row.y + 2f, buttonWidth, row.height - 4f);

            Color previous = GUI.color;
            if (data.TextColor.HasValue)
            {
                GUI.color = data.TextColor.Value;
            }
            float valueWidth = Mathf.Max(0f,
                Mathf.Min(96f, row.width - reserved - 8f));
            Rect valueRect = new Rect(buttonsX - valueWidth - 4f, row.y, valueWidth, row.height);
            Text.Anchor = TextAnchor.MiddleRight;
            Widgets.LabelEllipses(valueRect, data.Value);
            Text.Anchor = TextAnchor.UpperLeft;
            Widgets.LabelEllipses(new Rect(row.x, row.y,
                Mathf.Max(0f, valueRect.x - row.x - 4f), row.height), data.Label);
            GUI.color = previous;

            if (!string.IsNullOrEmpty(data.Tooltip))
            {
                TooltipHandler.TipRegion(row, data.Tooltip);
            }
            if (adjustable && drawActions)
            {
                int step = UiQuantityStep.Current();
                if (UiButtonBar.Button(minus, "−", true,
                    T("OrderedWork.Equipment.InventoryDecrease", "Decrease the pawn override.")))
                {
                    AdjustInventoryGroup(entry!, data.GroupId, -step);
                }
                if (UiButtonBar.Button(plus, "+", true,
                    T("OrderedWork.Equipment.InventoryIncrease", "Increase the pawn override.")))
                {
                    AdjustInventoryGroup(entry!, data.GroupId, step);
                }
            }
            if (data.Unlockable && drawActions && UiButtonBar.Button(unlock, "×", true,
                T("OrderedWork.Equipment.RequiredPanel.UnlockTip",
                    "Release this lock or remove this override.")))
            {
                UnlockRequiredRow(entry, data);
            }
            if (editable && Widgets.ButtonInvisible(new Rect(row.x, row.y,
                Mathf.Max(0f, buttonsX - row.x), row.height)))
            {
                OpenGroupEditorFor(entry!, data.GroupId);
            }
            if (hasGroup && (data.Kind == RequiredOverrideRowKind.CustomGroup
                    || data.Kind == RequiredOverrideRowKind.GroupOverride)
                && Event.current.type == EventType.MouseDown && Event.current.button == 1
                && (Mouse.IsOver(row) || row.Contains(Event.current.mousePosition)))
            {
                RemoveInventoryGroupOverride(entry!, data.GroupId);
                Event.current.Use();
            }
        }

        private string GroupContextLine(ExpectedInventoryEntry item)
        {
            return T("OrderedWork.Equipment.InventorySets", "Sets") + ": " + item.Sets
                + " · " + T("OrderedWork.Equipment.InventoryOverride", "Override") + ": "
                + (item.Override >= 0 ? "+" : "") + item.Override
                + " · " + T("OrderedWork.Equipment.InventoryTarget", "Target") + ": "
                + item.Target
                + " · " + T("OrderedWork.Equipment.InventoryActual", "Actual") + ": "
                + item.Actual
                + (item.EquipInHand
                    ? " · " + T("OrderedWork.Equipment.Editor.GroupHandLabel", "Hand group")
                    : "")
                + (item.Deactivated
                    ? " · " + T("OrderedWork.Equipment.GroupState.Disabled", "disabled")
                    : item.Extra
                        ? " · " + T("OrderedWork.Equipment.GroupState.Extra", "extra")
                        : "");
        }

        private string GroupContextTooltip(ExpectedInventoryEntry item)
        {
            string text = item.Label + "\n" + GroupContextLine(item) + "\n"
                + GroupSourceLine(item);
            if (item.Alternatives.Count > 0)
            {
                text += "\n" + T("OrderedWork.Equipment.Editor.Alternatives", "Alternatives")
                    + ":\n  " + string.Join("\n  ", item.Alternatives
                        .Select(alternative => alternative.Label
                            + AlternativeStateSuffix(alternative)));
            }
            return text;
        }

        private string GroupSourceLine(ExpectedInventoryEntry item)
        {
            string fromSet = SetNamesLabel(item.SourceSetIds);
            if (!string.IsNullOrEmpty(fromSet))
            {
                return string.Format(
                    T("OrderedWork.Equipment.RequiredPanel.FromSet", "from set: {0}"), fromSet);
            }
            return T("OrderedWork.Equipment.RequiredPanel.NoOverride", "no override");
        }

        private string SetNamesLabel(List<string> setIds)
        {
            if (setIds == null || setIds.Count == 0)
            {
                return "";
            }
            List<EquipmentSet> sets = GetEquipmentSets();
            List<string> names = new List<string>();
            foreach (string id in setIds)
            {
                if (string.IsNullOrWhiteSpace(id))
                {
                    continue;
                }
                EquipmentSet? set = sets.FirstOrDefault(value => value != null
                    && string.Equals(value.Id, id, StringComparison.Ordinal));
                string name = set != null ? set.Name : id;
                if (!names.Contains(name))
                {
                    names.Add(name);
                }
            }
            return string.Join(", ", names);
        }

        private static bool HasInventoryGroupOverride(PawnWorkOrder? entry, string groupId)
        {
            return entry?.equipmentOverrides != null && entry.equipmentOverrides.Any(value =>
                value != null
                && string.Equals(value.kind, EquipmentOverridesMapper.InventoryGroupKind,
                    StringComparison.Ordinal)
                && string.Equals(value.groupId, groupId, StringComparison.Ordinal));
        }

        private static string PawnGroupLabel(PawnInventoryGroup group)
        {
            List<string> names = (group.alternatives ?? new List<PawnInventoryAlternative>())
                .Where(value => value != null && !string.IsNullOrWhiteSpace(value.defName))
                .OrderBy(value => value.priority)
                .Select(value => DefLabelOf(value.defName))
                .ToList();
            return names.Count == 0 ? group.id : string.Join(" / ", names);
        }

        private void MoveExpectedInventoryOrder(PawnWorkOrder? entry,
            UiDragResult result)
        {
            int sourceIndex = result.SourceIndex;
            int targetIndex = result.TargetIndex;
            if (entry == null || sourceIndex < 0 || targetIndex < 0
                || string.Equals(result.SourceKey, result.TargetKey, StringComparison.Ordinal))
            {
                return;
            }
            string from = result.SourceKey ?? "";
            string to = result.TargetKey ?? "";
            if (from.Length == 0 || to.Length == 0)
            {
                return;
            }
            List<string> order = entry.inventoryOrder;
            if (!order.Contains(from)) order.Add(from);
            if (!order.Contains(to)) order.Add(to);
            int fromIndex = order.IndexOf(from);
            int toIndex = order.IndexOf(to);
            if (fromIndex < 0 || toIndex < 0 || fromIndex == toIndex)
            {
                return;
            }
            int insert = result.Before ? toIndex : toIndex + 1;
            if (fromIndex < insert) insert--;
            string value = order[fromIndex];
            order.RemoveAt(fromIndex);
            order.Insert(insert, value);
            TouchEquipmentOverrides(entry);
            OrderedWorkMod.DebugLog("[OrderedWork][RowDrag:required-card] apply moved=True"
                + " source=" + from + ":" + sourceIndex
                + " target=" + to + ":" + targetIndex
                + " before=" + result.Before, OrderedWorkLogCategory.WorkControl);
        }

        private static string CompactCount(int value)
        {
            return value >= 10000 ? "9999+" : value.ToString();
        }
    }
}
