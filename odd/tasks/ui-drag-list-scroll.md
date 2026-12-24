# UiDragList external scrollbar

Goal: remove the native scrollbar from reusable draggable lists.

## Status

Implemented in code/tests — pending only user in-game runtime validation (runtime two-visible-lists check).
Audited 2026-12-24 (current suite 370, build/localization clean): implementation complete; runtime check with two visible lists remains open.

## Tasks

- [x] `UiDragList` reserves the external track before drawing rows.
- [x] It calls `WorkGridScrollView.HandleVertical` with a per-list owner.
- [x] It draws the track outside the content viewport.
- [x] Existing vertical callers pass an owner.
- [x] Build 0/0 and tests pass.
- [ ] Runtime check with two visible lists.

## Log

- L1. Native `Widgets.BeginScrollView` bar no longer covers the last row.
- L2. Per-list owner prevents two visible lists from sharing one drag state.