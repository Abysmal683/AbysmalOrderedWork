using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using OrderedWork.Config;
using OrderedWork.Core;
using OrderedWork.Data;
using OrderedWork.Services;
using OrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;

namespace OrderedWork.UI
{
    public partial class Dialog_WorkControlDetails
    {
        private const float FocusModuleHeight = 232f;
        private const float FocusHeaderHeight = 24f;
        private const float FocusColumnHeaderHeight = 20f;
        private const float FocusRemainingRowHeight = 40f;
        private const float FocusActionColumnWidth = 156f;
        private const float FocusClearAllConfirmSeconds = 5f;

        private int detailFocusHour;
        private bool detailFocusInitialized;
        private Vector2 detailFocusRemainingScroll;
        private readonly object focusRemainingScrollOwner = new object();
        private List<string> detailFocusClipboard = new List<string>();
        private PawnWorkOrder? detailFocusEntry;
        private string? detailFocusBrush;
        private bool detailFocusClearAllArmed;
        private float detailFocusClearAllUntil;
        private readonly UiDragList focusPriorityList = new UiDragList();

        private void ResetFocusEditor()
        {
            detailFocusHour = 0;
            detailFocusInitialized = false;
            detailFocusRemainingScroll = Vector2.zero;
            detailFocusBrush = null;
            detailFocusEntry = null;
            detailFocusClearAllArmed = false;
            detailFocusClearAllUntil = 0f;
            detailFocusClipboard = new List<string>();
        }

        private void EnsureFocusEditor()
        {
            if (detailFocusInitialized)
            {
                return;
            }
            detailFocusInitialized = true;
            Map? map = pawn != null ? pawn.Map : null;
            detailFocusHour = map != null ? GenLocalDate.HourOfDay(map) : 0;
        }

        private void DrawFocusHourRow(Rect content, float y, float hourWidth)
        {
            EnsureFocusEditor();
            int columns = OrderedWorkSettings.FocusPriorityColumns;
            int currentHour = pawn != null && pawn.Map != null ? GenLocalDate.HourOfDay(pawn.Map) : -1;
            Widgets.Label(new Rect(0f, y, 72f, 26f),
                T("OrderedWork.ScheduleFocus.Row", "Focus"));
            for (int hour = 0; hour < SchedulePreset.SlotCount; hour++)
            {
                Rect cell = new Rect(76f + hour * hourWidth, y, hourWidth - 1f, 26f);
                List<string> focus = GetFocus(hour);
                List<string> applied = HourFocusStack.PriorityColumns(focus, columns);
                int appliedCount = applied.Count(id => !string.IsNullOrEmpty(id));
                Color color = appliedCount > 0 && !string.IsNullOrEmpty(applied[0])
                    ? FocusColor(applied[0])
                    : UiColors.EmptyColumn;
                Widgets.DrawBoxSolid(cell, color);
                if (appliedCount > 0)
                {
                    Text.Font = GameFont.Tiny;
                    Text.Anchor = TextAnchor.MiddleCenter;
                    Widgets.Label(cell, appliedCount.ToString());
                    Text.Anchor = TextAnchor.UpperLeft;
                    Text.Font = GameFont.Small;
                }
                if (hour == detailFocusHour)
                {
                    UiBorder.Draw(cell, UiBorderStyle.Standard, selected: true);
                }
                if (hour == currentHour)
                {
                    ScheduleVisuals.DrawCurrentHourBars(cell, hour);
                }
                if (Event.current.type == EventType.MouseDown && Event.current.button == 1 && Mouse.IsOver(cell))
                {
                    ClearFocusHour(hour);
                    Event.current.Use();
                    continue;
                }
                if (Widgets.ButtonInvisible(cell))
                {
                    detailFocusHour = hour;
                }
                TooltipHandler.TipRegion(cell, FocusTooltip(hour, focus));
            }
        }

        private static Color FocusColor(string defName)
        {
            WorkTypeDef? type = DefDatabase<WorkTypeDef>.GetNamedSilentFail(defName);
            return type != null ? WorkTypeColorRegistry.GetColor(type) : WorkTypeColorRegistry.HashColor(defName);
        }

        private void DrawFocusModule(Rect moduleRect)
        {
            EnsureFocusEditor();
            EnsureFocusBrush();
            UiPanel.Draw(moduleRect, UiColors.PanelBody, body =>
            {
                GUI.BeginGroup(body);
                try
                {
                    DrawFocusModuleBody(new Rect(0f, 0f, body.width, body.height));
                }
                finally
                {
                    GUI.EndGroup();
                    Text.Font = GameFont.Small;
                }
            });
        }

