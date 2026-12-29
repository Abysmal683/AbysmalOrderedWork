---
title: Work Control — data
owner: Abysmal683
sources:
  - Source/Services/WorkOrderService.cs
  - Source/Services/WorkGiverOrderService.cs
  - Source/Services/HiddenWorkTypeService.cs
  - Source/Config/WorkConfigModels.cs
verified: 9ba4402
status: current
---

# Work Control — data

## Entities

- **WorkTypeDef / WorkGiverDef**: RimWorld definitions; Abysmal Ordered Work reorders them, never deletes them.
- **WorkConfigProfile**: active profile JSON holding WorkType order, WorkGiver order, split/merge rules, and per-pawn overrides (`WorkConfigModels`).
- **Per-pawn work orders**: dense ranks written into `Pawn_WorkSettings.priorities` by `WorkOrderService` (ranks above 4 survive via private-field access; fallback to `SetPriority`).

## Services

| Service | Responsibility |
|---|---|
| `WorkOrderService` | Read/write per-pawn work orders; applies dense ranks; tick-scoped caches. |
| `WorkGiverOrderService` | Per-pawn WorkGiver order overrides; global profile order with vanilla fallback. |
| `HiddenWorkTypeService` | Hides WorkTypes by profile policy. |
| `HourFocusService` | Hourly focus overlay (see `docs/explanation/schedule-focus.md`). |

## Storage

Profile JSON under paths resolved by `WorkConfigPaths` (`Source/Config/`). See `docs/reference/save-and-config.md`.
