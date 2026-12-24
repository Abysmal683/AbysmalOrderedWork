using System;
using System.Collections.Generic;
using System.Linq;
using OrderedWork.Config;
using OrderedWork.Core;
using OrderedWork.Localization;
using OrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;

namespace OrderedWork.UI
{
    /// <summary>
    /// Load/store manager for equipment sets. New and delete live here, not in the editor header.
    /// </summary>
    public sealed class Dialog_EquipmentSetLoad : Window
    {
        private static readonly PresetRowAction[] RowActions =
        {
            PresetRowAction.Load,
            PresetRowAction.Delete
        };

        private readonly Action<EquipmentSet> onLoad;
        private readonly Action<string>? onDeleted;
        private List<EquipmentSet> sets;
        private EquipmentSet? pendingDelete;
        private int selectedIndex = -1;
        private string newSetName = "";
        private Vector2 scroll;
        private bool initialSizeComputed;
        private Vector2 computedInitialSize;

        public Dialog_EquipmentSetLoad(Action<EquipmentSet> onLoad, Action<string>? onDeleted = null)
        {
            this.onLoad = onLoad;
            this.onDeleted = onDeleted;
            sets = EquipmentSetStore.LoadAll();
            newSetName = UniqueNewSetName();
            doCloseX = true;
            doCloseButton = false;
            resizeable = false;
            draggable = true;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = false;
            closeOnCancel = true;
            doWindowBackground = true;
            drawShadow = true;
        }

        public override Vector2 InitialSize
        {
            get
            {
                if (!initialSizeComputed)
                {
                    initialSizeComputed = true;
                    PresetDialogSize size = PresetDialogMetrics.PickerWindowSize(
                        sets.Count,
                        PresetDialogMetrics.PickerRowWidth(
                            UiPresetDialog.MeasureMaxLabelWidth(
                                sets.Select(set => set.Name)),
                            RowActions),
                        false,
                        PresetDialogMetrics.SaveRowHeight,
                        StandardMargin,
                        Verse.UI.screenWidth, Verse.UI.screenHeight);
                    computedInitialSize = new Vector2(size.Width, size.Height);
                }
                return computedInitialSize;
            }
        }

