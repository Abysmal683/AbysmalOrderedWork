using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using OrderedWork.Config;
using OrderedWork.Core;
using OrderedWork.Services;
using OrderedWork.UI;
using OrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;
using System.Text;

namespace OrderedWork
{
    public partial class OrderedWorkMod : Mod
    {
        private readonly UiDragState reorderDrag = new UiDragState("reorder");

        internal static void DrawReorderRowSurface(Rect row, string label, bool hovered, bool preview)
        {
            if (preview)
            {
                Widgets.DrawBoxSolid(row, UiColors.Card);
                UiBorder.Draw(row, UiBorderStyle.Standard, false, false);
            }
            else if (hovered)
            {
                Widgets.DrawHighlight(row);
            }
            Widgets.LabelEllipses(new Rect(row.x + 4f, row.y, row.width - 30f, row.height), label);
            Widgets.Label(new Rect(row.xMax - 24f, row.y, 20f, row.height), "≡");
        }

        internal static string ConfigText(string key, string fallback)
        {
            return OrderedWork.Localization.OrderedWorkText.T(key, fallback);
        }

        private readonly HashSet<string> collapsedSettingsSections = new HashSet<string>();

        /// <summary>
        /// Settings section header with its divider. Sections start expanded, so only the
        /// keys the user explicitly collapsed are remembered; returns whether the body shows.
        /// </summary>
        internal bool DrawSettingsSection(Listing_Standard list, string key, string title)
        {
            bool expanded = !collapsedSettingsSections.Contains(key);
            bool next = UiCollapsibleSection.Header(list, title, expanded);
            if (next != expanded)
            {
                if (next) collapsedSettingsSections.Remove(key);
                else collapsedSettingsSections.Add(key);
            }
            return next;
        }

        /// <summary>
        /// One-line settings slider: shared row rect and integer rounding so every slider
        /// row keeps the same height and behavior.
        /// </summary>
        private static void DrawSettingsSlider(Listing_Standard list, ref int value, float min, float max, string label)
        {
            value = Mathf.RoundToInt(Widgets.HorizontalSlider(
                list.GetRect(UiSpacing.ControlHeight), value, min, max, true, label));
        }
        internal static string WorkTypeTooltip(string defName)
        {
            WorkTypeDef wt = DefDatabase<WorkTypeDef>.GetNamedSilentFail(defName);
            if (wt == null)
            {
                return defName;
            }
            string text = wt.labelShort + "\n\n" + (wt.description ?? "");
            List<WorkGiverDef> givers = DefDatabase<WorkGiverDef>.AllDefsListForReading
                .Where(g => g.workType == wt)
                .OrderByDescending(g => g.priorityInType)
                .ToList();
            if (givers.Count > 0)
            {
                text += "\n\n" + ConfigText("OrderedWork.Config.Helpers.WorkGivers", "WorkGivers:");
                foreach (WorkGiverDef giver in givers)
                {
                    text += "\n- " + giver.defName;
                }
            }
            return text;
        }

        internal static string GiverTooltip(WorkGiverDef giver)
        {
            if (giver == null)
            {
                return "";
            }
            string text = giver.defName;
            if (giver.workType != null)
            {
                text += "\n" + ConfigText("OrderedWork.Config.Helpers.WorkType", "Work type: ") + giver.workType.labelShort;
            }
            return text;
        }

        /// <summary>
        /// R16 shared row reorder coordinator for the settings panels: every list
        /// passes its kind and row rects, while <see cref="UiDragState"/> tracks the
        /// source/target midpoint and <see cref="UiDragGhost"/> draws the destination
        /// gap or insertion line, lifted source and exact floating preview. The
        /// existing mod drag fields keep the active kind and drag threshold.
        /// </summary>
        internal void BeginReorderDragFrame()
        {
            if (dragKind == 0 && reorderDrag.IsAny)
            {
                ResetReorderDragState();
                return;
            }
            if (reorderDrag.CancelIfReleased())
            {
                ResetReorderDragState();
            }
        }

        private void ResetReorderDragState()
        {
            reorderDrag.Cancel();
            dragKind = 0;
            dragIndex = -1;
            dragMoved = false;
            dragStartMouseY = 0f;
        }

        internal bool IsReorderDragging(int kind)
        {
            return dragKind == kind && reorderDrag.IsAny;
        }

        internal int ReorderSourceIndex(int kind)
        {
            return dragKind == kind && reorderDrag.IsAny ? dragIndex : -1;
        }

        internal int ReorderTargetIndex(int kind)
        {
            return dragKind == kind && reorderDrag.Active ? reorderDrag.TargetIndex : -1;
        }

