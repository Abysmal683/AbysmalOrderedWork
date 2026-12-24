# Inventory editor: object/alternative lists

## Status

Superseded / implemented by `inventory-groups-reform.md` — `InventoryGroup`/`InventoryAlternative`/OR group demand/claimed duplicates/execution selection exist; keep history; no separate T1–T6 work.
Audited 2026-12-24 (current suite 370, build/localization clean): superseded/implemented by inventory-groups-reform; do not implement separately.

## Specs

S1. The inventory editor and Required inventory system should accept lists of objects/alternatives (not just a single def), to cover cases like food, medicine, and general equipment.

S2. Each inventory target can specify multiple candidate defs with priorities, similar to CellAlternative for apparel cells.

S3. The Required view should show aggregate demand per tag, not per single def.

S4. Execution should pick the best available candidate from the list (by priority, then availability).

S5. Preserve existing Dynamic/Fixed retention modes and per-pawn overrides.

## Tasks

T1. Document current inventory data model (InventoryTarget, EquipmentEntry, Required view). Route: inline.
T2. Extend InventoryTarget with alternative candidate list (like CellAlternative). Route: writer (multi-file).
T3. Update EquipmentStockService to query candidates. Route: inline.
T4. Update Inventory views (Actual/Expected) to show alternatives. Route: inline.
T5. Update execution (EquipmentExecutionService.Inventory) to pick best candidate. Route: inline.
T6. Tests + verify.ps1 + sync DLL. Route: inline.

## Log

L1. User requested: inventory editor and require should accept lists of objects/alternatives (food, medicine, general equipment).
