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
        private List<ExpectedInventoryEntry> BuildExpectedInventory(EquipmentEffectivePlan? plan)
        {
            List<ExpectedInventoryEntry> result = new List<ExpectedInventoryEntry>();
            if (plan == null)
            {
                return result;
            }

            PawnWorkOrder? order = AbysmalOrderedWorkGameComponent.GetOrCreate()?.GetEntry(pawn);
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
                if (def == null && !isPrimary && alternatives.Count == 0)
                {
                    continue;
                }
                string textDefName = !string.IsNullOrWhiteSpace(item.DefName)
                    ? item.DefName
                    : alternatives
                        .Where(alternative => alternative != null
                            && !string.IsNullOrWhiteSpace(alternative.DefName))
                        .Select(alternative => alternative.DefName)
                        .FirstOrDefault()
                        ?? StoredGroupDefName(item.GroupId)
                        ?? "";
                result.Add(new ExpectedInventoryEntry
                {
                    Def = def,
                    DefName = textDefName,
                    GroupId = item.GroupId,
                    Label = ExpectedGroupLabel(item, def, order),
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

        /// <summary>
        /// N30: Required group cards and local headers use the owning set name,
        /// a localized custom-group label for pawn-owned groups, or the def label
        /// for phantom/ghost primary entries (never just the first alternative).
        /// </summary>
        private string ExpectedGroupLabel(InventoryPlanEntry item, ThingDef? def,
            PawnWorkOrder? entry)
        {
            if (string.IsNullOrWhiteSpace(item.GroupId))
            {
                return def != null ? def.LabelCap.ToString() : item.GroupId;
            }
            if (entry != null && FindPawnInventoryGroup(entry, item.GroupId) != null)
            {
                return T("AbysmalOrderedWork.Equipment.RequiredPanel.CustomGroupLabel",
                    "Custom group");
            }
            InventoryGroup? setGroup = FindSetInventoryGroup(item.GroupId, out EquipmentSet? set);
            if (setGroup != null && set != null && !string.IsNullOrWhiteSpace(set.Name))
            {
                return set.Name;
            }
            string names = SetNamesLabel(item.SourceSetIds);
            if (!string.IsNullOrWhiteSpace(names))
            {
                return names;
            }
            return def != null ? def.LabelCap.ToString() : item.GroupId;
        }

        private void AddPrimaryPhantom(List<ExpectedInventoryEntry> result, string? defName)
        {
            if (string.IsNullOrWhiteSpace(defName)
                || result.Any(value => string.Equals(value.DefName, defName,
                        StringComparison.Ordinal)
                    || string.Equals(value.Def?.defName, defName,
                        StringComparison.Ordinal)))
            {
                return;
            }
            ThingDef? def = DefDatabase<ThingDef>.GetNamedSilentFail(defName!);
            bool equipped = string.Equals(pawn?.equipment?.Primary?.def?.defName, defName,
                StringComparison.Ordinal);
            result.Add(new ExpectedInventoryEntry
            {
                Def = def,
                DefName = defName!,
                Label = DefLabelOf(defName!),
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
                Label = T("AbysmalOrderedWork.Equipment.Addable.RequiredGroupDraft", "New group"),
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
            string? defName = StoredGroupDefName(groupId);
            return string.IsNullOrWhiteSpace(defName)
                ? null : DefDatabase<ThingDef>.GetNamedSilentFail(defName);
        }

        private string? StoredGroupDefName(string groupId)
        {
            if (string.IsNullOrWhiteSpace(groupId))
            {
                return null;
            }
            PawnWorkOrder? entry = AbysmalOrderedWorkGameComponent.GetOrCreate()?.GetEntry(pawn);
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
            return string.IsNullOrWhiteSpace(defName) ? null : defName.Trim();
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
                return T("AbysmalOrderedWork.Equipment.GroupState.Disabled", "disabled");
            }
            if (alternative.Extra)
            {
                return T("AbysmalOrderedWork.Equipment.GroupState.Extra", "extra");
            }
            return T("AbysmalOrderedWork.Equipment.GroupState.Default", "default");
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
                ? T("AbysmalOrderedWork.Equipment.RequiredPanel.DraftOpenTip",
                    "New group open: pick its items in Addable.")
                : T("AbysmalOrderedWork.Equipment.InventoryAddRequiredTip",
                    "Create a new required group and pick its items in Addable."));
            if (Widgets.ButtonInvisible(card) && entry != null)
            {
                BeginRequiredDraftGroup(entry);
            }
        }

        private void DrawExpectedCardPreview(Rect card, ExpectedInventoryEntry? item,
            PawnWorkOrder? entry, ThingDef? fallbackDef, string fallbackLabel)
        {
            Widgets.DrawBoxSolid(card, UiColors.Card);
            Texture2D? iconTexture = item?.Def?.uiIcon ?? fallbackDef?.uiIcon;
            string label = item != null && !string.IsNullOrWhiteSpace(item.Label)
                ? item.Label : fallbackLabel;
            if (item == null)
            {
                UiBorder.Draw(card, UiBorderStyle.Standard);
                if (iconTexture != null)
                {
                    GUI.DrawTexture(new Rect(card.x + UiSpacing.Pad, card.y + UiSpacing.Pad,
                        Mathf.Max(0f, card.width - UiSpacing.Pad * 2f), Mathf.Max(0f, card.height - UiSpacing.Pad * 2f)),
                        iconTexture, ScaleMode.ScaleToFit, true);
                }
            }
            else
            {
                List<string> overrideReasons = RequiredOverrideReasons(item, entry);
                Color? cardState = ExpectedCardBorderState(item, overrideReasons);
                bool selected = !string.IsNullOrWhiteSpace(item.SelectionKey)
                    && string.Equals(selectedRequiredGroupId, item.SelectionKey,
                        StringComparison.Ordinal);
                UiBorder.Draw(card, UiBorderStyle.Standard, selected, false, cardState);
                Rect icon = new Rect(card.x + UiSpacing.Pad, card.y + UiSpacing.Large,
                    Mathf.Max(0f, card.width - UiSpacing.Small),
                    Mathf.Max(0f, card.height - 34f));
                if (iconTexture != null)
                {
                    Color iconColor = GUI.color;
                    if (item.Deactivated)
                    {
                        GUI.color = UiColors.DisabledText;
                    }
                    GUI.DrawTexture(icon, iconTexture, ScaleMode.ScaleToFit, true);
                    GUI.color = iconColor;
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
                    Widgets.Label(new Rect(card.xMax - 32f, card.y + 1f, 30f,
                        UiSpacing.LargeGap), CompactCount(item.Target));
                }
                GUI.color = countColor;
                Text.Anchor = TextAnchor.UpperLeft;
            }
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.LowerCenter;
            Color labelColor = GUI.color;
            GUI.color = UiColors.DisabledText;
            Widgets.LabelEllipses(new Rect(card.x + 3f, card.yMax - 15f,
                Mathf.Max(0f, card.width - UiSpacing.RowPadding), 13f), label);
            GUI.color = labelColor;
            Text.Anchor = TextAnchor.UpperLeft;
            Text.Font = GameFont.Small;
        }

        private void DrawExpectedInventoryCard(Rect card, int index,
            ExpectedInventoryEntry item, PawnWorkOrder? entry)
        {
            windowDragPriority.BlockOver(card);
            Widgets.DrawBoxSolid(card, UiColors.Card);
            bool hovered = Mouse.IsOver(card);
            bool dragTarget = requiredCardDrag.IsTarget(index);
            // Body mode marks the destination with the opened gap only, so the
            // hovered card keeps its clean border.
            bool targetHighlight = dragTarget && !UiDragGhost.DestinationBodyEnabled;
            string selectionKey = item.SelectionKey;
            bool selected = !string.IsNullOrWhiteSpace(selectionKey)
                && string.Equals(selectedRequiredGroupId, selectionKey, StringComparison.Ordinal);
            string name = item.Label;
            List<string> overrideReasons = RequiredOverrideReasons(item, entry);
            Color? cardState = ExpectedCardBorderState(item, overrideReasons);
            UiBorder.Draw(card, UiBorderStyle.Standard, selected || targetHighlight, hovered,
                cardState);

            Rect icon = new Rect(card.x + UiSpacing.Pad, card.y + UiSpacing.Large,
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
                        "AbysmalOrderedWork.Equipment.RequiredPanel.DraftOpenTip",
                        "New group open: pick its items in Addable."));
                }
                else
                {
                    string alternativesLine = item.Alternatives.Count > 0
                        ? "\n" + T("AbysmalOrderedWork.Equipment.Editor.Alternatives", "Alternatives") + ":"
                            + "\n  " + string.Join("\n  ", item.Alternatives
                                .Select(alternative => alternative.Label + AlternativeStateSuffix(alternative)))
                        : "";
                    TooltipHandler.TipRegion(card, name + alternativesLine
                    + (overrideReasons.Count > 0
                        ? "\n" + string.Format(T(
                            "AbysmalOrderedWork.Equipment.RequiredPanel.OverrideReasons",
                            "Overrides: {0}"), string.Join(", ", overrideReasons))
                        : "")
                    + (item.EquipInHand
                        ? "\n" + T("AbysmalOrderedWork.Equipment.Editor.GroupHandLabel", "Hand group")
                        : "")
                    + (item.Deactivated
                        ? "\n" + T("AbysmalOrderedWork.Equipment.GroupState.Disabled", "disabled")
                        : item.Extra
                            ? "\n" + T("AbysmalOrderedWork.Equipment.GroupState.Extra", "extra")
                            : "")
                    + "\n" + T("AbysmalOrderedWork.Equipment.InventorySets", "Sets") + ": " + item.Sets
                    + "\n" + T("AbysmalOrderedWork.Equipment.InventoryOverride", "Override") + ": "
                        + (item.Override >= 0 ? "+" : "") + item.Override
                    + "\n" + T("AbysmalOrderedWork.Equipment.InventoryTarget", "Target") + ": " + item.Target
                    + "\n" + T("AbysmalOrderedWork.Equipment.InventoryActual", "Actual") + ": " + item.Actual
                    + "\n" + T("AbysmalOrderedWork.Equipment.InventoryEquipped", "Equipped") + ": "
                        + item.Equipped
                    + "\n" + T("AbysmalOrderedWork.Equipment.Quantity", "Quantity") + ": "
                        + T("AbysmalOrderedWork.Equipment.QuantityStepTip",
                            "Shift x10 · Ctrl x100 · Ctrl+Shift x1000.")
                    + "\n" + (item.IsPrimary
                        ? T("AbysmalOrderedWork.Equipment.InventoryPrimaryMarker",
                            "Primary ghost with a zero target. The equipped primary counts toward the target.")
                        : T("AbysmalOrderedWork.Equipment.InventoryMode.FixedTip",
                            "Fixed: keeps the exact target while undrafted and trims surplus."))
                    + "\n" + T("AbysmalOrderedWork.Equipment.InventoryOpenGroupTip",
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

            Rect minus = new Rect(card.x + UiSpacing.Pad, card.yMax - 19f, 19f, 16f);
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
                        UiDragGhost.IsBefore(card, UiDragAxis.Vertical,
                            Event.current.mousePosition)),
                    Event.current.mousePosition);
                if (Event.current.type == EventType.MouseDrag)
                {
                    Event.current.Use();
                }
            }
            if (targetHighlight)
            {
                UiDragGhost.DrawDestination(card, UiDragAxis.Vertical,
                    requiredCardDrag.TargetBefore, false);
            }

            int step = UiQuantityStep.Current();
            bool canAdjust = entry != null;
            bool canMinus = canAdjust && (item.IsDraft
                || !string.IsNullOrWhiteSpace(item.GroupId)
                || item.Target > 0);
            string minusTip = item.IsDraft
                ? T("AbysmalOrderedWork.Equipment.RemoveDraftGroup", "Remove new group")
                : T("AbysmalOrderedWork.Equipment.InventoryDecrease",
                    "Decrease the pawn override. Shift x10, Ctrl x100, both x1000.");
            string plusTip = item.IsDraft
                ? T("AbysmalOrderedWork.Equipment.RequiredPanel.DraftOpenTip",
                    "New group open: pick its items in Addable.")
                : T("AbysmalOrderedWork.Equipment.InventoryIncrease",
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
            AbysmalOrderedWorkMod.DebugLog("[AbysmalOrderedWork][RowDrag:required-card] apply moved=True"
                + " source=" + from + ":" + sourceIndex
                + " target=" + to + ":" + targetIndex
                + " before=" + result.Before, AbysmalOrderedWorkLogCategory.WorkControl);
        }

        private static string CompactCount(int value)
        {
            return value >= 10000 ? "9999+" : value.ToString();
        }
    }
}
