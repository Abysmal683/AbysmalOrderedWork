---
title: ui-layout-rules
owner: TBD
sources:
  - docs/reference/ui-layout-rules.md
verified: 9ba4402
status: stale
---

# UI layout constraints

Last reviewed: **2026-12-22** (rounds 22-38: zones/safe zones, pickers, threat gating, calm/draft restore, global default and per-pawn overrides; Round 39: layered safe-zone rows in Zone Manager, source-map/unique/reset controls, Details two-control layout with inherited preview and Clipboard; Round 41: two-line picker rows, `ZoneListSelection` deselect; Round 42: Zone Manager panel reorder, uniform inheritance scope, follow-map-view switch, single 22 px safe-zone header row; Round 43: unified scope/source control, full-width safe-zone title with header/map-row width rules, hover × row removal removed; Round 44: scope/source control opens the standard `Dialog_SafeZoneScopePicker` with action buttons (override toggle, Reset all overrides, Reset pawns, Reset maps), source-heir list only while inheriting and current-map reset removed; dynamic title/chip width allocation via `AllocateSafeZoneHeaderWidths`/`SafeZoneHeaderWidths`; Round 45: safe-zone title measured with the bold style (`WorkPanel.MeasureBoldWidth`) and the scope control with the normal row style (`WorkPanel.MeasureRowWidth`) before allocation, dead safe-zone metrics/helpers removed; Round 46: pawn per-map safe-zone override blocks carry `enabledOverride`, normal zones inherit the principal map by area name unless overridden, Details Zone layout reduced to minimal pawn-scoped rows (state selector + Clipboard/Reset overrides; scope control + inherited/own rows), Zone Manager scope picker adds Reset pawn overrides on this map, and bold title measurement applies to Details Zone/Focus/Priorities/Schedule hours headers; suite 287).


Facts and invariants for Ordered Work IMGUI layout.

## Rect semantics

- `Rect.ContractedBy(n)` returns a smaller rectangle; it does not move drawing.
- Drawing inside a contracted rectangle requires `GUI.BeginGroup(inner)` or explicit `inner.x`/`inner.y` offsets.
- Backgrounds use the outer rectangle. Content uses the inner rectangle.

## Metrics

| Token | Value |
|---|---:|
| Margin | 8 |
| Padding | 6 |
| Gap | 6 |
| Scrollbar | 12 |
| Resizer | 16 |

Margin is outside the background. Padding is inside it.

## Scroll views

- `Widgets.BeginScrollView` paints its scrollbar inside the viewport.
- Reserving width in `viewRect` alone does not reserve space for that bar.
- External tracks use `WorkGridScrollView` and `Widgets.BeginScrollView(viewport, ref scroll, view, false)`.
- The track is reserved before the content viewport is computed.
- Track input is handled before content drawing; the track is drawn after content.

## Nested scrolling

- The outer scrollbar is external.
- `UiDragList` uses the shared external `WorkGridScrollView` track, with one owner per list.
- Inner lists reserve their own scrollbar before drawing rows.
- When an outer bar appears, content width shrinks before inner lists are laid out.
- Two scrollbars must not share the same right edge.

## Lists and dropdowns

- Every list, column and dropdown row uses zebra.
- Clickable rows use hover feedback.
- Long labels use `Widgets.LabelEllipses` with a full-text tooltip.
- RimWorld's `Text.ClampTextWithEllipsis` (behind `Widgets.LabelEllipses`) keeps a label
  whole only when the rect is at least 13 px wider than `Text.CalcSize`. Any rect sized from
  a measured label (module titles, index/level columns, row label gutters) adds
  `UiSpacing.EllipsisSlack` (13) + `UiSpacing.EllipsisPadding` (1) and is clamped by
  `UiSpacing.FitLabelWidth(measuredWidth, maxWidth)`, so labels elide only when they
  genuinely run out of space.
- Dropdowns reserve scrollbar width and use a wider default.
- Small popups that open over a panel (the Work Panel add-worktype popup, `WorkPanelAddTypeWindow` in `Source/UI/WorkPanel/WorkPanel.WorkTypes.Picker.cs`, also used as the Focus priority picker) keep the title bar on the normal window background and start the gray `UiColors.PanelBody` fill below it, so the vanilla close X is never covered. Round 24 measures the real content row in the small font (`AddTypeRowLayout.ContentWidth`: widest label + ellipsis slack + padding + passion icon + gap) and clamps the width through `AddTypeRowLayout.WindowWidth(rowWidth, chrome, min, max)`; round 25 narrows the shared picker to min 340 / max 630 (`AddTypeRowLayout.MinWindowWidth`/`MaxWindowWidth` in `Source/UI/WorkPanel/WorkPanel.WorkTypes.Layout.cs`, ~30% narrower), with the max from `AddTypeRowLayout.MaxWindowWidthForScreen(screenWidth)` (630, or the screen minus `ScreenMargin` 16 px on each side; a non-positive screen width falls back to 630). It uses 28 px (`UiSpacing.RowHeight`) rows and up to 12 visible rows; the height fits only the visible rows, so a short list has no forced vertical scrollbar, and the chrome reserves the scrollbar gutter (`WorkGridScrollView.Thickness`) only when the list can actually overflow (`types.Count > MaxVisibleRows`). Rows draw zebra over that panel background plus a hover border only (no extra row fill); `AddTypeRowLayout.TextWidth` gives the label the whole text area left of the icon and `IconX` puts the icon after the measured text clamped to the row edge, so labels elide only when they truly run out of space (at the width cap); round 21 added the search field and `No matches` state.

