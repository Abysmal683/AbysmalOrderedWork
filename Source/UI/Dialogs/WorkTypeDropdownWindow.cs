using System;
using System.Collections.Generic;
using System.Linq;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.UI.Layout;
using UnityEngine;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI
{
    /// <summary>
    /// Compact reusable WorkType dropdown for Mod Settings. The selected type is excluded
    /// from the list and the panel is capped at 10 rows, matching the Work Control combo.
    /// </summary>
    internal sealed class WorkTypeDropdownWindow : Window
    {
        private const float RowHeight = 24f;

        private readonly string title;
        private readonly List<WorkTypeDef> types;
        private readonly Action<WorkTypeDef> onSelect;
        private readonly Func<WorkTypeDef, string>? label;
        private Vector2 scroll;
        private bool initialSizeComputed;
        private Vector2 computedInitialSize;

        internal WorkTypeDropdownWindow(
            string title,
            IEnumerable<WorkTypeDef> types,
            WorkTypeDef? selected,
            Action<WorkTypeDef> onSelect,
            Func<WorkTypeDef, string>? label = null)
        {
            this.title = title;
            this.types = (types ?? Enumerable.Empty<WorkTypeDef>())
                .Where(t => t != null && t != selected)
                .ToList();
            this.onSelect = onSelect;
            this.label = label;
            doCloseX = true;
            closeOnClickedOutside = true;
            absorbInputAroundWindow = true;
            resizeable = false;
        }

        public override Vector2 InitialSize
        {
            get
            {
                if (!initialSizeComputed)
                {
                    initialSizeComputed = true;
                    computedInitialSize = ComputeInitialSize();
                }
                return computedInitialSize;
            }
        }

        private Vector2 ComputeInitialSize()
        {
            const float headerHeight = 24f;
            float chromeHeight = headerHeight + StandardMargin * 2f;
            int rowCap = PanelSizeRules.ResolveRowCap(
                PanelSizeRules.UsableExtent(Verse.UI.screenHeight,
                    PresetDialogMetrics.ScreenMargin),
                RowHeight, 0f, chromeHeight);
            int visibleRows = types.Count <= 0
                ? 1
                : (types.Count > rowCap ? rowCap : types.Count);
            float height = chromeHeight + visibleRows * RowHeight;
            height = PanelSizeRules.ClampWindowHeight(height, 0f, Verse.UI.screenHeight,
                PresetDialogMetrics.ScreenMargin);
            float width = PanelSizeRules.ClampWindowWidth(340f, 240f,
                Verse.UI.screenWidth, PresetDialogMetrics.ScreenMargin);
            return new Vector2(width, height);
        }

        public override void DoWindowContents(Rect inRect)
        {
            Widgets.Label(new Rect(0f, 0f, inRect.width, 22f), title);

            Rect viewport = new Rect(0f, UiSpacing.ControlHeight, inRect.width, inRect.height - UiSpacing.ControlHeight);
            UiScrollPane.Draw(viewport, ref scroll, Mathf.Max(viewport.height, types.Count * RowHeight), this, delegate(Rect view)
            {
                for (int i = 0; i < types.Count; i++)
                {
                    WorkTypeDef type = types[i];
                    Rect row = new Rect(0f, i * RowHeight, view.width, RowHeight - UiSpacing.Micro);
                    UiZebra.Draw(row, i);
                    if (Mouse.IsOver(row))
                    {
                        Widgets.DrawBoxSolid(row, UiColors.RowZebra);
                    }
                    string text = label != null ? label(type) : WorkTypePaletteView.DisplayName(type);
                    Widgets.LabelEllipses(row, text);
                    TooltipHandler.TipRegion(row, text);
                    if (Widgets.ButtonInvisible(row))
                    {
                        if (onSelect != null)
                        {
                            onSelect(type);
                        }
                        Close(true);
                    }
                }
            });
        }
    }
}
