using System;
using System.Collections.Generic;
using System.Reflection;
using System.Linq;
using System.Text;
using AbysmalOrderedWork.Config;
using AbysmalOrderedWork.Core;
using AbysmalOrderedWork.Localization;
using AbysmalOrderedWork.Services;
using AbysmalOrderedWork.UI.Layout;
using RimWorld;
using UnityEngine;
using Verse;
using Abysmal.Framework.UI.Layout;

namespace AbysmalOrderedWork.UI
{
    /// <summary>
    /// First functional Equipment editor slice: dynamic cells, tabs, rows and
    /// local alternatives. Metadata and the pawn Equipment tab follow later.
    /// </summary>
    public sealed partial class Dialog_EquipmentEditor : Window
    {
        private EquipmentSet? setField;
        private EquipmentCatalogSnapshot catalog = new EquipmentCatalogSnapshot();
        private bool effectivePlanDirty = true;
        private readonly bool libraryMode;
        private readonly Action? onLibraryChanged;
        private bool pendingNewGlobalSet;

        private EquipmentSet? set
        {
            get => setField;
            set
            {
                setField = value;
                effectivePlanDirty = true;
            }
        }
        private EquipmentViewLayout? layout;
        private int selectedTab;
        private int tabStart;
        private readonly HashSet<ApparelSlotKey> selectedCells = new HashSet<ApparelSlotKey>();
        private string addedSearch = "";
        private string weaponSearch = "";
        private readonly object bodyScrollOwner = new object();
        private readonly object gridScrollOwner = new object();
        private readonly object addedScrollOwner = new object();
        private readonly object availableScrollOwner = new object();
        private string search = "";
        private Vector2 bodyScroll;
        private Vector2 gridScroll;
        private Vector2 addedScroll;
        private Vector2 availableScroll;
        private bool dirtyField;

        private bool dirty
        {
            get => dirtyField;
            set
            {
                dirtyField = value;
                if (value)
                {
                    effectivePlanDirty = true;
                }
            }
        }
        private const float TabBaseY = 116f;
        private const float MinWindowWidth = 760f;
        private const float MinWindowHeight = 620f;
        private const float MaxWindowWidth = 1040f;
        private const float MaxWindowHeight = 836f;
        private bool resizerConfigured;
        private Vector2 lastWindowSize;
        private readonly EquipmentMetadataState metadataState = new EquipmentMetadataState();
        private string? previewDefName;
        private HashSet<ApparelSlotKey>? previewCells;
        private EquipmentEffectivePlan? effectivePlan;

        public Dialog_EquipmentEditor(AbysmalOrderedWorkMod host, string? initialSetId = null,
            bool libraryMode = false, Action? onLibraryChanged = null,
            bool startNew = false)
        {
            this.libraryMode = libraryMode;
            this.onLibraryChanged = onLibraryChanged;
            pendingNewGlobalSet = libraryMode && startNew;
            doCloseX = true;
            doCloseButton = false;
            resizeable = true;
            draggable = true;
            UiWindowPolicy.ApplyWorkspace(this);
            LoadCatalog();
            if (!(libraryMode && startNew))
            {
                LoadSet(initialSetId);
            }
        }

        public override Vector2 InitialSize
        {
            get
            {
                float desiredWidth = Mathf.Min(MaxWindowWidth,
                    Mathf.Max(MinWindowWidth, Verse.UI.screenWidth - 80f));
                float desiredHeight = Mathf.Clamp(Verse.UI.screenHeight - 120f,
                    MinWindowHeight, MaxWindowHeight);
                PanelWindowSize size = PanelSizeRules.ClampWindowSize(
                    desiredWidth, desiredHeight, MinWindowWidth, MinWindowHeight,
                    Verse.UI.screenWidth, Verse.UI.screenHeight,
                    PresetDialogMetrics.ScreenMargin);
                return new Vector2(size.Width, size.Height);
            }
        }

        private static Vector2 EffectiveMinSize()
        {
            PanelWindowSize size = PanelSizeRules.ClampWindowSize(
                MinWindowWidth, MinWindowHeight, MinWindowWidth, MinWindowHeight,
                Verse.UI.screenWidth, Verse.UI.screenHeight,
                PresetDialogMetrics.ScreenMargin);
            return new Vector2(size.Width, size.Height);
        }

