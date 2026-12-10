---
title: Equipment — data
owner: nightmare123487
sources:
  - Source/Services/Equipment*.cs
  - Source/OrderedWork.Core/Equipment*.cs
verified: db7006b
status: draft
---

# Equipment — data

## Entities

- **EquipmentSet** — named selection of apparel + primary weapon + inventory items; stored per pawn/WorkType.
- **EquipmentSetStore** — persistence of sets to profile JSON.
- **DressingAnchor** — map-scoped storage reference for search (DressingAnchorService).
- **CleanupDestination** — where released inventory goes (stockpile zones, mannequins, bookcases).

## Data dictionary (key types)

| Type | Meaning |
|---|---|
| `EquipmentSet` | A named equipment configuration. |
| `EquipmentExecutionService` | Orchestrates vanilla Wear/Equip jobs. |
| `EquipmentPreWorkService` | Dresses pawn before work; skips emergency givers. |
| `InventoryCleanupService` | Releases non-required inventory on Equip Now / autonomous. |

## Storage

Profile JSON under `WorkConfigPaths`. See `docs/reference/save-and-config.md` and `docs/reference/equipment-settings.md`.

## Open questions

- TBD: exact fields of `EquipmentSet` (inspect `Source/OrderedWork.Core`).
