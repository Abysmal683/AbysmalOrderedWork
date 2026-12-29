using System;
using System.Collections.Generic;
using System.Linq;

namespace AbysmalOrderedWork.Core
{
    /// <summary>
    /// N28 local Required row state. Precedence high to low:
    /// Deactivated (red) &gt; Active (yellow) &gt; AddedExtra (blue) &gt; Default (gray).
    /// </summary>
    public enum InventoryLocalRowState
    {
        Default = 0,
        AddedExtra = 1,
        Active = 2,
        Deactivated = 3
    }

    /// <summary>N16/N20 override reason set for a Required inventory card.</summary>
    [Flags]
    public enum InventoryOverrideReason
    {
        None = 0,
        CountOverride = 1,
        CustomPawnGroup = 2,
        SetOverride = 4,
        ListOverride = 8,
        PrimaryLock = 16,
        ForcedApparel = 32
    }

    /// <summary>
    /// N16 Required card border precedence high to low:
    /// Deactivated &gt; EquippedPrimary &gt; Override &gt; Default.
    /// </summary>
    public enum RequiredCardBorderState
    {
        Default = 0,
        Override = 1,
        EquippedPrimary = 2,
        Deactivated = 3
    }

    /// <summary>
    /// N18 Personal (Actual) card border precedence high to low:
    /// EquippedLocked / EquippedUnlocked &gt; LockedNotEquipped &gt; Carried &gt; Extra &gt; Default.
    /// </summary>
    public enum PersonalCardBorderState
    {
        Default = 0,
        Extra = 1,
        Carried = 2,
        LockedNotEquipped = 3,
        EquippedUnlocked = 4,
        EquippedLocked = 5
    }

    /// <summary>Pure per-def plan state consumed when building a local Required list.</summary>
    public sealed class InventoryLocalPlanState
    {
        public string DefName { get; set; } = "";
        public bool Disabled { get; set; }
        public bool Extra { get; set; }
        public int Available { get; set; }
        public int Expected { get; set; }
        public int Priority { get; set; }
    }

    /// <summary>One rendered local Required row, detached from UI labels and colors.</summary>
    public sealed class InventoryLocalRow
    {
        public string DefName { get; set; } = "";
        public bool Added { get; set; }
        public bool Removed { get; set; }
        public bool Disabled { get; set; }
        public bool Extra { get; set; }
        public int Available { get; set; }
        public int Expected { get; set; }
        public int Priority { get; set; }
    }

    /// <summary>
    /// Pure flags/inputs for classifying every override reason that applies to a
    /// Required inventory card. The UI resolves the localized labels.
    /// </summary>
    public sealed class InventoryOverrideReasonInput
    {
        public bool IsDraft { get; set; }
        public bool HasDef { get; set; } = true;
        public int ItemOverride { get; set; }
        public string? GroupId { get; set; }
        public bool HasCustomPawnGroup { get; set; }
        public int GroupCountOverride { get; set; }
        public int SourceSetCount { get; set; }
        public bool HasSetGroup { get; set; }
        public IEnumerable<InventoryAlternative>? SetGroupAlternatives { get; set; }
        public IEnumerable<string>? GroupAddedDefs { get; set; }
        public IEnumerable<string>? GroupRemovedDefs { get; set; }
        public IEnumerable<string>? GroupOrderDefs { get; set; }
        public bool PrimaryLocked { get; set; }
        public bool ForcedApparel { get; set; }
    }

    /// <summary>
    /// Pure inventory view rules shared by the pawn Required/Personal views,
    /// the Addable dots and the deterministic Core tests.
    /// </summary>
    public static class EquipmentInventoryViewRules
    {
        /// <summary>
        /// N25/N28: effective alternative order for a tag/set group with per-pawn
        /// added, removed and order overrides. Removed defs disappear from the
        /// local list; added extras append in override order unless reordered.
        /// </summary>
        public static List<InventoryLocalRow> BuildSetLocalRows(
            IEnumerable<InventoryAlternative>? baseAlternatives,
            IEnumerable<string>? addedDefs,
            IEnumerable<string>? removedDefs,
            IEnumerable<string>? orderDefs,
            IEnumerable<InventoryLocalPlanState>? planStates,
            IReadOnlyDictionary<string, int>? currentCounts)
        {
            Dictionary<string, InventoryLocalPlanState> states = BuildPlanStateMap(planStates);
            List<string> added = (addedDefs ?? Enumerable.Empty<string>()).ToList();
            HashSet<string> baseNames = new HashSet<string>(
                (baseAlternatives ?? Enumerable.Empty<InventoryAlternative>())
                    .Where(value => value != null
                        && !string.IsNullOrWhiteSpace(value.DefName))
                    .Select(value => value.DefName),
                StringComparer.Ordinal);
            List<InventoryLocalRow> result = new List<InventoryLocalRow>();
            foreach (InventoryAlternative alternative in InventoryGroupOverrideRules
                .EffectiveAlternatives(baseAlternatives, added, removedDefs, orderDefs))
            {
                bool isAdded = added.Contains(alternative.DefName)
                    && !baseNames.Contains(alternative.DefName);
                result.Add(BuildLocalRow(alternative.DefName, states, isAdded, false,
                    currentCounts));
            }
            return result;
        }

