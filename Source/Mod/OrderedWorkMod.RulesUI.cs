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
        private readonly WorkOrderRulesPanel workOrderRulesPanel = new WorkOrderRulesPanel();
        private readonly OrderEditorPanel orderEditorPanel = new OrderEditorPanel();

        private void EnsureProfileNameInitialized()
        {
            if (profileNameInitialized)
            {
                return;
            }
            activeProfileName = WorkConfigStore.LoadSelectedProfileName();
            profileNameInitialized = true;
        }

        private void DrawSettingsTabs(Rect rect)
        {
            OrderedTabStrip.Draw(rect, new[] { ConfigText("OrderedWork.Config.RulesUI.RulesTab", "Rules"), ConfigText("OrderedWork.Config.RulesUI.GeneralTab", "General") }, settingsTab,
                delegate(int index)
                {
                    if (settingsTab != index)
                    {
                        settingsTab = index;
                        ResetEditorUiState();
                    }
                });
        }

    }
}