        private void ConfigureResizer()
        {
            if (resizerConfigured)
            {
                return;
            }
            FieldInfo? field = typeof(Window).GetField("resizer",
                BindingFlags.Instance | BindingFlags.NonPublic);
            WindowResizer? resizer = field != null ? field.GetValue(this) as WindowResizer : null;
            if (resizer != null)
            {
                resizer.minWindowSize = EffectiveMinSize();
                resizerConfigured = true;
            }
        }

        private void EnforceMinimumWindowSize()
        {
            ConfigureResizer();
            Vector2 min = EffectiveMinSize();
            if (!resizerConfigured)
            {
                if (windowRect.width < min.x)
                {
                    windowRect.width = min.x;
                }
                if (windowRect.height < min.y)
                {
                    windowRect.height = min.y;
                }
            }
            if (lastWindowSize != windowRect.size)
            {
                Widgets.mouseOverScrollViewStack.Clear();
                lastWindowSize = windowRect.size;
            }
        }

        public override void PreOpen()
        {
            base.PreOpen();
            ConfigureResizer();
        }

        public override QuickSearchWidget? CommonSearchWidget => UiWindowPolicy.FocusGuard;

        protected override Rect QuickSearchWidgetRect(Rect winRect, Rect inRect)
        {
            return UiWindowPolicy.FocusGuardRect;
        }

        public override bool OnCloseRequest()
        {
            if (!dirty)
            {
                return true;
            }
            PromptUnsaved(delegate { Close(); });
            return false;
        }

        public override void DoWindowContents(Rect inRect)
        {
            EnforceMinimumWindowSize();
            if (pendingNewGlobalSet)
            {
                pendingNewGlobalSet = false;
                OpenNewSet();
            }
            if (Event.current.type == EventType.MouseDown)
            {
                ClearInventoryDragState();
            }
            // Parent dragging is enabled only when the pointer is over empty
            // background; module rectangles temporarily suppress it.
            draggable = false;
            windowDragPriority.Begin();
            Text.Font = GameFont.Medium;
            string editorTitle = libraryMode
                ? T("AbysmalOrderedWork.GlobalTag.Editor.Title", "Global equipment tag editor")
                : T("AbysmalOrderedWork.Equipment.Editor.Title", "Equipment editor");
            Widgets.Label(new Rect(0f, 0f, inRect.width, UiSpacing.RowHeight), editorTitle);
            Text.Font = GameFont.Small;

            if (set == null)
            {
                Widgets.Label(new Rect(0f, 38f, inRect.width, UiSpacing.ControlHeight), T("AbysmalOrderedWork.Equipment.Editor.NoSet", "No equipment set."));
                return;
            }

            BuildEffectivePlanIfNeeded();
            HashSet<ApparelSlotKey>? previousPreview = previewCells;
            previewDefName = null;
            previewCells = null;
            metadataState.HoverDefName = null;
            DrawHeader(inRect);
            DrawTabs(inRect, previousPreview);

            const float bodyTop = 124f;
            const float gap = UiSpacing.Small;
            float bodyHeight = Mathf.Max(0f, inRect.height - bodyTop);
            float rowHeight = Mathf.Clamp(bodyHeight * 0.54f, 240f, 420f);
            float metadataHeight = Mathf.Max(120f, bodyHeight - rowHeight - gap);
            float contentHeight = rowHeight + gap + metadataHeight;
            Action<Rect> drawBody = view =>
            {
                Rect row = new Rect(view.x, view.y, view.width, rowHeight);
                Rect[] columns = UiFlex.Columns(row, UiSpacing.Small, UiSpacing.Pad, UiSpacing.Pad, UiSpacing.Pad);
                UiPanel.Draw(columns[1], UiColors.EmptyColumn, DrawAdded);
                UiPanel.Draw(columns[2], UiColors.EmptyColumn, DrawAvailable);
                Rect left = columns[0];
                float bottomHeight = Mathf.Clamp(left.height * 0.30f, 100f, 148f);
                Rect cellsArea = new Rect(left.x, left.y, left.width, Mathf.Max(80f, left.height - bottomHeight - gap));
                Rect bottom = new Rect(left.x, left.yMax - bottomHeight, left.width, bottomHeight);
                UiPanel.Draw(cellsArea, UiColors.EmptyColumn, DrawGrid);
                UiPanel.Draw(bottom, UiColors.EmptyColumn, DrawInventory);
                Rect metadataArea = new Rect(view.x, row.yMax + gap, view.width, metadataHeight);
                DrawMetadata(metadataArea);
            };
            Rect body = new Rect(0f, bodyTop, inRect.width, bodyHeight);
            if (bodyHeight > 1f && contentHeight > bodyHeight + 0.1f)
            {
                UiScrollPane.Draw(body, ref bodyScroll, contentHeight, bodyScrollOwner, drawBody,
                    handleWheel: true, contentWidth: 0f);
            }
            else
            {
                bodyScroll = Vector2.zero;
                drawBody(new Rect(0f, bodyTop, inRect.width, bodyHeight));
            }
            draggable = !windowDragPriority.IsBlocked && !inventoryLocalDrag.IsAny
                && !inventoryCardDrag.IsAny
                && !addedGlobalDrag.IsAny
                && !addedLocalCellDrag.IsAny
                && !addedLocalWeaponDrag.IsAny && !addedLocalGroupDrag.IsAny
                && !addedLocalGroupHeaderDrag.IsAny;
        }

