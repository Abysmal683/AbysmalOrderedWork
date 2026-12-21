---
title: policy-data
owner: TBD
sources:
  - docs/reference/policy-data.md
verified: 9ba4402
status: stale
---

# Policy data model

Last reviewed: **2026-12-21** (rounds 22-34: zone permissions/preview, safe-zone threat gating/logging, Work Control zone paint feedback, scrollable zone picker without default selection, live-area zone identity and safe zones by name). Historical speculative model: [archive/policy-data-legacy.md](../explanation/archive/policy-data-legacy.md).

## Scopes

| Scope | Storage | Contents |
|---|---|---|
| Global work profile | `Config/OrderedWork/profiles/<name>.json` | WorkType order, Giver order, split/merge state, visibility, equipment WorkType assignment |
| Work presets | `Config/OrderedWork/WorkPresets` | Named WorkType/Giver order snapshots |
| Schedule presets | `Config/OrderedWork/schedules` | Named 24-slot timetable presets |
| Focus presets | `Config/OrderedWork/focus` | Named hourly focus presets |
| Equipment sets | `Config/OrderedWork/EquipmentSets` | Global equipment sets |
| Zone definitions | `Config/OrderedWork/zones/<key>.json` | Legacy read-only `ZoneDefinition` cache (key, label, color) used only for schema 1/2 and `zoneKey` migration; live zones are the map's RimWorld areas |
| Safe zones | `Config/OrderedWork/safe-zones.json` | Global ordered logical zone names, max 5 (schema 3; unset effective `[Home]`, explicit empty preserved) |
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

SafeZoneStore schema 3 (current)
  Names[]        up to 5 logical zone names (trimmed, deduped, "Home" canonical)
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
- Safe zones are one global ordered name list (`SafeZoneStore` schema 3, `Names[]`, up to 5):
  a missing file is unset and resolves to the default `[Home]`
  (`SafeZoneRules.EffectiveNames`/`DefaultNames`), an explicit stored empty list stays empty,
  and names resolve on the current map by trimmed case-insensitive area label
  (`SafeZoneRules.MatchesAreaName`, `ZoneAssignmentService.ResolveSafeZoneArea`; the reserved
  Home name/key also matches the map's `Area_Home`). A name with no area on the current map is
  `MissingZone` (red row plus a tooltip naming it), an existing zero-cell area is `NoSpace`,
  otherwise `Ok` (`SafeZoneRules.ResolveEntryState`). Schema 1/2 files and per-pawn own lists
  migrate to names on load (`MigrateLegacyNames`/`MigrateMapLists`); `RenameName` follows area
  renames and `ToggleName` backs safe-zone membership toggling (max 5). Label-only safe-zone
  rows in the Zone Manager and the Details Own list reorder with the shared
  `UiDragState`/`UiDragGhost` body-gap ghost and tooltip, and right-click or double-click
  removes.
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
