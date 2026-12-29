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
    /// Small write-through adapter for the vanilla timetable. It never creates a
    /// second timetable and never overwrites a slot with an unresolved def.
    /// </summary>
    public static class ScheduleAdapter
    {
        public static bool Apply(Pawn pawn, PawnWorkOrder entry)
        {
            if (pawn == null || pawn.timetable == null || entry == null)
            {
                return false;
            }

            List<string> slots = SchedulePolicyResolver.Resolve(pawn, entry);
            int changed = 0;
            for (int hour = 0; hour < SchedulePolicyResolver.Hours; hour++)
            {
                TimeAssignmentDef? def = ResolveForApply(slots[hour]);
                if (def == null)
                {
                    continue;
                }
                if (pawn.timetable.GetAssignment(hour) != def)
                {
                    pawn.timetable.SetAssignment(hour, def);
                    changed++;
                }
            }
            AbysmalOrderedWorkMod.DebugLog("Schedule applied to " + pawn.LabelShort + ": " + changed + " slot(s) changed.", AbysmalOrderedWorkLogCategory.Schedule);
            return true;
        }

        public static bool ApplyPreset(Pawn pawn, SchedulePreset preset)
        {
            if (pawn == null || pawn.timetable == null || preset == null)
            {
                return false;
            }
            AbysmalOrderedWorkGameComponent component = AbysmalOrderedWorkGameComponent.GetOrCreate();
            if (component == null)
            {
                return false;
            }
            PawnWorkOrder? entry = component.GetOrCreateEntry(pawn);
            if (entry == null)
            {
                return false;
            }

            SchedulePolicyResolver.SanitizePreset(preset);
            int changed = 0;
            for (int hour = 0; hour < SchedulePreset.SlotCount; hour++)
            {
                TimeAssignmentDef? def = ResolveForApply(preset.Slots[hour]);
                if (def == null)
                {
                    continue;
                }
                if (pawn.timetable.GetAssignment(hour) != def)
                {
                    pawn.timetable.SetAssignment(hour, def);
                    changed++;
                }
            }
            entry.schedulePresetId = preset.Id;
            AbysmalOrderedWorkMod.DebugLog("Schedule preset applied to " + pawn.LabelShort + ": " + changed + " slot(s) changed.", AbysmalOrderedWorkLogCategory.Schedule);
            return true;
        }

        /// <summary>
        /// Writes one hour to the pawn timetable immediately. Erasing (null) writes
        /// the sanitized fallback (Anything) so no hour can stay empty. A manual edit
        /// diverges from any linked preset and clears schedulePresetId.
        /// </summary>
        public static bool SetHour(Pawn pawn, int hour, TimeAssignmentDef? assignment)
        {
            if (pawn == null || pawn.timetable == null || hour < 0 || hour >= SchedulePreset.SlotCount)
            {
                return false;
            }
            TimeAssignmentDef? def = SchedulePolicyResolver.SanitizeAssignment(assignment);
            if (def == null)
            {
                return false;
            }
            if (pawn.timetable.GetAssignment(hour) == def)
            {
                return true;
            }
            pawn.timetable.SetAssignment(hour, def);
            AbysmalOrderedWorkGameComponent? component = AbysmalOrderedWorkGameComponent.GetOrCreate();
            PawnWorkOrder? entry = component?.GetEntry(pawn);
            if (entry != null && !string.IsNullOrEmpty(entry.schedulePresetId))
            {
                entry.schedulePresetId = "";
            }
            return true;
        }

        /// <summary>
        /// Replaces every empty or unknown timetable assignment with the sanitized
        /// fallback (Anything, else the first available assignment def).
        /// </summary>
        public static void SanitizeTimetable(Pawn pawn)
        {
            if (pawn == null || pawn.timetable == null)
            {
                return;
            }
            for (int hour = 0; hour < SchedulePreset.SlotCount; hour++)
            {
                TimeAssignmentDef current = pawn.timetable.GetAssignment(hour);
                TimeAssignmentDef? resolved = SchedulePolicyResolver.SanitizeAssignment(current);
                if (resolved != null && resolved != current)
                {
                    pawn.timetable.SetAssignment(hour, resolved);
                }
            }
        }

        private static TimeAssignmentDef? ResolveForApply(string? slotName)
        {
            TimeAssignmentDef? def = SchedulePolicyResolver.ResolveDef(slotName);
            return def ?? SchedulePolicyResolver.SanitizeAssignment(null);
        }

        private static int ModIndex(SchedulePreset? preset, TimeAssignmentDef? def)
        {
            if (def == null || def.modContentPack == null)
            {
                return -1;
            }
            string packageId = def.modContentPack.PackageId;
            if (string.IsNullOrEmpty(packageId))
            {
                return -1;
            }
            if (preset == null)
            {
                return -1;
            }
            int index = preset.Mods.IndexOf(packageId);
            if (index < 0)
            {
                index = preset.Mods.Count;
                preset.Mods.Add(packageId);
            }
            return index;
        }

        public static SchedulePreset? CaptureCurrent(Pawn? pawn, string? name)
        {
            if (pawn == null || pawn.timetable == null)
            {
                return null;
            }
            List<string> available = SchedulePolicyResolver.AvailableAssignmentDefNames();
            string fallback = SchedulePolicyResolver.FallbackAssignmentDefName();
            SchedulePreset preset = new SchedulePreset
            {
                Name = string.IsNullOrWhiteSpace(name) ? "captured schedule" : name!
            };
            for (int hour = 0; hour < SchedulePreset.SlotCount; hour++)
            {
                TimeAssignmentDef? def = pawn.timetable.GetAssignment(hour);
                string slot = ScheduleRules.SanitizeSlot(def != null ? def.defName : null, available, fallback);
                preset.Slots[hour] = slot;
                preset.SlotMods[hour] = ModIndex(preset, SchedulePolicyResolver.ResolveDef(slot));
            }
            return preset;
        }
    }
}
