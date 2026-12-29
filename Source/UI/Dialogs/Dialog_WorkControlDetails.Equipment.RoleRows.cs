using System;
using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.Config;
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
        private void DrawAssignedSetPreview(Rect card, EquipmentSet item,
            EquipmentTagState? tagState)
        {
            bool selected = string.Equals(selectedEquipmentSetId, item.Id, StringComparison.Ordinal);
            string status = EquipmentTagStatusView.Label(tagState);
            Color? rowColor = EquipmentTagStatusView.RowColor(tagState);
            UiCardPreview.Draw(card, item.Name + status, null, AssignedSetIcon(item),
                null, selected, rowColor);
            EquipmentTagStatusView.DrawLamps(card, tagState);
        }

        private void DrawRoleHeader(UiRows rows, PawnWorkOrder? entry, EquipmentSetRole role,
            List<EquipmentSet> sets, IReadOnlyDictionary<string, EquipmentTagState> tagStates)
        {
            Rect header = rows.Next(22f);
            WorkPanel.DrawBoldRowText(
                new Rect(header.x, header.y, Mathf.Max(0f, header.width - 24f), header.height),
                RoleLabel(role));
            TooltipHandler.TipRegion(header,
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.RoleReadHint",
                    "Sets in this role are read top to bottom. Drag to reorder; right-click removes; + assigns another."));
            List<string>? assignedIds = GetAssignedIds(entry, role);
            List<EquipmentSet> unassigned = sets
                .Where(value => assignedIds == null || !assignedIds.Contains(value.Id))
                .OrderBy(value => value.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (entry != null)
            {
                Rect add = new Rect(header.xMax - 22f, header.y, 22f, UiSpacing.CompactRowHeight);
                if (UiButtonBar.Button(add, "+", true,
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.AddSetHint", "Assign or create a set for this role.")))
                {
                    Find.WindowStack.Add(new Dialog_EquipmentSetPicker(
                        AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.AssignSetTitle", "Assign a set"),
                        unassigned,
                        delegate(EquipmentSet item)
                        {
                            ToggleAssignment(entry, role, item.Id);
                            selectedEquipmentSetId = item.Id;
                        },
                        delegate { return CreateSetForRole(entry, role); }));
                }
            }

            List<EquipmentSet> assigned = new List<EquipmentSet>();
            if (assignedIds != null)
            {
                foreach (string id in assignedIds)
                {
                    EquipmentSet? set = sets.FirstOrDefault(value => value.Id == id);
                    if (set != null)
                    {
                        assigned.Add(set);
                    }
                }
            }
            if (assigned.Count == 0)
            {
                Widgets.Label(rows.Next(), "—");
                return;
            }
            bool bodyMode = UiDragGhost.DestinationBodyEnabled;
            int sourceIndex = assignedSetDrag.SourceIndex;
            int gapIndex = role != EquipmentSetRole.WorkType && assignedSetDragRole == role
                ? UiDragGhost.GapIndex(assignedSetDrag, bodyMode) : UiDragGap.NoGap;
            bool lift = gapIndex >= 0 && sourceIndex >= 0 && sourceIndex < assigned.Count;
            int visibleGapIndex = UiDragGap.VisibleGapIndex(gapIndex, sourceIndex);
            int visibleCount = assigned.Count - (lift ? 1 : 0);
            Texture2D? gapIcon = null;
            string gapLabel = "";
            if (gapIndex >= 0 && assignedSetDrag.SourceKey != null)
            {
                EquipmentSet? gapSource = sets.FirstOrDefault(value =>
                    string.Equals(value.Id, assignedSetDrag.SourceKey, StringComparison.Ordinal));
                if (gapSource != null)
                {
                    gapIcon = AssignedSetIcon(gapSource);
                    gapLabel = gapSource.Name;
                }
            }
            for (int i = 0; i < assigned.Count; i++)
            {
                if (UiDragGap.Hidden(i, sourceIndex, gapIndex))
                {
                    continue;
                }
                int visibleIndex = UiDragGap.VisibleIndex(i, sourceIndex, gapIndex);
                if (gapIndex >= 0 && visibleIndex == visibleGapIndex)
                {
                    UiDragGhost.DrawDestination(rows.Next(), UiDragAxis.Horizontal,
                        true, true, gapIcon, gapLabel);
                }
                DrawAssignedSetRow(rows, entry, role, assigned[i], i, null, null,
                    tagStates.TryGetValue(assigned[i].Id, out EquipmentTagState? state)
                        ? state : null);
            }
            if (gapIndex >= 0 && visibleGapIndex == visibleCount)
            {
                UiDragGhost.DrawDestination(rows.Next(), UiDragAxis.Horizontal,
                    true, true, gapIcon, gapLabel);
            }
        }

        private EquipmentSet? CreateSetForRole(PawnWorkOrder entry, EquipmentSetRole role)
        {
            string root = pawn.LabelShort + "-" + RoleLabel(role);
            HashSet<string> existing = new HashSet<string>(
                EquipmentSetStore.LoadAll().Select(value => value.Name),
                StringComparer.OrdinalIgnoreCase);
            string name = root;
            for (int i = 2; existing.Contains(name) && i < 1000; i++)
            {
                name = root + "-" + i;
            }
            EquipmentSet created = new EquipmentSet
            {
                Name = name,
                Role = role
            };
            if (!EquipmentSetStore.Save(created))
            {
                Messages.Message(AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Editor.SaveFailed",
                    "The equipment set could not be saved."), MessageTypeDefOf.RejectInput, false);
                return null;
            }
            return created;
        }

        private void DrawAssignedSetRow(UiRows rows, PawnWorkOrder? entry, EquipmentSetRole role,
            EquipmentSet item, int rowIndex, string? suffix = null, Color? labelColor = null,
            EquipmentTagState? tagState = null)
        {
            Rect row = rows.Next();
            bool hovered = Mouse.IsOver(row);
            bool selected = string.Equals(selectedEquipmentSetId, item.Id, StringComparison.Ordinal);

            bool dragTarget = role != EquipmentSetRole.WorkType
                && assignedSetDragRole == role
                && assignedSetDrag.IsTarget(rowIndex);
            // Body mode marks the destination with the opened gap only, so the
            // hovered row keeps its clean border.
            bool targetHighlight = dragTarget && !UiDragGhost.DestinationBodyEnabled;
            if (role != EquipmentSetRole.WorkType)
            {
                if (Event.current.type == EventType.MouseDown && Event.current.button == 1
                    && hovered)
                {
                    ToggleAssignment(entry, role, item.Id);
                    Event.current.Use();
                    return;
                }
                if (hovered && !assignedSetDrag.IsAny
                    && Event.current.type == EventType.MouseDown
                    && Event.current.button == 0)
                {
                    assignedSetDragRole = role;
                    assignedSetDrag.Begin(rowIndex, item.Id, Event.current.mousePosition);
                }
                else if (hovered && assignedSetDrag.IsAny
                    && assignedSetDragRole == role
                    && rowIndex != assignedSetDrag.SourceIndex)
                {
                    assignedSetDrag.Hover(new UiDragTarget(rowIndex, item.Id,
                        UiDragGhost.IsBefore(row, UiDragAxis.Horizontal,
                            Event.current.mousePosition)),
                        Event.current.mousePosition);
                }
            }

            string tooltip = role == EquipmentSetRole.WorkType
                ? AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.WorkTypeHint",
                    "Global WorkType set. Active marks the set for the pawn's current WorkType.")
                : AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.AssignedHint",
                    "Drag to reorder. Right-click to remove this assignment.");
            if (!string.IsNullOrWhiteSpace(suffix))
            {
                tooltip += "\n" + suffix.Trim(' ', '·');
            }
            Color? zebra = !selected && (rowIndex & 1) == 1 ? UiColors.RowZebra : (Color?)null;
            string status = EquipmentTagStatusView.Label(tagState);
            string label = item.Name + (suffix ?? "") + status;
            Color? rowColor = labelColor ?? EquipmentTagStatusView.RowColor(tagState);
            string? drawTooltip = hovered && !assignedSetDrag.Active ? tooltip : null;
            if (UiCard.Draw(row, label, null, selected || targetHighlight, null, drawTooltip, null, zebra, true, rowColor))
            {
                selectedEquipmentSetId = item.Id;
            }
            EquipmentTagStatusView.DrawLamps(row, tagState);
            if (targetHighlight)
            {
                UiDragGhost.DrawDestination(row, UiDragAxis.Horizontal,
                    assignedSetDrag.TargetBefore, false);
            }
        }

    }
}
