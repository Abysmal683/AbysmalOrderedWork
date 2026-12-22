---
title: ui-gadgets
owner: TBD
sources:
  - docs/reference/ui-gadgets.md
verified: 9ba4402
status: stale
---

# UI gadgets — reference

Last reviewed: **2026-12-22** (rounds 22-45: zones/safe zones, pickers, threat gating, calm/draft restore, shared default and per-pawn overrides, scope picker/resets, dynamic header widths and bold title measurement, dead-helper cleanup; Round 46: per-pawn per-map override blocks with `enabledOverride`, normal-zone principal inheritance; Round 47: linked maps model replaces source-map inheritance — shared per-save safe config independent of any map, per-map link override, shared `UiMiniCheck` next to map selectors, `Shared`/`Unique for this map` scope labels, scope picker without source heirs and disabled resets, pawn shared normal-zone assignment with per-map overrides (policy schema 8), Details cleanup and clipboard/reset changes; suite 288).


These gadgets are shared by the equipment editor and future Equipment-tab views. Use them instead of ad-hoc rectangles, colors or card loops.

## UiCard

```csharp
bool clicked = UiCard.Draw(
    rect,
    label,
    subLabel: null,
    selected: false,
    icon: null,
    tooltip: null);
```

- Draws the shared card background/border.
- Handles selected state and hover highlight/outline automatically.
- Places an optional icon before the text.
- Uses `Widgets.LabelEllipses`.
- Returns the left-click result.
- Use for apparel cells, candidate rows and set rows.
- Short two-line rows collapse to a readable `label · sublabel` line.
- Measured row heights have floors in multiples of 4 (`UiCard.Measure`: 40 for two lines, 32 for one line) so hover/selected borders do not misalign labels.

`UiCardPreview.Draw(rect, label, subLabel, icon, state, selected, labelColor, fill)`
(`UiDragGhost.cs`) draws the same fill, icon, labels and border state without any
interaction: it never resolves hover and never consumes clicks, so a floating
drag preview keeps the real state color while following the cursor.

## UiGrid

```csharp
int columns = UiGrid.Columns(area, 54f, 6f);
Rect cell = UiGrid.Cell(area, index, 54f, 6f);
float height = UiGrid.Height(area, count, 54f, 6f);
```

- Keeps cells square.
- Computes columns/rows from the available area.
- Use for the apparel cell matrix.

## UiSearchField

```csharp
search = UiSearchField.Draw(rect, search, tooltip);
```

- Shared text field with optional tooltip.
- Use for candidate/search panels.
- `UiSearchField.ShouldHandleCancel(cancelKeyDown, focusedControlName)` (round 36 S38) decides whether Esc clears the search focus: it returns true only when `cancelKeyDown` is true and no named control owns the keyboard focus (`GUI.GetNameOfFocusedControl()` empty/null), so the field yields Esc to a focused inline rename field instead of consuming it.

## Layout rules

- Build rects with `UiRows`, `UiFlex`, `UiTable`, `UiInset`, `UiGrid`.
- Use `UiButtonBar` for actions.
- Use `UiTabBar` for tabs.
- Use `UiScrollPane` for scrollable content.
- Every scroll pane needs a distinct owner token; sharing `this` between sibling panes lets one scrollbar drag the other.
- Use `UiZebra` for long rows.
- Use `UiColors`; do not add literal colors in screens.
- `UiSpacing.EllipsisSlack` (13) / `UiSpacing.EllipsisPadding` (1) / `UiSpacing.FitLabelWidth(measuredWidth, maxWidth)` (`Source/UI/Layout/UiSpacing.cs`) — size a label rect from its measured text: RimWorld's `Text.ClampTextWithEllipsis` keeps a label whole only when the rect is at least 13 px wider than the measured text, so a fitted rect is `measured + EllipsisSlack + EllipsisPadding` clamped to `maxWidth` (0 when either input is non-positive). Use it for measured titles, headers, index/level/number columns and label gutters instead of `Text.CalcSize` alone.
- New repeated visual behavior must become a documented gadget instead of being copied.

Related: `ui-layout-rules.md`.

## Safety and memory