## Details Schedule mosaic

- The Schedule tab (tabs: Work / Schedule / Equipment when enabled; no Zone tab) stacks
  `UiPanel` modules with `UiSpacing.Small` gaps: Schedule hours on top, then Priorities and
  Remaining as two separate bottom panels (`UiFlex.Columns` 1.35:1, each with its own
  background), then Zone. Prioritized and remaining content never share one wrapping
  background.
- Each module owns its padding/background; the Remaining list uses `UiScrollPane` with its
  own scroll owner, and the Priorities panel uses `UiTable` (priority rows | actions). The
  Zone module has no scroll list (its two columns are fixed rows).
- Panel sizes are pixel constants in `ScheduleTabMetrics` (`Source/UI/Layout/WorkPanelLayout.cs`):
  hours 136, Focus 212, Zone minimum 160 with 148 content, module gap 8
  (`UiSpacing.Small`), minimum content 860x524 (`MinContentHeight`). The default window is
  derived from the content minimum: `DefaultWindowWidth` 1100, `DefaultWindowHeight` 692,
  `MinWindowWidth` 940, `MinWindowHeight` 560 (window margin 18 per side, header/tab rows
  92, top gap 8, side insets 12 per side and bottom inset 12, i.e. `WindowChromeWidth` 60
  and `WindowChromeHeight` 148); `WindowContentWidth`/`WindowContentHeight` and
  `WindowViewportWidth`/`WindowViewportHeight` are the pure helpers. At the default window
  the tab receives 544 px (`DefaultContentHeight` = 524 + the 20 px scroll gutter), leaving
  a 524 px viewport, so the whole mosaic fits without scrolling; shorter windows scroll
  instead of raising the minimum height. The detail window is resizable and draggable.
- The Schedule hours title row holds the **Schedule** title, `Load`/`Save` (64 px each) and
  the assignment brush (96..240 px) on one row (`ScheduleTabMetrics.HoursTitleRow` returning
  `ScheduleHoursTitleSlots`, `HoursButtonWidth` 64, `HoursBrushMinWidth` 96,
  `HoursBrushMaxWidth` 240): the title keeps its measured width plus ellipsis slack while it
  fits and otherwise yields first, the brush drops before the buttons, and on a tiny row
  the buttons disappear leaving only the fitted title. The row label gutter is measured with
  `UiSpacing.EllipsisSlack` and clamped to 40-120 px (`MeasureLabelColumn` over
  Hour/Edit/Focus labels), and the 24 hour cells share the remaining width
  (`(width - labelColumn) / 24`). The inline paint hint label is gone; `Schedule.Info` is
  the title tooltip.
- The Focus header holds the measured `Focus` title, the `<` / `HH:00` / `>` arrows spaced
  by `UiSpacing.Pad` and one priority-slots label `{available}/{columns} available slots`
  (`ScheduleFocus.AvailableSlots`, format `{0}/{1} available slots`) in the space the
  removed `InfoShort` description occupied (round 26 removed the separate `used/columns`
  counter); the arrow/hour/counter block is skipped when the header is too narrow
  (`ScheduleTabMetrics.FocusHeaderHeight` 24). Priorities and Remaining rows are numbered
  `1..N` and continuing after N (`FocusRowNumbers.Priority`/`Remaining`).
- The Priorities actions column is 156 px wide and stacks six full-width
  `UiSpacing.ControlHeight` buttons (`Add work` first, then `Clear hour`, `Save preset`,
  `Load preset`, `Clipboard`, `Clear all`), which fit `FocusModuleHeight` 212 through
  `ScheduleTabMetrics.FocusContentHeight(6, 6)`; the Priorities header has no Add button of
  its own and uses the full width for its title/tooltip.
