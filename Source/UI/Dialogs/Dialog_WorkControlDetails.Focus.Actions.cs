using System;
using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.Config;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Data;
using AbysmalOrderedWork.Services;
using RimWorld;
using Verse;

namespace AbysmalOrderedWork.UI
{
    public partial class Dialog_WorkControlDetails
    {
        private List<WorkTypeDef> FocusCandidates()
        {
            List<WorkTypeDef> result = new List<WorkTypeDef>();
            List<string> order = WorkOrderService.GetOrder(pawn) ?? new List<string>();
            for (int i = 0; i < order.Count; i++)
            {
                WorkTypeDef type = DefDatabase<WorkTypeDef>.GetNamedSilentFail(order[i]);
                if (type != null && !WorkOrderService.IsIncapable(pawn, type))
                {
                    result.Add(type);
                }
            }
            return result;
        }

        /// <summary>
        /// Right-click eraser for one priority slot of the selected hour (R24 S15: the
        /// WorkType brush button and its paint path are gone). The change is written
        /// straight to the pawn's hour focus override (no apply button) and never
        /// touches the colonist's vanilla work list.
        /// </summary>
        private void EraseFocusPriority(int index)
        {
            int columns = AbysmalOrderedWorkSettings.FocusPriorityColumns;
            List<string> focus = GetFocus(detailFocusHour);
            List<string> next = HourFocusStack.ErasePriority(focus, index, columns);
            if (next.SequenceEqual(focus, StringComparer.Ordinal))
            {
                return;
            }
            SetFocus(detailFocusHour, next);
        }

        private void MoveFocusPriority(int from, int to)
        {
            int columns = AbysmalOrderedWorkSettings.FocusPriorityColumns;
            List<string> focus = GetFocus(detailFocusHour);
            List<string> next = HourFocusStack.MovePriority(focus, from, to, columns);
            if (next.SequenceEqual(focus, StringComparer.Ordinal))
            {
                return;
            }
            SetFocus(detailFocusHour, next);
        }

        private void AddFocusPriority(string defName)
        {
            int columns = AbysmalOrderedWorkSettings.FocusPriorityColumns;
            List<string> focus = GetFocus(detailFocusHour);
            List<string> next = HourFocusStack.AddPriority(focus, defName, columns);
            if (next.SequenceEqual(focus, StringComparer.Ordinal))
            {
                int used = HourFocusStack.PriorityColumns(focus, columns)
                    .Count(id => !string.IsNullOrEmpty(id));
                if (used >= columns)
                {
                    Messages.Message(T("AbysmalOrderedWork.ScheduleFocus.PriorityFull",
                        "All priority slots are full. Remove one or raise the priority column count in Settings."),
                        MessageTypeDefOf.RejectInput, false);
                }
                return;
            }
            SetFocus(detailFocusHour, next);
        }

        private void ShowFocusWorkTypePicker()
        {
            int columns = AbysmalOrderedWorkSettings.FocusPriorityColumns;
            HashSet<string> applied = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in HourFocusStack.PriorityColumns(GetFocus(detailFocusHour), columns))
            {
                if (!string.IsNullOrEmpty(id))
                {
                    applied.Add(id);
                }
            }
            List<WorkTypeDef> candidates = FocusCandidates()
                .Where(type => !applied.Contains(type.defName))
                .ToList();
            if (candidates.Count == 0)
            {
                string message = HourFocusStack.PriorityColumns(GetFocus(detailFocusHour), columns)
                    .Count(id => !string.IsNullOrEmpty(id)) >= columns
                    ? T("AbysmalOrderedWork.ScheduleFocus.PriorityFull",
                        "All priority slots are full. Remove one or raise the priority column count in Settings.")
                    : T("AbysmalOrderedWork.ScheduleFocus.NoCandidates", "No eligible WorkTypes in this pawn's work list.");
                Messages.Message(message, MessageTypeDefOf.RejectInput, false);
                return;
            }
            Find.WindowStack.Add(new WorkPanelAddTypeWindow(
                T("AbysmalOrderedWork.ScheduleFocus.PickWorkType", "Add priority WorkType"),
                candidates,
                FocusAddRowLabel,
                FocusAddRowPassion,
                FocusWorkTypeTooltip,
                delegate(WorkTypeDef workType)
                {
                    if (workType != null)
                    {
                        AddFocusPriority(workType.defName);
                    }
                }));
        }

