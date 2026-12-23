---
title: Equipment — flows
owner: nightmare123487
sources:
  - Source/Services/EquipmentExecutionService.cs
  - Source/Services/EquipmentPreWorkService.cs
  - Source/Services/InventoryCleanupService.cs
  - Source/Services/EquipmentJobScheduler.cs
verified: 9ba4402
status: draft
---

# Equipment — flows

## Flow: Equip Now

1. User triggers Equip Now (pawn workspace or editor).
2. `EquipmentExecutionService` plans apparel/primary/inventory roles.
3. Vanilla Wear/Equip jobs (or container take/equip jobs) are issued for every assigned role.
4. `InventoryCleanupService` keeps plan-required defs and drops surplus inventory locally at the pawn (PUAH mark/handoff when installed; no storage destinations).

## Flow: Pre-work dress

1. Before a work giver runs, `EquipmentPreWorkService` checks the pawn's equipment set.
2. If dress is needed, issues dress jobs; skips emergency givers; appends one minimal local-drop cleanup job only on a different work session or carried surplus.
3. Tracks progress via `EquipmentDressTracker`.

## Flow: Post-work restore

1. Work end records `PendingWorkRestore` (ended WorkType, map/session, anchor, origin, 300-tick grace).
2. The autonomy pass restores the normal plan after grace in a safe idle state with vanilla drops and the session anchor/origin as search fallbacks.
3. Session-end cleanup trims required surplus to target and drops leftovers locally.

## Failure paths

- Reservation conflicts are guarded in `EquipmentExecutionService`.
- Optional compat: Pick Up And Haul, Simple Sidearms (see `docs/reference/equipment-vanilla-api.md`).

## Open questions

- TBD: sequence diagrams per flow.
