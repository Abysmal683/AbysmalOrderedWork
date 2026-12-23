---
title: Equipment — data
owner: nightmare123487
sources:
  - Source/Services/Equipment*.cs
  - Source/OrderedWork.Core/Equipment*.cs
verified: 9ba4402
status: draft
---

# Equipment — data

## Entities

- **EquipmentSet** — named selection of apparel + primary weapon + inventory items; stored per pawn/WorkType.
- **EquipmentSetStore** — persistence of sets to profile JSON.
- **DressingAnchor** — map-scoped radius/WorkType search reference (DressingAnchorService); anchors are never cleanup or storage destinations.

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
| `InventoryCleanupService` | Keeps plan-required defs (`InventoryCleanupRules.RequiredDefs`) and drops surplus inventory locally at the pawn (PUAH mark/handoff when installed); no storage destinations. |

## Storage

Profile JSON under `WorkConfigPaths`. See `docs/reference/save-and-config.md` and `docs/reference/equipment-settings.md`.

## Open questions

- TBD: exact fields of `EquipmentSet` (inspect `Source/OrderedWork.Core`).