        private void DrawFocusModuleBody(Rect content)
        {
            int columns = OrderedWorkSettings.FocusPriorityColumns;
            List<string> stored = GetFocus(detailFocusHour);
            List<string> columnsFocus = HourFocusStack.PriorityColumns(stored, columns);
            List<string> overflow = HourFocusStack.OverflowFocus(stored, columns);
            List<string> baseOrder = WorkOrderService.GetOrder(pawn) ?? new List<string>();
            List<string> remaining = HourFocusStack.RemainingWorks(baseOrder, stored, columns,
                delegate(string id)
                {
                    WorkTypeDef type = DefDatabase<WorkTypeDef>.GetNamedSilentFail(id);
                    return type != null && !WorkOrderService.IsIncapable(pawn, type);
                });

            Rect header = new Rect(0f, 0f, content.width, FocusHeaderHeight);
            string title = T("OrderedWork.ScheduleFocus.Title", "Focus")
                + " " + detailFocusHour.ToString("00") + ":00";
            Rect titleRect = new Rect(header.x, header.y, Mathf.Min(168f, header.width), header.height);
            WorkPanel.DrawRowText(titleRect, title);
            if (UiButtonBar.Button(new Rect(titleRect.xMax + UiSpacing.Pad, header.y, 24f, FocusHeaderHeight), "<"))
            {
                StepFocusHour(-1);
            }
            if (UiButtonBar.Button(new Rect(titleRect.xMax + UiSpacing.Pad + 28f, header.y, 24f, FocusHeaderHeight), ">"))
            {
                StepFocusHour(1);
            }

            float bodyTop = header.yMax + UiSpacing.Pad;
            float overflowHeight = overflow.Count > 0 ? UiSpacing.CompactRowHeight + UiSpacing.Pad : 0f;
            Rect columnsArea = new Rect(0f, bodyTop, content.width,
                Mathf.Max(80f, content.height - bodyTop - overflowHeight));
            UiTable table = new UiTable(columnsArea, UiSpacing.Small);
            table.Flex().Flex().Add(FocusActionColumnWidth);
            Rect prioritiesRect = table.Column(0);
            Rect remainingRect = table.Column(1);
            Rect actionsRect = table.Column(2);

            DrawFocusPriorities(prioritiesRect, columns, columnsFocus);
            DrawFocusRemaining(remainingRect, remaining, overflow);
            DrawFocusActions(actionsRect);

            if (overflow.Count > 0)
            {
                List<string> names = overflow.Select(id =>
                {
                    WorkTypeDef type = DefDatabase<WorkTypeDef>.GetNamedSilentFail(id);
                    return type != null ? WorkTypePaletteView.DisplayName(type) : id;
                }).ToList();
                Widgets.LabelEllipses(
                    new Rect(0f, content.height - UiSpacing.CompactRowHeight, content.width, UiSpacing.CompactRowHeight),
                    string.Format(T("OrderedWork.ScheduleFocus.Overflow",
                        "{0} stored focus entries beyond the {1} priority columns are ignored until the column count grows."),
                        overflow.Count, columns));
                TooltipHandler.TipRegion(
                    new Rect(0f, content.height - UiSpacing.CompactRowHeight, content.width, UiSpacing.CompactRowHeight),
                    string.Format(T("OrderedWork.ScheduleFocus.OverflowTip", "Stored but ignored ({0} columns): {1}"),
                        columns, string.Join(", ", names)));
            }
        }

