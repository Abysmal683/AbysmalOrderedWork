# Drag UI standardization

## Status

Complete — implemented in code/tests; no pending implementation or runtime requirement recorded.
Audited 2026-12-24 (current suite 370, build/localization clean): complete; earlier pending status notes in the log are historical.

## Specs

S1. All draggable modules (Work Control rows, Work Panel givers, Anchor list, etc.) must use the same drag visual: ghost/phantom body (like Work Control drag ghost) + consistent highlight.

S2. Drag state must be encapsulated in `UiDragState` (already exists). Modules should consume it, not reimplement.

S3. Drag priority: module captures mouse on its content (windowDragBlocked pattern) so parent panel doesn't move accidentally.

S4. Work Control already has the phantom body (`UiDragGhost`); other modules should reuse it.

## Tasks

T1. Document current drag implementations per module. Route: inline.
T2. Add phantom body to WorkPanel drag (reuse UiDragGhost). Route: inline.
T3. Migrate Anchor list drag to use UiDragState + phantom. Route: inline.
T4. Standardize drag priority (windowDragBlocked) across all draggable modules. Route: inline.
T5. Verify no regression; commit per batch.

## Log

L1. User noted: drag UI differs between modules; Work Control has phantom body, others don't. Standardize.

L2. Status at the 2026-12-16 documentation pass (details in `odd/tasks/ui-drag-phase2.md`):
- T1 done: per-module audit lives under "Drag audit" in `ui-drag-phase2.md`, mirrored in `docs/explanation/equipment-drag-model.md`.
- T2 done (round 16, `9b4ce34`): `WorkPanel.DrawRowDragHighlight` was removed; WorkPanel rows use `UiDragList` gap/line, lifted source and exact preview. The Equipment Editor and pawn workspace already use `UiDragGhost`/`UiBorder`.
- T3 not done: the anchor list uses drag-to-toggle, not `UiDragState` + phantom.
- T4 partial: `UiDragPriority`/window-drag blocking covers the Equipment Editor, Work Control details, Anchor config dialog and Skill filter; WorkPanel is not covered.
- T5 pending: each drag batch is committed separately; runtime verification stays with the owner.
- Round 16 status (S2 spec): the shared primitives exist and every reorder surface now consumes them — WorkPanel rows (`UiDragList`), the mod settings reorder lists (shared coordinator over `UiDragState`), Split/Merge (`UiDragState` + gap/line/preview/lift) and the scheduler brush (`UiDragState` gesture + outside-release cleanup, no gap). Only the Work Control resize grip (a handle) remains; scrollbars are excluded by design. Drag metadata; full list in `ui-drag-phase2.md`.
