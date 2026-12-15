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
                : (IsPrimary && Def != null
                    ? RequiredGhostSelectionPrefix + Def.defName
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

            Rect header = new Rect(area.x + modeWidth + 4f, area.y,
                Mathf.Max(0f, area.width - modeWidth - 8f), 22f);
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
            Rect gridRect = body;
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
            if (Event.current.type == EventType.MouseUp)
            {
                // N19: only the card owning the pending key consumes the release;
                // anything left over is stale.
                requiredCardClickGroupId = null;
            }

            if (requiredCardDrag.Active && requiredCardDrag.SourceKey != null)
            {
                ExpectedInventoryEntry? dragEntry = entries.FirstOrDefault(value =>
                    string.Equals(value.GroupId, requiredCardDrag.SourceKey,
                        StringComparison.Ordinal));
                string? dragDefName = dragEntry?.Def?.defName;
                ThingDef? dragDef = string.IsNullOrWhiteSpace(dragDefName)
                    ? null
                    : DefDatabase<ThingDef>.GetNamedSilentFail(dragDefName!);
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
                if (item == null)
                {
                    continue;
                }
                ThingDef? def = string.IsNullOrEmpty(item.DefName)
                    ? null
                    : DefDatabase<ThingDef>.GetNamedSilentFail(item.DefName);
                bool isPrimary = item.EquipInHand || item.Equipped > 0
                    || (!string.IsNullOrEmpty(item.DefName)
                        && string.Equals(plan.PrimaryEquipmentDefName, item.DefName,
                            StringComparison.Ordinal));
                List<ExpectedAlternativeState> alternatives = BuildAlternativeStates(item);
                if (def == null && !string.IsNullOrWhiteSpace(item.GroupId))
                {
                    // N21: an emptied tag group keeps its card (icon/label from the
                    // group's original list) so it never disappears from the view.
                    def = GroupDisplayDef(item.GroupId, alternatives);
                }
                // N14: empty and deactivated groups stay visible and selectable so
                // the player can always adjust them instead of losing access.
                if (def == null && !isPrimary)
                {
                    continue;
                }
                result.Add(new ExpectedInventoryEntry
                {
                    Def = def,
                    GroupId = item.GroupId,
                    Label = def != null ? def.LabelCap.ToString() : item.GroupId,
                    Alternatives = alternatives,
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
                    DeactivatedByOtherGroup = item.Deactivated && alternatives.Count > 0,
                    Extra = item.Target > 0 && item.Carried + item.Equipped > item.Target
                });
            }
            // N17: keep the plan primary ghost (locked or set-resolved primary) and
            // always add the primary actually equipped in hand, based on
            // pawn.equipment.Primary instead of the plan, when it is missing from
            // the entries. An equipped non-forced tool therefore shows as phantom.
            AddPrimaryPhantom(result, plan.PrimaryEquipmentDefName);
            AddPrimaryPhantom(result, pawn?.equipment?.Primary?.def?.defName);
            return result;
        }

        private void AddPrimaryPhantom(List<ExpectedInventoryEntry> result, string? defName)
        {
            if (string.IsNullOrWhiteSpace(defName)
                || result.Any(value => string.Equals(value.Def?.defName, defName,
                    StringComparison.Ordinal)))
            {
                return;
            }
            ThingDef? def = DefDatabase<ThingDef>.GetNamedSilentFail(defName!);
            if (def == null)
            {
                return;
            }
            bool equipped = string.Equals(pawn?.equipment?.Primary?.def?.defName, defName,
                StringComparison.Ordinal);
            result.Add(new ExpectedInventoryEntry
            {
                Def = def,
                Label = def.LabelCap.ToString(),
                Sets = 0,
                Target = 0,
                Actual = equipped ? 1 : 0,
                Equipped = equipped ? 1 : 0,
                HasDemand = false,
                IsPrimary = true,
                EquipInHand = true
            });
        }

        private List<ExpectedInventoryEntry> AppendRequiredDraft(
            List<ExpectedInventoryEntry> entries, PawnWorkOrder? entry)
        {
            if (string.IsNullOrWhiteSpace(requiredDraftGroupId)
                || (entry != null
                    && FindPawnInventoryGroup(entry, requiredDraftGroupId!) != null))
            {
                return entries;
            }
            entries.Add(new ExpectedInventoryEntry
            {
                Def = null,
                GroupId = requiredDraftGroupId!,
                Label = T("OrderedWork.Equipment.Addable.RequiredGroupDraft", "New group"),
                IsDraft = true
            });
            return entries;
        }

        private List<ExpectedInventoryEntry> BuildExpectedInventoryForUi(
            EquipmentEffectivePlan? plan, PawnWorkOrder? entry)
        {
            return AppendRequiredDraft(BuildExpectedInventory(plan), entry);
        }

        private static string DefLabelOf(string defName)
        {
            ThingDef? def = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
            return def == null ? defName : def.LabelCap.ToString();
        }

        /// <summary>
        /// N21: representative def for a group card whose plan entry lost its
        /// top alternative (for example every def was removed by a pawn override).
        /// </summary>
        private ThingDef? GroupDisplayDef(string groupId,
            List<ExpectedAlternativeState> alternatives)
        {
            ExpectedAlternativeState? planned = alternatives
                .FirstOrDefault(value => !string.IsNullOrWhiteSpace(value.DefName));
            if (planned != null)
            {
                ThingDef? fromPlan = DefDatabase<ThingDef>.GetNamedSilentFail(planned.DefName);
                if (fromPlan != null)
                {
                    return fromPlan;
                }
            }
            PawnWorkOrder? entry = OrderedWorkGameComponent.GetOrCreate()?.GetEntry(pawn);
            PawnInventoryGroup? custom = entry == null
                ? null : FindPawnInventoryGroup(entry, groupId);
            string? defName = custom?.alternatives?
                .Where(value => value != null && !string.IsNullOrWhiteSpace(value.defName))
                .OrderBy(value => value.priority)
                .Select(value => value.defName)
                .FirstOrDefault();
            if (string.IsNullOrWhiteSpace(defName))
            {
                InventoryGroup? setGroup = FindSetInventoryGroup(groupId, out _);
                defName = setGroup?.Alternatives?
                    .Where(value => value != null && !string.IsNullOrWhiteSpace(value.DefName))
                    .OrderBy(value => value.Priority)
                    .Select(value => value.DefName)
                    .FirstOrDefault();
            }
            return string.IsNullOrWhiteSpace(defName)
                ? null : DefDatabase<ThingDef>.GetNamedSilentFail(defName);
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
                    DefName = alternative.DefName,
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
                    state.Expected = used;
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

        /// <summary>
        /// N16 border language (precedence high to low): deactivated = DisabledText;
        /// yellow = only the primary actually equipped in hand right now;
        /// red = any override of any kind below yellow; default gray = pure.
        /// </summary>
        private Color? ExpectedCardBorderState(ExpectedInventoryEntry item,
            List<string> overrideReasons)
        {
            if (item.IsDraft)
            {
                return null;
            }
            if (item.DeactivatedByOtherGroup)
            {
                return UiColors.DisabledText;
            }
            if (IsEquippedPrimary(item))
            {
                return UiColors.PrimaryState;
            }
            if (overrideReasons.Count > 0)
            {
                return UiColors.Forced;
            }
            return null;
        }

        /// <summary>
        /// N16: true only when this card's def is the primary equipped in hand
        /// right now (phantom or group entry), never from plan/hand-equippable flags.
        /// </summary>
        private bool IsEquippedPrimary(ExpectedInventoryEntry item)
        {
            string? equippedDef = pawn?.equipment?.Primary?.def?.defName;
            return !string.IsNullOrWhiteSpace(equippedDef) && item.Def != null
                && string.Equals(item.Def.defName, equippedDef, StringComparison.Ordinal);
        }

        /// <summary>
        /// N16: every override that applies to a Required card. Drives the red
        /// border and the tooltip line naming them.
        /// </summary>
        private List<string> RequiredOverrideReasons(ExpectedInventoryEntry item,
            PawnWorkOrder? entry)
        {
            List<string> reasons = new List<string>();
            if (item.IsDraft || item.Def == null)
            {
                return reasons;
            }
            string defName = item.Def.defName;
            if (item.Override != 0)
            {
                reasons.Add(T("OrderedWork.Equipment.RequiredPanel.OverrideCount",
                    "count override"));
            }
            if (!string.IsNullOrWhiteSpace(item.GroupId))
            {
                if (entry != null && FindPawnInventoryGroup(entry, item.GroupId) != null)
                {
                    reasons.Add(T("OrderedWork.Equipment.RequiredPanel.OverrideCustomGroup",
                        "custom pawn group"));
                }
                PawnEquipmentOverride? countOverride = entry == null
                    ? null : FindInventoryGroupOverride(entry, item.GroupId);
                if (countOverride != null && countOverride.count != 0)
                {
                    reasons.Add(T("OrderedWork.Equipment.RequiredPanel.OverrideSetGroup",
                        "set override"));
                }
                if (HasTagGroupListOverride(entry, item))
                {
                    // N20: a non-pure tag group (list differs from the tag/set list)
                    // is an override too, not only count overrides.
                    reasons.Add(T("OrderedWork.Equipment.RequiredPanel.OverrideList",
                        "list override"));
                }
            }
            if (PrimaryEquipmentPolicy.IsLocked(entry, defName))
            {
                reasons.Add(T("OrderedWork.Equipment.RequiredPanel.OverridePrimaryLock",
                    "primary lock"));
            }
            if (IsForcedApparelDef(defName))
            {
                reasons.Add(T("OrderedWork.Equipment.RequiredPanel.OverrideForcedApparel",
                    "forced apparel"));
            }
            return reasons;
        }

        private bool IsForcedApparelDef(string defName)
        {
            foreach (Apparel apparel in pawn?.outfits?.forcedHandler?.ForcedApparel
                ?? new List<Apparel>())
            {
                if (apparel?.def != null && string.Equals(apparel.def.defName, defName,
                    StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// N20: a tag/set group is non-pure when its resolved alternative list
        /// differs from the set's own list (count and list are both factors).
        /// </summary>
        private bool HasTagGroupListOverride(PawnWorkOrder? entry,
            ExpectedInventoryEntry item)
        {
            if (item == null || string.IsNullOrWhiteSpace(item.GroupId)
                || item.SourceSetIds == null || item.SourceSetIds.Count == 0)
            {
                return false;
            }
            if (entry != null && FindPawnInventoryGroup(entry, item.GroupId) != null)
            {
                return false;
            }
            InventoryGroup? setGroup = FindSetInventoryGroup(item.GroupId, out _);
            if (setGroup == null)
            {
                return false;
            }
            HashSet<string> baseline = new HashSet<string>(
                (setGroup.Alternatives ?? new List<InventoryAlternative>())
                    .Where(value => value != null && !string.IsNullOrWhiteSpace(value.DefName))
                    .Select(value => value.DefName),
                StringComparer.Ordinal);
            HashSet<string> effective = new HashSet<string>(
                item.Alternatives
                    .Where(value => !string.IsNullOrWhiteSpace(value.DefName))
                    .Select(value => value.DefName),
                StringComparer.Ordinal);
            return !baseline.SetEquals(effective);
        }

        private void DrawExpectedInventoryCard(Rect card, int index,
            ExpectedInventoryEntry item, PawnWorkOrder? entry)
        {
            windowDragPriority.BlockOver(card);
            Widgets.DrawBoxSolid(card, UiColors.Card);
            bool hovered = Mouse.IsOver(card);
            bool dragTarget = requiredCardDrag.IsTarget(index);
            string selectionKey = item.SelectionKey;
            bool selected = !string.IsNullOrWhiteSpace(selectionKey)
                && string.Equals(selectedRequiredGroupId, selectionKey, StringComparison.Ordinal);
            string name = item.Label;
            List<string> overrideReasons = RequiredOverrideReasons(item, entry);
            Color? cardState = ExpectedCardBorderState(item, overrideReasons);
            UiBorder.Draw(card, UiBorderStyle.Standard, selected || dragTarget, hovered,
                cardState);

            Rect icon = new Rect(card.x + 4f, card.y + 16f,
                Mathf.Max(0f, card.width - UiSpacing.Small), Mathf.Max(0f, card.height - 34f));
            if (item.Def?.uiIcon != null)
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
                if (item.IsDraft)
                {
                    TooltipHandler.TipRegion(card, T(
                        "OrderedWork.Equipment.RequiredPanel.DraftOpenTip",
                        "New group open: pick its items in Addable."));
                }
                else
                {
                    string alternativesLine = item.Alternatives.Count > 0
                        ? "\n" + T("OrderedWork.Equipment.Editor.Alternatives", "Alternatives") + ":"
                            + "\n  " + string.Join("\n  ", item.Alternatives
                                .Select(alternative => alternative.Label + AlternativeStateSuffix(alternative)))
                        : "";
                    TooltipHandler.TipRegion(card, name + alternativesLine
                    + (overrideReasons.Count > 0
                        ? "\n" + string.Format(T(
                            "OrderedWork.Equipment.RequiredPanel.OverrideReasons",
                            "Overrides: {0}"), string.Join(", ", overrideReasons))
                        : "")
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
                            "Primary ghost with a zero target. The equipped primary counts toward the target.")
                        : T("OrderedWork.Equipment.InventoryMode.FixedTip",
                            "Fixed: keeps the exact target while undrafted and trims surplus."))
                    + "\n" + T("OrderedWork.Equipment.InventoryOpenGroupTip",
                        "Click to select this group and show its alternatives in the Overrides list. Click the selected card again to deselect.")
                    + BiocodedForDef(item.Def));
                }
            }

            if (Event.current.type == EventType.MouseUp
                && !string.IsNullOrWhiteSpace(requiredCardClickGroupId)
                && string.Equals(requiredCardClickGroupId, selectionKey,
                    StringComparison.Ordinal))
            {
                // N19: the card that owns the pending click key is the only one
                // allowed to resolve the release; other cards must not clear it
                // (that bug made only the first drawn card selectable).
                string pending = requiredCardClickGroupId!;
                requiredCardClickGroupId = null;
                bool onCard = !string.IsNullOrWhiteSpace(selectionKey)
                    && card.Contains(Event.current.mousePosition);
                if (onCard && entry != null)
                {
                    if (item.IsDraft)
                    {
                        EnsureRequiredDraftSelected();
                    }
                    else
                    {
                        ToggleRequiredGroupSelection(entry, pending);
                    }
                }
            }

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
            bool overControls = Mouse.IsOver(minus) || Mouse.IsOver(plus);
            if (Event.current.type == EventType.MouseDown && Event.current.button == 0
                && Mouse.IsOver(card) && !overControls && entry != null
                && !string.IsNullOrWhiteSpace(selectionKey)
                && !requiredCardDrag.IsAny)
            {
                requiredCardClickGroupId = selectionKey;
                if (!item.IsDraft && !string.IsNullOrWhiteSpace(item.GroupId))
                {
                    requiredCardDrag.Begin(index, item.GroupId,
                        Event.current.mousePosition);
                }
            }
            else if (requiredCardDrag.IsAny && Mouse.IsOver(card)
                && index != requiredCardDrag.SourceIndex
                && !item.IsDraft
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
            bool canAdjust = entry != null;
            bool canMinus = canAdjust && (item.IsDraft
                || !string.IsNullOrWhiteSpace(item.GroupId)
                || item.Target > 0);
            string minusTip = item.IsDraft
                ? T("OrderedWork.Equipment.RemoveDraftGroup", "Remove new group")
                : T("OrderedWork.Equipment.InventoryDecrease",
                    "Decrease the pawn override. Shift x10, Ctrl x100, both x1000.");
            string plusTip = item.IsDraft
                ? T("OrderedWork.Equipment.RequiredPanel.DraftOpenTip",
                    "New group open: pick its items in Addable.")
                : T("OrderedWork.Equipment.InventoryIncrease",
                    "Increase the pawn override. Shift x10, Ctrl x100, both x1000.");
            if (UiButtonBar.Button(minus, "−", canMinus, minusTip)
                && canMinus)
            {
                if (item.IsDraft)
                {
                    RemoveRequiredDraftGroup();
                }
                else
                {
                    AdjustRequiredEntry(entry!, item, -step);
                }
            }
            if (UiButtonBar.Button(plus, "+", canAdjust, plusTip)
                && canAdjust)
            {
                if (item.IsDraft)
                {
                    EnsureRequiredDraftSelected();
                }
                else
                {
                    AdjustRequiredEntry(entry!, item, step);
                }
            }

            if (Event.current.type == EventType.MouseDown && Event.current.button == 1
                && Mouse.IsOver(card))
            {
                OpenRequiredCardMenu(entry, item);
                Event.current.Use();
            }
            // Register the card as a GUI control so the parent Window's whole-panel
            // drag cannot steal the pointer. The return value is intentionally unused.
            Widgets.ButtonInvisible(card);
        }

        /// <summary>
        /// N1: the Sets Overrides area hosts the old two Required views as one
        /// local/global list module with a search box and a Local/Global switch.
        /// </summary>
        private void DrawInventoryOverridesModule(Rect area, PawnWorkOrder? entry,
            EquipmentEffectivePlan? plan)
        {
            if (area.width < 40f || area.height < 18f)
            {
                return;
            }
            Rect body = UiInset.All(area, 3f);
            List<ExpectedInventoryEntry> entries = BuildExpectedInventoryForUi(plan, entry);
            float switchWidth = Mathf.Clamp(body.width * 0.30f, 54f, 96f);
            Rect switchRect = new Rect(body.xMax - switchWidth, body.y, switchWidth, 24f);
            Rect searchRect = new Rect(body.x, body.y,
                Mathf.Max(0f, body.width - switchWidth - 4f), 24f);
            equipmentOverrideSearch = UiSearchField.Draw(searchRect, equipmentOverrideSearch,
                T("OrderedWork.Equipment.Overrides.SearchTip",
                    "Search overrides or alternatives."));
            bool hasSelection = !string.IsNullOrWhiteSpace(selectedRequiredGroupId);
            if (!hasSelection)
            {
                // N12: without a selected Required group the Overrides module
                // follows the editor's automatic Global view.
                inventoryOverrideListMode = InventoryOverrideListMode.Global;
            }
            bool local = inventoryOverrideListMode == InventoryOverrideListMode.Local;
            if (UiButtonBar.ButtonEllipsis(switchRect,
                local
                    ? T("OrderedWork.Equipment.Overrides.Local", "Local")
                    : T("OrderedWork.Equipment.Overrides.Global", "Global"),
                local || hasSelection,
                T("OrderedWork.Equipment.Overrides.SwitchTip",
                    "Switch between the selected required group's local list and every override."),
                local ? UiColors.CompareBlue : (Color?)null))
            {
                inventoryOverrideListMode = local
                    ? InventoryOverrideListMode.Global
                    : InventoryOverrideListMode.Local;
                equipmentOverrideScroll = Vector2.zero;
                requiredLocalDrag.Cancel();
            }
            Rect list = new Rect(body.x, body.y + 28f, body.width,
                Mathf.Max(0f, body.height - 28f));
            if (list.width < 20f || list.height < 8f)
            {
                return;
            }
            if (inventoryOverrideListMode == InventoryOverrideListMode.Local)
            {
                DrawRequiredLocalList(list, entries, entry, plan);
            }
            else
            {
                DrawRequiredOverridesList(list, entries, entry);
            }
        }

        private void DrawRequiredLocalList(Rect area, List<ExpectedInventoryEntry> entries,
            PawnWorkOrder? entry, EquipmentEffectivePlan? plan)
        {
            ExpectedInventoryEntry? selected = string.IsNullOrWhiteSpace(selectedRequiredGroupId)
                ? null
                : entries.FirstOrDefault(value => string.Equals(value.SelectionKey,
                    selectedRequiredGroupId, StringComparison.Ordinal));
            if (selected == null)
            {
                Widgets.LabelEllipses(new Rect(area.x + 2f, area.y + 2f,
                    Mathf.Max(0f, area.width - 4f), 20f),
                    T("OrderedWork.Equipment.RequiredPanel.NoGroupSelected",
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
            const float headerHeight = 20f;
            const float subHeaderHeight = 16f;
            const float rowHeight = 30f;
            bool isDraft = selected.IsDraft;
            bool isGhost = string.IsNullOrWhiteSpace(selected.GroupId) && !isDraft;
            PawnInventoryGroup? customGroup = entry != null && !isDraft && !isGhost
                ? FindPawnInventoryGroup(entry, selected.GroupId)
                : null;
            InventoryGroup? setGroup = !isDraft && !isGhost
                ? FindSetInventoryGroup(selected.GroupId, out _)
                : null;
            // N23: only pawn-owned groups are reordered by drag; tag rows keep
            // the set's fixed order. A click never leaves a row selected.
            bool canDrag = customGroup != null;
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
                        float width = Mathf.Max(40f, view.width - 4f);
                        UiRows rows = new UiRows(new Rect(view.x, view.y, width, view.height),
                            20f, gap);
                        Widgets.LabelEllipses(rows.Next(headerHeight),
                            T("OrderedWork.Equipment.RequiredPanel.DraftGroup",
                                "New group — pick items in Addable"));
                        Text.Font = GameFont.Tiny;
                        Widgets.LabelEllipses(rows.Next(22f),
                            T("OrderedWork.Equipment.RequiredPanel.DraftOpenTip",
                                "New group open: pick its items in Addable."));
                        Text.Font = GameFont.Small;
                    }, true, 0f, false, false);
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
            float contentHeight = headerHeight + subHeaderHeight + gap * 2f
                + alternatives.Count * (rowHeight + gap) + gap;
            UiScrollPane.Draw(area, ref equipmentOverrideScroll,
                Mathf.Max(area.height, contentHeight), overridesScrollOwner,
                delegate(Rect view)
                {
                    float width = Mathf.Max(40f, view.width - 4f);
                    float y = view.y;
                    Rect header = new Rect(view.x, y, width, headerHeight);
                    const float controlsWidth = 88f;
                    Widgets.LabelEllipses(new Rect(header.x, header.y,
                        Mathf.Max(0f, header.width - controlsWidth - 4f), headerHeight),
                        selected.Label);
                    int step = UiQuantityStep.Current();
                    Rect minus = new Rect(header.xMax - controlsWidth, header.y, 20f, 18f);
                    Rect value = new Rect(minus.xMax + 4f, header.y, 36f, 18f);
                    Rect plus = new Rect(value.xMax + 4f, header.y, 20f, 18f);
                    bool canChange = entry != null;
                    bool canMinus = canChange && (!isGhost || selected.Target > 0);
                    if (UiButtonBar.Button(minus, "−", canMinus,
                        T("OrderedWork.Equipment.InventoryDecrease",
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
                        T("OrderedWork.Equipment.InventoryIncrease",
                            "Increase the pawn override. Shift x10, Ctrl x100, both x1000."))
                        && canChange)
                    {
                        AdjustRequiredEntry(entry!, selected, step);
                        return;
                    }
                    y += headerHeight + gap;
                    Rect subHeader = new Rect(view.x, y, width, subHeaderHeight);
                    Text.Font = GameFont.Tiny;
                    Widgets.LabelEllipses(subHeader, origin + " · "
                        + T("OrderedWork.Equipment.RequiredPanel.Expected", "Expected") + ": "
                        + selected.Target + " · "
                        + T("OrderedWork.Equipment.InventoryActual", "Actual") + ": "
                        + selected.Actual
                        + (selected.EquipInHand
                            ? " · " + T("OrderedWork.Equipment.Editor.GroupHandLabel", "Hand group")
                            : "")
                        + (selected.Deactivated
                            ? " · " + T("OrderedWork.Equipment.GroupState.Disabled", "disabled")
                            : selected.Extra
                                ? " · " + T("OrderedWork.Equipment.GroupState.Extra", "extra")
                                : ""));
                    Text.Font = GameFont.Small;
                    y += subHeaderHeight + gap;
                    if (alternatives.Count == 0)
                    {
                        Widgets.LabelEllipses(new Rect(view.x, y, width, 20f),
                            term.Length > 0
                                ? T("OrderedWork.Equipment.NoAddableDefs", "No items match.")
                                : T("OrderedWork.Equipment.RequiredPanel.NoAlternatives",
                                    "No alternatives yet."));
                        return;
                    }
                    for (int i = 0; i < alternatives.Count; i++)
                    {
                        ExpectedAlternativeState alternative = alternatives[i];
                        Rect row = new Rect(view.x, y, width, rowHeight);
                        windowDragPriority.BlockOver(row);
                        bool hovered = Mouse.IsOver(row)
                            || row.Contains(Event.current.mousePosition);
                        bool target = canDrag && requiredLocalDrag.IsTarget(i);
                        if (Event.current.type == EventType.MouseDown
                            && Event.current.button == 1 && hovered
                            && !requiredLocalDrag.IsAny)
                        {
                            OpenRequiredLocalRowMenu(entry, selected, alternative,
                                customGroup, setGroup);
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
                                    Event.current.mousePosition.y < row.center.y),
                                Event.current.mousePosition);
                            if (Event.current.type == EventType.MouseDrag)
                            {
                                Event.current.Use();
                            }
                        }
                        if (target)
                        {
                            UiDragGhost.DrawInsertion(row, UiDragAxis.Horizontal,
                                requiredLocalDrag.TargetBefore);
                        }
                        DrawRequiredLocalRow(row, alternative, cleanRequired, canDrag,
                            hovered, target);
                        y += rowHeight + gap;
                    }
                }, true, 0f, false, requiredLocalDrag.IsAny);
            if (requiredLocalDrag.Active && requiredLocalDrag.SourceKey != null)
            {
                string sourceDef = requiredLocalDrag.SourceKey;
                UiDragGhost.DrawFloating(ApparelIconResolver.IconOf(sourceDef),
                    DefLabel(sourceDef), Event.current.mousePosition);
            }
        }

        /// <summary>
        /// N21: a tag group's rows never disappear. The list shows the group's own
        /// (tag/set or pawn-owned) alternative list in priority order plus the
        /// pawn's added extras; removed tag defs stay visible and are marked red.
        /// </summary>
        private List<ExpectedAlternativeState> LocalAlternativesFor(
            ExpectedInventoryEntry selected, PawnWorkOrder? entry,
            PawnInventoryGroup? customGroup, InventoryGroup? setGroup)
        {
            Dictionary<string, ExpectedAlternativeState> planStates =
                new Dictionary<string, ExpectedAlternativeState>(StringComparer.Ordinal);
            foreach (ExpectedAlternativeState state in selected.Alternatives)
            {
                if (!string.IsNullOrWhiteSpace(state.DefName)
                    && !planStates.ContainsKey(state.DefName))
                {
                    planStates[state.DefName] = state;
                }
            }
            List<string> baseDefs = new List<string>();
            if (customGroup != null)
            {
                baseDefs = (customGroup.alternatives ?? new List<PawnInventoryAlternative>())
                    .Where(value => value != null && !string.IsNullOrWhiteSpace(value.defName))
                    .OrderBy(value => value.priority)
                    .Select(value => value.defName)
                    .ToList();
            }
            else if (setGroup != null)
            {
                baseDefs = (setGroup.Alternatives ?? new List<InventoryAlternative>())
                    .Where(value => value != null && !string.IsNullOrWhiteSpace(value.DefName))
                    .OrderBy(value => value.Priority)
                    .Select(value => value.DefName)
                    .ToList();
            }
            else if (selected.Def != null)
            {
                // Phantom/ghost primary: show its single def so it can be selected
                // and adjusted; + / - create the real pawn-owned hand group.
                baseDefs.Add(selected.Def.defName);
            }
            HashSet<string> removedDefs = GroupRemovedDefs(entry, selected.GroupId);
            List<string> addedDefs = GroupAddedDefs(entry, selected.GroupId);
            List<ExpectedAlternativeState> result = new List<ExpectedAlternativeState>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string defName in baseDefs)
            {
                if (!seen.Add(defName))
                {
                    continue;
                }
                result.Add(BuildLocalAlternative(defName, planStates, false,
                    removedDefs.Contains(defName)));
            }
            foreach (string defName in addedDefs)
            {
                if (!seen.Add(defName))
                {
                    continue;
                }
                result.Add(BuildLocalAlternative(defName, planStates, true, false));
            }
            foreach (ExpectedAlternativeState state in selected.Alternatives)
            {
                if (string.IsNullOrWhiteSpace(state.DefName) || !seen.Add(state.DefName))
                {
                    continue;
                }
                result.Add(BuildLocalAlternative(state.DefName, planStates, false, false));
            }
            return result;
        }

        private ExpectedAlternativeState BuildLocalAlternative(string defName,
            Dictionary<string, ExpectedAlternativeState> planStates,
            bool added, bool removed)
        {
            ExpectedAlternativeState result = new ExpectedAlternativeState
            {
                DefName = defName,
                Label = DefLabelOf(defName),
                Added = added,
                Removed = removed
            };
            if (planStates.TryGetValue(defName, out ExpectedAlternativeState? state))
            {
                result.Disabled = state.Disabled;
                result.Extra = state.Extra;
                result.Available = state.Available;
                result.Expected = state.Expected;
                result.Priority = state.Priority;
            }
            else
            {
                // Removed defs are excluded from the plan, so their current count
                // is read straight from the pawn's stock.
                result.Available = CurrentDefCount(defName);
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

        /// <summary>
        /// N21 row states: red = removed from the list; blue = added extra beyond
        /// the original list; near-black = deactivated by another higher-priority
        /// group; yellow = active/fulfilling (excess lights yellow only when Clean
        /// protects the def).
        /// </summary>
        private static Color? RequiredLocalRowState(ExpectedAlternativeState alternative,
            HashSet<string>? cleanRequired)
        {
            if (alternative.Removed)
            {
                return UiColors.Forced;
            }
            if (alternative.Added)
            {
                return UiColors.CompareBlue;
            }
            if (alternative.Disabled)
            {
                return UiColors.ExtraDark;
            }
            if (alternative.Expected > 0
                || (alternative.Available > 0 && cleanRequired != null
                    && cleanRequired.Contains(alternative.DefName)))
            {
                return UiColors.PrimaryState;
            }
            return null;
        }

        private string LocalAlternativeStateLabel(ExpectedAlternativeState alternative,
            HashSet<string>? cleanRequired)
        {
            if (alternative.Removed)
            {
                return T("OrderedWork.Equipment.RequiredPanel.StateRemoved",
                    "removed from list");
            }
            if (alternative.Added)
            {
                return T("OrderedWork.Equipment.RequiredPanel.StateAdded", "added extra");
            }
            if (alternative.Disabled)
            {
                return T("OrderedWork.Equipment.GroupState.Disabled", "disabled");
            }
            if (alternative.Expected > 0
                || (alternative.Available > 0 && cleanRequired != null
                    && cleanRequired.Contains(alternative.DefName)))
            {
                return T("OrderedWork.Equipment.RequiredPanel.StateActive", "active");
            }
            return "";
        }

        private string LocalGroupOrigin(ExpectedInventoryEntry selected,
            PawnInventoryGroup? customGroup, InventoryGroup? setGroup)
        {
            if (customGroup != null)
            {
                return T("OrderedWork.Equipment.RequiredPanel.OriginPawn", "pawn group");
            }
            if (setGroup != null)
            {
                string names = SetNamesLabel(selected.SourceSetIds);
                return string.Format(
                    T("OrderedWork.Equipment.RequiredPanel.OriginSet", "set: {0}"),
                    string.IsNullOrEmpty(names) ? "—" : names);
            }
            return T("OrderedWork.Equipment.RequiredPanel.OriginEquipped",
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
            Rect icon = new Rect(row.x + 4f, row.y + 3f, 24f, 24f);
            if (def?.uiIcon != null)
            {
                GUI.DrawTexture(icon, def.uiIcon, ScaleMode.ScaleToFit, true);
            }
            float nameX = icon.xMax + 6f;
            const float countWidth = 34f;
            Widgets.LabelEllipses(new Rect(nameX,
                row.y + Mathf.Max(0f, (row.height - 20f) * 0.5f),
                Mathf.Max(0f, row.xMax - nameX - countWidth - 4f), 20f), alternative.Label);
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleRight;
            Widgets.LabelEllipses(new Rect(row.xMax - countWidth - 2f,
                row.y + Mathf.Max(0f, (row.height - 16f) * 0.5f), countWidth, 16f),
                "x" + alternative.Available);
            Text.Anchor = TextAnchor.UpperLeft;
            Text.Font = GameFont.Small;
            string stateLabel = LocalAlternativeStateLabel(alternative, cleanRequired);
            string tooltip = alternative.Label
                + (stateLabel.Length > 0 ? "\n" + stateLabel : "")
                + "\n" + T("OrderedWork.Equipment.InventoryActual", "Actual") + ": "
                + alternative.Available
                + "\n" + T("OrderedWork.Equipment.InventoryTarget", "Target") + ": "
                + alternative.Expected
                + "\n" + T("OrderedWork.Equipment.RequiredPanel.RowActions",
                    "Right-click for info and remove actions.");
            if (canDrag)
            {
                tooltip += "\n" + T("OrderedWork.Equipment.RequiredPanel.DragPriorityTip",
                    "Drag to reorder priority.");
            }
            TooltipHandler.TipRegion(row, tooltip);
        }
        private void DrawRequiredOverridesList(Rect area, List<ExpectedInventoryEntry> entries,
            PawnWorkOrder? entry)
        {
            List<RequiredOverrideRow> allRows = BuildRequiredOverrideRows(entries, entry);
            string term = (equipmentOverrideSearch ?? "").Trim();
            List<RequiredOverrideRow> rows = term.Length == 0
                ? allRows
                : allRows.Where(row => row.Kind != RequiredOverrideRowKind.Section
                    && (row.Label.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0
                        || row.Value.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0
                        || row.Tooltip.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0))
                    .ToList();
            if (rows.Count == 0)
            {
                Widgets.LabelEllipses(new Rect(area.x + 2f, area.y + 2f,
                    Mathf.Max(0f, area.width - 4f), 20f),
                    T("OrderedWork.Equipment.NoAddableDefs", "No items match."));
                return;
            }
            const float rowHeight = 24f;
            const float gap = 2f;
            float contentHeight = 0f;
            foreach (RequiredOverrideRow row in rows)
            {
                contentHeight += (row.Kind == RequiredOverrideRowKind.Section ? 18f : rowHeight) + gap;
            }
            UiScrollPane.Draw(area, ref equipmentOverrideScroll,
                Mathf.Max(area.height, contentHeight), overridesScrollOwner,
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
                if (item.IsDraft || !item.EquipInHand || item.Deactivated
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
                            "Set hand group. Edit its alternatives in the set editor."),
                    TextColor = UiColors.Forced,
                    GroupId = item.GroupId,
                    Unlockable = custom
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
                            "Pawn custom group. Adjust its count or remove it with ×."),
                        GroupId = group.id,
                        Adjustable = true,
                        Unlockable = true
                    });
                }
            }
            if (entry?.equipmentOverrides != null)
            {
                HashSet<string> seenGroups = new HashSet<string>(StringComparer.Ordinal);
                foreach (PawnEquipmentOverride value in entry.equipmentOverrides.ToList())
                {
                    if (value == null || string.IsNullOrWhiteSpace(value.groupId)
                        || !IsInventoryGroupOverrideKind(value.kind)
                        || !seenGroups.Add(value.groupId)
                        || entry.inventoryGroups.Any(group => group != null
                            && string.Equals(group.id, value.groupId, StringComparison.Ordinal)))
                    {
                        continue;
                    }
                    string groupId = value.groupId;
                    int count = entry.equipmentOverrides
                        .Where(item => item != null
                            && string.Equals(item.kind,
                                EquipmentOverridesMapper.InventoryGroupKind,
                                StringComparison.Ordinal)
                            && string.Equals(item.groupId, groupId, StringComparison.Ordinal))
                        .Select(item => item.count)
                        .FirstOrDefault();
                    bool hasList = GroupAddedDefs(entry, groupId).Count > 0
                        || GroupRemovedDefs(entry, groupId).Count > 0;
                    string valueLabel = count != 0
                        ? (count > 0 ? "+" : "") + count
                        : "";
                    if (hasList)
                    {
                        string listLabel = T("OrderedWork.Equipment.RequiredPanel.OverrideList",
                            "list override");
                        valueLabel = valueLabel.Length > 0
                            ? valueLabel + " · " + listLabel
                            : listLabel;
                    }
                    ExpectedInventoryEntry? planEntry = entries.FirstOrDefault(item =>
                        string.Equals(item.GroupId, groupId, StringComparison.Ordinal));
                    rows.Add(new RequiredOverrideRow
                    {
                        Kind = RequiredOverrideRowKind.GroupOverride,
                        Label = string.Format(
                            T("OrderedWork.Equipment.RequiredPanel.GroupOverride",
                                "Group override: {0}"),
                            planEntry != null ? planEntry.Label : groupId),
                        Value = valueLabel,
                        Tooltip = T("OrderedWork.Equipment.RequiredPanel.GroupOverrideTip",
                            "Adjust this group override or remove it with × or right-click."),
                        GroupId = groupId,
                        Adjustable = true,
                        Unlockable = true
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
                if (item.IsDraft || string.IsNullOrWhiteSpace(item.GroupId))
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
            bool adjustable = hasGroup && data.Adjustable;
            bool hovered = Mouse.IsOver(row) || row.Contains(Event.current.mousePosition);
            Widgets.DrawBoxSolid(row, UiColors.Card);
            UiBorder.Draw(row, UiBorderStyle.Standard, false, hovered);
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
            Rect rowClick = new Rect(row.x, row.y,
                Mathf.Max(0f, buttonsX - row.x - 2f), row.height);
            if (data.Unlockable && !adjustable
                && Widgets.ButtonInvisible(rowClick))
            {
                // N12: forced rows are removable with a plain click, not only the tiny ×.
                UnlockRequiredRow(entry, data);
                Event.current.Use();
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

        private static bool IsInventoryGroupOverrideKind(string? kind)
        {
            return string.Equals(kind, EquipmentOverridesMapper.InventoryGroupKind,
                    StringComparison.Ordinal)
                || EquipmentAssignmentRules.IsInventoryGroupListKind(kind);
        }

        private static bool HasInventoryGroupOverride(PawnWorkOrder? entry, string groupId)
        {
            return entry?.equipmentOverrides != null && entry.equipmentOverrides.Any(value =>
                value != null
                && IsInventoryGroupOverrideKind(value.kind)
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
