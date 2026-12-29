using System;
using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.Config;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.UI;
using AbysmalOrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;
using Abysmal.Framework.UI.Layout;
using Abysmal.Framework.Core;

namespace AbysmalOrderedWork
{
    internal sealed partial class SplitMergePanel
    {
        private void DrawScrollableList(Listing_Standard list, int count, ref float scroll, string owner,
            Action<Rect, int> drawRow)
        {
            int visible = Math.Min(count, MaxVisibleListRows);
            Rect outRect = list.GetRect(visible * SplitMergeRowHeight);
            float contentHeight = count * SplitMergeRowHeight;
            float maxScroll = UiScrollRules.MaxScroll(contentHeight, outRect.height);
            scroll = UiScrollRules.ClampScroll(scroll, maxScroll);
            Vector2 scrollVector = new Vector2(0f, scroll);
            UiScrollPane.Draw(outRect, ref scrollVector, contentHeight, owner, delegate(Rect view)
            {
                for (int i = 0; i < count; i++)
                {
                    drawRow(new Rect(0f, i * SplitMergeRowHeight, view.width,
                        SplitMergeRowHeight - UiSpacing.Micro), i);
                }
            });
            scroll = UiScrollRules.ClampScroll(scrollVector.y, maxScroll);
        }


        private void DrawExistingSplits(Listing_Standard list)
        {
            WorkConfigProfile? profile = LoadEditingProfile();
            if (profile == null)
            {
                return;
            }

            List<KeyValuePair<string, WorkTypeConfig>> splits = profile.WorkTypes
                .Where(pair => pair.Value != null && !pair.Value.Vanilla && !string.IsNullOrEmpty(pair.Value.Base))
                .OrderBy(pair => pair.Value.Label ?? pair.Key, StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (splits.Count == 0)
            {
                list.Label(AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.SplitMerge.NoSplits", "No splits created yet."));
                return;
            }

            list.Label(AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.SplitMerge.Splits", "Existing splits"));
            DrawScrollableList(list, splits.Count, ref splitListScroll, "split-list", delegate(Rect row, int index)
            {
                KeyValuePair<string, WorkTypeConfig> pair = splits[index];
                UiZebra.Draw(row, index);
                Widgets.LabelEllipses(new Rect(row.x + UiSpacing.Pad, row.y, row.width - 184f, 22f),
                    (pair.Value.Label ?? pair.Key) + " · " + pair.Value.Base + " · " + (pair.Value.Givers != null ? pair.Value.Givers.Count : 0));
                if (Widgets.ButtonText(new Rect(row.xMax - 174f, row.y, 80f, 22f),
                    AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.SplitMerge.Edit", "Edit")))
                {
                    MetaDefName = pair.Key;
                    MetaLabel = pair.Value.Label ?? "";
                    MetaDescription = pair.Value.Description ?? "";
                    MetaActionWord = pair.Value.ActionWord ?? "";
                    splitPendingDelete = "";
                    SplitDirty = true;
                }
                bool confirming = splitPendingDelete == pair.Key;
                if (Widgets.ButtonText(new Rect(row.xMax - 88f, row.y, 84f, 22f),
                    confirming
                        ? AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.SplitMerge.ConfirmDelete", "Confirm")
                        : AbysmalOrderedWorkMod.ConfigText("AbysmalOrderedWork.Config.Common.Delete", "Delete")))
                {
                    if (!confirming)
                    {
                        splitPendingDelete = pair.Key;
                    }
                    else
                    {
                        string defName = pair.Key;
                        SafeSplitMergeAction(delegate { DeleteSplit(defName); });
                    }
                }
            });

            if (!string.IsNullOrEmpty(MetaDefName))
            {
                DrawSplitMetadataEditor(list);
            }

        }


    }
}
