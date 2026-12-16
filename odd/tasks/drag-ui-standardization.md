# Drag UI standardization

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
- T2 not done: WorkPanel still draws its own row highlight (`WorkPanel.DrawRowDragHighlight`), though its lists use the shared `UiDragList`. The Equipment Editor and pawn workspace already use `UiDragGhost`/`UiBorder`.
- T3 not done: the anchor list uses drag-to-toggle, not `UiDragState` + phantom.
- T4 partial: `UiDragPriority`/window-drag blocking covers the Equipment Editor, Work Control details, Anchor config dialog and Skill filter; WorkPanel is not covered.
- T5 pending: each drag batch is committed separately; runtime verification stays with the owner.
- Note: the shared primitives this task called for now exist (`UiDragGhost.DrawFloating`/`DrawSlot`/`DrawDestination`, `UiDragMidpoint`, `UiDragGap`, `UiDragState(slotIndex: true)`), and Work Control + the palette are migrated (round 13).
