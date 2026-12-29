using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using OrderedWork.Config;
using OrderedWork.Core;
using OrderedWork.Localization;
using OrderedWork.Services;
using OrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace OrderedWork.UI
{
    public sealed partial class Dialog_EquipmentEditor
    {
        private static bool GroupTargetBefore(Rect rect, UiDragState drag, int index)
        {
            float ratio = (Event.current.mousePosition.y - rect.y) / Mathf.Max(1f, rect.height);
            if (drag.IsTarget(index))
            {
                if (ratio < 0.35f)
                {
                    return true;
                }
                if (ratio > 0.65f)
                {
                    return false;
                }
                return drag.TargetBefore;
            }
            return ratio < 0.5f;
        }
        private static string GroupedDragKey(ApparelSlotKey cell, string defName)
        {
            return cell.BodyDefName + "|" + cell.BodyPartGroupDefName + "|"
                + cell.ApparelLayerDefName + "::" + defName;
        }
    }
}