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
