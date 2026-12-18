---
title: schedule-focus
owner: TBD
sources:
  - docs/reference/schedule-focus.md
verified: 9ba4402
status: stale
---

# Schedule focus reference

Last reviewed: **2026-12-17** (rounds 22-26, zone phase 1, preset widening, Zone Manager Phase A and safe zone assigner Phase B).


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
| `ScheduleEditorView` | Schedule hours (`Horario`) module (`UiPanel`) on top of the Schedule tab mosaic; title, `Load`/`Save` and the assignment brush share one title row through `ScheduleTabMetrics.HoursTitleRow` (`ScheduleHoursTitleSlots`), measured 40-120 px label gutter (labels + `UiSpacing.EllipsisSlack`), flexible hour width, brush swatch 96..240 px wide, timetable drawing and current-hour bars; the inline paint hint label is gone (`OrderedWork.Schedule.Info` stays on the title tooltip) |
| `ScheduleVisuals` | assignment labels and colors, current-hour bars from `ScheduleRules.HourColor`; width-aware `ShortLabel(TimeAssignmentDef, float)` only (round 25 removed the single-argument `ShortLabel(TimeAssignmentDef)` overload) |
| `Dialog_WorkControlDetails.Schedule.cs` | Schedule tab mosaic: hours in its own `UiPanel` on top; Priorities and Remaining split below as two separate `UiPanel` modules (`UiFlex.Columns` 1.35:1); Zone in its own panel |
| `Dialog_WorkControlDetails.Zone.cs` | Pawn-only Zone module inside the Schedule mosaic: two `UiFlex.Columns` 1.15:1 columns — left **Zone** (map selector, per-pawn zone selector with right-click clear, `Apply to all pawns in map`, missing-area warning), right **Safe zones** (Inherit global / Own list override up to 5 zone keys) |
| `Dialog_ZoneManager.cs` | Dedicated `Dialog_ZoneManager` window (660x640, `UiPresetDialog.DrawFrame`) with map selector, search+`New`, searchable zone list, global `Safe zones` section, inline rename, color menu, delete and expand/reduce/invert rows, plus the safe-delete `Dialog_ZoneDeleteConfirm` modal |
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
- Left column **Zone** (`UiFlex.Columns` 1.15:1): bold `Zone` title with the tooltip that
  global zone management lives in the Zone Manager, map selector button, zone selector
  (color swatch plus area label, or `Unrestricted` when empty; left click opens a FloatMenu
  with `Clear restriction` and every assignable area; right click on the selector clears the
  restriction), the one-shot `Apply to all pawns in map` button and the missing-area warning
  (the saved reference is preserved). There is no `Unrestricted` button, list, search or
  create/rename/delete control here.
- Right column **Safe zones**: per-pawn safe-zone override (see Safe zone assigner below).
- `PawnZoneBinding` keeps `mapUniqueId`/`areaId`/`areaUniqueId`/`areaLabel`/`unrestricted`/
  `source` and adds the additive `zoneKey` (empty on legacy saves). `ResolveArea` prefers the
  saved binding: a non-empty `zoneKey` resolves through the global definition's label first,
  then the area `ID`/`GetUniqueLoadID()`, then the saved label as the last fallback.

## Zone Manager window

