# Ordered Work — Current Status

Version: `0.3.0-alpha.339` — Last updated: **2026-12-22**
Automated state: build **0 warnings / 0 errors**, tests **288/288**, localization **0 errors / 0 warnings**.

## Implemented

- Profile-backed WorkType and WorkGiver ordering, split/merge/order editing, hidden WorkTypes and reference restore.
- Per-pawn Work Control with selection, filters, drag/drop, recommendations and active-WorkType indication.
- Schedule presets, hourly focus overlays and zone policy; the Details tabs are Work / Schedule / Equipment and the Schedule tab is a mosaic of Schedule hours, Priority/Focus and Zone modules (the separate Zone tab is removed).
- **Zones/safe-zone module (Round 50 refactor, complete pending in-game validation)**: behavior-preserving split into partial files (`SafeZoneRules` `.Effective`/`.Scope`/`.Zones`, `SafeZoneService` `.Resolution`/`.Lifecycle`, `ZoneAssignmentService` `.Assign`/`.Resolve`, `Dialog_ZoneManager` `.List`/`.SafeZones`/`.MapActions`, `Dialog_WorkControlDetails.Zone` `.Normal`/`.Safe`/`.Clipboard`) with shared helpers (`SafeZoneStore` lookups/effective helpers, `ZoneAssignmentService.IsUsablePawn`/`MatchesAreaIdentity`, `ZoneUiText`, `ZoneColorUi.UnrestrictedSwatch`, `ZoneManagerRects.RowSwatchRect`, `UiPresetDialog.DrawMessage`, scope-picker `TwoPhaseLabel`/`ResetTooltip`) and dead/legacy code removed (`ZoneDefinitionStore.cs` deleted; `ZoneDefinition`/`FindDefinition`/`ResolveBindingZoneLabel`/label-only fallback/`definitions` plumbing removed, keeping only the live-area `ResolveArea(map, binding)`; dead `SafeZoneStore`/`ZoneAssignmentService`/`UiSpacing`/`WorkPanel` members and the dead key `OrderedWork.Zone.Manager.SafeZoneDragTip` removed). `odd/tasks/zones-unification.md` and `odd/tasks/safe-zone-assigner.md` are complete; only the in-game validation list below remains.
- **Zone Manager (linked maps model, Round 48)**: one per-save shared safe-zone config (`safeZoneNames` max 5 + `safeZoneDefaultEnabled`, independent of any map) and optional per-map `safeZoneMapOverrides`. Every map is linked by default (uses shared config; linked edits change shared for all linked maps); any map can be unlinked (copies shared list + enabled default; edits stay isolated). The map row no longer has a link mini check (Round 48 removed `UiMiniCheck` and its metrics): map safe-zone configuration lives only behind the unified scope control (`Shared` or `Unique for this map`), which opens `Dialog_SafeZoneScopePicker` with the link/override toggle and two-phase resets (`Reset everything`, `Reset all pawn overrides`, `Reset pawn overrides on this map`, `Reset all map overrides`), disabled when the layer has nothing to reset. There is no source-map selector/fallback/warning or source-heir list. The zones/safe-zone module no longer accepts legacy saves (breaking): `SafeZoneStore` dropped the legacy shared `safe-zones.json` read/migrations, `ZoneDefinitionStore.LegacyKeyToNameMap` and `PawnWorkOrder` legacy pawn-wide fields (`safeZoneMode`/`safeZoneKeys`/`safeZoneEnabledOverride`) are removed, policy schema is 9, and `OrderedWorkGameComponent` retired its source-map fields/flags and initialization flags. The per-save shared list defaults to `[Home]` on null (explicit empty preserved); new saves default enabled Off with no ModSettings seeding.
- **Zone Manager window**: resizable, draggable, non-modal 560x540 panel (min 460x420) opened from the top-bar Zones button next to Equipment and the Equipment tab Zones button. Left panel order is map row (map selector + session-only default-OFF `Follow map view` switch via `SafeZoneRules.ShouldFollowMapView`/`CameraJumper.TryJump`), search + `New` (empty text creates the next free localized vanilla-style default area name from the vanilla `AreaDefaultLabel` base, e.g. `Area 1`/`Área 1`, via `ZoneAssignmentService.DefaultAreaName`/`ZonePolicyRules.NextDefaultAreaName`/`FormatDefaultAreaName`/`NormalizeAreaLabelFormat` and vanilla `AreaManager.TryMakeNewAllowed`), six zone actions above the list, the global **Assign Area to All Colonists** action row, then the live searchable list of the current map's Home and player allowed areas only (technical vanilla areas excluded and never assignable; live area colors; same name allowed on different maps; red border only for an existing zero-cell area), then bottom Safe zones section. Assign Area to All Colonists opens the modal `Dialog_ZoneManagerApplyAllNormalZone` to pick an area of the current map including Unrestricted; no Cancel button — close via X/Esc; the shortened **Assign all** and **Unlink & assign all** buttons sit side by side at equal width (`PresetDialogMetrics.SideBySideWidths`) with explicit scope tooltips. Link-aware assign uses `SafeZoneApi.AssignNormalZoneToAllPawns` (linked/shared map changes the shared pawn normal zone across linked maps; unlinked map affects only that map); explicit **Unlink & assign all** uses `UnlinkMapAndAssignNormalZoneToAllPawns`, with warnings/tooltips (`SafeZoneRules.NormalZoneApplyAllMode`/`ResolveNormalZoneApplyAllMode`/`ApplyAllNormalZoneAffectsLinkedMaps`). Inline rename focus/Enter consume, zone-list deselect, right-click row menu with actions plus make/remove safe zone and assign to all, double-click safe-zone toggle, selected/hover cell preview, vanilla color picker writing live `area.Color`, safe delete with affected-pawn reassignment, and expand/reduce via vanilla AreaAllowed/AreaHome designators (minimized bar while active; Invert stays open). Safe-zone rows are label-only with shared drag-ghost reorder, right-click remove, default/red border by name resolution, and one 22 px header row (`ZoneManagerRects.SafeZoneHeaderSlots`) dynamically allocating measured title and scope-control widths (bold title `WorkPanel.MeasureBoldWidth`, control `WorkPanel.MeasureRowWidth`), `Add (n/5)` over `Dialog_SafeZoneCandidatePicker` (two-line rows, wrapped map tooltip) and the always-interactive `Safe zones: On/Off` switch.
- **Pawn Details Zone module (linked model, Round 48)**: left Zone column has bold `Zone` title, map selector, switch row for the normal-zone per-map override (`Unique for this map: On/Off` via `ZoneAssignmentService.ToggleNormalZoneLink`; `SafeZoneRules.ResolveNormalZoneOverrideSwitch`/`FormatSwitchLabel`), state selector `Linked: {0}` / `Unique for this map: {0}` / live label, click menu assign/Unrestricted/`Link to shared zone`, right-click relink on an override, directly visible `Clipboard` copy/paste of the pawn's full config (shared normal-zone assignment + per-map normal-zone overrides + per-map own safe lists with enabled overrides, keeping `safeZoneRestore` and applying effective normal zone live) and whole-pawn two-phase `Reset overrides` (disabled when `PawnHasOverrides` is false). Right Safe zones column has the bold header only; the per-map own override is a switch row (`Own override: On/Off` via `SafeZoneStore.SetPawnMapMode`; `SafeZoneRules.ResolvePawnSafeZoneOwnSwitch`/`TogglePawnSafeZoneMode`), with the `Safe zones: On/Off` enable switch shown when Own; Inherit shows the effective list read-only, Own shows editable own list (`Add (n/5)` / drag / right-click remove). The per-map reset button and `Dialog_PawnZoneScopePicker` were removed (source file deleted). Pawn normal zones: one per-pawn shared assignment (`hasSharedNormalZone`/`sharedNormalZoneUnrestricted`/`sharedNormalZoneArea`, policy schema 9) inherited by linked maps plus per-map overrides (`zones` holds overrides only, explicit Unrestricted included).
- **Safe-zone assigner**: pure `SafeZoneRules` weighted danger 40 / temperature 25 / environment 15 / comfort 15 / distance 20 (clamped 0..100, total 115); area comfort includes cells/buildings/beds/items/food, enemy inside multiplies score by 0.25 and is never safe, tie-break Food → Comfort → list order. `SafeZoneService` threat-gated assignment (genuine threat need; live hostile enemy/manhunter pawns only; cached per-map snapshots invalidated on every trigger; 250-tick periodic tick), eligibility (mental/downed/incapable still assigned; prisoners/world/caravan/drafted guards), draft restore/reactivate, calm restore of remembered previous area (`safeZoneRestore`), optional public `SafeZoneApi`/triggers/event, and `OrderedWorkLogCategory.SafeZone` (bit 128) diagnostics.
- Work Control quick zone column (`workControlZoneColumn`, default **on**, older configs migrate to on; explicit off preserved; top-bar toggle and General checkbox): per-pawn swatch/label cell, drag-paint across rows with sound and ghost, plain click opens `Dialog_ZonePicker` (`Unrestricted` + Home/player allowed areas only; search, no default selection, hover preview), header `Apply to all`. Other pickers (`WorkTypeComboWindow`, `Dialog_SkillFilter`, `Dialog_PawnPicker`, `Dialog_AnchorSearch`, `Dialog_EquipmentInventoryPicker`, `Dialog_SafeZoneCandidatePicker`, presets) use the shared content-capped draggable non-resizable standard (`UiPresetDialog` metrics, 10 rows then scroll, no default selection, zebra/hover rows).
- Equipment sets, neutral editor, metadata, mannequin preview, source icons, primary/inventory editing and WorkType palette assignment.
- Pawn Equipment workspace: compact header, Cells, Addable, Weapons, Inventory, actual-worn Summary and Sets; Required inventory persists per-pawn order and groups; empty inventory groups auto-delete via Core rules.
- Equipment execution uses vanilla `Wear`/`Equip`/`TakeInventory` jobs with reservations; pre-work allowlist/priority hook, interruption cancel, anchor search and inventory cleanup are implemented (runtime validation pending).
- Shared drag model (`UiDragState`/`UiDragGhost`/`UiDragCardLayout`), bold module titles, and General/Rules settings grouped in collapsible sections.

