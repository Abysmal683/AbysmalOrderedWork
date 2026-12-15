---
title: Equipment — flows
owner: nightmare123487
sources:
  - Source/Services/EquipmentExecutionService.cs
  - Source/Services/EquipmentPreWorkService.cs
  - Source/Services/InventoryCleanupService.cs
  - Source/Services/EquipmentJobScheduler.cs
verified: 4cfc2b8
status: draft
---

# Equipment — flows

## Flow: Equip Now

1. User triggers Equip Now (pawn workspace or editor).
2. `EquipmentExecutionService` plans apparel/primary/inventory roles.
3. Vanilla Wear/Equip jobs are issued for every assigned role.
4. On completion, `InventoryCleanupService` releases non-required inventory to cleanup destinations (stockpiles, mannequins, bookcases).

## Flow: Pre-work dress

1. Before a work giver runs, `EquipmentPreWorkService` checks the pawn's equipment set.
2. If dress is needed, issues dress jobs; skips emergency givers.
3. Tracks progress via `EquipmentDressTracker`.

## Flow: Cleanup destination resolution

1. `InventoryCleanupService` enumerates candidate destinations.
2. Includes stockpile zones and, when available, mannequins/bookcases.
3. Releases items; logs destinations for diagnostics.

## Failure paths

- Reservation conflicts are guarded in `EquipmentExecutionService`.
- Optional compat: Pick Up And Haul, Simple Sidearms (see `docs/reference/equipment-vanilla-api.md`).

## Open questions

- TBD: sequence diagrams per flow.
