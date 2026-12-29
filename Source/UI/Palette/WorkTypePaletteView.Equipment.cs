using System;
using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.Config;
using AbysmalOrderedWork.Core;
using RimWorld;
using UnityEngine;
using Verse;

namespace AbysmalOrderedWork.UI
{
    internal static partial class WorkTypePaletteView
    {
        private static Texture2D? equipmentIcon;

        internal static Texture2D? EquipmentIcon()
        {
            if (equipmentIcon != null)
            {
                return equipmentIcon;
            }

            ThingDef? def = DefDatabase<ThingDef>.GetNamedSilentFail("Apparel_Duster")
                ?? DefDatabase<ThingDef>.GetNamedSilentFail("Apparel_TribalA")
                ?? DefDatabase<ThingDef>.GetNamedSilentFail("Apparel_Pants");
            equipmentIcon = def?.uiIcon;
            return equipmentIcon;
        }

        private static void OpenWorkTypeEquipmentMenu(WorkTypeDef type)
        {
            if (type == null)
            {
                return;
            }

            AbysmalOrderedWorkMod? host = LoadedModManager.GetMod<AbysmalOrderedWorkMod>();
            if (host == null)
            {
                return;
            }

            EquipmentSet? assigned = GetWorkTypeSet(type);
            string assign = AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T(
                assigned != null
                    ? "AbysmalOrderedWork.Palette.EquipmentReassign"
                    : "AbysmalOrderedWork.Palette.EquipmentAssign",
                assigned != null ? "Reassign equipment set..." : "Assign equipment set...");
            string create = AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T(
                "AbysmalOrderedWork.Palette.EquipmentCreate", "Create equipment set...");
            string open = AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T(
                "AbysmalOrderedWork.Palette.EquipmentOpen", "Open editor");

            List<FloatMenuOption> options = new List<FloatMenuOption>
            {
                new FloatMenuOption(assign, delegate { OpenAssignMenu(host, type, assigned != null); })
            };

            if (assigned != null)
            {
                options.Add(new FloatMenuOption(
                    AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.Palette.EquipmentUnassign", "Unassign equipment set"),
                    delegate
                    {
                        host.AssignWorkTypeEquipmentSet(type, "");
                        Messages.Message(
                            AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Palette.EquipmentUnassigned", "Equipment set unassigned."),
                            MessageTypeDefOf.TaskCompletion,
                            false);
                    }));
            }

            options.Add(new FloatMenuOption(create, delegate { host.CreateWorkTypeEquipmentSet(type); }));
            options.Add(new FloatMenuOption(open, delegate { OpenEditor(host, assigned); }));

            Find.WindowStack.Add(new FloatMenu(options));
        }

        private static void OpenAssignMenu(AbysmalOrderedWorkMod host, WorkTypeDef type, bool reassign)
        {
            EquipmentSet? assigned = GetWorkTypeSet(type);
            List<EquipmentSet> candidates = EquipmentSetStore.LoadCached()
                .Where(set => set != null)
                .Where(set => !reassign || assigned == null
                    || !string.Equals(set.Id, assigned.Id, StringComparison.Ordinal))
                .OrderBy(set => set.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();

            List<FloatMenuOption> options = new List<FloatMenuOption>();
            foreach (EquipmentSet set in candidates)
            {
                EquipmentSet captured = set;
                options.Add(new FloatMenuOption(captured.Name, delegate
                {
                    host.AssignWorkTypeEquipmentSet(type, captured.Id);
                    Messages.Message(
                        AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Palette.EquipmentAssigned", "Equipment set assigned."),
                        MessageTypeDefOf.TaskCompletion,
                        false);
                }));
            }

            if (options.Count == 0)
            {
                options.Add(new FloatMenuOption(
                    AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T(
                        "AbysmalOrderedWork.Palette.EquipmentNone",
                        reassign ? "No other WorkType equipment sets." : "No WorkType equipment sets."),
                    null));
            }

            Find.WindowStack.Add(new FloatMenu(options));
        }

        private static EquipmentSet? GetWorkTypeSet(WorkTypeDef type)
        {
            string? setId = EquipmentSetStore.ResolveWorkTypeSetId(type.defName);
            if (string.IsNullOrWhiteSpace(setId))
            {
                return null;
            }

            return EquipmentSetStore.LoadCached()
                .FirstOrDefault(set => string.Equals(set.Id, setId, StringComparison.Ordinal));
        }

        private static void OpenEditor(AbysmalOrderedWorkMod host, EquipmentSet? assigned)
        {
            if (assigned != null
                && EquipmentSetStore.LoadCached().Any(set => string.Equals(set.Id, assigned.Id, StringComparison.Ordinal)))
            {
                Find.WindowStack.Add(new Dialog_EquipmentEditor(host, assigned.Id));
                return;
            }

            Find.WindowStack.Add(new Dialog_EquipmentEditor(host));
        }
    }
}
