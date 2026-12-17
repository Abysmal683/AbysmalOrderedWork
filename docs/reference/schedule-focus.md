---
title: schedule-focus
owner: TBD
sources:
  - docs/reference/schedule-focus.md
verified: 9ba4402
status: stale
---

# Schedule focus reference

Last reviewed: **2026-12-17** (round 21).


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
| `PaintPriority(focus, i, work, N)` | Paints priority i+1; an already focused work moves there; clamped to N |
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
| `ScheduleEditorView` | Schedule hours module (`UiPanel`) inside the Schedule tab mosaic; timetable drawing and current-hour bars |
| `ScheduleVisuals` | assignment labels and colors, current-hour bars from `ScheduleRules.HourColor` |
| `Dialog_WorkControlDetails.Schedule.cs` | Schedule tab mosaic: hours, Focus and Zone modules each in their own `UiPanel` with gaps |
| `Dialog_WorkControlDetails.Zone.cs` | Zone module inside the Schedule mosaic with its own scroll owner |
| `UiPaintGesture` (`Source/UI/Layout/UiPaintBrush.cs`) | shared paint/erase drag gesture over `UiDragState`/`UiDragPaintGesture` |
| `UiPaintPalette` (`Source/UI/Layout/UiPaintBrush.cs`) | shared brush swatch + float-menu picker |

The scheduler hour grid and the Focus priority cells both use `UiPaintGesture`
(left button paints, right button erases, cell change per drag step, `MouseUp` plus
outside-release cleanup through `UiDragState.CancelIfReleased`) and `UiPaintPalette`
(assignments for the schedule, eligible WorkTypes for focus).

## UI controls

The Focus module sits in the Schedule tab mosaic and is laid out in three columns:
**priorities | remaining | actions**.

| Control | Effect |
|---|---|
| Focus hour row | Left click selects the hour; right click clears that hour's focus; the current hour shows the gradient bars |
| Hour arrows (`<` / `>`) | Step the selected hour by one |
| Focus brush palette | Picks the WorkType painted by the next click/drag |
| Priority rows (1..N) | Left click paints the selected brush into that priority; right click removes it; drag the row handle to reorder priorities |
| `Add` button | Opens the searchable WorkType picker panel (search text, tooltips, skill name+level, passion) for the next priority slot |
| Remaining area | Read-only list of the works done after the prioritized N, enriched with skill name+level, passion and WorkType color |
| Overflow notice | Shown when stored focus exceeds N; tooltip lists the ignored entries |
| `Clear all` | Remove all per-pawn focus overrides; requires a second click (`Confirm clear all`) within 5 seconds |
| `Copy hour` | Copy the selected hour's focus into local memory |
| `Paste hour` | Validate and replace the selected hour's focus |
| `Save preset` | Save 24 hours × up to 8 focus entries to JSON |
| `Load preset` | Load a preset, validating against the current pawn |

The small preview-of-result ("Visible") strip was removed. Editing needs no apply button:
paint/erase/add/reorder writes the hour override immediately, and the runtime applies the
new focus at the next hour boundary.

## Files

| Path | Role |
|---|---|
| `Source/OrderedWork.Core/HourFocusStack.cs` | Pure normalization, column partitioning, remaining list, paint/erase, `MovePriority`/`AddPriority` and effective order |
| `Source/OrderedWork.Core/ScheduleRules.cs` | Pure 24-hour slot sanitize rules and `ScheduleHourColor`/`HourColor` gradient |
| `Source/Config/WorkFocusPreset.cs` | Portable 24-hour preset model (storage cap 8) |
| `Source/Config/WorkFocusPresetStore.cs` | Atomic JSON store |
| `Source/Services/HourFocusService.cs` | Hour-boundary runtime overlay clamped to the configured N |
| `Source/UI/Dialogs/Dialog_WorkControlDetails.Focus.cs` | Focus module drawing: hour row, priorities/remaining/actions columns |
| `Source/UI/Dialogs/Dialog_WorkControlDetails.Focus.Actions.cs` | Paint/erase, `MovePriority`/`AddPriority`, searchable picker, brush candidates, copy/paste, two-phase clear |
| `Source/UI/Dialogs/Dialog_WorkControlDetails.Focus.Presets.cs` | Preset capture/apply |
| `Source/UI/Layout/UiPaintBrush.cs` | Shared paint gesture and brush palette |
| `Source/UI/Dialogs/Dialog_FocusPreset.cs` | Preset list dialog |
| `Languages/<locale>/Keyed/OrderedWork.ScheduleFocus.xml` | UI strings |

## Storage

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