        private void DrawFocusPriorities(Rect area, int columns, List<string> columnsFocus)
        {
            Rect header = new Rect(area.x, area.y, area.width, FocusColumnHeaderHeight);
            const float addWidth = 64f;
            Rect addRect = new Rect(area.xMax - addWidth, header.y, addWidth, header.height);
            string title = T("OrderedWork.ScheduleFocus.Priorities", "Priorities");
            Rect titleRect = new Rect(header.x, header.y,
                Mathf.Max(0f, addRect.x - header.x - UiSpacing.Small), header.height);
            WorkPanel.DrawRowText(titleRect, title);
            TooltipHandler.TipRegion(titleRect,
                T("OrderedWork.ScheduleFocus.PaintHint",
                    "Left click: paint priority · Right click: remove focus · Right click an hour cell: clear hour"));
            if (UiButtonBar.ButtonEllipsis(addRect, T("OrderedWork.Work.Add", "Add"), true,
                T("OrderedWork.ScheduleFocus.AddTip", "Add an eligible WorkType to the next priority slot.")))
            {
                ShowFocusWorkTypePicker();
            }

            Rect listRect = new Rect(area.x, header.yMax + UiSpacing.Pad, area.width,
                Mathf.Max(0f, area.yMax - header.yMax - UiSpacing.Pad));
            if (listRect.height <= 0f)
            {
                return;
            }
            focusPriorityList.Draw(
                listRect,
                columns,
                delegate(int index, Rect row)
                {
                    string defName = index >= 0 && index < columnsFocus.Count ? columnsFocus[index] : "";
                    if (!focusPriorityList.IsDragging
                        && Event.current.type == EventType.MouseDown
                        && Event.current.button == 1
                        && Mouse.IsOver(row))
                    {
                        PaintFocusPriority(index, true);
                        Event.current.Use();
                    }
                    DrawFocusPriorityRowSurface(row, index, defName, false);
                },
                (index, row) => row,
                delegate(int index)
                {
                    if (focusPriorityList.IsDragging)
                    {
                        return;
                    }
                    PaintFocusPriority(index, false);
                },
                MoveFocusPriority,
                delegate { },
                delegate(int index)
                {
                    string defName = index >= 0 && index < columnsFocus.Count ? columnsFocus[index] : "";
                    return FocusPriorityLabel(index, defName);
                },
                delegate(Rect card, int index)
                {
                    string defName = index >= 0 && index < columnsFocus.Count ? columnsFocus[index] : "";
                    DrawFocusPriorityRowSurface(card, index, defName, true);
                });
        }

        private string FocusPriorityLabel(int index, string defName)
        {
            if (string.IsNullOrEmpty(defName))
            {
                return "—";
            }
            WorkTypeDef? type = DefDatabase<WorkTypeDef>.GetNamedSilentFail(defName);
            string name = type != null ? WorkTypePaletteView.DisplayName(type) : defName;
            return (index + 1) + ". " + name;
        }

        private void DrawFocusPriorityRowSurface(Rect row, int index, string defName, bool preview)
        {
            bool filled = !string.IsNullOrEmpty(defName);
            WorkTypeDef? type = filled ? DefDatabase<WorkTypeDef>.GetNamedSilentFail(defName) : null;
            Widgets.DrawBoxSolid(row, filled ? UiColors.Card : UiColors.PanelBody);
            UiBorderStyle style = WorkTypeColorRules.CardStyle(pawn, type);
            bool hovered = !preview && Mouse.IsOver(row);
            UiBorder.Draw(row, style, false, hovered);
            if (type != null)
            {
                Widgets.DrawBoxSolid(new Rect(row.x + UiSpacing.Pad, row.y + 3f, 3f,
                    Mathf.Max(0f, row.height - 6f)), WorkTypeColorRegistry.GetColor(type));
            }

            const float handleWidth = UiSpacing.IconMedium;
            const float levelWidth = UiSpacing.ControlHeight;
            const float passionSize = UiSpacing.IconSmall;
            float right = row.xMax - UiSpacing.Pad;
            Rect handle = new Rect(right - handleWidth, row.y, handleWidth, row.height);
            right = handle.x - UiSpacing.Pad;
            Rect levelRect = new Rect(right - levelWidth, row.y, levelWidth, row.height);
            right = levelRect.x - UiSpacing.Pad;
            Rect passionRect = new Rect(right - passionSize,
                row.y + Mathf.Max(0f, (row.height - passionSize) * 0.5f), passionSize, passionSize);
            float nameX = row.x + UiSpacing.Pad + 7f;
            Rect nameRect = new Rect(nameX, row.y,
                Mathf.Max(0f, passionRect.x - UiSpacing.Small - nameX), row.height);

            WorkPanel.DrawCellText(handle, "≡", TextAnchor.MiddleCenter);
            if (!filled)
            {
                WorkPanel.DrawRowText(nameRect, "—");
                if (!preview && hovered)
                {
                    TooltipHandler.TipRegion(row, string.Format(
                        T("OrderedWork.ScheduleFocus.CellEmptyTip", "Priority {0}: empty · Left click: paint the selected brush here"),
                        index + 1));
                }
                return;
            }

            string label = type != null ? WorkTypePaletteView.DisplayName(type) : defName;
            WorkPanel.DrawRowText(nameRect, label);
            SkillRecord? skill = WorkTypePaletteView.SafeBestSkill(pawn, type, out Passion passion);
            WorkPanel.DrawRowText(levelRect, skill != null ? skill.Level.ToString() : "—");
            WorkTypePaletteView.DrawPassionIcon(passionRect, passion);
            if (!preview && hovered)
            {
                string levelText = skill != null ? skill.Level.ToString() : "—";
                string tooltip = string.Format(T("OrderedWork.ScheduleFocus.CellTip",
                        "Priority {0}: {1} · Left click: paint the selected brush here · Right click: remove"),
                        index + 1, label)
                    + "\n" + T("OrderedWork.ScheduleFocus.Passion", "Passion") + ": "
                    + (WorkTypePaletteView.PassionText(passion) ?? "")
                    + " · " + T("OrderedWork.ScheduleFocus.Level", "Level") + ": " + levelText;
                TooltipHandler.TipRegion(row, tooltip);
            }
        }

