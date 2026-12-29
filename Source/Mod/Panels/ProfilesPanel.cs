using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AbysmalOrderedWork.Config;
using AbysmalOrderedWork.Localization;
using AbysmalOrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork
{
    /// <summary>
    /// Internal/expert WorkType structure list and save/pending controls. This panel
    /// edits structural WorkType profiles only (splits/merges/labels/order/givers),
    /// never ModSettings or global libraries. Full mod configuration profiles live in
    /// Advanced → Config profiles. The panel owns its name/initialization state; the
    /// active structure and shared status are passed by the settings host.
    /// </summary>
    internal sealed class ProfilesPanel
    {
        private const int MaxVisibleProfiles = 6;

        private bool initialized;
        private string newProfileName = "";
        private string selectedProfile = "";
        private Vector2 profileScroll;

        internal void Draw(Listing_Standard list, AbysmalOrderedWorkSettings settings, string activeProfile,
            Action<string> setActiveProfile, string status, Action<string> setStatus, Action persistPending)
        {
            list.Gap(UiSpacing.Small);
            list.Label(AbysmalOrderedWorkText.T("AbysmalOrderedWork.Config.WorkTypeStructure.Info",
                "Internal/expert WorkType structure only: splits, merges, labels, action words, descriptions, order, givers and reference. Restart is required/essential for this configuration; pending edits apply on next startup. Full mod configuration profiles (settings + WorkType structure + global libraries) live in Advanced → Config profiles."));
            UiRestartNotice.Draw(list, UiRestartNotice.WorkTypeStructure);
            if (!initialized)
            {
                newProfileName = activeProfile;
                selectedProfile = activeProfile;
                initialized = true;
            }

            list.Label(string.Format(
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Config.WorkTypeStructure.Active",
                    "Active WorkType structure: {0}"),
                activeProfile));

            List<string> profiles = ListProfiles(setStatus);

            Rect saveRow = list.GetRect(PresetDialogMetrics.SaveRowHeight);
            bool clickedSave = UiPresetDialog.DrawSaveRow(saveRow, ref newProfileName,
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Config.WorkTypeStructure.SaveAs", "Save as"),
                PresetDialogMetrics.LabelColumnWidth, null,
                UiPresetDialog.Button(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Config.WorkTypeStructure.SaveCurrent",
                        "Save current as WorkType structure"),
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Config.WorkTypeStructure.SaveCurrentTip",
                        "Save the active WorkType structure (splits, merges, labels, order, givers) as JSON."),
                    true, null, 168f));
            if (clickedSave)
            {
                SaveProfileAs(newProfileName, settings, activeProfile, setActiveProfile, setStatus,
                    persistPending);
            }
            list.Gap(PresetDialogMetrics.Gap);

            DrawProfileList(list, profiles, newProfileName, activeProfile, settings,
                setActiveProfile, setStatus, persistPending);

            list.Gap(PresetDialogMetrics.Gap);
            Rect pendingRow = list.GetRect(PresetDialogMetrics.ActionRowHeight);
            int pendingClicked = UiPresetDialog.DrawActionRow(pendingRow, new[]
            {
                UiPresetDialog.Button(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Config.WorkTypeStructure.WritePending",
                        "Write pending for active WorkType structure"),
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Config.WorkTypeStructure.WritePendingTip",
                        "Write pending WorkType structure edits for the active structure."),
                    true, null, 172f)
            });
            if (pendingClicked == 0)
            {
                WorkConfigProfile captured = WorkConfigProfileBuilder.Capture(settings, activeProfile);
                setStatus(WorkConfigStore.SavePending(captured)
                    ? string.Format(
                        AbysmalOrderedWorkText.T("AbysmalOrderedWork.Config.WorkTypeStructure.WrotePending",
                            "Wrote {0}.pending.json. Applies on next startup."),
                        activeProfile)
                    : AbysmalOrderedWorkText.T("AbysmalOrderedWork.Config.WorkTypeStructure.FailedPending",
                        "Failed to write pending WorkType structure."));
            }

            list.Label(string.Format(
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Config.WorkTypeStructure.Reference", "Reference: {0}"),
                WorkConfigStore.ReferencePath));
            if (!string.IsNullOrEmpty(status))
            {
                list.Label(status);
            }
            list.Gap(UiSpacing.Small);
        }

        private List<string> ListProfiles(Action<string> setStatus)
        {
            try
            {
                Directory.CreateDirectory(WorkConfigStore.ProfilesDirectory);
                return Directory.GetFiles(WorkConfigStore.ProfilesDirectory, "*.json")
                    .Select(Path.GetFileNameWithoutExtension)
                    .Where(n => !string.IsNullOrEmpty(n)
                        && !n.EndsWith(".pending", StringComparison.Ordinal))
                    .Select(n => n ?? "")
                    .Distinct()
                    .OrderBy(n => n, StringComparer.Ordinal)
                    .ToList();
            }
            catch (Exception exception)
            {
                setStatus(string.Format(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Config.WorkTypeStructure.ListError",
                        "Could not list WorkType structures: {0}"),
                    exception.Message));
                return new List<string>();
            }
        }

        private void DrawProfileList(Listing_Standard list, List<string> profiles,
            string nameInput, string activeProfile, AbysmalOrderedWorkSettings settings,
            Action<string> setActiveProfile, Action<string> setStatus, Action persistPending)
        {
            float height = PresetDialogMetrics.ListBodyHeight(profiles.Count, MaxVisibleProfiles);
            Rect listRect = list.GetRect(height);
            if (profiles.Count == 0)
            {
                UiPresetDialog.DrawEmptyState(listRect,
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Config.WorkTypeStructure.Empty",
                        "No saved WorkType structures."));
                return;
            }

            string? toLoad = null;
            string? toOverwrite = null;
            string trimmedInput = (nameInput ?? "").Trim();
            List<string> current = profiles;
            UiScrollPane.Draw(listRect, ref profileScroll,
                Mathf.Max(listRect.height,
                    PresetDialogMetrics.ListContentHeight(current.Count)),
                this, delegate(Rect view)
                {
                    for (int i = 0; i < current.Count; i++)
                    {
                        string profile = current[i];
                        Rect row = new Rect(0f,
                            i * (PresetDialogMetrics.RowHeight + PresetDialogMetrics.RowGap),
                            view.width, PresetDialogMetrics.RowHeight);
                        bool selected = string.Equals(profile, trimmedInput,
                                StringComparison.OrdinalIgnoreCase)
                            || (string.IsNullOrEmpty(trimmedInput)
                                && string.Equals(profile, selectedProfile,
                                    StringComparison.OrdinalIgnoreCase));
                        string selectedStatus = string.Format(
                            AbysmalOrderedWorkText.T("AbysmalOrderedWork.Config.WorkTypeStructure.Selected",
                                "Selected {0}. Applies on next startup."),
                            profile);
                        string tooltip = profile + "\n" + selectedStatus;
                        PresetRowButton[] buttons =
                        {
                            UiPresetDialog.RowButton(PresetRowAction.Load,
                                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.Load", "Load"),
                                selectedStatus),
                            UiPresetDialog.RowButton(PresetRowAction.Overwrite,
                                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Common.Overwrite", "Overwrite"),
                                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Config.WorkTypeStructure.SaveCurrentTip",
                                    "Save the active WorkType structure (splits, merges, labels, order, givers) as JSON."))
                        };
                        PresetRowHit hit = UiPresetDialog.DrawRow(row, profile, null,
                            selected, tooltip, buttons);
                        if (hit.Action == PresetRowAction.Load
                            || hit.Kind == PresetRowHitKind.Activate)
                        {
                            toLoad = profile;
                        }
                        else if (hit.Action == PresetRowAction.Overwrite)
                        {
                            toOverwrite = profile;
                        }
                        else if (hit.Kind == PresetRowHitKind.Select)
                        {
                            selectedProfile = profile;
                            newProfileName = profile;
                        }
                        if (toLoad != null || toOverwrite != null)
                        {
                            break;
                        }
                    }
                });

            if (toLoad != null)
            {
                ActivateProfile(toLoad, setActiveProfile, setStatus);
            }
            else if (toOverwrite != null)
            {
                SaveProfileAs(toOverwrite, settings, activeProfile, setActiveProfile, setStatus,
                    persistPending);
            }
        }

        private void ActivateProfile(string profile, Action<string> setActiveProfile,
            Action<string> setStatus)
        {
            setActiveProfile(profile);
            newProfileName = profile;
            selectedProfile = profile;
            WorkConfigStore.SaveSelectedProfileName(profile);
            setStatus(string.Format(
                AbysmalOrderedWorkText.T("AbysmalOrderedWork.Config.WorkTypeStructure.Selected",
                    "Selected {0}. Applies on next startup."),
                profile));
        }

        private void SaveProfileAs(string requestedName, AbysmalOrderedWorkSettings settings,
            string activeProfile, Action<string> setActiveProfile, Action<string> setStatus,
            Action persistPending)
        {
            string profile = string.IsNullOrWhiteSpace(requestedName)
                ? activeProfile
                : requestedName.Trim();
            if (string.IsNullOrWhiteSpace(profile))
            {
                profile = "default";
            }
            WorkConfigProfile captured = WorkConfigProfileBuilder.Capture(settings, profile);
            if (WorkConfigStore.SaveProfile(captured, true))
            {
                setActiveProfile(profile);
                newProfileName = profile;
                selectedProfile = profile;
                WorkConfigStore.SaveSelectedProfileName(profile);
                persistPending();
                setStatus(string.Format(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Config.WorkTypeStructure.Saved",
                        "Saved {0}.json"),
                    profile));
            }
            else
            {
                setStatus(string.Format(
                    AbysmalOrderedWorkText.T("AbysmalOrderedWork.Config.WorkTypeStructure.FailedSave",
                        "Failed to save {0}.json"),
                    profile));
            }
        }
    }
}
