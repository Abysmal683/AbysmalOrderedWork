---
title: schedule-focus
owner: TBD
sources:
  - docs/reference/schedule-focus.md
verified: 9ba4402
status: stale
---

# Schedule focus reference

Last reviewed: **2026-12-17**.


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
| Reducing N | Never deletes stored entries: only the first N apply; the UI lists the ignored overflow |

The colonist's vanilla work list (`PawnWorkOrder.workTypeOrder`) is never modified by painting,
erasing, copying, pasting or loading a focus preset.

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
| `ScheduleEditorView` | timetable drawing and current-hour highlight hook |
| `ScheduleVisuals` | assignment labels and colors |
| `UiPaintGesture` (`Source/UI/Layout/UiPaintBrush.cs`) | shared paint/erase drag gesture over `UiDragState`/`UiDragPaintGesture` |
| `UiPaintPalette` (`Source/UI/Layout/UiPaintBrush.cs`) | shared brush swatch + float-menu picker |

The scheduler hour grid and the Focus priority cells both use `UiPaintGesture`
(left button paints, right button erases, cell change per drag step, `MouseUp` plus
outside-release cleanup through `UiDragState.CancelIfReleased`) and `UiPaintPalette`
(assignments for the schedule, eligible WorkTypes for focus).

## UI controls

| Control | Effect |
|---|---|
| Focus hour row | Left click selects the hour; right click clears that hour's focus |
| Focus brush palette | Picks the WorkType painted by the next click/drag |
| Priority columns (1..N) | Left click/drag paints the selected brush into that priority; right click removes it |
| Remaining area | Read-only list of the works done after the prioritized N |
| Overflow notice | Shown when stored focus exceeds N; tooltip lists the ignored entries |
| `Limpiar todo` | Remove all per-pawn focus overrides |
| `Copiar hora` | Copy the selected hour's focus into local memory |
| `Pegar hora` | Validate and replace the selected hour's focus |
| `Guardar preset` | Save 24 hours × up to 8 focus entries to JSON |
| `Cargar preset` | Load a preset, validating against the current pawn |

Editing needs no apply button: paint/erase writes the hour override immediately,
and the runtime applies it at the next hour boundary.

## Files

| Path | Role |
|---|---|
| `Source/OrderedWork.Core/HourFocusStack.cs` | Pure normalization, column partitioning, remaining list, paint/erase and effective order |
| `Source/Config/WorkFocusPreset.cs` | Portable 24-hour preset model (storage cap 8) |
| `Source/Config/WorkFocusPresetStore.cs` | Atomic JSON store |
| `Source/Services/HourFocusService.cs` | Hour-boundary runtime overlay clamped to the configured N |
| `Source/UI/Dialogs/Dialog_WorkControlDetails.Focus.cs` | Horizontal focus editor drawing |
| `Source/UI/Dialogs/Dialog_WorkControlDetails.Focus.Actions.cs` | Paint/erase actions, brush candidates, copy/paste, clear |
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
