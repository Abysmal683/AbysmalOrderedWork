---
title: Equipment system settings — reference
owner: TBD
sources:
  - Source/Config/AbysmalOrderedWorkSettings.cs
verified: 2ab492e
status: current
---

# Equipment system settings — reference

R6.1 adds a safe no-game/no-map guard around preview and tooltip `ThingMaker` calls (`EquipmentThingSafety`): the Config Mod apparel tooltip shows armor/insulation stats only with an active game map and otherwise displays localized `AbysmalOrderedWork.Equipment.Editor.StatsUnavailable`; metadata preview creation and info-card fallback use the same guard. Auto-import Tags/Scheduler/Focus settings list only selected names (selectable, non-draggable) with `Add...` opening `Dialog_AutoImportItemPicker` (only unselected available items, no footer actions, click/Enter add-close, Esc/X close, empty state) and right-click removal from the selection only.

Last reviewed: **2026-12-24** (config UI refinement R7.3 docs closeout + JSON structure review suite 485 (docs-only; R7.1–R7.2 status/counts reconciled, JSON persistence structure audited sound and consistent with no refactor needed and noted in `docs/reference/save-and-config.md`): config UI refinement R7.2 suite 485: WorkType clothing group title is `WorkTypes and clothing`, obsolete separate-list notice/spacing removed, row reserve aligns WorkType name, conditional clothing button and color swatch with clean gaps, and the clothing action row adds `Clear all WorkType tags` (disabled without assignments, two-phase 5-second/outside-click confirmation, clears only template assignments, global tags/saves untouched); config UI refinement R7.1 suite 483: global Tag/Schedule/Focus managers and pickers show only name + date with no content preview/tooltips, global config snapshot lists show only name + date, and the global Focus/Schedule editors drop bottom summary/context labels; config UI refinement R6.4 docs closeout suite 479, build 0 warnings/0 errors, localization 0/0, pending runtime validation; config UI refinement R6.3 suite 479: named global config snapshots in the fixed `Config/AbysmalOrderedWork` folder (`*.owconfig.json`, default/prefill `global-config` compatible with legacy file, shared name validation, refreshed strict list with invalid/unreadable diagnostics, overwrite-confirm named export, footer-free import picker); config UI refinement R6.2 suite 475: global Focus editor WorkType-name-only drag rows with right-click hour-only removal, 8-column stacked hour grid with existing WorkType palette colors for occupied hours, dedicated hour label row below the name and footer-free WorkType picker; global Schedule editor reuses `ScheduleBrush`/`UiPaintGesture`/`ScheduleVisuals` colors over an 8-column stacked 24-hour paint grid with brush picker and right-click reset; global pickers are footer-free single-click select-close with five-row visible sizing and standalone X dialogs drop Cancel while destructive confirmations keep it; config UI refinement R6.1 suite 471: `EquipmentThingSafety` guards apparel tooltip and metadata preview `ThingMaker` behind an active game/current map with localized fallback; auto-import lists are selected-only with footer-free picker and right-click selection-only removal; config UI refinement R5 docs closeout: suite 468 counts/status reconciled, pending in-game runtime checklist in odd/tasks/config-ui-refinement.md L8; config UI refinement R4: global config warning validation recognizes profile-defined synthetic `AbysmalOrderedWork_*` WorkTypes (real missing defs/mods still warn and stay preserved), profiles consolidation proposal pending user decision; suite 468; config UI refinement R3 part 2: Scheduler/Focus global preset managers/editors and strict global create/update/delete/replace-content backend with previews, blocking target confirmations, invalid-file abort and Scheduler-tab entry sections; suite 466; config UI refinement R3 part 1: explicit `Update global...` action on the equipment/scheduler/focus save/export dialogs with refreshed strict global target picker, target-naming blocking confirmation, `replaceGlobalId` backend path preserving target Name/Id, no local save, invalid-file alert/log abort, adaptive action-button widths and EN/ES/ES-LatAm parity; suite 463; Batch 6 full global config export/import includes the global equipment library, colors and equipment settings in the fixed `Config/AbysmalOrderedWork/global-config.owconfig.json` snapshot while never touching save-local equipment sets; suite 456; measures-aesthetics final docs pass: General → Work Control summary lists the current settings (drag slot body, zone column, snapshot refresh interval) and no longer lists the removed `Auto-hide scrollbars` option — overflow tracks are always drawn; T1 commit `ccbc77bf`, T2/T3 `884661b1`, T5 `dd971419`; suite 359; equipment workflow refinement L1–L6: split log scopes `Equipment` 64 / `EquipmentSearch` 256 / `EquipmentVerbose` 512 with throttle/dedupe, one plan per tick cycle with pending-as-worn and 600-tick no-op backoff, `WorkDestination` reference for search/anchors/release, anchor as WorkType search + fast local release station, vanilla `JobDefOf.Wear` from outfit stands/apparel sources with explicit-only swap, 3-state `equipmentPrimaryMode`, pending container take + container-cell route for vanilla Wear from a held source; L1 follow-up log quiet cure (lifecycle actionable events only, PreWork/PostWork/Autonomy diagnostics in Verbose, restore summary gated, throttled summaries); suite 314; round 16 drag standardization; Zone Manager Phase A, safe zone weight settings Phase B, Work Control zone column setting/default, Round 32-36 logging/threat gating/comfort weight, Round 37-39 safe-zone switch/default and per-save overrides, Round 40-45 scope picker/reset/dynamic width and bold title work, Round 46 per-map `PawnSafeZoneList.enabledOverride` and normal-zone principal inheritance, Round 47 linked maps model — shared per-save safe config independent of any map, per-map link override, `Shared`/`Unique for this map` scope labels, scope picker without source heirs and disabled resets, pawn shared normal-zone assignment with per-map overrides, Details cleanup; Round 48 zones/safe-zone module legacy removal (no legacy saves accepted, schema 9), removed map-selector link `UiMiniCheck`/metrics, Details switch rows with whole-pawn `Reset overrides`/`Clipboard`, global apply-all normal zone modal; Round 49: apply-all dialog renamed **Assign Area to All Colonists** (no Cancel — X/Esc; side-by-side equal-width **Assign all**/**Unlink & assign all** via `PresetDialogMetrics.SideBySideWidths`, explicit scope tooltips) and localized vanilla area default names (`AreaDefaultLabel` base + vanilla `AreaManager.TryMakeNewAllowed`); suite 288; Round 50: zones/safe-zone module refactored into partial files (`SafeZoneRules` `.Effective`/`.Scope`/`.Zones`, `SafeZoneService` `.Resolution`/`.Lifecycle`, `ZoneAssignmentService` `.Assign`/`.Resolve`, `Dialog_ZoneManager` `.List`/`.SafeZones`/`.MapActions`, `Dialog_WorkControlDetails.Zone` `.Normal`/`.Safe`/`.Clipboard`) with shared helpers (`SafeZoneStore` lookups/effective helpers, `ZoneAssignmentService.IsUsablePawn`/`MatchesAreaIdentity`, `ZoneUiText`, `ZoneColorUi.UnrestrictedSwatch`, `ZoneManagerRects.RowSwatchRect`, `UiPresetDialog.DrawMessage`, scope-picker `TwoPhaseLabel`/`ResetTooltip`) and dead code removed (`ZoneDefinitionStore.cs` deleted, `ZoneDefinition`/`FindDefinition`/`ResolveBindingZoneLabel`/label-only fallback/definitions plumbing removed from `ZonePolicyRules`, legacy `ResolveArea` overload, `SafeZoneStore`/`ZoneAssignmentService`/`UiSpacing`/`WorkPanel` dead members, dead key `AbysmalOrderedWork.Zone.Manager.SafeZoneDragTip`); behavior unchanged; suite 288; Round 51: legacy cleanup audit removed legacy equipment settings/schema migrations, `PolicySource.Legacy`, dressing anchor conversion and `UiBorder` forced overload, plus dead Config helpers; suite 288; Round 52: post-work restore and session-end inventory trim implemented with `PawnWorkOrder.pendingWorkRestore` (policy schema 10), suite 289; Round 53: clothing lifecycle simplification and cleanup cure (T1–T5) — local replace + drop cleanup with no storage destinations, vanilla-drop post-work restore with session anchor/origin search, shared inventory/primary search origin, `equipmentAutoPrimary` and Simple Sidearms coordination, generic vanilla container extraction, pending inventory recognition for `AbysmalOrderedWork_TakeFromContainer` and container-cell route ordering; suite 299; B1 strict safe-zone active threats; suite 317; B2 hunting 3-state policy (`huntingWeaponMode` with legacy migration, special-weapon exclusion/range-priority finder, pre-work cancel/backoff/fallback and `HuntingMeleePatch`); suite 322; B3 Zones button relocation (Work Control top-bar and Equipment-action zones buttons removed; Schedule Zone module switch row hosts the horizontal Zones button via `ZoneManagerMetrics.DetailsZoneRowWidths`/`UiFlex.Columns`/`UiButtonBar.ButtonEllipsis`); B4 anchors success refinements (route-corridor search union, worn/pending no-downgrade comparison, recorded objective-anchor release with no objective-cell deposit, direct next-WorkType cycle); config module tabs T1–T4 split Mod Settings into six module-centered tabs (General, Equipment, WorkType, Focus, Zones, Advanced) with session-only tab/scroll state and no setting changes; module master switches T1/T2 shorten labels to one keyword and add persisted Focus/Zones/Safe zones root switches (`focusPlanningEnabled`, `zoneSystemEnabled`, `safeZoneModuleEnabled` all default ON, backwards compatible; existing `safeZonesEnabled` unchanged) with hidden module UI and suspended application/release behavior; suite 336; measures-aesthetics T5 adds optional `qualityColors` override storage with no config UI yet; suite 359; measures-aesthetics T6 slice 1 adds WorkType row color swatches and the WorkType tab `Skill capacity colors` section (`skillTintColors`, shared `Dialog_ColorWheelPicker`, live tint borders, whole-mod color reset coverage); measures-aesthetics T6 slice 2 adds dynamic non-negative quality slots, `MergeSlots`, Config Mod Equipment `Quality colors` UI, registry override persistence and quality-tinted card/cell backgrounds replacing dots; suite 363; config color polish fixes safe quality-slot label membership (precomputed known-slot lookup), moves `Reset WorkType colors` into the rules action row and makes both swatch mouse buttons open the picker with reset only via reset buttons; suite 366; quality cell background refinement tints covered pawn Equipment cells by worn quality (no green), keeps reserved yellow and empty default, and updates `CellsLegendWorn` copy; suite 367; missing-mod/new-object tolerance T2b preserves unknown defNames and hand-group marks, excludes unresolved defs from Addable/Available, keeps text rows reorderable and skips them in planning/execution until resolved; suite 380; per-save equipment config T4 adds a save-local equipment set copy and WorkType→set assignment map in an additive `saveEquipmentConfig` Scribe block with one-time migration/seeding (suite 397); per-save equipment T5 routes in-game set load/save/delete and WorkType→set resolution to the save-local container, keeps the global library behind explicit library methods, and clears scoped caches on game lifecycle (suite 405); T6 backend adds tag export/import/replace between the save-local container and the fixed global library with shared name validation, strict file/schema checks, conflict/global replace semantics, pre-import backups and atomic local apply (no UI dialogs yet; suite 419); T7 adds the Save/Load equipment-tag export/import/replace UI (three save-dialog actions, shared `UiNameField`/`SaveNameFieldRules` validation, global source picker, conflict/replace modals and missing-def alerts) with EN/ES/ES-LatAm keys; suite 421; Batch 3b adds the Config Mod global tag manager panel and library-mode editor/load/name dialog over the fixed global library; suite 428.

## Settings layout

Mod Settings → Abysmal Ordered Work has six module-centered tabs (tab selection and per-tab
scroll offsets/measured heights are session-only UI state, never scribed or written to
JSON). Each tab uses the same collapsible sections that start **expanded**
(`AbysmalOrderedWorkMod.DrawSettingsSection` over `UiCollapsibleSection`; only collapsed keys
are tracked in a non-persisted set on the mod instance) and one shared scroll body whose
size/offset are kept per tab (`SettingsTabScrollState`). Integer sliders share
`DrawSettingsSlider`, one row at `UiSpacing.ControlHeight` with rounding. A module master
switch, where one exists, is the first row before the sections.

- **General**: `General` (restart notice, mod version, `Auto recommend new
  colony`, `Keep orders for destroyed pawns`), `Work Control` (`Show Work
  Control drag slot body`, `Show Work Control zone column`, and the `UI
  snapshot refresh interval: {0} ticks` slider, `uiRefreshIntervalTicks`
  default 60 clamped 15..250; the removed `Auto-hide scrollbars` option is no
  longer listed — Work Control always draws overflow tracks like every other
  panel), `Profiles`, `Danger zone` (`Reset config mod all` with two-step
  confirmation and whole-mod wording).
- **Equipment**: `Enable equipment system` master toggle first; when
  enabled, `Equipment system` (`general-equipment`) holds `Search whole map
  outside work`, search radius/margin/anchors sliders, anchor overlap warning,
  the 3-state `Hunting policy: Vanilla / Search ranged / Melee fallback` control,
  the 3-state `Automatic primary/tool: Off / Secondary / Primary` control + status
  line, `Lock manually equipped primary`, and `Show apparel drag slot body`.
  The collapsible `Quality colors` section (`equipment-quality-colors`) lists
  enum quality slots plus stored extra override slots with live swatches
  (either mouse button opens the shared wheel and persists the override,
  `Reset quality colors` when overrides exist as the only reset path; active only while equipment is
  enabled and an inactive notice while disabled).
- **WorkType**: `Work types and order`, `Recommendation pins` (with `Prioritize
  low-level passion over work without skill`; drag reorder, right-click a pin row
  to remove it with no per-row `x` button), `Recommendation passion weights`,
  `Split / Merge / Order`.
- **Scheduler** (renamed from Focus in R2): `Enable focus planning` master toggle (`focusPlanningEnabled`, default ON) first, then the `Scheduler / Focus` section with the `Focus priority columns` slider (moved from Work Control) and a note that schedule presets and hourly focus editors stay in their existing panels; when off the section shows an inactive notice and hides the slider/note. Below it live the separate `Scheduler auto-import on new save` (`scheduler-auto-import`) and `Focus auto-import on new save` (`focus-auto-import`) sections, plus the `Global schedule presets` (`scheduler-global-presets`) and `Global focus presets` (`focus-global-presets`) sections with global-only info and buttons opening `Dialog_GlobalSchedulePresetManager` / `Dialog_GlobalFocusPresetManager` (R3 part 2/R7.1: name + date rows/tooltips only (no content preview), New/Edit/Delete/Replace content/Close, strict global-only reads/writes, blocking target confirmations; see `schedule-focus.md`). R6.2 updates those managers/editors and pickers: Focus uses name-only drag/right-click rows with a colored stacked hour grid; Schedule uses the shared brush painter over a stacked 24-hour grid; global pickers have no footer action rows and fit at least five rows, and X-only dialogs drop Cancel while destructive confirmations keep it. R7.1 removes the editors' bottom preview summaries and keeps concise hour labels.
- **Zones**: `Enable zones system` master toggle (`zoneSystemEnabled`, default ON) first; when off it shows an inactive notice and hides all child controls. When on, child `Enable safe zones` root toggle (`safeZoneModuleEnabled`, default ON) follows; when off the `Safe zones` section shows an inactive notice (normal zones stay active, safe UI hidden, stored safe config kept). When both roots are on, the `Safe zones` section shows `Enable safe zones (inheriting default)` (`SafeZonesEnabled` key), the info line and five weight sliders.
- **Advanced**: `Diagnostics` section with all ten log category
  toggles, the verbose-diagnostics hint, the `Show dressing search areas` debug
  overlay (`equipmentDebugSearchAreas`), and the dense-rank spike. The anchor
  margin/count/radius and overlap warning remain behavior settings of Equipment
  and appear only there; the debug overlay appears only here.

The section header keys `AbysmalOrderedWork.Config.General.GeneralSection` (`General`)
and `AbysmalOrderedWork.Config.General.WorkControlSection` (`Work Control`) are unchanged.

## Equipment set scope (T5, T6 backend, T7 UI)

The T6 backend (`EquipmentSetSnapshotService`/`EquipmentConfigSnapshotService`) exports
tags into the fixed global library `Config/AbysmalOrderedWork/EquipmentSets`, imports a global
source as a fresh save-local copy with a readable unique name, and replaces a local
target's content while preserving its name/id; backups go to
`Config/AbysmalOrderedWork/backups/import-<yyyyMMddHHmmss>.owcfg.json`, invalid files abort
with structured errors plus log diagnostics. T7 exposes it through `Dialog_EquipmentSetName`
(`Save` / `Export` / `Save & Export`, red-border shared name validation, disabled actions
until valid and a conflict modal that retries with `replaceGlobalId`) and
`Dialog_EquipmentSetLoad` (`Import` with optional name, target-first `Import & Replace`
with destructive modal confirmation, refreshed `Dialog_EquipmentGlobalTagPicker`, local
list refresh, missing-def warnings and editor update callback). R3 part 1 adds the explicit
`Update global...` action to the non-library `Dialog_EquipmentSetName` row: it opens the
refreshed global picker in strict mode (empty library shows the empty state; unreadable or
invalid global files alert plus log and abort before opening with no mutation; only the
fixed global library is listed), then a blocking `Dialog_EquipmentSetReplaceConfirm`
update-global modal naming the target. Confirming calls `ExportTagToGlobal` with
`replaceGlobalId: target.Id`, preserving the target global Name/Id while replacing its
content, shows any backend warnings and never saves the local store (Save & Export still
saves local first and the same-name export conflict modal is unchanged); failures alert/log
with no mutation. Action-row widths adapt to measured localized labels via
`PresetDialogMetrics.FitActionButtonWidth`/`UiPresetDialog.MeasureActionButtonWidth`. See `save-and-config.md`.

The Tags global manager remains in Config Mod → Equipment → `Global tag library`
(`equipment-global-tags`) and is unchanged; the equivalent Scheduler and Focus global managers
live in the renamed Scheduler tab (`scheduler-global-presets` / `focus-global-presets`) and
follow the same fixed-global-only, preview/review, blocking-confirmation, missing-def-warning
and no-active-save-mutation contract (R3 part 2).

During a loaded game, equipment sets and the WorkType→set assignment map are save-local
(`AbysmalOrderedWorkGameComponent.saveEquipmentConfig`). The editor Save/Load/New/Delete, pickers,
pawn Equipment tab, WorkType palette, planning, execution, autonomy, pre-work and inventory
cleanup all read/write that container; `EquipmentSetStore.LoadLibraryAll`/`SaveLibrary`/
`DeleteLibrary` are the explicit global-library methods used by migration and the
T6/T7 export/import dialogs. Outside a loaded game the original global folder behavior is preserved.
Local save/delete/map changes bump the container revision and invalidate the set cache and
`EquipmentCatalogBuilder`; constructor, `LoadedGame` and `StartedNewGame` invalidate the set
cache context. Deleting a local set clears its WorkType map links and pawn role-list
references.

## Safe zones

Mod Settings → Zones → **Safe zones** (`general-safezones`,
`AbysmalOrderedWork.Config.General.SafeZoneSection`). Top-level `Enable zones system`
(`AbysmalOrderedWork.Config.General.ZoneSystemEnabled`/`…Tip`, `zoneSystemEnabled` default true) and child
`Enable safe zones` (`AbysmalOrderedWork.Config.General.SafeZoneModuleEnabled`/`…Tip`, `safeZoneModuleEnabled`
default true) gate the existing per-save inheriting default: when either root is off the child
controls and safe-zone UI are hidden and safe-zone evaluation is suspended; when both are on the
section shows the `Enable safe zones (inheriting default)` checkbox first (`AbysmalOrderedWork.Config.General.SafeZonesEnabled` and its `Tip` key,
round 37/38; round 39+ reads/writes the per-save
`AbysmalOrderedWorkGameComponent.safeZoneDefaultEnabled` through `SafeZoneStore.CopyDefaultEnabled`/
`SaveDefaultEnabled` (new saves default Off, no ModSettings seeding since Round 48), and notifies
`SafeZoneTriggers.Notify(SafeZoneTrigger.Manual, null)` immediately), an info label
(`AbysmalOrderedWork.Config.General.SafeZoneWeightsInfo`: weights are normalized into a 0..1
safety score, 0..100 each) and five slider rows drawn with
`AbysmalOrderedWorkMod.DrawSafeZoneWeightSlider` (label `…Weight: {0}` and a row tooltip):

| Setting | Scribe key | Default | Range | Tooltip (EN) |
|---|---|---:|---|---|
| Danger weight | `safeZoneDangerWeight` | 40 | 0..100 | Weight of hostile enemies and manhunters near or inside the zone. |
| Temperature weight | `safeZoneTemperatureWeight` | 25 | 0..100 | Weight of the zone temperature compared with the pawn's comfort range. |
| Environment weight | `safeZoneEnvironmentWeight` | 15 | 0..100 | Weight of roof cover, light and walkable terrain in the zone. |
| Comfort weight (round 36) | `safeZoneComfortWeight` | 15 | 0..100 | Weight of area size and contents (buildings, beds, items and food). |
| Distance weight | `safeZoneDistanceWeight` | 20 | 0..100 | Weight of the distance between the pawn and the zone. |

Values are clamped on load and on draw (`SafeZoneWeights.Clamp`, 0..100) and read by the
safe-zone assigner through `AbysmalOrderedWorkSettings.CurrentSafeZoneWeights`. The weight total
(`SafeZoneWeights.Total` = `BaseTotal` + comfort, 115 by default) normalizes the weighted
sum into a 0..1 safety score; the legacy four-component overload keeps the `BaseTotal`
denominator. The comfort component is `ComfortScore` = 0.30 × cells/120 + 0.25 ×
buildings/12 + 0.15 × items/24 + 0.20 × food stacks/24 + 0.10 × beds/6, and a candidate with
an enemy inside is multiplied by 0.25 and is never `IsSafe`. The effective enabled state is
linked-maps layered: a per-pawn per-map `PawnSafeZoneList` entry's `enabledOverride` (`Inherit`/`On`/`Off`)
wins (Inherit follows the effective map enabled). The effective map enabled is the map's
`SafeZoneMapOverride.enabledDefault` when the map is unlinked (unique for this map),
otherwise the per-save shared default (`safeZoneDefaultEnabled`). Policy schema 10 has no
legacy pawn-wide fields or migrations: the zones/safe-zone module no longer accepts legacy
saves (breaking), and the remaining legacy follow-up audit items outside the module were
resolved in Round 51 (see `odd/tasks/legacy-cleanup-audit.md`). Toggling the shared or map default
never rewrites explicit pawn choices; explicit `On` works even when the inherited default is off.
Threat-triggered assignment (B1) is strict: `SafeZoneRules.IsActiveThreat` requires a spawned,
non-dead hostile or manhunter pawn that is not downed, sleeping, unconscious or dormant/inactive
and is visible or detected (`IsThreatVisible`), standing on a standable cell inside a resolved
eligible safe-zone area for that pawn (`IsThreatCellInSafeZone`, `HasThreatNeed(activeInArea,
hasResolvedArea)`); no resolved candidate area means no trigger, and per-pawn selection/restore/
calm stays individual. Invisibility/detection uses guarded reflection with visible fallback and
no hard Anomaly/Royalty dependency; `ThreatLoad`/`Danger`/`EnemyInside` use only active-filtered
points.
The Details **Safe zones** controls are a per-map own override switch row
(`Own override: On/Off` via `SafeZoneRules.ResolvePawnSafeZoneOwnSwitch`/`TogglePawnSafeZoneMode`/
`FormatSwitchLabel` and `SafeZoneStore.SetPawnMapMode`), the read-only effective list while
Inheriting and the `Safe zones: On/Off` enable switch plus editable own list (up to 5) while
Own (the per-map reset button and `Dialog_PawnZoneScopePicker` were removed in Round 48; the
read-only `Inherited: On/Off` card and `Open Zone Manager` button were removed earlier). The
left Zone column shows a normal-zone per-map override switch row (`Unique for this map: On/Off`
via `ResolveNormalZoneOverrideSwitch`/`ToggleNormalZoneLink`) laid out horizontally beside the
**Zones** button (`AbysmalOrderedWork.Zone.Open`/`OpenTip`; `ZoneManagerMetrics.DetailsZoneRowWidths`,
`UiFlex.Columns`, `UiButtonBar.ButtonEllipsis`) that opens `Dialog_ZoneManager(detailZoneMap)`
for the selected/pawn map and is disabled without a map (B3 removed the Zones button from the
Work Control top bar and the Equipment details action row), plus `Clipboard` copy/replace of the
shared normal zone + per-map overrides + safe per-map config, and the directly visible
whole-pawn two-phase `Reset overrides` (resets every override of the pawn keeping the shared
base). Normal zones use the linked model: one per-pawn shared assignment
(`hasSharedNormalZone`/`sharedNormalZoneUnrestricted`/`sharedNormalZoneArea`, schema 10)
inherited by linked maps plus per-map overrides (`zones[]` holds overrides only, explicit
Unrestricted included).
The Zone Manager map row has a session-only default-OFF `Follow map view` switch
(`CameraJumper.TryJump(map.Center, map)` via `SafeZoneRules.ShouldFollowMapView`; ON jumps on
selection/toggle when the selected map is not current, OFF leaves the camera untouched); Round
48 removed the map-selector link mini check (`UiMiniCheck`, `MapRowCheckSize`/`MapRowCheckX`/
`ZoneManagerRects.MapRowCheckRect`), so map safe-zone configuration is only behind the scope
control. The Zone Manager actions include a global **Assign Area to All Colonists** action
opening modal `Dialog_ZoneManagerApplyAllNormalZone` (pick an area of the current map incl.
Unrestricted; no Cancel button — close via X/Esc; shortened **Assign all** / **Unlink &
assign all** buttons side by side at equal width via `PresetDialogMetrics.SideBySideWidths`
with explicit scope tooltips; link-aware `SafeZoneApi.AssignNormalZoneToAllPawns` changes
shared pawn normal zones across linked maps on a linked map and only that map when unlinked;
explicit **Unlink & assign all** uses `UnlinkMapAndAssignNormalZoneToAllPawns`, with
warnings/tooltips). `New` with empty text creates the next free localized vanilla-style
default area name from the vanilla `AreaDefaultLabel` base (`Area {0}`/`Área {0}`) through
`ZoneAssignmentService.DefaultAreaName`/`ZonePolicyRules.NextDefaultAreaName`/
`FormatDefaultAreaName`/`NormalizeAreaLabelFormat` via vanilla `AreaManager.TryMakeNewAllowed`. The **Safe zones** section has one 22 px header/control row (`ZoneManagerRects.SafeZoneHeaderSlots`)
allocated by `AllocateSafeZoneHeaderWidths` (`SafeZoneHeaderWidths`): the title takes its
preferred width `SafeZoneTitlePreferredWidth` (minimum `SafeZoneTitleMinWidth` 56) and the
unified scope control its preferred width `SafeZoneScopePreferredWidth`; the title shrinks
only while the long control text needs room and recovers to preferred when the control fits,
with extra space going to the control (Round 45 measures the title with the bold style
`WorkPanel.MeasureBoldWidth` and the control with `WorkPanel.MeasureRowWidth`). The control
shows `Shared` or `Unique for this map` (`ScopeShared`/`ScopeOverride`, no map `No map`) and
opens the standard `Dialog_SafeZoneScopePicker` (`ScopePickerTitle`;
`SafeZoneRules.BuildScopeMenuEntries`). It shows only the link/override toggle
(`CanToggleMapOverride`; source-map restriction removed) and action buttons for `Reset
everything` (`ResetAllOverrides`/`ResetEverything`), `Reset all pawn overrides`
(`SafeZoneService.ResetAllPawnOverrides`), `Reset pawn overrides on this map`
(`ResetAllPawnOverridesOnMap`, R46 map-scoped pawn reset enabled by `HasPawnOverridesOnMap`)
and `Reset all map overrides` (`ResetAllMapOverrides`), each enabled only when its layer has
overrides and disabled with `ScopeResetDisabledTip` otherwise, and two-phase inside the
picker (same option clicked again within 5 seconds confirms; `ScopePickerResetTip`,
`SafeZonesResetAll*`/`SafeZonesResetPawns*`/`SafeZonesResetPawnMap*`/`SafeZonesResetMaps*`;
`SafeZonesResetDone` reports the reset count); all resets clear normal-zone per-map overrides
too and refresh live normal zones. There is no source-heir list and no fallback warning.
`Add (n/5)` opens `Dialog_SafeZoneCandidatePicker` with candidates aggregated from every
loaded map (two-line rows with map labels and wrapped tooltip, search, no default selection,
draggable non-resizable, 10 rows then scroll), and the `Safe zones: On/Off` switch remains.
Linked maps scope: a linked map edits the shared config for every linked map, only an unlinked
map with its own override isolates list/enable edits (`ResolveEditScope(isUniqueMap)`/
`ResolveEnabledSwitchScope(isUniqueMap)`); `SafeZoneStore.PrepareMapEdit` never auto-creates an
override. Map-row widths use `MapRowFollowWidth`/`MapRowMapButtonWidth` (R48 no longer reserves
`MapRowCheckSize`) so the follow switch label fits before the map selector shrinks; header
constants `SafeZoneAddMaxRatio` 0.24/`SafeZoneSwitchMaxRatio` 0.36 bound Add (max 110) and
switch (max 160). Rows remove by right-click only (double-click no longer removes; no hover
×).

## Safe-zone logging

Mod Settings → Advanced → **Diagnostics** has a `Safe zones` log checkbox
(`AbysmalOrderedWork.Config.General.LogSafeZone`, `AbysmalOrderedWorkLogCategory.SafeZone`, bit 128,
included in `All`). When enabled, `SafeZoneService` logs `[SafeZone]` trigger/evaluate/assign
and skip lines (pawn, trigger, source, current/target, selection/score/fallback/threat flags,
eligibility state and skip reason) plus the Round 35 diagnostics: `threatNeed`, `threats`,
`hostile`, `manhunter`, `cacheTick`/`cacheAge`, `weights`, candidate `scores` and the decision
inputs, and a per-trigger summary (`pawns`/`eligible`/`assigned`/`restored`/`skipped`/`ineligible`/
`threats`/`hostile`/`manhunter`/`snapshotTick`/`cacheAge`/`threatNeed`) to `Player.log`.
Round 36 adds `threat_start`, assign `previous`/`remembered`, `calm` (falling edge to zero
threats) and `restore from=… to=…` lines, `restore_ineligible` skips, and `comfort`/`food`/
`enemyInside` in the candidate scores. Round 37/38 adds draft restore lines
(`draft=true draft_restore=true … memoryKept=true`) and undraft `reactivate` lines
(`trigger=Undraft reactivate pawn=… remembered=… threatNeed=true`), per-pawn `skip=disabled`
(including explicit apply on a disabled pawn with `source=explicit`) and the trigger skip
line `disabled=true reason=global_default` when no enabled source exists (per-save global
default off, no map unique enabled default and no pawn explicit `On`; Round 37 logged
`reason=master_switch`, Round 38 replaced it and Round 39 made the default per save with
map/pawn layers). Only
live hostile enemy pawns and manhunter pawns count as threats; map fires and non-pawn
colony-hostile attack targets are ignored. B1 additionally excludes downed, sleeping,
unconscious, dormant/inactive and invisible-undetected threats; active counts stay in the
summary while `threatsInArea`/`threatsOutsideArea`/`threatsNonStandable`, excluded
`downed`/`sleeping`/`unconscious`/`inactive`/`hidden` counts and a verbose `threat_filter`
line report filtering. With it off, no safe-zone lines are written.

## Enable/disable

`AbysmalOrderedWorkSettings.equipmentEnabled` (default `true`).

When off:

- the Work Control `Equipment` button is hidden;
- the pawn `Equipment` tab is hidden;
- `Equip now` does not queue jobs;
- the save-local WorkType→set assignment map is inert;
- no equipment search or resolver execution runs.

This is the real fallback to vanilla apparel policy/other mods.

## Search area

`equipmentIdleWholeMap` (default `false`) requires `equipmentEnabled`; Equipment settings
shows it as `Search whole map outside work`.

- Off: idle/autonomous equipment search stays in the configured local radius, centered
  on the current job work destination when the job targets one and otherwise on the pawn.
  `EquipmentSearchOrigin.WorkCenterFor` delegates to the pure `WorkDestinationRules`:
  building/worktable/bed `InteractionCell` (or position), target pawn/unit position (or
  bed cell when applicable), target cell (work area/giver), and pawn fallback for
  self-target or missing targets. Doctor/patient tending therefore uses the patient/bed
  destination instead of the doctor cell.
- On: idle/autonomous equipment search (and `Equip now` without an active WorkType) may
  use the whole map. Work and anchors always use their local search areas. The same
  WorkDestination reference is shared by anchor selection/scoring, search origin and
  release routing; `EquipmentSearchOrigin` carries selected anchors plus the destination
  center to the apparel, primary and inventory planners.

B4 anchors success refinements: `EquipmentSearchOrigin` also unions the route corridor
between pawn and objective (`DressingAnchorService.RouteNodes` + pure
`AnchorStationRules.RouteCorridorCells`, radius 1) into the local search area; apparel
comparisons use `EquipmentPendingWearRules.PendingBlocksCandidate`/`WornBlocksCandidate`
so a worse pending or worn target never blocks a better candidate; `RestoreAfterWork`
passes the recorded session anchor position as `releaseDestination` so work-end surplus
releases at the compatible anchor near the objective when present, otherwise normal
local/pawn drop (objective-cell deposit deliberately discarded; `storeReplaced: false`,
PUAH mark/handoff optional); a queued different WorkType cancels restore and dresses
directly.

Whole-map search still finds stockpiles, outfit stands and ground items. The legacy
`equipmentSearchAreaEnabled` key, `equipmentSearchSettingsVersion` and their one-time
migration were removed in Round 51 (breaking config: old configs keep the default
`equipmentIdleWholeMap=false`). The editor catalog is not radius-filtered.

## Container and storage extraction (vanilla API)

Vanilla keeps items in two storage models and Abysmal Ordered Work reads both through the
vanilla APIs instead of hardcoded building types:

- **Spawned storage** (`Building_Storage`, shelves, stockpiles): items stay spawned on
  map cells through `SlotGroup`/`ISlotGroupParent` and
  `StoreUtility.CurrentHaulDestinationOf(thing)` is the slot group parent. Abysmal Ordered Work
  targets the spawned item with the existing cell, reach and reservation checks.
- **Buildings that own a `ThingOwner`** (`IThingHolder` + `IHaulSource`):
  `Building_OutfitStand` (Odyssey), `Building_KidOutfitStand` (Biotech),
  `Building_Bookcase` and DLC/mod equivalents. Candidate buildings come from
  `Map.haulDestinationManager.AllHaulSourcesListForReading` — the same list vanilla
  `JobGiver_OptimizeApparel.TryGiveJob` iterates — and their items come from
  `IThingHolder.GetDirectlyHeldThings()`. No hard dependency on a DLC: only the runtime
  types are used. `EquipmentStockService.ClassifySource` maps every item to one
  `EquipmentItemSource` (`Ground`/`Inventory`/`OutfitStand`/`ApparelSource`/`Container`)
  through the pure `EquipmentContainerRules.Classify`; apparel, primary, inventory and
  the Addable list share that helper and `CanUseStoredContainer`/`RemovalEnabled`.

Vanilla assembly evidence (installed `D:/SteamLibrary/steamapps/common/RimWorld/Assembly-CSharp.dll`;
base and DLC types share this assembly, with no per-DLC managed DLL under `Data/*`
and some options gated by `ModsConfig.OdysseyActive`):

- `RimWorld.Building_OutfitStand : Verse.Building` implements `IApparelSource`,
  `IThingHolder`, `IHaulSource`, `IHaulDestination`, `IStoreSettingsParent`,
  `ISearchableContents`, `IStorageGroupMember`, `IHaulEnroute`, `ILoadReferenceable`
  and `IBeautyContainer` (not `ISlotGroupParent`); `Building_KidOutfitStand` derives
  from it. `IApparelSource : IThingHolder` exposes `Map`, `ApparelSourceEnabled` and
  `RemoveApparel(Apparel)`.
- `Building_OutfitStand.GetFloatMenuOptions` yields explicit `Swap outfit`
  (`JobDefOf.UseOutfitStand`), per-apparel `JobDefOf.Wear` (targetA apparel only; the
  same shape as vanilla's own Wear option), force-wear (`PutApparelOnOutfitStand` when
  targeting a stand) and per-weapon `JobDefOf.Equip` (`GetFloatMenuOptionToEquipWeapon`).
  `GetGizmos` adds the colonist-targeted swap plus
  `CommandAllowRemovingApparel` (`allowRemovingItems`, default false).
- `JobDriver_UseOutfitStand` is the **only** swap: reserves the stand, builds
  compatible `standApparelToTransferToPawn`/`wornApparelToTransferToStand` lists, removes
  pawn worn apparel, removes stand apparel, wears and forces the stand item, puts the old
  worn apparel onto the stand, and swaps the held weapon with the pawn primary. Only this
  explicit job moves old clothing to the mannequin.
- `JobDriver_Wear` natively supports any held apparel whose `ParentHolder` is a Thing
  `IApparelSource`: reserves the parent holder, `Notify_Starting` sets
  `targetB = ParentHolder`, `MakeNewToils` walks with
  `Toils_Goto.GotoCell(TargetIndex.B, PathEndMode.InteractionCell)`, removes with
  `IApparelSource.RemoveApparel(apparel)`, then `Pawn_ApparelTracker.Wear(apparel,
  dropReplacedApparel: true)` and `SetForced` only when `job.playerForced`. Replaced
  apparel drops on the ground; it is never swapped onto the stand. Vanilla explicit Wear
  does not check `ApparelSourceEnabled`.
- `JobDriver_Equip` supports only `Building_OutfitStand` (`ParentHolder is
  Building_OutfitStand`): reserves the stand, `GotoThing(TargetIndex.B,
  InteractionCell)`, `RemoveHeldWeapon`, `Pawn_EquipmentTracker.MakeRoomFor` drops the old
  primary on the ground and `AddEquipment`; no stand swap.
- `JobGiver_OptimizeApparel.TryGiveJob` enumerates
  `AllHaulSourcesListForReading`/`GetDirectlyHeldThings`, requires
  `IApparelSource.ApparelSourceEnabled` for automatic held-apparel picks, checks
  `CanReserveAndReach` on the source and issues `JobDefOf.Wear` targetA apparel; automatic
  wear never swaps onto the stand. `OutfitStandSwapRules` pins this explicit-only swap
  contract in pure tests.

Rules applied to every held item (evaluated on the container building, never on the
unspawned item):

- the container must be spawned on the pawn map, player owned
  (`Faction == Faction.OfPlayer`) and not forbidden
  (`ForbidUtility.IsForbidden(thing, pawn)`);
- removal must be enabled: `IHaulSource.HaulSourceEnabled` /
  `IApparelSource.ApparelSourceEnabled` (`Building_OutfitStand.allowRemovingItems`);
- reach and reservation use the container: `pawn.CanReach(container,
  PathEndMode.InteractionCell, DangerUtility.NormalMaxDanger(pawn))` and
  `pawn.CanReserve(container)` (vanilla `JobDriver_Wear` reserves
  `Apparel.ParentHolder`; vanilla `JobDriver_Equip` reserves the outfit stand);
- the item still needs the apparel policy filter, biocoding, its own forbidden check
  and the wear eligibility rules; search radius/whole-map is tested on the container
  interaction cell.

Job shapes follow vanilla:

- apparel in an `IApparelSource` building: one **vanilla `JobDefOf.Wear`** job with
  targetA apparel (`EquipmentJobFactory.WearFromApparelSource`; `UsesVanillaWearJob`
  gates `OutfitStand`/`ApparelSource` sources). Vanilla `JobDriver_Wear` reserves the
  apparel's parent holder, walks to its `InteractionCell`, removes the piece through
  `IApparelSource.RemoveApparel` and wears it with vanilla drop of replaced apparel;
  it does not check `ApparelSourceEnabled` and never swaps old clothing onto the
  stand. `AbysmalOrderedWork_WearFromOutfitStand_*` defs remain recognized for old saves and
  the legacy driver mirrors vanilla reservation/GotoCell/removal, but new jobs never
  emit them. Generic `ThingOwner` containers without `IApparelSource` take into
  inventory first (`NeedsTakeStepBeforeWear`) then queue the inventory wear job;
- weapons in `Building_OutfitStand`: one vanilla `JobDefOf.Equip` job, which
  `JobDriver_Equip` completes (`RemoveHeldWeapon`, `MakeRoomFor`, `AddEquipment`), with
  no stand swap. Weapons in any other `IThingHolder` building (including generic
  `IApparelSource` holders, `NeedsTakeStepBeforeEquip`) use
  `AbysmalOrderedWork_TakeFromContainer` then `AbysmalOrderedWork_EquipFromInventory`;
- inventory stock held by a building (for example books in a bookcase):
  `AbysmalOrderedWork_TakeFromContainer` instead of `TakeInventory`. These container take
  jobs are reported by `EquipmentDressTracker.PendingInventory`, so the pawn
  Inventory view shows the incoming card and Addable does not offer the queued
  copy twice. Concrete job ordering (`EquipmentJobOrderer` + pure
  `EquipmentRouteRules`) measures the container cell for every container job,
  never the unspawned held item: the container comes from `targetB` when the job
  names it (take from container, legacy outfit-stand wear) or from
  `EquipmentStockService.ContainerThing` on the apparel's `ParentHolder` for
  vanilla `JobDefOf.Wear` from an outfit stand or apparel source, and the route
  cell is `EquipmentStockService.ContainerSearchCell` (the container
  `InteractionCell`). Spawned ground `Wear` keeps routing to the item cell and
  unspawned apparel without a spawned container keeps no route target.

## Drag destination preview

`AbysmalOrderedWorkSettings.equipmentApparelDragGap` (default `true`), shown in General
settings as `Show apparel drag slot body`.

- On: lists reserve a phantom slot body at the drag destination and shift the
  following items to open a real gap; no insertion line is drawn. The dragged
  source item lifts out of its slot (`UiDragGap.Hidden`) so the gap replaces it
  instead of adding a row.
- Off: only the insertion line is drawn on the hovered item and the source item
  stays visible.

Applies to both axes in the editor Added Global/Local lists, editor inventory
cells, the pawn local/required lists and the assigned-set list, and — since
round 16 — to every other reorder surface that reads
`UiDragGhost.DestinationBodyEnabled`: WorkPanel row lists (`UiDragList`), the
mod-settings reorder lists, and the Split/Merge panel (the Zone Manager and Details
safe-zone rows also use the shared `UiDragGhost` body-gap ghost plus tooltip, and
`UiDragState.DragThreshold` 4 px is the single press-to-drag threshold shared with
`UiDragList`). The scheduler brush has no
destination slot, so it paints in place with no gap or insertion line. The old
`useGap` local in the editor Added Local list (which left the setting effectively
dead) was replaced by `UiDragGhost.DestinationBodyEnabled`. See
`docs/explanation/equipment-drag-model.md`.

`AbysmalOrderedWorkSettings.workControlDragSlotBody` (default `true`), shown in General
settings as `Show Work Control drag slot body`.

- On: Work Control card and palette drags reserve a phantom slot body at the drop position and lift the dragged source card from its slot.
- Off: Work Control drags draw the insertion line only and the source card stays visible.

Work Control scoped and independent from `equipmentApparelDragGap`; read through
`UiDragGhost.WorkControlDestinationBodyEnabled`. See
`docs/explanation/equipment-drag-model.md`.

## Work Control zone column

`AbysmalOrderedWorkSettings.workControlZoneColumn` (scribed key `workControlZoneColumn`, default
`true`), shown in General tab -> Work Control as `Show Work Control zone column`
(`AbysmalOrderedWork.Config.General.WorkControlZoneColumn` and its `Tip` key). Older configs
without the version stamp (`workControlZoneColumnVersion`) migrate to `true` through
`ZonePolicyRules.ResolveWorkControlZoneColumn`; an explicit saved `false` survives once the
current version is stored.

- On (default): Work Control shows a 128 px per-pawn zone column between the pawn names and
  the work lanes. A plain click on a pawn's zone cell opens the scrollable searchable
  `Dialog_ZonePicker` (`Unrestricted` plus only Home and player allowed areas of the current
  map; technical vanilla areas excluded; search by label or key, no default selection — hover
  or keyboard only, zebra rows, live map preview of the hovered area, click/double-click/Enter
  assign, Up/Down, Esc), and dragging across rows past `PaintDragThreshold` paints the source
  zone onto every traversed pawn, playing `SoundDefOf.Designate_ZoneAdd_AllowedArea` once per
  gesture and showing a floating zone ghost with its `ZonePaintTip` tooltip near the cursor.
  The `Apply to all` column header opens the same picker and assigns the chosen zone to every
  colonist of the current map (with the same sound). Releasing outside clears the paint on the
  shared every-frame release poll (`CancelIfReleased`).
- Off: hides the zone column; every Work Control metric stays unchanged.

The same setting is toggled from the Work Control top-bar `Zone column` button
(`AbysmalOrderedWork.WorkControl.ZoneColumn` and its `Tip` key, highlighted while on). It applies
immediately, persists with the mod settings and is unrelated to the Equipment system.

## Quality colors

`AbysmalOrderedWorkSettings.qualityColors` (`List<QualityColorEntry>`, Scribe key `qualityColors`) persists quality color overrides edited in Config Mod → Equipment → `Quality colors`. Each `QualityColorEntry` stores `quality` (any non-negative slot; built-in slots 0..6 are Awful, Poor, Normal, Good, Excellent, Masterwork, Legendary) and `r`/`g`/`b` floats. On load the slot clamps to `>= 0` with no upper cap and RGB clamps to 0..1 (non-finite values clamp to 0), and a null list becomes empty; a missing `qualityColors` key or an empty list means "no overrides" and every slot falls back to the default palette. The default palette is defined in pure `Source/AbysmalOrderedWork.Core/QualityColorRules.cs`: muted gray (Awful), brown (Poor), light (Normal), green (Good), blue (Excellent), purple (Masterwork) and gold (Legendary), all opaque with readable luminance on dark panels; slots >= 7 derive deterministic distinct golden-angle HSV colors lightened toward white for dark-panel readability. `QualityColorRules` also owns lower-only slot/RGB clamping, override resolution, sorted-unique `MergeSlots(known, overrides)` for the config list and `#RRGGBB` hex formatting/parsing. `Source/UI/Layout/QualityColorRegistry.cs` resolves arbitrary non-negative slots (`GetColor(QualityCategory)`/`GetColor(int)`, `TryGetColor`) and exposes `SetOverride`, `ClearOverride`, `ClearAllOverrides`, `HasOverride`, `HasAnyOverride` and `Invalidate()`; edits persist sorted overrides to `settings.qualityColors` and read live with no static `Pawn`/`Thing`/`Game` cache or per-frame disk work. The Config Mod swatch opens the shared wheel on either mouse button; per-slot `ClearOverride` remains a registry helper while the UI resets through `Reset quality colors` (`ClearAllOverrides`). `Source/UI/Layout/QualityUi.cs` draws colored quality labels (restoring `GUI.color`/`Text.Font`) and opaque quality-tinted `CardBackground` fills for concrete-item cards/rows instead of dots/badges. `AbysmalOrderedWorkMod.ResetAllSettings` clears `qualityColors` and invalidates `QualityColorRegistry` along with the WorkType/skill color lists; existing configs without the key keep defaults safely. The pawn Equipment workspace (`Dialog_WorkControlDetails.Equipment.Pawn.Cells.cs`) reuses `QualityUi.CardBackground(UiColors.Card, shown)` for covered cells so the worn piece's quality tints the cell (default `UiColors.Card` when it has no quality; no green fill), while reserved/blocked cells without a worn piece keep `UiColors.PreviewWarningFill`, empty cells keep `UiColors.Card` and selection/hover/forced borders are unchanged; `AbysmalOrderedWork.Equipment.CellsLegendWorn` (EN/ES/ES-LatAm) describes quality color, yellow, gray/default and L forced.

## Pre-work dressing

Automatic dressing runs through a `StartJob` prefix for the v1 allowlist only. It preserves existing queued jobs and prepends `[dress]` before them and before the original work. Dressing follows one plan per tick cycle: while any equipment plan job is current or queued, pre-work and autonomy defer (pending-as-worn prevents a second plan for the same slot), the queued work job is marked covered, and a same-signature no-op plan is skipped for a 600-tick backoff.

Before a work job exists there is no current worktable target, so the search center is the pawn. Once the queued work job is assigned, pre-work uses its WorkDestination reference (table/building `InteractionCell`, bed/patient/unit, target cell, or pawn fallback) for anchors, search origin and local release.
3. Trigger dressing only after a worktable job is assigned.

Do not invent a worktable mapping.

## Log scopes (Diagnostics)

`AbysmalOrderedWorkLogCategory` splits equipment logging into three independent bits
(`AbysmalOrderedWorkLogRouting` + `EquipmentDiagnostics`):

| Bit | Value | Checkbox (Advanced) | Scope |
|---|---:|---|---|
| `Equipment` | 64 | `Equipment lifecycle` | Actionable events only: queued dress/cleanup jobs (count/defs), PUAH mark/handoff, restore queued/restored/discarded, failures/backoff and explicit errors |
| `EquipmentSearch` | 256 | `Equipment search / anchors` | Anchor selection and search decision summaries (`[AnchorCandidate]`, `[AnchorSelected]`, `[AnchorRelease]`), deduped/rate-limited |
| `EquipmentVerbose` | 512 | `Equipment verbose diagnostics` | PreWork begin/allowed/no-jobs/noop/covered/defer/wait/skip, PostWork record/cancel/wait/cleared, Autonomy trigger/work-type/wait/skip/idle diagnostics, candidate probes, per-pawn skip lines, plan details and verbose SafeZone per-pawn lines (off by default) |

`SafeZone` (128) stays the safe-zone summary scope: per-pawn safe-zone lines
require `SafeZone` + `EquipmentVerbose` (512) while the map summary stays on
`SafeZone` alone. `All = 1023`; default is `0`. Short-job cycles with no
required jobs emit zero lifecycle lines; PreWork begin/allowed/no-jobs/noop
diagnostics and remaining lifecycle summaries are deduped per pawn + signature
with a 600-tick throttle (`AbysmalOrderedWorkLogThrottle`), and anchor/search summaries
are throttled through the same pure helper. Post-work restore only logs a
lifecycle summary when jobs are queued
(`PendingWorkRestoreRules.ShouldLogRestoreSummary`); clearing a session with no
queued jobs logs `[PostWork] cleared` only in `EquipmentVerbose` (512). Technical warnings/errors
are never gated. `EquipmentDiagnostics.Log` remains only as a legacy call-site
entry point whose plan/probe tags, including the PreWork/PostWork/Autonomy
diagnostics, route to `EquipmentVerbose`
(`AbysmalOrderedWorkLogRouting.LegacyEquipmentLogCategory`).
## Biocoded items

- `CompBiocodable` is checked for apparel, equipped primary and inventory stock.
- A biocoded item only counts as available for its coded pawn; other pawns see it
  as unavailable and do not satisfy Required targets with it.
- Actual Inventory, Primary and Required tooltips show the coded owner.

## Inventory cleanup

Inventory cleanup keeps the module focused on dressing and using the right tool:
replace and drop surplus locally, with the minimum release needed to keep the
inventory from saturating.

- Entry points: `Equip now`, autonomous `Equip now`, post-work restore and the
  minimal pre-work release. Pre-work queues cleanup only when it transitions to
  a different work session or carried surplus exists
  (`EquipmentPreWorkRules.NeedsInventoryReleaseBeforeWork`,
  `InventoryCleanupRules.HasSurplus`); same-session work without surplus queues
  no cleanup. A stale PUAH type is ignored unless the pawn actually has the comp.
- No configuration toggle: PUAH is auto-detected through the existing
  `PickUpAndHaulCompat` reflection bridge (no hard dependency, no new PUAH
  internals). With PUAH, non-required inventory items are registered as
  PUAH-hauled and PUAH queues its unload job after the dress jobs; the unload
  request is queued only after the equipment jobs, so PUAH cannot unload before
  the outfit is worn.
- Without PUAH: one `AbysmalOrderedWork_CleanInventory` job releases every targeted
  stack at a compatible anchor station when a selected/reachable anchor is near
  the pawn or work destination and has a free drop cell next to its
  `InteractionCell`; otherwise it drops at the pawn's own cell. The optional
  station cell is carried by `job.targetB` and the driver walks there once; there
  are no destination buckets, storage slot groups, reservations, container
  transfers or storage walking. `AnchorStationRules.UseAnchorForRelease` is the
  pure gate (PUAH available, WorkType compatibility, reachability, route /
  destination proximity and drop cell), and the fallback is the pawn cell.
  The worn-apparel handoff feeds the same drop.
- Replace + drop is vanilla-style: `Equip now` keeps `storeReplaced: true` for
  inventory/ground wear while pre-work and post-work restore pass `storeReplaced: false`,
  so replaced apparel and the old primary drop on the ground and stay available
  naturally. Held `IApparelSource` apparel always uses vanilla `JobDefOf.Wear`, whose
  replaced apparel drops on the ground regardless of the store flag; only the explicit
  vanilla `UseOutfitStand` swap (not emitted automatically) would move old clothing to the
  stand.
- What cleanup keeps is the single pure rule `InventoryCleanupRules.RequiredDefs`
  (`InventoryCleanupService.RequiredDefsFor` delegates to it): every active
  alternative of a positive inventory target, plan selections, primary
  alternatives plus explicit extras such as the next queued WorkType set. Work
  clothing and tools are never kept by a cleanup pass; work-only defs only flag
  worn clothing that a storing wear job moves into inventory before the local
  drop. The post-work restore resolves work-only defs from the configured ended
  WorkType set (cells, inventory groups and hand alternatives), even though
  that tag is excluded from the normal restore plan.
- Anchors are WorkType-compatible stations for both local search and fast
  local release (empty WorkType list = all WorkTypes).
  `DressingAnchorService.FindBest`/`FindNearestAnchor` scope search with the
  WorkDestination reference:
  an anchor near the work destination qualifies even when the pawn-to-anchor
  path exceeds the vision radius (hospital Doctor/patient case), so medicine
  docked near the patient is searchable. `FindReleaseAnchor` filters by the
  active/ended WorkType, requires reachability near the pawn/route/destination
  and uses a free cell near the anchor `InteractionCell`; without a valid anchor
  or cell the release falls back to the pawn cell. There is no cleanup-basket
  flag (`allowCleanupDrop`, `CleanupDestination` and storage routing stay
  removed); with PUAH only mark/handoff runs and Abysmal Ordered Work does no routing.
  Vanilla replaced-clothing drops on wear stay untouched (`storeReplaced: false`).
- A per-pawn 2500-tick cooldown and a 16-item cap bound `Equip now` / autonomous
  / pre-work cleanup jobs; post-work restore is a single per-session pass
  bounded by live inventory size (`maxItems: int.MaxValue`) and bypasses that
  short cleanup cooldown.
- Cleanup is skipped while working, with queued work, drafted, downed, in a
  mental state, or under a player-forced job (pre-work passes `ignoreBusy: true`
  with the work job still behind the equipment jobs).
- Worn pieces are targeted only when a queued removal job exists or a storing
  wear job will move work-only clothing into inventory; revalidation rebuilds
  the drop list from live inventory while filtering required defs and keeping
  split trim targets.
- Post-work restore (`PendingWorkRestore`, policy schema 10) persists the ended
  WorkType, session map id, session identity, optional anchor and origin, and
  the 300-tick grace deadline. Restore runs the normal plan with the WorkType
  tag excluded, reuses the session anchor/origin as search fallbacks, trims
  required inventory surplus to target via `SurplusToRelease` (releasing
  lower-priority alternatives first without deleting below target), drops
  replaced apparel and leftovers locally (`storeReplaced: false`), keeps
  required/forced/mandatory/emergency/default/next-WorkType items, and discards
  the session on map change or a missing recorded anchor. Mutation waits while
  sleeping, downed, drafted, in a mental state or in a short need job; eating
  resets the grace. The next work job cancels the pending restore, keeping the
  setup for the same WorkType and letting pre-work replace it for a different
  WorkType. See `docs/explanation/post-work-cleanup-plan.md`.

## Gizmo search widening

Selected pawns get one compact Equipment gizmo on the first selected pawn.

Float menu:

- `Equip now · radius current`;
- `Equip now · radius 100`;
- `Equip now · radius 200`;
- `Equip now · whole map`;
- `Open Equipment`.

Search radius setting:

- min 5;
- max 80;
- default 16;
- configurable range starts at 5 and allows up to 80.
- The 100 and 200 values are quick gizmo overrides, not settings writes.

The gizmo applies to all selected colonists; downed pawns are ignored.

Dressing anchor configuration and navigation:

- activating an inactive anchor opens a non-pausing combined configuration dialog;
- the dialog has a live 5–80 radius slider and a searchable WorkType checklist, with bottom `Accept` and `Default`; the X/Esc is the cancel;
- moving the slider previews the selected anchor area; X/Esc restores the previous radius/WorkTypes and cancels a just-activated anchor;
- anchors are WorkType stations for search and fast local release: an anchor's radius scopes the local search for its WorkTypes, release may use a nearby compatible anchor drop cell (never storage routing), and PUAH keeps mark/handoff only; no cleanup-basket flag exists;
- WorkType rows support click-and-drag painting; the editor allows an empty list as a draft, and a stored empty list still matches all WorkTypes;
- `Accept` requires at least one WorkType; otherwise a rejection message appears and the dialog stays open;
- `Default` applies the global default radius and an explicit standard all-WorkTypes set, then closes;
- X/Esc discards the draft and restores the previous configuration;
- right-click any anchor → `Configure anchor...`; on an inactive anchor it activates and opens the dialog;
- right-click an active anchor → `Copy anchor page`; `Replace anchor page` replaces the target anchor's radius and WorkTypes with the copied page;
- `Search anchors...` opens a searchable panel using the anchor label, WorkTypes and position; rows show the live building icon, a tooltip and a border, and selecting one jumps to it;
- `Next active anchor` cycles through active anchors and wraps to the first.

Pre-work timing:

- direct and queued work jobs both reserve their thing targets before dressing, so two pawns cannot dress for the same table/job;
- the equipment jobs are inserted before the work job in the queue, so the first work tick already has the primary/tool that the plan selected;
- this is what lets force/mandatory primary choices take effect before hunting, mining, construction or bills begin.

Hunting 3-state policy:
- `huntingWeaponMode` (`HuntingWeaponMode` enum: `Vanilla = 0`, `SearchRanged = 1`, `MeleeFallback = 2`; default `SearchRanged`) replaces the old `allowMeleeUnarmedHunting` boolean in Equipment tab → Equipment system with the segmented `Hunting policy: Vanilla / Search ranged / Melee fallback` control (`DrawHuntingWeaponMode`; EN/ES/ES-LatAm keys `AbysmalOrderedWork.Config.General.HuntingWeaponMode*`, per-option labels/tooltips).
- Legacy configs without `huntingWeaponMode` migrate read-only: old `allowMeleeUnarmedHunting = true` → `MeleeFallback`; `false`/absent → `SearchRanged`. Saves write only `huntingWeaponMode`; unknown values normalize to `SearchRanged`.
- Pure `HuntingWeaponRules` metadata (`IsRanged`, `HasProjectile`, `EffectiveRange`, `Explosive`, `Throwable`, `Launcher`, `SingleUse`, `Reloadable`, `Conditional`) conservatively excludes grenades/throwables, launchers, explosive, single-use and reloadable/conditional/effect weapons (S6). `HuntingWeaponAdapter` reads `ThingDef.Verbs`/`VerbProperties` (`range × RangedWeapon_RangeMultiplier`), `ProjectileProperties` (damage/explosion/spawn/beam), comps by type-name keywords (`Explosive`, `Throwable`, `Reloadable`, `Charged`, `Ability`, `Targeter`), tags/thing categories and verb classes (`Verb_Shoot` family only; `ShootOneUse`/`LaunchProjectile`/beam/spawn/conditional variants excluded) with no `ThingMaker` and no `CompUniqueWeapon` probe.
- `HuntingWeaponRules.TrySelectBest` prioritizes greatest effective range, then `WeaponComparer.Score`, then quality, then deterministic def-name tie-break. `EquipmentStockService.FindBestHuntingWeapon` searches pawn inventory, spawned ground/storage and player `ThingOwner` containers through the existing search origin/anchors/work destination with ownership, forbidden, reachability, reservation, biocode and pending-thing gates; worn primary is checked through `HasUsableRangedHuntingWeapon`.
- `HuntingMeleePatch` (postfix on `WorkGiver_HunterHunt.ShouldSkip`) has no effect in `Vanilla`; in `SearchRanged`/`MeleeFallback` it allows hunt start when vanilla skips for lack of a usable ranged weapon (hunt designation + shared suitability check, preserving vanilla shield/other skips). `ShouldAllowHuntingStart` suppresses retries during a SearchRanged cancel backoff and respects player-forced hunts.
- Pre-work handles Hunting jobs before the normal plan: `Vanilla` does no custom fetch; an already-usable ranged primary continues normal planning; a found valid ranged weapon queues `Take`/`Equip` (via `EquipmentJobFactory.AddEquipJobs`) plus the hunt as one plan cycle (pending plan jobs defer; pending-as-equipped respected). `SearchRanged` with no valid weapon blocks/cancels the hunt without requeue and sets a per-pawn 600-tick backoff (`HuntingStateRules.CancelBackoffTicks`), cleared by a new hunt designation, weapon availability change or mode change and logged throttled in `Equipment`/`EquipmentVerbose`. `MeleeFallback` with no valid weapon allows melee/unarmed hunting with a 300-tick negative-search throttle. Forced hunts are never cancelled by the search.

Primary control and Simple Sidearms compatibility:

- `equipmentPrimaryMode` (scribed `PrimaryControlMode` enum: `Off = 0`,
  `Secondary = 1`, `Primary = 2`; default `Secondary`) is one 3-state control
  in Equipment tab → Equipment system labeled `Automatic primary/tool: Off / Secondary
  / Primary` with per-option tooltips.
- `Off`: Abysmal Ordered Work performs no automatic primary or work-tool selection or
  switching anywhere (pre-work, autonomy, post-work restore and equipment
  plans); `EquipmentPrimaryPlanner` emits no automatic primary/tool jobs.
  Explicit player actions (`Equip now`, the `Equip` primary button,
  `EquipPrimaryNow`, a queued `Equip now` intent job and manual equips) still
  run as explicit intent.
- `Secondary`: enabled but subordinate to another managing mod. With Simple
  Sidearms loaded, Simple Sidearms owns **all hand/primary weapon and tool
  choice**; Abysmal Ordered Work still records and displays the requirement, yields via
  the rule and lock patch, and does not fight it with equip jobs. Without Simple
  Sidearms loaded, Abysmal Ordered Work acts normally. An explicit Simple Sidearms
  forced weapon/unarmed intent also suppresses Abysmal Ordered Work primary changes.
- `Primary`: Abysmal Ordered Work prioritizes its own primary/tool choice even when
  Simple Sidearms is loaded; the planner does not yield and the lock patch does
  not yield. Because Simple Sidearms' own weapon/tool management cannot be
  detected, the UI shows a clear warning that the other mod's own weapon/tool
  management should be disabled to avoid conflicts.
- Legacy migration: when `equipmentPrimaryMode` is missing on load, the old
  `equipmentAutoPrimary` + `equipmentDeferWeaponsToSidearms` pair derives the
  mode (`auto = false` → `Off`; `auto = true + defer = true` → `Secondary`;
  `auto = true + defer = false` → `Primary`). The old fields stay only as hidden
  read compatibility; new configs write `equipmentPrimaryMode`.
- Simple Sidearms is detected by reflection only (`SimpleSidearmsCompat.IsLoaded`);
  there is no assembly reference or hard dependency. `HasExplicitWeaponIntent`
  and `IsSidearmCarrier` remain optional API V1 queries.
- Simple Sidearms' own tool/weapon mod setting is not reliably detectable through
  its API V1 or type reflection (no setting accessor is exposed and the mod is
  not present in the development environment to verify internal types), so the
  coordination warning uses the documented `Secondary + loaded` and `Primary +
  loaded` assumptions instead of reading that setting.
- Pure rule `PrimaryControlRules.Resolve(mode, sidearmsLoaded)` returns `Mode`,
  `Owner` (`Off`/`Sidearms`/`AbysmalOrderedWork`), `Conflict`, `Warning`, `Info`,
  `AutomaticOff`, `AllowAutomaticPrimary`, `SidearmsOwnsPrimary` and
  `AbysmalOrderedWorkOwnsPrimary`:

| Mode | Sidearms loaded | Owner | Allow automatic primary | Conflict/Warning | Info | UI message |
|---|---|---|---|---|---|---|
| Off | no | Off | no (explicit only) | no | yes | automatic primary/tool off |
| Off | yes | Off | no (explicit only) | no | yes | automatic primary/tool off |
| Secondary | no | AbysmalOrderedWork | yes | no | no | none (normal Abysmal Ordered Work primary) |
| Secondary | yes | Sidearms | no | no | yes | Simple Sidearms owns the primary choice |
| Primary | no | AbysmalOrderedWork | yes | no | no | none (normal Abysmal Ordered Work primary) |
| Primary | yes | AbysmalOrderedWork | yes | **yes** | no | conflict warning with advice |

- The conflict warning advises disabling Simple Sidearms' own weapon/tool
  management to avoid conflicts, or switching the mode to `Secondary` or `Off`.
- The warning/info is shown in Equipment settings under the 3-state control and
  appended to the Equipment gizmo tooltip (`AbysmalOrderedWorkMod.PrimaryControlStatusText`
  is shared by both).
- Without Simple Sidearms, the normal Abysmal Ordered Work primary rules apply; the
  work-tool pass runs before forced/mandatory/tag primary, checks inventory-only
  items for positive equipped offsets using the same dynamic `StatIndex` as Work
  Control, keeps a qualifying tool already in hand, and otherwise equips the
  highest relevant score;
- normal cooking removes `Butcher*`/`Meat*` stats from the scoring set, while
  `DoBillsButcher*` jobs keep them, so a butcher cleaver is not chosen for
  ordinary meals;
- when no work tool applies, forced/mandatory/tag primary resumes; after work,
  the normal non-work primary path restores the forced choice.

Missing mods and Defs:

- saved set/tag cells, alternatives and inventory groups (plus pawn assignments/overrides) keep the Def name untouched when a mod is unloaded; `EquipmentSet.Normalize` and JSON load/save round-trip never delete unknown defNames, and an unresolved-only hand/primary group keeps `EquipInHand` through the pure `EquipmentInventoryRules.IsDefResolved` seam (`EquipmentDefRules.HasThingDef`);
- unresolved defs cannot be chosen again in Addable/Available (those lists enumerate resolved `DefDatabase` defs/catalog footprints only), but stored rows stay as text with fallback labels and no icon dependency and remain reorderable in local/global Added and required lists;
- planning/execution skips unresolved defs instead of creating a broken job (`DefDatabase.GetNamedSilentFail`, known alternatives still resolve, unresolved inventory groups remain visible with text fallback);
- when the mod and Def are loaded again, the saved name resolves at its stored priority and becomes valid for decisions and execution.

Save scope (T4/T5/T10): each save stores its own local copy of the equipment sets plus the
WorkType→set assignment map in the additive `saveEquipmentConfig` Scribe block of
`AbysmalOrderedWorkGameComponent`; existing saves copy the current global library/profile once on
load, new saves are seeded at `StartedNewGame` from the global Tags auto-import settings
(None/Lista with optional WorkType include union/Todo), and once the migration marker is set
the save never re-syncs from global files. New saves also keep an additive exact-name
dangling fallback map (`workTypeClothingTagFallbacks`) for template names that were missing
or not included; it resolves nothing while absent and reconnects when a local tag with that
exact name is imported/recreated. Runtime resolution/UI reads/writes these save-local copies
and only the explicit T6/T7 export/import dialogs read/update the fixed global
`EquipmentSets` library.

WorkType clothing template UI (Batch 3a + config UI refinement R1/R7.2): Config Mod → WorkType
includes the `WorkTypes and clothing` section and the one-tag-per-WorkType global template with a
compact measured picker button between the color swatch and WorkType name following the Tags
auto-import gate (`Todo`/`All`, or `Lista`/`List` with the include checkbox on; hidden under
`Ninguno`/`None` and `Lista` with include off, with no empty column; dynamic tag text width clamped
to a readable min/max, ellipsis plus full-name tooltip, missing-name warning tint kept; the
`Include tags assigned to WorkTypes` checkbox itself is shown only under `Lista` and the row reserve
keeps clean gaps between name, button and swatch) opening the shared zebra single-select
picker: `None` is the first selectable row and clears the tag, followed by existing exact global
library names and a warning row for a stored missing name shown with the exact tooltip `no se
encontró archivo con dicho nombre`; there are no footer buttons and no free-typed names, clicking a
row or pressing Enter selects and closes, the current selection uses the standard selected border,
and Esc/X closes unchanged. The old separate-list advance notice and spacing are removed. The
action row shares `UiPresetDialog.DrawActionRow` with `Apply to current save` (enabled only with an
active game; copies/reuses local tags, replaces template-covered assignments, reports missing names
via temporary message + log, leaves non-template WorkTypes untouched, non-blocking and manually
replaceable/clearable) and `Clear all WorkType tags` (disabled when no WorkType tag is assigned with
a disabled tooltip; tooltip explains it clears only the global template and never global tag files
or existing saves; first click arms red `Confirm clear all tags` for 5 seconds or until an outside
click/reset, second click clears every template assignment only and refreshes caches).

Global tag manager + library-mode editor (Batch 3b): Config Mod → Equipment adds the
collapsible `Global tag library` section (`SettingsTabs.GlobalTagManagerSection =
"equipment-global-tags"`) with info text and `Open global tag manager` opening
`Dialog_GlobalEquipmentTagManager` (workspace list via `UiWindowPolicy`, shared picker rows
and `UiScrollPane`). The list refreshes on open and after operations through
`EquipmentConfigSnapshotService.ListGlobalLibrary`, reports invalid/malformed files with a
temporary alert + log, and offers `New`/`Edit` (library-mode `Dialog_EquipmentEditor`),
`Delete` (blocking modal naming the tag; global delete only via `DeleteGlobalTag`/
`DeleteLibrary`), and `Replace content` (global source picker + blocking modal naming the
target; `ReplaceGlobalTagContent(confirmReplace: true)` preserves target global Name/Id,
normalizes content, reports missing-def warnings and aborts invalid/abort cases with no
mutation or list refresh). `Dialog_EquipmentEditor` library mode adds strict global loading,
`SaveEditorSet` through `ExportTagToGlobal`, library-mode New/Save/Save As/Load/Delete and
shared `Dialog_EquipmentSetName` validation (red border, disabled save, temporary message;
Save-only action row), and `Dialog_EquipmentSetLoad` library mode adds strict list/load/new/
delete over the fixed global library; none of these paths read or write save-local sets or
the active save even in-game, while normal save-local behavior is unchanged. Global library
mutations invalidate the Mod auto-import/WorkType clothing name cache so WorkType picker and
template missing warnings refresh on open/reopen without per-frame disk reads.

Anchor overlap:

- warning requires the same passable region;
- the warning also requires the two anchor radii to intersect, so two anchors can be close but not warn when their actual areas do not touch;
- two anchors warn when their WorkType sets intersect (a stored empty list matches all WorkTypes); anchors with disjoint WorkType sets do not warn.

Anchor exploration and debug:

- `Anchors explored` is a 1–10 slider, default 3;
- anchor centers must be within the pawn's current search/vision radius plus the anchor search margin OR within that range of the WorkDestination reference before ranking; pawn distance uses the actual pawn path, destination distance uses the work destination cell (hospital Doctor anchors near the patient/bed remain eligible);
- this only moves the candidate range, while each anchor's own radius still controls its search area;
- `Anchor search margin` is 0–100%: 0 keeps the base range (16), 100 doubles it (32); it does not enlarge the pawn area or any anchor area;
- route proximity, target proximity, path cost and stored apparel defs then rank those visible anchors;
- with `wholeMap` explicitly enabled, the pawn-local selection filter is skipped;
- anchors are ranked by path cost, route proximity, target proximity and the number of distinct apparel defs stored in the anchor (def presence, not quality);
- the top N anchors contribute their wall-aware areas to the same search, so more anchors can be kept without a hard anchor-count limit;
- if fewer anchors are relevant, fewer are selected and drawn; debug shows the actual centers used by the current top-N plan.
- anchors are a WorkType dressing/undressing feature only; casual/other set dressing skips anchors and uses the pawn's local search radius, or the whole map when `Search whole map outside work` is enabled.

Advanced:

- enable `Diagnostics → Equipment search / anchors` (bit 256) for selected-anchor, route and release lines and `Equipment verbose diagnostics` (bit 512) for candidate probes, selected-set dumps, PreWork/PostWork/Autonomy per-job and no-op diagnostics and work-tool details in `Player.log`; actionable lifecycle events (queued dress/cleanup jobs, PUAH mark/handoff, restore queued/discarded, failures) stay on `Equipment lifecycle` (bit 64);
- every candidate logs work-type match, reachability, pawn path distance, destination distance/reference, route distance, score and acceptance; selected Doctor/patient anchors and release-station decisions stay in the Search+Anchors scope;
- every selected set logs the final anchor list, so a full-candidate count mismatching the debug rings is obvious;
- work tools log relevant stats, current tool, actual carried inventory, inventory scores and keep/equip decisions; inventory planning logs target/current/remaining and candidate counts; autonomy logs why it skipped an active or queued work job.

## Global configuration export/import (Batch 6 + R6.3)

Mod Settings → **Advanced → Global configuration** exports/imports the whole global configuration as named portable perfect-copy snapshots (`<validated name>.owconfig.json`) directly in the fixed `Config/AbysmalOrderedWork` folder; the export name is prefilled with `global-config`, so the legacy `global-config.owconfig.json` remains compatible without migration and other named snapshots coexist. It includes the global equipment set library (`Config/AbysmalOrderedWork/EquipmentSets`), quality/WorkType/skill colors, equipment/tuning switches and the WorkType profile. Export validates the name (shared `SaveNameRules`), lists existing snapshots, confirms overwrite naming the target, keeps the overwritten target's `.bak` and never touches other snapshot files or live state; import lists all found snapshots with name + date only and a minimal Invalid marker (R7.1), alerts and logs then aborts on an invalid/unreadable selection, validates strictly, writes a backup under `Config/AbysmalOrderedWork/backups/`, replaces only global libraries/settings after a blocking confirmation, preserves unknown defs with warnings, never touches save-local equipment sets or the active save, and requires a restart to apply the imported profile.

> Migrated content: see the corresponding feature/operations doc; this reference is retained for lookup.
