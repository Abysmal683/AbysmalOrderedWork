using System;
using System.Collections.Generic;
using AbysmalOrderedWork.Config;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Data;
using AbysmalOrderedWork.Services;
using AbysmalOrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI
{
    /// <summary>
    /// Zone tab of the pawn detail window. The window entry and shared state live
    /// here; the normal zone column lives in Zone.Normal.cs, the safe-zone column in
    /// Zone.Safe.cs and the pawn zone clipboard in Zone.Clipboard.cs.
    /// </summary>
    public partial class Dialog_WorkControlDetails
    {
        private const float ZoneResetConfirmSeconds = 5f;

        private Map? detailZoneMap;
        private bool detailZoneInitialized;
        private bool detailZoneMissing;
        private bool detailZoneResetArmed;
        private float detailZoneResetUntil;

        private void DrawZoneModule(Rect moduleRect)
        {
            EnsureZoneState();
            UiPanel.Draw(moduleRect, UiColors.PanelBody, body =>
            {
                GUI.BeginGroup(body);
                try
                {
                    DrawZoneModuleBody(new Rect(0f, 0f, body.width, body.height));
                }
                finally
                {
                    GUI.EndGroup();
                    Text.Font = GameFont.Small;
                }
            });
        }

        private void DrawZoneModuleBody(Rect content)
        {
            if (!AbysmalOrderedWorkSettings.ZoneSystemEnabled)
            {
                return;
            }
            if (!AbysmalOrderedWorkSettings.SafeZoneFeatureEnabled)
            {
                DrawZoneAssignmentSection(new Rect(0f, 0f, content.width,
                    content.height));
                return;
            }
            Rect[] columns = UiFlex.Columns(new Rect(0f, 0f, content.width, content.height),
                UiSpacing.Small, 1.15f, 1f);
            DrawZoneAssignmentSection(columns[0]);
            DrawPawnSafeZoneSection(columns[1]);
        }
    }
}
