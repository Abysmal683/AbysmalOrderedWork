using System;
using System.Collections.Generic;
using System.Linq;
using OrderedWork.Config;
using OrderedWork.UI;
using OrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;

namespace OrderedWork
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
    /// Split/Merge UI state. Drawing and host callbacks remain in OrderedWorkMod for now;
    /// this component owns the draft, scroll, drag and metadata state.
    /// </summary>
    internal sealed partial class SplitMergePanel
    {
        internal const int EditorSplit = 0;
        internal const int EditorMerge = 1;
        internal const int EditorOrder = 2;
        private const float SplitMergeRowHeight = 24f;
        private const float SplitMergeColumnHeight = 240f;
        private const float SplitMergeScrollbarWidth = UiSpacing.RowPadding;
        private const int MaxVisibleListRows = 10;
        private OrderedWorkMod host = null!;

        internal int EditorMode;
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
        internal int ScrollDragColumn;
        internal int MergeDropIndex = -1;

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
        private string splitPendingDelete = "";
        private string mergePendingRevert = "";
        private string orderPendingRevert = "";
        private float splitListScroll;
        private float mergeListScroll;
        private float orderListScroll;

        internal void Draw(Listing_Standard list, OrderedWorkMod owner)
        {
            host = owner;
            if (DragState.CancelIfReleased())
            {
                ResetDrag();
            }
            if (UiDragRelease.ShouldCancel(ScrollDragColumn != 0, Input.GetMouseButton(0),
                Event.current != null && Event.current.type == EventType.Repaint))
            {
                ScrollDragColumn = 0;
            }
            list.Label(OrderedWorkMod.ConfigText("OrderedWork.Config.SplitMerge.Info", "Split / Merge / Order editor. Drafts are temporary; saved entries apply on restart."));
            list.Gap(28f);

            Rect modeRect = list.GetRect(28f);
            UiTabBar.Draw(modeRect, new[]
            {
                OrderedWorkMod.ConfigText("OrderedWork.Config.SplitMerge.SplitTab", "Split"),
                OrderedWorkMod.ConfigText("OrderedWork.Config.SplitMerge.MergeTab", "Merge"),
                OrderedWorkMod.ConfigText("OrderedWork.Config.SplitMerge.OrderTab", "Order")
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
            list.Label(OrderedWorkMod.ConfigText("OrderedWork.Config.SplitMerge.Tip", "Tip: Ctrl+wheel or drag a column scrollbar to scroll that column; a plain wheel scrolls the settings."));
            list.Gap(UiSpacing.Pad);

            switch (EditorMode)
            {
                case EditorMerge:
                    DrawMergeEditor(list);
                    break;
                case EditorOrder:
                    host.DrawOrderEditor(list);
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
            ScrollDragColumn = 0;
            MergeDropIndex = -1;
        }

        internal void BeginDrag(bool fromOrigin, bool mergeMode, int index, string giver)
        {
            if (DragState.IsAny)
            {
                return;
            }
            DragState.Begin(index, SplitMergeDragKeys.SourceKey(fromOrigin, giver), Event.current.mousePosition);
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
    }
}