## Pawn workspace contract

- **Cells**: editor layer groups; actual worn icon; `P` planned-only; `L` forced/locked.
- **Addable**: map apparel and primary weapons; no material selector.
- **Weapons**: current primary; right-click move/drop.
- **Inventory**: Actual and Required views; Required sums active-set demand plus the pawn override, with Dynamic/Fixed modes, generic add and +/- controls.
- **Summary**: actual worn apparel; best armor per body group, compact source icons, no weight row.
- **Sets**: assigned sets only, all WorkType sets, `Active` marker, zebra, searchable `+`, drag/right-click.

## Runtime validation required

Automated tests cover pure Core/profile rules and UI layout math. They do not execute Harmony, RimWorld jobs or Unity UI.

Pending in-game checks:

- safe-zone assignment, draft restore/undraft reactivation, calm restore, threat gating and Diagnostics logging;
- linked maps editing/shared propagation, unlink isolation, scope picker actions/resets, switch rows and legacy-free saves (the module no longer accepts legacy saves);
- Details Clipboard copy/paste and whole-pawn `Reset overrides`; `Dialog_SafeZoneScopePicker`, `Dialog_SafeZoneCandidatePicker`, `Dialog_ZonePicker`, `Dialog_ZoneManagerApplyAllNormalZone` and remaining pickers;
- the Zone Manager designator/delete/rename/color flows, follow-map-view camera jump, dynamic safe-zone header widths (bold-measured titles in Zone Manager, Details Zone, Focus, Priorities, Schedule hours);
- planned vs worn vs forced cell rendering, lock/unlock, equip/cancel jobs, removal destination and inventory transfer;
- equipment/Work Control drag interactions and scrolling.

