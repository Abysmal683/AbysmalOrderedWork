---
title: Equipment — states
owner: nightmare123487
sources:
  - Source/Services/EquipmentExecutionService.cs
  - Source/Services/EquipmentPreWorkService.cs
  - Source/Services/InventoryCleanupService.cs
verified: 9ba4402
status: draft
---

# Equipment — states

## Equipment execution lifecycle

1. **Idle** — pawn has no pending equipment action.
2. **Pre-work dress** — `EquipmentPreWorkService` dresses pawn before work; skips emergency givers.
3. **Equip Now** — `EquipmentExecutionService` runs vanilla Wear/Equip jobs for every assigned role.
4. **Cleanup** — `InventoryCleanupService` releases non-required inventory (to stockpiles, mannequins, bookcases).
5. **Done** — pawn equipped; tracking cleared.

## Guards

- Reservation release is guarded (`EquipmentExecutionService`); cleanup destinations logged for diagnostics.
- Post-work restore and session-end cleanup are pending (see open questions in README).

## Open questions

- TBD: full state diagram with transitions and triggers.

## State diagram

```mermaid
stateDiagram-v2
  [*] --> Idle
  Idle --> PreWorkDress: work giver starts
  PreWorkDress --> EquipNow: dress needed
  PreWorkDress --> Done: no dress needed
  EquipNow --> Cleanup: equip complete
  Cleanup --> Done: cleanup complete
  Done --> Idle
```