        private void BuildEffectivePlanIfNeeded()
        {
            if (!effectivePlanDirty && effectivePlan != null)
            {
                return;
            }

            effectivePlan = EquipmentEffectivePlan.Build(set, catalog);
            effectivePlanDirty = false;
        }

        private void DrawSetStatus(Rect inRect)
        {
            if (effectivePlan == null)
            {
                return;
            }

            bool ready = effectivePlan.Analysis.CanAssemble;
            string text = ready
                ? T("AbysmalOrderedWork.Equipment.Editor.SetReady", "Set ready")
                : T("AbysmalOrderedWork.Equipment.Editor.SetHoles", "Holes") + ": " + effectivePlan.Analysis.Holes.Count;
            Rect rect = new Rect(Mathf.Max(0f, inRect.width - 300f), UiSpacing.Micro, 290f, UiSpacing.ControlHeight);
            TextAnchor oldAnchor = Text.Anchor;
            Color oldColor = GUI.color;
            Text.Anchor = TextAnchor.MiddleRight;
            GUI.color = ready ? UiColors.SelectionGreen : UiColors.WarningText;
            Widgets.Label(rect, text);
            GUI.color = oldColor;
            Text.Anchor = oldAnchor;
            TooltipHandler.TipRegion(rect, BuildSetStatusTooltip());
        }

        private string BuildSetStatusTooltip()
        {
            if (effectivePlan == null)
            {
                return "";
            }

            if (effectivePlan.Analysis.CanAssemble)
            {
                return T("AbysmalOrderedWork.Equipment.Editor.SetReadyTip", "Every cell has a valid piece.");
            }

            StringBuilder text = new StringBuilder();
            text.AppendLine(T("AbysmalOrderedWork.Equipment.Editor.SetHolesTip",
                "Some cells have no valid piece. Hover the status for details."));
            foreach (EquipmentHole hole in effectivePlan.Analysis.Holes)
            {
                text.AppendLine();
                text.Append(RowLabel(hole.Cell.BodyPartGroupDefName) + " · " + LayerLabel(hole.Cell.ApparelLayerDefName));
                if (!string.IsNullOrWhiteSpace(hole.DefName))
                {
                    text.Append(" — " + DefLabel(hole.DefName));
                }
                if (!string.IsNullOrWhiteSpace(hole.Blocker))
                {
                    text.AppendLine();
                    text.Append("  " + T("AbysmalOrderedWork.Equipment.Editor.BlockedBy", "Blocked by") + " " + DefLabel(hole.Blocker));
                }
            }
            return text.ToString();
        }

