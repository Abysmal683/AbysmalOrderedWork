using System;
using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Localization;
using AbysmalOrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI
{
    /// <summary>
    /// Searchable material picker. Used by the equipment detail preview when a def is stuffable.
    /// </summary>
    internal sealed class Dialog_SearchableStuff : Window
    {
        private readonly List<ThingDef> stuffs;
        private readonly Action<string?> onSelect;
        private string search = "";
        private Vector2 scroll;
        private bool initialSizeComputed;
        private Vector2 computedInitialSize;

        public Dialog_SearchableStuff(List<ThingDef> stuffs, Action<string?> onSelect)
        {
            this.stuffs = stuffs ?? new List<ThingDef>();
            this.onSelect = onSelect;
            doCloseX = true;
            absorbInputAroundWindow = true;
            closeOnAccept = true;
            closeOnCancel = true;
            optionalTitle = T("AbysmalOrderedWork.Equipment.Metadata.ChooseMaterial", "Choose material");
        }

        public override Vector2 InitialSize
        {
            get
            {
                if (!initialSizeComputed)
                {
                    initialSizeComputed = true;
                    const float rowHeight = UiSpacing.ControlHeight;
                    const float searchHeight = 26f;
                    const float gap = UiSpacing.RowPadding;
                    float chromeHeight = searchHeight + gap + UiSpacing.Medium;
                    int rowCap = PanelSizeRules.ResolveRowCap(
                        PanelSizeRules.UsableExtent(Verse.UI.screenHeight,
                            PresetDialogMetrics.ScreenMargin),
                        rowHeight, 0f, chromeHeight);
                    int visibleRows = stuffs.Count <= 0
                        ? 0
                        : (stuffs.Count > rowCap ? rowCap : stuffs.Count);
                    float height = chromeHeight + PresetDialogMetrics.ListContentHeight(
                        visibleRows, rowHeight, 0f);
                    height = PanelSizeRules.ClampWindowHeight(height,
                        PresetDialogMetrics.MinWindowHeight, Verse.UI.screenHeight,
                        PresetDialogMetrics.ScreenMargin);
                    float width = stuffs.Count > rowCap
                        ? 380f + PresetDialogMetrics.ScrollbarGutter
                        : 380f;
                    width = PanelSizeRules.ClampWindowWidth(width, 320f,
                        Verse.UI.screenWidth, PresetDialogMetrics.ScreenMargin);
                    computedInitialSize = new Vector2(width, height);
                }
                return computedInitialSize;
            }
        }

        public override void DoWindowContents(Rect inRect)
        {
            const float gap = UiSpacing.RowPadding;
            Rect searchRect = new Rect(inRect.x, inRect.y, inRect.width, 26f);
            search = UiSearchField.Draw(searchRect, search,
                T("AbysmalOrderedWork.Equipment.Metadata.MaterialSearch", "Search materials."));
            Rect list = new Rect(inRect.x, searchRect.yMax + gap, inRect.width,
                Mathf.Max(0f, inRect.height - searchRect.height - gap - UiSpacing.Medium));
            string term = (search ?? "").Trim();
            List<ThingDef> matches = stuffs
                .Where(stuff => string.IsNullOrEmpty(term)
                    || stuff.LabelCap.ToString().IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0
                    || stuff.defName.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0)
                .OrderBy(stuff => stuff.LabelCap.ToString(), StringComparer.OrdinalIgnoreCase)
                .ThenBy(stuff => stuff.defName, StringComparer.Ordinal)
                .ToList();
            if (matches.Count == 0)
            {
                Widgets.Label(list, T("AbysmalOrderedWork.Equipment.Metadata.NoMaterials", "No materials."));
                return;
            }

            float contentHeight = matches.Count * UiSpacing.ControlHeight + UiSpacing.Small;
            UiScrollPane.Draw(list, ref scroll, contentHeight, this, delegate(Rect view)
            {
                UiRows rows = new UiRows(view, UiSpacing.ControlHeight, 0f);
                bool zebra = false;
                foreach (ThingDef stuff in matches)
                {
                    Rect row = rows.Next();
                    if (zebra)
                    {
                        Widgets.DrawBoxSolid(row, UiColors.RowZebra);
                    }
                    zebra = !zebra;
                    if (Mouse.IsOver(row))
                    {
                        Widgets.DrawHighlight(row);
                    }
                    Widgets.Label(new Rect(row.x + UiSpacing.Pad, row.y + UiSpacing.Micro, Mathf.Max(0f, row.width - UiSpacing.Small), row.height - UiSpacing.Micro),
                        stuff.LabelCap.ToString());
                    TooltipHandler.TipRegion(row, string.IsNullOrWhiteSpace(stuff.description)
                        ? stuff.defName
                        : stuff.description);
                    if (Widgets.ButtonInvisible(row))
                    {
                        onSelect?.Invoke(stuff.defName);
                        Close();
                        return;
                    }
                }
            }, true, 0f);
        }

        private static string T(string key, string fallback)
        {
            return AbysmalOrderedWorkText.T(key, fallback);
        }
    }
}
