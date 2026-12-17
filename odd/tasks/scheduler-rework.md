# Scheduler rework (organic simplification + horizontal focus)

## Specs

S1. Brush view: keep ONLY the editable schedule row; remove the read-only Origin row. No draft/Apply button: every edit (paint/erase/preset load) applies instantly to the pawn's timetable (both directions). Presets can still be saved/loaded; loading a preset replaces all 24 hours and applies instantly.
S2. No empty schedule: every hour must have a non-empty assignment. Empty/unknown/removed time-assignment defs (mods adding/removing assignments) are auto-replaced by "Anything" on view/paint/apply/preset load. Presets store non-empty slots; sanitize on load.
S3. Focus section reorganized horizontally like Work Type: N priority columns side by side (default 3, config mod range 1..8) plus a remaining area on the right showing the works done after the prioritized N. Priority focus updates instantly on add/remove/move work. Do not touch the colonist's vanilla job list.
S4. Shared paint helper (paint/erase gesture + palette + cell painting) reusable by Scheduler and Focus cells; keep behavior.

## Tasks
- T1 | S1-S2 | instant-apply single-row scheduler + Anything sanitize + Core rules/tests
- T2 | S3-S4 | horizontal focus with configurable N + shared paint helper + tests

## Log
L1. User: simplify scheduler organically — single edit row, instant apply both ways, no empty schedule, horizontal focus with N priority config, Anything fallback, reusable brush helper.
L2. Decisions: N default 3 range 1..8; preset load replaces all 24 hours and applies instantly; paint helper for Scheduler+Focus.