        private void DrawHeader(Rect inRect)
        {
            if (set == null)
            {
                return;
            }

            Rect row = new Rect(0f, 34f, inRect.width, 26f);
            Rect[] cells = UiFlex.Columns(row, UiSpacing.RowPadding, 2.4f, 1f, 1f, 1f);
            if (UiButtonBar.Button(cells[0], set.Name ?? ""))
            {
                OpenLoad();
            }
            if (UiButtonBar.Button(cells[1], T("AbysmalOrderedWork.Equipment.Editor.NewSet", "New set...")))
            {
                OpenNewSet();
            }
            if (UiButtonBar.Button(cells[2], T("AbysmalOrderedWork.Equipment.Editor.Save", "Save")))
            {
                SaveSet();
            }
            if (UiButtonBar.Button(cells[3], T("AbysmalOrderedWork.Equipment.Editor.SaveAs", "Save As...")))
            {
                OpenSaveAs();
            }
            DrawSetStatus(inRect);
        }

        private void DrawTabs(Rect inRect, HashSet<ApparelSlotKey>? preview)
        {
            if (layout == null || layout.Tabs.Count == 0)
            {
                return;
            }

            string[] labels = layout.Tabs.Select(tab => TabLabel(tab.Id)).ToArray();
            bool[] highlights = layout.Tabs
                .Select(tab => preview != null && preview.Any(cell => string.Equals(TabFor(cell), tab.Id, StringComparison.Ordinal)))
                .ToArray();
            UiTabBar.DrawScrollable(new Rect(0f, TabBaseY, inRect.width, 30f), labels, selectedTab, delegate(int index)
            {
                selectedTab = index;
                selectedCells.Clear();
                ResetContextForTabChange();
                metadataState.SelectedDefName = null;
            }, ref tabStart, 7, highlights);
        }






        private string BuildApparelTooltip(string? defName, string? cellName, int count, int order, bool added = false)
        {
            if (string.IsNullOrWhiteSpace(defName))
            {
                return (cellName ?? "") + "\n"
                    + T("AbysmalOrderedWork.Equipment.Editor.CellEmpty", "No apparel in this cell.") + "\n"
                    + T("AbysmalOrderedWork.Equipment.Editor.EmptyActions", "Click to select; right-click or double-click to add from Available.");
            }

            ThingDef? def = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
            StringBuilder text = new StringBuilder();
            text.AppendLine(def?.LabelCap.ToString() ?? defName);
            if (def != null && !string.IsNullOrWhiteSpace(def.description))
            {
                text.AppendLine();
                text.AppendLine(def.description);
            }

            if (catalog.Footprints.TryGetValue(defName, out ApparelFootprint? footprint))
            {
                text.AppendLine();
                text.Append(T("AbysmalOrderedWork.Equipment.Editor.Footprint", "Covers: "));
                text.AppendLine(string.Join(", ", footprint.Cells.Select(value =>
                    RowLabel(value.BodyPartGroupDefName) + " · " + LayerLabel(value.ApparelLayerDefName))));
            }

            if (def != null && def.apparel != null)
            {
                Thing? thing = EquipmentThingSafety.TryMakeThing(def,
                    def.MadeFromStuff ? GenStuff.DefaultStuffFor(def) : null);
                if (thing != null)
                {
                    text.AppendLine();
                    text.AppendLine("S " + thing.GetStatValue(StatDefOf.ArmorRating_Sharp).ToStringPercent()
                        + " · B " + thing.GetStatValue(StatDefOf.ArmorRating_Blunt).ToStringPercent()
                        + " · H " + thing.GetStatValue(StatDefOf.ArmorRating_Heat).ToStringPercent());
                    text.AppendLine(T("AbysmalOrderedWork.Equipment.Editor.Insulation", "Cold ") + thing.GetStatValue(StatDefOf.Insulation_Cold).ToStringTemperature()
                        + " · " + T("AbysmalOrderedWork.Equipment.Editor.Heat", "Heat ") + thing.GetStatValue(StatDefOf.Insulation_Heat).ToStringTemperature());
                }
                else
                {
                    text.AppendLine();
                    text.AppendLine(T("AbysmalOrderedWork.Equipment.Editor.StatsUnavailable",
                        "Armor and insulation stats are shown while an active game map is loaded."));
                }
            }

            if (!string.IsNullOrWhiteSpace(cellName))
            {
                text.AppendLine();
                text.AppendLine(cellName);
            }
            if (order > 0)
            {
                text.AppendLine(T("AbysmalOrderedWork.Equipment.Editor.CellOrder", "Order: ") + "#" + order);
            }
            if (count > 0)
            {
                text.AppendLine(T("AbysmalOrderedWork.Equipment.Editor.LocalCount", "Alternatives: ") + count);
            }

            text.AppendLine();
            text.Append(added
                ? T("AbysmalOrderedWork.Equipment.Editor.AddedActions", "Left-click pin; drag ≡ to reorder; right-click or double-click remove.")
                : T("AbysmalOrderedWork.Equipment.Editor.AvailableActions", "Left-click pin; right-click or double-click add to every covered cell."));
            return text.ToString();
        }

























