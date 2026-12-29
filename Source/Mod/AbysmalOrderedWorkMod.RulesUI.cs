using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using AbysmalOrderedWork.Config;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Services;
using AbysmalOrderedWork.UI;
using AbysmalOrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;
using System.Text;

namespace AbysmalOrderedWork
{
    public partial class AbysmalOrderedWorkMod : Mod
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
            string[] labels = new string[SettingsTabs.Count];
            for (int i = 0; i < labels.Length; i++)
            {
                labels[i] = ConfigText(SettingsTabs.LabelKey(i), SettingsTabs.LabelFallback(i));
            }
            OrderedTabStrip.Draw(rect, labels, settingsTab,
                delegate(int index)
                {
                    index = SettingsTabs.ClampTab(index);
                    if (settingsTab != index)
                    {
                        settingsTab = index;
                        ResetEditorUiState();
                        InvalidateAutoImportUiCaches();
                    }
                });
        }

    }
}