        /// <summary>
        /// N25/N28: local list for a pawn-owned group or the primary ghost. Its own
        /// base defs keep their priority order and any remaining plan alternative
        /// is appended without added/removed marks.
        /// </summary>
        public static List<InventoryLocalRow> BuildOwnedLocalRows(
            IEnumerable<string>? baseDefs,
            IEnumerable<InventoryLocalPlanState>? planStates,
            IReadOnlyDictionary<string, int>? currentCounts)
        {
            List<InventoryLocalPlanState> stateList = (planStates
                    ?? Enumerable.Empty<InventoryLocalPlanState>())
                .Where(state => state != null && !string.IsNullOrWhiteSpace(state.DefName))
                .ToList();
            Dictionary<string, InventoryLocalPlanState> states = BuildPlanStateMap(stateList);
            List<InventoryLocalRow> result = new List<InventoryLocalRow>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string defName in baseDefs ?? Enumerable.Empty<string>())
            {
                if (!string.IsNullOrWhiteSpace(defName) && seen.Add(defName))
                {
                    result.Add(BuildLocalRow(defName, states, false, false,
                        currentCounts));
                }
            }
            foreach (InventoryLocalPlanState state in stateList)
            {
                if (seen.Add(state.DefName))
                {
                    result.Add(BuildLocalRow(state.DefName, states, false, false,
                        currentCounts));
                }
            }
            return result;
        }

        /// <summary>
        /// N25/N28: pure per-def plan states for the local row builders. Ordered
        /// alternatives consume the group target in priority order; deactivated
        /// alternatives keep their availability but consume no demand. Identical
        /// input shapes for the editor preview plan and the pawn plan.
        /// </summary>
        public static List<InventoryLocalPlanState> BuildPlanStates(
            InventoryPlanEntry? entry)
        {
            List<InventoryLocalPlanState> result = new List<InventoryLocalPlanState>();
            if (entry == null)
            {
                return result;
            }
            int remaining = Math.Max(0, entry.Target);
            foreach (InventoryAlternativeState alternative in entry.OrderedAlternatives)
            {
                if (alternative == null)
                {
                    continue;
                }
                InventoryLocalPlanState state = new InventoryLocalPlanState
                {
                    DefName = alternative.DefName,
                    Disabled = !alternative.Active,
                    Available = alternative.Available,
                    Priority = alternative.Priority
                };
                if (alternative.Active)
                {
                    int available = alternative.Available;
                    int used = Math.Min(remaining, available);
                    state.Expected = used;
                    state.Extra = available > used;
                    remaining -= used;
                }
                result.Add(state);
            }
            return result;
        }

        /// <summary>
        /// Shared drag-drop reorder math: the clamped destination index for a
        /// source dragged before or after a target inside a list of count items.
        /// Returns -1 when the inputs cannot describe a move.
        /// </summary>
        public static int MoveTargetIndex(int sourceIndex, int targetIndex,
            bool before, int count)
        {
            if (count <= 0 || sourceIndex < 0 || sourceIndex >= count
                || targetIndex < 0 || targetIndex >= count)
            {
                return -1;
            }
            int index = targetIndex + (before ? 0 : 1);
            if (sourceIndex < index)
            {
                index--;
            }
            return Math.Clamp(index, 0, count - 1);
        }

