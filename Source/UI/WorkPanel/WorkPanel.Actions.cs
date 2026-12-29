using System;
using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.Config;
using AbysmalOrderedWork.Data;
using AbysmalOrderedWork.Services;
using AbysmalOrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;

namespace AbysmalOrderedWork.UI
{
    public sealed partial class WorkPanel
    {        private void OpenLoadWorkPreset()
        {
            Find.WindowStack.Add(new Dialog_WorkPreset(true, null, ApplyPreset));
        }

        private void OpenSaveWorkPreset()
        {
            Find.WindowStack.Add(new Dialog_WorkPreset(false, CapturePreset, null, pawn.LabelShort));
        }

        private void OpenClipboardMenu()
        {
            List<FloatMenuOption> options = new List<FloatMenuOption>
            {
                new FloatMenuOption(AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.CopyWorkTypes", "Copy WorkTypes"),
                    delegate { CopyClipboard(true, false); }),
                new FloatMenuOption(AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.CopyGivers", "Copy givers"),
                    delegate { CopyClipboard(false, true); }),
                new FloatMenuOption(AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.CopyBoth", "Copy WorkTypes + givers"),
                    delegate { CopyClipboard(true, true); })
            };
            if (WorkClipboard.HasWorkTypes)
            {
                options.Add(new FloatMenuOption(AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.PasteWorkTypes", "Replace WorkTypes"),
                    delegate { PasteClipboard(true, false); }));
            }
            if (WorkClipboard.HasGivers)
            {
                options.Add(new FloatMenuOption(AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.PasteGivers", "Replace givers"),
                    delegate { PasteClipboard(false, true); }));
            }
            if (WorkClipboard.HasWorkTypes && WorkClipboard.HasGivers)
            {
                options.Add(new FloatMenuOption(AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.PasteBoth", "Replace WorkTypes + givers"),
                    delegate { PasteClipboard(true, true); }));
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private Dictionary<string, List<string>> CaptureGiverClipboard()
        {
            Dictionary<string, List<string>> result =
                new Dictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (string workType in workDraft)
            {
                if (giverDrafts.TryGetValue(workType, out List<string>? order)
                    && order != null)
                {
                    result[workType] = new List<string>(order);
                }
            }
            return result;
        }

        private void CopyClipboard(bool workTypes, bool givers)
        {
            WorkClipboard.Store(pawn,
                workTypes ? workDraft : new List<string>(),
                givers ? CaptureGiverClipboard() : new Dictionary<string, List<string>>());
            Messages.Message(AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.ClipboardCopied", "Work clipboard updated."),
                MessageTypeDefOf.TaskCompletion, false);
        }

        private void PasteClipboard(bool workTypes, bool givers)
        {
            if (workTypes)
            {
                List<string>? paste = WorkClipboard.BuildPasteWorkTypes(pawn);
                if (paste == null || paste.Count == 0)
                {
                    Messages.Message(AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.PasteCompatibleNone",
                        "No compatible WorkTypes to replace."), MessageTypeDefOf.RejectInput, false);
                    return;
                }
                WorkOrderService.SaveAndApply(pawn, paste);
            }
            if (givers)
            {
                List<string> targetTypes = WorkOrderService.GetOrder(pawn);
                int count = WorkClipboard.PasteGivers(pawn, targetTypes);
                if (count == 0)
                {
                    Messages.Message(AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.PasteGiversNone",
                        "No compatible giver orders to replace."), MessageTypeDefOf.RejectInput, false);
                }
            }
            workDraft = WorkOrderService.GetOrder(pawn) ?? new List<string>();
            // R18 S2: a bulk load is not a click selection, so the stats keep
            // following hover instead of freezing on the first pasted work.
            selectedWorkType = null;
            state.SetHover(null);
            giverDrafts.Clear();
            giverBaselines.Clear();
            LoadAllGiverDrafts();
            InvalidateTooltips();
            Messages.Message(AbysmalOrderedWork.Localization.AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.ClipboardPasted", "Work clipboard replaced."),
                MessageTypeDefOf.TaskCompletion, false);
        }

