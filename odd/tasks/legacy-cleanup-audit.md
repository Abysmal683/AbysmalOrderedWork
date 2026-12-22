# Legacy cleanup audit (follow-up, outside zones/safe-zone module)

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

## Remaining legacy list

- `SafeZoneRules.MatchesAreaName` `"home"` alias.
- `PolicySource.Legacy`.
- `EquipmentModels` `legacyInventory` schema < 3 normalization.
- `OrderedWorkSettings.legacySearchAreaEnabled` → `equipmentIdleWholeMap`
  migration.
- `DressingAnchorService` legacy anchor conversion.
- `PassionWeightPolicy.IsLegacyNeutral`.
- `Dialog_AnchorConfig` legacy `allowCleanupDrop`.
- `EquipmentPlanBuilder` legacy-override note.
- `UiBorder` legacy overload.
- `EquipmentSetStore` / `JsonStore` legacy `ClothingPreset` ignored.
