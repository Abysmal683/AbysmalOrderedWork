using System;
using System.Collections.Generic;
using AbysmalOrderedWork.Config;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Data;
using RimWorld;
using Verse;

namespace AbysmalOrderedWork.Services
{
    /// <summary>
    /// Resolves a pawn's effective 24-slot timetable from a linked schedule preset
    /// plus sparse hourly overrides. Missing presets or defs fall back to the pawn's
    /// current vanilla timetable instead of wiping it.
    /// </summary>
    public static class SchedulePolicyResolver
    {
        public const int Hours = 24;

        public static List<string> Resolve(Pawn pawn, PawnWorkOrder entry)
        {
            string?[] slots = new string?[Hours];
            SchedulePreset? preset = entry != null && !string.IsNullOrEmpty(entry.schedulePresetId)
                ? SchedulePresetStore.TryLoadById(entry.schedulePresetId)
                : null;
            if (entry != null && !string.IsNullOrEmpty(entry.schedulePresetId) && preset == null)
            {
                AbysmalOrderedWorkMod.DebugLog("Schedule preset not found: " + entry.schedulePresetId, AbysmalOrderedWorkLogCategory.Schedule);
            }

            for (int hour = 0; hour < Hours; hour++)
            {
                if (preset != null && preset.Slots != null && hour < preset.Slots.Count)
                {
                    slots[hour] = preset.Slots[hour];
                }
                if (string.IsNullOrEmpty(slots[hour]) && pawn != null && pawn.timetable != null)
                {
                    TimeAssignmentDef current = pawn.timetable.GetAssignment(hour);
                    slots[hour] = current != null ? current.defName : "";
                }
            }

            if (entry != null && entry.scheduleOverrides != null)
            {
                foreach (PawnScheduleOverride entryOverride in entry.scheduleOverrides)
                {
                    if (entryOverride != null
                        && entryOverride.hour >= 0
                        && entryOverride.hour < Hours
                        && !string.IsNullOrEmpty(entryOverride.assignmentDefName))
                    {
                        slots[entryOverride.hour] = entryOverride.assignmentDefName;
                    }
                }
            }

            return ScheduleRules.SanitizeSlots(slots, Hours, AvailableAssignmentDefNames(), FallbackAssignmentDefName());
        }

        public static TimeAssignmentDef? ResolveDef(string? defName)
        {
            return string.IsNullOrEmpty(defName)
                ? null
                : DefDatabase<TimeAssignmentDef>.GetNamedSilentFail(defName);
        }

        public static List<string> AvailableAssignmentDefNames()
        {
            List<string> names = new List<string>();
            foreach (TimeAssignmentDef def in DefDatabase<TimeAssignmentDef>.AllDefsListForReading)
            {
                if (def != null && !string.IsNullOrEmpty(def.defName))
                {
                    names.Add(def.defName);
                }
            }
            return names;
        }

        public static string FallbackAssignmentDefName()
        {
            TimeAssignmentDef anything = TimeAssignmentDefOf.Anything;
            return anything != null && !string.IsNullOrEmpty(anything.defName) ? anything.defName : "";
        }

        public static string SanitizeSlotName(string? slotName)
        {
            return ScheduleRules.SanitizeSlot(slotName, AvailableAssignmentDefNames(), FallbackAssignmentDefName());
        }

        public static List<string> SanitizeSlotNames(IEnumerable<string?>? slots, int slotCount)
        {
            return ScheduleRules.SanitizeSlots(slots, slotCount, AvailableAssignmentDefNames(), FallbackAssignmentDefName());
        }

        public static void SanitizePreset(SchedulePreset preset)
        {
            if (preset == null)
            {
                return;
            }
            preset.Normalize();
            preset.Slots = ScheduleRules.NormalizePresetSlots(preset.Slots, AvailableAssignmentDefNames(), FallbackAssignmentDefName());
        }

        public static TimeAssignmentDef? SanitizeAssignment(TimeAssignmentDef? def)
        {
            if (def != null && !string.IsNullOrEmpty(def.defName) && ResolveDef(def.defName) == def)
            {
                return def;
            }
            TimeAssignmentDef? fallback = ResolveDef(SanitizeSlotName(null));
            if (fallback != null)
            {
                return fallback;
            }
            foreach (TimeAssignmentDef candidate in DefDatabase<TimeAssignmentDef>.AllDefsListForReading)
            {
                if (candidate != null && !string.IsNullOrEmpty(candidate.defName))
                {
                    return candidate;
                }
            }
            return null;
        }
    }
}