        private static void NormalizePriorities(CellRule rule)
        {
            EquipmentSetEditing.NormalizePriorities(rule);
        }

        private void LoadCatalog()
        {
            catalog = EquipmentCatalogBuilder.Build(null);
            List<ApparelSlotKey> orderedCells = catalog.Cells
                .OrderBy(cell => LayerOrder(cell.ApparelLayerDefName))
                .ThenBy(cell => cell.ApparelLayerDefName, StringComparer.Ordinal)
                .ThenBy(cell => cell.BodyPartGroupDefName, StringComparer.Ordinal)
                .ToList();
            layout = EquipmentViewLayout.Build(
                orderedCells,
                TabFor,
                cell => cell.BodyPartGroupDefName);
        }

        private List<EquipmentSet> LoadLibraryForEditor(string? id)
        {
            if (!string.IsNullOrWhiteSpace(id))
            {
                if (EquipmentConfigSnapshotService.TryLoadGlobalTag(id,
                    out EquipmentSet? loaded, out string errorCode, out string message)
                    && loaded != null)
                {
                    return new List<EquipmentSet> { loaded };
                }
                EquipmentTransferUi.ShowFailure("load", errorCode, message);
                return new List<EquipmentSet>();
            }
            GlobalLibraryListResult result = EquipmentConfigSnapshotService.ListGlobalLibrary();
            EquipmentTransferUi.ReportGlobalLibraryRead(result, out _);
            return result?.Sets ?? new List<EquipmentSet>();
        }

        private bool TryLoadEditorSets(out List<EquipmentSet> sets)
        {
            if (!libraryMode)
            {
                sets = EquipmentSetStore.LoadAll();
                return true;
            }
            GlobalLibraryListResult result = EquipmentConfigSnapshotService.ListGlobalLibrary();
            EquipmentTransferUi.ReportGlobalLibraryRead(result, out string notice);
            if (!string.IsNullOrEmpty(notice))
            {
                sets = new List<EquipmentSet>();
                return false;
            }
            sets = result.Sets ?? new List<EquipmentSet>();
            return true;
        }

        private bool SaveEditorSet(EquipmentSet value)
        {
            if (!libraryMode)
            {
                return EquipmentSetStore.Save(value);
            }
            ExportEquipmentSetResult result =
                EquipmentConfigSnapshotService.ExportTagToGlobal(value, value.Name);
            if (!result.Success)
            {
                EquipmentTransferUi.ShowFailure("save", result);
                return false;
            }
            EquipmentTransferUi.NotifyGlobalLibraryChanged(onLibraryChanged);
            return true;
        }

        private void LoadSet(string? id)
        {
            List<EquipmentSet> all;
            if (libraryMode)
            {
                all = LoadLibraryForEditor(id);
            }
            else
            {
                all = EquipmentSetStore.LoadAll();
            }
            set = !string.IsNullOrWhiteSpace(id)
                ? all.FirstOrDefault(value => value.Id == id)
                : all.FirstOrDefault();
            if (set == null)
            {
                if (!libraryMode)
                {
                    set = new EquipmentSet
                    {
                        Name = "New equipment",
                        Role = EquipmentSetRole.Principal
                    };
                    EquipmentSetStore.Save(set);
                }
                else
                {
                    set = new EquipmentSet
                    {
                        Name = UniqueSetName(T("AbysmalOrderedWork.Equipment.Editor.NewDefaultName",
                            "New equipment"), all),
                        Role = EquipmentSetRole.Principal
                    };
                }
            }
            selectedCells.Clear();
            selectedTab = 0;
            weaponSearch = "";
            inventorySearch = "";
            inventoryScroll = Vector2.zero;
            addedSearch = "";
            ResetContextForSetLoad();
            dirty = false;
        }

