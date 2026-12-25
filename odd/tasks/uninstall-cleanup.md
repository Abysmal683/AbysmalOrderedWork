# Safe mod uninstall / cleanup audit and proposal

Status: Implemented — Proposals A and B complete; user confirmed cleanup functional in-game (2026-12-24).

Date: 2026-12-24

Source: Follow-up to `odd/tasks/config-profiles-consolidation.md` (Option A config profiles). The original audit recorded the uninstall safety findings plus a proposed two-stage cleanup design; Proposal A and Proposal B were then implemented in separate code/test/docs batches. No save file, map, vanilla config or other mod is ever mutated.

## 1. Audit — what Ordered Work persists or patches

### 1.1 Global installation files (`Config/OrderedWork`, fixed folder)

Resolved from `GenFilePaths.ConfigFolderPath` by `WorkConfigPaths.RootDirectory` (`Source/Config/WorkConfigPaths.cs`):

```text
<Config folder>/OrderedWork/
  active-profile.txt              selected structural WorkType profile name
  reference.json                  captured vanilla/original WorkType structure reference
  *.owconfig.json                 named full global configuration profiles (schema 1)
                                  (default/legacy slot: global-config.owconfig.json)
  profiles/
    <name>.json                   structural WorkType profiles (splits/merges/labels/order/givers)
    <name>.pending.json           pending structural edits applied at next startup
  EquipmentSets/                  global equipment set library (schema 3 records + .bak files)
  schedules/                      global schedule preset library (schema 1..2 records)
  focus/                          global hourly focus preset library (schema 1 records)
  WorkPresets/                    global work preset library (schema 1..2 records)
  backups/
    global-config-<stamp>.owconfig.json           pre-import full global config backups
    global-config-deleted-<name>-<stamp>.owconfig.json  pre-delete recoverable profile backups
    import-<stamp>.owcfg.json                     pre-import library transfer backups
    <name>.<stamp>.json                           profile overwrite backups
  zones/                          legacy folder; no longer read or written (Round 50 removed
                                  ZoneDefinitionStore). Leftovers are harmless.
  *.bak / *.tmp                   atomic-write recovery files beside their records
```

All these files are installation-global, never per-save. They are plain JSON/text and contain no secrets, credentials or absolute paths.

### 1.2 ModSettings XML

`Mod_OrderedWork_OrderedWorkMod.xml` in the RimWorld Config folder (written by RimWorld for `OrderedWorkSettings : ModSettings`). Persists live/global settings:

- General/UI: `autoRecommendNewColony`, `keepDestroyedPawnOrders`, `allowEmptyOrigin`, `workControlHeight`, `workControlDragSlotBody`, `workControlZoneColumn`, `workControlZoneColumnVersion`, `uiRefreshIntervalTicks`, log categories.
- Schedule/focus: `focusPlanningEnabled`, `focusPriorityColumns`, pins/passion weights, `autoImportSchedulerMode`/`List`, `autoImportFocusMode`/`List`.
- Equipment: `equipmentEnabled`, search radius/whole map/anchor settings/overlap warning/debug overlay/drag slot body, `equipmentPrimaryMode`, `huntingWeaponMode`, `lockManualPrimary`, `qualityColors`, Tags auto-import mode/list/include-WorkTypes, `workTypeClothingTags` template.
- WorkType/UI: `prioritizeLowSkillPassion`, `workTypeColors`, `skillTintColors`.
- Zones: `zoneSystemEnabled`, `safeZoneModuleEnabled`, `safeZonesEnabled`, five safe-zone weights.

Unknown/absent legacy keys are ignored; current writes only current keys. Deleting this XML resets all mod settings to defaults on next start.

### 1.3 Save data (`OrderedWorkGameComponent`, Scribe)

Scribed inside the colony `.rws` save as the `OrderedWorkGameComponent` `GameComponent` and nested `IExposable` records (`Source/Game/OrderedWorkGameComponent.cs`, `PawnWorkOrder.cs`, `DressingAnchorSettings.cs`, `PolicyModels.cs`, `SaveEquipmentConfig.cs`, `SaveScheduleConfig.cs`, `SaveFocusConfig.cs`):

