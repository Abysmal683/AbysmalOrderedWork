---
title: save-and-config
owner: TBD
sources:
  - docs/reference/save-and-config.md
verified: 9ba4402
status: stale
---

# Ordered Work — save/config design

Status: profile JSON is wired to the Rules UI. Global rule preferences live in ModSettings XML; profile state lives in JSON; per-pawn orders live in the save.

Last reviewed: **2026-12-22** (rounds 22-38: zones/safe zones, threat gating, calm/draft restore, shared default and per-pawn `safeZoneEnabledOverride`; Round 39: layered safe zones per save — `safeZoneDefaultEnabled`, per-map `safeZoneMapOverrides`, per-pawn `safeZoneMapLists`, policy schema 6, read-only legacy migration; Round 40: map id 0 valid everywhere with -1 unset; Round 41: candidate picker/zone deselect; Round 42: uniform inheritance scope, follow-map-view session switch, single header row; Round 43: unified scope/source control, contextual two-phase resets, hover × removed; Round 44: `Dialog_SafeZoneScopePicker` with action buttons, `ResetAllPawnOverrides` added, dynamic title/chip width; Round 45: bold title measurement, dead safe-zone helpers removed; Round 46: policy schema 7 (`PawnSafeZoneList.enabledOverride`), legacy pawn-wide safe-zone fields migrate to loaded-map entries, normal zones inherit the principal map by area name; Round 47: linked maps model replaces source-map inheritance — shared per-save config independent of any map plus per-map link overrides, `safeZoneSourceMapUniqueId` retired/cleared after migration, policy schema 8 adds per-pawn shared normal-zone fields and `zones[]` holds per-map overrides only; suite 288).

## Preset JSON stores

Schedule, hourly focus and Work presets use the shared `AtomicJsonRecordStore<T>`:

- one file per record;
- schema bounds per store;
- `.tmp` then `File.Replace`;
- `.bak` before overwrite, but only when the current main file is valid;
- load falls back to `.bak` when the main JSON is missing or invalid, then repairs the main file;
- load normalization and explicit id/filename policy.

The store owns file mechanics; each preset type owns its schema, normalization, id policy and sort order.

Zone data (Round 34 S26/S27, Round 35 S34):

- Zone identity is the map's live RimWorld areas (`Area_Home` + `Area_Allowed`), so zones
  are saved with the colony and vanilla maps; no new global zone files are written. The old
  `ZoneDefinitionStore` (`Config/OrderedWork/zones/<key>.json`, `AtomicJsonRecordStore`,
  schema 1, fields `Key`, `Label`, `ColorHex`, `ModifiedUtc`; 250-tick `LoadCached`) is
  retired to a read-only legacy cache that only feeds `LegacyKeyToNameMap()` for schema 1/2
  safe-zone and `zoneKey` migration (`Save`/`Delete` removed in Round 34, as are the dead
  aliases removed in Round 31).
- Safe zones (Round 35 S34, linked maps Round 47): the configuration is stored per save in
  `OrderedWorkGameComponent` (`safeZoneNames` list plus `safeZoneNamesInitialized` flag,
  scribed as `safeZoneNames`/`safeZoneNamesInitialized`; `safeZoneDefaultEnabled` plus
  `safeZoneDefaultEnabledInitialized`, seeded once from the legacy
  `OrderedWorkSettings.safeZonesEnabled` setting; and optional per-map `safeZoneMapOverrides`,
  per-map `SafeZoneMapOverride { mapUniqueId, names, enabledDefault }` blocks normalized
  per map), so saves no longer share configuration. The shared list holds at most 5 logical
  zone names (trimmed, deduped case-insensitively, `home`/`Home` canonicalized to `Home`),
  unset resolves through `SafeZoneRules.EffectiveNames` to `[Home]` and an explicit stored
  empty list stays empty. Every map is linked by default and uses the shared config; any
  map can be unlinked into its own override block (`EnableMapOverride` copies the shared
  list + enabled default; `DisableMapOverride` relinks), and linked maps edit the shared
  config (`ResolveEditScope(isUniqueMap)`/`ResolveEnabledSwitchScope(isUniqueMap)`;
  `PrepareMapEdit` never auto-creates an override). The legacy source-map fields
  `safeZoneSourceMapUniqueId`/`safeZoneSourceMapSentinelMigrated` remain scribed only for
  clean load: `EnsureInitialized` reads the old principal map id once for normal-zone
  migration and clears them; source-map resolution and `CopySourceMapUniqueId`/
  `SaveSourceMapUniqueId` are removed. `SafeZoneStore.EnsureInitialized` reads the legacy
  shared `Config/OrderedWork/safe-zones.json` (schema 3 `names[]`, schema 2 `maps[]`,
  schema 1 `entries[]`) ONCE per save while the flag is false, copies the resolved names
  into the component (legacy schemas migrate through `SafeZoneRules.MigrateLegacyNames`/
  `MigrateMapLists` with `ZoneDefinitionStore.LegacyKeyToNameMap`), and sets the flag; the
  legacy file is never written again. The store exposes `CopyEffectiveNames`, `SaveNames`,
  `CopyDefaultEnabled`, `SaveDefaultEnabled`, per-map mode helpers (`HasMapOverride`,
  `EnableMapOverride`, `SaveMapOverride`, `DisableMapOverride`, `PrepareMapEdit`,
  `CopyEffectiveMapNames`/`CopyEffectiveMapEnabled`), per-pawn helpers and `RenameName`
  (follows renames in shared, map override and pawn lists).