        private string FocusAddRowLabel(WorkTypeDef workType)
        {
            if (workType == null)
            {
                return "";
            }
            string name = !string.IsNullOrEmpty(workType.labelShort)
                ? workType.labelShort
                : WorkTypePaletteView.DisplayName(workType);
            SkillRecord? skill = WorkTypePaletteView.SafeBestSkill(pawn, workType, out _);
            if (skill == null)
            {
                return name;
            }
            string skillLabel = skill.def.label;
            return name + " · " + skillLabel + " " + skill.Level;
        }

        private Passion FocusAddRowPassion(WorkTypeDef workType)
        {
            WorkTypePaletteView.SafeBestSkill(pawn, workType, out Passion passion);
            return passion;
        }

        private void ClearFocusHour(int hour)
        {
            List<string> focus = GetFocus(hour);
            if (focus.Count == 0)
            {
                Messages.Message(T("AbysmalOrderedWork.ScheduleFocus.NothingToClear",
                    "Nothing to clear in this hour."), MessageTypeDefOf.RejectInput, false);
                return;
            }
            List<string> names = focus.Select(id =>
            {
                WorkTypeDef type = DefDatabase<WorkTypeDef>.GetNamedSilentFail(id);
                return type != null ? WorkTypePaletteView.DisplayName(type) : id;
            }).ToList();
            SetFocus(hour, new List<string>());
            Messages.Message(T("AbysmalOrderedWork.ScheduleFocus.ClearedHour", "Hour cleared: ")
                + hour.ToString("00") + ":00 · " + names.Count + " · " + string.Join(", ", names),
                MessageTypeDefOf.TaskCompletion, false);
        }

        private void ClearAllFocus()
        {
            PawnWorkOrder? entry = DetailEntry();
            if (entry == null || entry.hourFocusOverrides.Count == 0)
            {
                Messages.Message(T("AbysmalOrderedWork.ScheduleFocus.NothingToClear",
                    "Nothing to clear in this hour."), MessageTypeDefOf.RejectInput, false);
                return;
            }
            int hours = entry.hourFocusOverrides.Count;
            int entries = entry.hourFocusOverrides.Sum(v => v.workTypeDefNames != null ? v.workTypeDefNames.Count : 0);
            entry.hourFocusOverrides.Clear();
            detailFocusClearAllArmed = false;
            Messages.Message(T("AbysmalOrderedWork.ScheduleFocus.ClearedAll", "All focus cleared: ")
                + string.Format(T("AbysmalOrderedWork.ScheduleFocus.ClearedAllFormat", "{0} hours, {1} entries"), hours, entries),
                MessageTypeDefOf.TaskCompletion, false);
        }

        private void StepFocusHour(int delta)
        {
            detailFocusHour = (detailFocusHour + delta + SchedulePreset.SlotCount) % SchedulePreset.SlotCount;
        }

        private void CopyFocusHour()
        {
            List<string> current = GetFocus(detailFocusHour);
            if (current.Count == 0)
            {
                Messages.Message(T("AbysmalOrderedWork.ScheduleFocus.CopyEmpty",
                    "No focus to copy in this hour."), MessageTypeDefOf.RejectInput, false);
                return;
            }
            detailFocusClipboard = new List<string>(current);
            Messages.Message(T("AbysmalOrderedWork.ScheduleFocus.Copied", "Hour copied: ")
                + detailFocusHour.ToString("00") + ":00", MessageTypeDefOf.TaskCompletion, false);
        }

