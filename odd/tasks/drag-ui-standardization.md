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