## Documentation

- Map: `docs/README.md`.
- Current workspace: `docs/how-to/use-pawn-equipment-tab.md`.
- Work Panel: `docs/reference/work-panel.md`.
- Zones and safe zones: `docs/reference/schedule-focus.md` (Zone Manager and safe-zone sections); workflow in `docs/how-to/schedule-focus.md`.
- Drag model: `docs/explanation/equipment-drag-model.md`.
- Vanilla API boundaries: `docs/reference/equipment-vanilla-api.md`.
- Simplification plan: `docs/explanation/equipment-technical-debt.md`.
- Runtime checklist: `docs/how-to/validate-equipment-runtime.md`.
- Post-work and cleanup plan: `docs/explanation/post-work-cleanup-plan.md`.

## Known limitations

- Actual inventory drag was removed as dead session-only code; Required inventory order is persisted in `PawnWorkOrder.inventoryOrder`.
- Empty cells are not lockable; locking applies to equipment.
- Identical-copy grouping and cross-pawn reservation display are not implemented.
- Ad-hoc drag remains only in the Work Control resize grip (a handle, not a reorder); scrollbars are excluded by design.
- UI layout and jobs still need runtime verification.
- Inventory cleanup runs on Equip Now and autonomous Equip Now: PUAH is auto-detected and unload is delegated to it; without PUAH, a grouped clean-inventory job walks to the destination and drops items. Post-work/PendingWorkRestore and session-end trim remain pending.
- B11 inventory/require editor depends on post-work and cleanup, so it comes after them.
- The project is not safe for a main save; use a throwaway colony.