        public override void DoWindowContents(Rect inRect)
        {
            if (pendingDelete == null && UiPresetDialog.TryConsumeConfirm())
            {
                if (selectedIndex >= 0 && selectedIndex < sets.Count)
                {
                    Load(sets[selectedIndex]);
                }
                else
                {
                    OpenNameDialog();
                }
                return;
            }

            Text.Font = GameFont.Small;
            string title = OrderedWorkText.T("OrderedWork.Equipment.Editor.LoadTitle", "Equipment sets");
            UiPresetDialog.DrawFrame(inRect, title, null, out Rect content);
            UiPresetDialog.HandleListKeys(sets.Count, ref selectedIndex);

            float footerHeight = pendingDelete != null
                ? PresetDialogMetrics.ConfirmBarHeight + PresetDialogMetrics.Gap
                : PresetDialogMetrics.SaveRowHeight + PresetDialogMetrics.Gap;
            Rect listRect = new Rect(content.x, content.y, content.width,
                Mathf.Max(0f, content.height - footerHeight));

            EquipmentSet? toLoad = null;
            EquipmentSet? toDelete = null;
            if (sets.Count == 0)
            {
                UiPresetDialog.DrawEmptyState(listRect,
                    OrderedWorkText.T("OrderedWork.Equipment.Editor.NoSet", "No equipment set."));
            }
            else
            {
                List<EquipmentSet> current = sets;
                UiScrollPane.Draw(listRect, ref scroll,
                    Mathf.Max(listRect.height, PresetDialogMetrics.ListContentHeight(current.Count)),
                    this, delegate(Rect view)
                    {
                        for (int i = 0; i < current.Count; i++)
                        {
                            EquipmentSet item = current[i];
                            Rect row = new Rect(0f,
                                i * (PresetDialogMetrics.RowHeight + PresetDialogMetrics.RowGap),
                                view.width, PresetDialogMetrics.RowHeight);
                            string hint = OrderedWorkText.T("OrderedWork.Equipment.Editor.SelectSetHint",
                                "Click to select; double-click or Load to open.");
                            string tooltip = item.Name + "\n" + hint;
                            PresetRowButton[] buttons =
                            {
                                UiPresetDialog.RowButton(PresetRowAction.Load,
                                    OrderedWorkText.T("OrderedWork.Common.Load", "Load"), hint),
                                UiPresetDialog.RowButton(PresetRowAction.Delete,
                                    OrderedWorkText.T("OrderedWork.Common.Delete", "Delete"))
                            };
                            PresetRowHit hit = UiPresetDialog.DrawPickerRow(row, i, item.Name,
                                null, i == selectedIndex, tooltip, buttons);
                            if (hit.Action == PresetRowAction.Load)
                            {
                                toLoad = item;
                            }
                            else if (hit.Action == PresetRowAction.Delete)
                            {
                                toDelete = item;
                            }
                            else if (hit.Kind == PresetRowHitKind.Select)
                            {
                                selectedIndex = i;
                            }
                            else if (hit.Kind == PresetRowHitKind.Activate)
                            {
                                toLoad = item;
                            }
                            if (toLoad != null || toDelete != null)
                            {
                                break;
                            }
                        }
                    });
            }

            if (toLoad != null)
            {
                Load(toLoad);
                return;
            }
            if (toDelete != null)
            {
                pendingDelete = toDelete;
                selectedIndex = -1;
                return;
            }

            if (pendingDelete != null)
            {
                Rect confirmRect = new Rect(content.x,
                    content.yMax - PresetDialogMetrics.ConfirmBarHeight, content.width,
                    PresetDialogMetrics.ConfirmBarHeight);
                UiPresetDialog.DrawConfirmBar(confirmRect,
                    OrderedWorkText.T("OrderedWork.Equipment.Editor.DeleteConfirm", "Delete this set?"),
                    OrderedWorkText.T("OrderedWork.Common.ConfirmDelete", "Confirm delete"),
                    OrderedWorkText.T("OrderedWork.Common.Cancel", "Cancel"),
                    out bool confirmed, out bool cancelled);
                if (confirmed)
                {
                    EquipmentSet? deleting = pendingDelete;
                    if (deleting != null)
                    {
                        OrderedWorkMod? host = LoadedModManager.GetMod<OrderedWorkMod>();
                        if (host != null)
                        {
                            host.DeleteEquipmentSet(deleting.Id);
                        }
                        else
                        {
                            EquipmentSetStore.Delete(deleting.Id);
                        }
                        onDeleted?.Invoke(deleting.Id);
                    }
                    pendingDelete = null;
                    selectedIndex = -1;
                    sets = EquipmentSetStore.LoadAll();
                }
                else if (cancelled)
                {
                    pendingDelete = null;
                }
                return;
            }

            Rect saveRect = new Rect(content.x,
                content.yMax - PresetDialogMetrics.SaveRowHeight, content.width,
                PresetDialogMetrics.SaveRowHeight);
            bool clickedNew = UiPresetDialog.DrawSaveRow(saveRect, ref newSetName,
                OrderedWorkText.T("OrderedWork.Equipment.Editor.NameLabel", "Name"),
                PresetDialogMetrics.LabelColumnWidth,
                OrderedWorkText.T("OrderedWork.Equipment.Editor.NewSetNameTip",
                    "Name for the new equipment set."),
                UiPresetDialog.Button(OrderedWorkText.T("OrderedWork.Equipment.Editor.New", "New"),
                    OrderedWorkText.T("OrderedWork.Equipment.NewSetHint",
                        "Create and assign a new set here.")));
            if (clickedNew)
            {
                OpenNameDialog();
            }
        }

        private string UniqueNewSetName()
        {
            string baseName = OrderedWorkText.T("OrderedWork.Equipment.Editor.NewDefaultName",
                "New equipment");
            return EquipmentSetNaming.UniqueName(
                baseName, EquipmentSetStore.LoadAll().Select(item => item.Name));
        }

        private void OpenNameDialog()
        {
            string initialName = string.IsNullOrWhiteSpace(newSetName)
                ? UniqueNewSetName()
                : newSetName.Trim();
            Find.WindowStack.Add(new Dialog_EquipmentSetName(
                OrderedWorkText.T("OrderedWork.Equipment.Editor.NewTitle", "New equipment set"),
                initialName,
                delegate(string name)
                {
                    EquipmentSet created = new EquipmentSet { Name = name, Role = EquipmentSetRole.Principal };
                    if (EquipmentSetStore.Save(created))
                    {
                        onLoad(created);
                        Close();
                    }
                },
                IsUniqueName));
        }

        private void Load(EquipmentSet item)
        {
            onLoad(item);
            Close();
        }

        private bool IsUniqueName(string name)
        {
            return !EquipmentSetStore.LoadAll().Any(item =>
                string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase));
        }
    }
}
