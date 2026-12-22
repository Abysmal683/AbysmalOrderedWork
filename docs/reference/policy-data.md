---
title: policy-data
owner: TBD
sources:
  - docs/reference/policy-data.md
verified: 9ba4402
status: stale
---

# Policy data model

Last reviewed: **2026-12-21** (rounds 22-35: zone permissions/preview, safe-zone threat gating/logging, Work Control zone paint feedback, scrollable zone picker without default selection, live-area zone identity, per-save safe zones, and Round 35 zone create naming, rename focus, delete reassign disable, strict threat gating and picker sizing; Round 36: additive `safeZoneRestore` memory and the comfort weight). Historical speculative model: [archive/policy-data-legacy.md](../explanation/archive/policy-data-legacy.md).

## Scopes

| Scope | Storage | Contents |
|---|---|---|
| Global work profile | `Config/OrderedWork/profiles/<name>.json` | WorkType order, Giver order, split/merge state, visibility, equipment WorkType assignment |
| Work presets | `Config/OrderedWork/WorkPresets` | Named WorkType/Giver order snapshots |
| Schedule presets | `Config/OrderedWork/schedules` | Named 24-slot timetable presets |
| Focus presets | `Config/OrderedWork/focus` | Named hourly focus presets |
| Equipment sets | `Config/OrderedWork/EquipmentSets` | Global equipment sets |
| Zone definitions | `Config/OrderedWork/zones/<key>.json` | Legacy read-only `ZoneDefinition` cache (key, label, color) used only for schema 1/2 and `zoneKey` migration; live zones are the map's RimWorld areas |
| Safe zones | Colony save via `OrderedWorkGameComponent` (`safeZoneNames`, `safeZoneNamesInitialized`) | Ordered logical zone names, max 5 (Round 35 S34; unset effective `[Home]`, explicit empty preserved); legacy `Config/OrderedWork/safe-zones.json` is read-only for one-time migration |
| Pawn policy | Colony save via `OrderedWorkGameComponent` | Per-pawn order, overrides, schedule, zones, safe-zone override and equipment |

## Global profile

```text
WorkConfigProfile
  SchemaVersion
  Profile
  CreatedUtc
  Mods[]
  WorkTypes{defName -> WorkTypeConfig}

WorkTypeConfig
  Vanilla
  Base
  Label
  ActionWord
  Description
  Visible
  Hidden
  EquipmentSetId
  Order
  Mod
  Givers[]
```

Rules:

- `WorkTypes` is a map keyed by `defName`; no split/merge history lists.
- One Giver has one owner across the whole profile.
- `Order` is the display order; gaps normalize on load.
- `reference.json` is the reset baseline, not embedded in each profile.
- `EquipmentSetId` points to one WorkType-role equipment set.
- `Mods` records contributing package IDs for missing/added-mod detection.

## Pawn policy

```text
PawnWorkOrder
  workTypeOrder[]             persisted per-pawn work order
  workOverrides[]
  workGiverOrders[]
  schedulePresetId
  scheduleOverrides[]
  hourFocusOverrides[]
  zones[]                    PawnZoneBinding (mapUniqueId, areaId, areaUniqueId, areaLabel, unrestricted, source, zoneKey)
  safeZoneMode               Inherit | Own (default Inherit)
  safeZoneKeys[]             max 5 normalized zone names (used when Own)
  safeZoneRestore[]          one PawnSafeZoneMemory per map (round 36 S39):
                             { mapUniqueId, hadArea, areaId, areaUniqueId, areaLabel, threatSeen }
  mandatoryEquipmentSetIds[]
  emergencyEquipmentSetIds[]
  principalEquipmentSetIds[]
  equipmentOverrides[]
  inventoryOrder[]
```

Rules:

- `policySchemaVersion` is 5.
- `workTypeOrder[]` is the persisted per-pawn order.
- Hour focus is a sparse overlay; it never rewrites the base order.
- Equipment roles are pawn-scoped. WorkType equipment is global profile state.
- `equipmentOverrides` supports `forced_apparel`, `primary_equipment` and `inventory` (signed delta; retention is always Fixed, legacy Dynamic fields are ignored).
- `inventoryOrder[]` is the persisted per-pawn Required-inventory order. It contains unique Def names and survives save/load.
- `zones[]` is one `PawnZoneBinding` per map: `areaId`/`areaUniqueId`/`areaLabel` for the legacy resolution path plus the additive `zoneKey` (empty on legacy saves); resolution tries the live area id, unique load id, zone name or migrated legacy key, then the saved label fallback.
- `safeZoneMode`/`safeZoneKeys` are additive safe-zone override fields (invalid modes reset to `Inherit`; names trimmed, deduped, `Home` canonicalized and capped at 5 by `PolicyValidation.NormalizeSafeZoneNames`). Records older than policy schema 5 migrate legacy `safeZoneKeys` keys to zone names through `SafeZoneRules.MigrateLegacyNames` and `ZoneDefinitionStore.LegacyKeyToNameMap`.
- `safeZoneRestore[]` (additive, round 36 S39, Scribe key `safeZoneRestore`, `LookMode.Deep`, policy schema stays 5) is the previous allowed area remembered per pawn and map while safe mode owns the restriction: `PawnSafeZoneMemory { mapUniqueId, hadArea, areaId, areaUniqueId, areaLabel, threatSeen }`. `PolicyValidation.NormalizeSafeZoneMemories` keeps one record per map (dropping `mapUniqueId == 0`), trims `areaUniqueId`/`areaLabel` and clears the area fields when `hadArea` is false. Records are saved before the first safe assignment, removed on calm restore, neutralized to `hadArea = false` when the remembered area is deleted, and pruned on dead/destroyed pawns and removed maps.

## Zones and safe zones

```text
ZoneDefinition (legacy, read only)
  SchemaVersion (1)
  Key            logical key derived from the label
  Label
  ColorHex       one of the 8 palette colors
  ModifiedUtc

legacy SafeZoneEntry / SafeZoneMapList (schema 1/2, read only for migration)
  Key            legacy ZoneDefinition key or reserved "home"
  MapName        trimmed map name

OrderedWorkGameComponent (current, per save, Round 35 S34)
  safeZoneNames              up to 5 logical zone names (trimmed, deduped, "Home" canonical)
  safeZoneNamesInitialized   legacy global list already migrated into this save

legacy SafeZoneStore schema 3 (Config/OrderedWork/safe-zones.json, read only)
  Names[]        up to 5 logical zone names, read once per save during migration
```

- Zone identity is the live RimWorld area: each map lists its own `Area_Home` and
  `Area_Allowed` (`ZonePolicyRules.BuildZoneList`, sorted by label, unique id and area id).
  The same zone name is allowed on different maps; duplicate names are checked only within
  the current map (`ZonePolicyRules.IsAreaLabelAvailable`, `ZoneAssignmentService.RenameArea`/
  `TryCreateZoneArea`). Rename/delete/color operate on the actual area (`SetLabel`/`Area.Delete`/
  `SetAreaColor`), colors are always read live from `area.Color`, and `ZoneDefinitionStore` is
  only a read-only legacy cache for migration. Only Home and player-created allowed areas
  (including vanilla `Area 1`/`Area 2`/`Area 3`) are listed/assignable; technical vanilla
  areas (`BuildRoof`, `NoRoof`, `SnowOrSandClear`, `PollutionClear`, etc.) are excluded, never
  assigned and never offered as safe zones (an optional separate view is deferred).
  `ZoneListEntry.Kind` records the entry kind; `CanRenameZone`/`CanDeleteZone`/`CanColorZone`
  allow only `Allowed` zones while `CanUseAreaActions` allows `Allowed` and `Home`;
  `IsZoneEmpty` marks red only an existing zero-cell area. These are derived rules, not stored
  fields.