- `entries[]`: one `PawnWorkOrder` per edited pawn (policy schema 10): pawn reference/id, per-pawn `workTypeOrder`, `workOverrides`, `workGiverOrders`, `schedulePresetId`, `scheduleOverrides`, `hourFocusOverrides`, normal-zone shared/per-map fields (`zones`, `hasSharedNormalZone`, `sharedNormalZoneUnrestricted`, `sharedNormalZoneArea`), per-map safe-zone own lists (`safeZoneMapLists`) and restore memory (`safeZoneRestore`), equipment role set ids (`mandatoryEquipmentSetIds`/`emergencyEquipmentSetIds`/`principalEquipmentSetIds`), `equipmentOverrides`, `inventoryOrder`, `inventoryGroups`, and additive `pendingWorkRestore`.
- `dressingAnchors[]`: anchor map id, thing id, radius, WorkType list.
- Shared safe-zone config: `safeZoneNames`, `safeZoneDefaultEnabled`, per-map `safeZoneMapOverrides`.
- Save-local `initialized` marker and additive config blocks:
  - `saveEquipmentConfig`: `schemaVersion`, `initialized`, local `equipmentSets[]`, `workTypeEquipmentSetMap[]`, `workTypeClothingTagFallbacks[]`.
  - `saveScheduleConfig`: `schemaVersion`, `initialized`, local `schedulePresets[]`.
  - `saveFocusConfig`: `schemaVersion`, `initialized`, local `focusPresets[]`.

### 1.4 Vanilla-owned data touched

No permanent vanilla installation files are mutated. During gameplay the mod intentionally drives vanilla game state through public/patched APIs:

- **Vanilla zones/areas**: `Map.areaManager` Home and player `Area_Allowed` areas are the zone identity. The Zone Manager creates/renames/recolors/deletes allowed areas through vanilla `AreaManager`/`Area` APIs and writes the area's cells/color/label into normal vanilla map data. These areas remain vanilla data in the save and stay visible/usable after removing the mod.
- **Vanilla timetable**: `ScheduleAdapter` writes `Pawn.timetable` slots/presets directly; manual/preset timetable edits persist in the save as vanilla timetable state.
- **Vanilla work priorities**: Harmony patches and `WorkOrderService` read/apply `Pawn_WorkSettings` priorities and reorder WorkGivers in the vanilla work cache; priorities remain vanilla pawn state. The mod's own per-pawn order/overrides are the `OrderedWorkGameComponent` data above.
- **Vanilla apparel/inventory/things and jobs**: equipment execution queues vanilla jobs (`Wear`, `Equip`, `RemoveApparel`, `TakeInventory`, containers/outfit stands) and therefore changes worn apparel, pawn inventory, dropped/stored items and job queues as normal vanilla game state. No custom equipment inventory is hidden from vanilla saves beyond the mod's config records.
- **Vanilla UI/patch surfaces**: Harmony patches (`OrderedWorkHarmony`, hidden WorkType patches, Work tab/giver order/column generator, equipment gizmo/pre-work/autonomy/optimize-apparel safety/hunting melee, Simple Sidearms lock, inspect tab, dressing anchor gizmo, preview map/finalize close patches) are runtime only and disappear with the assembly.

### 1.5 Runtime dynamic WorkTypes and Harmony patches

- `DynamicWorkTypeFactory` (`[StaticConstructorOnStartup]` via `OrderedWorkStartup`) creates runtime `WorkTypeDef` / `PawnColumnDef` entries for `OrderedWork_*` split WorkTypes from the active/pending structural profile (`ApplyProfile`/`ApplyProfileNow`). They are **not** XML defs on disk; they are recreated from JSON at startup and disappear when the profile is not applied. Split names can still be referenced as text in saved per-pawn entries/orders/profile JSON.
- `OrderedWorkStartup` also patches WorkType labels/descriptions/visibility/naturalPriority and giver WorkType/priorityInType at startup; structural changes are therefore restart-backed.
- Harmony patches are applied at startup under Harmony id `nightmare123487.OrderedWork`; removing the mod unloads them.

