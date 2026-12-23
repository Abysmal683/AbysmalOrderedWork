# Dead code and legacy cleanup

Status: complete (Round 51; Phase 1 close).

Goal: remove safe dead keys/helpers without breaking save migration.

## Tasks

- [x] Remove unused keys except `OrderedWork.Clothing.Worn` (reserved for the clothing module).
- [x] Remove unused `ScheduleApplyController.Save`.
- [x] Keep `scheduleWorkOverrides` and `verboseLogging` until old-save migration is verified.
- [x] Keep `WorkConfigStore` as a compatibility facade.
- [x] Remove legacy fields after the old-save migration test.
- [x] Re-audit helpers after the Config panel split.

## Notes

`Clothing.Worn` is intentionally retained because clothing is the next planned module.

Round 51 legacy follow-up: remaining legacy fields and migrations were removed under
the same breaking-migration policy as Round 48 (`scheduleWorkOverrides` was already
removed earlier; now `verboseLogging` and its `logCategories=All` migration,
`equipmentSearchSettingsVersion`, `equipmentSearchAreaEnabled`,
`passionDefaultsVersion`, `PolicySource.Legacy`, the equipment-set schema<3
migration, dressing-anchor legacy conversion, persisted `forced_apparel` overrides
and `PassionWeightPolicy.IsLegacyNeutral` are gone). The runtime old-save migration
test is superseded for removed fields.

Config panel split re-audit (Round 51, after `aa552fc` SplitMergePanel extraction):
removed dead `MoveWorkTypeProfile` (`Source/Mod/OrderedWorkMod.Helpers.cs`),
`DrawCollapsibleSection`/`DrawTabMarker` and the dead `expandedSections` field
(`Source/Mod/OrderedWorkMod.RulesUI.cs`), the dead `TabGeneral` const
(`Source/OrderedWorkMod.cs`), and wired `SplitMergePanel.EditorMode` to the existing
`EditorSplit` constant (`Source/Mod/SplitMerge/SplitMergePanel.cs`).