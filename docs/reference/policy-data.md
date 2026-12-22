---
title: policy-data
owner: TBD
sources:
  - docs/reference/policy-data.md
verified: 9ba4402
status: stale
---

# Policy data model

Last reviewed: **2026-12-22** (rounds 22-38: zones/safe zones, threat gating, calm/draft restore, global default and additive per-pawn `safeZoneEnabledOverride`; Round 39: layered safe zones — `safeZoneDefaultEnabled`, per-map `SafeZoneMapOverride` blocks, per-pawn `safeZoneMapLists`, policy schema 6; Round 40: map id 0 valid everywhere with -1 unset; Round 41: candidate picker/zone deselect; Round 42: uniform inheritance scope, follow-map-view session switch, single header row; Round 43: unified scope/source control, contextual two-phase resets, hover × removed; Round 44: `Dialog_SafeZoneScopePicker` action buttons, `ResetAllPawnOverrides` added, dynamic title/chip width allocation; Round 45: bold title measurement and dead helper removal; Round 46: `PawnSafeZoneList.enabledOverride` added (schema 7), normal zones inherit the principal map by area name; Round 47: linked maps model replaces source-map inheritance — shared per-save safe config independent of any map plus per-map link overrides, `safeZoneSourceMapUniqueId` retired/cleared after migration, policy schema 8 adds per-pawn shared normal-zone fields (`hasSharedNormalZone`/`sharedNormalZoneUnrestricted`/`sharedNormalZoneArea`), `zones[]` holds per-map overrides only, `NormalZoneResolutionKind` is `None`/`Shared`/`Override`, scope picker has no source heirs and disabled resets; suite 288). Historical speculative model: [archive/policy-data-legacy.md](../explanation/archive/policy-data-legacy.md).

## Scopes

| Scope | Storage | Contents |
|---|---|---|
| Global work profile | `Config/OrderedWork/profiles/<name>.json` | WorkType order, Giver order, split/merge state, visibility, equipment WorkType assignment |
| Work presets | `Config/OrderedWork/WorkPresets` | Named WorkType/Giver order snapshots |
| Schedule presets | `Config/OrderedWork/schedules` | Named 24-slot timetable presets |
| Focus presets | `Config/OrderedWork/focus` | Named hourly focus presets |
| Equipment sets | `Config/OrderedWork/EquipmentSets` | Global equipment sets |
| Zone definitions | `Config/OrderedWork/zones/<key>.json` | Legacy read-only `ZoneDefinition` cache (key, label, color) used only for schema 1/2 and `zoneKey` migration; live zones are the map's RimWorld areas |
| Safe zones | Colony save via `OrderedWorkGameComponent` (`safeZoneNames`/`safeZoneNamesInitialized`, `safeZoneDefaultEnabled`/`safeZoneDefaultEnabledInitialized`, optional per-map `safeZoneMapOverrides`) plus per-pawn `safeZoneMapLists` (`PawnSafeZoneList { mapUniqueId, names, enabledOverride }`)/legacy `safeZoneEnabledOverride` fallback/`safeZoneRestore` | Linked maps: one shared logical-name config (max 5) used by every linked map, optional per-map override block for unlinked maps, per-pawn per-map own list (max 5) + enable override; unset list resolves `[Home]`, explicit empty preserved; legacy `Config/OrderedWork/safe-zones.json` read-only for one-time migration (Round 35 S34 + Round 39 + Round 46 + Round 47) |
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
  zones[]                    per-map normal-zone overrides only (unlinked maps; explicit Unrestricted included)
  hasSharedNormalZone   bool  per-pawn shared normal-zone assignment exists (R47 S76)
  sharedNormalZoneUnrestricted bool  shared assignment is explicit Unrestricted/none
  sharedNormalZoneArea   string  shared normal-zone area name (area-label resolution)
  safeZoneMode               Inherit | Own (default Inherit, legacy fallback/migration)
  safeZoneKeys[]             max 5 normalized zone names (legacy fallback/migration)
  safeZoneMapLists[]         one PawnSafeZoneList per map, presence = Own override:
                             { mapUniqueId, names[] max 5 normalized, enabledOverride Inherit | On | Off }
  safeZoneEnabledOverride    Inherit | On | Off (default Inherit, round 38 S46; legacy fallback)
  safeZoneRestore[]          one PawnSafeZoneMemory per map (round 36 S39):
                             { mapUniqueId, hadArea, areaId, areaUniqueId, areaLabel, threatSeen }
  mandatoryEquipmentSetIds[]
  emergencyEquipmentSetIds[]
  principalEquipmentSetIds[]
  equipmentOverrides[]
  inventoryOrder[]