        private void OpenLoad()
        {
            if (dirty)
            {
                PromptUnsaved(delegate { OpenLoad(); });
                return;
            }
            Find.WindowStack.Add(new Dialog_EquipmentSetLoad(delegate(EquipmentSet loaded)
            {
                LoadSet(loaded.Id);
            }, delegate(string deletedId)
            {
                if (set != null && string.Equals(set.Id, deletedId, StringComparison.Ordinal))
                {
                    set = new EquipmentSet
                    {
                        Name = T("AbysmalOrderedWork.Equipment.Editor.NewDefaultName", "New equipment"),
                        Role = EquipmentSetRole.Principal
                    };
                    dirty = false;
                    selectedCells.Clear();
                    selectedTab = 0;
                    tabStart = 0;
                    addedSearch = "";
                    search = "";
                    metadataState.SelectedDefName = null;
                    metadataState.HoverDefName = null;
                    ResetContextForSetLoad();
                }
            }, onUpdated: delegate(EquipmentSet replaced)
            {
                if (replaced != null && set != null
                    && string.Equals(set.Id, replaced.Id, StringComparison.Ordinal))
                {
                    LoadSet(replaced.Id);
                }
            }, libraryMode: libraryMode, onLibraryChanged: onLibraryChanged));
        }

        private static string UniqueSetName(string baseName, IEnumerable<EquipmentSet> existingSets)
        {
            return EquipmentSetNaming.UniqueName(
                baseName,
                existingSets.Select(item => item.Name));
        }

