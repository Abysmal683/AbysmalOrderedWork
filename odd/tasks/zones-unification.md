# Zones unification (map zone management + assignment in one surface)

## Specs
S1. Unify zones in ONE compact tab with two aligned panels: left = map zones management (search, create, rename, safe delete), right = selected pawn assignment + bulk actions. Single surface, aligned visual style (UiSpacing/UiBorder/UiCard, hover/selected, search field), no separate screens for zone management vs assignment.
S2. Bulk: button "Apply to all pawns in map" (one-shot) assigns the selected zone to every pawn of that map.
S3. Safe delete: delete a zone (area) from the panel with a confirmation listing affected pawns and allowing reassigning them to Unrestricted or another zone before deleting; orphan bindings cleaned.
S4. Preserve zone data model: per-pawn PawnZoneBinding (mapUniqueId/areaId/areaUniqueId/areaLabel/unrestricted/source), resolve by area ID/uniqueLoadID with label fallback; area create/delete integration with map.areaManager.

## Decisions (from user)
- Layout: one tab with two aligned panels (left management, right assignment + batch).
- Bulk: one-shot "Apply to all pawns in map" button (no map default zone for now).
- Safe delete: confirmation dialog listing affected pawns with reassign (Unrestricted or another zone) before delete.

## Tasks
- T1 | S1-S4 | UI unification + zone management actions + bulk apply + safe delete + tests. Done (commit `a61f614`); Phase 2 safe zone assignment remains a separate design proposal in `odd/tasks/safe-zone-assigner.md`.
- T2 | Round 27 S1-S4 | Phase A: dedicated `Dialog_ZoneManager` window, global `ZoneDefinition` store with logical keys resolved per map, additive `PawnZoneBinding.zoneKey`, pawn-only Details Zone module, bold module titles. Done (commit `e71c2cb`; suite 213, +3 pure tests `TestZoneDefinitionKeyAndColor`, `TestZoneDefinitionResolution`, `TestZoneKeyMatching`). T1's two-panel layout (Map zones | Assignment) is superseded by T2.

## Log
L1. User: unify zones to save space; aligned look, not two separate screens; each map zone has its own config and safe delete; manage zones and assign directly; evaluate changing zone for all pawns equally in a map.
L2. Decisions: single tab with 2 aligned panels; bulk = apply-to-all button; safe delete = confirm with reassign.
L3. Zone now lives inside the Schedule tab mosaic as its third module (Schedule hours, Priority/Focus, Zone; separate Zone tab removed in commit 8917264). The 2-panel unification (management left, assignment right) and T1 remain pending.
L4. Phase 1 done (commit `a61f614`, suite 210): Zone module inside the Schedule tab is two aligned panels — LEFT `Map zones` (map selector, search, swatch/label ellipsis/tooltip/used-by count rows, hover/selected; `New` allowed-zone creation with unique label, `Rename`, safe `Delete`) and RIGHT `Assignment` (selected pawn current zone selector, `Unrestricted`, one-shot `Apply to all pawns in map`, missing-area warning). Safe-delete modal (`Dialog_ZoneDeleteConfirm`) lists affected pawns and reassigns them to `Unrestricted` or another zone before `Area.Delete`; bindings/live restrictions are cleared or reassigned with no dangling references. New `Source/OrderedWork.Core/ZonePolicyRules.cs` and `Source/Services/ZoneAssignmentService.cs` (`TryMakeNewAllowed`/`CanMakeNewAllowed`/`SetLabel`, `Area.Delete` only after reassign); old Manage zones keys/tooltip removed; 7 new pure Zone tests (`TestZoneTargetMatching`, `TestZoneBindingUpsert`, `TestZoneBindingResolution`, `TestZoneBulkAssignment`, `TestZoneUsageCounts`, `TestZoneAffectedPawns`, `TestZoneDeleteReassignment`) bring the suite to 210. Phase 2 safe zone assigner remains design-only in `odd/tasks/safe-zone-assigner.md`.
L5. Round 27 (Phase A) done (commit `e71c2cb`, suite 213): dedicated `Dialog_ZoneManager` window (`Source/UI/Dialogs/Dialog_ZoneManager.cs`) opened by the Work Control top-bar `Zones` button next to `Equipment` and by the fourth `Zones` action button in the Details Equipment tab; map selector, search box whose text doubles as the new-zone name (`New` enabled only with no exact match), searchable zone list (swatch, label, used-by count, hover/selected; selecting never assigns a pawn), inline rename, 8-color palette (`ZonePolicyRules.ColorPalette`), safe delete (`Dialog_ZoneDeleteConfirm` + `DeleteAreaSafe`, definition deleted when unused on any map), `Expand`/`Reduce` via vanilla `Designator_AreaAllowedExpand`/`Designator_AreaAllowedClear` with `Designator_AreaAllowed.selectedArea`, and `Invert` via `Area_Allowed.Invert()`. Global `ZoneDefinition` (key/label/color) persisted per key under `Config/OrderedWork/zones/*.json` (`ZoneDefinitionStore`, `AtomicJsonRecordStore`, 250-tick cache) and resolved per map to `Area_Allowed` (`ZoneAssignmentService.ResolveZoneArea`); `PawnZoneBinding.zoneKey` additive. Details Zone tab is pawn-only (map selector, zone selector with right-click clear restriction and no `Unrestricted` button, `Apply to all pawns in map`, missing-area warning). `WorkPanel.DrawBoldRowText` applied to Schedule and Equipment/Apparel module titles. Safe zone assigner implemented separately in `odd/tasks/safe-zone-assigner.md` Round 28.