        private void DrawFocusRemaining(Rect area, List<string> remaining, List<string> overflow)
        {
            Rect header = new Rect(area.x, area.y, area.width, FocusColumnHeaderHeight);
            WorkPanel.DrawRowText(header, T("OrderedWork.ScheduleFocus.Remaining", "Remaining after prioritized"));
            if (overflow.Count > 0)
            {
                List<string> names = overflow.Select(id =>
                {
                    WorkTypeDef type = DefDatabase<WorkTypeDef>.GetNamedSilentFail(id);
                    return type != null ? WorkTypePaletteView.DisplayName(type) : id;
                }).ToList();
                TooltipHandler.TipRegion(header, string.Format(
                    T("OrderedWork.ScheduleFocus.OverflowTip", "Stored but ignored ({0} columns): {1}"),
                    OrderedWorkSettings.FocusPriorityColumns, string.Join(", ", names)));
            }
            Rect listRect = new Rect(area.x, header.yMax + UiSpacing.Pad, area.width,
                Mathf.Max(0f, area.yMax - header.yMax - UiSpacing.Pad));
            if (listRect.height <= 0f)
            {
                return;
            }
            if (remaining.Count == 0)
            {
                WorkPanel.DrawRowText(new Rect(listRect.x, listRect.y, listRect.width, 20f), "—");
                return;
            }
            float rowHeight = Mathf.Max(FocusRemainingRowHeight, UiCard.RowHeight(true));
            float gap = UiSpacing.Pad;
            float contentHeight = remaining.Count * (rowHeight + gap);
            UiScrollPane.Draw(listRect, ref detailFocusRemainingScroll, contentHeight, focusRemainingScrollOwner,
                delegate(Rect view)
                {
                    for (int i = 0; i < remaining.Count; i++)
                    {
                        string id = remaining[i];
                        WorkTypeDef? type = DefDatabase<WorkTypeDef>.GetNamedSilentFail(id);
                        Rect row = new Rect(0f, i * (rowHeight + gap), view.width, rowHeight);
                        string name = type != null ? WorkTypePaletteView.DisplayName(type) : id;
                        SkillRecord? skill = WorkTypePaletteView.SafeBestSkill(pawn, type, out Passion passion);
                        string skillLabel = skill != null
                            ? skill.def.label
                            : T("OrderedWork.WorkTypes.SkillFallback", "skill");
                        string level = skill != null ? skill.Level.ToString() : "—";
                        string subLabel = skillLabel + " " + level + " · "
                            + (WorkTypePaletteView.PassionText(passion) ?? "");
                        Color? state = type != null ? (Color?)WorkTypeColorRules.ForPawn(pawn, type) : null;
                        UiCard.Draw(row, name, subLabel, selected: false, icon: null,
                            tooltip: type != null ? FocusWorkTypeTooltip(type) : null,
                            state: state, fill: null, interactive: false);
                        if (type != null)
                        {
                            Widgets.DrawBoxSolid(new Rect(row.x + 2f, row.y + 3f, 3f,
                                Mathf.Max(0f, row.height - 6f)), WorkTypeColorRegistry.GetColor(type));
                        }
                    }
                });
        }

