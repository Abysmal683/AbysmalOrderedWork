using System;
using System.Collections.Generic;

namespace OrderedWork.UI
{
    /// <summary>
    /// Mutable per-pawn Work editor state, separate from layout and widgets.
    /// Owns the selection/pin and hover rules so the Work list and the stats
    /// panel read one source of truth (R17):
    /// - clicking a work selects it; clicking the selected work again deselects it;
    /// - while unpinned, the specialized stats follow the hovered work;
    /// - once pinned, the stats stay fixed on the selected work;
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

        public bool IsPinned
        {
            get { return !string.IsNullOrEmpty(SelectedWorkType); }
        }

        /// <summary>WorkType shown by the specialized stats panel.</summary>
        public string? MetadataWorkTypeName
        {
            get { return IsPinned ? SelectedWorkType : HoveredWorkType; }
        }

        public void SetHover(string? workTypeName)
        {
            HoveredWorkType = string.IsNullOrEmpty(workTypeName) ? null : workTypeName;
        }

        /// <summary>
        /// Work row click: selects the clicked work, or deselects it when it is
        /// already the pinned selection. Returns true when a work is now pinned.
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

        /// <summary>Pin button: pins the hovered work, or releases the pinned one.</summary>
        public void TogglePin()
        {
            SelectedWorkType = IsPinned ? null : HoveredWorkType;
        }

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