- Do not keep static caches of `Thing`, `Pawn` or def instances across screens. Build them per draw/screen and let them be collected.
- Do not use null-forgiving operators to bypass nullable analysis. Prefer explicit checks and locals.
- Guard a panel's draw path with a bounded `try/catch` and `Log.ErrorOnce`; render a small fallback instead of crashing the window.
- Do not retry an action in a loop after an exception.
## UiSourceIcons

```csharp
UiSourceIcons.Draw(rect, sources, maxVisible: 3, iconSize: 16f);
```

- Right-aligns source item icons.
- Shows `+N` when more than the visible limit.
- Tooltip lists every source def.
- Use beside summary/stat rows; do not put source icons inside the label text.

Safety rules:
- no static `Thing` caches;
- no per-frame disk reads;
- no per-frame debug logging.

> Migrated content: see the corresponding feature/operations doc; this reference is retained for lookup.

## Drag helpers (standardized)

- `UiDragToggle` (`Source/UI/Layout/UiDragToggle.cs`) — drag-to-toggle groups (checkboxes/rows): first affected row decides the target value, dragging applies it across rows, MouseUp resets. Used by SkillFilter and AnchorConfig.
- `UiDragPriority` (`Source/UI/Layout/UiDragPriority.cs`) — suppresses parent window drag while the pointer is over a module (`Begin`/`BlockOver`/`Block`/`Reset`/`IsBlocked`).
- `UiDragState` / `UiDragList` / `UiDragGhost` — row/flow drag state, scrollable list drag, floating card and destination preview. `UiDragState(name, slotIndex: true)` treats target indices as insertion slots (`0..count`), so a slot equal to the source is a valid target (used by Work Control lanes and the palette). `UiDragGhost` owns the shared floating card (`DrawFloating(icon, label, mouse, preferredSize, preview, tooltip)`, the optional last argument showing a tooltip while dragging — Work Control zone paint passes `OrderedWork.WorkControl.ZonePaintTip` there), shaped like the dragged element with its text inside and an optional positive `preferredSize` (Work Control lanes and the palette pass the lane card size) plus the optional `Action<Rect> preview` hook: when supplied the caller draws the exact mirror of the real card/row inside `card` and the default label and border are skipped (Work Control and the palette pass `WorkControlRows.DrawCardSurface`; editor Added/inventory/assigned-set previews call `UiCardPreview.Draw`, and pawn Required/local previews re-run their real card/row drawers). Every floating card gets ~10% extra width through `UiDragCardLayout.ExtraSpaceFactor` (1.1) and `UiDragCardLayout.ExtraWidth(width)`; `CardWidth` applies it to the measured width (after the min/max clamp) and `DrawFloating` applies it to a caller `preferredSize` width, so labels and borders never sit flush. It also owns the phantom slot (`DrawSlot`), the insertion line and `DrawDestination(rect, axis, before, bodyMode, icon, label)`, which draws the line or the phantom body; apparel destinations follow `OrderedWorkSettings.equipmentApparelDragGap`, Work Control follows its own `workControlDragSlotBody`. `UiDragAxis` names the insertion-line orientation (`Horizontal` line splits a vertical row stack on cursor `y`; `Vertical` line splits a horizontal card flow on cursor `x`). `UiDragState.DragThreshold` (4 px) is the single press-to-drag threshold shared by `UiDragState.UpdateMoved`/`Moved`, `UiDragList` and the safe-zone row drags. Pure helpers in the same file: `UiDragMidpoint.IsBefore`, `UiDragGap.InsertIndex`/`ShiftedIndex`/`NoGap` and the body-mode lift helpers `Hidden`/`VisibleIndex`/`VisibleGapIndex`/`SlotCount`, `UiDragGhost.GapIndex`, `UiDragCardLayout` (`CardWidth`/`CardHeight`/`LineCount`/`ExtraSpaceFactor`/`ExtraWidth`), `UiDragLane` (`VisibleGhostIndex`/`SlotFor`/`SlotCount`), `UiDragCardGesture` (`IsRemove` = right-click only, `IsDragStart` = plain left press) and `UiDragPaintGesture` (`IsPaintButton` = left/right, `IsErase` = right, for the scheduler brush).
- `UiDragRelease.ShouldCancel(dragActive, buttonHeld, repaintPass)` and `UiDragState.CancelIfReleased()` / `CancelIfReleased(int button)` — the single release rule: poll `Input.GetMouseButton` on the Repaint pass so a drag released outside the panel/list cancels (no drop, no stuck ghost) while an inside release still completes in the same frame. Owners also use `UiDragState.Moved`/`UpdateMoved` and `ClearTarget`. Used by every drag surface, including `UiDragList`, the settings reorder coordinator, the scheduler brush, the Zone Manager and Details safe-zone rows, and Work Control, whose `PollReleasedDrags` runs every frame from `MainTabWindow_WorkControl.DoWindowContents` and also resets the zone-paint payload.
- `UiDragList` — scrollable row list: gap/line destination (per `equipmentApparelDragGap`), lifted source and exact floating row preview; `Dialog_WorkControlDetails.Focus`, WorkPanel rows and the mod settings reorder panels use it or the shared coordinator in `OrderedWorkMod.Helpers.cs`.
- `WorkTypeColorRules.CardFill(workType, lifted)` / `CardFill(defName, lifted)` — shared translucent WorkType fill painted across a whole card or row (`CardFillAlpha` 0.28, `LiftedFillAlpha` 0.55 while dragged; falls back to `UiColors.Card` when the type is null/empty). Used by Work Control cards, palette chips, Work Panel rows and Focus priority/remaining rows instead of a left accent strip. A future global color-picker tool is tracked in `odd/tasks/worktype-color-tool.md`.
- `WorkTypeColorRules.CardStyle(pawn, workType)` — WorkType card border style for the shared `UiBorder` precedence. The default color is the skill/passion tint from the pure `OrderedWork.Core.WorkTypeTint` gradient (near-black worst → dark red → orange → gold best, 75% skill position up to the reference cap `min(20, SkillRecord.MaxLevel)` + 25% passion over `Passion.Major`), or `UiColors.BorderDefault` when no pawn is shown; levels above the reference cap return `UiColors.Overcap` (bright cyan `0.45, 0.88, 1.0`, pure `WorkTypeTint.Overcap`/`ReferenceCap`/`IsOvercap`); hover/selected keep `UiColors.AvailableHighlight`/`UiColors.SelectionGreen`.
- `WorkPanel.RowSlice(row, x, width)` / `WorkPanel.DrawRowText(row, text)` / `WorkPanel.DrawCellText(cell, text, anchor)` (`Source/UI/WorkPanel/WorkPanel.cs`) — full-row-height slice plus `Widgets.LabelEllipses` with a fixed anchor, used for the padded, vertically centered Work Panel rows and headers.
- `WorkPanel.DrawBoldRowText(row, text)` / `WorkPanel.DrawModuleTitle(row, title, tooltip)` — bold ellipsized module title with a hover tooltip, used for every Work Panel module header (round 23) and, since round 27 (`e71c2cb`), for every module title in the Schedule tab (`ScheduleEditorView`, Focus, Zone, Zone Manager) and in the Equipment/Apparel tabs (Sets title, WorkType role header, pawn Addable/Weapons/Inventory/Expected/Summary headers). Round 45 adds the matching internal measures `WorkPanel.MeasureBoldWidth(text)` and `WorkPanel.MeasureRowWidth(text)` (temporary `FontStyle.Bold`/`FontStyle.Normal` with `Text.WordWrap` off, style restored in `finally`), so allocation widths match the drawn text. Round 46 applies `MeasureBoldWidth` to the Zone Manager header (round 45) plus the Details Zone header, Focus header, Priorities header and Schedule hours title (`ScheduleEditorView` passes the bold-measured width to `ScheduleTabMetrics.HoursTitleRow`); equipment headers stay full-width/fixed-ratio and unchanged.
- `Dialog_ZoneManager` / `Dialog_ZoneDeleteConfirm` (`Source/UI/Dialogs/Dialog_ZoneManager.cs`) — the dedicated global zone window and its safe-delete modal. Shared gadgets: `UiPresetDialog.DrawFrame` title-safe frame, `UiRows` control stack, `UiScrollPane` with private owner tokens, `UiSearchField`, `UiButtonBar.ButtonEllipsis` with disabled-reason tooltips, `WorkPanel.DrawBoldRowText` for the Safe zones header, and the shared `UiMiniCheck` next to the map selector (checked linked / unchecked unique; `MapRowCheckSize` 16, `MapRowCheckRect`). Zone list rows are 28 px with a 6 px gap, 18 px live `area.Color` swatch, ellipsized label, used-by count and cell-size tooltip, previewed on the map via `Area.MarkForDraw`, right-click action FloatMenu, double-click safe-zone toggle, click-again/empty-area/Esc deselect (`ZoneListSelection.Toggle`), inline rename (Enter commits/consumes, Esc cancels) and red only for existing zero-cell areas. The Safe zones section has one 22 px header row (`ZoneManagerRects.SafeZoneHeaderSlots`) allocated by `AllocateSafeZoneHeaderWidths` (`SafeZoneHeaderWidths`, bold title via `WorkPanel.MeasureBoldWidth` and control via `WorkPanel.MeasureRowWidth`), unified `Shared`/`Unique for this map` scope control opening `Dialog_SafeZoneScopePicker`, `Add (n/5)` opening `Dialog_SafeZoneCandidatePicker` (two-line rows, wrapped map tooltip) and the `Safe zones: On/Off` switch; rows are label-only, reorder via `UiDragState("safe-zone")`/`UiDragGhost` body-gap ghost + tooltip, remove by right-click only, and block parent window drag. `Dialog_ZoneDeleteConfirm` keeps the reassign selector visible but disabled with zero affected pawns (`OrderedWork.Zone.ReassignDisabledTip`). Live colors, rename/color/delete on the actual `Area` (Home cannot rename/delete/color), `CanUseAreaActions` expanded/reduced through vanilla designators with a 440x96 minimized bar, Invert that stays open.
- `Dialog_WorkControlDetails.Zone.cs` (`Source/UI/Dialogs/Dialog_WorkControlDetails.Zone.cs`) — pawn-only unified minimal Zone module (R47). Left **Zone** column: bold `Zone` title measured with `WorkPanel.MeasureBoldWidth`, map selector with a normal-zone link `UiMiniCheck` next to it (`ZoneAssignmentService.IsNormalZoneLinked`/`ToggleNormalZoneLink`, checked = linked, unchecked = unique), normal-zone state selector (`Linked: {0}` / `Unique for this map: {0}` / live label or `Unrestricted`) with 16 px live-color swatch, click menu (`Link to shared zone` when overridden, `Unrestricted`, Home/player allowed areas), right-click relink on an override, `Clipboard` Copy/Paste (shared normal-zone assignment + per-map normal-zone overrides + per-map own safe lists with `enabledOverride` + legacy enable override, keeping `safeZoneRestore` and applying the effective normal zone live), two-phase `Reset overrides` (`SafeZoneService.ResetPawnOverrides(pawn)`, disabled when `PawnHasOverrides` is false), missing-area warning. Right **Safe zones** column: bold header only; scope button `Inheriting` or `Own` opening `Dialog_PawnZoneScopePicker`; Inherit shows the effective map list read-only (no `Inherited: On/Off` card); Own shows the `Safe zones: On/Off` per-map switch, editable own list (max 5, shared drag ghost, right-click remove) and `Add (n/5)` (`Dialog_SafeZoneCandidatePicker`); when Own, scope/enable/reset share one row and reset is disabled with nothing to reset on the map. No `Open Zone Manager` button.
- `Dialog_ZonePicker` (`Source/UI/Dialogs/Dialog_ZonePicker.cs`) — scrollable searchable zone picker replacing vanilla FloatMenus for Work Control zone cells and the header `Apply to all` action. Uses `UiPresetDialog.DrawFrame`/`HandleListKeys`/`TryConsumeConfirm`/`DrawEmptyState`, `UiSearchField`, `UiScrollPane` with a private owner token, `UiZebra.Draw` zebra rows with `ZoneManagerMetrics.SwatchSize` swatches (live area color), ellipsized labels, hover/selected `UiBorder` rows and tooltips (`OrderedWork.Zone.Picker.RowTip`: `{0} — click, double-click or press Enter to assign.`); no row is selected on open or after a search change (`ZonePolicyRules.ZonePickerSelection` clears an out-of-range index instead of falling back to the first row) so hover and keyboard selection only apply; lists `Unrestricted` plus `ZoneAssignmentService.AssignableAreas`, filters through `ZonePolicyRules.ZonePickerMatches` (label or logical key, case-insensitive), supports click/double-click/Enter assign, Up/Down and Esc, previews the hovered or keyboard-selected area's cells on the map while open through `Area.MarkForDraw` (cleared when nothing is hovered and in `PostClose`), and is a draggable, non-resizable window (`resizeable = false`, `draggable = true`) whose size comes from `PresetDialogMetrics.PickerWindowWidth` 420 and, since round 36 S37, `Max(MinWindowHeight, PickerWindowHeight(items.Count, true, 0f, StandardMargin))` (title + body padding + search field + outer window margin plus up to 10 rows; fixed height with a scrollbar beyond 10, round 35 S36).
- `Dialog_ZoneColorPicker` / `ZoneColorUi` (`Source/UI/Dialogs/Dialog_ZoneManager.cs`) — the zone color picker is a `Dialog_ColorPickerBase` subclass (`Widgets.ColorComponents.None`, opaque alpha, `ShowDarklight`/`ShowColorTemperatureBar` off) exposing the vanilla HSV wheel plus the 8-color `ZoneColorUi.PaletteColors` built from `ZonePolicyRules.ColorPalette`; `ZoneColorUi.FromHex`/`ToHex` convert between hex strings and `Color`. Use this subclass instead of a FloatMenu color list whenever a zone/area color is edited.
- `Dialog_SafeZoneScopePicker` (`Source/UI/Dialogs/Dialog_SafeZoneScopePicker.cs`) — standard linked-maps safe-zone scope picker (`Window`, draggable, non-resizable, close X only, title `ScopePickerTitle`). Drawn with `UiPresetDialog.DrawFrame`/`UiRows`/`UiButtonBar.ButtonEllipsis`: link/override toggle (`Link this map to shared config` / `Unlink this map (unique for this map)`, closes), `Reset everything`, `Reset all pawn overrides`, `Reset pawn overrides on this map` and `Reset all map overrides` (two-phase confirm within 5 s with `armedReset`/`armedUntil`, `ScopePickerResetTip`, closes after confirm), each disabled with `ScopeResetDisabledTip` while its layer has nothing to reset. There is no source-heir list and no fallback warning.
- `Dialog_PawnZoneScopePicker` (`Source/UI/Dialogs/Dialog_PawnZoneScopePicker.cs`, R46 S70/R47) — standard pawn-scoped safe-zone scope picker opened by the Details Zone scope control (`Window`, draggable, non-resizable, close X only, title `PawnScopePickerTitle`). Two action rows over `SafeZoneRules.BuildPawnScopeMenuEntries`: override toggle (`Use own override for this map` / `Disable override (inherit)`, enabled when a map is selected, tinted while Own) and two-phase `Reset this pawn's overrides on this map` (`ResetPawnMapOverride` → `ResetPawnOverridesOnMap`, 5 s confirm, enabled only when the pawn has a per-map safe-zone or normal-zone override on that map; disabled with `PawnScopeResetDisabledTip`); no global/cross-pawn actions.
- `UiMiniCheck` (`Source/UI/Layout/UiPresetDialog.cs`, R47 S74/S75) — shared compact checkbox without a label drawn next to map selectors: `Draw(rect, isChecked, enabled, tooltip)` uses `Widgets.Checkbox` at up to `MapRowCheckSize` 16 px, tips the whole rect, never toggles when disabled, and returns true only when enabled and the value changed. Used by the Zone Manager map row (`ZoneManagerRects.MapRowCheckRect`) and the Details normal-zone map selector.
- `ZoneManagerMetrics` / `WorkControlZoneColumnMetrics` (`Source/UI/Layout/WorkPanelLayout.cs`) — pure pixel metrics for the Zone Manager window (default 560x540, min 460x420, 28/6 rows, 18 swatch, 64 inline buttons, one/two action rows, 440x96 minimized bar, `SafeZoneHeaderHeight` 22, `SafeZoneRowHeight` 20, `SafeZoneRowGap` 1, `SafeZoneTitleMinWidth` 56, `SafeZoneAddMaxRatio` 0.24, `SafeZoneSwitchMaxRatio` 0.36, `MapSelectorMinWidth` 120; round 47 `MapRowCheckSize` 16, `MapRowCheckX(rowWidth, followWidth)`, `DetailsMapButtonWidth(rowWidth, titleWidth)`, `MapRowFollowWidth`/`MapRowMapButtonWidth` reserving the check; round 43-45 `SafeZoneTitlePreferredWidth`/`SafeZoneScopePreferredWidth`, `SafeZoneHeaderWidths`/`AllocateSafeZoneHeaderWidths` without warning, `ZoneManagerRects.MapRowCheckRect`, `SafeZoneHeaderSlots` (`Title`/`ScopeControl`/`Add`/`Switch`), `SafeZoneRowLabelRect`; `ZoneManagerRects` no longer has a warning or remove rect) and the Work Control quick zone column (`ColumnWidth` 128, `CellHeight` 30, `SwatchSize` 16, `PaintDragThreshold` 4, `ColumnExtent`/`LaneX`/`CellY`/`RowVisible`/`LabelWidth`/`CellAt`/`PaintRowAt`/`TraversedRows`; default on through `ZonePolicyRules.DefaultWorkControlZoneColumn`).
- `AddTypeRowLayout` (`Source/UI/WorkPanel/WorkPanel.WorkTypes.Layout.cs`) — pure measurement rules for the add-worktype/Focus picker: `WindowWidth(maxLabelWidth, chrome)` / `WindowWidth(..., min, max)` clamps to `MinWindowWidth` 340 / `MaxWindowWidth` 630 (round 25, about 30% narrower than the round 24 460/900), `MaxWindowWidthForScreen(screenWidth)` caps the maximum to the screen minus `ScreenMargin` 16 on each side (`ScreenMargin * 2`; non-positive screen width falls back to 630), `ContentWidth(maxLabelWidth, iconSize, gap)` is the real row content (label + ellipsis slack + padding + icon + gap), `TextWidth` returns the whole text area left of the icon and `IconX` places the icon after the measured text clamped to the row edge. `WorkPanelAddTypeWindow` (`Source/UI/WorkPanel/WorkPanel.WorkTypes.Picker.cs`) also uses 28 px rows (`UiSpacing.RowHeight`), up to 12 visible rows, a height that fits only the visible rows (no forced scrollbar), reserves the scrollbar gutter (`WorkGridScrollView.Thickness`) only when `types.Count > MaxVisibleRows`, and keeps a title-safe panel fill below the title bar.
- `WorkPanelMetrics` / `WorkTypesHeaderSlots` (`Source/UI/Layout/WorkPanelLayout.cs`) — pure Work Panel layout rules (module padding/header metrics, column ratios and bounds, work types header/toolbar slots, stacked heights, skills/base-stats and expanded giver/stats splits, and the Cannot section: `MaxUnableVisibleRows` 5, `UnableRowHeight` 24, `UnableSectionHeight(count)`).
- `ScheduleTabMetrics` (`Source/UI/Layout/WorkPanelLayout.cs`) — pure pixel metrics for the Schedule tab mosaic and parent dialog: `ModuleGap` 8, `HoursModuleHeight` 136 (round 26 title-row controls), `HoursButtonWidth` 64, `HoursBrushMinWidth` 96, `HoursBrushMaxWidth` 240, `FocusModuleHeight` 212, `ZoneMinHeight` 160 with `ZoneContentHeight` 148, `FocusHeaderHeight` 24, `FocusColumnHeaderHeight` 20, `FocusRowHeight` 24, `FocusActionRowHeight` 24, `MinContentWidth` 860, `MinContentHeight` 524, `ScrollGutter` 20, `DefaultContentHeight` 544, `DefaultViewportHeight` 524, `WindowMargin` 18, `HeaderChrome` 92, `WindowChromeWidth` 60, `WindowChromeHeight` 148, `DefaultWindowWidth` 1100, `DefaultWindowHeight` 692, `MinWindowWidth` 940, `MinWindowHeight` 560, the `WindowContentWidth`/`WindowContentHeight`/`WindowViewportWidth`/`WindowViewportHeight` helpers, `HoursTitleRow(contentWidth, measuredTitleWidth)` returning `ScheduleHoursTitleSlots`, plus `ZoneModuleHeight(contentHeight)` and `FocusContentHeight(priorityRows, actionButtons)` (six action buttons fit `FocusModuleHeight` 212 through `FocusContentHeight(6, 6)`).
- `UiPresetDialog` / `PresetDialogMetrics` / `PresetDialogSelection` / `ZoneListSelection` / `UiMiniCheck` (`Source/UI/Layout/UiPresetDialog.cs`) — shared RimWorld-complementary save/load preset layout and picker standard. Metrics and row/card drawing as in the Round 36-37 picker standard (`HeaderHeight` 28, `RowHeight` 32, `RowGap`/`Gap` 4, `BodyPadding` 10, `SaveRowHeight`/`ActionRowHeight` 28, `WindowMargin` 18, `ScrollbarGutter` 20, `ScreenMargin` 16, `MinWindowWidth` 414, `MaxWindowWidth` 720, `MinWindowHeight` 150, `PickerWindowWidth` 420, `MaxVisibleRows` 10, `PickerRowWidth`/`PickerWindowHeight`/`PickerWindowSize`, row-height/gap overloads, `WindowWidth`/`MaxWindowWidthForScreen`, `ActionWidth`/`ActionsWidth`/`VisibleRows`/`ListContentHeight`/`ListBodyHeight`/`RowSlots`/`ActionRowWidth`/`ActionRowStart`/`FitActionWidths`); Round 45 removed dead `ListWindowSize`. Draw helpers `DrawFrame`, `DrawMessage`, `DrawEmptyState`, `DrawNameField`, `DrawSaveRow`, `DrawRow`, `DrawPickerRow` (incl. icon overload), `DrawPickerRowTwoLine` (R41 44 px two-line candidate rows), `DrawActionRow`, `DrawConfirmBar`; keys `TryConsumeConfirm`, `HandleListKeys`, `InlineEditKey`/`CancelKeyCancelsInlineEdit`, `ZoneListSelection.SameKey`/`Toggle` (R41 row deselect), and `UiMiniCheck` (R47 shared 16 px mini checkbox). Used by preset dialogs, equipment set load/name/picker/unsaved, `ProfilesPanel`, `ZoneManager`/`Dialog_ZonePicker`/`Dialog_SafeZoneCandidatePicker`/`Dialog_SafeZoneScopePicker`/`Dialog_PawnZoneScopePicker`, `WorkTypeComboWindow`, `Dialog_SkillFilter`, `Dialog_PawnPicker`, `Dialog_AnchorSearch`, `Dialog_EquipmentInventoryPicker` and the map-selector check.
- `FocusRowNumbers` (`Source/UI/Layout/WorkPanelLayout.cs`) — pure Focus row numbering: `Priority(index)` returns `index + 1` (clamped at 1), `Remaining(priorityColumns, index)` returns `priorityColumns + index + 1` (continuing the list after the configured priority column count), so both Focus lists read like the Work tab row numbers.
- `UiBorder` — border-only visual language with precedence: hover (3px, top, bright green) > state+selected (2px, state color) > selected (2px, soft green) > state (1px, state color: forced red + gold lock, compare blue) > default (1px base gray). Colors come from a caller `UiBorderStyle` (not hardcoded); background never changes by state. Module styles: `UiBorderStyle.Standard` and `WorkTypeColorRules.CardStyle`; editor left state strips were removed in favour of this full-rect border. `UiColors.ActiveState` (`0.55, 0.88, 0.42, 0.95`) is the state color for the active WorkType on Work tab rows, which always draw the `CardStyle` border over `CardFill` (selection keeps the state color at 2 px through `state+selected`).

## Mod settings helpers

- `OrderedWorkMod.DrawSettingsSection(list, key, title)` (`Source/Mod/OrderedWorkMod.Helpers.cs`) — collapsible section header with divider over `UiCollapsibleSection.Header`; sections start expanded and only explicitly collapsed keys are remembered. Use it for every group in the General and Rules tabs.
- `OrderedWorkMod.DrawSettingsSlider(list, ref value, min, max, label)` — shared one-row integer slider (`UiSpacing.ControlHeight`, rounded with `Mathf.RoundToInt`); use it instead of per-setting slider rectangles.
- `OrderedWorkMod.DrawSafeZoneWeightSlider(list, ref value, label, tooltip)` (`OrderedWorkMod.GeneralTab.cs`) — the same one-row slider plus a row tooltip for the five safe-zone weight settings (danger, temperature, environment, comfort since round 36, distance); values are clamped to `SafeZoneWeights.MinWeight` 0 .. `MaxWeight` 100 before and after drawing.
