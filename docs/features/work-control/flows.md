---
title: Work Control — flows
owner: nightmare123487
sources:
  - Source/Services/WorkOrderService.cs
  - Source/Services/WorkGiverOrderService.cs
verified: 9ba4402
status: current
---

# Work Control — flows

- **Apply work order**: user edits in editor → `WorkOrderService.Apply` writes dense ranks → `IsApplying` prevents re-entrancy.
- **Load profile**: `WorkConfigStore.LoadCachedActive` → `WorkGiverOrderService.GetGlobalOrder` falls back to vanilla when profile has no entry.

Sequence diagrams: TBD.