- The Zone module (`e71c2cb` + R46) is pawn-only and split into two `UiFlex.Columns`
  columns (1.15:1 with `UiSpacing.Small` gap): left **Zone** (bold `Zone` title measured
  with `WorkPanel.MeasureBoldWidth`, map selector on the title row, state selector row with
  a 16 px live-color swatch + state label `Principal`/`Own override`/`Inherited`/area or
  `Unrestricted` (click menu assign/Unrestricted/Return to inherit; right-click returns an
  override to inherit), then a `Clipboard` + two-phase `Reset overrides` row and optional
  warning row, stacked with `UiRows`); right **Safe zones** (bold header only, no
  `Open Zone Manager`, then a scope row: full-width `Inherit` or `Own` + `Add (n/5)`, then
  the enable row: read-only `Inherited: On/Off` card or `Safe zones: On/Off` switch, then up
  to 5 rows of 18 px with 1 px gaps; Inherit shows the effective list read-only when
  Inheriting; Own rows are label-only with shared drag reorder and right-click remove
  (double-click no longer removes), `Add (n/5)` opens `Dialog_SafeZoneCandidatePicker`; the
  scope control opens `Dialog_PawnZoneScopePicker` with the per-pawn per-map override toggle
  and two-phase Reset this pawn's overrides on this map; effective list defaults to Home when
  unset and explicit empty stays empty). There is no `Apply to all pawns in map` button, zone
  list, search, delete or `Open Zone Manager` here anymore; the module keeps its
  `ScheduleTabMetrics.ZoneModuleHeight` (`ZoneMinHeight` 160, `ZoneContentHeight` 148).
- Every module title in the Schedule tab and in the Equipment/Apparel tabs uses
  `WorkPanel.DrawBoldRowText` (round 27), matching the Work tab. Round 45 adds the matching
  internal measures `WorkPanel.MeasureBoldWidth(text)` (bold style) and
  `WorkPanel.MeasureRowWidth(text)` (normal style), so measured allocation widths match the
  drawn text. Round 46 applies `MeasureBoldWidth` to the Details Zone header, Focus header,
  Priorities header and Schedule hours title (Zone Manager already measured in Round 45;
  equipment headers are full-width/fixed-ratio and unchanged).
- The current-hour indicator is drawn as vertical edge bars on the current-hour cell
  (timetable row and Focus hour row) using the pure `ScheduleRules.HourColor` gradient; there
  is no translucent overlay and no `?` hint sign.

## Work Panel modules

- The Work Panel has no top title band; its three columns are `UiPanel` modules whose
  padding/background come from `UiPanel.Draw`. Pure math lives in `WorkPanelMetrics`
  (`Source/UI/Layout/WorkPanelLayout.cs`): left column 0.32 clamped 320..420, middle 0.33
  clamped 300..440, metadata min 260 and takes the surplus, stacked heights 392/304/372,
  module header height `UiSpacing.ControlHeight` + `UiSpacing.Pad` gap, skills section 58%
  clamped 160..440, expanded stats 30% clamped 96..180.
- The Cannot (Incapacities) section height is data-driven through
  `WorkPanelMetrics.UnableSectionHeight(count)`: 0 when there are no entries, otherwise the
  title band (`Pad` + `ModuleHeaderHeight` + `Pad`) plus `min(count, MaxUnableVisibleRows 5)`
  rows of `UnableRowHeight` 24 px. The Work types module caps that height to the available
  body height minus the module gap; more than 5 entries scroll inside the shared
  `UiScrollPane` instead of taking a fixed 30% share.
- The Work types module uses a two-row header (`WorkPanelMetrics.WorkTypesHeader`): the
  title row holds the bold title and Load/Save (64 px each), the toolbar row holds
  Recom. / Givers / Add (64 px) and Clipboard (96 px); `WorkTypesHeaderSlots` keeps the
  buttons inside the module content width.
- Work list rows always draw the WorkType-tinted border (`WorkTypeColorRules.CardStyle`) over
  the `CardFill` background; the active WorkType state is the border state layer
  (`UiColors.ActiveState`) and selection raises the thickness from 1 to 2 px while keeping
  that state color (`UiBorderPrecedence` `state+selected`), hover 3 px still winning. The
  former left green strip is gone, and the number/level columns are measured with
  `UiSpacing.FitLabelWidth` so two-digit values are not elided.

## Zone Manager window