- Per-pawn zone and safe-zone state lives only in `PawnWorkOrder` (policy schema **8**):
  shared normal-zone assignment (`hasSharedNormalZone`, `sharedNormalZoneUnrestricted`,
  `sharedNormalZoneArea`), `zones[]` holding per-map normal-zone overrides only (unlinked
  maps; explicit Unrestricted included; additive `zoneKey` on bindings), legacy
  `safeZoneMode`/`safeZoneKeys[]`, per-map `safeZoneMapLists` (`PawnSafeZoneList {
  mapUniqueId, names, enabledOverride }`, presence = Own, normalized per map with
  `enabledOverride`; legacy pawn-wide `safeZoneMode`/`safeZoneKeys`/`safeZoneEnabledOverride`
  migrate to loaded-map entries once (`MigrateLegacyPawnLists`/
  `MigrateLegacyPawnEnabledOverrides`) and stay read-only fallback), the legacy
  `safeZoneEnabledOverride` enum `Inherit`/`On`/`Off` default `Inherit` normalized by
  `SafeZoneRules.NormalizeEnabledOverride`, and `safeZoneRestore` memory from Round 36.
  Records older than schema 5 migrate `safeZoneKeys` from legacy definition keys to zone
  names once (`PolicyValidation.NormalizeSafeZoneNames`); schema 8 records migrate legacy
  principal-map normal-zone bindings once through
  `SafeZoneStore.MigrateNormalZoneBindings`/`SafeZoneRules.MigrateNormalZoneBindings`
  (shared derived from the previous principal binding or first/loaded binding; equal
  overrides dropped, differing kept), and `safeZoneMapLists` normalize per map via
  `PolicyValidation.NormalizeSafeZoneMapLists` (drops only `< 0` map ids, normalizes
  `names` and `enabledOverride`).
- Round 39-47 runtime behavior/UI state (not separately persisted): map link checks and
  edit scopes (`SafeZoneEditScope`), eligible mental/downed/incapable pawns receiving the
  area, the session-only `PawnZoneClipboard` snapshot, the modeless `Follow map view`
  switch, the unified `Shared`/`Unique for this map` scope control, `Dialog_SafeZoneScopePicker`
  (link/override toggle and two-phase resets Reset everything / Reset all pawn overrides /
  Reset pawn overrides on this map / Reset all map overrides, each disabled when nothing can
  reset, no source-heir list or fallback warning) and right-click-only row removal.
- Round 32/33 persisted nothing new: permissions
  (`CanRenameZone`/`CanDeleteZone`/`CanColorZone`/`CanUseAreaActions`), the zero-cell red row
  state (`IsZoneEmpty`), Zone Manager preview/right-click/double-click zone-list interactions,
  the threat-required `SafeZoneRules.ShouldAssign` gating, downed-pawn eligibility,
  `OrderedWorkLogCategory.SafeZone` logging, zone-column paint state and `Dialog_ZonePicker`
  search/selection are runtime behavior and session-only UI state. Round 47 adds the shared
  per-pawn normal-zone fields, one-time normal-zone migration and `zones[]` override-only
  semantics (schema 8); Details and Zone Manager resets keep the shared normal-zone base and
  resets clear only overrides.

