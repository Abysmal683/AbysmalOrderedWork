# Config panel components

Goal: move config-tab state and drawing out of `OrderedWorkMod`.

Related: module-tab reorganization of the Mod settings window is tracked in [config-module-tabs.md](config-module-tabs.md).

## Status

Implemented in code/tests — pending only user in-game runtime validation (runtime profile/work order/giver/SplitMerge panels).
Audited 2026-12-24 (current suite 370, build/localization clean): implementation complete; runtime validation of the profile, work order, giver-order and SplitMerge panels remains.

## Done

- [x] `ProfilesPanel`.
- [x] `WorkOrderRulesPanel` owns work-order draft/baseline and pin rendering state.
- [x] `OrderEditorPanel` owns giver-order draft/initial state.
- [x] Existing drag helpers remain shared for now.
- [x] Build 0/0 and tests pass.

## Remaining

- [x] `SplitMergePanel` owns split/merge/drag/scroll/metadata state.
- [x] Remove the remaining config fields from `OrderedWorkMod`.
- [x] SplitMerge state/drawing/validation/persistence/metadata extracted.
- [x] Split tab lists existing splits with edit/delete/metadata/revert draft.
- [x] Merge tab lists WorkTypes with giver differences against reference.json.
- [x] Order tab lists WorkTypes with out-of-order Givers against reference.json.
- [ ] Runtime check of profile, work order, giver-order and SplitMerge panels.