- `Dialog_ZoneManager` (`Source/UI/Dialogs/Dialog_ZoneManager.cs`, round 29 `814a511`) draws
  its title with `UiPresetDialog.DrawFrame` so the close X is never covered. `ZoneManagerMetrics`
  (`Source/UI/Layout/WorkPanelLayout.cs`) owns the pure numbers: `DefaultWindowWidth` 560,
  `DefaultWindowHeight` 540, `MinWindowWidth` 460, `MinWindowHeight` 420, `RowHeight` 28,
  `RowGap` 6, `SwatchSize` 18, `InlineButtonWidth` 64, `SafeZoneHeaderHeight` 22 (single
  header/control row; round 42 removed `SafeZoneControlRows`/`SafeZoneControlsHeight` and round 45
  removed the `SafeZoneAddHeight` alias of `SafeZoneHeaderHeight`), `SafeZoneRowHeight` 20,
  `SafeZoneRowGap` 1, `SafeZoneWarningIconSize` 14, `SafeZoneTitleMinWidth` 56,
  `SafeZoneTitlePreferredWidth(measuredTitleWidth)` (measured text + ellipsis slack + padding;
  0 when non-positive) and `SafeZoneScopePreferredWidth(measuredScopeTextWidth)` (measured text +
  ellipsis slack + padding + `UiSpacing.Pad * 2`), round 44 replacing round 43
  `SafeZoneTitleWidth`/`SafeZoneScopeControlWidth`,
  `AllocateSafeZoneHeaderWidths(headerWidth, measuredTitleWidth, measuredScopeTextWidth, addWidth, switchWidth, showWarning)`
  returning `SafeZoneHeaderWidths { TitleWidth, ScopeControlWidth }`: available = header - Add -
  switch - `UiSpacing.Pad * 3` - warning (0,0 when non-positive); when title preferred + scope
  control preferred fit the title keeps full preferred width and the control absorbs extra
  space; when the long control text needs room the title shrinks but stays at or above its
  minimum until the control fits, then recovers to preferred as space grows; when even minimum
  title + control preferred do not fit, the title stays at minimum and the control truncates
  (round 45 feeds `WorkPanel.MeasureBoldWidth` for the bold title and `WorkPanel.MeasureRowWidth`
  for the normal scope control; the allocation rule itself is unchanged),
  `SafeZoneAddMaxRatio` 0.24, `SafeZoneSwitchMaxRatio` 0.36, `MapSelectorMinWidth` 120,
  `MapRowFollowWidth(rowWidth, mapLabelWidth, measuredFollowWidth)`,
  `MapRowMapButtonWidth(rowWidth, mapLabelWidth, followWidth)`,
  `ActionCount` 6,
  `ActionButtonMinWidth` 78,
  `ActionGap` 4, `MinimizedWidth` 440, `MinimizedHeight` 96, plus the helpers
  `ListContentHeight(count)`, `ActionRowCount(contentWidth)`,
  `ActionsHeight(contentWidth)` and `SafeZoneSectionHeightFor(entryCount)` (`Pad * 2 +
  SafeZoneHeaderHeight 22 + rows × (20 + 1)`, capped at 5 rows). Round 43 removes the dead
  `SafeZoneRemoveButtonSize`/`SafeZoneRowRemoveSize`/`SafeZoneRowLabelWidth`/
  `SafeZoneSourcePickerWidth` metrics and `ZoneManagerRects.SafeZoneRowRemoveRect`. `ZoneManagerRects`
  (`WorkPanelLayout.cs`) provides `SafeZoneHeaderSlots` returning `Title`/`ScopeControl`/
  `Warning`/`Add`/`Switch` rects from the allocated `TitleWidth` (the unified scope/source
  control takes the remaining width) and `SafeZoneRowLabelRect` (full padded row width); both
  Zone Manager and Details Own rows use the label rect.
- The window is **resizable and draggable** (`resizeable = true`, `draggable = true`) and
  non-modal: `absorbInputAroundWindow`, `forcePause`, `preventCameraMotion` and
  `focusWhenOpened` are `false`, so game camera and time keys stay active (the same
  `preventCameraMotion`/`focusWhenOpened` false pair is set by `Dialog_EquipmentEditor` and
  `Dialog_WorkControlDetails` so mouse-wheel camera zoom works while they are open). `PreOpen` clears
  `GUI.FocusControl(null)` and assigns the vanilla `Window.resizer.minWindowSize` through
  reflection (with a rect clamp fallback when the private field is missing); Esc is ignored
  while the window is minimized.
- Vertical order: map row (measured `Map` label + map selector + session-only default-OFF
  `Follow map view` switch), search row (search field with a right `New` button measured from
  its label), the six zone actions, the zone list, then the bottom-anchored **Safe zones**
  section. The action block is above the list and wraps: one row of six when the content is at
  least `ActionButtonMinWidth * 6 + ActionGap * 5` (488 px) wide, otherwise two rows of three
  (`Rename`/`Color`/`Delete` above `Expand`/`Reduce`/`Invert`).
- Zone list rows are 28 px with a 6 px gap, an 18 px swatch (clickable to open the color
  picker), ellipsized label and used-by count; the list uses `UiScrollPane` with its own
  owner token. Round 41 S55: clicking the selected row again clears the selection
  (`ZoneListSelection.Toggle`), clicking the empty list area below the rows clears it
  (`ClearZoneSelectionOnEmptyArea`), and Esc clears the selection before it would close the
  window; with no selection the action buttons stay disabled with `SelectZoneTip`.
  The list is built live from the map's Home and player allowed areas
  (`ZonePolicyRules.BuildZoneList`; no global definitions); technical vanilla areas are
  excluded and a row draws a red `UiColors.ConfirmDanger` border only when the area exists
  with zero cells (`ZonePolicyRules.IsZoneEmpty`). Swatches read the live `area.Color`.
  Selected and hovered rows preview their cells on the map through `Area.MarkForDraw`;
  right-click opens the row action `FloatMenu` and double-click toggles safe-zone
  membership. Inline rename replaces the label inside the row with a 24 px field and
  Save/Cancel buttons that reach the row edges; there is no separate name label. Rename,
  color and delete act on the actual area (per-map duplicate label check, `SetAreaColor` from
  the live color); kind permissions (`CanRenameZone`/`CanDeleteZone`/`CanColorZone`/
  `CanUseAreaActions`) gate the action buttons and menu entries.
