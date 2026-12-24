using System;
using System.Collections.Generic;
using System.Linq;
using OrderedWork.Config;
using OrderedWork.Core;
using OrderedWork.UI;
using OrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;

namespace OrderedWork
{
    public partial class OrderedWorkMod : Mod
    {
        internal void DrawWorkTypeClothingCompatibility(Listing_Standard list)
        {
            list.Label(ConfigText("OrderedWork.Config.Rules.WorkTypeClothing.Info",
                "Global template: assigns at most one clothing tag per WorkType. It applies to new saves when Tags auto-import is Lista or Todo, or explicitly with Apply to current save. Editing it never rewrites an open save automatically."));
            list.Label(ConfigText("OrderedWork.Config.Rules.WorkTypeClothing.AutoImportNotice",
                "Advance notice: automatic WorkType clothing assignment requires Tags auto-import mode Lista (Include tags assigned to WorkTypes) or Todo. With Ninguno no tag is assigned automatically; use Apply to current save."));

            List<string> globalNames = EnsureGlobalTagNamesLoaded();
            List<WorkTypeClothingTag> template = GetWorkTypeClothingTemplate();
            List<WorkTypeDef> types = WorkConfigStore.GetOrderedVisibleWorkTypes(
                WorkConfigStore.LoadEditingProfile(activeProfileName));
            for (int index = 0; index < types.Count; index++)
            {
                WorkTypeDef type = types[index];
                if (type == null)
                {
                    continue;
                }
                Rect row = list.GetRect(UiSpacing.ControlHeight);
                UiZebra.Draw(row, index);
                float labelWidth = Mathf.Max(80f, row.width * 0.45f);
                Rect labelRect = new Rect(row.x + UiSpacing.Pad, row.y,
                    Mathf.Max(0f, labelWidth - UiSpacing.Pad), row.height);
                WorkPanel.DrawRowText(labelRect, type.labelShort);
                TooltipHandler.TipRegion(labelRect, WorkTypeTooltip(type.defName));

                string? tagName = WorkTypeClothingTagRules.LookupTagName(template, type.defName);
                bool missing = tagName != null
                    && !WorkTypeClothingTagRules.TagExists(globalNames, tagName);
                string tagLabel = tagName ?? ConfigText(
                    "OrderedWork.Config.Rules.WorkTypeClothing.None", "None");
                string tagTip = missing
                    ? ConfigText("OrderedWork.Config.Rules.WorkTypeClothing.MissingTagTip",
                        WorkTypeClothingTagRules.MissingTagTooltipText)
                    : ConfigText("OrderedWork.Config.Rules.WorkTypeClothing.TagButtonTip",
                        "Click to choose one global tag for this WorkType or clear it.");
                Color? tint = missing ? UiColors.WarningText : (Color?)null;
                float maxTagWidth = Mathf.Max(0f, Mathf.Min(
                    WorkTypeClothingTagRules.CompactTagButtonMaxWidth,
                    row.width - labelWidth - UiSpacing.Pad));
                float minTagWidth = Mathf.Min(
                    WorkTypeClothingTagRules.CompactTagButtonMinWidth, maxTagWidth);
                float tagWidth = WorkTypeClothingTagRules.CompactTagButtonWidth(
                    UiPresetDialog.MeasureTextWidth(tagLabel), minTagWidth, maxTagWidth);
                Rect tagRect = new Rect(row.x + labelWidth, row.y, tagWidth, row.height);
                string shownLabel = WorkTypeClothingTagRules.FitCompactTagButtonLabel(
                    tagLabel,
                    Mathf.Max(0f,
                        tagWidth - WorkTypeClothingTagRules.CompactTagButtonPadding),
                    delegate(string text)
                    {
                        return UiPresetDialog.MeasureTextWidth(text);
                    });
                string fullTagTip = shownLabel == tagLabel
                    ? tagTip
                    : tagTip + "\n" + tagLabel;
                if (UiButtonBar.Button(tagRect, shownLabel, true, fullTagTip, tint))
                {
                    OpenWorkTypeClothingTagPicker(type, tagName);
                }
            }

            list.Gap(UiSpacing.RowPadding);
            bool canApply = Current.Game != null
                && EquipmentSetStore.UsingLocalEquipmentConfig;
            string applyTip = canApply
                ? ConfigText("OrderedWork.Config.Rules.WorkTypeClothing.ApplyTip",
                    "Apply the template once to the open save: copy referenced global tags when needed and set or replace the covered WorkType assignments. Non-template WorkTypes stay untouched.")
                : ConfigText("OrderedWork.Config.Rules.WorkTypeClothing.ApplyDisabledTip",
                    "Load an active save to apply the template to the current game.");
            if (UiButtonBar.Button(list.GetRect(UiSpacing.ControlHeight),
                ConfigText("OrderedWork.Config.Rules.WorkTypeClothing.Apply",
                    "Apply to current save"), canApply, applyTip))
            {
                ApplyWorkTypeClothingTemplateToCurrentSave();
            }
        }

        private void OpenWorkTypeClothingTagPicker(WorkTypeDef type, string? currentTag)
        {
            Find.WindowStack.Add(new Dialog_WorkTypeClothingTagPicker(
                ConfigText("OrderedWork.Config.Rules.WorkTypeClothing.PickerTitle",
                    "Choose clothing tag"),
                ConfigText("OrderedWork.Config.Rules.WorkTypeClothing.None", "None"),
                ConfigText("OrderedWork.Config.Rules.WorkTypeClothing.PickerEmpty",
                    "No readable global tags. Use None to clear."),
                ConfigText("OrderedWork.Config.Rules.WorkTypeClothing.PickerHint",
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

        private List<WorkTypeClothingTag> GetWorkTypeClothingTemplate()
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

        private void SetWorkTypeClothingTemplate(IEnumerable<WorkTypeClothingTag?>? entries)
        {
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
                    "OrderedWork.Config.Rules.WorkTypeClothing.ApplyDisabledTip",
                    "Load an active save to apply the template to the current game."),
                    MessageTypeDefOf.RejectInput, false);
                Log.Warning("[Ordered Work] WorkType clothing template apply skipped: no active save-local config.");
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
                        "OrderedWork.Config.Rules.WorkTypeClothing.ApplyMissing",
                        "WorkType clothing template applied; missing global tags were not assigned: {0}"),
                    missing), MessageTypeDefOf.RejectInput, false);
                Log.Warning("[Ordered Work] WorkType clothing template apply skipped missing global tags: "
                    + missing);
                return;
            }
            Messages.Message(string.Format(ConfigText(
                    "OrderedWork.Config.Rules.WorkTypeClothing.Applied",
                    "WorkType clothing template applied: {0} WorkType(s) updated."),
                result.AssignedWorkTypes.Count), MessageTypeDefOf.TaskCompletion, false);
        }
    }
}
