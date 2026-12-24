# Ordered Work — Current Checklist

Last updated: **2026-12-24**
Version: `0.3.0-alpha.339`
Automated state: build **0/0**, tests **458/458**, localization **0/0**.

This checklist is current scope only. Historical alpha-by-alpha checklists are archived at [archive/checklist-through-alpha338.md](docs/explanation/archive/checklist-through-alpha338.md).

## Automated verification

- [x] Core/profile build clean.
- [x] 458 tests pass.
- [x] Config UI refinement R1 (suite 458): compact measured WorkType clothing tag button (min/max clamp, ellipsis + full-name tooltip, missing warning preserved); standardized `Dialog_WorkTypeClothingTagPicker` (None first zebra row clearing, existing exact global tags plus missing stored-name warning row, no footer actions, click/Enter select-close, Esc/X unchanged, selected-state border, no free typing); EN/ES/ES-LatAm copy updated with Select key removed (parity 0/0); `TestWorkTypeClothingPickerRules` and `TestWorkTypeClothingPickerRefinementWiring` observed RED then GREEN, 456→458 tests; existing 456 tests preserved.
- [x] Per-save config/import-export Batch 4 (T8 Scheduler): pure Core `SchedulePresetData`/`SchedulePresetJsonStore`/`SaveScheduleConfig`/rules/local store/cache and `SchedulePresetSnapshotService` (fixed global `schedules` export/import/replace with strict reads, conflict/explicit global replace, fresh-Guid local copies with readable unique names, target/confirm replace, pre-import backups and missing-def warnings), additive `saveScheduleConfig` Scribe block with one-time copy migration and new-save Scheduler auto-import seeding (None/List/All), save-local `SchedulePresetStore` routing with explicit `*Library` methods and lifecycle/cache invalidation, dangling-safe local delete, `Dialog_SchedulePreset` Save/Export/Save & Export + Import/Import & Replace UI with shared validation and blocking conflict/replace modals, EN/ES/ES-LatAm keys and 11 focused tests (suite 439).
- [x] Per-save config/import-export Batch 5 (T9 Focus): pure Core `FocusPresetData`/`FocusPresetJsonStore`/`SaveFocusConfig`/rules/local store/cache and `FocusPresetSnapshotService` (fixed global `focus` export/import/replace with strict reads, conflict/explicit global replace, fresh-Guid local copies with readable unique names, target/confirm replace, pre-import backups and missing-def warnings), additive `saveFocusConfig` Scribe block with one-time copy migration and new-save Focus auto-import seeding (None/List/All), save-local `WorkFocusPresetStore` routing with explicit `*Library` methods and lifecycle/cache invalidation, preset-only local delete, `Dialog_FocusPreset` Save/Export/Save & Export + Import/Import & Replace UI with shared validation and blocking conflict/replace modals, EN/ES/ES-LatAm keys and 11 focused tests (suite 450).
- [x] Per-save config/import-export Batch 6 (T11/T12): Batch 6 full global config perfect-copy export/import (T11) and final docs/status (T12): fixed `Config/OrderedWork/global-config.owconfig.json` (`format` `orderedwork.globalconfig`, `schemaVersion` 1, `exportedUtc`, advisory `source` mod/game/activeMods metadata) captures every persisted ModSettings value (including `workTypeColors`/`skillTintColors`/`qualityColors`, auto-import modes/lists/include-WorkTypes, `workTypeClothingTags`, tuning and UI/equipment/zone settings), all global WorkType profiles (active profile name + profiles) and the global equipment/schedule/focus/work libraries; strict validation rejects unreadable/malformed/missing-section/future-schema payloads with structured errors, `Log.Warning`/`Log.ErrorOnce` and zero mutation; missing/unknown defs and mods are preserved and warned; import requires a blocking destructive confirmation, writes `backups/global-config-<yyyyMMddHHmmss>.owconfig.json` first, replaces global state all-or-nothing with rollback, never touches save-local containers or live DefDatabase and applies the imported profile after restart; Config Mod → Advanced adds `Global configuration` with Export (overwrite confirmation) / Import (prevalidate + confirmation + restart notice) and EN/ES/ES-LatAm parity; suite 456. Tests added (`TestGlobalConfigSnapshotRoundTrip`, `TestGlobalConfigSettingsNormalize`, `TestGlobalConfigInvalidPayloadsAbort`, `TestGlobalConfigMissingDefsAndModsPreserved`, `TestGlobalConfigImportConfirmationBackupRollback`, `TestGlobalConfigUiWiringAndLocalization`) plus updated `TestSettingsTabMapping`; observed RED then GREEN; 450→456.
- [x] Per-save config/import-export Batch 3b: Config Mod Equipment tab global tag library section + `Dialog_GlobalEquipmentTagManager` (strict list refresh, invalid-file alert/log, New/Edit via library-mode editor, Delete and Replace content with blocking confirm modals naming the target, global-only delete/replace preserving target name/id and local save isolation), library-mode `Dialog_EquipmentEditor`/`Dialog_EquipmentSetLoad`/`Dialog_EquipmentSetName` over the fixed global library with shared validation, strict reads and invalid-abort behavior, core `TryLoadGlobalTag`/`DeleteGlobalTag`/`ReplaceGlobalTagContent`, host cache invalidation and EN/ES/ES-LatAm keys/source tests (suite 428).
- [x] Per-save equipment config container + one-time copy migration/seeding (T4, suite 397).
- [x] Per-save equipment store routing + explicit library methods + save-local WorkType→set runtime/UI resolution, delete reference cleanup and lifecycle/cache invalidation (T5, suite 405).
- [x] Per-save config/import-export Batch 1 foundations: pure AutoImportRules/SaveNameRules/WorkTypeClothingTagRules and persisted global auto-import + WorkType clothing template settings with load normalization and reset defaults (no UI/backend yet, suite 410).
- [x] Per-save config/import-export Batch 3a: new-save Tags auto-import seeding (None/Lista include union/Todo, missing reports, exact-name dangling fallback reconnect, existing-save copy-all migration unchanged), WorkType clothing template UI (one tag per WorkType, exact-global picker + None/Clear, exact missing tooltip, active-game Apply to current save), General auto-import section (3 segmented state buttons, Lista-only editable checkboxes retained disabled in other modes, Tags include-WorkTypes checkbox), Scheduler/Focus settings persisted for later batches, EN/ES/ES-LatAm keys and source/localization tests (suite 425); global tag manager/editor-global mode delivered in Batch 3b (suite 428).
- [x] Per-save config/import-export T7 UI: shared `UiNameField`/`SaveNameFieldRules` name validation, Save/Export/Save & Export with conflict replace modal, Import/Import & Replace with target-first destructive modal, refreshed global source picker, optional import name, missing-def warnings, failure alerts/logs and no-mutation aborts (suite 421).
- [x] Per-save config/import-export T6 backend: fixed global library export/import/replace with shared name validation, strict file/schema validation with no-mutation aborts, conflict/explicit-replace semantics, fresh local Guid + readable unique names, unknown-def preservation/warnings, pre-import backup (failure aborts), local revision/cache invalidation and source guards (no UI dialogs yet, suite 419).
- [x] EN/ES/ES-LatAm key parity.
- [x] No live clothing code, fields or tests.
- [x] Equipment plan, coverage repair and pre-work rules covered by Core tests.
- [x] One planner: `EquipmentResolver` owns execution order, compatibility and per-cell states; the editor plan is an adapter.
- [x] Catalog/set caches have documented invalidation.
- [x] `GetEntry` contract is nullable; normalization moved to load/create boundaries.
- [x] Work Control lane cache uses `ConditionalWeakTable`; `manualMaxCache` is documented as tick-scoped.
- [x] Added Global/Local, search, cell jump and global execution-order drag.
- [x] Unified EquipmentEntry/ExecutionOrder for cells, weapon and inventory.
- [x] Restored the pawn Profile inspect tab as a direct launcher for the per-pawn details.
- [x] Removed diagnostic resize/tab logs.
- [x] Equipment workflow refinement L1–L6 pure rules covered: log split/routing/throttle, verbose gating (PreWork/PostWork/Autonomy diagnostics in verbose, lifecycle actionable events only, restore summary gate), plan-cycle/pending-wear, WorkDestination, AnchorStation, container source/swap, primary control modes + legacy migration, container-cell route (incl. vanilla Wear from a held source); B1 strict safe-zone active/visible threat rules and compatibility API fallback; B2 hunting 3-state policy/migration/suitability/selection/cancel-backoff; B3 Zones button relocation layout and B4 anchors route-corridor/no-downgrade/objective-anchor-release/direct-cycle pure rules; suite 327.
- [x] Strict safe-zone active/visible threat rules covered: downed/sleeping/unconscious/dormant-inactive/invisible-undetected excluded, visible/detected and too-many conditions, in-area standable requirement, no-resolved-area fallback, per-pawn selection preserved, diagnostics reason counts (suite 317).
- [x] Hunting state machine covered: legacy migration, 3-state decision, special-weapon exclusion, effective-range priority/tie-breaks, forced hunts and cancel/negative-search backoff; logs routed to Equipment/EquipmentVerbose (suite 322).
- [x] Zones button relocation and anchors refinements covered: Work Control top bar without Zones + clamped zone-column toggle, Details Zone switch+Zones row metrics, route-corridor search union, worn/pending no-downgrade comparison, objective-anchor release without objective-cell deposit, direct next-WorkType cycle (suite 327).
- [x] Config module tabs covered: six-tab order/labels/unique section mapping (`SettingsTabs`) and per-tab isolated scroll offsets/measured heights (`SettingsTabScrollState`), plus `pwsh scripts/verify.ps1` (build 0/0, tests 359/359, localization 0/0).
- [x] Scroll unification T2/T3 part B covered: new pure `UiScrollRules.SnapScroll`/`ResolveOverflow` tests (plus `ShouldRevealTracks` until removed by measures-aesthetics T1), all remaining surfaces migrated onto `UiScrollPane`/`WorkGridScrollView` (SplitMerge columns with snap, OrderEditor, UiDragList, WorkControlGrid explicit tracks above matrix, horizontal-only palette with auto-hide until T1 removed it), grep proof of zero raw `Widgets.BeginScrollView`/custom track code outside the core, dead `SplitMerge.ScrollbarTip` removed and `SplitMerge.Tip` reworded EN/ES/ES-LatAm parity (suite 352; build 0/0; localization 0/0).
- [x] Measures & aesthetics T1 covered: Work Control auto-hide scrollbar option/behavior removed (`OrderedWorkSettings.autoHideScrollbars`/Scribe/reset, General checkbox, EN/ES/ES-LatAm keys, `UiScrollRules.ShouldRevealTracks`, `UiScrollPane` autoHide/reveal state, `WorkGridScrollView` recent-scroll state, palette/grid plumbing), old configs ignore the obsolete key, overflow tracks always drawn; `TestScrollRulesNoAutoHideOption` source/key guard replaces the removed reveal test; suite 352 (build 0/0; localization 0/0).
- [x] Measures & aesthetics T2/T3 covered: `UiWindowPolicy` workspace non-blocking flags and `CommonSearchWidget` text focus guard applied to Details, Equipment Editor, Zone Manager and Anchor Config; manual `UiCameraControls`/`HandlePanZoom`/`HandleTimeHotkeys`/`PlayTimeSound` removed with modal pickers unchanged; `DetailsHeaderMetrics`/`GameFont.Small` Details navigation and `Dialog_PawnPicker` 32 px portraits with `PickerIconReserve`/`PickerRowWidth(..., hasIcon:true)`; `TestWorkspaceWindowPolicy`, `TestDetailsHeaderNavigationMetrics`, `TestPickerRowIconWidth`, `TestDetailsAndPawnPickerPolish`; suite 356 (build 0/0; localization 0/0).
- [x] Measures & aesthetics T6 slice 2 covered: pure dynamic non-negative quality slots (deterministic/distinct/readable defaults >= 7, lower clamp, no 6 cap), `MergeSlots` sorted-unique merging and override-slot coverage (`TestQualityColorDynamicSlotsAndMerge`); updated quality defaults/override assertions; `QualityColorEntry` >= 0 normalization check and null-list normalization source guard; `QualityColorRegistry` arbitrary slots, `SetOverride`/`ClearOverride`/`ClearAllOverrides`/`HasOverride`/`HasAnyOverride`, persistence to `settings.qualityColors` and no pawn/disk cache; `QualityUi.CardBackground` fills and dead dot/badge removal; applied background replacements in worn apparel, primary weapon, Addable candidates and Personal/Actual inventory cards (metadata keeps colored line + tinted button, no dot); Config Mod Equipment `Quality colors` section key/wiring (`MergeSlots`, `QualityUtility.GetLabel`, shared picker, reset-all, disabled notice; single-slot/right-click reset removed by config color polish) and EN/ES/ES-LatAm key presence; updated `TestSettingsTabMapping` Equipment section list; suite 363 (build 0/0; localization 0/0).
- [x] Config color polish covered: `TestQualityColorSlotLabelGuard` (no `Enum.IsDefined(typeof(QualityCategory), int)`; precomputed known-slot lookup with vanilla label and localized `Quality {0}` fallback), `TestWorkTypeResetActionRowGuard` (`ResetWorkTypeColors`/`Tip` action row in WorkOrderRulesPanel with `HasAnyOverride`/`ClearAllOverrides`, standalone RulesTab button removed), `TestColorSwatchRightClickGuard` (no single-swatch `ClearOverride` in WorkType/quality/skill tint UI, pickers still wired, EN/ES/ES-LatAm color tooltip/info keys mention no right-click reset); suite 366 (build 0/0; localization 0/0).
- [x] Detail panel selection sync covered: pure `DetailSelectionSyncRules.ShouldFollowSelection` (single selected eligible pawn, different from current, guard suppression) with empty/none/non-pawn/multiple/ineligible/same/eligible-different cases plus adapter source guards (`DetailSelectionSyncRules`, `SingleSelectedThing as Pawn`, `selectWorld: false`); `SetPawn` delegates to `ApplyPawn(..., selectWorld: true)` and world follow uses `ApplyPawn(..., selectWorld: false)` with `syncingDetailSelection`; suite 372 (build 0/0; localization 0/0).
- [x] Detail navigation hotkey tooltips covered: `DetailNavigationTooltipRules.FormatTooltip` appends the current bound key label and falls back to the plain base label when unavailable/blank; `UiKeyBindings.BoundKeyLabel` reads the live vanilla `MainKeyLabel`/`MainKey` from current `KeyPrefs` with `KeyCode.None`/null guards; `<`/`>` call `KeyBindingDefOf.PreviousColonist`/`NextColonist` without hardcoding keys, keep step behavior and keep Find's `OrderedWork.Main.SearchTip` unchanged; EN/ES/ES-LatAm `OrderedWork.Main.HotkeyTip` exact wording parity (`{0} (hotkey: {1})` / `{0} (tecla rápida: {1})`); suite 373 (build 0/0; localization 0/0).
- [x] Per-save config snapshot T3 Core covered: `SnapshotEnvelope`/`SnapshotObject`/`SnapshotAction`/`SnapshotOperation`/`SnapshotPlan` models; envelope/format/schema validation rejects future/unsupported schemas with zero plan, warns+ignores unknown kinds, rejects wrong equipmentSet schema, tolerates null/missing objects/data; normalization clones and drops duplicate/invalid entries with counts while keeping unknown defNames; missing defs warned by defName via collection/predicate; Copy uses injectable fresh Guid and case-insensitive unique ` (Imported)`/` (Imported N)` names preserving cells/inventory/execution order/group ids; ReplaceContent requires selected target + `confirmReplace` (unconfirmed marks `RequiresConfirmation` with no prepared content), keeps target Id/Name and replaces normalized content; Skip no-op; invalid payloads zero-mutate; duplicate-name-safe target lookup and missing/empty-name safety; nine tests (`TestSnapshotEnvelopeValidation`..`TestSnapshotMissingOrEmptyNamesSafe`) RED then GREEN; suite 389 (build 0/0; localization 0/0).
- [x] Missing-mod/new-object tolerance T2b covered: unknown defNames survive `EquipmentSet.Normalize` and JSON round-trip including cells/alternatives/inventory and the hand-group mark via `EquipmentInventoryRules.IsDefResolved`/`EquipmentDefRules.HasThingDef`; unresolved defs are excluded from Addable/Available while Added/Required text rows stay reorderable; resolver skips unresolved defs with known fallbacks and selects them when the catalog returns; execution/def-rule source guards pin `GetNamedSilentFail` skip paths; `TestMissingDefHandGroupRoundtrip`, `TestMissingDefRequiredGroupSourceGuard`, `TestMissingDefExecutionSourceGuards` observed RED then GREEN; suite 380 (build 0/0; localization 0/0).
- [x] UI spacing standardization T2–T6 covered: full `Source/UI/**` + `Source/Mod/**` literal audit classified true spacing vs component-specific dimensions/ratios/centering; spacing literals migrated to existing `UiSpacing.*` constants and shared helper defaults with pixel-identical values (Layout defaults/helpers, Profile, Equipment metadata/editors, Details equipment rows, Work Control header/rows, Anchor Config/WorkType dropdown, Mod General/Rules/SplitMerge); remaining literals documented as component dimensions/anchors (button/column/portrait/icon-cap sizes, insertion-line thickness, 28 px icon cap, bespoke 22 px rows), centering/ratios (mannequin ratios, weighted columns, glyph offsets, font line heights) or colors/thresholds/data; no new constant or `UiRects` added; `TestUiSpacingContractGuard` pins constants/shared defaults/migrations/doc + task markers; suite 371 (build 0/0; localization 0/0).
- [x] Measures & aesthetics T4 covered: pure `PanelSizeRules` (large 10 / compact 5 row cap from usable height, `ResolveVisibleRows`, `UsableExtent`, screen-bounded `ClampWindowWidth`/`ClampWindowHeight`/`ClampWindowSize`), screen-height-aware `PresetDialogMetrics` picker/prompt overloads passed from every picker/prompt dialog, `WorkPanelAddTypeWindow` private 12-row cap replaced with shared 10/5 + screen clamp, `WorkTypeDropdownWindow`/`Dialog_SearchableStuff`/`Dialog_AnchorConfig` fixed sizes migrated, and `Dialog_EquipmentEditor`/`Dialog_WorkControlDetails`/`Dialog_ZoneManager` initial/effective minimum/resizer sizes clamped to screen; tests `TestPanelSizeRules`, `TestPickerWindowScreenHeightMetrics`, `TestPanelSizeMigrationGuards`; suite 370 (build 0/0; localization 0/0).
- [x] Quality cell background refinement covered: `TestPawnCellQualityBackground` (covered pawn Equipment cells use `QualityUi.CardBackground(UiColors.Card, shown)` with no `PreviewFill`; reserved keeps `PreviewWarningFill`; empty keeps `UiColors.Card`; legend fallback and EN/ES/ES-LatAm `CellsLegendWorn` describe quality color/yellow/gray-default/L forced with no green-covered copy); suite 367 (build 0/0; localization 0/0).
- [x] Measures & aesthetics T6 slice 1 covered: pure `SkillTintRules`/`SkillTintPalette` defaults matching `WorkTypeTint`, clamped overrides, duplicate handling, smooth progress/overcap evaluation and `WorkTypeTint` palette overloads (`TestSkillTintDefaultsMatchWorkTypeTint`, `TestSkillTintOverridesClampAndDynamic`, RED then GREEN); `OrderedWorkSettings.skillTintColors` Scribe key/clamp, `WorkTypeTintRegistry` live palette/save/reset/invalidate, `WorkTypeColorRegistry` reset helpers, shared `Dialog_ColorWheelPicker` extraction and area-color adoption, WorkType row swatch wiring, Config Mod `Skill capacity colors` section key and reset buttons, whole-mod color reset/invalidation and EN/ES/ES-LatAm key presence (`TestSkillTintSettingsAndUiWiring`, updated `TestSettingsTabMapping`); suite 362 (build 0/0; localization 0/0).
- [x] Measures & aesthetics T5 covered: pure `QualityColorRules` seven-slot palette defaults, luminance/distinctness/hue assertions, slot/RGB clamping, override resolve and `#RRGGBB` hex format/parse; `OrderedWorkSettings.qualityColors` + `QualityColorEntry` Scribe key/clamp with missing -> empty overrides; `QualityColorRegistry` overrides/`Invalidate()`/`GetColor`/`TryGetColor` with no pawn cache or disk reads; `QualityUi` label color save/restore and dot badge; applied to worn apparel, primary weapon, Addable actual-Thing candidates, Personal/Actual inventory cards and metadata Detail/Quality preview (Expected/Required cards unchanged); `TestQualityColorDefaults`, `TestQualityColorOverridesAndHex`, `TestQualityColorSettingsAndUiWiring`; suite 359 (build 0/0; localization 0/0).
- [x] Module master switches covered: Focus planning gate (`focusPlanningEnabled` defaults/resolution) and hidden Focus Schedule layout; Zones/Safe zones root gates (`zoneSystemEnabled`, `safeZoneModuleEnabled` defaults/absence compatibility, feature = zones && safe module, existing safe default beneath roots), UI visibility/release attribution rules, hidden-zones Schedule layout with no gap/height, compact Zone Manager safe-hidden layout, gated Work Control top-bar/zone-column layout (`TopBarZoneControlsLayout` zero slots) and safe-zone hidden column rules; suite 336.
- [x] Frame optimization batch covered: `UiRefreshRules` default/min/max/clamp/resolve and freshness boundary/clock-reset/new-game snapshot reuse; `FrameTimingRules.ElapsedMilliseconds` and `FrameTimingAccumulator` accumulation, frame-window emission, InvariantCulture summary formatting/reset, clock reset and invalid-sample sanitization (suite 343 at that batch; suite 359 now; build 0/0; localization 0/0).
- [ ] Runtime frame-time check with a large colony using the Work Control log category (aggregated summary every 250 frames or 60 ticks) and the General → Work Control refresh slider; gameplay/job timing must stay unchanged.