## Work configuration services

| Service | Responsibility |
|---|---|
| `WorkConfigPaths` | directories, file names, profile sanitization |
| `WorkConfigSerializer` | JSON read/write, `.tmp`, `File.Replace`, backups, reference bootstrap |
| `WorkConfigResolver` | active/pending/editing selection, fallback, selected-profile file |
| `WorkConfigProfileService` | visible ordering, normalization, vanilla reference profile |
| `WorkConfigStore` | compatibility facade only |
## 1. Two separate scopes

### Global / installation
WorkType order, giver order, splits, merges, descriptions and visibility are global mod configuration.

Stored outside the colony save:

```text
Config/OrderedWork/
  profiles/
    default.json          active default profile
    default.pending.json  edits not applied until RimWorld starts
    <name>.json
    <name>.pending.json
  reference.json          captured vanilla/original state
  active-profile.txt      selected profile name
  zones/
    <key>.json            legacy ZoneDefinition (read-only cache for migration)
  safe-zones.json         legacy shared safe-zone names (read-only, migrated once per save)
  backups/
```

The active profile is selected globally. A colony save never stores the global profile contents. If a future requirement makes the profile per colony, add a `profileName` field to the colony save and resolve it at load; do not silently switch profiles.

### Per save / per pawn
Per-save state lives in `OrderedWorkGameComponent` (`entries[]` per pawn, `dressingAnchors[]`,
and the linked-maps safe-zone configuration: `safeZoneNames`/`safeZoneNamesInitialized`,
`safeZoneDefaultEnabled`/`safeZoneDefaultEnabledInitialized`, `safeZoneMapOverrides`; legacy
`safeZoneSourceMapUniqueId`/`safeZoneSourceMapSentinelMigrated` stay scribed only for clean
load and are cleared after migration).
Pawn-specific data inside the save:

```text
OrderedWorkGameComponent
  entries[]: PawnWorkOrder
  safeZoneNames: [zoneName...]      max 5, normalized (Round 35 S34)
  safeZoneNamesInitialized: bool    legacy migration done for this save
  safeZoneDefaultEnabled: bool      per-save shared enabled default (Round 39)
  safeZoneDefaultEnabledInitialized: bool  seeded once from ModSettings.safeZonesEnabled
  safeZoneSourceMapUniqueId: int    retired legacy field (kept scribed, cleared after
                                    one-time normal-zone migration in Round 47)
  safeZoneSourceMapSentinelMigrated: bool  retired legacy sentinel flag (cleared after load)
  safeZoneMapOverrides: [           optional per-map override blocks for unlinked maps (Round 39/47)
    { mapUniqueId, names: [zoneName...], enabledDefault }
  ]

PawnWorkOrder
  Pawn reference
  order: [WorkTypeDefName...]
  giverOverrides: [
    { giverDefName, targetWorkTypeDefName }
  ]
  thingIdNumberFallback
  hasSharedNormalZone: bool        shared normal-zone assignment exists (Round 47)
  sharedNormalZoneUnrestricted: bool  shared assignment is explicit Unrestricted/none
  sharedNormalZoneArea: string     shared normal-zone area name
  zones[]: { mapUniqueId, areaId, areaUniqueId, areaLabel, unrestricted, zoneKey }
           per-map normal-zone overrides only (Round 47)
  safeZoneMode: Inherit | Own   legacy fallback/migration (Round 39)
  safeZoneKeys: [zoneName...]  max 5 legacy fallback/migration (Round 39)
  safeZoneMapLists: [           per-map own override blocks, presence = Own (Round 39 + R46)
    { mapUniqueId, names: [zoneName...], enabledOverride: Inherit | On | Off }
  ]
  safeZoneEnabledOverride: Inherit | On | Off   additive default Inherit; legacy fallback/migration (R38/R46)
  safeZoneRestore: [           one per map, normalized (Round 36 S39)
    { mapUniqueId, hadArea, areaId, areaUniqueId, areaLabel, threatSeen }
  ]
```