        private WorkPreset CapturePreset()
        {
            WorkPreset preset = new WorkPreset
            {
                WorkTypes = new List<string>(workDraft)
            };
            foreach (string workTypeName in workDraft)
            {
                WorkTypeDef workType = DefDatabase<WorkTypeDef>.GetNamedSilentFail(workTypeName);
                if (workType == null)
                {
                    continue;
                }
                preset.WorkTypeLabels[workTypeName] = workType.labelShort;
                int workTypeMod = ModIndex(preset, workType);
                if (workTypeMod >= 0)
                {
                    preset.WorkTypeMods[workTypeName] = workTypeMod;
                }
                List<string>? order;
                if (!giverDrafts.TryGetValue(workTypeName, out order))
                {
                    order = WorkGiverOrderService.GetEffectiveOrder(pawn, workType);
                }
                preset.Givers[workTypeName] = new List<string>(order ?? new List<string>());
                foreach (string giverName in preset.Givers[workTypeName])
                {
                    WorkGiverDef giver = DefDatabase<WorkGiverDef>.GetNamedSilentFail(giverName);
                    int giverMod = ModIndex(preset, giver);
                    if (giverMod >= 0)
                    {
                        preset.GiverMods[giverName] = giverMod;
                    }
                }
            }
            return preset;
        }

        private static int ModIndex(WorkPreset preset, Def def)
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
            int index = preset.Mods.IndexOf(packageId);
            if (index < 0)
            {
                index = preset.Mods.Count;
                preset.Mods.Add(packageId);
            }
            return index;
        }

        private void ApplyPreset(WorkPreset preset)
        {
            if (preset == null)
            {
                return;
            }
            List<string> order = (preset.WorkTypes ?? new List<string>())
                .Where(name =>
                {
                    WorkTypeDef def = DefDatabase<WorkTypeDef>.GetNamedSilentFail(name);
                    return def != null && !WorkOrderService.IsIncapable(pawn, def);
                })
                .Distinct(StringComparer.Ordinal)
                .ToList();
            WorkOrderService.SaveAndApply(pawn, order);
            WorkGiverOrderService.ResetAll(pawn);
            foreach (KeyValuePair<string, List<string>> pair in preset.Givers ?? new Dictionary<string, List<string>>())
            {
                WorkTypeDef workType = DefDatabase<WorkTypeDef>.GetNamedSilentFail(pair.Key);
                if (workType == null || pair.Value == null || pair.Value.Count == 0)
                {
                    continue;
                }
                List<string> valid = pair.Value
                    .Where(name =>
                    {
                        WorkGiverDef giver = DefDatabase<WorkGiverDef>.GetNamedSilentFail(name);
                        return giver != null && giver.workType == workType;
                    })
                    .Distinct(StringComparer.Ordinal)
                    .ToList();
                if (valid.Count > 0)
                {
                    WorkGiverOrderService.SaveOrder(pawn, workType, valid);
                }
            }
            workDraft = WorkOrderService.GetOrder(pawn) ?? order;
            selectedWorkType = null;
            state.SetHover(null);
            giverDrafts.Clear();
            giverBaselines.Clear();
            LoadAllGiverDrafts();
            InvalidateTooltips();
        }

        private void InvalidateTooltips()
        {
            workTypeTooltipCache.Clear();
            giverTooltipCache.Clear();
            skillTooltipCache.Clear();
            skillTooltipCacheTick = -1;
        }

        private void CommitWork()
        {
            InvalidateTooltips();
            WorkOrderService.SaveAndApply(pawn, workDraft);
        }

        private static bool SameOrder(List<string> left, List<string> right)
        {
            if (left == null || right == null || left.Count != right.Count)
            {
                return false;
            }
            for (int i = 0; i < left.Count; i++)
            {
                if (!string.Equals(left[i], right[i], StringComparison.Ordinal))
                {
                    return false;
                }
            }
            return true;
        }
    }
}
