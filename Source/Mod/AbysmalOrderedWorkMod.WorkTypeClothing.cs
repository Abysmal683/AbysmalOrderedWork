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

        private sealed class ClothingSectionCache
        {
            public string Info = "";
            public string IncludeLabel = "";
            public string IncludeTip = "";
            public bool HasAssignments;
            public string ApplyLabel = "";
            public string ApplyTipOn = "";
            public string ApplyTipOff = "";
            public float ApplyWidth;
            public string ClearLabel = "";
            public string ClearConfirmLabel = "";
            public string ClearTipNone = "";
            public string ClearTipConfirm = "";
            public string ClearTipNormal = "";
            public float ClearWidth;
            public float ClearConfirmWidth;
        }

        private WorkTypeTabCacheKey? clothingCacheKey;
        private ClothingSectionCache clothingCache = new ClothingSectionCache();

        private void EnsureClothingCache(WorkTypeTabCacheKey key)
        {
            if (clothingCacheKey != null && clothingCacheKey.Equals(key))
            {
                return;
            }
            clothingCacheKey = key;
            ClothingSectionCache next = new ClothingSectionCache
            {
                Info = ConfigText("AbysmalOrderedWork.Config.Rules.WorkTypeClothing.Info",
                    "Global template: assigns at most one clothing tag per WorkType. WorkType row tag buttons show with Tags auto-import on Todo, or on Lista with Include tags assigned to WorkTypes on. New saves use Tags auto-import Lista (with the include option) or Todo; use Apply to current save to write the template to an open save."),
                IncludeLabel = ConfigText("AbysmalOrderedWork.Config.AutoImport.IncludeWorkTypeTags",
                    "Include tags assigned to WorkTypes"),
                IncludeTip = ConfigText("AbysmalOrderedWork.Config.AutoImport.IncludeWorkTypeTagsTip",
                    "On: each WorkType row shows its clothing tag button. Under Lista, also import the exact global tags referenced by the WorkType clothing template and seed their assignments on a new save."),
                HasAssignments = WorkTypeClothingTagRules.HasAssignments(
                    GetWorkTypeClothingTemplate()),
                ApplyLabel = ConfigText("AbysmalOrderedWork.Config.Rules.WorkTypeClothing.Apply",
                    "Apply to current save"),
                ApplyTipOn = ConfigText("AbysmalOrderedWork.Config.Rules.WorkTypeClothing.ApplyTip",
                    "Apply the template once to the open save: copy referenced global tags when needed and set or replace the covered WorkType assignments. Non-template WorkTypes stay untouched."),
                ApplyTipOff = ConfigText("AbysmalOrderedWork.Config.Rules.WorkTypeClothing.ApplyDisabledTip",
                    "Load an active save to apply the template to the current game."),
                ClearLabel = ConfigText("AbysmalOrderedWork.Config.Rules.WorkTypeClothing.ClearAll",
                    "Clear all WorkType tags"),
                ClearConfirmLabel = ConfigText("AbysmalOrderedWork.Config.Rules.WorkTypeClothing.ClearAllConfirm",
                    "Confirm clear all tags"),
                ClearTipNone = ConfigText("AbysmalOrderedWork.Config.Rules.WorkTypeClothing.ClearAllDisabledTip",
                    "No WorkType has a clothing tag assigned in the global template."),
                ClearTipConfirm = ConfigText("AbysmalOrderedWork.Config.Rules.WorkTypeClothing.ClearAllConfirmTip",
                    "Click again within 5 seconds to clear every WorkType clothing tag assignment from the global template."),
                ClearTipNormal = ConfigText("AbysmalOrderedWork.Config.Rules.WorkTypeClothing.ClearAllTip",
                    "Clear every WorkType clothing tag assignment from the global template. Global tag files and existing saves are not changed; use Apply to current save to change an open save. Requires confirmation.")
            };
            next.ApplyWidth = UiPresetDialog.MeasureActionButtonWidth(next.ApplyLabel, 120f, 200f);
            next.ClearWidth = UiPresetDialog.MeasureActionButtonWidth(next.ClearLabel, 140f, 220f);
            next.ClearConfirmWidth = UiPresetDialog.MeasureActionButtonWidth(next.ClearConfirmLabel, 140f, 220f);
            clothingCache = next;
        }

        internal void DrawWorkTypeClothingCompatibility(Listing_Standard list)
        {
            EnsureClothingCache(BuildWorkTypeTabCacheKey(activeProfileName));
            list.Label(clothingCache.Info);
            if (AutoImportRules.ShowIncludeWorkTypesOption(Settings.autoImportTagsMode))
            {
                bool includeWorkTypeTags = Settings.autoImportTagsIncludeWorkTypes;
                UiCheckboxRow.Draw(list,
                    clothingCache.IncludeLabel,
                    ref includeWorkTypeTags, false,
                    clothingCache.IncludeTip);
                Settings.autoImportTagsIncludeWorkTypes = includeWorkTypeTags;
            }
            bool canApply = Current.Game != null
                && EquipmentSetStore.UsingLocalEquipmentConfig;
            string applyTip = canApply
                ? clothingCache.ApplyTipOn
                : clothingCache.ApplyTipOff;
            bool hasAssignments = clothingCache.HasAssignments;
            float now = Time.realtimeSinceStartup;
            if (!hasAssignments)
            {
                clearAllWorkTypeTagsConfirm.Reset();
            }
            bool clearArmed = hasAssignments && clearAllWorkTypeTagsConfirm.IsArmed(now);
            string clearLabel = clearArmed
                ? clothingCache.ClearConfirmLabel
                : clothingCache.ClearLabel;
            string clearTip = !hasAssignments
                ? clothingCache.ClearTipNone
                : clearArmed
                    ? clothingCache.ClearTipConfirm
                    : clothingCache.ClearTipNormal;
            PresetDialogButton applyButton = UiPresetDialog.Button(clothingCache.ApplyLabel, applyTip,
                canApply, null, clothingCache.ApplyWidth);
            PresetDialogButton clearButton = UiPresetDialog.Button(clearLabel, clearTip,
                hasAssignments, clearArmed ? UiColors.ConfirmDanger : (Color?)null,
                clearArmed ? clothingCache.ClearConfirmWidth : clothingCache.ClearWidth);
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
