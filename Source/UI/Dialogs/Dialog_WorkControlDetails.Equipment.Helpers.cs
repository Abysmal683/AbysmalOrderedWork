using System;
using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.Config;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Data;
using AbysmalOrderedWork.Localization;
using AbysmalOrderedWork.Services;
using AbysmalOrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;

namespace AbysmalOrderedWork.UI
{
    public partial class Dialog_WorkControlDetails
    {
        private sealed class WorkTypeSetBinding
        {
            public EquipmentSet Set = null!;
            public string WorkTypeDefName = "";
            public bool Active;
        }

        private List<WorkTypeSetBinding> GetWorkTypeSetBindings(List<EquipmentSet> sets)
        {
            Dictionary<string, string> assignments =
                EquipmentSetStore.GetWorkTypeSetAssignments();
            if (assignments.Count == 0)
            {
                return new List<WorkTypeSetBinding>();
            }

            WorkTypeDef? active = ActiveWorkService.GetActiveWorkType(pawn);
            List<WorkTypeSetBinding> result = new List<WorkTypeSetBinding>();
            foreach (KeyValuePair<string, string> pair in assignments)
            {
                string setId = (pair.Value ?? "").Trim();
                if (setId.Length == 0)
                {
                    continue;
                }
                EquipmentSet? set = sets.FirstOrDefault(value =>
                    value != null
                    && string.Equals(value.Id, setId, StringComparison.Ordinal));
                if (set == null)
                {
                    continue;
                }
                result.Add(new WorkTypeSetBinding
                {
                    Set = set,
                    WorkTypeDefName = pair.Key,
                    Active = active != null && string.Equals(active.defName, pair.Key, StringComparison.Ordinal)
                });
            }
            return result
                .OrderByDescending(binding => binding.Active)
                .ThenBy(binding => DefLabel(binding.WorkTypeDefName), StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private void OpenEquipmentSetClipboardMenu()
        {
            List<FloatMenuOption> options = new List<FloatMenuOption>
            {
                new FloatMenuOption(AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.ClipboardCopy",
                    "Copy sets"), delegate { CopyEquipmentSets(); }),
                new FloatMenuOption(AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.ClipboardPaste",
                    "Replace sets"), delegate { PasteEquipmentSets(); })
            };
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private void CopyEquipmentSets()
        {
            if (pawn == null)
            {
                Messages.Message(AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.ClipboardCopyFailed",
                    "Could not copy equipment sets."), MessageTypeDefOf.RejectInput, false);
                return;
            }
            PawnWorkOrder? entry = AbysmalOrderedWorkGameComponent.GetOrCreate()?.GetEntry(pawn);
            List<EquipmentSet> sets = GetEquipmentSets();
            int omitted = EquipmentSetClipboard.Copy(pawn.LabelShort,
                GetAssignedIds(entry, EquipmentSetRole.Mandatory),
                GetAssignedIds(entry, EquipmentSetRole.Emergency),
                GetAssignedIds(entry, EquipmentSetRole.Principal),
                sets.Select(value => value.Id));
            string message = omitted > 0
                ? string.Format(AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.ClipboardCopiedOmitted",
                        "Equipment sets copied from {0}; skipped {1} missing set(s)."),
                    pawn.LabelShort, omitted)
                : string.Format(AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.ClipboardCopied",
                    "Equipment sets copied from {0}."), pawn.LabelShort);
            Messages.Message(message, MessageTypeDefOf.TaskCompletion, false);
        }

        private void PasteEquipmentSets()
        {
            if (pawn == null)
            {
                Messages.Message(AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.ClipboardPasteFailed",
                    "Could not replace equipment sets."), MessageTypeDefOf.RejectInput, false);
                return;
            }
            if (!EquipmentSetClipboard.HasValue)
            {
                Messages.Message(AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.ClipboardEmpty",
                    "No copied equipment sets."), MessageTypeDefOf.RejectInput, false);
                return;
            }
            PawnWorkOrder? entry = AbysmalOrderedWorkGameComponent.GetOrCreate()?.GetOrCreateEntry(pawn);
            if (entry == null)
            {
                Messages.Message(AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.ClipboardPasteFailed",
                    "Could not replace equipment sets."), MessageTypeDefOf.RejectInput, false);
                return;
            }
            assignedSetDrag.Cancel();
            assignedSetDragRole = null;
            List<EquipmentSet> sets = GetEquipmentSets();
            int omitted = EquipmentSetClipboard.Paste(
                entry.mandatoryEquipmentSetIds,
                entry.emergencyEquipmentSetIds,
                entry.principalEquipmentSetIds,
                sets.Select(value => value.Id));
            if (omitted < 0)
            {
                Messages.Message(AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.ClipboardPasteFailed",
                    "Could not replace equipment sets."), MessageTypeDefOf.RejectInput, false);
                return;
            }
            entry.NormalizePolicy();
            entry.orderVersion++;
            equipmentPawnPlanCache = null;
            InvalidateAddableCache();
            string message = omitted > 0
                ? string.Format(AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.ClipboardPastedOmitted",
                        "Equipment sets replaced from {0} to {1}; skipped {2} missing set(s)."),
                    EquipmentSetClipboard.SourceLabel, pawn.LabelShort, omitted)
                : string.Format(AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.ClipboardPasted",
                    "Equipment sets replaced from {0} to {1}."),
                    EquipmentSetClipboard.SourceLabel, pawn.LabelShort);
            Messages.Message(message, MessageTypeDefOf.TaskCompletion, false);
        }

        private EquipmentEffectivePlan? GetPawnPlan(PawnWorkOrder? entry, EquipmentCatalogSnapshot catalog, List<EquipmentSet> sets)
        {
            if (entry == null)
            {
                return null;
            }

            int tick = Find.TickManager != null ? Find.TickManager.TicksGame : 0;
            if (equipmentPawnPlanCache != null &&
                equipmentPawnPlanPawn == pawn &&
                equipmentPawnPlanOrderVersion == entry.orderVersion &&
                equipmentPawnPlanTrackerVersion == EquipmentDressTracker.Version &&
                UiRefreshRules.IsFresh(equipmentPawnPlanTick, tick,
                    AbysmalOrderedWorkSettings.UiRefreshIntervalTicks))
            {
                return equipmentPawnPlanCache;
            }

            try
            {
                Func<string, bool> available = defName =>
                    EquipmentStockService.IsApparelAvailable(pawn, defName, null, false);
                EquipmentPlanBuild build = EquipmentPlanBuilder.Build(
                    pawn, entry, catalog, sets, available);
                equipmentPawnPlanCache = EquipmentEffectivePlan.FromResolvedPlan(
                    build.Plan, build.ActiveSets, catalog, build.TagStates);
                equipmentPawnPlanPawn = pawn;
                equipmentPawnPlanOrderVersion = entry.orderVersion;
                equipmentPawnPlanTrackerVersion = EquipmentDressTracker.Version;
                equipmentPawnPlanTick = tick;
                return equipmentPawnPlanCache;
            }
            catch (Exception exception)
            {
                Log.ErrorOnce("[Abysmal Ordered Work] Pawn equipment plan failed: " + exception, 817238);
                return null;
            }
        }


        private void DrawEquipmentOverrides(Rect area, PawnWorkOrder? entry,
            EquipmentEffectivePlan? plan)
        {
            DrawInventoryOverridesModule(area, entry, plan);
        }
        private static Texture2D? AssignedSetIcon(EquipmentSet set)
        {
            CellRule? rule = set.Cells?.FirstOrDefault(value => value != null
                && value.Alternatives != null
                && value.Alternatives.Any(alternative => alternative != null
                    && !string.IsNullOrWhiteSpace(alternative.DefName)));
            string? defName = rule?.Alternatives
                .Where(value => value != null && !string.IsNullOrWhiteSpace(value.DefName))
                .OrderBy(value => value.Priority)
                .Select(value => value.DefName)
                .FirstOrDefault();
            return string.IsNullOrWhiteSpace(defName)
                ? null : ApparelIconResolver.IconOf(defName);
        }

        private static List<string>? GetAssignedIds(PawnWorkOrder? entry, EquipmentSetRole role)
        {
            if (entry == null)
            {
                return null;
            }
            return role switch
            {
                EquipmentSetRole.Mandatory => entry.mandatoryEquipmentSetIds,
                EquipmentSetRole.Emergency => entry.emergencyEquipmentSetIds,
                EquipmentSetRole.Principal => entry.principalEquipmentSetIds,
                _ => null
            };
        }

        private static void MoveAssignedSet(PawnWorkOrder? entry, EquipmentSetRole role,
            string? fromId, string? toId, bool before)
        {
            if (entry == null || string.IsNullOrWhiteSpace(fromId)
                || string.IsNullOrWhiteSpace(toId))
            {
                return;
            }
            List<string>? list = GetAssignedIds(entry, role);
            if (list == null)
            {
                return;
            }
            int from = list.IndexOf(fromId);
            int to = list.IndexOf(toId);
            if (from < 0 || to < 0 || from == to)
            {
                return;
            }
            string moved = list[from];
            list.RemoveAt(from);
            int insert = to + (before ? 0 : 1);
            if (from < insert) insert--;
            list.Insert(insert, moved);
            entry.NormalizePolicy();
            entry.orderVersion++;
        }
        private static void ToggleAssignment(PawnWorkOrder? entry, EquipmentSetRole role, string setId)
        {
            if (entry == null || string.IsNullOrWhiteSpace(setId) || role == EquipmentSetRole.WorkType)
            {
                return;
            }

            List<string>? list = role switch
            {
                EquipmentSetRole.Mandatory => entry.mandatoryEquipmentSetIds,
                EquipmentSetRole.Emergency => entry.emergencyEquipmentSetIds,
                EquipmentSetRole.Principal => entry.principalEquipmentSetIds,
                _ => null
            };
            if (list == null)
            {
                return;
            }
            if (list.Contains(setId))
            {
                list.RemoveAll(value => string.Equals(value, setId, StringComparison.Ordinal));
            }
            else
            {
                list.Add(setId);
            }
            entry.NormalizePolicy();
        }
        private static EquipmentTagState PausedTagState(EquipmentSet set,
            EquipmentEffectivePlan? plan)
        {
            bool hasPieces = set.Cells != null && set.Cells.Any(rule => rule != null
                && rule.Alternatives != null
                && rule.Alternatives.Any(value => value != null
                    && !string.IsNullOrWhiteSpace(value.DefName)));
            bool hasOpenCell = hasPieces && EquipmentTagAnalysis.HasFreeDesiredCell(
                set, plan?.ResolvedPlan, plan?.ActiveSets);
            return new EquipmentTagState
            {
                SetId = set.Id,
                Name = set.Name,
                Role = EquipmentSetRole.WorkType,
                FunctionActive = false,
                Coverage = hasOpenCell ? EquipmentTagCoverage.Pending : EquipmentTagCoverage.Inactive,
                Status = hasOpenCell ? EquipmentTagStatus.Paused : EquipmentTagStatus.Inactive
            };
        }

        private static string RoleLabel(EquipmentSetRole role)
        {
            switch (role)
            {
                case EquipmentSetRole.Mandatory:
                    return AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Role.Mandatory", "Mandatory");
                case EquipmentSetRole.Emergency:
                    return AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Role.Emergency", "Emergency");
                case EquipmentSetRole.WorkType:
                    return AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Role.Job", "Job");
                default:
                    return AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Role.Principal", "Default");
            }
        }
    }
}
