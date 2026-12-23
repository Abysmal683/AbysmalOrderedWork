# Legacy cleanup audit (follow-up, outside zones/safe-zone module)

Status: complete (Round 51; Phase 1 close suite 289/289; remaining legacy list: none).

Round 48 removed legacy save/config support from the zones/safe-zone module only
(breaking: that module no longer accepts legacy saves). This task tracks the
remaining legacy code found during the Round 48 health audit. These items are
outside the zones/safe-zone module and were not removed; evaluate each before
deleting its migration or fallback behavior.

Resolved since the audit: the zone-module item (`ZoneDefinition` /
`ZoneDefinitionStore.LoadCached` legacy key→label/color resolution, the legacy
`ZoneAssignmentService.ResolveArea` `zoneKey` branch and its `Dialog_ZonePicker` /
`WorkControlRows.Render` consumers) was removed in Round 50 (`97e3c9b`):
`ZoneDefinitionStore.cs` is deleted, `ZoneDefinition`/`FindDefinition`/
`ResolveBindingZoneLabel` and the label-only binding fallback are gone from
`ZonePolicyRules`, and only the live-area `ResolveArea(map, binding)` remains.

Resolved in the current cleanup pass (Round 51, breaking where noted):

- `SafeZoneRules.MatchesAreaName` `"home"` alias: evaluated as live, not
  legacy. The reserved `Home` safe-zone name must match the map's Home area
  regardless of the localized Home area label; only stale wording in the doc
  comment/test message was cleaned. `IsHomeKey` stays.
- `PolicySource.Legacy`: removed (unused enum value; no writer). Breaking: old
  saves that serialized `source=Legacy` no longer have that value; current code
  never writes it and the policy schema stayed 9 at Round 51 (Round 52 moved it
  to 10 with additive `pendingWorkRestore`).
- `EquipmentModels` `legacyInventory` schema < 3 normalization: removed. The
  destructive migration and its `legacyInventory` branches are gone;
  `EquipmentSetJsonStore` now accepts only `EquipmentSet.CurrentSchemaVersion`
  (3). Breaking: schema 1/2 set files are rejected instead of upgraded.
- `OrderedWorkSettings.legacySearchAreaEnabled` → `equipmentIdleWholeMap`
  migration: removed together with the dead `equipmentSearchSettingsVersion`
  field/key. Breaking config: old `equipmentSearchAreaEnabled=false` no longer
  becomes whole-map, and `equipmentIdleWholeMap` stays at its default (false).
- `DressingAnchorService` legacy anchor conversion: removed. Anchors with
  `UnknownMapId` are pruned by `Reconcile`/`PruneMissingMaps` instead of being
  rebound by building id across maps. Breaking old saves: pre-`mapUniqueId`
  anchors are dropped.
- `PassionWeightPolicy.IsLegacyNeutral`: removed together with the unused
  `DefaultsVersion` migration block, `IsVanillaName`, `LooksLikePreviousDefault`,
  `ApplyWeights` and `OrderedWorkSettings.passionDefaultsVersion`. Breaking config:
  existing non-vanilla neutral entries are no longer auto-upgraded on load.
- `Dialog_AnchorConfig` `allowCleanupDrop`: evaluated as live current behavior
  (empty WorkTypes + cleanup off means all WorkTypes); only the stale `legacyAll`
  local name/comment changed.
- `EquipmentPlanBuilder` legacy-override note: removed. `EquipmentOverridesMapper`
  no longer maps persisted `forced_apparel`; `EquipmentAssignmentRules.IsValidOverride`/
  `OverrideKey` no longer carry body/group/layer arguments; `PawnEquipmentOverride`
  dropped the unused body/group/layer and `forbidden` fields; `NormalizeEquipmentOverrides`
  drops persisted `forced_apparel` (and legacy def-based `inventory`) records;
  `ApplyVanillaForcedApparel` only populates from vanilla `OutfitForcedHandler` (no
  defensive clear or legacy note). Breaking saves: persisted forced-apparel overrides
  are ignored/dropped and vanilla forced apparel is authoritative.
- `UiBorder` legacy overload: removed the `forced` legacy overload; the
  standard-style selection-only convenience overload remains for existing
  callers.
- `EquipmentSetStore` / `JsonStore` legacy `ClothingPreset` ignored: comment-only
  cleanup done (no legacy file-reading code remained); storage is documented as
  `Config/OrderedWork/EquipmentSets`, current schema only.

Companion dead-code pass (see `odd/tasks/dead-code-cleanup.md`):
`OrderedWorkSettings.verboseLogging` and its `logCategories=All` migration were
removed (breaking config: old configs keep `logCategories=0`), and the Config panel
helper re-audit removed dead `MoveWorkTypeProfile`, `DrawCollapsibleSection`,
`DrawTabMarker`, `expandedSections` and `TabGeneral`, and wired
`SplitMergePanel.EditorMode` to `EditorSplit`. Reference/how-to docs were synced
for the removed legacy behavior.

Remaining legacy list: none.

Verification: Round 51 pass build 0 warnings / 0 errors, 288/288 tests,
localization 0/0, `pwsh scripts/verify.ps1` passes; Phase 1 close (Round 52)
suite 289/289, build 0/0, localization 0/0.
