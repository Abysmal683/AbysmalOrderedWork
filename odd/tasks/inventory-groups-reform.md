# Inventory groups: alternatives + hand mark (reform of primary/inventory)

## Specs

S1. Inventory is a list of groups. Each group: stable Id, Count (group total), EquipInHand mark, Alternatives (priority-ordered local OR list of defs).

S2. OR semantics: Count is satisfied by any combination of the group's alternatives. demand = Count; available = sum(carried+equipped) over alternatives; missing = max(0, Count - available). Execution picks the best available alternative by local priority.

S3. Local priority = first to pick / first to drop. Even when a group is complete, the colonist may swap a secondary alternative for a better one (upgrade), dropping the worse.

S4. Hand mark: a group marked EquipInHand is a hand-weapon list. The list must be homogeneous: every alternative must be hand-equippable; adding a non-equippable def clears/forbids the hand mark. At most one hand group exists.

S5. Duplicate control (aggressive in editor): a def belongs to one group only; the counter is shared per group list (e.g. 10 of [x or y or z], not 10 x + 5 y). Addable filters/reduces options by availability/eligibility like primary and clothes do.

S6. Addable list gets at least 3 general filter categories: Primary, Clothes/Equipment, Others (defs expose these; consumables are not split further since organic identification is unknown).

S7. Inventory groups remain drag-reorderable: the global list order defines which list fills first.

S8. Migration: aggressive and destructive-first. Prioritize destructive changes when they enable better quality of life; do not inherit legacy to avoid failure. The project is not published; do not preserve old inventory data. Replace the model directly; manual adjustment on load is acceptable. Preserve only when the change is not the right moment.

S9. Execution and Required view use group demand; duplicate defs are normalized/rejected deterministically.

## Impact (systems to change)

- Core model: `Source/OrderedWork.Core/EquipmentModels.cs` (replace `InventoryTarget` with `InventoryGroup`; replace `PrimaryEquipmentAlternatives`; `InventoryPlanEntry` shape).
- Core logic: `EquipmentResolver.cs`, `EquipmentResolver.Overrides.cs`, `EquipmentSetEditing.cs`, `EquipmentTagAnalysis.cs`, `EquipmentInventoryOrder.cs`, `EquipmentWeightCalculator.cs`.
- Services: `EquipmentPlanBuilder`, `EquipmentPrimaryPlanner`, `EquipmentInventoryPlanner`, `InventoryCleanupService`, `EquipmentStockService`, `EquipmentCandidateSelector`, `EquipmentExecutionService.Inventory`, `EquipmentPreWorkService`.
- Game data: `PawnWorkOrder.inventoryOrder` / `EquipmentInventoryOrder` (group ids instead of def names).
- UI Equipment editor: `Dialog_EquipmentEditor*.cs` (Inventory, Weapon→group hand mark, Added.Global, Added.Local, Available, Context, cs), `EquipmentEffectivePlan`, `EquipmentSummaryBuilder`.
- UI Pawn workspace: `Dialog_WorkControlDetails.Equipment.Pawn.Inventory.Expected.cs` (and Required/Actual views), Addable views + scanner (filter categories).
- Tests: `Tests/OrderedWork.Tests/Program.cs` (model, OR arithmetic, duplicate guard, hand homogeneity, migration dropped, execution pick).
- Docs/localization: equipment reference docs + keys.

## Tasks (phased)

T1. Document current model and consumers (this impact list).
T2. Core: `InventoryGroup` + `InventoryAlternative`; replace old models; aggressive migration (no old data preserved); normalization + duplicate rule; Core tests.
T3. Services (stock, selector, planner, execution, cleaner, pre-work).
T4. UI: group cards (count, alternatives, picker with duplicate guard, hand mark, drag reorder), Required/Actual aggregate per group, Addable filters (Primary/Clothes/Others).
T5. Execution/tests; verify.ps1; sync DLL; update docs/localization.

## Log

L1. User: weapons indicated from inventory with a bool/mini mark to equip in hand (unique, easy to move/remove); inventory has per-cell local list of X elements as OR; duplicate control strictly.
L2. Decisions: Count = group total; hand list must be homogeneous (all alternatives hand-equippable), unique hand list, non-equippable clears mark; Addable filters Primary/Clothes-Equipment/Others; duplicates aggressive in editor (shared counter per list); local priority first-to-pick/first-to-drop plus upgrade when complete; inventory drag kept (global list order = fill order); migration aggressive (destroy old inventory); project not published.

## Open decisions (need confirmation before T2)

D1. Set schema v2->v3 migration drops old `Inventory` and `PrimaryEquipmentAlternatives` (no conversion). Confirm.
D2. Hand group Count is fixed at 1 (one hand). Confirm.
D3. Group display name: derived from its top-priority alternative (no separate name field) unless a name field is preferred.
D4. ExecutionOrder (`EquipmentEntry`) becomes group-level for inventory/hand entries (one entry per group, best alternative chosen at execution) while apparel cells stay as-is. Confirm.
D5. Pawn per-pawn inventory overrides target the group (groupId + delta) instead of a defName.
D6. Pawn inventory order (`PawnWorkOrder.inventoryOrder`) becomes group ids; old def-name order is dropped on load (destructive).
D7. Cross-set duplicate resolution when multiple sets are active: groups stay set-scoped; at resolution a def satisfies only one group (claimed by group order/priority); other groups use their next alternative. Confirm.
D8. Upgrade-when-complete rule: execution may replace a carried worse alternative with a better available one (same group), keeping demand satisfied.
D9. Addable category rules: Primary = weapon/primary-equippable defs; Clothes/Equipment = apparel; Others = everything else. Confirm the exact predicate.
D10. Pawn workspace "Weapons"/primary module: keep as a view of the hand group or fold into Inventory. Confirm.
D11. EquipmentWeightCalculator: use group Count x weight of the top-priority alternative.
