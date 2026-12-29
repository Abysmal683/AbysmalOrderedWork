---
title: Equipment — data
owner: Abysmal683
sources:
  - Source/Services/Equipment*.cs
  - Source/AbysmalOrderedWork.Core/Equipment*.cs
verified: 9ba4402
status: draft
---

# Equipment — data

## Entities

- **EquipmentSet** — named selection of apparel + primary weapon + inventory items; stored per pawn/WorkType.
- **EquipmentSetStore** — persistence of sets to profile JSON.
- **DressingAnchor** — map-scoped radius/WorkType station for search and fast local release (DressingAnchorService); anchors are never storage destinations.
- **PendingWorkRestore** — persisted post-work session (ended WorkType, session map id, session identity, optional anchor/origin, grace) in `PawnWorkOrder` (policy schema 10).
- **PrimaryControlMode** — 3-state automatic primary/tool mode (`Off`=0, `Secondary`=1, `Primary`=2) scribed as `equipmentPrimaryMode`.

## EquipmentSet fields

| Field | Type | Meaning |
|---|---|---|
| `Id` | string | GUID identity |
| `Name` | string | set name |
| `ModifiedUtc` | string | last modified |
| `SchemaVersion` | int | current 3 |
| `Role` | EquipmentSetRole | Mandatory/Emergency/Principal/WorkType |
| `Order` | int | ordering |
| `WorkTypeDefName` | string? | WorkType key for WorkType sets |
| `Cells` | List<CellRule> | apparel cell rules |
| `InventoryGroups` | List<InventoryGroup> | inventory OR groups: Id, Count, EquipInHand, Alternatives (DefName, Priority); a hand group is a group with EquipInHand=true |
| `ExecutionOrder` | List<EquipmentEntry> | execution order |

## Data dictionary (key types)

| Type | Meaning |
|---|---|
| `EquipmentSet` | A named equipment configuration. |
| `EquipmentExecutionService` | Orchestrates vanilla Wear/Equip jobs. |
| `EquipmentPreWorkService` | Dresses pawn before work; skips emergency givers. |
| `InventoryCleanupService` | Keeps plan-required defs (`InventoryCleanupRules.RequiredDefs`) and drops surplus inventory locally at the optional anchor station drop cell or the pawn cell (PUAH mark/handoff when installed); no storage destinations. |
| `EquipmentDressTracker` | Single truth for one plan per tick cycle: pending plan jobs, pending-as-worn, no-op signature backoff and pending container-take inventory cards. |
| `EquipmentRouteRules` | Pure route-cell rule for container travel jobs (take from container, vanilla Wear from an outfit stand/apparel source). |

## Storage

Profile JSON under `WorkConfigPaths`. See `docs/reference/save-and-config.md` and `docs/reference/equipment-settings.md`.

## Open questions

- TBD: exact fields of `EquipmentSet` (inspect `Source/AbysmalOrderedWork.Core`).