- `Dialog_ZoneManager` (`Source/UI/Dialogs/Dialog_ZoneManager.cs`, 660x640, title-safe
  `UiPresetDialog.DrawFrame`) opens from the Work Control top-bar **Zones** button
  (`OrderedWork.Zone.Open`/`OpenTip`, next to Equipment and still shown when the equipment
  system is disabled) and from the fourth action button **Zones** in the Details Equipment
  tab (preselecting the pawn's map).
- Layout, top to bottom: map row (`Map` label + map FloatMenu button), search row (search
  field + `New`), searchable zone list, global **Safe zones** section (148 px), action row
  (`Rename`, `Color`, `Delete`) and transform row (`Expand`, `Reduce`, `Invert`).
- Search + `New`: the search box doubles as the new-zone name and filters the list by label
  or key; `New` is enabled only when the trimmed text is a valid label, no definition or map
  area has that name and the map can hold another allowed area (`TryCreateZoneDefinition`,
  `CanCreate`); disabled tooltips name the reason and failures show a transient rejection
  message.
- Zone list rows show a color swatch, ellipsized label with tooltip, used-by pawn count
  (saved bindings plus live map restrictions) and hover/selected border; clicking a row only
  selects the zone (`Selecting never assigns it to a pawn` tooltip) and missing areas are
  flagged in the tooltip.
- Inline rename edits the label in the row (Save/Cancel buttons reaching the row edges, no
  separate name label); `RenameZoneDefinition` renames the global definition and every map
  area whose label is free and updates binding labels/keys so label fallback keeps working.
- `Color` opens a FloatMenu over `ZonePolicyRules.ColorPalette` (8 hex colors, `✓` on the
  current one); `SetZoneColor` writes the definition and re-applies `Area_Allowed.SetColor`
  on every map area with that label.
- `Expand`/`Reduce` close the window and select vanilla `Designator_AreaAllowedExpand` /
  `Designator_AreaAllowedClear` with `Designator_AreaAllowed.selectedArea` set for the
  zone's allowed area (current map only). `Invert` calls `Area_Allowed.Invert()` directly
  because vanilla has no invert designator. Disabled states explain themselves through
  tooltips (no selection, missing area, not the current map).
- `Delete` opens `Dialog_ZoneDeleteConfirm` (same file) which lists affected pawns, lets the
  player reassign them to `Unrestricted` or another zone, and runs `DeleteAreaSafe` before
  `Area.Delete`; afterwards the global `ZoneDefinition` is deleted only when no map uses it.
- Global zone data: one `ZoneDefinition` JSON per definition under
  `Config/OrderedWork/zones/` (`AtomicJsonRecordStore`, schema 1, fields `Key`, `Label`,
  `ColorHex`, `ModifiedUtc`). `ZoneDefinitionStore.LoadCached` caches for 250 game ticks and
  `Save`/`Delete` invalidate the cache and bump `Version`. Logical keys resolve to each
  map's `Area_Allowed` by matching label (`ZoneAssignmentService.ResolveZoneArea`).

## Safe zone assigner (Phase B)

- Global list: `SafeZoneStore` (`Config/OrderedWork/safe-zones.json`, schema 1) holds up to 5
  `SafeZoneEntry { Key, Enabled }` referencing `ZoneDefinition` keys; entries are normalized
  (trimmed, deduped, capped) on load and save and cached in memory.
- Per-pawn override: `PawnWorkOrder.safeZoneMode` (`Inherit` default / `Own`) and
  `safeZoneKeys` (max 5 normalized keys, additive Scribe fields). `Inherit` uses the enabled
  global entries; `Own` replaces them with the pawn's list.
- Weights: `OrderedWorkSettings.safeZoneDangerWeight` 40, `safeZoneTemperatureWeight` 25,
  `safeZoneEnvironmentWeight` 15, `safeZoneDistanceWeight` 20, each clamped 0..100 by
  `SafeZoneWeights.Clamp` and read through `OrderedWorkSettings.CurrentSafeZoneWeights`.
- Pure rules (`SafeZoneRules`): normalized 0..1 component scores, `WeightedScore` divided by
  the weight total (all-zero weights return the external bonus), `IsSafe` = score ≥ 0.5 and
  danger ≥ 0.5, `Select` keeps a safe current zone, otherwise picks the highest score with a
  strictly-greater comparison so ties stay in list order, and falls back to `BestScore` or
  `KeepCurrent` (`SafeZoneFallbackPolicy`). `CanAutoAssign` requires an undrafted, spawned,
  non-prisoner, non-world free colonist without a mental state; `ShouldSkipDraft` mirrors
  the draft skip.
- Service (`SafeZoneService`): `SafeZoneTrigger` kinds `Manual`, `Draft`/`Undraft`,
  `Threat`/`ThreatChanged`/`HostileChange`, `MapChange`/`MapChanged`, `Spawn`/`Spawned`,
  `Load`/`Loaded`, `Periodic`; public `SafeZoneTriggers.Notify(kind, map?)`. Threat
  snapshots are cached per map (`ConditionalWeakTable<Map, …>`, rebuilt at most every 250
  ticks or when forced) from hostile/manhunter spawned pawns (weight 1.5/1.0),
  `attackTargetsCache.TargetsHostileToColony` non-pawn targets and fire things (weight 1.0);
  zone danger samples up to 16 cells and counts threats inside the area or within 12 cells.
  Temperature compares sampled cells with `GenTemperature.ComfortableTemperatureRange(pawn)`,
  environment blends roof (0.4), light (0.3) and standable terrain (0.3), and distance uses
  the nearest sampled cell. External rule bonuses are clamped to -1..1 through `SafeZoneApi`.
- Application writes `pawn.playerSettings.AreaRestrictionInPawnCurrentMap` only for eligible
  pawns and raises `SafeZoneApi.SafeZoneChanged` when the area actually changes. There is no
  per-frame work: `OrderedWorkGameComponent.GameComponentTick` calls `SafeZoneService.Tick()`
  every 250 ticks (which also detects map signature and draft changes), and `LoadedGame` /
  `StartedNewGame` reset the service and notify `Load` / `Spawn`.
- API (`SafeZoneApi`): `Evaluate(pawn, force)`, `ApplySafeZone(pawn)`, `EffectiveKeys(pawn)`,
  `RegisterRule` / `RegisterEvaluator` (both return an `IDisposable` subscription),
  `UnregisterRule`, `ClearRules` and the `SafeZoneChanged` event with
  `SafeZoneChangedEventArgs { Pawn, Map, OldKey, NewKey, Score, Fallback }`; rule and handler
  exceptions are logged once.
- UI: the Zone Manager shows the global list (add via FloatMenu, enable toggle, move up/down,
  remove, max 5, missing-zone label); the Details Zone tab shows the pawn override
  (`Inherit global` / `Own list`, own-list add/up/down/remove, read-only global keys under
  Inherit); Mod Settings → General → **Safe zones** holds the four weight sliders.
- Pure test coverage: `TestSafeZoneWeights`, `TestSafeZoneWeightedScore`,
  `TestSafeZoneScoreHelpers`, `TestSafeZoneSelectionKeepsSafeCurrent`,
  `TestSafeZoneSelectionBestAndTieBreak`, `TestSafeZoneSelectionFallback`,
  `TestSafeZoneGuards`, `TestSafeZoneEffectiveList`, `TestSafeZoneKeyNormalization` (suite 222
  at `e666693`).

## Files

| Path | Role |
|---|---|
| `Source/OrderedWork.Core/HourFocusStack.cs` | Pure normalization, column partitioning, remaining list, `PaintPriority` (kept for pure tests)/`ErasePriority`, `MovePriority`/`AddPriority` and effective order |
| `Source/OrderedWork.Core/ScheduleRules.cs` | Pure 24-hour slot sanitize rules and `ScheduleHourColor`/`HourColor` gradient |
| `Source/Config/WorkFocusPreset.cs` | Portable 24-hour preset model (storage cap 8) |
| `Source/Config/WorkFocusPresetStore.cs` | Atomic JSON store |
| `Source/Services/HourFocusService.cs` | Hour-boundary runtime overlay clamped to the configured N |
| `Source/UI/Dialogs/Dialog_WorkControlDetails.Focus.cs` | Focus editor state, hour row, Focus header (measured title, hour arrows, `HH:00`, single `available/columns available slots` label), Priorities/Remaining module composition and actions column (`Add work` first) |
| `Source/UI/Dialogs/Dialog_WorkControlDetails.Focus.Rows.cs` | Priority rows and remaining rows plus their tooltips |
| `Source/UI/Dialogs/Dialog_WorkControlDetails.Focus.Actions.cs` | Right-click erase (`EraseFocusPriority`), `MovePriority`/`AddPriority`, searchable picker over the pawn's work list, copy/paste hour for the Clipboard menu, two-phase clear |
| `Source/UI/Dialogs/ScheduleVisuals.cs` | Assignment labels/colors and current-hour bars; width-aware `ShortLabel(TimeAssignmentDef, float)` only (single-argument overload removed in round 25) |
| `Source/UI/Dialogs/Dialog_WorkControlDetails.Focus.Presets.cs` | Preset capture/apply |
| `Source/UI/Layout/UiPaintBrush.cs` | Shared paint gesture and brush palette (round 24: only the scheduler assignment brush uses them) |
| `Source/UI/Dialogs/Dialog_FocusPreset.cs` | Preset load/save dialog on the shared `UiPresetDialog` (measured compact size, title-safe frame, row hints, double-click/Enter/Esc, delete confirm bar, empty state) |
| `Source/UI/Dialogs/Dialog_ZoneManager.cs` | `Dialog_ZoneManager` window (map selector, search+New, zone list, Safe zones section, action/transform rows) and `Dialog_ZoneDeleteConfirm` |
| `Source/OrderedWork.Core/ZonePolicyRules.cs` | Pure zone rules: `ZoneDefinition` (key/label/color normalization, palette, key matching), area id/unique id/key matching, binding upsert, effective target, bulk assign, used-by count, affected pawns and safe-delete reassignment |
| `Source/OrderedWork.Core/SafeZoneRules.cs` | Pure safe-zone evaluator: `SafeZoneMode`/`SafeZoneEntry`/`SafeZoneWeights`/`SafeZoneCandidate`/`SafeZoneDecision`, key normalization (max 5), effective list, weighted score, safe threshold, selection with list-order tie-break and fallback, draft/map guards, danger/temperature/distance/environment score helpers |
| `Source/Config/ZoneDefinitionStore.cs` | Global zone definitions (`Config/OrderedWork/zones/<key>.json` via `AtomicJsonRecordStore`) |
| `Source/Config/SafeZoneStore.cs` | Global safe-zone list (`Config/OrderedWork/safe-zones.json`, schema 1, max 5 normalized entries) |
| `Source/Services/ZoneAssignmentService.cs` | RimWorld zone adapter: assignable areas, allowed-area creation, zone definition create/rename/color, per-map resolution `ResolveZoneArea`, assign/bulk apply, usages/labels, safe delete via `areaManager`/`Area.Delete`, expand/reduce designators and `Area.Invert()` |
| `Source/Services/SafeZoneService.cs` | Safe-zone assigner adapter: triggers, cached per-map threat snapshot, candidate scoring, allowed-area application for eligible pawns, 250-tick periodic tick |
| `Source/Services/SafeZoneApi.cs` | Public safe-zone API: `Evaluate`/`ApplySafeZone`/`EffectiveKeys`/`RegisterRule`/`RegisterEvaluator`/`UnregisterRule`/`ClearRules` and the `SafeZoneChanged` event |
| `Languages/<locale>/Keyed/OrderedWork.ScheduleFocus.xml` | UI strings |

## Storage

- Zone bindings: per-pawn `PawnWorkOrder.zones` in the colony save (one `PawnZoneBinding` per map, with the additive `zoneKey`); global zone definitions live in `Config/OrderedWork/zones/<key>.json` and the global safe-zone list in `Config/OrderedWork/safe-zones.json`; per-pawn safe-zone override lives in `PawnWorkOrder.safeZoneMode`/`safeZoneKeys`.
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
