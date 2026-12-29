using System;
using System.Collections.Generic;
using AbysmalOrderedWork.Config;
using AbysmalOrderedWork.Core;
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
        private readonly WorkTypeClothingClearConfirmState clearAllWorkTypeTagsConfirm =
            new WorkTypeClothingClearConfirmState();

        internal void DrawWorkTypeClothingCompatibility(Listing_Standard list)
        {
            list.Label(ConfigText("AbysmalOrderedWork.Config.Rules.WorkTypeClothing.Info",
                "Global template: assigns at most one clothing tag per WorkType. While Include tags assigned to WorkTypes is on, each WorkType row shows its tag button beside the color swatch. New saves use Tags auto-import Lista (with the include option) or Todo; use Apply to current save to write the template to an open save."));
            bool canApply = Current.Game != null
                && EquipmentSetStore.UsingLocalEquipmentConfig;
            string applyTip = canApply
                ? ConfigText("AbysmalOrderedWork.Config.Rules.WorkTypeClothing.ApplyTip",
                    "Apply the template once to the open save: copy referenced global tags when needed and set or replace the covered WorkType assignments. Non-template WorkTypes stay untouched.")
                : ConfigText("AbysmalOrderedWork.Config.Rules.WorkTypeClothing.ApplyDisabledTip",
                    "Load an active save to apply the template to the current game.");
            bool hasAssignments = WorkTypeClothingTagRules.HasAssignments(
                GetWorkTypeClothingTemplate());
            float now = Time.realtimeSinceStartup;
            if (!hasAssignments)
            {
                clearAllWorkTypeTagsConfirm.Reset();
            }
            bool clearArmed = hasAssignments && clearAllWorkTypeTagsConfirm.IsArmed(now);
            string clearLabel = clearArmed
                ? ConfigText("AbysmalOrderedWork.Config.Rules.WorkTypeClothing.ClearAllConfirm",
                    "Confirm clear all tags")
                : ConfigText("AbysmalOrderedWork.Config.Rules.WorkTypeClothing.ClearAll",
                    "Clear all WorkType tags");
            string clearTip = !hasAssignments
                ? ConfigText("AbysmalOrderedWork.Config.Rules.WorkTypeClothing.ClearAllDisabledTip",
                    "No WorkType has a clothing tag assigned in the global template.")
                : clearArmed
                    ? ConfigText("AbysmalOrderedWork.Config.Rules.WorkTypeClothing.ClearAllConfirmTip",
                        "Click again within 5 seconds to clear every WorkType clothing tag assignment from the global template.")
                    : ConfigText("AbysmalOrderedWork.Config.Rules.WorkTypeClothing.ClearAllTip",
                        "Clear every WorkType clothing tag assignment from the global template. Global tag files and existing saves are not changed; use Apply to current save to change an open save. Requires confirmation.");
            string applyLabel = ConfigText("AbysmalOrderedWork.Config.Rules.WorkTypeClothing.Apply",
                "Apply to current save");
            PresetDialogButton applyButton = UiPresetDialog.Button(applyLabel, applyTip,
                canApply, null, UiPresetDialog.MeasureActionButtonWidth(applyLabel, 120f, 200f));
            PresetDialogButton clearButton = UiPresetDialog.Button(clearLabel, clearTip,
                hasAssignments, clearArmed ? UiColors.ConfirmDanger : (Color?)null,
                UiPresetDialog.MeasureActionButtonWidth(clearLabel, 140f, 220f));
            Rect actionRow = list.GetRect(PresetDialogMetrics.ActionRowHeight);
            int action = UiPresetDialog.DrawActionRow(actionRow,
                new[] { applyButton, clearButton });
            if (action == 0)
            {
                clearAllWorkTypeTagsConfirm.Reset();
                ApplyWorkTypeClothingTemplateToCurrentSave();
            }
            else if (action == 1)
            {
                if (clearAllWorkTypeTagsConfirm.TryConsume(now))
                {
                    ClearAllWorkTypeClothingTags();
                }
                else if (hasAssignments)
                {
                    clearAllWorkTypeTagsConfirm.Arm(now);
                }
            }
            else if (clearArmed && Event.current != null
                && Event.current.type == EventType.MouseDown
                && !actionRow.Contains(Event.current.mousePosition))
            {
                clearAllWorkTypeTagsConfirm.Reset();
            }
        }

        private void ClearAllWorkTypeClothingTags()
        {
            SetWorkTypeClothingTemplate(WorkTypeClothingTagRules.ClearAllTags(
                GetWorkTypeClothingTemplate()));
            EnsureGlobalTagNamesLoaded(force: true);
            Messages.Message(ConfigText("AbysmalOrderedWork.Config.Rules.WorkTypeClothing.Cleared",
                    "Cleared all WorkType clothing tag assignments from the global template."),
                MessageTypeDefOf.TaskCompletion, false);
        }

        internal void OpenWorkTypeClothingTagPicker(WorkTypeDef type, string? currentTag)
        {
            clearAllWorkTypeTagsConfirm.Reset();
            Find.WindowStack.Add(new Dialog_WorkTypeClothingTagPicker(
                ConfigText("AbysmalOrderedWork.Config.Rules.WorkTypeClothing.PickerTitle",
                    "Choose clothing tag"),
                ConfigText("AbysmalOrderedWork.Config.Rules.WorkTypeClothing.None", "None"),
                ConfigText("AbysmalOrderedWork.Config.Rules.WorkTypeClothing.PickerEmpty",
                    "No readable global tags. Use None to clear."),
                ConfigText("AbysmalOrderedWork.Config.Rules.WorkTypeClothing.PickerHint",
                    "Click a row or press Enter to choose; Esc closes without changes."),
                currentTag,
                delegate(string? tagName)
                {
                    List<WorkTypeClothingTag> template = GetWorkTypeClothingTemplate();
                    List<WorkTypeClothingTag> updated = string.IsNullOrWhiteSpace(tagName)
                        ? WorkTypeClothingTagRules.ClearTag(template, type.defName)
                        : WorkTypeClothingTagRules.SetTag(template, type.defName, tagName);
                    SetWorkTypeClothingTemplate(updated);
                    EnsureGlobalTagNamesLoaded(force: true);
                }));
        }

        internal List<WorkTypeClothingTag> GetWorkTypeClothingTemplate()
        {
            List<WorkTypeClothingTag> entries = new List<WorkTypeClothingTag>();
            if (Settings?.workTypeClothingTags != null)
            {
                foreach (WorkTypeClothingTagEntry entry in Settings.workTypeClothingTags)
                {
                    if (entry != null)
                    {
                        entries.Add(new WorkTypeClothingTag(entry.workTypeDefName,
                            entry.tagName));
                    }
                }
            }
            return WorkTypeClothingTagRules.Normalize(entries);
        }

        internal void SetWorkTypeClothingTemplate(IEnumerable<WorkTypeClothingTag?>? entries)
        {
            clearAllWorkTypeTagsConfirm.Reset();
            if (Settings == null)
            {
                return;
            }
            Settings.workTypeClothingTags ??= new List<WorkTypeClothingTagEntry>();
            List<WorkTypeClothingTag> normalized = WorkTypeClothingTagRules.Normalize(entries);
            Settings.workTypeClothingTags.Clear();
            foreach (WorkTypeClothingTag tag in normalized)
            {
                Settings.workTypeClothingTags.Add(new WorkTypeClothingTagEntry
                {
                    workTypeDefName = tag.workTypeDefName,
                    tagName = tag.tagName
                });
            }
        }

        private void ApplyWorkTypeClothingTemplateToCurrentSave()
        {
            SaveEquipmentConfig? localConfig =
                EquipmentSetStore.TryGetLocalEquipmentConfig();
            if (localConfig == null)
            {
                Messages.Message(ConfigText(
                    "AbysmalOrderedWork.Config.Rules.WorkTypeClothing.ApplyDisabledTip",
                    "Load an active save to apply the template to the current game."),
                    MessageTypeDefOf.RejectInput, false);
                Log.Warning("[Abysmal Ordered Work] WorkType clothing template apply skipped: no active save-local config.");
                return;
            }
            List<EquipmentSet> globalLibrary = EquipmentSetStore.LoadLibraryAll();
            WorkTypeClothingApplyResult result = WorkTypeClothingTagRules.ApplyTemplateToSave(
                localConfig, globalLibrary, GetWorkTypeClothingTemplate());
            EquipmentSetStore.NotifyLocalChanged();
            EnsureGlobalTagNamesLoaded(force: true);
            if (result.MissingTagNames.Count > 0)
            {
                string missing = string.Join(", ", result.MissingTagNames);
                Messages.Message(string.Format(ConfigText(
                        "AbysmalOrderedWork.Config.Rules.WorkTypeClothing.ApplyMissing",
                        "WorkType clothing template applied; missing global tags were not assigned: {0}"),
                    missing), MessageTypeDefOf.RejectInput, false);
                Log.Warning("[Abysmal Ordered Work] WorkType clothing template apply skipped missing global tags: "
                    + missing);
                return;
            }
            Messages.Message(string.Format(ConfigText(
                    "AbysmalOrderedWork.Config.Rules.WorkTypeClothing.Applied",
                    "WorkType clothing template applied: {0} WorkType(s) updated."),
                result.AssignedWorkTypes.Count), MessageTypeDefOf.TaskCompletion, false);
        }
    }
}