## Design (decisions L4)

### Current state before Phase 1 (research, historical)
- Zone module lives inside Schedule mosaic (`Dialog_WorkControlDetails.Zone.cs`, 232 lines). Per-pawn only: `PawnWorkOrder.zones` -> `PawnZoneBinding {mapUniqueId, areaId, areaUniqueId, areaLabel, unrestricted, source}` (PolicyModels.cs:68, normalized :271). Resolve by `area.ID` / `GetUniqueLoadID()`; only `Area_Allowed || Area_Home` listed; `Manage zones` opens vanilla `Dialog_ManageAreas`; missing area warning keeps binding; assignment writes `pawn.playerSettings.AreaRestrictionInPawnCurrentMap` only when selected pawn is on that map; no bulk path; no background resolver applying stored bindings on map change.

### Phase 1 design (implemented in `a61f614`)
- Inside Zone mosaic module: two aligned compact panels.
  - LEFT «Map zones»: map selector + search box + zone list rows (swatch, label, ellipsis/tooltip, used-by count) with hover/selected; actions: create zone (allowed area), rename, safe delete; uses map.areaManager where possible, fallback to vanilla manager if an API is unavailable.
  - RIGHT «Assignment»: selected pawn current zone for the map; assign zone directly (click row/zone picker), Unrestricted; button "Apply to all pawns in map" (bulk one-shot); missing-area warning preserved.
- Safe delete: confirmation lists affected pawns (from all PawnWorkOrder zone bindings on that map + current pawns using area), allows reassigning them to Unrestricted or another zone before deleting; removing area clears/reassigns bindings safely (no dangling bindings left pointing to the deleted area; label fallback still tolerated for external deletions).
- Keep PawnZoneBinding model intact/backward compatible; migrations additive only.
- Apply stored zone bindings for pawns when map changes/spawn later if cheap in Phase 1 (only assignment UI required; background apply deferred to Phase 2 service).

## Round 27 — Zone Manager (global) + per-pawn override (Phase A)

S1. Dedicated «Zone Manager» window opened from a «Zonas» button next to «Equipo» in Work Control top bar and in the pawn Details tab (like Equipment Editor). Global zone management moves there: map selector, searchable zone list (swatch, label, used-by count, hover/selected), create via text combo (disabled New; combobox search + create when no exact match + transient warnings), rename inline (no "Nombre" label, buttons reaching edges, width ~20% narrower), color change per zone, delete safe with reassignment, expand/shrink/invert via vanilla area designators (panel closes and activates designator). Selecting a zone in the manager does NOT assign it to the current pawn; it shows pawn count.
S2. Zone data uses logical keys with per-map resolution: global `ZoneDefinition` (key/label/color) resolved to the Area_Allowed of each map by key/label; PawnZoneBinding keeps compatibility and adds zoneKey override resolution.
S3. Details Zone tab keeps ONLY pawn-specific data: per-pawn map zone selector (restorable), right-click clear restriction (no "Sin restricción" button), «Apply to all pawns in map» for the selected zone, missing-area warning.
S4. All module titles in Schedule tab and Equipment tab in bold for consistency (like Work tab).

Status: S1-S4 done in `e71c2cb` (suite 213). Safe zone assignment Phase B was implemented in `e666693` and is tracked in `odd/tasks/safe-zone-assigner.md` (Round 28).

## Round 29 — Zone Manager UX refinement + show all map areas

S5. Reduce base window size, rearrange buttons, more internal row spacing/padding (less cramped; rename gets breathing room).
S6. Window is resizable and non-modal/non-focus: keep game interactive (movement + time keys as minimum available: camera pan/zoom and pause/speed controls), remember/resize like other panels, no forced focus steal.
S7. List EVERY area of the current map, not only newly created: existing allowed areas, default zones, Home, etc. Show selected zone's current area existence/size (cell count) with explicit tooltip; state red if the zone/key has no area in this map (tooltip explains), normal otherwise.
S8. Color change: find and use RimWorld color picker UI API (e.g. Widgets.ColorSelector/color picker circle) connected to zone color; activate via both the color button and clicking the color swatch.
S9. Expand/Reduce: do NOT close the window; minimize/collapse it while the vanilla designator works and restore when the action ends; camera zoom in/out must remain available. Invert: does not close/hide; refresh area data.

## Round 30 — Quick zones column in Work Control

Decision: hidden-by-default per-pawn zone column in Work Control with persistent toggle in the top bar; per-pawn cell opens a zone selector (current map areas incl. Unrestricted, like vanilla) assigning one-by-one; column header has a single selector button "Apply to all" that picks a zone and assigns it to all colonists of the current map. Toggle persisted in mod settings (default off).

S10. Column hidden by default; toggle button in Work Control top bar persisted; column header + per-pawn cells aligned with rows, no drag/click conflicts.
S11. Cell: color swatch + label ellipsis + tooltip; click opens FloatMenu (Unrestricted + assignable areas of the pawn's current map); writes zone binding + live restriction via ZoneAssignmentService.
S12. Header: selector button with FloatMenu (Unrestricted + zones) → applies chosen zone to all colonists of the current map via existing bulk semantics; refresh bindings.
