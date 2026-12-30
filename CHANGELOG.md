# Changelog

All notable changes to Abysmal Ordered Work are documented here.
This format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [0.3.0] - 2026-12-29

### Added
- Hide Work / Schedule main tabs (2026-12-30; suite 524→526, build 0 warnings/0 errors, localization 0 errors/0 warnings; in-game runtime validation pending): optional persisted `hideWorkTab`/`hideScheduleTab` switches default OFF in Config Mod → WorkType (`Hide Work main tab` first row) and Scheduler (`Hide Schedule main tab` top-level after the Focus planning master switch), always visible outside sections with no new section keys. Pure Core `MainTabVisibilityRules`; presentation-only Harmony postfix on `MainButtonWorker.Visible` getter and prefix on `MainButtonWorker.InterfaceTryActivate` (per-tab silent hotkey suppression) reading settings live; no `MainButtonDef`/window mutation, `WorkControl` never hidden, `ToggleTab` untouched for other mods, missing defs safe without per-frame log/def lookup. Open hidden tab closes on switch ON (`OpenTab == def`, `GetNamedSilentFail`, `ToggleTab(def, false)`); Work Control `View: Numeric` hidden while Hide Work is ON; additive global config snapshot fields (`hideWorkTab`/`hideScheduleTab`, schema 1 unchanged); EN/ES/ES-LatAm `AbysmalOrderedWork.Config.Rules.HideWorkTab(+Tip)` and `AbysmalOrderedWork.Config.SchedulerFocus.HideScheduleTab(+Tip)`. Tests `TestMainTabVisibilityRules` and `TestMainTabVisibilitySourceGuards` first observed RED then GREEN 524→526 (all 524 previous tests preserved); `docs/reference/mod-settings.md`, `features.md`, `work-control.md`, `equipment-execution.md`, `STATUS.md`, `CHECKLIST.md`, task doc updated; no commit/DLL copy.

### Changed
- Dead-code refactor sweep (2026-12-30; suite 531/531 unchanged, build 0 warnings/0 errors, localization 0 errors/0 warnings; no behaviour change): recent-change cleanup removed dead `PinRowCache.Id` and `WorkTypeRowCache.DefName`, replaced local `DistinctExactNames` with pure `AutoImportRules.NormalizeNames` (nullable parameter widened, 3 call sites unified), passed the already-built `WorkTypeTabCacheKey` into `DrawWorkTypeClothingCompatibility(list, key)` instead of rebuilding it, and replaced the `"Work"` literal in Work Control with `MainTabVisibilityRules.WorkDefName`; repo-wide cleanup removed 16 proven-unused private/internal members (`ApparelDetails`, `DrawGhostSlot`, `DrawWeapon`, `GlobalTagNamesRevision`, `PickUpAndHaulCompat.IsAvailable`/`IsAvailableFor`, `NamedStat`, `selectedGlobalEntryKey`, `ToggleInventoryContext`, `WorkTypeTintRegistry.GetDefaultColor`, write-only `equipmentLeftScroll`/`equipmentWeaponsScroll`, unused `weaponsScrollOwner`, and `EquipmentSearchOrigin.PawnCenter`/`TargetCenter`/`WholeMap` on the internal type) plus 2 reset assignments; `docs/reference/features.md` and `ui-gadgets.md` updated; public API/Scribe keys/DTOs/Defs/Harmony untouched; no commented-out code or TODO/FIXME/HACK comments existed; deferred/uncertain items recorded in `odd/tasks/dead-code-refactor-sweep.md`. Verification: test project 531/531, localization 0/0, `pwsh -NoProfile scripts/verify.ps1` exit 0.
- Recommendation pins right-click removal (2026-12-30; suite 527→528, build 0 warnings/0 errors, localization 0 errors/0 warnings; in-game runtime validation pending): Config Mod → WorkType → Recommendation pins no longer draws the per-row `x` remove button (row or drag ghost); right-clicking a pin row removes it using the shared right-click row-removal pattern (`EventType.MouseDown`, `button == 1`, `Mouse.IsOver(row)`, `Event.current.Use()`, ignored while dragging) without starting a drag, while drag reorder, gap/target visuals and `Settings.recommendationPins` order are unchanged. `AbysmalOrderedWork.Config.Rules.PinsInfo` copy in EN/ES/ES-LatAm and the code fallback mention right-click removal without renaming keys; `TestRecommendationPinsRightClickGuard` source guard first observed RED then GREEN; docs updated.
- Functional release version 0.3.0 (2026-12-29; first functional release version, alpha suffix dropped; suite **524/524**, build 0 warnings/0 errors, localization 0/0): dropped the `0.3.0-alpha.*` suffix from the current version lines; owner-confirmed runtime validation of the Scheduler and Equipment clipboards and the WorkType display-language fix working in-game (2026-12-29), plus the latest DLL validation confirmed generally (covering the hidden-WorkType reference reset and Emergency equipment intent API build compatibility; external-caller auto-dress remains a future Security-integration scenario, not an invented itemized test); current version aligned to the 0.3.0 functional release. Also recorded the missing `AbysmalOrderedWork.Config.Common.Cancel` localization fix (missing at Config Mod → WorkTypes → Split → edit existing split → Cancel; added in EN/ES/ES-LatAm and localization verification extended to scan `ConfigText(...)`/local `T(...)` references).
- Emergency equipment intent API (2026-12-29; suite 522→524, build 0 warnings/0 errors, localization 0 errors/0 warnings; in-game runtime validation pending): added pure Core `EquipmentEmergencyRules` (`IsEmergencyActive` = `drafted || hasExternalIntent`, `NormalizeSource` trims/blank→null), runtime `EquipmentEmergencyService` (`ConditionalWeakTable<Pawn, State>` never static Pawn retention; source-keyed `Dictionary<string, int>` OrdinalIgnoreCase reference counts; idempotent `Set`, reference-counted `Request` returning a weak-pawn disposable subscription, `Release`/`Clear`/`ClearAll`/`ResetAll`; change notification only when external intent flips false↔true, args carry Pawn/ExternalIntentActive/EmergencyActive, handler exceptions isolated with `Log.ErrorOnce`) and public `AbysmalOrderedWork.Services.EquipmentEmergencyApi` (`IsEmergencyActive`, `HasEmergencyIntent`, `SetEmergencyIntent`, `RequestEmergencyIntent`, `ClearEmergencyIntent`, `ClearAllEmergencyIntents`, `EmergencyChanged`) plus public `EquipmentEmergencyChangedEventArgs`. Wired effective Emergency into `EquipmentPlanBuilder.Build` resolution context and `EquipmentTagAnalysis.Analyze`, added `e|1`/`e|0` to `EquipmentDressTracker.EquipmentStateHash` so plan-cycle caches replan on intent toggle, and reset `EquipmentEmergencyService` on game construction/load/new game/cleanup and save cleanup; auto-dress reuses existing 180-tick autonomy/pre-work paths and `EquipmentActionAvailability.HasAssignedSet` already counts Emergency ids. No UI, no localization keys, no `PawnWorkOrder`/Scribe fields, no schema bump, no new tick loop. Tests first: `TestEquipmentEmergencyRules` and `TestEquipmentEmergencyApiAndWiringSourceGuards`, observed RED (missing types) then GREEN 522→524; added `docs/reference/equipment-intent-api.md` and updated assignments/features/how-to/docs map/README/STATUS/CHECKLIST/task docs. Runtime in-game validation pending.
- Abysmal Framework slice 2 consumption (2026-12-29; suite 521→522, build 0 warnings/0 errors, localization 0 errors/0 warnings; owner-reported runtime validation pass 2026-12-29, general pass no issues observed in-game, not itemized): owner request S1 "vale procede". Deleted the 10 local duplicates (`Source/AbysmalOrderedWork.Core/UiScrollRules.cs`, `Source/UI/Layout/{UiInset,UiKeyBindings,UiDragGhost,UiDragPriority,UiDragToggle,UiDragState,UiDragList,UiScrollPane}.cs`, `Source/UI/WorkPanel/WorkGridScrollView.cs`) and migrated all references to `Abysmal.Framework.Core`/`Abysmal.Framework.UI.Layout` across 22 `Source/**/*.cs` files plus `Tests/AbysmalOrderedWork.Tests/Program.cs`, adding required usings while preserving domain usings and behavior. `AbysmalOrderedWorkStartup` assigns the four framework hooks once in `ConfigureFrameworkHooks()` before the try/settings early-return: `UiDragGhost.DestinationBodyProvider`/`WorkControlDestinationBodyProvider`, `UiDragState.Log` preserving legacy `[AbysmalOrderedWork]` player-log output for WorkControl/Config categories, and `UiDragList.MoveTargetIndex = EquipmentInventoryViewRules.MoveTargetIndex`. Moved-type source guards now read sibling `AbysmalFramework/Source/...` files and focused registered `TestAbysmalFrameworkSlice2MigrationContract` pins absent duplicates, required framework types/usings, the four hook assignments, no old `AbysmalOrderedWork.Core.UiScrollRules`/`AbysmalOrderedWork.UI.Layout.{UiInset,UiKeyBindings,UiDrag*,UiScrollPane}` namespace references and no old local file reads in tests. Added `odd/tasks/abysmal-framework-slice2-migration.md`; reconciled README/STATUS/CHECKLIST/docs current state and old local paths. Abysmal Framework **0.2.0+** is the required external prerequisite; no bundled `Abysmal.Framework.dll` and framework-first `scripts/verify.ps1` remain intact. UI scroll/drag/log hook runtime validation closed as an owner-reported general pass (2026-12-29, no issues observed in-game, ES: "comprobado, sin problemas dentro del juego"; not itemized per check); no commit or RimWorld sync.
- Abysmal Framework slice 1 T5 closeout (docs-only, 2026-12-28; suite 521/521 unchanged, build 0/0, localization 0/0): recorded the owner-reported T5 runtime pass and closed T1-T5, marking the Abysmal Framework slice 1 migration complete. The owner reported a general pass, not itemized per checklist entries 1-5 (ES: "bien, parece que todo a salido bien. asi que consideraria completado el tema. ... esta listo el framework a mi consideracion, t5 hecha."). Coordinator log evidence from `C:/Users/navar/AppData/LocalLow/Ludeon Studios/RimWorld by Ludeon Studios/Logs/Player.log` (1627 lines, 2026-12-28 20:24): 0 Exception lines; 0 assembly-load/missing-dependency failures; load order line 910 `- Abysmal683.AbysmalFramework` before line 922 `- Abysmal683.AbysmalOrderedWork`; one startup WARN line 289 `Mod Abysmal Ordered Work dependency (Abysmal683.AbysmalFramework) needs to have <downloadUrl> and/or <steamWorkshopUrl> specified.` is a framework-side `About.xml` gap owned by the framework session, not Abysmal Ordered Work. Docs-only closeout updated `odd/tasks/abysmal-framework-slice1-migration.md`, `CHECKLIST.md`, `README.md`, `STATUS.md`, `CHANGELOG.md`, `docs/README.md`, `docs/reference/features.md` and `docs/reference/verification.md`; no code/tests/language/framework changes and no itemized scenario results invented.
- WorkType display-language fix (2026-12-28; suite 520→521, build 0 warnings/0 errors, localization 0 errors/0 warnings; runtime in-game confirmation pending): added pure Core `WorkTypeLanguageRules` (`ShouldApplyStoredText` true only for custom/split entries; `ResolveDisplayLabel` prefers live label for vanilla, stored label for custom splits, then fallback label/defName); `AbysmalOrderedWorkStartup.ApplyProfile` now gates stored `Label`/`ActionWord`/`Description` assignment on `ShouldApplyStoredText(wt.Vanilla)` so vanilla/live WorkTypes keep active game-language live def text while visibility/hidden, natural priority, giver wiring/order and split creation stay unchanged; `WorkConfigProfileService.ReconcileWithLive` refreshes stored `Label`/`ActionWord`/`Description` for vanilla/live profile entries from current live defs each reconcile while custom splits keep stored text; `SplitMergePanel.Candidates` uses `ResolveDisplayLabel` for Order/Merge rows. Added focused `TestWorkTypeLanguageRulesAndSourceGuards` (pure rules plus source guards for ApplyProfile gate, ReconcileWithLive refresh and Candidates resolver), first observed RED (missing `WorkTypeLanguageRules`) then GREEN 520→521; updated docs/tasks and current counts without touching profile JSON, framework repo, `docs/steam/*` or `odd/tasks/steam-workshop-assets.md`; no commit or RimWorld sync.
- Abysmal Framework slice 1 migration T2-T4 completion (2026-12-28; suite 519→520, build 0 warnings/0 errors, localization 0 errors/0 warnings; T5 later closed as an owner-reported runtime pass in the closeout entry above): T2 migrated extracted framework helpers/types to `Abysmal.Framework.Core`/`Abysmal.Framework.UI.Layout`, deleted all 10 duplicate framework source files (`AtomicJsonRecordStore`, `CleanupPathRules`, `CleanupNameRules`, `LibraryRowRules`, `SaveNameRules`, `UiSpacing`, `UiColors`, `UiBorder`, `UiValidation`, `UiNameField`) and added the `Private=false` Abysmal.Framework reference to `Source/AbysmalOrderedWork.Core/AbysmalOrderedWork.Core.csproj`; T3 moved name-error localization keys to `Abysmal.Framework.Name.Error.*` and removed the five old `AbysmalOrderedWork.Name.Error.*` keys from all three language files; T4 added focused source-guard test `TestAbysmalFrameworkMigrationContract` pinning `About/About.xml` modDependencies/displayName/loadAfter for `Abysmal683.AbysmalFramework`, the three csproj HintPath/Private references (`Source`/`Core` `Private=false`, `Tests` `Private=true`), framework-first `scripts/verify.ps1`, absence of the 10 duplicates and bundled framework DLL, and no old name-error keys or extracted namespaces in `Source`, then reconciled README/STATUS/CHECKLIST/docs/task current state and counts (519→520). T1 wiring (dependency/loadAfter, csproj references, framework-first verify) shipped earlier (suite 519). T5 throwaway-colony in-game runtime validation was closed later as an owner-reported pass (2026-12-28, see closeout entry above); no commit or RimWorld sync.
- Hidden-WorkType reference reset adjustment (2026-12-25; suite 518→519, build 0 warnings/0 errors, localization 0 errors/0 warnings; in-game runtime validation pending): `Restore reference order` in the WorkType order action row now enables when the order differs from `reference.json` or any editable WorkType is hidden, keeps two-step confirmation, and restores each WorkType's reference `Hidden`/`Visible` state from `reference.json` alongside the reference order (clearing hidden on custom split WorkTypes absent from reference) without touching pawn priorities; EN/ES/ES-LatAm `AbysmalOrderedWork.Config.Rules.*` restore tooltips/messages updated for order and visibility, test `TestWorkOrderRestoreVisibilityGuard` added (suite 518→519), docs `mod-settings` and `configure-work-rules` updated; runtime validation pending.
### Removed
- Unused localization keys (2026-12-30; suite 531/531 unchanged, build 0/0, localization 0/0): removed 20 zero-reference keys from all three language files (English, Spanish, SpanishLatin; 60 entries): 13 retired `AbysmalOrderedWork.Config.Profiles.*` keys (`Info`, `ListError`, `Selected`, `SaveAs`, `SaveCurrent`, `SaveCurrentTip`, `WritePending`, `WritePendingTip`, `WrotePending`, `FailedPending`, `Reference`, `Saved`, `FailedSave`), `AbysmalOrderedWork.Config.SettingsTab.SchedulerFocus`, `AbysmalOrderedWork.Profiles.Empty`/`Active`, and the 4 `AbysmalOrderedWork.Equipment.Editor.WeaponTitle`/`WeaponEmpty`/`WeaponHint`/`WeaponPrimary` keys orphaned by the dead `DrawWeapon` removal. The 7 dynamic `AbysmalOrderedWork.Equipment.Tabs.*` keys built by `"AbysmalOrderedWork.Equipment.Tabs." + id` were kept; encoding/BOM/CRLF preserved; `scripts/verify-localization.ps1` unchanged.

### Fixed

- WorkType clothing tag button + include checkbox gating (2026-12-30; suite 530→531, build 0 warnings/0 errors, localization 0 errors/0 warnings; in-game runtime validation pending): Config Mod → WorkType row clothing tag buttons now show when Tags auto-import is `All`/`Todo`, or `List`/`Lista` with `Include tags assigned to WorkTypes` on, and stay hidden under `None`/`Ninguno` or `List` with include off (pure Core `AutoImportRules.ShowWorkTypeTagButtons`), replacing the old inline include-only gate in `WorkOrderRulesPanel.Draw`; the `WorkTypes and clothing` checkbox is drawn only under `List`/`Lista` (pure `AutoImportRules.ShowIncludeWorkTypesOption`), still bound to the same `autoImportTagsIncludeWorkTypes` field as the unchanged Equipment Tags checkbox, and the WorkType cache fingerprint includes the combined rule so mode switches invalidate rows immediately. `WorkTypeClothing.Info` EN/ES/ES-LatAm copy and the code fallback describe the new gating. Tests `TestWorkTypeClothingVisibilityRules` (all six mode/include combinations plus option visibility) and updated source guard `TestWorkTypeClothingIncludeToggleAndPerRowGateGuard` observed RED then GREEN 530→531; docs synced; supersedes the always-visible checkbox wording from the earlier suite 528→530 entry.
- WorkType tab FPS caching + WorkType clothing include toggle (2026-12-30; suite 528→530, build 0/0, localization 0/0; runtime check pending): removed per-OnGUI-event disk/JSON reads and heavy rebuilds in Config Mod → WorkType. `WorkConfigStore` now caches `reference.json` and exposes monotonic `Revision`; pure Core `WorkTypeTabCacheKey`/`WorkTypeTabFingerprintBuilder` key caches for profile/reference/ordered WorkTypes, row labels/tooltips/measured clothing buttons/actions, recommendation pin rows, clothing section copy/widths/has-assignments, and Split/Merge defaults/giver lookups (profile + revision + settings fingerprint + global tag revision + language); same-session edits invalidate immediately and only cheap dictionary lookups/layout/input remain per frame. `WorkTypes and clothing` now draws an always-visible `Include tags assigned to WorkTypes` checkbox before the action row independent of auto-import mode, bound to the same field as the Equipment Tags checkbox (both sync), reusing existing keys; `WorkTypeClothing.Info`/`IncludeWorkTypeTagsTip` copy updated EN/ES/ES-LatAm; tests `TestWorkTypeTabCacheKeyRules` and `TestWorkTypeClothingIncludeToggleAndPerRowGateGuard` observed RED then GREEN.
- Scheduler and Equipment clipboards (2026-12-25; suite 514→518, build 0 warnings/0 errors, localization 0 errors/0 warnings; in-game runtime validation pending): added a session-only Scheduler full 24-hour schedule clipboard (`ScheduleClipboardRules`/`ScheduleClipboard`, `Clipboard` FloatMenu beside Load/Save in the Schedule hours module, live paste through `ScheduleAdapter.SetHour`) for the S1/S2 request, and a session-only Equipment sets clipboard beside the `Sets` title (`EquipmentSetClipboardRules`/`EquipmentSetClipboard`, `Copy sets`/`Paste sets`, replacement of Mandatory/Emergency/Principal role lists resolving only existing local sets and reporting omitted count) for S1/S3; neither touches Focus overrides, presets, zones, WorkType assignments/priorities, local set definitions or other pawns. EN/ES/ES-LatAm keys added with parity; T1 tests 510→514 and T2 tests 514→518; T3 reconciled README, STATUS, CHECKLIST, docs README/reference and task docs. Runtime validation pending.
- Runtime validation docs closeout (2026-12-24; docs-only, suite 510 unchanged): the user confirmed runtime validation broadly for implemented features with no issues observed and asked to close `clothing-equipment` (verbatim: "varios pendientes d validacion en este punto se consideraria validados. no e notado ningun problema de los que as listado. el de clothin equipment no lo habiamos ya evaluado? que esta cerrado, actualizalo y cierralo"). Marked `odd/tasks/clothing-equipment.md` Closed (dated L193 log entry, pending-runtime section confirmed, deferred ideas retained as future non-pending ideas); updated implemented task docs to Complete with user-confirmed runtime status and cleared stale pending-runtime checkboxes; added the broad user-confirmation note at the top of `CHECKLIST.md` Runtime pending (checkboxes retained reference-only/non-blocking, no per-step instrumentation claimed); reconciled current state in `STATUS.md`, `README.md`, `docs/README.md` and this changelog. All implemented features are runtime-confirmed; remaining task docs are future/external only (`defend-zone-assigner.md`, user-owned `steam-workshop-assets.md`). No code/tests/localization changes; suite remains 510.
- Uninstall cleanup runtime confirmation, dead localization key removal and pure cleanup helper extraction (suite 510): user confirmed cleanup functional in-game ("comprobado, esta funcional", 2026-12-24), accepting Proposal A and Proposal B runtime validation and closing cleanup work with no further cleanup pending. Removed confirmed dead keys `AbysmalOrderedWork.Config.General.RestartNotice`, `AbysmalOrderedWork.Config.Rules.RestartNotice`, `AbysmalOrderedWork.Config.Rules.RestartApply` and `AbysmalOrderedWork.Config.General.ProfilesSection` from all three `Languages/{English,Spanish,SpanishLatin}/Keyed/AbysmalOrderedWork.Config.xml` files (source refs 0; EN/ES/ES-LatAm parity preserved). Extracted pure Core `Source/AbysmalOrderedWork.Core/CleanupPathRules.cs` (rooted directory normalization with caller-supplied error copy, direct-child path resolution, path comparison) and `Source/AbysmalOrderedWork.Core/CleanupNameRules.cs` (timestamp/counter formatting and validation, digit check) shared by `GlobalCleanupRules` and `SaveCleanupRules`; public APIs, exact error messages, backup formats/paths, filesystem ordering and cleanup backends unchanged. Tests first: added `TestCleanupPathRules` and `TestCleanupNameRules`, observed RED (missing helper types) then GREEN 508→510; build 0 warnings/0 errors, localization 0 errors/0 warnings (`pwsh scripts/verify.ps1`); docs/tasks/counts synced; no commit/DLL copy.
- Uninstall cleanup Proposal B — inside-save `Remove Abysmal Ordered Work data from this save` (suite 508): added pure Core `Source/AbysmalOrderedWork.Core/SaveCleanupRules.cs` (active-save eligibility, fixed `Config/AbysmalOrderedWork/backups` validation, sanitized collision-free backup names `save-cleanup-<save>-<yyyyMMddHHmmssfff>-<counter>.json|.rws`, plan/no-op detection, local config clear with `Initialized = true` and revision bumps, restriction release decision) and `SaveCleanupBackend.cs` (always writes data/component/settings/profile JSON context snapshot, copies current `.rws` save when RimWorld exposes path through `WorldInfo.FileNameNoExtension`/`GenFilePaths.AllSavedGameFiles` inside `SavedGamesFolderPath`, `.tmp`+move, partial cleanup and zero mutation on backup failure, never deletes/overwrites save files). Added explicit-path profile rules/store (`Source/Game/SaveCleanupProfile.cs` in `AbysmalOrderedWork.Config`): vanilla/reference profile clone removes `AbysmalOrderedWork_*` splits, comparison/needs-revert rules, rewrites only selected active structural profile, clears only validated pending edit with rollback on failure, preserves named structural/full config profiles and libraries; wired via `WorkConfigStore.BuildSaveCleanupPlan`/`RevertActiveProfileForSaveCleanup` using existing reference/load/save/select/cache APIs. Added `SaveCleanupService` adapter (`Current.Game` active-save guard, backup-first ordering, read-only plan naming save/colony, `WorkConfigStore.RevertActiveProfileForSaveCleanup`, `SafeZoneService.ReleaseManagedRestrictionsForSaveCleanup`, `AbysmalOrderedWorkGameComponent.ClearSaveDataForCleanup`, cache/tracker invalidation `EquipmentDressTracker.ResetAll`/`EquipmentTransferTracker.Clear`/stores/`SafeZoneService.Reset`/`HourFocusService`/`ActiveWorkService`/`WorkOrderService`/`HiddenWorkTypeService`, idempotent second-run success no-op without backup). `AbysmalOrderedWorkGameComponent.ClearSaveDataForCleanup` clears entries/anchors/safe-zone names/default/per-map overrides, keeps `initialized = true`, empties local config blocks with initialized markers and syncs Scribe DTOs; `SafeZoneService.ReleaseManagedRestrictionsForSaveCleanup` reuses `ResolveRememberedArea`/`ResolveCandidates`/`ResolveEffectiveNormalArea`/`SetReleasedArea` to restore valid remembered vanilla area or clear managed restrictions to unrestricted without deleting/editing `Area_Allowed`/`Area_Home`; vanilla timetable/priorities/items/maps stay intact. Added second button in Advanced → Uninstall cleanup (`AbysmalOrderedWorkMod.SaveCleanup.cs`) enabled inside loaded colony save/disabled outside with tooltip, blocking `Dialog_SaveCleanupConfirm` naming save/colony and exact cleared fields/counts/profile/backup/restart requirement, single confirm only, result messages with backup path and `UiRestartNotice.SaveCleanup` restart notice (`Uninstall save cleanup`); EN/ES/ES-LatAm parity 0/0 for 26 new `AbysmalOrderedWork.Config.SaveCleanup.*` keys + restart item. Tests first: 8 new tests (`TestSaveCleanupRulesEligibilityPlanAndBackupNaming`, `TestSaveCleanupBackupFixtureOrderingAndFailure`, `TestSaveCleanupClearLocalConfigsFixture`, `TestSaveCleanupRestrictionReleasePlanFixture`, `TestSaveCleanupProfileRulesAndFixtureRevert`, `TestSaveCleanupServiceSourceGuards`, `TestSaveCleanupUiWiring`, `TestSaveCleanupLocalizationParity`) observed RED (missing rules/backend/profile APIs) then GREEN 500→508; build 0 warnings/0 errors, localization 0 errors/0 warnings (`pwsh scripts/verify.ps1`). Docs/tasks/counts synced; no commit/DLL copy; runtime validation pending.
- Uninstall cleanup Proposal A — outside-save `Clean global files` (suite 500): user approved both cleanup proposals ("ambas procede"); Proposal B was implemented in the following batch (suite 508). Added pure Core `Source/AbysmalOrderedWork.Core/GlobalCleanupRules.cs` (fixed targets `Config/AbysmalOrderedWork` tree + `Mod_AbysmalOrderedWork_AbysmalOrderedWorkMod.xml`, eligibility, rooted config-folder normalization, direct-child/no-traversal validation, collision-free sibling backup naming `AbysmalOrderedWork-cleanup-backup-<yyyyMMddHHmmssfff>-<counter>`, backup path validation, plan/counts), `GlobalCleanupBackend.cs` (active-game rejection, fixed target type/reparse guards, missing-target success no-op without backup, full tree+ModSettings copy preserving structure/empty dirs/`.bak` before deletion, partial backup cleanup and zero deletion on backup failure, fixed-target-only deletion after verified backup, honest partial deletion result with backup/removed/failed paths) and `ConfigTextCleanup.cs` key constants. Added adapter `Source/Services/GlobalCleanupService.cs` (`WorkConfigPaths.ConfigFolderPath` + exact `ModSettingsFile = "Mod_AbysmalOrderedWork_AbysmalOrderedWorkMod.xml"`/`ModSettingsPath`, `Current.Game != null` guard, backup-path logging, post-success reset hook), `WorkConfigPaths` config-folder/ModSettings properties, `AbysmalOrderedWorkSettings.ResetToDefaults()` in-place reset, and `Source/Mod/AbysmalOrderedWorkMod.Cleanup.cs` resetting session/drafts plus invalidating `WorkConfigStore`/`EquipmentSetStore`/`EquipmentCatalogBuilder`/`SchedulePresetStore`/`WorkFocusPresetStore`/`WorkTypeColorRegistry`/`WorkTypeTintRegistry`/`QualityColorRegistry`/`HiddenWorkTypeService`/auto-import caches and suppressing `AbysmalOrderedWorkMod.WriteSettings` after cleanup (`Settings.ResetToDefaults` + no old settings rewrite; default XML recreation harmless). Config Mod → Advanced adds `Uninstall cleanup` (`SettingsTabs.AdvancedCleanupSection = "advanced-cleanup"`, 23 unique sections) with fixed targets/backup policy copy and `Clean global files` disabled with tooltip while a colony save/game is loaded, enabled outside save with review tooltip; single click only opens blocking `Dialog_GlobalCleanupConfirm` (`absorbInputAroundWindow`, no outside close, explicit Cancel + danger Confirm, scrollable review naming targets/counts/backup/never-touched-saves warning) and confirm runs the service with temporary success/no-op/backup-failure/partial-delete/invalid/active-game messages and backup path in logs. Added EN/ES/ES-LatAm 23 `AbysmalOrderedWork.Config.Cleanup.*` keys parity 0/0. Tests first: 9 new tests (`TestGlobalCleanupRulesAndPaths`, `TestGlobalCleanupBackupAndDeleteOnlyTargets`, `TestGlobalCleanupBackupFailureZeroDeletion`, `TestGlobalCleanupMissingTargetsNoOp`, `TestGlobalCleanupBackupCollisionNaming`, `TestGlobalCleanupActiveGameRejected`, `TestGlobalCleanupPartialDeleteHonest`, `TestGlobalCleanupSettingsResetAndWriteSuppressionSourceGuard`, `TestGlobalCleanupUiWiringAndLocalization`) plus updated mapping tests for 23 sections; observed RED (missing types/rules) then GREEN 491→500; build 0 warnings/0 errors, localization 0 errors/0 warnings (`pwsh scripts/verify.ps1`). No save/map/vanilla/other-mod deletion; no commit/DLL copy; runtime validation pending; docs/tasks (`odd/tasks/uninstall-cleanup.md`, `save-and-config`, `mod-settings`, `features`, how-tos, README/STATUS/CHECKLIST/docs README) synced.
- Restart warning labels + uninstall safety audit/proposal (suite 491): added pure Core `Source/AbysmalOrderedWork.Core/ConfigTextRestart.cs` (`FormatKey`/`TooltipKey`/item key constants, `Format` replacing `{0}` with trimmed localized item names and cleanly stripping the placeholder for empty input, `JoinItems` trimming/dedup/joining) and shared UI `Source/UI/Layout/UiRestartNotice.cs` (`WorkTypeStructure`/`WorkTypeStructureProfile`/`SplitMerge`/`WorkTypeOrder`/`GiverOrder` localized items, `FormatText`/`FormatItems`, warning-colored `Draw`/`DrawMessage` with `UiColors.WarningText` and structural-restart tooltip). Added EN/ES/ES-LatAm `AbysmalOrderedWork.Config.RestartNotice.*` keys (`Restart required to apply configuration: {0}.` / `Necesario Reiniciar para aplicar la configuración: {0}.` / ES-LatAm parity) and strengthened `WorkTypeStructure.Info`/`GlobalConfig.Profiles.Info`/`GlobalConfig.Info` copy to state restart is required/essential. Placed warning rows/notices at `ProfilesPanel` (General → WorkType structure info/status), General Danger structural reset (`Reset config mod all`), `SplitMergePanel` header/all tabs, `WorkOrderRulesPanel` order/visibility, `OrderEditorPanel` giver order, Advanced → Config profiles section (`AbysmalOrderedWorkMod.GlobalConfig`), `Dialog_GlobalConfigProfiles` manager (footer height adjusted for warning row), warning-colored restart line in `Dialog_GlobalConfigConfirm`, and shared format fallback in `Dialog_GlobalConfigUi`; removed broad old `General.RestartNotice`/`Rules.RestartNotice`/`Rules.RestartApply` usage so live settings (colors, equipment policies, auto-import new-save modes, WorkType clothing template, zones/safe-zone gates, libraries, schedule/focus/work presets) carry no restart warning (old keys remain unused in non-editable `AbysmalOrderedWork.Config.xml`). Tests first: `TestRestartNoticeFormatAndLocalization`, `TestRestartWarningPlacementAndLiveSettingsExclusion`; observed RED (CS0103 missing `ConfigTextRestart`) then GREEN 489→491 (all 489 previous tests preserved), build 0 warnings/0 errors, localization 0 errors/0 warnings (`pwsh scripts/verify.ps1`). Docs-only uninstall safety audit + cleanup proposal added as `odd/tasks/uninstall-cleanup.md` (audit of `Config/AbysmalOrderedWork` global files, `Mod_AbysmalOrderedWork_AbysmalOrderedWorkMod.xml`, `AbysmalOrderedWorkGameComponent`/`PawnWorkOrder` Scribe data, vanilla-owned zones/timetable/work priorities/apparel/jobs, runtime `AbysmalOrderedWork_*` WorkTypes/Harmony; risk assessment; manual safe uninstall steps and exact leftover paths; proposed confirmation+backup outside-save `Clean global files` disabled while save loaded and in-save `Remove Abysmal Ordered Work data from this save` never deleting saves/vanilla zones; prerequisites/risks/tests/config-localization plan; approval requested; **no cleanup code/button implemented**), concise uninstall-safety section added to `docs/reference/save-and-config.md`, task `odd/tasks/config-profiles-consolidation.md` S6/tasks/L3 updated, and docs/counts synced across `mod-settings.md`, `features.md`, how-tos, `docs/README.md`, `README.md`, `STATUS.md`, `CHECKLIST.md`, `CHANGELOG.md`; no commit/DLL copy; runtime validation of warning labels and cleanup approval pending.
- Config profiles consolidation Option A (suite 489): user approved Option A ("perfecto procede entonces"). Added pure Core `Source/AbysmalOrderedWork.Core/GlobalConfigSnapshotReview.cs` (`GlobalConfigReview`/`GlobalConfigSnapshotReviewRules`) summarizing schema/format compatibility, changed sections (settings/profiles/libraries), changed settings field count, profiles added/removed/changed, active WorkType structure change, equipment/schedule/focus/work library added/removed/changed counts, missing defs/mods warnings and restart requirement without RimWorld/IO. Added `GlobalConfigCode.DeleteFailed`/`GlobalConfigDeleteResult` and strict `GlobalConfigSnapshotService.Delete(name, confirm)` requiring confirmation, validating strictly, writing an exact recoverable pre-delete backup `backups/global-config-deleted-<name>-<yyyyMMddHHmmssfff>.owconfig.json` (counter suffix on collision; backup failure aborts) and deleting only the target; pre-import backup naming/counter retained and schema 1/legacy `global-config` slot unchanged. Adapter `GlobalConfigService` adds `DeleteGlobalConfig`/`BuildGlobalConfigReview` with failure logging and no save-local/`Current.Game` access. UI: `Dialog_GlobalConfigUi.ReviewLines` + `DeleteFailed` copy; `Dialog_GlobalConfigConfirm` renders review lines and restart notice in the blocking modal; new `Dialog_GlobalConfigProfiles` manager (fixed-folder name + date list refreshed on open/after mutations; Save current as profile, Update selected with blocking confirm/backup, Apply/Load selected through review first, Delete selected with blocking confirm + backup + refresh, Import profile through existing picker/review path, Export/Save-as, Close) wired from `AbysmalOrderedWorkMod.GlobalConfig.cs` while keeping Export/Import section actions. Structural relabel: General → **WorkType structure** (`SettingsTabs.GeneralWorkTypeStructureSection = "general-worktype-structure"`, `AbysmalOrderedWorkMod.GeneralTab.cs`, `ProfilesPanel.cs`, EN/ES/ES-LatAm `AbysmalOrderedWork.Config.WorkTypeStructure.*`/`General.WorkTypeStructureSection` keys) stating internal/expert splits/merges/labels/action words/descriptions/order/givers/reference only and pointing full profiles to Advanced → Config profiles; structural behavior and startup pending/apply unchanged. Tests first: `TestGlobalConfigReviewDiffSummary`, `TestGlobalConfigDeleteBackupAndConfirm`, `TestConfigProfilesManagerAndActionsWiring`, `TestWorkTypeStructurePanelRelabel` and updated `TestSettingsTabMapping`; observed RED (missing review/delete types and section key) then GREEN 485→489, build 0 warnings/0 errors, localization 0/0 (`pwsh scripts/verify.ps1`). No uninstall cleanup button (next-step audit/proposal only); docs/tasks/counts synced; no commit/DLL copy; runtime validation pending.
- Config UI polish user acceptance (docs-only, 2026-12-24; suite 485 unchanged): recorded user visual approval of the latest DLL and declaration that the UI is ready; marked the consolidated R7.1–R7.3 runtime visual checklist accepted in CHECKLIST.md and task logs, noted R6.1–R6.2 visual UI approval with the R6.3 named-snapshot runtime interaction optional pending, noted R1–R3/R5 runtime validated/visually approved with R4 profile consolidation decision and R4 false-warning runtime check remaining pending, and reconciled README/STATUS/docs README/task statuses; no code/test/localization changes.
- Config UI refinement R7.3 (docs closeout + JSON structure review, suite 485; docs-only, no code/config changes): audited and documented the JSON persistence structure — `GlobalConfigSnapshot` (`Source/AbysmalOrderedWork.Core/GlobalConfigSnapshot.cs`, `format` `abysmalorderedwork.globalconfig`, `schemaVersion` 1, `exportedUtc`, advisory `source` mod/game/activeMods metadata, nested settings/profiles/libraries) is an aggregate backup/portable-copy envelope, not a replacement for per-library records; `EquipmentSetJsonStore`/`SchedulePresetJsonStore`/`FocusPresetJsonStore`/`WorkPresetStore` intentionally keep sharing `AtomicJsonRecordStore<T>` with per-record schema min/max (equipment 3 exact, schedules 1..2, focus 1..1, work 1..2), normalize/beforeSave/afterLoad, atomic `.tmp`+`.bak` and `.bak`-ignoring lists; save-local config and ModSettings remain RimWorld Scribe (not JSON by design); synthetic `AbysmalOrderedWork_*` profile WorkTypes are recognized in global config validation via the `GlobalConfigSnapshotRules` profile-defined set helpers; no structural refactor needed, with the caveat that global snapshot import must keep validating per-section schema bounds and future migrations bump individual library schema versions or the snapshot version intentionally. Review recorded under `## JSON structure review` in `odd/tasks/config-ui-polish.md` and noted in `docs/reference/save-and-config.md`; R7.1/R7.2 status and stale suite counts reconciled (483→485) across `README.md`, `STATUS.md`, `CHECKLIST.md`, `CHANGELOG.md`, `docs/README.md` and the allowed reference/how-to docs; consolidated pending R7.1–R7.3 runtime checklist in the task log; suite 485/485, build 0 warnings/0 errors, localization 0 errors/0 warnings (`pwsh scripts/verify.ps1`), `git diff --check` clean; no commit/DLL copy.
- Config UI refinement R7.2 (suite 485): renamed the WorkType clothing group title to `WorkTypes and clothing` (ES/ES-LatAm `WorkTypes y ropa`) and updated the section info copy, removed the obsolete separate-list advance notice label/key and leftover gap, and tightened `WorkOrderRulesPanel` row reserve (`RowLabelReserve = RowHandleReserve + ColorSwatchSize + RowActionGap + UiSpacing.Pad`) so WorkType name, conditional clothing tag button and color swatch keep clean gaps with no empty column when the include checkbox is off while drag/reorder, right-click hide, color swatch picker, compact tag picker and missing warning stay. Added pure Core `WorkTypeClothingTagRules.HasAssignments`/`ClearAllTags` and `WorkTypeClothingClearConfirmState` (5-second two-phase arm/consume/reset/expiry). `AbysmalOrderedWorkMod.WorkTypeClothing` now draws `Apply to current save` and disabled-until-assigned `Clear all WorkType tags` in a shared `UiPresetDialog.DrawActionRow`; its tooltip states only the template changes and global tag files/saves stay untouched, first click arms red `Confirm clear all tags` for 5 seconds or until an outside click/reset, and the second click clears only `workTypeClothingTags` assignments and refreshes caches (never global libraries or save-local maps). Localization EN/ES/ES-LatAm updated with new clear-all keys and obsolete key removed (parity 0/0). Tests first: added `TestWorkTypeClothingClearAllRules`, `TestWorkTypeClothingCleanupAndClearAllWiring` and updated existing WorkType clothing wiring guards; observed RED (missing Core helpers/state types) then GREEN 483→485; build 0 warnings/0 errors, localization 0 errors/0 warnings (`pwsh scripts/verify.ps1`). Docs/counts synced; task `odd/tasks/config-ui-polish.md`; no commit/DLL copy.
- Config UI refinement R7.1 (suite 483): added pure Core `LibraryRowRules` (`FormatDate`, `RowText`, `Tooltip`) with invariant local `yyyy-MM-dd HH:mm` formatting and localized `AbysmalOrderedWork.Library.NoDate` fallback. Global Tag/Schedule/Focus managers and pickers now show only name + modified date (no preview content; tooltips carry name/date + action hint only), and global config export existing rows/import picker show only snapshot name + date (invalid snapshots keep a minimal `Invalid` marker; `SnapshotDetail` no longer prints metadata counts; import picker remains freshly listed and invalid selections still alert/log then abort). Global Focus/Schedule editors drop their bottom summary/context message rows and reserved message area (`SchedulePresetPreview.Describe`/`FocusPresetPreview.Describe` removed from editors; `HourDescribe` context removed with concise `Hour {0}`/`Hora {0}` labels); Core preview helpers remain for API/tests. Localization EN/ES/ES-LatAm updated (added `AbysmalOrderedWork.Library.NoDate`, reworded `HourTip`/`Snapshot.Invalid`, removed `Snapshot.Meta`/`Snapshot.NoDate`/`ImportPicker.Invalid`). Tests: `TestLibraryRowRulesDateFormattingAndLabels`, `TestGlobalLibraryRowsNameAndDateOnly`, `TestGlobalConfigRowsNameAndDateOnly`, `TestGlobalEditorsDropSummaryLabels` plus updated R3/R6 wiring guards; 479→483 tests, build 0/0, localization 0/0 (`pwsh scripts/verify.ps1`); task `odd/tasks/config-ui-polish.md`; no commit/DLL copy.
- Config UI refinement R6.3 (S7, suite 479): named global config snapshots in the fixed `Config/AbysmalOrderedWork` folder (`*.owconfig.json`; file name = validated name + `.owconfig.json`; default/prefill `global-config` keeps the legacy `global-config.owconfig.json` discoverable/usable without migration; other named configs coexist; fixed folder/pattern never configurable). Added pure Core `Source/AbysmalOrderedWork.Core/GlobalConfigSnapshotCatalog.cs` (`GlobalConfigNameRules` shared `SaveNameRules` validation and canonical name/file/path helpers, `GlobalConfigSnapshotEntry` metadata/validity, `GlobalConfigListResult`) and switched `GlobalConfigSnapshotService` to the folder with read-only on-demand deterministic `List` (all found snapshots, metadata counts/date, invalid/unreadable entries marked and diagnostics logged, `.bak`/`.tmp`/other files ignored), `PathForName`/`SnapshotExists`, name-validated `Export(snapshot, name, confirmOverwrite)` (`confirmation-required` no-write for an existing target without confirmation; confirmed overwrite keeps `.bak` and replaces atomically without touching other configs/live state; `invalid-name` for traversal/invalid names) and name-validated `Read(name, context)`/`Import(name, options)` preserving strict format/schema/section validation, zero mutation, confirmation, pre-import backup under `backups/global-config-<stamp>.owconfig.json`, all-or-nothing apply/rollback and missing-def/mod warnings. Adapter `GlobalConfigService` exposes `ListGlobalConfigSnapshots` (logging invalid diagnostics), `SnapshotExists` and name overloads while keeping legacy no-name compatibility. UI: Config Mod → Advanced → Global configuration shows the fixed folder and opens `Dialog_GlobalConfigExport` (modal prefilled `global-config`, shared red-border validation/disabled Export/temporary errors, existing snapshot list with metadata/validity, exists hint, single primary Export action with no footer Cancel, blocking target-naming `Dialog_GlobalConfigConfirm` overwrite confirmation or cancel to edit, success/failure message + log) or footer-free `Dialog_GlobalConfigImportPicker` (refreshed each open, all found snapshots with metadata/validity and marked invalid rows, click/Enter choose, Esc/X close, clear empty state and folder tooltip; invalid selection alerts + logs and aborts with no state change; valid selection prevalidates and continues to the existing destructive confirmation with backup/rollback/restart notice). Added `Dialog_GlobalConfigUi` shared error/metadata/tooltip helpers and EN/ES/ES-LatAm keys (`ExportDialog.*`, `ImportPicker.*`, `Snapshot.*`, `Error.InvalidName`, `Error.ListFailed`) plus updated copy. Tests first: added `TestGlobalConfigNamedSnapshotCatalogAndRules`, `TestGlobalConfigNamedExportOverwriteAndIsolation`, `TestGlobalConfigNamedImportSelectionAndLegacy`, `TestGlobalConfigNamedSnapshotUiWiringAndLocalization`, adapted existing global config tests to the folder constructor; observed RED (compile failures for missing named APIs) then GREEN; suite 475→479, build 0/0, localization 0/0 (`pwsh scripts/verify.ps1`). Docs/counts synced; no commit/DLL copy; in-game runtime validation pending.
- Config UI refinement R6.2 (S4/S5/S6, suite 475): redesigned the global Focus and Schedule preset editors and picker/cancel policy. `Dialog_GlobalFocusPresetEditor` shows an 8-column stacked 24-hour grid where occupied hours use the existing WorkType palette tint (`WorkTypeColorRegistry`/`WorkTypeColorRules` colors over `UiColors.EmptyColumn`, zebra rows, hover/selected borders), a dedicated hour label row below the name with compact `Add work`, WorkType-name-only `UiDragList` rows (drag reorder; right-click removes only from that hour via pure `FocusPresetEditorRules`) and a footer-free `Dialog_GlobalFocusWorkTypePicker` (click/Enter choose-close) with Save only. `Dialog_GlobalSchedulePresetEditor` reuses `ScheduleBrush`/`UiPaintGesture` over an 8-column stacked 24-hour `UiScrollPane` paint grid with `ScheduleVisuals` assignment colors/short labels, footer-free `Dialog_GlobalScheduleAssignmentPicker` brush picker, click/drag painting and right-click reset to the fallback assignment via pure `SchedulePresetEditorRules.Paint` while preserving unknown def text/warnings, with Save only. Global library pickers (`Dialog_EquipmentGlobalTagPicker`, `Dialog_ScheduleGlobalPresetPicker`, `Dialog_FocusGlobalPresetPicker`) drop footer action rows and choose on single click/Enter with five-row visible sizing at normal screen height; standalone R3/R6 X dialogs drop Cancel while destructive confirmations (`Dialog_GlobalLibraryConfirm` and global tag delete/replace confirms) keep explicit Cancel. Added EN/ES/ES-LatAm key `AbysmalOrderedWork.GlobalSchedule.Editor.Brush` and reworded hint/picker copy. Tests first: added `TestGlobalPresetEditorStateRules`, `TestFocusGlobalEditorRedesignWiring`, `TestScheduleGlobalEditorPainterWiring`, `TestGlobalPickerProportionsAndCancelPolicy` and updated R3 wiring markers; observed RED (compile failures for the new pure rules) then GREEN; suite 471→475, build 0/0, localization 0/0 (`pwsh scripts/verify.ps1`).
- Config UI refinement R6.1 (S1/S2/S3, suite 471): implemented crash guard, selected-only auto-import lists and WorkType clothing row integration. S2 adds `Source/UI/Equipment/EquipmentThingSafety.cs` (`CanCreateThing(Current.Game != null, Find.CurrentMap != null)`, `TryMakeThing`) and routes `Dialog_EquipmentEditor.BuildApparelTooltip` plus `EquipmentMetadataPanel.CreatePreviewThing`/`OpenInfoCard` through it, so opening the Config Mod tag editor without a loaded game/map no longer reaches `ThingIDMaker.GiveIDTo`; no-game tooltips show localized `AbysmalOrderedWork.Equipment.Editor.StatsUnavailable` while in-game armor/insulation stats are unchanged. S1 changes `AbysmalOrderedWorkMod.AutoImport` so Tags/Scheduler/Focus show only selected names as selectable non-draggable picker rows, add through a compact `Add...` opening new footer-free `Dialog_AutoImportItemPicker` (only unselected available names, shared picker rows/zebra/scroll/keyboard, click/Enter add-close, Esc/X close, empty state), and right-click removes only from the auto-import selection without deleting library records; modes, retained marks, include-WorkTypes, notices, section placement and caches are preserved. S3 moves the compact WorkType clothing tag button into `WorkOrderRulesPanel` between the color swatch and WorkType name, shown only while `autoImportTagsIncludeWorkTypes` is on; the old standalone clothing row list is removed while notices, `Dialog_WorkTypeClothingTagPicker`, missing-tag tooltip and Apply to current save remain. EN/ES/ES-LatAm keys added/updated with parity 0/0. Tests `TestEquipmentThingSafetyGuards`, `TestAutoImportSelectedOnlyPickerWiring`, `TestWorkTypeTabClothingRowIntegration` and updated auto-import/WorkType wiring guards observed RED (5 failures) then GREEN; suite 468→471, build 0/0, localization 0/0 (`pwsh scripts/verify.ps1`). Docs/counts synced; no commit/DLL copy; runtime in-game validation pending.
- Config UI refinement R5 (docs closeout, suite 468): docs-only closeout (no code/schema/UI/localization changes) reconciling R1–R4 counts/status across README, STATUS, CHECKLIST, CHANGELOG, docs README/reference and how-tos, removing stale R1–R4 pending notes (including Scheduler/Focus pending settings wording in `features.md`) and correcting the renamed Scheduler tab in the runtime checklist; added the pending in-game runtime validation checklist in `odd/tasks/config-ui-refinement.md` L8 and `CHECKLIST.md` runtime pending covering WorkType compact picker + None zebra row, renamed Scheduler tab and per-tab auto-import, Config Mod checkbox rows, explicit Update global across Tags/Scheduler/Focus, Scheduler/Focus global managers/editors with previews and strict invalid-file abort, same-environment global config export/import with split WorkType zero false missing-def warning while real missing defs/mods still warn, restart/profile behavior and missing-mod tolerance. Verification: suite 468/468, build 0 warnings/0 errors, localization 0/0 (`pwsh scripts/verify.ps1`), `git diff --check` clean; R4 consolidation options A/B/C remain pending user decision (confirmation point 4); runtime validation pending; no commit/DLL copy.
- Config UI refinement R4 (global config profile-synthetic WorkType warning fix + profiles audit, suite 468): added pure Core `GlobalConfigSnapshotRules.IsProfileDefinedWorkType` (reserved `AbysmalOrderedWork_` synthetic namespace), `CollectProfileDefinedWorkTypes` overloads and `WithProfileDefinedWorkTypes` (merges profile-defined synthetic WorkTypes into the existing WorkType predicate only, preserving other predicates and never inventing a missing one); `CollectWarnings` merges synthetic profile WorkType names contained in the snapshot being imported, and `GlobalConfigService.BuildContext` merges WorkType names from the current active profile (`WorkConfigStore.LoadCachedActive`) and selected pending profile, so same-environment export→read/import with split WorkTypes such as `AbysmalOrderedWork_ds_1` no longer emits false `Defs faltantes conservadas como texto` warnings while genuinely unknown external WorkTypes, missing defs and missing mods still warn and remain preserved as text. Tests first: added `TestGlobalConfigProfileDefinedWorkTypeContext` and `TestGlobalConfigSyntheticWorkTypeExportImportWarnings` plus adapter wire markers; observed RED (missing Core methods) then GREEN; existing six global config snapshot tests unchanged and passing; suite 466→468, build 0/0, localization 0/0 (`pwsh scripts/verify.ps1`). Added `## R4 — Profiles audit and consolidation proposal` to `odd/tasks/config-ui-refinement.md` covering structural WorkType profile scope/lifecycle/safety/gaps, global config snapshot overlap/duplication, Options A/B/C (recommended Option A: make full global config the user-facing config profile with named slots and review/validation/backups/rollback/restart-boundary safety while keeping structural WorkType profiles internal/expert), safety requirements and test plan; consolidation pending user decision (confirmation point 4), no profile rewrite; R5 docs closeout done in suite 468 (see top entry). Docs/counts synced (`save-and-config`, `mod-settings`, `features`, `docs/README`, README/STATUS/CHECKLIST/CHANGELOG, task doc); no commit/DLL copy; in-game validation of the import warning flow pending.
- Config UI refinement R3 part 2 (Scheduler/Focus global managers + library backend, suite 466): added strict global Scheduler/Focus library operations in Core `SchedulePresetSnapshotService`/`FocusPresetSnapshotService` (`CreateGlobalPreset` with fresh id, exact trimmed `SaveNameRules` validation and whole-library strict scan; `UpdateGlobalPreset` preserving the target id while replacing content/name and rejecting other-record name conflicts; `DeleteGlobalPreset` with strict load + delete callback; `ReplaceGlobalPresetContent` requiring confirmation, strict target/source loads and preserving target Name/Id) over the fixed global `schedules`/`focus` folders using existing atomic save/`.bak` mechanics, aborting malformed/unreadable libraries with zero mutation, preserving unknown defNames with `MissingDef` warnings and never touching save-local containers. Wired through `ScheduleConfigSnapshotService`/`FocusConfigSnapshotService` with delete callbacks, failure logging and host cache invalidation; added pure `SchedulePresetPreview`/`FocusPresetPreview` review summaries. Added `Dialog_GlobalSchedulePresetManager`/`Dialog_GlobalFocusPresetManager` (workspace windows via `UiWindowPolicy`; refreshed fixed-global list with invalid-file alert/log, preview rows/tooltips, New/Edit/Delete/Replace content/Close, strict source picker, blocking target-naming `Dialog_GlobalLibraryConfirm`, failure abort before refresh) and practical modal editors `Dialog_GlobalSchedulePresetEditor` (shared `SaveNameFieldRules`/`UiNameField` exact name + 24 `TimeAssignmentDef` slot rows with `Dialog_GlobalScheduleAssignmentPicker`, unknown def text preserved) and `Dialog_GlobalFocusPresetEditor` (shared name + 24-hour grid with counts, ordered WorkType rows with Up/Down/Remove, Clear hour, `Dialog_GlobalFocusWorkTypePicker`, `HourFocusStack.MaxFocus` cap), all global-library-only with normalization and missing-def warnings. Config Mod → Scheduler adds `scheduler-global-presets`/`focus-global-presets` entry sections/buttons (auto-import sections remain; 22 unique sections) and EN/ES/ES-LatAm keys parity 0/0 including `Schedule/Focus.Transfer.Error.DeleteFailed`; Tags management remains in Equipment. Tests first: added `TestGlobalPresetLibraryBackend`, `TestGlobalPresetPreviewHelpers` and `TestGlobalPresetManagersAndEditorsWiring`, updated `TestSettingsTabMapping`/`TestConfigModR2TabsAndPlacement`; observed RED (missing backend methods/preview types) then GREEN; suite 463→466, build 0/0, localization 0/0 (`pwsh scripts/verify.ps1`). Docs/tasks synced; no commit/DLL copy; runtime in-game validation pending.
- Config UI refinement R3 part 1 (explicit Update global... export, suite 463): added localized `Update global...` / `Actualizar global...` to `Dialog_EquipmentSetName` (non-library), `Dialog_SchedulePreset` save mode and `Dialog_FocusPreset` save mode alongside Save/Export/Save & Export. Action button widths now adapt to measured labels with shared `PresetDialogMetrics.FitActionButtonWidth`/`UiPresetDialog.MeasureActionButtonWidth` (included in initial window width so five-button rows stay readable); `UiPresetDialog` also reuses `MeasureTextWidth`. Each action opens the system's refreshed single-select global picker (`Dialog_EquipmentGlobalTagPicker`/`Dialog_ScheduleGlobalPresetPicker`/`Dialog_FocusGlobalPresetPicker`) extended with optional `strictLibrary` mode and `Blocked`: empty libraries show the existing empty state with disabled confirm, invalid/unreadable global files alert via `Messages.Message` + `Log.Warning` and abort before opening the picker with no mutation, and the picker lists only the fixed global library using shared zebra/scroll rows with no per-frame disk reads. Selecting a target opens the blocking `Dialog_*ReplaceConfirm` update-global overload naming the target; confirming calls `ExportTagToGlobal`/`ExportPresetToGlobal` with `replaceGlobalId: target.Id` (backend normalization preserves target global Name/Id, schedule/focus missing-def warnings surface through transfer helpers, failures alert/log with no mutation). The action is disabled unless name validation passes and an in-memory snapshot/capture exists; Update global never calls `onSave`/`SaveCurrent` or writes the local store, Save & Export still saves local first, and the existing same-name `Dialog_*ExportConflict` replace-or-cancel modal stays intact. Added EN/ES/ES-LatAm `AbysmalOrderedWork.{Equipment,Schedule,Focus}.Export.UpdateGlobal*` keys (parity 0/0). Tests first: added `TestPresetActionWidths`, `TestUpdateGlobalExportWiringAndLocalization` and `TestUpdateGlobalExportBackendPreservesTargetAndWarnings`; observed RED (missing `FitActionButtonWidth` compile failure) then GREEN; suite 460→463, build 0/0, localization 0/0 (`pwsh scripts/verify.ps1`). Docs/tasks synced; no commit/DLL copy; in-game runtime validation of the Update global flows pending; R3 part 2 global managers remain planned.
- Config UI refinement R2 (Config Mod tabs/placement + shared checkbox rows, suite 460): renamed the **Focus** tab to **Scheduler** using `AbysmalOrderedWork.Config.SettingsTab.Scheduler` (EN `Scheduler`, ES/ES-LatAm `Planificador`, one-word; existing `SettingsModuleTab.SchedulerFocus` enum and `scheduler-focus` section key kept) and remapped `SettingsTabs` to 20 unique sections: General (core, work-control, profiles, danger), Equipment (equipment, quality-colors, `equipment-auto-import-tags`, global-tags), WorkType (6 unchanged), Scheduler (`scheduler-focus`, `scheduler-auto-import`, `focus-auto-import`), Zones (1), Advanced (diagnostics, global-config). Moved Tags auto-import controls into Equipment next to the global tag library; moved Scheduler and Focus auto-import controls into separate Scheduler-tab sections; removed the combined General auto-import section; kept the WorkType clothing template in WorkType and full global configuration in Advanced (Scheduler/Focus global managers remain R3). `AbysmalOrderedWorkMod.AutoImport.cs` splits drawing into `DrawTagsAutoImportSection`/`DrawSchedulerAutoImportSection`/`DrawFocusAutoImportSection` sharing `DrawAutoImportSystem` with unchanged 3 segmented `Ninguno/Lista/Todo` buttons, Lista-only editable checkboxes retained disabled in other modes, Tags-`Lista` include-WorkTypes checkbox, notices and 1 s global-name caching; `GeneralTab` no longer draws auto-import. Added shared `Source/UI/Layout/UiCheckboxRow.cs` with pure `UiCheckboxRowMetrics`/`CheckboxRowLayout` geometry and `UiCheckboxRow.Draw` (`Rect`/`Listing_Standard` overloads): checkbox left of the label, full-row hover highlight, subtle theme-aware `UiColors.BorderDefault` leader and bottom separator lines, ellipsized label, `ref bool` value, disabled state, tooltip and whole-row/icon click toggling on `UiSpacing.ControlHeight` rows; migrated all Config Mod checkboxes in `AbysmalOrderedWorkMod.SettingsTabs.cs`, `AbysmalOrderedWorkMod.GeneralTab.cs`, `AbysmalOrderedWorkMod.RulesTab.cs` and `AbysmalOrderedWorkMod.AutoImport.cs` with no direct `CheckboxLabeled`/`Widgets.Checkbox` left in `Source/Mod` (source guard; non-Config UI untouched). EN/ES/ES-LatAm `AbysmalOrderedWork.xml` adds Scheduler tab and three auto-import section title keys, removes obsolete `AbysmalOrderedWork.Config.General.AutoImportSection` and `PendingSystemsNote` keys (parity 0/0). Tests first: updated `TestSettingsTabMapping`/`TestAutoImportAndWorkTypeClothingUiWiring` and added `TestConfigModR2TabsAndPlacement`/`TestUiCheckboxRowGeometryAndSourceGuard`; observed RED (CS0103 missing `UiCheckboxRowMetrics`, CS0246 missing `CheckboxRowLayout`, stale mapping expectations) then GREEN; suite 458→460, all 458 existing tests preserved, build 0 warnings/0 errors, localization 0 errors/0 warnings (`pwsh scripts/verify.ps1`). Docs/tasks synced (`odd/tasks/config-ui-refinement.md` R2/L4, mod-settings, schedule-focus, features, configure-work-rules, use-work-control, docs README, README/STATUS/CHECKLIST/CHANGELOG); no commit/DLL copy; in-game runtime validation of moved tabs/controls and checkbox rows pending.
- Config UI refinement R1 (WorkType clothing picker, suite 458): added pure Core `WorkTypeClothingTagPickerOption` and `WorkTypeClothingTagRules` helpers `CompactTagButtonWidth` (measured label + padding clamped to a readable min/max and never above available width), `FitCompactTagButtonLabel` (measured `...` ellipsis), `BuildPickerOptions` (None first, distinct exact global names, stored missing name as warning row), `InitialPickerSelection` and `ResolvePickerSelection`. `AbysmalOrderedWorkMod.WorkTypeClothing.cs` replaces the full-width ellipsis tag button with a compact text-dynamic picker button (measured in the row font, clamped 72–180 px and available width, ellipsized label with full-name tooltip) while keeping row zebra/label layout, missing-name warning tint/tooltip, picker callback and Apply to current save unchanged. `Dialog_WorkTypeClothingTagPicker` now uses the established `UiPresetDialog.DrawPickerRow`/`UiScrollPane`/`HandleListKeys`/`TryConsumeConfirm` picker contract with no footer None/Cancel/Select action row: `None` is the first selectable zebra row and clears the tag, followed by existing exact global tag rows and a warning row for a stored missing name (exact `no se encontró archivo con dicho nombre` tooltip); the current selection (None, existing tag or missing tag) is drawn with the selected border, clicking a row or pressing Enter selects and closes immediately, Esc/X closes unchanged, and there is no free-text field or non-global option. EN/ES/ES-LatAm `PickerHint` copy updated and unused `WorkTypeClothing.Select` key removed (parity 0/0). Tests first: added `TestWorkTypeClothingPickerRules` (clamp/ellipsis/picker options/selection/missing display) and `TestWorkTypeClothingPickerRefinementWiring` (source/localization guards for no footer actions, None first zebra row, standard row/scroll/keyboard usage, click/Enter close markers, existing-global-only options, missing tag display) plus updated existing wiring expectations; observed RED (CS0117/CS0246 missing helpers/types) then GREEN; suite 456→458, all 456 existing tests preserved, build 0 warnings/0 errors, localization 0 errors/0 warnings (`pwsh scripts/verify.ps1`). Docs/tasks synced (`odd/tasks/config-ui-refinement.md` R1/L3, mod-settings, equipment-settings, configure-work-rules, docs README, README/STATUS/CHECKLIST/CHANGELOG); no commit/DLL copy; in-game visual/input validation pending.
- Per-save config/import-export Batch 6 (T11/T12, suite 456): Batch 6 full global config perfect-copy export/import (T11) and final docs/status (T12): fixed `Config/AbysmalOrderedWork/global-config.owconfig.json` (`format` `abysmalorderedwork.globalconfig`, `schemaVersion` 1, `exportedUtc`, advisory `source` mod/game/activeMods metadata) captures every persisted ModSettings value (including `workTypeColors`/`skillTintColors`/`qualityColors`, auto-import modes/lists/include-WorkTypes, `workTypeClothingTags`, tuning and UI/equipment/zone settings), all global WorkType profiles (active profile name + profiles) and the global equipment/schedule/focus/work libraries; strict validation rejects unreadable/malformed/missing-section/future-schema payloads with structured errors, `Log.Warning`/`Log.ErrorOnce` and zero mutation; missing/unknown defs and mods are preserved and warned; import requires a blocking destructive confirmation, writes `backups/global-config-<yyyyMMddHHmmss>.owconfig.json` first, replaces global state all-or-nothing with rollback, never touches save-local containers or live DefDatabase and applies the imported profile after restart; Config Mod → Advanced adds `Global configuration` with Export (overwrite confirmation) / Import (prevalidate + confirmation + restart notice) and EN/ES/ES-LatAm parity; suite 456. Core files `GlobalConfigSnapshot.cs`/`GlobalConfigSnapshotService.cs`/`WorkPresetData.cs`; adapter `GlobalConfigService.cs`; paths `GlobalConfigFile`/`GlobalConfigPath`; settings `general-global-config` section + `AbysmalOrderedWorkMod.GlobalConfig.cs` + `Dialog_GlobalConfigConfirm.cs`; EN/ES/ES-LatAm `AbysmalOrderedWork.Config.GlobalConfig.*` keys; tests `TestGlobalConfigSnapshotRoundTrip`..`TestGlobalConfigUiWiringAndLocalization`; suite 450→456.
- Per-save config/import-export Batch 5 (T9 Focus, suite 450): added pure Core `Source/AbysmalOrderedWork.Core/FocusPresetData.cs`, `FocusPresetNaming.cs`, `FocusPresetJsonStore.cs` (schema 1 strict `TryReadExact`), `SaveFocusConfig.cs` (schema 1, `Initialized`, in-memory `Revision`), `SaveFocusConfigRules.cs` (copy/dedupe preserving ids/names/slots/unknown `WorkTypeDef` defNames, local rules, one-time migration no re-sync, new-save seeding None/List/All + missing reports), `SaveFocusConfigLocalStore.cs`, `FocusPresetCache.cs` (TTL 250 + revision + context) and `FocusPresetSnapshotService.cs` (fixed-folder export/import/replace: same-id `.bak` update, name conflict requires explicit `replaceGlobalId` preserving global name/id, strict validation with no-mutation aborts, fresh-Guid local imports with validated custom name or readable ` (Imported)` suffix, target/confirm replace preserving target name/id, pre-import `import-<timestamp>.owcfg.json` backups that abort on failure, unknown-def warnings). Adapter `Source/Services/FocusConfigSnapshotService.cs` wires `WorkFocusPresetStore.LibraryDirectoryPath`, `WorkConfigPaths.BackupsDirectory`, `SaveLibrary`, `DefDatabase<WorkTypeDef>.GetNamedSilentFail`, local change notification and logging. `WorkFocusPresetStore` routes in-game load/cached/by-id/save/delete to the save-local container with revision/cache invalidation and exposes explicit `LoadLibraryAll`/`TryLoadLibraryById`/`SaveLibrary`/`DeleteLibrary`/`LibraryDirectoryPath`/`LibraryPathFor` (outside-game behavior preserved); Scribe adapter `Source/Game/SaveFocusConfig.cs` (`saveFocusConfig`, `focusPresets`, nested `workTypeDefNames` slots) and `AbysmalOrderedWorkGameComponent` sync/load, one-time `LoadedGame` copy migration, `StartedNewGame` seeding from `autoImportFocusMode`/`autoImportFocusList`, lifecycle cache invalidation and safe preset-only `DeleteLocalFocusPreset`; `AbysmalOrderedWorkMod.AutoImport.cs` lists Focus from `LoadLibraryAll()`. UI: `Dialog_FocusPreset` Save mode adds shared validated name field (`SaveNameFieldRules`/`UiNameField`, red border, disabled actions, temporary message) plus `Save`/`Export`/`Save & Export` with blocking `Dialog_FocusExportConflict` replace-or-cancel; Load mode adds `Import`/`Import & Replace` with refreshed `Dialog_FocusGlobalPresetPicker`, optional validated `Dialog_FocusImportName`, target-first blocking `Dialog_FocusReplaceConfirm`, list refresh and missing-def notices; failures alert/log and abort before refresh/update; existing load/save/overwrite/delete flows preserved; new `Dialog_FocusTransfer.cs` helper and EN/ES/ES-LatAm `AbysmalOrderedWork.Focus.*` parity keys. Work import unchanged. Tests first: 11 tests added (`TestSaveFocusConfigCopyIsolationAndUnknownDefs`..`TestFocusPerSaveLifecycleSourceGuards`); observed RED (CS0246 missing `FocusPresetData`) then GREEN; suite 439→450, all 439 existing tests unchanged and passing; `pwsh scripts/verify.ps1` passed build 0 warnings/0 errors, localization 0/0. Docs/tasks synced; no commit/DLL copy; runtime in-game validation of focus flows remains pending.
- Per-save config/import-export Batch 4 (T8 Scheduler, suite 439): added pure Core `Source/AbysmalOrderedWork.Core/SchedulePresetData.cs`, `SchedulePresetNaming.cs`, `SchedulePresetJsonStore.cs`, `SaveScheduleConfig.cs`, `SaveScheduleConfigRules.cs`, `SaveScheduleConfigLocalStore.cs`, `SchedulePresetCache.cs` and `SchedulePresetSnapshotService.cs`. Scheduler presets now live per save in the additive `saveScheduleConfig` Scribe block (`schemaVersion` 1, `initialized` marker, `schedulePresets[]`) synced/loaded by `AbysmalOrderedWorkGameComponent`; existing saves copy the global `schedules` library once on `LoadedGame` preserving ids/names/slots/unknown `TimeAssignmentDef` defNames, new saves seed at `StartedNewGame` from `AbysmalOrderedWorkSettings.autoImportSchedulerMode`/`autoImportSchedulerList` (`None` nothing, `Lista` exact selected names with missing logs, `Todo` all), and initialized saves never re-sync. In-game `SchedulePresetStore` routes `LoadAll`/`LoadCached`/`TryLoadById`/`Save`/`Delete` to the save-local container (revision/cache invalidation on local save/delete/import/migration and constructor/`LoadedGame`/`StartedNewGame`/`Cleanup`) while explicit `LoadLibraryAll`/`TryLoadLibraryById`/`SaveLibrary`/`DeleteLibrary` and `LibraryDirectoryPath`/`LibraryPathFor` keep the fixed global folder; outside-game behavior is unchanged. Pawn `schedulePresetId` resolution uses the store, manual timetable edits still clear it, and `DeleteLocalSchedulePreset` leaves pawn references dangling-safe (fallback to the current timetable, no pawn data deleted). Export/import/replace backend (`SchedulePresetSnapshotService` + `ScheduleConfigSnapshotService`): export persists immediately to `Config/AbysmalOrderedWork/schedules`, updates same-id records keeping `.bak`, blocks same-name/different-id conflicts (`ConflictId`/`ConflictName`) unless explicit `replaceGlobalId` replaces content preserving global name/id; import strict-validates via `SchedulePresetJsonStore.TryReadExact` (malformed/missing-field/unsupported files return structured errors + logs and abort with no mutation), creates a fresh-Guid local copy with validated custom name or readable ` (Imported)`/` (Imported N)` suffix, preserves unknown defNames and returns `SnapshotCode.MissingDef` warnings; replace requires `confirmReplace` + existing local target, preserves target name/id and replaces content; pre-import `backups/import-<yyyyMMddHHmmss>.owcfg.json` snapshot envelopes are written before applying (backup failure aborts) and unrelated local/global records stay untouched. UI: `Dialog_SchedulePreset` Save mode adds shared validated name field (`SaveNameFieldRules`/`UiNameField`, red border, disabled actions, temporary message) plus `Save`/`Export`/`Save & Export` and blocking `Dialog_ScheduleExportConflict` replace-or-cancel; Load mode adds `Import` and `Import & Replace` with refreshed `Dialog_ScheduleGlobalPresetPicker`, optional validated `Dialog_ScheduleImportName`, target-first blocking `Dialog_ScheduleReplaceConfirm` naming target/source, list refresh, missing-def notices and failure alert/log aborts; new `Dialog_ScheduleTransfer.cs` helper and EN/ES/ES-LatAm `AbysmalOrderedWork.Schedule.*` keys parity 0/0; existing load/save/overwrite/delete flows preserved and Work preset import remains absent. Tests first: 11 tests added (`TestSaveScheduleConfigCopyIsolationAndUnknownDefs`, `TestSaveScheduleConfigMigrationAndNoResync`, `TestSaveScheduleConfigNewSaveSeedingModes`, `TestSaveScheduleConfigLocalStoreAndDanglingReferences`, `TestScheduleSnapshotExportConflictAndReplaceGlobal`, `TestScheduleSnapshotImportFreshCopyAndNames`, `TestScheduleSnapshotReplaceLocalContentRequiresConfirm`, `TestScheduleSnapshotInvalidFilesAbortWithoutMutation`, `TestScheduleSnapshotBackupCreatedAndFailureAborts`, `TestScheduleTransferUiWiringAndLocalization`, `TestSchedulePerSaveLifecycleSourceGuards`) observed RED (CS0246 missing `SchedulePresetData` and follow-on types) then GREEN; suite 428→439, build 0 warnings/0 errors, localization 0 errors/0 warnings (`pwsh scripts/verify.ps1`). Docs/tasks synced (`odd/tasks/per-save-config-import-export.md`, `docs/reference/schedule-focus.md`, `docs/reference/save-and-config.md`, `docs/reference/features.md`, `docs/how-to/use-work-control.md`, docs README, README/STATUS/CHECKLIST/CHANGELOG); no commit/DLL copy; runtime in-game validation of scheduler flows remains pending.
- Per-save config/import-export Batch 3b (suite 428): added the Config Mod Equipment tab `Global tag library` section (`SettingsTabs.GlobalTagManagerSection = "equipment-global-tags"`) with info and `Open global tag manager` opening new `Source/UI/Dialogs/Dialog_GlobalEquipmentTagManager.cs` (`Dialog_GlobalEquipmentTagManager`, workspace window via `UiWindowPolicy`, shared picker/scroll/frame). The manager refreshes the global library on open and after operations through strict `EquipmentConfigSnapshotService.ListGlobalLibrary`, lists valid tags and reports invalid/malformed files with temporary alert + log; actions are `New` (library-mode editor `startNew`), `Edit` (strict `TryLoadGlobalTag` then library-mode editor), `Delete` (blocking modal `Dialog_GlobalEquipmentTagDeleteConfirm` naming the tag; strict global delete only via `DeleteGlobalTag`/`DeleteLibrary`, never local save copies), and `Replace content` (global source picker `Dialog_EquipmentGlobalTagPicker` then blocking modal `Dialog_GlobalEquipmentTagReplaceConfirm` naming target/source; `ReplaceGlobalTagContent(confirmReplace: true)` validates/normalizes source, preserves target global Name/Id, reports missing-def warnings, invalid/abort leaves library untouched with no list refresh, and refreshes on success). `Dialog_EquipmentEditor` gains optional `libraryMode`/`onLibraryChanged`/`startNew`: library-only loader (`ListGlobalLibrary`/`TryLoadGlobalTag`), `SaveEditorSet` routing library mode only through `ExportTagToGlobal` (non-library `EquipmentSetStore.Save` unchanged), library-mode `OpenNewSet`/`OpenSaveAs`/`OpenLoad` and title/saved labels, same cells/inventory/execution/missing-def tolerance, never writing the save-local container or active save in library mode. `Dialog_EquipmentSetLoad` gains `libraryMode` (strict valid list + diagnostics alert/log, library-only New/Load/Delete, global info text and global delete confirmation name; non-library Import/Import & Replace/Load/Delete/New unchanged). `Dialog_EquipmentSetName` gains `libraryMode` Save-only action row while preserving shared `SaveNameFieldRules`/`UiNameField` validation (red border, disabled action, temporary message) and all existing Save/Export/Save & Export behavior. `Dialog_EquipmentSetTransfer` adds `DeleteFailed` mapping, code-based `ShowFailure`, `ReportGlobalLibraryRead` and `NotifyGlobalLibraryChanged` (invalidates `AbysmalOrderedWorkMod` auto-import/WorkType clothing name cache so pickers/template missing warnings refresh on open/reopen with no per-frame disk reads). Core `EquipmentSetSnapshotService` adds strict `TryLoadGlobalTag`, `DeleteGlobalTag` (strict read before delete) and `ReplaceGlobalTagContent` (confirmation required, strict target/source reads, target Name/Id preserved, normalized content, missing-def warnings, global save callback; `SnapshotTransferCode.DeleteFailed`); adapter `EquipmentConfigSnapshotService` wires `SaveLibrary`/`DeleteLibrary` + `EquipmentDefRules.HasThingDef`. Added EN/ES/ES-LatAm keys (`GlobalTagManager*`, `AbysmalOrderedWork.GlobalTag.*`, `DeleteFailed`) parity 0/0. Tests first: added `TestSnapshotReplaceGlobalContentKeepsTargetIdentity`, `TestSnapshotGlobalLibraryStrictLoadAndDelete`, `TestGlobalTagManagerAndLibraryEditorWiring`, updated `TestSettingsTabMapping`; observed RED compile failure missing global service methods, then RED structural failure missing manager/editor wiring, then GREEN; suite 425→428, build 0 warnings/0 errors, localization 0 errors/0 warnings (`pwsh scripts/verify.ps1`). Docs/tasks synced (`odd/tasks/per-save-config-import-export.md` T10/Batch 3b/L15, README/STATUS/CHECKLIST, docs README, features, equipment-settings, save-and-config, edit-equipment-sets, configure-work-rules); no commit/DLL copy; manager/editor/confirm runtime flows still need in-game validation.
- Per-save config/import-export Batch 3a (suite 425; no global tag manager panel/editor-global mode yet — Batch 3b next): new-save seeding in `AbysmalOrderedWorkGameComponent.StartedNewGame` now uses pure Core `SaveEquipmentConfigRules.SeedNewSaveFromAutoImport` and persisted `AbysmalOrderedWorkSettings` Tags auto-import settings: `None` copies/maps nothing, `Lista` copies selected exact global names plus (when `Incluir tags asignados a WorkTypes` is on) exact tag names referenced by the WorkType clothing template union, `Todo` copies all global tags; matching global tags are copied preserving ids without duplicates, the local WorkType map is seeded only for template entries resolved to an included local copy, missing selected/template global names are reported/logged, and missing/not-included template names leave no assignment while keeping an additive exact-name fallback (`saveEquipmentConfig.workTypeClothingTagFallbacks`, null/legacy normalized; raw T5 map API unchanged; `ResolveWorkTypeSetId`/`ResolveWorkTypeAssignments` reconnect an exact-name local tag and explicit map set/clear removes the fallback). Existing-save `LoadedGame` one-time copy-all migration stays unchanged; Scheduler/Focus settings persist for later batches. New pure `WorkTypeClothingTagRules.ApplyTemplateToSave` backs the WorkType tab `Apply to current save` action: resolves exact global names, reuses local copies by exact name or matching id, copies a missing global tag once preserving its id, replaces template-covered local assignments, leaves non-template WorkTypes untouched, reports missing names and keeps their fallback, then invalidates local caches (non-blocking; manual replace/clear still works). Added `Source/Mod/AbysmalOrderedWorkMod.AutoImport.cs` (General dedicated auto-import section: Tags/Scheduler/Focus blocks with 3 mutually exclusive segmented tinted buttons `Ninguno/Lista/Todo`, per-item checkboxes editable only in Lista and retained disabled in other modes, Tags-Lista-only `Incluir tags asignados a WorkTypes` checkbox, advance notices, global tag/preset names from `EquipmentSetStore.LoadLibraryAll`/`SchedulePresetStore.LoadAll`/`WorkFocusPresetStore.LoadAll` with 1 s cache and tab-change invalidation), `Source/Mod/AbysmalOrderedWorkMod.WorkTypeClothing.cs` (WorkType tab clothing compatibility section: one tag or None per WorkType row, exact global-library picker + None/Clear, missing global name kept with warning tint and exact localized tooltip `no se encontró archivo con dicho nombre`, advance notice, active-game-only Apply button with disabled tooltip, missing names temporary message + log), `Source/UI/Dialogs/Dialog_WorkTypeClothingTagPicker.cs` (existing global names only, no free-typed name), `SettingsTabs` sections `general-auto-import`/`work-type-clothing-tags`, tab wiring and EN/ES/ES-LatAm keys. Tests added (4): `TestNewSaveAutoImportSeeding`, `TestWorkTypeClothingApplyTemplateToSave`, `TestWorkTypeFallbackMapReconnect`, `TestAutoImportAndWorkTypeClothingUiWiring`, plus updated `TestSettingsTabMapping` and `TestAutoImportRules`; observed RED (missing seeding/fallback/apply APIs) then GREEN; suite 421→425, build 0 warnings/0 errors, localization 0 errors/0 warnings (`pwsh scripts/verify.ps1`). Docs/tasks synced; no commit/DLL copy.
- Per-save config/import-export T7 UI (suite 421; Batch 2b): added shared name-validation UI `Source/UI/Layout/UiValidation.cs` (`SaveNameFieldState`, pure `SaveNameFieldRules.Evaluate`/`CanSubmit`/`ErrorKey` wrapping `SaveNameRules` with optional uniqueness/blank handling) and `Source/UI/Layout/UiNameField.cs` (shared field with red invalid border via `UiBorder` and temporary reject message; `UiPresetDialog.DrawNameField`/`DrawSaveRow` optional `invalid` delegate to it). `Dialog_EquipmentSetName` now offers localized `Save`, `Export` and `Save & Export`: `Export` clones/normalizes the current in-memory set under the entered name and writes it immediately to the fixed global library through `EquipmentConfigSnapshotService.ExportTagToGlobal` without touching the local store; `Save & Export` saves local first via the existing onSave path and only then exports; export name/id conflicts open modal `Dialog_EquipmentSetExportConflict` (blocks background input) that retries with `replaceGlobalId` keeping the existing global name/id or cancels with no local mutation; invalid/duplicate names draw a red border, disable all three actions and show a temporary error; invalid/unreadable/failed exports alert plus log and abort without local mutation. Editor `OpenNewSet`/`OpenSaveAs` and Load New supply `exportSnapshot`; editor passes `onUpdated` to reload an open set whose content is replaced. `Dialog_EquipmentSetLoad` keeps Load/Delete/New and adds localized `Import` and `Import & Replace`: `Dialog_EquipmentGlobalTagPicker` refreshes the fixed global library through `ListGlobalLibrary` on open and lists readable tags with shared picker rows/scroll, alerting + logging and skipping unreadable/invalid files; `Import` prompts with `Dialog_EquipmentSetImportName` (prefilled source name, optional blank, shared red-border validation), calls `ImportTagFromGlobal`, refreshes the local list and never overwrites existing local tags; `Import & Replace` requires a selected local target row first (disabled with a clear hint otherwise), picks a global source, shows destructive modal `Dialog_EquipmentSetReplaceConfirm` naming the target (blocks background input) before `ReplaceLocalTagContent(targetId, sourceId, confirmReplace: true)`, preserves target name/id, refreshes the list and calls `onUpdated`; failed imports/replaces abort before list refresh/update with temporary alert + log; backend missing-def warnings are shown in the footer notice and temporary message via `Dialog_EquipmentSetTransfer.cs`. Added EN/ES/ES-LatAm keys (`AbysmalOrderedWork.Name.Error.*`, `AbysmalOrderedWork.Equipment.Export.*`, `AbysmalOrderedWork.Equipment.Transfer.Error.*`, `AbysmalOrderedWork.Equipment.Import.*`) with parity 0/0. Test-first: added `TestSaveNameFieldRules` and `TestEquipmentTransferUiWiringAndLocalization` observed RED (CS0103/CS0246 missing `SaveNameFieldRules`/`SaveNameFieldState`) then GREEN; suite 419→421, build 0 warnings/0 errors, localization 0 errors/0 warnings (`pwsh scripts/verify.ps1`). Docs/tasks synced (`odd/tasks/per-save-config-import-export.md` T7/L13, edit-equipment-sets, equipment-settings, save-and-config, features, docs README, README/STATUS/CHECKLIST); no commit/DLL copy.
- Per-save config/import-export T6 backend (suite 419; no UI dialogs yet): added pure Core `Source/AbysmalOrderedWork.Core/EquipmentSetSnapshotService.cs` (`SnapshotTransferCode`, transfer result types, `EquipmentSetSnapshotService` over explicit library/backups paths and the save-local container) and RimWorld adapter `Source/Services/EquipmentConfigSnapshotService.cs`. Export (`ExportTagToGlobal`, EquipmentSet or SnapshotEnvelope overloads) clones/normalizes, validates names via `SaveNameRules` (trim, exact case variants; null uses source name; explicit blank/invalid rejected), writes/updates the fixed global library folder `Config/AbysmalOrderedWork/EquipmentSets/<id>.json` through `EquipmentSetJsonStore` atomic save/`.bak` mechanics, updates same-id records preserving identity, blocks same-name/different-id conflicts with `ConflictId`/`ConflictName` and zero mutation unless explicit `replaceGlobalId` replaces content preserving the existing global Name/Id, and never writes the local store or other global tags. Import (`ImportTagFromGlobal` + `ListGlobalLibrary`) strictly validates format/schema/required fields via new `EquipmentSetJsonStore.TryReadExact` (no backup repair; missing/malformed/unsupported files return structured errors and abort with zero mutation and adapter `Log.Warning`/`Log.ErrorOnce` diagnostics), creates a fresh save-local Guid copy with exact validated custom name or readable ` (Imported)`/` (Imported N)` suffix resolved against local names, normalizes content, preserves unknown defNames and returns missing-def warnings from an optional predicate, writes a pre-import `SnapshotEnvelope` backup to `Config/AbysmalOrderedWork/backups/import-<yyyyMMddHHmmss>.owcfg.json` (backup failure aborts before mutation) and applies via `SaveEquipmentConfigLocalStore` (bumps revision; adapter invalidates local caches/catalog) without touching other local sets or the global source. `ReplaceLocalTagContent(targetLocalId, globalSourceId|EquipmentSet, confirmReplace)` requires `confirmReplace` and an existing local target, preserves target Name/Id and replaces all content fields, writes the backup before applying and leaves other local/global objects untouched. `EquipmentSetStore` adds `TryGetLocalEquipmentConfig`/`NotifyLocalChanged`; adapter uses `EquipmentSetStore.SaveLibrary`, `EquipmentSetStore.LibraryDirectoryPath`, `WorkConfigPaths.BackupsDirectory` and `EquipmentDefRules.HasThingDef`; no configurable folder, no tick/disk reads, no new localization keys. Test-first: added nine tests (`TestSnapshotExportCreatesGlobalRecord`, `TestSnapshotExportSameIdUpdatesKeepingIdentity`, `TestSnapshotExportNameConflictAndReplaceGlobal`, `TestSnapshotImportCreatesFreshLocalCopyWithUniqueName`, `TestSnapshotReplaceLocalContentRequiresConfirmAndKeepsIdentity`, `TestSnapshotNameValidationRejectsUnsafeNames`, `TestSnapshotInvalidGlobalFilesAbortWithoutMutation`, `TestSnapshotBackupCreatedAndFailureAborts`, `TestSnapshotServiceSourceGuards`) observed RED (CS0246/CS0103 missing service/result types) then GREEN; suite 410→419, build 0 warnings/0 errors, localization 0 errors/0 warnings (`pwsh scripts/verify.ps1`). Docs/tasks synced (`odd/tasks/per-save-config-import-export.md` T6/§4.1/L12, save-and-config, equipment-settings, equipment-assignments, docs README, README/STATUS/CHECKLIST/CHANGELOG); no commit/DLL copy.
- Per-save config/import-export Batch 1 foundations (suite 410; no UI/backend yet): added pure Core `Source/AbysmalOrderedWork.Core/AutoImportRules.cs` (`AutoImportMode` `None`/`List`/`All`, default `None`, unknown/out-of-range normalizes to `None`, exact-name list normalization/dedupe, `ContainsExact`, `ResolveSelection` with `None` empty, `List` selected plus optional WorkType extra names union when `includeWorkTypeTags` is true and `All` all available names), `SaveNameRules.cs` (shared exact-name validation: trims outer whitespace, rejects empty/control chars/invalid filename symbols including deterministic Windows symbols and `Path.GetInvalidFileNameChars`/Windows reserved device names with extensions/trailing dots or spaces while allowing case variants and inner spaces; returns normalized name, error and reason) and `WorkTypeClothingTagRules.cs` (`WorkTypeClothingTag` template entry, deterministic one-tag-per-WorkType normalize preserving missing tag names, exact lookup/set/clear/existence/missing reporting with `no se encontró archivo con dicho nombre`). `AbysmalOrderedWorkSettings` persists `workTypeClothingTags` plus per-system `autoImportTagsMode/List/IncludeWorkTypes`, `autoImportSchedulerMode/List` and `autoImportFocusMode/List` in ModSettings XML (defaults `None`/empty/false, modes tolerant as `None`, null lists and template normalized on load); `AbysmalOrderedWorkMod.ResetAllSettings` resets them. Five tests added (`TestAutoImportRules`, `TestSaveNameRules`, `TestWorkTypeClothingTagRules`, `TestAutoImportAndTemplateSettingsSourceGuards`, `TestAutoImportTemplateResetGuard`) observed RED (CS0103/CS0246 missing types) then GREEN; `pwsh scripts/verify.ps1` passed build 0 warnings/0 errors, 410/410 tests, localization 0 errors/0 warnings. No new localization keys; docs/tasks synced; no commit/DLL copy.
- Per-save equipment store + runtime switch T5 (suite 405): added `SaveEquipmentConfig.Revision` (in-memory bump on local save/delete/import/map change), pure Core `Source/AbysmalOrderedWork.Core/SaveEquipmentConfigLocalStore.cs` (`SaveEquipmentConfigLocalStore` returning independent set copies with upsert/delete, WorkType map lookup/set/remove and revision; `EquipmentSetCache` TTL 250 keyed by revision + context token so cached sets never cross game contexts) and `Source/AbysmalOrderedWork.Core/EquipmentSetReferenceRules.cs` (`RemoveSetId` for pawn role-list cleanup). Extended `SaveEquipmentConfigRules` with `LoadSetCopies`/`FindSetCopy`/`UpsertSet`/`DeleteSet`/`ClearWorkTypeAssignmentsForSet` (delete removes the set and clears WorkType map links). `EquipmentSetStore` now routes normal in-game load/cached/load-by-id/save/delete to the save-local container, keeps the global library behind explicit `LoadLibraryAll`/`TryLoadLibraryById`/`SaveLibrary`/`DeleteLibrary`/`LibraryDirectoryPath`/`LibraryPathFor` methods, preserves the original global behavior outside a loaded game, invalidates the set cache and `EquipmentCatalogBuilder` on local mutations and clears the cache on constructor/`LoadedGame`/`StartedNewGame`/`Cleanup`. `AbysmalOrderedWorkGameComponent` migration uses `LoadLibraryAll` and `DeleteLocalEquipmentSet` clears the local set, WorkType map and pawn role-list references. Added `ResolveWorkTypeSetId`/`GetWorkTypeSetAssignments`/`SetLocalWorkTypeSetId` and switched all runtime/UI WorkType→set resolution/editing (`EquipmentPlanBuilder`, `EquipmentPreWorkService`, `EquipmentActionAvailability`, `InventoryCleanupService`, `Dialog_WorkControlDetails.Equipment.Helpers`, `WorkTypePaletteView.Equipment`, `AbysmalOrderedWorkMod.AssignWorkTypeEquipmentSet`/`DeleteEquipmentSet` with the in-game local branch before the outside-game global fallback); editor Save/Load/New/Delete, pickers and gizmo read/write save-local sets automatically and global library files are untouched during play. No export/import UI or Scheduler/Focus yet; existing Scribe keys, safe-zone data and policy schema 10 unchanged. Test-first: added eight tests (`TestLocalEquipmentStoreResolutionPrefersSaveCopy`, `TestLocalEquipmentStoreDeleteClearsReferences`, `TestLocalEquipmentStoreLibraryIsolation`, `TestLocalEquipmentStoreRevisionAndInvalidation`, `TestLocalEquipmentStoreCacheContextIsolation`, `TestLocalWorkTypeAssignmentStaysLocal`, `TestLocalEquipmentStoreRuntimeSourceGuards`, `TestLocalEquipmentStoreLifecycleSourceGuards`) observed RED then GREEN; suite 397→405, build 0 warnings / 0 errors, localization 0 errors / 0 warnings (`pwsh scripts/verify.ps1`). Docs/tasks synced (`odd/tasks/per-save-config-import-export.md` T5/§4.1/L8, save-and-config, equipment-settings, equipment-assignments, work-control, features, docs README, README/STATUS/CHECKLIST/CHANGELOG); no commit/DLL copy.
- Per-save equipment config T4 (suite 397): added pure Core `Source/AbysmalOrderedWork.Core/SaveEquipmentConfig.cs` (`SaveEquipmentConfig` schema 1 with `Initialized` marker, local `EquipmentSets` and `WorkTypeEquipmentSetMap`) and `SaveEquipmentConfigRules.cs`: `CopySets` deep-copies source sets through `EquipmentSet.Clone()` + `Normalize` preserving ids/names/cells/inventory/execution/unknown defNames without mutating sources (duplicate set ids drop deterministically), `CopyWorkTypeMap`/`NormalizeWorkTypeMap`/`LookupWorkTypeSetId`/`SetWorkTypeSetId`/`RemoveWorkTypeSetId` provide deterministic trimmed ordinal WorkType map rules (unknown set ids preserved, blank entries dropped), `ShouldSeedFromSource` + `MigrateIfNeeded` encode the one-time migration decision (once `Initialized` is set the local config is never re-synced from changed global sources), and `CreateFromSource` seeds copies. `WorkConfigProfile.EquipmentSetAssignments()` projects non-empty `WorkTypeConfig.EquipmentSetId` links. RimWorld adapter `Source/Game/SaveEquipmentConfig.cs` scribes the additive `saveEquipmentConfig` child block (`schemaVersion`, `initialized`, `equipmentSets`, `workTypeEquipmentSetMap`, plus cell/inventory/execution DTOs); `AbysmalOrderedWorkGameComponent` normalizes on `ExposeData` (`LoadingVars`/`PostLoadInit`), migrates existing saves once in `LoadedGame`, seeds new saves in `StartedNewGame`, syncs on save, and exposes T5 accessors (`LocalEquipmentSets`, `WorkTypeEquipmentSetMap`, `LocalEquipmentConfig`, `EquipmentConfigInitialized`) without switching runtime callers. No export/import UI, no tick/disk reads, no new static caches, no localization keys; existing Scribe keys, safe-zone data and policy schema 10 unchanged. Test-first: added eight tests (`TestSaveEquipmentConfigCopyIsolation`, `TestSaveEquipmentConfigPreservesIdentityAndUnknownDefs`, `TestSaveEquipmentConfigMigrationMapCopy`, `TestSaveEquipmentConfigNoResyncAfterMarker`, `TestSaveEquipmentConfigNewSaveSeeding`, `TestSaveEquipmentConfigNormalizeLegacyAndNull`, `TestSaveWorkTypeEquipmentSetMapRules`, `TestSaveEquipmentConfigSourceGuards`) observed RED (CS0103/CS0246 missing rules/types) then GREEN; suite 389→397, build 0 warnings / 0 errors, localization 0 errors / 0 warnings (`pwsh scripts/verify.ps1`). Docs/tasks synced (`odd/tasks/per-save-config-import-export.md` T4/§4.1/L7, save-and-config, equipment-settings, features, work-control, docs README, README/STATUS/CHECKLIST/CHANGELOG); no commit/DLL copy.
- Per-save config snapshot T3 Core (suite 389): added pure `Source/AbysmalOrderedWork.Core/SnapshotModels.cs` (`SnapshotEnvelope` format `abysmalorderedwork.snapshot` schema 1 with `exportedUtc`, optional `source` and `objects`; `SnapshotObject` kind `equipmentSet` schema 3 with `data`; `SnapshotAction` Copy/ReplaceContent/Skip; `SnapshotOperation` nullable target id/name, fresh id/name, cloned set/content and `RequiresConfirmation`; `SnapshotPlan`, `SnapshotValidationResult`, `SnapshotWarning` and `SnapshotCode`; camelCase JSON property names matching the §3.1 payload contract) and `Source/AbysmalOrderedWork.Core/EquipmentSetSnapshotRules.cs`. `Validate` rejects missing/wrong-format/future/unsupported envelope schemas with an invalid empty result, warns and ignores unknown object kinds, rejects wrong equipmentSet schemas, tolerates null objects/missing data, and normalizes cloned sets via `EquipmentSet.Normalize` with dropped-entry count warnings while keeping unknown defNames; optional known-def collection/predicate overloads warn missing defs by `DefName` without deleting them. `BuildImportPlan` plans Copy with an injectable fresh Guid factory (default Guid.NewGuid `N`) and readable case-insensitive unique ` (Imported)`/` (Imported N)` names preserving cells/inventory/alternatives/execution order/internal group ids, ReplaceContent only for a selected target and `confirmReplace` (unconfirmed preview marks `RequiresConfirmation` and prepares no content; confirmed keeps target Id/Name and replaces normalized content), Skip no-op, duplicate-name-safe `FindTarget`/`FindTargetById`/`FindTargetByName`, and never mutates payload/targets; no file IO, UI or RimWorld references. Added `EquipmentSet.Clone()` and `EquipmentSetNaming.ImportedCopyName`. Test-first: nine tests added (`TestSnapshotEnvelopeValidation`, `TestSnapshotFutureSchemaRejected`, `TestSnapshotUnknownKindWarning`, `TestSnapshotUnknownDefsWarnedAndKept`, `TestSnapshotNormalizationSafety`, `TestSnapshotCopyPlanFreshGuidAndUniqueName`, `TestSnapshotReplaceContentRequiresConfirmation`, `TestSnapshotSkipAndInvalidPayloadNoMutation`, `TestSnapshotMissingOrEmptyNamesSafe`) observed RED (missing snapshot types) then GREEN; suite 389/389, build 0 warnings / 0 errors, localization 0 errors / 0 warnings. No new localization keys. Docs/tasks synced (`odd/tasks/per-save-config-import-export.md` T3 status/§4.1/L6, README/STATUS/CHECKLIST/CHANGELOG/docs README); no commit/DLL copy.
- Detail navigation hotkey tooltips (suite 373): `Dialog_WorkControlDetails.DrawPawnNavigation` now appends the actual current vanilla bound key label for `KeyBindingDefOf.PreviousColonist`/`NextColonist` to the `<`/`>` button tooltips. New pure `Source/AbysmalOrderedWork.Core/DetailNavigationTooltipRules.cs` (`FormatTooltip(baseLabel, format, keyLabel)` trims the key label and falls back to the plain base label when null/blank/invalid format), `UiKeyBindings.BoundKeyLabel` reads the live `MainKeyLabel`/`MainKey` from current `KeyPrefs` with null/unbound (`KeyCode.None`)/blank/exception fallback, and localized `AbysmalOrderedWork.Main.HotkeyTip` is `{0} (hotkey: {1})` in English and `{0} (tecla rápida: {1})` in Spanish/SpanishLatin (parity 0/0). Find keeps `AbysmalOrderedWork.Main.SearchTip` unchanged and navigation/selection behavior is unchanged. Test-first `TestDetailNavigationHotkeyTooltips` observed RED (CS0103 missing `DetailNavigationTooltipRules`) then GREEN; `pwsh scripts/verify.ps1` passed build 0 warnings / 0 errors, 373/373 tests, localization 0 errors / 0 warnings. User runtime confirmation recorded in `odd/tasks/detail-panel-selection-sync.md` (T5 validated) and spacing values visually confirmed with no visual change observed in `odd/tasks/ui-spacing-standardization.md`; docs and counts synced; no commit/DLL copy.
- Detail panel selection sync (suite 372): the pawn Details window now follows world colonist selection bidirectionally. New pure `Source/AbysmalOrderedWork.Core/DetailSelectionSyncRules.cs` (`ShouldFollowSelection(syncSuppressed, selectedCount, selectedIsPawn, selectedIsEligibleColonist, selectedIsCurrentPawn)`) returns true only for a single selected pawn that is an eligible detail colonist (`!Dead && IsFreeColonist && Spawned`, shared with `BuildDetailPawnList`) and differs from the current pawn. `Dialog_WorkControlDetails.DoWindowContents` runs `SyncDetailPawnToWorldSelection()` before the unavailable-pawn guard, resolving `Find.Selector.SelectedObjects`/`SingleSelectedThing as Pawn` and calling `ApplyPawn(selectedPawn!, selectWorld: false)`; `SetPawn` delegates to `ApplyPawn(selected, selectWorld: true)` so Detail → world selection still clears/selects the world selector while both paths reset `workPanel`, schedule, focus, equipment and zone state and rebuild the detail list/index and scroll. `syncingDetailSelection` wraps selector writes in try/finally to prevent feedback loops; null/dead current pawns are replaced by an eligible selected colonist, while empty/multiple/non-pawn/ineligible/same selections keep the current pawn. No new localization keys, static pawn caches or per-frame allocations beyond the selector read. Test-first `TestDetailSelectionSyncRules` observed RED (CS0103 missing rule) then GREEN; docs/tasks synced (`work-control`, `use-work-control`, `features`, `docs/README`, README/STATUS/CHECKLIST/CHANGELOG, `odd/tasks/detail-panel-selection-sync.md`); `pwsh scripts/verify.ps1` passed: build 0 warnings / 0 errors, 372/372 tests, localization 0 errors / 0 warnings. Runtime in-game check remains pending; no commit/DLL copy.
- Missing-mod/new-object tolerance T2b (suite 380): stored equipment set/tag entries now stay untouched as text when a mod is unloaded. `EquipmentSet.Normalize`/`EquipmentSetJsonStore` keep unknown defNames in cells, alternatives, inventory groups and execution order through load/save round-trip, and a new pure `EquipmentInventoryRules.IsDefResolved` seam (default true; RimWorld registers `EquipmentDefRules.HasThingDef` via `GetNamedSilentFail`) stops normalization from clearing a missing-def hand group's `EquipInHand` mark while preserving known non-equippable validation. Unresolved defs remain excluded from Available/Addable candidate lists (resolved `DefDatabase`/catalog footprints only) and cannot be re-added, while editor Added Local/Global and pawn Required lists keep text rows (label fallback, null-safe icon) reorderable by defName; pawn Required inventory cards keep unknown-only groups visible with a text `DefName` and override reasons instead of dropping them. Resolver/planning/execution skip unresolved defs without breaking known alternatives (stock/inventory/primary lookups use `GetNamedSilentFail` and continue) and select the stored def at its priority when the catalog/DefDatabase resolves. Test-first: `TestMissingDefHandGroupRoundtrip`, `TestMissingDefRequiredGroupSourceGuard` and `TestMissingDefExecutionSourceGuards` observed RED then GREEN; added `TestEquipmentSetNormalizePreservesUnknownDefs`, `TestUnknownDefsRemainReorderable`, `TestEquipmentResolverMissingDefTolerance`, `TestMissingDefToleranceSourceGuards`; suite 380/380, build 0 warnings / 0 errors, localization 0 errors / 0 warnings. No new localization keys. Docs/tasks synced; no commit/DLL copy.
- UI spacing standardization T2–T6 (suite 371): completed the `UiSpacing` audit/migration with pixel-identical layout. Classified every remaining hardcoded spacing/layout literal across `Source/UI/**` and `Source/Mod/**` as true spacing vs component-specific dimension/ratio/centering; migrated true spacing to existing `UiSpacing.*` constants and shared helper defaults: `UiRows` default `RowGap`, `UiGrid`/`UiTable` default `RowPadding`, `UiCard`/`UiCardPreview` `RowPadding`/`Pad`/`LargeGap`, `UiCollapsibleSection` `ControlHeight`/`RowGap`, `UiFieldRow` `Pad`, `UiDragList` `ControlHeight`/`Micro`, `UiDragGhost` card/insertion/body paddings (`Pad`/`Small`/`RowPadding`/`LargeGap`/`Medium`/`Micro`), `UiPaintPalette` `IconSmall`/`Pad`, `UiSourceIcons` `IconSmall`/`Micro`, `UiButtonBar` `Medium`, `UiPresetDialog` `XLarge`; `ProfileSummaryPanel` (`Pad`/`Gap`/`CompactRowHeight`/`ControlHeight`), `PassionWeightsView` (`RowHeight`/`ControlHeight`/`IconSmall`/`Pad`), `EquipmentMetadataPanel` (`ControlHeight`/`RowPadding`/`RowGap`/`CompactRowHeight`/`RowHeight`/`Large`), `Dialog_SearchableStuff`/`EquipmentTagStatusView`, `Dialog_EquipmentEditor*` (headings/search `CompactRowHeight`/`SectionBodyOffset`/`ControlHeight`, gaps `Pad`/`RowGap`), `Dialog_WorkControlDetails.Equipment*` (row heights `CompactRowHeight`/`ControlHeight`/`RowHeight`, gaps `Pad`/`RowGap`/`RowPadding`, icons `IconSmall`), Details Focus/Role/Schedule rows, Work Control header/rows, Anchor Config/WorkType dropdown, and Mod General/Rules/SplitMerge controls (`ControlHeight`/`RowHeight`/`CompactRowHeight`, gaps `Pad`/`Medium`, drag handles `IconSmall`). Candidate spacing/layout literal lines dropped from 412 to 196; remaining literals are documented in `docs/reference/ui-layout-rules.md` as component-specific dimensions/anchors (button/column/portrait/icon-cap sizes, insertion-line 6 px thickness, 28 px icon cap, bespoke 22 px row/header heights), centering/ratios (mannequin ratios, weighted columns, glyph offsets, font line heights 13/16/17/18/19) or colors/thresholds/data (RGBA, drag/paint thresholds 4 px, slider ranges); no new constant or `UiRects` abstraction was added. Reconciled the `Metrics` table and `UiSpacing standard` docs with actual code values (Pad/Gap 4, PanelPadding/RowPadding 6, Small 8 margin token, Scrollbar 12 from `WorkGridScrollView.Thickness`, Resizer 16 window-chrome dimension) and documented the completed audit/exceptions. Test-first `TestUiSpacingContractGuard` pins `UiSpacing` constant values, shared defaults, `ProfileSummaryPanel`/`EquipmentMetadataPanel` migrations and doc/task markers (observed RED: missing `UiRows` default; GREEN after migration); docs/task synced (`ui-layout-rules`, `features`, `mod-settings`, `docs/README`, README/STATUS/CHECKLIST/CHANGELOG, `odd/tasks/ui-spacing-standardization.md` marked Complete — T1–T6 done). `pwsh scripts/verify.ps1`: build 0 warnings/0 errors, 371/371 tests, localization 0 errors/0 warnings. No commit/DLL copy.
- Measures & aesthetics T4 (suite 370): added pure `Source/AbysmalOrderedWork.Core/PanelSizeRules.cs` (`LargeRows` 10, `CompactRows` 5, `ResolveRowCap(availableHeight, rowHeight, rowGap, chromeHeight)` returning 10 when ten rows + gaps + chrome fit else 5 and staying 5 when smaller so scrolling handles overflow, `IsCompact`, `ResolveVisibleRows`, `UsableExtent(screenExtent, margin)` and `ClampWindowWidth`/`ClampWindowHeight`/`ClampWindowSize` never exceeding the usable screen with requested minimums bounded to the screen). `PresetDialogMetrics` keeps source-compatible no-screen 10-row behavior and adds `LargeVisibleRows`/`CompactVisibleRows`, `PickerRowCap` and screen-height-aware `PickerWindowHeight`/`PickerWindowSize` overloads (10/5 row cap, scrollbar gutter only above the resolved cap, width/height clamped to screen) plus `PromptWindowSize(..., screenHeight)`; every picker/prompt dialog passes `Verse.UI.screenHeight`. Migrated fixed/private caps and dimensions: `WorkPanelAddTypeWindow` drops its private 12-row cap for shared 10/5 + screen clamps (preserving measured width/search/overflow gutter); `WorkTypeDropdownWindow` drops fixed 340x300/10-row sizing for shared cap + clamped width/height; `Dialog_SearchableStuff` drops fixed 380x520 for shared row cap, `ListContentHeight` and screen clamp; `Dialog_AnchorConfig` clamps 520x640 with bounded minimum; `Dialog_EquipmentEditor`, `Dialog_WorkControlDetails` and `Dialog_ZoneManager` clamp `InitialSize` and effective minimum/resizer sizes (plus Zone Manager minimized bar) to current screen bounds while preserving layout/scrolling; `Dialog_ZonePicker` and `Dialog_SafeZoneScopePicker` clamp width/height to screen. Test-first: added `TestPanelSizeRules`, `TestPickerWindowScreenHeightMetrics` and `TestPanelSizeMigrationGuards` (observed RED missing rule/overload failures then GREEN); `pwsh scripts/verify.ps1` passed: build 0 warnings / 0 errors, 370/370 tests, localization 0 errors / 0 warnings. No new localization keys (parity 0/0). Docs/tasks synced (`ui-layout-rules`, `mod-settings`, `features`, `work-control`, `schedule-focus`, `save-and-config`, how-tos, `docs/README`, README/STATUS/CHECKLIST/tasks); recorded the user's explicit equipment cell color approval (“aprobado se ve muy lindo”) in `measures-aesthetics`/`worktype-color-tool` while other T7 runtime checks remain pending. No commit/DLL copy.
- Quality cell background refinement (suite 367): `Dialog_WorkControlDetails.Equipment.Pawn.Cells.cs` `DrawPawnCell` fills covered Equipment cells (worn piece present) with `QualityUi.CardBackground(UiColors.Card, shown)` instead of the green `UiColors.PreviewFill`, so the worn item's quality tints the cell (default `UiColors.Card` when the piece has no quality). Reserved/blocked cells without a worn piece keep the yellow `UiColors.PreviewWarningFill`, empty cells keep `UiColors.Card`, and selection/hover/forced borders are unchanged. The legend fallback and EN/ES/ES-LatAm `AbysmalOrderedWork.Equipment.CellsLegendWorn` now read quality color = covered by worn equipment, yellow = reserved/blocked by a worn footprint, gray/default = empty, L = vanilla forced (no green-covered copy; parity 0/0). Added `TestPawnCellQualityBackground` (source fill/legend guard plus localized key copy; observed RED then GREEN); suite 367/367, build 0 warnings/0 errors, localization 0/0. Docs/tasks synced.
- Config color polish (suite 366): fixed the Equipment tab runtime `ArgumentException` in `AbysmalOrderedWorkMod.SettingsTabs.QualityColorSlotLabel` by replacing `Enum.IsDefined(typeof(QualityCategory), int)` (byte-backed enum) with a precomputed `KnownQualitySlots` list and `KnownQualitySlotLookup` HashSet built from `Enum.GetValues(typeof(QualityCategory))` cast to int; known slots use `QualityUtility.GetLabel` and dynamic extra slots use localized `Quality {0}`. Moved `Reset WorkType colors` out of its standalone row in `AbysmalOrderedWorkMod.RulesTab` into `WorkOrderRulesPanel`'s existing `UiPresetDialog.DrawActionRow` action row alongside Apply/Cancel/Restore, visible only when `WorkTypeColorRegistry.HasAnyOverride`, with its existing label/tooltip keys and `ClearAllOverrides` action while preserving DrawActionRow fitting/shrink and button tooltips. Right-click on color swatches no longer resets overrides: `WorkOrderRulesPanel`, `SettingsTabs.DrawQualityColorsSection` and `AbysmalOrderedWorkMod.RulesTab.DrawSkillTintColorsSection` open the shared `Dialog_ColorWheelPicker` on both mouse buttons (WorkType right-click over the swatch is consumed so hidden-row toggle and reorder drag are skipped); resets happen only through the reset buttons. Reworded EN/ES/ES-LatAm `WorkTypeColorSwatchTip`, `SkillTintInfo`, `SkillTintSwatchTip`, `EquipmentQualityColorsInfo` and `QualityColorSwatchTip` plus code fallbacks so no text says right-click resets (parity 0/0, no key changes). Docs/tasks synced. Tests: added `TestQualityColorSlotLabelGuard`, `TestWorkTypeResetActionRowGuard` and `TestColorSwatchRightClickGuard`, updated `TestQualityColorSettingsAndUiWiring`/`TestSkillTintSettingsAndUiWiring` (observed RED: 5 failures then GREEN); suite 366/366, build 0 warnings/0 errors, localization 0/0. Runtime visual/input validation remains pending in T7.
- Measures & aesthetics T6 slice 2 (suite 363): completed Mod Config quality color customization and quality-colored card/cell backgrounds. `QualityColorRules` now supports any non-negative quality slot (lower clamp only; no 6 cap), keeps the seven built-in readable defaults and generates deterministic distinct golden-angle HSV defaults lightened for dark-panel readability for slots >= 7; added pure `MergeSlots(known, overrides)` sorted-unique helper while preserving `Default`/`Resolve`/`ToHex`/`TryParseHex`. `AbysmalOrderedWorkSettings.QualityColorEntry` normalizes `quality >= 0` with no upper cap and null lists on load while keeping Scribe key `qualityColors`. `QualityColorRegistry` supports arbitrary slots and adds `GetColor(int)`, `SetOverride`, `ClearOverride`, `ClearAllOverrides`, `HasOverride` and `HasAnyOverride`, persisting sorted overrides to `settings.qualityColors` with live reads, defaults fallback and no pawn/thing/game cache. Config Mod → Equipment adds collapsible `Quality colors` (`SettingsTabs.EquipmentQualityColorsSection = "equipment-quality-colors"`, Equipment tab section list updated; suite mapping test updated): enabled-only content with inactive notice while equipment is disabled, dynamic list of enum quality slots merged with stored extra override slots, localized labels via `QualityUtility.GetLabel` or localized `Quality {0}`, 24 px zebra rows with 18 px live swatches, left-click shared `Dialog_ColorWheelPicker` persisting `QualityColorRegistry.SetOverride`, right-click `ClearOverride` (superseded by config color polish above: both buttons open the picker, reset only via reset buttons), click/right-click tooltip, and `Reset quality colors` when overrides exist. EN/ES/ES-LatAm keys added (`EquipmentQualityColorsSection`, `EquipmentQualityColorsInfo`, `EquipmentQualityColorsDisabled`, `QualityColorSlot`, `QualityColorSwatchTip`, `ResetQualityColors`, `ResetQualityColorsTip`) parity 0/0. `QualityUi` replaces the dot/badge helpers and constants with `CardBackground(Thing?)`/`CardBackground(Color, Thing?)` (default base when no quality; opaque blended quality tint when quality exists, readable with light text) and keeps colored `DrawLabel` (restoring `GUI.color`/`Text.Font`); applied to worn apparel rows, primary weapon card, Addable candidate rows with an actual Thing quality and Personal/Actual inventory cards; Expected/Required plan cards stay default; metadata keeps the colored quality value line and tints the Quality preview button (dot removed); existing borders/hover/selection/count/forced/icon/text layout preserved. Tests: added `TestQualityColorDynamicSlotsAndMerge`, updated `TestQualityColorDefaults`/`TestQualityColorOverridesAndHex`/`TestQualityColorSettingsAndUiWiring` and `TestSettingsTabMapping` (observed RED compile failure for missing `MergeSlots` then GREEN); suite 363/363, build 0 warnings/0 errors, localization 0/0. Docs/tasks synced (`features`, `equipment-settings`, `equipment-execution`, `equipment-metadata-panel`, `save-and-config`, `localization`, `ui-layout-rules`, `ui-gadgets`, `mod-settings`, equipment how-tos, `docs/README`, README/STATUS/CHECKLIST/tasks); runtime visual/input validation remains pending in T7.
- Measures & aesthetics T6 slice 1 (suite 362): WorkType + skill capacity color customization in Config Mod. Shared `Source/UI/Dialogs/Dialog_ColorWheelPicker.cs` extracts the `Dialog_ColorPickerBase` HSV wheel + palette picker (opaque colors, shared `DefaultPalette()`); area colors now use it and the duplicate `Dialog_ZoneColorPicker` is removed. Config Mod → WorkType order rows show a live 18 px WorkType color swatch left of the drag handle: left-click opens the shared picker and persists via `WorkTypeColorRegistry.SetOverride`, right-click reset that WorkType through new `ClearOverride` (superseded by config color polish above: both buttons open the picker, reset only via the action-row button); `ClearAllOverrides`/`HasAnyOverride`/`Invalidate` added; tooltip `WorkTypeColorSwatchTip`; `Reset WorkType colors` appears when overrides exist; reorder drag/drop, hidden right-click, Changed label and handle stay intact. `AbysmalOrderedWorkSettings.skillTintColors` (`List<SkillTintColorEntry>`, Scribe key `skillTintColors`, stop 0..4 + r/g/b, defaults empty, clamped on load) stores overrides; pure `SkillTintRules`/`SkillTintPalette` (Lowest/Low/Mid/High/Above cap defaults matching `WorkTypeTint`, clamped overrides, smooth progress/overcap evaluation) plus `WorkTypeTint.Evaluate`/`EvaluateAt` palette overloads preserve the legacy API; `WorkTypeTintRegistry` (`Invalidate`, `GetColor`, `Evaluate`, `SetOverride`, `ClearOverride`, `ClearAllOverrides`, `HasAnyOverride`) drives `WorkTypeColorRules.ForValues` so Work Control/WorkPanel/palette/Focus borders update live; `UiColors.Overcap` removed. Config Mod → WorkType adds collapsible `Skill capacity colors` (`SettingsTabs.SkillTintColorsSection = "skill-capacity-colors"`) with five localized rows, click shared wheel, right-click reset (superseded by config color polish above: both buttons open the picker, reset only via the reset button), reset-all button and live updates. `AbysmalOrderedWorkMod.ResetAllSettings` clears `workTypeColors`/`skillTintColors`/`qualityColors` and invalidates `WorkTypeColorRegistry`/`WorkTypeTintRegistry`/`QualityColorRegistry`; existing `workTypeColors` key/schema unchanged. EN/ES/ES-LatAm keys added with no dead keys. Tests: `TestSkillTintDefaultsMatchWorkTypeTint`, `TestSkillTintOverridesClampAndDynamic` (RED then GREEN), `TestSkillTintSettingsAndUiWiring`, updated `TestSettingsTabMapping`; suite 362/362, build 0 warnings, localization 0/0. Quality color config UI and remaining background elements are next.
- Measures & aesthetics T5 (suite 359): added the shared quality color system for clothing/equipment visual recognition. Pure `Source/AbysmalOrderedWork.Core/QualityColorRules.cs` defines seven `QualityColor` slots matching `QualityCategory` order (Awful muted gray `0.52/0.50/0.48`, Poor brown `0.68/0.52/0.36`, Normal light `0.82/0.82/0.80`, Good green `0.45/0.78/0.42`, Excellent blue `0.38/0.68/0.95`, Masterwork purple `0.72/0.48/0.95`, Legendary gold `0.98/0.80/0.28`; opaque alpha, readable luminance, pairwise distinct) with `ClampQuality`/`Clamp01`/`ClampColor`, `Default`/`Resolve` overrides, `RelativeLuminance`, and stable `ToHex`/`TryParseHex`. `AbysmalOrderedWorkSettings` adds `qualityColors` (`List<QualityColorEntry>`, Scribe key `qualityColors`; `QualityColorEntry : IExposable` with `quality`/`r`/`g`/`b`, clamping slot 0..6 and RGB 0..1 on load; missing key loads empty = default palette) with no config UI yet; `odd/tasks/worktype-color-tool.md` records the storage hook and keeps config UI ownership. New `Source/UI/Layout/QualityColorRegistry.cs` loads overrides once (`Invalidate()` for future config saves, no static pawn/thing/game cache, no disk work per frame) and falls back to defaults through `GetColor(QualityCategory)`/`TryGetColor(Thing?, out Color)`. New `Source/UI/Layout/QualityUi.cs` draws colored labels saving/restoring `GUI.color` and `Text.Font` plus an 8 px dark-bordered quality dot/top-right badge. Applied to: worn apparel quality line + dot; primary weapon card quality text + dot; Addable candidate rows with an actual Thing quality (colored details line + dot, non-quality/Required-group labels unchanged); Personal/Actual inventory cards quality dot (tooltip quality text unchanged); metadata Detail quality value line and Quality preview button dot via `line.Quality`/`preview.Quality`. Expected/Required plan cards and existing border/state/hover/selection language stay unchanged; inline dots reserve `DotReserve` so ellipses/counts/forced marks never overlap. Tests written first (`TestQualityColorDefaults`, `TestQualityColorOverridesAndHex`, `TestQualityColorSettingsAndUiWiring`; observed RED compile failure for missing rules then GREEN). No new user-facing strings/localization keys (EN/ES/ES-LatAm parity 0/0). Docs synced (`features`, `equipment-settings`, `equipment-execution`, `equipment-metadata-panel`, `ui-layout-rules`, `ui-gadgets`, `save-and-config`, both equipment how-tos, `docs/README`, README/STATUS/CHECKLIST, tasks). Build 0 warnings / 0 errors, tests 359/359, localization 0 errors / 0 warnings (`pwsh scripts/verify.ps1`).
- Measures & aesthetics T2/T3 (suite 356): standardized workspace window input through new `UiWindowPolicy` (`Source/UI/Layout/UiWindowPolicy.cs`): `ApplyWorkspace` sets `absorbInputAroundWindow`/`closeOnClickedOutside`/`forcePause`/`preventCameraMotion`/`focusWhenOpened` false while preserving resizeable/draggable/close flags for `Dialog_WorkControlDetails`, `Dialog_EquipmentEditor`, `Dialog_ZoneManager` and `Dialog_AnchorConfig`; a shared `FocusGuard`/`FocusGuardRect` bridges focused workspace text fields through vanilla `Window.CommonSearchWidget` so typing suppresses vanilla movement/time keys without Harmony patches or per-frame loops, while small chooser/preset/confirm pickers stay modal. Removed manual `UiCameraControls.HandlePanZoom`, Details `HandleTimeHotkeys`/`PlayTimeSound` and the `UiCameraControls` handler so vanilla camera pan/zoom, time speed/pause and movement keys match no-panel exactly. Details **Find** / **<** / **>** navigation buttons now use `GameFont.Small` (previous font restored) with measured `DetailsHeaderMetrics` widths; `Dialog_PawnPicker` rows show a 32 px pawn portrait via `PortraitsCache.Get(pawn, new Vector2(32f, 32f), Rot4.South)` through `UiPresetDialog.DrawPickerRow`'s `Texture?` icon overload (null-safe, no static caches) and `PresetDialogMetrics.PickerRowWidth(..., hasIcon: true)` reserves `PickerIconReserve` so names are not clipped. New tests `TestWorkspaceWindowPolicy`, `TestDetailsHeaderNavigationMetrics`, `TestPickerRowIconWidth` and `TestDetailsAndPawnPickerPolish`; docs/task synced (build 0 warnings/0 errors, localization 0/0, suite 356).
- Measures & aesthetics T1 (suite 352): closed `odd/tasks/scroll-unification.md` after user runtime confirmation and created `odd/tasks/measures-aesthetics.md` (S1–S8, T1–T7) with `odd/tasks/worktype-color-tool.md` expanded to Mod Config custom colors for qualities + WorkTypes. Removed the Work Control dynamic auto-hide scrollbar option and behavior: deleted persisted `AbysmalOrderedWorkSettings.autoHideScrollbars`/Scribe/reset, General → Work Control checkbox, EN/ES/ES-LatAm `AbysmalOrderedWork.Config.General.AutoHideScrollbars`/`…Tip` keys (obsolete configs ignored safely), `UiScrollRules.ShouldRevealTracks`, `UiScrollPane` `autoHide` parameters/reveal state, `WorkGridScrollView` recent-scroll tracking and palette/grid auto-hide plumbing. External 12 px tracks are always drawn on overflow like every other panel while wheel/Shift/nested priority, drag/drop, explicit matrix tracks and palette height stay unchanged. `TestScrollRulesNoAutoHideOption` replaces the removed reveal test; docs/task files synced.
- Scroll unification T2/T3 part B (suite 352): migrated every remaining raw/custom scroll surface onto the shared `UiScrollPane`/`WorkGridScrollView` core. `SplitMergePanel.Columns.cs` replace the custom scrollbar width/track/input/wheel/snap helpers with `UiScrollPane.DrawCustom` using shared external tracks, overflow-only gutters, `snapStep` row snapping, content-local rows and preserved drag/drop/gap/hover/target geometry (plain wheel over a column scrolls it, Shift horizontal with vertical fallback, outer Settings outside); the dead `AbysmalOrderedWork.Config.SplitMerge.ScrollbarTip` key was removed and `SplitMerge.Tip` reworded in EN/ES/ES-LatAm parity. `OrderEditorPanel` uses shared custom core local columns/rows with preserved reorder drag/preview/gap, 10-row cap and buttons; dead `AbysmalOrderedWorkMod.HandleCtrlWheel`/`ApplyWheelStep` removed. `UiDragList` uses `UiScrollPane.Draw` (vertical shared track/owner, local row hitboxes, drag/gap/preview unchanged). `WorkControlGrid` uses `UiScrollPane.DrawCustom` with explicit right gutter and horizontal track above the matrix, preserved auto-hide, drag/drop, row/paint drawing and no raw `Widgets.BeginScrollView`. `WorkTypePaletteView` is horizontal-only on the shared core with auto-hide preserved (palette 88 px = 72 content + 12 track + 4 gap), plain wheel horizontal fallback and Shift horizontal; drag chip behavior unchanged. Pure `UiScrollRules` adds `SnapScroll`, `ShouldRevealTracks` and `ResolveOverflow` (tests written first: RED compile failure, then GREEN), `UiScrollPane.DrawCustom` adds snap/auto-hide/explicit viewport-track-wheel overrides/tooltips and `BeginContentGroup`/`ContentToScreen`; `ResetScrollState` remains wired on construction/load/new game. Docs updated so no Ctrl+wheel exception remains; build 0 warnings/0 errors, localization 0/0, suite 352. T4 runtime verification remains pending.
- Frame optimization batch (suite 343): added pure `UiRefreshRules` (default 60, min 15, max 250, clamp/resolve missing/invalid, `IsFresh`/`IsSnapshotReusable` with clock reset/new-game rebuild) and persisted view-only `uiRefreshIntervalTicks` (Scribe key `uiRefreshIntervalTicks`, default 60, clamped on load/save/read) with the Config → General → Work Control slider `UI snapshot refresh interval: {0} ticks` and EN/ES/ES-LatAm label/tooltip. Replaced hardcoded 60-tick view snapshot TTLs in `WorkControlRows.BuildLane`, `MainTabWindow_WorkControl.GetFilteredColonists` (restored actual cached-list reuse when signature matches and fresh; filter change/expiry/clock reset rebuilds), Details equipment catalog/pawn plan caches, `WorkPanel` skill tooltips and `StatTooltipService`; gameplay/job/backoff/store TTLs unchanged. Added `Stopwatch.GetTimestamp` total and top/filter, palette and grid phase timing under `AbysmalOrderedWorkLogCategory.WorkControl` with pure `FrameTimingRules`/`FrameTimingAccumulator`: one aggregated InvariantCulture summary line per 250 frames or 60 ticks (frames, avg/max ms, phase averages, tick), no timing/allocation work when the category is off, swallowed timing failures and clock-reset window drop. Seven new pure tests bring the suite to 343; docs/counts synced (build 0/0, localization 0/0); large-colony runtime frame-time check pending.
- Module master switches T1–T2 (suite 336): one-keyword tab labels preserve existing label/section keys (General / Equipment / WorkType / Focus / Zones / Advanced; ES/ES-LatAm General / Equipo / WorkType / Foco / Zonas / Avanzado) and add persisted `focusPlanningEnabled` (default ON, backwards compatible) with the Focus tab master toggle, hidden Schedule Focus row/Priorities/Remaining (Zone takes freed height), `HourFocusService` overlay restore and stored-plan preservation. T2 adds persisted `zoneSystemEnabled` and `safeZoneModuleEnabled` root gates (both default ON, backwards compatible; existing `safeZonesEnabled` key/default/semantics unchanged) and pure `ZoneFeatureRules` (`IsSafeZoneFeatureEnabled = zoneSystemEnabled && safeZoneModuleEnabled`; existing safe default/override chain stays beneath). Zones tab hierarchy: `Enable zones system` > `Enable safe zones` > `Enable safe zones (inheriting default)` + info + five weights, with inactive notices and hidden child controls. Zones off hides Work Control top Zones button and zone column regardless of `workControlZoneColumn`, Schedule Zone module (layout reserves no gap/height), and Zone Manager/Details entry controls; `ZoneAssignmentService` stops applying/refreshing normal zones, releases only managed live restrictions matching stored effective bindings (never manual vanilla restrictions) and keeps stored bindings; `SafeZoneService.Tick`/`HandleTrigger`/`Evaluate`/`ApplySafeZone` are no-ops and release active safe assignments/memories back to remembered area or normal-zone binding (then effective normal zone when zones on) while preserving stored safe config/lists; load/toggle reconcile through existing Load/Tick/settings hooks. Safe root off (zones on) keeps normal zones working, hides the Details Safe zones column (normal Zone column full width), hides the Zone Manager Safe zones section with a compact no-gap map list (`SafeZoneSectionHeightFor(..., false)`, `ZoneListBottom`), and hides make/remove safe-zone row menu/double-click and default switches. Pure tests `TestZoneFeatureGateRules`, `TestZoneFeatureUiAndReleaseRules`, `TestZoneHiddenScheduleLayout`, `TestZoneManagerHiddenSafeZoneLayout`, `TestWorkControlZoneControlsHiddenLayout` bring suite to 336; localization EN/ES/ES-LatAm adds root-switch/inactive keys, relabels `SafeZonesEnabled` (key unchanged) and adds `RowActionsNoSafeTip`; docs/counts synced (build 0 warnings/0 errors, tests 336/336, localization 0 errors/0 warnings; runtime switches still pending in-game validation).
- Strict safe-zone active/visible threats (B1, `edb369d8`; suite 317): `SafeZoneRules` adds `IsThreatVisible`/`IsActiveThreat`/`IsThreatCellInSafeZone`/`HasThreatNeed(activeInArea, hasResolvedArea)` while keeping `IsRealThreat`/`HasThreatNeed(int)` compatible. `SafeZoneService.Resolution.cs` filters `BuildThreatPoints` to spawned non-dead hostile/manhunter pawns that are not downed, sleeping, unconscious, dormant/inactive or invisible-undetected, standing on a standable cell inside a resolved eligible safe-zone area (no resolved candidate area means no trigger). Invisibility/detection is read through guarded reflection over `RimWorld.InvisibilityUtility` (`IsHiddenFromPlayer`/`IsPsychologicallyInvisible`) and `CompSightstealer.lastDetectedTick` (1200-tick window), and dormant/inactive through `CompCanBeDormant.Awake`, `CompActivity`, `RestUtility.IsDeactivated`/`IsSelfShutdown` and `RestUtility.Awake`, with visible fallback when APIs are absent and no hard Anomaly/Royalty dependency; active-filtered points drive `ThreatLoad`/`Danger`/`EnemyInside`, per-pawn scoring/restore/calm stays individual, and diagnostics add `threatsInArea`/`threatsOutsideArea`/`threatsNonStandable`, excluded downed/sleeping/unconscious/inactive/hidden counts and verbose `threat_filter` summaries.
- Hunting 3-state policy (B2, `b21ac72e`; suite 322): `huntingWeaponMode` (`HuntingWeaponMode`: `Vanilla=0`/`SearchRanged=1`/`MeleeFallback=2`, default `SearchRanged`) replaces the old `allowMeleeUnarmedHunting` checkbox in General → Equipment system with the segmented `Hunting policy: Vanilla / Search ranged / Melee fallback` control (`DrawHuntingWeaponMode`) and EN/ES/ES-LatAm keys; legacy configs migrate read-only (`true` → `MeleeFallback`, `false`/absent → `SearchRanged`) and saves write only the mode. Pure `HuntingWeaponRules`/`HuntingStateRules` plus def-only `HuntingWeaponAdapter`/`EquipmentStockService.FindBestHuntingWeapon` choose the usable ranged weapon with greatest effective range (then score, quality, def name), conservatively excluding grenades/throwables, launchers, explosive, single-use and reloadable/conditional/effect weapons (no `ThingMaker`). `HuntingMeleePatch` delegates to `ShouldAllowHuntingStart` (no `Vanilla` effect, allows non-Vanilla missing-weapon hunts, suppresses retry loops during SearchRanged backoff and respects forced hunts); pre-work handles hunting before the normal plan: equips take/equip + hunt in one plan cycle when found, cancels `SearchRanged` with per-pawn 600-tick backoff cleared by new designation/weapon/mode, allows `MeleeFallback` with a 300-tick negative-search throttle, and respects forced hunts; logs are throttled in `Equipment`/`EquipmentVerbose`.
- Zones button relocation (B3, `e867a572`; suite 327): the global **Zones** button is removed from the Work Control top bar (`WorkControlTop` keeps only the zone-column toggle, positioned via `WorkControlZoneColumnMetrics.TopBarZoneToggleLayout` left of Equipment or clamped into its slot when equipment is hidden) and from the Equipment details action row (now three actions: `Equip now`, `Overrides`, `Open editor`). The Details Schedule Zone module draws a horizontal **Zones** button beside the normal-zone override switch via `ZoneManagerMetrics.DetailsZoneRowWidths`/`DetailsZoneActionButtonWidth`/`DetailsZoneActionGap`, `UiFlex.Columns` and `UiButtonBar.ButtonEllipsis`, opening `Dialog_ZoneManager(detailZoneMap)` and sharing the switch's map/pawn gate while reusing `AbysmalOrderedWork.Zone.Open`/`OpenTip` keys; tests `TestDetailsZoneRowLayout` and `TestWorkControlTopBarZoneToggleLayout` pin the layout.
- Anchors success refinements (B4, `e867a572`; suite 327): `EquipmentSearchOrigin` unions route-corridor cells (`DressingAnchorService.RouteNodes` + pure `AnchorStationRules.RouteCorridorCells(route, 1)`) into the pawn/work-destination/candidate-anchor search area; `EquipmentApparelPlanner` uses pure `EquipmentPendingWearRules.PendingBlocksCandidate`/`WornBlocksCandidate` so a worse pending or worn target never blocks a better candidate (fixes the previous always-block pending comparison); `RestoreAfterWork` passes the recorded session anchor position as `releaseDestination` so work-end surplus releases at the compatible anchor near the objective when present, otherwise normal local/pawn drop (objective-cell deposit deliberately discarded); queued different WorkType cancels restore and starts the direct next-WorkType dressing cycle; tests `TestAnchorRouteCorridorAndRelease`, `TestEquipmentWornAndPendingNoDowngrade`, `TestDirectNextWorkTypeCycleRules` (suite 327/327).
- Equipment workflow refinement L1–L6 (`41bf915` L1, `17045b6c` L2, `ebfc05ca` L3, `5874615b` L4, `d1b65c97` L5, `db9f30bb` L6, `e737d23f` L1 follow-up; suite 314): **L1 logs split** into three independent scopes — `Equipment` (64) lifecycle summary, `EquipmentSearch` (256) anchor/search decision summaries and `EquipmentVerbose` (512) candidate probes/skips/plan details/verbose SafeZone per-pawn lines — with summary defaults, `AbysmalOrderedWorkLogRouting`/`AbysmalOrderedWorkLogThrottle` dedupe and rate limits (PreWork begin/allowed/no-jobs per pawn+state with 600-tick throttle; SafeZone per-pawn lines need `SafeZone` 128 + `EquipmentVerbose` 512) and General → Diagnostics checkboxes `Equipment lifecycle`/`Equipment search / anchors`/`Equipment verbose diagnostics`; the L1 follow-up keeps `Equipment` (64) lifecycle to actionable events only (queued dress/cleanup jobs count+defs, PUAH mark/handoff, restore queued/discarded, failures/backoff, explicit errors), moves PreWork/PostWork/Autonomy no-op/record/cancel/wait/skip/trigger diagnostics to `EquipmentVerbose` (512), gates the restore summary behind `PendingWorkRestoreRules.ShouldLogRestoreSummary` and throttles queued/cleanup summaries by signature. **L2 one plan per tick cycle**: `EquipmentDressTracker` is the single truth for pending plan jobs (tracked or untracked `Wear`/`Equip`/`TakeInventory`/`TakeCountToInventory`/`TakeFromContainer`/`EquipmentIntent`/clean defs), pre-work and autonomy defer while a plan is pending and mark the queued work job covered, every job list registers before start/queue, pending-as-worn owns the slot in apparel/primary/inventory planning, and a same-signature no-op plan (WorkType + equipment state hash) is skipped for a 600-tick backoff (`EquipmentPlanJobRules`/`EquipmentCycleRules`/`EquipmentPendingWearRules`). **L3 WorkDestination + anchor station**: pure `WorkDestinationRules` resolves building/table/bed `InteractionCell`, target pawn/unit/bed, target cell and pawn fallback; `EquipmentSearchOrigin.WorkCenterFor` and the shared search origin (apparel/primary/inventory) use it, `DressingAnchorService.FindBest`/`FindNearestAnchor` qualify anchors by pawn path or destination distance (hospital Doctor/patient), and `AnchorStationRules` gates anchors as fast local release stations (WorkType filter, reachability near route/destination, free cell near `InteractionCell`; PUAH keeps mark/handoff only; fallback pawn cell; vanilla replaced-clothing drops untouched; `AbysmalOrderedWork_CleanInventory` carries the optional station cell in `targetB`). **L4 vanilla mannequin path**: assembly evidence showed `Building_OutfitStand` implements `IApparelSource`/`IThingHolder`/`IHaulSource` and that only explicit `JobDriver_UseOutfitStand` swaps worn clothing/weapon onto the stand; `EquipmentJobFactory.WearFromApparelSource` now emits vanilla `JobDefOf.Wear` for outfit stands and any `IApparelSource` (legacy `AbysmalOrderedWork_WearFromOutfitStand_*` defs stay recognized for old saves but are never emitted), generic `ThingOwner` containers keep take-then-wear/equip, unified classification via `EquipmentStockService.ClassifySource`/`EquipmentContainerRules`/`OutfitStandSwapRules`. **L5 3-state primary**: `equipmentPrimaryMode` `PrimaryControlMode` (`Off`=0, `Secondary`=1, `Primary`=2; default `Secondary`) replaces the boolean pair with read-only legacy migration (`false auto` → Off; `true auto + defer true` → Secondary; `true auto + defer false` → Primary); `PrimaryControlRules.Resolve` + `PrimaryControlState` own all six mode/Simple Sidearms combinations, General settings draws one `Automatic primary/tool: Off / Secondary / Primary` segmented control with per-option tooltips, shared warning/info line in settings and the Equipment gizmo tooltip, dead legacy keys removed. **L6 health cure**: vanilla `JobDefOf.Wear` for unspawned apparel held by a spawned container/apparel source is classified as a travel job and routes by the container cell (`EquipmentRouteRules.VanillaWearTravelsToContainer`, `EquipmentStockService.ContainerThing`/`ContainerSearchCell`), with spawned ground Wear and take/equip unchanged; dead `VanillaSwapJobDefName` constant and `AbysmalOrderedWorkLogThrottle.Reset` removed; EN/ES/ES-LatAm parity and dead-key scan clean; docs synced; new pure test `TestVanillaWearRouteRules` (suite 314). Runtime in-game validation remains pending.
- Clothing lifecycle simplification and cleanup cure (`79e862f` T1, `5fc8d36` T2, `ee7107f` T3, `45e3142` T5, plus the T4 cure unit; Round 53, suite 299): the clothing module is narrowed to dressing the pawn and using the right tool with the minimum release needed. Cleanup is replace + drop surplus locally — `InventoryCleanupService.BuildJobs` keeps only `InventoryCleanupRules.RequiredDefs` (positive inventory targets, selections, primary alternatives and explicit extras such as the next queued WorkType), marks items for Pick Up and Haul when installed (optional `PickUpAndHaulCompat` seam, unload queued after the dress jobs) and otherwise creates one `AbysmalOrderedWork_CleanInventory` job that drops every stack at the pawn cell (`ThingPlaceMode.Near`); storage destination walking, reserved destination cells, container transfers and destination buckets are removed, together with `CleanupDestination`, `DressingAnchorService.FindNearestReleaseAnchor`, the anchor `allowCleanupDrop` switch (settings, clipboard, dialog, key) and the cleanup-basket anchor semantics (anchors are WorkType search references only). `EquipmentPreWorkService` keeps vanilla drops (`storeReplaced: false`), cancels a pending restore by same/different WorkType and appends at most one local-drop cleanup job before the work job only on a different work session or carried surplus (`EquipmentPreWorkRules.NeedsInventoryReleaseBeforeWork`, `InventoryCleanupRules.HasSurplus`); post-work restore drops replaced apparel, passes the pending session anchor/origin as search fallbacks and trims required stacks to target (`SurplusToRelease`, `ReleaseCountForUpgrade`); inventory and primary planners share the search origin. `equipmentAutoPrimary` (default true, scribed, General → Equipment system → `Automatic primary weapon/tool switching`) gates automatic primary/tool jobs in pre-work, autonomy, post-work restore and equipment plans while explicit `Equip now`, the `Equip` primary button and manual equips keep explicit intent; `PrimaryControlRules.Resolve` resolves `Owner` (`Order`/`Sidearms`/`Off`) and the shared conflict/info text (`AbysmalOrderedWorkMod.PrimaryControlStatusText`) is shown in General settings and the Equipment gizmo tooltip (Simple Sidearms detected by reflection, no hard dependency; its own tool setting is not readable so the warning uses loaded + defer). Container extraction now follows vanilla APIs: candidates from `Map.haulDestinationManager.AllHaulSourcesListForReading` + `IThingHolder.GetDirectlyHeldThings()`, gates from `EquipmentContainerRules` (spawned, same map, player owned, not forbidden, removal enabled through `IHaulSource.HaulSourceEnabled`/`IApparelSource.ApparelSourceEnabled`), reach/reserve on the container building, `JobDefOf.Equip` for outfit-stand weapons, take-then-equip for other containers and take-then-wear for non-apparel-source buildings. Cure: `EquipmentDressTracker.AddPendingInventory` recognizes `AbysmalOrderedWork_TakeFromContainer` so the Inventory view shows queued container takes as incoming and Addable no longer keeps its own duplicate scan; `EquipmentJobOrderer` routes container jobs (wear-from-container and container take) by the container cell through pure `EquipmentRouteRules` instead of the unspawned item; EN/ES/ES-LatAm parity (no dead keys); new pure test `TestEquipmentRouteRules` (suite 299). Docs synced: `equipment-settings.md`, `equipment-assignments.md`, `save-and-config.md` (`equipmentAutoPrimary`, policy schema 10, removed `allowCleanupDrop`, local drop), `post-work-cleanup-plan.md`, `features/equipment/*`, `features.md`, `configure-work-rules.md`, `STATUS.md`, `CHECKLIST.md`, `README.md`, `c4-containers.md` and the task files. Runtime in-game validation remains pending.
- Phase 1 post-work restore and session-end cleanup (`a783b58`, Round 52, policy schema 10; suite 289): `PawnWorkOrder.pendingWorkRestore` persists the ended WorkType, session map/session identity, optional anchor/origin, recorded tick and 300-tick grace with additive normalization only. `EndCurrentJob` records before the next queued job starts; pre-work cancels/keeps the setup for the same WorkType and lets a different WorkType replace it; the autonomy pass restores the normal plan with the ended WorkType tag excluded after grace in safe idle states, skips sleeping/downed/drafted/mental/short-need/equipment-busy mutation, resets grace while eating, waits on sleep/wake and discards on map or anchor loss. `InventoryCleanupService` adds session-end trim (`PendingWorkRestoreRules.SurplusToRelease`, non-merging stack split, lower-priority alternatives first), keeps required/forced/mandatory/emergency/default/next-WorkType items, routes work-only cells/inventory/tools to the work anchor, falls back to origin-side storage/ground, revalidates destination category and trim target, and keeps the existing `PickUpAndHaulCompat` seam (replaced apparel drops normally under PUAH). New pure rules and schema test (`TestPendingWorkRestoreRules`, schema 10); docs/tasks reconciled (including `odd/tasks/equipment-next-batches.md` and `clothing-equipment.md`). Runtime in-game verification remains pending.
- Phase 1 legacy and dead-code cleanup (`2ab492e`, Round 51, breaking where noted; suite 288): removed the remaining legacy save/config migrations and fallbacks outside the zones/safe-zone module — persisted `forced_apparel`/`inventory` equipment override fields and `PawnEquipmentOverride` legacy fields (`EquipmentOverridesMapper`/`EquipmentAssignmentRules` constructors simplified), equipment sets accept only current schema 3 (schema 1/2 files rejected), legacy search-area and passion-weight/`verboseLogging` settings migrations (old configs keep defaults; `logCategories=0`), legacy dressing-anchor conversion (pre-`mapUniqueId` anchors dropped), `PolicySource.Legacy`, `PassionWeightPolicy.IsLegacyNeutral`/`ApplyWeights`, and the `UiBorder` forced overload. Removed dead Config/SplitMerge helpers (`MoveWorkTypeProfile`, `DrawCollapsibleSection`, `DrawTabMarker`, `expandedSections`, `TabGeneral`) and wired `SplitMergePanel.EditorMode` to `EditorSplit`. Closed `odd/tasks/legacy-cleanup-audit.md` (remaining legacy list: none) and `odd/tasks/dead-code-cleanup.md`; reference/how-to docs synced.
- Round 50 zones/safe-zone module refactor and cure (`97e3c9b`, `8bf6e0f`, suite 288): behavior-preserving structural refactor. `SafeZoneRules` is split into `.Effective`/`.Scope`/`.Zones` (+ main), `SafeZoneService` into `.Resolution`/`.Lifecycle`, `ZoneAssignmentService` into `.Assign`/`.Resolve`, `Dialog_ZoneManager` into `.List`/`.SafeZones`/`.MapActions` and `Dialog_WorkControlDetails.Zone` into `.Normal`/`.Safe`/`.Clipboard`. Shared helpers were extracted: `SafeZoneStore` lookups/effective helpers, `ZoneAssignmentService.IsUsablePawn`/`MatchesAreaIdentity`, `ZoneUiText`, `ZoneColorUi.UnrestrictedSwatch`, `ZoneManagerRects.RowSwatchRect`, `UiPresetDialog.DrawMessage` and the scope-picker `TwoPhaseLabel`/`ResetTooltip`. Dead/legacy code was removed: `Source/Config/ZoneDefinitionStore.cs` is deleted; `ZoneDefinition`/`FindDefinition`/`ResolveBindingZoneLabel`/label-only fallback/`definitions` plumbing is removed from `ZonePolicyRules` (and from `Dialog_ZonePicker`/`WorkControlRows`, which remain in use); the legacy `ZoneAssignmentService.ResolveArea` `definitions` overload is gone (only the live-area `ResolveArea(map, binding)` remains); `SafeZoneStore.HasPawnMapOverride`/`AddPawnMapName`/`RemovePawnMapName`, `ZoneAssignmentService.AssignSharedNormalZone`/`AssignNormalZoneOverride` (normal-zone writes use the private `SetSharedNormalZone`/`SetNormalZoneOverride`), `UiSpacing.FullWidthRow`/`BodyBelowHeader`/`RightAligned`/`Centered`/`Inset` plus `MinPanelWidth`/`MaxPanelWidth`/`DropdownMinWidth`/`DropdownMaxWidth`, `WorkPanel.Reload` and the dead key `AbysmalOrderedWork.Zone.Manager.SafeZoneDragTip` (EN/ES/ES-LatAm, replaced by `AbysmalOrderedWork.Zone.SafeZones.DragTip`) are removed. Tests were adapted/repurposed keeping the 288 count (`TestZoneColorRules` and `TestZoneLegacyBindingRemoved` replace `TestZoneDefinitionKeyAndColor`/`TestZoneLegacyBindingLabel`). Build 0 warnings, localization 0 errors / 0 warnings.
- Round 49 assign-area-to-all dialog polish and localized vanilla area naming (`f0de44a`, suite 288): the Zone Manager global normal-zone action, its tooltip and modal title are **Assign Area to All Colonists** (ES/ES-LatAm `Asignar Area a Todos los Colonos`); `Dialog_ZoneManagerApplyAllNormalZone` removes the Cancel button (closed via X/Esc) and places the shortened side-by-side equal-width **Assign all** / **Unlink & assign all** buttons in one row through pure `PresetDialogMetrics.SideBySideWidths(rowWidth, count, gap)` with explicit shared/map-only/unlinked scope tooltips. Zone creation with empty text now uses the localized vanilla `AreaDefaultLabel` base (`Area {0}` / `Área {0}`) through `ZoneAssignmentService.DefaultAreaName` and pure `ZonePolicyRules.NextDefaultAreaName(existingLabels, localizedBaseFormat)`/`FormatDefaultAreaName`/`NormalizeAreaLabelFormat` (placeholder normalization, invariant digits, case-insensitive map-local uniqueness) while creating through vanilla `AreaManager.TryMakeNewAllowed(out Area_Allowed)`. Localization EN/ES/ES-LatAm parity: rewords `ApplyAllNormal*` labels/tips/warnings and `Zone.NewTip`, adds `ApplyAllNormalAssign` (`Assign all`), removes dead `ApplyAllNormalAssignShared`/`ApplyAllNormalAssignMap` keys. Tests: renamed/extended `TestZoneDefaultAreaName` covers localized bases and new `TestApplyAllDialogSideBySideLayout`; suite 288.
- Round 48 zone-module legacy removal, simplified pawn zone switches, global apply-all normal zone and health pass (`72ae06b`, `9c01a97`, suite 287): the zones/safe-zone module no longer accepts legacy saves (breaking). `SafeZoneStore` dropped the legacy shared `Config/AbysmalOrderedWork/safe-zones.json` read and all schema/pawn migrations, `ZoneDefinitionStore.LegacyKeyToNameMap` is removed, `PawnWorkOrder` legacy fields `safeZoneMode`/`safeZoneKeys`/`safeZoneEnabledOverride` and old key-name migration are removed (policy schema 9; `PolicyValidation.NormalizeSafeZoneNames` remains), and `AbysmalOrderedWorkGameComponent` dropped its retired source-map fields/flags and `safeZoneNamesInitialized`/`safeZoneDefaultEnabledInitialized`. The per-save shared safe list defaults to `[Home]` on null and explicit empty stays empty; new saves default enabled Off (no ModSettings seeding). Zone Manager removed the map-selector link mini check and dead `UiMiniCheck`/metrics (`MapRowCheckSize`/`MapRowCheckX`/`ZoneManagerRects.MapRowCheckRect`; widths no longer reserve it), so map safe-zone config lives only behind the scope control/`Dialog_SafeZoneScopePicker`. The global **Assign normal zone to all pawns** action opens the modal `Dialog_ZoneManagerApplyAllNormalZone` picking a zone of the current map including Unrestricted, with link-aware `SafeZoneApi.AssignNormalZoneToAllPawns` (linked/shared map changes the shared pawn normal zone across linked maps; unlinked map affects only that map) and explicit **Unlink this map and assign only here** (`UnlinkMapAndAssignNormalZoneToAllPawns`) with warnings/tooltips. Details Zone simplified to switch rows (`Unique for this map: On/Off` via `ToggleNormalZoneLink`; `Own override: On/Off` via `SetPawnMapMode` with the enable switch when Own), removed the per-map reset button and `Dialog_PawnZoneScopePicker` (stub file only), while whole-pawn `Reset overrides` and `Clipboard` stay directly visible; a pawn can override safe and normal zones per map. New pure rules `ResolvePawnSafeZoneOwnSwitch`, `TogglePawnSafeZoneMode`, `ResolveNormalZoneOverrideSwitch`, `FormatSwitchLabel`, `NormalZoneApplyAllMode`, `ResolveNormalZoneApplyAllMode`, `ApplyAllNormalZoneAffectsLinkedMaps` (plus `NormalZoneApplyAllScope`/`ResolveNormalZoneApplyAllScope`/`ResolveNormalZoneApplyAll`/`NormalZoneApplyAllPlan`); new tests `TestSafeZoneLegacyNormalizationRemoved`, `TestSafeZoneLegacyFreeNormalization`, `TestNormalZoneApplyAllRules`, `TestNormalZoneUnlinkOverrideRules`, `TestPawnZoneSwitchRules` and `TestNormalZoneApplyAllModeRules`; suite 287. Localization EN/ES/ES-LatAm parity: added `Zone.NormalLinkSwitch`, `Zone.SafeZones.OwnSwitch`/`OwnSwitchOnTip`/`OwnSwitchOffTip`, the `Zone.Manager.ApplyAllNormal*` keys (assign/unlink modal, warnings, tips, done/no-pawns) and removed dead pawn-scope picker/map-link keys (`Zone.PawnScopePickerTitle`, `Zone.Manager.MapLinkLinkedTip`/`MapLinkUnlinkedTip`, `Zone.SafeZones.Inheriting*`/`Own*`/`PawnScope*`/`Reset*` and related tips).
- Config module tabs (T1–T4, suite 329): Mod Settings split into six session-scrolling module tabs — **General**, **Equipment**, **WorkType**, **Focus**, **Zones**, **Advanced**. New pure `SettingsTabs` metadata/order/section map and `SettingsTabScrollState` per-tab offsets/measured heights (`Source/Mod/AbysmalOrderedWorkMod.SettingsTabs.cs`) back `DrawSettingsTabs`/`DoSettingsWindowContents`; `AbysmalOrderedWorkMod.GeneralTab.cs`, `RulesTab.cs` and `SettingsTabs.cs` hold module draw methods reusing existing helpers (`DrawSettingsSection`, `DrawSettingsSlider`, `DrawLogCategory`, `DrawSafeZoneWeightSlider`, `DrawHuntingWeaponMode`, `DrawPrimaryControlMode`, `ProfilesPanel`, `SplitMergePanel`, `WorkOrderRulesPanel`, `OrderEditorPanel`). Equipment master toggle first in Equipment, Safe zones global default first in Zones, Focus priority columns in Focus, all ten log toggles + verbose hint + `Show dressing search areas` debug overlay + dense-rank spike in Advanced, Profiles and whole-mod two-step `Reset config mod all` (explicit across-all-tabs wording, unchanged scope) in General. No setting key/default/scribe change or new `AbysmalOrderedWorkSettings` field; existing section keys stay stable and each setting appears once. Localization EN/ES/ES-LatAm adds tab/section/note/verbose-hint keys, rewrites reset scope wording, removes dead `Config.RulesUI.RulesTab`/`GeneralTab`; tests `TestSettingsTabMapping` + `TestSettingsTabScrollState` (suite 329). Docs: configure-work-rules, save-and-config, features, localization, equipment-settings, schedule-focus, work-control, docs/README, README, STATUS, CHECKLIST, task config-module-tabs (mapping T1 + status complete pending runtime validation). Build 0 warnings/0 errors, tests 329/329, localization 0 errors/0 warnings (`pwsh scripts/verify.ps1`); runtime tab navigation/scroll/reset still pending in-game validation.
 (`76a3987`, `9af5da3`, suite 288): the source-map inheritance model is replaced by LINKED MAPS. `AbysmalOrderedWorkGameComponent` keeps one per-save shared safe-zone config (`safeZoneNames` max 5 normalized names + `safeZoneDefaultEnabled`, seeded once from legacy `safeZonesEnabled`; independent of any map and never lost with a map) plus optional per-map `safeZoneMapOverrides` (`SafeZoneMapOverride { mapUniqueId, names, enabledDefault }`). Every map is linked by default and uses the shared config; any map can be unlinked (new `UiMiniCheck` next to the Zone Manager map selector, or the scope control/picker) into its own isolated override copying the shared list + enabled default. `SafeZoneRules.ResolveEditScope(isUniqueMap)`/`ResolveEnabledSwitchScope(isUniqueMap)` write the map override when unlinked and the shared global default when linked; `SafeZoneStore.PrepareMapEdit` never auto-creates an override; `IsMapLinked`, `CanToggleMapOverride(hasMap)`, `ResolveScopeControlState(hasMap, hasMapOverride)` and `ScopeControlLabel` (`Shared`/`Unique for this map`) drive the check/control. Source-map resolution is retired: `safeZoneSourceMapUniqueId`/`safeZoneSourceMapSentinelMigrated` remain scribed only for clean load, the old principal map id is read once by `SafeZoneStore.EnsureInitialized` for normal-zone migration and the field is cleared; `SafeZoneSourceMap`, `ResolveSourceMapUniqueId`, `IsSourceMapFallback`, `SourceMapPriority`, `AllowUniqueMapOverride`, `NormalizeSourceMapUniqueId`, `CopySourceMapUniqueId`/`SaveSourceMapUniqueId`, `SafeZoneService.ResolveSourceMap`/`ResolveSourceMapUniqueId` and `SafeZoneApi.ResolveSourceMap` are removed (`SafeZoneApi.ResolveSourceMapUniqueId` remains a legacy -1 shim), and the source-map selector/fallback/warning and source-heir list are gone. `BuildScopeMenuEntries` yields only the link/override toggle (`Link this map to shared config` / `Unlink this map (unique for this map)`) and two-phase resets Reset everything / Reset all pawn overrides / Reset pawn overrides on this map / Reset all map overrides, each disabled with `ScopeResetDisabledTip` when its layer has nothing to reset. `AbysmalOrderedWorkGameComponent` also adds `hasSharedNormalZone`/`sharedNormalZoneUnrestricted`/`sharedNormalZoneArea` on `PawnWorkOrder` (policy schema 8): one per-pawn shared normal-zone assignment (area name resolved by label, or explicit Unrestricted/none) inherited by linked maps plus per-map normal-zone overrides (`zones` holds overrides only, explicit Unrestricted included); pure `ResolveNormalZone` (`None`/`Shared`/`Override`), `NormalZoneAreaName`, `NormalizeSharedAreaName`, `CreateNormalZoneOverrideFromInherited`, `UpsertNormalZoneOverride`, `RemoveNormalZoneOverride`, `RemoveAllNormalZoneOverrides`, `HasNormalZoneOverrides`/`HasNormalZoneOverrideForMap`, `IsNormalZoneLinked` and `MigrateNormalZoneBindings` (shared derived from previous principal binding or first/loaded binding; equal overrides dropped, differing kept); `ZoneAssignmentService.AssignSharedNormalZone`/`AssignNormalZoneOverride`/`ToggleNormalZoneLink`/`IsNormalZoneLinked`/`ResetNormalZoneOverrides`/`ResetNormalZoneOverrideForMap` and clipboard carrying shared + overrides. Details Zone gains the mini link check next to the map selector for the pawn's normal zone (`ToggleNormalZoneLink`, `Linked: {0}`/`Unique for this map: {0}`, `ReturnToShared`), removes the read-only `Inherited: On/Off` card, shows `Inheriting`/`Own` on the safe-zone scope button, keeps scope/enable/reset in one row when Own, disables reset buttons when nothing can reset (`PawnHasOverrides`/per-map checks), and clipboard covers shared normal zone + per-map overrides + safe per-map config while resets keep the shared base. New pure tests `TestZoneLinkCheckRules`, `TestSafeZoneLinkedMapScopes`, `TestSafeZoneLinkedMapOverrideRules`, `TestNormalZoneLinkedMigrationRules`; updated layout/scope/clipboard tests; suite 288. EN/ES/ES-LatAm parity (`LinkedZone`, `NormalLink*Tip`, `ReturnToShared`, `ResetAllOverridesDisabledTip`, `Manager.MapLink*Tip`, `ScopeShared`, `ScopeSharedTip`, `ScopeResetDisabledTip`, `SafeZones.Inheriting*`, `PawnScopeEnable`/`Disable`/`Reset*` added; dead `InheritedZone*`, `PrincipalZone*`, `ReturnToInherit`, `ScopeSourceTip`/`ScopeInheritTip`/`ScopeSourceOverrideDisabled`, `ScopePickerInheritFrom`/`ScopePickerMapTip`, `SourceMapFallbackTip`, `SafeZones.Inherit*`/`InheritedState*` removed).
- Round 46 pawn per-map safe-zone override hierarchy, principal-map normal-zone inheritance, unified pawn zone module, map-scoped resets and bold titles (`7d42889`, `7b2aa1c`, suite 287): `PawnSafeZoneList` gains `enabledOverride` (`Inherit`/`On`/`Off`) so each per-pawn per-map block owns both the Own list (max 5) and enable state; policy schema 7. Legacy pawn-wide `safeZoneKeys`/`safeZoneEnabledOverride` migrate once into entries for loaded maps and remain read-only fallback (`SafeZoneStore.MigrateLegacyPawnLists`/`MigrateLegacyPawnEnabledOverrides`, `SafeZoneRules.EffectivePawnEnabled`/`EnabledOverrideFor`/`ResolveLegacyPawnEnabledOverride`/`ShouldMigrateLegacyPawnEnabled`; helpers `CopyPawnMapOverride`/`DisablePawnMapOverride`/`SavePawnMapEnabled`/`CopyEffectivePawnEnabled`/`ResolvePawnMapEnabledOverride`/`AddPawnMapName`/`RemovePawnMapName`/`ClearPawnSafeZoneOverrides`/`ClearPawnSafeZoneOverrideForMap`). Effective names = pawn-map Own ?? legacy pawn-wide Own ?? map override ?? global default; effective enabled = per-map entry `enabledOverride` (Inherit follows the effective map enabled) ?? legacy pawn-wide `safeZoneEnabledOverride` only when no per-map entry exists; map overrides stay map-owned and the source map still ignores a stale override. Clipboard snapshots carry each map's `EnabledOverride`. Normal zones now inherit from the resolved principal/source map by area name: an explicit binding on the target map is `Principal` (target is principal) or `Override`, otherwise a non-principal map inherits the principal binding (Unrestricted inherits unrestricted; missing principal leaves the live vanilla restriction untouched) via pure `SafeZoneRules.ResolveNormalZone`/`NormalZoneAreaName`/`ClearNormalZoneOverride(s)`/`HasNormalZoneOverride(s)`/`HasNormalZoneOverrideForMap` and `ZoneAssignmentService.ResolveEffectiveNormalZone`/`ResolveEffectiveNormalArea`/`ApplyEffectiveNormalZone`/`RefreshEffectiveNormalZones` (called on triggers, assignment, safe delete, resets and paste); `ZonePolicyRules.UpsertBinding` treats map id 0 as a valid map id (only negative invalid, `TestZoneBindingMapZero`). Details Zone module becomes a unified minimal pawn-scoped UI: left Zone column shows the bold Zone title (measured with `WorkPanel.MeasureBoldWidth`) + map selector, state selector (`Principal: {0}`/`Own override: {0}`/`Inherited: {0}`/Unrestricted; click opens assign/Unrestricted/`Return to inherit`; right-click returns to inherit only when overridden), `Clipboard` + two-phase `Reset overrides` row (`SafeZoneService.ResetPawnOverrides(pawn)` clears safe per-map/legacy entries, enabled states and normal-zone overrides, keeping the principal base) and missing-area warning; right Safe zones column has only the bold header, scope control `Inherit`/`Own` + `Add (n/5)` when Own (opens new standard `Dialog_PawnZoneScopePicker`: override toggle `Use own override for this map`/`Disable override (inherit)` and two-phase `Reset this pawn's overrides on this map` via `ResetPawnOverridesOnMap(pawn, mapId)`, no global actions), enable row (`Inherited: On/Off` read-only card or `Safe zones: On/Off` switch for the per-map override), and inherited effective list read-only or editable Own list (drag/right-click remove, `Dialog_SafeZoneCandidatePicker`); `Open Zone Manager` removed from Details. Zone Manager scope picker adds `Reset pawn overrides on this map` (`SafeZoneService.ResetAllPawnOverridesOnMap(mapId)`, enabled by `HasPawnOverridesOnMap`, inserted before `Reset all map overrides`; labels now `Reset everything`/`Reset all pawn overrides`/`Reset all map overrides`/`Reset pawn overrides on this map`), and resets clear normal-zone per-map overrides too and refresh live normal zones. Bold width measurement (`WorkPanel.MeasureBoldWidth`) also applied to the Details Zone header, Focus header, Priorities header and Schedule hours title (Zone Manager already bold-measured); equipment headers audited unchanged (full-width/fixed-ratio). New pure tests `TestZoneBindingMapZero`, `TestSafeZonePawnMapOverrideHierarchy`, `TestSafeZoneLegacyPawnEnabledMigration`, `TestNormalZoneInheritanceRules`, `TestNormalZoneResetAndScopeRules`, `TestPawnScopeMenuEntries`; `TestPawnZoneClipboardSnapshot` extended for per-map enable overrides; suite 287. Localization EN/ES/ES-LatAm parity (new zone/scope/reset keys; removed dead select-area/clear/OpenManager/InheritDefault keys).
- Round 45 safe-zone title bold measurement and dead-helper cleanup (`6e6275a`, suite 281): `Dialog_ZoneManager` now measures the Safe zones header title with the new `WorkPanel.MeasureBoldWidth` helper (temporary `FontStyle.Bold` with `Text.WordWrap = false`, previous style restored in `finally`) and the unified scope control with `WorkPanel.MeasureRowWidth` (normal row style) before calling `ZoneManagerMetrics.AllocateSafeZoneHeaderWidths`, so the allocation matches the bold `DrawBoldRowText` render (`FontStyle.Bold` is wider than the regular style, notably in Spanish, which previously under-measured the title and let the control steal width). Allocation semantics are unchanged: the title keeps its full preferred width when the header has room, shrinks only down to `SafeZoneTitleMinWidth` 56 while the control needs room, and recovers to preferred once the control fits. Dead safe-zone helpers removed: `ZoneManagerMetrics.SafeZoneAddHeight` and `ActionsPerRow`, `SafeZoneRules.ShouldClearMapOverrideForSource`/`DefaultComfortMin`/`DefaultComfortMax`/`SelectKey`/`ShouldSkipDraft`/`SourceMapPriority`, `SafeZoneStore.CopyMapOverrideNames`/`CopyMapOverrideEnabled`, `SafeZoneService.HasAnyOverrides` and `UiPresetDialog.ListWindowSize`; stale comments reworded (`SafeZoneRules.CanToggleMapOverride`, `ResolveSourceMapUniqueId` unset id, `SafeZoneHeaderWidths`/`SafeZoneHeaderHeight` unified scope control, `ShouldResetOverrideForApplyToAll(resetRequested, current)` parameter rename). `TestSafeZoneHeaderLayoutMetrics` adds the bold-measure allocation case; `TestPresetDialogWindowMetrics`, `TestPickerWindowMetrics`, `TestZoneManagerMetrics`, `TestSafeZoneGuards`, `TestSafeZoneEditScope` and `TestSafeZoneSourceMapOverrideRules` drop the deleted-member assertions. Localization unchanged (EN/ES/ES-LatAm parity, no key added or removed).
- Round 44 safe-zone scope picker with action buttons, reset options trim and dynamic title/chip width (`920f013`, suite 281): the unified scope/source control now opens the standard `Dialog_SafeZoneScopePicker` (`Source/UI/Dialogs/Dialog_SafeZoneScopePicker.cs`, `Window`, draggable, non-resizable, close X, title `ScopePickerTitle`) instead of a FloatMenu. Action rows (`UiRows` + `UiButtonBar.ButtonEllipsis`) offer the override toggle (`ToggleOverride`, `ScopeEnableOverride`/`ScopeDisableOverride`/`ScopeSourceOverrideDisabled`/`ScopeNoMapOption`), `Reset all overrides` (`ResetAllOverrides`), `Reset pawns` (`SafeZoneService.ResetAllPawnOverrides`) and `Reset all map overrides` (`ResetAllMapOverrides`), each reset enabled only when its layer has overrides (all = map or pawn, pawns = pawn, maps = map) and two-phase within 5 s (`armedReset`/`armedUntil`, confirm labels, `ScopePickerResetTip`); every action pick or source-map pick closes the picker and the Zone Manager refreshes and notifies `SafeZoneTrigger.Manual`. Source-heir maps appear only while inheriting (`ScopePickerInheritFrom`, scrollable `UiScrollPane` map list with `UiPresetDialog.DrawPickerRow`, `ScopePickerMapTip`, current source `✓`-marked, 10 rows then scroll, Up/Down/Enter/click selects and closes). `SafeZoneRules.SafeZoneScopeMenuEntryKind` is now `ToggleOverride`/`SelectSourceMap`/`ResetAllOverrides`/`ResetAllPawnOverrides`/`ResetAllMapOverrides`; `BuildScopeMenuEntries` drops the `hasCurrentMapOverride` argument, and `ResetCurrentMapOverride`/`ResetPawnAndMapOverrides` were removed (disabling the override returns to inherit). `SafeZoneService.ResetCurrentMapOverride` is removed; `ResetAllPawnOverrides` is added and shares `ResetPawnOverrides` with `ResetAllOverrides`, while `ResetAllMapOverrides` clears all valid map blocks. `ZoneManagerMetrics` replaces `SafeZoneTitleWidth`/`SafeZoneScopeControlWidth` with `SafeZoneTitlePreferredWidth`/`SafeZoneScopePreferredWidth` (measured text + ellipsis slack, title minimum `SafeZoneTitleMinWidth` 56) and `AllocateSafeZoneHeaderWidths` returning `SafeZoneHeaderWidths { TitleWidth, ScopeControlWidth }`: Add/switch/warning keep measured widths, the title keeps full preferred width when both fit and the chip absorbs extra space, shrinks only while the long chip needs room and recovers to preferred once the chip fits, and stays at minimum when the chip must truncate. `Dialog_ZoneManager` allocates the header with the new helper and `ZoneManagerRects.SafeZoneHeaderSlots` consumes the allocated title width. Keys added `ScopePickerTitle`/`ScopePickerInheritFrom`/`ScopePickerMapTip`/`ScopePickerResetTip`/`SafeZonesResetPawns`/`SafeZonesResetPawnsConfirm`/`SafeZonesResetPawnsArmed`; removed dead `SafeZonesResetCurrent`/`SafeZonesResetCurrentConfirm`/`SafeZonesResetCurrentArmed`; reworded `SafeZonesResetAll*`/`SafeZonesResetMapsArmed` and `ScopeSourceTip`/`ScopeInheritTip`/`ScopeOverrideTip` (EN/ES/ES-LatAm parity). New pure test `TestSafeZoneScopeResetOptionSet`; `TestSafeZoneScopeMenuEntries` (picker-renamed) and `TestSafeZoneHeaderLayoutMetrics` (dynamic title/chip allocation) updated; suite 281.
- Round 43 unified safe-zone scope/source control, contextual two-phase resets, remove hover ×, full-width title (`1bfe151`, suite 280): the Zone Manager Safe zones header keeps one 22 px row (`ZoneManagerMetrics.SafeZoneHeaderHeight`/`SafeZoneAddHeight`, `ZoneManagerRects.SafeZoneHeaderSlots`) with a full measured title (`SafeZoneTitleWidth`, no truncation at minimum or stretched width), one unified scope/source control (`SafeZoneScopeControlWidth`, `SafeZoneHeaderLayout.ScopeControl`) and a 14 px fallback `!` warning only while inheriting. `SafeZoneRules` adds `SafeZoneScopeControlState` (`Unavailable`/`Inherits`/`Override`), `ResolveScopeControlState(hasMap, hasMapOverride, isSourceMap)`, `ScopeControlLabel` (inheriting shows the source map name, override shows `Own for this map`/`ScopeOverride` without the source name, no map shows `No map`/`ScopeUnavailable`), `ShouldShowSourceMapOptions`, `OrderSourceMapCandidates` (home/settlement priority, reused by `ResolveSourceMapUniqueId`) and deterministic `BuildScopeMenuEntries` (`SafeZoneScopeMenuEntryKind` `ToggleOverride`/`SelectSourceMap`/`ResetCurrentMapOverride`/`ResetAllMapOverrides`/`ResetPawnAndMapOverrides`, `SafeZoneScopeMenuEntry`). Clicking the control opens the FloatMenu with the override toggle (`ScopeEnableOverride`/`ScopeDisableOverride`/`ScopeSourceOverrideDisabled`/`ScopeNoMapOption`), source-heir choices only while inheriting (current marked) and three contextual two-phase resets — `Reset this map's override`, `Reset all map overrides`, `Reset pawn and map overrides` — armed by clicking the same option again within 5 seconds (per-kind `safeZoneResetKind`, `SafeZoneResetConfirmSeconds`, keys `SafeZonesResetCurrent*`/`SafeZonesResetMaps*`/`SafeZonesResetAll*`/`SafeZonesResetDone`); `SafeZoneService` splits `HasAnyOverrides` into `HasAnyMapOverrides`/`HasAnyPawnOverrides` and adds `ResetCurrentMapOverride`/`ResetAllMapOverrides`. Hover `×` removal is removed from Zone Manager safe rows and Details Own rows; right-click removal remains, drag reorder is kept, and `ZoneManagerRects.SafeZoneRowLabelRect` spans the full padded row width. Dead keys `SafeZonesApplyAll*`/`SafeZoneRemoveTip`/`ScopeOriginal`/`ScopeOriginalTip`/`SourceMapTip` and dead metrics `SafeZoneRemoveButtonSize`/`SafeZoneRowRemoveSize`/`SafeZoneRowLabelWidth`/`SafeZoneSourcePickerWidth`/`SafeZoneRowRemoveRect` were removed; `SafeZoneDragTip`/`Zone.SafeZones.DragTip` now say right-click to remove. Layout weights: `SafeZoneAddMaxRatio` 0.24, `SafeZoneSwitchMaxRatio` 0.36 (Add max 110, switch max 160), `MapSelectorMinWidth` 120, `MapRowFollowWidth`, `MapRowMapButtonWidth` keep the follow switch label measured while preserving map-selector width; keys `ScopeInheritTip` added and `ScopeSourceTip`/`ScopeOverrideTip`/`SafeZonesTip` reworded (EN/ES/ES-LatAm parity). New pure tests `TestSafeZoneScopeControlRules` and `TestSafeZoneScopeMenuEntries`; `TestSafeZoneHeaderLayoutMetrics` (title full width at min/stretched, scope-control width, follow/map widths) updated; suite 280.
- Round 42 Zone Manager panel reorder, uniform inheritance scope, follow-map-view switch (`bf7a15a`, suite 278): the Zone Manager left panel is now map row (map selector + `Follow map view` switch) → search/`New` → zone actions → zone list → Safe zones. `Follow map view` is session-only, default **OFF**, and uses `SafeZoneRules.ShouldFollowMapView` + `CameraJumper.TryJump(map.Center, map)`: selecting a panel map while ON jumps the camera, turning ON jumps immediately when the selected map is not the current map, and OFF leaves the camera untouched. `SafeZoneRules.ResolveEditScope` is now uniform: an inheriting map (including the source map) writes the global default; only a map with an active per-map override writes its isolated block; `ResolveEnabledSwitchScope` delegates to the same rule and `SafeZoneStore.PrepareMapEdit` never auto-creates an override (`EditAutoIsolatesMap` removed; source map still cannot enable or keep an override). `SafeZoneRules.CanToggleMapOverride` gates the new header scope chip (`Original` / `Own for this map`, `ScopeOriginal`/`ScopeOverride` + tip keys; click toggles the override, right-click opens the two-phase `Reset overrides` menu with `SafeZonesApplyAllArmed`). The Safe zones section uses one 22 px header/control row (`ZoneManagerMetrics.SafeZoneHeaderHeight`, `SafeZoneAddHeight` alias; `SafeZoneControlRows`/`SafeZoneControlsHeight` removed): bold title, scope chip, compact source-map picker with flexible width (`SafeZoneSourcePickerWidth`/`ZoneManagerRects.SafeZoneHeaderSlots`) and a 14 px fallback `!` warning (`SafeZoneWarningIconSize`, `SourceMapFallbackTip`), then `Add (n/5)` and the `Safe zones: On/Off` switch; `SafeZonesDefaultLabel` reworded. Safe-zone rows in Zone Manager and Details Own rows gain a hover `×` remove control (`SafeZoneRemoveButtonSize` 16, `SafeZoneRowRemoveSize`/`SafeZoneRowLabelWidth`, `ZoneManagerRects.SafeZoneRowRemoveRect`/`SafeZoneRowLabelRect`, key `SafeZoneRemoveTip`) alongside right-click removal; double-click no longer removes rows and drag reorder remains. Dead keys `SourceMapSelfLabel`/`SourceMapInheritLabel`/`SourceMapFallbackLabel`/`SafeZoneUnique`/`SafeZoneUniqueTip`/`SafeZoneUniqueSourceTip`/`SafeZonesApplyAllTip`/`SafeZonesApplyAllConfirmTip` removed, plus `SafeZonesTip`/`SourceMapTip`/`SafeZonesSwitchTip`/`SafeZonesSwitchTipMap`/`SafeZoneAddTip`/`SafeZoneScopeMapOverride`/`SafeZoneScopeGlobalDefault`/drag tips reworded (EN/ES/ES-LatAm parity). New pure tests `TestSafeZoneHeaderLayoutMetrics` and `TestSafeZoneFollowMapView`; `TestSafeZoneEditScope`, `TestSafeZoneSwitchScopeRules` and `TestZoneManagerMetrics` updated; suite 278.
- Round 41 safe-zone candidate picker, bidirectional auto-isolate scoping, two-row Safe zones layout and zone-list deselect (`801b8c8`, suite 276): the Zone Manager `Add (n/5)` and the Details Own `Add (n/5)` FloatMenus are replaced by the new standard `Dialog_SafeZoneCandidatePicker` (`Source/UI/Dialogs/Dialog_SafeZoneCandidatePicker.cs`) — search (`SafeZoneRules.CandidateMatchesSearch` over label, stored name and map labels), Up/Down, Enter, hover/zebra rows, no initial selection, draggable, non-resizable, 10 rows then scroll, 44 px two-line rows from the new `UiPresetDialog.DrawPickerRowTwoLine` (zone name `CandidateRowLabel` over the comma-separated map labels `CandidateMapsDetail`) and a tooltip wrapping the maps three per row (`CandidateMapsTooltip`/`CandidateTooltip`, key `SafeZoneCandidateMapsTip`); candidates are the aggregated unique zone names across all maps (`ZoneAssignmentService.SafeZoneCandidates`, deduped by name, already-present filtered). Edit scoping is now bidirectional: `SafeZoneRules.ResolveEditScope` returns `GlobalDefault` on the source map and `MapOverride` on every other map, and `SafeZoneStore.PrepareMapEdit(mapUniqueId)` resolves that scope and auto-isolates a still-inheriting non-source map by calling `EnableMapOverride` first (copying the inherited effective list and the global enabled default into the map override, so the `Unique for this map` toggle reads On) before any list, reorder, add/remove or enable edit is saved (`SafeZoneRules.EditAutoIsolatesMap`, `ResolveEnabledSwitchScope` aligned); the inherited-map read-only gating was removed (`InheritedReadOnly` now only means no map is selected, `Zone.Manager.SafeZoneScopeInherited` reworded). Layout cleanup: the map/source reference moved beside the `Safe zones` section title (clickable to open the source-map menu, updates with the map selector, new keys `SourceMapSelfLabel` `{0} (source · global default)` and `SourceMapInheritLabel` `{0} · inherits from {1}`), `ZoneManagerMetrics.SafeZoneControlRows` is now 2 (`SafeZoneControlsHeight` = 2 × 20 px rows + 3 micro gaps) with row 1 `Add (n/5)` + the always-interactive `Enable safe zones: On/Off` switch (`SafeZonesDefaultLabel` shortened) and row 2 `Unique for this map: On/Off` + two-phase `Reset overrides`. Zone Manager zone-list selection can be cleared by clicking the selected row again (`UiPresetDialog.ZoneListSelection.Toggle`/`SameKey`), clicking the empty list area (`ClearZoneSelectionOnEmptyArea`) or pressing Esc before the window would close; actions stay disabled with `SelectZoneTip` when nothing is selected, and the right-click make/remove-safe-zone entry is no longer gated on the edit scope. Keys: added `SafeZoneCandidatePickerTitle`/`SafeZoneCandidateSearchTip`/`SafeZoneCandidateMapsTip`/`SourceMapSelfLabel`/`SourceMapInheritLabel`, removed dead `Zone.Manager.SourceMapLabel` and `Zone.SafeZoneCandidateWithMaps` (with `ZoneAssignmentService.FormatSafeZoneCandidateLabel`), reworded `SelectTip`, `SafeZonesTip`, `SourceMapTip`, `SafeZoneUniqueTip`, `SafeZoneScopeMapOverride`, `SafeZoneScopeInherited`, `SafeZonesSwitchTip`/`SafeZonesSwitchTipMap` (EN/ES/ES-LatAm parity). New pure tests `TestSafeZoneCandidatePickerFormatting` and `TestZoneListSelectionToggle`; `TestSafeZoneEditScope`, `TestSafeZoneSwitchScopeRules`, `TestZoneManagerMetrics` and the test name for the edit-scope rule updated; suite 276.
- Round 40 map id 0 sentinel, source map no override, aggregated safe-zone candidates and switch scope (`8ef0035`, suite 274): `SafeZoneRules.UnsetMapUniqueId` is now -1 so map `uniqueID` 0 is a valid map everywhere — source-map selection (`ResolveSourceMapUniqueId` treats `< 0` as unset), map overrides, per-map pawn lists, `safeZoneRestore` memories and clipboard copies (`NormalizeSafeZoneMemories`/`NormalizeSafeZoneMapLists`/`NormalizeSafeZoneMapOverrides`, `CopyClipboardBindings`/`CopyClipboardSafeLists` drop only `< 0`), with `IsSourceMapFallback` now flagging a stored map 0 that fell back to another map. Legacy saves that used 0 as the unset sentinel migrate once: the new scribed flag `safeZoneSourceMapSentinelMigrated` makes `NormalizeSourceMapUniqueId(stored, migrateLegacyZero)` map the old 0 to -1 and keep a real stored 0 afterwards (applied in `AbysmalOrderedWorkGameComponent.ExposeData`, `SafeZoneStore.CopySourceMapUniqueId` and `SafeZoneService.ResolveSourceMap`). The source map cannot use a per-map override: `UseMapOverride`/`ShouldClearMapOverrideForSource`/`AllowUniqueMapOverride` plus source-aware `MapEffectiveNames`/`IsEnabled` overloads ignore a stored source override, `ResolveEditScope` returns `GlobalDefault` for the source map even with stale data, `SafeZoneStore.FindMapOverride` returns null for it, `EnableMapOverride`/`SaveMapOverride`/`EnsureInitialized` clear it, `SaveSourceMapUniqueId` clears the override on the old resolved source, the newly chosen map and the new resolved source, and the Zone Manager disables `Unique for this map` on the source map with `AbysmalOrderedWork.Zone.Manager.SafeZoneUniqueSourceTip`. `ZoneAssignmentService.SafeZoneCandidates(presentNames)` now aggregates Home plus allowed areas of every loaded non-disposed map through `SafeZoneRules.AggregateZoneNames` (`SafeZoneZoneSource` → `SafeZoneZoneName`: trimmed case-insensitive dedupe, `Home` canonical, first non-empty label kept, `MapLabels` deduped in order, present/blank names skipped) and `FormatSafeZoneCandidateLabel` renders `{0} ({1})` with the reference map labels (`AbysmalOrderedWork.Zone.SafeZoneCandidateWithMaps`), used by both the Zone Manager `Add (n/5)` menu and the Details Own `Add (n/5)` menu. The Zone Manager enable switch is always interactive (no longer gated on the list being editable), labeled `Enable safe zones ({0}): {1}` with the selected map label and On/Off state, and `SafeZoneRules.ResolveEnabledSwitchScope(isUniqueMap, isSourceMap)` sends the click to the map override `enabledDefault` for a unique non-source map and to the global default otherwise, with `SafeZonesSwitchTipMap`/`SafeZonesSwitchTip` scope tooltips naming the map. New keys `SafeZoneUniqueSourceTip`, `SafeZonesSwitchTipMap` and `SafeZoneCandidateWithMaps`; reworded `SafeZonesDefaultLabel`, `SafeZonesSwitchTip`, `SafeZoneAddTip`, `SafeZoneAllAdded`, `Zone.SafeZones.AddTip`/`AllAdded` (EN/ES/ES-LatAm parity). New pure tests `TestSafeZoneMapZeroSentinel`, `TestSafeZoneSourceMapOverrideRules`, `TestSafeZoneAggregatedCandidates` and `TestSafeZoneSwitchScopeRules`; `TestSafeZoneSourceMapSelection`, `TestSafeZoneEditScope`, `TestSafeZoneSourceMapFallback` and `TestPawnZoneClipboardSnapshot` updated for the -1 sentinel; suite 274.
- Round 39 layered safe-zone overrides and Details UI (`d670708`, `1b4949e`, suite 270): safe-zone configuration is now layered per save. `AbysmalOrderedWorkGameComponent` adds `safeZoneDefaultEnabled`/`safeZoneDefaultEnabledInitialized` (seeded once from legacy `AbysmalOrderedWorkSettings.safeZonesEnabled`), `safeZoneSourceMapUniqueId` (default 0 = automatic first available settlement/player-home map from `Find.Maps`/`map.IsPlayerHome`/`map.Parent is Settlement`/`map.uniqueID`; stored choice wins if still accessible, else settlement/home then first available) and optional `safeZoneMapOverrides` (`SafeZoneMapOverride { mapUniqueId, names, enabledDefault }`; enabling copies inherited effective list + enabled default, disabling returns to inherit; `SafeZoneEditScope` scopes edits to unique-map override, source-map global default, or read-only inherited map). `PawnWorkOrder` adds per-map `safeZoneMapLists` (`PawnSafeZoneList { mapUniqueId, names }`, presence = Own; legacy pawn-wide `safeZoneMode`/`safeZoneKeys` migrate once to loaded maps and remain fallback) and moves to policy schema 6; effective names = pawn-map Own ?? legacy own ?? map override ?? global default, effective enabled = pawn override ?? map unique enabledDefault ?? global default. `SafeZoneRules` adds source-map/layer/clipboard helpers (`SafeZoneSourceMap`, `ResolveSourceMapUniqueId`, `SourceMapPriority`, `IsSourceMapFallback`, `ResolveEditScope`, `MapEffectiveNames`, layered `EffectiveNames`, `CopyNamesForOverride`, `ShouldMigrateLegacyPawnList`, layered `IsEnabled`, `SafeZoneClipboardList`/`PawnZoneClipboardSnapshot`/`CopyClipboardSnapshot`); `SafeZoneApi` exposes `ResolveSourceMap`/`ResolveSourceMapUniqueId`; `SafeZoneService` uses layer-aware gating (`HasAnyEnabledSource`, `HasAnyOverrides`, `ResetAllOverrides` clearing all map unique blocks, pawn per-map/legacy own lists and pawn enable overrides) and keeps mental/downed/incapable pawns eligible while retaining draft restore/reactivate and prisoner/world/caravan/no-map guards. Zone Manager gains `Inherits from` source-map selector, `Unique for this map: On/Off`, layer-aware `Enable safe zones: On/Off`, and two-phase `Reset overrides` (replaces apply-to-all; `ZoneManagerMetrics.SafeZoneControlRows` 4), and Enter now commits the inline rename and consumes the event so the window does not accept/close. Details Zone module removes `Apply to all pawns in map`, adds session-only `Clipboard` Copy/Paste of the full pawn zone config (per-map bindings, per-map own safe lists, enable override; paste keeps `safeZoneRestore` memories and applies the pasted current-map binding live), `Open Zone Manager`, and reduces Safe zones to two controls: list `Inherit`/`Own` per map (inherited effective list read-only inline when Inherit) and enable `Inherit default`/`On`/`Off` (inherited map default inline when Inherit); Own lists support Add/drag/right-click remove. New keys `AbysmalOrderedWork.Zone.Clipboard`/`ClipboardTip`/`CopyConfig`/`PasteConfig`/`CopyDone`/`PasteDone`/`ClipboardEmpty`, `AbysmalOrderedWork.Zone.Manager.SourceMapLabel`/`SourceMapTip`/`SourceMapFallbackLabel`/`SourceMapFallbackTip`/`SafeZoneUnique`/`SafeZoneUniqueTip`/`SafeZoneScopeMapOverride`/`SafeZoneScopeGlobalDefault`/`SafeZoneScopeInherited`, `AbysmalOrderedWork.Zone.SafeZones.OpenManager`/`OpenManagerTip`/`InheritedState`/`InheritedStateTip`; dead keys `AbysmalOrderedWork.Zone.ApplyAll`/`ApplyAllTip` and `AbysmalOrderedWork.Zone.SafeZones.OwnFirstTip` removed (EN/ES/ES-LatAm parity). New pure tests `TestSafeZoneSourceMapSelection`, `TestSafeZoneLayeredOverrides`, `TestSafeZoneLegacyPawnListMigration`, `TestSafeZoneEditScope`, `TestSafeZoneSourceMapFallback` and `TestPawnZoneClipboardSnapshot`; `TestSafeZoneGuards` updated for uncontrollable eligibility; suite 270.
- Round 38 safe-zone switch as per-pawn default, explicit override and apply-to-all (`da46410`, suite 264): the scribed `safeZonesEnabled` setting (default off) becomes a global default rather than a flat master gate. Additive `PawnWorkOrder.safeZoneEnabledOverride` (`SafeZoneEnabledOverride` enum `Inherit` default / `On` / `Off`, `Scribe_Values` key `safeZoneEnabledOverride`, normalized by `SafeZoneRules.NormalizeEnabledOverride`) resolves the effective state through `SafeZoneRules.IsEnabled(globalDefault, pawnOverride)` — explicit `On`/`Off` wins, `Inherit` follows the global setting — so an explicit `On` works even when the global default is off and explicit choices persist across global toggles. `SafeZoneRules.ShouldResetOverrideForApplyToAll`/`SafeZoneService.ResetAllPawnOverrides`/`HasPawnOverrides` back the Zone Manager **Safe zones** additions: the global `Enable safe zones: On/Off` switch sits in the Add control area beside `Add (n/5)` (toggling writes the setting and notifies `SafeZoneTrigger.Manual`), and a two-phase **Apply to all pawns** row below (click arms `Confirm apply to all pawns` for 5 seconds; disabled with a tooltip when no pawn has an override; reports the reset count) resets overrides to `Inherit`; without it overrides are preserved. The General checkbox is now `Enable safe zones (global default)` with updated tooltip and notifies the service. The Details Zone module adds the per-pawn 3-state control `Inherit default` / `Enabled` / `Disabled` with tooltips showing the current global default. Service gating is per pawn: triggers are skipped with `disabled=true reason=global_default` only while the global is off and no pawn has an explicit `On` override, disabled pawns skip with `disabled`/`SafeZoneEvaluation.Disabled = true`, and `ZoneManagerMetrics.SafeZoneControlsHeight` reserves both control rows. New keys `SafeZonesDefaultLabel`/`SafeZonesApplyAll*` and `Zone.SafeZones.InheritDefault`/`Enabled`/`Disabled` (+ `*Tip`) in EN/ES/ES-LatAm. New pure tests `TestSafeZoneEnabledOverrideRules`, `TestSafeZoneOverridePersistence` and `TestSafeZoneApplyToAllRule`; suite 264.
- Round 37 safe-zone master switch, draft restore/reactivate, Food-first tie-break and remaining pickers (`5696f71`, suite 261): adds the scribed `safeZonesEnabled` switch default off (`AbysmalOrderedWorkSettings`, General → Safe zones checkbox and Zone Manager switch; its off skip logged `disabled=true reason=master_switch` until Round 38 reworked it into the per-pawn default), draft restore (`SafeZoneRules.ShouldRestoreForDraft`/`ShouldClearMemoryAfterRestore`/`ShouldReactivateAfterDraft`; a drafted pawn with a remembered area returns to it immediately keeping the memory, raises `SafeZoneChanged.Restored` and logs `draft_restore`; undraft re-evaluates/reactivates under a threat and logs `reactivate`), and the equal-score tie-break order `Food` then `Comfort` then list order (`SafeZoneRules.Select`; `TestSafeZoneComfortTieBreak` extended). Remaining pickers move onto the shared content-capped, draggable, non-resizable, no-default-selection standard with zebra/hover rows and preserved search: Work Control `WorkTypeComboWindow` (with the new `AbysmalOrderedWork.WorkControl.AnyTip` on the `Any` row), `Dialog_SkillFilter` (searchless toggle picker), `Dialog_PawnPicker`, `Dialog_AnchorSearch` (44 px rows) and `Dialog_EquipmentInventoryPicker` (def icon). `PresetDialogMetrics` adds row-height/gap overloads (`ListContentHeight`, `ListBodyHeight`, `PickerWindowHeight`, `PickerWindowSize`) and `UiPresetDialog.DrawPickerRow` gains an icon overload. New keys `AbysmalOrderedWork.WorkControl.AnyTip` and the switch keys in EN/ES/ES-LatAm. New pure tests `TestSafeZoneMasterSwitch`, `TestSafeZoneDraftRestoreRules` and `TestMigratedPickerMetrics`; suite 261.
- Round 36 picker standard everywhere, focus-scoped rename keys, safe-zone calm restore and comfort/food scoring (`cea3ac3`, `a490e1b`): every list picker now shares one model — `PresetDialogMetrics.PickerWindowHeight(itemCount, hasSearch, footerHeight, windowMargin)` (title header, body padding, optional search row, optional footer row, optional outer window margin plus the list capped at `MaxVisibleRows` 10), `PickerRowWidth(maxLabelWidth, rowActions)`, `PickerWindowSize(rowCount, rowWidth, hasSearch, footerHeight, windowMargin, screenWidth)` (min `MinWindowWidth`/`MinWindowHeight`, width capped by `MaxWindowWidthForScreen`, scrollbar gutter only above 10 rows) and `UiPresetDialog.DrawPickerRow` (zebra background, hover/selected border, ellipsized label + optional detail, right-aligned actions) — applied to `Dialog_WorkPreset`, `Dialog_FocusPreset`, `Dialog_SchedulePreset` (no search, `SaveRowHeight` footer in save mode), `Dialog_EquipmentSetLoad` (no search, `SaveRowHeight` footer), `Dialog_EquipmentSetPicker` (search) and `Dialog_ZonePicker` (`InitialSize` = `Max(MinWindowHeight, PickerWindowHeight(count, true, 0, WindowMargin))`); every list picker still opens with no default selection (`selectedIndex = -1`, hover/zebra/Up-Down/Enter only) and stays draggable, non-resizable, with scroll beyond 10 rows. `Dialog_EquipmentSetLoad` Enter now loads the selected set or opens the `New` name prompt when nothing is selected. Zone Manager inline rename accepts Enter/KeypadEnter and cancels Esc (or the vanilla Cancel key) only while the rename field owns focus (`PresetInlineEditKey`/`UiPresetDialog.InlineEditKey`/`CancelKeyCancelsInlineEdit`, `IsInlineRenameFocused`/`HandleInlineRenameShortcut`/`CancelInlineRename`/`ResolveInlineRenameArea`, tooltip `AbysmalOrderedWork.Zone.Manager.RenameKeysTip` EN/ES/ES-LatAm), and `UiSearchField.ShouldHandleCancel` yields Esc while another named control is focused. Safe-zone calm restore: the per-map falling edge of the threat state (`SafeZoneRules.IsCalmTransition`, per-map `MapThreatState`) becomes `SafeZoneTrigger.Calm` (= 8); before the first safe assignment the pawn's previous allowed area is remembered per map in the additive `PawnWorkOrder.safeZoneRestore` (`PawnSafeZoneMemory { mapUniqueId, hadArea, areaId, areaUniqueId, areaLabel, threatSeen }`, `LookMode.Deep`, normalized per map by `PolicyValidation.NormalizeSafeZoneMemories`), cleared on calm restore, neutralized to `hadArea = false` when the remembered area is deleted (`ZoneAssignmentService.ClearSafeZoneMemoryForArea`, mirroring vanilla `Area.Delete` → `NotifyEveryoneAreaRemoved` → `Notify_AreaRemoved`), resolved live-only by area id or unique load id (`ResolveRememberedArea`; missing → unrestricted via `SafeZoneRules.ResolveRestoreTarget`), and pruned on dead/destroyed pawns and removed maps; a record only restores once `threatSeen` was set, ineligible pawns keep their memory (`restore_ineligible`), and SafeZone logs add `threat_start`, assign `previous`/`remembered`, `calm`, `restore from/to` and `restored` in the summary. Scoring: `SafeZoneWeights.Comfort` default 15 (danger 40, temperature 25, environment 15, distance 20, comfort 15, clamped 0..100, total 115; the legacy four-component `WeightedScore` overload keeps the `BaseTotal` denominator), new setting `safeZoneComfortWeight` with a General → Safe zones slider, `SafeZoneRules.ComfortScore` = 0.30 × cells/120 + 0.25 × buildings/12 + 0.15 × items/24 + 0.20 × food/24 + 0.10 × beds/6 plus `FoodScore`, per-area content counts cached per threat snapshot from `area.TrueCount` and `map.listerThings.AllThings`, `EnemyInside` multiplies the score by 0.25 and makes `IsSafe` false, and `Select` tie-breaks equal scores (`ScoreTieEpsilon`) by higher comfort, then food, then list order; `SafeZoneApi` exposes `Comfort`/`Food`/`EnemyInside`/`AreaSize`/`BuildingCount`/`ItemCount`/`FoodCount`/`BedCount` on the rule context and `Restored` on the changed event. New keys `AbysmalOrderedWork.Zone.Manager.RenameKeysTip`, `AbysmalOrderedWork.Config.General.SafeZoneComfortWeight` and `SafeZoneComfortWeightTip` (EN/ES/ES-LatAm). New pure tests `TestPickerWindowMetrics`, `TestInlineRenameKeys`, `TestSafeZoneComfortScore`, `TestSafeZoneComfortTieBreak`, `TestSafeZoneCalmRestoreRules` and `TestSafeZoneEnemyInsideRules`; suite 258 tests.
- Round 35 zone create naming, delete dialog, rename focus, per-save safe names, strict threat gating and picker sizing (`068229a`, `e5097ab`): Zone Manager create with empty search text keeps `New` enabled and creates the next free vanilla-style `Area N` scanning the current map's allowed-area labels (`ZonePolicyRules.CanCreateZoneArea`/`NextDefaultAreaName`, `ZoneAssignmentService.DefaultAreaName`), while entered text still creates that name when it is free on the current map and the `New` tooltip explains both paths. `Dialog_ZoneDeleteConfirm` keeps the reassign selector visible but disabled when no pawn uses the zone (`ZonePolicyRules.CanReassignOnDelete`, `AbysmalOrderedWork.Zone.ReassignDisabledTip`). Starting an inline rename focuses the text field immediately (`GUI.SetNextControlName`/`GUI.FocusControl` with a pending-focus flag). Safe-zone names now live in the save's `AbysmalOrderedWorkGameComponent` (`safeZoneNames`/`safeZoneNamesInitialized`, scribed): `SafeZoneStore` reads and writes only that component, and the legacy shared `Config/AbysmalOrderedWork/safe-zones.json` (schema 1/2/3) is read-only and copied into the current save once via `EnsureInitialized`/`SafeZoneRules.ResolveSavedNames`, so saves no longer share the list; per-pawn `Own` names are unchanged. Threat gating fix: `BuildThreatPoints` counts only live hostile enemy pawns and manhunter pawns (`SafeZoneRules.IsRealThreat`) instead of every map fire and non-pawn colony-hostile attack target, `HandleTrigger` invalidates the per-map snapshot on every trigger, `SafeZoneRules.IsThreatSnapshotFresh` enforces TTL/tick freshness, explicit apply forces a rebuild, and SafeZone logs add trigger/threat counts/cache age/weights/candidate scores/decision inputs plus an extended per-trigger summary. `Dialog_ZonePicker` uses `PresetDialogMetrics.PickerWindowWidth` 420 and `PickerWindowHeight(itemCount)` (title/search chrome plus up to 10 rows, fixed height with scroll beyond) with `resizeable = false`, `draggable = true`; `Dialog_EquipmentUnsaved` is now draggable (other `UiPresetDialog` dialogs already were). New key `AbysmalOrderedWork.Zone.ReassignDisabledTip` and reworded `NewTip`/`Empty`/`SafeZonesTip`/`SafeZoneAddTip`/`SafeZoneDragTip` (EN/ES/ES-LatAm). New pure tests `TestZoneDefaultAreaName`, `TestZoneCreateAvailability`, `TestZoneDeleteReassignState`, `TestSafeZonePerSaveMigration`, `TestSafeZoneThreatRules`, `TestZonePickerWindowHeight`; suite 252 tests.
- Round 34 zone identity via live map areas, safe zones by logical name, picker and zone paint polish (`e58b82c`, `f06e2cb`): zones are now the map's own RimWorld areas. `ZonePolicyRules.BuildZoneList` builds the Zone Manager list live from Home and player `Area_Allowed` only (technical vanilla areas still excluded); global definitions no longer drive, hide or block areas (fixes forgotten `Area 2`/`Area 3`). Duplicate names are checked only within the current map (`ZonePolicyRules.IsAreaLabelAvailable`, new `ZoneAssignmentService.TryCreateZoneArea`/`RenameArea`/`IsAreaLabelAvailable`, `ZoneRenameFailure`/`ZoneCreateFailure`), so the same zone name is allowed on different maps; rename/color/delete act on the actual `Area` (`SetLabel`/`SetAreaColor`/`DeleteAreaSafe`, no definition writes). Colors are always read live from `area.Color` in the Zone Manager rows, the Work Control zone cell and the picker, and `Dialog_ZoneColorPicker` starts from the live color and writes `Area_Allowed.SetColor` directly (bidirectional with vanilla); `ZoneDefinitionStore` is retired to a read-only legacy cache that only feeds `LegacyKeyToNameMap()` for migration (`Save`/`Delete` removed). Safe zones are stored as one global ordered list of logical zone NAMES (up to 5) in `SafeZoneStore` schema 3 (`safe-zones.json`, `names[]`), replacing schema 2 per-map lists; schema 1/2 files and per-pawn Own lists migrate to names through `SafeZoneRules.MigrateLegacyNames`/`MigrateMapLists` with the legacy key→label map, names normalize trimmed/deduped/capped with `Home` canonical (`NormalizeNames`, `ContainsName`, `ToggleName`, `RenameName`), resolve on the current map by trimmed case-insensitive area label (`MatchesAreaName`, `ZoneAssignmentService.ResolveSafeZoneArea`), unset resolves to `[Home]` and explicit empty stays empty; a zone missing on the current map shows a red border plus the `SafeZoneStateMissingZone` tooltip naming it (`ResolveEntryState` returns `Ok`/`MissingZone`/`NoSpace`). Per-pawn `safeZoneKeys` now hold names under policy schema 5 (`CurrentPolicySchemaVersion`, `PolicyValidation.NormalizeSafeZoneNames`). Safe-zone rows in the Zone Manager and the Details Own list reorder through the shared `UiDragState`/`UiDragGhost` body-gap ghost with the dragged label and tooltip (`UiDragState("safe-zone")`/`"pawn-safe-zone"`), with `UiDragState.DragThreshold` (4 px) shared by `UiDragList`; right-click/double-click remove kept. `Dialog_ZonePicker` opens with no selection (`ZonePolicyRules.ZonePickerSelection` clears on open and after a search change instead of falling back to the first row), draws zebra rows (`UiZebra.Draw`), assigns on click/double-click/Enter, previews the hovered/keyboard-selected area's cells on the map while open (`Area.MarkForDraw`, cleared when unhovered and in `PostClose`) and rewords `Zone.Picker.RowTip` (`{0} — click, double-click or press Enter to assign.`). Work Control zone paint plays `SoundDefOf.Designate_ZoneAdd_AllowedArea` once per paint gesture and once per bulk `Apply to all` assignment (`SoundDefHelper.NullOrUndefined` safe no-op fallback), draws a floating zone ghost with `WorkControl.ZonePaintTip` near the cursor (`WorkControlRows.DrawHeldCard`, `UiDragGhost.DrawFloating`), and `MainTabWindow_WorkControl.DoWindowContents` polls `WorkControlInteraction.PollReleasedDrags` every frame so an outside release clears the paint payload (`UiDragState.CancelIfReleased` → `ResetZonePaintPayload`); dead picker plumbing removed. New key `AbysmalOrderedWork.WorkControl.ZonePaintTip` (EN/ES/ES-LatAm). New/updated pure tests `TestZoneLegacyBindingLabel`, `TestZoneAreaList`, `TestZoneAreaLabelRules`, `TestZoneColorSourceLive`, `TestSafeZoneNameResolution`, `TestSafeZoneRenameName`, `TestZonePickerSelection` (plus updated `TestZoneDefinitionKeyAndColor`, `TestSafeZoneEffectiveList`, `TestSafeZoneKeyNormalization`, `TestSafeZoneMapStorage`, `TestSafeZoneHomeDefault`, `TestSafeZoneEntryState`, `TestSafeZoneToggle`); suite 246 tests.
- Round 33 Work Control zone paint + scrollable picker (`60c22ed`): the Work Control zone column is paintable — pressing a pawn's zone cell and dragging across rows applies that source zone to every traversed pawn (vanilla-like), while a plain click without drag opens the picker on release. `WorkControlInteraction` tracks `zonePaintDrag`, the source pawn/map/area, start/last row and painted-row set; `UpdateZonePaint` drives it from the column's local mouse coordinates before rows draw, plain click opens `OpenZoneMenu` only when the release row equals the start row, and release outside, map switch and conflicting card/palette drags clear the paint state (`zonePaintDrag.IsAny` participates in `IsAnyDragging`). Pure `WorkControlZoneColumnMetrics` adds `PaintDragThreshold` 4, `PaintRowAt` (whole-row band including gaps, clamped to rows) and `TraversedRows` (inclusive forward/reverse traversal of skipped rows). New scrollable searchable `Dialog_ZonePicker` (`Source/UI/Dialogs/Dialog_ZonePicker.cs`, 420x460 resizable/draggable with `UiPresetDialog.DrawFrame`/`HandleListKeys`/`TryConsumeConfirm`/`DrawEmptyState`, `UiSearchField`, `UiScrollPane` with its own owner token, swatch/label/ellipsis/tooltip hover-selected rows, initial selection of the current area, click/Enter assign, Up/Down and Esc) replaces the vanilla FloatMenus for both the per-pawn cell picker (`OpenZoneMenu(pawn, map, current)`) and the header `Apply to all` (`OpenApplyAllZoneMenu`). `ZonePolicyRules.ZonePickerMatches` matches trimmed label or logical key case-insensitively (empty query matches all). Keys added in EN/ES/ES-LatAm: `AbysmalOrderedWork.Zone.Picker.Title`, `ApplyAllTitle`, `SearchTip`, `RowTip`; `AbysmalOrderedWork.WorkControl.ZoneCellTip` now mentions drag-painting. New pure tests `TestWorkControlZonePaintRowHit`, `TestWorkControlZonePaintTraversal` and `TestZonePickerSearch`; suite 241 tests.
- Round 32 zone permissions, preview/interactions, camera wheel, safe-zone fixes (`9da7fc4`): `ZonePolicyRules.CanRenameZone`/`CanDeleteZone`/`CanColorZone` allow only `ZoneAreaKind.Allowed` (Home cannot be renamed, deleted or colored) while new `CanUseAreaActions` allows both Allowed and Home for expand/reduce/invert; `ZoneListEntry.Kind` is filled by `MergeZoneList` (`NormalizeAreaKind`); Home expand/reduce selects vanilla `Designator_AreaHomeExpand`/`Designator_AreaHomeClear` and `Invert` works on Home and allowed areas; `DeleteAreaSafe` requires `Area_Allowed`. New `IsZoneEmpty` marks red only an existing area on this map with zero cells; definitions without an area on the current map are omitted from the merged list per map. Zone Manager now previews the selected and hovered zone cells on the map (`Area.MarkForDraw`), opens a right-click FloatMenu with every applicable action plus `Make safe zone`/`Remove safe zone` and `Assign to all pawns in map`, and toggles safe-zone membership on row double-click (safe-zone rows remove on right-click or double-click too); parent window drag capture is disabled while dragging/hovering safe-zone rows (`blockWindowDrag`, `draggable = !blockWindowDrag`), and safe-zone row borders are default when the zone resolves to an area on this map and red `UiColors.SafeZoneInvalid` only when no area is assigned on this map (`UiColors.SafeZoneOk` blue removed). Camera mouse-wheel zoom works while `Dialog_EquipmentEditor` and `Dialog_WorkControlDetails` are open (`preventCameraMotion` and `focusWhenOpened` false). Safe-zone assignment bug root cause: `SafeZoneRules.ShouldAssign` returned `!currentSafe` without requiring a threat need for a matched unsafe current zone; it now requires a genuine threat need (`!hasThreatNeed` returns false for every case) while explicit `SafeZoneApi.ApplySafeZone` still applies; `SafeZoneService.IsEligiblePawn` skips downed pawns (drafted/mental/ineligible were already skipped). Added `SafeZoneRules.ContainsKey`/`ToggleEntry` (max 5), the dedicated `AbysmalOrderedWorkLogCategory.SafeZone` bit (128, included in `All`) with General → Diagnostics checkbox `AbysmalOrderedWork.Config.General.LogSafeZone`, and SafeZoneService logging of trigger/evaluate/assign/skip reasons (trigger, pawn, current/target, selection/score/fallback/threat flags and eligibility state) plus a per-trigger summary. Keys added/reworded: `AbysmalOrderedWork.Zone.Manager.RowActionsTip`, `MakeSafeZone`, `RemoveSafeZone`, `AssignAll`, `AbysmalOrderedWork.Config.General.LogSafeZone`, `Zone.OnlyAllowedTip`, `Zone.Manager.InvertTip`, `SafeZoneStateTip`, `SafeZoneDragTip`. New pure tests `TestZonePermissions`, `TestZoneEmptyState`, `TestSafeZoneToggle`, `TestSafeZoneLogCategory`; `TestZoneListMerge` and `TestSafeZoneAssignmentDecision` updated; suite 241 tests (the intermediate 239 README count was corrected in `60c22ed`).
- Round 31 zones/fixes (`425ef4a`): zone lists/assignable areas now include only Home and player allowed areas (`Area_Allowed` incl. vanilla `Area 1`, promoted to a global definition on rename/color/safe-zone add via `EnsureDefinitionForArea`); technical vanilla areas (`BuildRoof`, `NoRoof`, `SnowOrSandClear`, `PollutionClear`, etc.) are excluded from the list and never assignable to pawns or safe zones (optional separate view deferred). `ZoneAreaKind`/`ZoneAreaInfo.Kind` + `ZonePolicyRules.IsImportantArea` filter `MergeZoneList`; `DescribeMapAreas`/`CollectMapAreas`/`AssignableAreas` follow the same restriction. Safe zones default to `[Home]` for maps without a stored list (`SafeZoneRules.HomeKey`/`IsHomeKey`/`DefaultMapEntries`/`EffectiveMapEntries`, `SafeZoneStore.CopyEffectiveEntriesForMap`), explicit stored empty lists stay empty (`HasStoredMapList`/`WithMapEntries` preserve them), and Home is addable/resolvable to the map's `Area_Home` (`ResolveSafeZoneArea`, `SafeZoneCandidates`). Zone Manager and Details safe-zone rows are label-only (no per-row picker/remove/up/down buttons): left-drag reorder, right-click remove, `Add (n/5)` kept; Zone Manager cache refreshes on map switch/store version changes (`EnsureSafeZoneEntries`). Expand/Reduce are enabled for allowed areas on the current map (`CanUseAreaActions`, reference or `uniqueID`) and activate via the public `Designator_AreaAllowed.selectedArea` field with selection verification; Invert also checks the current map by `uniqueID`. Work Control zone column defaults ON (`ZonePolicyRules.DefaultWorkControlZoneColumn` true, `workControlZoneColumnVersion` + `ResolveWorkControlZoneColumn` migrate older configs to on while preserving explicit off). Removed dead zone helpers/aliases (`ZoneAssignmentService` `selectedAreaField` reflection/`DefaultZoneColorForNewDefinition`/`SuggestZoneName`; `SafeZoneStore` `Load`/`CopyEntriesForMap`/`InvalidateCache`/`Save`; `ZoneDefinitionStore` `Version`/`DirectoryPath`/`PathFor`/`LoadAll`/`TryLoadByKey`; `ZoneManagerMetrics.SafeZoneRowButtonWidth`) and 23 unused localization keys from all three Languages files: `Config.General.CoreSection`, `Config.Rules.Section`, `Config.Profiles.Active`, `Config.Order.*` (`Delete`, `DeleteSplit`, `NoActive`, `NoModified`, `NoPending`, `ResetApplied`, `ResetInfo`, `ResetPending`, `Restore`, `RestoreButton`, `Restored`, `SplitDeleted`), `Config.SplitMeta.Info`/`DefName`/`Save`/`Saved`, and `Config.SplitMerge.OrderNoReference`/`RevertMerge`/`RevertOrder`/`RevertSplit` (EN/ES/ES-LatAm parity). New pure tests `TestZoneTechnicalFilter`, `TestWorkControlZoneColumnDefault`, `TestSafeZoneHomeDefault`; suite 234 tests.
- Round 30 Work Control quick zone column (`faa9b88`; initially hidden-by-default, default changed ON in Round 31): per-pawn zone column behind the scribed `AbysmalOrderedWorkSettings.workControlZoneColumn` setting (default false at introduction), with the General → Work Control checkbox `Show Work Control zone column` and a top-bar `Zone column` toggle. Pure `WorkControlZoneColumnMetrics` (`ColumnWidth` 128, `CellHeight` 30, `SwatchSize` 16, `ColumnExtent`/`LaneX`/`CellY`/`RowVisible`/`LabelWidth`/`CellAt`) and `ZonePolicyRules.ZoneColumnCell`/`UnrestrictedCell`/`ColumnCell`/`ColumnCellForArea` drive the column; each cell draws a swatch, ellipsized label and `ZoneCellTip` tooltip and opens `WorkControlInteraction.OpenZoneMenu` (Unrestricted plus `ZoneAssignmentService.AssignableAreas` of the current map) assigning through `ZoneAssignmentService.AssignPawn` (binding plus live restriction). The 104 px header button `Apply to all` opens `OpenApplyAllZoneMenu`, which applies the choice to every colonist of the current map via `ZoneAssignmentService.ApplyToAllPawnsInMap`. The column draws in its own clipped `GUI.BeginGroup`, so cell clicks never conflict with row select or card drag, and its extent is 0 while hidden. New pure tests `TestWorkControlZoneColumnMetrics` and `TestZoneColumnCell`; suite 231 tests.
- Round 29 safe zones + Work Control empty state (`bc9dcd4`): `SafeZoneStore` moves to schema 2 with `Maps[] { MapName, Entries[] }` — up to 5 trimmed, case-insensitive, deduped entries per map name, `Enabled` forced true, other map names never inheriting entries and a legacy schema-1 list migrating only to `Find.CurrentMap` (`SafeZoneRules.NormalizeMapLists`/`EntriesForMap`/`WithMapEntries`/`NormalizeMapName`). `SafeZoneRules.ResolveEntryState` (`Ok`/`MissingZone`/`MissingArea`/`NoSpace`) and `ShouldAssign` (safe current zone is a no-op, unsafe current zone falls back, no current match requires a real threat need via `SafeZoneService.ThreatPresent`) stop assignments without a trigger cause. The Zone Manager safe-zone section is per map name, sizes dynamically (`ZoneManagerMetrics.SafeZoneSectionHeightFor`), and its hover-only rows drop the checkbox and ↑/↓ buttons for a `▾` picker next to the name, left-drag reorder (`UiDragState("safe-zone")`), right-click remove and blue `UiColors.SafeZoneOk`/red `UiColors.SafeZoneInvalid` state borders with explanatory tooltips. Work Control keeps its title, palette, search row and top-bar actions with zero free colonists and shows the empty message only in the colonist list. New pure tests `TestSafeZoneMapStorage`, `TestSafeZoneEntryState`, `TestSafeZoneAssignmentDecision`, `TestSafeZoneSelectionStableAfterSwitch`; suite 229 tests.
- Round 29 Zone Manager refinement (`814a511`): smaller resizable, draggable, non-modal window (`ZoneManagerMetrics`: default 560x540, minimum 460x420, `absorbInputAroundWindow`/`forcePause`/`preventCameraMotion`/`focusWhenOpened` off so camera and time keys work, `PreOpen` clears focus and sets the vanilla resizer minimum size, Esc cancels the designator instead of the window while minimized), 28 px rows with a 6 px gap, 18 px swatches, 24 px inline rename fields and six actions in one row when wide or two rows of three when narrow. The list merges global definitions with every map area (`ZoneAssignmentService.DescribeMapAreas`/`CollectMapAreas` = `areaManager.AllAreas` plus Home/BuildRoof/NoRoof/SnowOrSandClear/PollutionClear fallbacks, `ZonePolicyRules.MergeZoneList` appending unmatched areas as `area:<uniqueLoadId|areaId>` sorted), adds a cell-count tooltip and a red `UiColors.ConfirmDanger` border for missing areas, and replaces the palette FloatMenu with the vanilla `Dialog_ColorPickerBase` subclass `Dialog_ZoneColorPicker` (HSV wheel plus the 8-color palette) reachable from `Color` and from clicking the row swatch (`SetZoneColor` or `SetAreaColor`). `Expand`/`Reduce` minimize the window to a 440x96 status bar, pool the designator by reference and restore the saved rect when it ends; `Invert` keeps the window open and refreshes area data. New pure tests `TestZoneListMerge`, `TestZoneColorFormat`, `TestZoneManagerMetrics`; suite 225 tests.
- Zone Manager Phase A (`e71c2cb`): global zone management moved out of the pawn Details Schedule tab into the dedicated `Dialog_ZoneManager` window (`Source/UI/Dialogs/Dialog_ZoneManager.cs`, opened by the Work Control top-bar **Zones** button next to Equipment and by the fourth **Zones** action button in the Details Equipment tab), with a map selector, search box whose text doubles as the new-zone name (`New` enabled only when no exact match exists), searchable zone list (color swatch, ellipsized label/tooltip, used-by pawn count, hover/selected; clicking only selects and never assigns a pawn), inline rename, an 8-color palette menu, safe delete through `Dialog_ZoneDeleteConfirm` with affected-pawn reassignment, and `Expand`/`Reduce` (vanilla `Designator_AreaAllowedExpand`/`Designator_AreaAllowedClear` with `Designator_AreaAllowed.selectedArea`) plus `Invert` (`Area_Allowed.Invert()`, no vanilla designator). Global zone definitions are stored as logical keys (`Source/Config/ZoneDefinitionStore.cs`, `Config/AbysmalOrderedWork/zones/<key>.json`, `ZoneDefinition { Key, Label, ColorHex }`, 250-tick cache) resolved per map to an `Area_Allowed` (`ZoneAssignmentService.ResolveZoneArea`), and `PawnZoneBinding` gains the additive `zoneKey` field. The Details Zone module is now pawn-only: map selector, per-pawn zone selector (right-click clears the restriction; the `Unrestricted` button is gone), `Apply to all pawns in map` and the missing-area warning. Module titles across the Schedule and Equipment/Apparel tabs use `WorkPanel.DrawBoldRowText`. New pure tests `TestZoneDefinitionKeyAndColor`, `TestZoneDefinitionResolution` and `TestZoneKeyMatching`; suite is 213 tests.
- Preset dialog widening (`f13adff`): `PresetDialogMetrics.MinWindowWidth` 414 (was 360) and `MaxWindowWidth` 720 (was 620) widen preset dialogs ~15%, `LabelColumnWidth` rises to 96 (was 84) and new `LabelRightPadding` 8 is added to row and prompt width math so saved-item labels keep a right margin before the ellipsis; `PromptWindowSize` gains a 600 px default max width (capped by the screen width). Existing `TestPresetDialogWindowMetrics` assertions updated; suite remains 210 tests.
- Zone Phase 1 (`a61f614`): the Zone module inside the Schedule tab is now two aligned panels — LEFT **Map zones** (map selector, search box, color swatch/ellipsized label/tooltip/used-by pawn count rows with hover and selected border, `New` allowed-zone creation via `TryMakeNewAllowed`/`CanMakeNewAllowed`/`SetLabel`, `Rename` and safe `Delete` for allowed zones) and RIGHT **Assignment** (selected pawn's current zone selector, `Unrestricted`, one-shot `Apply to all pawns in map` bulk button and the missing-area warning). Safe delete opens a confirmation listing affected pawns and reassigning them to `Unrestricted` or another zone before the area is removed; bindings and live restrictions are cleared/reassigned with no dangling references. Added Core `Source/AbysmalOrderedWork.Core/ZonePolicyRules.cs` (`ZoneTarget`/`ZoneBinding`/upsert/effective target/bulk/used-by/affected pawns/reassignment) and Services `Source/Services/ZoneAssignmentService.cs`; new EN/ES/ES-LatAm zone keys and removed the old `Common.ManageZones`, `Zone.Title`/`Zone.Info`/`Zone.ManagerInfo`/`Zone.ManageTip` keys. New pure tests `TestZoneTargetMatching`, `TestZoneBindingUpsert`, `TestZoneBindingResolution`, `TestZoneBulkAssignment`, `TestZoneUsageCounts`, `TestZoneAffectedPawns` and `TestZoneDeleteReassignment`; suite is 210 tests. Automatic safe-zone assignment remains a Phase 2 design proposal in `odd/tasks/safe-zone-assigner.md` (global default + per-pawn inherit/own override, up to 5 zones, weights danger 40/temperature 25/environment 15/distance 20, event + periodic ~250-tick cached triggers, draft skip, AAAA-like behavior without code copied).
- Scheduler/work tab round 26 (`dda4fa7`): the Focus header keeps only one priority-slots label, `available/columns available slots` (`AbysmalOrderedWork.ScheduleFocus.AvailableSlots`, format `{0}/{1} available slots`, EN/ES/ES-LatAm; the separate `used/columns` counter is gone, `PrioritySlotsTip` unchanged). The Schedule hours module draws its title, `Load`, `Save` (64 px each) and the assignment brush (96..240 px) on one title row through `ScheduleTabMetrics.HoursTitleRow` returning `ScheduleHoursTitleSlots` (title yields first, brush drops before buttons, buttons disappear on a tiny row); the hours module height drops from 164 to 136 px. The Work types **Cannot** (Incapacities) section height is now dynamic via `WorkPanelMetrics.UnableSectionHeight(count)` (`MaxUnableVisibleRows` 5, `UnableRowHeight` 24): 0 when empty, title band plus up to 5 rows, capped to the body height and scrolling beyond 5 rows instead of taking a fixed 30% share. The detail window derives its size from `ScheduleTabMetrics`: `DefaultWindowWidth` 1100, `DefaultWindowHeight` 692, `MinWindowWidth` 940, `MinWindowHeight` 560, with `WindowMargin` 18, `HeaderChrome` 92, `WindowChromeWidth` 60, `WindowChromeHeight` 148, `DefaultContentHeight` 544, `MinContentHeight` 860x524, and the pure `WindowContentWidth`/`WindowContentHeight`/`WindowViewportWidth`/`WindowViewportHeight` helpers; the window stays resizable and draggable. New pure tests `TestScheduleHoursTitleRow` and `TestWorkPanelUnableSectionHeight` (suite 199).
- Preset dialogs standardization (`48bf8d8`): new shared `Source/UI/Layout/UiPresetDialog.cs` with pure `PresetDialogMetrics` (compact measured window 360..620 px wide, min height 150, 32 px rows with 4 px gaps, 10 px body padding, 10 visible rows, 78/62 px row action widths, 92 px primary/footer buttons, 18 px window margin, 16 px screen margin, 20 px scrollbar gutter, 60 px confirm bar) and `PresetDialogSelection` (clamp, move, double-click activation). `UiPresetDialog` provides `DrawFrame` (title on the plain window background with the gray panel body below so the close X is never covered), `DrawSaveRow`/`DrawNameField`, `DrawRow` (label card with hover/selected state, ellipsis + tooltip, compact right-aligned actions, single click select and double click activate), `DrawActionRow` (right-aligned, shrinks proportionally when squeezed), `DrawConfirmBar`, `DrawEmptyState`, `DrawMessage`, `TryConsumeConfirm` (Enter/KeypadEnter) and `HandleListKeys` (Up/Down); Esc closes through each dialog's `closeOnCancel`. Migrated `Dialog_WorkPreset`, `Dialog_FocusPreset`, `Dialog_SchedulePreset`, `Dialog_EquipmentSetLoad`, `Dialog_EquipmentSetName`, `Dialog_EquipmentSetPicker`, `Dialog_EquipmentUnsaved`, `ProfilesPanel` and the `WorkOrderRulesPanel`/`OrderEditorPanel` action rows. Added shared row hints, delete-confirm name format, empty states and `Assign`/`NewSetNameTip`/`Profiles.Active` keys, reworded `SelectSetHint`/`AssignSetHint`, and removed dead `AbysmalOrderedWork.Presets.DeleteConfirm` (EN/ES/ES-LatAm parity). New pure tests `TestPresetDialogWindowMetrics`, `TestPresetDialogRowLayout`, `TestPresetDialogActionRow` and `TestPresetDialogSelection`; suite is 203 tests.
- Scheduler/work tab round 25 (`4fbd89b`): the shared add-worktype/Focus picker is ~30% narrower — `AddTypeRowLayout.MinWindowWidth` 340 / `MaxWindowWidth` 630 (was 460/900), `MaxWindowWidthForScreen` caps to the screen minus `ScreenMargin` 16 px on each side, the scrollbar gutter (`WorkGridScrollView.Thickness`) is reserved only when more than 12 rows can overflow, and labels still elide only at the width cap (`ContentWidth`/`TextWidth`/`IconX`). The Focus `Add work` button (`ScheduleFocus.AddWork`, EN/ES/ES-LatAm) is the first actions-column button in place of the 64 px `Add` button in the Priorities header; the actions column's six full-width `UiSpacing.ControlHeight` buttons fit the 212 px Focus module (`FocusContentHeight(6, 6)`), and the priority-slots counter reads `used/columns · N available slots` (`ScheduleFocus.AvailableSlots`, EN/ES/ES-LatAm). Source split with no behavior change: `WorkPanel.WorkTypes.cs` into `.Layout.cs` (`AddTypeRowLayout`) and `.Picker.cs` (`WorkPanelAddTypeWindow`), `Dialog_WorkControlDetails.Focus.cs` into `.Rows.cs` (priority/remaining rows and tooltips); removed the single-argument `ScheduleVisuals.ShortLabel(TimeAssignmentDef)` overload and unused usings, and kept `HourFocusStack.PaintPriority` for the pure tests. Suite remains 197 tests.
- Scheduler/work tab round 24 (`1cd8bf8`): real ellipsis fitting — RimWorld `Text.ClampTextWithEllipsis` keeps a label only when the rect is at least 13 px wider than the measured text, so the new `UiSpacing.EllipsisSlack` (13), `UiSpacing.EllipsisPadding` (1) and `UiSpacing.FitLabelWidth(measuredWidth, maxWidth)` size measured titles, module headers, the Schedule hour label gutter, index/level/number columns and the Focus header; labels elide only when they genuinely run out of space. The add-worktype/Focus picker measures its real content row (`AddTypeRowLayout.ContentWidth`), clamps its width to 460..900 with the cap limited by the available screen width (`MaxWindowWidthForScreen`, 16 px margin), gives the label the whole text area left of the passion icon (`TextWidth`/`IconX`) and sizes its height to the visible 28 px rows so a short list has no forced scrollbar. Scheduler: removed the Focus WorkType brush button and its left-click paint path (priorities are added with the `Add` picker, drag-reordered and right-click erased; the scheduler hour assignment brush stays), moved the explanatory text into tooltips on the `Schedule`/`Focus` titles (inline `Schedule.PaintHint` label and `ScheduleFocus.InfoShort` description removed), spaced the Focus hour arrows and `HH:00` label with `UiSpacing.Pad`, numbered the Focus priorities `1..N` (`FocusRowNumbers.Priority`), replaced the `Copy hour`/`Paste hour` buttons with one `Clipboard` button opening a FloatMenu (`ScheduleFocus.Clipboard`/`ClipboardTip`), moved the `used/columns` priority-slots counter into the freed Focus header space at normal row text size, reordered the Remaining rows Work-tab style (number continuing the priority list, full-width name, passion icon, skill level only with the skill name removed, richer tooltip listing position, level with skill label, passion, all relevant skills and WorkGivers), removed the Schedule area inline text and the `ScheduleFocus.BrushTip` key, and moved the Schedule tab panel sizes into the pure `ScheduleTabMetrics` pixel constants (hours 164, Focus 212, Zone minimum 160 with 148 content, gap 8, minimum content 860x552), which the default 1100x720 window fits without scrolling; the Schedule hours label gutter is measured with the ellipsis slack and clamped to 40-120 px and the brush swatch grows up to 240 px. Work tab: work list rows always draw the WorkType-tinted border (`WorkTypeColorRules.CardStyle`) over the `CardFill` background, the active WorkType state rides that border color (`UiColors.ActiveState`) instead of a left green strip, and selection raises the border thickness to 2 px while keeping the state color (`state+selected`); the row number and skill level columns are measured with the ellipsis slack so two-digit values are not elided. New pure tests `TestAddTypeWindowContentRow`, `TestEllipsisSlackFitting`, `TestFocusRowNumbers`, `TestScheduleTabMetrics` and `TestUiBorderStateSelection`; suite is 197 tests.
- Scheduler round 22 (`71e3bc1`): the add-worktype popup (also the Focus priority picker, `WorkPanelAddTypeWindow`) measures its width from the widest row label in the small font via `AddTypeRowLayout.WindowWidth` (min 460 / max 760, 28 px rows, 12 visible rows) and keeps the title bar on the normal window background so the gray `UiColors.PanelBody` fill starts below it and the vanilla close X is never covered. The Schedule tab mosaic now gives each module its own `UiPanel` background: Schedule hours on top, Priorities and Remaining as separate bottom panels (`UiFlex.Columns` 1.35:1). Priorities show only filled rows plus a small `used/columns` counter with the `PrioritySlotsTip` tooltip; the Focus header draws the hour arrows with the `HH:00` label between them and the `InfoShort` description (`Info` tooltip, also on the Focus hour label); the Schedule hours title is measured/flexible with a measured 40-80 px label gutter and flexible hour width; Remaining rows show passion icon, skill level, skill name and WorkType name with a WorkType + WorkGivers tooltip. Work Control cards, palette chips, Work Panel rows and Focus rows use the translucent `WorkTypeColorRules.CardFill` (alpha 0.28, 0.55 while lifted) instead of a left accent strip; the Focus actions column gains `Clear hour` (same as right-click erase, `ClearHourTip`). Suite is 189 tests; a future global WorkType color tool is tracked in `odd/tasks/worktype-color-tool.md`.
- Work tab round 23 (`9077a1b`): removed the redundant top `Work`/`Trabajo` title band (`WorkPanelRects.Header`); the three modules are `UiPanel` frames with bold titles and descriptive tooltips (`Work.TypesTip`, `Work.GiversTitleTip`, `Work.CannotTip`, `Skills.TitleTip`, `Stats.BaseTip`, `Stats.SpecializedTip`), and `Load`/`Save`/`Clipboard` moved inside the Work types module header and toolbar (`WorkPanelMetrics.WorkTypesHeader`, `Work.LoadTip`/`Work.SaveTip`). New pure layout rules in `WorkPanelMetrics` cover column widths/bounds, header slots, stacked heights and section splits; module padding/framing is aligned on `UiPanel`/`UiSpacing`; suite is 192 tests.
- Scheduler round 21: the pawn Details **Schedule** tab is now a mosaic of three `UiPanel` modules with their own background, padding/margin and scroll — **Schedule hours**, **Priority/Focus** and **Zone** — and the separate **Zone** tab is removed (tabs: Work / Schedule / Equipment when enabled; Zone 2-panel unification still pending). The Focus module uses priorities | remaining | actions columns: priority rows are drag-reorderable (`HourFocusStack.MovePriority`/`AddPriority`), the `Add` button opens the searchable `WorkPanelAddTypeWindow` picker (search text, tooltip, skill name+level, passion), remaining rows show skill name+level, passion and WorkType color, the small preview-of-result (`Visible`) strip is removed, and `Clear all` is a two-phase confirm (`Confirm clear all` within 5 seconds). The Work tab add-worktype popup gained a search box with a `No matches` state. The current hour is rendered as vertical edge bars colored by the pure 24h gradient `ScheduleRules.HourColor`/`ScheduleHourColor` (night blue/violet → orange/yellow → night blue/violet), replacing the semi-transparent hour overlay and the `?` hint sign. Removed `DetailTab.Zone` wiring and keys `AbysmalOrderedWork.ScheduleFocus.LevelShort`/`Visible`; added EN/ES/ES-LatAm picker/confirm keys (`Priorities`, `AddTip`, `PickWorkType`, `PriorityFull`, `ConfirmClearAll`, `ClearAllTip`, `ConfirmClearAllTip`) and `AbysmalOrderedWork.WorkTypes.SearchTip`; suite is 188 tests.
- Scheduler focus (T2 S3-S4): the Focus section is laid out horizontally like the Work Type grid — N priority columns side by side plus a remaining area listing the works done after the prioritized N — with the General setting `Focus priority columns` (`focusPriorityColumns`, default 3, range 1..8, clamped on load; EN/ES/ES-LatAm). Focus storage cap rises to 8 (`HourFocusStack.MaxFocus`), while `HourFocusStack.NormalizeFocus(focus, N)`, the runtime `HourFocusService` overlay and `WorkFocusPreset` clamp applied focus to the configured N so reducing N ignores overflow without deleting stored entries. Painting/erasing a priority cell writes the hour override immediately (no apply button) and never touches the colonist's vanilla work list; new pure rules `ClampPriorityColumns`, `PriorityColumns`, `OverflowFocus`, `RemainingWorks`, `PaintPriority` and `ErasePriority`. The paint/erase drag gesture and brush palette are now shared through `UiPaintGesture`/`UiPaintPalette` (`Source/UI/Layout/UiPaintBrush.cs`), used by the scheduler hour grid and the Focus priority cells (left paints, right erases, outside-release cleanup via `UiDragState`). Removed dead focus keys and added EN/ES/ES-LatAm `ScheduleFocus.PaintHint`/`Remaining`/`Overflow`/`OverflowTip`/`BrushTip`/`CellTip`/`CellEmptyTip`; suite is 185 tests.
- Work Panel (Details → Work tab) work list: hover border, selected state, clicking the selected WorkType again deselects, right-click removes it (removing a non-selected work keeps the selection; removing the selected work deselects it), adding a WorkType selects it, and rows keep the shared `UiDragList` body gap/line destination and floating row preview; truncated titles/rows are ellipsized with tooltips. Opening the panel selects nothing (pasting a clipboard order or applying a preset also clears the selection and hover; `Recom.` selects the first recommended WorkType). Specialized stats follow the hovered work row and stay fixed once a WorkType is selected; a single `Deselect` button beside the `Specialized stats` title clears the selection (`WorkEditorState.MetadataWorkTypeName`/`HasSelection`).
- Work Panel work and giver rows use an 8px horizontal inset with labels vertically centered over the full row height (`WorkPanel.RowSlice`/`DrawRowText`/`DrawCellText`), so hover/selected borders no longer push text toward the bottom edge; fixed row/header sizes were audited to multiples of 4 (`UiSpacing`: handle/index 20, level 24, `Changed` 60, header buttons 64/72/76, `UiCard.Measure` floors 40/32).
- Work Panel givers list follows the same target as the specialized stats (selection, else the hovered work): rows show/update for the hovered WorkType while nothing is selected, stay fixed on the selection, and hovering a giver row keeps the stats on the selected WorkType. Moving the pointer into the giver column keeps the hovered WorkType visible; leaving clears it. Giver draft, drag, commit and per-WorkType `Reset` use the displayed selection-or-hover WorkType (`WorkEditorState.SetHover(..., keepWhenEmpty)`/`MetadataWorkType`). The header `Givers` toggle is always enabled, even with nothing selected (`WorkEditorState.ToggleGivers`), switching between the giver and Specialized stats views and loading the giver draft for the selection-or-hover WorkType; `AbysmalOrderedWork.Work.GiversTip` reads `Show or hide the WorkGiver column for the selected or hovered WorkType.` in EN/ES/ES-LatAm.
- Work Panel Add WorkType popup (`WorkPanelAddTypeWindow`) uses the shared panel background (`UiColors.PanelBody` over the standard window background, with shadow) and restores the title header (`AbysmalOrderedWork.Work.AddType` re-added in EN/ES/ES-LatAm). Rows are capped at 10 visible rows, draw zebra over the panel background plus a hover border only (no extra row fill), and place the passion icon beside the WorkType + skill level text via `AddTypeRowLayout`; hovering shows the full WorkType tooltip.
- Editor Added Global rows standardize the alternatives indicator as `AN` in both apparel-cell (Clothes) and inventory rows: the sublabel reads `#N · AN · location` (`AN` = alternatives count, e.g. `A2`; location = `body part · layer` for Clothes or `Inventory` for groups) and quantities live only in the `−`/`+` counter (`EquipmentGlobalPreviewResolution.CellSubLabel`/`GroupSubLabel`).
- The shared floating drag ghost gets ~10% extra width through `UiDragCardLayout.ExtraSpaceFactor` (1.1) and `ExtraWidth(width)`, applied to measured and `preferredSize` widths so labels and borders never sit flush.
- Equipment Editor inventory group cards open `Local` when clicked from Global; the selected group collapses back to Global only when Added is already on Local (`EquipmentInventoryLocalNavigation.ShouldCollapseSelection`). Adding an alternative to the selected group or creating a new group opens Local automatically; double-click primary and selection behavior are unchanged.
- WorkPanel rows, the mod-settings reorder lists (Rules and Order panels), the Split/Merge panel and the scheduler brush now use the shared drag model (`UiDragState`/`UiDragGhost` gap or line destination per the drag slot body settings, midpoint rule, lifted source, exact floating preview); `WorkPanel.DrawRowDragHighlight`, `HandleReorderDrag`/`DrawReorderRow` and the ad-hoc Split/Merge drag fields were removed. The scheduler brush paints cells in place, so it has no gap or insertion line. Only the Work Control resize grip (a handle) remains, with scrollbars excluded by design.
- WorkType card tint uses the reference cap `min(20, SkillRecord.MaxLevel)` (`WorkTypeTint.ReferenceCap`): a lowered mod cap rescales the gradient, level 20 stays in the gradient, and levels above the cap use the new bright cyan `UiColors.Overcap` `(0.45, 0.88, 1.0)` instead of wrapping the gold top (`WorkTypeTint.IsOvercap`).
- Work Control cards use a full-card border colored by the WorkType skill/passion tint for the shown pawn (`WorkTypeColorRules`, pure `WorkTypeTint` gradient: near-black worst → dark red → orange → gold best; 75% skill position across the live `SkillRecord.MaxLevel` range plus 25% passion across `Passion.Major`, so modded caps rescale the scale). The left accent strip is removed; hover (3px) and selected (2px green) keep `UiBorder` precedence.
- Work Control cards are removed by right-click only; double-click no longer removes a card, and the top hint/tooltip say `right-click remove`.
- WorkType palette chips draw the same border style from the single selected pawn's skill/passion tint; with no (or several) selected pawns the border stays the visible neutral default (`UiColors.BorderDefault`). The left accent strip on chips is removed.
- The floating drag card mirrors the real card content instead of a generic label via the new `UiDragGhost.DrawFloating` preview hook: `UiCardPreview.Draw` mirrors icons/name/count/state for editor, assigned-set and inventory previews, pawn lists re-run their real card/row drawers, and Work Control/palette reuse `WorkControlRows.DrawCardSurface` (skill, passion, active marker, incapable `×`).
- Body-mode drags lift (hide) the dragged source item from its list while the phantom gap takes its slot: editor Added Global/Local, inventory cells/cards, pawn Required/local lists, assigned-set rows and Work Control lanes. Line mode (setting off) keeps the source visible.
- Equipment Editor rows, tags, candidates, inventory cards and assigned-set rows move their state color to the full card/row border (hover/selected/state precedence); the left state strip is removed and the dead `EquipmentUiMetrics.StateStrip*` metrics are deleted.
- Mod Settings are grouped into collapsible sections that start expanded (`AbysmalOrderedWorkMod.DrawSettingsSection` over `UiCollapsibleSection`, `DrawSettingsSlider` for integer rows). General tab: General / Work Control / Equipment system / Profiles / Diagnostics / Danger zone; Rules tab: Work types and order / Recommendation pins / Recommendation passion weights / Split / Merge / Order. New header keys `AbysmalOrderedWork.Config.General.GeneralSection` and `AbysmalOrderedWork.Config.General.WorkControlSection`.
- Pawn Equipment Required group cards and the local group header label a group by its owner: the owning set name, a localized `Custom group` label for pawn-owned groups, or the def label for the phantom/equipped primary; the first alternative name is no longer used. Long names are ellipsized and show a tooltip.
- The pawn Equipment local group header prints one datum per line (origin, Expected, Actual, plus Hand group, disabled or extra) with a tooltip on each truncated line.
- Equipment Editor inventory cards keep their left priority label, top-right count and `−`/`+` steppers inside a 6px inner padding so the hover/selected border no longer covers them; the `+` add tile draws a centered, larger `+`.
- Equipment Editor Added view shows the per-group count again in Global rows and in the Local group header between `−` and `+`, using the shared counter with step and count tooltips.
- Equipment Editor inventory groups are deleted automatically when deselected or emptied, reusing the Core rules (`EquipmentSetEditing.IsEmptyInventoryGroup` / `RemoveEmptyInventoryGroups`) that the pawn Required view already used; the just-created `+` draft stays while selected.
- Drag destinations use one axis-agnostic preview: `UiDragAxis` names the insertion-line orientation, `UiDragMidpoint`/`UiDragGap` hold the midpoint and gap math, and `UiDragGhost.DrawDestination` draws either the insertion line or the phantom slot body. The General setting `Show apparel drag slot body` (`equipmentApparelDragGap`, default on) selects a real body gap (following items shift along the axis) or the insertion line only, across editor Added Global/Local lists, editor inventory cells and pawn local/required lists.
- Work Control lanes/cards and the WorkType palette now use the shared `UiDragState` (`slotIndex: true`) and `UiDragGhost` (shared floating card, `DrawDestination`/`DrawSlot`) instead of inline highlights and ghost slots.
- The floating drag card is shaped like the dragged element with its text inside (`UiDragCardLayout`); Work Control lanes and the palette pass the lane card size as `preferredSize` to recover the pre-drop card preview.
- Work Control lane cards no longer draw a `×` delete button: right-click removes a card (`UiDragCardGesture`), and the top hint and lane tooltip say so.
- Work Control horizontal wheel scrolling (lanes and palette) uses real Shift (`UiKeyBindings.HorizontalScroll`) instead of the Ctrl-based 10x increment keybinding.
- Static mannequin preview refined (still no live Pawn or Thing): body and head anchors follow the garment's real anchor, `wornGraphicData` offsets/scales apply to every apparel piece with worn data, and body-anchored head-covering garments (`CoversHead`, e.g. burqa) draw after the head. Graphics cache is weak-keyed per game; hair is not drawn yet.
- Health cleanup R1-R4: pawn inventory Expected partials, `EquipmentInventoryViewRules` pure rules with Core tests, shared editor/pawn list helpers (`BuildPlanStates`, `MoveTargetIndex`, `MoveItem`, `StepCount`, `EquipmentListUi.LocalRowStateColor`), static `Game`/graphic caches replaced by per-Game `ConditionalWeakTable` caches, and repeated layout literals moved into `UiSpacing`/`EquipmentUiMetrics`. Suite is 140 tests.

### Fixed
- Defs technical rename completion bugfix (2026-12-30; suite 526→527, build 0 warnings/0 errors, localization 0 errors/0 warnings): the technical rename had left pre-rename tokens in `Defs/` (`Defs/MainButtonDefs/WorkControl.xml` `tabWindowClass` `OrderedWork.UI.MainTabWindow_WorkControl`; `Defs/JobDefs/EquipmentJobs.xml` `OrderedWork_*` defNames and `OrderedWork.Jobs.JobDriver_*` drivers), causing installed-build Player.log type/def lookup errors and a Work Control tab NullReferenceException. Migrated all 25 tokens to `AbysmalOrderedWork.UI.MainTabWindow_WorkControl`, `AbysmalOrderedWork.Jobs.JobDriver_*` and `AbysmalOrderedWork_*` defNames matching Source constants/types, preserving UTF-8/LF; audited `Defs/**` (only those two XML files, no other mismatches). Added `TestDefsTechnicalRenameGuard` scanning `Defs/**/*.xml` for `(?<!Abysmal)OrderedWork` and pinning exact JobDef defNames/driver classes and WorkControl `tabWindowClass`; RED then GREEN 526→527, `pwsh -NoProfile scripts/verify.ps1` exit 0. Updated `STATUS.md`, `CHECKLIST.md`, `docs/reference/verification.md`, `docs/README.md`, `odd/tasks/technical-rename.md` and `odd/tasks/hide-work-schedule-tabs.md`; no commit/DLL copy.
- Labels sized from their measured text were cut with `...` even when they fit (add-worktype/Focus picker rows, Focus and Schedule headers, the Schedule hour label gutter, Work tab number and skill level columns), because RimWorld's `Text.ClampTextWithEllipsis` needs 13 px of slack beyond the measured text; every measured rect now adds `UiSpacing.EllipsisSlack` + `UiSpacing.EllipsisPadding` through `UiSpacing.FitLabelWidth` and is clamped to the space it has.
- The Schedule hours inline paint hint label and the Focus `InfoShort` description were covered by the schedule area and squeezed the hour arrows; the hint moved into the `Schedule`/`Focus` title tooltips, the Focus header spaces the arrows, `HH:00` label and counter with measured rects, and the `ScheduleTabMetrics` panel heights keep the whole mosaic inside the default 1100x720 window.
- Selecting the active WorkType row in the Work tab dropped its color context: rows now always draw the WorkType-tinted border and selection keeps the state color (`UiColors.ActiveState`) at selected thickness instead of replacing it.
- Work Panel specialized stats hover tracking: the work list publishes its hover target every frame including `null` when the pointer leaves the rows (`WorkEditorState.SetHover`), so the stats follow hover instead of sticking to the last hovered WorkType; the panel no longer auto-selects the first WorkType on open (paste and preset application clear the selection and hover instead).
- The editor Added Global inventory drag ghost restores the alternatives indicator in its `#N · AN · location` sublabel (`EquipmentGlobalPreviewResolution.GroupGhostSubLabel`): it keeps the original `#N` (no live change while dragging), the alternatives indicator and location, shows no quantity and draws clean labels without overlaps.
- The editor Added Global drag ghost no longer shows stale content: `EquipmentGlobalPreviewResolution.Resolve`/`OrderOf` resolve the dragged entry and its execution order live by key every frame, and the ghost mirrors the group alternative badge/count and the cell substitute/reserved badges of the live row.
- Releasing a drag outside the panel/list no longer leaves the floating ghost stuck to the cursor: `UiDragRelease.ShouldCancel` plus `UiDragState.CancelIfReleased` poll `Input.GetMouseButton` on the Repaint pass and cancel without dropping, keeping an inside release working in the same frame. Wired into the editor lists/inventory, pawn lists, assigned sets, Work Control card/palette drags, `UiDragList`, Split/Merge, the scheduler brush and the settings reorder coordinator.
- Editor and pawn drag previews rebuild from live state each frame (resolved by drag key), so label, count, priority, order and state color update during the drag instead of only on release.
- Head-covering garments such as a burqa now cover the mannequin head instead of rendering without covering it.
- Mannequin worn-graphic offsets and scales were applied only to pack items; they now apply to all apparel with `wornGraphicData`.
- The per-group quantity text in the Equipment Editor Added Global rows and Local group header had been lost and is restored.
- Empty Equipment Editor inventory groups no longer accumulate when deselected or emptied.

- Removed `AbysmalOrderedWork.ScheduleFocus.CellEmptyTip` (round 22 empty priority placeholders removed) and `AbysmalOrderedWork.Work.Title` (round 23 redundant Work tab title band removed).
- Removed `AbysmalOrderedWork.Schedule.PaintHint`, `AbysmalOrderedWork.ScheduleFocus.PaintHint`, `AbysmalOrderedWork.ScheduleFocus.InfoShort` and `AbysmalOrderedWork.ScheduleFocus.BrushTip` (round 24 inline hints removed; `AbysmalOrderedWork.Schedule.BrushTip` stays for the scheduler assignment brush).
- Work Panel keys `AbysmalOrderedWork.Stats.Pin`, `AbysmalOrderedWork.Stats.Unpin`, `AbysmalOrderedWork.Stats.PinTip`, `AbysmalOrderedWork.Stats.UnpinTip`; `WorkEditorState.TogglePin`/`IsPinned` were replaced by `HasSelection`.
- `AbysmalOrderedWork.Equipment.Editor.AlternativeBadgeTip` and the `AN` alternatives corner badge on editor Added Global inventory rows.

### Added
- Safe zone assigner (`e666693`): pure `Source/AbysmalOrderedWork.Core/SafeZoneRules.cs` (`SafeZoneMode` Inherit/Own, `SafeZoneFallbackPolicy`, `SafeZoneEntry`, `SafeZoneWeights` with defaults danger 40 / temperature 25 / environment 15 / distance 20 clamped 0..100, normalized `WeightedScore`, `IsSafe` at score ≥ 0.5 and danger ≥ 0.5, `Select` keeping a safe current zone and otherwise picking the best score with list-order tie-break and `BestScore`/`KeepCurrent` fallback, draft/map/free-colonist guards, `EffectiveKeys`), global list store `Source/Config/SafeZoneStore.cs` (`Config/AbysmalOrderedWork/safe-zones.json`, max 5 normalized entries, cached) and additive per-pawn override fields (`PawnWorkOrder.safeZoneMode`, `safeZoneKeys` max 5 via `PolicyValidation.NormalizeSafeZoneKeys`). `SafeZoneService` adds trigger kinds (`Manual`, `Draft`/`Undraft`, `Threat`/`ThreatChanged`/`HostileChange`, `MapChange`, `Spawn`, `Load`, `Periodic`), `SafeZoneTriggers.Notify`, cached per-map threat snapshots (hostile/manhunter pawns, `attackTargetsCache.TargetsHostileToColony`, fire things), danger/temperature/environment/distance scoring, area application only to undrafted free colonists, and a 250-tick tick wired in `AbysmalOrderedWorkGameComponent` (`LoadedGame` notifies `Load`, `StartedNewGame` notifies `Spawn`). Public `SafeZoneApi` (`Evaluate`, `ApplySafeZone`, `EffectiveKeys`, `RegisterRule`/`RegisterEvaluator`, `UnregisterRule`, `ClearRules`, `SafeZoneChanged`). UI: Zone Manager **Safe zones** section (add/enable/reorder/remove, max 5), Details Zone tab per-pawn `Inherit global` / `Own list` override, and General settings **Safe zones** section with four weight sliders (`DrawSafeZoneWeightSlider`; keys `AbysmalOrderedWork.Zone.Manager.SafeZones*`, `AbysmalOrderedWork.Zone.SafeZones.*`, `AbysmalOrderedWork.Config.General.SafeZone*`, EN/ES/ES-LatAm parity). Nine new pure tests (`TestSafeZoneWeights`, `TestSafeZoneWeightedScore`, `TestSafeZoneScoreHelpers`, `TestSafeZoneSelectionKeepsSafeCurrent`, `TestSafeZoneSelectionBestAndTieBreak`, `TestSafeZoneSelectionFallback`, `TestSafeZoneGuards`, `TestSafeZoneEffectiveList`, `TestSafeZoneKeyNormalization`); suite is 222 tests.
- Round 26 helpers, keys and tests: `ScheduleHoursTitleSlots`, `ScheduleTabMetrics.HoursTitleRow`/`HoursButtonWidth`/`HoursBrushMinWidth`/`HoursBrushMaxWidth`, `HoursModuleHeight` 136, `DefaultWindowWidth` 1100/`DefaultWindowHeight` 692/`MinWindowWidth` 940/`MinWindowHeight` 560/`WindowChromeWidth`/`WindowChromeHeight`/`WindowContent*`/`WindowViewport*`, `WorkPanelMetrics.MaxUnableVisibleRows`/`UnableRowHeight`/`UnableSectionHeight`; `AbysmalOrderedWork.ScheduleFocus.AvailableSlots` format `{0}/{1} available slots`; tests `TestScheduleHoursTitleRow`, `TestWorkPanelUnableSectionHeight` (suite 199).
- Preset dialog standardization helpers, keys and tests: `Source/UI/Layout/UiPresetDialog.cs` (`PresetDialogMetrics`, `PresetDialogSelection`, `UiPresetDialog`), keys `AbysmalOrderedWork.Presets.LoadRowHint`/`SaveRowHint`/`DeleteConfirmName`/`Empty`, `AbysmalOrderedWork.Profiles.Active`/`Empty`, `AbysmalOrderedWork.Equipment.Assign`, `AbysmalOrderedWork.Equipment.Editor.NewSetNameTip`; removed `AbysmalOrderedWork.Presets.DeleteConfirm`; tests `TestPresetDialogWindowMetrics`, `TestPresetDialogRowLayout`, `TestPresetDialogActionRow`, `TestPresetDialogSelection` (suite 203).
- Round 25 picker/actions keys and split files: `AbysmalOrderedWork.ScheduleFocus.AddWork` and `AbysmalOrderedWork.ScheduleFocus.AvailableSlots` (EN/ES/ES-LatAm), `WorkPanel.WorkTypes.Layout.cs`/`WorkPanel.WorkTypes.Picker.cs`, and `Dialog_WorkControlDetails.Focus.Rows.cs`; `AddTypeRowLayout.MinWindowWidth`/`MaxWindowWidth` are now 340/630.
- Round 24 helpers, keys and tests: `UiSpacing.EllipsisSlack`/`EllipsisPadding`/`FitLabelWidth`, `AddTypeRowLayout.MaxWindowWidthForScreen` (max 900)/`ScreenMargin`/`ContentWidth`/`EllipsisPadding`, `ScheduleTabMetrics`, `FocusRowNumbers` and `UiColors.ActiveState`; keys `AbysmalOrderedWork.ScheduleFocus.Clipboard`, `ClipboardTip` and `PrioritiesTip` (EN/ES/ES-LatAm); tests `TestAddTypeWindowContentRow`, `TestEllipsisSlackFitting`, `TestFocusRowNumbers`, `TestScheduleTabMetrics` and `TestUiBorderStateSelection` (suite 197).
- Round 22-23 helpers, keys and tests: `WorkTypeColorRules.CardFill`/`CardFillAlpha`/`LiftedFillAlpha`, `AddTypeRowLayout.MinWindowWidth`/`MaxWindowWidth`/`WindowWidth`, `WorkPanelMetrics`/`WorkTypesHeaderSlots`, `WorkPanel.DrawBoldRowText`/`DrawModuleTitle`; keys `ScheduleFocus.Info`/`InfoShort`/`PrioritySlotsTip`/`ClearHour`/`ClearHourTip` and the round 23 module/action tips; tests `TestAddTypeWindowWidth`, `TestWorkPanelColumnLayout`, `TestWorkPanelWorkTypesHeader`, `TestWorkPanelSectionHeights`; suite is 192 tests.
- Work Panel `Deselect` button and keys `AbysmalOrderedWork.Stats.Deselect`, `AbysmalOrderedWork.Stats.DeselectTip` (and `AbysmalOrderedWork.Work.AddType` restored); round 17–20 tests for `WorkEditorState` (selection toggle, hover-follow stats, deselect, giver hover, givers follow hover, givers toggle without selection, remove semantics, add selects), `AddTypeRowLayout` (passion icon beside skill level), `EquipmentGlobalPreviewResolution` (live entry, `CellSubLabel`/`GroupSubLabel`/`GroupGhostSubLabel`), `EquipmentInventoryLocalNavigation` and `UiDragCardLayout` extra space (`ExtraSpaceFactor`/`ExtraWidth`) bring the suite to 175 tests.
- Pure helper `AddTypeRowLayout` (`TextWidth`/`IconX`) keeping the add-worktype passion icon beside the skill level text and clamped to the row edge.
- UI helpers `WorkPanel.RowSlice`/`DrawRowText`/`DrawCellText` for padded, vertically centered work rows, `EquipmentGlobalPreviewResolution.CellSubLabel`/`GroupSubLabel`/`GroupGhostSubLabel` for the Global row/ghost sublabels, `EquipmentInventoryLocalNavigation.ShouldCollapseSelection` for the inventory Local/Global click rule, `WorkEditorState.ToggleGivers` for the always-enabled Givers toggle, and `UiDragCardLayout.ExtraSpaceFactor`/`ExtraWidth` for the shared ghost extra space.
- General setting `Show Work Control drag slot body` (`workControlDragSlotBody`, default on) toggles the Work Control phantom slot body independently from `equipmentApparelDragGap`; off draws the insertion line only. Read through `UiDragGhost.WorkControlDestinationBodyEnabled`.
- Pure drag helpers `UiDragCardLayout` (floating card shape), `UiDragLane` (Work Control lane ghost slots) and `UiDragCardGesture` (remove vs drag-start) with tests; suite is 148 tests.
- Round 16 pure helpers and tests: `WorkTypeTint.Overcap`/`ReferenceCap`/`IsOvercap`, `UiDragRelease.ShouldCancel`, `UiDragState.CancelIfReleased`/`UpdateMoved`/`ClearTarget`, `SplitMergeDragRules.Resolve`, `UiDragPaintGesture`, and `UiDragGap.VisibleCount`; suite is 162 tests.
- Round 15 pure helpers and tests: `WorkTypeTint` (`NormalizeSkillLevel`/`NormalizePassion`/`Progress`/`Evaluate`/`EvaluateAt`), `WorkTypeColorRules` (`ForPawn`/`ForValues`/`CardStyle`), body-mode lift helpers `UiDragGap.Hidden`/`VisibleIndex`/`VisibleGapIndex`/`SlotCount`, non-interactive `UiCardPreview.Draw`, and right-click-only `UiDragCardGesture.IsRemove`; suite is 155 tests.
- B6.2.3 dressing anchors are map-scoped with legacy save migration and stale-map pruning. Anchor/work search now follows the orbital trade beacon wall model: passable regions are traversed from each center, door regions are skipped, and cells are capped by the configured radius, so walls block search while open rooms and outdoors still work.
- Added a persistent overlap alert for dressing anchors that share a WorkType and the same passable region. Adjacent or enclosed rooms no longer produce a false overlap; the alert lists both anchors, supports culprit jumps, and can be disabled in General settings.
- Dressing-anchor areas now draw only while the anchor is selected, using the same wall-aware cells: bright green normally and orange when it conflicts with another anchor. No debug setting is required. The anchor gizmo is a toggle that shows active state, search radius, WorkTypes, area model and overlap names.
- Default equipment search radius is now 16 instead of 30. Right-click an active anchor gizmo to use the default or a per-anchor radius (8–40 cells); the choice is saved with the anchor.
- Anchor radius is now adjusted with a 5–80 slider instead of fixed menu options. The anchor right-click menu also lists active anchors and offers `Next active anchor`, cycling back to the first.
- Added an `Anchors explored` setting (default 3). Anchors are ranked by path cost, proximity to the current work target, and distinct stored apparel defs; the top N contribute their wall-aware areas to one search, with no hard anchor-count limit.
- Anchor radius now uses a live slider, and overlap warnings respect the effective radii. Replaced the per-anchor `Go to` list with a searchable anchor panel using label, storage group, WorkTypes and position.
- Added a searchable per-anchor WorkTypes checklist. Empty selection means all WorkTypes; configured lists drive search, overlap checks and the gizmo description. Debug search rings now show every top-N center.
- Merged anchor radius and WorkTypes into one non-pausing configuration dialog opened on activation. It previews the radius live, supports drag-painted WorkTypes, `Accept`, `Default` and `Cancel`; closing without acceptance restores the previous configuration and cancels a just-activated anchor.
- Improved anchor search rows with the live building icon, tooltip, border and group-based filtering; removed raw coordinates.
- Added optional Simple Sidearms API compatibility: when enabled, Abysmal Ordered Work keeps the primary requirement but leaves all hand weapon/tool choice to Simple Sidearms; without Sidearms the normal tag/tool rules apply. Explicit Sidearms intent wins.
- Anchor ranking now uses the actual pawn path as a corridor toward each anchor, with reachability/pathfinding deciding doors and walls, falling back to a straight segment only when no path exists; far off-route anchors are not explored or drawn merely to fill the configured count.
- Without Simple Sidearms, work primary now checks inventory tools before forced/mandatory/tag, keeps a qualifying tool in hand unless a better relevant-stat tool exists, and includes yield stats such as MiningYield and PlantHarvestYield. Forced primary resumes when work ends; the Sidearms guard patch also yields when Sidearms owns the hand.
- Added `Equipment / anchors` diagnostics: anchor candidate route/match/reach/score/accepted lines, selected top-N, work-tool inventory scores and keep/equip decisions, autonomy skips, actual carried inventory, and per-entry inventory demand/candidate counts.
- Work-tool stat selection now reuses `StatIndex` (the same dynamic skill-metadata index as Work Control) instead of the fixed WorkType switch.
- Cooking now distinguishes `DoBillsCook` from `DoBillsButcher*`: butchery stats are removed for normal cooking, so a butcher cleaver is not selected only because Cooking and Butchering share a WorkType.
- Anchor route corridor now uses exactly the anchor's effective radius instead of a hidden 12-cell minimum, making distance behavior predictable.
- Added opt-in `Allow melee/unarmed hunting`: designated hunts can start without a ranged weapon so pre-work can equip the WorkType hunting weapon; vanilla behavior remains the default.
- Pre-work now also runs for jobs coming from the pawn queue and inserts equipment jobs before the queued work job, so tools/weapons are equipped before the first work action instead of after starting.
- Anchor candidate selection now filters anchor centers by the pawn's search/vision radius (unless whole-map is explicit), then ranks only those visible anchors; the anchor's own radius remains its search-area size.
- Added an anchor search margin slider (0–100%): the candidate range can grow from 16 to 32 without changing the pawn area or any anchor's search radius; candidate distance is measured through the actual path.
- Anchors now apply only to WorkType dressing/undressing. Casual and other set dressing skip anchors and use the pawn-local search radius, or the whole map when `Search whole map outside work` is enabled.
- Hunting now prioritizes the WorkType set's primary ranged weapon and falls back to a ranged weapon already in inventory; the exact path is logged with `[HuntWeapon]`.
- Autonomy now skips while a work job is active, preventing the idle/tag primary from replacing the work tool between individual mining, crafting or construction jobs.
- Inventory cleanup now runs after Equip Now, autonomous Equip Now and (when PUAH is absent) pre-work dress jobs. PUAH is auto-detected and its unload request is queued after equipment jobs; without PUAH, one reserved cleanup job per accepted destination cell walks there and places the stack directly. WorkType items go to compatible anchor storage and are kept if no anchor exists; map-wide storage includes stockpile zones, storage buildings and compatible IHaulDestination containers such as mannequins/bookcases before ground. Worn pieces are included only when their removal job is queued, and stale PUAH types require the pawn's actual comp.
- Biocoded items are no longer counted as available for another pawn's requirements or stock search. Inventory and weapon tooltips now show the biocoded owner, and the Required card reports biocoded copies that cannot be used.
- Anchor configuration now validates on Accept: an empty WorkType list is allowed as a draft, but saving requires at least one WorkType or the cleanup-drop switch. Defaults save the standard all-WorkTypes anchor; X/Esc discards. Cleanup jobs now place items into accepted storage cells (inside anchor radius first, then map-wide) and distribute items across free cells instead of only dropping beside them.
- Added anchor float-menu actions to copy and paste the full anchor page (radius, cleanup switch, WorkTypes); inactive anchors can be configured directly from the menu.
- Anchor overlap now compares functions: two baskets conflict, WorkType intersections conflict, but a basket-only anchor does not conflict with a pure WorkType anchor.
- Pre-work re-enqueues queued work safely without leaving duplicate job copies; cleanup distributes items across distinct accepted storage cells and falls back map-wide when the anchor radius has no room.
- Cleanup is throttled to one attempt per pawn every 2500 ticks and capped at 16 items per pass. Worn pieces are only targeted when their removal job is already queued, preventing unreplaced clothing cleanup loops.
- Pre-work now skips dressing when its work target is already reserved by another pawn; cleanup destination cells are reserved too. Fixed a null-reference in reservation release when a target/map was already unavailable.
- B6.2.1 adds explicit dressing anchors on player storage buildings via a gizmo. Pre-work prefers the nearest compatible anchor; work-type filtering and post-work deposition are the next slice.
- Equipment editor now shares the map camera pan/zoom controls used by Work Control, with base pan speed and a once-per-frame guard so open panels do not double the movement. Mouse-wheel zoom was removed. Weapon tooltips use the weapon accuracy stats for all four bands.
- B6.1.1 automatic search is one local radius centered on the work target/building interaction cell (or the pawn for moving/no-target jobs); no storage/content selection and no second radius. Weapon tooltips now use real range, cooldown, warmup and damage-derived CaC penetration, with separate blindaje/CaC labels.
- B6.1 automatic dressing anchors: pre-work derives the work target from the new job, picks the nearest player storage inside the work radius, then searches clothing around that storage within the second radius. Storage selection uses path cost; no storage falls back to the pawn/work target. A second configurable dressing radius was added.
- Added an optional debug overlay in Mod Settings that draws green work-search and dressing-search radii only for selected pawns with a current automatic anchor.
- The clothing module’s `+` set picker can now create a new set and assign it in one action. Default names use `pawn-role-number` and avoid overwriting existing sets.
- Work Control pawn selection now uses the actual Shift modifier for multi-select (matching vanilla selection) and deselects on a second click without Shift. The WorkType palette shows the selected pawn's passion/level, current priority and capability only for a single selection; multi-selection stays neutral and drag behavior is unchanged. Chips are wider to fit the extra information.
- Work Control pawn rows now support session-only Copy/Paste of WorkTypes, givers or both. Paste targets the clicked pawn, or the whole 2+ pawn selection when the clicked pawn is selected; messages name source and destination. WorkTypes filter incapable targets; givers apply only to compatible existing WorkTypes.
- The pawn Work panel now has a two-level clipboard: copy/paste WorkTypes, giver order, or both independently. WorkType paste filters incapable types; giver paste applies only to compatible WorkTypes already present on the target, preserves mod/runtime givers from the target effective order, and never creates an override when the resulting order matches the global order.

### Added
- The primary module is labeled **Primary hand** / **Mano primaria**, and its search button is **Equip** / **Equipar**. It builds only primary jobs, respects the forced primary, and leaves apparel/inventory untouched. It builds only primary jobs, respects the forced primary, and leaves apparel/inventory untouched; queued intents keep the primary-only scope. The button shrinks with the panel instead of escaping left.

### Changed
- Pre-work no longer dresses a pawn starting an emergency job. The check reads vanilla's own `WorkGiverDef.emergency` — the "(E)" shown in the Work tab — instead of a hand-picked name list, so firefighting, urgent tending and emergency treatment start immediately and any mod marking a giver emergency is covered automatically. Combat is unaffected (no combat giver carries the flag), and `DoctorRescue` is not marked emergency in vanilla, so rescue still dresses first.
- Pre-work and autonomous dressing now drop replaced apparel on the ground like vanilla instead of pushing it into storage. `Equip now`, the apparel-only equip and the inventory float menu keep their explicit store behavior; the float menu still offers both `Wear apparel` (store) and `Wear and drop replaced`.
- Pre-work no longer runs inventory cleanup or PUAH marking. Dressing, primary and required inventory are prepared, then the work job starts; releasing non-required inventory happens on Equip Now, autonomous Equip Now and (pending) session end, matching the post-work contract.
- B6.2.2 search scope: work/pre-work and anchors always use local pawn/target areas; the old global switch now controls only outside-work/idle search as `Search whole map outside work`. Work does not fall back to a map-wide scan when that option is disabled.
- Equipment metadata uses a shared value column with extra spacing after labels, so values align and stay readable across sections.
- Health cleanup: `Dialog_EquipmentEditor.Added` is split into core, global, local and drag partials; drag state remains in the core partial and call order is unchanged.
- Health cleanup: `EquipmentExecutionService` is split into shared core, equip, inventory and wear partials without behavior changes.
- Health cleanup: `EquipmentResolver` is split into core, set-resolution and override/inventory partials without behavior changes.
- Health cleanup: `WorkControlRows` is split into core/lane, render and clipboard partials without behavior changes.
- Health cleanup: quantity modifiers are named by their actual 10x/100x role, cell multi-select uses the real Shift modifier, and the giver Reset all check compares loaded drafts instead of recomputing global orders during draw.

### Fixed
- Mod Settings passion-weight fields no longer render blank. `PassionWeightEntry` now seeds its edit buffers from the persisted scores when it loads, when a default entry is built and after a migration copy. `Widgets.TextFieldNumeric` only auto-seeds a `null` buffer, so the previous `""` default showed empty boxes while `level0Score`, `perLevelBonus` and `minLevel` were still saved correctly (verified in `Mod_AbysmalOrderedWork_AbysmalOrderedWorkMod.xml`).
- Reorder drag keeps one hit rect per draft entry even when the row is scrolled out of view or its Def no longer resolves. `HandleReorderDrag` reports indices into the rect list, so skipping entries shifted every index: the blue dragged row and the green drop target were drawn `N` rows above the real one, and dropping swapped a different pair. `OrderEditorPanel` and `WorkOrderRulesPanel` now reserve a non-hittable slot for each skipped entry.
- Outfit-stand dress jobs store replaced apparel in the stand instead of dropping it on the ground: `StoresReplaced` now recognizes `OutfitStandStore` (regression from `a4f4ee8`).
- Pre-work no longer rebuilds the same plan every tick when a dress job fails instantly: dress failures apply a 300-tick backoff, plan building is capped at 3 builds per 60 ticks, and `EndCurrentJob` releases the failed dress job's reservations. Stands reserved by another pawn are no longer re-chosen, so the reservation failure no longer occurs.
- Pre-work now waits behind an already queued or running dress/cleanup job instead of letting work start undressed ("capture → dress → go"), and work-target reservations are taken after the stale queued copy is removed so they are not released by that removal.
- `NoteDressFailed` no longer throws a NullReferenceException when the ending job has no def (logged from `EndCurrentJob` during `StartJob`).
- Cleanup jobs revalidate their drop list from live inventory when they start, so items already removed are skipped and a plan that no longer needs anything ends cleanly.
- The `store=True` apparel path logs when it still falls through to the ground (`inventory full / no room`), so a ground drop can be traced to its cause.
- Anchor selection scores each anchor once per search instead of twice, and `PathCostCache` caches path cost/distance for repeated queries during one plan build.
- Weapon AP in the Addable/editor preview now uses the actual projectile penetration, with a damage-based AP fallback and melee `-1` clamped to 0%, instead of showing 0/-100%.
- Hidden WorkType cache refresh no longer runs while a freshly generated pawn's work settings are uninitialized, avoiding the “did not have work settings initialized” error during debug spawning.

- Equipment probes and row-drag diagnostics now obey the existing log categories instead of writing unconditionally; temporary manual-primary/equip-start trace logs were removed.
- Required inventory now adds the first primary of every active tag as a real target, including duplicate tags (they sum). A manual/forced primary outside every tag has no natural target and appears only as `G` until the player adds an override. The primary planner owns equipping; target 1 is not collected as a spare, while target 2+ asks for extra copies.
- Inventory retention is now always `Fixed`. The `Dynamic` enum value, its serialized override field and its plan/UI dictionaries were removed; old save mode nodes are ignored.
- Addable rows now mark items stored in a building with the building icon and a “Stored in” tooltip. The row float also offers “Search item”, which moves the camera to the storage/object and selects it without equipping or moving the pawn.
- Normal inventory now exposes a `P` cell for the equipped primary and a `C` cell for carried items, with the primary cell routed to the existing primary menu. The carry float offers move-to-inventory, info and drop; moving then reuses the normal inventory actions so consumables keep their native behavior.
- Direct player ground Equip jobs now store the previous primary in inventory and apply the manual lock from the equipped driver itself; autonomous equip jobs are marked so they never create a lock. Carried items keep the C cell and the carry float now offers move-to-inventory, info, Drop 1, Drop X and Drop all; Pawns and corpses are not moved into inventory. Building-held primaries now resolve their container correctly, so Addable can take and equip weapons from outfit stands/storage.
- While a manual primary lock is active, Simple Sidearms' automatic Quick Switch giver is suppressed so it cannot replace and drop the locked weapon. Manual sidearm commands remain available; unlock the primary to restore automatic behavior.
- Fixed the diagnostic Harmony patch parameter name so `PatchAll` no longer aborts: the equipment gizmo, the apparel optimizer guard and the rest of the Abysmal Ordered Work patches now load together.
- Fixed a reentrant `NullReferenceException` when the inventory equip job became unavailable during `Notify_Starting`: the driver no longer ends the job from inside `StartJob`; pre-toil reservations now validate availability first.
- Fixed the same reentrant start-job exception in `JobDriver_WearFromInventory.Notify_Starting`: unavailable wear jobs now fail in pre-toil reservations instead of calling `EndJobWith` while `StartJob` is assembling the job.
- `Equip now` and the equipment gizmo now capture the active WorkType before interrupting the current job, so the WorkType set is still applied instead of falling back to the Principal/tag set. Queued Equip intents keep the captured WorkType until execution.
- Manual inventory equip, take and apparel actions no longer let the interrupted work job start its think-tree replacement between stopping the old job and starting the manual action. This fixes undrafted pawns appearing unable to equip an inventory weapon until drafted.
- A manual primary lock now protects the equipped Def even when it is outside the active WorkType set; the planner no longer replaces it with the next tag primary. Inventory equip reasserts the lock after the weapon is actually equipped and does not fight an external sidearm swap while another primary is present.
- Addable quantity selection now uses vanilla `Dialog_Slider` (the same polished Take/Drop X flow) and clamps to the selected card stack. Vanilla `JobGiver_OptimizeApparel` is guarded against non-apparel entries: the inventory prefix skips books/corpses, and a narrow `InvalidCastException` finalizer suppresses the cast spam when the offender comes from a haul source.
- Equipment tag rows now compare actual worn apparel: Complete, Contributing, Pending and Inactive; Pending is blue when a planned matching piece is not yet worn. Assigned-set drag uses UiDragState with insertion line/floating set icon and hides tooltips while active.
- Equipment metadata no longer throws `IndexOutOfRangeException` when leaving Mannequin mode: the header is relaid out before the Detail-only buttons are indexed.
- Pawn header now shows the real comfortable range from `ComfyTemperatureMin` / `ComfyTemperatureMax`; `Insulation_Cold/Heat` are apparel stats and were not the pawn temperature. The weight bar was removed.
- Summary resistance cards now show the strongest contributing piece per body group, prefer actual quality/material/durability for worn items, and keep a compact two-icon source strip with a non-overlapping `+N`.
- Fixed required-inventory signed deltas: negative values now reduce the set target (`max(0, sets + delta)`) instead of collapsing every negative override to zero; set-driven zero targets remain visible, orphan zero/negative overrides are pruned, and positive custom targets remain. Legacy forbidden inventory is separated from the signed delta.\n- Inventory counters now share Shift x10, Ctrl x100 and Ctrl+Shift x1000. The set-editor counter uses the full top row, includes its quantity in the tooltip, and advertises the shortcuts; Required reductions keep a zero-target card visible. Header capacity now uses `MassUtility.Capacity`, so backpack/accessory capacity patches match the vanilla stats panel.\n- Inventory Required cards now show only the expected count (not `expected/actual`), with D/F top-left and `-`/`+` anchored to the bottom corners; large counts use a compact `9999+` cap. The weight header now explicitly sums equipment, apparel, inventory and carried mass and exposes the breakdown in its tooltip.\n- Inventory gained a **Required** view: active-set demand is summed, the pawn override is a signed delta, Dynamic only tops up, Fixed trims surplus while undrafted, `+`/`-` and per-entry Dynamic/Fixed controls are available, and the generic add picker searches one def at a time.
- Restored the pawn inspect-pane `Profile` tab, which opens the per-pawn Abysmal Ordered Work details. The Equipment gizmo left-click equips now; right-click keeps the radius/whole-map actions and opens the pawn Equipment tab.
- Pawn Equipment tab workspace rework: removed the redundant worn-apparel list and the metadata detail panel. The tab now shows a compact pawn header, the layer/body **Cells** grid (actual worn icon + planned color/blocker) and an **Addable** module with map search, quality/stuff/durability and click-to-equip for the exact available copy. Set role lists show only assigned sets, with `+` to assign and drag/right-click to reorder/remove. Card text now sizes correctly: short rows collapse to one readable line instead of clipping a two-line label.
- Pawn workspace refinement: the cell layer selector is a combo float grouped like the editor (`OnSkin`/`Middle`/`Shell`/`Belt`/`Overhead`/`EyeCover`/`Other`), cells are smaller, each section has its own framed background, and the set/cell/addable scroll areas have content-sized extents. Cells support click and Shift/Ctrl multi-select; Addable shows all available copies when no cell is selected and filters to any selected cell otherwise. The set `+` picker is now a searchable dialog (safe for many saved sets), and right-click/drag on assigned set rows works. `Equip now` builds the plan from every assigned role, not the selected set; the button tooltip says so.
- Three-column pawn workspace: Cells over Weapons/Equipables, Addable over the stats Summary, and Sets full-height on the right. Addable shows both map apparel and map primary weapons by default; selecting a cell filters apparel, selecting the primary weapon filters weapons, and the material picker lists every material in the game. Direct clicks queue `Wear` or `Equip` for the exact copy. Sets use zebra rows and read/handle tooltips (role order, drag, right-click).
- Workspace polish: Summary omits the weight row and uses localized section labels. Addable and Summary use distinct scroll owners, fixing the mouse-drag capture between sibling scroll panes. Queued exact copies disappear from Addable while pending and return after a bounded refresh; the candidate/plan caches refresh every 60 ticks. All WorkType-assigned sets are listed with an Active marker for the pawn's current WorkType. `Equip now` does not cancel a working pawn (it queues after the current job); no-plan keeps vanilla behavior and already-worn/primary/inventory items are skipped. Missing workspace translations were added.
- Weapon material button removed. Primary/cell context menus moved before card input; labels now name the equipment (`Lock helmet`). Transfer tracker uses `TryAddOrTransfer` once to avoid spam. Lock cancels tracked wear/equip jobs for the same Thing. Catalog refresh is 60 ticks.\n- Inventory row restored under Cells (split with Weapons). Cell right-click always shows both removal choices; they are disabled when no worn item. Normalized vanilla forced apparel is included in the cached catalog/key so forced items outside the policy filter get cells. Removal now queues `RemoveApparel`/`DropEquipment` and a small tick tracker moves the item to inventory after the job, instead of dropping immediately or losing the inventory transfer.\n- Forced and removal correctness: the apparel catalog now includes worn and vanilla-forced apparel even when the current apparel policy would exclude them, so forced helmets/gear get a cell and `L` marker. Vanilla `OutfitForcedHandler` and Abysmal Ordered Work overrides are read together; unlock clears both. Removing worn apparel and dropping a primary weapon now queue vanilla `RemoveApparel`/`DropEquipment` jobs instead of removing instantly. Current summary is built from actual worn apparel, not the plan.\n- Interactive polish: hover is centralized in `UiCard`; cell right-click supports lock/unlock and remove worn, with an `L` forced marker and a color legend. Primary weapon right-click moves it to inventory or drops it; inventory right-click equips exactly one inventory weapon and moves the previous primary to inventory. Inventory rows include carried items. Summary general-effect rows now show the apparel source icon. Workspace translations were extended.
- Compact pawn header (88 px) with live weight bar, active WorkType/set, worn/forced counts and plan-piece count. Weapons and Inventory now share the row below Cells: Inventory uses the editor's square flow cards with drag ordering, real carried/inventory contents and right-click equip. Addable revalidates each candidate every frame (spawned, not forbidden, not worn/equipped, reservable, reachable) so grabbed/reserved copies disappear immediately; its cache refresh is 30 ticks. Forced-cell checks read the persisted `equipmentOverrides` directly and also mirror vanilla `OutfitForcedHandler` for worn apparel, so lock/unlock stays in sync with the policy menu; removing a worn item now offers inventory or ground. Summary now uses the actual worn apparel, not the planned set.
- The pawn Equipment tab portrait is compact and sits beside the current-gear header, and the carried item moved into that header instead of the list.

### Changed
- Equipment panel labels now ellipsize instead of overlapping at narrow widths; action buttons keep full-text tooltips and show `...` when their label is compressed. The Cells header uses a 20/60/20 mode/layer/actions split with minimums, and Addable context turns yellow while cell filtering is active. Addable title/context, job strip and gear summary keep their controls inside the panel; the Cells/Worn toggle uses one adaptive button and the layer selector is 10% narrower.
- Added the Cells/Worn toggle: the Worn view lists equipped apparel, row clicks select its cells, and Addable filters by those cells. Addable now scans player-owned buildings instead of every map thing; loose ground and storage contents remain available.
- Added optional manual primary lock (off by default): manually equipping a primary from Addable, the inventory menu or a direct player Equip order marks that weapon as the pawn's primary and shows a confirmation message. Autonomous planning, Equip now and the gizmo respect an existing lock but never create one. The shared `PrimaryEquipmentPolicy` keeps the planner and weapon UI on the same rule.
- Equipment B2 first slice: assignment roles now bind correctly (Mandatory/Emergency/Default), tag rows show Complete/Contributing/Inactive, ApparelPolicy filters stock including quality/hit points, protection stats rank before quality, durability-only replacement is suppressed, forced apparel cells are protected, and Equip now/gizmo interrupt current work.
- Consolidated the equipment drag on UiDragState + UiDragResult/TryComplete, migrated every surface to stable keys, unified insertion visuals through UiDragAxis, and removed the dead UiDragSession/equipmentDrag path.
- Added the unified `UiDragSession` scaffold; Added Global now uses it with an above/below insertion marker, stale-session cancellation, a target-key/index fallback on drop, and temporary diagnostic logs for D2 verification; distinct hover targets now activate the session and no-input cancellation was removed. Inventory cards and Inventory Local now use the same session; Inventory Local also has above/below insertion. All editor alternatives now use the same session; The apparel gap preference now applies to Added Global, Inventory Local and Added Local Weapon/Cell; grouped rows use the same gap/line preference. The slot uses a neutral gray fill with a light border; when the gap is active the insertion line and target-row highlight are suppressed.
- Parent window dragging is suppressed temporarily while the pointer is over cards, cells or Added/Local rows, then restored on empty background. Added and Inventory drags keep their controls, and a drag ghost requires a real target.
- Scroll panes now yield MouseDrag to an active editor/Required drag, so the panel cannot scroll while a module is being reordered.
- Inventory card/local and Required drags require an 8 px movement threshold; Added rows keep their immediate reorder path. Ghosts require a target and stale state clears when the mouse button is not held.
- Drag handling now has one owner per editor surface: Added global/local, Inventory card/local and Required no longer share or steal another panel's drag state. Scroll-view hit tests use `Mouse.IsOver`; drag state clears on tab/context change and on MouseUp.
- Set-editor Inventory cards and `Added → Local` rows share `ExecutionOrder`; dragging either surface shows a ghost, commits the move on drop, and a click still opens Local.
- Required inventory drag also uses a ghost/target preview and commits only on drop, avoiding reorder noise while the pointer moves.
- Required inventory now has a persisted per-pawn order: saved positions are preserved, override-only Defs are appended before set Defs, duplicate Defs merge into one cell, and drag reordering determines execution/search priority. Set saves/deletes refresh the pawn plan immediately.
- Structural cleanup: split the Actual inventory into data/action partials and the Required inventory mutations/pruning into their own partial; removed the dead session-only Actual drag fields. Behavior and UI are unchanged.
- Pawn Equipment tab Detail now uses the real pawn plan by default: `Pawn plan | Set preview`, active-role union analysis, real stock/availability, Summary from the resolved plan, and the real pawn portrait. Added a Core union-analysis test; suite 76.
- WorkType palette now shows a clothing icon on chips and the drag card when that WorkType has an assigned equipment set; the palette tooltip adds `Equipment: <set name>`.
- Available preview now distinguishes blocked candidates: green primary, blue fallback/covered, yellow blocked by an occupied/reserved cell or an incompatible piece, gray no footprint. Yellow rows show the blocker icon; the tooltip names it.
- Local multi-select: plain click selects one cell, Shift/Ctrl toggles cells, and clicking the only selected cell keeps it. Grouped Local now preserves the multi-selection when clicking a header or row (metadata only), supports per-cell alternative drag inside a block, and keeps per-cell header drag for the execution order.
- Equipment mannequin preview in the Detail pane: `Detail | Mannequin` shows the selected set on a static Human body and stays visible when empty. Plan D uses `ApparelGraphicRecordGetter` with a static Apparel (no Pawn), Plan A falls back to `apparel.wornGraphicPath`, then the item icon. Non-pack body/head apparel uses only the graphic drawSize/DrawOffset; packs use north offsets and the top-level male scale. Layers are cached per plan, `EquipmentMannequinMetrics`/`EquipmentUiMetrics` hold tunables, and `EquipmentMetadataMode` keeps Detail/Mannequin/Compare exclusive.
- New and Save As now pre-fill a unique set name (`New equipment 2`, `New equipment 3`... case-insensitive) via `EquipmentSetNaming.UniqueName`, so the default no longer fails with "name already exists". The name dialog is taller so the error row does not clip the buttons, and editing the name clears the error. Added a Core test; suite is 75.
- Cell and Global removal now share `RemoveTargetAndSharedItems`: right-clicking a cell clears its full alternative list and removes those defs from other cells, so the cell right-click no longer removes only one object. The main cell/Global icon stays on the local first (primary); blue cells/rows show the substitute in the corner (14px) and yellow cells show the reserver, so dragging does not change the main sprite. Added `Substitute`/`ReservedBy` keys and removed the old clear-cell keys.
- Equipment now has one planner: `EquipmentResolver` walks cells in `ExecutionOrder`, enforces `ApparelUtility.CanWearTogether`, tries each cell's alternatives in priority order and exposes per-cell `CellStates` (direct/alternative/interference/hole with blocker). The editor effective plan builds a Principal preview set and maps the resolver result, so summary, persistent colors and real equip share one source. Added two Core resolver tests; suite is 67.
- Cell colors now tell the truth while selected: selection is an outline, never a fill override. Green is the primary piece, blue a valid alternative/fallback and yellow a reservation. There is no red. The alternatives count badge is blue. The main cell/Global icon stays on the local first (primary); blue cells show the substitute in the corner and yellow cells show the reserver.
- Equipment has one order: `ExecutionOrder` is the only selection/dressing order and `#N` source, `EquipmentSet.Cells` is layout only and `CellAlternative.Priority` is the local priority. Grouped Local now uses the same numbering, is ordered by execution order and supports per-cell drag; the test-only `MoveCell` was removed and its test now covers the per-cell execution move.
- Yellow is now a hard reservation. Selected pieces reserve their interfering cells; several reservations may share a cell, but another piece that tries to occupy one fails and the cell stays yellow. Forced overrides reserve too. Added two resolver tests; suite is 69.
- Simplified the editor model around one question: can every requested cell be filled? A failed rule marks only its own cell as a neutral hole, never across the whole footprint or over green/blue/yellow. Piece states are derived (green primary, blue valid alternative, gray no footprint), blue fallbacks reserve their yellow internally without painting it, and the header reports `Set ready` or `Holes: N` with the blocker. The effective plan is cached and rebuilt only when the set changes. Added two tests; suite is 73.
- Legacy cleanup: removed the test-only `ApparelSlotCatalog` and `MoveCell`, bumped `EquipmentSet.CurrentSchemaVersion` to 2 (schema 1 still loads and is saved as 2), and merged `EquipmentWeaponInfo` into `EquipmentItemDetails`. Removed one test; suite is 72.
- Available pieces now show a left state strip before being added: green can be a primary, blue would be a fallback or is covered, gray has no footprint. The tooltip names the blocker, blue rows show its icon and the check uses the cached plan. Added a Core test; suite is 74.
- Work palette right-click suppresses active tooltips; tooltip delay is slightly longer.
- Equipment editor now has one exclusive selection context (cell, weapon or inventory); selecting a cell clears any stale weapon/inventory entry. Backed by a pure `EquipmentEditorContext` with four Core tests.
- Equipment editor visual consistency: hover on the weapon card, cells and weapon-local rows; selected highlight in grouped and inventory-local lists; the inventory module deselects from any inventory card; weapon alternatives drag-reorder; Group disables when the set is already grouped.
- Removed the debug palette stress-test setting and its 60 synthetic WorkTypes.
- Removed the redundant `EquipmentSet.PrimaryEquipmentDefName`; the first `PrimaryEquipmentAlternatives` entry is the single source in the editor, resolver and plan builder. Set files that only stored the old scalar lose the primary and must re-add it.
- Equipment metadata summary shows the approximate expected weight (first alternative per cell, first weapon, inventory counts); it turns yellow when it exceeds the pawn's carrying capacity and never blocks equipment. The neutral editor compares against a baseline colono capacity.
- Metadata summary and detail now render as two separate framed panels (40/60) using the shared panel chrome; the expected-weight row is single-line.
- Equipment detail now shows filtered stat sections per item type (weapon / melee / ranged, apparel, basics, drug / addiction) with no description, more spacing and horizontal scroll for long values.
- Quality and material preview selectors (quality float menu, searchable material dialog) use `StatRequest` so weapons keep quality-aware stats without creating a Thing.
- Compare is disabled without a pinned item, marks the previous pin as the fixed blue target, and returns the selection highlight to the current pin when turned off; detail and material rows use zebra striping.
- The info card button is shorter, inherits the preview material (and quality for non-weapons).
- Removed the legacy `scheduleWorkOverrides` migration and its policy model; `PawnWorkOrder.order` remains the persisted per-pawn WorkType order.
- Renamed `PawnWorkOrder.order` to `workTypeOrder` (policy schema 4); old saves lose the per-pawn order, which is accepted.
- Extracted the shared candidate-card and local-row renderer; local lists keep their names, order and drag handles.
- Detail now includes the equipped stat offsets (modifiers applied while worn); adding apparel with no cell selected switches to the first footprint cell's tab and previews it.
- Compare shows the fixed blue target on the left and the current green selection on the right; values are yellow when equal, green when different and red when only one side has them.
- Fixed the green border artifact from hover previews (panel color reset, selected local rows use fill only, cell preview outline inset).
- Equipment summary rebuilt around the effective plan: expected total weight and general stat offsets first, then body-part groups with the first piece's S/B/H and per-piece tooltips; no weapon/inventory rows.
- The summary now uses the execution order, first alternative per cell and first-wins on footprint conflicts; it rebuilds without ThingMaker or stale cache, and the hover preview is a tinted fill.
- Summary body cards show the first piece icon plus S/B/H and a `+N` overflow; the tooltip lists each piece's S/B/H (no temperature) and armor is percent-formatted.
- Incompatibility uses `ApparelUtility.CanWearTogether`, covering full/upper helmets, teeth/mouth and similar moddable cases without hardcoding.
- Moved the preview-tab highlight to the top edge of the tab, removing the floating green line in the body gap.
- Footprints now use `GetInterferingBodyPartGroups` (the same rule as `ApparelUtility.CanWearTogether`), so a full helmet shows every blocked cell and preview tab.
- The summary adds a Features section from `SpecialDisplayStats` (max charges, reload cost, destroy on empty), covering charged belts without hardcoding a comp.
- Footprints now separate direct coverage from interfering blocked cells: placement and summary use direct cells, while the preview shows the blocked spaces; compatible scarf/cap no longer false-conflict.
- Features is compact: one row per reloadable comp (max charges, ammo/refill, destroy on empty).
- The editor now shows persistent coverage colors from the shared effective plan: green direct, blue alternative, yellow interference and neutral holes (tooltip names the blocker); hovering a candidate temporarily overrides.
- Features rows use the comp's `SpecialDisplayStats` entries in a tooltip (charges, reload, range and other comp features).
- Hovering Local, Global or Available hides the persistent cell colors and previews only the hovered piece; right-clicking a cell asks for confirmation before removing that piece from all its cells.
- Reduced the equipment cell size and row gap for a more compact grid.
- Features now shows integrated weapon/verb stats (range, warmup, damage) for items with verbs or tools (DLC packs, tool shields) and charges from `CompProperties_ApparelVerbOwnerCharged`.
- The effective plan now falls back to the next alternative when one conflicts; a cell is red only when no alternative can be placed.
- Dragging a piece in the execution order moves all its cells together; dragging a cell inside its own group reorders that cell only.
- Fixed a metadata summary crash when a verb projectile spawns a thing instead of dealing damage (DLC turret/hunter packs); the effective plan now uses the catalog body and WorkType sets keep their execution order.
- Features is one compact card per item with all its features in the tooltip; a blocked alternative's cells stay red while the fallback selects another piece.
- Cell alternatives count now appears only from 2 onward and sits bottom-left; the execution-order `#N` stays top-left.
- Removed the unused `workPresetId` placeholder.
- Equipment editor adds/removes apparel across every footprint cell and allows adding without a selected cell; preview hover order fixed.
- Right-click and double-click add/remove, left-click pins metadata, shift-click toggles cells, hover uses green/yellow outlines, cell first-item icons persist, and metadata can unpin.
- Equipment editor header separates Load from New set; body uses 4:3:3 Cells/Added/Available modules with shared backgrounds and horizontal scroll; Ctrl+wheel scrolls the global body. Tab strips expose tooltips and a carousel above seven tabs.
- Added scopes now support Global/Local, search, primary-cell rows, click-to-cell and global dressing-order drag.
- Weapon/Tool module added below Cells with a large primary-equipment card; alternatives live in Added Local, and Available stays in weapon mode until deselected.
- Equipment editor uses a screen-aware initial size and proportional sections; no hard-coded 1080×980 geometry.
- Equip now and WorkType assign/unassign report basic results; the Equipment gizmo alerts only when there is no active plan.
- Removed the legacy clothing layer: models, resolver, store, fields, tests and localization keys.
- Renamed `ClothingIconResolver` to `ApparelIconResolver`; it now reads `ThingDef.uiIcon` directly.
- Removed the Details Overview tab.
- Unified equipment overrides through `EquipmentOverridesMapper`; Equipment badges and execution share `EquipmentPlanBuilder`.
- Equipment overrides now appear in the Overrides tab and refresh on pawn switch.
- Reworked the documentation map into current how-to, reference, explanation and archive sections.
- Moved historical clothing and policy material under `docs/explanation/archive/`.

### Verification
- Build: 0 warnings / 0 errors.
- Tests: 64/64.
- Localization: 0 errors / 0 warnings.

## [0.3.0-alpha.338] - 2026-11-19

### Fixed — Clothing editor layout overlap
- Replaced the fixed rule-editor Y position with a computed flow after the slot grid and rule list.
- Increased the editor window height and reduced the editor pane height to avoid label overlap.
- Build warning-free; 39 tests pass.

## [0.3.0-alpha.337] - 2026-11-19

### Changed — Touch cards add immediately
- Card tap now appends the candidate immediately; no `Add selected` button.
- Multiple taps accumulate candidates in the current rule.
- Right-click on a grid cell still removes the matching rule.
- Build warning-free; 39 tests pass.

## [0.3.0-alpha.336] - 2026-11-19

### Changed — Touch card clothing picker
- Replaced candidate button rows with information cards (icon, name, layers, body parts).
- Tapping cards toggles multi-selection; `Add selected` applies them.
- Right-clicking a clothing grid cell removes the matching rule.
- Removed drag/drop as the intended interaction.
- Build warning-free; 39 tests pass.

## [0.3.0-alpha.335] - 2026-11-19

### Added — Multi-select clothing picker
- `Dialog_ThingDefPicker` now supports checkbox multi-select.
- Existing rule candidates open preselected.
- `Add selected` appends all selected defs in one pass.
- Build warning-free; 39 tests pass.

## [0.3.0-alpha.334] - 2026-11-19

### Added — Clothing editor grid and visual metadata
- Added a slot grid to the clothing editor; clicking a slot selects or creates its rule.
- Added `ClothingIconResolver` (`ThingDef.uiIcon`) and `ClothingInfoService` (label, layers, body parts, description).
- Apparel/tool picker and grid now show icons and essential tooltips.
- No multi-select, drag-and-drop, layer painting or equip jobs yet.

## [0.3.0-alpha.333] - 2026-11-19

### Added — Clothing candidate picker
- Added a searchable `Dialog_ThingDefPicker`.
- Apparel rules list apparel defs; tool rules list non-apparel equippable defs.
- Picking appends a candidate to the current rule while keeping comma-separated text editable.
- No body grid, multi-select or equip jobs yet.

## [0.3.0-alpha.332] - 2026-11-19

### Added — Clothing assignment and editor
- Added `WorkTypeConfig.ClothingPresetId` and preserved it through profile clone/build.
- Added the shared `Dialog_ClothingEditor`: preset creation, rule editing, save and WorkType assignment.
- Added `Dialog_ClothingOverview` from a new Work Control `Clothes` button.
- Details preview now prefers the active WorkType assignment.
- No equip/return jobs or per-pawn overrides yet.

## [0.3.0-alpha.331] - 2026-11-19

### Added — Clothing preview UI
- Replaced the read-only Clothing tab text with a resolver preview: slot grid, selected pieces, conflicts and free-slot count.
- Cached the live context/resolution for 60 ticks to avoid scanning defs every frame.
- Added `ClothingPresetStore` cache invalidation around save/delete.
- No equip, jobs or state mutation yet.

## [0.3.0-alpha.330] - 2026-11-19

### Added — Clothing Phase 1.5
- Added `ClothingPresetStore` JSON persistence under `Config/AbysmalOrderedWork/ClothingPresets`.
- Added the read-only `ClothingContextBuilder`: ApparelPolicy permits apparel, equippable defs supply tools, and body-part/layer defs supply known slots.
- Added null-safe preset/rule/candidate normalization.
- Added 2 normalize tests; suite is now 39 tests.
- No UI, jobs or equipment application yet.

## [0.3.0-alpha.329] - 2026-11-19

### Added — Clothing stack Phase 1
- Added the pure `ClothingPreset`, `ClothingRule`, `ClothingSelection` and conflict models to Core.
- Added a null-safe resolver implementing `Locked > Emergency > Work`, policy denial, multi-layer slots, tool rules and free-slot reporting.
- Added 9 resolver tests; suite is now 37 tests.
- No UI, jobs, equipment application or save migration yet.

## [0.3.0-alpha.328] - 2026-11-19

### Changed — Nullable completion
- Migrated the last two files: `AbysmalOrderedWorkText` and `AbysmalOrderedWorkMod`.
- Removed every `#nullable disable` from the main project.
- Enabled nullable warnings as errors in the main project and Core.
- Build warning-free; all 28 tests pass.

## [0.3.0-alpha.327] - 2026-11-19

### Changed — Nullable SplitMerge merge tab
- Migrated `SplitMergePanel.Merge`.
- Build warning-free; 2 files still opt out.
- Tests remain at 28 cases.

## [0.3.0-alpha.326] - 2026-11-19

### Changed — Nullable SplitMerge split tab
- Migrated `SplitMergePanel.Split`.
- Build warning-free; 3 files still opt out.
- Tests remain at 28 cases.

## [0.3.0-alpha.325] - 2026-11-19

### Changed — Nullable SplitMerge columns
- Migrated `SplitMergePanel.Columns`.
- Build warning-free; 4 files still opt out.
- Tests remain at 28 cases.

## [0.3.0-alpha.324] - 2026-11-19

### Changed — Nullable SplitMerge candidates
- Migrated `SplitMergePanel.Candidates`.
- Build warning-free; 5 files still opt out.
- Tests remain at 28 cases.

## [0.3.0-alpha.323] - 2026-11-19

### Changed — Nullable SplitMerge lists
- Migrated `SplitMergePanel.Lists`.
- Build warning-free; 6 files still opt out.
- Tests remain at 28 cases.

## [0.3.0-alpha.322] - 2026-11-19

### Changed — Nullable SplitMerge persistence
- Migrated `SplitMergePanel.Persistence`.
- Build warning-free; 7 files still opt out.
- Tests remain at 28 cases.

## [0.3.0-alpha.321] - 2026-11-19

### Changed — Nullable SplitMergePanel base
- Migrated the `SplitMergePanel` base state and drag field contract.
- Build warning-free; 8 files still opt out.
- Tests remain at 28 cases.

## [0.3.0-alpha.320] - 2026-11-19

### Changed — Nullable Mod SplitMerge host
- Migrated the four `AbysmalOrderedWorkMod.SplitMerge.*` host partials.
- Build warning-free; 9 SplitMergePanel/localization files still opt out.
- Tests remain at 28 cases.

## [0.3.0-alpha.319] - 2026-11-19

### Changed — Nullable Mod panels
- Migrated `ProfilesPanel`, `OrderEditorPanel` and `WorkOrderRulesPanel`.
- Build warning-free; 13 SplitMerge/localization files still opt out.
- Tests remain at 28 cases.

## [0.3.0-alpha.318] - 2026-11-19

### Changed — Nullable Mod root
- Migrated all root `AbysmalOrderedWorkMod` partials.
- Build warning-free; 16 files still opt out (Mod panels, SplitMerge, localization, root).
- Tests remain at 28 cases.

## [0.3.0-alpha.317] - 2026-11-19

### Changed — Nullable MainTab completion
- Migrated `WorkControlGrid`, `WorkControlInteraction`, `WorkControlMetrics`, `WorkControlRows` and `WorkControlTop`.
- All UI MainTab/WorkPanel/Dialogs are nullable-enabled.
- Build warning-free; 23 files still opt out.
- Tests remain at 28 cases.

## [0.3.0-alpha.316] - 2026-11-19

### Changed — Nullable MainTab root and search
- Migrated `MainTabWindow_WorkControl` and `.Search`.
- Build warning-free; 28 files still opt out.
- Tests remain at 28 cases.

## [0.3.0-alpha.315] - 2026-11-19

### Changed — Nullable Focus dialogs
- Migrated `Focus`, `Focus.Actions` and `Focus.Presets`.
- All UI Dialogs and WorkPanel files are now nullable-enabled.
- Build warning-free; 30 files still opt out.
- Tests remain at 28 cases.

## [0.3.0-alpha.314] - 2026-11-19

### Changed — Nullable WorkPreset and ScheduleEditorView
- Migrated `Dialog_WorkPreset` and `ScheduleEditorView`.
- Build warning-free; 33 files still opt out.
- Tests remain at 28 cases.

## [0.3.0-alpha.313] - 2026-11-19

### Changed — Nullable WorkPanel Givers
- Migrated `WorkPanel.Givers`; all WorkPanel files are now nullable-enabled.
- Build warning-free; 35 files still opt out.
- Tests remain at 28 cases.

## [0.3.0-alpha.312] - 2026-11-19

### Changed — Nullable WorkPanel root
- Migrated the `WorkPanel` root state.
- `WorkPanel.Givers` remains opted out for a dedicated pass.
- Build warning-free; 36 files still opt out.
- Tests remain at 28 cases.

## [0.3.0-alpha.311] - 2026-11-19

### Changed — Nullable WorkPanel WorkTypes
- Migrated `WorkPanel.WorkTypes`.
- Build warning-free; 37 files still opt out.
- Tests remain at 28 cases.

## [0.3.0-alpha.310] - 2026-11-19

### Changed — Nullable WorkPanel skills
- Migrated `WorkPanel.Skills` with explicit skill/passion null contracts.
- Build warning-free; 38 files still opt out.
- Tests remain at 28 cases.

## [0.3.0-alpha.309] - 2026-11-19

### Changed — Nullable WorkPanel actions/stats
- Migrated `WorkPanel.Actions` and `WorkPanel.Stats`.
- `WorkPanel.Skills` remains opted out pending a separate pass.
- Build warning-free; 39 files still opt out.
- Tests remain at 28 cases.

## [0.3.0-alpha.308] - 2026-11-19

### Changed — Nullable WorkPanel utilities
- Migrated `WorkEditorState`, `WorkSkillFilter` and `WorkGridScrollView`.
- Build warning-free; 41 files still opt out.
- Tests remain at 28 cases.

## [0.3.0-alpha.307] - 2026-11-19

### Changed — Nullable Schedule and Zone tabs
- Migrated `Dialog_WorkControlDetails.Schedule` and `.Zone` separately.
- Build remains warning-free; 44 files still opt out.
- Tests remain at 28 cases.

## [0.3.0-alpha.306] - 2026-11-19

### Changed — Nullable details dialog batch
- Migrated `Dialog_WorkControlDetails` base, `Overview` and `Overrides`.
- Build warning-free; 46 files still opt out.
- Schedule and Zone tabs remain opted out pending a smaller pass.

## [0.3.0-alpha.305] - 2026-11-19

### Changed — Nullable schedule dialog batch
- Migrated `ScheduleBrush`, `ScheduleEditorState`, `ScheduleVisuals`, `ScheduleApplyController` and `WorkTypeDropdownWindow`.
- Build warning-free; 49 files still opt out.
- Tests remain at 28 cases.

## [0.3.0-alpha.304] - 2026-11-19

### Changed — Nullable UI first pass
- Migrated UI Layout and Shared (14 files), UI Profile and Palette (7 files), and the first five UI Dialogs.
- Build remains warning-free; 54 files still opt out.
- Tests remain at 28 cases.

## [0.3.0-alpha.303] - 2026-11-19

### Changed — Nullable Harmony/Game/Startup batch
- Migrated all 7 Harmony, 3 Game and 2 Startup files off `#nullable disable`.
- Build remains warning-free; 80 UI/Mod/localization files still opt out.
- Tests remain at 28 cases.

## [0.3.0-alpha.302] - 2026-11-19

### Changed — Nullable Config completion
- Migrated the remaining seven Config files, including settings, preset stores and the profile builder.
- All Config and Services files are now nullable-enabled; build remains warning-free.
- 92 legacy UI/Mod/Harmony/Game/Startup files still opt out.
- Tests remain at 28 cases.

## [0.3.0-alpha.301] - 2026-11-19

### Changed — Nullable Config batch
- Migrated `AbysmalOrderedWorkLogCategory`, `WorkConfigPaths`, `WorkConfigResolver` and `WorkConfigSerializer` off `#nullable disable`.
- All Services and 9/16 Config files are migrated; 99 legacy files still opt out.
- Build warning-free; tests remain at 28 cases.

## [0.3.0-alpha.300] - 2026-11-19

### Documentation — Nullable status correction
- Clarified that all Services are migrated, but only 5/16 Config files are migrated; 103 total files still opt out.

## [0.3.0-alpha.299] - 2026-11-19

### Changed — Services nullable completion
- Migrated `HiddenWorkTypeService`, `PassionWeightPolicy`, `WorkOrderService.Apply` and `WorkOrderService.Lifecycle` off `#nullable disable`.
- All current Services files are nullable-enabled; build remains warning-free.
- 103 legacy files still opt out.
- Tests remain at 28 cases.

## [0.3.0-alpha.298] - 2026-11-19

### Changed — Nullable Services completion
- Migrated `SchedulePolicyResolver` and `HourFocusService` off `#nullable disable`.
- All current Services files are nullable-enabled; build remains warning-free.
- 107 legacy files still opt out.
- Tests remain at 28 cases.

## [0.3.0-alpha.297] - 2026-11-19

### Changed — Nullable fifth batch
- Migrated `PassionIconResolver`, `PassionSource` and `RecommendationScorer` off `#nullable disable`.
- Build remains warning-free; 109 legacy files still opt out.
- CodeGraph synchronized: 142 files, 2,478 nodes, 6,239 edges.
- Tests remain at 28 cases.

## [0.3.0-alpha.296] - 2026-11-19

### Changed — Nullable fourth batch
- Migrated `WorkGiverOrderService`, `StatIndex` and `StatTooltipService` off `#nullable disable`.
- Build remains warning-free; 112 legacy files still opt out.
- Tests remain at 28 cases.

## [0.3.0-alpha.295] - 2026-11-19

### Changed — Nullable third batch
- Migrated `PassionRegistry`, `VseExpertiseAdapter` and `WorkOrderService` off `#nullable disable`.
- Build remains warning-free; 115 legacy files still opt out.
- Tests remain at 28 cases.

## [0.3.0-alpha.294] - 2026-11-19

### Changed — Nullable second batch
- Migrated `ActiveWorkService`, `PassionMetadata` and `ScheduleAdapter` off `#nullable disable`.
- Build is warning-free with 118 legacy source files still opted out.
- Tests remain at 28 cases.

## [0.3.0-alpha.293] - 2026-11-19

### Changed — Nullable first migration batch
- Migrated `WorkConfigModels`, `WorkConfigReconciler`, `WorkConfigProfileService`, `WorkConfigStore` and `WorkConfigDiff` off `#nullable disable`.
- Main project remains enabled; remaining legacy files stay opted out until their warning groups are fixed.
- Build and tests remain warning-free.

## [0.3.0-alpha.292] - 2026-11-19

### Changed — Nullable rollout
- Enabled `Nullable` on the main project in staged mode: existing files opt out with `#nullable disable`; new files default to enabled.
- Added `docs/explanation/nullable-migration.md` with the 876-warning breakdown and the file-by-file migration procedure.
- Kept `AbysmalOrderedWork.Core` nullable-enabled and warning-free.

## [0.3.0-alpha.291] - 2026-11-19

### Changed — Global reset semantics
- `Reset config mod all` now clears passion weights, UI toggles, filters, colors and drafts, then rebuilds the **active** profile from `reference.json`.
- Other profile, pending and reference JSON files are preserved; the active profile file is overwritten with the clean reference content, not deleted.
- Added a profile clone test; the suite is now 28 cases.
- Nullable remains enabled in Core; the main project is intentionally left disabled because a dry run produced 876 nullability warnings.

## [0.3.0-alpha.290] - 2026-11-19

### Documentation — Current behavior alignment
- Added `docs/reference/verification.md` for `scripts/verify.ps1`, build-path overrides and nullable/analyzer status.
- Updated the README and develop guide to use the verification script.
- Corrected the historical design-notebook and policy-data status text; marked archive material as historical.

## [0.3.0-alpha.289] - 2026-11-19

### Hardened — Reset and preset actions
- `Reset config mod all` is wrapped in error handling and explicitly clears UI settings/drafts only; it never deletes profile, pending or reference JSON files.
- Added `SafeUiAction` for preset deletion with logged errors and a rejection message.
- Corrected reset confirmation text in EN/ES/ES-LatAm.

## [0.3.0-alpha.288] - 2026-11-19

### Fixed — UI hardening
- Added `StaticConstructorOnStartup` to `WorkTypePaletteView` so its static texture fields load on the main thread and no longer emit the non-lethal asset warning.
- `CommitProfile` now catches save/apply failures and reports a rejection message instead of throwing through the settings UI.
- `PawnColumnDefGenerator` order application now catches and logs failures instead of aborting def generation.
- Added localized profile save/apply failure messages.

## [0.3.0-alpha.287] - 2026-11-19

### Changed — Debt cleanup
- Removed the `WorkGiverOrderSpike` debug service, its settings field, UI and localization keys; the real per-pawn `WorkGiverOrderService` remains.
- Added `scripts/verify.ps1`: build, tests and EN/ES/ES-LatAm key-parity checks.
- Updated policy, Work Control and feature docs for implemented per-pawn WorkGiver order and pending clothing/bench integration.

## [0.3.0-alpha.286] - 2026-11-19

### Added — Restore confirmation and danger tint
- `Restore reference order` now requires a second click, is disabled when the draft already matches the reference order, and uses the red confirmation tint.
- Applied the red confirmation tint to the split delete, merge/order revert, General reset, and preset delete confirmations.

## [0.3.0-alpha.285] - 2026-11-19

### Changed — Project health P0 completion
- Extracted pure split creation into `WorkConfigReconciler.CreateSplit` and added a profile-level split test.
- Splitting `SplitMergePanel` now covers `Split`, `Merge`, `Lists`, `Candidates`, `Columns` and `Persistence` partials.
- Enabled nullable reference types and analyzers in `AbysmalOrderedWork.Core`; the Core build is warning-free.
- Added profile tests for normalization, split creation, merge revert and order revert.

## [0.3.0-alpha.284] - 2026-11-19

### Changed — Project health P0
- Added `AbysmalOrderedWorkMod.CommitProfile` and routed the split/merge/order/metadata actions through the single save-pending-apply pipeline.
- Removed dead profile methods from `AbysmalOrderedWorkMod.Order.cs`; only `PersistLivePending` remains.
- Split `SplitMergePanel` into partial files for persistence, candidates and columns.
- Added pure `WorkConfigReconciler` and tests for merge ownership revert, order revert and profile normalization.
- Added project-reference profile tests while keeping the existing Core suite.
- Made RimWorld/Harmony build paths overridable via `RimWorldDir`/`HarmonyDir`; enabled analyzers on `AbysmalOrderedWork.Core`.

## [0.3.0-alpha.283] - 2026-11-19

### Fixed — Work tab per-frame ordering overhead
- Removed the per-frame `PawnTable.get_Columns` and `PawnTableOnGUI` reorder hooks.
- Work tab order is now applied once at `PawnColumnDefGenerator` generation time; the normal profile apply path still reorders newly added split columns once.
- This removes the repeated profile/column work that was running during Work tab rendering and causing the FPS regression.

## [0.3.0-alpha.282] - 2026-11-19

### Fixed — Harmony GetPriority binding
- `Pawn_WorkSettings.GetPriority` names its parameter `w`, not `workType`. The hidden postfix used the wrong parameter name, so `Harmony.PatchAll` failed and every Abysmal Ordered Work patch after it was skipped, including the 0..N manual priority drawer and hidden layer.
- Corrected the postfix binding to `w`; this restores manual priorities above 4 and the hidden overlay.

### Changed — Hidden revalidation on game load
- `LoadedGame` and `StartedNewGame` now invalidate the hidden layer and refresh WorkGiver caches for free colonists.
- Old saves align their hidden values when they enter the game again.

## [0.3.0-alpha.281] - 2026-11-19

### Changed — Hidden WorkType workflow
- Removed the separate `Add hidden WorkType` button.
- Right-click any WorkType order row to toggle hidden; the row shows `[hidden]`.
- Added a persistent hint under the order buttons explaining that hidden WorkTypes stay active but disappear from Work tab and Work Control.

## [0.3.0-alpha.280] - 2026-11-19

### Fixed — Work tab order at column generation
- Applies the profile `naturalPriority` values in a `PawnColumnDefGenerator.ImpliedPawnColumnDefs` prefix, before Work tab columns are generated from the def list.
- This mirrors the load-time behavior used by XML work-tab reorganizers and is the path confirmed working in runtime.
- The `get_Columns` and `PawnTableOnGUI` guards remain as fallbacks.

## [0.3.0-alpha.279] - 2026-11-19

### Fixed — Work tab order before the getter source
- Added a prefix to `PawnTable.get_Columns` that reorders `PawnTableDefOf.Work.columns` before the getter copies and filters it.
- Kept the postfix and `PawnTableOnGUI` prefix as fallback paths.
- This matches the load-time pattern used by XML-driven work-tab reorganizers such as Some More Jobs.

## [0.3.0-alpha.278] - 2026-11-19

### Added — Restore WorkType order
- Added `Restore reference order` beside Apply/Cancel in the WorkType order row.
- Restore writes the order from `reference.json`, applies the profile and leaves pawn priorities untouched.

### Fixed — Work tab order before the getter rebuild
- Reapply the profile-defined order to `PawnTableDefOf.Work.columns` in the `PawnTable.PawnTableOnGUI` prefix, before `Columns` rebuilds its filtered list.
- Kept the `get_Columns` postfix as a second guard.

## [0.3.0-alpha.277] - 2026-11-19

### Fixed — Work tab columns getter
- `PawnTable.Columns` rebuilds its list from the table def on every call; the previous prefix was overwritten by that rebuild.
- Reorder the returned list in a `PawnTable.get_Columns` postfix, which is the list the Work tab actually draws.
- Hidden WorkTypes remain in the config order but are applied with `visible=false` and the fixed priority overlay.

## [0.3.0-alpha.276] - 2026-11-19

### Added — Hidden WorkType overlay
- Added the `Hidden` profile flag. Hidden entries keep their config order, remain available to Split/Merge/Order, and are removed from Work tab and Work Control.
- Added the Config-only `Add hidden WorkType` action and right-click removal from the order row.
- Added a `Pawn_WorkSettings.GetPriority` overlay plus WorkGiver cache reordering for the fixed hidden layer.
- Incapable pawns are skipped; `Notify_DisabledWorkTypesChanged` refreshes the cache when capability changes.
- Work tab columns are reordered in the `PawnTable.PawnTableOnGUI` prefix as well as the column-copy path.

## [0.3.0-alpha.275] - 2026-11-19

### Fixed — Work tab column copy
- Added a `PawnTable.RecacheColumns` postfix so the private `PawnTable.columns` copy is reordered, not only `PawnTableDefOf.Work.columns`.
- Documented the verified incapacity, priority and cache-refresh behavior for the hidden WorkType layer.

## [0.3.0-alpha.274] - 2026-11-19

### Fixed — Work tab column order at draw time
- Reapply the profile column order in a `MainTabWindow_Work.DoWindowContents` prefix, not only when the profile is applied.
- Reorder the private `PawnTable.columns` copy in a `PawnTable.RecacheColumns` postfix; this is the list the Work tab actually draws from.
- This covers the case where `PawnTableDefOf.Work.columns` was generated before the profile was loaded.

## [0.3.0-alpha.273] - 2026-11-19

### Fixed — Work tab column order
- Replaced the ineffective `WorkTypeDefsUtility` postfix with an ordered rebuild of `PawnTableDefOf.Work.columns` and the WorkTab controller cache.
- The order is also reapplied in a `MainTabWindow_Work.DoWindowContents` prefix, so the working columns are reordered even when the column list was generated before the profile was applied.
- Work-type column slots are reordered from the active profile; non-work columns keep their positions.
- The reconciliation and passion-layout changes from `.272` remain in place.

## [0.3.0-alpha.272] - 2026-11-19

### Fixed — Work tab order and passion layout
- The vanilla Work tab now uses the active profile order through a Harmony postfix on `WorkTypeDefsUtility.WorkTypeDefsInPriorityOrder`, so newly added WorkTypes follow the configured order instead of only appearing at the end.
- Passion weights no longer have an internal 10-row cap or scrollbar; all rows render in the outer settings scroll.
- Rules sections now start collapsed and remember their expanded state during the session.
- Added the hidden/always-active WorkType design note; behavior remains opt-in and unimplemented until runtime semantics are confirmed.

## [0.3.0-alpha.271] - 2026-11-19

### Fixed — Mod-added WorkTypes and profile reconciliation
- Profiles now append visible live WorkTypes and missing Givers on load. A mod-added WorkType such as Hospitality's `Diplomat` can be selected in Order, Split and Merge without recreating the profile.
- Hidden WorkTypes are not added, and an existing vanilla WorkType hidden by another mod is kept hidden instead of being forced visible.
- Deleting a split or reverting a merge restores the origin's visibility when its Givers return.
- Passion tooltips resolve both local-group and screen-space mouse coordinates before registering at the pointer.

### Documentation
- Added the project health audit and documented profile reconciliation and visibility behavior.

## [0.3.0-alpha.270] - 2026-11-19

### Fixed — Passion tooltip registration after the clipped group
- The hover test still runs on the row inside the group, but the tooltip rect is now read from the pointer position after `GUI.EndGroup`.
- This keeps the tooltip in the same coordinate space as `TooltipHandler` and restores passion tooltips.

### Verified
- User confirmed passion and Split/Merge tooltips, the centered disabled Merge label, Merge/Order Revert, split Action word and the three editor tabs at runtime.

## [0.3.0-alpha.269] - 2026-11-19

### Fixed — Tooltips and disabled action labels
- Passion tooltips now use the row hit test and a pointer-sized tooltip rect; hovering outside the table no longer opens a passion tooltip.
- Split/Merge action buttons now expose tooltips for Add split, Merge selected, Merge all and Cancel draft.
- Disabled action labels use the native centered button text instead of a separately drawn label.

### Documentation — Current Split/Merge/Order model
- Updated the Split/Merge/Order explanation, Mod Settings reference, work-rules how-to, features/limitations, save/config schema and Work Control version reference.
- Documented profile-backed state, Action word, Revert with confirmation, 10-row caps and Ctrl+wheel behavior.

## [0.3.0-alpha.268] - 2026-11-19

### Fixed — Passion-weight tooltip hit test
- The tooltip now tests the mouse against the viewport's absolute screen row instead of the clipped group's local row, so hovering outside the table no longer opens a passion tooltip.

## [0.3.0-alpha.267] - 2026-11-19

### Fixed — Split/Merge/Order controls
- Added Revert with confirmation to Merge and Order candidate rows; Merge returns Givers to their reference owner, Order restores the reference sequence.
- Capped Split/Merge/Order candidate lists and the Order editor columns at 10 visible rows with a scrollbar and Ctrl+wheel scrolling.
- Fixed Ctrl+wheel direction and applied it to the passion-weight list.
- Added the Action word field to split creation and split metadata, with explanatory tooltips.
- Fixed passion-weight tooltips appearing below the table.
- Adjusted disabled action-button label centering.

## [0.3.0-alpha.266] - 2026-11-19

### Fixed — Split/Merge/Order UI consolidation
- Blocked disabling `Allow empty origin` while any WorkType has no Givers.
- Merge candidate list excludes split WorkTypes.
- Moved result lists below warnings/actions in all three tabs.
- Removed redundant Revert Split/Merge/Order buttons; Cancel remains.
- Removed the old Order reference-reset block.
- Added an Order warning line.
- Fixed the hardcoded Delete fallback in the Spanish split list.

## [0.3.0-alpha.265] - 2026-11-19

### Added — Order candidate list
- Order tab lists WorkTypes whose Giver order differs from the vanilla reference.
- Missing/extra Giver sets are excluded; those belong to Merge.
- Selecting a row loads the existing Order editor.
- Revert Order clears the Order selection/draft only.

## [0.3.0-alpha.264] - 2026-11-19

### Added — Merge candidate list
- Merge tab lists WorkTypes whose Givers differ from the vanilla reference.
- Shows missing and extra Giver counts.
- Selecting a row loads the existing Merge editor.
- Revert Merge clears the merge draft and selection.

## [0.3.0-alpha.263] - 2026-11-19

### Added — split list and metadata editing
- Split tab now lists existing split WorkTypes with base and giver count.
- Added edit metadata, two-step delete, and revert-draft actions.
- Deleting a split returns its Givers to its Base when available.
- Metadata edits only change Label and Description; defName and Base stay stable.
- Added the split-list keys in English, Spanish and SpanishLatin.

## [0.3.0-alpha.262] - 2026-11-19

### Refactor — finish SplitMergePanel and group mod panels
- Moved Split/Merge persistence and metadata into `SplitMergePanel`.
- Removed the dead SplitMetadata partial and unused metadata drawing.
- Grouped config panels under `Source/Mod/Panels`; SplitMergePanel now lives with SplitMerge helpers.
- Build 0/0 and tests pass.

## [0.3.0-alpha.261] - 2026-11-19

### Refactor — finish SplitMerge persistence and metadata
- Moved `SaveSplit` and `SaveMerge` into `SplitMergePanel`.
- Moved split metadata editing into the panel; the host keeps only a reset bridge.
- The panel now owns drafts, drawing, validation, persistence and metadata.
- Remaining host pieces are shared callbacks/helpers and the top-level settings host.

## [0.3.0-alpha.260] - 2026-11-19

### Refactor — move SplitMerge destination and validation
- Moved `DrawMergeDestinationColumn`, `SplitValidationWarning` and `MergeValidationWarning` into `SplitMergePanel`.
- Removed the corresponding host implementations.
- Kept persistence and metadata in the host for the final extraction.

## [0.3.0-alpha.259] - 2026-11-19

### Refactor — move SplitMerge drawing
- Moved `DrawSplitEditor`, `DrawMergeEditor` and `DrawGiverColumn` into `SplitMergePanel`.
- The panel now owns the split/merge editor bodies while the host supplies shared helpers and callbacks.
- Removed the old host drawing methods.

## [0.3.0-alpha.258] - 2026-11-19

### Refactor — move SplitMerge top-level editor
- Moved `DrawSplitMergeEditor` into `SplitMergePanel`.
- The panel now owns the editor mode, tab strip and dispatch to Split/Merge/Order.
- Kept the lower editors in the host for the next extraction step.

## [0.3.0-alpha.257] - 2026-11-19

### Refactor — SplitMergePanel state
- Added `SplitMergePanel`, owning split/merge drafts, scrolls, drag state and split metadata.
- Removed the corresponding state fields from `AbysmalOrderedWorkMod`.
- Preserved drawing and host callbacks for a later extraction.
- Split/Merge save actions remain guarded by `SafeSplitMergeAction`.

## [0.3.0-alpha.256] - 2026-11-19

### Fixed — Split/Merge without restart
- Wrapped Split/Merge save actions in a try/catch.
- Failures now log the exception and show a reject message instructing the player to save and restart.
- Drafts and profile files are left in place after a failed apply.

## [0.3.0-alpha.255] - 2026-11-19

### Refactor — config panel components
- Added `WorkOrderRulesPanel`, owning the work-order draft, baseline and pin rendering.
- Added `OrderEditorPanel`, owning the giver-order draft and initial state.
- Removed those fields from `AbysmalOrderedWorkMod`; drag helpers remain shared temporarily.
- `SplitMergePanel` remains the next extraction.

## [0.3.0-alpha.254] - 2026-11-19

### Added — active work indicator
- Added `ActiveWorkService` with a 5-tick per-pawn cache.
- Work detail rows and WorkControl lane cards mark the current job's WorkType.
- WorkControl tooltip reports `Active now`.
- Sleep, food, joy and jobs without a work giver show no marker.
- The global palette remains unmarked because it represents multiple pawns.

## [0.3.0-alpha.253] - 2026-11-19

### Performance — filter and Overview snapshots
- Cached Work Control filtered colonists by filter signature with a 60-tick ceiling.
- Cached Details Overview skills/order by pawn and order revision with a 60-tick ceiling.
- Documented both invalidation paths.

## [0.3.0-alpha.252] - 2026-11-19

### Fixed — bounded lane cache
- WorkControl lane cache now refreshes at most every 60 ticks even when the order revision is unchanged, so capability changes are picked up.
- Documented the cache invalidation and refresh behavior.

## [0.3.0-alpha.251] - 2026-11-19

### Performance — frame-time caches
- Cached active and editing profiles with explicit invalidation on save, pending and selection.
- WorkGiver order reads the cached profile instead of reloading JSON.
- Cached WorkControl lanes by `PawnWorkOrder.orderVersion`; `SetOrder` advances the revision.
- Added the performance explanation and frame-optimization checklist.

## [0.3.0-alpha.250] - 2026-11-19

### Fixed — horizontal tracks in Schedule and Zone
- Schedule and Zone keep an external horizontal scrollbar when the window is compressed.
- Horizontal and vertical tracks are reserved outside the content viewport.
- Overrides and Clothing intentionally retain their native scroll view.

## [0.3.0-alpha.249] - 2026-11-19

### Refactor — scroll pane unification
- Added `UiScrollPane` with an external vertical track and shared wheel handling.
- Migrated local preset dialogs, pawn picker and WorkType dropdown.
- Migrated WorkPanel Skills, Stats, generic Stats and Unable lists.
- Migrated Details Overview.
- Kept settings global scroll, SplitMerge column bars, Overrides/Clothing, focus horizontal strip and the WorkType combo thin bar as documented exceptions.

## [0.3.0-alpha.248] - 2026-11-19

### Fixed — focus preset error feedback
- Invalid focus preset loads now return through the normal reject message only.
- Removed the duplicate success toast when the load is rejected.
- The preset dialog closes without opening a second panel.

## [0.3.0-alpha.247] - 2026-11-19

### Fixed — backup recovery repairs the main file
- A successful `.bak` recovery now copies the valid backup over the corrupt main file.
- Saving no longer overwrites a valid `.bak` with an invalid main file.
- Added test coverage for main-file repair.

## [0.3.0-alpha.246] - 2026-11-19

### Cleanup — dead keys and helper
- Removed seven unused localisation keys; `Clothing.Worn` is intentionally retained for the future clothing module.
- Removed the unused `ScheduleApplyController.Save` method.
- Kept `scheduleWorkOverrides` and `verboseLogging` until old-save migration is verified.
- Kept `WorkConfigStore` as a compatibility facade.

## [0.3.0-alpha.245] - 2026-11-19

### Fixed — preset backup recovery
- `AtomicJsonRecordStore` now falls back to `.bak` when the main JSON is missing or invalid.
- Added corrupt-main recovery coverage alongside roundtrip, backup and schema tests.
- Documented the Scribe-based migration verification that still requires a runtime old save.

## [0.3.0-alpha.244] - 2026-11-19

### Refactor — ProfilesPanel component
- Extracted profile list, selection, save and pending UI into `ProfilesPanel`.
- The panel owns its local profile name and initialization state.
- Removed `newProfileName` and the old profile partial from `AbysmalOrderedWorkMod`.
- Preserved shared active profile/status coordination with the other config tabs.

## [0.3.0-alpha.243] - 2026-11-19

### Diagnostics — category-based logging
- Replaced the single verbose switch with per-subsystem log categories.
- Added Work Control, Schedule/focus, Stores, Passion/VSE, Config and Harmony categories.
- Legacy verbose=true migrates to all categories when no new category is set.
- Diagnostics UI now exposes independent category toggles.
- Tagged existing Work Control, Schedule, Passion and Config debug calls.

## [0.3.0-alpha.242] - 2026-11-19

### Refactor — extract Schedule editor
- Added `ScheduleEditorState`, `ScheduleBrush`, `ScheduleApplyController`, `ScheduleEditorView` and `ScheduleVisuals`.
- Reduced `Dialog_WorkControlDetails.Schedule` to wiring.
- Preserved paint, erase, load, copy, save, apply, preset dialogs and current-hour highlight.
- `SetPawn` now resets schedule state through one method.

## [0.3.0-alpha.241] - 2026-11-19

### Refactor — extract WorkControl components
- Extracted `WorkControlMetrics` for row/card constants and slot math.
- Extracted `WorkControlRows` for pawn column, lane cards, tooltips and held card.
- Extracted `WorkControlGrid` for viewport, external bars and row loop.
- Extracted `WorkControlInteraction` for palette/card drag, drop and add menu.
- Removed the old row/interaction partial files; main tab now orchestrates.
- Preserved selection, drag, drop and filter behavior; build 0/0 and tests pass.

## [0.3.0-alpha.240] - 2026-11-19

### Diagnostics — passion registry
- Added one verbose startup line showing whether VSE was discovered, how many passions registered and their defNames.
- Documented how to test with VSE/Alpha Skills present or removed.

## [0.3.0-alpha.239] - 2026-11-19

### Refactor — split PassionSource
- `PassionRegistry` owns optional VSE/Alpha Skills discovery and reflection.
- `PassionMetadata` owns labels, descriptions, colours, bad-passion flag and learn rate.
- `PassionIconResolver` owns optional `Icon`/`WorkBoxIcon` textures.
- `PassionSource` remains a compatibility facade for existing callers.
- Documented the permissive icon-source policy in credits.

## [0.3.0-alpha.238] - 2026-11-19

### Refactor — UiDragList external scrollbar
- Migrated `UiDragList` to the shared `WorkGridScrollView` external track.
- The track is reserved outside the row viewport and drawn after the content, so it cannot cover the last row.
- Added an owner token to vertical scroll handling; two visible lists can no longer steal each other's drag.
- Updated all existing vertical scroll callers to pass an owner.
- Preserved row hitboxes, selection, drag ordering and scroll state.

## [0.3.0-alpha.237] - 2026-11-19

### Refactor — split WorkConfigStore
- Added `WorkConfigPaths` for filesystem layout and profile filename sanitization.
- Added `WorkConfigSerializer` for JSON read/write, atomic replace, backups and reference bootstrap.
- Added `WorkConfigResolver` for active/pending/editing selection and selected-profile storage.
- Added `WorkConfigProfileService` for visible ordering, normalization and vanilla reference construction.
- Reduced `WorkConfigStore` to a compatibility facade.
- Preserved schema, backup naming and active/pending fallback behavior; build 0/0 and tests pass.

## [0.3.0-alpha.236] - 2026-11-19

### Refactor — shared atomic JSON stores
- Added `AtomicJsonRecordStore<T>` in Core for temp-write, replace, backup, schema validation, normalization and load/save/delete.
- Migrated `SchedulePresetStore`, `WorkFocusPresetStore` and `WorkPresetStore` without changing their schemas, id policies or sort order.
- Added roundtrip, backup and unsupported-schema tests.
- Documented the shared preset storage contract.

## [0.3.0-alpha.235] - 2026-11-19

### Localization — Config mod strings
- Extracted the Config mod user-facing strings to `AbysmalOrderedWork.Config.xml`.
- Added 163 English keys plus Spanish and SpanishLatin translations.
- Converted General, Rules, Profiles, Order, GiverOrder, SplitMetadata, SplitMerge and Work-tab overlay strings to keyed text.
- Dynamic messages use format keys; section IDs, file paths, defNames and technical logs remain non-localized.
- Verified all 413 used keyed strings exist in all three language files.

## [0.3.0-alpha.234] - 2026-11-19

### Changed — focus module cleanup and docs
- Split the focus dialog partial into editor, actions and preset files.
- Removed the unused Clear hour localisation key and the unused WorkPanel layout switch.
- Kept right-click hour clearing, Clear all, and WorkType row right-click removal.
- Added `docs/SCHEDULE_FOCUS.md` with data flow, UI contract, storage rules and a verification checklist.
- Reused the external scroll track for the detail and stacked Work layouts.

## [0.3.0-alpha.233] - 2026-11-19

### Changed — focus clear gestures
- Removed the `Clear hour` button; hour clearing remains available by right-clicking a focus hour cell.
- Kept `Clear all` for all per-pawn focus overrides.
- Added a WorkType row tooltip for the right-click removal gesture.

## [0.3.0-alpha.232] - 2026-11-19

### Added — focus clearing and add-menu zebra
- The WorkType add dropdown now uses zebra rows and hover feedback.
- Right-clicking a focus hour cell clears that hour with a message containing the hour, count and ordered WorkType names.
- Added `Clear hour` and `Clear all` actions; clear-all removes only per-pawn focus overrides.
- Added the local UI layout rules in `docs/UI_LAYOUT_RULES.md`.
- WASD camera handler now reads the actual private `CameraDriver.rootPos` field and uses the public `RootSize`/`SetRootPosAndSize` API.

### Fixed — final schedule padding/scroll
- Schedule content is drawn inside a real nested group, so the 6 px inset applies to controls.
- Work stacked fallback uses an external scrollbar track.

## [0.3.0-alpha.231] - 2026-11-19

### Fixed — scroll ownership and schedule padding
- The Schedule editor now uses a nested local group for its 6 px content inset, so controls no longer touch the panel background.
- The Work stacked fallback uses the external `WorkGridScrollView` track; its scrollbar no longer overlays local list scrollbars.
- The Schedule title remains outside the panel; the panel itself has one background color.
- Schedule hour labels continue to use localized `TimeAssignmentDef` labels.

## [0.3.0-alpha.230] - 2026-11-19

### Fixed — external scrollbar and local schedule labels
- Replaced the detail scroll view's built-in scrollbar with the reusable external `WorkGridScrollView`; the track now lives outside the content viewport.
- Removed the WorkType hardcoded `x` removal path; right-click is the only removal gesture.
- Restored Work detail columns; no stacked Work layout is forced.
- Moved the Schedule title outside the panel background.
- Added a single panel background and a 6 px content inset.
- Replaced hardcoded schedule hour labels with localized `TimeAssignmentDef` labels.
- Widened the WorkType add dialog and added ellipsis plus full-text tooltips.
- Added camera root reflection fallbacks for the detail WASD handler.

## [0.3.0-alpha.229] - 2026-11-19

### Fixed — scrollbar margins, labels and camera
- Reserved right-side space for the detail scrollbar so it no longer covers local content.
- Moved the Schedule title outside the colored panel, matching the Work tab.
- Unified the Schedule panel to one background color and kept a 6 px inner margin.
- Reworked assignment labels to use RimWorld's localized TimeAssignmentDef labels instead of hardcoded Work/Joy/Sleep/Anything strings.
- Widened the WorkType add dropdown and added ellipsis plus full-text tooltip.
- Added camera-root fallbacks for the detail WASD handler.

## [0.3.0-alpha.228] - 2026-11-19

### Fixed — final visual alignment pass
- Restored Work detail to side-by-side columns; removed the stacked layout.
- Removed the WorkType `x`; right-click removes it and now reports the name.
- Schedule uses one panel color and a single 6 px inner margin; the focus area no longer has a second background tone.
- Added a separator below the hour header.
- Kept the current-hour marker in a low-contrast gray.
- Reserved vertical space for the visible focus strip scrollbar.
- Added a WASD camera fallback while the detail window is open, using the CameraDriver root position.

## [0.3.0-alpha.227] - 2026-11-19

### Fixed — visual layout direction and schedule grouping
- Restored Work detail columns; removed the stacked Work layout.
- Removed the WorkType `x` button; right-click removes with a named message.
- Schedule focus zone now has its own darker background and consistent inner padding.
- Added the separator below the hour header; the current-hour marker is a subtle gray column.
- Increased the visible focus strip viewport so its scrollbar no longer compresses the chips.
- Kept the Settings body inside the window bounds and increased Rules bottom padding.
- Released text focus when opening the detail window to avoid hidden search-field keyboard capture.

## [0.3.0-alpha.226] - 2026-11-19

### Fixed — Work and Schedule layout pass
- Work detail tab now uses the stacked layout with its own scroll, matching the vertical layout.
- Schedule content uses a consistent 6 px inner margin and a shorter content height; removed the empty tail.
- Added a separator below the hour header and a dedicated focus-section background that reaches the padded bottom.
- Current-hour highlight changed from yellow to a subtle dark-gray column.
- Visible focus strip now reserves scrollbar height instead of crushing the chips.
- WorkType rows remove with right-click; the `x` button is gone and removal emits a message with the WorkType name.
- Focus removal/modification messages now include the WorkType name.
- Fixed the Mod Settings rules body extending below the window; increased bottom content padding.
- Search field releases focus when clicking elsewhere, allowing camera keys to resume.

## [0.3.0-alpha.225] - 2026-11-19

### Fixed — Schedule focus layout and feedback
- Removed the ~300 px empty tail from the Schedule tab; content height now matches the focus editor.
- Split the Schedule grid and the hourly focus section into two visually distinct backgrounds with a separator.
- Added a vertical current-hour highlight spanning the timetable and focus rows.
- Focus cells now show only the number of assigned WorkTypes, regardless of width; names stay in the tooltip.
- Copy hour refuses to copy an empty hour.
- Added messages for focus removal, modification and committed reorder.
- Added Work tab stacked layout with its own scroll; the detail Work panel is vertical again.
- Clicking outside the Work Control search field releases text focus so camera keys can resume.

## [0.3.0-alpha.224] - 2026-11-19

### Added — hourly schedule focus overlay
- Added a per-hour focus stack with up to 3 ordered WorkTypes; the pawn's stored work order remains untouched.
- Added legacy `scheduleWorkOverrides` migration to the sparse `hourFocusOverrides` list.
- Added pure `HourFocusStack` policy and tests for prepend, fallback, deduplication, max three and base preservation.
- Added hour-boundary runtime application with quiet priority writes; no stop-job or per-tick work.
- Added inline Schedule focus editor: horizontal visible order, 3 assignable rows, metadata, drag reorder, right-click removal, copy/paste hour and optional focus presets.
- Added independent `WorkFocusPresetStore` with atomic JSON under `Config/AbysmalOrderedWork/focus`.
- Added separate English, Spanish and SpanishLatin `AbysmalOrderedWork.ScheduleFocus.xml` key files.

### Fixed — schedule focus isolation
- Focus and schedule presets are separate components; either works without the other.
- Paste cancels when no copied entry is valid and preserves the previous focus; partial invalid paste applies valid entries with a message.

## [0.3.0-alpha.223] - 2026-11-19

### Fixed — short Spanish button labels
- Shortened Spanish Givers reset labels to fit their buttons: Reiniciar, Reiniciar todo, Confirmar.
- Shortened the VSE expertise button label to `Espec.`.
- Kept `Spanish` and `SpanishLatin` in sync.
- Technical log output remains English by design.

## [0.3.0-alpha.222] - 2026-11-19

### Added — Spanish (Latin America) language folder
- Added `Languages/SpanishLatin` so the mod loads its Spanish keys with RimWorld's Español (Latinoamérica) language.
- `Languages/Spanish` remains the Castellano variant; both use the same neutral Spanish translation set.

### Refactor — source layout
- Moved `AbysmalOrderedWorkMod` partials into `Source/Mod` and `Source/Mod/SplitMerge`.
- Moved settings and startup into `Source/Config` and `Source/Startup`.
- Grouped UI files into `Dialogs`, `MainTab`, `WorkPanel`, `Palette`, `Profile` and `Shared`.
- No behavior or namespace changes.

## [0.3.0-alpha.221] - 2026-11-19

### Localization — complete Spanish keyed translations
- Translated every remaining English value in the Spanish keyed file.
- Preserved keys, spacing and suffix fragments used by composed UI messages.
- Verified both keyed XML files are valid, key-complete and duplicate-free.

## [0.3.0-alpha.220] - 2026-11-19

### Fixed — keyed language files
- Repaired both keyed XML files: restored the missing closing `LanguageData` tag.
- Added every key used by `AbysmalOrderedWorkText.T` that was missing from English and Spanish.
- Removed duplicate key definitions.
- Migrated remaining preset delete confirmations, VSE expertise tooltip, match counts, incapability suffix, passion labels and overview count fragments.

## [0.3.0-alpha.219] - 2026-11-19

### Localization — remaining Work Control and overview labels
- Migrated Overview status/policy labels and Work Control search/filter labels.
- Migrated filter scope names, Any/Clear, WorkType palette incapability suffix, passion weight fallback and learn-rate label.
- Migrated Zone manage tooltip.
- Added/deduplicated English and Spanish keys.
- Technical log/debug output remains English by design.

## [0.3.0-alpha.218] - 2026-11-19

### Localization — Schedule fragments and palette diagnostics
- Migrated remaining Schedule Load/Save labels and Click-to-paint tooltip prefix.
- Migrated the WorkType palette incapability diagnostic message into keyed fragments.
- Added English/Spanish keys for the new fragments.
- Technical Log/DebugLog output remains English by design.

## [0.3.0-alpha.217] - 2026-11-19

### Localization — Work Control detailed tooltip
- Migrated Pawn detailed tooltip labels: Age, Title, Health and Work types.
- Added the corresponding English/Spanish key entries.
- Diagnostic logs remain English by design because they are support output, not player-facing UI.
- Remaining hardcoded text is limited to internal diagnostics and a few long dynamic explanations.

## [0.3.0-alpha.216] - 2026-11-19

### Localization — dynamic messages and rows
- Migrated Schedule applied message, Schedule info tooltip and preset save/load messages.
- Migrated Clothing worn header, current policy fallback and not-configured text.
- Migrated Overrides lock suffix.
- Added English/Spanish keys for the new messages.

## [0.3.0-alpha.215] - 2026-11-19

### Localization — long skill and capacity tooltips
- Migrated Skill tooltip labels: Expertise, Passion, Learning multiplier, Negative passion, XP, XP max, Recommendation weight and its three values.
- Migrated the specialized skill summary and capacity tooltip labels.
- Added the corresponding English and Spanish keys.
- Remaining migration is limited to Schedule/Overrides/Clothing dynamic messages and diagnostic wording.

## [0.3.0-alpha.214] - 2026-11-19

### Localization — palette, tooltips and remaining Work labels
- Migrated Work Control, palette tooltip labels, passion-weight labels and remaining static Work labels.
- Added keys for long WorkType/Giver tooltip labels and Work Control diagnostics.
- Removed duplicated nested key wrappers.
- Remaining migration is limited to dynamic formatted tooltips and diagnostic/log wording.

## [0.3.0-alpha.213] - 2026-11-19

### Localization — Work Control and palette labels
- Migrated Work Control title, empty states, hints, status labels and action tooltips to keyed text.
- Migrated WorkType palette incapability/tooltip labels and passion-weight section labels.
- Added English and Spanish entries for the new keys.
- Remaining hardcoded text is concentrated in long dynamic tooltips and diagnostic messages.

## [0.3.0-alpha.212] - 2026-11-19

### Localization — tabs and secondary Work labels
- Migrated dialog tab labels and remaining WorkPanel/Profile/Stats static labels to keyed text.
- Removed duplicated nested localization wrappers.
- Added the corresponding English and Spanish keys.
- Long tooltips and diagnostic messages remain the final localization pass.

## [0.3.0-alpha.211] - 2026-11-19

### Localization — cleanup of keyed Work panel
- Removed duplicated nested keyed-text wrappers from WorkPanel.
- Added key entries for Work panel buttons, tooltips and section labels.
- WorkPanel primary text is now key-first; remaining hardcoded UI is concentrated in dialogs, Schedule/Zone and long explanatory tooltips.
- No behavior changes.

## [0.3.0-alpha.210] - 2026-11-19

### Localization — Work panel labels and tooltips
- Migrated WorkPanel buttons, section titles and Work/Giver tooltips to keyed text.
- Added the corresponding English and Spanish key entries.
- Existing common UI keys remain.
- WorkPanel is now key-first; remaining localization is concentrated in dialogs, Schedule/Zone and long stat/skill explanations.

## [0.3.0-alpha.209] - 2026-11-19

### Localization — common UI labels
- Added English and Spanish key files for the common Work/Profile/Filter/Schedule labels.
- Migrated buttons, section titles and primary labels across WorkPanel, Profile, filters, picker and presets to `AbysmalOrderedWorkText.T`.
- Spanish support now covers the migrated labels; untranslated secondary strings fall back to English.
- Remaining tooltips, dynamic messages and detailed section copy are the next localization pass.

## [0.3.0-alpha.208] - 2026-11-19

### Hardening — stat index and split creation
- `StatIndex.Build` is guarded as a whole; a malformed modded StatDef logs a warning instead of breaking the stats panel.
- `DynamicWorkTypeFactory.EnsureSplitWorkTypes` is guarded; a bad split logs an error instead of aborting profile application.
- WorkGiver ordering and profile apply remain guarded.

## [0.3.0-alpha.207] - 2026-11-19

### Hardening — guarded dynamic hooks
- `WorkGiverOrderSpikePatch` now wraps both getter postfixes in a guarded helper and logs at most one failure.
- `AbysmalOrderedWorkStartup.ApplyProfileNow` catches failures and logs instead of propagating into the UI.
- Manual priorities and split Work tab column generation remain active.
- Added the first keyed text layer (`AbysmalOrderedWorkText` + English key file); migration of secondary strings is still incomplete.

## [0.3.0-alpha.206] - 2026-11-19

### Refactor — editor state and keyed UI text
- Added `WorkEditorState` for the mutable Work draft, selection, giver maps and expansion flag; WorkPanel accesses it through focused properties.
- Added `AbysmalOrderedWorkText` keyed-text helper and the English `AbysmalOrderedWork.xml` language file.
- Migrated primary Work/Profile/Stats labels to translation keys with English fallbacks.
- Moved shared skill helpers into the Skills partial.
- This is the first localization layer; remaining tooltips and secondary messages still need migration.

## [0.3.0-alpha.205] - 2026-11-19

### Refactor — WorkPanel shell reduction
- Moved shared skill helpers (`RelevantSkills`, `BestSkill`, `BestSkillDef`, `SelectedWorkType`, `PassionRank`) into `WorkPanel.Skills.cs`.
- `WorkPanel.cs` is now a small layout/initialization shell.
- WorkTypes, Givers, Skills, Stats, Actions and Profile stay in separate files/services.
- Dynamic WorkType factory and split column generation remain in the startup layer.

## [0.3.0-alpha.204] - 2026-11-19

### Refactor — dynamic WorkType factory
- Extracted split WorkType creation, Work tab column generation and work type reference copying into `DynamicWorkTypeFactory`.
- `AbysmalOrderedWorkStartup` now delegates dynamic WorkType work to the factory.
- Kept manual-priority enforcement and split column creation behavior.
- Removed an unused Harmony using from startup.

## [0.3.0-alpha.203] - 2026-11-19

### Fix — custom split Work tab columns
- Added `EnsureWorkTabColumn`, creating a generated `PawnColumnDef` for each split WorkType.
- Inserted the column into `PawnTableDefOf.Work.columns` by natural priority.
- Populated the split WorkType `workGiversByPriority` list.
- Refreshed the optional WorkTab controller column cache.
- Manual priorities remain enabled during colony initialization and apply.

## [0.3.0-alpha.202] - 2026-11-19

### Fix — manual priorities on every apply
- `EnsureManualPriorities` is also called at the start of `WorkOrderService.Apply`, covering existing saves whose colony was already initialized.
- This ensures the mod writes and displays manual priorities even after an old save loads with the toggle off.
- Split WorkType column generation remains active from startup.

## [0.3.0-alpha.201] - 2026-11-19

### Fix — manual priorities default
- Abysmal Ordered Work now enables the game's manual work priorities automatically during colony initialization and before applying an order.
- This keeps the mod functional on new and existing games without requiring the player to discover the Work tab toggle.
- A single informational log is written when it changes the setting.

## [0.3.0-alpha.200] - 2026-11-19

### Fix — split WorkType column generation
- `EnsureSplitWorkTypes` now populates the custom WorkType's `workGiversByPriority`.
- It creates a generated `PawnColumnDef` for the Work tab and inserts it into `PawnTableDefOf.Work.columns`.
- Optional WorkTab controller column cache is refreshed by reflection.
- This should make splits such as `AbysmalOrderedWork_merge_24` show as their own Work tab column and use HaulMerge.
- Column creation is guarded and logs a warning if the Work tab structure changes.

## [0.3.0-alpha.199] - 2026-11-19

### Fix — dynamic split WorkTypes in the Work tab
- Split WorkTypes now create a `PawnColumnDef` and insert it into `PawnTableDefOf.Work.columns`, matching the runtime Work tab contract.
- The custom WorkType populates `workGiversByPriority` from its configured givers.
- Added optional WorkTab controller column-list refresh via reflection.
- This fixes custom splits such as `AbysmalOrderedWork_merge_24` / HaulMerge not appearing in the Work tab after a restart.
- Column creation is guarded and logged if the vanilla/WorkTab structure changes.

## [0.3.0-alpha.198] - 2026-11-19

### Refactor — controllers and shared UI
- Extracted skill filter state/persistence into `WorkSkillFilter`.
- Extracted per-pawn stat explanation caching into `StatTooltipService`.
- Extracted the read-only Profile body into `ProfileSummaryPanel`.
- Unified Schedule header buttons on `UiButtonBar`.
- Removed leftover unused `NamedStat`.
- WorkPanel remains split into WorkTypes, Givers, Skills, Stats, Actions and shell.
- Formal translation-key migration remains the next cleanup step.

## [0.3.0-alpha.197] - 2026-11-19

### Refactor — split remaining Work panel concerns
- Extracted WorkType drawing/reordering/add menu into `WorkPanel.WorkTypes.cs`.
- Extracted Giver drawing/state/reset helpers into `WorkPanel.Givers.cs`.
- Extracted header, preset capture/apply and commit actions into `WorkPanel.Actions.cs`.
- `WorkPanel` now acts as the layout/controller shell instead of a monolith.
- Specialized stats use content-sized scrolling: the scrollbar only appears when the rows exceed the panel.
- `StatIndex` includes skill-linked stats even when vanilla `showOnPawns` is false, so VSE construction quality is discoverable.
- Skill tooltips expose passion type, multiplier, negative flag, XP and recommendation weights.

## [0.3.0-alpha.196] - 2026-11-19

### Refactor — split Work panel concerns
- Extracted stat rendering, breakdown tooltips and capacity helpers into `WorkPanel.Stats.cs`.
- Extracted skill list, ranking, expertise star, filter and skill tooltips into `WorkPanel.Skills.cs`.
- Specialized stat view height now follows actual content and hides the scrollbar when everything fits.
- Removed the unused legacy `Dialog_ScheduleSave`.
- Removed the unused `NamedStat` helper.
- Preserved the dynamic `StatIndex`, passion detail tooltip and zebra behavior.

## [0.3.0-alpha.195] - 2026-11-19

### Fix — stat scrolling, VSE quality and passion details
- Specialized stats view height now follows the discovered stat count, enabling a real scrollbar.
- Removed the `showOnPawns` exclusion from `StatIndex`; skill-linked hidden-by-default stats such as VSE construction quality are now discoverable.
- Stat tooltips continue to use the live vanilla explanation.
- Skill tooltips now expose passion type, learning multiplier, negative-passion flag, XP and recommendation weights (level 0, per level, minimum).
- Generic stats and specialized stats keep zebra styling.

## [0.3.0-alpha.194] - 2026-11-19

### Feature — dynamic WorkType stats
- Added `StatIndex`, which inverts `StatDef` skill metadata into `SkillDef → StatDef` and `WorkTypeDef → StatDef` maps.
- Cooking now discovers CookSpeed, FoodPoisonChance, ButcheryFleshSpeed, ButcheryFleshEfficiency and other skill-linked stats instead of only one hardcoded fallback.
- Specialized stats list is scrollable, zebra-striped and uses the live stat breakdown tooltip.
- Generic stats remain zebra-striped and use the same breakdown tooltip.
- The fallback `RelevantWorkStat` remains only for a WorkType with no discovered stats.

## [0.3.0-alpha.193] - 2026-11-19

### Feature — stat breakdown tooltips and zebra
- Generic and specialized stat rows now use zebra striping.
- Stat tooltips now show the current final value and the vanilla `StatWorker.GetExplanationFull` breakdown.
- The breakdown is cached and refreshed every 60 ticks; it is only queried while hovering a row.
- This exposes current skill, capacity, factor, offset and mod-part contributions without hardcoded formulas.
- Profile and VSE filters remain in their current validated state.

## [0.3.0-alpha.192] - 2026-11-19

### Fix — skill filter dismissal
- Removed the Close button from the live skill filter.
- The filter now closes with the vanilla X or Escape (`closeOnCancel`).
- Checkbox changes still apply immediately.

## [0.3.0-alpha.191] - 2026-11-19

### Fix — live skill filter
- Skill filter is now live: each checkbox change applies immediately.
- Removed the Apply button; only Close remains.
- Filter flags remain persisted through `AbysmalOrderedWorkSettings`.
- `Expertise` remains conditional on the VSE adapter.

## [0.3.0-alpha.190] - 2026-11-19

### Feature — persistent skill filters and expertise scoring
- Skill filter flags now persist in `AbysmalOrderedWorkSettings` across tab close/reopen and saves.
- Expertise rows inherit their parent skill level and passion when their own level is zero.
- Level-only sorting uses level; passion-only uses passion weights; both use the combined score.
- Expertise rows are included only when the VSE filter is enabled.
- Profile assigned-work rows show skill level, passion and zebra.
- VSE adapter resolves the installed root namespace (`VSE.ExpertiseTrackers`, `VSE.ExpertiseUIUtility`).
- Search label is `Find`.

## [0.3.0-alpha.189] - 2026-11-19

### Feature — Profile row details and working expertise filter
- Profile assigned-work rows now show the best relevant skill level and passion icon with zebra striping.
- The VSE `Expertise` filter checkbox is enabled only when the adapter is available; enabling it now appends expertise rows with star icon, level and tooltip.
- Expertise panel/button remains VSE-owned through reflection.
- Profile button remains offset from the close X.
- Search label remains `Find`.

## [0.3.0-alpha.188] - 2026-11-19

### Fix — VSE API namespace
- Verified the installed VSE 1.7 assembly: trackers and UI live at `VSE.ExpertiseTrackers` and `VSE.ExpertiseUIUtility`, not under `VSE.Expertise`.
- Adapter now tries both the installed root namespace and the newer documented namespace.
- This should enable the Expertise filter/button/star and the VSE panel when VSE is present.
- VSE probing remains throttled to once per 300 ticks, preventing the previous FPS regression.
- Profile `Open details` moved left and schedule cells show hour numbers.

## [0.3.0-alpha.187] - 2026-11-19

### Fix — VSE retry throttling and Profile button
- VSE adapter probing is throttled to once every 300 ticks instead of scanning assemblies every frame when VSE is unavailable.
- This removes the FPS regression caused by repeated type scans.
- Profile `Open details` moved further left so it does not touch the close X.
- Profile schedule shows the hour number inside each colored cell.

## [0.3.0-alpha.186] - 2026-11-19

### Fix — Profile schedule grid and VSE retry
- Profile schedule cells now display the hour number over the assignment color.
- The `Open details` button moved to the top-right so the schedule cannot overlap it.
- VSE adapter no longer permanently caches a failed early resolution; it retries after VSE loads.
- The unavailable log is emitted only once.
- Excel/expertise filter remains conditional on the adapter resolving.
- Search label is `Find`.

## [0.3.0-alpha.185] - 2026-11-19

### Fix — Profile schedule colors and VSE diagnostics
- Profile schedule is now a 6×4 color grid using `TimeAssignmentDef.color`; labels are compact and tooltips show hour/assignment.
- `Open details` stays bottom-right; no automatic dialog.
- Search label shortened to `Find`; button font remains normal.
- Added one-time VSE adapter availability logging for runtime diagnosis.
- VSE adapter lookup falls back to matching type names in loaded assemblies.
- `Expertise` filter/button remains conditional on a successful VSE adapter.

## [0.3.0-alpha.184] - 2026-11-19

### Feature — read-only Profile tab and VSE adapter
- Profile tab no longer auto-opens the detail; it shows read-only Assigned work and Schedule sections with a bottom-right `Open details` button.
- Profile text resets font/alignment so it cannot leak into the Search header or tabs.
- Added optional VSE expertise adapter using reflection only:
  - resolves `VSE.Expertise` trackers and expertise records;
  - lists expertise in the skill area with a star;
  - `Expertise` button opens the VSE-owned panel;
  - filter checkbox becomes available only when VSE is loaded.
- Language pass added English labels for Work, Schedule, Zone, Profile, filters and incapability messages.
- Search reduced another 4 px.

## [0.3.0-alpha.183] - 2026-11-19

### Feature — language pass and Profile summary
- Converted remaining hardcoded Spanish UI labels to English across Work, Schedule, Zone, tabs, picker and impasse messages.
- `Profile` tab now shows read-only Assigned work and Schedule summary instead of an empty launcher panel.
- Kept `Open details` as an explicit secondary action; selecting the tab still opens the detail through `OnOpen`.
- `Incapable` replaces the remaining `Incapaz` labels.
- Profile tab hook uses the corrected Harmony postfix.

## [0.3.0-alpha.182] - 2026-11-19

### Fix — Profile inspect tab hook
- Changed the Harmony postfix to mutate `ref IEnumerable<InspectTabBase>` instead of returning an enumerable; Harmony 3 was treating the return as a pass-through postfix and failing to apply it.
- `Profile` now appends only for living free colonists.
- Search button reduced another four pixels while keeping the English label.

## [0.3.0-alpha.181] - 2026-11-19

### Fix — Profile tab hook and header language
- Patched `Thing.GetInspectTabs` instead of the inherited `Pawn.GetInspectTabs`; this fixes the Harmony undefined-target error that prevented the Profile tab from appearing.
- The Profile tab is appended only for living free colonists.
- Renamed the tab and its body to English (`Profile`, `Open details`).
- Search button now reads `Search` and is wider.
- Skill filter menu and button now use English labels.
- Removed the hardcoded `/20` from skill summaries; max/uncapped XP is reported when no requirement exists.

## [0.3.0-alpha.180] - 2026-11-19

### Fix — avoid hardcoded skill caps
- Removed the `/20` display from the specialized skill summary.
- `SkillRecord.MaxLevel` is a const, not a reliable modded cap; the UI no longer presents it as a universal maximum.
- Skill XP tooltip shows `max / uncapped` when `XpRequiredForLevelUp` is zero.
- Stats remain uncapped values; only capacities are shown as percentages.
- WorkType rows keep the current skill level and passion icon.

## [0.3.0-alpha.179] - 2026-11-19

### Feature — skill filter menu and direct Profile tab
- Replaced the cycling skill filter with a `Filtro` menu containing checkboxes for level, passion, mods and future expertise.
- Added direct `Perfil` inspect tab: selecting it opens the Abysmal Ordered Work detail; its tab body also exposes `Abrir detalle`.
- Added a Harmony postfix to `Pawn.GetInspectTabs` that appends the Profile tab without changing vanilla tabs.
- Capacity stats use live `PawnCapacityDef` values.
- Search button widened by more than 5%; lock shackle alignment adjusted.
- Specialized stat panel displays the relevant skill level and live max level from `SkillRecord.MaxLevel`.

## [0.3.0-alpha.178] - 2026-11-19

### Fix — capacity stats and remaining polish
- Replaced the ineffective `NamedStat` fallback for Manipulation, Sight and Consciousness with `PawnCapacityDefOf` capacity reads.
- WorkType rows show the best relevant skill level and passion icon.
- Specialized stats show the relevant skill level and `/20` cap.
- Removed the `Vacío` brush option; right-click clears a schedule hour.
- Removed zebra from the pawn picker button list.
- Shifted the lock shackle left and widened the search button.
- Fixed arrow navigation by recreating the WorkPanel after the pawn change.
- Search now clears previous selection before selecting the target.

## [0.3.0-alpha.177] - 2026-11-19

### Fix — header polish
- Shifted the lock shackle slightly left to align over the body.
- Widened the pawn search button so `Buscar` is not clipped.

## [0.3.0-alpha.176] - 2026-11-19

### Fix — stats, navigation and final polish
- Generic capacities now really use `PawnCapacityDefOf`; the previous replacements had not persisted.
- WorkType rows show best relevant skill level and passion icon directly.
- Added best-skill summary to specialized stats.
- Removed the `Vacío` brush entry; right-click clears an hour and left-click paints.
- Removed zebra from the pawn picker because its rows are buttons.
- Improved the top-right lock glyph and kept its tooltip.
- Search selection clears prior selection before selecting the current pawn.
- Recreated the WorkPanel after arrow navigation to avoid the NullReferenceException.

## [0.3.0-alpha.175] - 2026-11-19

### Fix — pawn navigation and remaining Work feedback
- Fixed the arrow-navigation NullReference by recreating the WorkPanel after changing pawns.
- Pawn search now clears the previous selection before selecting the new colonist.
- WorkType rows show the best relevant skill level and passion icon directly.
- Capacity stats now read `PawnCapacityDefOf.Manipulation/Sight/Consciousness` instead of missing StatDefs.
- The `Lv+flame` filter group is centered in its button.
- Schedule right-click clears a cell; left-click paints.
- Lock indicator moved to the top-right edge so it remains visible above the tab strip.
- Added a visible best-skill summary to specialized stats.
- Added `Dialog_PawnPicker` search.

## [0.3.0-alpha.174] - 2026-11-19

### Feature — pawn navigation and stat correction
- Fixed the three generic stats that showed `Stat: 0%`: Manipulation, Sight and Consciousness now read PawnCapacityDef values.
- Added all-skill scrolling, flame-based passion filter and centered `Lv+flame` filter.
- Added generic stats under Skills and specialized stats under Givers; hiding Givers expands the specialized stats.
- Added hand-authored stat tooltips and a visible WorkType skill level summary.
- Added right-click clear on schedule cells and the paint/clear hint.
- Added a lock indicator and tooltip for Work/Schedule panel movement.
- Added pawn search and previous/next colonist navigation inside details using the colonist-bar order.
- Save/name sections remain anchored at the bottom of preset dialogs.

## [0.3.0-alpha.173] - 2026-11-19

### Feature — Work skills and stats layout
- All skills are now listed with an independent scroll; the filter only changes their order instead of hiding skills.
- `P` filter now orders positive passions first, then no passion, then negative passions by weight.
- The passion filter uses the flame icon instead of the `P` label.
- Generic stats moved under Skills: Work Speed, Move Speed, Manipulation, Sight, Consciousness and Global Learning Factor.
- Specialized stats moved under Givers; when Givers is hidden the specialized stats expand to fill that column.
- Added hand-authored tooltips for generic and WorkType-specific stats.
- Empty is now a valid schedule brush and can be selected to clear painted hours.
- Save/name sections in Work and Schedule preset dialogs are anchored at the bottom.
- Schedule metadata initialization from alpha.172 remains.

## [0.3.0-alpha.172] - 2026-11-19

### Fix — schedule metadata initialization
- `SchedulePreset.SlotMods` is initialized to 24 entries at construction, matching `Slots`.
- Fixes `ArgumentOutOfRangeException` in `ScheduleAdapter.CaptureCurrent` when opening Horario.
- Prevents the cascading `BeginScrollView`/`EndScrollView` errors caused by that exception.

## [0.3.0-alpha.171] - 2026-11-19

### Feature — scheduler redesign
- Schedule header is now `Load`, `New`, `Copy current`, `Save`, `Apply to pawn`; the old Load/Name labels are gone.
- `Load` opens the same list-style picker as Work and loads the preset into the editor; `Apply to pawn` is the explicit confirmation.
- `Save` writes the draft without applying it to the pawn.
- Empty slots are now allowed and mean no schedule change for that hour; only non-empty slots are applied.
- `Vacío` is available in the brush menu to clear a slot.
- Schedule presets use schema 2 with compact `mods` and `slotMods` metadata; schema 1 remains readable.
- Missing non-empty assignment defs are replaced with `Anything` on apply; empty slots are skipped.
- New schedule save dialog closes after save and defaults to the colonist name.

## [0.3.0-alpha.170] - 2026-11-19

### Fix — WorkType Changed markers after reopening
- All WorkType giver drafts and baselines are now loaded when the detail panel initializes, not only the preselected WorkType.
- This makes `Changed` markers visible for every WorkType with a giver override after closing and reopening the panel.
- Preset metadata from alpha.169 is included: compact unique mod list, WorkType mod indices, giver mod indices and WorkType labels for diagnostics only.
- Presets remain literal for WorkTypes; new givers append at the end.

## [0.3.0-alpha.169] - 2026-11-19

### Feature — compact preset metadata
- Work presets now use schema 2 but still accept schema 1.
- Added a unique `mods` list containing only package IDs referenced by the preset; no full modpack dump.
- Added `workTypeMods` and `giverMods` as index maps into that list.
- Added `workTypeLabels` for diagnostics and future rename detection.
- Metadata is diagnostic only; `defName` remains the application identity.
- WorkType policy remains literal: new/omitted types stay at priority 0.
- New givers are still appended to the end of their WorkType group; deletions/moves are skipped safely.

## [0.3.0-alpha.168] - 2026-11-19

### Fix — Work preset dialog lifecycle
- Save now closes the preset dialog after writing.
- The save name defaults to the selected colonist's name for quick saves.
- Load is deferred until after the list scroll view ends, fixing the `BeginScrollView`/`EndScrollView` error in the log.
- Loading a preset still applies immediately and reports success.
- Schedule save/load is planned to follow the same list + immediate-load structure.

## [0.3.0-alpha.167] - 2026-11-19

### Feature — Work preset save/load
- Added `Save` and `Load` buttons beside the `Trabajo` title.
- Presets are named JSON files under `AbysmalOrderedWork/WorkPresets`.
- A preset stores the active WorkType order and each WorkType's WorkGiver order; clothing remains separate.
- Loading replaces the pawn's WorkType and WorkGiver state and reports success with a message.
- Save/Load lists support overwrite, delete and immediate load.
- Zone changes now apply immediately; `Apply zone` and the last-applied line were removed.
- Skill tooltips use VSE `learnRateFactor` when available.
- Givers toggle has an active tint; section separators are neutral gray; XP bars have a white border.
- Time hotkeys attempt to play the vanilla time-control sound.

## [0.3.0-alpha.166] - 2026-11-19

### Fix — zone auto-apply and Work polish
- Zone tab now applies the selected area immediately; `Apply zone` and the last-applied line were removed.
- Skill multiplier now reads VSE's `learnRateFactor` when available; vanilla learning factors remain the fallback.
- Givers toggle has an active tint while the column is open.
- Added a green separator between WorkType active/incapable and Giver list/stats sections.
- Added a white border to the XP bar.
- Time hotkeys now attempt to play the vanilla time-control sound in addition to changing speed.

## [0.3.0-alpha.165] - 2026-11-19

### Fix — Work panel performance and hotkeys
- Cached WorkType, giver and skill tooltips; only rebuild on policy changes or a 60-tick skill refresh.
- Tooltips are now built only while the row is hovered.
- Added a white border to the skill XP bar.
- Selected WorkType rows use green; active drag uses blue; drop target appears only after real movement.
- Added `1`–`4` and Space time controls while the detail window is open.
- Shortened `Recommend` to `Recom.` and tightened `Givers`/`Agregar`.
- `Reset all` turns red while waiting for its second confirmation.
- Giver descriptions are read from `WorkGiverDef.description`.

## [0.3.0-alpha.164] - 2026-11-19

### Fix — Work panel visual feedback pass 3
- Selected WorkType rows now use green; only an actively dragged row uses blue.
- Shortened `Recommend` to `Recom.`, tightened `Givers`, and removed the `+` from `Agregar`.
- `Reset all` turns red in its confirmation state.
- Removed truncated passion text from Top 5 skills.
- Added XP progress bars and a skill tooltip with passion type, learning multiplier and current/required XP.
- WorkType tooltip now lists relevant skills and effective giver positions, marking overrides with `*`.
- Added giver tooltips using `WorkGiverDef.description`, verb and emergency flag.
- Save/load UI and scheduler naming changes remain deferred.

## [0.3.0-alpha.163] - 2026-11-19

### Refactor — Work panel layout and drag lists
- Added `WorkPanelLayout` as the single source for header, body, column and stacked rects.
- Added `UiDragList` for consistent row drawing, scroll, selection, drag/drop and commit.
- WorkTypes and WorkGivers now use the same list component, fixing the scroll/hitbox selection mismatch.
- Moved WorkType-specific stats to the lower 30% of the Givers column.
- Top 5 now lists skills, not WorkTypes; filters remain Lv, P and Lv.P.
- Removed Apply/Cancel; WorkType and WorkGiver changes are committed immediately.
- Moved Recommend next to Givers.
- Reset all WorkGivers now uses a two-step confirmation, expires after 5 seconds, and sits next to the selected Reset.
- Restored Changed markers in both WorkType rows and Giver rows.

## [0.3.0-alpha.162] - 2026-11-19

### Fix — Work panel visual feedback pass 2
- Moved WorkType-specific stats to the bottom 30% of the WorkGiver column.
- Kept Top 5 WorkTypes as the full metadata column; no search button.
- Fixed drag feedback so the green target only appears after real drag movement; blue remains the dragged row.
- Removed giver-row `Changed` labels and the header `Changed` label.
- WorkType rows now show `Changed` only when that WorkType's WorkGiver order differs from the global JSON baseline.
- Apply/Cancel now compare against the last saved per-pawn draft, not against the global baseline, so they stay disabled when nothing was edited.
- Guarded all stat reads to avoid the work-table stat crash.

## [0.3.0-alpha.161] - 2026-11-19

### Fix — Work editor feedback pass
- Removed the WorkType per-row `Changed` marker; only WorkGiver rows compare against the global JSON order.
- Replaced per-row giver chevrons with a single `Givers` column toggle; selecting a WorkType opens the giver column for that type.
- WorkType rows now accept drag from the row or handle and show a drag/drop tint; WorkGivers got the same tint.
- `Top 5 trabajos` now lists WorkTypes by level, passion or combined recommendation score (without pins); the search button was removed.
- Fixed the `DrawStats` NullReferenceException caused by evaluating the work-table-only cooking stat on a pawn.
- Stats reads are now guarded and use pawn-safe stats.

## [0.3.0-alpha.160] - 2026-11-19

### Feature — per-pawn Work editor
- Added the `Trabajo` detail tab with a self-contained three-column editor.
- WorkTypes: drag order, add capable types, remove to priority 0, per-row `Changed`, and a 70/30 active/incapable split.
- WorkGivers: per-WorkType drag order, per-row `Changed`, selected reset and a separated global reset; givers are never deleted.
- WorkGiver overrides are now persisted per pawn in `PawnWorkOrder.workGiverOrders` and use the global JSON profile as the reset baseline.
- Added `Recommend` for the WorkType draft without touching WorkGiver overrides.
- Added a read-only metadata column with top 4 relevant skills, level/passion filter modes, WorkType-aware search, and basic relevant stats.
- `WorkPanel` is self-contained for future grid hosting.

## [0.3.0-alpha.159] - 2026-11-18

### Debug spike — per-pawn WorkGiver order
- Added an opt-in diagnostics spike that reorders Hauling WorkGivers for one selected pawn.
- Uses Harmony postfixes on `WorkGiversInOrderNormal` and `WorkGiversInOrderEmergency`; it does not mutate `priorityInType` or any global def.
- Added Mod Settings controls to apply, log and clear the spike for the selected pawn.
- Added `[AbysmalOrderedWork][Spike]` logs for the applied order and the first runtime reorders.
- External/non-target WorkGivers keep their original positions; only the target WorkType group is reordered.

## [0.3.0-alpha.158] - 2026-11-18

### Refactor — single optional VSE adapter
- Removed the duplicate VSE reflection and visual API from `WorkTypePaletteView.Passion`.
- `PassionSource` now owns optional VSE labels, icons, work-box icons and colour names; it caches the reflection API once.
- VSE/Alpha Skills remains optional: without it, vanilla passion icons and labels still work.
- No new hard dependency; no Harmony patch added.
- VSE is still not referenced by the project.

## [0.3.0-alpha.157] - 2026-11-18

### Feature — pawn detail status
- Overview now summarises work, schedule and clothing presets plus override and zone counts.
- New `Overrides` tab lists work, schedule, hourly-work and clothing overrides with their source.
- New `Ropa` tab shows the vanilla apparel policy, worn apparel, stored clothing preset and clothing overrides read-only.
- Clothing application remains intentionally pending; the panel reports stored policy without pretending it is applied.

## [0.3.0-alpha.156] - 2026-11-18

### Refactor — code ownership cleanup
- `RulesUI` split into `RulesTab`, `GeneralTab` and `ProfilesPanel` partials.
- `Order` split into `OrderEditor` and `GiverOrder` partials.
- Removed unused `UiGrid` and `UiSection` helpers.
- Removed the last obsolete `DrawTabMarker`.
- Previous action-button and zebra behavior remains.

## [0.3.0-alpha.155] - 2026-11-18

### Refactor — single action-button dependency
- Removed the `DrawActionButton` alias; all mod partials call `UiButtonBar.Button` directly.
- Split/Merge, Order and Zone action buttons regained contextual tooltips.
- No visual or behavioral change beyond tooltips.
- CodeGraph retains one button implementation to locate.

## [0.3.0-alpha.154] - 2026-11-18

### Fixed — Reset recommendation weights state
- Actually wired `PassionWeightPolicy.HasChangesFromDefaults` into the Reset button.
- Reset is disabled when current entries match the current defaults.
- Reset is enabled when a weight differs or an extra removed-mod entry exists.
- Added a temporary completion message and state-specific tooltip.
- No scoring changes.

## [0.3.0-alpha.153] - 2026-11-18

### Added — Reset recommendation weights state
- `PassionWeightPolicy.HasChangesFromDefaults` compares current entries against the current defaults, including extra removed-mod entries.
- Reset is disabled and tooltip explains "already match defaults" when there are no changes.
- Reset uses `UiButtonBar` and reports a temporary completion message when it runs.
- No behavior changes to scoring.

## [0.3.0-alpha.152] - 2026-11-18

### Fixed — enabled buttons now pass the real label
- The enabled branch was still calling `Widgets.ButtonText` with an empty label; the disabled branch drew the overlay text. That produced the inverted result.
- Enabled: native button with the real label.
- Disabled: native atlas tinted dark, empty native label, normal label drawn on top.
- No behavior changes.

## [0.3.0-alpha.151] - 2026-11-18

### Fixed — enabled buttons keep their labels
- `UiButtonBar.Button` only uses the empty native button plus overlay when disabled.
- Enabled buttons pass the real label directly to `Widgets.ButtonText`.
- Disabled body tint and normal text from .150 are preserved.
- No behavior changes.

## [0.3.0-alpha.150] - 2026-11-18

### Fixed — native disabled button shape restored
- Disabled action buttons no longer use flat `CustomButtonText`.
- They draw the native button atlas with a dimmed `GUI.color`, then redraw the label in normal white.
- This restores the rounded native body and removes the custom hover-gold label behavior.
- All action buttons continue through `UiButtonBar.Button`.
- No behavior changes.

## [0.3.0-alpha.149] - 2026-11-18

### Fixed — CustomButtonText uses the correct API for disabled body tint
- Disabled action buttons now use `Widgets.CustomButtonText` with explicit background, text, border and fill colors.
- The body is darkened, the label stays normal white, and border size is zero (no thin internal line).
- Enabled buttons remain native `Widgets.ButtonText`.
- Passion tooltip hit-testing now uses the screen-space row rect instead of `Mouse.IsOver` inside the scroll group.
- No behavior changes.

## [0.3.0-alpha.148] - 2026-11-18

### Fixed — disabled button body tint without dimming text
- Disabled action buttons now render the native button background with a dark `GUI.color` tint, then draw the label in normal white on top.
- This changes the body tint instead of only dimming the letters.
- Applied through the single `UiButtonBar.Button` implementation to all action buttons.
- No behavior changes.

## [0.3.0-alpha.147] - 2026-11-18

### Fixed — disabled button body tint and passion tooltip hit test
- Disabled action buttons tint the button background through `GUI.backgroundColor`, not only the label.
- `UiButtonBar` is the single action-button implementation; Work order, Split/Merge, Profiles, Diagnostics, Zone, Details, Recommend and Search filters use it.
- Search `Filter: Line` and `Clear` now use the same disabled body tint.
- Passion row tooltip hit-testing uses the screen-space row rect after accounting for the scroll viewport; this prevents the tooltip from appearing over Split/Merge buttons.
- No behavior changes.

## [0.3.0-alpha.146] - 2026-11-18

### Fixed — single disabled renderer and Search button tint
- `DrawActionButton` now delegates to `UiButtonBar.Button`; no duplicated implementation remains.
- `UiButtonBar.Button` uses `GUI.enabled`, so disabled Work order, Split/Merge, Profiles, Diagnostics, Zone, Details and Recommend all share the same native dimming.
- Search `Filter: Line` and `Clear` now use `UiButtonBar.Button` instead of local GUI.enabled blocks.
- Native tooltips remain on disabled buttons.
- No behavior changes.

## [0.3.0-alpha.145] - 2026-11-18

### Fixed — disabled state now uses GUI.enabled
- `UiButtonBar.Button` wraps the native button with `GUI.enabled`, so disabled actions are visually dimmed and non-interactive.
- Details and Recommend top controls now use `UiButtonBar`; disabled state matches Schedule/Apply and config actions.
- Consolidated the duplicate action-button implementations; CodeGraph confirms one `DrawActionButton` plus one `UiButtonBar.Button`.
- Existing tooltips remain available while disabled.
- No behavior changes when enabled.

## [0.3.0-alpha.144] - 2026-11-18

### Fixed — single action button implementation
- Removed the duplicate `DrawActionButton` overload from Schedule; all actions now resolve to `UiButtonBar.Button`.
- `UiButtonBar.Button` is a single native `Widgets.ButtonText` wrapper with optional tooltip.
- Split/Merge Add/Cancel, Work order, Profiles, Diagnostics and Zone now share one enabled/disabled representation.
- Added disabled explanations for Add split/Cancel draft.
- Removed custom borders/backgrounds responsible for the thin line over disabled buttons.
- No behavior changes.

## [0.3.0-alpha.143] - 2026-11-18

### Fixed — all action buttons use native vanilla states
- `DrawActionButton` is now a thin wrapper over `Widgets.ButtonText(active)` with optional tooltip.
- Removed the custom black background/border that caused thin lines and inconsistent disabled rendering.
- Profiles, Diagnostics, Work order, Split/Merge, Order and Zone now share the native gold/dark button style.
- Split/Merge Add/Cancel now expose tooltips.
- Zebra, deferred passion tooltips and work order draft remain.

## [0.3.0-alpha.142] - 2026-11-18

### Fixed — unified vanilla action buttons, deferred passion tooltips and visible zebra
- `DrawActionButton` and `UiButtonBar` now use native `Widgets.ButtonText` states: gold enabled, dark disabled, no custom black outline.
- Work order Apply/Cancel use the same action style and disabled tooltips.
- Passion row tooltips are collected inside the scroll group and submitted after `GUI.EndGroup`, preventing tooltip bleed into Split/Merge Apply buttons.
- Zebra alpha is now 0.085 and is actually applied to passion rows, Work order, Diagnostics, Split/Merge and Order rows.
- Passion list still uses 10 visible rows.

## [0.3.0-alpha.141] - 2026-11-18

### Changed — visible outlined action buttons and stronger zebra
- `DrawActionButton` now uses a dark outlined surface for both enabled and disabled states; text stays bright when enabled and muted when blocked.
- Work order, Split/Merge, Order, Profiles, Diagnostics and Zone use that same action style.
- Zebra alpha increased from 0.035 to 0.085 so alternating rows are actually visible.
- Work order Apply/Cancel receive disabled-state tooltips.
- This is a visual-only batch; no behavior changes.

## [0.3.0-alpha.140] - 2026-11-18

### Added — zebra giver lists, unified disabled actions and action tooltips
- Zebra rows applied to Split/Merge giver columns and Order giver lists.
- Work order Apply/Cancel, Order Apply/Cancel, Profiles and Diagnostics actions now use the same `DrawActionButton` visual, including the dark disabled state.
- Disabled action tooltips explain why they are unavailable.
- Split/Merge draft actions expose their warning or save/cancel intent as a tooltip.
- Work type order remains draft-only until Apply.

## [0.3.0-alpha.139] - 2026-11-18

### Added — zebra rows and safe Work type order draft
- Work type order is now a local draft with Changed status, Apply work order and Cancel work order.
- Drag only edits the draft; nothing is written until Apply.
- Zebra backgrounds added to Work type order, passion weights and Diagnostics rows.
- Diagnostics checkboxes now carry explicit tooltips.
- Shared `UiZebra` helper added; colors remain in `UiColors`.
- Profiles spacing and Zone fixed map width remain.

## [0.3.0-alpha.138] - 2026-11-18

### Fixed — exact giver-column color, Profiles spacing and Zone map width
- `UiColors.ColumnBackground` now matches the surface actually used by Split/Merge columns.
- Split/Merge column surface and Order background use the same `UiColors` constant.
- Profiles adds 6/6/4px gaps between selector, Save-as field and action buttons.
- Zone map uses a fixed 48px label + 230px map button via `UiTable`; no stretching.
- CodeGraph index synced locally after the refactor.
- No functional changes.

## [0.3.0-alpha.137] - 2026-11-18

### Added — shared UI colors and layout corrections
- Added `UiColors` as the shared palette for panel body, column background, column headers, warnings, disabled text and empty cells.
- Order giver columns use the same column color as Split/Merge.
- Profiles section gets breathing room before/after its content.
- Zone map selector uses fixed 48px label + 230px map button from `UiTable`; it no longer stretches.
- CodeGraph index initialized locally; `.codegraph/` ignored by Git.
- Split/Merge/Order tabs remain native; no functional changes.

## [0.3.0-alpha.136] - 2026-11-18

### Fixed — Order column contrast, Profiles spacing and Zone map width
- Order giver columns use a darker background so they contrast with the section.
- Profiles panel gets vertical breathing room inside its collapsible section.
- Zone map selector uses a fixed 230px column from `UiTable` instead of a relative flex width; it no longer stretches.
- `.codegraph/` added to `.gitignore`; local CodeGraph index initialized for AbysmalOrderedWork.
- No functional changes.

## [0.3.0-alpha.135] - 2026-11-18

### Fixed — column backgrounds and delete footer alignment
- Added column backgrounds to Split, Merge and Order giver panels so their extent is visible.
- Delete confirmation footer is anchored to the bottom edge, matching the normal name/Save footer position.
- Zone Apply/Manage remain compact fixed-width buttons.
- No functional changes.

## [0.3.0-alpha.134] - 2026-11-18

### Refactor — finish Zone, Save footer and General actions
- Zone now lays out its rows with `UiRows`, map columns with `UiFlex`, and Apply/Manage with `UiButtonBar`.
- Save delete footer uses `UiInset`, `UiRows`, `UiFlex` and `UiButtonBar`.
- General diagnostics/danger actions use `UiButtonBar`.
- Split/Merge/Order mode selector remains native `UiTabBar`; split fields use `UiFieldRow`.
- No behavior changes intended.

## [0.3.0-alpha.133] - 2026-11-18

### Refactor — Zone, Save footer and General actions
- Zone Apply/Manage now use `UiButtonBar` while preserving the existing zone behavior.
- Save-delete footer uses `UiInset`, `UiRows` and `UiFlex`.
- General Diagnostics/Danger buttons use `UiButtonBar`.
- Split/Merge/Order tabs remain native `UiTabBar`; Overview remains on `UiFlex`.
- No behavior changes intended.

## [0.3.0-alpha.132] - 2026-11-18

### Refactor — Split/Merge/Order tabs and Overview columns
- Split/Merge/Order mode selector now uses native `UiTabBar`/`TabDrawer` tabs instead of ordinary buttons.
- Split name/description use `UiFieldRow`.
- Order columns and Apply/Cancel use `UiFlex`/`UiButtonBar`.
- Details Overview table columns use `UiFlex`; skill/status alignment no longer depends on manual widths.
- Existing split refresh, metadata and config behavior remain.

## [0.3.0-alpha.131] - 2026-11-18

### Refactor — Profiles panel uses layout helpers
- Save-as row now uses `UiFieldRow`.
- Save profile and Write pending actions use `UiButtonBar`.
- Removed the last manual label/text-field X offsets in the Profiles panel.
- No behavior change; internal config inset and collapsible sections remain.

## [0.3.0-alpha.130] - 2026-11-18

### Fixed — real config inset and compact Save
- Config now actually wraps `Listing_Standard` in a 16px inset scroll body; the previous body inset had not compiled into the running view.
- Save dialog height is calculated from preset count and its list stops above the name row; the oversized empty bottom is removed.
- Schedule grid now derives hour column width from `UiGrid`.
- Config keeps native Cerrar with bottom padding; Details/Save keep only native X.
- Collapsible sections and Diagnostics grouping remain.

## [0.3.0-alpha.129] - 2026-11-18

### Fixed — actual config margin and Save height
- Config scroll body is now really inset by 16px before `Listing_Standard` begins; the previous body.ContractedBy edit had not been applied.
- Save dialog row layout now really uses `UiTable`; no stale xMax offsets remain.
- Save dialog height formula and list height leave only a normal bottom margin instead of a large empty area.
- Config tabs/body and native Cerrar spacing remain.

## [0.3.0-alpha.128] - 2026-11-18

### Changed — internal margins, Save sizing and git hygiene
- Config content now has a real 14px internal inset inside its body; tabs touch the body.
- Save dialog height adapts to preset count, removing the large empty lower area.
- Added `.editorconfig` with LF endings and C# indentation.
- Added `.githooks/pre-commit` structural checks for whitespace, conflict markers and staged bin/obj files.
- Normalized text files to LF; CRLF-only status noise is gone.

## [0.3.0-alpha.127] - 2026-11-18

### Changed — spacing and section order
- Save dialog is shorter, releasing unused bottom space; its list still scrolls.
- Config scroll content inset increased to 14px and section content has more breathing room.
- Details content inset increased to 12px.
- Verbose diagnostics and Palette stress test moved into Diagnostics.
- Allow empty origin moved into Split / Merge / Order as its first option.
- Manual Close remains removed from Details and Save dialog; Config keeps RimWorld's native Cerrar with bottom padding.

## [0.3.0-alpha.126] - 2026-11-18

### Changed — Save dialog uses UiTable
- Schedule preset rows now derive name/date/Overwrite/Delete widths from `UiTable`.
- Removed the last manual xMax offsets in that row.
- Collapsible Config sections and native close spacing remain.

## [0.3.0-alpha.125] - 2026-11-18

### Fixed — Config sections and native close spacing
- Applied real collapsible sections to Rules and General.
- General grouped into Core settings, Profiles, Diagnostics and Danger zone.
- Added bottom content padding so RimWorld's native Cerrar button no longer cuts the final text.
- Removed the manual Close buttons from Details and the Save dialog; both use the native X.
- Kept Config's native Cerrar because it belongs to RimWorld's mod settings window.
- Split metadata remains in Order mode; no new layout components without evidence.

## [0.3.0-alpha.124] - 2026-11-18

### Added — collapsible sections and close cleanup
- Config now exposes actual collapsible sections with title, +/- and divider.
- Removed the duplicate manual Close buttons from the pawn Details and Save dialog; both rely on the native X.
- Kept native Close on RimWorld's mod settings window.
- Sections: Rules, Work types and order, Recommendation pins, Recommendation passion weights, Split/Merge/Order.
- Added `UiCollapsibleSection` and section state in the mod settings view.

## [0.3.0-alpha.123] - 2026-11-18

### Added — collapsible config sections
- Added `UiCollapsibleSection`: title, +/- control and divider.
- Config sections are now collapsible: Work types and order, Recommendation pins, Recommendation passion weights, Split/Merge/Order.
- `PassionWeightsView` can omit its duplicate internal title when hosted in a section.
- Kept only high-evidence layout helpers; skipped low-evidence wrappers.

## [0.3.0-alpha.122] - 2026-11-18

### Added — focused layout components
- Added `UiFlex` for weighted columns.
- Added `UiSection` for header + inset body sections.
- Added `UiFieldRow` for label/field alignment.
- Added `UiButtonBar` for enabled/disabled action buttons.
- Split metadata now uses `UiFieldRow`/`UiButtonBar`.
- Kept `UiInset`, `UiRows`, `UiGrid`, `UiTable` and `UiTabBar`; skipped low-evidence `UiWrap`, `UiCard`, `UiBadge`, `UiDivider` and `UiScroll`.

## [0.3.0-alpha.121] - 2026-11-18

### Fixed — stale giver-order panel after split/merge/mode switch
- Added `ResetGiverOrderDraft` to invalidate the draft, origin snapshot and cached WorkType.
- Split, Merge, mode switches, Profile Restore/Delete and WorkType selection now reset the draft immediately.
- Split and Merge save paths refresh Order mode without requiring a WorkType round-trip.
- Config tab/body spacing, split metadata and restore/delete messages from .120 remain.

## [0.3.0-alpha.120] - 2026-11-18

### Added — layout wrapper and split metadata
- Added `UiTabBar`, the tab/body wrapper over native `TabDrawer`.
- Details and Config tabs now use the wrapper; tab body and content share the same top.
- Added split metadata editing in Order mode for custom split WorkTypes: label, description and readonly defName.
- Restore and Delete split now emit temporary messages.
- Layout primitives and native tab wrapper are ready for migration of Save dialog, Schedule and Zone.

## [0.3.0-alpha.119] - 2026-11-18

### Changed — tab/body flush and layout spacing
- Details tabs now sit directly above the content body; content gets an 8px inner margin.
- Config tabs/body now share the same top edge; content is inset by 8px.
- Config tabs moved down to clear the window title.
- Added restore/delete split feedback and saved/overwritten/deleted preset messages.
- Added layout primitives (`UiInset`, `UiRows`, `UiGrid`, `UiTable`) as the base for the next refactor.

## [0.3.0-alpha.118] - 2026-11-18

### Added — layout primitives and restore/delete feedback
- Added IMGUI layout helpers: `UiInset`, `UiRows`, `UiGrid`, `UiTable` under `Source/UI/Layout`.
- These are the base for migrating dense panels away from hardcoded Rects.
- Added temporary messages for config Restore and Delete split actions.
- Native tabs, compact labels, date column, duplicate overwrite and title/config spacing from .117 remain.

## [0.3.0-alpha.117] - 2026-11-17

### Changed — tab/body spacing and feedback
- Removed the heavy body tint from the pawn Details panel.
- Config body now meets the tab strip directly and content is inset by 8px.
- Details content is inset from the panel edge; tabs remain below the title.
- Added temporary completion messages for Save, Overwrite, Delete, config reset, Split, Merge and Giver order.
- Presets keep native tabs, date column, duplicate-name overwrite and owner-name fallback.
- Schedule drag is disabled on the Horario tab; native drag remains available on Overview/Zona.

## [0.3.0-alpha.116] - 2026-11-17

### Changed — tab spacing, body and schedule drag policy
- Native tabs are moved down so their rounded top no longer covers the title.
- Added a lighter body background below the tabs in Details and Config.
- Details now toggles native `draggable`: enabled on Overview/Zona, disabled while Horario is active.
- Removed the failing custom title drag path; no content-drag interception remains.
- Save dialog date column and duplicate-name overwrite remain in place.

## [0.3.0-alpha.115] - 2026-11-17

### Changed — native tabs, date layout and duplicate preset names
- Tabs now use RimWorld `TabDrawer`/`TabRecord` for vanilla rounded atlas and colors.
- Schedule save rows widen the date column; old presets use file modification time when ModifiedUtc is absent.
- Loading presets deduplicates by name, keeping the newest record.
- Saving a duplicate name overwrites the existing preset instead of creating another.
- Empty name on Overwrite uses the selected preset name; opening Save from an unnamed pawn uses the pawn name.
- Detail window uses native draggable=false plus `GUI.DragWindow` only on the title strip.

## [0.3.0-alpha.114] - 2026-11-17

### Changed — native RimWorld tabs and title-only window drag
- `OrderedTabStrip` now wraps `Verse.TabDrawer` and `Verse.TabRecord`; tabs use the vanilla rounded atlas, border and selected color.
- Details uses native tabs; Config uses native tabs.
- Window uses `draggable=false` and `GUI.DragWindow` only on the title strip.
- Window minimum/resize remains native through WindowResizer; content cannot start a window drag.
- Save/Overwrite: empty name uses the selected preset; duplicate names overwrite; fallback owner name is passed when opening Save.
- Schedule presets display ModifiedUtc, with filesystem fallback for old files.
- Delete remains a labelled button with opaque inline confirmation.

## [0.3.0-alpha.113] - 2026-11-17

### Fixed — title-only drag, tabs and schedule naming
- Detail window now disables native dragging and uses `GUI.DragWindow` only on the title strip.
- Shared large tab strip is active in Details and Config.
- Schedule Save uses the selected preset name when empty; saving a duplicate name overwrites instead of creating duplicates.
- Presets load a fallback modification timestamp from the file and write ModifiedUtc on save.
- Delete remains a labelled button with an opaque inline confirmation footer.
- Compact W/J/S/M/A labels and tooltips remain.

## [0.3.0-alpha.112] - 2026-11-17

### Fixed — tab strip, content isolation and unnamed overwrite
- Pawn detail now uses the shared large tab strip; Settings already uses it.
- The whole content area below the title consumes mouse drag, limiting native Window drag to the title bar.
- Schedule cells also consume paint drag.
- Overwrite no longer requires the name field: it uses the selected preset name when the field is empty.
- Delete uses the opaque inline confirmation footer.
- Schedule labels remain compact with full tooltips.

## [0.3.0-alpha.111] - 2026-11-17

### Changed — native window and shared tab strip
- Adopted the BetterInfoCard approach for the panel: native `draggable=true`, `resizeable=true`, and `WindowResizer.minWindowSize` via reflection.
- Removed custom title drag and per-frame windowRect minimum fighting.
- Clears `Widgets.mouseOverScrollViewStack` when window size changes.
- Schedule cells consume mouse drag so native window dragging is not started from the timetable.
- Added `OrderedTabStrip` with a vanilla-like selected-tab underline; used in pawn detail and mod settings.
- Schedule Delete is a normal button with an opaque inline confirmation footer.
- Overwrite falls back to the selected preset name when the name field is empty.
- Compact schedule labels use W/J/S/M/A at narrow widths with full tooltips.

## [0.3.0-alpha.110] - 2026-11-17

### Fixed — compact schedule cells and delete footer
- Schedule cells use one-letter labels at narrow widths and full labels only when they fit; tooltips keep the full assignment.
- Delete confirmation is drawn as an opaque footer and temporarily hides the name/Save/Close row, removing the visual overlap behind Confirm/Cancel.
- Preset rows keep separate Overwrite/Delete buttons.

## [0.3.0-alpha.109] - 2026-11-17

### Fixed — evidence-based schedule dialog and window
- Logs showed Delete/Overwrite clicks reached the dialog but no save/delete completed.
- Overwrite now falls back to the target preset name when the name field is empty.
- Delete uses an inline confirm/cancel step instead of a separate modal that was not appearing.
- Save dialog rows reserve space for the normal Delete button; the trash hitbox is gone.
- Title drag now uses held-mouse movement, not only the MouseDrag event.
- Minimum size is applied through WindowResizer when available; manual clamp is fallback only.
- Zone buttons are rebalanced: map 230, area 300, Apply and Manage 130 each.
- Hours are centered and alternate; rows retain tooltips.

## [0.3.0-alpha.108] - 2026-11-17

### Fixed — explicit buttons and window resizing
- Schedule preset Delete is now a normal labelled button; no trash icon hitbox.
- Save rows reserve separate space for Overwrite and Delete.
- Zone section has a separate `Mapa:` label, a larger map button, a wider area selector, and Apply/Manage on one row with equal widths.
- Detail window uses a reflected WindowResizer minimum of 500x700, avoiding per-frame minimum fights.
- Title drag also accepts the local title rectangle; dragging the schedule must not move the window.
- Scheduled hours use centered headers and alternating column tints.

## [0.3.0-alpha.107] - 2026-11-17

### Fixed — window movement and schedule clarity
- Detail window now uses a custom title-only drag with `draggable = false`; dragging the schedule no longer moves the window.
- Minimum size raised to 500x700 and clamped to the screen maximum.
- Content leaves bottom space for Close and scrollbars; hour labels are centered and columns alternate.
- Added explicit working click path and logs for Save-dialog Overwrite/Delete; Delete still asks for confirmation.
- Save dialog no longer inherits a stale draft name when the parent name is empty.
- Zone Apply/Manage are on the same row with equal widths; map/area controls were compacted.
- Missing area fallback remains active and disables Apply.

## [0.3.0-alpha.106] - 2026-11-17

### Fixed — schedule dialog and panel interaction
- Schedule hour headers are centered and alternate column backgrounds improve readability.
- Save dialog row selection no longer consumes clicks meant for Overwrite/Delete; actions now close or refresh correctly.
- The save dialog no longer inherits a stale draft name when the parent name is empty.
- Schedule `Overwrite` and `Delete` have working callbacks and logs.
- Detail window sets `draggable`, clamps to 300x300, and clamps to the screen maximum.
- Tabs fit the minimum width; schedule/zone content scrolls when the window is resized.
- Missing schedule preset falls back to the current timetable; missing zone falls back to the current applied area and disables Apply.

## [0.3.0-alpha.105] - 2026-11-17

### Safety and UI fixes
- Missing schedule preset: resolver falls back to the pawn's current timetable; the link is preserved.
- Missing zone area: binding is preserved, UI falls back to the current applied area and Apply is disabled until an existing area is chosen.
- Missing defs and links are skipped without deleting stored references.
- Schedule rows now show hour labels and full assignment tooltips.
- Save dialog row selection no longer overlays the Overwrite/Delete buttons; Overwrite and Delete close/refresh correctly and Delete asks for confirmation.
- Schedule save dialog inherits the current name.
- Zone section was compacted (map/area/apply/manage buttons).
- Modded assignment colors fall back to a deterministic generated color when the def color is missing.
- Tab widths fit the 300px minimum; detail window clamps to 300x300.

## [0.3.0-alpha.104] - 2026-11-17

### Changed — schedule save/load dialog and window behavior
- Schedule Save now opens a vanilla-style dialog with search, preset rows, per-row Overwrite, delete confirmation and a bottom Save/Close bar.
- The save dialog inherits the current schedule name.
- Delete requires confirmation and no longer leaves a disabled row artifact.
- Modded TimeAssignmentDef colors fall back to a deterministic generated color when the def color is missing.
- Detail window explicitly enforces a 300x300 minimum and logs draggable/resizable/min-size state in verbose mode.
- Zone picker remains limited to Area_Allowed and Area_Home.

## [0.3.0-alpha.103] - 2026-11-17

### Changed — save dialog, colors and zone filtering
- Schedule Save now opens a dialog with Save as new, Replace, Delete and Cancel.
- Schedule Save/Apply use the standard disabled visual state; Apply is enabled only by real timetable changes.
- Assignment cells use the original `TimeAssignmentDef.color`, fixing the Work color mismatch.
- Zone Apply is disabled until the selected area differs from the applied area.
- Zone picker is restricted to `Area_Allowed` and `Area_Home`; built-in roof/pollution/snow areas are excluded.
- Zone management button is renamed to `Manage zones`.
- Detail panel is explicitly draggable/resizable with a 300x300 minimum; content scrolls when resized.
- Added verbose logs for schedule save/replace/delete and zone area enumeration.

## [0.3.0-alpha.102] - 2026-11-17

### Changed — detail panel ergonomics
- Detail window is draggable, resizable and clamped to a 300x300 minimum.
- Schedule and Zone content use scroll views when the window is small; the schedule keeps a minimum content width.
- Schedule Load/New/Copy/Name/Save/Apply are in two rows to reduce density.
- Cell labels are compact (`Any`, `Med`, etc.) with full assignment tooltips.
- Load shows `(none)` unless a preset/name is selected; New and Copy clear the name.
- Apply is enabled by real timetable changes; Save requires a valid name.
- Zone selector shows regular and Home areas only for now.
- Zone Apply is disabled when the selected area equals the applied area.

## [0.3.0-alpha.101] - 2026-11-17

### Fixed — schedule apply state
- Apply is enabled by real timetable changes only; a valid preset name is not required to apply a draft.
- Saving still requires a valid name.
- Draft apply writes the timetable without creating a dangling preset link.

## [0.3.0-alpha.100] - 2026-11-17

### Changed — schedule/zone refinement
- Schedule controls now separate `Load` from `New`; New clears the name and Save is disabled until a valid name exists.
- Schedule cells use compact labels with full labels and defNames in tooltips.
- Apply is enabled only when the draft actually differs from the current pawn timetable.
- Zone selector shows a visible neutral swatch for unrestricted and includes all map areas, including Home/custom areas.
- Zone section shows the last applied zone for the selected map.
- Zone manager button is labelled for create/delete and opens the vanilla manager for expand/reduce/edit.
- Fixed detail header spacing and applied the same section layout to Zona.

## [0.3.0-alpha.99] - 2026-11-17

### Changed — pawn detail schedule and zone sections
- Removed the top-level Work/Schedule switch and the old vertical schedule test view.
- `Details` is now a larger sectioned panel: Overview, Horario, Zona.
- Horario has three rows: read-only Origen, editable Modif and reserved priority-by-hour.
- Modif uses a compact colored assignment brush with per-cell tooltips; click/drag paints hours.
- Schedule presets remain global JSON files; Apply writes the pawn timetable.
- Zona has a map selector, colored area selector and a link to the vanilla area manager for create/delete/expand/reduce.
- Zone bindings are stored per map; assigning a different map stores the link without writing the current map.
- Added `PawnScheduleWorkOverride` storage for the future priority-by-hour layer (not edited yet).

## [0.3.0-alpha.98] - 2026-11-17

### Added — basic Schedule view
- Work Control now has `Work` / `Schedule` views.
- Schedule view lists global presets, captures the first selected pawn timetable, saves a named preset, previews current vs draft by hour and applies to selected pawns.
- Hour editing uses vanilla `TimeAssignmentDef` options.
- Applying a schedule writes `Pawn.timetable` through `ScheduleAdapter`; the pawn record stores only `schedulePresetId`.
- Presets remain one JSON file each under `Config/AbysmalOrderedWork/schedules/<id>.json`.
- No zone UI, clothing UI or apply-on-load yet.

## [0.3.0-alpha.97] - 2026-11-17

### Added — policy storage foundation
- `PawnWorkOrder` now carries a schema version, stable pawn ID, work preset link, sparse work overrides, schedule preset link, sparse schedule overrides, zone bindings and clothing placeholders.
- Per-save policy lists are normalized on load; invalid hours, duplicate keys and null rows are dropped, while missing defs/areas/presets are preserved.
- `SchedulePreset` and `SchedulePresetStore` added; one JSON file per preset in `Config/AbysmalOrderedWork/schedules/<id>.json`.
- Schedule JSON writes use temp+replace, keep a `.bak`, validate schema and isolate corrupt presets.
- Save component records a policy schema version.
- No policy UI or application adapter yet.

## [0.3.0-alpha.96] - 2026-11-17

### Refactor — palette split
- Split `WorkTypePaletteView` into core palette/drag, tooltip/rank and passion-visual partials.
- Behavior unchanged; `DisplayName` remains in the core partial.
- Work Control file sizes: core 307, tooltip 142, passion 415.

## [0.3.0-alpha.95] - 2026-11-17

### Adjusted — defaults for bad/slow passions
- `learnRateFactor` remains the primary metric.
- A custom passion below `None` (`learnRateFactor < 0.35`) or marked `isBad` starts at `-4` instead of `-2`.
- Slow/bad customs get `perLevelBonus >= 1`, so they improve with level and can become competitive.
- Vanilla `None/Minor/Major` defaults remain `-3/0/0`, `1/2/0`, `3/4/0`.
- `PassionWeightPolicy` migration v3 updates only entries matching the previous automatic formula; player edits are preserved.
- Added a test pinning the Apathy-style curve (`-4` at level 0, 21 at level 10 vs None 20).
- Suite now 15/15.

## [0.3.0-alpha.94] - 2026-11-17

### Refactor — Work Control and order service
- Split `AbysmalOrderedWorkMod.SplitMerge.cs` into orchestration, columns, drag and persistence partials.
- Split `WorkOrderService` into core, apply and lifecycle partials.
- Extracted the pure score formula to `AbysmalOrderedWork.Core.RecommendationScorePolicy`.
- Added seven scoring-policy tests; suite now 14/14.
- No intended behavior change.
- Documented `WorkGiverDef` cloning as rejected; no runtime Def clones.

## [0.3.0-alpha.93] - 2026-11-17

### Refactor — passion pipeline
- Split `PassionWeightCatalog` into `PassionSource`, `PassionWeightPolicy`, `PassionWeightsView` and `RecommendationScorer`.
- `PassionSource` owns VSE/Alpha discovery and runtime metadata.
- `PassionWeightPolicy` owns defaults, one-time migration and reset.
- `PassionWeightsView` owns the 10-row table, sprites, tooltips, scrollbar and reset button.
- `RecommendationScorer` owns `BestSkillLevel` and pure score calculation.
- No behavior change intended; the failed Shift+wheel path stays removed.

## [0.3.0-alpha.92] - 2026-11-17

### Cleanup — reverted shift+wheel attempt
- Removed the failed nested Shift+wheel routing from Settings.
- Scrollbar drag remains available for passion weights and Split/Merge columns.
- Plain wheel is left to the outer settings scroll.
- No shift-wheel behavior is advertised or consumed.

## [0.3.0-alpha.91] - 2026-11-17

### Fixed — deterministic nested wheel routing
- Sections use `Mouse.IsOver` instead of raw rect containment, matching the proven Work Control hit testing.
- Plain wheel over the passion table or Split/Merge columns is consumed and forwarded to the outer settings scroll.
- Shift+wheel is consumed by the inner table/column.
- This removes reliance on nested scroll-view wheel ownership.

## [0.3.0-alpha.90] - 2026-11-17

### Added — learn-rate based defaults for modded passions
- Unknown modded passions now derive defaults from `PassionDef.learnRateFactor`, the skill learning multiplier.
- Vanilla `None/Minor/Major` keep the approved `-3/0/0`, `1/2/0`, `3/4/0` defaults.
- Custom defaults use `level 0 = round(4 * learnRate - 3)` and `per level = round(4 * learnRate - 2)`.
- Existing neutral custom entries from older builds migrate once; edited values are preserved.
- The tooltip shows the live `Learn rate` multiplier.

## [0.3.0-alpha.89] - 2026-11-17

### Fixed — nested wheel capture
- Passion weights no longer use a nested scroll view that steals the plain wheel.
- Nested scroll input is handled before the outer settings scroll: only Shift+wheel is consumed.
- The passion table uses a custom clipped viewport and scrollbar.
- Split/Merge column wheel state is processed before the outer scroll as well.
- Plain wheel over both sections now moves the outer settings panel.

## [0.3.0-alpha.88] - 2026-11-17

### Changed — nested scroll input
- Passion weights scroll only with Shift+wheel; a plain wheel scrolls the outer settings panel.
- Split/Merge columns scroll only with Shift+wheel over the column.
- Plain wheel over those sections is forwarded to the outer settings scroll.
- Updated the column scrollbar tooltip.

## [0.3.0-alpha.87] - 2026-11-17

### Added — passion description tooltip
- Hovering the passion icon/name shows the live `PassionDef.description` from VSE/Alpha.
- Description text is read at runtime through reflection; no third-party text is copied into Abysmal Ordered Work.
- No tooltip is shown when the passion def does not expose a description.

## [0.3.0-alpha.86] - 2026-11-17

### Changed — passion weights view
- Passion weight rows are capped at 10 visible rows.
- The table gets its own scrollbar when more passions are registered.
- The global settings scroll no longer grows with every passion mod.

## [0.3.0-alpha.85] - 2026-11-17

### Fixed — passion sprites in weight rows
- The resolved VSE/vanilla passion sprite is now drawn before each weight label.
- The icon uses the same cache and color/tint path as the Work tab.

## [0.3.0-alpha.84] - 2026-11-17

### Fixed — VSE configuration load
- `LabelCap` is a `TaggedString`; it is now read safely instead of aborting passion enumeration.
- Passion enumeration is per-entry fault tolerant.
- Added a `DefDatabase<VSE.Passions.PassionDef>` fallback for mods that do not populate `AllPassions`.
- Weight rows show the resolved passion sprite before the label.

## [0.3.0-alpha.83] - 2026-11-17

### Changed — passion-mod compatibility
- Rules resolves all VSE/Alpha passion defs with icons and stable `defName` keys.
- Unknown custom passions receive a neutral default entry and can be weighted immediately.
- Missing entries are created before opening Rules and before recommendation scoring.
- Removed passion mods keep their stored weights for when the mod is re-enabled.
- Global weights and pins remain in ModSettings XML; profile JSON stays unchanged.

## [0.3.0-alpha.82] - 2026-11-16

### Added — passion weights
- Rules lists all registered passions (vanilla/VSE/Alpha) with Level 0, per-level bonus and minimum level fields.
- `PassionWeightCatalog` enumerates VSE `PassionManager.AllPassions` by reflection and falls back to None/Minor/Major.
- Recommendation score uses Level0Score / PerLevelBonus / MinLevel; below MinLevel it behaves like no passion.
- Negative weights are allowed; no-skill WorkTypes remain score 0.
- `Reset recommendation weights` restores defaults.
- Add-pin button tooltip lists the default pins.

### Added — automatic recommendation rules
- Rules now has a `Prioritize low-level passion over work without skill` checkbox.
- Recommendation pins are configurable: drag to order, `x` to remove, `Add recommendation pin` dropdown for any visible WorkType.
- Recommendation scoring uses the configured pins and the passion-policy toggle.
- General adds `Verbose diagnostics in Player.log`, default off; temporary Order/Reset/Scroll/Resize lines are now routed through `DebugLog` and silenced by default.

### Refactor / cleanup
- Split Work Control into core/search/rows/interaction partials.
- Removed obsolete `WorkViewMode` and unused `AbysmalOrderedWorkSettings.initialized`.
- Updated CHECKLIST, STATUS and SUMMARY to the profile-backed architecture.
- Final legacy inventory: no persisted split/merge/giver/WorkType order lists; profile WorkTypes/Givers/Order and reference only.

### Legacy removal — final split DTO
- Removed `SplitEntry`; `EnsureSplitWorkTypes` now creates split WorkTypes directly from `WorkTypeConfig`.
- Removed the last `SplitEntry` fallback and legacy comment.
- No persisted legacy work lists remain: profile WorkTypes/Givers/Order and reference are the only source.

### Legacy removal — workTypeOrder
- Removed `AbysmalOrderedWorkSettings.workTypeOrder` and all persisted references.
- Rules WorkType order now reads/writes profile `WorkTypeConfig.Order`.
- Palette order, profile capture, startup fallback and dense-rank test now use the profile order.
- Removed legacy `EnsureWorkTypeOrder`, `MoveWorkType` and `ApplyOrder` paths.

### Remaining
- `SplitEntry` remains only as a transient DTO for WorkType creation; no persisted split list.
- Final cleanup can rename/remove that DTO and consolidate profile editor services.

### Legacy removal — split stage
- Startup now loads/promotes/applies the JSON profile.
- `SaveSplit` writes a canonical `WorkTypeConfig` and moves givers inside the profile.
- `ApplyProfile` creates split WorkTypes from the profile using a transient split DTO.
- Removed `AbysmalOrderedWorkSettings.splits` and all persisted split list references.
- Removed the old split metadata UI (will return profile-backed later).
- Remaining legacy: `Settings.workTypeOrder` only.

### Changed
- Confirmed Reset order duplicates the selected WorkType Restore already shown in Reset changes; removed the large Reset order button and its confirmation state. Use Restore in the unified list.
- Legacy giver-order structures remain removed from alpha.75.

### Remaining legacy
- `splits`;
- `workTypeOrder`.

### Legacy removal — stage 2
- Removed `GiverOrderEntry`, `AbysmalOrderedWorkSettings.giverOrder`, `originalGiverOrder`, legacy capture/apply loops and `CommitGiverOrder`.
- Order reset now restores giver order from `reference` and applies the profile.
- Remaining legacy: `splits` and `workTypeOrder`.

### Legacy removal — stage 1
- Removed `MergeEntry`, `GiverOrigin`, `AbysmalOrderedWorkSettings.merges`, legacy `ApplyMerges` and all runtime references. Merge now exists only as profile state.
- Remaining legacy: `splits`, `giverOrder`, `originalGiverOrder`, `workTypeOrder` pending their profile-backed replacements.

### Fixed
- Re-added `ReturnSurplusGivers` in the restore path; it had been lost in a refactor. Givers present in the restored target but absent from its reference now move to their reference WorkType, appended at the end.
- Reconcile live/profile before reset, so the live Firefighter extra is represented in the profile before Restore.
- Delete split remains target-only.

### Fixed
- Added live-profile reconciliation: givers that exist only in live WorkGiverDefs (the Firefighter extra) are returned to their reference WorkType in the profile before Merge/Reset is rendered or saved.
- Reset and Merge now operate on reconciled profile state, eliminating the one-step-behind UI.
- This targets the order-dependent Restore Firefighter/Patient failure.

### Fixed
- Active profile name is initialized at Mod Settings entry and by Order/Merge/Reset, not only when General was opened. This was why reset/merge logged profile=default while test_1 was selected and changes landed in the wrong profile.
- Merge editor and SaveMerge use the active profile/pending; live giver ownership is reconciled from profile + reference.

### Fixed
- Merge editor now reads the profile/pending giver lists instead of live WorkGiverDefs.
- SaveMerge now moves givers in the canonical profile, saves active+pending and applies immediately; it no longer relies on legacy MergeEntry application.
- ApplyProfile now reconciles every live WorkGiverDef: profile ownership wins; givers absent from the profile return to their reference owner.
- This addresses the live Firefighter extra giver that Order/Reset could not see.

### Fixed
- Split/Merge now capture and apply the resulting profile live, so Merge Patient→Firefighter updates Patient immediately rather than only pending.
- Reset refresh and selected-WorkType fallback apply after live profile changes.
- Delete split remains target-only; no reciprocal cleanup.
- Version label remains single in General.

### Fixed
- Removed the last fallback writes to `active-profile.txt`; selecting test_1 no longer silently reverts to vanilla after restart.
- Split/Merge Cancel dirty is cleared on Apply and on mode reset.
- Reset saves active+pending, refreshes Order, clears the draft and falls back if the selected WorkType disappeared.
- Delete split no longer calls reciprocal cleanup on its own giver list; exception path removed.
- Version label appears once, in General.

### Fixed
- Removed the duplicate version label from the main window; General is the single source.
- Split/Merge Cancel dirty is cleared after Apply as well as Cancel.
- Reset now saves active+pending, clears the Order draft baseline and refreshes the selected WorkType.
- Delete split no longer calls reciprocal cleanup; the Collection-modified exception path is removed.
- Build/install verification now compares source and installed DLL SHA256.

### Fixed
- Mod version is drawn from the main settings window, not the partial Settings file, and is now present in the compiled DLL.
- Verified source before build; the installed DLL is compared by SHA256 with the project DLL after copy.
- Delete split source no longer calls `RemoveGiverFromOtherTypes` on its own list.
- Profile fallback no longer overwrites `active-profile.txt`.

### Fixed
- Verified source before build: the old `RemoveGiverFromOtherTypes` Delete-split call was still present in the compiled file. Removed from source and confirmed by grep before build.
- Restore/delete reset enumeration should no longer throw; Delete split only affects its objective.
- Added `Mod version` to General; the installed DLL hash is verified against the project DLL after install.

### Fixed
- Profile fallback no longer overwrites `active-profile.txt`. A missing/invalid profile is resolved for the session but the requested selection is preserved, preventing “test switched back to vanilla”.
- Added the mod version to the General settings panel.
- Order reset now writes active + pending and refreshes the draft; reset logs and pending status are explicit.
- Delete split no longer uses reciprocal cleanup, so it cannot modify its own list while enumerating; this was the source of the Collection-modified exception.
- Restore keeps surplus-return and empty-split cleanup.

## [0.3.0-alpha.63] - 2026-11-16

### Fixed
- Log diagnosis: reset threw `Collection was modified; enumeration operation may not execute` at `AbysmalOrderedWorkMod.Order.cs:247` during Delete split. Delete was calling `RemoveGiverFromOtherTypes` while iterating the split's own giver list, and the helper removed entries from that same list.
- Delete split now removes only the selected split, appends its givers to the base, reassigns live ownership, and never calls reciprocal cleanup.
- Restore keeps the reciprocal cleanup and surplus-return behavior.
- Order left side uses `giverOrderInitial`; Apply/Cancel use the visible `DrawActionButton`.
- Reset refreshes Order and writes both active and pending.

## [0.3.0-alpha.62] - 2026-11-16

### Fixed
- After Restore/Delete, Order now writes both active and pending, clears the giver-order draft baseline, and reloads the selected WorkType so the Order editor reflects the reset immediately.
- If the reset removes/hides the selected WorkType, Order falls back to the first visible WorkType.
- Apply now logs `profileSaved` and `pendingSaved` separately, making a pending write failure visible.
- `giverOrderDirty` is kept in sync with the sequence difference.

## [0.3.0-alpha.61] - 2026-11-16

### Fixed
- Delete split now affects only the selected split: it removes that split, returns its givers to its base at the end, and does not touch other splits/givers.
- Restore now returns surplus givers (present in the target but absent from its reference) to their reference WorkType, appended at the end of that WorkType's list.
- Removing a giver from a split during restore deletes the split if it becomes empty, with a `[Reset] removed empty split` log.
- Order baseline/dirty/visible-button fixes from alpha.60 remain.

## [0.3.0-alpha.60] - 2026-11-16

### Fixed
- Order left side now truly uses `giverOrderInitial` (last applied), not the reference profile; Apply refreshes it to the new order.
- Order dirty is the sequence comparison itself; buttons enable/disable as the draft differs from the last applied order.
- Restore now removes the reference giver from all other profile WorkTypes, reassigns the live WorkGiverDef, and restores the source in reference order.
- Delete split returns givers to the base at the end and removes them from other profile types.
- An empty split produced by reciprocal cleanup is removed and logged.

### Still need design review
- Cascading splits (a split based on another split) and restoring a source that leaves multiple derived splits empty.
- Exact ordering when a restored giver has to be appended to a non-reference WorkType.

## [0.3.0-alpha.59] - 2026-11-16

### Fixed
- Order source still had the conditional `changed && Widgets.ButtonText`; replaced with the same unconditional `DrawActionButton` used by Split/Merge. Buttons are now visible dark-disabled and hard non-clickable.
- Order dirty is recomputed as `!draft.SequenceEqual(lastApplied)`, so returning to the last saved order disables Apply/Cancel again.
- Order left side now uses the last-applied baseline; after Apply it refreshes to the new order.
- Restore now removes the original giver from other profile WorkTypes and reassigns the live `WorkGiverDef.workType` before applying.
- Delete split does the same reciprocal cleanup.
- Added `[AbysmalOrderedWork][Order] applied` and `[AbysmalOrderedWork][Reset]` logs.

## [0.3.0-alpha.58] - 2026-11-16

### Fixed
- Split and Merge now set their dirty flag when a giver is added, removed, or reordered in the destination. Cancel draft therefore enables together with Merge selected/all and disables again after cancel/save.
- No change to Order buttons; those were handled in alpha.57.

## [0.3.0-alpha.57] - 2026-11-16

### Fixed
- Order Apply/Cancel finally use the same unconditional `DrawActionButton` pattern that Split/Merge already use. The previous conditional `changed && Widgets.ButtonText` removed the buttons entirely when unchanged.
- Order buttons are now visible as dark disabled controls and are not clickable; dragging enables them.
- Split/Merge disable behavior is unchanged and confirmed working by the user.

## [0.3.0-alpha.56] - 2026-11-16

### Fixed
- Order now draws the same visible dark disabled button shape as Split/Merge via `DrawActionButton`; Apply/Cancel never disappear when unchanged and never steal clicks.
- Order origin side now shows `Origin (last applied)` from the last confirmed baseline; after Apply it updates to the new order while Reset still compares `reference.json`.
- Split and Merge Cancel draft now use the same visible disabled button and hard guard; no `GUI.enabled`-only controls remain in these actions.
- Giver drag dirty flag and Order action logs remain active.

## [0.3.0-alpha.55] - 2026-11-16

### Fixed
- The previous installed build still contained the old `GUI.enabled` button code; the source file was not the edited version despite the refactor. Order now calls `DrawActionButton(..., changed)` so Apply/Cancel are hard-disabled and cannot consume clicks.
- Giver drag now sets `giverOrderDirty`; Apply/Cancel reset it after use.
- Added `[AbysmalOrderedWork][Order]` logs for drag and apply, including active profile and pending path.
- Existing refactor remains intact.

## [0.3.0-alpha.54] - 2026-11-16

### Fixed
- Order Apply/Cancel are now guarded by `dirty && Widgets.ButtonText`, so they are hard-disabled, not just grey.
- Giver drag sets `giverOrderDirty`; Apply/Cancel reset it.
- Split/Merge Cancel uses an explicit dirty guard and no longer accepts clicks with an empty draft.
- Split/Merge add/remove now marks the corresponding draft dirty.
- Refactor remains behavior-preserving apart from these guards.

## [0.3.0-alpha.53] - 2026-11-16

### Changed
- Order Apply/Cancel use a real edit-dirty flag set by dragging; disabled until the draft changes and reset after Apply/Cancel.
- Split/Merge drafts track dirty state; Cancel draft stays disabled until a giver is added/removed.
- Refactor remains behavior-preserving; no claim yet on restore/pending fixes.

### Next focused test
- Test Order in isolation before touching Split/Merge.



### Changed
- Refactored `AbysmalOrderedWorkMod.cs` from 1978 lines into partial-class files:
  - `AbysmalOrderedWorkMod.cs` — core lifecycle/tabs/state (241 lines)
  - `AbysmalOrderedWorkMod.SplitMerge.cs` — Split/Merge/Order UI and drag helpers (943 lines)
  - `AbysmalOrderedWorkMod.Order.cs` — giver order, profile reset, profile apply helpers (379 lines)
  - `AbysmalOrderedWorkMod.Settings.cs` — tabs, Rules/General/Profile panels (236 lines)
  - `AbysmalOrderedWorkMod.Helpers.cs` — shared reorder rows, tooltips, WorkType normalization (306 lines)
- No behavior change; build and existing tests pass.

### Next
- With responsibilities separated, resume bug fixes for restore/pending/button states from the smaller files.

## [0.3.0-alpha.51] - 2026-11-16

### Fixed
- Apply/Cancel giver order now depend on an explicit dirty flag set only by a drag, not on reference/current differences. They stay disabled until the user changes the draft.
- Cancel restores the initial draft and clears dirty.
- Removed the unused WorkType-order diff implementation and its draft state.
- Restore cleanup now reassigns live giver owners and removes the giver from other profile WorkTypes before restoring the source.

### Known issue
- The reset list is profile-specific. `vanilla`/`default` have different pending/giver states; a restore shown under one profile is not the same change under another.

## [0.3.0-alpha.50] - 2026-11-16

### Fixed
- Order now renders only the giver reference/current two-column editor; the old WorkType diff call and duplicate giver list were removed.
- Apply/Cancel giver order are disabled until the draft changes.
- Restore reassigns the live giver owner as well as the profile entry.
- Removed the unused WorkType-order diff method and draft fields.

### Still not removed
- `splits`, `merges`, `giverOrder`, `workTypeOrder` settings lists remain until the editor is fully profile-backed.



### Changed
- Order mode now compares givers of the selected WorkType (origin = reference, destination = draft), not WorkType order. Apply/Cancel added.
- WorkType order remains in Rules.
- Restore removes a reference giver from every other profile WorkType before restoring the source.
- Delete split removes the giver from other profile types before returning it to the base.
- Removed the duplicate old giver-order list from Order.



### Fixed
- Order mode now actually calls the two-column reference/current editor; the previous call was missing, so the old giver-only screen remained.
- Order has separate Apply and Cancel actions; Apply saves active + pending and applies live.
- Restore now removes reference givers from other profile WorkTypes before restoring the source, so a Patient←Medic merge cannot leave the giver only in Medic.
- Delete split removes the giver from any other WorkType before returning it to the base.
- Removed the leftover Rules confirmation button.

## [0.3.0-alpha.47] - 2026-11-16

### Added
- Order mode now has the requested two-column WorkType comparison: left = reference order, right = editable destination order. Confirmation writes the order to active + pending and applies it live.
- Split name generation checks hidden `DefDatabase` defs, so reusing a deleted split name no longer silently fails.
- Deleting a split from the profile returns its givers to the base in reference order.
- Profile fallback persists active resolution.

### Still pending
- The old settings lists still bridge the editor and startup.
- Giver order remains a separate list below the new WorkType comparison.

## [0.3.0-alpha.46] - 2026-11-16

### Fixed
- Split defName generation now checks hidden `DefDatabase` defs too, so reusing a name after delete cannot silently skip creating the new split.
- Delete split returns givers to the base in the reference's original giver order, avoiding the “base remains changed” false reset.
- Added an explicit Rules-wide `Confirm WorkType order and write pending` action for order edits.
- All profile JSON was cleaned for a fresh startup reference; active fallback now persists default/vanilla resolution.

### Note
- Order editing still uses the drag list, not the requested origin/destination confirmation screen; the explicit confirm button is the interim guard. The two-column order comparison is the next UI pass.

## [0.3.0-alpha.45] - 2026-11-16

### Fixed
- Delete split now returns its givers to the base WorkType in the profile, so the base's related diff disappears instead of leaving two coupled reset entries.
- Hot profile apply after reset now hides `AbysmalOrderedWork_*` defs removed from the profile.
- Active-profile fallback now persists `default`/`vanilla` selection when the requested profile is missing.
- All `AbysmalOrderedWork` JSON profile/pending/reference/active files were deleted for a clean regeneration.

### Known test state
- Next RimWorld start should regenerate `reference.json` from fresh defs before applying the active profile.
- Order drag persistence still needs verification; the pending write hook exists but the UI does not yet show a dedicated pending-updated status.

## [0.3.0-alpha.44] - 2026-11-16

### Fixed
- Reset Restore/Delete now applies the changed profile to live defs immediately via `ApplyProfileNow`, so the effect is visible in-session; pending remains the restart-safe record.
- `ApplyProfile` hides stale `AbysmalOrderedWork_*` defs removed from the active profile.
- Moved the test `reference.json` to `reference.old.json`; a fresh reference will be captured on the next RimWorld start before the active profile is applied.

### Test notes
- The fresh reference is only as clean as the def state at the next startup; do not save/apply another profile before that capture if a vanilla reference is required.

## [0.3.0-alpha.43] - 2026-11-16

### Fixed
- Split, Merge, WorkType reorder, giver-order commit, and Reset order now persist the live state to the active profile's pending JSON. Reset changes therefore see edits instead of a stale profile.
- Saving a profile also refreshes its pending snapshot.
- Reset list reads pending when present; after Restore/Delete it reflects the pending file on the next frame.
- Profile-specific reset lists are expected: a change made under `default` does not appear while `reset_test` is active.

## [0.3.0-alpha.42] - 2026-11-16

### Changed
- `Allow empty origin` is now a single Rules-wide checkbox in the Rules tab, persisted in settings; the Split/Merge-local duplicates were removed. Both validators use the same setting.



### Changed
- Removed the old informational saved-split/saved-merge lists from the Split and Merge sheets. Reset/change management lives only in Order.
- Test files confirm `reset_test` active, `reference`/`reset_test`/`reset_test.pending` aligned after reset; `default` keeps its split independently.

### Remaining legacy
- `AbysmalOrderedWorkSettings.splits/merges/giverOrder/workTypeOrder` still feed the old editor and startup bridge. The next pass is the profile-backed editor, not a blind deletion.

## [0.3.0-alpha.40] - 2026-11-16

### Fixed
- Reset list reads the pending profile when it exists, so Restore/Delete feedback is visible next frame instead of looking inert.
- `WorkConfigStore.LoadPending` added.
- Profile reset writes pending and reflects it in the reset list; activation still requires restart.

### Known test fixture caveat
- The current `reference.json` came from the no-split test profile, not a guaranteed vanilla capture. Patient/Warden/Handling/Cooking/Hunting Restore entries can be false positives until a true pre-apply vanilla reference is captured.

## [0.3.0-alpha.39] - 2026-11-16

### Changed
- Order reset now uses `WorkConfigDiff` against `reference.json`: modified WorkTypes are listed; vanilla entries use Restore, split entries use Delete. Reset writes the active profile to pending for the next restart.
- Removed the legacy per-split/per-merge reset methods and their confirmation fields from the UI.
- Created a `reset_test` profile and a `reference.json` generated from the closest available no-split capture for manual reset testing. The test profile is not selected automatically.

### Remaining legacy
- `AbysmalOrderedWorkSettings.splits/merges/giverOrder/workTypeOrder` still feed the old editor and startup bridge; they are not the final source of truth yet.

## [0.3.0-alpha.38] - 2026-11-16

### Added
- Startup now promotes the active profile's pending file, loads the active profile with requested→default→vanilla fallback, and applies the JSON profile to live defs.
- `ApplyProfile` materializes split WorkTypes, applies profile order, giver ownership/priority, labels/descriptions and visibility, then rebuilds caches. Legacy lists are repopulated for the existing editor.
- Active profile selection is now functional across restart.

### Known limitations
- Legacy `splits/merges` are still repopulated and used by the editor; full removal is the next pass.
- Reference diff is not yet connected to reset UI.
- Profile application is no longer hot-only: a restart promotes pending as designed. Hot editor actions can still mutate the current session.

## [0.3.0-alpha.37] - 2026-11-16

### Added
- `WorkConfigDiff` computes modified WorkTypes by comparing the active profile with `reference.json`. No persisted `modified` boolean: giver defName/order, visibility, order, label, description and split base are compared. Repeated giver classes/priorities are preserved.
- Design decision: reference diff wins on reliability; the ~100-giver comparison is cheap and cached by the caller when needed.

### Next
- Remove the legacy settings lists and make the JSON profile the source of truth (approved scope).



### Changed
- Split/Merge saved-entry lists are now informational only; their reset buttons were removed.
- Reset changed WorkTypes moved to the Order tab: split entries use **Delete**, merge entries use **Restore**, each with confirmation. Split delete restores givers to the base and hides the split; merge restore uses `MergeEntry.origins` when available.
- The reset section remains separate from profile JSON application; profile promotion/apply is still the next integration step.

## [0.3.0-alpha.35] - 2026-11-16

### Added
- General tab profile panel: lists saved JSON profiles, selects the active profile, saves the current live state as a named profile, and writes `<active>.pending.json`.
- `WorkConfigProfileBuilder` captures the current live WorkType/giver state into the canonical JSON shape (no operation history).
- Profile saves use atomic writes and keep timestamped backups of the previous profile.

### Not wired yet
- Pending is written but not promoted/applied at startup.
- The editor still uses the old settings lists; profile selection is not yet the live source of truth.
- Reference-based reset and compact `PawnWorkOrder` overrides remain next.

## [0.3.0-alpha.34] - 2026-11-16

### Added
- Save foundation for the global JSON model: canonical `WorkTypes` map keyed by `defName`, giver arrays, `Mods` list, `active`/`pending` profile paths, `reference.json`, atomic writes, schema version and fallback resolution.
- `Normalize` deduplicates only by `defName`; repeated `giverClass`/priority is preserved.
- Fallback load order is requested profile → `default` → generated `vanilla`, with explicit flags in the load result.

### Not wired yet
- The existing Mod Settings still uses the old `AbysmalOrderedWorkSettings` lists. JSON profile selection, pending promotion, reference-based reset and the compact `PawnWorkOrder` overrides are the next integration steps.

## [0.3.0-alpha.33] - 2026-11-16

### Added
- Verified Core WorkGiver identity: no duplicate `defName`s; repeated giver classes and equal priorities are intentional and must not be deduplicated.
- General setting `Keep orders for destroyed pawns`, default off. Cleanup still keeps dead-but-not-destroyed pawns for resurrection; destroyed entries are removed unless the setting is enabled for return-mod compatibility.
- `SAVE_DESIGN.md` now documents giver identity, destroyed-pawn cleanup and the future global→per-save profile fallback.

## [0.3.0-alpha.32] - 2026-11-16

### Fixed
- Split and Merge now have an explicit `Allow empty origin` checkbox. Without it, the action is blocked and the inline warning explains why.
- `Merge selected` is back; `Merge all` is still available.
- `Reset order` restores the captured original `priorityInType` values and re-applies the config immediately.
- A split that no longer has live givers is hidden and removed from the order, so merging away a split's content no longer leaves a ghost.
- `originalGiverOrder` is captured before the first apply; new givers are appended when a split is created.

## [0.3.0-alpha.31] - 2026-11-16

### Fixed
- Restored `Merge selected` alongside `Merge all` and `Cancel draft`.
- Order mode now has a saved-split metadata editor: select a live split, edit name and description, and apply them to both `SplitEntry` and the live `WorkTypeDef`.
- Stale split/giver selections are cleared when a reset hides/removes a WorkType, so selectors no longer point at ghost types.
- Empty splits are hidden/skipped and show a warning; split descriptions are optional and clear after save/cancel.

### Known limitations
- `Merge all` can still empty the origin; vanilla origin handling and the accept/cancel dialog for an empty split origin are not implemented yet.
- Global def changes are still hot in the current session; the pending-file/next-load application guard remains a design item.

## [0.3.0-alpha.30] - 2026-11-16

### Fixed
- Stale split WorkTypes are removed from the WorkType order on settings open; old `AbysmalOrderedWork_*` defs with no valid saved split are hidden and dropped. Empty saved splits are no longer created and show an inline warning.
- Merge-selected was removed: Merge now has **Merge all** and **Cancel draft**. Origin givers dropped on the destination now honor the insertion position; previously only destination rows could set the drop index.
- Split now has an optional description field, persisted in `SplitEntry.description` and applied to the WorkTypeDef; the draft fields clear after save/cancel.
- Hot apply/Reset split still restore givers to the base WorkType; new MergeEntry origins restore live reset for merges created after this version.

## [0.3.0-alpha.29] - 2026-11-16

### Fixed
- Mod Settings no longer jumps to the top when switching tab/mode or applying a draft: the outer scroll and measured content height are preserved.
- New splits are appended to `workTypeOrder` immediately; WorkType selectors and the palette see them after the hot apply/restart.
- Split/Merge saving now applies the pending changes immediately (hot) for UI feedback; `Reset split` restores its givers to the base WorkType and hides the split def live.
- `MergeEntry.origins` records source WorkTypes before a merge, so `Reset merge` can restore them live for entries created after this version. Old entries still use restart semantics.
- `Listing_Standard.maxOneColumn = true` prevents the hidden second column/no-scroll bug.

## [0.3.0-alpha.28] - 2026-11-16

### Fixed
- Mod Settings showed only the first column and no scrollbar because `Listing_Standard` automatically starts a second column when content exceeds its provisional first-frame height. Set `maxOneColumn = true` so the whole Rules tab is vertical and the measured outer scroll can reach it.

### Added
- Phase 1b: a third `Order mode` with an origin selector and one reorderable giver list replaces the old separate `Giver order` section in `Rules`.
- Phase 1b: Merge destination now shows the target's existing givers fixed at the top, followed by the movable/reorderable incoming origin givers. Row position numbers and a drag preview show the insertion position.
- Phase 1b: `MergeEntry.targetOrder` stores the final destination order (existing target givers first, then incoming). `AbysmalOrderedWorkStartup.ApplyMerges` applies it to `priorityInType` after assigning `workType`; old saves with an empty `targetOrder` keep the previous behavior.
- Phase 1b: per-saved-row `Reset split` / `Reset merge` and `Reset order`, each with two-step confirmation. They only remove the saved entry/override; the effect appears on restart. `Cancel draft` stays separate.
- Phase 1b: every giver column has a 6 px scrollbar with a draggable thumb and a scroll hint. A plain wheel scrolls the outer settings; the column scrolls only over its bar or with Ctrl held.
- Phase 1b: the outer Mod Settings scroll is measured from `Listing_Standard.CurHeight`, so it is only as tall as the current tab content and resets when the tab or editor mode changes.

### Added (phase 1)
- Mod Settings now has two in-memory tabs: **Rules** (WorkType order, giver order, Split/Merge editor) and **General** (auto settings, palette stress test, dense-rank spike, reset). Tab selection is not saved.
- New unified two-column Split/Merge editor replaces the old text-field Split/Merge inputs. Left column is always Origin; right column is explicitly labelled `Split destination` or `Merge destination`.
- Split mode: origin WorkType dropdown, editable new name with a generated `defName` preview, drag Origin → Split to add, drag Split → Origin to remove, and `Add split` gated on a non-empty name, valid origin, and at least one origin giver in the draft.
- Merge mode: origin and different-target selectors (origin excluded from the target list), `Merge selected` (draft givers only) and `Merge all` (every origin giver).
- Saved split/merge entries are shown read-only below the editor and are never removed by `Cancel draft`.
- Draft drag visuals: blue dragged row, blue/green valid-drop tint, hover highlight, `≡` handle, giver tooltips, and no tooltip while dragging. Disabled actions show a visible inline warning.
- `Reset config mod all` also clears unsaved drafts; pawn 1..N priorities remain untouched.

### Changed
- Split/Merge drafts are UI-only and not scribed; saved `SplitEntry` / `MergeEntry` entries keep applying on restart. No hot split/merge.
- `Add split` still produces the existing `SplitEntry` shape and safe sanitized defName (`AbysmalOrderedWork_<name>_<n>`), with collision-safe suffixing.

## [0.3.0-alpha.25] - 2026-11-16

### Fixed
- Shift+wheel now uses `laneViewport` (not the full grid viewport) for its horizontal maximum. The old call subtracted the pawn-column width from the available space, so it stopped that exact amount before the manual bar.
- Resize drag now polls `Input.GetMouseButton(0)` and the screen mouse position, so it continues after the cursor leaves the tab/window and stops only when the physical button is released.
- Reset config confirms on restart; the general reset does not touch pawn 1..N priorities.

### Pending design
- Per-pawn giver movement needs an override layer; changing global `WorkGiverDef.workType` would affect everyone, so no hot move is exposed yet.

## [0.3.0-alpha.24] - 2026-11-16

### Fixed
- Resize drag now uses the screen mouse position instead of the window-local mouse position, eliminating the feedback where the content origin moved while dragging.
- Lane content width is `(maxLane + 1)` slots instead of `(maxLane + 2)`, removing the extra ghost slot after the last card and `+`.
- Added a 6 px right gutter inside the pawn column so age/health no longer touch the lane divider; the divider itself stays at the column boundary.
- Added a safe `Reset config mod all` with a two-step confirmation. It resets mod settings (orders, givers, splits, merges, colors, stress test, panel height) but does not write pawn 1..N priorities.

## [0.3.0-alpha.23] - 2026-11-16

### Fixed
- Resize now starts from the actual window height instead of the inner content height; this removes the 36 px margin mismatch and should make the grip move the panel. Drag/up logs include the requested height.
- Removed the search-row Pawn/Work separator; the separator is now the vertical divider between the pawn column and the lane area, spanning header + body.
- Shift-wheel diagnostics now log `maxLane`, content width, lane viewport and `scrollX` to distinguish a content-width issue from a wheel issue. The previous log already reached `maxX`; the remaining cut is being treated as lane padding.

### Design
- Config edits are treated as applying safely on restart; the split WorkType creation stays on the startup path.
- Next minimal tool: hot-move WorkGivers for pawns with overrides, without creating/deleting WorkTypes.

## [0.3.0-alpha.22] - 2026-11-16

### Changed
- Removed the clipped `resize` text; the grip is only the 12 px bar. Added drag/up diagnostics to identify why the setting does not reach the window.
- Pawn/Work separator is now 2 px with a brighter color and a wider gap.
- Split/Merge design updated: left origin / right destination, explicit action label, `Merge selected` vs `Merge all`, two settings panels with local reset, and `Reset config mod all` in the general panel.
- Shift+wheel log proved it reaches `scrollX=1999` of `maxX=1999`; the remaining visual gap is the lane's right padding, not the wheel.

## [0.3.0-alpha.21] - 2026-11-16

### Changed
- Resize grip is now a 12 px bar labelled `resize`, with a `[AbysmalOrderedWork][Resize]` MouseDown diagnostic.
- Shift+wheel logs `scrollX/maxX/delta` for the remaining end-of-scroll report.
- Added `SPLIT_MERGE_DESIGN.md` defining the unified two-column Split/Merge editor, validation, cancel-vs-delete rules, aggressive `Merge all`, and the restart/hot-apply question.

## [0.3.0-alpha.20] - 2026-11-16

### Fixed
- The resize grip now actually resizes the tab: the tab override re-runs `SetInitialSizeAndPosition()` every frame, so changing the saved height updates the bottom-anchored window.
- Mod Settings WorkType selector now uses the same compact 10-row dropdown method as Work Control (`Work type: ... ▼`), with the selected type excluded.
- Added a thin vertical separator and extra gap between the Pawn filter and the Work combo.
- Shift+wheel uses a longer step and snaps to the far-right position within 64 px, matching manual scrollbar reach.

## [0.3.0-alpha.19] - 2026-11-16

### Changed
- Mod Settings drag rows now show a distinct dragged row, a green drop-target row, a hover highlight and a `≡` handle. Hover tooltips show the WorkType description plus its WorkGiverDef list; giver rows show their WorkType. Tooltips are suppressed while dragging.
- The WorkType selector is now a real dropdown (`Work type: ... ▼`) instead of cycling through options.
- Work Control now opens at half of the available height by default, with a top grip to resize it. The minimum height keeps the top UI plus four pawn rows, and the chosen height is saved.
- Shift+wheel horizontal scrolling steps further and snaps to the far-right position when within 24 px, matching manual-bar reach.

### Still pending
- Split/Merge drag editors (origin/split lists, validation, merge target, per-entry remove/reset) are the next isolated pass. The old text-field split/merge UI remains for now.

## [0.3.0-alpha.18] - 2026-11-16

### Changed
- Work combo now uses RimWorld's natural centered `Window` position instead of a custom anchor; the `Filter Work` title remains. Removed the temporary `[AbysmalOrderedWork][Combo]` placement log.
- Mod Settings work-type order and per-work-type WorkGiver order are now **vertical drag-and-drop stacks** with a `≡` handle; the old Up/Down buttons are gone. Reordering givers rewrites `priorityInType` and the saved `giverOrder` entries.
- Shared values with multiple dependents are centralized: `PassionIconSize` (lane/drag/Details), the three passion fallback tints, the dropdown bar width (same as the matrix scrollbar), and the debug palette count. Debug palette defs are cached instead of being rebuilt every frame.

## [0.3.0-alpha.17] - 2026-11-16

### Fixed
- Palette order now follows the user's saved `workTypeOrder` (the same order used by the Work tab), so the first column starts Patient, Doctor, Firefighter instead of naturalPriority order; column-major fill is unchanged.
- Shift+wheel now reads both `Event.current.shift` and the physical left/right Shift keys, and accepts `delta.x` as well as `delta.y`, so horizontal scrolling works on systems where Unity does not report the shift modifier.
- Keeping the mouse over either scrollbar now keeps both bars visible; auto-hide no longer drops the vertical bar when moving from the body to the horizontal bar (or the reverse).
- Lane tooltip and Details header now say `Priority` instead of `Rank`.
- Combo re-anchoring is re-applied in `PostOpen`; `[AbysmalOrderedWork][Combo]` logs the anchor/window/screen geometry for the remaining placement report.

## [0.3.0-alpha.16] - 2026-11-16

### Fixed
- Palette chips now fill **top-to-bottom, then left-to-right** (column-major) instead of row-major.
- Added **Shift+wheel** horizontal scrolling for both the matrix and the palette; normal wheel remains vertical for the matrix.
- Added a `Palette stress test (debug)` Mod Setting that appends 60 visual-only WorkTypes to test the palette's own horizontal scrollbar. These entries are not in `DefDatabase`, cannot be dragged and are not assignable.
- Re-applies the combo anchor in `PostOpen` and logs `[AbysmalOrderedWork][Combo]` anchor/window/screen geometry to diagnose the remaining placement report.

### Added
- `CREDITS.md` documents the compatibility references and licensing posture: no third-party code or assets are copied; VSE/Alpha Skills are read at runtime through their public `PassionDef` contract.

## [0.3.0-alpha.15] - 2026-11-16

### Fixed
- The matrix horizontal bar now keeps its drag when the palette bar has no overflow: palette and matrix horizontal drags use separate owners, so the palette no longer cancels the matrix drag every frame.
- The Work combo opens 6 px below its button with a `Filter Work` title; `Any` is shown only while a Work filter is active, and the selected WorkType remains excluded.
- The `Filter: Line/Palette/Both` button is disabled until a Work filter is active; added a `Clear` button that resets Pawn search, Work filter, `Not`, and the filter scope.
- VSE/Alpha Skills passion tooltips now use the inherited `Def.LabelCap` (with `label` fallback) instead of falling back to a numeric enum value; passion icons are 14 px.
- Temporary scroll diagnostics now include the actual bar geometry and confirm the palette/matrix owner split.

## [0.3.0-alpha.14] - 2026-11-16

### Fixed
- Work Control now requests the full screen above the 35 px main-tab bar instead of the default centered size.
- The Work combo opens directly under its button (clamped to the screen; flips above the button when it would overflow the bottom), keeps `Any` first, and excludes the currently selected WorkType from the list while still showing at most 10 rows with a thin scrollbar.
- Added a three-state `Filter: Line` / `Filter: Palette` / `Filter: Both` control (default **Line**). `Line` filters pawn rows only and keeps the palette complete; `Palette` filters palette chips only; `Both` filters both. `Not` inverts the Work filter wherever it applies. Pawn search always filters only pawn rows.
- WorkTypes now match by identity/defName instead of substring, so `Patient` no longer matches `PatientBedRest`.
- Scrollbars now handle input **before** `Widgets.BeginScrollView` and draw **after** the content, so the horizontal bar remains interactive when the vertical bar appears. Temporary `[AbysmalOrderedWork][Scroll]` `MouseDown` diagnostics log either bar's geometry.
- Lane cards are now 135 px wide; ghost/placeholder, `+` card, remove button, ellipsis, lane content width and tooltips follow the new width.

### Added
- Shared passion icon resolver used by lane cards, the palette drag card and Details: VSE/Alpha Skills `PassionDef.Icon` first, then gray `PassionDef.WorkBoxIcon` tinted by `PassionDef.color`, then vanilla `UI/Icons/PassionMinor`/`PassionMajor`, then vanilla gray work-box icons. No icon for `Passion.None`. Reflection lookups are cached and silently fall back.
- `PassionText` uses VSE `PassionDef.LabelCap` when available; repeated comparisons rank custom passions by `PassionDef.color` (Major > Minor > Main > Disabled).

### Kept
- Colonist-bar order, hover-based drag targets, ghost/colors, simple/manual Work-tab fixes, return button, right-click max, selection, Recommend/Details, auto-recommend, save/load and resurrection. No profiles, schedules, equipment or multi-pawn.

## [0.3.0-alpha.13] - 2026-11-16

### Fixed
- Work search is now a single combo (the separate Work label/text and search field are gone). The dropdown shows at most 10 WorkTypes plus `Any` with an integrated thin scrollbar; the selected WorkType filters palette chips and pawn rows. `Not` is a real checkbox with tooltip “Show pawns without the selected work”.
- Horizontal and vertical scrollbars are independent: separate drag state and show flags, both gutters reserved, so the vertical bar no longer blocks the horizontal one. The horizontal bar stays fixed above the matrix; names scroll only vertically, lanes share the horizontal offset, auto-hide remains, and the last row stays complete.
- Lane cards are 20% tighter (~117 px); ghost, remove button, ellipsis and tooltips use the new width.
- Vanilla passion icons are tinted with distinct warm colors (minor yellow, major orange) in the lane, palette drag card and Details, preserving icon alpha and not tinting the card.

### Kept
- Colonist-bar order, hover-based drag targets, ghost/colors, simple/manual Work-tab fixes, return button, right-click max, selection, Recommend/Details, auto-recommend and save/load.

## [0.3.0-alpha.12] - 2026-11-16

### Fixed
- Horizontal lane scrollbar now works with many rows: it is fixed above the matrix (outside the rows), 12 px thick, draggable/clickable, with auto-hide kept. The vertical bar stays in the right gutter; names scroll only vertically, lanes share the horizontal offset, and the last row remains fully visible.
- Restored the visible Work text filter beside the WorkType selector; selector options show the plain WorkType name (no `Work:` prefix); the inverse button is `Not`; an `N match(es)` count is shown next to `No pawns match`.
- Drag/drop targets now follow the actual hover: an unselected hovered row gets the drop alone; with 2+ selected rows the whole group updates only when the drop is inside the selection; otherwise only the hovered row updates.
- Palette tooltips no longer derive a skill from the selected pawn or call the logging skill lookup. They list relevant skill names and all global WorkGivers. UI skill lookups use a guarded `SafeBestSkill` that skips missing `SkillRecord`s instead of triggering the fallback log.
- Lane tooltips split `Skill`, `Passion`, `Level` and `Rank`; description/all WorkGivers and the pawn override hook remain.
- Vanilla passion icon colors are preserved (white tint around the texture); cards are ~14 px tighter and the ghost uses the new width.

### Kept
- Colonist-bar pawn order, resurrection reapply-first, simple/manual Work-tab fixes, return button, right-click max, selection, Recommend/Details, colors, auto-recommend and save/load.

## [0.3.0-alpha.11] - 2026-11-16

### Changed
- Pawn rows now follow `Find.ColonistBar.GetColonistsInOrder()` filtered to visible free colonists, with `Find.CurrentMap.mapPawns.FreeColonists` as fallback. Revived pawns return to their bar position instead of jumping to the end.
- Replaced the built-in scrollbars with thin custom scrollbars outside the content (right gutter and below the lane), so the last row is not cut. Wheel works over names and lanes; names only scroll vertically; `Auto-hide scrollbars` Mod Settings option (default true).
- Palette is now a 3-row grid in natural `naturalPriority` order with horizontal slide and compact ellipsized chips.
- Added a Pawn/Work search row below the palette: Pawn name filter, WorkType selector plus text filter (`defName`/`label`/`labelShort`), and an inverse `¬` "without this work" button; filters combine with AND.
- Ghost drag is now an empty placeholder block at the exact drop slot; the held card follows the cursor with content, and the same renderer is used for palette drops and lane reorder. No tooltip while dragging.
- Cards are tighter (~160×30), WorkType names are capitalized, and `WorkTypeColorRegistry` gives each WorkType a deterministic colour (user overrides stored in Mod Settings for a future picker). Lane tooltips show description, all WorkGivers, best skill and current rank (with a `PawnSpecificOverrideHook`); palette tooltips show description, global WorkGivers, compressed name and context skill.
- Reduced portrait/name gap and ellipsis padding; age/health stay compact on the right with a full row tooltip.

### Fixed
- Resurrection/faction change now always checks for a stored order first and reapplies it; only a pawn with no stored order is treated as new. Clear `Reapplied stored order` / `Recommended new pawn` logs; dead-but-not-destroyed entries are kept.

### Kept
- Simple/manual Work-tab fixes, `View: Draw` return button, right-click max, `Find.Selector` selection, Recommend/Details, pins/scoring, hooks, save/load and the vanilla >4 priority patch.

## [0.3.0-alpha.10] - 2026-11-16

### Fixed
- Simple Work-tab mode (`Find.PlaySettings.useWorkPriorities == false`) now defers to vanilla: checkboxes work and no numeric cells appear. Manual mode keeps the 0..max numeric cells.
- Removed "Trying to set work to invalid priority" log spam: `SetPriority` above 4 is intercepted, written straight into the private priorities map, notified and captured; the original method (and its log) is skipped. Simple-mode 0–4 still uses vanilla.
- `View: Draw` return button postfix now uses the real `DoWindowContents(Rect rect)` parameter name (the old `inRect` caused a Harmony initialization failure). Compact Work Tab uses the same `MainTabWindow_Work`, so the button appears there too.

### Added
- Single compact **WorkType palette row** above the matrix (all visible types, horizontal scroll) with drag-to-lane:
  - floating drag card shows the hovered pawn's passion/level, or red `Incapaz`;
  - ghost insertion marker at the exact drop slot;
  - valid drops add at the slot; existing WorkTypes move/reorder; adjacent ghost is a no-op;
  - multi-selection applies the same WorkType/position to every selected pawn;
  - incapable pawns are skipped and reported with one grouped message.
- Portable pawn column: ellipsized name/title, compact right-side age/health, and a row tooltip with full name, age, title, health and active WorkType count.

### Kept
- Selection via `Find.Selector`, Recommend/Details, View: Numeric/Draw redirects, search filtering, flat cards, pins/scoring, incapacity filtering, hooks, respawn and save/load.

## [0.3.0-alpha.9] - 2026-11-16

### Changed
- Vanilla Work-tab right-click now jumps from priority `0` to `max`; otherwise it decrements by 1. Left-click still cycles `0 → 1 → … → max → 0`.
- Renamed the top-bar `R` button to **Recommend**; it now applies the recommendation to **all selected free colonists**.
- The fixed pawn column now draws each pawn's portrait (~32×32, scaled to row height) alongside name and title.
- Replaced the Draw/Manual/Both cycle with a clear view control: **View: Numeric** in Work Control opens the vanilla Work tab, and the vanilla Work tab draws a **View: Draw** button that opens Work Control. Both use `Find.MainTabsRoot`; neither tab is hidden.
- Initialization and new-pawn behavior now follow the Mod Settings checkbox **Auto recommend new colony** (default on). Off = copy the vanilla order with no automatic recommendation; on = current scored recommendation. The top Recommend button always works.

### Added
- Selection is now driven by `Find.Selector`: selected rows highlight, single click selects, shift-click toggles, and double-click selects, pans the camera and closes Work Control. Selection stays in sync with the vanilla tab.
- Mod Settings checkbox `Auto recommend new colony`.
- `WorkTabViewPatch` adds the vanilla Work tab's `View: Draw` return button.

### Kept
- Search filtering, flat single-line cards, shared horizontal scroll, outer vertical scroll, pins/scoring, incapacity filtering, Details window, hooks, respawn and the vanilla >4 priority patch.

## [0.3.0-alpha.8] - 2026-11-16

### Changed
- Removed the per-row `R` button. The recommendation is now a top-bar **R** button that acts only on the selected Work Control row/pawn; it is disabled when nothing is selected and never guesses a pawn.
- Added a top-bar **Details** button, enabled only with a selected row. It opens `Dialog_WorkControlDetails`, a read-only `Window` (`doCloseX`, `resizeable = false`, `absorbInputAroundWindow`, with a Close button) showing the pawn name/title, top skills with levels and passion icons, and the WorkType order with rank, WorkType name, best skill/passion and status (active/off/incapable).

### Unchanged
- Flexible filtering pawn search, flat single-line cards, row selection and double-click select/camera, one shared horizontal scroll, outer vertical scroll, Draw/Manual/Both modes, Open Work tab, and the vanilla Work-tab >4 priority patches.

## [0.3.0-alpha.7] - 2026-11-16

### Added
- Vanilla Work-tab manual priorities can now exceed 4. A clean-room Harmony prefix on `WidgetsWork.DrawWorkBoxFor` draws the capable free-colonist cell and cycles left-click `0 → 1 → … → max → 0`; right-click decrements.
- `WorkOrderService.GetManualMaxPriority(Pawn)`: dynamic `max(4, visible capable WorkTypes)`, capped at 99, with a logged 99 fallback on failure.
- `>4` cells draw a distinct blue box, cyan number and border, with a higher-priority tooltip `Priority N of max (above vanilla 4)`.

### Changed
- `Pawn_WorkSettings.SetPriority` is normalised to `0..max` and its postfix calls `Notify_UseWorkPrioritiesChanged` once (skipped while `IsApplying`); the existing capture rebuilds the stored order with no recursion.
- Priorities 0–4 keep vanilla priority colours; `0` stays an empty cell.
- Incapable cells and non-free-colonist pawns are left to vanilla.

### Known limitations
- Another mod prefixing `WidgetsWork.DrawWorkBoxFor` may win the Harmony order, leaving the vanilla cell capped at 4.
- Dynamic max falls back to a fixed 99 if the count fails.

## [0.3.0-alpha.6] - 2026-11-16

### Changed
- **Flat single-line cards**: card height ~30 and row height ~42. Fixed order on one line: passion icon → best skill level → WorkType name (ellipsized, full name in tooltip) → `×`. When the WorkType has no relevant skill, only the name and `×` are drawn (no level/passion placeholders). Subtle background with hover/drag highlight and no card border.
- **Search now filters**: a non-empty pawn search draws only matching rows and shows a centered `No pawns match` when empty. It no longer highlights; it never selects pawns, changes orders or changes priorities. Matching is flexible across `LabelShort`, full/short name, colored name, title and first/nick/last name components.

### Added
- Search-aware selection: a selected pawn that is filtered out keeps its internal selection and is simply not drawn.
- Refined double-click: if the pawn is already selected in game, nothing happens; otherwise the previous game selection is cleared, the pawn is selected, and the camera jumps to it. Single click remains visual-only.

### Deferred
- Vanilla Work-tab low-priority-cap patch and Draw/Manual/Both mode changes remain out of scope for this iteration.

## [0.3.0-alpha.5] - 2026-11-16

### Changed
- Reduced outer/internal margins to ~4 px, card height to ~60 and row height to ~78 while keeping the two-line card (ellipsized name + skill line).
- Passion `*`/`**` text markers replaced by the vanilla `WidgetsWork.PassionWorkboxMinorIcon` / `PassionWorkboxMajorIcon` 12×12 textures next to the skill level.
- View mode is now a persisted per-save `WorkViewMode` (`Draw`, `Manual`, `Both`, default `Both`) with a header control cycling Draw → Manual → Both → Draw. Manual mode copies the vanilla order at initialization instead of auto-recommending.

### Added
- Pawn-name search field above the matrix that highlights matching rows only (no selection, filtering or order changes).
- Visual row selection on click (highlight + border), with double-click selecting the pawn in game and moving the camera (`Find.Selector.Select` + `CameraJumper.TryJump`).
- "Open Work tab" header button that switches to the vanilla Work tab via `Find.MainTabsRoot.ToggleTab`; both tabs remain available.

### Deferred
- Vanilla Work-tab low-priority-cap patch (manual 1..N in the vanilla tab) remains for the next spike.

## [0.3.0-alpha.4] - 2026-11-16

### Fixed
- Compact card height (~64) and row height (~86) so each card is exactly two lines with no empty line below the skill line.
- Resurrection/partial-order oscillation: the vanilla capture now ignores `EnableAndInitialize` (`IsInitializing`), spawning (`IsSpawning`), our own writes (`IsApplying`) and a 120-tick window after spawn/resurrection, so a partially initialized vanilla Work tab can no longer overwrite a stored order and low-skill 0/1 entries are preserved.

### Changed
- `+` picker now lists the remaining visible WorkTypes with their best relevant skill level (`-` when none) and shows incapable types greyed out as `Incapaz` (disabled, not addable).
- Recommendation scoring: `Patient`, `PatientBedRest` and `Firefighter` are pinned first (when capable, in that order), then capable types are scored (no relevant skill `0`; level 0 no/minor/major passion `-3`/`1`/`3`; level ≥1 `level*2 + 2/4`), tie-broken by `naturalPriority` descending. Existing-colony copy is untouched.
- Colony initialization moved from tab-open to `GameComponentTick` once a map exists, so opening the vanilla Work tab first no longer prevents initialization; the tab call remains idempotent.

### Added
- `IsInitializing` flag plus Harmony prefix/postfix around `Pawn_WorkSettings.EnableAndInitialize` and `EnableAndInitializeIfNotAlreadyInitialized`.
- Per-pawn `captureSuppressedUntilTick` (runtime-only) set on spawn/resurrection and faction change to suppress stale vanilla capture.

## [0.3.0-alpha.3] - 2026-11-14

### Fixed
- WorkType cards are now exactly two visual lines: an ellipsized name (full name in the tooltip) and the best relevant skill level plus passion marker. The name no longer wraps into a third line.

### Changed
- Incapable WorkTypes are filtered out of the lane, the default order, stored-order reads/writes and the `+` picker, so they never appear as grey cards and cannot be dragged or added.
- `AbysmalOrderedWorkGameComponent` now persists a one-time `initialized` flag.
- `Cleanup` keeps entries for dead (but not destroyed) pawns so resurrections can reapply.

### Added
- `WorkOrderService.EnsureColonyInitialized`: on first open, an existing colony copies its vanilla Work-tab order without writing; a new/default colony applies a skill recommendation once.
- Skill recommendation for new colonists and an isolated per-row `R` button ("Generate recommendation") that affects only that pawn.
- Harmony postfix on `Pawn_WorkSettings.SetPriority` that rebuilds the stored order from vanilla Work-tab edits, guarded by `IsApplying` and skipped while a pawn is spawning.
- Harmony postfix on `Pawn.SpawnSetup`: reapplies a stored order on resurrection and recommends/applies for a new colonist with no stored order.
- Harmony postfix on `Pawn.SetFaction` covers recruited colonists (and other newly player-controlled pawns) that never re-spawn, recommending/applying an order if they have none.

## [0.3.0-alpha.2] - 2026-11-14

### Fixed
- `AbysmalOrderedWorkGameComponent` now exposes a `(Game game)` constructor so RimWorld can instantiate it; the parameterless constructor caused `MissingMethodException: Constructor on type ... not found` in `Player.log`. The `GetOrCreate` fallback also uses `new AbysmalOrderedWorkGameComponent(Current.Game)`.

### Changed
- Work Control layout now mirrors the vanilla Work tab: one row per free colonist, a fixed pawn name column on the left and a WorkType card lane on the right.
- Replaced the single-pawn selector with all free colonists shown as rows.
- One shared horizontal scroll moves every row's lane together; one outer vertical scroll covers all rows. Compact cards (~190×80) with full wrapped WorkType names.
- Header now labels the pawn and work-order columns; the former per-pawn result table is no longer drawn.

### Added
- Each card shows the best relevant skill level for that pawn/WorkType, or `—` when there is no relevant skill.
- Passion marker hook: temporary `**` (major) / `*` (minor) text behind a single method so a future icon can replace it.
- Card tooltip lists each relevant skill and level; incapable cards show a generic `Incapaz` label and tooltip.

### Removed
- Read-only result table from the main Work Control view (deferred to a future collapsible panel).

## [0.3.0-alpha.1] - 2026-11-14

### Added
- New full-screen **Work Control** bottom tab (`MainTabWindow_WorkControl`) with a `MainButtonDef` at order 15, between Work and Schedule. It does not replace the vanilla Work tab.
- Pawn selector for player free colonists only; selecting a pawn loads its lane and never applies priorities.
- Horizontal, scrollable WorkType lane with full names; add (`+`) picker, remove (`×`, off), drag reorder, dense rank and grey incapable types.
- A second outer vertical scroll enclosing the pawn list, lane and result table; the horizontal lane scroll position is preserved when switching pawns.
- Per-pawn order persistence through `PawnWorkOrder` and `AbysmalOrderedWorkGameComponent`, with basic null/dead pawn cleanup.
- `WorkOrderService` normalizes with `DenseRank`, builds dense ranks and writes directly into the private `Pawn_WorkSettings.priorities` map (falling back to `SetPriority`), then calls `Notify_UseWorkPrioritiesChanged`.
- Read-only result table below the lane showing rank, WorkType and status.

## [0.2.0-alpha.2] - 2026-11-13

### Fixed
- Removed the `Pawn_WorkSettings.LowestPriority` reflection write; that field is `const`, so `FieldInfo.SetValue` threw `FieldAccessException: Cannot set a constant field` and broke the Mod Settings window.
- The dense-rank test now writes ranks directly into the private `Pawn_WorkSettings.priorities` `DefMap<WorkTypeDef,int>`, bypassing the `SetPriority` clamp; it falls back to `SetPriority` when the field is unavailable.
- The test button is hidden and replaced with `Load a colony to run the dense-rank test.` when `Find.CurrentMap == null`.
- Wrapped the test body in `try/catch` and log `[Abysmal Ordered Work] Dense rank test failed: ...` so a failure cannot escape `DoSettingsWindowContents` and unbalance `BeginScrollView`/`EndScrollView`.
- Dense-rank logs now include the last work type's rank so a surviving high rank (vs. a clamp to 4) is visible.

## [0.2.0-alpha.1] - 2026-11-13

### Added
- Pure `AbysmalOrderedWork.Core` project with `DenseRank.NormalizeOrder` and `DenseRank.BuildRanks`.
- Console test harness (`Tests/AbysmalOrderedWork.Tests`) covering normalization, dense ranks, appended ids, and null inputs.
- Technical-spike Mod Settings button (`Test dense rank on colonists (log)`) that writes dense rank 1..N to free colonists' `Pawn_WorkSettings`, raises `Pawn_WorkSettings.LowestPriority`, and logs the result.
- Version metadata (`About.xml`) and changelog tracking.

### Changed
- `AbysmalOrderedWork.Core` targets `net10.0` to match the mod and test projects (offline build without `NETStandard.Library`).
- README documents the spike and warns not to use it in a main save.

## [0.1.0] - 2026-11-13

### Added
- Initial def-layer prototype: order work types and work givers, split a work type from a base type plus givers, merge givers into an existing work type.
- Split work types copy work tags, skills, life-stage availability and mech availability so traits and incapacities keep working.
