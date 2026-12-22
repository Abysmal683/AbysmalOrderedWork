# Ordered Work — Current Status

Version: `0.3.0-alpha.339` — Last updated: **2026-12-22**
Automated state: build **0 warnings / 0 errors**, tests **288/288**, localization **0 errors / 0 warnings**.

## Implemented

- Profile-backed WorkType and WorkGiver ordering, split/merge/order editing, hidden WorkTypes and reference restore.
- Per-pawn Work Control with selection, filters, drag/drop, recommendations and active-WorkType indication.
- Schedule presets, hourly focus overlays and zone policy; the Details tabs are Work / Schedule / Equipment and the Schedule tab is a mosaic of Schedule hours, Priority/Focus and Zone modules (the separate Zone tab is removed).
- **Zone Manager (linked maps model, Round 47)**: one per-save shared safe-zone config (`safeZoneNames` max 5 + `safeZoneDefaultEnabled`, independent of any map) and optional per-map `safeZoneMapOverrides`. Every map is linked by default (uses shared config; linked edits change shared for all linked maps); any map can be unlinked (copies shared list + enabled default; edits stay isolated). The map row has a 16 px `UiMiniCheck` next to the map selector (checked linked / unchecked unique) and the unified scope control shows `Shared` or `Unique for this map`; clicking opens `Dialog_SafeZoneScopePicker` with only the link/override toggle and two-phase resets (`Reset everything`, `Reset all pawn overrides`, `Reset pawn overrides on this map`, `Reset all map overrides`), disabled when the layer has nothing to reset. There is no source-map selector/fallback/warning or source-heir list; `safeZoneSourceMapUniqueId` is retired (scribed for load only, read once for normal-zone migration then cleared).
- **Zone Manager window**: resizable, draggable, non-modal 560x540 panel (min 460x420) opened from the top-bar Zones button next to Equipment and the Equipment tab Zones button. Left panel order is map row (map selector + link check + session-only default-OFF `Follow map view` switch via `SafeZoneRules.ShouldFollowMapView`/`CameraJumper.TryJump`), search + `New` (empty text creates next free `Area N`), six zone actions above the list, then the live searchable list of the current map's Home and player allowed areas only (technical vanilla areas excluded and never assignable; live area colors; same name allowed on different maps; red border only for an existing zero-cell area), then bottom Safe zones section. Inline rename focus/Enter consume, zone-list deselect (click selected row again / empty area / Esc), right-click row menu with actions plus make/remove safe zone and assign to all, double-click safe-zone toggle, selected/hover cell preview, vanilla color picker writing live `area.Color`, safe delete with affected-pawn reassignment, and expand/reduce via vanilla AreaAllowed/AreaHome designators (minimized bar while active; Invert stays open). Safe-zone rows are label-only with shared drag-ghost reorder, right-click remove (double-click no longer removes; no hover ×), default/red border by name resolution, and one 22 px header row (`ZoneManagerRects.SafeZoneHeaderSlots`) dynamically allocating measured title and scope-control widths (bold title measured with `WorkPanel.MeasureBoldWidth` since Round 45; control measured with `WorkPanel.MeasureRowWidth`), `Add (n/5)` over `Dialog_SafeZoneCandidatePicker` (two-line rows, wrapped map tooltip) and `Safe zones: On/Off` switch.
- **Pawn Details Zone module (linked model, Round 47)**: left Zone column has bold `Zone` title, map selector with a normal-zone link mini check (`UiMiniCheck` toggling the map's override for the pawn), state selector `Linked: {0}` / `Unique for this map: {0}` / live label, click menu assign/Unrestricted/`Link to shared zone`, right-click relink on an override, `Clipboard` copy/paste of the pawn's full config (shared normal-zone assignment + per-map normal-zone overrides + per-map own safe lists with enabled overrides + legacy enable override, keeping `safeZoneRestore` and applying effective normal zone live) and two-phase `Reset overrides` (disabled when `PawnHasOverrides` is false). Right Safe zones column has the bold header only, scope control `Inheriting` or `Own` (opens `Dialog_PawnZoneScopePicker` for the per-map override toggle and two-phase map-scoped pawn reset), Inherit shows the effective list read-only, Own shows the enable switch and editable own list (`Add (n/5)` / drag / right-click remove); when Own, scope, enable and reset buttons share one row and resets are disabled when nothing can reset; no read-only `Inherited: On/Off` card and no `Open Zone Manager` button. Pawn normal zones: one per-pawn shared assignment (`hasSharedNormalZone`/`sharedNormalZoneUnrestricted`/`sharedNormalZoneArea`, policy schema 8) inherited by linked maps plus per-map overrides (`zones` holds overrides only, explicit Unrestricted included); migration derives shared from the previous principal map binding (or first/loaded binding) and keeps differing overrides.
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
- linked maps editing/shared propagation, unlink isolation, map link checks in Zone Manager and Details, scope picker actions/resets, and normal-zone shared/override switching plus migration from legacy saves;
- Details Clipboard copy/paste and both reset buttons; `Dialog_SafeZoneScopePicker`, `Dialog_PawnZoneScopePicker`, `Dialog_SafeZoneCandidatePicker`, `Dialog_ZonePicker` and remaining pickers;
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
