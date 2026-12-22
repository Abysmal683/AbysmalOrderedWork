---
title: schedule-focus
owner: TBD
sources:
  - docs/reference/schedule-focus.md
verified: 9ba4402
status: stale
---

# Schedule focus reference

Last reviewed: **2026-12-22** (rounds 22-38: zones/safe zones, pickers, threat gating, calm/draft restore, global default and per-pawn overrides; Round 39: layered safe-zone overrides — source map, global default, per-map unique override, per-pawn per-map list, single enable override, uncontrollable eligibility, rename Enter consume, Details Clipboard and Zone Manager controls; Round 40: map id 0 sentinel fix with -1 unset and one-time legacy migration, source map cannot use or keep a per-map override, safe-zone candidates aggregated across all maps, always-interactive enable switch with map label and scope tooltips; Round 41: `Dialog_SafeZoneCandidatePicker` two-line rows and wrapped tooltip, two-row Safe zones layout with the map reference beside the title, zone-list deselect; Round 42: Zone Manager panel reorder, uniform inheritance scope with no auto-isolation, follow-map-view camera switch, single header row; Round 43: unified scope/source control (inherit shows the source map name, override shows `Own for this map`), deterministic scope menu with override toggle, contextual two-phase resets and source-heir options only while inheriting, hover × removal removed keeping right-click remove + drag reorder, full-width safe-zone title and revised header/map-row width rules; Round 44: scope/source control opens the standard `Dialog_SafeZoneScopePicker` with action buttons for override toggle, reset all overrides, reset pawns and reset maps, source-heir list only while inheriting, current-map reset removed and `ResetAllPawnOverrides` added; dynamic title/chip allocation via `AllocateSafeZoneHeaderWidths`/`SafeZoneHeaderWidths`; Round 45: the safe-zone title is measured with the bold style (`WorkPanel.MeasureBoldWidth`) and the unified scope control with the normal row style (`WorkPanel.MeasureRowWidth`) before allocation, and dead safe-zone helpers were removed; Round 46: pawn per-map safe-zone override blocks carry `enabledOverride` (`Inherit`/`On`/`Off`, policy schema 7), legacy pawn-wide safe-zone fields migrate once to loaded-map entries and remain fallback, effective names/enabled resolve pawn-map then map then global, normal zones inherit the principal map's zone by area name unless a per-map override exists, Details Zone module is a minimal pawn-scoped UI with `Dialog_PawnZoneScopePicker`, Clipboard/Reset overrides, Zone Manager scope picker adds Reset pawn overrides on this map, map 0 is valid in `ZonePolicyRules.UpsertBinding`, and bold width measurement applies to Details Zone/Focus/Priorities/Schedule hours titles; suite 287).


## Runtime fields

| Location | Field | Meaning |
|---|---|---|
| `PawnWorkOrder` | `workTypeOrder` | Stored base work order; never modified by focus |
| `PawnWorkOrder` | `hourFocusOverrides` | Sparse hour → ordered defNames; up to 8 stored per hour |
| `PawnHourFocusOverride` | `hour` | Local hour, 0–23 |
| `PawnHourFocusOverride` | `workTypeDefNames` | Ordered focus entries (storage cap, 8) |
| `PawnHourFocusOverride` | `source` | Policy provenance |
| `WorkFocusPreset` | `Slots` | 24 lists of up to 8 defNames |

`HourFocusStack.MaxFocus` is the storage cap (8, equal to `MaxPriorityColumns`).
The applied priority count is `OrderedWorkSettings.FocusPriorityColumns`
(`focusPriorityColumns`, default 3, clamped to 1..8 by `HourFocusStack.ClampPriorityColumns`).

## Priority columns and the remaining area

| Rule | Behavior |
|---|---|
| `PriorityColumns(focus, N)` | One slot per configured priority column; missing columns are empty |
| `OverflowFocus(focus, N)` | Stored entries beyond N; kept in the save, ignored until N grows |
| `RemainingWorks(base, focus, N)` | Base order entries not in the prioritized N, in base order |
| `PaintPriority(focus, i, work, N)` | Core rule for painting priority i+1 (an already focused work moves there; clamped to N); kept for the pure tests after the round 24 Focus UI removed its brush, so the editor only adds, drag-reorders and right-click erases |
| `ErasePriority(focus, i, N)` | Removes priority i+1; later priorities shift up |
| `MovePriority(focus, from, to, N)` | Drag-reorders the applied priority rows; moving into an empty row past the end places the entry last; invalid or no-op moves return the normalized applied list untouched |
| `AddPriority(focus, work, N)` | Appends a WorkType to the next free priority row within N; blank, duplicate or full-column requests return the list untouched |
| Reducing N | Never deletes stored entries: only the first N apply; the UI lists the ignored overflow |

The colonist's vanilla work list (`PawnWorkOrder.workTypeOrder`) is never modified by painting,
erasing, dragging, adding, copying, pasting or loading a focus preset.

## Current-hour indicator

`ScheduleRules.HourColor(float hour)` returns a pure `ScheduleHourColor` (R/G/B in 0..1)
interpolated between fixed stops: night blue/violet at 00 and 24, morning orange at 07,
noon yellow at 12, evening orange at 17 and back to blue/violet at 19. Hours wrap across
24 h and `NaN`/infinite input falls back to midnight.

The Schedule UI uses the color as a marker instead of a translucent overlay:
`ScheduleVisuals.DrawCurrentHourBars(cell, hour)` draws 2 px vertical bars on the left and
right cell edges for the current hour in the timetable row and in the Focus hour row.
The old semi-transparent hour overlay and the `?` hint sign are removed; the Schedule info
tooltip now sits on the Schedule title.

## Effective order

```text
valid focus entries in focus order (first N stored entries)
+ base order entries not already emitted
```

`BuildEffectiveOrder` skips entries outside the base list and entries rejected by the availability predicate. The base list is not mutated. The runtime overlay clamps the stored focus to the configured N before building the effective order.

## Application contract

| Event | Behavior |
|---|---|
| Hour boundary | Resolve the entering hour and apply if the effective signature changed |
| No valid focus | Use the base order |
| Focus removed | Restore the base order at the next boundary |
| Missing WorkType | Skip that entry and continue |
| Per tick | No work |
| Current job | Never stopped |
| N reduced | Overflow stored entries are ignored by runtime and UI until N grows |

## Schedule editor components

| Component | Responsibility |
|---|---|
| `ScheduleEditorState` | name and one-shot timetable sanitize per pawn |
| `ScheduleBrush` | assignment brush palette and paint/erase |
| `ScheduleApplyController` | load and save presets |
| `ScheduleEditorView` | Schedule hours (`Horario`) module (`UiPanel`) on top of the Schedule tab mosaic; title measured with `WorkPanel.MeasureBoldWidth` before `ScheduleTabMetrics.HoursTitleRow`, title/Load/Save/brush share one title row (`ScheduleHoursTitleSlots`), measured 40-120 px label gutter (labels + `UiSpacing.EllipsisSlack`), flexible hour width, brush swatch 96..240 px wide, timetable drawing and current-hour bars; the inline paint hint label is gone (`OrderedWork.Schedule.Info` stays on the title tooltip) |
| `ScheduleVisuals` | assignment labels and colors, current-hour bars from `ScheduleRules.HourColor`; width-aware `ShortLabel(TimeAssignmentDef, float)` only (round 25 removed the single-argument `ShortLabel(TimeAssignmentDef)` overload) |
| `Dialog_WorkControlDetails.Schedule.cs` | Schedule tab mosaic: hours in its own `UiPanel` on top; Priorities and Remaining split below as two separate `UiPanel` modules (`UiFlex.Columns` 1.35:1); Zone in its own panel |
| `Dialog_WorkControlDetails.Zone.cs` | Pawn-only unified minimal Zone module (R46): two `UiFlex.Columns` 1.15:1 columns — left **Zone** (bold `Zone` title measured with `WorkPanel.MeasureBoldWidth`, map selector, normal-zone state selector `Principal`/`Own override`/`Inherited` with swatch, click-menu assign/Unrestricted/Return to inherit, right-click return to inherit on override, `Clipboard` + two-phase `Reset overrides` full pawn reset, missing-area warning), right **Safe zones** (bold header only, scope control `Inherit`/`Own` opening `Dialog_PawnZoneScopePicker`, `Add (n/5)` / `Dialog_SafeZoneCandidatePicker`, `Inherited: On/Off` read-only or `Safe zones: On/Off` per-map switch, read-only effective list or editable Own list with drag/right-click remove); no `Open Zone Manager` button |
| `Dialog_ZoneManager.cs` | `Dialog_ZoneManager` window (`ZoneManagerMetrics` default 560x540, minimum 460x420, resizable/draggable and non-modal via window flags, `UiPresetDialog.DrawFrame`) with map selector + session-only `Follow map view` switch (default OFF, `SafeZoneRules.ShouldFollowMapView` → `CameraJumper.TryJump(map.Center, map)`), search+`New`, action row above the list, searchable list built live from the map's Home and player allowed areas (`ZonePolicyRules.BuildZoneList`; technical vanilla areas excluded, red only for an existing zero-cell area, same name allowed on other maps), selected/hovered cell preview (`Area.MarkForDraw`), right-click action FloatMenu and double-click safe-zone toggle, inline rename (Enter commits and consumes the event so the parent window does not accept/close; Esc clears the zone selection before closing; Esc cancels an active rename), click-again/empty-area/Esc deselect (`ZoneListSelection.Toggle`), null-selection-safe actions, live area color picker, delete and the six action buttons, the minimized designator bar, the vanilla `Dialog_ColorPickerBase` subclass `Dialog_ZoneColorPicker`/`ZoneColorUi`, plus the safe-delete `Dialog_ZoneDeleteConfirm` modal; the layered **Safe zones** section has one 22 px header row (`ZoneManagerRects.SafeZoneHeaderSlots`) allocated by `AllocateSafeZoneHeaderWidths` (`SafeZoneHeaderWidths`; title preferred width with `SafeZoneTitleMinWidth` 56 measured bold, scope-control preferred width and extra space): unified scope/source control (`SafeZoneRules.ResolveScopeControlState`/`ScopeControlLabel`: inheriting shows the source map name, override shows `Own for this map` without the source name; clicking opens the standard `Dialog_SafeZoneScopePicker` (`SafeZoneRules.BuildScopeMenuEntries` with override toggle, source-heir options only while inheriting, and two-phase resets Reset everything / Reset all pawn overrides / Reset pawn overrides on this map / Reset all map overrides; current-map reset removed)), 14 px fallback `!` warning only while inheriting (`SourceMapFallbackTip`), `Add (n/5)` (`Dialog_SafeZoneCandidatePicker` over the aggregated candidates) and `Safe zones: On/Off` switch; inheriting/source maps write the global default and only an active map override isolates (`SafeZoneStore.PrepareMapEdit` no longer auto-creates), rows reorder by drag and remove by right-click |
| `UiPaintGesture` (`Source/UI/Layout/UiPaintBrush.cs`) | shared paint/erase drag gesture over `UiDragState`/`UiDragPaintGesture` |
| `UiPaintPalette` (`Source/UI/Layout/UiPaintBrush.cs`) | shared brush swatch + float-menu picker |

The scheduler hour grid is the only `UiPaintGesture`/`UiPaintPalette` owner since round 24:
the assignment brush still paints with the left button, resets to Anything with the right
button, paints per drag step and cleans up on `MouseUp` plus outside release through
`UiDragState.CancelIfReleased`. The Focus WorkType brush button and its paint path were
removed; Focus priorities are edited with the `Add work` picker, row drag reorder and
right-click erase.

## UI controls

The Schedule tab mosaic is four `UiPanel` modules: **Schedule hours** on top,
**Priorities** and **Remaining** as separate panels below (1.35:1), then
**Zone** (pawn-only, two columns: left **Zone**, right **Safe zones**). The Priorities panel holds the focused rows plus an actions column
(**priorities | actions**). The actions column is 156 px wide and stacks six full-width
`UiSpacing.ControlHeight` buttons (`Add work`, `Clear hour`, `Save preset`, `Load preset`,
`Clipboard`, `Clear all`), which fit `FocusModuleHeight` 212 (`FocusContentHeight(6, 6)`).
`Add work` is the first button; the Priorities header no longer carries its own Add button
and uses the full width for its title/tooltip.

| Control | Effect |
|---|---|
| Focus header | Title `Focus` (tooltip `OrderedWork.ScheduleFocus.Info`; the explanatory text exists only as a tooltip), hour arrows with the `HH:00` label between them spaced by `UiSpacing.Pad`, then one priority-slots label `{available}/{columns} available slots` (`OrderedWork.ScheduleFocus.AvailableSlots`, format `{0}/{1} available slots`, e.g. `2/3 available slots`); every rect is measured with `UiSpacing.FitLabelWidth` and the arrow/hour/counter block is hidden when it no longer fits |
| Focus hour row | Left click selects the hour; right click clears that hour's focus; the current hour shows the gradient bars; the `Focus` label has the `Info` tooltip |
| Hour arrows (`<` / `>`) | Step the selected hour by one |
| Priority rows | Only filled rows are drawn, numbered `1..N` (`FocusRowNumbers.Priority`, Work tab style) with drag handle, WorkType name, skill level and passion icon over `WorkTypeColorRules.CardFill`; drag a row to reorder priorities; right click removes that entry; hover tooltip `OrderedWork.ScheduleFocus.CellTip` (`Priority {0}: {1} · Drag to reorder · Right click: remove`) plus passion and level |
| `Priorities` title | Tooltip `OrderedWork.ScheduleFocus.PrioritiesTip` (`Drag rows to reorder priorities · Right click a row to remove focus · Right click an hour cell: clear hour`) |
| Priority-slots counter | Single label `{available}/{columns} available slots` (`OrderedWork.ScheduleFocus.AvailableSlots`: format `{0}/{1} available slots`, arguments available and total columns; round 26 removed the separate `used/columns` counter) in the Focus header, drawn at the normal row text size with tooltip `OrderedWork.ScheduleFocus.PrioritySlotsTip` (`Priority slots: {0} of {1} used · {2} available`) |
| `Add work` button | First button in the actions column (full column width, `UiSpacing.ControlHeight`, localized key `OrderedWork.ScheduleFocus.AddWork`); opens the searchable WorkType picker panel (search text, tooltips, skill name+level, passion) for the next priority slot |
| Remaining area | Read-only list of the works done after the prioritized N, numbered continuing the priority list (`FocusRowNumbers.Remaining`: numbering starts at the configured priority column count plus one): number, WorkType name taking the full remaining width, passion icon and skill level only (no skill name), filled with `WorkTypeColorRules.CardFill`; hover tooltip lists position and WorkType name, description, `Level: <n> (<skill label>)`, `Passion`, every relevant skill when the type has more than one, and WorkGivers |
| Overflow notice | Shown when stored focus exceeds N; tooltip lists the ignored entries |
| `Clear hour` | Clears all focus for the selected hour (same as right-clicking its hour cell); enabled only while the hour has focus; tooltip `OrderedWork.ScheduleFocus.ClearHourTip` |
| `Clear all` | Remove all per-pawn focus overrides; requires a second click (`Confirm clear all`) within 5 seconds |
| `Clipboard` | Single button (tooltip `OrderedWork.ScheduleFocus.ClipboardTip`) opening a FloatMenu with `Copy hour` (copy the selected hour's focus into local memory; rejected when empty) and `Paste hour` (validate against the pawn's work list and replace the selected hour's focus) |
| `Save preset` | Save 24 hours × up to 8 focus entries to JSON |
| `Load preset` | Load a preset, validating against the current pawn |

The small preview-of-result ("Visible") strip was removed. Editing needs no apply button:
erase/add/reorder in the Focus editor (and the scheduler's paint/erase) writes the hour
override or timetable immediately, and the runtime applies the new focus at the next hour
boundary.

Round 22 removed the empty priority placeholders and their `CellEmptyTip` key (priorities
show only filled rows) and added the Focus `Clear hour` action and the `PrioritySlotsTip`
tooltip. Round 24 removed the Focus WorkType brush button, its paint path and the inline
hint texts: the keys `OrderedWork.Schedule.PaintHint`, `OrderedWork.ScheduleFocus.PaintHint`,
`OrderedWork.ScheduleFocus.InfoShort` and `OrderedWork.ScheduleFocus.BrushTip` are gone,
`PrioritiesTip`, `Clipboard` and `ClipboardTip` were added, and `CellTip` was reworded
(there is no left-click paint). `OrderedWork.Schedule.BrushTip` remains for the scheduler
assignment brush. The explanatory `Info` text lives only in tooltips now (Focus title,
Focus hour-row label); the priority-slots counter moved from the `Priorities` header into
the freed Focus header space at normal row text size.

Round 25 narrowed the shared picker (`AddTypeRowLayout.MinWindowWidth` 340 /
`MaxWindowWidth` 630, ~30% narrower), moved the `Add work` button (`ScheduleFocus.AddWork`)
to the first actions-column slot and added the localized available-slots wording to the
counter (`ScheduleFocus.AvailableSlots`; EN/ES/ES-LatAm parity). `WorkPanel.WorkTypes.cs` was
split into `.Layout.cs` (`AddTypeRowLayout`) and `.Picker.cs` (`WorkPanelAddTypeWindow`), and
`Dialog_WorkControlDetails.Focus.cs` into `.Rows.cs` (priority/remaining rows and tooltips)
with dead code/unused usings removed; `HourFocusStack.PaintPriority` stays because the pure
tests use it (suite 197 at that point).

Round 26 (`dda4fa7`) keeps only the single `{available}/{columns} available slots` label in
the Focus header (the separate `used/columns` counter is gone) and moves the Schedule hours
`Load`/`Save` buttons and assignment brush onto the title row beside the `Schedule` title
(`ScheduleHoursTitleSlots` / `ScheduleTabMetrics.HoursTitleRow`); the hours module height
drops from 164 to 136 px. The parent dialog dimensions are now derived from those metrics:
`DefaultWindowWidth` 1100, `DefaultWindowHeight` 692, `MinWindowWidth` 940,
`MinWindowHeight` 560, with `WindowContentWidth`/`WindowContentHeight` and
`WindowViewportWidth`/`WindowViewportHeight` helpers; the window stays resizable and
draggable. Round 26 also added `TestScheduleHoursTitleRow` and `TestWorkPanelUnableSectionHeight`
(suite 199), and the preset dialog standardization added four `PresetDialog*` tests (suite
203).

The Focus picker is the shared `WorkPanelAddTypeWindow`: it measures the real content row
and clamps its width to 340..630 (`AddTypeRowLayout.WindowWidth`), additionally capped by
the available screen width minus `ScreenMargin` 16 px on each side (`MaxWindowWidthForScreen`),
reserves the scrollbar gutter (`WorkGridScrollView.Thickness`) only when more than 12 rows
can overflow, fits its height to the visible 28 px rows (no forced vertical scrollbar) and
keeps the title-safe background (panel fill starts below the title bar); labels still elide
only at the width cap (`TextWidth`/`IconX`). The Schedule tab panel sizes are pixel constants in `ScheduleTabMetrics`: hours 136, Focus
212, Zone minimum 160 with 148 content, gaps 8 (`UiSpacing.Small`), minimum content
860x524 (`MinContentHeight`), default content height 544 (524 + the 20 px scroll gutter),
which fits the default 1100x692 window without scrolling; the minimum window is 940x560
(shorter windows scroll the Schedule tab). The Schedule hours title shares one row with
`Load`/`Save` and the brush (`ScheduleTabMetrics.HoursTitleRow`, title yields/elides first,
then the brush drops, then the buttons when the row is too narrow); the row label gutter is
measured and clamped to 40-120 px (`MeasureLabelColumn`, including the 13 px ellipsis slack),
and the 24 hour cells share the remaining width proportionally.

## Zone module (Details, Phase A)

- The `a61f614` two-panel **Map zones** / **Assignment** layout was replaced in `e71c2cb`:
  global zone management moved to the dedicated `Dialog_ZoneManager` window (see below) and
  the Schedule tab **Zone** module keeps only pawn-specific data.
- Left column **Zone** (`UiFlex.Columns` 1.15:1): bold `Zone` title measured with
  `WorkPanel.MeasureBoldWidth` (so the bold title renders fully) with the tooltip that
  global zone management lives in the Zone Manager, map selector button, and a normal-zone
  state selector (16 px live area-color swatch plus state label: `Principal: {0}` on the
  resolved principal/source map, `Own override: {0}` for an explicit per-map override,
  `Inherited: {0}` when a non-principal map inherits the principal map's zone by area name,
  or the plain area label / `Unrestricted` when no saved binding applies; the inherited
  label is the area name resolved on this map or `Unrestricted` when the principal binding
  is unrestricted). Left click opens a FloatMenu with `Return to inherit` (only when an
  override is active), `Unrestricted` and the map's assignable Home/player allowed areas;
  right-click on the selector returns an override to inherit only (never clears the
  principal base). Assigning writes the target map's binding through
  `ZoneAssignmentService.AssignPawn`: on the principal map it becomes the principal base
  inherited by other maps by area name, while on another map it is that map's override.
  `Clipboard` and a two-phase `Reset overrides` button (`Confirm reset` within 5 s) share
  one row: `Clipboard` opens a FloatMenu (`Copy zone config` / `Paste zone config`) and
  copies/pastes this pawn's full configuration — normal-zone per-map bindings, per-map own
  safe-zone list blocks with their `enabledOverride`, and legacy enable override — while
  keeping `safeZoneRestore` memories and applying the pasted effective normal zone live;
  `Reset overrides` calls `SafeZoneService.ResetPawnOverrides(pawn)` (clears every normal-zone
  per-map override keeping the principal base, every safe-zone per-map list/enable block and
  legacy fields, refreshes the live normal restriction, and reports the reset count). The
  missing-area warning preserves the saved reference. There is no `Apply to all pawns in
  map` button, no `Unrestricted` button, no zone list/search/create/rename/delete control
  and no `Open Zone Manager` button here.
- Right column **Safe zones**: per-pawn safe-zone configuration (see Safe zone assigner
  below). The bold `Safe zones` title is the header only (no `Open Zone Manager` button). The
  scope row shows either the full-width `Inherit` button or `Own` plus `Add (n/5)`, and
  clicking the scope button opens the standard `Dialog_PawnZoneScopePicker` (`Pawn safe-zone
  scope`, draggable, non-resizable, close X) with two action rows: the override toggle (`Use
  own override for this map` / `Disable override (inherit)`) and the two-phase `Reset this
  pawn's overrides on this map` (`ResetPawnOverridesOnMap(pawn, mapId)` clears this pawn's
  per-map safe-zone block/enabled override and normal-zone override for the selected map,
  refreshes the live restriction, and requires a second click within 5 s; there are no global
  or cross-pawn actions in this picker). Inheriting shows this map's effective configuration
  read-only inline: the effective safe-zone name list (default `[Home]` when unset, an
  explicit stored empty list stays empty) and a read-only `Inherited: On/Off` card for the
  map's effective enabled state (map override `enabledDefault` when active, else the global
  default). `Own` creates a per-pawn per-map override block copying the effective map list
  and enabled state (`PawnSafeZoneList { mapUniqueId, names, enabledOverride }`); its enable
  row is a `Safe zones: On/Off` switch writing `enabledOverride` (`On`/`Off`), and its own
  list shows label-only rows up to 5 zone names reordered through the shared
  `UiDragState("pawn-safe-zone")`/`UiDragGhost` body-gap ghost plus tooltip and
  `UiDragState.DragThreshold`, removed by right-click only (double-click and hover × no
  longer remove). `Add (n/5)` opens `Dialog_SafeZoneCandidatePicker` over Home and allowed
  areas of every loaded map (`SafeZoneCandidates` → `SafeZoneRules.AggregateZoneNames`, one
  row per unique zone name with map labels as detail, round 41 two-line rows).
- `PawnZoneBinding` keeps `mapUniqueId`/`areaId`/`areaUniqueId`/`areaLabel`/`unrestricted`/
  `source` and adds the additive `zoneKey` (empty on legacy saves). `ResolveArea` prefers the
  saved binding's live area `ID`/`GetUniqueLoadID()` first, then a non-empty `zoneKey`
  matched as a zone name or migrated through the legacy definition key (`ResolveBindingZoneLabel`),
  then the saved label as the last fallback.

## Zone Manager window

- `Dialog_ZoneManager` (`Source/UI/Dialogs/Dialog_ZoneManager.cs`, round 29 `814a511`,
  title-safe `UiPresetDialog.DrawFrame`) opens from the Work Control top-bar **Zones** button
  (`OrderedWork.Zone.Open`/`OpenTip`, next to Equipment and still shown when the equipment
  system is disabled) and from the fourth action button **Zones** in the Details Equipment
  tab (preselecting the pawn's map).
- Window: `ZoneManagerMetrics` sets the default size 560x540 and minimum 460x420, 28 px rows
  with a 6 px gap, an 18 px swatch, 64 px inline buttons and a 440x96 minimized bar. The
  window is resizeable and draggable with `absorbInputAroundWindow`, `forcePause`,
  `preventCameraMotion` and `focusWhenOpened` all off, so camera pan/zoom and time keys keep
  working. `PreOpen` clears `GUI.FocusControl(null)` and sets the vanilla
  `Window.resizer.minWindowSize` through reflection (with a rect clamp fallback); Esc cancels
  the designator instead of the window while minimized.
- Layout, top to bottom: map row (`Map` label + map selector + session-only `Follow map view: On/Off` switch, default OFF) → search row (search field + `New`) → the six zone actions in one row when the content is at least 488 px wide (`ActionButtonMinWidth` 78 × 6 + `ActionGap` 4 × 5) and two rows of three otherwise: `Rename`, `Color`, `Delete` / `Expand`, `Reduce`, `Invert` → searchable zone list → bottom-anchored global **Safe zones** section whose height follows its entry count (`ZoneManagerMetrics.SafeZoneSectionHeightFor`). The follow switch calls `FollowSelectedMapIfNeeded` on map selection and toggle (`SafeZoneRules.ShouldFollowMapView` + `CameraJumper.TryJump(map.Center, map)`), jumping immediately when turned ON if the selected panel map is not the current map and leaving the camera untouched when OFF.
- Search + `New`: the search box doubles as the new-zone name and filters the list by label
  or key (round 35 S31). With empty text `New` stays enabled and creates the next free
  vanilla-style default name `Area N` by scanning the current map's allowed-area labels
  (`ZonePolicyRules.CanCreateZoneArea`/`NextDefaultAreaName`,
  `ZoneAssignmentService.DefaultAreaName`); with entered text the zone is created with that
  name when it is free on the current map (`ZoneAssignmentService.TryCreateZoneArea`/
  `IsAreaLabelAvailable`, pure `ZonePolicyRules.IsAreaLabelAvailable`). The `New` tooltip
  explains both paths (`OrderedWork.Zone.NewTip`); disabled tooltips name the reason and
  failures show a transient rejection message. The same name may exist on other maps:
  duplicates are checked only within the current map.
- The list is built live from **Home and player-created allowed areas** of the selected map
  only (`ZoneAssignmentService.DescribeMapAreas`/`CollectMapAreas` filters
  `areaManager.AllAreas` to `Area_Allowed`/`Area_Home` plus the Home fallback;
  `ZonePolicyRules.BuildZoneList` keeps only `ZoneAreaKind.Allowed`/`Home` via
  `IsImportantArea`, sorted by label, unique id and area id with `area:<uniqueLoadId>` (or
  `area:<areaId>`) keys and `#` suffixes on collisions). Technical vanilla areas
  (`BuildRoof`, `NoRoof`, `SnowOrSandClear`, `PollutionClear`, etc.) are excluded from the
  list and never assignable to pawns or safe zones; a separate optional view is deferred.
  Global zone definitions no longer drive the list (this fixes areas such as `Area 2`/`Area 3`
  being hidden or blocked by stale definitions); `ZoneListEntry.Kind` is filled through
  `NormalizeAreaKind`, and a row is drawn red (`UiColors.ConfirmDanger`) only when the area
  exists with zero cells (`ZonePolicyRules.IsZoneEmpty`).
- Selecting a row or hovering a row (including safe-zone rows) previews that area's cells
  on the map through `Area.MarkForDraw` (the selected area stays previewed while the list
  is drawn and is reset each frame).
- Zone list rows show a color swatch, ellipsized label, used-by pawn count (saved bindings
  plus live map restrictions) and hover/selected border. The tooltip adds the area size in
  cells (`OrderedWork.Zone.Manager.AreaSizeTip`) when the entry has an area, or the
  missing-area message when it does not. Clicking a row only selects it (`Selecting never
  assigns it to a pawn` tooltip). Round 41 S55 adds deselecting: clicking the selected row
  again clears the selection through the pure `ZoneListSelection.Toggle`/`SameKey`
  (trimmed, case-insensitive), clicking the empty list area below the rows
  (`ClearZoneSelectionOnEmptyArea`) clears it, and Esc clears the selection with
  `OnCancelKeyPressed` before it would close the window (the first Esc only clears). Every
  action button stays safe with no selection: `Rename`/`Color`/`Delete`/`Expand`/`Reduce`/
  `Invert` are disabled with the `SelectZoneTip` tooltip, and the row action menu and
  delete/rename paths guard a null selection. Right-click opens a `FloatMenu` with every applicable
  action (Rename/Color/Delete when the kind allows them, Expand/Reduce/Invert, `Make safe
  zone`/`Remove safe zone`, and `Assign to all pawns in map`); double-click toggles the
  zone's safe-zone membership (promoting an allowed area first when needed).
- Inline rename edits the label in the row (24 px field plus Save/Cancel buttons reaching the
  row edges, no separate name label); `RenameArea` renames the actual `Area_Allowed` on its
  map (`SetLabel`), checking duplicates only on that map and updating stored binding labels
  and the stored safe-zone name (`SafeZoneStore.RenameName`) so name resolution keeps
  working. Starting a rename focuses the inline text field immediately
  (`GUI.SetNextControlName`/`GUI.FocusControl` with a pending-focus flag, round 35 S33), so
  typing needs no extra click. Keyboard handling is pure and focus-scoped (round 36 S38):
  Enter/KeypadEnter accepts the rename and Esc (or the vanilla Cancel key) cancels it only
  while the rename field owns focus (`UiPresetDialog.PresetInlineEditKey`,
  `UiPresetDialog.InlineEditKey(keyDown, focused, acceptKey, cancelKey)`,
  `UiPresetDialog.CancelKeyCancelsInlineEdit(editing, focused)`,
  `Dialog_ZoneManager.IsInlineRenameFocused`/`HandleInlineRenameShortcut`/`CancelInlineRename`/
  `ResolveInlineRenameArea`); Enter/KeypadEnter commits the rename and consumes the event so the
  parent window does not accept/close (`OnAcceptKeyPressed` override), Esc cancels the rename;
  when the field has lost focus Esc keeps the window's normal
  cancel behavior and the field tooltip `OrderedWork.Zone.Manager.RenameKeysTip` reads
  `Enter saves the rename; Esc cancels it.` (EN/ES/ES-LatAm). `UiSearchField.ShouldHandleCancel`
  makes the search field yield Esc whenever another named control (the rename field) owns
  keyboard focus, so clearing the search no longer cancels the rename. Zone permissions are
  kind-based (`ZonePolicyRules.CanRenameZone`,
  `CanDeleteZone`, `CanColorZone`, `CanUseAreaActions`): allowed areas allow rename, color,
  delete, expand, reduce and invert; Home allows only expand, reduce and invert (it cannot
  be renamed, deleted or recolored). Vanilla allowed areas such as `Area 1` need no
  promotion: every allowed area is a first-class zone; Delete is available only for allowed
  areas; Home names are reserved.
- `Color` and a click on the row swatch both open `Dialog_ZoneColorPicker`, a
  `Dialog_ColorPickerBase` subclass with the vanilla HSV wheel and the 8-color palette
  (`ZoneColorUi.PaletteColors` from `ZonePolicyRules.ColorPalette`, no darklight or
  temperature bar). The picker starts from the live `area.Color` and saving writes
  `ZoneAssignmentService.SetAreaColor` (`Area_Allowed.SetColor`) directly, so colors stay
  bidirectional with vanilla area editing (`Dialog_ManageAreas`). The panel row, the zone
  column cell and every preview always read the live `area.Color` (never a stored
  definition color). Home is never recolorable (`CanColorZone`).
- `Expand`/`Reduce` do not close the window: they select the vanilla area designators for
  the zone's area when `CanUseAreaActions` is true (allowed or Home area on the current map
  by reference or `uniqueID`). Allowed areas set the public
  `Designator_AreaAllowed.selectedArea` directly and create
  `Designator_AreaAllowedExpand`/`Designator_AreaAllowedClear`; Home clears `selectedArea`
  and creates `Designator_AreaHomeExpand`/`Designator_AreaHomeClear`. The window verifies
  `Find.DesignatorManager.SelectedDesignator` by reference, minimizes to the 440x96 status
  bar and restores the saved rect when the pooled designator ends (right-click or Esc ends
  the designator). `Invert` also requires the current map (`TryInvertArea`), calls
  `Area.Invert()` and `MarkForDraw()` for allowed or Home areas, and keeps the window open
  with refreshed area data. Disabled states explain themselves through tooltips (no
  selection, missing area, not the current map).
- `Delete` opens `Dialog_ZoneDeleteConfirm` (same file) which lists affected pawns, lets the
  player reassign them to `Unrestricted` or another zone, and runs `DeleteAreaSafe` before
  deleting the actual `Area` (`Area.Delete`); `DeleteAreaSafe` requires an `Area_Allowed` and
  no definition store is touched. With zero affected pawns the reassign selector stays
  visible but disabled (`ZonePolicyRules.CanReassignOnDelete`, round 35 S32) with the
  `OrderedWork.Zone.ReassignDisabledTip` tooltip.
- Global zone data: `ZoneDefinitionStore` is retired to a read-only legacy cache
  (`Config/OrderedWork/zones/*.json`, `AtomicJsonRecordStore`, schema 1, fields `Key`,
  `Label`, `ColorHex`, `ModifiedUtc`; 250-tick `LoadCached` cache). Nothing writes new
  definitions; the store only feeds `LegacyKeyToNameMap()` for schema 1/2 safe-zone and
  per-pawn `zoneKey` migration. Live map areas are the only zone identity.

## Safe zone assigner (Phase B)

- Stored list (Round 34 S27, Round 35 S34): the safe-zone list lives in the save's
  `OrderedWorkGameComponent` (`safeZoneNames` list plus `safeZoneNamesInitialized` flag,
  scribed with `Scribe_Collections`/`Scribe_Values`), not in a shared file, so different
  saves no longer share the list; `SafeZoneStore` reads and writes only that component. It
  holds one ordered list of up to 5 logical zone names, normalized on load and save (trimmed,
  deduped case-insensitively, capped at 5, first casing/order kept, `home`/`Home`
  canonicalized to `Home`; `SafeZoneRules.NormalizeNames`) with an in-memory
  `SafeZoneStore.Version` that increments on `SaveNames` and migration. The legacy shared
  file `Config/OrderedWork/safe-zones.json` (schema 3 `Names[]`, schema 2 `Maps[] { MapName,
  Entries[] }`, schema 1 `Entries[]` keys) is read-only: `SafeZoneStore.EnsureInitialized`
  reads it once per save while `safeZoneNamesInitialized` is false and copies the resolved
  names into the component (`SafeZoneRules.ResolveSavedNames`; legacy schemas migrate through
  `SafeZoneRules.MigrateLegacyNames`/`MigrateMapLists` with
  `ZoneDefinitionStore.LegacyKeyToNameMap`, legacy definition key → label, `home` → `Home`,
  unknown key kept as-is), then sets the flag so the migration never repeats and later saves
  never see another save's names. An unset list resolves to the default `[Home]`
  (`SafeZoneRules.EffectiveNames`/`DefaultNames`, `SafeZoneStore.CopyEffectiveNames`); an
  explicit stored empty list stays empty. `SafeZoneStore.RenameName` follows an area rename
  and writes only when the old name was stored. Names are resolved on the current map by
  trimmed case-insensitive area label (`SafeZoneRules.MatchesAreaName`,
  `ZoneAssignmentService.ResolveSafeZoneArea`; the reserved Home name/key also matches the
  map's `Area_Home`); technical vanilla areas are never offered or resolved.
- Round 39 layers (per save): the global default list (`safeZoneNames`) and default enabled
  (`safeZoneDefaultEnabled`, `safeZoneDefaultEnabledInitialized` seeded once from the legacy
  `OrderedWorkSettings.safeZonesEnabled`) live in `OrderedWorkGameComponent`, together with the
  source-map choice `safeZoneSourceMapUniqueId` (round 40: default `SafeZoneRules.UnsetMapUniqueId`
  = -1 = automatic; map id 0 is a valid source map) and optional per-map
  `safeZoneMapOverrides` (`SafeZoneMapOverride { mapUniqueId, names, enabledDefault }`). The
  source map is the map presented as the global default reference for this save (any inheriting
  map can edit that default since Round 42); resolution
  (`SafeZoneRules.ResolveSourceMapUniqueId`, `SafeZoneService.ResolveSourceMap`) keeps the
  stored map when it is still accessible, else prefers the first available settlement or
  player-home map, then the first available map, else -1 (`Find.Maps`, `map.IsPlayerHome`,
  `map.Parent is Settlement`, `map.uniqueID`; no canonical first-map API). A fallback is marked
  with a warning icon in the compact source picker and `SourceMapFallbackTip`; the stored choice
  is not lost. `SafeZoneStore.EnableMapOverride`/`DisableMapOverride` copies the inherited
  effective list and enabled default into an editable map block; disabling returns to inherit.
  Round 42 S58 uniform inheritance: `SafeZoneRules.ResolveEditScope(isUniqueMap, isSourceMap)`
  returns `GlobalDefault` whenever the map is the source map or has no active override, and
  `MapOverride` only when an override is active; `ResolveEnabledSwitchScope` delegates to it.
  `SafeZoneStore.PrepareMapEdit(mapUniqueId)` resolves that scope and never creates an override
  (Round 41 auto-isolation/`EditAutoIsolatesMap` removed), so an inheriting non-source map edits
  the global default affecting every inheriting map, while an active override isolates its
  map's list and enabled default. `InheritedReadOnly` only means no map is selected.
  Round 40: the source map cannot use or keep an override —
  `SafeZoneStore.FindMapOverride` ignores a source-map block,
  `EnableMapOverride`/`SaveMapOverride`/`EnsureInitialized` clear it, `SaveSourceMapUniqueId`
  clears the override on the old resolved source, the newly chosen map and the new resolved
  source, and resolution ignores it (`UseMapOverride`/`MapEffectiveNames(..., isSourceMap)`/
  `IsEnabled(..., isSourceMap)`). Round 43 unifies the scope control and source picker into one
  scope/source control: `SafeZoneRules.ResolveScopeControlState(hasMap, hasMapOverride, isSourceMap)`
  returns `Unavailable` (no map), `Inherits` (no active override, including the source map) or
  `Override` (active non-source map override), and `ScopeControlLabel` shows the source map name
  while inheriting, `Own for this map` (`ScopeOverride`) while overriding (never the source name),
  or `No map` (`ScopeUnavailable`) without a map. Round 44 replaces the FloatMenu with the
  standard `Dialog_SafeZoneScopePicker` (draggable, non-resizable, action rows over an optional
  scrollable map list). `SafeZoneRules.BuildScopeMenuEntries` takes no current-map-override flag
  and yields the override toggle (`CanToggleMapOverride`; source map cannot enable one), source-heir
  choices only while inheriting (`ShouldShowSourceMapOptions`, ordered by `OrderSourceMapCandidates`
  with home/settlement maps first and the current source marked selected), then `Reset
  everything` (`SafeZoneService.ResetAllOverrides`/`ResetEverything`), `Reset all pawn
  overrides` (`ResetAllPawnOverrides`), `Reset pawn overrides on this map`
  (`SafeZoneRules.SafeZoneScopeMenuEntryKind.ResetPawnOverridesOnMap` /
  `SafeZoneService.ResetAllPawnOverridesOnMap`, round 46: only included when a map is selected
  and enabled when `SafeZoneService.HasPawnOverridesOnMap(mapId)` finds a per-map safe-zone
  override or normal-zone override for any pawn on that map) and `Reset all map overrides`
  (`ResetAllMapOverrides`), each enabled only when its layer has overrides (all = map or pawn;
  pawns = pawn; maps = map; map pawns = per-pawn entry/override for that map).
  `BuildScopeMenuEntries` takes optional `includeMapPawnReset`/`hasMapPawnOverrides` arguments
  (default false keeps the previous order). `ResetCurrentMapOverride` and its menu action were
  removed because disabling the override returns the map to inherit. Each reset action is
  two-phase inside the picker (`armedReset`/`armedUntil`, 5 s; keys `SafeZonesResetAll*`,
  `SafeZonesResetPawns*`, `SafeZonesResetPawnMap*`, `SafeZonesResetMaps*`, `SafeZonesResetDone`;
  picker keys `ScopePickerTitle`/`ScopePickerInheritFrom`/`ScopePickerMapTip`/
  `ScopePickerResetTip`). The
  enable switch (`Safe zones: On/Off`) writes the active map override's `enabledDefault` through
  `PrepareMapEdit` or the global default (`SafeZoneStore.SaveDefaultEnabled`, not the legacy
  ModSettings field) through `ResolveEnabledSwitchScope`; tooltips `SafeZonesSwitchTip`/
  `SafeZonesSwitchTipMap` name the scope and map. Round 43 splits the override check into
  `HasAnyMapOverrides`/`HasAnyPawnOverrides` (Round 45 removed the combined `HasAnyOverrides`),
  `HasPawnOverridesOnMap` and `ResetAllMapOverrides` clears all valid map blocks; Round 46
  `ResetAllPawnOverridesOnMap(mapId)` / `ResetPawnOverridesOnMap(pawn, mapId)` clear only that
  map's per-pawn safe-zone entry and normal-zone override and refresh live restrictions for
  pawns on that map; all resets also clear normal-zone per-map overrides and apply the
  effective normal zone.
- Per-pawn override: `PawnWorkOrder.safeZoneMode` (`Inherit` default / `Own`) and
  `safeZoneKeys` (max 5 normalized zone names, additive Scribe fields) remain the legacy
  pawn-wide fallback and migration source. Round 39 adds the additive per-map
  `PawnWorkOrder.safeZoneMapLists` (`PawnSafeZoneList { mapUniqueId, names, enabledOverride }`,
  `LookMode.Deep`, normalized per map by `PolicyValidation.NormalizeSafeZoneMapLists`, which
  drops only `< 0` map ids and normalizes `enabledOverride`; presence of the entry = `Own`
  for that map). Legacy `safeZoneMode`/`safeZoneKeys` migrate once into entries for currently
  loaded maps (`SafeZoneStore.MigrateLegacyPawnLists`, `SafeZoneRules.ShouldMigrateLegacyPawnList`)
  and clear the legacy fields, remaining as fallback when no map exists. Round 46:
  `SafeZoneStore.MigrateLegacyPawnEnabledOverrides` migrates legacy pawn-wide
  `safeZoneEnabledOverride` into per-loaded-map entries (creating an entry copying the
  effective map list when missing; never overwriting an explicit per-map enable) and clears
  the legacy field, remaining fallback when no map entry exists. Enabling Own for a map
  copies the inherited effective map list (`SafeZoneRules.CopyNamesForOverride`); Inherit
  removes that map entry and clears legacy fallback (`DisablePawnMapOverride`, also clearing
  the legacy fields so they cannot resurface). Effective names = pawn-map Own ?? legacy
  pawn-wide Own ?? present map override ?? global default (`SafeZoneRules.EffectiveNames`
  overload). Policy schema is now 7 (`PawnWorkOrder.CurrentPolicySchemaVersion`); schema 6
  records normalize per-map entries; schema 5 records migrate `safeZoneKeys` from legacy
  definition keys to zone names once and normalize through
  `PolicyValidation.NormalizeSafeZoneNames`. The additive scribed
  `PawnWorkOrder.safeZoneEnabledOverride` (`SafeZoneEnabledOverride` enum `Inherit` default /
  `On` / `Off`, normalized by `SafeZoneRules.NormalizeEnabledOverride`) and the per-map
  `PawnSafeZoneList.enabledOverride` resolve effective enabled through
  `SafeZoneRules.EffectivePawnEnabled`: a per-map entry's enable override wins (Inherit
  follows the effective map enabled: map override `enabledDefault` when active, else global
  default; the source map ignores a stale map override), and only when no per-map entry
  exists does legacy pawn-wide `safeZoneEnabledOverride` apply; explicit `On` still works
  with the inherited default off. Only explicit resets clear overrides
  (`ShouldResetOverrideForApplyToAll`). Store helpers (round 46): `CopyPawnMapOverride`,
  `DisablePawnMapOverride`, `SavePawnMapEnabled`, `CopyEffectivePawnEnabled`,
  `ResolvePawnMapEnabledOverride`, `HasPawnMapOverride`, `AddPawnMapName`, `RemovePawnMapName`,
  `ClearPawnSafeZoneOverrides`, `ClearPawnSafeZoneOverrideForMap`; `SafeZoneRules` adds
  `EffectivePawnEnabled`, `EnabledOverrideFor`, `ResolveLegacyPawnEnabledOverride`,
  `ShouldMigrateLegacyPawnEnabled`.
- Weights: `OrderedWorkSettings.safeZoneDangerWeight` 40, `safeZoneTemperatureWeight` 25,
  `safeZoneEnvironmentWeight` 15, `safeZoneDistanceWeight` 20 and (round 36 S40)
  `safeZoneComfortWeight` 15 (`SafeZoneWeights.DefaultComfort`), each clamped 0..100 by
  `SafeZoneWeights.Clamp`/`Clamped(danger, temperature, environment, distance, comfort)` and
  read through `OrderedWorkSettings.CurrentSafeZoneWeights`. `SafeZoneWeights.Total` is now
  `BaseTotal` (danger + temperature + environment + distance) plus comfort = 115 by default;
  the legacy four-component `WeightedScore(danger, temperature, environment, distance, ...)`
  overload keeps dividing by `BaseTotal` so callers without comfort input keep their scores.
- Pure rules (`SafeZoneRules`): normalized 0..1 component scores, `WeightedScore` divided by
  the weight total (all-zero weights return the external bonus), `IsSafe` = score ≥ 0.5 and
  danger ≥ 0.5 and never true for a candidate with `EnemyInside`, `Select` keeps a safe
  current zone, otherwise picks the highest score and falls back to `BestScore` or
  `KeepCurrent` (`SafeZoneFallbackPolicy`). Round 36 S40 adds `Comfort`/`Food`/`EnemyInside`
  to `SafeZoneCandidate`: the five-component `WeightedScore(..., comfort, weights,
  externalBonus, enemyInside)` divides by the full total (115 by default) and multiplies the
  score by `EnemyInsideScoreMultiplier` 0.25 when an enemy is inside the area.
  `ComfortScore(cells, buildings, items, food, beds)` = 0.30 × cells/120 + 0.25 ×
  buildings/12 + 0.15 × items/24 + 0.20 × `FoodScore(food, 24)` + 0.10 × beds/6 (each term
  clamped 0..1, monotonic in every count; `DefaultAreaCapacity` 120, `DefaultBuildingCapacity`
  12, `DefaultItemCapacity` 24, `DefaultFoodCapacity` 24, `DefaultBedCapacity` 6). `Select`
  breaks an equal score (`ScoreTieEpsilon` 0.0001) by higher Food, then higher Comfort, then
  list order (round 37 S43 changed the order to Food first). Round 36 S39 adds calm/memory rules: `IsCalmTransition(initialized,
  previousThreatPresent, currentThreatPresent)` (falling edge only),
  `ShouldRememberPreviousArea(hasMemory)` (first assignment only),
  `ShouldRestoreRememberedArea(hasMemory, threatPresent)` (calm only) and
  `ResolveRestoreTarget(hadArea, areaResolved)` returning `SafeZoneRestoreTarget`
  `Area`/`Unrestricted`/`MissingArea`. `CanAutoAssign` requires an undrafted, spawned,
  non-prisoner, non-world free colonist and ignores mental/downed/incapable flags (Round 39:
  they still receive the area). `SafeZoneDecision`
  reports `CurrentMatched`/`CurrentSafe`, and `ShouldAssign`
  requires a genuine threat need for every automatic case: with no candidate list or no threat
  need it returns false; a matched safe current zone is a no-op; a matched unsafe current
  zone falls back only when a real threat need exists (`SafeZoneService.ThreatPresent` from
  the fresh threat snapshot, or an explicit `SafeZoneApi.ApplySafeZone` call passing
  `explicitApply`), and a pawn with no current safe-zone match only enters a safe zone with
  that same threat need, so calm periodic/load checks never reassign pawns in bulk.
  Round 37/38 switch and draft rules: `IsEnabled(masterEnabled, pawnEnabled = true)` (combined
  master and already-resolved pawn flag), `NormalizeEnabledOverride`,
  `IsEnabled(globalDefault, pawnOverride)`, `ShouldResetOverrideForApplyToAll`,
  `ShouldRestoreForDraft(masterEnabled, drafted, hasMemory)`,
  `ShouldReactivateAfterDraft(masterEnabled, drafted, hasMemory, threatPresent)` and
  `ShouldClearMemoryAfterRestore(draftRestore)` (calm clears, draft restore keeps the memory).
  Name-list helpers: `NormalizeNames`/`EffectiveNames`/`DefaultNames`/`ContainsName`,
  `ToggleName` (present names removed, missing names appended up to the 5-zone cap, order and
  normalization preserved), `RenameName`, `MatchesAreaName`, `IsHomeKey`/`HomeName`/`HomeKey`,
  `MigrateLegacyNames`/`MigrateMapLists`/`ResolveLegacyName`. `ResolveEntryState(hasArea,
  cellCount)` returns `Ok`/`MissingZone` (no area with that name on this map)/`NoSpace`
  (area exists with zero cells). Round 39 adds `SafeZoneSourceMap`, `SafeZoneEditScope`
  (`InheritedReadOnly`/`GlobalDefault`/`MapOverride`), `ResolveSourceMapUniqueId`,
  `IsSourceMapFallback`, `ResolveEditScope`, `MapEffectiveNames`, layered
  `EffectiveNames`, `CopyNamesForOverride`, `ShouldMigrateLegacyPawnList`, layered
  `IsEnabled(globalDefault, hasMapOverride, mapEnabledDefault, pawnOverride)`, and clipboard
  types/helpers (`SafeZoneClipboardList`, `PawnZoneClipboardSnapshot`,
  `CopyClipboardBindings`, `CopyClipboardSafeLists`, `CopyClipboardSnapshot`). Round 40 adds
  `UnsetMapUniqueId` (-1; 0 is a valid map id, only `< 0` is dropped from map overrides,
  per-map pawn lists, memories and clipboard copies), `NormalizeSourceMapUniqueId(stored,
  migrateLegacyZero)` (legacy saves stored 0 as the unset sentinel; migrated once to -1 through
  the scribed `safeZoneSourceMapSentinelMigrated` flag), `UseMapOverride`,
  `AllowUniqueMapOverride`, `ResolveEnabledSwitchScope` and
  the cross-map candidate aggregation `AggregateZoneNames(sources, presentNames)`
  (`SafeZoneZoneSource` → `SafeZoneZoneName`: trimmed case-insensitive dedupe, `Home`
  canonical, first non-empty label kept, `MapLabels` deduped in order, present/blank names
  skipped). Round 43 adds `SafeZoneScopeControlState` (`Unavailable`/`Inherits`/`Override`),
  `SafeZoneScopeMenuEntryKind` (`ToggleOverride`/`SelectSourceMap`/`ResetAllOverrides`/
  `ResetAllPawnOverrides`/`ResetAllMapOverrides`; round 44 removed `ResetCurrentMapOverride`/
  `ResetPawnAndMapOverrides`; round 46 adds `ResetPawnOverridesOnMap`/`ResetPawnMapOverride`),
  `SafeZoneScopeMenuEntry`, `ResolveScopeControlState`,
  `ScopeControlLabel`, `ShouldShowSourceMapOptions`, `OrderSourceMapCandidates` (also reused by
  `ResolveSourceMapUniqueId`) and `BuildScopeMenuEntries` (round 44 drops the
  `hasCurrentMapOverride` argument and enables each reset from its own layer). Round 45 removes
  the dead helpers `SelectKey`, `ShouldSkipDraft`, `SourceMapPriority`,
  `ShouldClearMapOverrideForSource` and the unused `DefaultComfortMin`/`DefaultComfortMax`
  constants. Round 46 adds normal-zone inheritance (`ResolveNormalZone`,
  `NormalZoneResolution`, `NormalZoneResolutionKind`, `NormalZoneAreaName`,
  `ClearNormalZoneOverride(s)`, `HasNormalZoneOverride(s)`/`HasNormalZoneOverrideForMap`),
  per-map enabled overrides (`EffectivePawnEnabled`, `EnabledOverrideFor`,
  `ResolveLegacyPawnEnabledOverride`, `ShouldMigrateLegacyPawnEnabled`), pawn scope menu
  entries (`BuildPawnScopeMenuEntries`) and per-map `SafeZoneClipboardList.EnabledOverride`.
- Service (`SafeZoneService`): candidate lists come from the resolved named areas of the
  current map (`SafeZoneRules.EffectiveNames` + `ZoneAssignmentService.ResolveSafeZoneArea`,
  names absent from the map skipped). `SafeZoneTrigger` kinds `Manual`, `Draft`/`Undraft`,
  `Threat`/`ThreatChanged`/`HostileChange`, `MapChange`/`MapChanged`, `Spawn`/`Spawned`,
  `Load`/`Loaded`, `Periodic`; public `SafeZoneTriggers.Notify(kind, map?)`. Threat
  snapshots are cached per map (`ConditionalWeakTable<Map, …>`). Round 35 S35 tightened
  `BuildThreatPoints` to live hostile enemy pawns and manhunter pawns only (weights 1.5/1.0;
  `SafeZoneRules.IsRealThreat` requires a spawned, non-dead pawn; map fires and non-pawn
  colony-hostile attack targets no longer count), invalidates the snapshot on every trigger
  (`HandleTrigger` → `InvalidateThreatSnapshot`, so a previous window's points never leak
  into calm periods), rebuilds stale snapshots through the TTL/tick sanity check
  (`SafeZoneRules.IsThreatSnapshotFresh`), and forces a rebuild on explicit apply
  (`EvaluateInternal(pawn, true)`/`ApplySafeZone`). Zone danger samples up to 16 cells and
  counts threats inside the area or within 12 cells.
  Temperature compares sampled cells with `GenTemperature.ComfortableTemperatureRange(pawn)`,
  environment blends roof (0.4), light (0.3) and standable terrain (0.3), and distance uses
  the nearest sampled cell. External rule bonuses are clamped to -1..1 through `SafeZoneApi`.
  `ShouldApply` (round 29, tightened in Round 32) only applies when `SafeZoneRules.ShouldAssign`
  allows it, using `ThreatPresent || explicitApply` so `SafeZoneApi.ApplySafeZone` still
  applies explicitly. Round 39 eligibility ignores mental state, downed and incapable flags:
  `CanAutoAssign`/`IsEligiblePawn` still reject non-free-colonist/prisoner, drafted,
  unspawned, no-map and world/caravan pawns, so mental/downed/incapable pawns still get the
  allowed area and head for the safe zone on recovery. Round 37/38/39 gating: `MasterEnabled`
  reads the per-save global default (`SafeZoneStore.CopyDefaultEnabled`, seeded once from
  `OrderedWorkSettings.safeZonesEnabled`) and `IsPawnEnabled(component, entry, mapUniqueId)`
  resolves `SafeZoneRules.IsEnabled(global, hasMapOverride, mapEnabledDefault,
  entry.safeZoneEnabledOverride)`. `HasAnyEnabledSource` combines the global default, any map
  override enabled and any explicit pawn `On`; `HasAnyMapOverrides`/`HasAnyPawnOverrides` also
  count map blocks and pawn per-map/legacy own lists. `HandleTrigger`
  skips everything (logging `trigger=… disabled=true reason=global_default`) only when no
  enabled source exists; otherwise it runs and each pawn with effective enabled false is skipped with
  `skip=disabled` (`SafeZoneEvaluation.Disabled = true`; `Evaluate`/`ApplySafeZone` no longer
  early-return on the switch, and explicit apply on a disabled pawn logs `skip=disabled
  source=explicit`). `SafeZoneService.ResetAllOverrides()`/`ResetEverything()` backs the Zone Manager reset
  action (clears map unique blocks, pawn per-map own lists, legacy own fields, pawn On/Off
  overrides and normal-zone per-map overrides, returning the cleared count); Round 43 splits the override check into
  `HasAnyMapOverrides()`/`HasAnyPawnOverrides()`; Round 44 removes `ResetCurrentMapOverride`,
  adds `ResetAllPawnOverrides()` (clears per-pawn own lists and explicit enable overrides) and
  shares `ResetPawnOverrides` with `ResetAllOverrides`, while `ResetAllMapOverrides()` clears
  all per-map override blocks; Round 45 removes the combined `HasAnyOverrides()`. Round 46
  adds `HasPawnOverridesOnMap(mapId)` (per-map safe-zone block or normal-zone override for any
  pawn), `ResetPawnOverridesOnMap(pawn, mapId)` (that pawn's safe-zone map entry + normal-zone
  override for the map, refreshing live when on that map), `ResetAllPawnOverridesOnMap(mapId)`
  (all pawns' map-scoped overrides, refreshing live on that map) and `ResetPawnOverrides(pawn)`
  (all maps for one pawn); all resets clear normal-zone per-map overrides too.
  `HasAnyEnabledSource` also counts per-map `PawnSafeZoneList.enabledOverride == On`. Draft restore runs before the eligibility check for an
  effectively enabled drafted pawn with a remembered area (`ShouldRestoreForDraft`):
  `RestorePawn(..., draftRestore: true)` restores the remembered area or unrestricted, keeps
  the memory, raises `SafeZoneChanged` with `Restored = true` and logs `trigger=… draft=true
  draft_restore=true … memoryKept=true`; on `Undraft` with a present threat
  `ShouldReactivateAfterDraft` logs `trigger=Undraft reactivate pawn=… remembered=…
  threatNeed=true` before the normal evaluation/apply. Logging runs only when
  `OrderedWorkLogCategory.SafeZone` (bit 128, included in `All`) is enabled in General →
  Diagnostics (`OrderedWork.Config.General.LogSafeZone`); `SafeZoneService` logs `[SafeZone]`
  trigger/evaluate/assign/skip details (pawn, trigger, source, current/target, selection/
  score/fallback/threat flags, eligibility state) plus Round 35 diagnostics: threat counts
  (`threatNeed`/`threats`/`hostile`/`manhunter`), cache age (`cacheTick`/`cacheAge`),
  configured weights (`weights`), candidate scores (`scores`) and the decision inputs, and a
  per-trigger summary (`pawns`/`eligible`/`assigned`/`restored`/`skipped`/`ineligible`/
  `threats`/`hostile`/`manhunter`/`snapshotTick`/`cacheAge`/`threatNeed`).
- Calm detonator and remembered area (round 36 S39): a per-map `MapThreatState`
  (`ConditionalWeakTable<Map, …>`, reset by `SafeZoneService.Reset`) tracks whether the map
  was initialized and whether the previous evaluation saw a threat. A falling edge
  (`SafeZoneRules.IsCalmTransition`) switches the effective trigger to the new
  `SafeZoneTrigger.Calm` (= 8) for that pass. Before the first safe-mode assignment for a
  pawn+map, `RememberPreviousArea` stores the pawn's current
  `playerSettings.AreaRestrictionInPawnCurrentMap` (or `hadArea = false` for unrestricted)
  in the additive `PawnWorkOrder.safeZoneRestore` list of `PawnSafeZoneMemory`
  `{ mapUniqueId, hadArea, areaId, areaUniqueId, areaLabel, threatSeen }` (Scribe key
  `safeZoneRestore`, normalized per map by `PolicyValidation.NormalizeSafeZoneMemories`);
  later assignments keep the original record. `threatSeen` is set while a threat is present,
  and only a memory with `threatSeen` restores when the map is calm
  (`SafeZoneRules.ShouldRestoreRememberedArea`), so an explicit calm
  `SafeZoneApi.ApplySafeZone` is not undone by the next periodic tick. `RestorePawn` writes
  the remembered area (`ZoneAssignmentService.ResolveRememberedArea` matches by area ID or
  unique load ID against the live map areas), or `null` (unrestricted) when there was no
  previous area or the remembered area is gone (`SafeZoneRules.ResolveRestoreTarget`), clears
  the memory, raises `SafeZoneChanged` with `Restored = true` and logs `restore from=… to=…
  hadArea=… rememberedArea=… missingArea=… changed=…`. Ineligible pawns keep their memory and
  log `restore_ineligible`; memories are pruned on dead/destroyed pawns
  (`OrderedWorkGameComponent`) and removed maps (`PruneSafeZoneMemories`). Vanilla area
  semantics are mirrored: `Area.Delete` → `AreaManager.Remove` →
  `NotifyEveryoneAreaRemoved` → `Pawn_PlayerSettings.Notify_AreaRemoved` clears the pawn's
  per-map allowed area, so `ZoneAssignmentService.DeleteAreaSafe` neutralizes any remembered
  record for the deleted area (`ClearSafeZoneMemoryForArea`, `hadArea = false`) instead of
  pointing at a dead area. Logs also add `threat_start`, assign `previous`/`remembered` and
  `calm` lines, and candidate scores now include `comfort`/`food`/`enemyInside`.
- Scoring inputs (round 36 S40): per area the service caches `AreaContentStats` inside the
  per-map threat snapshot (`GetAreaContentStats`): cells from `area.TrueCount`, then one pass
  over `map.listerThings.AllThings` (skipping pawns, destroyed things and things outside the
  area) counting buildings, beds (`Building_Bed`), ingestible stacks as food and other
  `ThingCategory.Item` stacks as items. `EnemyInside` is true when any threat point of the
  snapshot lies inside the area. The candidate carries `Comfort`, `Food` and `EnemyInside`
  into `SafeZoneCandidate`, and `SafeZoneRuleContext`/`SafeZoneApi` expose `Comfort`,
  `Food`, `EnemyInside`, `AreaSize`, `BuildingCount`, `ItemCount`, `FoodCount` and
  `BedCount`.
- Application writes `pawn.playerSettings.AreaRestrictionInPawnCurrentMap` only for eligible
  pawns and raises `SafeZoneApi.SafeZoneChanged` when the area actually changes. There is no
  per-frame work: `OrderedWorkGameComponent.GameComponentTick` calls `SafeZoneService.Tick()`
  every 250 ticks (which also detects map signature and draft changes), and `LoadedGame` /
  `StartedNewGame` reset the service and notify `Load` / `Spawn`.
- API (`SafeZoneApi`): `Evaluate(pawn, force)`, `ApplySafeZone(pawn)`, `EffectiveKeys(pawn)`,
  `RegisterRule` / `RegisterEvaluator` (both return an `IDisposable` subscription),
  `UnregisterRule`, `ClearRules` and the `SafeZoneChanged` event with
  `SafeZoneChangedEventArgs { Pawn, Map, OldKey, NewKey, Score, Fallback, Restored }`; rule
  and handler exceptions are logged once. `SafeZoneRuleContext` (round 36 S40) adds `Comfort`,
  `Food`, `EnemyInside`, `AreaSize`, `BuildingCount`, `ItemCount`, `FoodCount` and
  `BedCount` for external rules.
- UI: the Zone Manager **Safe zones** section lists the selected map's effective layer
  (`EnsureSafeZoneEntries` → `SafeZoneStore.CopyEffectiveMapNames`), sizes its height to the
  entry count (`ZoneManagerMetrics.SafeZoneSectionHeightFor`, max 5 rows: `Pad * 2 +
  SafeZoneHeaderHeight 22 + rows * (SafeZoneRowHeight 20 + SafeZoneRowGap 1)`). Round 42 S60
  replaces the Round 41 two-row control area with one header/control row (`SafeZoneHeaderHeight`
  22; `SafeZoneControlRows`/`SafeZoneControlsHeight` removed, and `SafeZoneAddHeight` removed
  in Round 45),
  allocated by `ZoneManagerRects.SafeZoneHeaderSlots` from `AllocateSafeZoneHeaderWidths`:
  title preferred width from `SafeZoneTitlePreferredWidth` (measured text + ellipsis slack,
  minimum `SafeZoneTitleMinWidth` 56), unified scope/source control preferred width from
  `SafeZoneScopePreferredWidth` (measured text + ellipsis slack + horizontal inset). Round 44
  width allocation (`SafeZoneHeaderWidths`): Add/switch keep their measured widths plus
  `UiSpacing.Pad * 3` and the optional warning; when title preferred + scope control preferred
  fit, the title keeps its full preferred width and the control absorbs any remainder; when the
  long control text needs room, the title shrinks (never below its minimum) until the control
  fits, and extra space then recovers the title up to preferred; when even minimum title +
  control preferred do not fit, the title stays at minimum and the control truncates. Round 45
  measures the title with the bold style (`WorkPanel.MeasureBoldWidth`, matching the
  `DrawBoldRowText` render) and the scope control with the normal row style
  (`WorkPanel.MeasureRowWidth`); the allocation semantics are unchanged. Optional 14 px fallback `!`
  warning only while inheriting (`SafeZoneWarningIconSize`, `SourceMapFallbackTip`), then
  `Add (n/5)` (`SafeZoneAdd`/`SafeZoneMax`/`SafeZoneAllAdded`/`SafeZoneAddTip`) and the
  always-interactive `Safe zones: On/Off` switch (`SafeZonesDefaultLabel`, scope tooltip
  `SafeZonesSwitchTip`/`SafeZonesSwitchTipMap`). Round 43: the control shows the source map name
  while inheriting or `Own for this map` (`ScopeOverride`) while overriding (selected border on
  override; tooltips `ScopeSourceTip`/`ScopeInheritTip`/`ScopeOverrideTip`, `SafeZoneScopeInherited`
  without a map); Round 44 clicking opens the standard `Dialog_SafeZoneScopePicker` (title
  `ScopePickerTitle`, map heading `ScopePickerInheritFrom`, map tooltip `ScopePickerMapTip`,
  reset tooltip `ScopePickerResetTip`; action rows for override toggle (`ScopeEnableOverride`/
  `ScopeDisableOverride`/`ScopeSourceOverrideDisabled`/`ScopeNoMapOption`), Reset everything,
  Reset all pawn overrides, Reset pawn overrides on this map (R46, enabled by
  `HasPawnOverridesOnMap`) and Reset all map overrides, each two-phase with the same option
  clicked again within 5 s; source-heir list only while inheriting). Round 46 rewords reset keys
  `SafeZonesResetAll*` (Reset everything), `SafeZonesResetPawns*` (Reset all pawn overrides),
  adds `SafeZonesResetPawnMap*` and removes dead `SafeZonesResetCurrent*`; old
  `ScopeOriginal`/`ScopeOriginalTip`/`SourceMapTip`/`SafeZonesApplyAll*` keys are removed. Map-row widths use
  `MapRowFollowWidth`/`MapRowMapButtonWidth` so the follow switch keeps its full measured label
  while the map selector keeps `MapSelectorMinWidth` 120, and the header constants
  `SafeZoneAddMaxRatio` 0.24 / `SafeZoneSwitchMaxRatio` 0.36 bound Add (max 110) and switch
  (max 160). `Add` and the switch save through `SafeZoneStore.PrepareMapEdit(mapId)`: an
  inheriting map (including the source map) writes the global default (`SaveNames`/
  `SaveDefaultEnabled`), while only a map with an active override writes `SaveMapOverride`;
  there is no auto-isolation. Each 20 px row is hover-only with a single label across the full
  padded width (`SafeZoneRowLabelRect`) and a default border when the named zone resolves to an
  area on the current map or a red `UiColors.SafeZoneInvalid` border when it is missing there;
  the tooltip names the missing zone (`SafeZoneStateMissingZone`) and hovering previews the
  resolved area on the map through `Area.MarkForDraw`. Round 43 removes the hover `×` remove
  control (with dead `SafeZoneRemoveTip`/`SafeZoneRemoveButtonSize`/`SafeZoneRowRemoveSize`/
  `SafeZoneRowLabelWidth`/`SafeZoneRowRemoveRect` metrics) from both Zone Manager and Details Own
  rows; right-click removal remains and double-click no longer removes. Round 44 keeps
  right-click-only removal and allocates the title/scope-control widths dynamically (Round 45 measures the title bold so the allocation matches the render). Rows reorder through the shared `UiDragState("safe-zone")`/`UiDragGhost` body-gap ghost with the dragged row label and tooltip (`UiDragState.DragThreshold`); hovering or dragging a row blocks parent window dragging
  (`blockWindowDrag`, `draggable = !blockWindowDrag`). Round 41 S52: `Add (n/5)` opens the
  standard `Dialog_SafeZoneCandidatePicker` instead of a FloatMenu, listing the safe-zone
  candidates of every loaded map (`SafeZoneCandidates` → `SafeZoneRules.AggregateZoneNames`,
  round 40: one row per unique zone name, Home plus allowed areas, deduped by trimmed
  case-insensitive name, `Home` canonical, names already present filtered out; technical
  vanilla areas are never offered). The picker follows the shared picker standard (search,
  Up/Down, Enter, hover/zebra rows, no initial selection, draggable, non-resizable, 10 rows
  with scroll; `Title`/`SearchTip`/`MapsTip` keys `SafeZoneCandidatePickerTitle`,
  `SafeZoneCandidateSearchTip`, `SafeZoneCandidateMapsTip`) with 44 px two-line rows drawn by
  `UiPresetDialog.DrawPickerRowTwoLine`: zone name (`SafeZoneRules.CandidateRowLabel`, label
  falling back to name) over the map labels containing it (`CandidateMapsDetail`), and a
  tooltip wrapping the maps three per row (`CandidateMapsTooltip`/`CandidateTooltip`); search
  matches label, stored name or any map label (`CandidateMatchesSearch`). The removed
  `Zone.SafeZoneCandidateWithMaps` / `FormatSafeZoneCandidateLabel` were replaced by these
  rules. Both the Zone Manager `Add (n/5)` and the Details Own `Add (n/5)` open this picker.
  The section cache refreshes on store-version changes and map
  switches. Its tooltip shows the stored name and state detail
  (`SafeZoneStateOk`/`SafeZoneStateMissingZone`/`SafeZoneStateNoSpace`).
  The Details Zone tab no longer shows `Open Zone Manager`: the Safe zones header is the
  bold title only, the scope row `Inherit`/`Own` plus `Add (n/5)` when Own opens
  `Dialog_PawnZoneScopePicker` (override toggle + two-phase map-scoped pawn reset), Inherit
  shows the map's effective names and `Inherited: On/Off` read-only inline, and Own shows the
  own label-only list rows (shared body-gap ghost reorder, right-click remove, `Add (n/5)`) plus
  the `Safe zones: On/Off` switch for the per-map enable override. The left Zone column has
  the `Clipboard` button plus the two-phase `Reset overrides` button (full pawn reset) and
  the state selector (`Principal`/`Own override`/`Inherited`), with normal-zone per-map
  inheritance from the resolved principal/source map by area name and per-map override
  bindings (right-click returns an override to inherit; assigning on the principal map edits
  the principal base). Paste keeps `safeZoneRestore` memory and applies the effective normal
  zone live; `Reset overrides` clears all of this pawn's normal-zone per-map overrides
  (keeping the principal base), safe-zone per-map lists/enabled states and legacy fields.
  Round 46 normal-zone rules: `SafeZoneRules.ResolveNormalZone` (`NormalZoneResolutionKind`
  `None`/`Principal`/`Override`/`Inherited`), `NormalZoneAreaName`,
  `ClearNormalZoneOverride(s)`, `HasNormalZoneOverride(s)`/`HasNormalZoneOverrideForMap`,
  `ZoneAssignmentService.ResolveEffectiveNormalZone`/`ResolveEffectiveNormalArea`/
  `ApplyEffectiveNormalZone` (skips safe-memory pawns unless forced)/
  `RefreshEffectiveNormalZones` (also called on safe-zone triggers, assignment, safe delete,
  resets and clipboard paste); `ZonePolicyRules.UpsertBinding` now treats map id 0 as valid
  (`mapUniqueId >= 0`, only negative unset). Mod Settings → General → **Safe zones** holds the
  bound checkbox `Enable safe zones (global default)` (reads/writes the per-save
  `safeZoneDefaultEnabled` through `SafeZoneStore`, seeded once from the legacy
  `safeZonesEnabled` setting, notifies the service on change) and the five weight sliders
  (danger, temperature, environment, comfort and distance).
- Pure test coverage: `TestSafeZoneWeights`, `TestSafeZoneWeightedScore`,
  `TestSafeZoneScoreHelpers`, `TestSafeZoneSelectionKeepsSafeCurrent`,
  `TestSafeZoneSelectionBestAndTieBreak`, `TestSafeZoneSelectionFallback`,
  `TestSafeZoneGuards`, `TestSafeZoneEffectiveList`, `TestSafeZoneKeyNormalization` (suite 222
  at `e666693`), plus round 29 `TestSafeZoneMapStorage`, `TestSafeZoneEntryState`,
  `TestSafeZoneAssignmentDecision` and `TestSafeZoneSelectionStableAfterSwitch` (suite 229 at
  `bc9dcd4`), plus Round 31 `TestZoneTechnicalFilter`, `TestWorkControlZoneColumnDefault` and
  `TestSafeZoneHomeDefault` (suite 234 at `425ef4a`), plus Round 32 `TestZonePermissions`,
  `TestZoneEmptyState`, `TestSafeZoneToggle` and `TestSafeZoneLogCategory` and Round 33
  `TestWorkControlZoneColumnPaintRowHit`/`TestWorkControlZonePaintTraversal` and
  `TestZonePickerSearch` (suite 241 at `60c22ed`), plus Round 34 `TestZoneLegacyBindingLabel`,
  `TestZoneAreaList`, `TestZoneAreaLabelRules`, `TestZoneColorSourceLive`,
  `TestSafeZoneNameResolution`, `TestSafeZoneRenameName` and `TestZonePickerSelection`
  (suite 246 at `f06e2cb`), plus Round 35 `TestZoneDefaultAreaName`,
  `TestZoneCreateAvailability`, `TestZoneDeleteReassignState`, `TestSafeZonePerSaveMigration`,
  `TestSafeZoneThreatRules` and `TestZonePickerWindowHeight` (suite 252 at `e5097ab`), plus
  Round 36 `TestSafeZoneComfortScore`, `TestSafeZoneComfortTieBreak`,
  `TestSafeZoneCalmRestoreRules` and `TestSafeZoneEnemyInsideRules` (suite 258 at
  `a490e1b`), plus Round 37 `TestSafeZoneMasterSwitch`, `TestSafeZoneDraftRestoreRules`
  and `TestMigratedPickerMetrics` (suite 261 at `5696f71`) and Round 38
  `TestSafeZoneEnabledOverrideRules`, `TestSafeZoneOverridePersistence` and
  `TestSafeZoneApplyToAllRule` (suite 264 at `da46410`), plus Round 39
  `TestSafeZoneSourceMapSelection`, `TestSafeZoneLayeredOverrides`,
  `TestSafeZoneLegacyPawnListMigration`, `TestSafeZoneEditScope`,
  `TestSafeZoneSourceMapFallback` and `TestPawnZoneClipboardSnapshot` (suite 270), plus Round
  40 `TestSafeZoneMapZeroSentinel`, `TestSafeZoneSourceMapOverrideRules`,
  `TestSafeZoneAggregatedCandidates` and `TestSafeZoneSwitchScopeRules` (suite 274), plus Round
  41 `TestSafeZoneCandidatePickerFormatting` and `TestZoneListSelectionToggle` (suite 276), plus
  Round 42 `TestSafeZoneHeaderLayoutMetrics` and `TestSafeZoneFollowMapView` (suite 278), plus
  Round 43 `TestSafeZoneScopeControlRules` and `TestSafeZoneScopeMenuEntries` with the updated
  `TestSafeZoneHeaderLayoutMetrics` (suite 280), plus Round 44 the picker-updated
  `TestSafeZoneScopeMenuEntries`, new `TestSafeZoneScopeResetOptionSet` and dynamic-width
  `TestSafeZoneHeaderLayoutMetrics` (suite 281), with
  `TestSafeZoneGuards` updated to allow mental/downed/incapable eligibility,
  `TestSafeZoneEditScope` updated for uniform inheritance (no auto-isolation) and
  `TestSafeZoneSwitchScopeRules`/`TestZoneManagerMetrics` updated, plus
  `TestSafeZoneEffectiveList`/`TestSafeZoneMapStorage` updated for per-map/layered rules
  (`TestSafeZoneSourceMapSelection`, `TestSafeZoneEditScope`, `TestSafeZoneSourceMapFallback`
  and `TestPawnZoneClipboardSnapshot` updated for the -1 sentinel in round 40) and
  `TestZoneDefinitionKeyAndColor`, `TestSafeZoneKeyNormalization`, `TestSafeZoneHomeDefault`,
  `TestSafeZoneEntryState` and `TestSafeZoneToggle` retained for names. Round 46 adds
  `TestZoneBindingMapZero`, `TestSafeZonePawnMapOverrideHierarchy`,
  `TestSafeZoneLegacyPawnEnabledMigration`, `TestNormalZoneInheritanceRules`,
  `TestNormalZoneResetAndScopeRules` and `TestPawnScopeMenuEntries`; `TestPawnZoneClipboardSnapshot`
  extended for per-map enable overrides; suite 287.

## Files

| Path | Role |
|---|---|
| `Source/OrderedWork.Core/HourFocusStack.cs` | Pure normalization, column partitioning, remaining list, `PaintPriority` (kept for pure tests)/`ErasePriority`, `MovePriority`/`AddPriority` and effective order |
| `Source/OrderedWork.Core/ScheduleRules.cs` | Pure 24-hour slot sanitize rules and `ScheduleHourColor`/`HourColor` gradient |
| `Source/Config/WorkFocusPreset.cs` | Portable 24-hour preset model (storage cap 8) |
| `Source/Config/WorkFocusPresetStore.cs` | Atomic JSON store |
| `Source/Services/HourFocusService.cs` | Hour-boundary runtime overlay clamped to the configured N |
| `Source/UI/Dialogs/Dialog_WorkControlDetails.Focus.cs` | Focus editor state, hour row, Focus header (bold title measured with `WorkPanel.MeasureBoldWidth`, hour arrows, `HH:00`, single `available/columns available slots` label), Priorities/Remaining module composition and actions column (`Add work` first) |
| `Source/UI/Dialogs/Dialog_WorkControlDetails.Focus.Rows.cs` | Priority rows (bold Priorities title measured with `WorkPanel.MeasureBoldWidth`) and remaining rows plus their tooltips |
| `Source/UI/Dialogs/Dialog_WorkControlDetails.Focus.Actions.cs` | Right-click erase (`EraseFocusPriority`), `MovePriority`/`AddPriority`, searchable picker over the pawn's work list, copy/paste hour for the Clipboard menu, two-phase clear |
| `Source/UI/Dialogs/ScheduleVisuals.cs` | Assignment labels/colors and current-hour bars; width-aware `ShortLabel(TimeAssignmentDef, float)` only (single-argument overload removed in round 25) |
| `Source/UI/Dialogs/Dialog_WorkControlDetails.Focus.Presets.cs` | Preset capture/apply |
| `Source/UI/Layout/UiPaintBrush.cs` | Shared paint gesture and brush palette (round 24: only the scheduler assignment brush uses them) |
| `Source/UI/Dialogs/Dialog_FocusPreset.cs` | Preset load/save dialog on the shared `UiPresetDialog` (measured compact size, title-safe frame, row hints, double-click/Enter/Esc, delete confirm bar, empty state) |
| `Source/UI/Dialogs/Dialog_ZoneManager.cs` | `Dialog_ZoneManager` window (map selector + session-only default-OFF `Follow map view` switch (`ShouldFollowMapView`/`CameraJumper.TryJump`), search+New with empty-text `Area N` default naming, zone actions above the live Home/player allowed-area list, layered Safe zones section with a single 22 px header/control row (`ZoneManagerRects.SafeZoneHeaderSlots`) allocated by `AllocateSafeZoneHeaderWidths` (`SafeZoneHeaderWidths`; title preferred/minimum, scope-control preferred and recovery; Round 45 feeds the title's bold `WorkPanel.MeasureBoldWidth` and the control's normal `WorkPanel.MeasureRowWidth` into the allocation), unified scope/source control (`ResolveScopeControlState`/`ScopeControlLabel`; click opens the standard `Dialog_SafeZoneScopePicker` with override toggle, source heirs only while inheriting, Reset everything / Reset all pawn overrides / Reset pawn overrides on this map / Reset all map overrides; current-map reset removed), fallback warning only while inheriting, `Add (n/5)` + `Safe zones: On/Off`; uniform inheritance (`PrepareMapEdit` no auto-isolate), right-click row removal with drag-ghost reorder, zone-list deselect (click selected row again / empty area / Esc) with null-selection-safe actions, auto-focused inline rename whose Enter consumes the event, action buttons, minimized designator bar), `Dialog_SafeZoneCandidatePicker` (R41 S52: standard picker, 44 px two-line candidate rows with wrapped map tooltip, search, Up/Down, Enter, hover/zebra, no initial selection, draggable, non-resizable, 10 rows + scroll), `Dialog_ZoneColorPicker`/`ZoneColorUi` (vanilla `Dialog_ColorPickerBase` subclass) and `Dialog_ZoneDeleteConfirm` (reassign selector disabled with zero affected pawns) |
| `Source/UI/Dialogs/Dialog_SafeZoneScopePicker.cs` | R44 S64/R46 safe-zone scope/source picker (`Window`, draggable, `resizeable = false`, title `ScopePickerTitle`, heading `ScopePickerInheritFrom`): action rows for override toggle (`ToggleOverride`, closes), Reset everything / Reset all pawn overrides / Reset pawn overrides on this map (R46 `ResetPawnOverridesOnMap`, when a map is selected) / Reset all map overrides (two-phase within 5 s with `armedReset`/`armedUntil`, `ScopePickerResetTip` and confirm labels), and only when inheriting a scrollable source-heir list (`UiPresetDialog.HandleListKeys` Up/Down, Enter, click selects a map and closes, current source marked) drawn with `UiPresetDialog.DrawPickerRow` (`UiScrollPane`, 10 rows then scroll) |
| `Source/UI/Dialogs/Dialog_PawnZoneScopePicker.cs` | R46 S70 pawn-scoped scope picker (`Window`, draggable, `resizeable = false`, title `PawnScopePickerTitle`): action rows for override toggle (`Use own override for this map` / `Disable override (inherit)`) and two-phase `Reset this pawn's overrides on this map` (`ResetPawnMapOverride`, 5 s confirm), no global/cross-pawn actions |
| `Source/UI/Dialogs/Dialog_SafeZoneCandidatePicker.cs` | R41 S52 safe-zone candidate picker on the shared picker standard: `UiPresetDialog.DrawFrame`, `UiSearchField`, `UiScrollPane` with a private owner, 44 px two-line rows from `UiPresetDialog.DrawPickerRowTwoLine`, wrapped map tooltip (`SafeZoneRules.CandidateTooltip`, 3 maps per row), `SafeZoneRules.CandidateMatchesSearch`, `selectedIndex = -1`, `draggable = true`, `resizeable = false`, 10 rows then scroll |
| `Source/UI/Dialogs/Dialog_WorkControlDetails.Zone.cs` | Pawn-only unified minimal Zone module (R46): left Zone column (bold `Zone` title measured with `WorkPanel.MeasureBoldWidth`, map selector, normal-zone state selector `Principal`/`Own override`/`Inherited`, click-menu assign/Unrestricted/Return to inherit, right-click return to inherit on override, `Clipboard` + two-phase `Reset overrides` full pawn reset, missing-area warning), right Safe zones column (bold header only, scope control `Inherit`/`Own` opening `Dialog_PawnZoneScopePicker`, `Add (n/5)` / `Dialog_SafeZoneCandidatePicker`, `Inherited: On/Off` read-only or `Safe zones: On/Off` per-map switch, read-only effective list or editable Own list with drag/right-click remove); no `Open Zone Manager` button |
| `Source/OrderedWork.Core/ZonePolicyRules.cs` | Pure zone rules: `CanCreateZoneArea`/`NextDefaultAreaName` (Area N default naming), `CanReassignOnDelete` (safe-delete selector disable), legacy `ZoneDefinition` (read only for migration), `ZoneAreaKind`/`ZoneAreaInfo` (`Allowed`/`Home`/`Technical`), `IsImportantArea`, `IsValidAreaLabel`, per-map `IsAreaLabelAvailable`, per-kind permissions (`CanRenameZone`/`CanDeleteZone`/`CanColorZone`/`CanUseAreaActions`), `ZoneListEntry` + `BuildZoneList`/`FindListEntry`/`AreaEntryKey`/`IsZoneEmpty` (live Home and player allowed areas only, technical excluded, sorted by label/unique id/area id, red only for existing zero-cell areas), color hex formatting, `ZoneColumnCell`/`ColumnCellForArea` helpers (live area label and color), `ZonePickerMatches`, `ZonePickerSelection`, `ResolveBindingZoneLabel`, area id/unique id/key matching, binding upsert (R46 treats map id 0 valid via `mapUniqueId >= 0`, only negative unset), effective target, bulk assign, used-by count, affected pawns and safe-delete reassignment |
| `Source/OrderedWork.Core/SafeZoneRules.cs` | Pure safe-zone evaluator: `SafeZoneMode`/`SafeZoneEnabledOverride`/`SafeZoneEntry`/`SafeZoneMapList` (legacy read-only migration shapes)/`SafeZoneEntryState`/`SafeZoneRestoreTarget`/`SafeZoneWeights`/`SafeZoneCandidate`/`SafeZoneDecision`, source-map and layering types/rules (`SafeZoneSourceMap`, `SafeZoneEditScope`, `ResolveSourceMapUniqueId`, `IsSourceMapFallback`, `ResolveEditScope`, `MapEffectiveNames`, layered `EffectiveNames`, `CopyNamesForOverride`, `ShouldMigrateLegacyPawnList`, layered `IsEnabled(globalDefault, hasMapOverride, mapEnabledDefault, pawnOverride)`, clipboard snapshot types/copy helpers; round 40: `UnsetMapUniqueId`, `NormalizeSourceMapUniqueId`, `UseMapOverride`, `AllowUniqueMapOverride`, `ResolveEnabledSwitchScope`, `SafeZoneZoneSource`/`SafeZoneZoneName`/`AggregateZoneNames`, source-map-aware `MapEffectiveNames`/`IsEnabled` overloads; round 41: `CandidateRowLabel`, `CandidateMapsDetail`, `CandidateMapsTooltip`, `CandidateTooltip`, `CandidateMatchesSearch`; round 42: `ShouldFollowMapView`, `CanToggleMapOverride`; round 43: `SafeZoneScopeControlState`, `SafeZoneScopeMenuEntryKind`, `SafeZoneScopeMenuEntry`, `ResolveScopeControlState`, `ScopeControlLabel`, `ShouldShowSourceMapOptions`, `OrderSourceMapCandidates`; round 44: `BuildScopeMenuEntries` without the current-map-override flag and kinds `ResetAllOverrides`/`ResetAllPawnOverrides`/`ResetAllMapOverrides`; round 45: dead `SelectKey`/`ShouldSkipDraft`/`SourceMapPriority`/`ShouldClearMapOverrideForSource` and `DefaultComfortMin`/`DefaultComfortMax` removed), switch/override/draft rules (`IsEnabled`, `NormalizeEnabledOverride`, `ShouldResetOverrideForApplyToAll`, `ShouldRestoreForDraft`, `ShouldReactivateAfterDraft`, `ShouldClearMemoryAfterRestore`), eligibility (`CanAutoAssign` keeps mental/downed/incapable pawns eligible while rejecting prisoner/drafted/unspawned/no-map/world), name normalization (max 5, `Home` canonical), `EffectiveNames`/`DefaultNames`/`ContainsName`/`ToggleName`/`RenameName`/`MatchesAreaName`, legacy migrations (`MigrateLegacyNames`/`MigrateMapLists`/`ResolveLegacyName`), reserved `HomeKey`/`HomeName`/`IsHomeKey`, threat-gated `ShouldAssign`, weighted score (legacy 4-component overload over `BaseTotal` and the 5-component overload with comfort/enemy-inside penalty), safe threshold, selection with score → food → comfort → list-order tie-break and fallback, draft/map guards, `ResolveEntryState`, calm/memory rules (`IsCalmTransition`/`ShouldRememberPreviousArea`/`ShouldRestoreRememberedArea`/`ResolveRestoreTarget`), danger/temperature/distance/environment score helpers and `ComfortScore`/`FoodScore` |
| `Source/Config/ZoneDefinitionStore.cs` | Read-only legacy zone definition cache (`Config/OrderedWork/zones/<key>.json` via `AtomicJsonRecordStore`, 250-tick `LoadCached`); only `LegacyKeyToNameMap()` feeds schema 1/2 and `zoneKey` migration; nothing writes definitions |
| `Source/Config/SafeZoneStore.cs` | Per-save layered safe-zone store backed by `OrderedWorkGameComponent` (`safeZoneNames` global default list up to 5 names, `safeZoneDefaultEnabled` seeded once from `OrderedWorkSettings.safeZonesEnabled`, `safeZoneSourceMapUniqueId` with -1 unset and the one-time `safeZoneSourceMapSentinelMigrated` migration, `safeZoneMapOverrides` with source-map blocks ignored and cleared, map id 0 valid; normalized, explicit empty preserved, default Home via `CopyEffectiveNames`, `EnsureInitialized` one-time read-only migration of legacy `Config/OrderedWork/safe-zones.json` schemas 1/2/3, `Version`, `SaveNames`, `SaveDefaultEnabled`, `SaveSourceMapUniqueId`, `EnableMapOverride`/`DisableMapOverride`/`SaveMapOverride`, round 42 `PrepareMapEdit` (only resolves `ResolveEditScope`; never auto-creates an override), `CopyEffectiveMapNames`/`CopyEffectiveMapEnabled`, per-pawn `SetPawnMapMode`/`SavePawnMapNames`/`CopyEffectivePawnNames`/`MigrateLegacyPawnLists`/`MigrateLegacyPawnEnabledOverrides`/`CopyPawnMapOverride`/`DisablePawnMapOverride`/`SavePawnMapEnabled`/`CopyEffectivePawnEnabled`/`ResolvePawnMapEnabledOverride`/`HasPawnMapOverride`/`AddPawnMapName`/`RemovePawnMapName`/`ClearPawnSafeZoneOverrides`/`ClearPawnSafeZoneOverrideForMap`, `RenameName`) |
| `Source/Game/OrderedWorkGameComponent.cs` | Save-scoped `GameComponent`: per-pawn entries, dressing anchors, global safe-zone name list (`safeZoneNames` + `safeZoneNamesInitialized`), per-save default enabled (`safeZoneDefaultEnabled` + `safeZoneDefaultEnabledInitialized`), source map (`safeZoneSourceMapUniqueId`, default -1 = automatic, plus `safeZoneSourceMapSentinelMigrated` which migrates a legacy 0 sentinel to -1 once on load), per-map overrides (`safeZoneMapOverrides`); `EnsureInitialized` runs once on load/new game; clears `safeZoneRestore` of dead/destroyed pawns during prune |
| `Source/Game/PolicyModels.cs` | Per-pawn policy records including `PawnSafeZoneMemory` `{ mapUniqueId, hadArea, areaId, areaUniqueId, areaLabel, threatSeen }` (round 36 S39), `PawnSafeZoneList` `{ mapUniqueId, names, enabledOverride }` (round 39; R46 adds normalized `enabledOverride`), `SafeZoneMapOverride` `{ mapUniqueId, names, enabledDefault }` (round 39), and normalizers `NormalizeSafeZoneMemories`/`NormalizeSafeZoneMapLists`/`NormalizeSafeZoneMapOverrides` |
| `Source/Game/PawnWorkOrder.cs` | Per-pawn save record; round 36 S39 adds `safeZoneRestore` (`List<PawnSafeZoneMemory>`, `LookMode.Deep`); round 38 S46 adds `safeZoneEnabledOverride` (`SafeZoneEnabledOverride`, default `Inherit`, normalized on load); round 39 adds `safeZoneMapLists` (`List<PawnSafeZoneList>`, `LookMode.Deep`), R46 policy schema 7, and keeps legacy `safeZoneMode`/`safeZoneKeys` as fallback/migration |
| `Source/Services/ZoneAssignmentService.cs` | RimWorld zone adapter: live map areas only (Home + player allowed), `KindOf`/`IsImportantArea` filtering, `DescribeMapAreas`/`CollectMapAreas`/`DescribeArea`, area create/rename/delete (`TryCreateZoneArea`/`DefaultAreaName`/`RenameArea`/`DeleteAreaSafe`, per-map duplicate checks; round 36 S39 `DeleteAreaSafe` neutralizes any `safeZoneRestore` record for the deleted area through `ClearSafeZoneMemoryForArea`), live color (`SetAreaColor`/`ToColorHex`), `ResolveEntryArea`, `ResolveSafeZoneArea` (safe-zone names resolved by trimmed case-insensitive area label; Home name matches `Area_Home`), `ResolveRememberedArea` (live-only match by area ID or unique load ID; deleted area returns null), `SafeZoneCandidates(presentNames)` (round 40: aggregates Home and allowed areas of every loaded non-disposed map through `SafeZoneRules.AggregateZoneNames`), binding resolution `ResolveArea` (area id/unique id, zone name/legacy key, saved label), assign/bulk apply, `ResolveEffectiveNormalZone`/`ResolveEffectiveNormalArea`/`ApplyEffectiveNormalZone`/`RefreshEffectiveNormalZones` (R46 principal-map inheritance, per-map overrides, reset-to-inherit), `ApplyPawnZoneClipboard`, usages/labels, expand/reduce activation through `CanUseAreaActions` and public `Designator_AreaAllowed.selectedArea` (`TryActivateAreaDesignator(..., out designator)`) and `Area.Invert()` (`TryInvertArea`) |
| `Source/Services/SafeZoneService.cs` | Safe-zone assigner adapter: triggers (including `Calm = 8` from per-map `MapThreatState` falling-edge detection and `Draft`/`Undraft`), per-map threat snapshot built only from live hostile/manhunter pawns and invalidated on every trigger (`InvalidateThreatSnapshot`) with cached per-area `AreaContentStats`, candidate scoring from resolved named areas of the effective map list (comfort/food/enemy-inside), threat-gated `ShouldApply`/`ApplySafeZone` (explicit apply forces a rebuild), allowed-area application, eligibility keeping mental/downed/incapable pawns, calm restore of `safeZoneRestore` memory, Round 37-39 per-pawn/layered gating (`MasterEnabled` from per-save default, `IsPawnEnabled` via `SafeZoneStore.CopyEffectivePawnEnabled`, `HasAnyEnabledSource` including per-map On entries, `HasAnyMapOverrides`/`HasAnyPawnOverrides`/`HasPawnOverridesOnMap`, trigger skip `reason=global_default`, skip `disabled`, `ResetAllOverrides`/`ResetEverything`; round 45 removed the combined `HasAnyOverrides`), round 43 `HasAnyMapOverrides`/`HasAnyPawnOverrides`, round 44 `ResetAllPawnOverrides`/`ResetAllMapOverrides`/`ResetAllOverrides` (shared `ResetPawnOverrides`; `ResetCurrentMapOverride` removed), round 46 `ResetPawnOverrides(pawn)`, `ResetPawnOverridesOnMap(pawn, mapId)`, `ResetAllPawnOverridesOnMap(mapId)` (all clear normal-zone per-map overrides and refresh live effective normal zones; `HandleTrigger` calls `RefreshEffectiveNormalZones`), source-map resolution (`ResolveSourceMap`/`ResolveSourceMapUniqueId`), `EffectiveKeys`, draft restore (`draft_restore`, keeps memory) with undraft reactivation (`reactivate`), memory pruning, `OrderedWorkLogCategory.SafeZone` logging with trigger/threat counts/cache age/weights/scores/decision inputs plus `threat_start`/`calm`/`restore`/`reactivate`, 250-tick periodic tick |
| `Source/Services/SafeZoneApi.cs` | Public safe-zone API: `Evaluate`/`ApplySafeZone`/`EffectiveKeys`/`ResolveSourceMap`/`ResolveSourceMapUniqueId`/`RegisterRule`/`RegisterEvaluator`/`UnregisterRule`/`ClearRules` and the `SafeZoneChanged` event; round 36 S40 adds `Comfort`/`Food`/`EnemyInside`/`AreaSize`/`BuildingCount`/`ItemCount`/`FoodCount`/`BedCount` to the rule context and `Restored` to the event args |
| `Languages/<locale>/Keyed/OrderedWork.ScheduleFocus.xml` | UI strings |

## Storage

- Zone bindings: per-pawn `PawnWorkOrder.zones` in the colony save (one `PawnZoneBinding` per map, with the additive `zoneKey`; map id 0 is valid); live zone identity is the map's RimWorld areas (no new global zone definition files; the old `Config/OrderedWork/zones/*.json` files are read-only legacy data). Normal-zone resolution inherits the resolved principal/source map's zone by area name unless the target map has an explicit binding (the principal base on the source map, or a per-map override elsewhere; Unrestricted is an explicit override on non-principal maps). Safe zones are layered per save: `OrderedWorkGameComponent` stores the global default list (`safeZoneNames`/`safeZoneNamesInitialized`, up to 5 names; unset defaults to Home, explicit empty stays empty), the global default enabled (`safeZoneDefaultEnabled`/`safeZoneDefaultEnabledInitialized`, seeded once from `OrderedWorkSettings.safeZonesEnabled`), the source map (`safeZoneSourceMapUniqueId`, -1 = automatic, plus the scribed `safeZoneSourceMapSentinelMigrated` flag that migrates a legacy 0 sentinel to -1 once) and optional per-map blocks (`safeZoneMapOverrides`, never kept for the source map); the legacy shared `Config/OrderedWork/safe-zones.json` is read-only and migrated once into the save. Per-pawn overrides live in `PawnWorkOrder`: per-map `safeZoneMapLists` (`PawnSafeZoneList { mapUniqueId, names, enabledOverride }`, presence = Own override), legacy `safeZoneEnabledOverride` enum `Inherit`/`On`/`Off` (round 38 S46, read-only fallback/migration when no per-map entry), legacy `safeZoneMode`/`safeZoneKeys` kept as fallback/migration (policy schema 7), and remembered previous area `safeZoneRestore` (one `PawnSafeZoneMemory` per map, round 36 S39). The Details Zone `Clipboard` is session-only (`PawnZoneClipboard`) and never persisted. The Work Control quick zone column toggle is the scribed mod setting `workControlZoneColumn` (default true; older configs migrate to on; explicit off preserved).
- Focus presets: one JSON file per preset under `Config/OrderedWork/focus`.
- Save path: temp file, then `File.Replace`; existing files get `.bak`.
- Schema and normalization run on load and save.
- `focusPriorityColumns` lives in the mod settings (Scribe key `focusPriorityColumns`);
  loading clamps it to 1..8.
- Presets contain no pawn, map, colony or timetable data.
- Per-pawn focus lives in the save; it is not duplicated in JSON.

## Related documents

- `docs/explanation/schedule-focus.md` — rationale and boundaries.
- `docs/how-to/schedule-focus.md` — user workflow.
- `docs/reference/ui-layout-rules.md` — layout constraints.

> Migrated content: see the corresponding feature/operations doc; this reference is retained for lookup.
