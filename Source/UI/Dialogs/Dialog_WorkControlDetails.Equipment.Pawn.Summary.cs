using System;
using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Data;
using AbysmalOrderedWork.Localization;
using AbysmalOrderedWork.Services;
using AbysmalOrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI
{
    public partial class Dialog_WorkControlDetails
    {        private void DrawPawnSummary(Rect area)
        {
            WorkPanel.DrawBoldRowText(new Rect(area.x, area.y, area.width, 22f),
                T("AbysmalOrderedWork.Equipment.CurrentSummary", "Current summary"));
            Rect list = new Rect(area.x, area.y + UiSpacing.RowHeight, area.width, Mathf.Max(0f, area.height - UiSpacing.RowHeight));
            List<EquipmentSummaryRow> summary = EquipmentSummaryBuilder.BuildActual(pawn);
            if (summary.Count == 0)
            {
                Widgets.Label(list, T("AbysmalOrderedWork.Equipment.NoSummary", "No passive benefits from current gear."));
                return;
            }

            float rowHeight = UiCard.RowHeight(true);
            int sections = summary.Select(row => row.Section).Distinct(StringComparer.Ordinal).Count();
            float contentHeight = sections * UiSpacing.CompactRowHeight + summary.Count * (rowHeight + UiSpacing.RowGap) + UiSpacing.RowPadding;
            UiScrollPane.Draw(list, ref equipmentSummaryScroll,
                Mathf.Max(list.height, contentHeight), summaryScrollOwner, delegate(Rect view)
                {
                    UiRows rows = new UiRows(view, rowHeight, UiSpacing.RowGap);
                    string section = "";
                    foreach (EquipmentSummaryRow row in summary)
                    {
                        if (!string.Equals(section, row.Section, StringComparison.Ordinal))
                        {
                            section = row.Section;
                            Widgets.Label(rows.Next(UiSpacing.CompactRowHeight), SummarySectionLabel(section));
                        }
                        Rect rowRect = rows.Next();
                        UiCard.Draw(rowRect, row.Label, row.SubLabel, false, null, row.Tooltip,
                            null, null, false, row.TextColor);
                        if (row.Sources.Count > 0)
                        {
                            UiSourceIcons.Draw(new Rect(rowRect.xMax - 60f, rowRect.y,
                                56f, rowRect.height), row.Sources, 2, UiSpacing.LargeGap);
                        }
                    }
                });
        }


    }
}
