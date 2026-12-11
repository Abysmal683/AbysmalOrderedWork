# Panel drag fix: Work tab and Scheduler tab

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
