---
title: Equipment execution — reference
owner: TBD
sources:
  - Source/Services/EquipmentExecutionService*.cs
verified: 9ba4402
status: current
---

# Equipment execution — reference

Last reviewed: **2026-12-23** (B3 Zones button relocation and B4 anchors success sync; suite 327; measures-aesthetics T5/T6 quality colors are presentation-only with configurable dynamic slots and card/cell backgrounds, suite 363; quality cell background refinement tints covered pawn Equipment cells by worn quality with reserved yellow, empty default and updated `CellsLegendWorn` copy, suite 367).


`Equip now` and the gizmo build the same resolver plan used by badges and
start vanilla jobs. The first job interrupts the current job; the automatic
pre-work path still queues and waits for the current job to finish.

Quality colors (`QualityColorRules`, `QualityColorRegistry`, `QualityUi`) are visual
recognition only: they tint concrete-item card/cell backgrounds and keep colored
quality labels in the clothing/equipment UI (worn apparel rows, covered pawn
Equipment cells, primary weapon card, Addable candidates with an actual Thing
quality, Personal/Actual inventory cards, metadata Detail quality line and tinted
Quality preview button) and never change candidate ranking, policy filters, plan
resolution or jobs. Covered Equipment cells use the worn piece's quality-tinted
background (default card when it has no quality; no green), reserved/blocked cells
without a worn piece stay yellow and empty cells stay default; the layer legend
(`AbysmalOrderedWork.Equipment.CellsLegendWorn`) names quality color, yellow, gray/default
and L forced. Colors come from the built-in seven-slot palette plus deterministic
golden-angle defaults for slots >= 7 and optional Config Mod → Equipment `Quality
colors` overrides applied live. Expected/Required plan cards have no concrete Thing
quality and stay unchanged.

## Flow

1. Resolve active sets from the pawn assignment. The assignment role, not the
   saved set role, decides Mandatory/Emergency/Default/WorkType.
2. Add the active WorkType set, emergency state and overrides.
3. Resolve the plan.
4. Skip a selection whose cells conflict with a vanilla-forced apparel item.
5. Find an available apparel by def on the map:
   - spawned;
   - not forbidden;
   - reservable by the pawn;
   - reachable;
   - permitted by `ApparelPolicy` including its quality/hit-point filter.
6. Choose the best candidate by protection (sharp/blunt/heat), then quality,
   then distance. Before queuing, compare it with every worn piece whose
   footprint overlaps the selection. Function/tag priority wins first; on equal
   priority compare protection/quality. Keep the worn piece when it is equal or
   better. Do not replace a policy-compliant worn piece for durability alone.
7. Start the first `JobDefOf.Wear` with `InterruptForced`; queue the remaining
   jobs. If the plan has a different primary, find an available equipment item
   and queue `JobDefOf.Equip`.
8. Log a summary under `AbysmalOrderedWorkLogCategory.Equipment`.

## Candidate sources

The desired Def is chosen by the set/tag first. For that Def, gather copies from
these sources:

```text
1. worn apparel / primary in hand
2. pawn inventory
3. ground (ListerThings.ThingsOfDef)
```

Read worn/inventory first because both are small in-memory lists. Ground remains
the expensive source and uses the def index. Reading first does not make a
source win; sources are compared after policy and priority.

Forbidden is a hard gate for automatic equipping:

- ground candidates already require `!IsForbidden(pawn)`;
- inventory candidates must check forbidden too;
- a worn forbidden item is treated as player-owned: automatic equipping must
  not remove or replace it;
- only an explicit player action may move a forbidden item.

Do not reuse `FindAvailableInventoryThings`: that method finds map items to take
into inventory, not items already inside the pawn.

## Weapon candidates

Weapons also have material/quality stats, but unlike apparel a single average is
wrong. The tag/alternative priority chooses the **weapon Def**. Stats only
compare copies of that same Def, never different Defs.

For the selected Def, gather:

```text
1. primary in hand
2. pawn inventory
3. ground via ListerThings.ThingsOfDef
```

Forbidden is checked before scoring. A forbidden worn/hand item is player-owned;
automatic equipping must not remove it.

The winner is a copy of the same Def. The comparison is:

```text
ranged:
  burstShotCount × damageMultiplier
  ÷ (warmup × warmupMultiplier + cooldown + burst duration)
  × average accuracy
  × armor penetration factor
  × range factor

melee:
  MeleeWeapon_AverageDPS
```

`burstShotCount` comes from `VerbProperties`; quality and stuff already feed
`GetStatValue`, so do not double-weight them. Quality, durability, source
(worn/hand > inventory > ground) and distance only break ties.

