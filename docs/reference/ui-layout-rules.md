---
title: ui-layout-rules
owner: TBD
sources:
  - docs/reference/ui-layout-rules.md
verified: 9ba4402
status: stale
---

# UI layout constraints

Last reviewed: **2026-12-24** (UI spacing standardization T2–T6 complete: audit classified true spacing vs component-specific dimensions, migrated spacing literals to existing `UiSpacing` constants and shared helper defaults with pixel-identical values, added `TestUiSpacingContractGuard`; suite 371; scroll unification T2/T3 part B + measures-aesthetics T1: every remaining surface on `UiScrollPane` with shared tracks, overflow-only gutters, row snap, explicit grid tracks and always-drawn overflow tracks (auto-hide option removed); suite 352; frame optimization pass: General → Work Control refresh slider; rounds 22-45: zones/safe zones, pickers, threat gating, calm/draft restore, shared default and per-pawn overrides, scope picker/resets, dynamic header widths and bold title measurement, dead-helper cleanup; Round 46: per-pawn per-map override blocks with `enabledOverride`, normal-zone principal inheritance; Round 47: linked maps model replaces source-map inheritance — shared per-save safe config independent of any map, per-map link override, `Shared`/`Unique for this map` scope labels, scope picker without source heirs and disabled resets, pawn shared normal-zone assignment with per-map overrides; Round 48: zones/safe-zone module legacy removal (no legacy saves accepted, schema 9), removed map-selector link `UiMiniCheck`/metrics, Details switch rows with whole-pawn `Reset overrides`/`Clipboard`, global apply-all normal zone modal; Round 49: apply-all dialog renamed **Assign Area to All Colonists** (no Cancel — X/Esc; side-by-side equal-width **Assign all**/**Unlink & assign all** via `PresetDialogMetrics.SideBySideWidths`, explicit scope tooltips) and localized vanilla area default names (`AreaDefaultLabel` base via `ZoneAssignmentService.DefaultAreaName`/`ZonePolicyRules.NextDefaultAreaName`/`FormatDefaultAreaName`/`NormalizeAreaLabelFormat`, vanilla `AreaManager.TryMakeNewAllowed`); suite 288; Round 50: zones/safe-zone module refactored into partial files (`SafeZoneRules` `.Effective`/`.Scope`/`.Zones`, `SafeZoneService` `.Resolution`/`.Lifecycle`, `ZoneAssignmentService` `.Assign`/`.Resolve`, `Dialog_ZoneManager` `.List`/`.SafeZones`/`.MapActions`, `Dialog_WorkControlDetails.Zone` `.Normal`/`.Safe`/`.Clipboard`) with shared helpers (`SafeZoneStore` lookups/effective helpers, `ZoneAssignmentService.IsUsablePawn`/`MatchesAreaIdentity`, `ZoneUiText`, `ZoneColorUi.UnrestrictedSwatch`, `ZoneManagerRects.RowSwatchRect`, `UiPresetDialog.DrawMessage`, scope-picker `TwoPhaseLabel`/`ResetTooltip`) and dead code removed (`ZoneDefinitionStore.cs` deleted, `ZoneDefinition`/`FindDefinition`/`ResolveBindingZoneLabel`/label-only fallback/definitions plumbing removed from `ZonePolicyRules`, legacy `ResolveArea` overload, `SafeZoneStore`/`ZoneAssignmentService`/`UiSpacing`/`WorkPanel` dead members, dead key `AbysmalOrderedWork.Zone.Manager.SafeZoneDragTip`); behavior unchanged; suite 288; B1/B2 labels/tooltips and layout unchanged; B3 Zones button relocation: Equipment-action Zones button removed, horizontal Zones button next to the normal-zone override switch in Details Schedule Zone module via `ZoneManagerMetrics.DetailsZoneRowWidths`/`DetailsZoneActionButtonWidth`/`DetailsZoneActionGap`, `UiFlex.Columns`, `UiButtonBar.ButtonEllipsis`; B3 follow-up restored the direct Work Control top-bar Zones button next to Equipment (zone-column toggle positioned by `WorkControlZoneColumnMetrics.TopBarZoneControlsLayout` left of Zones or in the Equipment slot when equipment is hidden) while keeping the Schedule Zone module button; B4 adds no layout change (anchors success refinements are search/comparison/release behavior); suite 327; module master switches T1 adds focus-off Schedule layout metrics that keep focus-on layout unchanged while hiding the Focus hour row/modules and giving the freed height to Zone; module master switches T2 adds zones-off Schedule layout (`MinContentHeightFor(focusVisible, zonesVisible)`/`ZoneModuleHeight(..., zonesVisible)` reserve no Zone gap/height), safe-hidden Zone Manager compact layout (`SafeZoneSectionHeightFor(..., false)` 0 and `ZoneListBottom` full bottom with no gap), safe-hidden Details normal Zone column full width, and gated Work Control top-bar/zone-column layout (`TopBarZoneControlsLayout(..., zonesVisible:false)` returns zero slots); suite 336; measures-aesthetics T2/T3 standardize workspace windows through UiWindowPolicy (non-blocking flags + text focus guard through vanilla CommonSearchWidget), remove manual camera/time handlers, fix Details Find/step navigation font and add PawnPicker portraits with icon row reserve; suite 356; measures-aesthetics T5 adds `QualityUi`/`QualityColorRegistry` quality label and dot badge rules; measures-aesthetics T6 slice 1 adds the shared `Dialog_ColorWheelPicker`, WorkType row swatch layout, skill capacity color rows and compact reset buttons; measures-aesthetics T6 slice 2 adds Equipment tab quality color rows with dynamic merged slots and quality card/cell background fills replacing dots; suite 363; measures-aesthetics T4 adds pure `PanelSizeRules` 10-row large / 5-row compact rule and screen clamps across pickers and dialogs; suite 370).


Facts and invariants for Abysmal Ordered Work IMGUI layout.

## Rect semantics

- `Rect.ContractedBy(n)` returns a smaller rectangle; it does not move drawing.
- Drawing inside a contracted rectangle requires `GUI.BeginGroup(inner)` or explicit `inner.x`/`inner.y` offsets.
- Backgrounds use the outer rectangle. Content uses the inner rectangle.

## Metrics

| Token | Value |
|---|---:|
| Pad / Gap | 4 |
| Padding (PanelPadding / RowPadding) | 6 |
| Margin (UiSpacing.Small) | 8 |
| Scrollbar (WorkGridScrollView.Thickness) | 12 |
| Resizer (window edge reserve) | 16 |

`UiSpacing.Pad`, `UiSpacing.Gap` and `UiSpacing.RowGap` are the 4 px internal gap/padding token; `UiSpacing.PanelPadding` and `UiSpacing.RowPadding` are the 6 px module/card padding (matching `UiPanel.Padding` and `UiCard` inset); `UiSpacing.Small` is the 8 px outer/column margin token. There is no separate `Margin` constant in `UiSpacing`; `Scrollbar` 12 comes from `WorkGridScrollView.Thickness` and the 16 px resizer/window-edge reserve is a window-chrome dimension, so neither lives in `UiSpacing`. Margin is outside the background. Padding is inside it.

## Panel and picker sizing (measures-aesthetics T4)

- Shared pure rule `Source/AbysmalOrderedWork.Core/PanelSizeRules.cs` (no Unity/RimWorld types): `LargeRows = 10`, `CompactRows = 5`, `ResolveRowCap(availableHeight, rowHeight, rowGap, chromeHeight)` returns 10 when ten rows + gaps + chrome fit the available height and otherwise 5 (stays 5 even when even five do not fit; scrolling handles overflow), plus `IsCompact`, `ResolveVisibleRows(count, ...)`, `UsableExtent(screenExtent, margin)`, `ClampWindowWidth`/`ClampWindowHeight`/`ClampWindowSize` (clamp to the usable screen = screen minus margin per side; requested minimums are kept when the screen allows and bounded to the usable screen otherwise).
- `PresetDialogMetrics` keeps the source-compatible no-screen 10-row behavior (`MaxVisibleRows` 10) and adds `LargeVisibleRows`/`CompactVisibleRows`, `PickerRowCap(screenHeight, hasSearch, footerHeight, windowMargin, rowHeight, rowGap)`, screen-height-aware `PickerWindowHeight`/`PickerWindowSize` overloads (10 large / 5 compact rows based on `UsableExtent(screenHeight, ScreenMargin)`, scrollbar gutter only above the resolved cap, width and height clamped to screen with minimums bounded to the screen) and `PromptWindowSize(..., screenHeight)`.
- Every actual picker/prompt passes `Verse.UI.screenHeight`: Work/Focus/Schedule presets, EquipmentSetLoad/Picker/Name/Unsaved, PawnPicker, SafeZoneCandidatePicker, SafeZoneScopePicker, EquipmentInventoryPicker, SkillFilter, ZonePicker, AnchorSearch, `WorkTypeComboWindow`, `Dialog_ZoneManagerApplyAllNormalZone` and `Dialog_ZoneDeleteConfirm`. Fixed-dimension panels were migrated: `WorkPanelAddTypeWindow` (private 12-row cap removed; shared 10/5 and screen clamp preserving measured width/search/scrollbar), `WorkTypeDropdownWindow` (fixed 340x300/10 rows removed; shared cap and clamped width/height), `Dialog_SearchableStuff` (fixed 380x520 removed; shared row cap, `ListContentHeight` and screen clamp), `Dialog_AnchorConfig` (520x640 clamped to screen with minimum bounded), `Dialog_EquipmentEditor`, `Dialog_WorkControlDetails` and `Dialog_ZoneManager` (`InitialSize`, effective minimum/resizer sizes and Zone Manager's minimized bar clamped to current screen bounds), `Dialog_ZonePicker` and `Dialog_SafeZoneScopePicker` (width/height clamped). At 1080p/720p/2x-like screen heights pickers show 10 rows when they fit, 5 when compact, then clamp window height to the usable screen and scroll inside.
- Tests: `TestPanelSizeRules`, `TestPickerWindowScreenHeightMetrics` and `TestPanelSizeMigrationGuards` (large/small thresholds, count clamping, 1080p/720p/2x-like screen clamps, bounded minimums, screen-height pass-through and removed private/fixed caps); runtime 1x/2x in-game check remains in measures-aesthetics T7.

## Scroll views

- `Widgets.BeginScrollView` paints its scrollbar inside the viewport.
- Reserving width in `viewRect` alone does not reserve space for that bar.
- `Widgets.BeginScrollView` is wrapped by the shared `UiScrollPane` core; no surface calls it
  directly. External tracks come from `WorkGridScrollView`.
- The track is reserved before the content viewport is computed, only on actual overflow
  (`UiScrollRules.ResolveViewport`): horizontal overflow is compared against the full outer
  width, so the vertical gutter never invents a phantom horizontal bar. The horizontal track
  may still expose vertical overflow after reducing the height, and surfaces can disable an
  axis explicitly when they own a custom strip.
- Track input is handled before content drawing; the track is drawn after content so it
  stays clickable and never sits under the content. External tracks are always drawn on
  real overflow like every other panel (no auto-hide option or reveal state; the obsolete
  `autoHideScrollbars` config key is ignored on old saves).
- Shared scroll core (`UiScrollPane`):
  - `Draw(outer, ref scroll, contentHeight, owner, draw, handleWheel, contentWidth, blockDrag)`
    wraps the shared core for list surfaces: optional `handleWheel` (default true),
    `contentWidth` (0 uses the viewport width) and `blockDrag` (consumes `MouseDrag` while
    a module drag owns the pointer).
  - `Layout(outer, contentHeight, contentWidth, allowVertical, allowHorizontal)`
    returns viewport/content/external-track rects and overflow flags for custom surfaces.
  - `DrawCustom(outer, ref scroll, contentHeight, contentWidth, owner, draw, handleWheel,
    blockDrag, allowVertical, allowHorizontal, snapStep, viewportOverride,
    verticalTrackOverride, horizontalTrackOverride, wheelAreaOverride, verticalTooltip,
    horizontalTooltip)` shares wheel, track input and track drawing for clipped
    or manual surfaces. Optional `snapStep` snaps row lists to whole rows
    (`UiScrollRules.SnapScroll`), and the viewport/track/wheel-area overrides use
    per-axis overflow (`UiScrollRules.ResolveOverflow`) to keep explicit layouts such as
    the Work Control horizontal bar above the matrix; optional track tooltips label the
    tracks. `BeginContentGroup`/`EndContentGroup` provide the clip plus content-local
    coordinates for manual drawers, and `ContentToScreen` maps pointer coordinates back.
  - `WorkGridScrollView` owns the single track/thumb visual path: `Thickness` 12,
    `TrackGap` 4, `TrackColor`, `ThumbColor`, `ThumbHoverColor`, `MinThumb` 24; vertical and
    horizontal draw helpers accept an optional tooltip. Every surface uses identical thin
    external tracks (S2).
- Wheel contract (S3):
  - Plain wheel scrolls vertically when the region has vertical overflow; it falls back to
    horizontal only when vertical cannot scroll.
  - Shift+wheel scrolls horizontally when the region has horizontal overflow; it falls back
    to vertical only when horizontal cannot scroll.
  - Axis choice uses real Shift (`Event.current.shift` / `UiKeyBindings.HorizontalScroll`).
    It never reads the increment keybindings (`ModifierIncrement_10x`/`100x`), because user
    keybinds can bind 10x=Ctrl and 100x=Shift and invert the expected axes.
  - Wheel steps are 20 px per delta vertically and 40 px horizontally, clamped to the
    overflow range (`UiScrollRules`); scrolling stays Ctrl-free.

## Nested scrolling

- The outer scrollbar is external.
- `UiDragList` uses the shared external `WorkGridScrollView` track, with one owner per list.
- Inner lists reserve their own scrollbar before drawing rows.
- When an outer bar appears, content width shrinks before inner lists are laid out.
- Two scrollbars must not share the same right edge.
- Nested wheel priority (S4): the innermost scrollable region under the pointer handles the
  wheel first; the outer page handles the wheel outside the inner region or when the inner
  region cannot scroll the **requested** axis (for example the Settings page outside a
  Profiles/SplitMerge list, Details/Equipment outside an inner list, WorkPanel outside an
  inner list). A plain wheel over a migrated nested list scrolls that list; Shift+wheel
  requests horizontal with vertical fallback. If no containing region can scroll the
  requested axis, the innermost region that can scroll the fallback axis handles it.
  `UiScrollRules` exposes the pure nested-owner selection (`ScrollRegion`/`ScrollWheelTarget`/
  `ResolveWheelOwner`) for tests and future surfaces.
- Every surface is migrated onto the shared core with overflow-only external tracks and no
  Ctrl+wheel or native-scroll exceptions: Settings outer scroll (`AbysmalOrderedWorkMod`),
  Split/Merge candidate lists (`SplitMergePanel.Lists.cs`), Split/Merge giver and merge
  destination columns (`SplitMergePanel.Columns.cs`, row-height snap and overflow-only
  gutters), OrderEditor (`OrderEditorPanel.cs`, local columns/rows with reorder drag),
  Details outer scroll (`Dialog_WorkControlDetails.DrawScrollableTab`), WorkPanel stacked
  outer scroll (`WorkPanel.DrawStacked`), `UiDragList` (vertical shared track and owner),
  WorkControlGrid (explicit right gutter + horizontal bar above the matrix) and
  the horizontal-only WorkType palette (`WorkTypePaletteView`, plain wheel
  horizontal fallback and Shift horizontal). `UiScrollPane.ResetScrollState()` is called from
  `AbysmalOrderedWorkGameComponent` construction, `LoadedGame` and `StartedNewGame`; no raw
  `Widgets.BeginScrollView` or custom scrollbar drawing remains outside the shared core.
- `UiScrollPane` implements the priority without a cross-frame geometry cache or per-frame
  allocation: track input runs before content, wheel handling is deferred until after the
  content draws (so nested panes finish first), and a balanced ancestor counter lets an
  inner fallback yield when an outer pane can handle the requested axis. No geometry is
  retained between frames, new geometry works on the next event, and
  `UiScrollPane.ResetScrollState()` clears the nested counter and track drag capture on
  game load/start/reset hooks.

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
- Small popups that open over a panel (the Work Panel add-worktype popup, `WorkPanelAddTypeWindow` in `Source/UI/WorkPanel/WorkPanel.WorkTypes.Picker.cs`, also used as the Focus priority picker) keep the title bar on the normal window background and start the gray `UiColors.PanelBody` fill below it, so the vanilla close X is never covered. Round 24 measures the real content row in the small font (`AddTypeRowLayout.ContentWidth`: widest label + ellipsis slack + padding + passion icon + gap) and clamps the width through `AddTypeRowLayout.WindowWidth(rowWidth, chrome, min, max)`; round 25 narrows the shared picker to min 340 / max 630 (`AddTypeRowLayout.MinWindowWidth`/`MaxWindowWidth` in `Source/UI/WorkPanel/WorkPanel.WorkTypes.Layout.cs`, ~30% narrower), with the max from `AddTypeRowLayout.MaxWindowWidthForScreen(screenWidth)` (630, or the screen minus `ScreenMargin` 16 px on each side; a non-positive screen width falls back to 630). It uses 28 px (`UiSpacing.RowHeight`) rows with the shared `PanelSizeRules` 10-row large / 5-row compact cap resolved from usable screen height; the height fits only the visible rows (clamped to the screen) so a short list has no forced vertical scrollbar, and the chrome reserves the scrollbar gutter (`WorkGridScrollView.Thickness`) only when the list overflows the resolved cap. Width is also clamped to the screen. Rows draw zebra over that panel background plus a hover border only (no extra row fill); `AddTypeRowLayout.TextWidth` gives the label the whole text area left of the icon and `IconX` puts the icon after the measured text clamped to the row edge, so labels elide only when they truly run out of space (at the width cap); round 21 added the search field and `No matches` state.

## Details Schedule mosaic

- The Schedule tab (tabs: Work / Schedule / Equipment when enabled; no Zone tab) stacks
  `UiPanel` modules with `UiSpacing.Small` gaps: Schedule hours on top, then Priorities and
  Remaining as two separate bottom panels (`UiFlex.Columns` 1.35:1, each with its own
  background), then Zone. Prioritized and remaining content never share one wrapping
  background. When the Focus planning master switch is off, `ScheduleEditorView` receives
  no Focus row delegate, skips the Focus separator/row, and the tab hides Priorities and
  Remaining so Schedule hours (shrunk by the Focus row/separator to
  `HoursModuleHeightNoFocus` 104) and Zone fill the tab; focus-on layout is unchanged. When
  the zones system master switch is off, the Schedule Zone module is hidden entirely and
  reserves no gap or minimum height (`MinContentHeightFor(focusVisible, zonesVisible)` with
  `zonesVisible=false` drops the Zone module and the gap before it; `ZoneModuleHeight`
  returns 0), so Schedule hours (and Focus when on) fill the tab. When the safe-zone root
  is off (zones on), the Details Zone module hides its right Safe zones column and draws
  the normal Zone column full width (`DrawZoneModuleBody`).
- Each module owns its padding/background; the Remaining list uses `UiScrollPane` with its
  own scroll owner, and the Priorities panel uses `UiTable` (priority rows | actions). The
  Zone module has no scroll list (its two columns are fixed rows).
- Panel sizes are pixel constants in `ScheduleTabMetrics` (`Source/UI/Layout/WorkPanelLayout.cs`):
  hours 136, Focus 212, Zone minimum 160 with 148 content, module gap 8
  (`UiSpacing.Small`), focus-on minimum content 860x524 (`MinContentHeightFor(true)`).
  Focus off uses `HoursModuleHeightFor(false)` 104, `FocusModuleHeightFor(false)` 0 and
  `MinContentHeightFor(false)` 272; `MinContentHeight` follows runtime
  `ScheduleTabMetrics.FocusPlanningVisible` (set by the settings checkbox and Schedule tab),
  and `ZoneModuleHeight(contentHeight, focusVisible)` gives Zone the freed height. With
  zones off `MinContentHeightFor(focusVisible, false)` leaves hours (+ Focus when on) with
  only the gaps that remain, and `ZoneModuleHeight(contentHeight, focusVisible, false)` is
  0; `MinContentHeight` follows `ScheduleTabMetrics.ZoneSystemVisible` too. The default window is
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
- The Zone module (`e71c2cb` + R48 + B3) is pawn-only (hidden entirely while the zones system switch is off) and split into two `UiFlex.Columns`
  columns (1.15:1 with `UiSpacing.Small` gap); when the safe-zone root switch is off (zones
  on) only the left normal Zone column renders full width. Left **Zone** (bold `Zone` title measured
  with `WorkPanel.MeasureBoldWidth`, map selector on the title row with no link check since
  R48, width from `ZoneManagerMetrics.DetailsMapButtonWidth`), normal-zone per-map override
  switch row `Unique for this map: On/Off` (`SafeZoneRules.ResolveNormalZoneOverrideSwitch`/
  `FormatSwitchLabel`, `ZoneAssignmentService.ToggleNormalZoneLink`) laid out horizontally
  beside the **Zones** button (`AbysmalOrderedWork.Zone.Open`/`OpenTip`; B3 removed the Equipment-action Zones button and B3 follow-up restored the direct Work Control top-bar Zones button next to Equipment while keeping this Schedule Zone module button) via
  `ZoneManagerMetrics.DetailsZoneRowWidths`/`DetailsZoneActionButtonWidth`/`DetailsZoneActionGap`,
  `UiFlex.Columns` and `UiButtonBar.ButtonEllipsis`; it opens `Dialog_ZoneManager(detailZoneMap)`
  and shares the switch's `detailZoneMap != null && pawn != null` gate. Then state selector row
  with a 16 px live-color swatch + state label `Linked: {0}` / `Unique for this map: {0}` /
  live label or `Unrestricted` (click menu `Link to shared zone` when overridden,
  `Unrestricted`, Home/player allowed areas; right-click relinks an override), then a
  directly visible `Clipboard` + whole-pawn two-phase `Reset overrides` row (disabled when
  `PawnHasOverrides` is false) and optional warning row, stacked with `UiRows`); right
  **Safe zones** (bold header only, no `Open Zone Manager` button, then the per-map own override
  switch row `Own override: On/Off` via `SafeZoneStore.SetPawnMapMode` — `ResolvePawnSafeZoneOwnSwitch`/
  `TogglePawnSafeZoneMode`/`FormatSwitchLabel`; when Own, the `Safe zones: On/Off` enable
  switch and editable own rows share the layout; Inherit shows the effective list read-only,
  with no `Inherited: On/Off` card; Own shows editable own rows up to 5 with `Add (n/5)` /
  `Dialog_SafeZoneCandidatePicker`; rows are label-only with shared drag ghost reorder and
  right-click remove; the per-map reset button and `Dialog_PawnZoneScopePicker` were
  removed in R48; effective list defaults to Home when unset and explicit empty stays
  empty). There is no `Apply to all pawns in map` button, zone list, search, delete or
  `Open Zone Manager` here anymore; the Zones button beside the override switch opens the
  Zone Manager instead, and the module keeps its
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

## Window input policy

- Workspace panels (`Dialog_WorkControlDetails`, `Dialog_EquipmentEditor`,
  `Dialog_ZoneManager`, `Dialog_AnchorConfig`) call `UiWindowPolicy.ApplyWorkspace(this)` in
  their constructors, which sets `absorbInputAroundWindow`, `closeOnClickedOutside`,
  `forcePause`, `preventCameraMotion` and `focusWhenOpened` false while preserving per-window
  resizeable/draggable/close flags. Vanilla camera pan/zoom, time speed/pause and movement keys
  therefore behave exactly as with no panel open; no manual camera/time handler remains
  (`UiCameraControls` is removed) and no Harmony patch is added.
- Text fields in workspace panels use `UiWindowPolicy.FocusGuard` through the vanilla
  `Window.CommonSearchWidget` hook (and `UiWindowPolicy.FocusGuardRect` off-screen): while a
  text field owns keyboard focus, vanilla key bindings skip movement/time keys so typing never
  drives the map or clock; Escape still reaches the window/inline-rename cancel handler, with no
  polling loop or per-frame update work.
- Modal chooser/preset/confirm pickers stay modal (`absorbInputAroundWindow = true`, default
  `preventCameraMotion = true`): `Dialog_AnchorSearch`, `Dialog_EquipmentInventoryPicker`,
  `Dialog_EquipmentSetLoad`, `Dialog_EquipmentSetName`, `Dialog_EquipmentSetPicker`,
  `Dialog_EquipmentUnsaved`, `Dialog_FocusPreset`, `Dialog_PawnPicker`,
  `Dialog_SafeZoneCandidatePicker`, `Dialog_SafeZoneScopePicker`, `Dialog_SchedulePreset`,
  `Dialog_SkillFilter`, `Dialog_WorkPreset`, `Dialog_ZonePicker`,
  `Dialog_ZoneManagerApplyAllNormalZone`, `Dialog_ZoneDeleteConfirm`,
  `Dialog_ZoneColorPicker`/`Dialog_ColorPickerBase`, `WorkTypeComboWindow`,
  `WorkPanelAddTypeWindow`, `Dialog_SearchableStuff` and `Dialog_VseExpertise`. Modal windows
  intentionally block game input/camera while open. `MainTabWindow_WorkControl` is a vanilla
  main tab, not a workspace dialog, and is unchanged.

## Zone Manager window

- `Dialog_ZoneManager` (`Source/UI/Dialogs/Dialog_ZoneManager.cs`) draws its title with
  `UiPresetDialog.DrawFrame`, is resizable and draggable, applies
  `UiWindowPolicy.ApplyWorkspace(this)` (non-blocking workspace flags and text focus guard, no
  manual camera/time handler); `PreOpen` clears focus and sets the vanilla resizer minimum;
  vanilla camera/time keys stay active and match no-panel exactly.
- `ZoneManagerMetrics` (`Source/UI/Layout/WorkPanelLayout.cs`) owns the pure numbers:
  `DefaultWindowWidth` 560, `DefaultWindowHeight` 540, `MinWindowWidth` 460,
  `MinWindowHeight` 420, `RowHeight` 28, `RowGap` 6, `SwatchSize` 18, `InlineButtonWidth` 64,
  `SafeZoneHeaderHeight` 22, `SafeZoneRowHeight` 20, `SafeZoneRowGap` 1,
  `SafeZoneTitleMinWidth` 56, `SafeZoneAddMaxRatio` 0.24, `SafeZoneSwitchMaxRatio` 0.36,
  `MapSelectorMinWidth` 120, `ActionCount` 6, `ActionButtonMinWidth` 78, `ActionGap` 4,
  `MinimizedWidth` 440, `MinimizedHeight` 96, plus `ListContentHeight`,
  `ActionRowCount`, `ActionsHeight` and `SafeZoneSectionHeightFor(entryCount)`
  (`Pad * 2 + SafeZoneHeaderHeight 22 + rows * 21`, capped at 5 rows).
- Safe zones header: `SafeZoneTitlePreferredWidth(measuredTitleWidth)` (measured text +
  ellipsis slack, 0 when non-positive), `SafeZoneScopePreferredWidth(measuredScopeTextWidth)`
  (measured text + slack + horizontal inset) and `AllocateSafeZoneHeaderWidths(headerWidth,
  measuredTitleWidth, measuredScopeTextWidth, addWidth, switchWidth)` returning
  `SafeZoneHeaderWidths { TitleWidth, ScopeControlWidth }`: available = header - Add - switch -
  `UiSpacing.Pad * 3`; when title preferred + control preferred fit the title keeps full
  preferred width and the control absorbs extra space; when the long control text needs room
  the title shrinks but stays at or above its minimum until the control fits, then recovers to
  preferred as space grows; when even minimum title + control preferred do not fit, the title
  stays at minimum and the control truncates. Round 45 feeds `WorkPanel.MeasureBoldWidth` for
  the bold title and `WorkPanel.MeasureRowWidth` for the normal control; the allocation rule
  is unchanged. Round 47 removed the optional fallback warning from the allocation/slots.
- Map row geometry: `MapRowFollowWidth(rowWidth, mapLabelWidth, measuredFollowWidth)` and
  `MapRowMapButtonWidth(rowWidth, mapLabelWidth, followWidth)` reserve `UiSpacing.Pad * 3`
  (R48 removed `MapRowCheckSize` 16 and the link check reserve); `MapRowCheckX` and
  `ZoneManagerRects.MapRowCheckRect` were removed. `DetailsMapButtonWidth(rowWidth,
  titleWidth)` no longer reserves a check. Round 48 also removed `UiMiniCheck`; map safe-zone
  configuration lives only behind the scope control/`Dialog_SafeZoneScopePicker`. The follow
  switch uses `CameraJumper.TryJump(map.Center, map)` via `SafeZoneRules.ShouldFollowMapView`
  (session-only default OFF; ON jumps on panel selection or when toggled ON while the
  selected map is not current; OFF leaves the camera untouched).
- Vertical order: map row (measured `Map` label + map selector + session-only default-OFF
  `Follow map view` switch), search row (search field with right `New` button), six zone
  actions, the global **Assign Area to All Colonists** action row (opens modal
  `Dialog_ZoneManagerApplyAllNormalZone`; no Cancel — X/Esc; side-by-side equal-width
  **Assign all** / **Unlink & assign all** via `PresetDialogMetrics.SideBySideWidths`,
  explicit scope tooltips; link-aware assign or explicit unlink-and-assign; empty `New` uses
  localized vanilla `AreaDefaultLabel` base),
  zone list, then bottom-anchored **Safe zones** section. While the safe-zone root switch is off, that bottom section is hidden (`SafeZoneSectionHeightFor(entryCount, false)` is 0), `ZoneListBottom(contentBottom, safeZoneHeight, rowGap, false)` returns the full content bottom and the zone list extends down with no leftover gap; the safe-zone make/remove row menu option and double-click toggle are hidden too. The action block is above the list
  and wraps one row of six at content width >= 488 px (`ActionButtonMinWidth * 6 +
  ActionGap * 5`), otherwise two rows of three.
- Zone list rows are 28 px with a 6 px gap, 18 px live-color swatch (click opens the color
  picker), ellipsized label, used-by count and cell-size tooltip; list uses `UiScrollPane`
  with its own owner token. Clicking the selected row again (`ZoneListSelection.Toggle`),
  clicking the empty list area or pressing Esc clears the selection before close; actions stay
  disabled with `SelectZoneTip` without a selection. List built live from Home and player
  allowed areas (`ZonePolicyRules.BuildZoneList`; technical vanilla areas excluded); red
  `UiColors.ConfirmDanger` border only for an existing zero-cell area (`IsZoneEmpty`); live
  `area.Color` swatches; selected/hovered preview via `Area.MarkForDraw`; right-click action
  FloatMenu (`Assign to all pawns in map` remains its label); double-click safe-zone toggle.
  `New` empty text uses the localized vanilla `AreaDefaultLabel` base (`Area {0}`/`Área {0}`)
  via `ZoneAssignmentService.DefaultAreaName`/`ZonePolicyRules.NextDefaultAreaName`/
  `FormatDefaultAreaName`/`NormalizeAreaLabelFormat` and vanilla `AreaManager.TryMakeNewAllowed`. Inline rename is a 24 px field + Save/Cancel
  reaching row edges; Enter commits and consumes the event, Esc cancels while focused. Rename,
  color and delete act on the actual area (per-map duplicate label check, live color writes);
  `CanRenameZone`/`CanDeleteZone`/`CanColorZone`/`CanUseAreaActions` gate actions.
- Safe zones section: hidden while the safe-zone root switch is off; otherwise grows with effective name count (`SafeZoneSectionHeightFor`, 0..5 rows),
  single 22 px header/control row allocated by `AllocateSafeZoneHeaderWidths` and built by
  `ZoneManagerRects.SafeZoneHeaderSlots` returning `Title`/`ScopeControl`/`Add`/`Switch`
  (no warning slot); scope control labels `Shared` / `Unique for this map` (`ResolveScopeControlState`/
  `ScopeControlLabel`, no map `No map`) and clicking opens the standard
  `Dialog_SafeZoneScopePicker` (`ScopePickerTitle`) with only the link/override toggle
  (`Link this map to shared config` / `Unlink this map (unique for this map)`) and two-phase
  resets `Reset everything` (`ResetAllOverrides`/`ResetEverything`), `Reset all pawn
  overrides` (`SafeZoneService.ResetAllPawnOverrides`), `Reset pawn overrides on this map`
  (`ResetAllPawnOverridesOnMap`, enabled by `HasPawnOverridesOnMap`) and `Reset all map
  overrides` (`ResetAllMapOverrides`), each disabled with `ScopeResetDisabledTip` when its
  layer has nothing to reset; no source-heir list and no fallback warning. Keys
  `SafeZonesResetAll*`/`SafeZonesResetPawns*`/`SafeZonesResetPawnMap*`/`SafeZonesResetMaps*`/
  `SafeZonesResetDone`, tooltip `ScopePickerResetTip`. `Add (n/5)` opens
  `Dialog_SafeZoneCandidatePicker` (44 px two-line rows via `DrawPickerRowTwoLine`, wrapped
  map tooltip three maps per row, aggregated unique names from every loaded map, search,
  Up/Down, Enter, no initial selection, draggable, non-resizable, 10 rows then scroll); the
  always-interactive switch reads `Safe zones: On/Off`. Rows are label-only (full padded width
  `SafeZoneRowLabelRect`), hover-only 20 px with 1 px gaps, default border when the name
  resolves on the map and red `UiColors.SafeZoneInvalid` when missing, shared drag reorder
  (`UiDragState("safe-zone")`/`UiDragGhost` body-gap ghost + tooltip, `DragThreshold`) and
  right-click remove only (double-click no longer removes; hover × removed in R43); no checkbox
  and no selected state; `blockWindowDrag`/`draggable = !blockWindowDrag` blocks parent drag
  over rows. Storage is the linked-maps layer from `AbysmalOrderedWorkGameComponent`: shared
  `safeZoneNames`/`safeZoneDefaultEnabled` (unset defaults to Home, explicit empty stays
  empty) plus optional per-map `safeZoneMapOverrides`; a linked map edits the shared config,
  an unlinked map isolates its override (`PrepareMapEdit` never auto-creates); the retired
  `safeZoneSourceMapUniqueId` is not read for layout/UI.
- Minimized state: `Expand`/`Reduce` are enabled only when
  `ZoneAssignmentService.CanUseAreaActions(area)` (allowed or Home area on the current map)
  and activate the matching vanilla designators (Allowed: public
  `Designator_AreaAllowed.selectedArea` + `Designator_AreaAllowedExpand`/`Clear`; Home:
  `Designator_AreaHomeExpand`/`Clear`) with selected-designator verification; they shrink
  the window to the 440x96 bar (`MinimizedWidth`/`MinimizedHeight`) clamped to the screen
  and restore when the designator ends; `Invert` keeps the window open.
- `Dialog_ZoneDeleteConfirm` uses `UiPresetDialog.DrawFrame`/`DrawActionRow` and its own
  `UiScrollPane` owner for the affected-pawn list; with zero affected pawns the reassign
  selector stays visible but disabled (`ZonePolicyRules.CanReassignOnDelete`).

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
  explicit off survives) but only while the zones system switch is on: `ShowWorkControlZoneColumn` is false whenever zones are off, hiding the column regardless of the stored setting. The top-bar `TopBarZoneControlsLayout(..., zonesVisible, ...)` overload returns zero Zones/toggle slots when zones are off so neither the direct Zones button nor the zone-column toggle renders or claims layout space. When hidden, the lane viewport, horizontal track and zone column all start at `leftWidth + ColumnExtent(visible)`, so a hidden column leaves every
  metric unchanged. When visible (default), a 104 px top-bar toggle
  (`ZoneColumnToggleWidth`) flips the setting — `WorkControlZoneColumnMetrics.TopBarZoneControlsLayout`
  places the direct top-bar **Zones** button next to Equipment (or occupying that slot when
  equipment is hidden) and the toggle to the left of Zones with the same gap (no overlap
  with Recommend, no empty slot) — the column header is an `Apply to all`
  button, and the per-pawn body draws in its own `GUI.BeginGroup` (swatch, ellipsized label,
  hover border, `ZoneCellTip`) so clicks never conflict with row select or card drag; the
  picker lists `Unrestricted` plus only Home and player allowed areas (technical vanilla
  areas excluded). Pressing a cell starts a paint drag past the 4 px
  `PaintDragThreshold`; dragging across rows applies the source zone to every traversed
  row, while a plain click on the start row opens `Dialog_ZonePicker` on release. The
  picker is a draggable, non-resizable (`resizeable = false`, `draggable = true`) window on
  `UiPresetDialog.DrawFrame`, preferred 420 px wide (`PresetDialogMetrics.PickerWindowWidth`
  clamped to the screen with minimum bounded) with screen-height-aware
  `PresetDialogMetrics.PickerWindowHeight(itemCount, true, 0f, StandardMargin, screenHeight)`
  (title header, body padding, search field and 10 rows large / 5 compact, clamped to the
  usable screen; scrolling handles overflow), a
  `UiSearchField`, `UiScrollPane` list (private owner, `PresetDialogMetrics` row height/gap),
  `UiZebra.Draw` zebra rows, swatch/label/tooltip hover/selected rows with no default
  selection on open or after a search change (`ZonePolicyRules.ZonePickerSelection`), live map
  preview of the hovered/keyboard-selected area (`Area.MarkForDraw`, cleared on close), Up/Down
  and Esc keys and click/double-click/Enter assign; `ZonePolicyRules.ZonePickerMatches`
  filters by trimmed label or key.
- General → Work Control adds the `UI snapshot refresh interval: {0} ticks` slider (`AbysmalOrderedWork.Config.General.UiRefreshInterval`, one `UiSpacing.ControlHeight` row with row tooltip `UiRefreshIntervalTip`, range 15..250, default 60, resolved/clamped before display and after slider input); it only changes view snapshot refresh, never gameplay/jobs.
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
- Side-by-side equal-width actions (round 49): `PresetDialogMetrics.SideBySideWidths(rowWidth,
  count, gap)` returns `count` equal widths from `rowWidth - gap * (count - 1)` (each clamped at
  0, empty array for `count <= 0`); `Dialog_ZoneManagerApplyAllNormalZone` uses it to place the
  shortened **Assign all** / **Unlink & assign all** buttons in one row (sized from
  `ActionRowWidth` over the two measured labels), closing only via X/Esc with no Cancel button.
- Picker standard (round 36 S37, T4 screen-height extension): every list picker (Work/Focus/Schedule presets, equipment set
  load and set picker, `Dialog_ZonePicker`, `Dialog_SafeZoneCandidatePicker`, pawn/anchor/inventory/searchable pickers) is a draggable, non-resizable window sized by
  `PresetDialogMetrics.PickerWindowSize(rowCount, PickerRowWidth(maxLabelWidth, rowActions),
  hasSearch, footerHeight, windowMargin, screenWidth, screenHeight)`: width from the row content plus body
  padding and a `ScrollbarGutter` only above the resolved 10/5 row cap, clamped to the usable
  screen with `MinWindowWidth` bounded; height from
  `PickerWindowHeight(itemCount, hasSearch, footerHeight, windowMargin, screenHeight)` (title header, body
  padding, optional search field, optional footer row, outer window margin plus the list capped
  at 10 rows large / 5 compact based on usable screen height) floored at `MinWindowHeight` while
  bounded to the screen, so overflow scrolls inside the clamped window.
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
  content-capped/capped-at-10-rows math; `UiPresetDialog.DrawPickerRow` has an icon overload
  (`Texture? icon` drawn at up to `PresetDialogMetrics.PickerIconSize` 24 px left of the label
  with `PickerIconRowInset` 8 and shifting the text rect; `PickerRowWidth(maxLabelWidth,
  rowActions, hasIcon)` reserves `PickerIconReserve` = icon size + card inset, used by
  `Dialog_EquipmentInventoryPicker` and `Dialog_PawnPicker`, whose rows draw 32 px pawn
  portraits from `PortraitsCache.Get(pawn, new Vector2(32f, 32f), Rot4.South)` with no static
  Pawn/Thing cache and null handling). Migrated pickers: `WorkTypeComboWindow` (Work Control Work
  filter, search by name or giver, `Any` row with `AbysmalOrderedWork.WorkControl.AnyTip`),
  `Dialog_SkillFilter` (searchless toggle picker on default rows), `Dialog_PawnPicker` (search,
  portrait icon rows),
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

T1 scroll unification landed the shared `UiScrollRules` core, the fixed wheel contract,
the reusable `UiScrollPane.Layout`/`DrawCustom` API and the single external track visual path
in `WorkGridScrollView`. T2/T3 migrated every remaining surface: local preset dialogs, pawn
picker, WorkType dropdown, the Work Panel add-worktype dropdown (`WorkPanelAddTypeWindow`) and
WorkPanel Skills/Stats/Unable, Schedule Focus remaining/Zone Manager/delete-confirm lists,
settings outer scroll, Split/Merge candidate lists and giver/merge columns, OrderEditor,
Details/Equipment outer and inner lists, WorkPanel stacked view, `UiDragList`, WorkControlGrid,
the WorkType palette and the WorkType combo picker. No raw scroll surface or Ctrl+wheel
native/custom exception remains (S1/S2/S4); only T4 runtime verification is pending.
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

### Quality color labels and backgrounds

- Quality colors are resolved through `QualityColorRegistry` (`GetColor(QualityCategory)`,
  `GetColor(int)`, `TryGetColor(Thing?, out Color)`, `SetOverride`/`ClearOverride`/
  `ClearAllOverrides`/`HasOverride`/`HasAnyOverride`, `Invalidate()`) from the pure
  `QualityColorRules` palette (seven built-in slots + deterministic distinct
  golden-angle slots >=7) and optional `AbysmalOrderedWorkSettings.qualityColors` overrides.
- `QualityUi.CardBackground(Thing?)` / `CardBackground(Color baseColor, Thing? thing)`
  return the base color unchanged when there is no quality, otherwise an opaque blend
  (`BackgroundQualityWeight` 0.32) of the base card color and the live quality color so
  light text stays readable. `QualityUi.DrawLabel` colors quality text and saves/restores
  both `GUI.color` and `Text.Font`.
- Quality backgrounds apply to concrete-item clothing/equipment rows and cards: worn
  apparel rows, the primary weapon card, Addable candidate rows with an actual Thing
  quality and Personal/Actual inventory cards. Existing border/state and
  hover/selection colors are unchanged; counts, forced marks, icons and text keep their
  original rects (no dot/badge reserve).
- Expected/Required plan cards have no concrete Thing quality and stay on the default
  `UiColors.Card`; Required-group category labels stay unchanged. The metadata panel
  keeps the colored quality value line and tints the Quality preview button (no dot).

### WorkType and skill capacity color swatches

- Config Mod → WorkType order rows draw an 18 px live WorkType color swatch
  (`WorkOrderRulesPanel.RowSwatchRect`) left of the 24 px drag handle (`RowHandleReserve`
  28 px incl. gap). The `Changed` label shifts left of the swatch (`ChangedLabelWidth`
  60 + 4 px gap). Left-click on the swatch opens the shared `Dialog_ColorWheelPicker`;
  right-click resets that WorkType color. Row-level hidden toggle and reorder drag only
  run when the swatch did not handle the click.
- The Config Mod → WorkType `Skill capacity colors` section lists five 24 px zebra rows
  with 18 px swatches right-aligned (`ColorSwatchRightInset` 6 px); click opens the
  shared wheel, right-click resets the stop. Reset buttons (WorkType and skill tint) only
  render when overrides exist and use a measured compact width (min 120 px, label + 24).
- The Config Mod → Equipment `Quality colors` section lists enum quality slots merged
  with stored extra override slots (`QualityColorRules.MergeSlots`, sorted unique),
  labelled with `QualityUtility.GetLabel` or localized `Quality {0}` for unknown dynamic
  slots, as 24 px zebra rows with 18 px live swatches right-aligned; click opens the
  shared wheel and persists the override, right-click resets that slot, and a compact
  `Reset quality colors` button appears when overrides exist. When equipment is disabled
  the section shows the inactive notice instead of rows.
- Shared `Dialog_ColorWheelPicker` keeps the vanilla HSV wheel, `Widgets.ColorComponents.None`,
  opaque alpha, `ShowDarklight`/`ShowColorTemperatureBar` off and the shared opaque
  palette built from `ZonePolicyRules.ColorPalette`; area, WorkType, skill capacity and
  quality colors all use it.

> Migrated content: see the corresponding feature/operations doc; this reference is retained for lookup.
## UiSpacing standard

All UI spacing and sizing should use `Abysmal.Framework.UI.Layout.UiSpacing` (`../AbysmalFramework/Source/UI/Layout/UiSpacing.cs`) instead of hardcoded literals. Constants: Micro (2), Pad (4), Gap (4), RowGap (4), PanelPadding (6), RowPadding (6), Small (8), Medium (10), MediumLarge (12), LargeGap (14), Large (16), XLarge (18), RowHeight (28), MaxVisibleRows (10), CompactRowHeight (20), SectionBodyOffset (22), ControlHeight (24), ControlWidthWide (120), LeftColumnRatio (0.22), LeftColumnMin/Max (120/260), MinBodyHeight (40), ResizeGripWidth/Height (160/12), CloseButtonSize (18), IconSmall/Medium/Large (16/20/24), EllipsisSlack (13), EllipsisPadding (1), plus `CompactEmptyState` and `FitLabelWidth(measuredWidth, maxWidth)`. Round 50 removed the dead members `FullWidthRow`, `BodyBelowHeader`, `RightAligned`, `Centered`, `Inset`, `MinPanelWidth`/`MaxPanelWidth` and `DropdownMinWidth`/`DropdownMaxWidth`; the shared row swatch rect lives in `ZoneManagerRects.RowSwatchRect(row, size)` (used by `Dialog_ZonePicker` and the Details Zone swatch) together with `ZoneColorUi.UnrestrictedSwatch` as the unrestricted fill.

### Ui spacing audit (T2–T6, complete)

Audited 2026-12-24 across `Source/UI/**` and `Source/Mod/**` (suite 371). Every remaining literal was classified as true spacing (gap, padding, margin, row height or shared line offset) or as a component-specific dimension. True spacing was migrated to existing `UiSpacing.*` constants and shared helper defaults with identical numeric values, so every panel keeps pixel-identical layout:

- Shared layout defaults/helpers: `UiRows` default gap `UiSpacing.RowGap` (4), `UiGrid`/`UiTable` default gap `UiSpacing.RowPadding` (6), `UiCard`/`UiCardPreview` inset and icon gap `UiSpacing.RowPadding`, `UiCard.Draw`/`RowHeight` pad and `UiSpacing.LargeGap` (14), `UiCollapsibleSection` row `UiSpacing.ControlHeight` and gap `UiSpacing.RowGap`, `UiFieldRow` gap `UiSpacing.Pad`, `UiDragList.RowHeight` `UiSpacing.ControlHeight` and row gap `UiSpacing.Micro`, `UiDragGhost` card/insertion/body padding (`Pad`, `Small`, `RowPadding`, `LargeGap`, `Medium`, `Micro`), `UiPaintPalette` swatch `IconSmall`/`Pad`, `UiSourceIcons` default `IconSmall` and `Micro` gap, `UiButtonBar` ellipsis reserve `UiSpacing.Medium`, `UiPresetDialog` two-line default `UiSpacing.XLarge`.
- Views: `ProfileSummaryPanel` (`Pad`, `Gap`, `CompactRowHeight`, `ControlHeight`), `PassionWeightsView` (`RowHeight`, `ControlHeight`, `IconSmall`, `Pad`), `EquipmentMetadataPanel` (`ControlHeight`, `RowPadding`, `RowGap`, `CompactRowHeight`, `RowHeight`, `Large`), `Dialog_SearchableStuff`/`EquipmentTagStatusView`, the equipment editor dialogs/partials (heading and search rows `CompactRowHeight`/`SectionBodyOffset`/`ControlHeight`, gaps `Pad`/`RowGap`, list/row gaps `RowGap`), the Details equipment pawn partials (row heights `CompactRowHeight`/`ControlHeight`/`RowHeight`, gaps `Pad`/`RowGap`/`RowPadding`, icons `IconSmall`), Details focus/role/schedule rows, Work Control header/row padding, Anchor Config/WorkType dropdown, and Mod panels (General/WorkType/Rules/SplitMerge rows and actions `ControlHeight`/`RowHeight`/`CompactRowHeight`, gaps `Pad`/`Medium`, drag handles `IconSmall`).

Remaining numeric literals are intentionally outside `UiSpacing`, because they are component-specific dimensions, ratios, centering or data, not shared spacing tokens:

- Component dimensions and anchors: button/column/portrait/icon-cap sizes (for example 32/38/40/48/56/64/74/78/80/82/86/96/110/114/132/150/164/184/260/300 px), grid/label column widths, ellipsis/counter reserves, drag insertion line thickness (6 px), handle geometry, the 28 px icon-size cap in `UiCard`/`UiCardPreview`, and bespoke 22 px row/header heights whose meaning is not the `SectionBodyOffset` body-below-heading contract.
- Centering and derived geometry: `(height - glyph) / 2` centering, mannequin body-part ratios, weighted `UiFlex.Columns` ratios, palette chip/glyph offsets and font-specific line heights (13/16/17/18/19 px).
- Colors, thresholds and data: `new Color(...)` channels, drag/paint gesture thresholds (4 px), slider/range/step values, per-control nudges from measured labels and one-off local offsets such as the 20 px pawn header column gutter and 28 px anchor indent.
- No new abstraction (`UiRects`) or new constant was added: existing shared constants covered every repeated true spacing literal; repeated 22 px values did not justify a new token because their meanings differ (text-line stride, control row, section header, inset).