## 2. Risk assessment for removing the mod

| Area | Removing mod without cleanup | Risk level |
|---|---|---|
| `Config/OrderedWork` global files | Harmless leftovers on disk. Reinstalling the mod later reuses old profiles/config/libraries/backups; stale `active-profile.txt`/`reference.json` may silently restore old structural settings on reinstall. | Low (disk space trivial; stale config surprise on reinstall) |
| ModSettings XML `Mod_OrderedWork_OrderedWorkMod.xml` | Harmless leftover; reinstall reuses old settings. Deleting it resets settings to defaults. | Low |
| Colony save loading without mod | RimWorld may warn about the missing mod/`OrderedWorkGameComponent` and unresolved defNames/WorkTypeDefs for split `OrderedWork_*` WorkTypes and any mod-owned references. Vanilla pawn work settings/timetable/areas remain, but split WorkType columns/orders may be missing or show unknown entries. | Medium |
| Vanilla zones/areas | Remain in the map and are visible/editable in vanilla after removal; no deletion needed. Previously assigned pawn zones remain vanilla restrictions. | Low |
| Vanilla timetable/work priorities/apparel/inventory | Remain as ordinary vanilla save state; equipment/timetable changes already applied stay applied. | Low |
| Vanilla installation files | None are permanently mutated; no vanilla defs/XML/assemblies are edited. | None |
| Harmony patches | Unload with the mod; no persistent patch files. | None |

**Conclusion:** removing the mod does not corrupt vanilla installation files or delete saves/maps. The main risk is save-load warnings/dangling references when a save used split `OrderedWork_*` WorkTypes or mod-owned per-pawn data, plus stale global config on reinstall. Recommended before removal:

1. Back up the colony save(s) and the whole `Config/OrderedWork` folder (and optionally `Mod_OrderedWork_OrderedWorkMod.xml`).
2. In-game, revert structural changes before removing the mod: use `General → Danger zone → Reset config mod all` or Split/Merge revert/delete actions so the active WorkType structure matches `reference.json`/vanilla (no `OrderedWork_*` splits or custom givers/order), save, and restart so startup applies the reference structure. Keep a global config profile export if you want to restore custom configuration later.
3. Close RimWorld, then remove/disable the mod folder.
4. Optionally delete only the leftover mod files manually while the game is closed (never delete saves or maps):
   - `<RimWorld Config folder>/OrderedWork/` (the whole `Config/OrderedWork` folder: profiles, reference, active-profile, `*.owconfig.json`, libraries, backups, legacy `zones/`).
   - `<RimWorld Config folder>/Mod_OrderedWork_OrderedWorkMod.xml`.
5. Do not delete `.rws` saves or map files. If a clean save is needed, load the cleaned save once without the mod, review the vanilla Work tab/timetable/zones, and save a copy.

## 3. Cleanup proposal (approved 2026-12-24; Proposal A and Proposal B implemented)

Both proposals were approved by the user ("ambas procede", 2026-12-24). Proposal A (outside-save `Clean global files`) and Proposal B (inside-save `Remove Ordered Work data from this save`) are implemented — see `## Implementation record — Proposal A` and `## Implementation record — Proposal B` below. Both designs require blocking confirmation and a recoverable backup, with preview/disabled-state safety and no silent cleanup:

### Proposal A — Outside save / main menu: `Clean global files`