        /// <summary>
        /// Applies one reorder move in place: removes the source item and inserts
        /// it at the clamped target index. Returns false when nothing moved.
        /// </summary>
        public static bool MoveItem<T>(IList<T>? items, int sourceIndex,
            int targetIndex)
        {
            if (items == null || sourceIndex < 0 || sourceIndex >= items.Count)
            {
                return false;
            }
            int target = Math.Clamp(targetIndex, 0, items.Count - 1);
            if (target == sourceIndex)
            {
                return false;
            }
            T item = items[sourceIndex];
            items.RemoveAt(sourceIndex);
            items.Insert(target, item);
            return true;
        }

        /// <summary>
        /// Shared quantity step: adds delta and clamps the result at minCount.
        /// Set groups use 0; a pawn override uses the negative set count so the
        /// override can reduce the group down to zero.
        /// </summary>
        public static int StepCount(int currentCount, int delta, int minCount)
        {
            return Math.Max(minCount, currentCount + delta);
        }

        /// <summary>
        /// N28 row states, precedence deactivated &gt; active &gt; added extra &gt; default.
        /// Excess availability lights active only when Clean protects the def.
        /// </summary>
        public static InventoryLocalRowState ClassifyLocalRow(
            bool removed,
            bool deactivated,
            int expected,
            int available,
            bool added,
            bool cleanProtected)
        {
            if (removed || deactivated)
            {
                return InventoryLocalRowState.Deactivated;
            }
            if (expected > 0 || (available > 0 && cleanProtected))
            {
                return InventoryLocalRowState.Active;
            }
            if (added)
            {
                return InventoryLocalRowState.AddedExtra;
            }
            return InventoryLocalRowState.Default;
        }

        /// <summary>
        /// N20: a tag/set group is non-pure when its effective alternative list
        /// differs from the set's own list (added, removed or reordered).
        /// </summary>
        public static bool HasTagGroupListOverride(
            string? groupId,
            int sourceSetCount,
            bool hasCustomPawnGroup,
            bool hasSetGroup,
            IEnumerable<InventoryAlternative>? setGroupAlternatives,
            IEnumerable<string>? addedDefs,
            IEnumerable<string>? removedDefs,
            IEnumerable<string>? orderDefs)
        {
            if (string.IsNullOrWhiteSpace(groupId) || sourceSetCount <= 0
                || hasCustomPawnGroup || !hasSetGroup)
            {
                return false;
            }
            return InventoryGroupOverrideRules.ListDiffers(
                setGroupAlternatives, addedDefs, removedDefs, orderDefs);
        }

        /// <summary>
        /// N16/N20: every override that applies to a Required card. Returns the
        /// reason set; the UI decides how each reason is labeled.
        /// </summary>
        public static InventoryOverrideReason ClassifyOverrideReasons(
            InventoryOverrideReasonInput? input)
        {
            if (input == null || input.IsDraft || !input.HasDef)
            {
                return InventoryOverrideReason.None;
            }
            InventoryOverrideReason reasons = InventoryOverrideReason.None;
            if (input.ItemOverride != 0)
            {
                reasons |= InventoryOverrideReason.CountOverride;
            }
            if (!string.IsNullOrWhiteSpace(input.GroupId))
            {
                if (input.HasCustomPawnGroup)
                {
                    reasons |= InventoryOverrideReason.CustomPawnGroup;
                }
                if (input.GroupCountOverride != 0)
                {
                    reasons |= InventoryOverrideReason.SetOverride;
                }
                if (HasTagGroupListOverride(input.GroupId, input.SourceSetCount,
                    input.HasCustomPawnGroup, input.HasSetGroup,
                    input.SetGroupAlternatives, input.GroupAddedDefs,
                    input.GroupRemovedDefs, input.GroupOrderDefs))
                {
                    reasons |= InventoryOverrideReason.ListOverride;
                }
            }
            if (input.PrimaryLocked)
            {
                reasons |= InventoryOverrideReason.PrimaryLock;
            }
            if (input.ForcedApparel)
            {
                reasons |= InventoryOverrideReason.ForcedApparel;
            }
            return reasons;
        }