        private void OpenNewSet()
        {
            string baseName = T("AbysmalOrderedWork.Equipment.Editor.NewDefaultName", "New equipment");
            if (!TryLoadEditorSets(out List<EquipmentSet> existingSets))
            {
                return;
            }
            string title = libraryMode
                ? T("AbysmalOrderedWork.GlobalTag.Editor.NewTitle", "New global tag")
                : T("AbysmalOrderedWork.Equipment.Editor.NewTitle", "New equipment set");
            Find.WindowStack.Add(new Dialog_EquipmentSetName(
                title,
                UniqueSetName(baseName, existingSets),
                delegate(string name)
                {
                    EquipmentSet created = new EquipmentSet
                    {
                        Name = name,
                        Role = EquipmentSetRole.Principal
                    };
                    if (!SaveEditorSet(created))
                    {
                        if (!libraryMode)
                        {
                            Messages.Message(T("AbysmalOrderedWork.Equipment.Editor.SaveFailed",
                                    "The equipment set could not be saved."),
                                MessageTypeDefOf.RejectInput, false);
                        }
                        return null;
                    }

                    set = created;
                    selectedCells.Clear();
                    selectedTab = 0;
                    tabStart = 0;
                    weaponSearch = "";
                    inventorySearch = "";
                    inventoryScroll = Vector2.zero;
                    addedSearch = "";
                    search = "";
                    dirty = false;
                    metadataState.SelectedDefName = null;
                    metadataState.HoverDefName = null;
                    gridScroll = Vector2.zero;
                    addedScroll = Vector2.zero;
                    availableScroll = Vector2.zero;
                    ResetContextForSetLoad();
                    return created;
                },
                name => !existingSets.Any(item =>
                    string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase)),
                exportSnapshot: libraryMode
                    ? null
                    : new Func<string, EquipmentSet>(name => new EquipmentSet
                    {
                        Name = name,
                        Role = EquipmentSetRole.Principal
                    }),
                libraryMode: libraryMode));
        }
        private void OpenSaveAs()
        {
            if (set == null)
            {
                return;
            }
            EquipmentSet source = set;
            if (!TryLoadEditorSets(out List<EquipmentSet> existingSets))
            {
                return;
            }
            string title = libraryMode
                ? T("AbysmalOrderedWork.GlobalTag.Editor.SaveAsTitle", "Save global tag as")
                : T("AbysmalOrderedWork.Equipment.Editor.SaveAsTitle", "Save equipment set as");
            Find.WindowStack.Add(new Dialog_EquipmentSetName(
                title,
                UniqueSetName(source.Name + " copy", existingSets),
                delegate(string name)
                {
                    EquipmentSet copy = CopySet(source, name);
                    if (SaveEditorSet(copy))
                    {
                        set = copy;
                        dirty = false;
                        return copy;
                    }
                    return null;
                },
                name => !existingSets.Any(item =>
                    string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase)),
                exportSnapshot: libraryMode
                    ? null
                    : new Func<string, EquipmentSet>(name => CopySet(source, name)),
                libraryMode: libraryMode));
        }

        private void SaveSet()
        {
            if (set == null)
            {
                return;
            }
            set.Normalize();
            if (SaveEditorSet(set))
            {
                dirty = false;
                Messages.Message(libraryMode
                        ? T("AbysmalOrderedWork.GlobalTag.Editor.Saved", "Global tag saved.")
                        : T("AbysmalOrderedWork.Equipment.Editor.Saved", "Equipment set saved."),
                    MessageTypeDefOf.TaskCompletion, false);
            }
        }

        private void PromptUnsaved(Action completed)
        {
            Find.WindowStack.Add(new Dialog_EquipmentUnsaved(
                delegate
                {
                    SaveSet();
                    return !dirty;
                },
                delegate
                {
                    dirty = false;
                },
                delegate { },
                completed));
        }
        private static EquipmentSet CopySet(EquipmentSet source, string name)
        {
            EquipmentSet copy = new EquipmentSet
            {
                Name = name,
                Role = source.Role,
                Order = source.Order,
                WorkTypeDefName = source.WorkTypeDefName,
                Cells = source.Cells.Select(rule => new CellRule
                {
                    Cell = rule.Cell,
                    Alternatives = rule.Alternatives.Select(alternative => new CellAlternative
                    {
                        DefName = alternative.DefName,
                        Priority = alternative.Priority
                    }).ToList()
                }).ToList(),
                Inventory = source.Inventory.Select(group => new InventoryGroup
                {
                    Id = System.Guid.NewGuid().ToString("N"),
                    Count = group.Count,
                    EquipInHand = group.EquipInHand,
                    Alternatives = group.Alternatives.Select(alternative => new InventoryAlternative
                    {
                        DefName = alternative.DefName,
                        Priority = alternative.Priority
                    }).ToList()
                }).ToList(),
                ExecutionOrder = source.ExecutionOrder
                    .Where(entry => entry != null && entry.Kind == EquipmentEntryKind.ApparelCell)
                    .Select(entry => new EquipmentEntry
                    {
                        Kind = entry.Kind,
                        Cell = entry.Cell
                    })
                    .ToList()
            };
            copy.Normalize();
            return copy;
        }

        private static string TabFor(ApparelSlotKey cell)
        {
            return cell.ApparelLayerDefName switch
            {
                "OnSkin" => "OnSkin",
                "Middle" => "Middle",
                "Shell" => "Shell",
                "Belt" => "Belt",
                "Overhead" => "Overhead",
                "EyeCover" => "EyeCover",
                _ => "Other"
            };
        }

        private static int LayerOrder(string layerDefName)
        {
            return layerDefName switch
            {
                "OnSkin" => 0,
                "Middle" => 1,
                "Shell" => 2,
                "Belt" => 3,
                "Overhead" => 4,
                "EyeCover" => 5,
                _ => 100
            };
        }

        private static string TabLabel(string id)
        {
            return T("AbysmalOrderedWork.Equipment.Tabs." + id, LayerLabel(id));
        }

        private static string RowLabel(string defName)
        {
            BodyPartGroupDef? def = DefDatabase<BodyPartGroupDef>.GetNamedSilentFail(defName);
            return def == null ? defName : def.LabelCap.ToString();
        }

        private static string LayerLabel(string defName)
        {
            ApparelLayerDef? def = DefDatabase<ApparelLayerDef>.GetNamedSilentFail(defName);
            return def == null ? defName : def.LabelCap.ToString();
        }

        private static string DefLabel(string defName)
        {
            ThingDef? def = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
            return def == null ? defName : def.LabelCap.ToString();
        }

        private static string T(string key, string fallback)
        {
            return AbysmalOrderedWorkText.T(key, fallback);
        }
    }
}
