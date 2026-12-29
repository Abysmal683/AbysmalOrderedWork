---
title: equipment-technical-debt
owner: TBD
sources:
  - docs/explanation/equipment-technical-debt.md
verified: 9ba4402
status: stale
---

# Equipment technical debt and simplification plan

Last reviewed: **2026-12-16** (round 16 drag standardization). Addable scanner is now incremental: 96 Things per UI batch, no full-map scan in one frame.

This document is the working plan for the pawn Equipment workspace. It does not
describe new behavior; it describes what should be simplified next.

## Why the workspace feels fragile

The same piece can be represented in four places:

1. `EquipmentEffectivePlan` (the resolved plan).
2. `EquipmentCatalogSnapshot` (valid cells and footprints).
3. `PawnWorkOrder.equipmentOverrides` (Abysmal Ordered Work forced cells).
4. `Pawn_OutfitTracker.forcedHandler` (vanilla forced apparel).

The UI currently reads them independently. That is why a planned item can look
equipped, a vanilla forced item can look unforced, and the summary can disagree
with the cells until a cache refreshes.

Current caches and refresh points:

- `equipmentCatalogCache` (60 ticks in the pawn tab).
- `equipmentPawnPlanCache` (order version + 60 ticks).
- `equipmentAddCandidates` (30 ticks).
- `equipmentSetsCache` (250 ticks).
- `Inventory`/`Forced`/`Worn` maps rebuilt per draw.
- Shared UI caches that must not retain a `Game` statically are weak-keyed by
  game through `ConditionalWeakTable<Game, …>` (Work Control lane cache,
  `EquipmentMannequinPreview` graphics). No static `Pawn`/`Thing`/`Game` cache
  remains in the UI (R4).

## Target model

Create one pawn-scoped `PawnEquipmentSnapshot`:

```text
worn apparel
vanilla forced apparel
Abysmal Ordered Work overrides
resolved plan
cells
candidates (apparel + primary weapons)
inventory groups
environment version
```

The snapshot is rebuilt once per bounded refresh (30–60 ticks) and invalidated
explicitly after:

- assignment changes;
- forced cell changes;
- vanilla forced changes;
- map stock changes that matter to Addable;
- jobs that start or finish equipping/removing.

Every view consumes the snapshot:
`Cells`, `Addable`, `Weapons`, `Inventory`, `Summary`, and the header.

## Forced-state service

Create `EquipmentForcedState` with one API:

```text
IsForced(Thing)
GetForced(cell)
SetForced(item, bool)
Clear(cell)
Version
```

It owns the synchronization between vanilla `OutfitForcedHandler` and
`PawnWorkOrder.equipmentOverrides`. The UI never reads or mutates either store
directly.

Rules:

- A worn item is locked through vanilla.
- A non-worn planned item is locked through the Abysmal Ordered Work override.
- Unlocking clears both sources.
- Locking cancels a tracked wear/equip job for the same item.

## Job boundary

Keep job construction out of UI callbacks. One facade:

```text
EquipmentJobs.Wear(pawn, apparel)
EquipmentJobs.Equip(pawn, thing)
EquipmentJobs.Remove(pawn, apparel, destination)
EquipmentJobs.Drop(pawn, thing)
EquipmentJobs.CancelFor(pawn, thing)
```

`EquipmentExecutionService` should compose those operations, not contain direct
inventory/equipment mutations.

`EquipmentTransferTracker` should only finish a destination transfer after the
vanilla job ends.

## File split

Current summary scope: actual worn stat offsets and special comp features only; no weight, plan, weapon lines or body-group duplication.\n\nCompleted as a behavior-preserving split:

