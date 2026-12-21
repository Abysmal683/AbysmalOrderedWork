---
title: policy-data
owner: TBD
sources:
  - docs/reference/policy-data.md
verified: 9ba4402
status: stale
---

# Policy data model

Last reviewed: **2026-12-21** (rounds 22-33: zone permissions/preview, safe-zone threat gating/logging, Work Control zone paint, scrollable zone picker). Historical speculative model: [archive/policy-data-legacy.md](../explanation/archive/policy-data-legacy.md).

## Scopes

| Scope | Storage | Contents |
|---|---|---|
| Global work profile | `Config/OrderedWork/profiles/<name>.json` | WorkType order, Giver order, split/merge state, visibility, equipment WorkType assignment |
| Work presets | `Config/OrderedWork/WorkPresets` | Named WorkType/Giver order snapshots |
| Schedule presets | `Config/OrderedWork/schedules` | Named 24-slot timetable presets |
| Focus presets | `Config/OrderedWork/focus` | Named hourly focus presets |
| Equipment sets | `Config/OrderedWork/EquipmentSets` | Global equipment sets |
| Zone definitions | `Config/OrderedWork/zones/<key>.json` | Global `ZoneDefinition` (key, label, color) |
| Safe zones | `Config/OrderedWork/safe-zones.json` | Per-map-name ordered `SafeZoneEntry` lists, max 5 each (schema 2; unset maps effective `[Home]`, explicit empty preserved) |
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
  safeZoneKeys[]             max 5 normalized zone keys (used when Own)
  mandatoryEquipmentSetIds[]
  emergencyEquipmentSetIds[]
  principalEquipmentSetIds[]
  equipmentOverrides[]
  inventoryOrder[]
```

Rules:

- `policySchemaVersion` is 4.
- `workTypeOrder[]` is the persisted per-pawn order.
- Hour focus is a sparse overlay; it never rewrites the base order.
- Equipment roles are pawn-scoped. WorkType equipment is global profile state.
- `equipmentOverrides` supports `forced_apparel`, `primary_equipment` and `inventory` (signed delta; retention is always Fixed, legacy Dynamic fields are ignored).
- `inventoryOrder[]` is the persisted per-pawn Required-inventory order. It contains unique Def names and survives save/load.
- `zones[]` is one `PawnZoneBinding` per map: `areaId`/`areaUniqueId`/`areaLabel` for the legacy resolution path plus the additive `zoneKey` (empty on legacy saves); resolution tries the saved binding by area id, unique load id, zone key and label fallback.
- `safeZoneMode`/`safeZoneKeys` are additive safe-zone override fields (invalid modes reset to `Inherit`; keys trimmed, deduped and capped at 5 by `PolicyValidation.NormalizeSafeZoneKeys`).

## Zones and safe zones

```text
ZoneDefinition
  SchemaVersion (1)
  Key            logical key derived from the label
  Label
  ColorHex       one of the 8 palette colors
  ModifiedUtc

SafeZoneMapList
  MapName        trimmed map name (case-insensitive identity)
  Entries[]      max 5, normalized

SafeZoneEntry
  Key            ZoneDefinition key or reserved "home" for the map Home area
  Enabled        always true for map-scoped entries
```

- Zone definitions are global; each map resolves them to an `Area_Allowed` by label
  (`ZoneAssignmentService.ResolveZoneArea`). Only Home and player-created allowed areas
  (including vanilla `Area 1`, promoted to a `ZoneDefinition` on rename/color/safe-zone add
  through `EnsureDefinitionForArea`) are listed/assignable; technical vanilla areas
  (`BuildRoof`, `NoRoof`, `SnowOrSandClear`, `PollutionClear`, etc.) are excluded, never
  assigned and never offered as safe zones (an optional separate view is deferred).
  `ZoneListEntry.Kind` records the entry kind; `CanRenameZone`/`CanDeleteZone`/`CanColorZone`
  allow only `Allowed` zones while `CanUseAreaActions` allows `Allowed` and `Home`;
  `MergeZoneList` hides definitions without an area on the current map and `IsZoneEmpty`
  marks red only an existing zero-cell area. These are derived rules, not stored fields.
- Safe-zone lists are per map name (`SafeZoneStore` schema 2, `Maps[] { MapName, Entries[] }`):
  other map names never inherit an entry and equal names share one list; stored empty lists
  are preserved, and a map without a stored list resolves to the default `[Home]` entry
  (`SafeZoneRules.DefaultMapEntries`/`EffectiveMapEntries`, reserved `home` key resolved by
  `ResolveSafeZoneArea` to the map's `Area_Home`). Home is addable/resolvable; a legacy
  schema-1 global list migrates only to the current map name. Entry state on a map is `Ok`,
  `MissingZone`, `MissingArea` or `NoSpace` (`SafeZoneRules.ResolveEntryState`), shown as the
  default/red row state in the Zone Manager (red only when no area is assigned on this map;
  blue removed; label-only rows left-drag reorder, right-click or double-click remove,
  parent window drag blocked while dragging/hovering; `Add (n/5)` remains). `ContainsKey` and
  `ToggleEntry` back double-click safe-zone membership toggling on zone rows (max 5).
- Assignment is gated by `SafeZoneRules.ShouldAssign`: a missing candidate list or missing
  genuine threat need never applies, a matched safe current zone is a no-op, and a matched
  unsafe current zone or a pawn with no current safe-zone match only changes with a real
  threat need (calm periodic/load checks do nothing; explicit `SafeZoneApi.ApplySafeZone`
  still applies). Downed pawns are skipped alongside drafted, mental, world/caravan and
  ineligible pawns, and `OrderedWorkLogCategory.SafeZone` (bit 128, in `All`) logs
  trigger/evaluation/assign/skip reasons.
- The safe-zone weights live in ModSettings XML (`safeZoneDangerWeight` 40, `safeZoneTemperatureWeight` 25, `safeZoneEnvironmentWeight` 15, `safeZoneDistanceWeight` 20, clamped 0..100), not in the zone files.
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