## Completed cleanup

- [x] Removed legacy clothing models, resolver, stores, fields, tests and keys.
- [x] Renamed `ClothingIconResolver` to `ApparelIconResolver`.
- [x] Removed the Details Overview tab and its localization.
- [x] Unified equipment override mapping.
- [x] Equipment badges use `EquipmentPlanBuilder`.
- [x] Equipment overrides appear in Overrides and refresh on pawn switch.
- [x] Removed the debug palette stress-test setting and synthetic WorkTypes.
- [x] Inventory editor UI with add/remove, quantity controls and search.
- [x] Expected weight summary with over-capacity warning; neutral editor uses a baseline colono reference.
- [x] Metadata summary and detail separated into framed panels; expected-weight row is single-line.
- [x] Detail sections per item type with quality/material preview selectors (StatRequest, no weapon Thing).
- [x] Compare gated by pin, fixed blue previous-pin target, zebra detail/material rows, info card inherits preview quality/material.
- [x] Removed the legacy `scheduleWorkOverrides` migration and model.
- [x] Renamed `PawnWorkOrder.order` to `workTypeOrder` (policy schema 4).
- [x] Shared candidate-card and local-row renderer.
- [x] Detail shows equipped stat offsets; adding apparel without a cell selects the first footprint cell and its tab.
- [x] Compare panes blue-left/green-right with value diff colors; hover preview border artifact fixed.
- [x] Summary rebuilt around the effective plan with general benefits first and body-part groups with per-piece tooltips.
- [x] Summary body cards icon + S/B/H + `+N`; compatibility via `ApparelUtility.CanWearTogether`; tab highlight moved to the tab top.
- [x] Footprints use interfering body part groups; Features section surfaces charges/ammo from `SpecialDisplayStats`.
- [x] Footprints separate direct placement from blocked cells; Features is compact per reloadable comp.
- [x] Shared effective plan with persistent green/yellow/red cell colors and feature tooltips.
- [x] Hover previews hide persistent colors; right-click a cell removes the piece from all its cells with confirmation.
- [x] Compact grid; Features covers integrated verbs/tools and DLC charged packs.
- [x] Effective plan falls back through alternatives; group move keeps a piece's cells together.
- [x] Fixed summary crash on non-damaging verb projectiles; catalog body used; WorkType execution order preserved.
- [x] Features is one compact card per item; blocked alternatives keep their red cells under the fallback.
- [x] Cell alternatives count shows from 2 onward, bottom-left; execution order `#N` stays top-left.
- [x] Removed stale clothing/Overview references from current guides.
- [x] Archived historical clothing and policy design docs.

