---
title: policy-data
owner: TBD
sources:
  - docs/reference/policy-data.md
verified: 2ab492e
status: current
---

# Policy data model

Last reviewed: **2026-12-22** (rounds 22-38: zones/safe zones, threat gating, calm/draft restore, global default and per-pawn `safeZoneEnabledOverride`; Round 39-45: layered safe-zone overrides per save, map id 0 valid with -1 unset, scope picker/resets, follow-map-view, dynamic header allocation and bold title measurement, dead-helper cleanup; Round 46: `PawnSafeZoneList.enabledOverride`, normal-zone principal inheritance; Round 47: linked maps model replaces source-map inheritance — shared per-save safe config independent of any map plus per-map link overrides, policy schema 8 added shared normal-zone fields and `zones[]` holds overrides only; Round 48: zones/safe-zone module legacy removal (no legacy saves accepted, breaking) — `SafeZoneStore` legacy `safe-zones.json`/migrations removed, `ZoneDefinitionStore.LegacyKeyToNameMap` removed, `PawnWorkOrder` legacy pawn-wide fields removed (policy schema 9), `AbysmalOrderedWorkGameComponent` retired source-map/init fields removed, shared list defaults `[Home]` on null and explicit empty preserved, new saves default enabled Off with no ModSettings seeding; Round 49: apply-all dialog renamed **Assign Area to All Colonists** (no Cancel — X/Esc; side-by-side equal-width **Assign all**/**Unlink & assign all** via `PresetDialogMetrics.SideBySideWidths`, explicit scope tooltips) and localized vanilla area default names (`AreaDefaultLabel` base via `ZoneAssignmentService.DefaultAreaName`/`ZonePolicyRules.NextDefaultAreaName`/`FormatDefaultAreaName`/`NormalizeAreaLabelFormat`, vanilla `AreaManager.TryMakeNewAllowed`); suite 288; Round 50: zones/safe-zone module refactored into partial files (`SafeZoneRules` `.Effective`/`.Scope`/`.Zones`, `SafeZoneService` `.Resolution`/`.Lifecycle`, `ZoneAssignmentService` `.Assign`/`.Resolve`, `Dialog_ZoneManager` `.List`/`.SafeZones`/`.MapActions`, `Dialog_WorkControlDetails.Zone` `.Normal`/`.Safe`/`.Clipboard`) with shared helpers (`SafeZoneStore` lookups/effective helpers, `ZoneAssignmentService.IsUsablePawn`/`MatchesAreaIdentity`, `ZoneUiText`, `ZoneColorUi.UnrestrictedSwatch`, `ZoneManagerRects.RowSwatchRect`, `UiPresetDialog.DrawMessage`, scope-picker `TwoPhaseLabel`/`ResetTooltip`) and dead code removed (`ZoneDefinitionStore.cs` deleted, `ZoneDefinition`/`FindDefinition`/`ResolveBindingZoneLabel`/label-only fallback/definitions plumbing removed from `ZonePolicyRules`, legacy `ResolveArea` overload, `SafeZoneStore`/`ZoneAssignmentService`/`UiSpacing`/`WorkPanel` dead members, dead key `AbysmalOrderedWork.Zone.Manager.SafeZoneDragTip`); behavior unchanged; suite 288; Round 51: legacy cleanup audit removed persisted `forced_apparel`/`inventory` override fields, equipment set schema<3 migration, legacy settings/anchor migrations, `PolicySource.Legacy`, `PassionWeightPolicy` version migration and dead Config helpers; suite 288; Round 52: post-work restore and session-end inventory trim implemented (`PawnWorkOrder.pendingWorkRestore`, policy schema 10), suite 289). Historical speculative model: [archive/policy-data-legacy.md](../explanation/archive/policy-data-legacy.md).

## Scopes

| Scope | Storage | Contents |
|---|---|---|
| Global work profile | `Config/AbysmalOrderedWork/profiles/<name>.json` | WorkType order, Giver order, split/merge state, visibility, equipment WorkType assignment |
| Work presets | `Config/AbysmalOrderedWork/WorkPresets` | Named WorkType/Giver order snapshots |
| Schedule presets | `Config/AbysmalOrderedWork/schedules` | Named 24-slot timetable presets |
| Focus presets | `Config/AbysmalOrderedWork/focus` | Named hourly focus presets |
| Equipment sets | `Config/AbysmalOrderedWork/EquipmentSets` | Global equipment sets |
| Zone definitions (removed) | none | Round 50 deleted `ZoneDefinitionStore` and the `ZoneDefinition`/`FindDefinition`/`ResolveBindingZoneLabel` plumbing, so `Config/AbysmalOrderedWork/zones/<key>.json` is no longer read or written; live zones are the map's RimWorld areas |
| Safe zones | Colony save via `AbysmalOrderedWorkGameComponent` (`safeZoneNames`, `safeZoneDefaultEnabled`, optional per-map `safeZoneMapOverrides`) plus per-pawn `safeZoneMapLists` (`PawnSafeZoneList { mapUniqueId, names, enabledOverride }`)/`safeZoneRestore` | Linked maps: one shared logical-name config (max 5) used by every linked map, optional per-map override block for unlinked maps, per-pawn per-map own list (max 5) + enable override; unset list resolves `[Home]`, explicit empty preserved; module no longer accepts legacy saves (Round 48 removed `safe-zones.json` read/migrations) |
| Pawn policy | Colony save via `AbysmalOrderedWorkGameComponent` | Per-pawn order, overrides, schedule, zones, safe-zone override and equipment |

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
  hasSharedNormalZone   bool  per-pawn shared normal-zone assignment exists
  sharedNormalZoneUnrestricted bool  shared assignment is explicit Unrestricted/none
  sharedNormalZoneArea   string  shared normal-zone area name (area-label resolution)
  safeZoneMapLists[]         one PawnSafeZoneList per map, presence = Own override:
                             { mapUniqueId, names[] max 5 normalized, enabledOverride Inherit | On | Off }
  safeZoneRestore[]          one PawnSafeZoneMemory per map (round 36 S39):
                             { mapUniqueId, hadArea, areaId, areaUniqueId, areaLabel, threatSeen }
  mandatoryEquipmentSetIds[]
  emergencyEquipmentSetIds[]
  principalEquipmentSetIds[]
  equipmentOverrides[]
  inventoryOrder[]
  pendingWorkRestore { workTypeDefName, mapUniqueId, sessionId, anchorThingId,
                       hasOrigin, originX, originZ, recordedTick, graceUntilTick }
```

Rules:

- `policySchemaVersion` is 10: schema 9 removed the legacy pawn-wide safe-zone fields and older migration path; schema 10 adds additive `PendingWorkRestore` persistence with normalization only (blank/invalid sessions reset to empty, no legacy migration).
- `workTypeOrder[]` is the persisted per-pawn order.
- Hour focus is a sparse overlay; it never rewrites the base order.
- Equipment roles are pawn-scoped. WorkType equipment is global profile state.
- `equipmentOverrides` supports `primary_equipment` (defName) and the inventory group kinds `inventoryGroup` (groupId + signed count delta) and `inventoryGroupAdd`/`inventoryGroupRemove`/`inventoryGroupOrder` (groupId + defName). Legacy def-based `inventory` and persisted `forced_apparel` overrides are dropped on normalize; vanilla `OutfitForcedHandler` is the only source of forced apparel.
- `inventoryOrder[]` is the persisted per-pawn Required-inventory order. It contains unique Def names and survives save/load.
- `pendingWorkRestore` is the persisted post-work restore session (Scribe key `pendingWorkRestore`, `LookMode.Deep` style nested `IExposable` fields): `workTypeDefName`, `mapUniqueId` (-1 unset; 0 valid), `sessionId`, `anchorThingId` (0 none), `hasOrigin`/`originX`/`originZ`, `recordedTick` and `graceUntilTick`. Normalization trims names/session, clamps unset/negative ids/ticks, and resets incomplete records. The runtime flow keeps the WorkType name even when a Def is missing and skips missing defs safely.
- `zones[]` holds per-map normal-zone overrides only (unlinked maps; explicit Unrestricted included); each `PawnZoneBinding` keeps `areaId`/`areaUniqueId`/`areaLabel`/`unrestricted`/`source` plus the additive `zoneKey`, and resolution tries live area id, unique load id, then a non-empty `zoneKey` matched as a zone name (`SafeZoneRules.MatchesAreaName`); the legacy definition lookup and the label-only fallback were removed in Round 50. Linked maps inherit the pawn's shared normal-zone assignment (`hasSharedNormalZone`/`sharedNormalZoneUnrestricted`/`sharedNormalZoneArea`) by area name; `SafeZoneRules.ResolveNormalZone(hasShared, sharedUnrestricted, sharedAreaName, overrides, mapUniqueId)` returns `NormalZoneResolutionKind` `None`/`Shared`/`Override`, and `NormalZoneAreaName`/`NormalizeSharedAreaName` normalize names. Legacy normal-zone migration was removed in Round 48. `ZonePolicyRules.UpsertBinding` treats map id 0 as valid (only negative unset).
- Per-map `safeZoneMapLists` (`PawnSafeZoneList { mapUniqueId, names, enabledOverride }`, `LookMode.Deep`, normalized per map by `PolicyValidation.NormalizeSafeZoneMapLists` which drops `< 0` map ids and normalizes `enabledOverride`) are the only per-pawn safe-zone override fields. Round 48 removed the legacy pawn-wide `safeZoneMode`/`safeZoneKeys`/`safeZoneEnabledOverride` fields, key-name migration and all migration helpers; names are trimmed, deduped, `Home` canonicalized and capped at 5 by `PolicyValidation.NormalizeSafeZoneNames`. Effective names = pawn-map Own ?? map override ?? shared default.
- `PawnSafeZoneList.enabledOverride` (`Inherit`/`On`/`Off`, round 46) is normalized on load by `SafeZoneRules.NormalizeEnabledOverride` (unknown values → `Inherit`). Effective enabled = `SafeZoneRules.EffectivePawnEnabled`: a per-map entry's `enabledOverride` wins (`Inherit` follows the effective map enabled, which is the map override `enabledDefault` when the map is unlinked, else the per-save shared default `safeZoneDefaultEnabled`, default Off with no ModSettings seeding). Global/map toggles never rewrite the fields; only explicit resets clear them (`SafeZoneService.ResetAllOverrides`, plus `ResetPawnOverridesOnMap`/`ResetAllPawnOverridesOnMap`/`ResetPawnOverrides`).
- `safeZoneRestore[]` (additive, round 36 S39, Scribe key `safeZoneRestore`, `LookMode.Deep`) is the previous allowed area remembered per pawn and map while safe mode owns the restriction: `PawnSafeZoneMemory { mapUniqueId, hadArea, areaId, areaUniqueId, areaLabel, threatSeen }`. `PolicyValidation.NormalizeSafeZoneMemories` keeps one record per map (drops only `mapUniqueId < 0`, map id 0 valid like in `NormalizeSafeZoneMapLists`/`NormalizeSafeZoneMapOverrides`), trims `areaUniqueId`/`areaLabel` and clears the area fields when `hadArea` is false. Records are saved before the first safe assignment, removed on calm restore, neutralized to `hadArea = false` when the remembered area is deleted, and pruned on dead/destroyed pawns and removed maps.

## Zones and safe zones

```text
AbysmalOrderedWorkGameComponent (current, per save, Round 48)
  safeZoneNames              shared safe-zone config, up to 5 logical zone names (normalized, Home canonical;
                             null on load defaults to [Home], explicit empty preserved)
  safeZoneDefaultEnabled     per-save shared enabled default (default false/Off, no ModSettings seeding)
  safeZoneMapOverrides[]     optional per-map override blocks for unlinked maps:
                             SafeZoneMapOverride { mapUniqueId, names[], enabledDefault }

PawnWorkOrder (per-pawn linked model, schema 10)
  hasSharedNormalZone        shared normal-zone assignment exists
  sharedNormalZoneUnrestricted  shared assignment is explicit Unrestricted/none
  sharedNormalZoneArea       shared normal-zone area name (resolved by label)
  zones[]                    per-map normal-zone overrides only (unlinked maps,
                             explicit Unrestricted included)
  safeZoneMapLists[]         PawnSafeZoneList { mapUniqueId, names[] max 5, enabledOverride },
                             presence = Own override (list + enable state)
  safeZoneRestore[]          PawnSafeZoneMemory { mapUniqueId, hadArea, areaId, areaUniqueId,
                             areaLabel, threatSeen } (one per map)
```

- The zones/safe-zone module **no longer accepts legacy saves** (breaking, Round 48): the
  legacy shared `Config/AbysmalOrderedWork/safe-zones.json` read and all schema/pawn migrations are
  removed, as are `ZoneDefinitionStore.LegacyKeyToNameMap`, legacy pawn-wide
  `PawnWorkOrder` fields and the retired source-map/initialization fields on
  `AbysmalOrderedWorkGameComponent` (policy schema 10; schema 9 removed the legacy pawn-wide fields, and schema 10 adds additive `pendingWorkRestore` with normalization only). Round 50 deleted `ZoneDefinitionStore.cs`
  and the `ZoneDefinition`/`FindDefinition`/`ResolveBindingZoneLabel` plumbing plus the
  label-only binding fallback, so no legacy zone definition files are read. The remaining
  legacy follow-up audit items outside this module were resolved in Round 51 (see
  `odd/tasks/legacy-cleanup-audit.md`).
- Zone identity is the live RimWorld area: each map lists its own `Area_Home` and
  `Area_Allowed` (`ZonePolicyRules.BuildZoneList`, sorted by label, unique id and area id).
  The same zone name is allowed on different maps; duplicate names are checked only within
  the current map (`ZonePolicyRules.IsAreaLabelAvailable`, `ZoneAssignmentService.RenameArea`/
  `TryCreateZoneArea`). Empty-name creation picks the next map-local free localized vanilla
  default name from the vanilla `AreaDefaultLabel` base (`Area {0}`/`Área {0}`) through
  `ZonePolicyRules.NextDefaultAreaName`/`FormatDefaultAreaName`/`NormalizeAreaLabelFormat`
  and `ZoneAssignmentService.DefaultAreaName`, creating the area through vanilla
  `AreaManager.TryMakeNewAllowed`. Rename/delete/color operate on the actual area (`SetLabel`/`Area.Delete`/
  `SetAreaColor`), colors are always read live from `area.Color`, and no zone definition
  store exists since Round 50 deleted `ZoneDefinitionStore`. Only Home and
  player-created allowed areas (including vanilla `Area 1`/`Area 2`/`Area 3`) are
  listed/assignable; technical vanilla areas (`BuildRoof`, `NoRoof`, `SnowOrSandClear`,
  `PollutionClear`, etc.) are excluded, never assigned and never offered as safe zones (an
  optional separate view is deferred). `ZoneListEntry.Kind` records the entry kind;
  `CanRenameZone`/`CanDeleteZone`/`CanColorZone` allow only `Allowed` zones while
  `CanUseAreaActions` allows `Allowed` and `Home`; `IsZoneEmpty` marks red only an existing
  zero-cell area. These are derived rules, not stored fields.
- Safe zones use the linked maps model: `AbysmalOrderedWorkGameComponent` stores ONE per-save shared
  config (`safeZoneNames` max 5 normalized names, default `[Home]` when unset/null, explicit
  empty preserved; `safeZoneDefaultEnabled` default Off) independent of any map, plus
  optional per-map override blocks (`safeZoneMapOverrides`: `SafeZoneMapOverride {
  mapUniqueId, names, enabledDefault }`). Every map is linked by default and resolves the
  shared config; any map can be unlinked (`EnableMapOverride` copies the shared list +
  enabled default) and then edits stay isolated (`DisableMapOverride` relinks).
  `SafeZoneRules.ResolveEditScope(isUniqueMap)`/`ResolveEnabledSwitchScope(isUniqueMap)`
  select `MapOverride` for an unlinked map and `GlobalDefault` for a linked map;
  `SafeZoneStore.PrepareMapEdit` never auto-creates an override. The
  `SafeZoneApi.ResolveSourceMapUniqueId` legacy -1 shim is the only source-map remnant.
  Names resolve on the current map by trimmed case-insensitive area label
  (`MatchesAreaName`/`ResolveSafeZoneArea`; reserved Home name also matches `Area_Home`); a
  name with no area on the current map is `MissingZone` (red row plus tooltip naming it), an
  existing zero-cell area is `NoSpace`, otherwise `Ok` (`ResolveEntryState`). `RenameName`
  follows area renames and `ToggleName` backs safe-zone membership toggling (max 5).
- Normal zones use the linked model: one per-pawn shared assignment
  (`hasSharedNormalZone`/`sharedNormalZoneUnrestricted`/`sharedNormalZoneArea`) inherited by
  linked maps plus per-map overrides (`zones[]` holds overrides only, explicit Unrestricted
  included); `SafeZoneRules.ResolveNormalZone` returns `None`/`Shared`/`Override`
  (`NormalZoneResolutionKind`), and `ZonePolicyRules.UpsertBinding` treats map id 0 as
  valid. Apply-to-all normal zone has link-aware semantics (`SafeZoneApi.AssignNormalZoneToAllPawns`,
  `SafeZoneRules.ResolveNormalZoneApplyAllMode`/`ApplyAllNormalZoneAffectsLinkedMaps`,
  `NormalZoneApplyAllPlan`) plus an explicit unlink-and-assign action
  (`SafeZoneApi.UnlinkMapAndAssignNormalZoneToAllPawns`). The Zone Manager exposes this
  through a global **Assign Area to All Colonists** action opening modal
  `Dialog_ZoneManagerApplyAllNormalZone` (no Cancel — X/Esc; side-by-side equal-width
  **Assign all** / **Unlink & assign all** via `PresetDialogMetrics.SideBySideWidths`,
  explicit scope tooltips); map safe-zone config is only behind the unified
  scope control (`Shared`/`Unique for this map`, `Dialog_SafeZoneScopePicker` with the
  link/override toggle and two-phase resets). Round 48 removed the map-selector link
  `UiMiniCheck` and its metrics. The Details Zone module uses switch rows (`Unique for this
  map: On/Off` for normal zones, `Own override: On/Off` for safe zones) with whole-pawn
  `Reset overrides` and `Clipboard` directly visible; the per-map reset and
  `Dialog_PawnZoneScopePicker` are removed.
- Assignment is gated by `SafeZoneRules.ShouldAssign`: a missing candidate list or missing
  genuine threat need never applies, a matched safe current zone is a no-op, and a matched
  unsafe current zone or a pawn with no current safe-zone match only changes with a real
  threat need (calm periodic/load checks do nothing; explicit `SafeZoneApi.ApplySafeZone`
  still applies). The threat set is strict (`SafeZoneRules.IsRealThreat`: live hostile enemy
  pawns or manhunter pawns only), the per-map snapshot is invalidated on every trigger and
  checked for freshness (`IsThreatSnapshotFresh`), and explicit apply forces a rebuild.
  Mental, downed and incapable pawns stay eligible; prisoners, world/caravan and other
  ineligible pawns are skipped, and drafted pawns are not assigned (draft restore returns a
  drafted pawn with a remembered area to its pre-safe area while keeping the memory).
  `AbysmalOrderedWorkLogCategory.SafeZone` (bit 128, in `All`) logs trigger/evaluation/assign/skip
  reasons with trigger, threat counts, cache age, weights, candidate scores and decision
  inputs. Calm restore uses the falling edge of the map threat state
  (`SafeZoneTrigger.Calm = 8`) to restore a remembered `safeZoneRestore` record (area or
  unrestricted), neutralized on area deletion and pruned on dead/destroyed pawns and removed
  maps. Effective enabled is per-pawn per-map `PawnSafeZoneList.enabledOverride` (Inherit
  follows effective map enabled: unlinked override `enabledDefault`, else shared default).
  The Details `Clipboard` is session-only (`PawnZoneClipboard`) and copies/replaces a pawn's
  full zone config (shared normal-zone assignment, per-map normal-zone overrides, per-map
  own safe lists with `enabledOverride`), keeping `safeZoneRestore` and applying the
  effective normal zone live; the Details whole-pawn `Reset overrides` button resets every
  zone override of the pawn while keeping the shared normal-zone base.
- The safe-zone weights live in ModSettings XML (`safeZoneDangerWeight` 40,
  `safeZoneTemperatureWeight` 25, `safeZoneEnvironmentWeight` 15, `safeZoneComfortWeight` 15,
  `safeZoneDistanceWeight` 20, clamped 0..100, total 115), not in the zone files. The
  General checkbox and Zone Manager switch read/write the per-save `safeZoneDefaultEnabled`
  through `SafeZoneStore`.
- Safe-zone evaluation is pure (`SafeZoneRules`); runtime triggers and the 250-tick tick live
  in `SafeZoneService`, with the public hooks in `SafeZoneApi`/`SafeZoneTriggers`.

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

- One file per set under `Config/AbysmalOrderedWork/EquipmentSets`.
- Only the current schema version (3) is accepted; older set files are rejected and legacy
  `ClothingPresets` are not read.
- `EquipmentViewLayout` is view state, separate from gameplay data.

## Save boundaries

- Global profiles, presets and sets are external JSON.
- Pawn policy is in the colony save.
- Pending profile promotion and application follow the startup pipeline.
- Restart remains the safe boundary for generated WorkType definitions and DefDatabase changes.

> Migrated content: see the corresponding feature/operations doc; this reference is retained for lookup.
