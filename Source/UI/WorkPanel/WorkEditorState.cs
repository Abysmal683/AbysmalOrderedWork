using System;
using System.Collections.Generic;

namespace AbysmalOrderedWork.UI
{
    /// <summary>
    /// Mutable per-pawn Work editor state, separate from layout and widgets.
    /// Owns the selection and hover rules so the Work list, the giver list and
    /// the stats panel read one source of truth (R17/R18):
    /// - clicking a work selects it; clicking the selected work again deselects it;
    /// - the specialized stats follow the hovered work while nothing is selected;
    /// - once a work is selected the stats stay fixed on it (there is no separate
    ///   pin action: selecting is the only way to fix the stats);
    /// - hovering a giver row while the giver list is expanded keeps the stats on
    ///   the selected work instead of blanking them while the pointer leaves the
    ///   work rows;
    /// - the giver list reads the same target (selection, else hovered work), so
    ///   while nothing is selected the giver list follows hover, and moving the
    ///   pointer from a work row into the giver column keeps that hovered work
    ///   visible so its giver rows stay usable;
    /// - adding a work selects it;
    /// - removing a non-selected work keeps the selection, removing the selected
    ///   work deselects it.
    /// </summary>
    public sealed class WorkEditorState
    {
        public List<string> WorkDraft = new List<string>();
        public string? SelectedWorkType;
        public string? HoveredWorkType;
        public bool GiversExpanded = true;
        public readonly Dictionary<string, List<string>> GiverDrafts =
            new Dictionary<string, List<string>>(StringComparer.Ordinal);
        public readonly Dictionary<string, List<string>> GiverBaselines =
            new Dictionary<string, List<string>>(StringComparer.Ordinal);

        /// <summary>True while a WorkType is selected and the stats stay fixed on it.</summary>
        public bool HasSelection
        {
            get { return !string.IsNullOrEmpty(SelectedWorkType); }
        }

        /// <summary>WorkType shown by the specialized stats panel.</summary>
        public string? MetadataWorkTypeName
        {
            get { return HasSelection ? SelectedWorkType : HoveredWorkType; }
        }

        /// <summary>
        /// Hover pass of the assigned work list. Called on every frame while the
        /// list is drawn, so leaving the rows clears the hover target reliably
        /// instead of keeping the last hovered work. <paramref name="keepWhenEmpty"/>
        /// keeps the current hover target while the pointer sits in the giver
        /// column, so a hovered work's giver rows stay visible and interactive
        /// (R19 S1).
        /// </summary>
        public void SetHover(string? workTypeName, bool keepWhenEmpty = false)
        {
            if (string.IsNullOrEmpty(workTypeName))
            {
                if (!keepWhenEmpty)
                {
                    HoveredWorkType = null;
                }
                return;
            }
            HoveredWorkType = workTypeName;
        }

        /// <summary>
        /// Giver list hover pass: the giver rows belong to the selected WorkType,
        /// so hovering one keeps the stats on that work.
        /// </summary>
        public void HoverSelectedGiver()
        {
            if (HasSelection)
            {
                HoveredWorkType = SelectedWorkType;
            }
        }

        /// <summary>
        /// R20 S4: the Givers toggle stays functional with no selection so the
        /// player can switch between the Giver and Specialized stats views; it
        /// never depends on a selected WorkType.
        /// </summary>
        public void ToggleGivers()
        {
            GiversExpanded = !GiversExpanded;
        }

        /// <summary>
        /// Work row click: selects the clicked work, or deselects it when it is
        /// already the selection. Returns true when a work is now selected.
        /// </summary>
        public bool ToggleSelection(string? workTypeName)
        {
            if (string.IsNullOrEmpty(workTypeName))
            {
                return false;
            }
            if (string.Equals(SelectedWorkType, workTypeName, StringComparison.Ordinal))
            {
                SelectedWorkType = null;
                return false;
            }
            SelectedWorkType = workTypeName;
            return true;
        }

        /// <summary>
        /// Deselect button: clears the selection so the stats follow hover again.
        /// The only stats-header action (R18 S1).
        /// </summary>
        public void Deselect()
        {
            SelectedWorkType = null;
        }

        /// <summary>Adds a work at the end when missing and selects it.</summary>
        public bool AddWorkType(string? workTypeName)
        {
            if (string.IsNullOrEmpty(workTypeName))
            {
                return false;
            }
            if (!WorkDraft.Contains(workTypeName))
            {
                WorkDraft.Add(workTypeName!);
            }
            SelectedWorkType = workTypeName;
            return true;
        }

        /// <summary>
        /// Removes a work from the assigned list. Removing the selected work
        /// deselects it; removing another work leaves the selection untouched.
        /// </summary>
        public bool RemoveWorkType(string? workTypeName)
        {
            if (string.IsNullOrEmpty(workTypeName) || !WorkDraft.Remove(workTypeName!))
            {
                return false;
            }
            if (string.Equals(SelectedWorkType, workTypeName, StringComparison.Ordinal))
            {
                SelectedWorkType = null;
            }
            if (string.Equals(HoveredWorkType, workTypeName, StringComparison.Ordinal))
            {
                HoveredWorkType = null;
            }
            return true;
        }
    }
}