This is a relative score for the chosen Def, not a universal cross-weapon
ranking. A rifle does not replace a melee weapon because its score is higher;
the tag/alternative list decides which Def is sought.

Open weighting choices are recorded in the B2 notes; the current recommendation
is DPS + accuracy with AP/range as secondary factors.

## Primary across tags, reserve and E/C

Only one primary can be in hand. The primary winner is the highest-priority
function/tag that provides a primary weapon, respecting Forced first.

A lower-priority tag keeps its primary relevance only when its
**Reserve primary when a higher primary exists** switch is enabled:

```text
winning tag primary        → hand (E)
lower tag reserve switch on → +1 inventory target for its primary/first entry
lower tag reserve switch off→ no reserve contribution
```

The reserve is only the tag's **primary / first entry**. Secondary alternatives
never become inventory reserves, even when the primary is unavailable; that tag
then contributes no reserve. Each enabled tag contributes one reserve; if three
tags select the same Def, the target count is three, not one.

The inventory card should distinguish:

```text
E = equipped primary (ghost row, not a carried item)
C = carried item in the pawn's hands (carry tracker)
```

`C` is not an inventory reserve. A reserve is a normal inventory target; `C`
only describes a thing currently carried by the pawn.

`E` is an availability projection, not a forced target by itself. A matching
hand weapon satisfies one copy of that Def's target. The first explicit
increment from an empty E row establishes target 1, not target 2; further
increments add carried reserves. If the hand weapon is unequipped and no tag or
override demands that Def, the E row disappears. If a demand remains, the row
becomes a normal solid inventory/reserve row.

The `E` row belongs to the primary weapon menu, not the inventory menu. It may
be shown in the actual inventory and Required views as a read-only projection;
it is never a carried item. Forced primary wins over every tag; lower tags may
still provide reserve copies, but never replace the forced primary.

## E mode slot and required math

The inventory retention button (Dynamic/Fixed) describes a real inventory
target. It must not be overloaded with primary/equipped state.

When the equipped primary has no tag or override demand, the Required row is a
read-only ghost:

```text
mode slot = E
click      = primary menu
no Dynamic/Fixed button
```

The E slot blocks Dynamic/Fixed because neither retention mode applies to a
non-carried projection. When a tag or override does demand that Def, the row is
a normal inventory row with Dynamic/Fixed; E may still count as one available
copy.

Required math:

```text
demand    = tag contributions + explicit override
available = carried inventory + matching equipped primary
missing   = max(0, demand - available)
```

The first explicit increment from a ghost sets override to 1, not 2. The
ghost disappears after unequip only when no tag or override still demands that
Def.

## E and C row menus

`E` is the equipped primary projected into the inventory/Required views. It
uses the existing primary weapon menu, never the inventory menu. `C` is a
carried item in the pawn's hands (carry tracker), not an inventory reserve, and
uses the carry menu.

The `C` menu should expose only actions that are valid for a carried item:

```text
Drop
Store in inventory (non-living only)
Use (when the item supports it)
Info card
```

If the pawn is carrying a living being, only Drop and Info card apply. If the
pawn is carrying the thing for another job, an explicit menu action must
interrupt or refresh that job rather than corrupting it. Use the vanilla
carry/inventory/job APIs; do not mutate the container while the job still owns
the carried thing.

The `E` menu keeps the primary actions (move to inventory, drop, info), plus
force/unforce and, while forced, find a better copy.

## Forced primary weapon and inventory ghost (design notes)

These are B2/B3 decisions, not implemented yet.

A weapon force must be stored on the **pawn override**, not on the map Thing:

```text
forced_primary (pawn override, by DefName)
```

A Thing-level lock would disappear when the weapon is dropped, traded or
swapped by another mod. The Def-level force survives and `Equip now` can look
for another copy. If no copy exists, the normal tag plan may fill the hand
temporarily; the force remains pending and takes over when a copy appears. This
makes Force the manual layer above Mandatory, without creating a new tag.

The float menu should expose:

```text
Force this primary weapon
Unforce primary weapon
Find a better copy (only while forced)
```

While the matching forced weapon remains in hand it is never moved or
automatically upgraded. Missing or explicitly requested upgrade searches only
copies of the same Def.

`Equip now` only needs to check the forced primary first: if the pawn already
holds it, do nothing; otherwise equip it and do not let a tag drop it.

Inventory ghost is a read-model issue:

```text
InventoryPlanEntry
  Target
  Carried
  Equipped matching Def
```

The hand weapon may count as an available copy for a required inventory Def,
shown as a ghost: it satisfies availability without taking a second item. If
the player wants a spare, the required quantity must be 2: one in hand and one
carried. Execution subtracts carried + matching equipped from the target and
never moves the equipped copy into inventory.

