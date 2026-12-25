---
title: README
owner: TBD
sources:
  - docs/README.md
verified: a783b58
status: current
---

# Ordered Work documentation map

> Note: Documentation in this repository is AI-authored (el Gentleman) under the direction and review of the project owner (nightmare123487).

Start with the need, not the file list.
Last reviewed: **2026-12-24** (config UI refinement R7.2 suite 485: WorkType clothing group title is `WorkTypes and clothing`, obsolete separate-list notice/spacing removed, row reserve aligns name, conditional clothing button and color swatch with clean gaps, and the clothing action row adds `Clear all WorkType tags` (disabled without assignments, two-phase 5-second/outside-click confirmation, clears only template assignments, global tags/saves untouched); config UI refinement R7.1 suite 483: global Tag/Schedule/Focus library pickers/managers and global config export/import lists show only name + date with no content preview or content tooltips, shared pure `LibraryRowRules` formatting with localized `No date` fallback, and global Focus/Schedule editors drop bottom summary/context labels while keeping concise hour labels; config UI refinement R6.3 suite 479: named global config snapshots in the fixed `Config/OrderedWork` folder (`*.owconfig.json`, default/prefill `global-config` compatible with the legacy file, shared exact name validation, deterministic requested list with metadata/validity and invalid/unreadable diagnostics, overwrite-confirm named export keeping other configs and `.bak`, named import zero-mutation validation with existing backup/rollback/restart confirmation, export name dialog with shared red-border validation and single Export action, footer-free import picker listing all snapshots and alert/log invalid abort); config UI refinement R6.2 suite 475: global Focus editor WorkType-name-only drag rows with right-click hour-only removal, 8-column stacked hour grid with existing WorkType palette colors for occupied hours, dedicated hour label row below the name and footer-free WorkType picker; global Schedule editor reuses `ScheduleBrush`/`UiPaintGesture`/`ScheduleVisuals` colors over an 8-column stacked 24-hour paint grid with brush picker and right-click reset; global pickers are footer-free single-click select-close with five-row visible sizing and standalone X dialogs drop Cancel while destructive confirmations keep it; config UI refinement R6.1 suite 471: active-game/map Thing guard for clothes tooltips/metadata; selected-only auto-import lists with footer-free add picker and right-click selection-only removal; WorkType clothing tag buttons embedded between swatch and name behind the include checkbox, standalone row list removed; config UI refinement R5 docs closeout: suite 468 counts/status reconciled, pending in-game runtime checklist in odd/tasks/config-ui-refinement.md L8; config UI refinement R4: global config profile-synthetic WorkType recognition (active/pending + snapshot profiles) fixes false missing-def warnings while real missing defs/mods still warn and stay preserved; profiles audit/consolidation proposal pending user decision; suite 468; config UI refinement R3 part 2: Scheduler/Focus global preset managers/editors and strict global create/update/delete/replace-content backend with previews, blocking confirmations, invalid-file abort and Scheduler-tab entry sections (22 unique sections); suite 466; config UI refinement R3 part 1: explicit `Update global...` action on the equipment/scheduler/focus save/export dialogs with refreshed strict global target picker, target-naming blocking confirmation, `replaceGlobalId` backend path preserving target Name/Id, no local save, invalid-file alert/log abort, adaptive action-button widths and EN/ES/ES-LatAm parity; suite 463; config UI refinement R2: Focus tab renamed Scheduler with separate Scheduler/Focus auto-import sections there, Tags auto-import moved to Equipment next to the global tag library, combined General auto-import removed (20 unique sections), and shared left-aligned `UiCheckboxRow` standard across Config Mod; suite 460; config UI refinement R1: compact dynamic WorkType clothing tag button and standard None-first zebra picker with no footer actions, click/Enter select-close and missing-tag warning row; suite 458; rounds 37-38 documentation sync: safe-zone global default switch, per-pawn Inherit/On/Off override, draft restore, explicit apply-to-all and remaining pickers; Round 39-47: layered/new safe-zone overrides per save, source-map removal and linked maps model, `UiMiniCheck` map-selector checks, scope picker/resets, follow-map-view switch, dynamic header allocation and bold title measurement, pawn shared normal-zone assignment (schema 8), Details cleanup; Round 48: zones/safe-zone module legacy removal (no legacy saves accepted, policy schema 9), removed map-link checks and `UiMiniCheck`, simplified Details switch rows, global apply-all normal zone modal with link-aware/unlink actions; Round 49: apply-all dialog renamed **Assign Area to All Colonists** (no Cancel — X/Esc; side-by-side equal-width **Assign all**/**Unlink & assign all** via `PresetDialogMetrics.SideBySideWidths`, explicit scope tooltips) and localized vanilla area default names (`AreaDefaultLabel` base + `AreaManager.TryMakeNewAllowed`); suite 288; Round 50: zones/safe-zone module refactored into partial files (`SafeZoneRules` `.Effective`/`.Scope`/`.Zones`, `SafeZoneService` `.Resolution`/`.Lifecycle`, `ZoneAssignmentService` `.Assign`/`.Resolve`, `Dialog_ZoneManager` `.List`/`.SafeZones`/`.MapActions`, `Dialog_WorkControlDetails.Zone` `.Normal`/`.Safe`/`.Clipboard`) with shared helpers (`SafeZoneStore` lookups/effective helpers, `ZoneAssignmentService.IsUsablePawn`/`MatchesAreaIdentity`, `ZoneUiText`, `ZoneColorUi.UnrestrictedSwatch`, `ZoneManagerRects.RowSwatchRect`, `UiPresetDialog.DrawMessage`, scope-picker `TwoPhaseLabel`/`ResetTooltip`) and dead code removed (`ZoneDefinitionStore.cs` deleted, `ZoneDefinition`/`FindDefinition`/`ResolveBindingZoneLabel`/label-only fallback/definitions plumbing removed from `ZonePolicyRules`, legacy `ResolveArea` overload, `SafeZoneStore`/`ZoneAssignmentService`/`UiSpacing`/`WorkPanel` dead members, dead key `OrderedWork.Zone.Manager.SafeZoneDragTip`); behavior unchanged; suite 288; Round 51: legacy/dead cleanup closed aggressive migrations and removed dead Config helpers (suite 288); Round 52: post-work restore (`PawnWorkOrder.pendingWorkRestore`, policy schema 10) and session-end inventory cleanup/trim implemented (suite 289); Round 53: clothing lifecycle simplification and cleanup cure (T1–T5) — local replace + drop cleanup with no storage destinations, vanilla-drop post-work restore with session anchor/origin search, shared inventory/primary search origin, `equipmentAutoPrimary` and Simple Sidearms coordination warning, generic vanilla container extraction, pending container-take inventory cards, container-cell route ordering; docs synced at suite 299; equipment workflow refinement L1–L6 — split log scopes (Lifecycle 64 / Search+Anchors 256 / Verbose 512) with dedupe/throttle, one plan per tick cycle with pending-as-worn and no-op backoff, `WorkDestination` reference, anchors as WorkType search + fast local release station, vanilla `JobDefOf.Wear` from outfit stands/apparel sources with explicit-only `UseOutfitStand` swap, 3-state `equipmentPrimaryMode` with legacy migration and conflict warning, container-cell route for vanilla Wear from a held source; L1 follow-up log quiet cure (commit `e737d23f`: lifecycle logs only actionable events, PreWork/PostWork/Autonomy diagnostics in Verbose, restore summary gated, per-pawn signature throttles); docs synced at suite 314; B1 strict safe-zone active/visible threats and compatibility APIs (suite 317); B2 hunting 3-state policy (suite 322); B3 Zones button relocation and B4 anchors success refinements; suite 327/327; config module tabs T1–T4 split Mod Settings into six module-centered tabs with module master switches first and session-only tab/scroll state; suite 329; module master switches T1–T2 shorten tab labels to one keyword (General / Equipment / WorkType / Focus / Zones / Advanced) and add persisted Focus planning (`focusPlanningEnabled`) and Zones/Safe zones root switches (`zoneSystemEnabled`, `safeZoneModuleEnabled`; defaults ON, backwards compatible) with hidden module UI, suspended safe-zone/normal-zone application and managed-restriction release while preserving stored data and sync docs/localization/tests; suite 336; frame optimization pass: persisted view-only UI refresh interval (default 60, 15..250), filter snapshot cache reuse, WorkControl Stopwatch frame timing summaries and pure refresh/timing tests; suite 343; scroll unification T2/T3 part B: all remaining surfaces (SplitMerge columns, OrderEditor, UiDragList, WorkControlGrid, horizontal-only WorkType palette, giver/merge columns) migrated to the shared `UiScrollPane`/`WorkGridScrollView` core with uniform 12 px tracks, overflow-only gutters, row snap, explicit grid tracks above the matrix, nested plain/Shift wheel priority and no Ctrl+wheel exception or raw scroll surface; suite 352; measures-aesthetics T1 removes the Work Control auto-hide scrollbar option/behavior and always draws overflow tracks; measures-aesthetics T2/T3 standardize workspace windows through UiWindowPolicy (non-blocking flags + text focus guard), remove manual camera/time handlers, use GameFont.Small measured Details navigation and add PawnPicker portraits with icon row reserve; suite 356; measures-aesthetics T5 adds the shared quality color system (pure `QualityColorRules` palette, optional `qualityColors` override storage, `QualityColorRegistry`/`QualityUi`) across clothing/equipment views; measures-aesthetics T6 slice 1 adds WorkType color swatches with reset helpers and the Config Mod WorkType `Skill capacity colors` section (`Dialog_ColorWheelPicker`, `SkillTintRules`/`WorkTypeTintRegistry`, `skillTintColors`, live border updates); measures-aesthetics T6 slice 2 adds the Config Mod Equipment `Quality colors` section (dynamic non-negative slots, shared picker, per-slot/reset-all), `QualityColorRegistry` override persistence and quality-tinted card/cell backgrounds replacing dots; config color polish fixes safe quality-slot label membership, moves `Reset WorkType colors` into the rules action row and opens color pickers on either swatch mouse button with reset only via reset buttons; suite 366; quality cell background refinement tints covered pawn Equipment cells by worn quality (no green) and updates `CellsLegendWorn` copy; suite 367; measures-aesthetics T4 adds pure `PanelSizeRules` 10-row large / 5-row compact row caps and screen-bounded window clamps across pickers/dialogs (private 12-row cap and fixed 520x640/380x520/340x300 sizes migrated) with tests; suite 370; UI spacing standardization T2–T6 complete (UiSpacing audit/migration, reconciled layout rules and `TestUiSpacingContractGuard`; suite 371; detail panel selection sync adds pure `DetailSelectionSyncRules` and bidirectional world-selection follow in `Dialog_WorkControlDetails`; suite 372; detail navigation tooltips append the current bound vanilla hotkey label with plain fallback and localized `OrderedWork.Main.HotkeyTip`; suite 373; T2b missing-mod/new-object tolerance preserves unknown equipment defNames and hand-group marks through normalize/load/save, excludes unresolved defs from Addable/Available, keeps text rows reorderable and skips them in planning/execution until resolved; suite 380; per-save config snapshot T3 adds pure Core snapshot envelope models and equipment-set validation/planning (no IO/UI), suite 389; per-save equipment config T4 adds pure Core `SaveEquipmentConfig`/rules and the additive Scribe `saveEquipmentConfig` block with one-time copy migration/seeding and T5 accessors (no runtime switch/UI), suite 397; per-save equipment T5 routes in-game equipment sets through the save-local container with explicit library methods, resolves/edits the WorkType→set map per save, and invalidates revision/catalog/cache context on changes and lifecycle; suite 405; Batch 1 foundations persist per-system auto-import settings and the one-tag-per-WorkType clothing template with pure AutoImportRules/SaveNameRules/WorkTypeClothingTagRules (no UI/backend yet); suite 410; per-save config T6 adds the equipment-set tag export/import/replace backend over the fixed global library folder with shared name validation, strict file/schema validation, conflict/global-replace semantics, fresh local copies with readable unique names, pre-import backups and atomic local apply (no UI dialogs yet); suite 419; T7 equipment-tag Save/Load export/import/replace UI adds shared `UiNameField`/`SaveNameFieldRules` validation, Save/Export/Save & Export, Import/Import & Replace with target-first destructive confirmation, refreshed `Dialog_EquipmentGlobalTagPicker`, conflict/replace modals, missing-def alerts and EN/ES/ES-LatAm keys; suite 421; Batch 3a adds new-save Tags auto-import seeding with dangling exact-name fallback, the Mod Config General auto-import section, the WorkType clothing compatibility template UI/picker/missing tooltip and active-game `Apply to current save` action; suite 425; Batch 3b adds the Config Mod Equipment tab Global tag library section and global tag manager panel plus the library-mode tag editor/load/name flows over the fixed global library with strict reads, blocking Delete/Replace confirmations and EN/ES/ES-LatAm keys; suite 428; Batch 4 adds scheduler per-save storage (`saveScheduleConfig`) with one-time copy migration and new-save Scheduler auto-import seeding, explicit `SchedulePresetStore` library methods, `SchedulePresetSnapshotService` fixed-folder export/import/replace with backups and missing-def warnings, and `Dialog_SchedulePreset` Save/Export/Save & Export + Import/Import & Replace UI with shared name validation and blocking conflict/replace modals; suite 439; Batch 5 adds focus per-save storage (`saveFocusConfig`) with one-time copy migration and new-save Focus auto-import seeding, explicit `WorkFocusPresetStore` library methods, `FocusPresetSnapshotService` fixed-folder export/import/replace with backups and missing-def warnings, and `Dialog_FocusPreset` Save/Export/Save & Export + Import/Import & Replace UI with EN/ES/ES-LatAm keys; suite 450; Batch 6 full global config perfect-copy export/import and final docs/status: fixed `Config/OrderedWork/global-config.owconfig.json` (`format` `orderedwork.globalconfig`, `schemaVersion` 1, `exportedUtc`, advisory `source` mod/game/activeMods metadata) captures every persisted ModSettings value (including `workTypeColors`/`skillTintColors`/`qualityColors`, auto-import modes/lists/include-WorkTypes, `workTypeClothingTags`, tuning and UI/equipment/zone settings), all global WorkType profiles (active profile name + profiles) and the global equipment/schedule/focus/work libraries; strict validation rejects unreadable/malformed/missing-section/future-schema payloads with structured errors, `Log.Warning`/`Log.ErrorOnce` and zero mutation; missing/unknown defs and mods are preserved and warned; import requires a blocking destructive confirmation, writes `backups/global-config-<yyyyMMddHHmmss>.owconfig.json` first, replaces global state all-or-nothing with rollback, never touches save-local containers or live DefDatabase and applies the imported profile after restart; Config Mod → Advanced adds `Global configuration` with Export (overwrite confirmation) / Import (prevalidate + confirmation + restart notice) and EN/ES/ES-LatAm parity; suite 456. Added docs/tasks for the fixed global config snapshot, full settings/profile/library round-trip, strict validation/backup/rollback import and Advanced-tab UI; suite 456).

R7.2 config UI polish (`odd/tasks/config-ui-polish.md`): `WorkTypes and clothing` group title and cleanup, clean conditional WorkType row reserve, template-only `Clear all WorkType tags` two-step action with 5-second timeout/outside-click reset, suite 485.
R7.1 config UI polish (`odd/tasks/config-ui-polish.md`): shared name + date-only library rows, no editor summary/context labels, suite 483.

## How-to

| Goal | Document |
|---|---|
| Install the mod | [install.md](how-to/install.md) |
| Use Work Control | [use-work-control.md](how-to/use-work-control.md) |
| Use the pawn Equipment tab | [use-pawn-equipment-tab.md](how-to/use-pawn-equipment-tab.md) |
| Create and edit equipment sets | [edit-equipment-sets.md](how-to/edit-equipment-sets.md) |
| Configure work rules and split/merge | [configure-work-rules.md](how-to/configure-work-rules.md) |
| Configure hourly focus | [schedule-focus.md](how-to/schedule-focus.md) |
| Build, test and install a dev build | [develop.md](how-to/develop.md) |
| Prepare a feature or extension | [prepare-change.md](how-to/prepare-change.md) |
| Before touching a module | [change-safety.md](how-to/change-safety.md) |
| Validate Equipment in game | [validate-equipment-runtime.md](how-to/validate-equipment-runtime.md) |

## Reference

| Lookup | Document |
|---|---|
| Current features and limitations | [features.md](reference/features.md) |
| Architecture and dependency rules | [architecture.md](reference/architecture.md) |
| Work Control behavior | [work-control.md](reference/work-control.md) |
| Work Panel (Details Work tab) behavior | [work-panel.md](reference/work-panel.md) |
| Equipment assignments and overrides | [equipment-assignments.md](reference/equipment-assignments.md) |
| Equipment execution | [equipment-execution.md](reference/equipment-execution.md) |
| Addable module | [addable.md](reference/addable.md) |
| Equipment and vanilla API boundaries | [equipment-vanilla-api.md](reference/equipment-vanilla-api.md) |
| Equipment metadata panel (editor) | [equipment-metadata-panel.md](reference/equipment-metadata-panel.md) |
| Equipment technical debt and simplification | [equipment-technical-debt.md](explanation/equipment-technical-debt.md) |
| Equipment settings | [equipment-settings.md](reference/equipment-settings.md) |
| Mod Settings behavior | [mod-settings.md](reference/mod-settings.md) |
| Policy data model | [policy-data.md](reference/policy-data.md) |
| Save and config layout | [save-and-config.md](reference/save-and-config.md) |
| Hourly focus, zones and safe zones reference | [schedule-focus.md](reference/schedule-focus.md) |
| UI layout constraints | [ui-layout-rules.md](reference/ui-layout-rules.md) |
| UI gadgets | [ui-gadgets.md](reference/ui-gadgets.md) |
| Build verification | [verification.md](reference/verification.md) |
| Localization boundaries | [localization.md](reference/localization.md) |
| Credits and compatibility | [credits.md](reference/credits.md) |

## Architecture (new)

| Document | Purpose |
|---|---|
| [C4 context](architecture/c4-context.md) | System and external actors |
| [C4 containers](architecture/c4-containers.md) | Deployable units |
| [Glossary](glossary.md) | Domain terms |
| [Equipment feature](features/equipment/README.md) | Equipment subsystem |
| [Work Control feature](features/work-control/README.md) | Work Control subsystem |
| [Security](security/auth.md) | Auth, data classification, threat model |
| [ADR 0001](adr/0001-dressing-anchors-map-scoped.md) | Dressing anchors |
| [ADR 0002](adr/0002-dense-rank-per-pawn-orders.md) | Dense rank per-pawn orders |
| [ADR 0003](adr/0003-hourly-focus-overlay.md) | Hourly focus overlay |
| [Operations](operations/local-setup.md) | Local setup, deploy, config, errors |

## Explanation

| Understand | Document |
|---|---|
| Equipment design | [clothing-equipment-design.md](explanation/clothing-equipment-design.md) |
| Post-work restore and inventory cleanup | [post-work-cleanup-plan.md](explanation/post-work-cleanup-plan.md) |
| Pre-work equipment analysis | [pre-work-equipment-analysis.md](explanation/pre-work-equipment-analysis.md) |
| Design history notebook | [design-notebook.md](explanation/design-notebook.md) |
| Why hourly focus is an overlay | [schedule-focus.md](explanation/schedule-focus.md) |
| Split/merge rationale | [split-merge.md](explanation/split-merge.md) |
| Project health and boundaries | [project-health-audit.md](explanation/project-health-audit.md) |
| Hidden and always-active WorkTypes | [worktype-visibility.md](explanation/worktype-visibility.md) |
| Frame-time strategy | [performance.md](explanation/performance.md) |
| Nullable migration | [nullable-migration.md](explanation/nullable-migration.md) |

## Archive

Historical material, not current guidance:

- [Alpha 4 summary](explanation/archive/alpha4-summary.md)
- [Dense-rank spike](explanation/archive/dense-rank-spike.md)
- [Checklist through alpha.338](explanation/archive/checklist-through-alpha338.md)
- [Status through alpha.338](explanation/archive/status-through-alpha338.md)
- [Legacy policy data](explanation/archive/policy-data-legacy.md)
- [Legacy clothing design](explanation/archive/clothing/README.md)

## Project state

Working files, not Diátaxis docs:

- [STATUS.md](../STATUS.md)
- [CHECKLIST.md](../CHECKLIST.md)
- [CHANGELOG.md](../CHANGELOG.md)
- [Equipment next batches](../odd/tasks/equipment-next-batches.md) — current functions/tags, B2 integration order, E/C, reserves and roadmap.
- [Archived equipment batches](../odd/tasks/archive/README.md) — historical B0/B1 plan and the superseded UiDragSession drag design.
- [Equipment drag model](./explanation/equipment-drag-model.md) — truth vs visual projections, ownership, API and debugging law.
- [Equipment naming](./reference/equipment-naming.md) — canonical domain/surface/view vocabulary and rename workflow.