- The Safe zones section grows with its effective name count (`SafeZoneSectionHeightFor`,
  0..5 rows; `Pad * 2 + SafeZoneHeaderHeight 22 + rows * 21`), has a single 22 px
  header/control row allocated by `ZoneManagerRects.SafeZoneHeaderSlots` (title/scope-control
  widths from `AllocateSafeZoneHeaderWidths`/`SafeZoneHeaderWidths`: title preferred width
  `SafeZoneTitlePreferredWidth` with minimum `SafeZoneTitleMinWidth` 56, measured with the bold
  style (`WorkPanel.MeasureBoldWidth`) since round 45, unified scope/source control preferred
  width `SafeZoneScopePreferredWidth` from the normal style (`WorkPanel.MeasureRowWidth`); title
  shrinks only while the long control text needs room and recovers to preferred when the
  control fits; optional fallback `!` warning only
  while inheriting, `Add (n/5)`, enable switch), then
  hover-only rows of 20 px with 1 px gaps drawn as `UiColors.Card` + a default border when
  the named zone resolves to an area on this map or a red `UiColors.SafeZoneInvalid` border
  when that zone name is missing on this map (`UiColors.SafeZoneOk` blue removed) and a
  single label spanning the full padded row width (`ZoneManagerRects.SafeZoneRowLabelRect`).
  Round 43 removes the hover `×` remove control and its dead metrics/`SafeZoneRemoveTip` for
  both Zone Manager and Details Own rows. The unified scope/source control uses
  `SafeZoneRules.ResolveScopeControlState`/`ScopeControlLabel`: inheriting shows the source
  map name, override shows `Own for this map` without the source name, and no map shows
  `No map`; clicking opens the standard `Dialog_SafeZoneScopePicker` (`ScopePickerTitle`)
  with action buttons for the override toggle (`CanToggleMapOverride`; source map cannot
  enable one), `Reset everything` (`ResetAllOverrides`/`ResetEverything`), `Reset all pawn
  overrides` (`SafeZoneService.ResetAllPawnOverrides`), `Reset pawn overrides on this map`
  (`ResetAllPawnOverridesOnMap`, R46: enabled by `HasPawnOverridesOnMap`, map-scoped) and
  `Reset all map overrides` (`ResetAllMapOverrides`; `ResetCurrentMapOverride` removed)
  plus source-heir map choices only while inheriting (`OrderSourceMapCandidates` with
  home/settlement maps first and the current source marked). Reset actions are two-phase
  within the picker (same option clicked again within 5 s; keys `SafeZonesResetAll*`/
  `SafeZonesResetPawns*`/`SafeZonesResetPawnMap*`/`SafeZonesResetMaps*`/`SafeZonesResetDone`,
  tooltip `ScopePickerResetTip`), each enabled only when its layer has overrides: all = map
  or pawn, pawns = pawn, map pawns = per-pawn map override, maps = map. The 14 px `!` warning (`SafeZoneWarningIconSize`,
  `SourceMapFallbackTip`) appears only while inheriting when the stored source fell back. `Add
  (n/5)` opens the standard `Dialog_SafeZoneCandidatePicker`; the always-interactive switch
  reads `Safe zones: On/Off`. Uniform inheritance (round 42): inheriting/source maps write the
  global default; only an active map override isolates edits (`SafeZoneStore.PrepareMapEdit`
  never auto-creates an override). There is no checkbox and no selected state; rows reorder
  through the shared `UiDragState("safe-zone")`/`UiDragGhost` body-gap ghost with the dragged
  label and tooltip (`UiDragState.DragThreshold`), and remove by right-click only
  (double-click no longer removes), with the list cache refreshed on store-version/map changes.
  Hovering a row previews its area cells on the map; the section sets `blockWindowDrag` while a
  row is hovered or dragged and applies `draggable = !blockWindowDrag` so row drags are not
  captured by the parent window. The layer is the selected map's effective layer from
  `OrderedWorkGameComponent` (global default `safeZoneNames`/`safeZoneDefaultEnabled`,
  `safeZoneSourceMapUniqueId` -1 = automatic with the legacy 0 migration, per-map
  `safeZoneMapOverrides`; unset shows the default Home entry, explicit empty stays empty) and
  technical vanilla areas are never offered; the `Add (n/5)` opens the `Dialog_SafeZoneCandidatePicker`
  (round 41 S52), whose 44 px two-line rows come from `UiPresetDialog.DrawPickerRowTwoLine`
  and list one row per unique zone name aggregated from every loaded map
  (`ZoneAssignmentService.SafeZoneCandidates`, `Name` over the map labels containing it).