## Runtime pending

Use [validate-equipment-runtime.md](docs/how-to/validate-equipment-runtime.md) for the full protocol.

- [ ] Config module tabs runtime: switch through General / Equipment / WorkType / Focus / Zones / Advanced; verify each tab keeps its own scroll position and measured height, master switches sit first (Focus planning, Zones system > Safe zones > inheriting default), debug overlay is only in Advanced, and General's whole-mod reset two-step resets all tabs without touching pawn priorities.
- [ ] Module master switches runtime: Zones off hides Work Control top Zones button and zone column (even with `workControlZoneColumn` on), Schedule Zone module and Zone Manager/Details entry points, shows the inactive notice, suspends normal/safe behavior and releases only managed restrictions matching stored bindings while preserving stored data; Safe root off keeps normal zones working, hides Details Safe zones column (normal full width), Zone Manager safe section (compact no-gap map list), safe-zone row menu/double-click and default switches, makes safe triggers/evaluation/ApplySafeZone no-ops and releases active safe assignments to remembered area/normal zone; toggling back on or loading with switches off/on reconciles without stale restrictions or data loss.

- [ ] Quality colors runtime (equipment cell color result explicitly approved by user: “aprobado se ve muy lindo”): built-in and dynamic palette colors are distinct/readable on dark panels; Config Mod → Equipment `Quality colors` lists enum + stored extra slots, either mouse button opens the shared wheel and persists live, right-click does not reset, `Reset quality colors` clears all, and the section shows an inactive notice while equipment is disabled; worn apparel rows, primary weapon card, Addable candidate rows with an actual Thing quality and Personal/Actual inventory cards show quality-tinted opaque backgrounds readable with light text (no dots/badges); Expected/Required plan cards stay default; metadata keeps the colored quality value line and tinted Quality preview button without a dot; borders/hover/selection/count/forced/icon/text layout unchanged; `qualityColors` overrides for non-negative slots (including >= 7) persist and update live.
- [ ] Strict safe zones: invisible undetected enemies do not trigger, detected/visible enemies do, downed/sleeping/dormant/inactive enemies are ignored, enemies outside the safe-zone area or on non-standable cells are ignored, no resolved candidate area means no trigger, and Diagnostics log active counts plus excluded reasons (`threatsInArea`/`threatsOutsideArea`/`threatsNonStandable`, verbose `threat_filter`).
- [ ] Hunting policy runtime: `Vanilla` keeps vanilla hunter rules with no custom fetch; `SearchRanged` equips the highest-effective-range valid ranged weapon or cancels with per-pawn 600-tick backoff cleared by new designation/weapon/mode; `MeleeFallback` searches first then allows melee/unarmed hunting with 300-tick throttle; grenades/launchers/explosive/single-use/conditional weapons excluded; forced hunts respected; legacy `allowMeleeUnarmedHunting` migrates.
- [ ] Zones button runtime: absent from Work Control top bar and Equipment details actions; present horizontally beside the normal-zone override switch in Details Schedule Zone module, opens Zone Manager on the pawn/selected map and is disabled without a map; top-bar zone-column toggle layout still fits with Equipment shown/hidden.
- [ ] Anchors success runtime: route-corridor union search feels right, pending/worn better gear is never downgraded, work end releases surplus at the compatible objective anchor when present else local/pawn drop (no objective-cell deposit), and a queued different WorkType dresses directly without an intermediate normal restore.