        private void DrawFocusActions(Rect area)
        {
            float y = area.y;
            float line = UiSpacing.ControlHeight;
            DrawFocusBrushPalette(new Rect(area.x, y, area.width, line));
            y += line + UiSpacing.Pad;

            if (UiButtonBar.ButtonEllipsis(new Rect(area.x, y, area.width, line),
                T("OrderedWork.ScheduleFocus.SavePreset", "Save preset")))
            {
                Find.WindowStack.Add(new Dialog_FocusPreset(false, BuildFocusPreset, null,
                    pawn != null ? pawn.LabelShort : null));
            }
            y += line + UiSpacing.Pad;
            if (UiButtonBar.ButtonEllipsis(new Rect(area.x, y, area.width, line),
                T("OrderedWork.ScheduleFocus.LoadPresetButton", "Load preset")))
            {
                Find.WindowStack.Add(new Dialog_FocusPreset(true, null, ApplyFocusPreset));
            }
            y += line + UiSpacing.Pad;
            if (UiButtonBar.ButtonEllipsis(new Rect(area.x, y, area.width, line),
                T("OrderedWork.ScheduleFocus.CopyHour", "Copy hour")))
            {
                CopyFocusHour();
            }
            y += line + UiSpacing.Pad;
            if (UiButtonBar.ButtonEllipsis(new Rect(area.x, y, area.width, line),
                T("OrderedWork.ScheduleFocus.PasteHour", "Paste hour")))
            {
                PasteFocusHour();
            }
            y += line + UiSpacing.Pad;

            if (detailFocusClearAllArmed && Time.realtimeSinceStartup >= detailFocusClearAllUntil)
            {
                detailFocusClearAllArmed = false;
            }
            PawnWorkOrder? focusEntry = DetailEntry();
            bool canClearAll = focusEntry != null && focusEntry.hourFocusOverrides.Count > 0;
            string clearLabel = detailFocusClearAllArmed
                ? T("OrderedWork.ScheduleFocus.ConfirmClearAll", "Confirm clear all")
                : T("OrderedWork.ScheduleFocus.ClearAll", "Clear all");
            string clearTip = detailFocusClearAllArmed
                ? T("OrderedWork.ScheduleFocus.ConfirmClearAllTip",
                    "Click again within 5 seconds to clear every focus override.")
                : T("OrderedWork.ScheduleFocus.ClearAllTip",
                    "Remove all focus overrides for this pawn. Requires confirmation.");
            if (UiButtonBar.ButtonEllipsis(new Rect(area.x, y, area.width, line), clearLabel,
                canClearAll || detailFocusClearAllArmed, clearTip,
                detailFocusClearAllArmed ? UiColors.ConfirmDanger : (Color?)null))
            {
                if (detailFocusClearAllArmed)
                {
                    detailFocusClearAllArmed = false;
                    ClearAllFocus();
                }
                else if (canClearAll)
                {
                    detailFocusClearAllArmed = true;
                    detailFocusClearAllUntil = Time.realtimeSinceStartup + FocusClearAllConfirmSeconds;
                }
            }
        }

        private void DrawFocusBrushPalette(Rect rect)
        {
            List<WorkTypeDef> candidates = FocusCandidates();
            int selectedIndex = -1;
            List<UiPaintSwatch> options = new List<UiPaintSwatch>(candidates.Count);
            for (int i = 0; i < candidates.Count; i++)
            {
                if (string.Equals(candidates[i].defName, detailFocusBrush, StringComparison.Ordinal))
                {
                    selectedIndex = i;
                }
                options.Add(new UiPaintSwatch(WorkTypePaletteView.DisplayName(candidates[i]),
                    WorkTypeColorRegistry.GetColor(candidates[i])));
            }
            Color? swatch = selectedIndex >= 0
                ? WorkTypeColorRegistry.GetColor(candidates[selectedIndex])
                : (Color?)null;
            string label = selectedIndex >= 0
                ? WorkTypePaletteView.DisplayName(candidates[selectedIndex])
                : T("OrderedWork.ScheduleFocus.NoCandidates", "No eligible WorkTypes in this pawn's work list.");
            UiPaintPalette.Draw(rect, swatch, label,
                T("OrderedWork.ScheduleFocus.BrushTip",
                    "Focus brush. Left click or drag over a priority cell to paint this WorkType."),
                options,
                delegate(int index)
                {
                    if (index >= 0 && index < candidates.Count)
                    {
                        detailFocusBrush = candidates[index].defName;
                    }
                });
        }

        private string FocusWorkTypeTooltip(WorkTypeDef type)
        {
            if (type == null)
            {
                return "";
            }
            StringBuilder builder = new StringBuilder();
            builder.Append(WorkTypePaletteView.DisplayName(type));
            if (!string.IsNullOrEmpty(type.description))
            {
                builder.AppendLine().AppendLine(type.description);
            }
            SkillRecord? skill = WorkTypePaletteView.SafeBestSkill(pawn, type, out Passion passion);
            string skillLabel = skill != null
                ? skill.def.label
                : T("OrderedWork.WorkTypes.SkillFallback", "skill");
            string level = skill != null ? skill.Level.ToString() : "—";
            builder.AppendLine();
            builder.Append(T("OrderedWork.ScheduleFocus.Level", "Level")).Append(": ")
                .Append(level).Append(" (").Append(skillLabel).Append(")");
            builder.AppendLine();
            builder.Append(T("OrderedWork.ScheduleFocus.Passion", "Passion")).Append(": ")
                .Append(WorkTypePaletteView.PassionText(passion) ?? "");
            return builder.ToString();
        }
    }
}