        /// <summary>Stable UI order for the reason labels.</summary>
        public static IReadOnlyList<InventoryOverrideReason> OrderedOverrideReasons(
            InventoryOverrideReason reasons)
        {
            List<InventoryOverrideReason> result = new List<InventoryOverrideReason>();
            if ((reasons & InventoryOverrideReason.CountOverride) != 0)
            {
                result.Add(InventoryOverrideReason.CountOverride);
            }
            if ((reasons & InventoryOverrideReason.CustomPawnGroup) != 0)
            {
                result.Add(InventoryOverrideReason.CustomPawnGroup);
            }
            if ((reasons & InventoryOverrideReason.SetOverride) != 0)
            {
                result.Add(InventoryOverrideReason.SetOverride);
            }
            if ((reasons & InventoryOverrideReason.ListOverride) != 0)
            {
                result.Add(InventoryOverrideReason.ListOverride);
            }
            if ((reasons & InventoryOverrideReason.PrimaryLock) != 0)
            {
                result.Add(InventoryOverrideReason.PrimaryLock);
            }
            if ((reasons & InventoryOverrideReason.ForcedApparel) != 0)
            {
                result.Add(InventoryOverrideReason.ForcedApparel);
            }
            return result;
        }

        /// <summary>
        /// N16 Required border precedence: draft/default, then deactivated,
        /// equipped primary, any override reason, default.
        /// </summary>
        public static RequiredCardBorderState ClassifyRequiredCard(
            bool isDraft,
            bool deactivatedByOtherGroup,
            bool equippedPrimary,
            InventoryOverrideReason reasons)
        {
            return ClassifyRequiredCard(isDraft, deactivatedByOtherGroup, equippedPrimary,
                reasons != InventoryOverrideReason.None);
        }

        public static RequiredCardBorderState ClassifyRequiredCard(
            bool isDraft,
            bool deactivatedByOtherGroup,
            bool equippedPrimary,
            bool hasOverride)
        {
            if (isDraft)
            {
                return RequiredCardBorderState.Default;
            }
            if (deactivatedByOtherGroup)
            {
                return RequiredCardBorderState.Deactivated;
            }
            if (equippedPrimary)
            {
                return RequiredCardBorderState.EquippedPrimary;
            }
            if (hasOverride)
            {
                return RequiredCardBorderState.Override;
            }
            return RequiredCardBorderState.Default;
        }

        /// <summary>
        /// N18 Personal (Actual) border precedence: equipped locked/unlocked,
        /// locked not equipped, carried, extra, default.
        /// </summary>
        public static PersonalCardBorderState ClassifyPersonalCard(
            bool isEquippedPrimary,
            bool isLockedDef,
            bool carried,
            bool primaryIsLockedDef,
            bool hasCleanRequirement,
            bool cleanProtected)
        {
            if (isEquippedPrimary)
            {
                return isLockedDef
                    ? PersonalCardBorderState.EquippedLocked
                    : PersonalCardBorderState.EquippedUnlocked;
            }
            if (!carried && isLockedDef && !primaryIsLockedDef)
            {
                return PersonalCardBorderState.LockedNotEquipped;
            }
            if (carried)
            {
                return PersonalCardBorderState.Carried;
            }
            if (hasCleanRequirement && !cleanProtected)
            {
                return PersonalCardBorderState.Extra;
            }
            return PersonalCardBorderState.Default;
        }

        private static Dictionary<string, InventoryLocalPlanState> BuildPlanStateMap(
            IEnumerable<InventoryLocalPlanState>? planStates)
        {
            Dictionary<string, InventoryLocalPlanState> states =
                new Dictionary<string, InventoryLocalPlanState>(StringComparer.Ordinal);
            foreach (InventoryLocalPlanState state in planStates
                ?? Enumerable.Empty<InventoryLocalPlanState>())
            {
                if (state == null || string.IsNullOrWhiteSpace(state.DefName)
                    || states.ContainsKey(state.DefName))
                {
                    continue;
                }
                states[state.DefName] = state;
            }
            return states;
        }

        private static InventoryLocalRow BuildLocalRow(string defName,
            Dictionary<string, InventoryLocalPlanState> states,
            bool added,
            bool removed,
            IReadOnlyDictionary<string, int>? currentCounts)
        {
            InventoryLocalRow result = new InventoryLocalRow
            {
                DefName = defName,
                Added = added,
                Removed = removed
            };
            if (states.TryGetValue(defName, out InventoryLocalPlanState? state))
            {
                result.Disabled = state.Disabled;
                result.Extra = state.Extra;
                result.Available = state.Available;
                result.Expected = state.Expected;
                result.Priority = state.Priority;
            }
            else if (currentCounts != null
                && currentCounts.TryGetValue(defName, out int available))
            {
                result.Available = available;
            }
            return result;
        }
    }
}
