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
            Rect switchRect = new Rect(body.xMax - switchWidth, body.y, switchWidth, UiSpacing.ControlHeight);
            Rect searchRect = new Rect(body.x, body.y,
                Mathf.Max(0f, body.width - switchWidth - UiSpacing.Pad), UiSpacing.ControlHeight);
            equipmentOverrideSearch = UiSearchField.Draw(searchRect, equipmentOverrideSearch,
                T("AbysmalOrderedWork.Equipment.Overrides.SearchTip",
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
                    ? T("AbysmalOrderedWork.Equipment.Overrides.Local", "Local")
                    : T("AbysmalOrderedWork.Equipment.Overrides.Global", "Global"),
                local || hasSelection,
                T("AbysmalOrderedWork.Equipment.Overrides.SwitchTip",
                    "Switch between the selected required group's local list and every override."),
                local ? UiColors.CompareBlue : (Color?)null))
            {
                inventoryOverrideListMode = local
                    ? InventoryOverrideListMode.Global
                    : InventoryOverrideListMode.Local;
                equipmentOverrideScroll = Vector2.zero;
                requiredLocalDrag.Cancel();
            }
            float listTop = UiSpacing.ControlHeight + UiSpacing.Gap;
            Rect list = new Rect(body.x, body.y + listTop, body.width,
                Mathf.Max(0f, body.height - listTop));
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

        private void DrawRequiredOverridesList(Rect area, List<ExpectedInventoryEntry> entries,
            PawnWorkOrder? entry)
        {
            List<RequiredOverrideRow> allRows = BuildRequiredOverrideRows(entries, entry);
            string term = (equipmentOverrideSearch ?? "").Trim();
            List<RequiredOverrideRow> rows = term.Length == 0
                ? allRows
                : allRows.Where(row => row.Kind != RequiredOverrideRowKind.Section
                    && (row.Label.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0
                        || row.Detail.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0
                        || row.Value.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0
                        || row.Tooltip.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0))
                    .ToList();
            if (rows.Count == 0)
            {
                Widgets.LabelEllipses(UiSpacing.CompactEmptyState(area),
                    T("AbysmalOrderedWork.Equipment.NoAddableDefs", "No items match."));
                return;
            }
            const float gap = 4f;
            float contentHeight = 0f;
            foreach (RequiredOverrideRow row in rows)
            {
                contentHeight += RequiredOverrideRowHeight(row) + gap;
            }
            UiScrollPane.Draw(area, ref equipmentOverrideScroll,
                Mathf.Max(area.height, contentHeight), overridesScrollOwner,
                delegate(Rect view)
                {
                    float width = Mathf.Max(40f, view.width - UiSpacing.Pad);
                    float y = view.y;
                    foreach (RequiredOverrideRow row in rows)
                    {
                        float height = RequiredOverrideRowHeight(row);
                        Rect rowRect = new Rect(view.x, y, width, height);
                        if (row.Kind == RequiredOverrideRowKind.Section)
                        {
                            Text.Font = GameFont.Tiny;
                            Widgets.LabelEllipses(new Rect(rowRect.x, rowRect.y, rowRect.width,
                                rowRect.height), row.Label);
                            Text.Font = GameFont.Small;
                        }
                        else
                        {
                            DrawRequiredOverrideRow(rowRect, row, entry);
                        }
                        y += height + gap;
                    }
                });
        }

        private static float RequiredOverrideRowHeight(RequiredOverrideRow row)
        {
            if (row.Kind == RequiredOverrideRowKind.Section)
            {
                return 18f;
            }
            return string.IsNullOrWhiteSpace(row.Detail) ? 26f : 40f;
        }

        private List<RequiredOverrideRow> BuildRequiredOverrideRows(
            List<ExpectedInventoryEntry> entries, PawnWorkOrder? entry)
        {
            List<RequiredOverrideRow> rows = new List<RequiredOverrideRow>();
            List<RequiredOverrideRow> locks = new List<RequiredOverrideRow>();
            string? primaryLock = PrimaryEquipmentPolicy.LockedDefName(entry);
            if (!string.IsNullOrWhiteSpace(primaryLock))
            {
                locks.Add(new RequiredOverrideRow
                {
                    Kind = RequiredOverrideRowKind.PrimaryLock,
                    Label = string.Format(
                        T("AbysmalOrderedWork.Equipment.RequiredPanel.PrimaryLock", "Primary: {0}"),
                        DefLabelOf(primaryLock!)),
                    Detail = T("AbysmalOrderedWork.Equipment.RequiredPanel.CasePrimaryLockDetail",
                        "User primary lock"),
                    Value = T("AbysmalOrderedWork.Equipment.Forced", "Forced / locked"),
                    Tooltip = string.Format(
                        T("AbysmalOrderedWork.Equipment.RequiredPanel.PrimaryLock", "Primary: {0}"),
                        DefLabelOf(primaryLock!))
                        + "\n" + T("AbysmalOrderedWork.Equipment.RequiredPanel.CasePrimaryLockDetail",
                            "User primary lock")
                        + "\n" + T("AbysmalOrderedWork.Equipment.RequiredPanel.CasePrimaryLockConsequence",
                            "The plan keeps this weapon as primary and will not switch to set alternatives.")
                        + "\n" + T("AbysmalOrderedWork.Equipment.RequiredPanel.RowActions",
                            "Click to focus. Double-click or right-click to remove."),
                    TextColor = UiColors.Forced,
                    IconDefName = primaryLock,
                    Unlockable = true
                });
            }
            foreach (Apparel apparel in (pawn.outfits?.forcedHandler?.ForcedApparel
                ?? new List<Apparel>()))
            {
                if (apparel == null || apparel.def == null)
                {
                    continue;
                }
                ApparelSlotKey? cell = ForcedApparelCell(apparel.def.defName);
                locks.Add(new RequiredOverrideRow
                {
                    Kind = RequiredOverrideRowKind.ForcedApparel,
                    Label = apparel.LabelCap.ToString(),
                    Detail = T("AbysmalOrderedWork.Equipment.RequiredPanel.CaseForcedApparelDetail",
                        "Forced apparel"),
                    Value = T("AbysmalOrderedWork.Equipment.Forced", "Forced / locked"),
                    Tooltip = apparel.LabelCap.ToString()
                        + "\n" + T("AbysmalOrderedWork.Equipment.RequiredPanel.CaseForcedApparelDetail",
                            "Forced apparel")
                        + "\n" + T("AbysmalOrderedWork.Equipment.RequiredPanel.CaseForcedApparelConsequence",
                            "This garment stays locked on the pawn and is not replaced by the outfit.")
                        + "\n" + T("AbysmalOrderedWork.Equipment.RequiredPanel.RowActions",
                            "Click to focus. Double-click or right-click to remove."),
                    TextColor = UiColors.Forced,
                    Apparel = apparel,
                    Cell = cell,
                    IconDefName = apparel.def.defName,
                    Unlockable = true
                });
            }
            if (locks.Count > 0)
            {
                rows.Add(new RequiredOverrideRow
                {
                    Kind = RequiredOverrideRowKind.Section,
                    Label = T("AbysmalOrderedWork.Equipment.RequiredPanel.Locks", "Locks")
                });
                rows.AddRange(locks);
            }

            List<RequiredOverrideRow> overrides = new List<RequiredOverrideRow>();
            if (entry?.inventoryGroups != null)
            {
                foreach (PawnInventoryGroup group in entry.inventoryGroups.ToList())
                {
                    if (group == null || string.IsNullOrWhiteSpace(group.id))
                    {
                        continue;
                    }
                    string firstDef = (group.alternatives
                        ?? new List<PawnInventoryAlternative>())
                        .Where(value => value != null
                            && !string.IsNullOrWhiteSpace(value.defName))
                        .OrderBy(value => value.priority)
                        .Select(value => value.defName)
                        .FirstOrDefault() ?? "";
                    string customLabel = string.Format(
                        T("AbysmalOrderedWork.Equipment.RequiredPanel.CustomGroup",
                            "Custom group: {0}"), PawnGroupLabel(group));
                    string customDetail = string.Format(
                        T("AbysmalOrderedWork.Equipment.RequiredPanel.CaseCustomDetail",
                            "Pawn-owned group · count {0}"), group.count);
                    string customTooltip = customLabel + "\n" + customDetail;
                    if (group.alternatives != null && group.alternatives.Count > 0)
                    {
                        customTooltip += "\n" + T("AbysmalOrderedWork.Equipment.Editor.Alternatives",
                            "Alternatives") + ":\n  " + string.Join("\n  ",
                            group.alternatives
                                .Where(value => value != null
                                    && !string.IsNullOrWhiteSpace(value.defName))
                                .OrderBy(value => value.priority)
                                .Select(value => DefLabelOf(value.defName)));
                    }
                    customTooltip += "\n" + T(
                        "AbysmalOrderedWork.Equipment.RequiredPanel.CaseCustomConsequence",
                        "Adds demand outside saved sets. + / - change this pawn's count only; removing deletes the whole group for this pawn.")
                        + "\n" + T("AbysmalOrderedWork.Equipment.RequiredPanel.RowActions",
                            "Click to focus. Double-click or right-click to remove.");
                    overrides.Add(new RequiredOverrideRow
                    {
                        Kind = RequiredOverrideRowKind.CustomGroup,
                        Label = customLabel,
                        Detail = customDetail,
                        Value = customDetail,
                        Tooltip = customTooltip,
                        GroupId = group.id,
                        IconDefName = firstDef,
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
                    List<string> addedDefs = GroupAddedDefs(entry, groupId);
                    HashSet<string> removedDefs = GroupRemovedDefs(entry, groupId);
                    List<string> orderDefs = GroupOrderDefs(entry, groupId);
                    bool hasList = addedDefs.Count > 0 || removedDefs.Count > 0
                        || orderDefs.Count > 0;
                    if (count == 0 && !hasList)
                    {
                        continue;
                    }
                    List<string> detailParts = new List<string>();
                    if (count != 0)
                    {
                        detailParts.Add(string.Format(
                            T("AbysmalOrderedWork.Equipment.RequiredPanel.DetailCount",
                                "Count {0}{1}"), count > 0 ? "+" : "", count));
                    }
                    if (removedDefs.Count > 0)
                    {
                        detailParts.Add(string.Format(
                            T("AbysmalOrderedWork.Equipment.RequiredPanel.DetailRemoved",
                                "Removed: {0}"),
                            string.Join(", ", removedDefs.Select(DefLabelOf))));
                    }
                    if (addedDefs.Count > 0)
                    {
                        detailParts.Add(string.Format(
                            T("AbysmalOrderedWork.Equipment.RequiredPanel.DetailAdded",
                                "Added: {0}"),
                            string.Join(", ", addedDefs.Select(DefLabelOf))));
                    }
                    if (orderDefs.Count > 0)
                    {
                        detailParts.Add(T("AbysmalOrderedWork.Equipment.RequiredPanel.DetailReordered",
                            "Reordered"));
                    }
                    string detail = string.Join(" · ", detailParts);
                    ExpectedInventoryEntry? planEntry = entries.FirstOrDefault(item =>
                        string.Equals(item.GroupId, groupId, StringComparison.Ordinal));
                    string groupLabel = planEntry != null && !string.IsNullOrWhiteSpace(planEntry.Label)
                        ? planEntry.Label
                        : GroupIdLabel(groupId);
                    string label = string.Format(
                        T("AbysmalOrderedWork.Equipment.RequiredPanel.GroupOverride",
                            "Group override: {0}"), groupLabel);
                    string? iconDef = planEntry?.Def?.defName;
                    if (string.IsNullOrWhiteSpace(iconDef))
                    {
                        iconDef = addedDefs.FirstOrDefault() ?? removedDefs.FirstOrDefault()
                            ?? orderDefs.FirstOrDefault();
                    }
                    int fromSets = planEntry?.Sets ?? 0;
                    int target = planEntry?.Target ?? 0;
                    string tooltip = label
                        + (detail.Length > 0 ? "\n" + detail : "")
                        + "\n" + string.Format(
                            T("AbysmalOrderedWork.Equipment.RequiredPanel.CaseGroupConsequence",
                                "Applies only to this pawn; the saved set is unchanged. Set contribution {0}, resulting target {1}."),
                            fromSets, target)
                        + "\n" + T("AbysmalOrderedWork.Equipment.RequiredPanel.RowActions",
                            "Click to focus. Double-click or right-click to remove.");
                    overrides.Add(new RequiredOverrideRow
                    {
                        Kind = RequiredOverrideRowKind.GroupOverride,
                        Label = label,
                        Detail = detail,
                        Value = detail,
                        Tooltip = tooltip,
                        GroupId = groupId,
                        IconDefName = iconDef,
                        Adjustable = count != 0,
                        Unlockable = true
                    });
                }
            }
            if (overrides.Count > 0)
            {
                rows.Add(new RequiredOverrideRow
                {
                    Kind = RequiredOverrideRowKind.Section,
                    Label = T("AbysmalOrderedWork.Equipment.RequiredPanel.Overrides",
                        "Pawn overrides")
                });
                rows.AddRange(overrides);
            }
            if (rows.Count == 0)
            {
                rows.Add(new RequiredOverrideRow
                {
                    Kind = RequiredOverrideRowKind.Clean,
                    Label = T("AbysmalOrderedWork.Equipment.RequiredPanel.NoOverrides",
                        "No pawn overrides."),
                    TextColor = UiColors.DisabledText
                });
            }
            return rows;
        }

        private void DrawRequiredOverrideRow(Rect row, RequiredOverrideRow data,
            PawnWorkOrder? entry)
        {
            windowDragPriority.BlockOver(row);
            bool hasGroup = entry != null && !string.IsNullOrWhiteSpace(data.GroupId);
            bool adjustable = hasGroup && data.Adjustable;
            const float buttonWidth = 22f;
            const float buttonGap = 2f;
            float reserved = adjustable ? (buttonWidth + buttonGap) * 2f : 0f;
            float buttonsX = row.xMax - reserved;
            bool drawButtons = adjustable && row.width > reserved + 60f;
            Rect minus = new Rect(buttonsX, row.y + Mathf.Max(UiSpacing.Micro, (row.height - 22f) * 0.5f),
                buttonWidth, 22f);
            Rect plus = new Rect(minus.xMax + buttonGap, minus.y, buttonWidth, 22f);
            bool overButtons = drawButtons
                && (Mouse.IsOver(minus) || Mouse.IsOver(plus)
                    || minus.Contains(Event.current.mousePosition)
                    || plus.Contains(Event.current.mousePosition));
            bool hovered = !overButtons && (Mouse.IsOver(row)
                || row.Contains(Event.current.mousePosition));
            Widgets.DrawBoxSolid(row, UiColors.Card);
            UiBorder.Draw(row, UiBorderStyle.Standard, false, hovered);
            const float pad = UiSpacing.RowPadding;
            Rect iconRect = new Rect(row.x + pad, row.y + (row.height - 18f) * 0.5f,
                18f, 18f);
            ThingDef? iconDef = string.IsNullOrWhiteSpace(data.IconDefName)
                ? null : DefDatabase<ThingDef>.GetNamedSilentFail(data.IconDefName!);
            if (iconDef?.uiIcon != null)
            {
                GUI.DrawTexture(iconRect, iconDef.uiIcon, ScaleMode.ScaleToFit, true);
            }
            float textX = iconRect.xMax + pad;
            float textRight = drawButtons ? buttonsX - UiSpacing.Pad : row.xMax - pad;
            float textWidth = Mathf.Max(0f, textRight - textX);
            Color previous = GUI.color;
            if (data.TextColor.HasValue)
            {
                GUI.color = data.TextColor.Value;
            }
            if (string.IsNullOrWhiteSpace(data.Detail))
            {
                Widgets.LabelEllipses(new Rect(textX,
                    row.y + Mathf.Max(0f, (row.height - UiSpacing.CompactRowHeight) * 0.5f), textWidth, UiSpacing.CompactRowHeight),
                    data.Label);
            }
            else
            {
                Widgets.LabelEllipses(new Rect(textX, row.y + 3f, textWidth, 18f),
                    data.Label);
                Text.Font = GameFont.Tiny;
                Widgets.LabelEllipses(new Rect(textX, row.y + 21f, textWidth, 16f),
                    data.Detail);
                Text.Font = GameFont.Small;
            }
            GUI.color = previous;
            if (!string.IsNullOrEmpty(data.Tooltip))
            {
                TooltipHandler.TipRegion(row, data.Tooltip);
            }
            if (drawButtons)
            {
                int step = UiQuantityStep.Current();
                if (UiButtonBar.Button(minus, "−", true,
                    T("AbysmalOrderedWork.Equipment.InventoryDecrease",
                        "Decrease the pawn override. Shift x10, Ctrl x100, both x1000.")))
                {
                    AdjustInventoryGroup(entry!, data.GroupId, -step);
                }
                if (UiButtonBar.Button(plus, "+", true,
                    T("AbysmalOrderedWork.Equipment.InventoryIncrease",
                        "Increase the pawn override. Shift x10, Ctrl x100, both x1000.")))
                {
                    AdjustInventoryGroup(entry!, data.GroupId, step);
                }
            }
            Rect clickRect = new Rect(row.x, row.y,
                Mathf.Max(0f, (drawButtons ? buttonsX - UiSpacing.Micro : row.xMax) - row.x), row.height);
            bool overClick = clickRect.Contains(Event.current.mousePosition);
            if (overClick && Event.current.type == EventType.MouseDown
                && Event.current.button == 1)
            {
                OpenRequiredOverrideRowMenu(entry, data);
                Event.current.Use();
                return;
            }
            if (overClick && Event.current.type == EventType.MouseDown
                && Event.current.button == 0 && Event.current.clickCount >= 2
                && data.Unlockable)
            {
                RemoveRequiredOverrideRow(entry, data);
                Event.current.Use();
                return;
            }
            if (overClick && Widgets.ButtonInvisible(clickRect))
            {
                FocusRequiredOverrideCase(entry, data);
            }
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
    }
}
