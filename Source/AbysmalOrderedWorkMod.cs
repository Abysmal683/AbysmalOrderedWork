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
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork
{
    public partial class AbysmalOrderedWorkMod : Mod
    {
        public static AbysmalOrderedWorkSettings Settings = null!;

        // Per-tab session scroll offsets and measured content heights. Tab selection
        // and scroll state are UI-only and never scribed to settings.
        private readonly SettingsTabScrollState settingsScrollState =
            new SettingsTabScrollState(SettingsTabs.Count);

        private int settingsTab = SettingsTabs.DefaultTab;
        private readonly SplitMergePanel splitMerge = new SplitMergePanel();


        private int dragKind;
        private int dragIndex = -1;
        private float dragStartMouseY;
        private bool dragMoved;
        private bool confirmResetAll;
        private string activeProfileName = "default";

        private bool profileNameInitialized;
        private string profileStatus = "";
        private readonly ProfilesPanel profilesPanel = new ProfilesPanel();

        internal OrderEditorPanel OrderEditor { get { return orderEditorPanel; } }
        internal void SetProfileStatus(string status) { profileStatus = status; }

        public AbysmalOrderedWorkMod(ModContentPack content) : base(content)
        {
            Settings = GetSettings<AbysmalOrderedWorkSettings>();
        }

        public override string SettingsCategory()
        {
            return "Abysmal Ordered Work";
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            EnsureProfileNameInitialized();

            int activeTab = SettingsTabs.ClampTab(settingsTab);
            settingsTab = activeTab;

            Rect tabsRect = new Rect(inRect.x, inRect.y + 60f, inRect.width, 28f);
            DrawSettingsTabs(tabsRect);

            Rect body = new Rect(
                inRect.x,
                tabsRect.yMax,
                inRect.width,
                Mathf.Max(40f, inRect.height - tabsRect.yMax));

            // Use the height measured after last frame's draw. Zero means "not measured yet",
            // so fall back to the body height and let this frame measure the real content.
            Widgets.DrawBoxSolid(body, UiColors.PanelBody);
            Rect scrollBody = body.ContractedBy(16f);
            float contentHeight = settingsScrollState.ResolveContentHeight(activeTab, scrollBody.height);
            Vector2 scroll = new Vector2(
                settingsScrollState.ScrollX(activeTab),
                settingsScrollState.ScrollY(activeTab));
            float measuredContentHeight = contentHeight;
            UiScrollPane.Draw(scrollBody, ref scroll, contentHeight, this, delegate(Rect view)
            {
                Listing_Standard list = new Listing_Standard();
                // Listing_Standard otherwise starts a second column when content exceeds the first
                // frame's provisional view height, which hid the rest of the tab off-screen.
                list.maxOneColumn = true;
                list.Begin(view);

                switch ((SettingsModuleTab)activeTab)
                {
                    case SettingsModuleTab.ClothingEquipment:
                        DrawEquipmentTab(list);
                        break;
                    case SettingsModuleTab.WorkType:
                        DrawWorkTypeTab(list);
                        break;
                    case SettingsModuleTab.SchedulerFocus:
                        DrawSchedulerFocusTab(list);
                        break;
                    case SettingsModuleTab.ZonesSafeZones:
                        DrawZonesSafeZonesTab(list);
                        break;
                    case SettingsModuleTab.AdvancedDiagnostics:
                        DrawAdvancedDiagnosticsTab(list);
                        break;
                    default:
                        DrawGeneralTab(list);
                        break;
                }

                list.End();
                measuredContentHeight = list.CurHeight + SettingsTabs.ContentBottomPadding;
            });
            settingsScrollState.StoreScroll(activeTab, scroll.x, scroll.y);
            settingsScrollState.StoreContentHeight(activeTab, measuredContentHeight);
        }







        // ---------------------------------------------------------------------
        // Split / Merge editor
        // ---------------------------------------------------------------------





























        internal void ResetEditorUiState()
        {
            splitMerge.ResetDrag();
        }










        // ---------------------------------------------------------------------
        // Shared settings helpers
        // ---------------------------------------------------------------------

        private void ResetAllSettings()
        {
            // Settings reset is session-only; the active profile is rebuilt from reference.json
            // without deleting any profile/pending/reference file.
            try
            {
                Settings.autoRecommendNewColony = true;
                Settings.keepDestroyedPawnOrders = false;
                Settings.allowEmptyOrigin = false;
                Settings.workControlHeight = 0f;
                Settings.hideWorkTab = AbysmalOrderedWorkSettings.DefaultHideWorkTab;
                Settings.hideScheduleTab = AbysmalOrderedWorkSettings.DefaultHideScheduleTab;
                Settings.prioritizeLowSkillPassion = true;
                Settings.logCategories = 0;
                Settings.skillFilterLevel = true;
                Settings.skillFilterPassion = true;
                Settings.skillFilterExpertise = false;
                Settings.skillFilterMods = true;
                Settings.lockManualPrimary = false;
                Settings.recommendationPins.Clear();
                Settings.recommendationPins.Add("Patient");
                Settings.recommendationPins.Add("PatientBedRest");
                Settings.recommendationPins.Add("Firefighter");
                Settings.workTypeColors.Clear();
                Settings.skillTintColors.Clear();
                Settings.qualityColors.Clear();
                Settings.autoImportTagsMode = AutoImportRules.DefaultMode;
                Settings.autoImportTagsList.Clear();
                Settings.autoImportTagsIncludeWorkTypes = false;
                Settings.autoImportSchedulerMode = AutoImportRules.DefaultMode;
                Settings.autoImportSchedulerList.Clear();
                Settings.autoImportFocusMode = AutoImportRules.DefaultMode;
                Settings.autoImportFocusList.Clear();
                Settings.workTypeClothingTags.Clear();
                WorkTypeColorRegistry.Invalidate();
                WorkTypeTintRegistry.Invalidate();
                QualityColorRegistry.Invalidate();
                PassionWeightPolicy.ResetToDefaults(Settings);

                string profileName = string.IsNullOrWhiteSpace(activeProfileName) ? "default" : activeProfileName.Trim();
                WorkConfigProfile? reference = WorkConfigStore.LoadReference();
                if (reference != null)
                {
                    WorkConfigProfile clean = WorkConfigProfileService.CloneForProfile(reference, profileName);
                    if (!WorkConfigStore.SaveProfile(clean, true))
                    {
                        throw new IOException("Could not write the reference-based active profile.");
                    }
                    WorkConfigStore.SavePending(clean);
                    AbysmalOrderedWorkStartup.ApplyProfileNow(clean, Settings, this);
                    splitMerge.SelectedGiverType = WorkConfigStore.GetOrderedVisibleWorkTypes(clean).FirstOrDefault()?.defName ?? "";
                }
                else
                {
                    Log.Warning("[Abysmal Ordered Work] Reset skipped active profile: reference.json is missing.");
                    splitMerge.SelectedGiverType = WorkConfigStore.GetOrderedVisibleWorkTypes(
                        WorkConfigStore.LoadEditingProfile(activeProfileName)).FirstOrDefault()?.defName ?? "";
                }

                splitMerge.ResetDrafts();
                ResetEditorUiState();
                dragKind = 0;
                dragIndex = -1;
                splitMerge.EnsureSplitMergeDefaults(activeProfileName);
                Messages.Message(ConfigText("AbysmalOrderedWork.Config.Reset.ConfigReset", "Abysmal Ordered Work config reset."), MessageTypeDefOf.TaskCompletion, false);
            }
            catch (Exception exception)
            {
                Log.Error("[Abysmal Ordered Work] Configuration reset failed: " + exception);
                Messages.Message(ConfigText("AbysmalOrderedWork.Config.Common.ResetFailed",
                    "Configuration reset failed. Profiles and reference files were not deleted."),
                    MessageTypeDefOf.RejectInput, false);
            }
        }









    }
}