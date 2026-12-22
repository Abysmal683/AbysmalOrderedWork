# Legacy cleanup audit (follow-up, outside zones/safe-zone module)

Round 48 removed legacy save/config support from the zones/safe-zone module only
(breaking: that module no longer accepts legacy saves). This task tracks the
remaining legacy code found during the Round 48 health audit. These items are
outside the zones/safe-zone module and were not removed; evaluate each before
deleting its migration or fallback behavior.

## Remaining legacy list

- `ZoneDefinition` / `ZoneDefinitionStore.LoadCached` legacy key→label/color
  resolution: `ZoneAssignmentService.ResolveArea` legacy `zoneKey` branch and UI
  consumers (`Dialog_ZonePicker`, `WorkControlRows.Render` via
  `ZonePolicyRules.ColumnCellForArea` / `ResolveBindingZoneLabel`).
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