Open choice: whether the hand ghost counts toward the target (recommended) or
only the carried inventory satisfies the target and the hand is a separate
display. The former avoids unnecessary hauling; the latter guarantees a spare.

## Current limits

- Reservations are owned by the vanilla job/driver, not preclaimed.
- No coverage repair after removal yet.
- Worn apparel is not yet a complete resolver baseline: only vanilla-forced
  cells block selection before execution.
- Vanilla apparel-policy filtering is implemented, but the full
  "vanilla owns free cells after displacement" flow is still B2.
- Missing items are skipped; no craft/request loop.
## Approved execution decisions

- Coverage repair: automatic after a removal.
  - one bounded pass;
  - preserve locked/forced and policy;
  - no loop;
  - missing item -> `uncovered` + warning.
- No active set: use the vanilla apparel optimizer/fallback.
- Gizmo: compact, multi-pawn, disabled when incapacitated or the equipment system is off.
  - Float menu can temporarily widen the search:
    - current radius;
    - wider radius;
    - whole map;
    - reset to setting;
    - open the pawn equipment panel;
    - edit equipment sets.
- Player/direct/authorized interruptions cancel the dressing process:
  - do not fight the interrupting job;
  - cancel untaken dress jobs;
  - leave the work plan valid for a later retry.
- Execution order is controlled by `EquipmentSet.ExecutionOrder`; apparel, weapon and inventory entries are interleaved.
- There is no fixed apparel → weapon → inventory order.

## Pawn access

The `Profile` tab in the pawn inspect pane is restored for living free colonists. It shows the read-only assigned-work/schedule summary and an `Open details` button for the per-pawn dialog. The Equipment gizmo right-click opens that pawn's Equipment tab directly.

## Gizmo

One compact Equipment gizmo is added to the first selected colonist. Left-click equips now with the normal radius. Right-click offers the equip actions for all selected colonists (current radius, 100, 200, whole map) and opens that pawn's Equipment tab. The Work Control top bar keeps the **Equipment** sets/editor button (`AbysmalOrderedWork.Equipment.Open`, when equipment is enabled), the **Zone column** toggle, **Recommend**, **Details** and **View: Numeric** (the `View: Numeric` button is hidden while Mod Settings → WorkType `Hide Work main tab` is ON); the global **Zones** button is not there (B3) — it sits horizontally beside the normal-zone override switch in the Details Schedule Zone module and opens `Dialog_ZoneManager(detailZoneMap)` on the selected/pawn map (disabled without a map). The Equipment details action row keeps three buttons (`Equip now`, `Overrides`, `Open editor`).

## Coverage repair and no-set fallback

`Equip now` builds the plan with an availability callback. For each cell it tries the local alternatives in priority order and skips an alternative whose item is not available, reserving the first available one.

- One bounded pass only; no retry loop.
- Forced/locked cells are never replaced by the repair pass.
- Apparel policy still filters candidates before availability.
- If no alternative is available, the cell stays uncovered and `MandatoryUncovered` is reported; the execution log names the uncovered cells.
- If the pawn has no active set, no equipment job is created and vanilla behavior remains in control.

## Execution order

`EquipmentSet.ExecutionOrder` is the single order for apparel cells, the primary weapon and inventory targets. The execution service builds jobs first, then orders them by those entries. Cells, weapon and inventory defaults are synthesized for old sets during normalization.

## Inventory execution

Inventory execution walks `PawnWorkOrder.inventoryOrder`, exposed as the
ordered `EquipmentPlan.InventoryEntries`. The resolver publishes one
`InventoryPlanEntry` per Def (`FromSets`, `Delta`, `Target`, `Mode`,
`Forbidden`), so UI and execution share the same target and priority. Missing
stock for one Def is skipped and does not block the next Def.

- Existing carried count is subtracted from the expected count.
- Only the remaining amount is taken.
- The item must be spawned, unforbidden, reachable, reservable, inside the search area and accepted by `Pawn_InventoryTracker`.
- Vanilla `JobDefOf.TakeInventory` is used; no custom hold capacity or reservation model.
- Missing items are skipped; inventory failure does not stop the earlier apparel/equipment jobs.

## Pre-work hook

Harmony prefix on `Pawn_JobTracker.StartJob`, priority Last.

It only inspects the start of a new job; there is no tick scan or per-frame work.

Eligible work givers:

`DoBill`, `Research`, `Mine`, `ConstructFinishFrames`, `Deconstruct`, `Repair`, `SmoothFloor`, `SmoothWall`, `Hunt`, `Fish`, `FishAnimal`, `Train`, `Tame`.

Never intercepted:

