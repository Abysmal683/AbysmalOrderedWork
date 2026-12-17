# Scheduler rework (organic simplification + horizontal focus)

## Specs

S1. Brush view: keep ONLY the editable schedule row; remove the read-only Origin row. No draft/Apply button: every edit (paint/erase/preset load) applies instantly to the pawn's timetable (both directions). Presets can still be saved/loaded; loading a preset replaces all 24 hours and applies instantly.
S2. No empty schedule: every hour must have a non-empty assignment. Empty/unknown/removed time-assignment defs (mods adding/removing assignments) are auto-replaced by "Anything" on view/paint/apply/preset load. Presets store non-empty slots; sanitize on load.
S3. Focus section reorganized horizontally like Work Type: N priority columns side by side (default 3, config mod range 1..8) plus a remaining area on the right showing the works done after the prioritized N. Priority focus updates instantly on add/remove/move work. Do not touch the colonist's vanilla job list.
S4. Shared paint helper (paint/erase gesture + palette + cell painting) reusable by Scheduler and Focus cells; keep behavior.

## Tasks
- T1 | S1-S2 | instant-apply single-row scheduler + Anything sanitize + Core rules/tests
- T2 | S3-S4 | horizontal focus with configurable N + shared paint helper + tests. Done.
  - S3: Focus section is horizontal: N priority columns side by side + remaining area; N=`focusPriorityColumns` (default 3, range 1..8, clamped on load and in `HourFocusStack.ClampPriorityColumns`, General tab slider EN/ES/ES-LatAm). Storage cap raised to 8 (`HourFocusStack.MaxFocus`); runtime overlay and presets clamp applied focus to N, so reducing N ignores overflow without deleting stored entries. Paint/erase writes the hour override instantly, no apply button, and never touches `PawnWorkOrder.workTypeOrder`.
  - S4: `Source/UI/Layout/UiPaintBrush.cs` adds `UiPaintGesture` (paint/erase drag over `UiDragState`/`UiDragPaintGesture`, outside-release poll, cell-change paint) and `UiPaintPalette` (swatch + float-menu picker); scheduler hour grid (`ScheduleEditorView`/`ScheduleBrush`) and Focus priority cells both use them; left paints, right erases, release cleanup intact.
  - Tests: 6 new pure tests (column clamp, priority partition + overflow, remaining list, paint/erase priority, paint gesture, erase/ignore gesture) plus the focus normalize test split into storage cap vs column cap; 185/185 pass.
  - Evidence: build 0 warnings/0 errors; localization 0 errors/0 warnings; `pwsh scripts/verify.ps1` passes.

## Log
L1. User: simplify scheduler organically — single edit row, instant apply both ways, no empty schedule, horizontal focus with N priority config, Anything fallback, reusable brush helper.
L2. Decisions: N default 3 range 1..8; preset load replaces all 24 hours and applies instantly; paint helper for Scheduler+Focus.
L3. T2 authorized surfaces extended to HourFocusStack/PolicyModels/PawnWorkOrder/HourFocusService/WorkFocusPreset + focus docs, so N is honored by storage (cap 8), normalization, runtime overlay and presets.
L4. T2 done: horizontal N-column focus + remaining area, `focusPriorityColumns` setting (Scribe key `focusPriorityColumns`), shared `UiPaintGesture`/`UiPaintPalette`, removed dead focus keys (Empty/Add/Max/RightClick/Change/Pick/Removed/Modified/OrderChanged) and added EN/ES/ES-LatAm strings; tests 185/185, build 0/0, localization 0/0.