- Minimized state: `Expand`/`Reduce` buttons are enabled only when
  `ZoneAssignmentService.CanUseAreaActions(area)` (an allowed or Home area on the current
  map) and activate the matching vanilla designators: allowed areas set the public
  `Designator_AreaAllowed.selectedArea` field and use `Designator_AreaAllowedExpand`/
  `Designator_AreaAllowedClear`, Home clears `selectedArea` and uses
  `Designator_AreaHomeExpand`/`Designator_AreaHomeClear`, with selected-designator
  verification; they keep the window open but shrink it to the 440x96
  bar (`MinimizedWidth`/`MinimizedHeight`) clamped to the screen, drawing the
  `OrderedWork.Zone.Manager.Minimized` status text over `UiColors.PanelBody`; the saved
  `windowRect` returns automatically when the pooled designator is no longer
  `Find.DesignatorManager.SelectedDesignator`.
- `Dialog_ZoneDeleteConfirm` (same file) uses `UiPresetDialog.DrawFrame`/`DrawActionRow` and
  its own `UiScrollPane` owner for the affected-pawn list.

## Work Control zone column

- `WorkControlZoneColumnMetrics` (`Source/UI/Layout/WorkPanelLayout.cs`, round 30 `faa9b88`)
  holds the pure metrics: `ColumnWidth` 128, `CellInset` 2, `CellHeight` 30, `CellPadding` 4,
  `SwatchSize` 16, `SwatchGap` 4, `HeaderInset` 2, `PaintDragThreshold` 4, plus
  `ColumnExtent(visible)` (0 while hidden), `LaneX(leftWidth, visible)`,
  `CellY(rowIndex, scrollY, rowHeight)`, `RowVisible(...)`, `LabelWidth(columnWidth)`,
  `CellAt(...)` (returns -1 in the inset/gap or outside the rows so gap clicks never assign a
  zone), `PaintRowAt(...)` (whole-row bands including gaps for drag painting) and
  `TraversedRows(from, to, count)` (inclusive row span forward/reverse, clamped to existing
  rows).
- The column is on by default (`workControlZoneColumn` true via
  `ZonePolicyRules.DefaultWorkControlZoneColumn`; older configs without
  `workControlZoneColumnVersion` migrate to on through `ResolveWorkControlZoneColumn`, and an
  explicit off survives). When hidden, the lane viewport, the horizontal track and the zone
  column all start at `leftWidth + ColumnExtent(visible)`, so a hidden column leaves every
  metric unchanged. When visible (default), a 104 px top-bar toggle
  (`ZoneColumnToggleWidth`) flips the setting, the column header is an `Apply to all`
  button, and the per-pawn body draws in its own `GUI.BeginGroup` (swatch, ellipsized label,
  hover border, `ZoneCellTip`) so clicks never conflict with row select or card drag; the
  picker lists `Unrestricted` plus only Home and player allowed areas (technical vanilla
  areas excluded). Pressing a cell starts a paint drag past the 4 px
  `PaintDragThreshold`; dragging across rows applies the source zone to every traversed
  row, while a plain click on the start row opens `Dialog_ZonePicker` on release. The
  picker is a draggable, non-resizable (`resizeable = false`, `draggable = true`) window on
  `UiPresetDialog.DrawFrame`, 420 px wide (`PresetDialogMetrics.PickerWindowWidth`) with a
  content-capped height `Max(MinWindowHeight, PresetDialogMetrics.PickerWindowHeight(itemCount,
  true, 0f, StandardMargin))` (title header,
  body padding, search field and up to `MaxVisibleRows` 10 rows; fixed height with a
  scrollbar beyond 10, round 35 S36), a
  `UiSearchField`, `UiScrollPane` list (private owner, `PresetDialogMetrics` row height/gap),
  `UiZebra.Draw` zebra rows, swatch/label/tooltip hover/selected rows with no default
  selection on open or after a search change (`ZonePolicyRules.ZonePickerSelection`), live map
  preview of the hovered/keyboard-selected area (`Area.MarkForDraw`, cleared on close), Up/Down
  and Esc keys and click/double-click/Enter assign; `ZonePolicyRules.ZonePickerMatches`
  filters by trimmed label or key.
- The Work Control tab keeps its title, palette, search row and top-bar actions with zero
  colonists; only the colonist-list viewport shows the empty message (`No free colonists`, or
  `No pawns match` when a filter hides every colonist).

## Preset dialogs

- Every save/load preset dialog and prompt shares `UiPresetDialog`
  (`Source/UI/Layout/UiPresetDialog.cs`) and the pure `PresetDialogMetrics`: compact measured
  window widened ~15% (`f13adff`: `MinWindowWidth` 414, `MaxWindowWidth` 720 capped by the
  screen minus `ScreenMargin` 16 per side, `MinWindowHeight` 150, `WindowMargin` 18), title
  on the plain window background with the gray `UiColors.PanelBody` body starting below
  `HeaderHeight` 28 so the vanilla close X is never covered, `RowHeight` 32 with `RowGap` 4
  (`UiSpacing.Pad`), `BodyPadding` 10 (`UiSpacing.Medium`), up to `MaxVisibleRows` 10 rows
  (`UiSpacing.MaxVisibleRows`) before a scrollbar (`ScrollbarGutter` 20), `LabelColumnWidth`
  96 and `LabelRightPadding` 8: row and prompt width math includes `LabelRightPadding`
  with the ellipsis slack, leaving a right label margin before the ellipsis, and
  `PromptWindowSize` clamps prompts to 600 px by default (capped by the screen width).
