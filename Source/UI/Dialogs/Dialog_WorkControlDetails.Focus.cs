using System;
using System.Collections.Generic;
using System.Linq;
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
        private const float FocusColumnHeaderHeight = 20f;
        private const float FocusBodyHeight = 96f;
        private const float FocusRemainingRowHeight = 20f;
        private const float FocusBrushWidth = 210f;

        private int detailFocusHour;
        private bool detailFocusInitialized;
        private Vector2 detailFocusVisibleScroll;
        private Vector2 detailFocusRemainingScroll;
        private List<string> detailFocusClipboard = new List<string>();
        private PawnWorkOrder? detailFocusEntry;
        private string? detailFocusBrush;
        private readonly UiPaintGesture focusPaint = new UiPaintGesture("focus-paint");

        private void ResetFocusEditor()
        {
            detailFocusHour = 0;
            detailFocusInitialized = false;
            detailFocusVisibleScroll = Vector2.zero;
            detailFocusRemainingScroll = Vector2.zero;
            detailFocusBrush = null;
            detailFocusEntry = null;
            focusPaint.Reset();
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

        private void DrawFocusSection(Rect content, float y, float hourWidth)
        {
            EnsureFocusEditor();
            DrawFocusHourRow(content, y, hourWidth);
            y += 38f;
            DrawFocusEditor(content, y);
        }

        private void DrawFocusHourRow(Rect content, float y, float hourWidth)
        {
            int columns = OrderedWorkSettings.FocusPriorityColumns;
            Widgets.Label(new Rect(0f, y, 72f, 30f), T("OrderedWork.ScheduleFocus.Row", "Focus"));
            for (int hour = 0; hour < SchedulePreset.SlotCount; hour++)
            {
                Rect cell = new Rect(76f + hour * hourWidth, y, hourWidth - 1f, 30f);
                List<string> focus = HourFocusStack.NormalizeFocus(GetFocus(hour), columns);
                Color color = focus.Count > 0 && !string.IsNullOrEmpty(focus[0])
                    ? WorkTypeColorRegistry.HashColor(focus[0])
                    : UiColors.EmptyColumn;
                if (hour == detailFocusHour)
                {
                    color = new Color(color.r * 1.25f, color.g * 1.25f, color.b * 1.25f, 1f);
                }
                Widgets.DrawBoxSolid(cell, color);
                if (hour == detailFocusHour)
                {
                    Widgets.DrawBoxSolid(new Rect(cell.x, cell.y, cell.width, UiSpacing.Micro), new Color(1f, 0.85f, 0.35f, 1f));
                    Widgets.DrawBoxSolid(new Rect(cell.x, cell.yMax - UiSpacing.Micro, cell.width, UiSpacing.Micro), new Color(1f, 0.85f, 0.35f, 1f));
                }

                if (focus.Count > 0)
                {
                    Text.Font = GameFont.Tiny;
                    Text.Anchor = TextAnchor.MiddleCenter;
                    Widgets.Label(cell, focus.Count.ToString());
                    Text.Anchor = TextAnchor.UpperLeft;
                    Text.Font = GameFont.Small;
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

        private void DrawFocusEditor(Rect content, float y)
        {
            float width = content.width;
            focusPaint.PollReleased();
            if (Event.current != null && Event.current.type == EventType.MouseUp)
            {
                focusPaint.End();
            }
            EnsureFocusBrush();
            int columns = OrderedWorkSettings.FocusPriorityColumns;
            List<string> stored = GetFocus(detailFocusHour);
            List<string> columnsFocus = HourFocusStack.PriorityColumns(stored, columns);
            List<string> overflow = HourFocusStack.OverflowFocus(stored, columns);

            Rect header = new Rect(0f, y, width, 26f);
            Widgets.Label(new Rect(header.x, header.y, 180f, header.height),
                T("OrderedWork.ScheduleFocus.Title", "Focus") + " "
                + detailFocusHour.ToString("00") + ":00");
            if (UiButtonBar.Button(new Rect(header.xMax - 278f, header.y, 28f, header.height), "<"))
            {
                StepFocusHour(-1);
            }
            if (UiButtonBar.Button(new Rect(header.xMax - 246f, header.y, 28f, header.height), ">"))
            {
                StepFocusHour(1);
            }
            if (UiButtonBar.Button(new Rect(header.xMax - 210f, header.y, 96f, header.height),
                T("OrderedWork.ScheduleFocus.CopyHour", "Copy hour")))
            {
                CopyFocusHour();
            }
            if (UiButtonBar.Button(new Rect(header.xMax - 110f, header.y, 96f, header.height),
                T("OrderedWork.ScheduleFocus.PasteHour", "Paste hour")))
            {
                PasteFocusHour();
            }
            y += 32f;

            Rect brushRect = new Rect(0f, y, FocusBrushWidth, 24f);
            DrawFocusBrushPalette(brushRect);
            Widgets.LabelEllipses(
                new Rect(brushRect.xMax + UiSpacing.Small, y,
                    Mathf.Max(0f, width - brushRect.width - UiSpacing.Small), 24f),
                T("OrderedWork.ScheduleFocus.PaintHint",
                    "Left click: paint priority · Right click: remove focus · Right click an hour cell: clear hour"));
            y += 28f;

            const float gap = UiSpacing.Pad;
            float columnWidth = Mathf.Clamp((width * 0.58f - columns * gap) / columns, 64f, 140f);
            for (int i = 0; i < columns; i++)
            {
                Rect column = new Rect(i * (columnWidth + gap), y, columnWidth, FocusBodyHeight);
                DrawFocusPriorityColumn(column, i, columnsFocus[i]);
            }
            float columnsTotal = columns * (columnWidth + gap);
            Rect remainingRect = new Rect(columnsTotal + UiSpacing.Pad, y,
                Mathf.Max(120f, width - columnsTotal - UiSpacing.Pad), FocusBodyHeight);
            List<string> baseOrder = WorkOrderService.GetOrder(pawn) ?? new List<string>();
            List<string> remaining = HourFocusStack.RemainingWorks(baseOrder, stored, columns,
                delegate(string id)
                {
                    WorkTypeDef type = DefDatabase<WorkTypeDef>.GetNamedSilentFail(id);
                    return type != null && !WorkOrderService.IsIncapable(pawn, type);
                });
            DrawFocusRemaining(remainingRect, remaining, overflow);
            y += FocusBodyHeight + UiSpacing.Small;

            if (overflow.Count > 0)
            {
                Widgets.LabelEllipses(new Rect(0f, y, width, UiSpacing.ControlHeight),
                    string.Format(T("OrderedWork.ScheduleFocus.Overflow",
                        "{0} stored focus entries beyond the {1} priority columns are ignored until the column count grows."),
                        overflow.Count, columns));
                y += UiSpacing.ControlHeight + UiSpacing.Pad;
            }

            if (UiButtonBar.Button(new Rect(0f, y, 132f, 24f),
                T("OrderedWork.ScheduleFocus.SavePreset", "Save preset")))
            {
                Find.WindowStack.Add(new Dialog_FocusPreset(false, BuildFocusPreset, null,
                    pawn != null ? pawn.LabelShort : null));
            }
            if (UiButtonBar.Button(new Rect(138f, y, 132f, 24f),
                T("OrderedWork.ScheduleFocus.LoadPresetButton", "Load preset")))
            {
                Find.WindowStack.Add(new Dialog_FocusPreset(true, null, ApplyFocusPreset));
            }
            PawnWorkOrder? focusEntry = DetailEntry();
            bool canClearAll = focusEntry != null && focusEntry.hourFocusOverrides.Count > 0;
            if (UiButtonBar.Button(new Rect(276f, y, 132f, 24f),
                T("OrderedWork.ScheduleFocus.ClearAll", "Clear all"), canClearAll))
            {
                ClearAllFocus();
            }
            y += 30f;

            Widgets.Label(new Rect(0f, y, width, 20f),
                T("OrderedWork.ScheduleFocus.Visible", "Visible: how this hour reads"));
            y += 20f;
            DrawVisibleFocusStrip(content, y);
        }

        private void DrawFocusPriorityColumn(Rect column, int index, string defName)
        {
            bool filled = !string.IsNullOrEmpty(defName);
            WorkTypeDef? type = filled ? DefDatabase<WorkTypeDef>.GetNamedSilentFail(defName) : null;
            Color color = type != null
                ? WorkTypeColorRegistry.GetColor(type)
                : (filled ? WorkTypeColorRegistry.HashColor(defName) : UiColors.EmptyColumn);

            Rect header = new Rect(column.x, column.y, column.width, FocusColumnHeaderHeight);
            Widgets.DrawBoxSolid(header, new Color(color.r * 0.85f, color.g * 0.85f, color.b * 0.85f, 0.95f));
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleCenter;
            Widgets.Label(header, (index + 1).ToString());
            Text.Anchor = TextAnchor.UpperLeft;
            Text.Font = GameFont.Small;

            Rect cell = new Rect(column.x, column.y + FocusColumnHeaderHeight + UiSpacing.Micro,
                column.width, Mathf.Max(0f, column.height - FocusColumnHeaderHeight - UiSpacing.Micro));
            string label;
            string? subLabel = null;
            string tooltip;
            if (filled)
            {
                Passion passion;
                SkillRecord? skill = WorkTypePaletteView.SafeBestSkill(pawn, type, out passion);
                label = type != null ? WorkTypePaletteView.DisplayName(type) : defName;
                string level = skill != null ? skill.Level.ToString() : "—";
                subLabel = string.Format(T("OrderedWork.ScheduleFocus.LevelShort", "N{0}"), level)
                    + " · " + WorkTypePaletteView.PassionText(passion);
                tooltip = string.Format(T("OrderedWork.ScheduleFocus.CellTip",
                        "Priority {0}: {1}\nLeft click: paint the selected brush here · Right click: remove"),
                        index + 1, label)
                    + "\n" + T("OrderedWork.ScheduleFocus.Passion", "Passion") + ": "
                    + WorkTypePaletteView.PassionText(passion) + " · "
                    + T("OrderedWork.ScheduleFocus.Level", "Level") + ": " + level;
            }
            else
            {
                label = "—";
                tooltip = string.Format(T("OrderedWork.ScheduleFocus.CellEmptyTip",
                    "Priority {0}: empty\nLeft click: paint the selected brush here"), index + 1);
            }
            UiCard.Draw(cell, label, subLabel, selected: false, icon: null, tooltip: tooltip,
                state: filled ? color : (Color?)null, fill: null, interactive: false);
            focusPaint.HandleCell(cell, index, delegate(int cellIndex, bool erase)
            {
                PaintFocusPriority(cellIndex, erase);
            });
        }

        private void DrawFocusRemaining(Rect area, List<string> remaining, List<string> overflow)
        {
            Widgets.DrawBoxSolid(area, UiColors.PanelBody);
            UiBorder.Draw(area, false, false);
            Rect header = new Rect(area.x + UiSpacing.Pad, area.y + UiSpacing.Pad,
                Mathf.Max(0f, area.width - UiSpacing.Pad * 2f), 18f);
            Widgets.LabelEllipses(header, T("OrderedWork.ScheduleFocus.Remaining", "Remaining after prioritized"));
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
            Rect listRect = new Rect(area.x + UiSpacing.Pad, header.yMax + UiSpacing.Micro,
                Mathf.Max(0f, area.width - UiSpacing.Pad * 2f),
                Mathf.Max(0f, area.yMax - header.yMax - UiSpacing.Pad - UiSpacing.Micro));
            if (remaining.Count == 0 || listRect.height <= 0f)
            {
                Widgets.Label(new Rect(listRect.x, listRect.y, listRect.width, FocusRemainingRowHeight), "—");
                return;
            }
            Rect view = new Rect(0f, 0f, Mathf.Max(0f, listRect.width - UiSpacing.MediumLarge),
                remaining.Count * FocusRemainingRowHeight);
            Widgets.BeginScrollView(listRect, ref detailFocusRemainingScroll, view);
            try
            {
                for (int i = 0; i < remaining.Count; i++)
                {
                    string id = remaining[i];
                    WorkTypeDef type = DefDatabase<WorkTypeDef>.GetNamedSilentFail(id);
                    Rect row = new Rect(0f, i * FocusRemainingRowHeight, view.width,
                        FocusRemainingRowHeight - UiSpacing.Micro);
                    Color color = type != null ? WorkTypeColorRegistry.GetColor(type) : UiColors.EmptyColumn;
                    Widgets.DrawBoxSolid(new Rect(row.x, row.y, UiSpacing.Pad, row.height), color);
                    Widgets.LabelEllipses(new Rect(row.x + UiSpacing.Small, row.y,
                            Mathf.Max(0f, row.width - UiSpacing.Small), row.height),
                        type != null ? WorkTypePaletteView.DisplayName(type) : id);
                }
            }
            finally
            {
                Widgets.EndScrollView();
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

        private void DrawVisibleFocusStrip(Rect content, float y)
        {
            List<string> baseOrder = WorkOrderService.GetOrder(pawn) ?? new List<string>();
            List<string> focus = HourFocusStack.NormalizeFocus(
                GetFocus(detailFocusHour), OrderedWorkSettings.FocusPriorityColumns);
            List<string> effective = HourFocusStack.BuildEffectiveOrder(
                baseOrder,
                focus,
                delegate(string id)
                {
                    WorkTypeDef type = DefDatabase<WorkTypeDef>.GetNamedSilentFail(id);
                    return type != null && !WorkOrderService.IsIncapable(pawn, type);
                });

            if (effective.Count == 0)
            {
                Widgets.Label(new Rect(0f, y, content.width, 24f), "—");
                return;
            }

            const float gap = UiSpacing.Pad;
            float chipWidth = Mathf.Max(80f, (content.width - gap * UiSpacing.Pad) / UiSpacing.Pad);
            float total = effective.Count * (chipWidth + gap);
            Rect viewport = new Rect(0f, y, content.width, 42f);
            Rect view = new Rect(0f, 0f, total, 26f);
            Widgets.BeginScrollView(viewport, ref detailFocusVisibleScroll, view);
            try
            {
                for (int i = 0; i < effective.Count; i++)
                {
                    string id = effective[i];
                    WorkTypeDef type = DefDatabase<WorkTypeDef>.GetNamedSilentFail(id);
                    Rect chip = new Rect(i * (chipWidth + gap), 0f, chipWidth, 24f);
                    Color color = type != null ? WorkTypeColorRegistry.GetColor(type) : UiColors.EmptyColumn;
                    Widgets.DrawBoxSolid(chip, new Color(color.r, color.g, color.b, 0.80f));
                    string name = type != null ? WorkTypePaletteView.DisplayName(type) : id;
                    Widgets.LabelEllipses(new Rect(chip.x + UiSpacing.Pad, chip.y, chip.width - UiSpacing.Medium, chip.height), (i + 1) + " " + name);
                    TooltipHandler.TipRegion(chip, (i + 1) + ". " + name);
                }
            }
            finally
            {
                Widgets.EndScrollView();
            }
        }
    }
}
