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
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI
{
    public partial class Dialog_WorkControlDetails
    {
        private string? selectedEquipmentSetId;
        private Vector2 equipmentLeftScroll;
        private Vector2 equipmentRightScroll;
        private Vector2 equipmentOverrideScroll;
        private readonly object setsScrollOwner = new object();
        private readonly object overridesScrollOwner = new object();
        private readonly UiDragState assignedSetDrag = new UiDragState("assigned-set");
        private EquipmentSetRole? assignedSetDragRole;
        private EquipmentCatalogSnapshot? equipmentCatalogCache;
        private int equipmentCatalogTick = -1;
        private List<EquipmentSet>? equipmentSetsCache;
        private int equipmentSetsLoadedTick = -1;
        private int equipmentSetsVersion = -1;
        private bool equipmentOverridesView;
        private EquipmentEffectivePlan? equipmentPawnPlanCache;
        private int equipmentPawnPlanTick = -1;
        private int equipmentPawnPlanOrderVersion = -1;
        private int equipmentPawnPlanTrackerVersion = -1;
        private Pawn? equipmentPawnPlanPawn;

        private void ResetEquipmentViewState()
        {
            selectedEquipmentSetId = null;
            equipmentLeftScroll = Vector2.zero;
            equipmentRightScroll = Vector2.zero;
            equipmentOverrideScroll = Vector2.zero;
            assignedSetDrag.Cancel();
            assignedSetDragRole = null;
            equipmentCatalogCache = null; equipmentCatalogTick = -1;
            equipmentSetsCache = null;
            equipmentSetsLoadedTick = -1;
            equipmentSetsVersion = -1;
            equipmentOverridesView = false;
            equipmentPawnPlanCache = null;
            equipmentPawnPlanTick = -1;
            equipmentPawnPlanOrderVersion = -1;
            equipmentPawnPlanTrackerVersion = -1;
            equipmentPawnPlanPawn = null;
            ResetPawnWorkspaceState();
        }

        private void DrawEquipmentTab(Rect content)
        {
            try
            {
                PawnWorkOrder? entry = AbysmalOrderedWorkGameComponent.GetOrCreate()?.GetEntry(pawn);
                EquipmentCatalogSnapshot catalog = GetEquipmentCatalog();
                List<EquipmentSet> sets = GetEquipmentSets();
                EquipmentEffectivePlan? plan = GetPawnPlan(entry, catalog, sets);

                const float gap = UiSpacing.Small;
                const float headerHeight = 88f;
                Rect headerPanel = new Rect(content.x, content.y, content.width, headerHeight);
                UiPanel.Draw(headerPanel, UiColors.PanelBody, body => DrawPawnHeader(body, entry, plan, sets));

                Rect main = new Rect(content.x, headerPanel.yMax + gap, content.width,
                    Mathf.Max(220f, content.yMax - headerPanel.yMax - gap));
                Rect[] cols = UiFlex.Columns(main, gap, 1.25f, 0.95f, 0.9f);
                float topHeight = Mathf.Clamp(main.height * 0.58f, 150f,
                    Mathf.Max(150f, main.height - gap - 120f));
                float bottomHeight = Mathf.Max(100f, main.height - topHeight - gap);

                Rect leftTop = new Rect(cols[0].x, main.y, cols[0].width, topHeight);
                Rect leftBottom = new Rect(cols[0].x, leftTop.yMax + gap, cols[0].width, bottomHeight);
                UiPanel.Draw(leftTop, UiColors.PanelBody, body => DrawPawnCells(body, catalog));
                Rect[] bottomCols = UiFlex.Columns(leftBottom, UiSpacing.RowGap, 0.8f, 1.2f);
                UiPanel.Draw(bottomCols[0], UiColors.PanelBody, body => DrawPawnWeapons(body, catalog, sets));
                UiPanel.Draw(bottomCols[1], UiColors.PanelBody, body => DrawPawnInventory(body, entry, plan));

                Rect middleTop = new Rect(cols[1].x, main.y, cols[1].width, topHeight);
                Rect middleBottom = new Rect(cols[1].x, middleTop.yMax + gap, cols[1].width, bottomHeight);
                UiPanel.Draw(middleTop, UiColors.PanelBody, body => DrawAddable(body, plan, catalog));
                UiPanel.Draw(middleBottom, UiColors.PanelBody, body => DrawPawnSummary(body));

                UiPanel.Draw(cols[2], UiColors.PanelBody, body => DrawEquipmentSets(body, entry, sets, catalog));
            }
            catch (Exception exception)
            {
                Log.ErrorOnce("[Abysmal Ordered Work] Equipment tab failed: " + exception, 817235);
                Widgets.Label(content, AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.TabFailed", "Equipment tab unavailable."));
            }
        }

        private EquipmentCatalogSnapshot GetEquipmentCatalog()
        {
            int tick = Find.TickManager != null ? Find.TickManager.TicksGame : 0;
            if (equipmentCatalogCache == null
                || !UiRefreshRules.IsFresh(equipmentCatalogTick, tick,
                    AbysmalOrderedWorkSettings.UiRefreshIntervalTicks))
            {
                equipmentCatalogCache = EquipmentCatalogBuilder.Build(pawn);
                equipmentCatalogTick = tick;
            }
            return equipmentCatalogCache;
        }

        private List<EquipmentSet> GetEquipmentSets()
        {
            int tick = Find.TickManager != null ? Find.TickManager.TicksGame : 0;
            int version = EquipmentSetStore.Version;
            if (equipmentSetsCache == null || equipmentSetsVersion != version
                || tick - equipmentSetsLoadedTick > 250)
            {
                equipmentSetsCache = EquipmentSetStore.LoadCached();
                equipmentSetsLoadedTick = tick;
                equipmentSetsVersion = version;
                equipmentPawnPlanCache = null;
                equipmentPawnPlanTick = -1;
                equipmentPawnPlanOrderVersion = -1;
                // N27: editor/set changes invalidate the plan and Addable dots.
                InvalidateAddableCache();
            }
            return equipmentSetsCache;
        }

        private void DrawEquipmentSets(Rect area, PawnWorkOrder? entry, List<EquipmentSet> sets,
            EquipmentCatalogSnapshot catalog)
        {
            // R16: release outside the set list must clear the assigned-set drag and
            // its role payload instead of leaving a stuck ghost.
            if (assignedSetDrag.CancelIfReleased())
            {
                assignedSetDragRole = null;
            }
            UiRows headerRows = new UiRows(area, 22f, UiSpacing.RowGap);
            Rect setsHeader = headerRows.Next(22f);
            float clipboardWidth = Mathf.Min(WorkPanelMetrics.ClipboardButtonWidth,
                Mathf.Max(0f, setsHeader.width * 0.5f));
            Rect setsTitle = new Rect(setsHeader.x, setsHeader.y,
                Mathf.Max(0f, setsHeader.width - clipboardWidth - UiSpacing.RowGap),
                setsHeader.height);
            Rect setsClipboard = new Rect(setsTitle.xMax + UiSpacing.RowGap, setsHeader.y,
                clipboardWidth, setsHeader.height);
            WorkPanel.DrawBoldRowText(setsTitle,
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Sets", "Sets"));
            TooltipHandler.TipRegion(setsTitle,
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.SetsReadHint",
                    "Sets are applied top to bottom within each role. Mandatory wins over Emergency, then Default; Job is the active WorkType set. Drag rows to reorder; right-click removes an assignment."));
            if (clipboardWidth > 0f && UiButtonBar.ButtonEllipsis(setsClipboard,
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Clipboard", "Clipboard"), true,
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.ClipboardTip",
                    "Copy or replace this pawn's assigned equipment sets (Mandatory, Emergency and Default).")))
            {
                OpenEquipmentSetClipboardMenu();
            }
            Rect[] actions = UiFlex.Columns(headerRows.Next(UiSpacing.ControlHeight), UiSpacing.RowGap, 1.2f, 0.85f, 1.05f);
            if (UiButtonBar.ButtonEllipsis(actions[0],
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.EquipNow", "Equip now"), entry != null,
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.EquipNowTip",
                    "Builds the plan from every assigned role, not only the selected set.")))
            {
                int result = EquipmentExecutionService.EquipNow(pawn, entry, catalog, sets,
                    queue: UiKeyBindings.QueueOrder);
                if (result > 0)
                {
                    Messages.Message(
                        string.Format(AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.EquipQueued",
                            "Queued {0} equipment job(s)."), result),
                        MessageTypeDefOf.TaskCompletion, false);
                }
                else if (result < 0)
                {
                    Messages.Message(
                        AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.EquipNothing", "No active equipment plan."),
                        MessageTypeDefOf.RejectInput, false);
                }
            }
            if (UiButtonBar.ButtonEllipsis(actions[1],
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Overrides", "Overrides"), true,
                null, equipmentOverridesView ? UiColors.CompareBlue : (Color?)null))
            {
                equipmentOverridesView = !equipmentOverridesView;
            }
            if (UiButtonBar.ButtonEllipsis(actions[2],
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.OpenEditor", "Open editor"),
                selectedEquipmentSetId != null))
            {
                Find.WindowStack.Add(new Dialog_EquipmentEditor(
                    LoadedModManager.GetMod<AbysmalOrderedWorkMod>(), selectedEquipmentSetId));
            }

            Rect list = headerRows.Remaining;
            EquipmentEffectivePlan? pawnPlan = GetPawnPlan(entry, catalog, sets);
            if (equipmentOverridesView)
            {
                DrawEquipmentOverrides(list, entry, pawnPlan);
                return;
            }

            if (Event.current.type == EventType.MouseUp)
            {
                EquipmentSetRole? completedRole = assignedSetDragRole;
                bool completed = assignedSetDrag.TryComplete(out UiDragResult assignedDrop);
                if (completed && completedRole != null)
                {
                    MoveAssignedSet(entry, completedRole.Value,
                        assignedDrop.SourceKey, assignedDrop.TargetKey, assignedDrop.Before);
                }
                assignedSetDragRole = null;
            }
            Dictionary<string, EquipmentTagState> tagStates = pawnPlan == null
                ? new Dictionary<string, EquipmentTagState>(StringComparer.Ordinal)
                : pawnPlan.TagStates.ToDictionary(value => value.SetId, StringComparer.Ordinal);
            List<WorkTypeSetBinding> workSets = GetWorkTypeSetBindings(sets);
            int assignedRows = workSets.Count;
            int emptyRoleRows = 0;
            foreach (EquipmentSetRole role in new[]
            {
                EquipmentSetRole.Mandatory,
                EquipmentSetRole.Emergency,
                EquipmentSetRole.Principal
            })
            {
                List<string>? ids = GetAssignedIds(entry, role);
                int count = ids == null ? 0 : ids.Count(id => sets.Any(set => set.Id == id));
                assignedRows += count;
                if (count == 0)
                {
                    emptyRoleRows++;
                }
            }

            float setRowHeight = UiCard.RowHeight(false);
            bool bodyMode = UiDragGhost.DestinationBodyEnabled;
            bool gapActive = UiDragGhost.GapIndex(assignedSetDrag, bodyMode) >= 0;
            bool sourceInSets = gapActive && assignedSetDrag.SourceKey != null
                && sets.Any(value => string.Equals(value.Id, assignedSetDrag.SourceKey,
                    StringComparison.Ordinal));
            float setListHeight = UiSpacing.Small + UiSpacing.Pad * (22f + UiSpacing.RowGap)
                + (assignedRows + emptyRoleRows) * (setRowHeight + UiSpacing.RowGap)
                + (gapActive && !sourceInSets ? setRowHeight + UiSpacing.RowGap : 0f)
                + (workSets.Count > 0 ? 22f + UiSpacing.RowGap : 0f);
            UiScrollPane.Draw(list, ref equipmentRightScroll,
                Mathf.Max(list.height, setListHeight), setsScrollOwner,
                delegate(Rect view)
                {
                    UiRows rows = new UiRows(view, setRowHeight, UiSpacing.RowGap);
                    foreach (EquipmentSetRole role in new[]
                    {
                        EquipmentSetRole.Mandatory,
                        EquipmentSetRole.Emergency,
                        EquipmentSetRole.Principal
                    })
                    {
                        DrawRoleHeader(rows, entry, role, sets, tagStates);
                    }

                    if (workSets.Count > 0)
                    {
                        Rect header = rows.Next(22f);
                        WorkPanel.DrawBoldRowText(header, RoleLabel(EquipmentSetRole.WorkType));
                        TooltipHandler.TipRegion(header,
                            AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.JobSetHint",
                                "WorkType sets are global. The active WorkType row is marked Active; edit assignments from the WorkType palette."));
                        for (int i = 0; i < workSets.Count; i++)
                        {
                            WorkTypeSetBinding binding = workSets[i];
                            string workLabel = DefLabel(binding.WorkTypeDefName);
                            string suffix = " · " + workLabel
                                + (binding.Active
                                    ? " · " + AbysmalOrderedWorkText.T("AbysmalOrderedWork.Equipment.Active", "Active")
                                    : "");
                            EquipmentTagState? workState = tagStates.TryGetValue(
                                binding.Set.Id, out EquipmentTagState? foundWorkState)
                                ? foundWorkState : null;
                            if (workState == null && !binding.Active)
                            {
                                workState = PausedTagState(binding.Set, pawnPlan);
                            }
                            DrawAssignedSetRow(rows, entry, EquipmentSetRole.WorkType, binding.Set, i,
                                suffix, binding.Active ? UiColors.SelectionGreen : null,
                                workState);
                        }
                    }
                }, blockDrag: assignedSetDrag.IsAny);
            string? assignedSourceKey = assignedSetDrag.SourceKey;
            if (assignedSetDrag.Active && !string.IsNullOrEmpty(assignedSourceKey))
            {
                EquipmentSet? source = sets.FirstOrDefault(value =>
                    string.Equals(value.Id, assignedSourceKey, StringComparison.Ordinal));
                if (source != null)
                {
                    UiDragGhost.DrawFloating(AssignedSetIcon(source), source.Name,
                        Event.current.mousePosition, new Vector2(0f, setRowHeight),
                        delegate(Rect card)
                        {
                            // R16: resolve the dragged set and its tag state live each
                            // frame so status/color reflect current plan changes.
                            EquipmentSet? live = sets.FirstOrDefault(value =>
                                string.Equals(value.Id, assignedSourceKey, StringComparison.Ordinal));
                            if (live == null)
                            {
                                return;
                            }
                            EquipmentTagState? liveState = null;
                            if (assignedSetDragRole != null)
                            {
                                tagStates.TryGetValue(live.Id, out liveState);
                            }
                            DrawAssignedSetPreview(card, live, liveState);
                        });
                }
            }
        }

    }
}
