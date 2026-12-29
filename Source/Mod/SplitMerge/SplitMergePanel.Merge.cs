using System;
using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.Config;
using AbysmalOrderedWork.UI;
using AbysmalOrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork
{
    internal sealed partial class SplitMergePanel
    {
        internal void SaveMerge(List<string> givers)
        {
            if (givers == null || givers.Count == 0)
            {
                return;
            }
            if (DefDatabase<WorkTypeDef>.GetNamedSilentFail(MergeTarget) == null || MergeTarget == MergeOrigin)
            {
                return;
            }

            WorkConfigProfile? profile = LoadEditingProfile();
            if (profile == null
                || !profile.WorkTypes.TryGetValue(MergeOrigin, out WorkTypeConfig? origin)
                || origin == null
                || !profile.WorkTypes.TryGetValue(MergeTarget, out WorkTypeConfig? target)
                || target == null)
            {
                return;
            }

            List<string> incoming = givers.Distinct().ToList();
            target.Givers = target.Givers ?? new List<GiverConfig>();
            List<string> targetOrder = target.Givers
                .Where(g => g != null).OrderBy(g => g.Order).Select(g => g.DefName).ToList();
            foreach (string giverName in incoming)
            {
                if (!targetOrder.Contains(giverName))
                {
                    targetOrder.Add(giverName);
                }
            }

            foreach (string giverName in incoming)
            {
                foreach (WorkTypeConfig workType in profile.WorkTypes.Values)
                {
                    if (workType != null && workType.Givers != null)
                    {
                        workType.Givers.RemoveAll(g => g != null && g.DefName == giverName);
                        for (int i = 0; i < workType.Givers.Count; i++)
                        {
                            workType.Givers[i].Order = i;
                        }
                    }
                }
                target.Givers.Add(new GiverConfig
                {
                    DefName = giverName,
                    Order = target.Givers.Count,
                    Mod = DefDatabase<WorkGiverDef>.GetNamedSilentFail(giverName)?.modContentPack?.PackageId ?? ""
                });
            }
            target.Givers = targetOrder.Select((name, index) =>
            {
                GiverConfig giver = target.Givers.FirstOrDefault(g => g != null && g.DefName == name);
                if (giver == null)
                {
                    giver = new GiverConfig { DefName = name };
                }
                giver.Order = index;
                return giver;
            }).ToList();

            // An emptied split cannot exist in the canonical profile. Vanilla types stay
            // hidden until another mod gives them content.
            if (!origin.Vanilla && (origin.Givers == null || origin.Givers.Count == 0))
            {
                profile.WorkTypes.Remove(MergeOrigin);
            }
            if (origin.Vanilla && (origin.Givers == null || origin.Givers.Count == 0))
            {
                origin.Visible = false;
            }
            host.CommitProfile(profile);
            Messages.Message(string.Format(AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.SplitMerge.MergeSaved", "Merge saved for {0} (restart to apply)."), MergeTarget), MessageTypeDefOf.TaskCompletion, false);
            MergeDraft.Clear();
            host.ResetGiverOrderDraft();
            MergeTargetScroll = 0f;
            MergeDirty = false;
        }



        internal void DrawMergeEditor(Listing_Standard list)
        {
            EnsureSplitMergeDefaults();

            Rect selectorRect = list.GetRect(UiSpacing.RowHeight);
            float selectorHalf = (selectorRect.width - UiSpacing.Small) * 0.5f;
            DrawWorkTypeSelector(new Rect(selectorRect.x, selectorRect.y, selectorHalf, UiSpacing.RowHeight),
                AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.SplitMerge.Origin", "Origin: "), MergeOrigin, AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.SplitMerge.SelectOrigin", "Select origin work type"), delegate(string defName)
                {
                    MergeOrigin = defName;
                    MergeDraft.Clear();
                    MergeOriginScroll = 0f;
                    MergeTargetScroll = 0f;
                    if (MergeTarget == MergeOrigin)
                    {
                        MergeTarget = "";
                    }
                });
            DrawWorkTypeSelector(new Rect(selectorRect.x + selectorHalf + UiSpacing.Small, selectorRect.y, selectorHalf, UiSpacing.RowHeight),
                AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.SplitMerge.Target", "Target: "), MergeTarget, AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.SplitMerge.SelectTarget", "Select merge target"), delegate(string defName)
                {
                    MergeTarget = defName;
                    MergeDropIndex = -1;
                },
                MergeOrigin);

            list.Gap(UiSpacing.Pad);
            List<WorkGiverDef> originGivers = GiversForWorkType(MergeOrigin);
            List<string> originNames = originGivers.Select(g => g.defName).ToList();
            HashSet<string> draftSet = new HashSet<string>(MergeDraft);
            List<string> existingTarget = GiversForWorkType(MergeTarget).Select(g => g.defName).ToList();

            Rect headerRect = list.GetRect(UiSpacing.CompactRowHeight);
            float columnWidth = (headerRect.width - UiSpacing.MediumLarge) * 0.5f;
            Widgets.Label(new Rect(headerRect.x, headerRect.y, columnWidth, UiSpacing.CompactRowHeight),
                string.Format(AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.SplitMerge.OriginGivers", "Origin givers ({0})"), originNames.Count));
            Widgets.Label(new Rect(headerRect.x + columnWidth + UiSpacing.MediumLarge, headerRect.y, columnWidth, UiSpacing.CompactRowHeight),
                string.Format(AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.SplitMerge.MergeDest", "Destination ({0} fixed + {1} incoming)"), existingTarget.Count, MergeDraft.Count));

            Rect columnsRect = list.GetRect(SplitMergeColumnHeight);
            Rect left = new Rect(columnsRect.x, columnsRect.y, columnWidth, SplitMergeColumnHeight);
            Rect right = new Rect(columnsRect.x + columnWidth + UiSpacing.MediumLarge, columnsRect.y, columnWidth, SplitMergeColumnHeight);
            Widgets.DrawBoxSolid(left, UiColors.ColumnBackground);
            Widgets.DrawBoxSolid(right, UiColors.ColumnBackground);
            OriginArea = left;
            DestArea = right;
            MergeDropIndex = -1;

            DrawGiverColumn(left, originNames, draftSet, true, true, ref MergeOriginScroll, AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.SplitMerge.InMerge", "(in merge)"), 1);
            DrawMergeDestinationColumn(right, existingTarget, MergeDraft, ref MergeTargetScroll);

            if (DragSide == 2 && DragMergeMode && DragMoved && MergeDropIndex >= 0)
            {
                list.Label(string.Format(AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.SplitMerge.Drop", "Drop \"{0}\" at destination position {1}."), DragGiver, existingTarget.Count + MergeDropIndex + 1));
            }

            Rect actionsRect = list.GetRect(30f);
            float buttonWidth = Mathf.Min(150f, (actionsRect.width - UiSpacing.MediumLarge) / UiSpacing.Pad);
            Rect selectedRect = new Rect(actionsRect.x, actionsRect.y, buttonWidth, UiSpacing.RowHeight);
            Rect allRect = new Rect(selectedRect.xMax + UiSpacing.RowPadding, actionsRect.y, buttonWidth, UiSpacing.RowHeight);
            Rect cancelRect = new Rect(allRect.xMax + UiSpacing.RowPadding, actionsRect.y, buttonWidth, UiSpacing.RowHeight);

            string? selectedWarning = MergeValidationWarning(false);
            string? allWarning = MergeValidationWarning(true);
            if (UiButtonBar.Button(selectedRect, AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.SplitMerge.MergeSelected", "Merge selected"), string.IsNullOrEmpty(selectedWarning), AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.SplitMerge.MergeSelectedTip", "Move the selected origin Givers into the target.")))
            {
                SafeSplitMergeAction(delegate { SaveMerge(MergeDraft); });
            }
            if (UiButtonBar.Button(allRect, AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.SplitMerge.MergeAll", "Merge all"), string.IsNullOrEmpty(allWarning), AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.SplitMerge.MergeAllTip", "Move every origin Giver into the target.")))
            {
                SafeSplitMergeAction(delegate { SaveMerge(originNames); });
            }
            if (UiButtonBar.Button(cancelRect, AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.SplitMerge.CancelDraft", "Cancel draft"), MergeDirty, AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.SplitMerge.CancelDraftTip", "Clear the unsaved draft only.")))
            {
                MergeDraft.Clear();
                MergeTargetScroll = 0f;
                MergeDirty = false;
            }
            if (!string.IsNullOrEmpty(selectedWarning))
            {
                DrawInlineWarning(list, string.Format(AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.SplitMerge.WarningSelected", "Merge selected: {0}"), selectedWarning));
            }
            if (!string.IsNullOrEmpty(allWarning))
            {
                DrawInlineWarning(list, string.Format(AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.SplitMerge.WarningAll", "Merge all: {0}"), allWarning));
            }

            HandleSplitMergeDrag();
            list.Gap(UiSpacing.Small);
            DrawMergeCandidates(list);
        }


        internal string? MergeValidationWarning(bool all)
        {
            if (DefDatabase<WorkTypeDef>.GetNamedSilentFail(MergeOrigin) == null)
            {
                return AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.SplitMerge.WarnSelectOrigin", "Select a valid origin work type.");
            }
            if (DefDatabase<WorkTypeDef>.GetNamedSilentFail(MergeTarget) == null)
            {
                return AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.SplitMerge.WarnDifferentTarget", "Select a different target work type.");
            }
            if (MergeTarget == MergeOrigin)
            {
                return AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.SplitMerge.WarnTargetDifferent", "Target must be a different work type.");
            }
            List<WorkGiverDef> originGivers = GiversForWorkType(MergeOrigin);
            if (all)
            {
                if (originGivers.Count == 0)
                {
                    return AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.SplitMerge.WarnNoGivers", "Origin work type has no givers to move.");
                }
                if (!AbysmalOrderedWorkMod.Settings.allowEmptyOrigin)
                {
                    return AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.SplitMerge.WarnMergeAllEmpty", "Merge all would leave the origin empty. Enable 'Allow empty origin' to confirm.");
                }
                return null;
            }
            if (MergeDraft.Count == 0)
            {
                return AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.SplitMerge.WarnDragMerge", "Drag at least one origin giver into Merge destination.");
            }
            if (!AbysmalOrderedWorkMod.Settings.allowEmptyOrigin && MergeDraft.Count >= originGivers.Count)
            {
                return AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.SplitMerge.WarnMergeSelectedEmpty", "Merge selected would leave the origin empty. Enable 'Allow empty origin' to confirm.");
            }
            foreach (string giver in MergeDraft)
            {
                if (!GiverBelongsTo(giver, MergeOrigin))
                {
                    return AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.SplitMerge.WarnMergeGiversBelong", "Every merge giver must belong to the selected origin.");
                }
            }
            return null;
        }





    }
}