- List rows are a `UiCard` label area (hover/selected border, ellipsis + tooltip) plus
  right-aligned compact action buttons (`WideActionWidth` 78 for Load/Overwrite/Assign,
  `CompactActionWidth` 62 for Rename/Delete, gaps 4); single click selects, double-click
  activates, and row buttons win when hit. Action rows and confirm bars are right-aligned
  (`DrawActionRow`, `PrimaryButtonWidth`/`FooterButtonWidth` 92, `ConfirmBarHeight` 60);
  buttons shrink proportionally when the row is too narrow (`FitActionWidths`).
- Picker standard (round 36 S37): every list picker (Work/Focus/Schedule presets, equipment set
  load and set picker, `Dialog_ZonePicker`, `Dialog_SafeZoneCandidatePicker`) is a draggable, non-resizable window sized by
  `PresetDialogMetrics.PickerWindowSize(rowCount, PickerRowWidth(maxLabelWidth, rowActions),
  hasSearch, footerHeight, windowMargin, screenWidth)`: width from the row content plus body
  padding and a `ScrollbarGutter` only above `MaxVisibleRows` 10, clamped between
  `MinWindowWidth` and `MaxWindowWidthForScreen`; height from
  `PickerWindowHeight(itemCount, hasSearch, footerHeight, windowMargin)` (title header, body
  padding, optional search field, optional footer row, outer window margin plus the list capped
  at 10 rows) floored at `MinWindowHeight`, so more than 10 rows scroll inside a fixed height.
  List rows draw through `UiPresetDialog.DrawPickerRow` (zebra background, hover/selected
  border, ellipsized `label · detail`, tooltip, right-aligned actions) and no picker selects a
  row on open (`selectedIndex = -1`): hover, zebra and keyboard Up/Down/Enter only.
- Two-line picker rows (round 41 S52): `UiPresetDialog.DrawPickerRowTwoLine(row, rowIndex,
  label, detail, selected, tooltip, lineHeight = 18f)` draws the shared zebra/hover/selected
  card with a primary label over a secondary detail line and a tooltip on the whole row;
  `Dialog_SafeZoneCandidatePicker` uses it with 44 px rows and a 4 px gap for the safe-zone
  candidate list (wrapped tooltip `SafeZoneRules.CandidateMapsTooltip`, 3 maps per row).
- Picker metrics overloads (round 37 S44): `ListContentHeight(rowCount, rowHeight, rowGap)`,
  `ListBodyHeight(rowCount, maxVisible, rowHeight, rowGap)`,
  `PickerWindowHeight(itemCount, hasSearch, footerHeight, windowMargin, rowHeight, rowGap)`
  and `PickerWindowSize(rowCount, rowWidth, hasSearch, footerHeight, windowMargin,
  screenWidth, rowHeight, rowGap)` let a picker keep custom row metrics through the same
  content-capped/capped-at-10-rows math; `UiPresetDialog.DrawPickerRow` adds an icon overload
  (`Texture2D? icon` drawn at up to 24 px left of the label and shifting the text rect, used by
  `Dialog_EquipmentInventoryPicker`). Migrated pickers: `WorkTypeComboWindow` (Work Control Work
  filter, search by name or giver, `Any` row with `OrderedWork.WorkControl.AnyTip`),
  `Dialog_SkillFilter` (searchless toggle picker on default rows), `Dialog_PawnPicker` (search),
  `Dialog_AnchorSearch` (search, 44 px rows with 4 px gap, two-line rows) and
  `Dialog_EquipmentInventoryPicker` (search, definition icon); all draggable, non-resizable,
  content-capped at 10 rows with scroll beyond, no default selection and zebra/hover rows.
- Inline rename keys (round 36 S38): `UiPresetDialog.InlineEditKey(keyDown, focused, acceptKey,
  cancelKey)` returns `PresetInlineEditKey` `None`/`Accept`/`Cancel` (accept wins over
  cancel, nothing happens while unfocused or without a key) and
  `CancelKeyCancelsInlineEdit(editing, focused)` lets Esc cancel only a focused rename;
  `UiSearchField.ShouldHandleCancel(cancelKeyDown, focusedControlName)` makes the search field
  yield Esc while another named control owns focus.
