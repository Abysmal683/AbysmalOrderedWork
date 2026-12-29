using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.Config;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Data;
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
            return T("AbysmalOrderedWork.ScheduleFocus.Info",
                "Focus makes the colonist do the prioritized WorkTypes first during the selected hour, then follow the normal work order. It only changes that hour and never edits the colonist's vanilla work priorities.");
        }

        private void DrawFocusHourRow(Rect content, float y, float labelWidth, float hourWidth)
        {
            EnsureFocusEditor();
            int columns = AbysmalOrderedWorkSettings.FocusPriorityColumns;
            int currentHour = pawn != null && pawn.Map != null ? GenLocalDate.HourOfDay(pawn.Map) : -1;
            Rect focusLabelRect = new Rect(0f, y, Mathf.Max(0f, labelWidth - UiSpacing.Pad), 26f);
            WorkPanel.DrawRowText(focusLabelRect, T("AbysmalOrderedWork.ScheduleFocus.Row", "Focus"));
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
            int columns = AbysmalOrderedWorkSettings.FocusPriorityColumns;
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
            int columns = AbysmalOrderedWorkSettings.FocusPriorityColumns;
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
            string title = T("AbysmalOrderedWork.ScheduleFocus.Title", "Focus");
            string hourLabel = detailFocusHour.ToString("00") + ":00";
            string info = FocusInfoText();
            // R24 S15: the explanatory text lives in the title tooltip only; the header
            // keeps the hour arrows and the HH:00 label with breathing room.
            Rect titleRect = new Rect(header.x, header.y,
                UiSpacing.FitLabelWidth(WorkPanel.MeasureBoldWidth(title), header.width), header.height);
            WorkPanel.DrawBoldRowText(titleRect, title);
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
            // R26 S24: one priority-slots label only; the separate used/columns
            // counter is gone (the label shows available/total slots).
            string slots = string.Format(
                T("AbysmalOrderedWork.ScheduleFocus.AvailableSlots", "{0}/{1} available slots"), available, columns);
            WorkPanel.DrawRowText(counterRect, slots);
            TooltipHandler.TipRegion(counterRect, string.Format(
                T("AbysmalOrderedWork.ScheduleFocus.PrioritySlotsTip",
                    "Priority slots: {0} of {1} used · {2} available"),
                used, columns, available));
        }

        private void DrawFocusRemainingModuleBody(Rect content)
        {
            int columns = AbysmalOrderedWorkSettings.FocusPriorityColumns;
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

        private void DrawFocusActions(Rect area)
        {
            float y = area.y;
            float line = UiSpacing.ControlHeight;

            // R25 S21: Add work is the first action button, sized to the action column.
            if (UiButtonBar.ButtonEllipsis(new Rect(area.x, y, area.width, line),
                T("AbysmalOrderedWork.ScheduleFocus.AddWork", "Add work"), true,
                T("AbysmalOrderedWork.ScheduleFocus.AddTip", "Add an eligible WorkType to the next priority slot.")))
            {
                ShowFocusWorkTypePicker();
            }
            y += line + UiSpacing.Pad;

            bool canClearHour = GetFocus(detailFocusHour).Count > 0;
            if (UiButtonBar.ButtonEllipsis(new Rect(area.x, y, area.width, line),
                T("AbysmalOrderedWork.ScheduleFocus.ClearHour", "Clear hour"), canClearHour,
                T("AbysmalOrderedWork.ScheduleFocus.ClearHourTip",
                    "Clear all focus for the selected hour (same as right-clicking its hour cell).")))
            {
                ClearFocusHour(detailFocusHour);
            }
            y += line + UiSpacing.Pad;

            if (UiButtonBar.ButtonEllipsis(new Rect(area.x, y, area.width, line),
                T("AbysmalOrderedWork.ScheduleFocus.SavePreset", "Save preset")))
            {
                Find.WindowStack.Add(new Dialog_FocusPreset(false, BuildFocusPreset, null,
                    pawn != null ? pawn.LabelShort : null));
            }
            y += line + UiSpacing.Pad;
            if (UiButtonBar.ButtonEllipsis(new Rect(area.x, y, area.width, line),
                T("AbysmalOrderedWork.ScheduleFocus.LoadPresetButton", "Load preset")))
            {
                Find.WindowStack.Add(new Dialog_FocusPreset(true, null, ApplyFocusPreset));
            }
            y += line + UiSpacing.Pad;
            // R24 S16: one clipboard button with a FloatMenu (same pattern as the Work tab).
            if (UiButtonBar.ButtonEllipsis(new Rect(area.x, y, area.width, line),
                T("AbysmalOrderedWork.ScheduleFocus.Clipboard", "Clipboard"), true,
                T("AbysmalOrderedWork.ScheduleFocus.ClipboardTip",
                    "Copy or replace the selected hour's focus.")))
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
                ? T("AbysmalOrderedWork.ScheduleFocus.ConfirmClearAll", "Confirm clear all")
                : T("AbysmalOrderedWork.ScheduleFocus.ClearAll", "Clear all");
            string clearTip = detailFocusClearAllArmed
                ? T("AbysmalOrderedWork.ScheduleFocus.ConfirmClearAllTip",
                    "Click again within 5 seconds to clear every focus override.")
                : T("AbysmalOrderedWork.ScheduleFocus.ClearAllTip",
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
                new FloatMenuOption(T("AbysmalOrderedWork.ScheduleFocus.CopyHour", "Copy hour"),
                    delegate { CopyFocusHour(); }),
                new FloatMenuOption(T("AbysmalOrderedWork.ScheduleFocus.PasteHour", "Replace hour"),
                    delegate { PasteFocusHour(); })
            };
            Find.WindowStack.Add(new FloatMenu(options));
        }
    }
}