- `.Pawn.cs` — state, reset, header, coordination.
- `.Pawn.Cells.cs` — coverage, grid, cell menu, lock/remove.
- `.Pawn.Addable.cs` — modes, incremental scan, candidates/actions.
- `.Pawn.Inventory.cs` — Inventory view dispatch and Actual cards/add tile.
- `.Pawn.Inventory.Actual.Data.cs` — carried/inventory identity grouping.
- `.Pawn.Inventory.Actual.Actions.cs` — equip/use/drop menus and session order.
- `.Pawn.Inventory.Expected.cs` + `.Expected.Cards.cs` — Required cards and composition view (split R1).
- `.Pawn.Inventory.Expected.Local.cs` / `.Expected.Global.cs` / `.Expected.Colors.cs` — local list, global overrides, and card/row state mapping; pure rules live in `Source/AbysmalOrderedWork.Core/EquipmentInventoryViewRules.cs` (R2).
- `.Pawn.Inventory.Expected.Actions.cs` — override mutations, picker callback,
  orphan pruning and plan invalidation.
- `.Pawn.Weapons.cs` — primary card, ghost, menu.
- `.Pawn.Summary.cs` — current-worn summary.
- `.Pawn.Helpers.cs` — labels, quality, tab/layer helpers.
- Editor and pawn share the pure list rules in `EquipmentInventoryViewRules`
  (`BuildPlanStates`, `MoveTargetIndex`, `MoveItem`, `StepCount`) and
  `EquipmentListUi.LocalRowStateColor`; the editor local rows are built through
  Core, and the duplicated count clamp in
  `EquipmentSetEditing.ChangeGroupCount` was removed (R3).
- Repeated layout literals live in `UiSpacing`/`EquipmentUiMetrics`
  (`CompactRowHeight`, `SectionBodyOffset`, `ControlHeight`, `ControlWidthWide`,
  `QuantityButtonWidth`, plus the `CompactEmptyState` rect helper), and the WorkType palette tooltip
  frame lives in the Work Control window instance instead of a static (R4).

## Order of work

The authoritative batch order is
[`odd/tasks/equipment-next-batches.md`](../../odd/tasks/equipment-next-batches.md).
B0 (inventory plan simplification) and B1 (general cleanup) are
behavior-preserving prerequisites for set groups, the gizmo and autonomy.

1. Extract the snapshot and make Cells/Summary read it.
2. Add `EquipmentForcedState` and move all lock/unlock paths to it.
3. Move job creation behind `EquipmentJobs` and remove direct `AddEquipment`/
   `Remove`/`TryAdd` calls from UI.
4. Split the partial and remove duplicate cache fields.
5. Add tests for:
   - planned vs worn vs forced cells;
   - lock/unlock across vanilla and Abysmal Ordered Work;
   - cancel current/queued jobs;
   - removal destination and tracker;
   - snapshot invalidation.
6. Update the reference docs listed in the documentation plan.

## Documentation plan

Stale or incomplete:

- `README.md` (test count was stale; now corrected).
- `docs/reference/verification.md`.
- `docs/how-to/use-pawn-equipment-tab.md` (updated 2026-12-16 with the
  workspace layout, rounds 4-8 adjustments and drag preview).
- `docs/reference/features.md`.
- `docs/reference/equipment-assignments.md`.
- `docs/reference/equipment-execution.md`.
- `docs/reference/ui-gadgets.md` (hover/scroll owners; drag helpers, preview
  hook and settings section helpers updated 2026-12-16).
- `docs/how-to/validate-equipment-runtime.md`.

New documents:

- `docs/reference/pawn-equipment-workspace.md` — current UI and states.
- `docs/reference/equipment-forced-and-jobs.md` — forced sources and job flow.
- `docs/how-to/troubleshoot-equipment.md` — symptom → evidence → fix.

Do not keep a second "current state" in the README. Link it to
`STATUS.md`/`CHECKLIST.md` and generate or check test counts in `verify.ps1`.

## Acceptance criteria

- One refresh path owns the pawn workspace state.
- No UI path reads `forcedHandler` or `equipmentOverrides` directly.
- Planned-only items are visually distinct and cannot be locked as worn.
- Lock/unlock/cancel work through one service.
- Equipment view files stay under a bounded size.
- `verify.ps1` checks docs links and required documents.

## B2 simplification review (2026-12-01)

Do these in order; each slice must be behavior-preserving until its tests prove otherwise:

