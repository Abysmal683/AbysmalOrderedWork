# Work Control: sort pawn rows by WorkType skill

## Status

Complete — implemented in code/tests; no pending implementation or runtime requirement recorded.
Audited 2026-12-24 (current suite 370, build/localization clean): complete; no pending implementation or runtime requirement.

## Specs

S1. In Work Control, add a sort toggle button (arrow up/down) that is never disabled. It cycles: default order → descending by skill → ascending by skill → default.

S2. When a WorkType filter is active, sort pawn rows by that WorkType's relevant skill level (highest first by default). When no filter is active, the button inverts the current list order.

S3. The sort key uses the pawn's best relevant skill for the filtered WorkType (from WorkType.relevantSkills). Ties broken by pawn label (stable).

S4. Sort must not mutate stored orders; it only changes display order. Refresh when filter changes.

S5. Reuse UiButtonBar/UiKeyBindings; localize button tooltip and arrow state.

## Logic

- Source data: `GetColonistsInDisplayOrder()` returns pawns.
- If `WorkFilterActive` and `workFilter != null`: compute skill level per pawn for `workFilter.relevantSkills` (max of relevant skills, 0 if none), sort desc/asc.
- Else: reverse the list on toggle.
- Toggle state stored in a field `sortDescending` (default true). Button shows ↓ when descending, ↑ when ascending.
- Invalidation: re-sort when `workFilter` changes or `sortDescending` toggles; cache the sorted list per (filter, direction) until inputs change.

## Tasks

T1. Document logic (this file). Route: inline.
T2. Implement sort field + toggle button in MainTabWindow_WorkControl. Route: inline (small).
T3. Apply sort in GetColonistsInDisplayOrder (or a wrapper). Route: inline.
T4. Verify build/tests/verify.ps1 + sync DLL. Route: inline.

## Log

L1. User requested sortable pawn rows by selected WorkType skill, with toggle button (never disabled), invert-only when no filter.