        internal bool ReorderTargetBefore(int kind)
        {
            return dragKind == kind && reorderDrag.Active && reorderDrag.TargetBefore;
        }

        internal int ReorderGapIndex(int kind, bool bodyMode)
        {
            return dragKind == kind ? UiDragGhost.GapIndex(reorderDrag, bodyMode) : UiDragGap.NoGap;
        }

        internal void HandleReorderRowInput(int kind, int index, string key, Rect row)
        {
            if (row.width <= 0f || row.height <= 0f)
            {
                return;
            }
            Event current = Event.current;
            if (current == null)
            {
                return;
            }
            if (current.type == EventType.MouseDown && current.button == 0
                && dragKind == 0 && !reorderDrag.IsAny && row.Contains(current.mousePosition))
            {
                reorderDrag.Begin(index, key, current.mousePosition);
                dragKind = kind;
                dragIndex = index;
                dragStartMouseY = current.mousePosition.y;
                dragMoved = false;
                current.Use();
                return;
            }
            if (dragKind != kind || !reorderDrag.IsAny)
            {
                return;
            }
            if (current.type == EventType.MouseDrag)
            {
                if (!dragMoved && Mathf.Abs(current.mousePosition.y - dragStartMouseY) > 4f)
                {
                    dragMoved = true;
                }
                if (dragMoved && row.Contains(current.mousePosition))
                {
                    reorderDrag.Hover(new UiDragTarget(index, key,
                            UiDragGhost.IsBefore(row, UiDragAxis.Horizontal, current.mousePosition)),
                        current.mousePosition);
                }
            }
        }

        internal void EndReorderRows(int kind, int count, Action<int, int> move)
        {
            Event current = Event.current;
            if (dragKind != kind || !reorderDrag.IsAny || current == null)
            {
                return;
            }
            if (current.type == EventType.MouseDrag && dragMoved)
            {
                current.Use();
            }
            if (current.type != EventType.MouseUp)
            {
                return;
            }
            bool completed = reorderDrag.TryComplete(out UiDragResult result);
            int sourceIndex = result.SourceIndex;
            int targetIndex = completed
                ? EquipmentInventoryViewRules.MoveTargetIndex(sourceIndex, result.TargetIndex,
                    result.Before, count)
                : -1;
            ResetReorderDragState();
            if (completed && targetIndex >= 0 && targetIndex != sourceIndex)
            {
                move?.Invoke(sourceIndex, targetIndex);
            }
            current.Use();
        }

        internal static bool SafeUiAction(Action action, string context)
        {
            try
            {
                action?.Invoke();
                return true;
            }
            catch (Exception exception)
            {
                Log.Error("[Ordered Work] " + context + " failed: " + exception);
                Messages.Message(ConfigText("OrderedWork.Config.Common.ActionFailed",
                    "The action could not be completed. Check Player.log."), MessageTypeDefOf.RejectInput, false);
                return false;
            }
        }

        private void MoveWorkTypeProfile(List<WorkTypeDef> ordered, int from, int to)
        {
            if (ordered == null || from < 0 || from >= ordered.Count || to < 0 || to >= ordered.Count || from == to)
            {
                return;
            }
            WorkTypeDef item = ordered[from];
            ordered.RemoveAt(from);
            ordered.Insert(to, item);
            WorkConfigProfile profile = WorkConfigStore.LoadEditingProfile(activeProfileName);
            if (profile == null)
            {
                return;
            }
            for (int i = 0; i < ordered.Count; i++)
            {
                if (profile.WorkTypes.TryGetValue(ordered[i].defName, out WorkTypeConfig? config) && config != null)
                {
                    config.Order = i;
                }
            }
            CommitProfile(profile);
        }

        internal void CommitProfile(WorkConfigProfile profile)
        {
            if (profile == null)
            {
                return;
            }
            try
            {
                if (!WorkConfigStore.SaveProfile(profile, true))
                {
                    Log.Error("[Ordered Work] Could not save the active profile; apply skipped.");
                    Messages.Message(ConfigText("OrderedWork.Config.Common.ProfileSaveFailed",
                        "The profile could not be saved. Your current game state was not changed."),
                        MessageTypeDefOf.RejectInput, false);
                    return;
                }
                if (!WorkConfigStore.SavePending(profile))
                {
                    Log.Warning("[Ordered Work] Active profile saved, but pending state failed.");
                }
                OrderedWorkStartup.ApplyProfileNow(profile, Settings, this);
            }
            catch (Exception exception)
            {
                Log.Error("[Ordered Work] CommitProfile failed: " + exception);
                Messages.Message(ConfigText("OrderedWork.Config.Common.ProfileApplyFailed",
                    "The profile was not applied. Check Player.log and restart RimWorld."),
                    MessageTypeDefOf.RejectInput, false);
            }
        }