- Safe zones are one ordered name list stored per save in `OrderedWorkGameComponent`
  (`safeZoneNames` + `safeZoneNamesInitialized`, Round 35 S34; saves no longer share it):
  an unset list resolves to the default `[Home]` (`SafeZoneRules.EffectiveNames`/
  `DefaultNames`), an explicit stored empty list stays empty, and names resolve on the
  current map by trimmed case-insensitive area label (`SafeZoneRules.MatchesAreaName`,
  `ZoneAssignmentService.ResolveSafeZoneArea`; the reserved Home name/key also matches the
  map's `Area_Home`). A name with no area on the current map is `MissingZone` (red row plus a
  tooltip naming it), an existing zero-cell area is `NoSpace`, otherwise `Ok`
  (`SafeZoneRules.ResolveEntryState`). `SafeZoneStore.EnsureInitialized` reads the legacy
  shared `safe-zones.json` (schema 3 names / schema 2 per-map lists / schema 1 entries) once
  per save while the flag is false and copies the resolved names into the component, then
  sets the flag; legacy schemas and per-pawn own lists migrate to names
  (`MigrateLegacyNames`/`MigrateMapLists`); `RenameName` follows area renames and
  `ToggleName` backs safe-zone membership toggling (max 5). Per-pawn `Own` names are
  unchanged. Label-only safe-zone
  rows in the Zone Manager and the Details Own list reorder with the shared
  `UiDragState`/`UiDragGhost` body-gap ghost and tooltip, and right-click or double-click
  removes.
- Assignment is gated by `SafeZoneRules.ShouldAssign`: a missing candidate list or missing
  genuine threat need never applies, a matched safe current zone is a no-op, and a matched
  unsafe current zone or a pawn with no current safe-zone match only changes with a real
  threat need (calm periodic/load checks do nothing; explicit `SafeZoneApi.ApplySafeZone`
  still applies). Round 35 S35: the threat set is strict (`SafeZoneRules.IsRealThreat`: live
  hostile enemy pawns or manhunter pawns only; fires and non-pawn colony-hostile attack
  targets no longer count), the per-map snapshot is invalidated on every trigger and checked
  for freshness (`IsThreatSnapshotFresh`), and explicit apply forces a rebuild. Downed pawns
  are skipped alongside drafted, mental, world/caravan and ineligible pawns, and
  `OrderedWorkLogCategory.SafeZone` (bit 128, in `All`) logs trigger/evaluation/assign/skip
  reasons with trigger, threat counts, cache age, weights, candidate scores and decision
  inputs. Round 36 S39: the falling edge of the map threat state becomes
  `SafeZoneTrigger.Calm` (= 8) and restores a remembered `safeZoneRestore` record (area or
  unrestricted) before any new assignment; a record only restores once `threatSeen` is set,
  is resolved live-only by area id/unique load id (missing → unrestricted), is cleared on
  restore and neutralized on area deletion (`ClearSafeZoneMemoryForArea`).
- The safe-zone weights live in ModSettings XML (`safeZoneDangerWeight` 40, `safeZoneTemperatureWeight` 25, `safeZoneEnvironmentWeight` 15, `safeZoneComfortWeight` 15 since round 36, `safeZoneDistanceWeight` 20, clamped 0..100, total 115), not in the zone files.
- Safe-zone evaluation is pure (`SafeZoneRules`); runtime triggers and the 250-tick tick live in `SafeZoneService`, with the public hooks in `SafeZoneApi`/`SafeZoneTriggers`.

## Equipment sets

```text
EquipmentSet
  SchemaVersion
  Id
  Name
  Role
  WorkTypeDefName
  Cells[]        CellRule -> CellAlternative[]
  InventoryGroups[]  InventoryGroup -> InventoryAlternative[]
```

- One file per set under `Config/OrderedWork/EquipmentSets`.
- Legacy `ClothingPresets` are ignored.
- `EquipmentViewLayout` is view state, separate from gameplay data.

## Save boundaries

- Global profiles, presets and sets are external JSON.
- Pawn policy is in the colony save.
- Pending profile promotion and application follow the startup pipeline.
- Restart remains the safe boundary for generated WorkType definitions and DefDatabase changes.

> Migrated content: see the corresponding feature/operations doc; this reference is retained for lookup.
