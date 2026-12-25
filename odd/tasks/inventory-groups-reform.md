# Inventory groups: alternatives + hand mark (reform of primary/inventory)

## Status

Complete — implemented and user-confirmed at runtime (2026-12-24; no issues observed).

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

## Decisions resolved (D1-D11) and refinements

R1 (D1). Schema v2->v3: drop old `Inventory` and `PrimaryEquipmentAlternatives` with no conversion. Destructive.
R2 (D2). Hand group Count may be > 1 (spares), but only ONE item is equipped in hand. Count = total items of the group, including the equipped one.
R3 (D3). No name field. Group header shows the top-priority alternative label plus a small badge with the alternative count (e.g. "A3"); the badge must not cover the count +/- button. Local (group) list drops per-row quantity +/- because the counter lives in the global list row.
R4 (D4). `EquipmentEntry` for inventory/hand is group-level (same as apparel cell): the local list shows groups; internal alternatives are not in the global list.
R5 (D5/D7). Duplicate claim at resolution: in the resolved active group order (the execution/fill order), the first group claims a def and its quantity; any other group that also lists that def has that def deactivated as an alternative (kept, not deleted, shown disabled). If a group loses all alternatives it becomes deactivated (kept, not deleted, skipped). Order of search determines who claims. Applies across sets and per-pawn overrides since the claim is computed on the resolved plan.
R6 (D6). `PawnWorkOrder.inventoryOrder` stores group ids (GUID) instead of def names; old def-name entries no longer match and are dropped on load. Required view order = saved group ids first, then remaining active groups. (Parent decision.)
R7 (D8). Upgrade-when-complete is not continuous; when it runs it may replace an already-carried worse alternative with a better available one from the same group if demand stays satisfied.
R8 (D9). Addable filters: Primary = weapon/primary-equippable; Clothes/Equipment = apparel; Others = everything else.
R9 (D10). Pawn workspace Weapons/primary module stays separate (overview + direct manipulation of what the pawn carries).
R10 (D11). Weight is informational: per group show min / max / average (Count x lightest / heaviest / mean alternative); never blocks; encumbrance capacity makes the final decision.
R11 (S4 hand homogeneity). Hand-group picker only offers hand-equippable defs; toggling the hand mark on a group that contains non-equippable alternatives is blocked (or those alternatives are excluded); at most one hand group.
R12 (visual). Deactivated alternatives / deactivated groups use the disabled treatment (dim text; no border change). No new visual layer.

## Refinements round 2

R13 (duplicates, two systems):
- Editor: Addable is aggressively filtered to avoid duplicating a def in the same set.
- Save/load normalization (`EquipmentSet.Normalize`): keep the first occurrence of a def, delete later duplicates; if a group ends empty, delete the group itself.
- Pawn Required (resolution): hierarchy, aggressive but conservative: deactivate (do not delete) the def in later groups; deactivated group stays.

R14 (order):
- Editor order = the order lists appear in Required.
- Required respects existing order and appends new groups at the end (pawn `inventoryOrder` by group ids).
- Inclusion is decided by the established order (group order, then local alternative priority); searching/equipping on the map/inventory is by distance (path cost). Distance never overrides the established priority; it only picks where to fetch among eligible items of the chosen alternative.

R15 (pawn overrides): target groups instead of defs. Override = delta on the group Count. Identification: `PawnEquipmentOverride` with kind `inventoryGroup` and `groupId` (GUID) + `count` delta; the existing `defName` field is not used for inventory group overrides. Unknown group ids are ignored/pruned.

## Refinements round 3

R16 (generic add / group access):
- Pawn-owned groups (custom) are created by generic add with the defs inside.
- Groups (own and set/tag groups) are opened/edited with double-click; tooltip explains how to access.
- Def state is shown in the group list: disabled / extra / default (no label for default).

R17 (global order meaning + weight resolution):
- Global order = the existing execution/dress order (`EquipmentSet.ExecutionOrder`): apparel cells -> hand weapon -> inventory groups. It drives: dress/equip sequence, duplicate claim order (R5/R13), fill order when capacity is limited, and Required row order.
- Required order decides what is included and the order demand is satisfied; within that, physical search is by path distance (nearest eligible item). Distance never overrides order.
- Weight is informational only (min/max/avg per group) and never blocks. The game's carry capacity makes the final decision at pickup. Because apparel (e.g. a backpack that raises capacity) is equipped before inventory groups in the execution order, capacity is already raised when inventory is fetched; no special ordering logic is needed. A future capacity prediction, if added, must evaluate after apparel selection.

## R18 (weight/capacity ordering — research + decision)

Game evidence:
- RimWorld `MassUtility`: capacity = pawn carrying capacity; mass = worn apparel mass + equipped weapon mass + inventory mass; over-encumbered when mass > capacity; pickup checks FreeSpace. RimWorld 1.6 bases `MassUtility.Capacity(pawn)` on the pawn `StatDefOf.CarryingCapacity` (base 75 x manipulation x body size; equipment/apparel `equippedStatOffsets` apply only while actually equipped/worn; traits/hediffs offsets too).
- So worn apparel affects weight twice: adds its own mass to gear mass and can add capacity through `equippedStatOffsets` (e.g. a backpack) only while worn.
- The mod's own code reads `MassUtility.Capacity(pawn)` (Pawn.cs snippet) and `StatDefOf.CarryingCapacity` in `EquipmentSummaryBuilder`.

Decision:
- Keep the established execution order (apparel cells -> hand weapon -> inventory groups); all apparel jobs run before inventory jobs, so capacity-increasing apparel is worn before inventory is fetched.
- Safety rule: within apparel jobs, capacity-affecting apparel (defs whose `equippedStatOffsets` change `StatDefOf.CarryingCapacity`) is prioritized first, regardless of distance/order. This matches the natural expectation (backpack first) and avoids distance picking other pieces first.
- Distance still only picks the physical item (nearest eligible) for the chosen alternative.
- Weight stays informational; the game decides encumbrance at pickup. Optional projection: summary may compute capacity including planned apparel offsets (so a planned backpack counts).

## Status

Complete — implemented and user-confirmed at runtime (2026-12-24; no issues observed). v3 `InventoryGroup`/alternatives model, destructive migration, services, UI and tests complete (ab6c515, 71cd07f, 15c9381); open decisions resolved R1–R18; linked workspace runtime checks user-confirmed (see `pawns-inventory-interface.md`).
Audited 2026-12-24 (suite 510, build/localization clean): v3 InventoryGroup/alternatives implementation complete and user-confirmed at runtime; history preserved.