- [x] Detail panel selection sync runtime: with Details open, switch colonists via vanilla Next/Previous colonist hotkeys and confirm the panel updates both ways without flicker/reselect loop, while multiple/non-pawn/ineligible selections keep the current pawn (confirmed by user on latest DLL, 2026-12-24).
- [ ] In-game smoke test after the clothing/Overview cleanup.
- [x] Old save anchor without `mapUniqueId` binds once on load; a destroyed/missing anchor is pruned.
- [x] Anchors behave correctly across maps.
- [x] Two incompatible anchors raise a persistent alert naming both; the General setting hides it.
- [x] Anchor areas draw only while selected, bright green normally and orange for conflicting anchors, without debug.
- [x] The anchor gizmo shows active/inactive state correctly.
- [x] Default search radius is 16 and the area/beacon-style drawing is visible.
- [ ] Wall-aware anchor/work search stops at walls and closed doors, but works outdoors and in open rooms.
- [ ] Anchors in separate/enclosed rooms do not trigger the overlap alert.
- [x] Activating an anchor opens the combined config; X/Esc restores prior values and cancels a just-activated anchor.
- [x] The combined radius slider previews live; Accept saves, Default applies defaults, and WorkType drag-painting works with a rejection message for empty.
- [x] `Search anchors...` shows icon, group, WorkTypes, tooltip and border; selecting a row jumps; coordinates are absent.
- [x] `Next active anchor` cycles/wraps, and the debug rings show every top-N center.
- [x] `Anchors explored` changes the top-N ranked anchor search without limiting how many anchors exist.
- [x] Overlap warnings use the effective radii and still ignore separate rooms.
- [x] With Simple Sidearms loaded and `equipmentPrimaryMode = Secondary`, Ordered Work yields all automatic primary hand jobs; Sidearms chooses weapon/tool; explicit Sidearms intent wins. `Primary` keeps Ordered Work's choice with a conflict warning; `Off` skips automatic primary everywhere while explicit actions still work.
- [x] With Simple Sidearms disabled, the base Ordered Work equipment behavior loads and runs.
- [x] Without Sidearms, the work-tool pass wins before forced/mandatory/tag during work, keeps a qualifying tool, upgrades to a better relevant-stat tool, and uses the dynamic `StatIndex` stats; forced primary resumes after work.
- [x] Normal cooking does not select a butcher cleaver for butchery-only stats; butcher jobs still do.
- [ ] Autonomy does not replace a work tool while mining/crafting/building; work-tool and anchor diagnostics appear in `Equipment search / anchors` (256) and `Equipment verbose diagnostics` (512), lifecycle decisions in `Equipment lifecycle` (64).
- [x] Anchor centers outside the pawn's search/vision radius are not selected unless whole-map is explicit.
- [ ] Casual/other set dressing skips anchors and uses pawn-local vision or whole-map per the setting; WorkType dressing still uses anchors.
- [x] The anchor search margin grows only the candidate range (16→32 at 100%), measured by actual path distance, without changing pawn or anchor areas.
- [x] Pre-work runs for queued work jobs and inserts equipment before the work job, so the first work tick has the planned tool/weapon.
- [x] Opt-in melee/unarmed hunting starts a designated hunt, promotes the WorkType Hunting primary, and falls back to an inventory ranged weapon.
- [x] Tool-in-hand rendering: discarded as a visual limitation; equipment.Primary changes correctly but no clean render hook exists.
- [x] Pre-work dressing before an allowlisted job.
- [ ] Interrupt a dress job and confirm remaining dress jobs are removed.
- [ ] Equip Now / autonomous Equip Now releases non-required inventory; required plan entries remain.
- [ ] With PUAH installed, non-required items are marked and unloaded by PUAH without duplicate haul jobs.
- [ ] Without PUAH, cleanup drops every surplus stack at a compatible nearby anchor station drop cell (near its `InteractionCell`) or the pawn cell (no storage/container routing, no reserved destination cell).
- [ ] Pre-work cleanup runs without PUAH only on a different work session or carried surplus and leaves required items; PUAH pre-work remains a plain handoff.
- [ ] Pre-work skips dressing when the work target is already reserved; cleanup drops surplus at the pawn's feet instead of walking into reserved storage.
- [ ] Reservation release does not throw when a target/map is missing.
- [ ] Replaced worn pieces are released after dressing; a stale PUAH type without the pawn comp falls back to the own cleanup path.
- [ ] Cleanup is limited to one attempt per pawn per 2500 ticks and at most 16 items per pass; no cleanup loop or FPS collapse.
- [ ] Copy/paste anchor page transfers radius and WorkTypes; inactive anchors can be configured from right-click.
- [ ] Two anchors with intersecting WorkType sets warn; disjoint WorkType sets do not.
- [ ] Queued pre-work does not duplicate the work job or overflow the queue.
- [ ] Work-only and surplus items drop locally; busy/drafted/forced states skip; replaced clothing and the old primary stay on the ground (vanilla drop).
- [ ] Anchor Accept rejects an empty WorkType list; Default saves all WorkTypes; X/Esc discards.
- [ ] PUAH unload is queued after the dress jobs, not before.
- [ ] Biocoded items do not satisfy Required/stock for another pawn; their owner appears in Actual/Primary/Required tooltips.
- [ ] `OrderedWork_TakeFromContainer` jobs appear as pending inventory cards; container jobs route by the container cell, including vanilla `JobDefOf.Wear` from an outfit stand/apparel source (container `InteractionCell`), while spawned ground Wear and take/equip are unchanged.
- [ ] Log split runtime: Lifecycle / Search+Anchors / Verbose checkboxes gate the right lines, repeated PreWork begin/allowed/no-jobs summaries dedupe and throttle (600 ticks), per-pawn SafeZone lines need `Safe zones` + `Equipment verbose diagnostics`.
- [ ] One plan per cycle runtime: no double dress/equip across sources while a plan job is pending, pending-as-worn blocks a second slot piece, queued work job does not plan twice, same-signature no-op backoff holds 600 ticks.
- [ ] `WorkDestination` runtime: table/building `InteractionCell`, bed, patient/unit and work-area target drive search origin, anchor eligibility (hospital Doctor/patient) and release.
- [ ] Anchor station runtime: WorkType-filtered apparel/primary/inventory search, local release at a compatible anchor near route/destination, PUAH mark/handoff only, pawn-cell fallback, vanilla replaced-clothing drops untouched.
- [ ] Vanilla mannequin wear: automatic/direct `JobDefOf.Wear` from outfit stand/apparel source reserves the stand, walks to `InteractionCell`, drops replaced apparel and never swaps onto the stand; only explicit `UseOutfitStand` swaps old clothing/weapon onto the stand.
- [ ] 3-state primary runtime: `Off` (explicit still works), `Secondary` with/without Simple Sidearms, `Primary` conflict warning; legacy `equipmentAutoPrimary` + `equipmentDeferWeaponsToSidearms` configs migrate to the right mode.
- [ ] Container extraction: outfit stand weapon uses single vanilla Equip; bookcase/shelf inventory uses the container take job; forbidden/unreachable/non-player containers are not offered.
- [ ] Equipment gizmo left-click equips now; right-click radius/whole-map and the pawn Equipment tab.
- [ ] Pawn inspect-pane `Profile` tab is visible and opens the per-pawn details.
- [ ] Mannequin toggle leaves Detail without a metadata error; the compact portrait header fits.
- [ ] Pawn Equipment workspace: three columns (Cells/Weapons | Addable/Summary | Sets), framed sections, no overlap.
- [ ] Cells shows worn/planned, layer combo matches editor groups, smaller cells, click/Shift-click selection.
- [ ] Addable shows apparel and weapons with nothing selected; cell selection filters apparel; primary selection filters weapons; material picker lists all game materials.
- [ ] Exact-copy click queues Wear or Equip and reports the job; the queued copy disappears from Addable while pending.
- [ ] Summary shows armor/features/body groups and no weight row.
- [ ] All WorkType-assigned sets are listed; the active WorkType row shows Active.
- [ ] Set role lists show assigned sets only, zebra rows, read/handle tooltips, searchable `+` picker, drag reorder, right-click remove.
- [ ] `Equip now` uses all assigned roles, does not cancel a working pawn, and leaves vanilla behavior when there is no plan.
- [ ] Addable and Summary scrollbars drag independently; wheel works in both.\n- [ ] Addable hover outline works; queued copies disappear; grabbed/reserved copies vanish immediately.\n- [ ] Weapons has no material selector; primary right-click opens before card input.\n- [ ] Lock label names the equipment and cancels its tracked wear/equip job.\n- [ ] Compact header shows comfort range, active WorkType/set, worn/forced/plan counts; the weight bar is removed.\n- [ ] Weapons and Inventory share the row under Cells; inventory squares reflect real carried contents and drag order.\n- [ ] Forced state stays in sync with the policy menu.\n- [ ] Cell right-click always lists inventory/ground (disabled if no worn) and lock/unlock; forced items outside policy get a cell/L; removal queues vanilla jobs and inventory transfer completes after removal.\n- [ ] Primary right-click moves to inventory/drops; inventory right-click equips one weapon and includes carried items.\n- [ ] Summary is actual worn gear (no planned scarf lie) and shows source apparel icons.
- [ ] Section backgrounds/scroll areas fit; no stray scrollbar with few rows.
- [ ] Workspace strings are localized in EN/ES/ES-LatAm.
- [ ] Short list/card rows with two lines remain readable (no clipped descenders).
- [ ] WorkType palette Assign/Reassign/Unassign/Create/Open editor.
- [ ] Equipment overrides: remove one, clear all, switch pawn.
- [ ] Common Sense coexistence.
- [ ] Load an old save and confirm removed clothing fields do not break loading.
- [ ] Save/load with policy schema 4 (`workTypeOrder` rename).

## Deferred features

- [ ] Workstation/home anchor for remote work.
- [ ] Non-urgent doctor allowlist.
- [ ] Growing cooldown.
- [ ] Bulk zone and multi-pawn editing.
- [ ] Advanced equipment layout, custom reservations.
- [ ] Assigned-workbench priority and `Sort by WorkType`.
- [ ] Shared Core extraction for medicine.
- [ ] Equipment mannequin preview: dressed pawn and hologram footprint overlay.

## Non-goals

- No runtime `WorkGiverDef` cloning.
- No zone creation; only existing allowed areas.
- No parallel schedule/apparel/area systems.
- No full compatibility while replacing the vanilla Work tab.
- No global shared core with a future medicine mod until the current modules are separated.
