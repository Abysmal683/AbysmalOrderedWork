---
title: schedule-focus
owner: TBD
sources:
  - docs/reference/schedule-focus.md
verified: 9ba4402
status: stale
---

# Schedule focus reference

Last reviewed: **2026-12-17** (rounds 22-26, zone phase 1 and preset widening).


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
| `Dialog_WorkControlDetails.Zone.cs` | Zone module inside the Schedule mosaic: two aligned `UiPanel` panels (`Map zones` left with list scroll owner, `Assignment` right) plus the safe-delete `Dialog_ZoneDeleteConfirm` modal |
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
**Zone** (itself two aligned `Map zones` | `Assignment` sub-panels). The Priorities panel holds the focused rows plus an actions column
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

## Zone module

- The Zone module lives inside the Schedule mosaic (no separate Zone tab) and is split from
  commit `a61f614` into two aligned `UiPanel` panels: LEFT **Map zones** and RIGHT
  **Assignment**.
- **Map zones**: map selector, search field, `New` (create an allowed area through
  `AreaManager.TryMakeNewAllowed`/`CanMakeNewAllowed` with a unique label and
  `Area_Allowed.SetLabel`), `Rename` (allowed zones only, unique label) and safe `Delete`
  (allowed zones only). Rows draw a color swatch, ellipsized label with tooltip, used-by
  count (distinct pawns whose saved binding or live map restriction matches the area) and
  hover/selected border; clicking a row assigns that zone to the selected pawn.
- **Assignment**: selected pawn's current zone selector for the map, `Unrestricted`, the
  one-shot `Apply to all pawns in map` bulk button, and the missing-area warning that keeps
  the saved reference when the area is gone.
- **Safe delete**: `Dialog_ZoneDeleteConfirm` lists affected pawns (saved bindings plus live
  users), lets the player choose `Unrestricted` or another zone, and `ZoneAssignmentService`
  reassigns/clears every affected binding and live restriction before calling `Area.Delete`,
  leaving no dangling bindings; renames/deletes/deletion targets use `Area_Allowed` only.
- New pure rules live in `Source/OrderedWork.Core/ZonePolicyRules.cs` (`ZoneTarget`,
  `ZoneBinding`, upsert/effective target/bulk assignment/used-by/affected pawns/safe-delete
  reassignment); the RimWorld adapter is `Source/Services/ZoneAssignmentService.cs`
  (assignable areas, create/rename, assign/bulk apply, usages/labels, `DeleteAreaSafe`).
- Phase 2 automatic safe-zone assignment remains design-only in
  `odd/tasks/safe-zone-assigner.md` (global default + per-pawn inherit/own override, up to 5
  zones, configurable weights, event + periodic cached triggers, draft skip).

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
| `Source/UI/Dialogs/Dialog_WorkControlDetails.Zone.cs` | Zone module inside the Schedule mosaic: two aligned `Map zones`/`Assignment` panels plus the safe-delete `Dialog_ZoneDeleteConfirm` modal |
| `Source/UI/Layout/UiPaintBrush.cs` | Shared paint gesture and brush palette (round 24: only the scheduler assignment brush uses them) |
| `Source/UI/Dialogs/Dialog_FocusPreset.cs` | Preset load/save dialog on the shared `UiPresetDialog` (measured compact size, title-safe frame, row hints, double-click/Enter/Esc, delete confirm bar, empty state) |
| `Source/OrderedWork.Core/ZonePolicyRules.cs` | Pure zone target/binding rules: area id/unique id matching, binding upsert, effective target, bulk assign, used-by count, affected pawns and safe-delete reassignment |
| `Source/Services/ZoneAssignmentService.cs` | RimWorld zone adapter: assignable areas, create/rename allowed zones, assign/bulk apply, usages/labels and safe delete via `areaManager`/`Area.Delete` |
| `Languages/<locale>/Keyed/OrderedWork.ScheduleFocus.xml` | UI strings |

## Storage

- Zone bindings: per-pawn `PawnWorkOrder.zones` in the colony save (one `PawnZoneBinding` per map; no separate zone file).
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