- Location: Config Mod → **Advanced → Config profiles** (or a dedicated safe-cleanup sub-section), enabled only when no colony save is loaded (main menu/outside game).
- Disabled/inactive while a save is loaded with a clear tooltip ("Unload the colony save before cleaning global files to avoid live configuration inconsistency").
- Scope: backs up and then removes only the mod's global installation files: the fixed `Config/OrderedWork` tree and `Mod_OrderedWork_OrderedWorkMod.xml`. It must never touch saves, vanilla config, other mods or the RimWorld installation.
- Behavior:
  1. Show exact paths/targets and counts (profiles, libraries, backups) in a review line; require a blocking destructive confirmation naming the targets.
  2. Write a recoverable backup first (proposal: sibling fixed folder `<Config folder>/OrderedWork-cleanup-backup-<yyyyMMddHHmmss>/` containing the copied `OrderedWork` tree and ModSettings XML; collision-free suffix; backup failure aborts with zero deletion). Keep backup retained (no automatic pruning) or let the user delete it manually later.
  3. Delete/clear only after successful backup; reset in-memory config caches; report result. Failure part-way must report exactly what was backed up/removed and never claim full success.
  4. Reinstall behavior: with backups outside `OrderedWork`, a fresh install starts with defaults; the user can manually restore the backup folder if desired.
- Prerequisites/risks: fixed folder only; no arbitrary paths/traversal; safe outside game only; must invalidate caches; must not delete `.rws` saves or map data; must not run during a loaded save.

### Proposal B — Inside save: `Remove Ordered Work data from this save`

- Location: Config Mod → **General → Danger zone** (or Advanced cleanup section), enabled only when a colony save is loaded.
- Scope: clears only this save's Ordered Work `GameComponent` data and restores mod-owned structures to vanilla/reference; never deletes the save file, vanilla zones/areas, vanilla timetable, pawns, items or map data.
- Behavior:
  1. Show a destructive review naming the current save and exactly what will be cleared: per-pawn entries (orders, overrides, anchors, equipment/inventory groups and overrides, pending restore), shared/per-map safe-zone config and restore memory, save-local equipment/schedule/focus libraries/fallbacks, and active structural profile back to vanilla/reference (no `OrderedWork_*` splits/givers/order/visibility).
  2. Require a blocking confirmation and write a recoverable backup first: copy the save file or write a backup snapshot of the mod component/settings/profile under the fixed `Config/OrderedWork/backups/` with a timestamped collision-free name; backup failure aborts with zero mutation. Recommend saving a copy and restarting after cleanup so runtime-generated `OrderedWork_*` WorkTypes and Work tab columns disappear and vanilla structure is rebuilt.
  3. Clear the `OrderedWorkGameComponent` entries/local configs/anchors/safe overrides and write/apply the reference profile (or select reference-backed profile) so the next startup does not recreate split WorkTypes; release/restore managed safe-zone restrictions to valid vanilla/normal areas without deleting any vanilla zone/area; leave vanilla timetable/work priorities/areas valid (restore from `safeZoneRestore` where present, otherwise clear mod override only).
  4. Keep the save file and vanilla areas; after cleanup, advise saving a copy and restarting RimWorld to drop runtime dynamic defs. A second cleanup run must be idempotent/no-op.
- Risks to document: in-progress jobs/queued mod intents may be cancelled; split WorkType references in existing save data need normalization/removal before restart; running cleanup while the game is active leaves runtime defs until restart; backup location must be outside the live config tree or clearly named; rollback on partial failure must preserve data.

### Implementation plan for approval (tests/config/localization first)

1. **Pure Core rules/tests first** (no RimWorld/IO): cleanup eligibility (outside save vs loaded save), confirmation requirement, fixed target list/validation (no traversal), backup naming/collision, zero mutation on invalid/unconfirmed/backup failure, save cleanup plan enumerating exact component fields and preserving vanilla zones/save file, idempotent second run, reference/profile revert plan.
2. **Adapters/UI**: outside-save action disabled while `Current.Game != null` (implemented for Proposal A); in-save action enabled inside a loaded colony save and disabled outside save with a tooltip (implemented for Proposal B); blocking confirmations naming targets/save; backup success/failure alerts/logs; no per-frame work; cache invalidation after success.
3. **Tests/source guards**: RED/GREEN Core tests, UI wiring/disabled-state/confirmation/backup-failure tests, source guards proving no `File.Delete`/save deletion outside allowed cleanup paths and no vanilla area deletion.
4. **Config/localization**: EN/ES/ES-LatAm parity for section titles, buttons, disabled tooltips, confirmation titles/messages/buttons, backup/success/failure/restart notices; update docs/tasks/test counts.
5. **[x] Runtime validation (confirmed by user in-game 2026-12-24)**: unload/load save transitions, backup files present/inspectable, reinstall behavior, save copy still loadable, vanilla zones/areas visible and intact, split WorkTypes gone after restart.