```

Rules:

- `policySchemaVersion` is 8 (round 47; schema 5 records migrate `safeZoneKeys` once; schema 6 records normalize per-map entries including `enabledOverride`; schema 7 added `PawnSafeZoneList.enabledOverride`; schema 8 records migrate legacy principal-map normal-zone bindings into the shared assignment plus remaining overrides and add the three shared normal-zone fields).
- `workTypeOrder[]` is the persisted per-pawn order.
- Hour focus is a sparse overlay; it never rewrites the base order.
- Equipment roles are pawn-scoped. WorkType equipment is global profile state.
- `equipmentOverrides` supports `forced_apparel`, `primary_equipment` and `inventory` (signed delta; retention is always Fixed, legacy Dynamic fields are ignored).
- `inventoryOrder[]` is the persisted per-pawn Required-inventory order. It contains unique Def names and survives save/load.
- `zones[]` holds per-map normal-zone overrides only in Round 47 (unlinked maps; explicit Unrestricted included); each `PawnZoneBinding` keeps `areaId`/`areaUniqueId`/`areaLabel`/`unrestricted`/`source` plus the additive `zoneKey` (empty on legacy saves), and resolution tries live area id, unique load id, zone name/migrated key, then saved label. Linked maps inherit the pawn's shared normal-zone assignment (`hasSharedNormalZone`/`sharedNormalZoneUnrestricted`/`sharedNormalZoneArea`) by area name; `SafeZoneRules.ResolveNormalZone(hasShared, sharedUnrestricted, sharedAreaName, overrides, mapUniqueId)` returns `NormalZoneResolutionKind` `None`/`Shared`/`Override`, `NormalZoneAreaName`/`NormalizeSharedAreaName` normalize names, and `NormalZoneMigrationResult`/`MigrateNormalZoneBindings` migrate legacy principal-map inheritance once (schema 8: shared derived from the previous principal binding or first/loaded binding; equal overrides dropped, differing kept). `ZonePolicyRules.UpsertBinding` treats map id 0 as valid (only negative unset).
- `safeZoneMode`/`safeZoneKeys` are the legacy pawn-wide additive safe-zone override fields (invalid modes reset to `Inherit`; names trimmed, deduped, `Home` canonicalized and capped at 5 by `PolicyValidation.NormalizeSafeZoneNames`). Records older than policy schema 5 migrate legacy `safeZoneKeys` keys to zone names through `SafeZoneRules.MigrateLegacyNames` and `ZoneDefinitionStore.LegacyKeyToNameMap`; Round 39 keeps them as read/migration fallback while per-map `safeZoneMapLists` (`PawnSafeZoneList { mapUniqueId, names, enabledOverride }`, `LookMode.Deep`, normalized per map by `PolicyValidation.NormalizeSafeZoneMapLists` which drops `< 0` map ids and normalizes `enabledOverride`) become the main per-pawn per-map override. Legacy pawn-wide Own lists copy into entries for currently loaded maps once and clear the legacy fields (`SafeZoneStore.MigrateLegacyPawnLists`); Round 46 `MigrateLegacyPawnEnabledOverrides` migrates legacy pawn-wide `safeZoneEnabledOverride` into loaded-map entries (creating an entry copying the effective map list when missing; never overwriting an explicit per-map enable) and clears the legacy field, remaining fallback without a per-map entry. Effective names = pawn-map Own ?? legacy pawn-wide Own ?? map override ?? global default.
- `safeZoneEnabledOverride` (additive, round 38 S46, Scribe key `safeZoneEnabledOverride`; enum `SafeZoneEnabledOverride` `Inherit`=0/`On`=1/`Off`=2, default `Inherit`) and the per-map `PawnSafeZoneList.enabledOverride` (round 46) are normalized on load by `SafeZoneRules.NormalizeEnabledOverride` (unknown values → `Inherit`). Effective enabled = `SafeZoneRules.EffectivePawnEnabled`: a per-map entry's `enabledOverride` wins (`Inherit` follows the effective map enabled, which is the map override `enabledDefault` when the map is unlinked, else the per-save shared default `safeZoneDefaultEnabled`, seeded once from legacy `OrderedWorkSettings.safeZonesEnabled`, default `false`); only without a per-map entry does legacy pawn-wide `safeZoneEnabledOverride` apply. Global/map toggles never rewrite the fields; only explicit resets clear them (`ShouldResetOverrideForApplyToAll`/`SafeZoneService.ResetAllOverrides`, plus `ResetPawnOverridesOnMap`/`ResetAllPawnOverridesOnMap`/`ResetPawnOverrides`).
- `safeZoneRestore[]` (additive, round 36 S39, Scribe key `safeZoneRestore`, `LookMode.Deep`, policy schema 8 since round 47) is the previous allowed area remembered per pawn and map while safe mode owns the restriction: `PawnSafeZoneMemory { mapUniqueId, hadArea, areaId, areaUniqueId, areaLabel, threatSeen }`. `PolicyValidation.NormalizeSafeZoneMemories` keeps one record per map (round 40: drops only `mapUniqueId < 0`, map id 0 valid like in `NormalizeSafeZoneMapLists`/`NormalizeSafeZoneMapOverrides`), trims `areaUniqueId`/`areaLabel` and clears the area fields when `hadArea` is false. Records are saved before the first safe assignment, removed on calm restore, neutralized to `hadArea = false` when the remembered area is deleted, and pruned on dead/destroyed pawns and removed maps.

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

OrderedWorkGameComponent (current, per save, Round 35 S34 + Round 39 + Round 47)
  safeZoneNames              shared safe-zone config, up to 5 logical zone names (normalized, Home canonical)
  safeZoneNamesInitialized   legacy global list already migrated into this save
  safeZoneDefaultEnabled     per-save shared enabled default (Round 39)
  safeZoneDefaultEnabledInitialized  seeded once from legacy ModSettings.safeZonesEnabled
  safeZoneSourceMapUniqueId  retired legacy field (kept scribed for clean load, read once for
                             normal-zone migration, then cleared by SafeZoneStore.EnsureInitialized)
  safeZoneSourceMapSentinelMigrated  retired legacy sentinel flag (cleared after load)
  safeZoneMapOverrides[]     optional per-map override blocks for unlinked maps (Round 39/47):
                             SafeZoneMapOverride { mapUniqueId, names[], enabledDefault }

PawnWorkOrder (per-pawn linked model, schema 8)
  hasSharedNormalZone        shared normal-zone assignment exists (R47 S76)
  sharedNormalZoneUnrestricted  shared assignment is explicit Unrestricted/none
  sharedNormalZoneArea       shared normal-zone area name (resolved by label)
  zones[]                    per-map normal-zone overrides only (unlinked maps,
                             explicit Unrestricted included)
  safeZoneMapLists[]         PawnSafeZoneList { mapUniqueId, names[] max 5, enabledOverride },
                             presence = Own override (list + enable state)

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
- Safe zones use the linked maps model (Round 47): `OrderedWorkGameComponent` stores ONE
  per-save shared config (`safeZoneNames` + `safeZoneNamesInitialized`, max 5 normalized
  names; `safeZoneDefaultEnabled` + `safeZoneDefaultEnabledInitialized`, seeded once from
  legacy ModSettings `safeZonesEnabled`) independent of any map, plus optional per-map
  override blocks (`safeZoneMapOverrides`: `SafeZoneMapOverride { mapUniqueId, names,
  enabledDefault }`). Every map is linked by default and resolves the shared config; any
  map can be unlinked (`EnableMapOverride` copies the shared list + enabled default) and
  then edits stay isolated (`DisableMapOverride` relinks). `SafeZoneRules.ResolveEditScope(isUniqueMap)`/
  `ResolveEnabledSwitchScope(isUniqueMap)` select `MapOverride` for an unlinked map and
  `GlobalDefault` for a linked map; `SafeZoneStore.PrepareMapEdit` never auto-creates an
  override. `safeZoneSourceMapUniqueId`/`safeZoneSourceMapSentinelMigrated` are retired:
  kept scribed for clean load, the old principal map id is read once by
  `EnsureInitialized` for normal-zone migration and then cleared; source-map resolution
  types/functions (`SafeZoneSourceMap`, `ResolveSourceMapUniqueId`, `IsSourceMapFallback`,
  `SourceMapPriority`, `AllowUniqueMapOverride`, `NormalizeSourceMapUniqueId`, ...) and
  `SafeZoneService.ResolveSourceMap`/`SafeZoneApi.ResolveSourceMap` are removed
  (`SafeZoneApi.ResolveSourceMapUniqueId` is a legacy -1 shim). An unset list resolves to
  the default `[Home]` (`SafeZoneRules.EffectiveNames`/`DefaultNames`), an explicit stored
  empty list stays empty, and names resolve on the current map by trimmed case-insensitive
  area label (`MatchesAreaName`/`ResolveSafeZoneArea`; reserved Home name also matches
  `Area_Home`). A name with no area on the current map is `MissingZone` (red row plus
  tooltip naming it), an existing zero-cell area is `NoSpace`, otherwise `Ok`
  (`ResolveEntryState`). `SafeZoneStore.EnsureInitialized` reads legacy shared
  `safe-zones.json` (schema 3 names / schema 2 per-map lists / schema 1 entries) once per
  save and copies resolved names into the component; legacy schemas/per-pawn own lists
  migrate to names (`MigrateLegacyNames`/`MigrateMapLists`), per-pawn legacy lists copy
  into loaded-map entries once (`MigrateLegacyPawnLists`), legacy pawn-wide enable
  overrides copy into loaded-map entries (`MigrateLegacyPawnEnabledOverrides`), `RenameName`
  follows area renames and `ToggleName` backs safe-zone membership toggling (max 5). Round
  46 adds `PawnSafeZoneList.enabledOverride` (Inherit/On/Off, schema 7); effective names =
  pawn-map Own ?? legacy pawn-wide Own ?? map override (unlinked) ?? shared default and
  effective enabled = per-map entry enable override (Inherit follows effective map enabled)
  ?? legacy pawn-wide override without a per-map entry. Normal zones use the same linked
  model (schema 8): one per-pawn shared assignment (`hasSharedNormalZone`/
  `sharedNormalZoneUnrestricted`/`sharedNormalZoneArea`) inherited by linked maps plus
  per-map overrides (`zones[]` holds overrides only, explicit Unrestricted included);
  `ResolveNormalZone` returns `None`/`Shared`/`Override` (`NormalZoneResolutionKind`) and
  `ZonePolicyRules.UpsertBinding` treats map id 0 as valid. The Zone Manager map row has a
  16 px `UiMiniCheck` next to the map selector (`SafeZoneRules.IsMapLinked`: checked linked,
  unchecked unique; `MapRowCheckSize`/`MapRowCheckX`/`ZoneManagerRects.MapRowCheckRect`);
  the unified scope control shows `Shared` / `Unique for this map` (`ResolveScopeControlState`/
  `ScopeControlLabel`). Clicking opens the standard `Dialog_SafeZoneScopePicker` with only the
  link/override toggle (`CanToggleMapOverride`) and two-phase resets Reset everything
  (`ResetAllOverrides`/`ResetEverything`), Reset all pawn overrides (`ResetAllPawnOverrides`),
  Reset pawn overrides on this map (`ResetAllPawnOverridesOnMap`) and Reset all map overrides
  (`ResetAllMapOverrides`), each disabled while its layer has nothing to reset
  (`ScopeResetDisabledTip`); there is no source-heir list and no source-map fallback
  warning. `Follow map view` is session-only (default OFF, `ShouldFollowMapView` →
  `CameraJumper.TryJump`). Label-only safe-zone rows in the Zone Manager and Details Own
  list reorder with the shared `UiDragState`/`UiDragGhost` body-gap ghost and tooltip and
  remove by right-click only (hover `×` removed; double-click no longer removes). Round 47
  also adds `hasSharedNormalZone`/`sharedNormalZoneUnrestricted`/`sharedNormalZoneArea` to
  `PawnWorkOrder` with policy schema 8, migrates legacy per-map normal-zone bindings once
  (`SafeZoneStore.MigrateNormalZoneBindings`: shared derived from the previous principal
  binding or first/loaded binding; equal overrides dropped), and keeps `zones[]` as
  overrides only.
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
  `enabledDefault`; effective enabled is per-map entry `enabledOverride` (Inherit follows
  effective map enabled) ?? legacy pawn-wide `safeZoneEnabledOverride` only when no per-map
  entry exists.
  Drafting an effectively enabled pawn with a remembered area restores its pre-safe area
  immediately and keeps the memory (`ShouldRestoreForDraft`/`ShouldClearMemoryAfterRestore`;
  calm clears, draft keeps), undraft reactivates under a present threat
  (`ShouldReactivateAfterDraft`), and the equal-score tie-break order is Food, then Comfort,
  then list order. The Zone Manager scope picker's two-phase resets clear only the chosen
  layer (`SafeZoneService.ResetAllMapOverrides` clears all valid map blocks,
  `ResetAllPawnOverrides` clears pawn per-map/legacy own lists, enable overrides and
  normal-zone per-map overrides), while `ResetAllOverrides`/`ResetEverything` clears map
  unique blocks plus the same pawn overrides and normal-zone overrides through the shared
  `ResetPawnOverrides` helper; R46 adds `ResetPawnOverridesOnMap`/`ResetAllPawnOverridesOnMap`
  (and `HasPawnOverridesOnMap`) clearing only one map's per-pawn entries and normal-zone
  overrides.
  Round 43 `SafeZoneService` adds `HasAnyMapOverrides`/`HasAnyPawnOverrides`; Round 44 removes
  `ResetCurrentMapOverride` and adds `ResetAllPawnOverrides` for the scope picker actions.
  The Details `Clipboard` is session-only (`PawnZoneClipboard`) and copies/pastes a pawn's
  full zone config (shared normal-zone assignment, per-map normal-zone overrides, per-map
  own safe lists with `enabledOverride`, legacy enable override) keeping `safeZoneRestore`
  and applying the effective normal zone live; the Details `Reset overrides` button resets
  every zone override of the pawn while keeping the shared normal-zone base.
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
