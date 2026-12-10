---
title: Work Control — states
owner: nightmare123487
sources:
  - Source/Services/WorkOrderService.cs
verified: 5019f43
status: current
---

# Work Control — states

Per-pawn work orders are applied transiently (`IsApplying` guards the vanilla hook). Spawn-time writes are suppressed for 120 ticks (`PostSpawnCaptureSuppressionTicks`). No persistent per-pawn state machine beyond the profile; pending work control changes apply on next tick.

State diagram: TBD.

## State diagram

```mermaid
stateDiagram-v2
  [*] --> Stored
  Stored --> Applied: WorkOrderService.Apply
  Applied --> Stored: save/load
  Applied --> Recommended: new pawn
  Recommended --> Applied: recommendation accepted
```
