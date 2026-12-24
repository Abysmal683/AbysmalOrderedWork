# Work Control card remove + Work detail hover/metadata behaviour

## Status

Complete — implemented in code/tests; no pending implementation or runtime requirement recorded.
Audited 2026-12-24 (current suite 370, build/localization clean): complete; no pending implementation or runtime requirement.

## Part A — Work Control lane cards (remove button)

S1. Remove the "×" button from the assigned worktype cards in Work Control (no per-card delete button). Removal is click-language only via an explicit exception: right-click the card removes the worktype from the pawn (matching WorkPanel's right-click remove), with a tooltip naming it.

## Part B — Work detail tab (WorkPanel) hover / selection / metadata

S2. WorkType rows get hover feedback using the border-only visual language (3px hover border, `UiBorder.DrawHover`).

S3. Metadata column follows the pointer: hovering a WorkType row shows that WorkType's metadata/skills/givers; leaving restores the selected one (or the empty state).

S4. Clicking a row selects it (selected border 2px); metadata keeps showing the selected WorkType. Clicking the same selected row again deselects it and metadata returns to hover behaviour.

S5. A button in the metadata header clears the selection (same effect as re-clicking the selected row), returning metadata to hover behaviour.

S6. Givers column: when nothing is effectively targeted (no hover and no selection), it shows a hint telling the user to select a WorkType to show its givers (localized).

## Tasks

T1. Document current WorkPanel selection/metadata flow (selectedWorkType, SelectedWorkType, DrawWorkTypes/DrawGivers/DrawMetadataColumn).
T2. Implement hover effective-worktype + toggle-deselect + clear-selection button + givers hint.
T3. Remove the × button on Work Control cards; add right-click remove with tooltip.
T4. Build/tests/verify.ps1 + sync DLL.

## Log

L1. User: in Work Control, assigned worktype cards have a remove button; prefers no button there (click language with exceptions). Work detail tab has no hover; wants hover metadata, select keeps metadata, re-select deselects; add a button doing the same; giver panel shows a hint when nothing is selected.
