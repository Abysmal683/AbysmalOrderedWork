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
- T1 | S1-S4 | UI unification + zone management actions + bulk apply + safe delete + tests. Pending.

## Log
L1. User: unify zones to save space; aligned look, not two separate screens; each map zone has its own config and safe delete; manage zones and assign directly; evaluate changing zone for all pawns equally in a map.
L2. Decisions: single tab with 2 aligned panels; bulk = apply-to-all button; safe delete = confirm with reassign.
L3. Zone now lives inside the Schedule tab mosaic as its third module (Schedule hours, Priority/Focus, Zone; separate Zone tab removed in commit 8917264). The 2-panel unification (management left, assignment right) and T1 remain pending.

## Design (decisions L4)

### Current state (research)
- Zone module lives inside Schedule mosaic (`Dialog_WorkControlDetails.Zone.cs`, 232 lines). Per-pawn only: `PawnWorkOrder.zones` -> `PawnZoneBinding {mapUniqueId, areaId, areaUniqueId, areaLabel, unrestricted, source}` (PolicyModels.cs:68, normalized :271). Resolve by `area.ID` / `GetUniqueLoadID()`; only `Area_Allowed || Area_Home` listed; `Manage zones` opens vanilla `Dialog_ManageAreas`; missing area warning keeps binding; assignment writes `pawn.playerSettings.AreaRestrictionInPawnCurrentMap` only when selected pawn is on that map; no bulk path; no background resolver applying stored bindings on map change.

### Phase 1 design (this task)
- Inside Zone mosaic module: two aligned compact panels.
  - LEFT «Map zones»: map selector + search box + zone list rows (swatch, label, ellipsis/tooltip, used-by count) with hover/selected; actions: create zone (allowed area), rename, safe delete; uses map.areaManager where possible, fallback to vanilla manager if an API is unavailable.
  - RIGHT «Assignment»: selected pawn current zone for the map; assign zone directly (click row/zone picker), Unrestricted; button "Apply to all pawns in map" (bulk one-shot); missing-area warning preserved.
- Safe delete: confirmation lists affected pawns (from all PawnWorkOrder zone bindings on that map + current pawns using area), allows reassigning them to Unrestricted or another zone before deleting; removing area clears/reassigns bindings safely (no dangling bindings left pointing to the deleted area; label fallback still tolerated for external deletions).
- Keep PawnZoneBinding model intact/backward compatible; migrations additive only.
- Apply stored zone bindings for pawns when map changes/spawn later if cheap in Phase 1 (only assignment UI required; background apply deferred to Phase 2 service).
