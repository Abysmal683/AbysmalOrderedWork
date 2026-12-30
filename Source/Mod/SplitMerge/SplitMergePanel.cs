using System;
using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.Config;
using AbysmalOrderedWork.UI;
using AbysmalOrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork
{
    /// <summary>Pure resolution of one Split/Merge drag release.</summary>
    public readonly struct SplitMergeDropResolution
    {
        public readonly bool AddToDraft;
        public readonly bool RemoveFromDraft;
        public readonly bool ReorderMergeDraft;

        public SplitMergeDropResolution(bool addToDraft, bool removeFromDraft, bool reorderMergeDraft)
        {
            AddToDraft = addToDraft;
            RemoveFromDraft = removeFromDraft;
            ReorderMergeDraft = reorderMergeDraft;
        }
    }

    /// <summary>
    /// Pure Split/Merge drop decision: preserves origin→destination add/copy,
    /// destination→origin remove, and merge-destination reorder semantics.
    /// </summary>
    public static class SplitMergeDragRules
    {
        public static SplitMergeDropResolution Resolve(bool fromOrigin, bool mergeMode,
            bool dropInOrigin, bool dropInDest, bool hasMergeDropIndex)
        {
            bool remove = !fromOrigin && dropInOrigin;
            bool add = fromOrigin && dropInDest;
            bool reorder = mergeMode && hasMergeDropIndex
                && ((fromOrigin && dropInDest) || (!fromOrigin && !dropInOrigin && dropInDest));
            return new SplitMergeDropResolution(add, remove, reorder);
        }
    }

    internal static class SplitMergeDragKeys
    {
        internal const string OriginPrefix = "origin|";
        internal const string DestPrefix = "dest|";
        internal const string DestSlotPrefix = "destslot|";
        internal const string DestTopKey = "destslot|top";
        internal const string DestEndKey = "destslot|end";

        internal static string OriginKey(string name)
        {
            return OriginPrefix + name;
        }

        internal static string DestKey(string name)
        {
            return DestPrefix + name;
        }

        internal static string SourceKey(bool fromOrigin, string name)
        {
            return fromOrigin ? OriginKey(name) : DestKey(name);
        }

        internal static string GiverName(string? key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return "";
            }
            int separator = key!.IndexOf('|');
            return separator >= 0 && separator + 1 <= key.Length
                ? key.Substring(separator + 1) : key;
        }

        internal static bool IsOriginTarget(string? key)
        {
            return !string.IsNullOrEmpty(key)
                && key!.StartsWith(OriginPrefix, StringComparison.Ordinal);
        }

        internal static bool IsDestTarget(string? key)
        {
            return !string.IsNullOrEmpty(key)
                && (key!.StartsWith(DestPrefix, StringComparison.Ordinal)
                    || key.StartsWith(DestSlotPrefix, StringComparison.Ordinal));
        }
    }

    /// <summary>
    /// Split/Merge/Order UI state, drawing and actions. The panel owns the drafts,
    /// scroll, drag, metadata and persistence state; the host supplies profile
    /// commits and the shared order-editor component.
    /// </summary>
    internal sealed partial class SplitMergePanel
    {
        internal const int EditorSplit = 0;
        internal const int EditorMerge = 1;
        internal const int EditorOrder = 2;
        private const float SplitMergeRowHeight = 24f;
        private const float SplitMergeColumnHeight = 240f;
        private const int MaxVisibleListRows = 10;
        private readonly object splitOriginColumnOwner = new object();
        private readonly object splitDestColumnOwner = new object();
        private readonly object mergeOriginColumnOwner = new object();
        private readonly object mergeDestColumnOwner = new object();
        private AbysmalOrderedWorkMod host = null!;
        private string activeProfile = "default";
        private string defaultsProfile = "";
        private int defaultsRevision = -1;
        private int giversCacheRevision = -1;
        private readonly Dictionary<string, List<WorkGiverDef>> giversByWorkType =
            new Dictionary<string, List<WorkGiverDef>>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> giverWorkTypeByGiver =
            new Dictionary<string, string>(StringComparer.Ordinal);

        internal int EditorMode = EditorSplit;
        internal string SplitOrigin = "";
        internal string SplitName = "";
        internal string SplitDescription = "";
        internal string SplitActionWord = "";
        internal readonly List<string> SplitDraft = new List<string>();
        internal float SplitOriginScroll;
        internal float SplitDraftScroll;
        internal string MergeOrigin = "";
        internal string MergeTarget = "";
        internal readonly List<string> MergeDraft = new List<string>();
        internal float MergeOriginScroll;
        internal float MergeTargetScroll;
        internal readonly UiDragState DragState = new UiDragState("split-merge", slotIndex: true);
        internal bool DragFromOrigin;
        private bool dragMergeMode;
        internal Rect OriginArea;
        internal Rect DestArea;
        internal int MergeDropIndex = -1;

        private object ColumnScrollOwner(bool originSide, bool mergeMode)
        {
            if (originSide)
            {
                return mergeMode ? mergeOriginColumnOwner : splitOriginColumnOwner;
            }
            return mergeMode ? mergeDestColumnOwner : splitDestColumnOwner;
        }

        internal int DragSide => !DragState.IsAny ? 0 : (DragFromOrigin ? 1 : 2);
        internal bool DragMergeMode => DragState.IsAny && dragMergeMode;
        internal bool DragMoved => DragState.IsAny && DragState.Moved;
        internal string DragGiver => DragState.IsAny ? SplitMergeDragKeys.GiverName(DragState.SourceKey) : "";
        internal bool SplitDirty;
        internal bool MergeDirty;
        internal string MetaDefName = "";
        internal string MetaLabel = "";
        internal string MetaDescription = "";
        internal string MetaActionWord = "";
        internal string SelectedGiverType = "";
        private string splitPendingDelete = "";
        private string mergePendingRevert = "";
        private string orderPendingRevert = "";
        private float splitListScroll;
        private float mergeListScroll;
        private float orderListScroll;

        internal void Draw(Listing_Standard list, AbysmalOrderedWorkMod owner, string profile)
        {
            host = owner;
            activeProfile = profile;
            if (DragState.CancelIfReleased())
            {
                ResetDrag();
            }
            list.Label(AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.SplitMerge.Info", "Split / Merge / Order editor. Drafts are temporary; saved entries apply on restart."));
            UiRestartNotice.Draw(list, UiRestartNotice.SplitMerge);
            list.Gap(UiSpacing.RowHeight);

            Rect modeRect = list.GetRect(UiSpacing.RowHeight);
            UiTabBar.Draw(modeRect, new[]
            {
                AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.SplitMerge.SplitTab", "Split"),
                AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.SplitMerge.MergeTab", "Merge"),
                AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.SplitMerge.OrderTab", "Order")
            }, EditorMode, delegate(int index)
            {
                if (EditorMode == index)
                {
                    return;
                }
                EditorMode = index;
                host.ResetEditorUiState();
                host.ResetGiverOrderDraft();
            });
            list.Label(AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.SplitMerge.Tip", "Tip: the wheel scrolls the column under the pointer; Shift+wheel scrolls horizontally with vertical fallback; outside the columns it scrolls the settings."));
            list.Gap(UiSpacing.Pad);

            switch (EditorMode)
            {
                case EditorMerge:
                    DrawMergeEditor(list);
                    break;
                case EditorOrder:
                    DrawOrderEditor(list);
                    DrawOrderCandidates(list);
                    break;
                default:
                    DrawSplitEditor(list);
                    break;
            }
        }

        internal void ResetDrafts()
        {
            SplitOrigin = "";
            SplitName = "";
            SplitDescription = "";
            SplitActionWord = "";
            SplitDraft.Clear();
            SplitOriginScroll = 0f;
            SplitDraftScroll = 0f;
            MergeOrigin = "";
            MergeTarget = "";
            MergeDraft.Clear();
            MergeOriginScroll = 0f;
            MergeTargetScroll = 0f;
            SplitDirty = false;
            MergeDirty = false;
            ResetDrag();
        }

        internal void ResetDrag()
        {
            DragState.Cancel();
            DragFromOrigin = false;
            dragMergeMode = false;
            MergeDropIndex = -1;
        }

        internal void BeginDrag(bool fromOrigin, bool mergeMode, int index, string giver,
            Vector2 mouse)
        {
            if (DragState.IsAny)
            {
                return;
            }
            DragState.Begin(index, SplitMergeDragKeys.SourceKey(fromOrigin, giver), mouse);
            DragFromOrigin = fromOrigin;
            dragMergeMode = mergeMode;
            MergeDropIndex = -1;
        }

        internal void ResetMetadata()
        {
            MetaDefName = "";
            MetaLabel = "";
            MetaDescription = "";
            MetaActionWord = "";
        }

        internal void HandleSplitMergeDrag()
        {
            UiDragState drag = DragState;
            if (!drag.IsAny)
            {
                return;
            }
            Event current = Event.current;
            if (current == null)
            {
                return;
            }
            if (drag.CancelIfReleased())
            {
                ResetDrag();
                return;
            }
            if (current.type == EventType.MouseDrag)
            {
                drag.UpdateMoved(current.mousePosition, UiSpacing.Pad);
                if (drag.Moved)
                {
                    current.Use();
                }
            }
            else if (current.type == EventType.MouseUp)
            {
                bool fromOrigin = DragFromOrigin;
                bool mergeMode = DragMergeMode;
                bool hadTarget = drag.Active;
                drag.TryComplete(out UiDragResult result);
                string giver = SplitMergeDragKeys.GiverName(result.SourceKey);
                int insertIndex = hadTarget && SplitMergeDragKeys.IsDestTarget(result.TargetKey)
                    ? UiDragGap.InsertIndex(result.TargetIndex, result.Before)
                    : -1;
                bool dropInOrigin = OriginArea.Contains(current.mousePosition);
                bool dropInDest = DestArea.Contains(current.mousePosition);
                SplitMergeDropResolution drop = SplitMergeDragRules.Resolve(fromOrigin, mergeMode,
                    dropInOrigin, dropInDest, insertIndex >= 0);
                if (drop.RemoveFromDraft)
                {
                    RemoveDraftGiver(giver, mergeMode);
                }
                else if (drop.AddToDraft)
                {
                    AddDraftGiver(giver, mergeMode);
                    if (drop.ReorderMergeDraft)
                    {
                        ReorderMergeDraft(giver, insertIndex);
                    }
                }
                else if (drop.ReorderMergeDraft)
                {
                    ReorderMergeDraft(giver, insertIndex);
                }
                ResetDrag();
                current.Use();
                return;
            }

            if (drag.IsAny && drag.Moved)
            {
                string previewLabel = DragPreviewLabel();
                if (!string.IsNullOrEmpty(previewLabel))
                {
                    UiDragGhost.DrawFloating(null, previewLabel, current.mousePosition,
                        new Vector2(0f, 24f - UiSpacing.Micro),
                        delegate(Rect card) { DrawSplitMergeRowPreview(card, previewLabel); });
                }
            }
        }

        private void ReorderMergeDraft(string giverName, int insertionIndex)
        {
            int current = MergeDraft.IndexOf(giverName);
            if (current < 0)
            {
                return;
            }
            int insert = UiDragGap.VisibleGapIndex(insertionIndex, current);
            MergeDraft.RemoveAt(current);
            MergeDraft.Insert(Mathf.Clamp(insert, 0, MergeDraft.Count), giverName);
        }

        private void AddDraftGiver(string giverName, bool mergeMode)
        {
            string origin = mergeMode ? MergeOrigin : SplitOrigin;
            if (!GiverBelongsTo(giverName, origin))
            {
                return;
            }
            List<string> draft = mergeMode ? MergeDraft : SplitDraft;
            if (!draft.Contains(giverName))
            {
                draft.Add(giverName);
                if (mergeMode) MergeDirty = true; else SplitDirty = true;
            }
        }

        private void RemoveDraftGiver(string giverName, bool mergeMode)
        {
            List<string> draft = mergeMode ? MergeDraft : SplitDraft;
            if (draft.Remove(giverName))
            {
                if (mergeMode) MergeDirty = true; else SplitDirty = true;
            }
        }

        internal void EnsureSplitMergeDefaults(string profile)
        {
            activeProfile = profile;
            EnsureSplitMergeDefaults();
        }

        private void EnsureSplitMergeDefaults()
        {
            if (defaultsProfile == activeProfile
                && defaultsRevision == WorkConfigStore.Revision)
            {
                return;
            }
            defaultsProfile = activeProfile;
            defaultsRevision = WorkConfigStore.Revision;
            WorkConfigProfile? editing = LoadEditingProfile();
            string fallback = editing != null
                ? WorkConfigStore.GetOrderedVisibleWorkTypes(editing).FirstOrDefault()?.defName ?? ""
                : "";
            WorkTypeDef selectedGiverDef = DefDatabase<WorkTypeDef>.GetNamedSilentFail(SelectedGiverType);
            if (selectedGiverDef == null || !selectedGiverDef.visible)
            {
                SelectedGiverType = "";
            }
            if (DefDatabase<WorkTypeDef>.GetNamedSilentFail(SplitOrigin) == null)
            {
                SplitOrigin = fallback;
                SplitDraft.Clear();
            }
            if (DefDatabase<WorkTypeDef>.GetNamedSilentFail(MergeOrigin) == null)
            {
                MergeOrigin = fallback;
                MergeDraft.Clear();
            }
            if (!string.IsNullOrEmpty(MergeTarget)
                && (MergeTarget == MergeOrigin || DefDatabase<WorkTypeDef>.GetNamedSilentFail(MergeTarget) == null))
            {
                MergeTarget = "";
            }
            if (DefDatabase<WorkTypeDef>.GetNamedSilentFail(SelectedGiverType) == null)
            {
                SelectedGiverType = fallback;
            }
            SplitDraft.RemoveAll(g => !GiverBelongsTo(g, SplitOrigin));
            MergeDraft.RemoveAll(g => !GiverBelongsTo(g, MergeOrigin));
        }

        private WorkConfigProfile? LoadEditingProfile()
        {
            return WorkConfigStore.LoadEditingProfile(activeProfile);
        }

        internal void SafeSplitMergeAction(Action action)
        {
            try
            {
                action?.Invoke();
            }
            catch (Exception exception)
            {
                Log.Error("[Abysmal Ordered Work] Split/Merge action failed: " + exception);
                Messages.Message(AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.SplitMerge.ApplyFailed",
                    "Split/Merge could not be applied. Save your game, restart RimWorld and try again."),
                    MessageTypeDefOf.RejectInput, false);
            }
        }

        private static void DrawInlineWarning(Listing_Standard list, string warning)
        {
            Color previous = GUI.color;
            GUI.color = new Color(1f, 0.74f, 0.40f, 1f);
            list.Label(string.Format(AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.SplitMerge.WarningPrefix", "Warning: {0}"), warning));
            GUI.color = previous;
        }

        private void DrawSplitMergeActions(Listing_Standard list, string actionLabel, string? warning, Action onSave, Action onCancel, bool canCancel, string? actionTooltip = null)
        {
            Rect actionsRect = list.GetRect(30f);
            float buttonWidth = Mathf.Min(150f, (actionsRect.width - UiSpacing.MediumLarge) / UiSpacing.Pad);
            Rect actionRect = new Rect(actionsRect.x, actionsRect.y, buttonWidth, UiSpacing.RowHeight);
            Rect cancelRect = new Rect(actionRect.xMax + UiSpacing.RowPadding, actionsRect.y, buttonWidth, UiSpacing.RowHeight);

            if (UiButtonBar.Button(actionRect, actionLabel, string.IsNullOrEmpty(warning), actionTooltip))
            {
                SafeSplitMergeAction(onSave);
            }
            if (UiButtonBar.Button(cancelRect, AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.SplitMerge.CancelDraft", "Cancel draft"), canCancel, AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.SplitMerge.CancelDraftTip", "Clear the unsaved draft only.")))
            {
                onCancel();
            }
            if (!string.IsNullOrEmpty(warning))
            {
                DrawInlineWarning(list, warning);
            }
        }

        private void DrawOrderEditor(Listing_Standard list)
        {
            EnsureSplitMergeDefaults();
            list.Label(AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.Order.Info", "Giver order: choose a WorkType, then drag the destination list. Top = first."));
            Rect selectorRect = list.GetRect(UiSpacing.RowHeight);
            DrawWorkTypeSelector(selectorRect, AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.Order.WorkType", "Work type: "), SelectedGiverType, AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.Order.SelectWorkType", "Select Work type"), delegate(string defName)
            {
                SelectedGiverType = defName;
                host.OrderEditor.Reset();
            });

            host.OrderEditor.Draw(list, host, activeProfile,
                delegate { return SelectedGiverType; },
                delegate(string value) { SelectedGiverType = value; },
                delegate(string value) { host.SetProfileStatus(value); });
            DrawInlineWarning(list, string.IsNullOrEmpty(SelectedGiverType)
                ? AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.Order.NoSelectionWarning", "Select a WorkType with out-of-order Givers.")
                : AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.Order.ReorderWarning", "Apply reorders only the Givers already present."));
            list.Gap(UiSpacing.Medium);
        }

        private void DrawWorkTypeSelector(Rect rect, string prefix, string? selectedDefName, string title, Action<string> onSelect, string? excludeDefName = null)
        {
            WorkTypeDef? selected = DefDatabase<WorkTypeDef>.GetNamedSilentFail(selectedDefName);
            string label = selected != null ? WorkTypePaletteView.DisplayName(selected) : AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.SplitMerge.SelectMarker", "(select)");
            if (!Widgets.ButtonText(rect, prefix + label + AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.DropdownArrow", "  ▼")))
            {
                return;
            }

            List<WorkTypeDef> options = DefDatabase<WorkTypeDef>.AllDefsListForReading
                .Where(w => w != null && w.visible && (string.IsNullOrEmpty(excludeDefName) || w.defName != excludeDefName))
                .OrderByDescending(w => w.naturalPriority)
                .ToList();

            Find.WindowStack.Add(new WorkTypeDropdownWindow(
                title,
                options,
                selected,
                delegate(WorkTypeDef wt)
                {
                    if (wt != null && onSelect != null)
                    {
                        onSelect(wt.defName);
                    }
                }));
        }

        private string BuildSplitDefName(string label)
        {
            string baseName = Sanitize(label ?? "");
            if (string.IsNullOrEmpty(baseName))
            {
                baseName = "Split";
            }

            WorkConfigProfile? currentProfile = LoadEditingProfile();
            int suffix = (currentProfile != null ? currentProfile.WorkTypes.Count : 0) + 1;
            string defName = "AbysmalOrderedWork_" + baseName + "_" + suffix;
            while ((currentProfile != null && currentProfile.WorkTypes.ContainsKey(defName))
                || DefDatabase<WorkTypeDef>.GetNamedSilentFail(defName) != null)
            {
                suffix++;
                defName = "AbysmalOrderedWork_" + baseName + "_" + suffix;
            }
            return defName;
        }

        private static string Sanitize(string text)
        {
            char[] chars = text.Trim().Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray();
            return new string(chars);
        }

        private void EnsureGiverCache()
        {
            if (giversCacheRevision == WorkConfigStore.Revision)
            {
                return;
            }
            giversCacheRevision = WorkConfigStore.Revision;
            giversByWorkType.Clear();
            giverWorkTypeByGiver.Clear();
            foreach (WorkGiverDef giver in DefDatabase<WorkGiverDef>.AllDefsListForReading)
            {
                if (giver == null || giver.workType == null
                    || string.IsNullOrEmpty(giver.defName))
                {
                    continue;
                }
                if (!giverWorkTypeByGiver.ContainsKey(giver.defName))
                {
                    giverWorkTypeByGiver[giver.defName] = giver.workType.defName;
                }
            }
        }

        private bool GiverBelongsTo(string giverName, string workTypeDefName)
        {
            if (string.IsNullOrEmpty(giverName) || string.IsNullOrEmpty(workTypeDefName))
            {
                return false;
            }
            EnsureGiverCache();
            return giverWorkTypeByGiver.TryGetValue(giverName, out string? owner)
                && owner == workTypeDefName;
        }

        private List<WorkGiverDef> GiversForWorkType(string workTypeDefName)
        {
            if (string.IsNullOrEmpty(workTypeDefName))
            {
                return new List<WorkGiverDef>();
            }
            EnsureGiverCache();
            if (giversByWorkType.TryGetValue(workTypeDefName, out List<WorkGiverDef>? cached))
            {
                return cached;
            }
            List<WorkGiverDef> result = DefDatabase<WorkGiverDef>.AllDefsListForReading
                .Where(g => g != null && g.workType != null && g.workType.defName == workTypeDefName)
                .OrderByDescending(g => g.priorityInType)
                .ToList();
            giversByWorkType[workTypeDefName] = result;
            return result;
        }
    }
}