- hauling, cleaning, flicking, refueling, ingestion, rescue, patient/feeding/tending, prisoner bloodfeed;
- pawns that are downed, drafted, in a mental state, or not player-controlled colonists;
- the equipment layer's own `Wear`, `Equip` and `TakeInventory` jobs.

Queued (`fromQueue`) work jobs are inspected and their equipment jobs are placed before the queued work; a queue already containing a player-forced job is skipped. Hunting follows the B2 3-state policy (`Vanilla` no custom fetch, `SearchRanged` valid range-priority equip or cancel/backoff, `MeleeFallback` search first then melee/unarmed; forced hunts respected), and pre-work cancels a pending post-work restore on the next work job (`CancelPendingRestoreOnWork`: same WorkType keeps setup, different WorkType lets pre-work replace it and start the direct next-WorkType cycle).

Queue order:

```text
[dress jobs] [existing queued jobs] [original work]
```

The first dress job starts through the normal queue path. The original work is never discarded; if the dress process is interrupted, the remaining dress jobs are removed and the original work stays queued.

## Anchors success criteria (B4)

- Search union: `EquipmentSearchOrigin` unions pawn surroundings, work objective, candidate anchor areas and route-corridor cells between pawn and objective (`DressingAnchorService.RouteNodes` + pure `AnchorStationRules.RouteCorridorCells(route, 1)`); apparel, primary and inventory searches all consume that origin and inventory reads actual carried/worn/pending state.
- No downgrade: worn comparisons use `EquipmentPendingWearRules.WornBlocksCandidate` and pending-as-worn comparisons use `PendingBlocksCandidate`; a worse pending or worn target never blocks a better candidate (also never removes something better).
- Work-end release: `EquipmentPreWorkService.NoteWorkEnded` records the ended WorkType and nearest compatible anchor around the WorkDestination; `RestoreAfterWork` builds the normal plan without the ended WorkType tag, trims surplus to target and passes the recorded session anchor position as `releaseDestination` (`InventoryCleanupService.BuildJobs`), so surplus releases at the compatible anchor near the objective when present, otherwise normal local/pawn drop; replaced apparel still drops (`storeReplaced: false`), PUAH mark/handoff stays optional, and objective-cell-only deposit is deliberately not implemented.
- Direct cycle: a queued different WorkType cancels the pending restore (`CancelReplace`, `IsDifferentWorkSession`) and pre-work builds the new WorkType plan directly; same WorkType keeps setup (`CancelKeepSetup`); no pending WorkType uses the normal plan with no WorkType tag.
- Pure tests: `TestAnchorRouteCorridorAndRelease`, `TestEquipmentWornAndPendingNoDowngrade`, `TestDirectNextWorkTypeCycleRules`; suite 327.

## Dress cancellation

`Pawn_JobTracker.EndCurrentJob` is observed only when the current job is a tracked dress job and the condition is `InterruptForced` or `InterruptOptional`.

- Remaining queued dress jobs are removed.
- The original work queue is preserved.
- No replacement job is forced.
- The plan is not marked complete; a later normal trigger can retry.
- Tracking uses a weak pawn table, not a static pawn or Thing cache.

## Performance boundaries

- The apparel catalog is cached by body def, apparel policy id, allowed def names and the currently worn/vanilla-forced defs. The cache is cleared on game load/start and capped at 32 catalog snapshots with FIFO eviction.
- Equipment sets use `LoadCached()` with a 250-tick TTL; the gizmo path uses the cached list. Saves and deletes invalidate it and increment `EquipmentSetStore.Version`; the pawn tab compares that version so editor saves refresh the plan immediately.
- Worn-item removal and primary drop queue vanilla `RemoveApparel`/`DropEquipment` jobs; `EquipmentTransferTracker` finishes an inventory destination after the job ends.
- Execution uses `ListerThings.ThingsOfDef` and vanilla reservations; it never scans all pawns.
- The resolver stays one bounded pass per invocation.
- There is no per-tick re-equip loop. Pre-work only runs from `StartJob`; cancellation only from `EndCurrentJob`.

## Feedback

- `Equip now` reports how many jobs were queued. It reports a failure only when there is no active plan; an already-complete pawn stays silent.
- The Equipment gizmo left-click equips now; right-click opens the radius/map menu and the pawn Equipment tab.
- It does not queue anything for pawns without an assigned set, leaving vanilla equipment behavior untouched.
- A message appears when an assigned pawn queues zero jobs: already equipped, no plan, unreachable stock or no available items. Success with queued jobs is silent.
- Assign/Unassign in the WorkType palette confirms the result with a message.
- The palette suppresses active tooltips on right-click and uses a slightly longer tooltip delay.

> Migrated content: see the corresponding feature/operations doc; this reference is retained for lookup.