## Approval log

- **2026-12-24 — user approved both proposals** with the reply "ambas procede" (approved scope, backup location/naming, confirmation copy and save/global cleanup boundaries).
- **Proposal A — implemented** in its batch; evidence below.
- **Proposal B — implemented** in this batch (inside-save component cleanup, recoverable backup, safe restriction release, vanilla/reference profile revert, idempotent no-op, UI/localization/docs); evidence below.

## Implementation record — Proposal A (2026-12-24, suite 500)

Implemented the approved outside-save `Clean global files` action only.

- **Pure Core rules/path validation** (`Source/OrderedWork.Core/GlobalCleanupRules.cs`): fixed targets `Config/OrderedWork` tree and `Mod_OrderedWork_OrderedWorkMod.xml` only; eligibility (`Current.Game == null` / `IsEligible(false)`); absolute rooted config-folder normalization; fixed-target validation as direct children (no traversal/arbitrary paths); collision-free sibling backup naming `OrderedWork-cleanup-backup-<yyyyMMddHHmmssfff>-<counter>` (counter starts at 0, invariant timestamp); backup path validation; plan model/counts. Localization keys live in pure `ConfigTextCleanup.cs`.
- **Core filesystem backend** (`Source/OrderedWork.Core/GlobalCleanupBackend.cs`): rejects active game with zero mutation; validates fixed targets and rejects wrong target types/reparse points; treats missing targets as success no-op without backup; selects the first free collision-free sibling backup path under the config folder; copies the complete `OrderedWork` tree (preserving directories, empty nested dirs, `.bak` and legacy files) plus the ModSettings XML into `OrderedWork-cleanup-backup-<stamp>-<counter>/`; backup failure/partial copy removes the partial backup and aborts with **zero deletion**; deletes only the fixed targets after a verified backup; reports partial deletion honestly with `BackupPath`, `RemovedTargets`, `FailedTarget` and failure error (never false success). Save files/maps, vanilla config and other mods are never referenced.
- **RimWorld adapter** (`Source/Services/GlobalCleanupService.cs`): uses `WorkConfigPaths.ConfigFolderPath` and exact `WorkConfigPaths.ModSettingsFile`/`ModSettingsPath` (`Mod_OrderedWork_OrderedWorkMod.xml`, verified from RimWorld `LoadedModManager.GetSettingsFilename` format `Mod_{FolderName}_{ModTypeName}.xml`), passes `Current.Game != null` to the guard, logs success/failure with backup path and reason, and after successful non-no-op cleanup calls `OrderedWorkMod.ResetSettingsAfterGlobalCleanup()`.
- **Settings reset/write suppression** (`Source/Config/OrderedWorkSettings.cs`, `Source/Mod/OrderedWorkMod.Cleanup.cs`): `ResetToDefaults()` resets every persisted ModSettings value in place (including auto-import modes/lists/include-WorkTypes, clothing template, colors, zones gates/weights, focus planning, equipment policies, UI preferences); cleanup resets drafts/session state and invalidates `WorkConfigStore`, `EquipmentSetStore`, `EquipmentCatalogBuilder`, `SchedulePresetStore`, `WorkFocusPresetStore`, `WorkTypeColorRegistry`, `WorkTypeTintRegistry`, `QualityColorRegistry`, `HiddenWorkTypeService` and auto-import UI caches. `OrderedWorkMod.WriteSettings` override suppresses RimWorld settings rewrites after cleanup so old in-memory settings are not written back over the cleaned state; if a default ModSettings XML is later recreated while the mod remains loaded it is harmless (user message explains backing up, cleaned files, and disabling/removing the mod/exit/restart).
- **Config Mod UI** (`Source/Mod/OrderedWorkMod.SettingsTabs.cs`, `Source/Mod/OrderedWorkMod.Cleanup.cs`, `Source/UI/Dialogs/Dialog_GlobalCleanupConfirm.cs`): Advanced tab adds fixed section `AdvancedCleanupSection = "advanced-cleanup"` titled `Uninstall cleanup` (EN/ES/ES-LatAm). The `Clean global files` button is disabled with a clear tooltip while a colony save/game is loaded (`Current.Game != null`), enabled outside save with a review tooltip, and single click never deletes: it builds the plan once on click and opens blocking `Dialog_GlobalCleanupConfirm` (`absorbInputAroundWindow`, no outside close, explicit Cancel + danger Confirm) naming the fixed targets, backup policy, counts and that saves/vanilla/other mods are never touched. Confirm runs the service and shows a temporary success/no-op/failure/partial message with backup path; logs include the backup path/reason.
- **Localization**: EN/ES/ES-LatAm parity 0/0 for all 23 new `OrderedWork.Config.Cleanup.*` keys; no raw user-facing strings.
- **Tests/source guards first**: added 9 focused tests (suite 491→500; all 491 previous tests preserved): `TestGlobalCleanupRulesAndPaths`, `TestGlobalCleanupBackupAndDeleteOnlyTargets`, `TestGlobalCleanupBackupFailureZeroDeletion`, `TestGlobalCleanupMissingTargetsNoOp`, `TestGlobalCleanupBackupCollisionNaming`, `TestGlobalCleanupActiveGameRejected`, `TestGlobalCleanupPartialDeleteHonest`, `TestGlobalCleanupSettingsResetAndWriteSuppressionSourceGuard`, `TestGlobalCleanupUiWiringAndLocalization`, plus updated `TestSettingsTabMapping`/`TestConfigModR2TabsAndPlacement` for 23 unique sections and `advanced-cleanup`. Observed RED (compile errors from missing rules/backend/types), then GREEN. `pwsh scripts/verify.ps1` passed: build 0 warnings/0 errors, tests 500/500, localization 0 errors/0 warnings. No commit/DLL copy.
- **[x] Runtime validation confirmed (user, 2026-12-24)**: outside-save button enabled / in-save disabled tooltip, blocking modal copy/confirm path, backup folder content/inspectability, no-op with no files, successful delete leaves saves/vanilla/other mods untouched, reinstall default state, and default ModSettings XML rewrite behavior.