        public static void DebugLog(string message, OrderedWorkLogCategory category = OrderedWorkLogCategory.Config)
        {
            if (Settings == null || (Settings.logCategories & (int)category) == 0)
            {
                return;
            }
            Log.Message("[OrderedWork] " + message);
        }

        private void MoveRecommendationPin(int from, int to)
        {
            List<string> pins = Settings.recommendationPins;
            if (pins == null || from < 0 || from >= pins.Count || to < 0 || to >= pins.Count || from == to)
            {
                return;
            }
            string item = pins[from];
            pins.RemoveAt(from);
            pins.Insert(to, item);
        }

        private void ApplyTestDenseRank()
        {
            try
            {
                if (Find.CurrentMap == null)
                {
                    Log.Warning("[Ordered Work] No map loaded.");
                    return;
                }

                List<string> available = DefDatabase<WorkTypeDef>.AllDefsListForReading
                    .Where(w => w.visible)
                    .Select(w => w.defName)
                    .ToList();

                List<string> order = WorkConfigStore.GetOrderedVisibleWorkTypes(
                    WorkConfigStore.LoadEditingProfile(activeProfileName)).Select(w => w.defName).ToList();
                order = DenseRank.NormalizeOrder(order, available);
                if (order.Count == 0)
                {
                    Log.Warning("[Ordered Work] No visible work types available for the dense rank test.");
                    return;
                }

                Dictionary<string, int> ranks = DenseRank.BuildRanks(order, available);
                int max = Math.Max(4, order.Count);

                FieldInfo? prioritiesField = typeof(Pawn_WorkSettings).GetField(
                    "priorities",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                bool loggedDirectMode = false;

                int colonists = 0;
                foreach (Pawn pawn in Find.CurrentMap.mapPawns.FreeColonists)
                {
                    Pawn_WorkSettings ws = pawn.workSettings;
                    if (ws == null)
                    {
                        continue;
                    }

                    DefMap<WorkTypeDef, int>? priorities = prioritiesField != null
                        ? prioritiesField.GetValue(ws) as DefMap<WorkTypeDef, int>
                        : null;

                    foreach (WorkTypeDef wt in DefDatabase<WorkTypeDef>.AllDefsListForReading)
                    {
                        int rank;
                        int value = ranks.TryGetValue(wt.defName, out rank) ? rank : 0;
                        if (priorities != null)
                        {
                            priorities[wt] = value;
                        }
                        else
                        {
                            ws.SetPriority(wt, value);
                        }
                    }

                    if (priorities != null && !loggedDirectMode)
                    {
                        Log.Message("[Ordered Work] Dense rank test using direct priorities map (bypasses the SetPriority clamp).");
                        loggedDirectMode = true;
                    }

                    ws.Notify_UseWorkPrioritiesChanged();

                    WorkTypeDef firstWorkType = DefDatabase<WorkTypeDef>.GetNamedSilentFail(order[0]);
                    WorkTypeDef lastWorkType = DefDatabase<WorkTypeDef>.GetNamedSilentFail(order[order.Count - 1]);
                    string firstPriority = firstWorkType != null ? ws.GetPriority(firstWorkType).ToString() : "n/a";
                    string lastPriority = lastWorkType != null ? ws.GetPriority(lastWorkType).ToString() : "n/a";
                    Log.Message("[Ordered Work] Dense rank test " + pawn.LabelShort + ": max=" + max + ", count=" + order.Count + ", first=" + order[0] + "=" + firstPriority + ", last=" + order[order.Count - 1] + "=" + lastPriority);
                    colonists++;
                }

                Log.Message("[Ordered Work] Dense rank test applied to " + colonists + " colonist(s).");
            }
            catch (Exception ex)
            {
                Log.Error("[Ordered Work] Dense rank test failed: " + ex);
            }
        }

        internal static void HandleCtrlWheel(Rect area, float maxScroll, ref float scroll, float step)
        {
            if (maxScroll <= 0f)
            {
                return;
            }

            Event current = Event.current;
            if (current.type != EventType.ScrollWheel || !Mouse.IsOver(area))
            {
                return;
            }

            bool ctrl = current.control || Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
            if (!ctrl)
            {
                return;
            }

            ApplyWheelStep(current, maxScroll, ref scroll, step);
            current.Use();
        }

        internal static void ApplyWheelStep(Event current, float maxScroll, ref float scroll, float step)
        {
            float delta = current.delta.y;
            if (Mathf.Abs(delta) <= 0.001f)
            {
                return;
            }
            scroll = Mathf.Clamp(scroll + (delta > 0f ? step : -step), 0f, maxScroll);
        }

    }
}