- `DrawFrame` is title-safe, `DrawSaveRow`/`DrawNameField` render the name field plus primary
  action, `DrawEmptyState`/`DrawMessage` render shared empty/message text,
  `TryConsumeConfirm` consumes Enter/KeypadEnter, `HandleListKeys` moves selection with
  Up/Down (clamped through `PresetDialogSelection`), and Esc closes via the window's
  `closeOnCancel`. Migrated: `Dialog_WorkPreset`, `Dialog_FocusPreset`,
  `Dialog_SchedulePreset`, `Dialog_EquipmentSetLoad`, `Dialog_EquipmentSetName`,
  `Dialog_EquipmentSetPicker`, `Dialog_EquipmentUnsaved`, `ProfilesPanel`, and the
  `WorkOrderRulesPanel`/`OrderEditorPanel` action rows. All of these windows are draggable
  (round 35 S36 added `draggable = true` to `Dialog_EquipmentUnsaved`; the others already
  were), and `PresetDialogMetrics` gained `PickerWindowWidth` 420 and
  `PickerWindowHeight(itemCount, hasSearch, footerHeight, windowMargin)` plus
  `PickerRowWidth`/`PickerWindowSize` for the shared picker height and width (round 35 S36,
  extended in round 36 S37); `Dialog_EquipmentSetLoad` Enter loads the selected set or opens
  the `New` name prompt when nothing is selected.

## Window edges

- The resizer occupies the bottom edge.
- Background symmetry requires reserving resizer height.
- Verify at 1.0× and 2.0× UI scale.

## Related documents

- `docs/explanation/schedule-focus.md` — why the focus overlay works the way it does.
- `docs/how-to/schedule-focus.md` — user workflow.
- `docs/reference/schedule-focus.md` — fields, files and storage.

## Migration status

Migrated to `UiScrollPane`: local preset dialogs, pawn picker, WorkType dropdown, the Work Panel add-worktype dropdown (`WorkPanelAddTypeWindow`) and WorkPanel Skills/Stats/Unable. The Schedule tab root uses external vertical and horizontal tracks when its content is compressed; the Focus remaining list and the Zone Manager zone list (plus the safe-delete affected-pawn list) use `UiScrollPane` with their own owners.

Deliberately native/custom: the settings global scroll, SplitMerge column bars, Details Equipment, the Focus hour strip/priority drag list and the WorkType combo's thin bar. These either own a different input model or never nest inside another local scroll.
## Mandatory layout rule

Use the shared layout helpers before writing raw rectangles:

- `UiRows` — vertical sequence;
- `UiFlex` — weighted columns;
- `UiInset` — margins/padding;
- `UiScrollPane` — scrollable content;
- `UiTable` — fixed columns;
- `UiButtonBar` / `UiFieldRow` / `UiTabBar` — controls;
- `UiZebra` / `UiColors` — rows and visual state.

Raw `Rect` coordinates are reserved for the window root, fixed anchors, and components that genuinely own a custom input model. Do not hardcode a Y coordinate for a section that follows variable-height content.

## Relative-position vocabulary

Describe layouts by relationships, not pixels.

Use:

- **Screen / panel**
- **Top bar, left pane, center pane, right pane, footer**
- **Above / below / left of / right of**
- **Same row as**
- **Before / after**
- **Aligned to the left / right edge**
- **Full width**
- **Takes the remaining space**
- **Fixed width / flexible width**
- **Gap**
- **Scrolls with the page / has its own scroll**
- **Default / hover / selected / disabled / confirming**

### Template to dictate a layout

```text
Screen:
Panel:
Vertical order:
  1. ...
  2. ...
  3. ...
Rows:
  - row: [left] + [center] + [right]
  - widths: [fixed 80] + [flex 1] + [flex 2]
Anchors:
  - ...
Scrolling:
  - ...
States:
  - ...
```

### Example

```text
Screen: Equipment editor
Vertical order:
  1. header and tabs
  2. added/available apparel lists
  3. General/Cell inspector
  4. metadata panel
Rows:
  - header: flex 1 + fixed 220
  - body: flex 2 + flex 1
Scrolling: the available list has its own vertical pane.
```

### Screenshot instructions

If you send a screenshot, use letters/numbers:

```text
A = top bar
B = left grid
C = right rule list
D = footer
```

Then say:

```text
Mové B debajo de A.
C a la derecha de B, 1:1.
D abajo de todo, ancho completo.
```

That is enough to reconstruct the layout without pixel coordinates.
## Gadgets

Reusable card, grid and search gadgets live in `ui-gadgets.md`. Add new repeated visual behavior there before copying it into another screen.

> Migrated content: see the corresponding feature/operations doc; this reference is retained for lookup.
## UiSpacing standard

All UI spacing and sizing should use `OrderedWork.UI.Layout.UiSpacing` instead of hardcoded literals. Constants: Pad (4), PanelPadding (6), RowPadding (6), RowHeight (28), RowGap (4), Gap (4), Micro (2), Large (16), LeftColumnRatio (0.22), LeftColumnMin/Max (120/260), MinBodyHeight (40), Min/MaxPanelWidth (400/900), ResizeGripWidth/Height (160/12), CloseButtonSize (18), IconSmall/Medium/Large (16/20/24), DropdownMin/MaxWidth (200/260), MaxVisibleRows (10).