1. **Inventory read model first.** Add `Tags`, `Override`, `Target`, `Carried`, `Equipped` and `HasDemand` to `InventoryPlanEntry`. Put `demand = tags + override`, `available = carried + equipped`, `missing = max(0, demand - available)` in one helper. Required and execution consume it.
2. **One stock query.** `EquipmentStockService` currently repeats filtering for apparel, primary equipment and map items. Extract one cheap-filter pipeline: def index, spawned/wearer/forbidden, area, `ApparelPolicy`, `CanReserve`, score, `CanReach` last. Rename `FindAvailableInventoryThings` to a map-items-to-haul helper.
3. **Split `BuildDressJobs` by source.** Keep the plan build; extract apparel, primary and inventory job builders. Do not change action order in the split commit.
4. **Then E/C and reserve.** Add the equipped/carry projections and the per-tag reserve switch against the read model. Do not add a new inventory state enum; E is a projection, C is carry, Dynamic/Fixed remains inventory retention.
5. **Remove dead parameters/helpers.** `UiDragState.Hover` no longer uses its mouse parameter; delete it when the drag API is touched. Delete any helper with no caller before adding a new abstraction.

Open items: reserve switch default, E-plus-reserve count interpretation, safe carry-job interruption API, pinned E placement in actual inventory, and final weapon stat weights.

## Pattern review

- **Parameter Object** is already used by `UiDragTarget` and `UiDragResult`. It is a good fit for future `EquipmentCandidate`/`TagStatusSnapshot`; extend it rather than adding more `out` parameters.
- **State pattern** is not worth a class per `Idle/Pending/Dragging` right now. `UiDragState` is a small encapsulated state machine with tests and no allocations; keep it.
- **Tagged union / discriminated union** is the useful model for status: `FunctionActive + Coverage` already separates function from coverage safely. C#/Unity compatibility favors an enum plus readonly struct over inheritance.
- **Strategy pattern** is only justified when source selection (worn/inventory/ground) becomes genuinely polymorphic. A source enum and one candidate query are enough for now.
- **Result pattern**: `TryComplete(out UiDragResult)` is sufficient; do not introduce a full Result/Either hierarchy.

## Health cleanup R1-R4 (done 2026-12-16)

All four slices are implemented; task log in
[`odd/tasks/ui-inventory-refactor.md`](../../odd/tasks/ui-inventory-refactor.md).

- R1: `…Equipment.Pawn.Inventory.Expected.cs` split into Cards/Local/Global/Colors
  partials with no behavior change.
- R2: pure rules moved to `Source/AbysmalOrderedWork.Core/EquipmentInventoryViewRules.cs`
  with deterministic tests (local row build and state precedence, override reason
  flags, Required/Personal border state).
- R3: editor and pawn share the pure list helpers (row states, reorder index
  math, count step/clamp) and the state→color mapping; the editor keeps editing
  the set and the pawn keeps editing overrides.
- R4: static `Game`/graphic caches became per-Game `ConditionalWeakTable` caches,
  the palette tooltip suppress frame moved to window instance state, and repeated
  layout literals were consolidated into `UiSpacing`/`EquipmentUiMetrics`.
- Round 15 removed the editor left state strip (tag/local rows, Added, inventory
  cards, candidate rows) and the now dead
  `EquipmentUiMetrics.StateStripWidth`/`StateStripInset`/`StateStripVertical`
  metrics; the state color is carried by the full card/row border (`UiBorder`
  precedence: hover 3px, selected 2px green, state 1px).

Round 16 finished the drag standardization (S4): WorkPanel rows, the mod
settings reorder panels, the Split/Merge panel and the scheduler brush now use
the shared `UiDragState`/`UiDragGhost` model (gap/line destination, lifted
source, exact previews, outside-release cancellation through
`UiDragRelease`/`CancelIfReleased`). Only the Work Control resize grip (a
handle, not a reorder) remains, and scrollbars stay excluded by design.

Still open from this document: the pawn-scoped `PawnEquipmentSnapshot`, the
`EquipmentForcedState` service, the `EquipmentJobs` facade and the B2 inventory
read model. Test count is tracked in `README.md` (162 at this pass).