## Implementation record — Proposal B (2026-12-24, suite 508)

Implemented the approved inside-save `Remove Ordered Work data from this save` action without changing Proposal A. Both actions live in Config Mod → **Advanced → Uninstall cleanup** (`advanced-cleanup`): Proposal A remains outside-save-only (`Current.Game != null` disables it); Proposal B is enabled only inside a loaded colony save and disabled outside save with a tooltip.

- **Pure Core rules/backend** (`Source/OrderedWork.Core/SaveCleanupRules.cs`, `SaveCleanupBackend.cs`): eligibility (`IsEligible(hasActiveGame)` true only inside a save), fixed backups directory validation under `Config/OrderedWork/backups` (absolute root, direct child, no traversal), save token sanitation/cap, collision-free backup naming `save-cleanup-<save>-<yyyyMMddHHmmssfff>-<counter>.json` (context snapshot) and `.rws` (optional current save copy), backup path validation, plan/counts and `HasModData`/no-op detection, local equipment/schedule/focus clear rules (empty lists/maps/fallbacks/presets, current schema, `Initialized = true`, revision bump only on change), idempotent second clear, and pure restriction-release decision (restore valid remembered vanilla area; otherwise clear managed restriction to unrestricted; leave unmanaged vanilla restrictions).
- **Backup first**: before any mutation the adapter always writes a JSON context snapshot and, when RimWorld exposes the current save path (`WorldInfo.FileNameNoExtension` matched against `GenFilePaths.AllSavedGameFiles` inside `SavedGamesFolderPath`, `.rws` only), also copies that save file beside it with the same collision-free timestamp/counter base. Both live in the fixed `Config/OrderedWork/backups/` folder. Files are written to `.tmp` then moved; any failure removes partial/temp files and aborts with **zero** save/component/profile/global mutations. The live save file is never deleted or overwritten.
- **Snapshot format and restore guidance**: `format: "orderedwork.savecleanupbackup"`, `schemaVersion: 1`, `createdUtc`, `saveName`, `colonyName`, `saveFileExposed`, `restoreGuidance`, `component` (all persisted per-pawn entries/orders/overrides/equipment/inventory/pending restore, dressing anchors, safe-zone names/default/per-map overrides, `initialized`, save-local equipment/schedule/focus config blocks), `settings` (all persisted ModSettings values) and `profile` (selected/active profile, reference, raw pending edits, named structural/full config profile names and library file names; global libraries are preserved and never modified). Restore a `.rws` backup by copying it into RimWorld's `SavedGames` folder under a new name and loading it; without a save copy use the JSON snapshot to restore `OrderedWorkGameComponent` fields, ModSettings, active/reference profile and pending edits manually before loading with the mod.
- **Adapter** (`Source/Services/SaveCleanupService.cs`): active-save guard; read-only plan naming save/colony; backup-first ordering; calls `WorkConfigStore.RevertActiveProfileForSaveCleanup()` then `SafeZoneService.ReleaseManagedRestrictionsForSaveCleanup()` and `OrderedWorkGameComponent.ClearSaveDataForCleanup()`; on success invalidates `EquipmentDressTracker.ResetAll`, `EquipmentTransferTracker.Clear`, `EquipmentCatalogBuilder`, `EquipmentSetStore`, `SchedulePresetStore`, `WorkFocusPresetStore`, `SafeZoneStore`, `HourFocusService`, `ActiveWorkService`, `SafeZoneService`, `WorkOrderService` available types and `HiddenWorkTypeService`; logs backup path/outcome; clean second run returns success no-op without backup.
- **Component clear** (`Source/Game/OrderedWorkGameComponent.cs`): clears entries, dressing anchors, safe-zone names/default/per-map overrides, keeps `initialized = true` to prevent colony re-initialization, clears local configs with `Initialized = true` so the one-load migration cannot re-import global libraries, and syncs the Scribe DTOs.
- **Restriction release** (`Source/Services/SafeZoneService.Lifecycle.cs`): reuses existing `FindMemory`/`ResolveRememberedArea`/`ResolveCandidates`/`ResolveEffectiveNormalArea`/`SetReleasedArea`; paired area/enable state only on pawn `playerSettings.AreaRestrictionInPawnCurrentMap`, never deletes/edits `Area_Allowed`/`Area_Home` or map data. Vanilla timetable, priorities, items and other mods remain untouched; queued mod-specific equipment jobs may remain/cancel harmlessly, and saving a copy + restarting clears runtime `OrderedWork_*` defs.
- **Profile revert** (`Source/Game/SaveCleanupProfile.cs`, `Source/Config/WorkConfigStore.cs`): pure vanilla/reference profile rules remove `OrderedWork_*` splits and compare against the reference; `WorkConfigStore.BuildSaveCleanupPlan`/`RevertActiveProfileForSaveCleanup` use existing reference/load/save/select/cache APIs. Rewrites only the selected active structural profile to the vanilla reference, clears only its validated `<profile>.pending.json` (rollback if pending deletion fails), re-saves the selected profile name and invalidates profile caches. Named structural profiles, full config profiles (`*.owconfig.json`) and all global libraries are preserved. Revert applies globally on next restart (stated in quiet section/modal/message/restart notice via `UiRestartNotice.SaveCleanup`, item `Uninstall save cleanup`).
- **Localization/UI** (`ConfigTextCleanup.cs`, EN/ES/ES-LatAm `OrderedWork.xml`, `OrderedWorkMod.SaveCleanup.cs`, `Dialog_SaveCleanupConfirm.cs`, `UiRestartNotice.cs`): EN/ES/ES-LatAm parity 0/0 for 26 new `OrderedWork.Config.SaveCleanup.*` keys plus `OrderedWork.Config.RestartNotice.Item.SaveCleanup`; second button `Remove Ordered Work data from this save` opens blocking `Dialog_SaveCleanupConfirm` (no outside close, explicit Cancel + danger Confirm) naming the current save/colony, exact fields/counts to clear, managed restriction release, profile revert/preservation/global restart effect, backup path policy and never-touched save/maps/vanilla zones; single confirm only, no direct deletion.
- **Tests/source guards first**: added 8 focused tests (suite 500→508; all 500 previous preserved): `TestSaveCleanupRulesEligibilityPlanAndBackupNaming`, `TestSaveCleanupBackupFixtureOrderingAndFailure`, `TestSaveCleanupClearLocalConfigsFixture`, `TestSaveCleanupRestrictionReleasePlanFixture`, `TestSaveCleanupProfileRulesAndFixtureRevert`, `TestSaveCleanupServiceSourceGuards`, `TestSaveCleanupUiWiring`, `TestSaveCleanupLocalizationParity`. Observed RED (compile errors from missing `SaveCleanupRules`/backend/profile APIs), then GREEN. `pwsh scripts/verify.ps1` passed: build 0 warnings/0 errors, tests 508/508, localization 0 errors/0 warnings. No commit/DLL copy.
- **[x] Runtime validation confirmed (user, 2026-12-24)**: loaded-save button enabled/outside-save disabled tooltip; blocking modal copy/confirm/cancel; `.json` + `.rws` backup presence/restore; backup failure zero mutation; component/config clear and one-load no re-import; remembered area restore vs unrestricted without deleting `Area_Allowed`; active profile vanilla after restart while named configs/libraries remain; idempotent second run; vanilla zones/areas/timetable/priorities/items intact after save copy + restart.

