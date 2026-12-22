---
title: policy-data
owner: TBD
sources:
  - docs/reference/policy-data.md
verified: 9ba4402
status: stale
---

# Policy data model

Last reviewed: **2026-12-22** (rounds 22-38: zones/safe zones, threat gating, calm/draft restore, global default and additive per-pawn `safeZoneEnabledOverride`; Round 39: layered safe zones — `safeZoneDefaultEnabled`, `safeZoneSourceMapUniqueId`, `SafeZoneMapOverride` blocks, per-pawn `safeZoneMapLists`, policy schema 6, uncontrollable eligibility; Round 40: map id 0 valid everywhere with -1 unset and the one-time legacy 0 sentinel migration, source map never keeps a map override; Round 41: candidate picker/zone deselect; Round 42: uniform inheritance scope, follow-map-view session switch, single header row; Round 43: unified scope/source control and deterministic menu (override toggle, contextual two-phase resets, source-heir choices only while inheriting), hover × removed; Round 44: scope/source control opens the standard `Dialog_SafeZoneScopePicker` with action buttons (override toggle, Reset all overrides, Reset pawns, Reset maps), source-heir list only while inheriting, current-map reset removed and `ResetAllPawnOverrides` added; dynamic title/chip width allocation; Round 45: safe-zone title measured with the bold style (`WorkPanel.MeasureBoldWidth`) before allocation, dead safe-zone helpers removed; no persisted changes; suite 281). Historical speculative model: [archive/policy-data-legacy.md](../explanation/archive/policy-data-legacy.md).

## Scopes

| Scope | Storage | Contents |
|---|---|---|
| Global work profile | `Config/OrderedWork/profiles/<name>.json` | WorkType order, Giver order, split/merge state, visibility, equipment WorkType assignment |
| Work presets | `Config/OrderedWork/WorkPresets` | Named WorkType/Giver order snapshots |
| Schedule presets | `Config/OrderedWork/schedules` | Named 24-slot timetable presets |
| Focus presets | `Config/OrderedWork/focus` | Named hourly focus presets |
| Equipment sets | `Config/OrderedWork/EquipmentSets` | Global equipment sets |
| Zone definitions | `Config/OrderedWork/zones/<key>.json` | Legacy read-only `ZoneDefinition` cache (key, label, color) used only for schema 1/2 and `zoneKey` migration; live zones are the map's RimWorld areas |
| Safe zones | Colony save via `OrderedWorkGameComponent` (`safeZoneNames`/`safeZoneNamesInitialized`, `safeZoneDefaultEnabled`/`safeZoneDefaultEnabledInitialized`, `safeZoneSourceMapUniqueId`, `safeZoneMapOverrides`) plus per-pawn `safeZoneMapLists`/`safeZoneEnabledOverride`/`safeZoneRestore` | Layered logical zone names: global default (max 5), optional per-map override block, per-pawn per-map own list (max 5) and enable override; unset list resolves `[Home]`, explicit empty preserved; legacy `Config/OrderedWork/safe-zones.json` read-only for one-time migration (Round 35 S34 + Round 39) |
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
  safeZoneMode               Inherit | Own (default Inherit, legacy fallback/migration)
  safeZoneKeys[]             max 5 normalized zone names (legacy fallback/migration)
  safeZoneMapLists[]         one PawnSafeZoneList per map, presence = Own:
                             { mapUniqueId, names[] max 5 normalized }
  safeZoneEnabledOverride    Inherit | On | Off (default Inherit, round 38 S46)
  safeZoneRestore[]          one PawnSafeZoneMemory per map (round 36 S39):
                             { mapUniqueId, hadArea, areaId, areaUniqueId, areaLabel, threatSeen }
  mandatoryEquipmentSetIds[]
  emergencyEquipmentSetIds[]
  principalEquipmentSetIds[]
  equipmentOverrides[]
  inventoryOrder[]
