# Panel drag fix: Work tab and Scheduler tab

## Status

Superseded by unified window/module drag — `UiDragPriority` suppresses parent window drag over modules in `Dialog_WorkControlDetails` (and other workspace dialogs), `WorkPanel` rows use `UiDragList`, and `ScheduleEditorView` uses `UiPaintGesture`; no separate panel-vs-module drag task remains. If a concrete current regression appears, file a fresh task with reproduction.
Audited 2026-12-24 (current suite 370, build/localization clean): superseded by unified window/module drag; do not implement separately.

## Specs

S1. In Work tab and Scheduler tab, dragging a module must move only that module, not the whole panel (current workaround: drag locked).

S2. Reuse the fix already applied in Equipment editor and Tag editor: distinguish panel-level drag vs. module-level drag by priority/target.

S3. Result: panel and inner modules differentiate who has drag priority; no accidental panel move.

## Tasks

T1. Document current implementation (WorkPanel drag handling, ScheduleEditorView). Route: inline.
T2. Apply the same drag-priority fix used in Equipment/Tag editors. Route: inline.
T3. Verify no regression in Equipment/Tag (already fixed). Route: inline.
T4. Build/test/verify + sync DLL. Route: inline.

## Log

L1. User noted: Work tab and Scheduler tab lock drag to avoid whole-panel move; Equipment/Tag editors already solved it. Desired: proper drag priority.