## Consolidated checklist — runtime confirmed (2026-12-24)

- [x] Proposal A (`Clean global files`): outside-save enabled / loaded-save disabled tooltip, blocking review/confirm/cancel, backup folder content/retention, no-op without targets, backup failure zero deletion, honest partial-delete reporting, saves/vanilla/other mods untouched, reinstall defaults and ModSettings reset/write suppression.
- [x] Proposal B (`Remove Ordered Work data from this save`): enabled only in a loaded colony save / disabled outside with tooltip, blocking review naming save/colony and exact cleared fields, backup first (`.json` context snapshot + `.rws` save copy when exposed) with zero mutation on failure, component/local config clear with initialized markers, managed restriction release to remembered vanilla area or unrestricted without deleting `Area_Allowed`, active structural profile reverted to vanilla reference with pending edit cleared while named profiles/full configs/libraries preserved, idempotent second-run no-op, vanilla zones/timetable/priorities/items intact and save copy loadable after restart.
- Deferred: no further cleanup work is pending or planned. Manual safe uninstall steps remain in `docs/reference/save-and-config.md` for reference.

## Log

- L1: Safe uninstall audit and two-stage cleanup proposal recorded; approval requested.
- L2: User approved both proposals ("ambas procede", 2026-12-24); Proposal A (`Clean global files`) implemented (suite 500).
- L3: Proposal B (`Remove Ordered Work data from this save`) implemented (suite 508).
- L4 (2026-12-24): User confirmed cleanup is functional in-game: "comprobado, esta funcional". Proposal A and Proposal B runtime validation accepted; no further cleanup work pending. Dead Config localization keys removed and shared pure cleanup path/name helpers extracted with focused tests (suite 508→510; build 0/0; localization 0/0; `pwsh scripts/verify.ps1`).
