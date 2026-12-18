using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OrderedWork.Config;
using OrderedWork.Localization;
using OrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;

namespace OrderedWork
{
    /// <summary>
    /// Profile list and save/pending controls. The panel owns its name/initialization
    /// state; the active profile and shared status are passed by the settings host.
    /// </summary>
    internal sealed class ProfilesPanel
    {
        private const int MaxVisibleProfiles = 6;

        private bool initialized;
        private string newProfileName = "";
        private string selectedProfile = "";
        private Vector2 profileScroll;

        internal void Draw(Listing_Standard list, OrderedWorkSettings settings, string activeProfile,
            Action<string> setActiveProfile, string status, Action<string> setStatus, Action persistPending)
        {
            list.Gap(UiSpacing.Small);
            list.Label(OrderedWorkText.T("OrderedWork.Config.Profiles.Info",
                "Global JSON profiles (pending edits apply on restart):"));
            if (!initialized)
            {
                newProfileName = activeProfile;
                selectedProfile = activeProfile;
                initialized = true;
            }

            list.Label(string.Format(
                OrderedWorkText.T("OrderedWork.Profiles.Active", "Active profile: {0}"),
                activeProfile));

            List<string> profiles = ListProfiles(setStatus);

            Rect saveRow = list.GetRect(PresetDialogMetrics.SaveRowHeight);
            bool clickedSave = UiPresetDialog.DrawSaveRow(saveRow, ref newProfileName,
                OrderedWorkText.T("OrderedWork.Config.Profiles.SaveAs", "Save as"),
                PresetDialogMetrics.LabelColumnWidth, null,
                UiPresetDialog.Button(
                    OrderedWorkText.T("OrderedWork.Config.Profiles.SaveCurrent",
                        "Save current as profile"),
                    OrderedWorkText.T("OrderedWork.Config.Profiles.SaveCurrentTip",
                        "Save the active profile as JSON."),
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
                    OrderedWorkText.T("OrderedWork.Config.Profiles.WritePending",
                        "Write pending for active profile"),
                    OrderedWorkText.T("OrderedWork.Config.Profiles.WritePendingTip",
                        "Write pending edits for the active profile."),
                    true, null, 172f)
            });
            if (pendingClicked == 0)
            {
                WorkConfigProfile captured = WorkConfigProfileBuilder.Capture(settings, activeProfile);
                setStatus(WorkConfigStore.SavePending(captured)
                    ? string.Format(
                        OrderedWorkText.T("OrderedWork.Config.Profiles.WrotePending",
                            "Wrote {0}.pending.json. Apply on next startup."),
                        activeProfile)
                    : OrderedWorkText.T("OrderedWork.Config.Profiles.FailedPending",
                        "Failed to write pending profile."));
            }

            list.Label(string.Format(
                OrderedWorkText.T("OrderedWork.Config.Profiles.Reference", "Reference: {0}"),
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
                    OrderedWorkText.T("OrderedWork.Config.Profiles.ListError",
                        "Could not list profiles: {0}"),
                    exception.Message));
                return new List<string>();
            }
        }

        private void DrawProfileList(Listing_Standard list, List<string> profiles,
            string nameInput, string activeProfile, OrderedWorkSettings settings,
            Action<string> setActiveProfile, Action<string> setStatus, Action persistPending)
        {
            float height = PresetDialogMetrics.ListBodyHeight(profiles.Count, MaxVisibleProfiles);
            Rect listRect = list.GetRect(height);
            if (profiles.Count == 0)
            {
                UiPresetDialog.DrawEmptyState(listRect,
                    OrderedWorkText.T("OrderedWork.Profiles.Empty", "No saved profiles."));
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
                            OrderedWorkText.T("OrderedWork.Config.Profiles.Selected",
                                "Selected {0}. Apply on next startup."),
                            profile);
                        string tooltip = profile + "\n" + selectedStatus;
                        PresetRowButton[] buttons =
                        {
                            UiPresetDialog.RowButton(PresetRowAction.Load,
                                OrderedWorkText.T("OrderedWork.Common.Load", "Load"),
                                selectedStatus),
                            UiPresetDialog.RowButton(PresetRowAction.Overwrite,
                                OrderedWorkText.T("OrderedWork.Common.Overwrite", "Overwrite"),
                                OrderedWorkText.T("OrderedWork.Config.Profiles.SaveCurrentTip",
                                    "Save the active profile as JSON."))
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
                OrderedWorkText.T("OrderedWork.Config.Profiles.Selected",
                    "Selected {0}. Apply on next startup."),
                profile));
        }

        private void SaveProfileAs(string requestedName, OrderedWorkSettings settings,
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
                    OrderedWorkText.T("OrderedWork.Config.Profiles.Saved", "Saved {0}.json"),
                    profile));
            }
            else
            {
                setStatus(string.Format(
                    OrderedWorkText.T("OrderedWork.Config.Profiles.FailedSave",
                        "Failed to save {0}.json"),
                    profile));
            }
        }
    }
}