`Pawn` uses `Scribe_References.Look`, which is the unique save-scoped identity and survives resurrection. `ThingIDNumber` is diagnostic/failure fallback only; names are never identities.

## 2. Files

### active profile
Full current state. Editing writes this profile and its `pending` file. Split/Merge/Order actions also run the startup application pipeline immediately for UI feedback; restart remains the safe boundary for generated definitions and DefDatabase changes.

### pending file
Full candidate state for the active profile. It is written atomically. On RimWorld startup:

1. resolve profile by fallback chain;
2. validate pending;
3. apply pending to the live defs;
4. promote pending to active;
5. keep a last-good backup.

If the game closes forcibly, the live current colony was not mutated by the pending file.

### reference file
Immutable-ish snapshot of the original vanilla/modded state used by reset and diff.

- Captured once.
- New givers/types added by mods are appended, never inserted, and reported.
- Missing mods are reported; entries are not silently deleted from the profile.
- Revert/Delete use `reference` to restore vanilla WorkTypes, return Givers to their reference owner and decide whether a type is a split.

## 3. JSON schema

```json
{
  "schemaVersion": 3,
  "profile": "default",
  "createdUtc": "2026-11-17T00:00:00Z",
  "mods": [
    { "packageId": "Ludeon.RimWorld", "name": "Core" },
    { "packageId": "author.mod", "name": "Some Mod" }
  ],
  "workTypes": {
    "Patient": {
      "vanilla": true,
      "base": null,
      "label": "paciente",
      "actionWord": "patient care",
      "description": null,
      "visible": true,
      "hidden": false,
      "equipmentSetId": "",
      "order": 1,
      "mod": "Ludeon.RimWorld",
      "givers": [
        { "defName": "PatientGoToBed", "order": 1, "mod": "Ludeon.RimWorld" }
      ]
    },
    "OrderedWork_Paciente_1": {
      "vanilla": false,
      "base": "Patient",
      "label": "Paciente emergencia",
      "actionWord": "emergency care",
      "description": "Prioriza emergencias",
      "visible": true,
      "hidden": false,
      "equipmentSetId": "",
      "order": 24,
      "mod": "nightmare123487.OrderedWork",
      "givers": [
        { "defName": "DoctorTendEmergency", "order": 1, "mod": "Ludeon.RimWorld" }
      ]
    }
  }
}
```

Rules:

- `workTypes` is a map keyed by `defName`; no split/merge history lists.
- `actionWord` maps to the WorkType `gerundLabel`; a blank value falls back to the display name. `label` and `description` are also UI metadata.
- `hidden` keeps the WorkType active under the fixed hidden layer while removing it from Work tab and Work Control. It remains in the config order and in Split/Merge/Order.
- A giver appears exactly once in the whole profile.
- `order` is the final display order; gaps are normalized on load.
- `originals` are not embedded per profile; `reference.json` is separate.
- `mods` lists every contributing package id so missing/added mods can be detected.
- Per-giver `mod` allows isolating a giver removed with its mod.
- No Pawn data in JSON.

## 4. Reconciliation on load

Order:

1. Read active/pending.
2. Validate schema and required keys.
3. Remove duplicate givers: keep the first owned entry and log.
4. Remove givers whose def is missing; append a report entry.
5. Hide WorkTypes whose `visible=false`.
6. Delete splits with no givers.
7. Vanilla WorkType with no givers: `visible=false`.
8. Missing mods: report; do not rewrite the file automatically.
9. New givers from loaded mods: append at end with `order = max+1`; report a popup/list.
10. New visible WorkTypes and missing Givers are appended to the profile at load; hidden WorkTypes are not added. An existing vanilla WorkType hidden by another mod is kept hidden instead of being forced visible.
11. Normalize order.
12. Apply to defs and rebuild caches.

Popups must list the concrete names, not just "some mods changed".

## 4.0 Modified state

Do not persist a `modified` boolean. It goes stale after merges, mod changes, profile copies or manual edits. Compute modification by comparing the active profile with `reference.json`; there are only ~100 givers, so the cost is negligible and the result is always consistent. `modified` may be shown as a derived UI value, never written to disk.

## 4.1 Giver identity

