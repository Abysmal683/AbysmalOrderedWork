---
title: save-and-config
owner: TBD
sources:
  - docs/reference/save-and-config.md
verified: 2ab492e
status: current
---

# Abysmal Ordered Work — save/config design

Status: profile JSON is wired to the WorkType settings tab. Global rule preferences live in ModSettings XML; profile state lives in JSON; per-pawn orders live in the save.

Last reviewed: **2026-12-24** (uninstall cleanup runtime confirmed in-game by user 2026-12-24: "comprobado, esta funcional" — no further cleanup work pending; dead Config restart/Profiles keys removed and shared pure Core `CleanupPathRules`/`CleanupNameRules` extracted, suite 510; history: uninstall cleanup Proposal B suite 508: same `advanced-cleanup` section adds inside-save `Remove Abysmal Ordered Work data from this save` (enabled in a loaded colony save, disabled outside with tooltip), blocking `Dialog_SaveCleanupConfirm` naming save/colony and exact cleared fields, first backup under fixed `Config/AbysmalOrderedWork/backups/save-cleanup-<save>-<yyyyMMddHHmmssfff>-<counter>.json` (+ `.rws` current save copy when exposed), backup failure zero mutation, component/local config clear with initialized markers, managed restriction release restoring valid remembered vanilla area or unrestricted without deleting `Area_Allowed`, active structural profile reverted to reference with pending edit cleared while named profiles/full configs/libraries are preserved, idempotent no-op second run, EN/ES/ES-LatAm 26 save keys + restart item parity, 8 tests suite 500→508; history: Proposal A suite 500: Advanced `Uninstall cleanup` section (`advanced-cleanup`) outside-save `Clean global files` backed by pure Core `GlobalCleanupRules`/`GlobalCleanupBackend` and `GlobalCleanupService`, fixed `Config/AbysmalOrderedWork` tree + `Mod_AbysmalOrderedWork_AbysmalOrderedWorkMod.xml` targets only, collision-free sibling backup `AbysmalOrderedWork-cleanup-backup-<yyyyMMddHHmmssfff>-<counter>`, backup-first zero deletion on failure, honest partial delete result, settings defaults/cache invalidation + `WriteSettings` suppression, blocking review modal, EN/ES/ES-LatAm parity, 9 tests suite 491→500; Proposal B next batch not implemented; history: restart-required warning labels suite 491: shared `ConfigTextRestart`/`UiRestartNotice` exact EN/ES/ES-LatAm format `Restart required to apply configuration: {0}.` / `Necesario Reiniciar para aplicar la configuración: {0}.` with localized item names and warning-colored tooltip at ProfilesPanel/General Danger, SplitMergePanel, WorkOrderRulesPanel, OrderEditorPanel, Advanced Config profiles section, Dialog_GlobalConfigProfiles and warning-colored Dialog_GlobalConfigConfirm review line, while live settings stay unlabelled; docs-only uninstall safety audit + cleanup proposal in `odd/tasks/uninstall-cleanup.md` (no cleanup code implemented, pending approval, reverse in-game reset/backup + manual leftover delete guidance in save-and-config); history: config profiles consolidation Option A suite 489: full global config snapshots are user-facing Config profiles with named slots, manager Save/Update/Review-Apply/Delete/Import/Export, pure Core review/diff before apply, pre-delete recoverable backups and General WorkType structure relabel; config UI refinement R7.3 docs closeout + JSON structure review suite 485: JSON persistence structure audited sound and consistent with no refactor — `GlobalConfigSnapshot` aggregate portable envelope vs per-record `AtomicJsonRecordStore<T>` libraries with independent schema versions, Scribe for save-local/settings, profile-defined synthetic `AbysmalOrderedWork_*` WorkTypes, import keeps per-section schema-bound validation; docs-only, no code/config changes; config UI refinement R7.1 suite 483: global library pickers/managers and global config snapshot lists show only name + date (no content preview/tooltips), shared pure `LibraryRowRules` formatting, and global Focus/Schedule editors drop bottom summary/context labels; config UI refinement R6.3 suite 479: named global config snapshots in the fixed `Config/AbysmalOrderedWork` folder (`*.owconfig.json`, file name = validated name + `.owconfig.json`, default/prefill `global-config` keeps the legacy file discovered/usable without migration, shared `SaveNameRules` validation blocks traversal/invalid names, refreshable deterministic strict list marks invalid/unreadable files with logged diagnostics, named export returns conflict without confirmation and overwrites atomically with `.bak` on confirmation without touching other configs, named import keeps strict validation/backup/rollback/restart behavior and zero mutation; export name dialog with shared red-border validation, existing list/hint and blocking overwrite confirmation; footer-free import picker listing all snapshots with metadata/validity, invalid-selection alert/log abort and existing destructive confirmation; config UI refinement R5 docs closeout: suite 468 counts/status reconciled, pending in-game runtime checklist in odd/tasks/config-ui-refinement.md L8; config UI refinement R4: global config validation merges profile-defined synthetic `AbysmalOrderedWork_*` WorkTypes from active/pending and snapshot profiles so same-environment export→import emits no false missing-def warning while real unknown defs/mods still warn and stay preserved (suite 468); profiles audit/consolidation proposal in `odd/tasks/config-ui-refinement.md` pending user decision, no profile rewrite; config UI refinement R3 part 2: Scheduler/Focus global preset managers/editors and strict global create/update/delete/replace-content backend with previews, blocking target confirmations, invalid-file abort and Scheduler-tab entry sections; suite 466; config UI refinement R3 part 1: explicit `Update global...` action on the equipment/scheduler/focus save/export dialogs with refreshed strict global target picker, target-naming blocking confirmation, `replaceGlobalId` backend path preserving target Name/Id, no local save, invalid-file alert/log abort, adaptive action-button widths and EN/ES/ES-LatAm parity; suite 463; Batch 6 full global config perfect-copy export/import (T11) and final docs/status (T12): fixed `Config/AbysmalOrderedWork/global-config.owconfig.json` (`format` `abysmalorderedwork.globalconfig`, `schemaVersion` 1, `exportedUtc`, advisory `source` mod/game/activeMods metadata) captures every persisted ModSettings value (including `workTypeColors`/`skillTintColors`/`qualityColors`, auto-import modes/lists/include-WorkTypes, `workTypeClothingTags`, tuning and UI/equipment/zone settings), all global WorkType profiles (active profile name + profiles) and the global equipment/schedule/focus/work libraries; strict validation rejects unreadable/malformed/missing-section/future-schema payloads with structured errors, `Log.Warning`/`Log.ErrorOnce` and zero mutation; missing/unknown defs and mods are preserved and warned; import requires a blocking destructive confirmation, writes `backups/global-config-<yyyyMMddHHmmss>.owconfig.json` first, replaces global state all-or-nothing with rollback, never touches save-local containers or live DefDatabase and applies the imported profile after restart; Config Mod → Advanced adds `Global configuration` with Export (overwrite confirmation) / Import (prevalidate + confirmation + restart notice) and EN/ES/ES-LatAm parity; suite 456. Batch 5 focus per-save store + export/import/replace UI: additive `saveFocusConfig` local presets, one-time copy migration and new-save Focus auto-import seeding, explicit fixed-library `WorkFocusPresetStore` methods, `FocusPresetSnapshotService` fixed-folder export/import/replace with backups and missing-def warnings, and `Dialog_FocusPreset` Save/Export/Save & Export + Import/Import & Replace UI; suite 450; Batch 4 scheduler per-save store + export/import/replace UI: additive `saveScheduleConfig` local presets, one-time copy migration and new-save scheduler auto-import seeding, explicit `SchedulePresetStore` library methods, `SchedulePresetSnapshotService` fixed-folder export/import/replace with backups and unknown-def warnings, and `Dialog_SchedulePreset` Save/Export/Save & Export + Import/Import & Replace UI; suite 439; Batch 3a new-save Tags auto-import seeding, WorkType clothing template UI/Apply and Mod Config auto-import section; suite 425; measures-aesthetics T1: retired `AbysmalOrderedWorkSettings.autoHideScrollbars`; obsolete key ignored on old configs; suite 352; scroll unification T2/T3 part B: scroll state stays in-memory per surface and no persisted schema/config fields changed; suite 352; frame optimization pass: persisted view-only `uiRefreshIntervalTicks` default 60 clamp 15..250, shared view snapshot freshness rules, WorkControl frame timing logs; rounds 22-38: zones/safe zones, threat gating, calm/draft restore, shared default and per-pawn `safeZoneEnabledOverride`; Round 39-45: layered safe zones per save, map id 0 valid with -1 unset, scope picker/resets, follow-map-view, dynamic header allocation and bold title measurement, dead-helper cleanup; Round 46: `PawnSafeZoneList.enabledOverride`, normal-zone principal inheritance; Round 47: linked maps model replaces source-map inheritance — shared per-save config independent of any map plus per-map link overrides, `SafeZoneApi.ResolveSourceMapUniqueId` legacy -1 shim, policy schema 8 shared normal-zone fields and `zones[]` overrides only; Round 48: zones/safe-zone module legacy removal (no legacy saves accepted, breaking) — legacy `safe-zones.json`/migrations removed, `ZoneDefinitionStore.LegacyKeyToNameMap` removed, legacy pawn-wide fields removed, policy schema 9, retired source-map/init fields removed, shared list defaults `[Home]` on null and explicit empty preserved, new saves default enabled Off with no ModSettings seeding, removed map-selector link `UiMiniCheck`, Details switch rows with whole-pawn `Reset overrides`/`Clipboard`, global apply-all normal zone modal; Round 49: apply-all dialog renamed **Assign Area to All Colonists** (no Cancel — X/Esc; side-by-side equal-width **Assign all**/**Unlink & assign all** via `PresetDialogMetrics.SideBySideWidths`, explicit scope tooltips) and localized vanilla area default names (`AreaDefaultLabel` + vanilla `AreaManager.TryMakeNewAllowed`); suite 288; Round 50: zones/safe-zone module refactored into partial files (`SafeZoneRules` `.Effective`/`.Scope`/`.Zones`, `SafeZoneService` `.Resolution`/`.Lifecycle`, `ZoneAssignmentService` `.Assign`/`.Resolve`, `Dialog_ZoneManager` `.List`/`.SafeZones`/`.MapActions`, `Dialog_WorkControlDetails.Zone` `.Normal`/`.Safe`/`.Clipboard`) with shared helpers (`SafeZoneStore` lookups/effective helpers, `ZoneAssignmentService.IsUsablePawn`/`MatchesAreaIdentity`, `ZoneUiText`, `ZoneColorUi.UnrestrictedSwatch`, `ZoneManagerRects.RowSwatchRect`, `UiPresetDialog.DrawMessage`, scope-picker `TwoPhaseLabel`/`ResetTooltip`) and dead code removed (`ZoneDefinitionStore.cs` deleted, `ZoneDefinition`/`FindDefinition`/`ResolveBindingZoneLabel`/label-only fallback/definitions plumbing removed from `ZonePolicyRules`, legacy `ResolveArea` overload, `SafeZoneStore`/`ZoneAssignmentService`/`UiSpacing`/`WorkPanel` dead members, dead key `AbysmalOrderedWork.Zone.Manager.SafeZoneDragTip`); behavior unchanged; suite 288; Round 51: legacy cleanup audit removed equipment set schema<3 migration (current schema 3 only), legacy equipment settings/anchor migrations, `PolicySource.Legacy`, persisted `forced_apparel` overrides, `PassionWeightPolicy` migration, `verboseLogging` and dead Config helpers; suite 288; Round 52: post-work restore and session-end inventory trim implemented (`PawnWorkOrder.pendingWorkRestore`, policy schema 10), suite 289; Round 53: `AtomicJsonRecordStore.LoadAll` filters to exact `.json` extension (backups `.json.bak` stay recovery-only via `TryLoad`, no duplicate records or repeated unsupported-schema warnings from backups), suite 290; Round 54: clothing lifecycle simplification (T1–T5) — cleanup is local replace + drop with no storage destinations, post-work restore drops replaced apparel (`storeReplaced: false`) with session anchor/origin search, policy schema 10 unchanged, removed anchor `allowCleanupDrop` from the anchor settings/clipboard, suite 299; equipment workflow refinement L1–L6: `logCategories` split into `Equipment` 64 (lifecycle), `EquipmentSearch` 256 (anchor/search summaries) and `EquipmentVerbose` 512 (probes/skips/verbose SafeZone), 3-state `equipmentPrimaryMode` with read-only legacy `equipmentAutoPrimary`/`equipmentDeferWeaponsToSidearms` migration inputs (new configs write only the mode), L1 follow-up log quiet cure (lifecycle actionable events only, PreWork/PostWork/Autonomy diagnostics in Verbose, restore summary gated, throttled summaries), suite 314; B2 `huntingWeaponMode` 3-state hunting policy with legacy `allowMeleeUnarmedHunting` migration (new configs write only huntingWeaponMode), suite 322; B1 strict safe-zone active/visible threat tracking and diagnostics are runtime only (no schema/field changes); B3 Zones button relocation and B4 route-corridor/pending/release refinements are runtime behavior with no persisted changes; config module tabs T1–T4 split Mod settings into six module-centered tabs (General, Equipment, WorkType, Focus, Zones, Advanced); tab selection and per-tab scroll/height stay session-only UI state with no new `AbysmalOrderedWorkSettings` fields, so saves/config files are unchanged; module master switches T1 shortens tab labels to one keyword (General / Equipment / WorkType / Focus / Zones / Advanced; ES General / Equipo / WorkType / Foco / Zonas / Avanzado) and adds persisted `focusPlanningEnabled` default true (backwards compatible, existing keys/defaults unchanged); stored focus plans stay saved when disabled; module master switches T2 adds persisted `zoneSystemEnabled` and `safeZoneModuleEnabled` root gates (both default true, backwards compatible, existing `safeZonesEnabled` default/key/semantics unchanged) with hidden zone/safe-zone UI, no-op safe-zone triggers/evaluation/application, managed normal/safe restriction release and stored-data preservation; suite 336; measures-aesthetics T2/T3 are input/layout polish only with no persisted schema/config changes; suite 356; measures-aesthetics T5 adds the optional `qualityColors` ModSettings override list (missing key -> empty overrides = default quality palette, no config UI yet); suite 359; measures-aesthetics T6 slice 1 adds `skillTintColors` ModSettings overrides (missing key -> empty defaults, clamped stops/RGB) and edits `workTypeColors`/`skillTintColors` from Config Mod → WorkType while keeping the `workTypeColors` key/schema unchanged; measures-aesthetics T6 slice 2 keeps the `qualityColors` key but stores arbitrary non-negative slots (no 6 cap) edited in Config Mod → Equipment → `Quality colors`, with `QualityColorRegistry` save/clear methods and quality-tinted card/cell backgrounds replacing dots; suite 363; config color polish adds safe known quality-slot label membership, moves `Reset WorkType colors` into the WorkOrderRulesPanel action row and makes both swatch mouse buttons open the picker with reset only via reset buttons (no persisted schema change); suite 366; measures-aesthetics T4 adds shared panel/picker sizing and screen clamping with no persisted fields/schema changes; suite 370; missing-mod/new-object tolerance T2b preserves unknown defNames in equipment sets through normalize/load/save round-trip including the hand-group mark and resolves them when the def returns; suite 380; per-save equipment config T4 stores save-local equipment sets and the WorkType→set assignment map in an additive `saveEquipmentConfig` block with one-time copy migration on existing saves and seeding on new saves (suite 397); per-save equipment T5 switches in-game equipment set storage and WorkType→set resolution/editing to the save-local container with explicit global-library methods and scoped cache invalidation (suite 405); Batch 1 foundations persist per-system auto-import settings and the WorkType clothing tag template with pure rules (no UI/backend yet); suite 410; T6 equipment-set tag export/import/replace backend adds strict fixed-library validation, shared names, conflict/global replace semantics, fresh local copies with unique names, unknown-def warnings, pre-import backups and atomic local apply (no UI dialogs yet); suite 419; T7 equipment-tag export/import/replace UI adds Save/Export/Save & Export and Import/Import & Replace dialogs over that backend with shared `UiNameField`/`SaveNameFieldRules` validation, conflict/replace modal confirmations, refreshed global source picker and EN/ES/ES-LatAm keys; suite 421; Batch 3b adds the Config Mod Equipment tab `Global tag library` section and `Dialog_GlobalEquipmentTagManager` (strict list refresh with alert/log diagnostics, New/Edit via library-mode editor, blocking Delete/Replace confirmations naming the target, global-only delete/replace with target name/id preserved and missing-def warnings) plus library-mode `Dialog_EquipmentEditor`/`Dialog_EquipmentSetLoad`/`Dialog_EquipmentSetName` routing all tag operations only to the fixed global library with strict reads, shared name validation and EN/ES/ES-LatAm keys; suite 428).

## Preset JSON stores

Retired global rule preferences such as `autoHideScrollbars` (removed in measures-aesthetics T1) are ignored when loading old configs and are no longer written.

Schedule, hourly focus and Work presets use the shared `AtomicJsonRecordStore<T>`:

- one file per record;
- schema bounds per store;
- `.tmp` then `File.Replace`;
- `.bak` before overwrite, but only when the current main file is valid;
- load falls back to `.bak` when the main JSON is missing or invalid, then repairs the main file;
- `LoadAll` only reads files whose extension is exactly `.json` (ordinal, case-insensitive), so `.json.bak` backups are never listed as duplicate records and `.bak`-only records stay recovery-only via `TryLoad`;
- load normalization and explicit id/filename policy.

The store owns file mechanics; each preset type owns its schema, normalization, id policy and sort order.

**JSON structure review (R7.3, suite 485):** the current JSON persistence layout is sound and consistent and needs no structural refactor. `GlobalConfigSnapshot` (`Source/AbysmalOrderedWork.Core/GlobalConfigSnapshot.cs`, `format` `abysmalorderedwork.globalconfig`, `schemaVersion` 1, `exportedUtc`, advisory `source` mod/game/activeMods metadata) is an aggregate backup/portable-copy envelope over `settings`, `profiles` and the global libraries (`equipmentSets`, `schedulePresets`, `focusPresets`, `workPresets`) — not a replacement for per-library records. The library stores (`EquipmentSetJsonStore`, `SchedulePresetJsonStore`, `FocusPresetJsonStore`, `WorkPresetStore`) keep sharing `AtomicJsonRecordStore<T>` with their own per-record schema min/max, normalize/beforeSave/afterLoad and `.bak`-ignoring `LoadAll`; each library schema version is independent (equipment sets current schema 3 exact, schedules 1..2, focus 1..1, work presets 1..2) and must not be conflated with the snapshot version. The snapshot stores and validates its aggregate sections separately, so import must keep validating per-section schema bounds (caveat); future migrations bump the individual library schema versions or the snapshot `schemaVersion` intentionally. Save-local config (`saveEquipmentConfig`/`saveScheduleConfig`/`saveFocusConfig`) and ModSettings stay on RimWorld Scribe (save file and ModSettings XML), not JSON, by design. Profile-defined synthetic WorkTypes (`AbysmalOrderedWork_*`) are recognized in global config validation through the `GlobalConfigSnapshotRules` profile-defined set helpers.

Equipment sets (`Config/AbysmalOrderedWork/EquipmentSets/<id>.json`, schema 3) keep unknown `defName` values unchanged on load/save/normalize, including cell alternatives, inventory group alternatives and execution order; normalization never queries `DefDatabase` to drop entries, and the stored hand-group `EquipInHand` mark is kept for unresolved defs through `EquipmentInventoryRules.IsDefResolved` (registered to `EquipmentDefRules.HasThingDef`). Missing-mod tolerance therefore survives round-trip and future import/export, while unresolved defs are excluded from Addable/Available and skipped by planning/execution until the mod returns.

Scheduler presets (`Config/AbysmalOrderedWork/schedules/<id>.json`, schema 2, legacy schema 1 accepted on permissive loads and normalized to 2) use `SchedulePresetJsonStore`: structural `SchedulePresetData.Normalize` pads/truncates the 24 slots and slot mods without querying `DefDatabase`, so unknown `TimeAssignmentDef` defNames survive load/save/export/import; strict `TryReadExact` reads are used by `SchedulePresetSnapshotService` so malformed/missing-field/unsupported files abort transfer with structured diagnostics and no mutation. Export/import warnings report missing `TimeAssignmentDef` names while keeping them in the preset.

Zone data (Round 34 S26/S27, Round 35 S34, Round 48):

- Zone identity is the map's live RimWorld areas (`Area_Home` + `Area_Allowed`), so zones
  are saved with the colony and vanilla maps; no new global zone files are written. The old
  `ZoneDefinitionStore` (`Config/AbysmalOrderedWork/zones/<key>.json`, `AtomicJsonRecordStore`,
  schema 1, fields `Key`, `Label`, `ColorHex`, `ModifiedUtc`; 250-tick `LoadCached`) was
  retired to a read-only legacy cache in Round 48 (`LegacyKeyToNameMap()` removed) and
  deleted in Round 50, so no zone definition file is read or written any more (the
  remaining legacy follow-up audit items outside the module were resolved in Round 51).
- Safe zones (Round 35 S34, linked maps Round 47/48): the configuration is stored per save
  in `AbysmalOrderedWorkGameComponent` (`safeZoneNames` list; `safeZoneDefaultEnabled`; optional
  per-map `safeZoneMapOverrides`, per-map `SafeZoneMapOverride { mapUniqueId, names,
  enabledDefault }` blocks normalized per map), so saves do not share configuration. The
  shared list holds at most 5 logical zone names (trimmed, deduped case-insensitively,
  `Home` canonicalized), unset/null resolves through `SafeZoneRules.EffectiveNames` to
  `[Home]` and an explicit stored empty list stays empty. New saves default enabled Off;
  Round 48 removed the legacy ModSettings seeding and the initialization flags. Every map is
  linked by default and uses the shared config; any map can be unlinked into its own
  override block (`EnableMapOverride` copies the shared list + enabled default;
  `DisableMapOverride` relinks), and linked maps edit the shared config
  (`ResolveEditScope(isUniqueMap)`/`ResolveEnabledSwitchScope(isUniqueMap)`;
  `PrepareMapEdit` never auto-creates an override). The zones/safe-zone module **no longer
  accepts legacy saves** (breaking): the legacy shared `Config/AbysmalOrderedWork/safe-zones.json`
  read, schema/pawn migrations, retired source-map fields/flags and initialization flags
  are removed (policy schema 10; schema 9 removed the legacy pawn-wide fields and schema 10 adds additive `pendingWorkRestore`). The store exposes `CopyEffectiveNames`, `SaveNames`,
  `CopyDefaultEnabled`, `SaveDefaultEnabled`, per-map mode helpers (`HasMapOverride`,
  `EnableMapOverride`, `SaveMapOverride`, `DisableMapOverride`, `PrepareMapEdit`,
  `CopyEffectiveMapNames`/`CopyEffectiveMapEnabled`), per-pawn helpers and `RenameName`.
- Per-pawn zone and safe-zone state lives only in `PawnWorkOrder` (current policy schema **10**; safe-zone fields since schema 9; schema 10 adds additive `pendingWorkRestore`):
  shared normal-zone assignment (`hasSharedNormalZone`, `sharedNormalZoneUnrestricted`,
  `sharedNormalZoneArea`), `zones[]` holding per-map normal-zone overrides only (unlinked
  maps; explicit Unrestricted included; additive `zoneKey` on bindings), per-map
  `safeZoneMapLists` (`PawnSafeZoneList { mapUniqueId, names, enabledOverride }`, presence
  = Own, normalized per map with `enabledOverride`), and `safeZoneRestore` memory from
  Round 36. Round 48 removed the legacy pawn-wide `safeZoneMode`/`safeZoneKeys`/
  `safeZoneEnabledOverride` fields and key-name migration; `PolicyValidation.NormalizeSafeZoneNames`
  still normalizes names and `PolicyValidation.NormalizeSafeZoneMapLists` normalizes per-map
  entries (drops only `< 0` map ids, normalizes `names` and `enabledOverride`).
- Runtime behavior/UI state (not separately persisted): edit scopes (`SafeZoneEditScope`),
  eligible mental/downed/incapable pawns receiving the area, the session-only
  `PawnZoneClipboard` snapshot, the modeless `Follow map view` switch, the unified
  `Shared`/`Unique for this map` scope control, `Dialog_SafeZoneScopePicker` (link/override
  toggle and two-phase resets Reset everything / Reset all pawn overrides / Reset pawn
  overrides on this map / Reset all map overrides, each disabled when nothing can reset, no
  source-heir list or fallback warning), the Details switch rows (`Unique for this map:
  On/Off` and `Own override: On/Off`) with whole-pawn `Reset overrides` and `Clipboard`
  directly visible, `Dialog_ZoneManagerApplyAllNormalZone` (link-aware assign or explicit
  unlink-and-assign), and right-click-only row removal.
- Round 32/33 persisted nothing new: permissions
  (`CanRenameZone`/`CanDeleteZone`/`CanColorZone`/`CanUseAreaActions`), the zero-cell red row
  state (`IsZoneEmpty`), Zone Manager preview/right-click/double-click zone-list interactions,
  the threat-required `SafeZoneRules.ShouldAssign` gating, downed-pawn eligibility,
  `AbysmalOrderedWorkLogCategory.SafeZone` logging, zone-column paint state and `Dialog_ZonePicker`
  search/selection are runtime behavior and session-only UI state. Details and Zone Manager
  resets keep the shared normal-zone base and clear only overrides.

## Work configuration services

| Service | Responsibility |
|---|---|
| `WorkConfigPaths` | directories, file names, profile sanitization |
| `WorkConfigSerializer` | JSON read/write, `.tmp`, `File.Replace`, backups, reference bootstrap |
| `WorkConfigResolver` | active/pending/editing selection, fallback, selected-profile file |
| `WorkConfigProfileService` | visible ordering, normalization, vanilla reference profile |
| `WorkConfigStore` | compatibility facade only |

Structural WorkType profiles remain internal/expert **WorkType structure** (splits/merges, labels, action words, descriptions, visibility, order, mods/givers and legacy equipment links); they do not contain ModSettings or the global equipment/schedule/focus/work libraries. User-facing **configuration profiles** are the named full-global-config snapshots in **Advanced → Config profiles**. Option A was approved by the user ("perfecto procede entonces") and implemented as tracked in `odd/tasks/config-profiles-consolidation.md` (suite 489).

## Configuration profiles (full global config perfect copy)

Fixed folder: `Config/AbysmalOrderedWork` (no configurable path). Named snapshots live directly in that folder as `<validated name>.owconfig.json` (pattern `*.owconfig.json`); the default/prefill name is `global-config`, so the existing legacy `Config/AbysmalOrderedWork/global-config.owconfig.json` remains discovered and usable with no migration and additional named configs coexist. Names use the shared exact `SaveNameRules` validation (outer trim, control/path/reserved symbols blocked, case-sensitive variants kept unfolded) and never allow path traversal or a configurable path/folder setting. Each snapshot format is `abysmalorderedwork.globalconfig`, `schemaVersion` 1, `exportedUtc`, advisory `source` (`modVersion`, `gameVersion`, `activeMods`) and the complete global sections: `settings` (every persisted ModSettings value; legacy migration-only keys excluded), `profiles` (`activeProfile` + all global profile JSON data; the pending draft content is captured as the effective profile when present), `equipmentSets`, `schedulePresets`, `focusPresets` and `workPresets`. It never contains save-local data (`pawn`, `mapUniqueId`, `thingId`, anchors, restore sessions, `initialized` flags), absolute paths or secrets.

Export/Update is an explicit config-profile action over the chosen validated name: a new name writes atomically without touching other configs; an existing file without overwrite confirmation returns `confirmation-required` and writes nothing; a confirmed overwrite copies the target to `.bak` and replaces it atomically (`.tmp`/`File.Replace`), never losing other named configs, and never changes live settings or save-local libraries. `List` scans the fixed folder read-only on demand (ignoring `.bak`/`.tmp`/non-snapshot files), validates every found file strictly without mutating it, sorts entries deterministically and marks invalid/unreadable entries with their strict result code (diagnostics logged); invalid names, malformed/future/unsupported schema, missing/malformed sections and unreadable/missing files abort import/delete with zero mutation. Import reads the chosen named snapshot strictly (no backup recovery): readable JSON, format tag, schema bounds (future/unsupported schema rejected), required sections and per-section schema bounds are validated before anything changes; invalid/unreadable files return structured errors, log via `Log.Warning`/`Log.ErrorOnce` and mutate nothing. Missing/unknown defs and mods are preserved as text/references and reported as warnings. Profile-defined synthetic WorkTypes in the reserved `AbysmalOrderedWork_` namespace from the active/pending profile and from the imported snapshot's own profiles are treated as defined by the configuration itself (pure `GlobalConfigSnapshotRules.WithProfileDefinedWorkTypes`/`CollectProfileDefinedWorkTypes`), so same-environment split WorkTypes no longer produce false missing-def warnings; genuinely unknown external defs and missing mods still warn and stay preserved. `Delete(name, confirm)` requires confirmation, validates the target strictly, writes an exact recoverable copy to `Config/AbysmalOrderedWork/backups/global-config-deleted-<name>-<yyyyMMddHHmmssfff>.owconfig.json` (counter suffix on collision; backup failure aborts without deleting) and removes only the target slot; the legacy default `global-config` slot remains a valid slot. Pre-import backups use `backups/global-config-<yyyyMMddHHmmss>.owconfig.json` plus counter suffix; backups are retained in the fixed `backups/` folder with no automatic pruning. After a blocking destructive confirmation, import writes a pre-apply backup (backup failure aborts), replaces settings live (with color/profile/library/catalog cache invalidation), writes all imported profile files plus the selected active profile and its pending file for the next startup (never mutating the live DefDatabase), replaces the fixed global equipment/schedule/focus/work libraries (records absent from the snapshot are removed), and rolls the previous global state back if any section fails. It never touches save-local containers or the current save; structural WorkType changes apply after restart. UI: Mod Settings → **Advanced → Config profiles** (`general-global-config`) shows the fixed folder and keeps the existing `Export config profile` and `Import config profile` actions while adding `Open config profile manager`: `Dialog_GlobalConfigProfiles` lists every named slot in the fixed folder with name + date only (refreshed on open and after mutations) and offers Save current as profile (named export dialog prefilled), Update selected (blocking confirmation, `.bak` backup), Apply/Load selected (opens the blocking review/diff confirmation first), Delete selected (blocking confirmation, recoverable pre-delete backup, list refresh), Import profile (existing fixed-folder picker and same review/apply path), Export/Save-as and Close. Review before apply is pure Core `GlobalConfigReview`/`GlobalConfigSnapshotReviewRules`: schema/format compatibility, changed sections (settings/profiles/libraries), changed settings field count, profiles added/removed/changed, active WorkType structure change, library added/removed/changed counts, missing defs/mods summary and restart requirement; `Dialog_GlobalConfigConfirm` displays these review lines and the restart notice inside the blocking modal before any apply. Existing `Dialog_GlobalConfigExport` (prefilled `global-config`, shared red-border validation, existing list/hint, single Export action, blocking target-naming overwrite confirmation) and footer-free `Dialog_GlobalConfigImportPicker` (all snapshots name + date only, invalid abort alert/log) remain reachable, plus EN/ES/ES-LatAm keys.

## Uninstall cleanup (Proposal A and Proposal B implemented)

Audit and task record: [odd/tasks/uninstall-cleanup.md](../../odd/tasks/uninstall-cleanup.md). The user approved both proposals ("ambas procede", 2026-12-24) and confirmed cleanup functional in-game ("comprobado, esta funcional", 2026-12-24). **Proposal A (outside-save `Clean global files`) and Proposal B (inside-save `Remove Abysmal Ordered Work data from this save`) are implemented and runtime-confirmed (suite 508; build 0/0; localization 0/0); no further cleanup work pending.**

### Proposal A — outside-save `Clean global files` (implemented)

Config Mod → **Advanced → Uninstall cleanup** (`advanced-cleanup`) shows the fixed targets (`Config/AbysmalOrderedWork` tree and `Mod_AbysmalOrderedWork_AbysmalOrderedWorkMod.xml`), backup policy and a `Clean global files` button. The button is disabled with a clear tooltip while a colony save/game is loaded (`Current.Game != null`) and enabled outside save with a review tooltip; single click never deletes: it opens blocking `Dialog_GlobalCleanupConfirm` (modal, no outside close, explicit Cancel + danger Confirm) naming the fixed targets, backup policy, counts (global files, profiles, library files, backups) and that saves/maps, vanilla config and other mods are never touched. Confirm runs `GlobalCleanupService.CleanGlobalFiles` and shows a temporary result message; logs include the backup path/reason.

- **Fixed targets only**: `Config/AbysmalOrderedWork` tree and `Mod_AbysmalOrderedWork_AbysmalOrderedWorkMod.xml` in `GenFilePaths.ConfigFolderPath` (exact RimWorld ModSettings filename `Mod_AbysmalOrderedWork_AbysmalOrderedWorkMod.xml`; `WorkConfigPaths.ConfigFolderPath`/`ModSettingsFile`/`ModSettingsPath`; fixed `GlobalCleanupRules` constants; absolute rooted config folder required, fixed targets validated as direct children, no traversal/arbitrary paths/reparse points). Saves (`.rws`), maps, vanilla config and other mods are never touched.
- **Recoverable backup first**: collision-free sibling folder `Config/AbysmalOrderedWork-cleanup-backup-<yyyyMMddHHmmssfff>-<counter>` (counter increments past existing entries; invariant timestamp). Copies the full `AbysmalOrderedWork` tree (structure, empty nested dirs, `.bak`/legacy files) and the ModSettings XML (if they exist). The backup is outside the deleted tree and retained; backup failure/partial copy removes the partial backup and aborts with **zero deletion**.
- **Deletion and honest results**: missing targets return success no-op with no backup; otherwise only the fixed targets are deleted after a verified backup. Partial deletion returns `Success=false`, `BackupPath`, `RemovedTargets`, `FailedTarget` and the failure reason; UI/log never claim full success.
- **Settings/cache reset and write suppression**: after a successful non-no-op cleanup, in-memory `AbysmalOrderedWorkSettings.ResetToDefaults()` resets every persisted setting in place (including auto-import modes/lists/include-WorkTypes, clothing template, colors, zone gates/weights, focus/equipment/UI settings), drafts/session state clear, and caches invalidate (`WorkConfigStore`, `EquipmentSetStore`, `EquipmentCatalogBuilder`, `SchedulePresetStore`, `WorkFocusPresetStore`, `WorkTypeColorRegistry`, `WorkTypeTintRegistry`, `QualityColorRegistry`, `HiddenWorkTypeService`, auto-import UI caches). `AbysmalOrderedWorkMod.WriteSettings` is overridden to suppress RimWorld settings writes after cleanup so old in-memory settings are not rewritten over the cleaned state; if a default ModSettings XML is later recreated while the mod remains loaded it is harmless. Messages explain the backup path, cleanup completion and to disable/remove the mod and exit/restart RimWorld.
- **Localization/tests**: EN/ES/ES-LatAm parity 0/0 for 23 `AbysmalOrderedWork.Config.Cleanup.*` keys; 9 focused tests (suite 500, all 491 previous preserved) cover pure rules/paths, temp-dir backup tree/settings, backup failure zero deletion, missing no-op, collision naming, active-game guard, partial delete reporting, settings reset/write suppression source guards and UI wiring/localization/no-save-deletion guards.

### Proposal B — inside-save `Remove Abysmal Ordered Work data from this save` (implemented)

Same Config Mod → **Advanced → Uninstall cleanup** (`advanced-cleanup`) section adds a second button `Remove Abysmal Ordered Work data from this save` (EN/ES/ES-LatAm), enabled only while a colony save is loaded (`Current.Game != null`) and disabled outside save with a tooltip. Single click never mutates: it builds a read-only `SaveCleanupPlan` and opens blocking `Dialog_SaveCleanupConfirm` (modal, no outside close, explicit Cancel + danger Confirm) naming the current save/colony, counts for pawn entries/orders/overrides/equipment/inventory/pending restore, dressing anchors, safe-zone names/default/per-map overrides/restore memories, save-local equipment/schedule/focus sets/assignments/fallbacks/presets, managed restriction release, active structural profile revert to vanilla/reference (global effect on next restart; named structural/full config profiles and libraries preserved), backup location/policy and that the save file, maps, vanilla zones/areas/timetable/work priorities/items and other mods are never deleted or overwritten. Confirm runs `SaveCleanupService.CleanCurrentSave` through `AbysmalOrderedWorkMod.SaveCleanup.cs` and shows temporary success/no-op/backup-failure/profile-failure/failure messages including backup path and the shared restart notice (`Uninstall save cleanup`).

- **Backup first (fixed `Config/AbysmalOrderedWork/backups/`)**: collision-free `save-cleanup-<sanitized save>-<yyyyMMddHHmmssfff>-<counter>.json` is always written with a structured context snapshot (`format` `abysmalorderedwork.savecleanupbackup`, `schemaVersion` 1, `createdUtc`, save/colony names, `restoreGuidance`, full persisted component/entries/anchors/safe-zone config/local config blocks, ModSettings, and profile context including selected/active/reference profile, raw pending edit, named profile/full-config/library file names). When RimWorld exposes the current save path (`WorldInfo.FileNameNoExtension` matched against `GenFilePaths.AllSavedGameFiles` within `SavedGamesFolderPath`, `.rws` only), the save file is also copied beside the snapshot as `save-cleanup-<sanitized save>-<yyyyMMddHHmmssfff>-<counter>.rws`. Both are written via `.tmp` then moved; any failure removes partial/temp files and aborts with **zero** save/component/profile/global mutations. The live save file is never deleted or overwritten. Restore a `.rws` backup by copying it into RimWorld's `SavedGames` folder under a new name and loading it; without a save copy use the JSON snapshot to restore `AbysmalOrderedWorkGameComponent` fields, ModSettings, active/reference profile and pending edits manually before loading with the mod.
- **Inside-save cleanup**: after backup, `WorkConfigStore.RevertActiveProfileForSaveCleanup()` loads the reference (bootstrapping only if missing), rewrites only the selected structural profile to a vanilla reference clone (removing `AbysmalOrderedWork_*` splits/custom givers/order/visibility), clears only its validated `.pending.json` (rollback if deletion fails), re-saves the selected profile name and invalidates profile caches. `SafeZoneService.ReleaseManagedRestrictionsForSaveCleanup()` uses existing APIs (`ResolveRememberedArea`, `ResolveCandidates`, `ResolveEffectiveNormalArea`, `SetReleasedArea`) to restore a valid remembered vanilla area or clear mod-managed safe/normal-zone restrictions to unrestricted while leaving unmanaged vanilla restrictions untouched; it only assigns `playerSettings.AreaRestrictionInPawnCurrentMap` and never deletes/edits `Area_Allowed`/`Area_Home` or map data. `AbysmalOrderedWorkGameComponent.ClearSaveDataForCleanup()` clears entries, anchors, safe-zone names/default/per-map overrides and local config blocks (equipment/schedule/focus emptied with current schema and `Initialized = true` to stop one-load re-import, revisions bumped, Scribe DTOs synced); `initialized` stays true to prevent colony re-initialization while loaded. Caches/trackers invalidated (`EquipmentDressTracker.ResetAll`, `EquipmentTransferTracker.Clear`, `EquipmentCatalogBuilder`, equipment/schedule/focus stores, `SafeZoneStore`, `SafeZoneService.Reset`, `HourFocusService`, `ActiveWorkService`, `WorkOrderService` available types, `HiddenWorkTypeService`). Vanilla timetable, work priorities, items and map data stay intact; queued mod-specific equipment jobs may remain/cancel harmlessly. A second run detects clean initialized save data and a vanilla reference profile and returns success no-op without writing a backup or mutating anything.
- **Localization/tests**: EN/ES/ES-LatAm parity 0/0 for 26 new `AbysmalOrderedWork.Config.SaveCleanup.*` keys plus `AbysmalOrderedWork.Config.RestartNotice.Item.SaveCleanup`; 8 focused tests (suite 500→508, all 500 previous preserved) cover pure rules/plan/backup naming, backup fixture success/collision/copy/failure, local config clear + initialized markers/idempotence, restriction release plan and no-area-deletion guards, profile rules/file fixture revert preserving named configs/libraries, service source guards backup-first/scope/no-save-or-area deletion/snapshot markers, UI wiring/blocking dialog/single-confirm/restart notice and localization parity. `pwsh scripts/verify.ps1` passed: build 0 warnings/0 errors, tests 508/508, localization 0 errors/0 warnings.

Current manual safe uninstall summary (both cleanup actions implemented; do not delete saves/maps):

1. Back up the colony save(s), the whole `Config/AbysmalOrderedWork` folder and optionally `Mod_AbysmalOrderedWork_AbysmalOrderedWorkMod.xml` (Proposal A also writes this backup automatically first).
2. In-game, revert structural WorkTypes to the vanilla/reference baseline (`General → Danger zone → Reset config mod all` and/or Split/Merge revert/delete) so no `AbysmalOrderedWork_*` splits, custom givers or custom order remain, save and restart so startup applies the reference structure. Export a config profile first if you want to restore settings later.
3. Close RimWorld, load the main menu (no colony save active), use Config Mod → Advanced → Uninstall cleanup → `Clean global files` and confirm; or remove/disable the mod folder. The mod never permanently edits vanilla installation files or deletes saves/maps. Vanilla-owned areas (`Area_Home`/player `Area_Allowed` zones), timetables, work priorities and worn/inventory items remain ordinary vanilla save state; vanilla zones stay visible after removal.
4. Optional manual cleanup only if not using the action (never delete `.rws` saves or maps): delete only `<Config folder>/AbysmalOrderedWork/` and `<Config folder>/Mod_AbysmalOrderedWork_AbysmalOrderedWorkMod.xml` while the game is closed. Proposal A creates `<Config folder>/AbysmalOrderedWork-cleanup-backup-<timestamp>-<counter>/`; restore from it or delete it manually later.
5. Risks: global files are harmless leftovers if kept, but reinstalling later reuses old profiles/settings unless cleaned or restored from backup; loading a save that used split `AbysmalOrderedWork_*` WorkTypes without the mod may log missing-mod/component/defName warnings. Proposal B (inside-save `Remove Abysmal Ordered Work data from this save`) is implemented in the loaded save (advanced cleanup section, backup first, managed restriction release, component/local-config clear, reference profile revert, idempotent no-op) and requires a save copy + restart to drop runtime dynamic defs; it never deletes saves, maps or vanilla areas. Do not delete saves or map files.

## 1. Two separate scopes

### Global / installation
WorkType order, giver order, splits, merges, descriptions and visibility are global mod configuration.

Stored outside the colony save:

```text
Config/AbysmalOrderedWork/
  profiles/
    default.json          active default profile
    default.pending.json  edits not applied until RimWorld starts
    <name>.json
    <name>.pending.json
  reference.json          captured vanilla/original state
  active-profile.txt      selected profile name
  global-config.owconfig.json  default/legacy named perfect-copy global config snapshot (T11/R6.3)
  <name>.owconfig.json         named global config snapshots in the fixed folder (R6.3)
  EquipmentSets/          global equipment library (migration/explicit library source and T7 export/import folder; not mutated during play except explicit Export)
  zones/
    <key>.json            legacy ZoneDefinition data (no longer read or written since Round 50)
  backups/
    global-config-<yyyyMMddHHmmss>.owconfig.json  pre-import global config backups (T11)
```

The active profile is selected globally. A colony save never stores the global profile contents. If a future requirement makes the profile per colony, add a `profileName` field to the colony save and resolve it at load; do not silently switch profiles.

Global Scheduler/Focus library management (R3 part 2): Core `SchedulePresetSnapshotService`/`FocusPresetSnapshotService` add `CreateGlobalPreset` (fresh id, exact trimmed `SaveNameRules` validation, strict whole-library scan), `UpdateGlobalPreset` (content/name update preserving the target id while rejecting conflicts with other records), `DeleteGlobalPreset` (strict load before delete) and `ReplaceGlobalPresetContent` (confirmation required, strict target/source loads, target Name/Id preserved) over the fixed global `Config/AbysmalOrderedWork/schedules` and `Config/AbysmalOrderedWork/focus` folders. They reuse the existing atomic save/`.bak` mechanics, abort unreadable/malformed libraries with zero mutation, preserve unknown `TimeAssignmentDef`/`WorkTypeDef` defNames with warnings and never touch save-local containers; adapter methods `ScheduleConfigSnapshotService`/`FocusConfigSnapshotService` log failures and invalidate host auto-import caches. Config Mod → Scheduler (`scheduler-global-presets`/`focus-global-presets`) opens `Dialog_GlobalSchedulePresetManager`/`Dialog_GlobalFocusPresetManager` and their modal editors over shared name validation and blocking `Dialog_GlobalLibraryConfirm`; Tags management remains in Equipment.

### Per save / per pawn
Per-save state lives in `AbysmalOrderedWorkGameComponent` (`entries[]` per pawn, `dressingAnchors[]`,
and the linked-maps safe-zone configuration: `safeZoneNames`, `safeZoneDefaultEnabled`,
`safeZoneMapOverrides`). Round 48 removed the retired source-map fields/flags and the
initialization flags; the zones/safe-zone module no longer accepts legacy saves (breaking,
policy schema 10 adds additive `pendingWorkRestore` without migration).

Per-save equipment configuration (T4/T5/T10): `AbysmalOrderedWorkGameComponent` also scribes the additive
`saveEquipmentConfig` child block (`schemaVersion` 1, `initialized` migration marker,
`equipmentSets[]`, `workTypeEquipmentSetMap[]` of `WorkTypeDefName -> EquipmentSetId`, and
additive `workTypeClothingTagFallbacks[]` of `WorkTypeDefName -> tagName`).
The local sets are deep copies of the global library preserving ids, names, cells,
inventory, execution order and unknown defNames; the map copies only non-empty links from
the active profile's `WorkTypeConfig.EquipmentSetId` and preserves unknown set ids as text.
Existing saves copy the current global library/profile once when the marker is unset.
New saves are seeded at `StartedNewGame` by the global auto-import settings: Tags mode
`None` imports no tags, `Lista` imports the selected exact names plus (when `Incluir tags
asignados a WorkTypes` is on) exact tags referenced by the WorkType clothing template, and
`Todo` imports all global tags; matching copies preserve ids and avoid duplicates. The
local WorkType map is seeded only from template entries whose tag resolves to an included
local copy; missing/not-included template names keep an exact-name dangling fallback in
`workTypeClothingTagFallbacks` (no assignment, no blocking) and reconnect automatically
when a local tag with that exact name is later imported or recreated. Explicit map
assignment/clear removes the fallback. Scheduler and Focus auto-import seed their save-local preset
libraries at `StartedNewGame` (Batch 4 and Batch 5, see below).
Once `initialized` is set later loads never re-sync from global
files, and global files are never modified. T5 switches all in-game runtime/UI
reads/writes (editor Save/Load/New/Delete, pickers, pawn tab, WorkType palette,
planning/execution/autonomy/pre-work/inventory cleanup) and WorkType→set
resolution/editing to these save-local copies; global files are read only by migration
or explicit `EquipmentSetStore.LoadLibraryAll`/`SaveLibrary`/`DeleteLibrary`/
`TryLoadLibraryById` operations; T6 adds the export/import backend below and T7 adds the Save/Export/Save & Export and Import/Import & Replace dialogs over the same fixed library. Local save/delete/import/
map changes bump the container `Revision` (in-memory, not scribed), invalidate the set
cache and `EquipmentCatalogBuilder`, and `LoadedGame`/`StartedNewGame` clear the cache
context; deleting a local set clears matching WorkType map links and pawn role-list
ids. Safe zones remain save-local as before. Batch 3b adds the dedicated Config Mod Equipment tab `Global tag library` section and `Dialog_GlobalEquipmentTagManager` (strict `ListGlobalLibrary` refresh on open/after operations, invalid-file diagnostics alert+log, New/Edit via library-mode editor, Delete/Replace content with blocking confirm modals naming the target, global-only delete/replace preserving target Name/Id and missing-def warnings) plus library-mode `Dialog_EquipmentEditor`/`Dialog_EquipmentSetLoad`/`Dialog_EquipmentSetName` over the fixed global library; none of these flows read or mutate the save-local container, and library changes invalidate the Mod auto-import/WorkType clothing name cache. R3 part 1 adds the explicit `Update global...` action to `Dialog_EquipmentSetName` (non-library mode): the refreshed `Dialog_EquipmentGlobalTagPicker` runs in strict mode (empty state allowed; invalid/unreadable global files alert + log and abort with no mutation; global library only), then the blocking `Dialog_EquipmentSetReplaceConfirm` update-global modal names the target; confirming calls `ExportTagToGlobal(..., replaceGlobalId: target.Id)` to replace the chosen global content while preserving its Name/Id, shows backend warnings and never writes the local store (Save & Export and same-name export conflict stay unchanged).

Per-save scheduler configuration (T8/Batch 4): `AbysmalOrderedWorkGameComponent` also scribes the additive
`saveScheduleConfig` block (`schemaVersion` 1, `initialized` marker, `schedulePresets[]` with
slots/Mods/SlotMods and unknown `TimeAssignmentDef` defNames preserved). Existing saves copy the
current global `schedules` library once on `LoadedGame` preserving ids/names/slots; new saves are
seeded at `StartedNewGame` by `AbysmalOrderedWorkSettings.autoImportSchedulerMode` (`None` imports
nothing, `Lista` imports exact selected names and logs missing ones, `Todo` imports all global
presets). Once `initialized` is set later loads never re-sync. In-game
`SchedulePresetStore.LoadAll`/`LoadCached`/`TryLoadById`/`Save`/`Delete` route to the save-local
container with a `Revision` bumped on save/delete/import/migration and cache invalidation on
game lifecycle changes; pawn `schedulePresetId` resolution follows that store, manual timetable
edits still clear it, and deleting a local preset leaves pawn links dangling-safe (resolution
falls back to the current timetable without deleting pawn data). Explicit
`LoadLibraryAll`/`TryLoadLibraryById`/`SaveLibrary`/`DeleteLibrary` operate on the fixed global
`Config/AbysmalOrderedWork/schedules` folder (outside-game behavior unchanged). `SchedulePresetSnapshotService`
(Core) + `ScheduleConfigSnapshotService` (adapter) export/import/replace over that fixed folder and
`Config/AbysmalOrderedWork/backups`: export writes/updates global schema-2 records immediately (same-id
update allowed; name conflict needs explicit `replaceGlobalId` preserving global name/id);
import strict-validates files/schema and creates a fresh-Guid local copy with validated custom
name or readable ` (Imported)` suffix (unknown defNames kept + `SnapshotCode.MissingDef` warnings);
Import & Replace requires a local target + confirmation and preserves target name/id; pre-import
backup `import-<yyyyMMddHHmmss>.owcfg.json` failure aborts with no mutation and invalid/unreadable
files alert/log with no mutation. `Dialog_SchedulePreset` adds Save/Export/Save & Export with shared
name validation/red border and blocking conflict replace-or-cancel, and Load Import/Import & Replace
with refreshed global picker, optional validated import name, target-first blocking confirmation,
list refresh and failure aborts. R3 part 1 adds `Update global...` to `Dialog_SchedulePreset` save mode: strict refreshed `Dialog_ScheduleGlobalPresetPicker` (empty state; invalid/unreadable files alert + log and abort with no mutation; global library only), blocking `Dialog_ScheduleReplaceConfirm` update modal naming the target, then `ExportPresetToGlobal(..., replaceGlobalId: target.Id)` preserving target Name/Id and missing-def warnings; no local store write, while Save & Export and same-name conflict modal stay unchanged. Work preset import remains absent.

Per-save focus configuration (T9/Batch 5): `AbysmalOrderedWorkGameComponent` also scribes the additive
`saveFocusConfig` block (`schemaVersion` 1, `initialized` marker, `focusPresets[]` with 24 ordered
WorkType defName slots and unknown `WorkTypeDef` defNames preserved). Existing saves copy the
current global `focus` library once on `LoadedGame` preserving ids/names/slots; new saves are
seeded at `StartedNewGame` by `AbysmalOrderedWorkSettings.autoImportFocusMode` (`None` imports nothing,
`Lista` imports exact selected names and logs missing ones, `Todo` imports all global presets).
Once `initialized` is set later loads never re-sync. In-game
`WorkFocusPresetStore.LoadAll`/`LoadCached`/`TryLoadById`/`Save`/`Delete` route to the save-local
container with a `Revision` bumped on save/delete/import/migration and cache invalidation on
game lifecycle changes; deleting a local preset only removes the preset and never touches pawn
data. Explicit `LoadLibraryAll`/`TryLoadLibraryById`/`SaveLibrary`/`DeleteLibrary` operate on the
fixed global `Config/AbysmalOrderedWork/focus` folder (outside-game behavior unchanged).
`FocusPresetSnapshotService` (Core) + `FocusConfigSnapshotService` (adapter) export/import/replace
over that fixed folder and `Config/AbysmalOrderedWork/backups`: export writes/updates global schema-1
records immediately (same-id update allowed; name conflict needs explicit `replaceGlobalId`
preserving global name/id); import strict-validates files/schema and creates a fresh-Guid local
copy with validated custom name or readable ` (Imported)` suffix (unknown defNames kept +
`SnapshotCode.MissingDef` warnings); Import & Replace requires a local target + confirmation and
preserves target name/id; pre-import backup `import-<yyyyMMddHHmmss>.owcfg.json` failure aborts
with no mutation and invalid/unreadable files alert/log with no mutation. `Dialog_FocusPreset` adds
Save/Export/Save & Export with shared name validation/red border and blocking conflict
replace-or-cancel, and Load Import/Import & Replace with refreshed global picker, optional
validated import name, target-first blocking confirmation, list refresh and failure aborts. R3
part 1 adds `Update global...` to `Dialog_FocusPreset` save mode: strict refreshed
`Dialog_FocusGlobalPresetPicker` (empty state; invalid/unreadable files alert + log and abort with
no mutation; global library only), blocking `Dialog_FocusReplaceConfirm` update modal naming the
target, then `ExportPresetToGlobal(..., replaceGlobalId: target.Id)` preserving target Name/Id and
missing-def warnings; no local store write, while Save & Export and same-name conflict modal stay
unchanged. Work preset import remains absent.
Pawn-specific data inside the save:

```text
AbysmalOrderedWorkGameComponent
  entries[]: PawnWorkOrder
  safeZoneNames: [zoneName...]      max 5, normalized (null -> [Home], explicit empty preserved)
  safeZoneDefaultEnabled: bool      per-save shared enabled default (default false/Off, no seeding)
  safeZoneMapOverrides: [           optional per-map override blocks for unlinked maps
    { mapUniqueId, names: [zoneName...], enabledDefault }
  ]

PawnWorkOrder
  Pawn reference
  order: [WorkTypeDefName...]
  giverOverrides: [
    { giverDefName, targetWorkTypeDefName }
  ]
  thingIdNumberFallback
  hasSharedNormalZone: bool        shared normal-zone assignment exists
  sharedNormalZoneUnrestricted: bool  shared assignment is explicit Unrestricted/none
  sharedNormalZoneArea: string     shared normal-zone area name
  zones[]: { mapUniqueId, areaId, areaUniqueId, areaLabel, unrestricted, zoneKey }
           per-map normal-zone overrides only
  safeZoneMapLists: [           per-map own override blocks, presence = Own
    { mapUniqueId, names: [zoneName...], enabledOverride: Inherit | On | Off }
  ]
  safeZoneRestore: [           one per map, normalized (Round 36 S39)
    { mapUniqueId, hadArea, areaId, areaUniqueId, areaLabel, threatSeen }
  ]
  pendingWorkRestore: {       post-work restore session (Round 52, policy schema 10)
    workTypeDefName, mapUniqueId, sessionId, anchorThingId,
    hasOrigin, originX, originZ, recordedTick, graceUntilTick
  }
```

`pendingWorkRestore` is normalized on load and on policy normalization: trimmed names/session, non-negative ids/ticks, and any record missing a WorkType, map id or session identity resets to empty. Existing saves keep an empty record; no legacy migration runs. `Pawn` uses `Scribe_References.Look`, which is the unique save-scoped identity and survives resurrection. `ThingIDNumber` is diagnostic/failure fallback only; names are never identities.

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
    "AbysmalOrderedWork_Paciente_1": {
      "vanilla": false,
      "base": "Patient",
      "label": "Paciente emergencia",
      "actionWord": "emergency care",
      "description": "Prioriza emergencias",
      "visible": true,
      "hidden": false,
      "equipmentSetId": "",
      "order": 24,
      "mod": "Abysmal683.AbysmalOrderedWork",
      "givers": [
        { "defName": "DoctorTendEmergency", "order": 1, "mod": "Ludeon.RimWorld" }
      ]
    }
  }
}
```

Rules:

- `workTypes` is a map keyed by `defName`; no split/merge history lists.
- `actionWord` maps to the WorkType `gerundLabel`; a blank value falls back to the display name. `label` and `description` are also UI metadata. For vanilla/live WorkTypes (`vanilla: true`), stored `label`/`actionWord`/`description` are refreshed from the live defs on each reconcile and are never written back to live defs at startup, so live labels/descriptions follow the active game language; stored text is applied only to custom/split entries (`vanilla: false`).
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
10. New visible WorkTypes and missing Givers are appended to the profile at load; hidden WorkTypes are not added. An existing vanilla WorkType hidden by another mod is kept hidden instead of being forced visible. Existing vanilla/live entries (`vanilla: true`) refresh their stored `label`, `actionWord` and `description` from the current live defs on every reconcile so stored metadata follows the active game language; custom/split entries (`vanilla: false`) keep their stored text.
11. Normalize order.
12. Apply to defs and rebuild caches.

Popups must list the concrete names, not just "some mods changed".

## 4.0 Modified state

Do not persist a `modified` boolean. It goes stale after merges, mod changes, profile copies or manual edits. Compute modification by comparing the active profile with `reference.json`; there are only ~100 givers, so the cost is negligible and the result is always consistent. `modified` may be shown as a derived UI value, never written to disk.

## 4.1 Giver identity

- Key givers by **defName**, never by `giverClass`.
- A full Core+5 DLC XML scan found **153 concrete `WorkGiverDef` defNames** across Core/Royalty/Ideology/Biotech/Anomaly/Odyssey (105/0/9/26/12/1), with intentional shared classes: `WorkGiver_ConstructDeliverResourcesToFrames` and `WorkGiver_ConstructDeliverResourcesToBlueprints` each have 2 defs (Construction + Hauling, equivalenceGroup `AssistInConstruction`); `WorkGiver_DoBill` has 22 defs (18 Core + 2 Biotech + 2 Anomaly) across Art/Cooking/Crafting/Doctor/Hauling/Smithing/Tailoring; `WorkGiver_FeedPatient` has 3 defs across Doctor/Handling; `WorkGiver_Warden_ReleasePrisoner` has 2 defs across Warden/BasicWorker; and `WorkGiver_OperateScanner` has 2 Research defs distinguished by `scannerDef`. XML `ParentName` inheritance (`FeedAnimals` -> `HandlingFeedPatientAnimals`, `ReleasePrisoner` -> `BasicReleasePrisoner`) shows defs derive field sets. Do not deduplicate by class or priority.
- Duplicate `workType+priority` also occurs.
- A split/merge moves the selected defName only. It must preserve sibling defs with the same class and intentional priority ties. Runtime destination copies are evaluated separately in `odd/tasks/giverdef-copies-evaluation.md` and are **not implemented**; the existing Split/Merge/Order operations only move existing defs.

## 4.2 Destroyed pawns

`PawnWorkOrder` uses the `Pawn` reference as identity. Cleanup removes entries whose pawn is destroyed by default. A General setting `Keep orders for destroyed pawns` can preserve them for mods that return fully deleted pawns. Dead-but-not-destroyed pawns always keep their order.

## 5. Revert and delete model

Changed state is computed by diffing the active profile against `reference.json`. There is no persisted split/merge/order history.

- Merge candidate rows: `Revert` with two-step confirmation restores the selected WorkType from the reference, returns extra Givers to their reference owner and removes missing Givers from their current profile owner.
- Order candidate rows: `Revert` with two-step confirmation restores the reference Giver sequence without adding or removing Givers.
- Split rows: `Delete` with two-step confirmation removes the split profile entry and returns its Givers to `Base`. Delete is blocked when `Base` is missing.
- There are no persistent `Reset split`, `Reset merge` or `Reset order` buttons.
- `Allow empty origin` stays as an explicit checkbox in the WorkType tab Split/Merge section, not General.

## 6. WorkType structure (internal/expert)

General tab (`WorkType structure` section, `general-worktype-structure`; formerly Profiles):

- active WorkType structure status and list (splits/merges, labels, action words, descriptions, visibility, order, givers/reference only);
- Save current as WorkType structure / Overwrite (JSON with backup);
- Select structure (applies on next startup);
- Write pending for active WorkType structure;
- reference path/status.

Full mod configuration profiles (ModSettings + WorkType structure + global libraries) live in **Advanced → Config profiles** (`general-global-config`).

## 7. Open decision

Should the active profile be global for the installation, or selected per colony save?

Recommendation: global for the installation now; per-save profile binding later only if explicitly required, because it needs a stable save id and a profile selection on load.

## Global rule preferences (ModSettings XML)

Mod Settings uses six module-centered tabs (General, Equipment, WorkType, Focus, Zones, Advanced); tab labels are one keyword each while label keys and section keys stay stable. Tab selection and per-tab scroll offsets/measured content heights are session-only UI state (`AbysmalOrderedWorkMod.settingsTab`, `SettingsTabScrollState`); they are never scribed to `AbysmalOrderedWorkSettings` and never written to any JSON file. Settings are global for every profile and are not part of the profile JSON:

```text
Config/Mod_AbysmalOrderedWork_AbysmalOrderedWorkMod.xml
  recommendationPins
  passionWeights
  prioritizeLowSkillPassion
  logCategories              bit flags: 1 WorkControl, 2 Schedule, 4 Stores, 8 Passion, 16 Config, 32 Harmony, 64 Equipment (actionable lifecycle summary only: queued dress/cleanup jobs count+defs, PUAH mark/handoff, restore queued/discarded, failures/backoff, explicit errors; post-work restore logs a summary only when jobs are queued; short-job cycles with no jobs emit zero lines; per-pawn queued/cleanup summaries throttled 600 ticks by signature), 128 SafeZone (summary; per-pawn lines need SafeZone+EquipmentVerbose), 256 EquipmentSearch (anchor/search summaries), 512 EquipmentVerbose (PreWork begin/allowed/no-jobs/noop/covered/defer/wait/skip, PostWork record/cancel/wait/cleared, Autonomy trigger/work-type/wait/skip/idle diagnostics, candidate probes, per-pawn skips, plan details); All = 1023; default 0
  zoneSystemEnabled           true by default (zones system root switch from module master switches T2; off suspends normal and safe zones, hides zone UI entry points/column/module/manager, releases managed active normal-zone restrictions matching the stored binding and keeps stored zones/bindings/safe config)
  safeZoneModuleEnabled       true by default (safe-zone root switch; effective safe-zone feature = `zoneSystemEnabled && safeZoneModuleEnabled`; off keeps normal zones active, hides safe-zone UI, makes safe-zone triggers/evaluation/application no-ops, releases active safe assignments to the remembered area or normal zone and keeps stored safe config/lists)
  safeZonesEnabled            false by default (legacy field only used as no-game fallback; the inheriting-default checkbox edits the per-save `safeZoneDefaultEnabled`, default Off, no legacy seeding since Round 48; stays beneath the two root gates)
  safeZoneDangerWeight        40 by default (0..100)
  safeZoneTemperatureWeight   25 by default (0..100)
  safeZoneEnvironmentWeight   15 by default (0..100)
  safeZoneComfortWeight       15 by default (0..100, round 36)
  safeZoneDistanceWeight      20 by default (0..100)
  workControlZoneColumn       true by default (round 30 quick zone column; Round 31 default on with settings migration, explicit off preserved)
  uiRefreshIntervalTicks      60 by default (view snapshot refresh interval in ticks; positive values clamp 15..250, missing/invalid resolves to 60; saved clamped; only view caches use it, never game logic, jobs, work rules or store TTLs)
  equipmentEnabled            true by default (master equipment switch)
  focusPlanningEnabled        true by default (Focus planning master switch; off hides the Schedule Focus hour row and Priorities/Remaining modules, stops hourly focus and restores active overlays to the stored base order, keeps stored focus plans/presets and existing keys/defaults)
  focusPriorityColumns        3 by default (clamped 1..8 applied Focus priority columns)
  equipmentIdleWholeMap       false by default (whole-map idle/autonomous search)
  equipmentSearchRadius       16 by default (5..80 local search radius)
  equipmentAnchorSearchMarginPercent  0 by default (0..100 anchor candidate range margin)
  equipmentAnchorSearchCount  3 by default (1..10 top anchors explored)
  equipmentPrimaryMode         1 by default = PrimaryControlMode enum: 0 Off, 1 Secondary, 2 Primary (single 3-state control for automatic primary/tool selection; Off skips automatic planning while explicit player actions keep working; Secondary yields the hand to Simple Sidearms when loaded; Primary keeps Abysmal Ordered Work's choice with a conflict warning; unknown values normalize to Secondary)
  equipmentAutoPrimary        legacy read-only migration input only: false -> Off, true + defer true -> Secondary, true + defer false -> Primary; new configs write only equipmentPrimaryMode (never a current setting)
  equipmentDeferWeaponsToSidearms  legacy read-only migration input only, paired with equipmentAutoPrimary above (never a current setting)
  huntingWeaponMode           1 by default = HuntingWeaponMode enum: 0 Vanilla, 1 SearchRanged, 2 MeleeFallback (single 3-state hunting policy control; Vanilla keeps vanilla hunter rules with no custom fetch; SearchRanged equips the highest-effective-range valid ranged weapon or cancels with per-pawn backoff; MeleeFallback searches first then allows melee/unarmed hunting; unknown values normalize to SearchRanged; new configs write only huntingWeaponMode)
  allowMeleeUnarmedHunting    legacy read-only migration input only: true -> MeleeFallback, false/absent -> SearchRanged (never a current setting)
  equipmentAnchorOverlapWarning  true by default
  equipmentApparelDragGap     true by default
  lockManualPrimary           false by default (manual primary lock)
  UI preferences (height, colors, auto settings)
  workTypeColors              optional WorkType color overrides edited from Config Mod → WorkType row swatches (list of defName + r/g/b 0..1; missing or empty = deterministic hash color per WorkType; existing key/schema unchanged)
  skillTintColors             optional skill capacity color overrides edited in Config Mod → WorkType → Skill capacity colors (list of stop 0..4 + r/g/b 0..1 clamped on load; missing or empty = default palette from SkillTintRules/WorkTypeTint)
  qualityColors               optional quality color overrides edited in Config Mod → Equipment → Quality colors (list of non-negative quality int slot + r/g/b 0..1 clamped on load; missing or empty = default palette from QualityColorRules including dynamic slots >=7)
  autoImportTagsMode          0 by default = AutoImportMode: 0 None, 1 List, 2 All (unknown/out-of-range loads as None)
  autoImportTagsList          selected global tag names for Tags List mode (trimmed exact ordinal names, deduped on load)
  autoImportTagsIncludeWorkTypes  false by default (Tags List unions the WorkType clothing template required tag names)
  autoImportSchedulerMode     0 by default = AutoImportMode (Scheduler has no WorkType checkbox)
  autoImportSchedulerList     selected global schedule preset names (trimmed exact ordinal names, deduped on load)
  autoImportFocusMode         0 by default = AutoImportMode (Focus has no WorkType checkbox)
  autoImportFocusList         selected global focus preset names (trimmed exact ordinal names, deduped on load)
  workTypeClothingTags        global WorkType clothing compatibility template entries (`workTypeDefName` + `tagName`, exact trimmed names, one entry per WorkType after load normalization; missing global tag names are kept as text)
```

Frame optimization pass: `uiRefreshIntervalTicks` (default 60) is clamped into 15..250 on load/save and resolved through pure `UiRefreshRules` on read; missing/invalid values fall back to 60. It only drives view snapshot caches (never game logic, jobs, work rules or store TTLs), and the WorkControl log category (bit 1) additionally emits one aggregated frame-timing summary per 250 frames or 60 ticks without per-frame spam when enabled.

Equipment dressing anchors store only radius and WorkType names (`DressingAnchorSettings`); the removed `allowCleanupDrop` switch is not scribed and is ignored if present in an old save. Cleanup drops surplus locally at the pawn (no storage destinations, containers or reserved cells), and `PawnWorkOrder.pendingWorkRestore` (policy schema 10) records an optional anchor and origin only as search/discard references.

`qualityColors` is additive and backwards compatible: old configs without the key load with an empty override list and use the pure `QualityColorRules` default palette; `QualityColorEntry` clamps `quality` to `>= 0` with no upper cap and RGB to 0..1 on load and when exposed, and a null list normalizes to empty. Slots >= 7 have deterministic distinct golden-angle HSV defaults lightened for dark-panel readability. `QualityColorRegistry` supports arbitrary non-negative slots and persists sorted overrides through `SetOverride`/`ClearOverride`/`ClearAllOverrides` (plus `HasOverride`/`HasAnyOverride`), reading live without a pawn/thing/game cache; `Invalidate()` also supports whole-mod reset. Config Mod → Equipment → `Quality colors` lists enum slots merged with stored extra override slots (`QualityColorRules.MergeSlots`), edits via the shared `Dialog_ColorWheelPicker` opened by either mouse button, clears all overrides through `Reset quality colors` (`ClearOverride` remains a registry helper), and drives live card/cell background colors.

Batch 1 foundations (2026-12-24, suite 410): pure Core `AutoImportRules` (`AutoImportMode` None/List/All, exact-name list normalization, `ResolveSelection` union with optional WorkType extra names), `SaveNameRules` (shared exact-name validation: trim, reject empty/control/invalid filename symbols/Windows reserved device names/trailing dots; case variants and inner spaces allowed) and `WorkTypeClothingTagRules` (one tag per WorkType template, exact lookup/set/clear/existence/missing reporting with `no se encontró archivo con dicho nombre`). These settings persist in ModSettings XML, tolerate unknown/out-of-range modes as `None`, normalize null lists/template entries on load, and are cleared by `Reset config mod all`.

Batch 3a (2026-12-24, suite 425): new-save seeding uses `SaveEquipmentConfigRules.SeedNewSaveFromAutoImport` (None/List/include union/All, preserved ids, no duplicates, missing global reports, exact-name fallback); `WorkTypeClothingTagRules.ApplyTemplateToSave` backs the WorkType tab `Apply to current save` action (reuses local copies by exact name or matching id, copies a missing global tag once preserving id, replaces template-covered WorkType assignments, leaves non-template WorkTypes untouched, reports missing names and keeps their fallback). `AbysmalOrderedWorkGameComponent.StartedNewGame` logs missing global names; `LoadedGame` keeps the one-time copy-all migration unchanged. Mod Config → General adds the dedicated auto-import section with segmented Ninguno/Lista/Todo buttons, Lista-editable checkbox lists retained disabled in other modes and the Tags-only `Incluir tags asignados a WorkTypes` checkbox; Mod Config → WorkType adds the one-tag-per-WorkType clothing template UI with exact global-library picker + None/Clear, exact missing-name tooltip and active-game-gated Apply button. Scheduler/Focus auto-import application remains later batches.

Batch 3b (2026-12-24, suite 428): Config Mod → Equipment adds the `Global tag library` section (`SettingsTabs.GlobalTagManagerSection = "equipment-global-tags"`) with info and `Open global tag manager` opening `Dialog_GlobalEquipmentTagManager`. The manager refreshes the fixed global library on open and after operations with strict `EquipmentConfigSnapshotService.ListGlobalLibrary`, lists valid tags and reports invalid/malformed files with temporary alert + log; `New`/`Edit` open the library-mode tag editor, `Delete` uses blocking modal `Dialog_GlobalEquipmentTagDeleteConfirm` naming the tag and calls `DeleteGlobalTag`/`DeleteLibrary` only, and `Replace content` picks a global source then uses blocking modal `Dialog_GlobalEquipmentTagReplaceConfirm` naming target/source before `ReplaceGlobalTagContent(confirmReplace: true)` preserves target global Name/Id, normalizes content, reports missing-def warnings, refreshes the list and leaves the library untouched with no refresh on invalid/abort. `Dialog_EquipmentEditor` adds `libraryMode`/`onLibraryChanged`/`startNew`: library-only loader (`ListGlobalLibrary`/`TryLoadGlobalTag`), `SaveEditorSet` using `ExportTagToGlobal` in library mode (non-library `EquipmentSetStore.Save` unchanged), library-mode New/Save/Save As/Load/Delete/title/saved labels and shared name validation (`SaveNameFieldRules`/`UiNameField`); `Dialog_EquipmentSetLoad` and `Dialog_EquipmentSetName` gain library modes (global-only New/Load/Delete/Save-only action row), so library mode never writes the save-local container or active save even in-game, while normal in-game save-local behavior is unchanged. Core `EquipmentSetSnapshotService` adds strict `TryLoadGlobalTag`, `DeleteGlobalTag` and `ReplaceGlobalTagContent`; adapter wires `SaveLibrary`/`DeleteLibrary` + `EquipmentDefRules.HasThingDef`; `Dialog_EquipmentSetTransfer` adds `ReportGlobalLibraryRead` alert+log and `NotifyGlobalLibraryChanged` host cache invalidation so WorkType picker/template missing warnings refresh on opens/reopens without per-frame disk reads.

`skillTintColors` is additive and backwards compatible: old configs without the key load with an empty override list and use the pure `SkillTintRules`/`WorkTypeTint` default five-stop palette; `SkillTintColorEntry` clamps `stop` to 0..4 and RGB to 0..1 on load and when exposed (`Normalize`), and duplicate stops keep the last entry. `WorkTypeTintRegistry` loads the overrides once, rebuilds the palette on edits and exposes `Invalidate()`; changes apply live to Work Control, Work Panel, palette and Focus borders. `workTypeColors` keeps its existing key and schema; `WorkTypeColorRegistry` persists overrides from the Config Mod WorkType row swatches (both mouse buttons open the wheel) and clears them through the action-row `Reset WorkType colors` button. `Reset config mod all` clears `workTypeColors`, `skillTintColors` and `qualityColors` and invalidates `WorkTypeColorRegistry`, `WorkTypeTintRegistry` and `QualityColorRegistry`.

They are read live by the recommendation service, so changing pins or passion weights applies without restarting. The XML is written by RimWorld when settings are saved or the game closes. Legacy `verboseLogging` and its migration to `logCategories=All` were removed in Round 51 (breaking config); `equipmentSearchSettingsVersion` and `passionDefaultsVersion` were removed with their migrations too.

## Passion-mod compatibility

``PassionRegistry` enumerates VSE `PassionManager.AllPassions` through reflection; `PassionMetadata` owns labels/descriptions/colours, `PassionIconResolver` owns optional textures, and `PassionSource` is the compatibility facade. Vanilla `None/Minor/Major` are the fallback when VSE is absent. Mods that register `PassionDef` through VSE (including Alpha Skills) expose their passions and labels automatically. A `DefDatabase<VSE.Passions.PassionDef>` scan is the fallback when a mod does not populate `AllPassions`; entries are deduplicated by `defName`. `PassionWeightPolicy` owns defaults and reset (`EnsureDefaults`, `ResetToDefaults`, `Find`); the one-time version migration was removed in Round 51. `PassionWeightsView` owns the table; `RecommendationScorer` owns scoring.

- Weights are keyed by `defName`, never by enum numeric value.
- Unknown custom passions default to `Level 0 = 0`, `Per level = 0`, `Min level = 0`.
- Names containing `Major`, `Minor`, `None`, `Disabled` or `Disinterested` receive the matching vanilla defaults.
- Entries for disabled mods are retained, not deleted, so re-enabling the mod preserves the player's weights.
- No third-party code or assets are copied.
> Migrated content: see the corresponding feature/operations doc; this reference is retained for lookup.
