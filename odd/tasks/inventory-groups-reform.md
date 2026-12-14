# Inventory groups: alternatives + hand mark (reform of primary/inventory)

## Specs

S1. Inventory is a list of groups. Each group has: an id, a target count, a list of alternative defs (priority-ordered OR list), and an `EquipInHand` mark. A group satisfies its count from the best available alternative(s).

S2. Weapons are indicated from inventory; equipping in hand is a bool/mini mark on the group (`EquipInHand`), unique: at most one group can be marked; toggling it on another clears the previous. The mark is easy to move/remove.

S3. Each inventory cell can hold a local list (OR) of elements with a count: e.g. one group for the best medicines instead of several individual entries; same for a weapon group.

S4. Duplicate control: a def may appear in only one group. Normalize deterministically (highest-priority/first group keeps it, others drop) and prevent adding an already-used def in the picker; surface a message.

S5. Backwards compatibility: EquipmentSet schema v2 -> v3 migration: each old `InventoryTarget {DefName, Expected}` becomes a single-alternative group; old `PrimaryEquipmentAlternatives` becomes a group with `EquipInHand = true`. Existing saves/JSON load without loss.

S6. Execution and Required view use group demand: demand = Count; available = sum(carried+equipped) over alternatives; missing = max(0, Count - available); execution picks the best available alternative by priority.

S7. Old primary/inventory drag and layout are replaced by the group UI; do not fix the old drag.

## Tasks (phased)

T1. Document current model (`InventoryTarget`, `PrimaryEquipmentAlternatives`, `EquipmentInventoryOrder`, `PawnWorkOrder.inventoryOrder`) and consumers.
T2. Core model: `InventoryGroup` + `InventoryAlternative`; schema v3 migration + normalization + duplicate rule; Core tests.
T3. Services: EquipmentStockService, EquipmentCandidateSelector, EquipmentInventoryPlanner, EquipmentPlanBuilder, EquipmentExecutionService.Inventory, EquipmentPreWorkService.
T4. UI: Inventory group cards (count, alternatives list, picker with duplicate guard, hand mark), Required/Actual aggregate per group.
T5. Execution/tests; verify.ps1; sync DLL; update docs/localization.

## Log

L1. User: weapons indicated from inventory with a bool/mini mark to equip in hand (unique, easy to move/remove); inventory has per-cell local list of X elements as OR (e.g. best medicines in a group); same element in two groups is an exception that must be controlled strictly.