- Key givers by **defName**, never by `giverClass`.
- Core has no duplicate WorkGiverDef defNames, but it intentionally repeats giver classes: `WorkGiver_DoBill` appears in 18 defs, and `ConstructDeliverResourcesToFrames`/`ToBlueprints` exist in both Construction and Hauling under different defNames. Duplicate `workType+priority` also occurs. Do not deduplicate by class or priority.
- A split/merge moves the selected defName only. It must preserve sibling defs with the same class and intentional priority ties.

## 4.2 Destroyed pawns

`PawnWorkOrder` uses the `Pawn` reference as identity. Cleanup removes entries whose pawn is destroyed by default. A General setting `Keep orders for destroyed pawns` can preserve them for mods that return fully deleted pawns. Dead-but-not-destroyed pawns always keep their order.

## 5. Revert and delete model

Changed state is computed by diffing the active profile against `reference.json`. There is no persisted split/merge/order history.

- Merge candidate rows: `Revert` with two-step confirmation restores the selected WorkType from the reference, returns extra Givers to their reference owner and removes missing Givers from their current profile owner.
- Order candidate rows: `Revert` with two-step confirmation restores the reference Giver sequence without adding or removing Givers.
- Split rows: `Delete` with two-step confirmation removes the split profile entry and returns its Givers to `Base`. Delete is blocked when `Base` is missing.
- There are no persistent `Reset split`, `Reset merge` or `Reset order` buttons.
- `Allow empty origin` stays as an explicit checkbox in the Split/Merge sheet, not General.

## 6. Profile manager

General tab:

- active profile dropdown;
- New profile (copy current/default);
- Duplicate;
- Rename;
- Delete (default protected);
- Save profile;
- Select active.

Load chain:

1. selected named profile;
2. `default` with alert;
3. generated vanilla profile with alert.

A profile is never switched silently.

## 7. Open decision

Should the active profile be global for the installation, or selected per colony save?

Recommendation: global for the installation now; per-save profile binding later only if explicitly required, because it needs a stable save id and a profile selection on load.

## Global rule preferences (ModSettings XML)

These are global for every profile and are not part of the profile JSON:

```text
Config/Mod_OrderedWork_OrderedWorkMod.xml
  recommendationPins
  passionWeights
  prioritizeLowSkillPassion
  verboseDiagnostics
  safeZonesEnabled            false by default (legacy Round 37/38 global default setting; Round 39 seeds per-save `safeZoneDefaultEnabled` once per save and the settings checkbox edits that per-save value)
  safeZoneDangerWeight        40 by default (0..100)
  safeZoneTemperatureWeight   25 by default (0..100)
  safeZoneEnvironmentWeight   15 by default (0..100)
  safeZoneComfortWeight       15 by default (0..100, round 36)
  safeZoneDistanceWeight      20 by default (0..100)
  workControlZoneColumn       true by default (round 30 quick zone column; Round 31 default on with settings migration, explicit off preserved)
  UI preferences (height, colors, auto settings)
```

They are read live by the recommendation service, so changing pins or passion weights applies without restarting. The XML is written by RimWorld when settings are saved or the game closes.

## Passion-mod compatibility

``PassionRegistry` enumerates VSE `PassionManager.AllPassions` through reflection; `PassionMetadata` owns labels/descriptions/colours, `PassionIconResolver` owns optional textures, and `PassionSource` is the compatibility facade. Vanilla `None/Minor/Major` are the fallback when VSE is absent. Mods that register `PassionDef` through VSE (including Alpha Skills) expose their passions and labels automatically. A `DefDatabase<VSE.Passions.PassionDef>` scan is the fallback when a mod does not populate `AllPassions`; entries are deduplicated by `defName`. `PassionWeightPolicy` owns defaults, migration and reset; `PassionWeightsView` owns the table; `RecommendationScorer` owns scoring.

- Weights are keyed by `defName`, never by enum numeric value.
- Unknown custom passions default to `Level 0 = 0`, `Per level = 0`, `Min level = 0`.
- Names containing `Major`, `Minor`, `None`, `Disabled` or `Disinterested` receive the matching vanilla defaults.
- Entries for disabled mods are retained, not deleted, so re-enabling the mod preserves the player's weights.
- No third-party code or assets are copied.
> Migrated content: see the corresponding feature/operations doc; this reference is retained for lookup.