        private void PasteFocusHour()
        {
            if (detailFocusClipboard == null || detailFocusClipboard.Count == 0)
            {
                Messages.Message(T("AbysmalOrderedWork.ScheduleFocus.ClipboardEmpty",
                    "No copied hour focus."), MessageTypeDefOf.RejectInput, false);
                return;
            }

            List<string> baseOrder = WorkOrderService.GetOrder(pawn) ?? new List<string>();
            HashSet<string> eligible = new HashSet<string>(baseOrder, StringComparer.Ordinal);
            List<string> valid = new List<string>();
            int omitted = 0;
            foreach (string id in detailFocusClipboard)
            {
                WorkTypeDef type = DefDatabase<WorkTypeDef>.GetNamedSilentFail(id);
                if (!eligible.Contains(id) || type == null || WorkOrderService.IsIncapable(pawn, type))
                {
                    omitted++;
                    continue;
                }
                valid.Add(id);
            }

            if (valid.Count == 0)
            {
                Messages.Message(T("AbysmalOrderedWork.ScheduleFocus.PasteCancelled",
                    "Nothing replaced: no copied WorkType is valid for this pawn."), MessageTypeDefOf.RejectInput, false);
                return;
            }

            SetFocus(detailFocusHour, valid);
            string message = T("AbysmalOrderedWork.ScheduleFocus.Pasted", "Hour replaced: ")
                + detailFocusHour.ToString("00") + ":00";
            if (omitted > 0)
            {
                message += " · " + T("AbysmalOrderedWork.ScheduleFocus.Omitted", "omitted: ") + omitted;
            }
            Messages.Message(message, MessageTypeDefOf.TaskCompletion, false);
        }

        /// <summary>Stored focus for one hour, normalized to the storage cap (up to 8).</summary>
        private List<string> GetFocus(int hour)
        {
            PawnWorkOrder? entry = DetailEntry();
            if (entry == null || entry.hourFocusOverrides == null)
            {
                return new List<string>();
            }
            PawnHourFocusOverride value = entry.hourFocusOverrides.FirstOrDefault(v => v != null && v.hour == hour);
            return value != null ? HourFocusStack.NormalizeFocus(value.workTypeDefNames) : new List<string>();
        }

        private void SetFocus(int hour, List<string> focus)
        {
            PawnWorkOrder? entry = DetailEntry();
            if (entry == null)
            {
                return;
            }
            List<string> normalized = HourFocusStack.NormalizeFocus(focus);
            PawnHourFocusOverride value = entry.hourFocusOverrides.FirstOrDefault(v => v != null && v.hour == hour);
            if (normalized.Count == 0)
            {
                if (value != null)
                {
                    entry.hourFocusOverrides.Remove(value);
                }
                return;
            }
            if (value == null)
            {
                value = new PawnHourFocusOverride { hour = hour, source = PolicySource.Manual };
                entry.hourFocusOverrides.Add(value);
            }
            value.workTypeDefNames = normalized;
            entry.NormalizePolicy();
        }

        private PawnWorkOrder? DetailEntry()
        {
            if (detailFocusEntry == null || detailFocusEntry.pawn != pawn)
            {
                AbysmalOrderedWorkGameComponent component = AbysmalOrderedWorkGameComponent.GetOrCreate();
                detailFocusEntry = component != null ? component.GetOrCreateEntry(pawn) : null;
            }
            return detailFocusEntry;
        }

        private string FocusTooltip(int hour, List<string> focus)
        {
            if (focus == null || focus.Count == 0)
            {
                return hour.ToString("00") + ":00 · —";
            }
            List<string> lines = new List<string> { hour.ToString("00") + ":00" };
            for (int i = 0; i < focus.Count; i++)
            {
                WorkTypeDef type = DefDatabase<WorkTypeDef>.GetNamedSilentFail(focus[i]);
                lines.Add((i + 1) + ". " + (type != null ? WorkTypePaletteView.DisplayName(type) : focus[i]));
            }
            return string.Join("\n", lines);
        }
    }
}