```

Rules:

- `policySchemaVersion` is 6 (round 39; schema 5 records migrate `safeZoneKeys` once).
- `workTypeOrder[]` is the persisted per-pawn order.
- Hour focus is a sparse overlay; it never rewrites the base order.
- Equipment roles are pawn-scoped. WorkType equipment is global profile state.
- `equipmentOverrides` supports `forced_apparel`, `primary_equipment` and `inventory` (signed delta; retention is always Fixed, legacy Dynamic fields are ignored).
- `inventoryOrder[]` is the persisted per-pawn Required-inventory order. It contains unique Def names and survives save/load.
- `zones[]` is one `PawnZoneBinding` per map: `areaId`/`areaUniqueId`/`areaLabel` for the legacy resolution path plus the additive `zoneKey` (empty on legacy saves); resolution tries the live area id, unique load id, zone name or migrated legacy key, then the saved label fallback.
- `safeZoneMode`/`safeZoneKeys` are the legacy pawn-wide additive safe-zone override fields (invalid modes reset to `Inherit`; names trimmed, deduped, `Home` canonicalized and capped at 5 by `PolicyValidation.NormalizeSafeZoneNames`). Records older than policy schema 5 migrate legacy `safeZoneKeys` keys to zone names through `SafeZoneRules.MigrateLegacyNames` and `ZoneDefinitionStore.LegacyKeyToNameMap`; Round 39 keeps them as read/migration fallback while per-map `safeZoneMapLists` (`PawnSafeZoneList { mapUniqueId, names }`, `LookMode.Deep`, normalized per map by `PolicyValidation.NormalizeSafeZoneMapLists`) become the main per-pawn list override. Legacy pawn-wide Own lists copy into entries for currently loaded maps once and clear the legacy fields (`SafeZoneStore.MigrateLegacyPawnLists`); effective names = pawn-map Own ?? legacy pawn-wide Own ?? map override ?? global default.
- `safeZoneEnabledOverride` (additive, round 38 S46, Scribe key `safeZoneEnabledOverride`, policy schema stays 6 from round 39; enum `SafeZoneEnabledOverride` `Inherit`=0/`On`=1/`Off`=2, default `Inherit`) is normalized on load by `SafeZoneRules.NormalizeEnabledOverride` (unknown values → `Inherit`). Effective enabled is `SafeZoneRules.IsEnabled(globalDefault, hasMapOverride, mapEnabledDefault, pawnOverride)` — explicit `On`/`Off` wins, then the map's unique enabled default when the map has an override, then the per-save global default (`safeZoneDefaultEnabled`, seeded once from legacy `OrderedWorkSettings.safeZonesEnabled`, default `false`); global/map toggles never rewrite the field, and only the explicit reset clears it (`ShouldResetOverrideForApplyToAll`/`SafeZoneService.ResetAllOverrides`, which also clears map unique blocks and pawn per-map/legacy own lists).
- `safeZoneRestore[]` (additive, round 36 S39, Scribe key `safeZoneRestore`, `LookMode.Deep`, policy schema stays 6 since round 39) is the previous allowed area remembered per pawn and map while safe mode owns the restriction: `PawnSafeZoneMemory { mapUniqueId, hadArea, areaId, areaUniqueId, areaLabel, threatSeen }`. `PolicyValidation.NormalizeSafeZoneMemories` keeps one record per map (round 40: drops only `mapUniqueId < 0`, map id 0 is valid like in `NormalizeSafeZoneMapLists`/`NormalizeSafeZoneMapOverrides`), trims `areaUniqueId`/`areaLabel` and clears the area fields when `hadArea` is false. Records are saved before the first safe assignment, removed on calm restore, neutralized to `hadArea = false` when the remembered area is deleted, and pruned on dead/destroyed pawns and removed maps.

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

OrderedWorkGameComponent (current, per save, Round 35 S34 + Round 39)
  safeZoneNames              global default, up to 5 logical zone names (normalized, Home canonical)
  safeZoneNamesInitialized   legacy global list already migrated into this save
  safeZoneDefaultEnabled     per-save global default enabled (Round 39)
  safeZoneDefaultEnabledInitialized  seeded once from legacy ModSettings.safeZonesEnabled
  safeZoneSourceMapUniqueId  source map choice, -1 = automatic (Round 40; map id 0 is valid)
  safeZoneSourceMapSentinelMigrated  legacy 0 sentinel migrated to -1 once (Round 40)
  safeZoneMapOverrides[]     optional per-map overrides (Round 39), never kept for the source map:
                             SafeZoneMapOverride { mapUniqueId, names[], enabledDefault }

PawnWorkOrder (represents per-pawn per-map lists in the save)
  safeZoneMapLists[]         PawnSafeZoneList { mapUniqueId, names[] max 5 }, presence = Own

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
- Safe zones are layered per save: `OrderedWorkGameComponent` stores the global default
  names (`safeZoneNames` + `safeZoneNamesInitialized`), the global default enabled
  (`safeZoneDefaultEnabled` + `safeZoneDefaultEnabledInitialized`, seeded once from the
  legacy ModSettings `safeZonesEnabled`), the source-map choice (`safeZoneSourceMapUniqueId`,
  -1 = automatic first settlement/player-home map; a legacy stored 0 migrates once to -1 via
  `safeZoneSourceMapSentinelMigrated`, and map id 0 is a valid source/override/list key;
  resolution uses `Find.Maps`, `map.IsPlayerHome`, `map.Parent is Settlement` and
  `map.uniqueID`, prioritizing available settlement/home maps then first available) and
  optional per-map override blocks (`safeZoneMapOverrides`: `SafeZoneMapOverride { mapUniqueId,
  names, enabledDefault }`; enabling copies inherited list + enabled default, disabling
  deletes the block, and the source map never uses or keeps a block). An unset
  list resolves to the default `[Home]` (`SafeZoneRules.EffectiveNames`/`DefaultNames`), an
  explicit stored empty list stays empty, and names resolve on the current map by trimmed
  case-insensitive area label (`MatchesAreaName`/`ResolveSafeZoneArea`; reserved Home name
  also matches `Area_Home`). A name with no area on the current map is `MissingZone` (red row
  plus tooltip naming it), an existing zero-cell area is `NoSpace`, otherwise `Ok`
  (`ResolveEntryState`). `SafeZoneStore.EnsureInitialized` reads the legacy shared
  `safe-zones.json` (schema 3 names / schema 2 per-map lists / schema 1 entries) once per
  save while the flag is false and copies resolved names into the component; legacy schemas
  and per-pawn own lists migrate to names (`MigrateLegacyNames`/`MigrateMapLists`), per-pawn
  legacy lists copy into loaded-map entries once (`MigrateLegacyPawnLists`), `RenameName`
  follows area renames in global, map override and pawn lists, and `ToggleName` backs
  safe-zone membership toggling (max 5). Round 42 keeps the same persisted
  fields: `ResolveEditScope(isUniqueMap, isSourceMap)` is uniform (`GlobalDefault` when the
  source map or map inherits; `MapOverride` only when an override is active), `ResolveEnabledSwitchScope`
  delegates to it, `SafeZoneStore.PrepareMapEdit` never auto-creates an override
  (`EditAutoIsolatesMap` removed), and the source map still cannot enable/keep one. The
  Zone Manager's unified scope/source control shows the source map name while inheriting or
  `Own for this map` while overriding (never the source name); clicking it opens the
  standard `Dialog_SafeZoneScopePicker` with the override toggle (`CanToggleMapOverride`), source-heir
  choices only while inheriting, and two-phase resets (`ResetAllOverrides`,
  `ResetAllPawnOverrides`, `ResetAllMapOverrides`; round 44 removed `ResetCurrentMapOverride`);
  `Follow map view` is session-only (default OFF, `ShouldFollowMapView` →
  `CameraJumper.TryJump`) and not persisted. Label-only safe-zone rows in the Zone Manager
  and the Details Own list reorder with the shared `UiDragState`/`UiDragGhost` body-gap ghost
  and tooltip and remove by right-click only (hover `×` removed; double-click no longer
  removes). Round 43 and 44 add no persisted fields.
- Assignment is gated by `SafeZoneRules.ShouldAssign`: a missing candidate list or missing
  genuine threat need never applies, a matched safe current zone is a no-op, and a matched
  unsafe current zone or a pawn with no current safe-zone match only changes with a real
  threat need (calm periodic/load checks do nothing; explicit `SafeZoneApi.ApplySafeZone`
  still applies). Round 35 S35: the threat set is strict (`SafeZoneRules.IsRealThreat`: live
  hostile enemy pawns or manhunter pawns only; fires and non-pawn colony-hostile attack
  targets no longer count), the per-map snapshot is invalidated on every trigger and checked
  for freshness (`IsThreatSnapshotFresh`), and explicit apply forces a rebuild. Round 39 keeps
  mental, downed and incapable pawns eligible (they receive the allowed area so they head to
  the safe zone on recovery); prisoners, world/caravan and other ineligible pawns are skipped,
  and drafted pawns are not assigned (draft restore returns a drafted pawn with a remembered
  area to its pre-safe area while keeping the memory);
  `OrderedWorkLogCategory.SafeZone` (bit 128, in `All`) logs trigger/evaluation/assign/skip
  reasons with trigger, threat counts, cache age, weights, candidate scores and decision
  inputs. Round 36 S39: the falling edge of the map threat state becomes
  `SafeZoneTrigger.Calm` (= 8) and restores a remembered `safeZoneRestore` record (area or
  unrestricted) before any new assignment; a record only restores once `threatSeen` is set,
  is resolved live-only by area id/unique load id (missing → unrestricted), is cleared on
  restore and neutralized on area deletion (`ClearSafeZoneMemoryForArea`). Round 37/38/39: the
  default lives per save (`safeZoneDefaultEnabled`, seeded once from ModSettings
  `safeZonesEnabled`, default `false`) with `safeZoneEnabledOverride` and optional map unique
  `enabledDefault`; effective enabled is `pawn override ?? map unique enabled ?? global default`.
  Drafting an effectively enabled pawn with a remembered area restores its pre-safe area
  immediately and keeps the memory (`ShouldRestoreForDraft`/`ShouldClearMemoryAfterRestore`;
  calm clears, draft keeps), undraft reactivates under a present threat
  (`ShouldReactivateAfterDraft`), and the equal-score tie-break order is Food, then Comfort,
  then list order. The Zone Manager scope picker's two-phase resets clear only the chosen
  layer (`SafeZoneService.ResetAllMapOverrides` clears all valid map blocks,
  `ResetAllPawnOverrides` clears pawn per-map/legacy own lists and explicit enable overrides),
  while `ResetAllOverrides` clears map unique blocks plus the same pawn overrides through the
  shared `ResetPawnOverrides` helper.
  Round 43 `SafeZoneService` adds `HasAnyMapOverrides`/`HasAnyPawnOverrides`; Round 44 removes
  `ResetCurrentMapOverride` and adds `ResetAllPawnOverrides` for the scope picker actions.
  The Details `Clipboard` is session-only (`PawnZoneClipboard`) and copies/pastes a pawn's
  full zone config (per-map bindings, per-map own safe lists, enable override).
- The safe-zone weights live in ModSettings XML (`safeZoneDangerWeight` 40, `safeZoneTemperatureWeight` 25, `safeZoneEnvironmentWeight` 15, `safeZoneComfortWeight` 15 since round 36, `safeZoneDistanceWeight` 20, clamped 0..100, total 115), not in the zone files. `safeZonesEnabled` in ModSettings is now only the one-time seed for a save's `safeZoneDefaultEnabled`; the General checkbox and Zone Manager switch read/write the per-save value through `SafeZoneStore`.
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
