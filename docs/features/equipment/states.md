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
2. **Pre-work dress** — `EquipmentPreWorkService` dresses pawn before work using the job's `WorkDestination` reference; skips emergency givers; defers while any equipment plan job is pending (one plan per tick cycle); minimal local release only on a different work session or carried surplus.
3. **Equip Now** — `EquipmentExecutionService` runs vanilla Wear/Equip jobs (or container take/equip) for every assigned role; automatic primary follows the 3-state `equipmentPrimaryMode`.
4. **Cleanup** — `InventoryCleanupService` keeps plan-required defs and drops surplus inventory locally at the optional anchor station drop cell or the pawn cell (PUAH mark/handoff when installed); no storage destinations.
5. **Done** — pawn equipped; tracking cleared.
6. **Post-work restore** — `PendingWorkRestore` restores the normal plan after grace in a safe idle state, then trims and drops surplus locally.

## Guards

- Reservation release is guarded (`EquipmentExecutionService`); cleanup logs item counts and mode for diagnostics.
- Sleeping, downed, drafted, mental and short-need states block post-work mutation (see `docs/explanation/post-work-cleanup-plan.md`).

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
  Idle --> PostWorkRestore: pending restore after grace
  PostWorkRestore --> Cleanup
  Cleanup --> Idle
```
