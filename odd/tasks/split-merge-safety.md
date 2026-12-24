# Split/Merge safety

## Status

Complete — implemented in code/tests; no pending implementation or runtime requirement recorded.
Audited 2026-12-24 (current suite 370, build/localization clean): complete; no pending implementation or runtime requirement.

- [x] Wrap Split/Merge save actions in `SafeSplitMergeAction`.
- [x] Log the exception and show a reject message.
- [x] Preserve drafts and profile files on failure.
- [x] Tell the player to save and restart.
- [x] SplitMergePanel extraction completed under `odd/tasks/config-panels-components.md`.
