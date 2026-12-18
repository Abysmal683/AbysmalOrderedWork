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
        private const float FocusRemainingRowHeight = UiSpacing.RowHeight;
        private const float FocusActionColumnWidth = 156f;
        private const float FocusClearAllConfirmSeconds = 5f;

        private int detailFocusHour;
        private bool detailFocusInitialized;
        private Vector2 detailFocusRemainingScroll;
        private readonly object focusRemainingScrollOwner = new object();
        private List<string> detailFocusClipboard = new List<string>();
        private PawnWorkOrder? detailFocusEntry;
        private bool detailFocusClearAllArmed;
        private float detailFocusClearAllUntil;
        private readonly UiDragList focusPriorityList = new UiDragList();

        private void ResetFocusEditor()
        {
            detailFocusHour = 0;
            detailFocusInitialized = false;
            detailFocusRemainingScroll = Vector2.zero;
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

        private string FocusInfoText()
        {
            return T("OrderedWork.ScheduleFocus.Info",
                "Focus makes the colonist do the prioritized WorkTypes first during the selected hour, then follow the normal work order. It only changes that hour and never edits the colonist's vanilla work priorities.");
        }

        private void DrawFocusHourRow(Rect content, float y, float labelWidth, float hourWidth)
        {
            EnsureFocusEditor();
            int columns = OrderedWorkSettings.FocusPriorityColumns;
            int currentHour = pawn != null && pawn.Map != null ? GenLocalDate.HourOfDay(pawn.Map) : -1;
            Rect focusLabelRect = new Rect(0f, y, Mathf.Max(0f, labelWidth - UiSpacing.Pad), 26f);
            WorkPanel.DrawRowText(focusLabelRect, T("OrderedWork.ScheduleFocus.Row", "Focus"));
            TooltipHandler.TipRegion(focusLabelRect, FocusInfoText());
            for (int hour = 0; hour < SchedulePreset.SlotCount; hour++)
            {
                Rect cell = new Rect(labelWidth + hour * hourWidth, y, Mathf.Max(1f, hourWidth - 1f), 26f);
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

        private void DrawFocusPrioritiesModule(Rect moduleRect)
        {
            EnsureFocusEditor();
            UiPanel.Draw(moduleRect, UiColors.PanelBody, body =>
            {
                GUI.BeginGroup(body);
                try
                {
                    DrawFocusPrioritiesModuleBody(new Rect(0f, 0f, body.width, body.height));
                }
                finally
                {
                    GUI.EndGroup();
                    Text.Font = GameFont.Small;
                }
            });
        }

        private void DrawFocusRemainingModule(Rect moduleRect)
        {
            EnsureFocusEditor();
            UiPanel.Draw(moduleRect, UiColors.PanelBody, body =>
            {
                GUI.BeginGroup(body);
                try
                {
                    DrawFocusRemainingModuleBody(new Rect(0f, 0f, body.width, body.height));
                }
                finally
                {
                    GUI.EndGroup();
                    Text.Font = GameFont.Small;
                }
            });
        }

        private void DrawFocusPrioritiesModuleBody(Rect content)
        {
            int columns = OrderedWorkSettings.FocusPriorityColumns;
            List<string> stored = GetFocus(detailFocusHour);
            List<string> columnsFocus = HourFocusStack.PriorityColumns(stored, columns);
            Rect header = new Rect(0f, 0f, content.width, ScheduleTabMetrics.FocusHeaderHeight);
            DrawFocusHeader(header);

            float bodyTop = header.yMax + UiSpacing.Pad;
            Rect area = new Rect(0f, bodyTop, content.width, Mathf.Max(0f, content.height - bodyTop));
            UiTable table = new UiTable(area, UiSpacing.Small);
            table.Flex().Add(FocusActionColumnWidth);
            Rect prioritiesRect = table.Column(0);
            Rect actionsRect = table.Column(1);

            DrawFocusPriorities(prioritiesRect, columnsFocus);
            DrawFocusActions(actionsRect);
        }

        private void DrawFocusHeader(Rect header)
        {
            int columns = OrderedWorkSettings.FocusPriorityColumns;
            List<string> columnsFocus = HourFocusStack.PriorityColumns(GetFocus(detailFocusHour), columns);
            int used = 0;
            for (int i = 0; i < columnsFocus.Count; i++)
            {
                if (!string.IsNullOrEmpty(columnsFocus[i]))
                {
                    used++;
                }
            }
            int available = Mathf.Max(0, columns - used);
            string title = T("OrderedWork.ScheduleFocus.Title", "Focus");
            string hourLabel = detailFocusHour.ToString("00") + ":00";
            string info = FocusInfoText();
            // R24 S15: the explanatory text lives in the title tooltip only; the header
            // keeps the hour arrows and the HH:00 label with breathing room.
            Rect titleRect = new Rect(header.x, header.y,
                UiSpacing.FitLabelWidth(Text.CalcSize(title).x, header.width), header.height);
            WorkPanel.DrawRowText(titleRect, title);
            TooltipHandler.TipRegion(titleRect, info);

            float arrowWidth = UiSpacing.ControlHeight;
            float x = titleRect.xMax + UiSpacing.Small;
            float maxHourWidth = Mathf.Max(0f, header.xMax - x - (arrowWidth + UiSpacing.Pad) * 2f);
            float hourWidth = UiSpacing.FitLabelWidth(Text.CalcSize(hourLabel).x, maxHourWidth);
            if (hourWidth <= 0f || x + arrowWidth * 2f + hourWidth + UiSpacing.Pad * 2f > header.xMax + 0.1f)
            {
                return;
            }
            Rect previousRect = new Rect(x, header.y, arrowWidth, header.height);
            if (UiButtonBar.Button(previousRect, "<"))
            {
                StepFocusHour(-1);
            }
            Rect hourRect = new Rect(previousRect.xMax + UiSpacing.Pad, header.y, hourWidth, header.height);
            WorkPanel.DrawCellText(hourRect, hourLabel, TextAnchor.MiddleCenter);
            Rect nextRect = new Rect(hourRect.xMax + UiSpacing.Pad, header.y, arrowWidth, header.height);
            if (UiButtonBar.Button(nextRect, ">"))
            {
                StepFocusHour(1);
            }
            // R24 S18: the priority-slots counter moved into the space freed by the
            // removed info text, at the same text size, with its slot tooltip.
            float counterX = nextRect.xMax + UiSpacing.Small;
            float counterWidth = Mathf.Max(0f, header.xMax - counterX);
            if (counterWidth <= 1f)
            {
                return;
            }
            Rect counterRect = new Rect(counterX, header.y, counterWidth, header.height);
            WorkPanel.DrawRowText(counterRect, used + "/" + columns);
            TooltipHandler.TipRegion(counterRect, string.Format(
                T("OrderedWork.ScheduleFocus.PrioritySlotsTip",
                    "Priority slots: {0} of {1} used · {2} available"),
                used, columns, available));
        }

        private void DrawFocusRemainingModuleBody(Rect content)
        {
            int columns = OrderedWorkSettings.FocusPriorityColumns;
            List<string> stored = GetFocus(detailFocusHour);
            List<string> overflow = HourFocusStack.OverflowFocus(stored, columns);
            List<string> baseOrder = WorkOrderService.GetOrder(pawn) ?? new List<string>();
            List<string> remaining = HourFocusStack.RemainingWorks(baseOrder, stored, columns,
                delegate(string id)
                {
                    WorkTypeDef type = DefDatabase<WorkTypeDef>.GetNamedSilentFail(id);
                    return type != null && !WorkOrderService.IsIncapable(pawn, type);
                });
            DrawFocusRemaining(content, columns, remaining, overflow);
        }

        private void DrawFocusPriorities(Rect area, List<string> columnsFocus)
        {
            Rect header = new Rect(area.x, area.y, area.width, ScheduleTabMetrics.FocusColumnHeaderHeight);
            const float addWidth = 64f;
            Rect addRect = new Rect(area.xMax - addWidth, header.y, addWidth, header.height);
            string title = T("OrderedWork.ScheduleFocus.Priorities", "Priorities");
            int used = 0;
            for (int i = 0; i < columnsFocus.Count; i++)
            {
                if (!string.IsNullOrEmpty(columnsFocus[i]))
                {
                    used++;
                }
            }
            float labelsWidth = Mathf.Max(0f, addRect.x - header.x - UiSpacing.Small);
            Rect titleRect = new Rect(header.x, header.y,
                UiSpacing.FitLabelWidth(Text.CalcSize(title).x, labelsWidth), header.height);
            WorkPanel.DrawRowText(titleRect, title);
            TooltipHandler.TipRegion(new Rect(header.x, header.y, labelsWidth, header.height),
                T("OrderedWork.ScheduleFocus.PrioritiesTip",
                    "Drag rows to reorder priorities · Right click a row to remove focus · Right click an hour cell: clear hour"));
            if (UiButtonBar.ButtonEllipsis(addRect, T("OrderedWork.Work.Add", "Add"), true,
                T("OrderedWork.ScheduleFocus.AddTip", "Add an eligible WorkType to the next priority slot.")))
            {
                ShowFocusWorkTypePicker();
            }

            Rect listRect = new Rect(area.x, header.yMax + UiSpacing.Pad, area.width,
                Mathf.Max(0f, area.yMax - header.yMax - UiSpacing.Pad));
            if (listRect.height <= 0f || used <= 0)
            {
                return;
            }
            focusPriorityList.Draw(
                listRect,
                used,
                delegate(int index, Rect row)
                {
                    string defName = index >= 0 && index < columnsFocus.Count ? columnsFocus[index] : "";
                    if (string.IsNullOrEmpty(defName))
                    {
                        return;
                    }
                    if (!focusPriorityList.IsDragging
                        && Event.current.type == EventType.MouseDown
                        && Event.current.button == 1
                        && Mouse.IsOver(row))
                    {
                        EraseFocusPriority(index);
                        Event.current.Use();
                    }
                    DrawFocusPriorityRowSurface(row, index, defName, false);
                },
                (index, row) => row,
                null,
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
            return FocusRowNumbers.Priority(index) + ". " + name;
        }

        private void DrawFocusPriorityRowSurface(Rect row, int index, string defName, bool preview)
        {
            if (string.IsNullOrEmpty(defName))
            {
                return;
            }
            WorkTypeDef? type = DefDatabase<WorkTypeDef>.GetNamedSilentFail(defName);
            Widgets.DrawBoxSolid(row, type != null
                ? WorkTypeColorRules.CardFill(type)
                : WorkTypeColorRules.CardFill(defName));
            UiBorderStyle style = WorkTypeColorRules.CardStyle(pawn, type);
            bool hovered = !preview && Mouse.IsOver(row);
            UiBorder.Draw(row, style, false, hovered);

            const float handleWidth = UiSpacing.IconMedium;
            const float passionSize = UiSpacing.IconSmall;
            string indexText = FocusRowNumbers.Priority(index).ToString();
            SkillRecord? skill = WorkTypePaletteView.SafeBestSkill(pawn, type, out Passion passion);
            string levelText = skill != null ? skill.Level.ToString() : "—";
            // Measured columns: RimWorld elides a label unless its rect is 13 px wider
            // than the text, so the number and level columns are sized from the text.
            float indexWidth = Mathf.Max(UiSpacing.CompactRowHeight,
                UiSpacing.FitLabelWidth(Text.CalcSize(indexText).x, row.width * 0.25f));
            float levelWidth = Mathf.Max(UiSpacing.ControlHeight,
                UiSpacing.FitLabelWidth(Text.CalcSize(levelText).x, row.width * 0.25f));
            float right = row.xMax - UiSpacing.Pad;
            Rect handle = new Rect(right - handleWidth, row.y, handleWidth, row.height);
            right = handle.x - UiSpacing.Pad;
            Rect levelRect = new Rect(right - levelWidth, row.y, levelWidth, row.height);
            right = levelRect.x - UiSpacing.Pad;
            Rect passionRect = new Rect(right - passionSize,
                row.y + Mathf.Max(0f, (row.height - passionSize) * 0.5f), passionSize, passionSize);
            float left = row.x + UiSpacing.RowPadding;
            // R24 S15: the rows read as a numbered list 1..N (Work tab style).
            Rect indexRect = WorkPanel.RowSlice(row, left, indexWidth);
            left = indexRect.xMax + UiSpacing.Pad;
            Rect nameRect = WorkPanel.RowSlice(row, left,
                Mathf.Max(0f, passionRect.x - UiSpacing.Small - left));

            WorkPanel.DrawRowText(indexRect, indexText);
            WorkPanel.DrawCellText(handle, "≡", TextAnchor.MiddleCenter);
            string label = type != null ? WorkTypePaletteView.DisplayName(type) : defName;
            WorkPanel.DrawRowText(nameRect, label);
            WorkPanel.DrawRowText(levelRect, levelText);
            WorkTypePaletteView.DrawPassionIcon(passionRect, passion);
            if (!preview && hovered)
            {
                string tooltip = string.Format(T("OrderedWork.ScheduleFocus.CellTip",
                        "Priority {0}: {1} · Drag to reorder · Right click: remove"),
                        FocusRowNumbers.Priority(index), label)
                    + "\n" + T("OrderedWork.ScheduleFocus.Passion", "Passion") + ": "
                    + (WorkTypePaletteView.PassionText(passion) ?? "")
                    + " · " + T("OrderedWork.ScheduleFocus.Level", "Level") + ": " + levelText;
                TooltipHandler.TipRegion(row, tooltip);
            }
        }

        private void DrawFocusRemaining(Rect area, int columns, List<string> remaining, List<string> overflow)
        {
            Rect header = new Rect(area.x, area.y, area.width, ScheduleTabMetrics.FocusColumnHeaderHeight);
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
                    columns, string.Join(", ", names)));
            }
            float noticeHeight = overflow.Count > 0 ? UiSpacing.CompactRowHeight + UiSpacing.Pad : 0f;
            Rect listRect = new Rect(area.x, header.yMax + UiSpacing.Pad, area.width,
                Mathf.Max(0f, area.yMax - header.yMax - UiSpacing.Pad - noticeHeight));
            if (listRect.height > 0f)
            {
                if (remaining.Count == 0)
                {
                    WorkPanel.DrawRowText(new Rect(listRect.x, listRect.y, listRect.width, 20f), "—");
                }
                else
                {
                    float rowHeight = FocusRemainingRowHeight;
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
                                DrawFocusRemainingRow(row, FocusRowNumbers.Remaining(columns, i), id, type);
                            }
                        });
                }
            }
            if (overflow.Count > 0)
            {
                List<string> names = overflow.Select(id =>
                {
                    WorkTypeDef type = DefDatabase<WorkTypeDef>.GetNamedSilentFail(id);
                    return type != null ? WorkTypePaletteView.DisplayName(type) : id;
                }).ToList();
                Rect noticeRect = new Rect(area.x, area.yMax - UiSpacing.CompactRowHeight,
                    area.width, UiSpacing.CompactRowHeight);
                Widgets.LabelEllipses(noticeRect,
                    string.Format(T("OrderedWork.ScheduleFocus.Overflow",
                        "{0} stored focus entries beyond the {1} priority columns are ignored until the column count grows."),
                        overflow.Count, columns));
                TooltipHandler.TipRegion(noticeRect,
                    string.Format(T("OrderedWork.ScheduleFocus.OverflowTip", "Stored but ignored ({0} columns): {1}"),
                        columns, string.Join(", ", names)));
            }
        }

        private void DrawFocusRemainingRow(Rect row, int number, string id, WorkTypeDef? type)
        {
            Widgets.DrawBoxSolid(row, type != null
                ? WorkTypeColorRules.CardFill(type)
                : WorkTypeColorRules.CardFill(id));
            bool hovered = Mouse.IsOver(row);
            UiBorder.Draw(row, WorkTypeColorRules.CardStyle(pawn, type), false, hovered);

            // R24 S17: Work tab row distribution (number | name | ... | passion | level),
            // the full available width for the name (elides only when it truly runs out),
            // only the skill level (no skill name) and a richer hover tooltip.
            string numberText = number.ToString();
            SkillRecord? skill = WorkTypePaletteView.SafeBestSkill(pawn, type, out Passion passion);
            string levelText = skill != null ? skill.Level.ToString() : "—";
            float indexWidth = Mathf.Max(UiSpacing.CompactRowHeight,
                UiSpacing.FitLabelWidth(Text.CalcSize(numberText).x, row.width * 0.25f));
            float levelWidth = Mathf.Max(UiSpacing.ControlHeight,
                UiSpacing.FitLabelWidth(Text.CalcSize(levelText).x, row.width * 0.25f));
            float right = row.xMax - UiSpacing.RowPadding;
            Rect levelRect = WorkPanel.RowSlice(row, right - levelWidth, levelWidth);
            right = levelRect.x - UiSpacing.Pad;
            Rect passionRect = new Rect(right - UiSpacing.IconSmall,
                row.y + Mathf.Max(0f, (row.height - UiSpacing.IconSmall) * 0.5f),
                UiSpacing.IconSmall, UiSpacing.IconSmall);
            float left = row.x + UiSpacing.RowPadding;
            Rect indexRect = WorkPanel.RowSlice(row, left, indexWidth);
            left = indexRect.xMax + UiSpacing.Pad;
            Rect nameRect = WorkPanel.RowSlice(row, left,
                Mathf.Max(0f, passionRect.x - UiSpacing.Small - left));

            WorkPanel.DrawRowText(indexRect, numberText);
            WorkPanel.DrawRowText(nameRect, type != null ? WorkTypePaletteView.DisplayName(type) : id);
            WorkTypePaletteView.DrawPassionIcon(passionRect, passion);
            WorkPanel.DrawRowText(levelRect, levelText);
            if (hovered)
            {
                TooltipHandler.TipRegion(row, type != null ? FocusWorkTypeTooltip(type, number) : id);
            }
        }

        private void DrawFocusActions(Rect area)
        {
            float y = area.y;
            float line = UiSpacing.ControlHeight;

            bool canClearHour = GetFocus(detailFocusHour).Count > 0;
            if (UiButtonBar.ButtonEllipsis(new Rect(area.x, y, area.width, line),
                T("OrderedWork.ScheduleFocus.ClearHour", "Clear hour"), canClearHour,
                T("OrderedWork.ScheduleFocus.ClearHourTip",
                    "Clear all focus for the selected hour (same as right-clicking its hour cell).")))
            {
                ClearFocusHour(detailFocusHour);
            }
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
            // R24 S16: one clipboard button with a FloatMenu (same pattern as the Work tab).
            if (UiButtonBar.ButtonEllipsis(new Rect(area.x, y, area.width, line),
                T("OrderedWork.ScheduleFocus.Clipboard", "Clipboard"), true,
                T("OrderedWork.ScheduleFocus.ClipboardTip",
                    "Copy or paste the selected hour's focus.")))
            {
                OpenFocusClipboardMenu();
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

        private void OpenFocusClipboardMenu()
        {
            List<FloatMenuOption> options = new List<FloatMenuOption>
            {
                new FloatMenuOption(T("OrderedWork.ScheduleFocus.CopyHour", "Copy hour"),
                    delegate { CopyFocusHour(); }),
                new FloatMenuOption(T("OrderedWork.ScheduleFocus.PasteHour", "Paste hour"),
                    delegate { PasteFocusHour(); })
            };
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private string FocusWorkTypeTooltip(WorkTypeDef type)
        {
            return FocusWorkTypeTooltip(type, 0);
        }

        private string FocusWorkTypeTooltip(WorkTypeDef type, int position)
        {
            if (type == null)
            {
                return "";
            }
            StringBuilder builder = new StringBuilder();
            // R24 S17: the remaining rows show the numbered order position in the tooltip.
            if (position > 0)
            {
                builder.Append(position).Append(". ");
            }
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
            builder.AppendLine();
            // R24 S17: richer tooltip: every relevant skill with its level and passion.
            if (type.relevantSkills != null && type.relevantSkills.Count > 1
                && pawn != null && pawn.skills != null)
            {
                builder.AppendLine(T("OrderedWork.WorkTypes.SkillsLabel", "Skills:"));
                for (int i = 0; i < type.relevantSkills.Count; i++)
                {
                    SkillDef? skillDef = type.relevantSkills[i];
                    if (skillDef == null)
                    {
                        continue;
                    }
                    SkillRecord? record = pawn.skills.GetSkill(skillDef);
                    if (record == null)
                    {
                        continue;
                    }
                    builder.AppendLine("- " + record.def.label + " " + record.Level + " ("
                        + (WorkTypePaletteView.PassionText(record.passion) ?? "") + ")");
                }
            }
            builder.AppendLine(T("OrderedWork.Palette.WorkGivers", "Work givers:"));
            List<WorkGiverDef> givers = DefDatabase<WorkGiverDef>.AllDefsListForReading
                .Where(g => g != null && g.workType == type)
                .OrderByDescending(g => g.priorityInType)
                .ToList();
            if (givers.Count == 0)
            {
                builder.AppendLine(T("OrderedWork.Palette.NoneShort", "- none"));
            }
            else
            {
                for (int i = 0; i < givers.Count; i++)
                {
                    builder.AppendLine("- " + givers[i].defName);
                }
            }
            return builder.ToString();
        }
    }
}
