---
title: post-work-cleanup-plan
owner: TBD
sources:
  - docs/explanation/post-work-cleanup-plan.md
verified: a783b58
status: current
---

# Post-work and inventory cleanup — implementation plan

Last reviewed: **2026-12-22** (L1–L6: split log scopes, L3 WorkDestination + anchor release station, L4 vanilla `JobDefOf.Wear` from outfit stands with explicit-only swap, L5 3-state `equipmentPrimaryMode`, L6 container-cell route for vanilla Wear, L1 follow-up log quiet cure (lifecycle actionable only, PreWork/PostWork/Autonomy diagnostics in Verbose, restore summary gated) and suite 314)

This document records the design boundary and current implementation. Inventory
cleanup is implemented for Equip Now, autonomous Equip Now, post-work session
end and the minimal pre-work release. Post-work restore and session-end
inventory trim are implemented; runtime in-game validation remains pending.

## One plan per cycle (L2)

- `EquipmentDressTracker.HasPendingPlan` is the single truth for pending
  equipment jobs, including untracked vanilla `Wear`, `Equip`, `TakeInventory`
  and our `TakeFromContainer`/`EquipmentIntent`/clean defs. Pre-work and
  autonomy defer while a plan is pending: the work job is queued behind it and
  marked covered so starting it from the queue does not build a second plan.
- Every job list registers in `EquipmentDressTracker` before the first job is
  started or queued, so reentrant `StartJob`/pre-work cannot plan twice.
- Pending-as-worn: apparel, primary and inventory planners treat a pending
  wear/equip/take target as already worn/equipped/carried and never queue a
  second item for the same slot.
- No-op gating: the last no-op plan signature (`WorkType` + equipment state
  hash) is remembered with a 600-tick backoff; repeat pre-work for short jobs of
  the same WorkType skips rebuilding until the cycle changes (new WorkType,
  changed worn/equipment state, explicit manual action or backoff elapsed).
- Logs: lifecycle/cleanup/PUAH decisions use `Equipment` (64), anchor/search
  summaries use `EquipmentSearch` (256) and probes/skips/plan details use
  `EquipmentVerbose` (512); repeated PreWork begin/allowed/no-jobs summaries are
  deduped per pawn + state with a 600-tick throttle so the log is not flooded.
- Mannequin/vanilla wear: apparel in an outfit stand or any `IApparelSource`
  uses vanilla `JobDefOf.Wear` (reserves the parent holder, walks to its
  `InteractionCell`, removes through `IApparelSource.RemoveApparel`, replaced
  apparel drops); only the explicit vanilla `UseOutfitStand` action swaps worn
  clothing/weapon onto the stand. Concrete job ordering resolves the container
  cell for those Wear jobs through `EquipmentRouteRules` and
  `EquipmentStockService.ContainerThing`/`ContainerSearchCell`.

## Current state

- `EquipmentPreWorkService` prepares apparel, primary and inventory before direct
  and queued work jobs, then hands the pawn to the work job. When the session
  changes or carried surplus exists it appends one minimal local-drop cleanup
  job (T1/T2); it never walks to storage or marks PUAH items. The optional
  release station drop cell is the only travel and stays near a compatible
  anchor or the pawn cell.
- `EquipmentDressTracker` tracks the equipment jobs that belong to one dress
  attempt, can cancel them, and reports pending apparel/equipment/inventory
  (including `AbysmalOrderedWork_TakeFromContainer` jobs) for the pawn workspace.
- `EquipmentTransferService` stores a replaced primary/apparel or drops it near
  the pawn when storage fails.
- `EquipmentExecutionService.DropNonRequiredInventory` remains manual UI cleanup.
- `InventoryCleanupService` releases non-required inventory on Equip Now,
  autonomous Equip Now, post-work restore and the pre-work release, using PUAH
  when detected or one local-drop cleanup job otherwise. Post-work passes
  `trimExcess`, explicit work-only defs, next-WorkType required defs and the
  session anchor/origin as search fallbacks.
- `PendingWorkRestore` is persisted in `PawnWorkOrder` (policy schema 10) and
  drives the `EndCurrentJob` hook, pre-work cancellation and the autonomy
  restore pass.
- Anchors are map-scoped stations for WorkType search and optional fast local
  release. `WorkDestinationRules` resolves the action destination (building
  InteractionCell/position, patient/unit/bed, target cell, pawn fallback) for
  anchor eligibility/scoring, shared search origin and release decisions;
  Doctor/patient anchors near the patient/bed qualify even when the pawn is far.
  Cleanup may drop near a compatible selected/reachable anchor InteractionCell
  free cell or fall back to the pawn cell; there is no cleanup-basket flag,
  destination bucket, storage slot routing or `CleanupDestination` (removed in
  T1).

## Post-work contract

`PendingWorkRestore` is persisted in `PawnWorkOrder`, scoped to the pawn and
work type. It is not a static `Pawn`/`Thing` cache. It stores the ended WorkType
def name, session map id, equipment session identity, optional anchor thing id,
session origin cell, recorded tick and grace-until tick; normalization clears
invalid/blank sessions.

On work end, the implemented flow is:

1. Record the ended WorkType, session map id, session identity, nearest
   compatible anchor (destination-aware via the ended job's WorkDestination)
   and session origin; set the 300-tick grace deadline.
2. Wait for the grace window and a safe, non-work, non-need state, then run the
   normal equipment plan (apparel -> primary -> inventory) with the ended
   WorkType tag excluded, restoring the civilian/normal outfit and primary.
3. Run inventory cleanup: required items stay, work-only WorkType items and
   other leftovers are dropped locally at a nearby compatible anchor station
   when one is selected/reachable or otherwise at the pawn cell (replace + drop,
   no storage destination), and surplus of required stacks is trimmed to the
   plan target.
4. Do not undress while sleeping in v1; sleep waits and retries on wake or the
   next safe idle window. Eating resets the 300-tick grace.
5. Do not mutate equipment while sleeping, downed, drafted, in a mental state,
   during a short need job or while equipment jobs are active/queued.
6. On the next work job:
   - same WorkType: cancel the pending restore and keep the work setup;
   - different WorkType: cancel the pending restore and let the new pre-work
     plan replace it;
   - no work: process the restore after the grace window in a safe idle state.
7. Sleeping does not trigger automatic undressing in v1. Restore after waking.
8. If the pawn changes map or the anchor/map disappears, discard the session;
   do not carry work clothes across maps.

Restore order:

```text
tracked pending session anchor/origin as search fallbacks
-> civilian/normal plan first (build a search origin from the pawn and target)
-> work-only inventory and tools
-> required inventory trim to target (non-merging split)
-> local drop at optional anchor station drop cell or pawn cell
   (vanilla-style, ThingPlaceMode.Near)
```

Never delete an item. Keep required, forced, mandatory, emergency, default and
next-WorkType items.

## Inventory cleanup implementation

`InventoryCleanupService` runs after the equipment plan on Equip Now, autonomous
Equip Now and post-work restore, and appends one minimal release job before the
work job on pre-work only when the session transitions to a different WorkType
or carried surplus exists (`EquipmentPreWorkRules.NeedsInventoryReleaseBeforeWork`,
`InventoryCleanupRules.HasSurplus`).

It ignores items that are still required by:
- a positive inventory target (every active alternative);
- a selected apparel/primary plan;
- a primary alternative;
- the next queued WorkType's configured set (plus explicit next-WorkType keep
  defs).

When PUAH is detected at runtime, those non-required items are registered with
`CompHauledToInventory`; the unload request is queued only after the dress jobs,
so PUAH cannot unload before the outfit is worn. Abysmal Ordered Work does not duplicate
the hauling.

Without PUAH, one `AbysmalOrderedWork_CleanInventory` job drops every targeted stack at
the optional anchor station drop cell or the pawn's own cell:
- `TryDrop(..., ThingPlaceMode.Near)` at `job.targetB` when a compatible
  selected/reachable anchor near the pawn/route/destination has a free cell by
  its `InteractionCell`, otherwise at `pawn.Position`; no destination buckets,
  no reserved destination cell, no container transfer and no storage slot
  walking;
- anchor WorkType filters apply to release too (active or ended WorkType; empty
  list matches all) through `AnchorStationRules.UseAnchorForRelease`; with PUAH
  the mark/handoff path returns before any anchor routing;
- work-only clothing moved into inventory by a storing wear job feeds the same
  local drop;
- replaced apparel and the old primary drop on the ground (vanilla-style) and
  stay available to haulers, storage and other pawns.

Cleanup runs after the dress jobs and is skipped while working, with queued
work, drafted, downed, in a mental state, or under a player-forced job. Worn
pieces are targeted only when a queued removal/store job can move them; the
pre-work release uses `ignoreBusy: true` with the work job still behind the
equipment jobs.

## Session-end inventory rules

The session-end cleanup is not a per-tick trim.

For every inventory entry:

```text
required = active set demand + pawn override
carried  = inventory + equipped projection
if carried > required: release the surplus
if carried < required: normal inventory plan fills it
```

Release rules:

- keep entries still required by mandatory/emergency/default/next WorkType or
  forced overrides;
- release work-only resources and tools (dropped locally with the rest of the
  surplus; anchors may provide the nearby drop cell but are not storage
  destinations);
- trim surplus of required stacks to the target with `SplitOff` into a
  non-merging stack; the release quantity comes from the pure
  `PendingWorkRestoreRules.SurplusToRelease` rule, and inventory upgrades release
  only the replaced quantity (`InventoryCleanupRules.ReleaseCountForUpgrade`);
- drop every released stack locally at the optional anchor station drop cell
  or pawn cell (`ThingPlaceMode.Near`);
- PUAH may later haul released spawned items normally;
- never leave the pawn silently saturated because a later mod could move it.

`Fixed` is the execution model; Dynamic remains legacy/save normalization only.
There is no pre-dress trim. Trim happens at session end and only to the target.
Mutations are never performed when the restored stack cannot be placed: the
split falls back to origin-side ground, then absorbs back into the source stack
rather than deleting or losing the item.

## PUAH compatibility

Pick Up and Haul Continued is patch-driven. Its assembly exposes useful runtime
pieces (`CompHauledToInventory.RegisterHauledItem`, `PawnUnloadChecker`,
`JobDriver_UnloadYourHauledInventory`), but it has no stable public inventory
API contract.

Rules:

- no hard dependency;
- existing reflection bridge (`PickUpAndHaulCompat`) is the only compatibility
  seam; no new PUAH internals or forced unload jobs are added in post-work;
- do not steal or mark items that `CompHauledToInventory` owns;
- leave released items spawned/stored with normal vanilla rules;
- let PUAH consume them as normal haulables;
- when restoring with PUAH available, replaced apparel is dropped normally
  (`storeReplaced: false`) so PUAH can consume it as a normal haulable instead
  of marking a newly stored stack;
- if the mod is absent, the same path drops the item locally with vanilla rules.

There is no clothing basket: anchors are stations for search and optional local
release only, and no basket building or storage destination exists.

## Failure cases

- anchor full, incompatible by WorkType, unreachable or without a free drop
  cell: no effect; released items drop at the pawn cell;
- map destroyed or pawn teleported: discard session, restore only what is
  already worn/equipped;
- work interrupted: cancel pending restore and let the next pre-work decide;
- sleeping/eating: do not swap clothes; use grace and wake/next-work triggers;
- missing mod Def: keep the name in the save, skip it at runtime, resolve again
  when the Def returns;
- Simple Sidearms owns the hand (or automatic primary is off): restore
  apparel/inventory normally, but do not emit automatic primary equip jobs;
- an item cannot be dropped: it stays in the pawn inventory (never deleted).

## Test plan

Automated pure coverage now asserts the post-work rules:

- grace deadline and elapsed check (`PendingWorkRestoreRules.GraceUntil`
  `GraceElapsed`, 300 ticks);
- same-WorkType cancel/keep, different-WorkType cancel/replace and no-work
  restore decisions (`ResolveWorkStart`);
- map change and missing recorded anchor discard (`ShouldDiscardSession`);
- sleeping/downed/drafted/mental/short-need mutation gates and sleep/eat/idle
  job classification;
- required-stack surplus math (`SurplusToRelease`) and policy schema 10;
- WorkDestination resolution (`WorkDestinationRules`), destination-reference
  anchor eligibility and release-station selection (`AnchorStationRules`),
  including the hospital Doctor/patient anchor and emergency gating checks;
- container-cell route rules (`EquipmentRouteRules.TryResolveRouteTarget` and
  `VanillaWearTravelsToContainer`) for held items and vanilla Wear from a
  spawned container;
- log category split/routing, SafeZone verbose gating and throttle
  (`AbysmalOrderedWorkLogRouting`, `AbysmalOrderedWorkLogThrottle`).

Runtime/in-game validation remains pending for the job/hook scenarios:

1. End a WorkType and go idle: restore normal outfit after grace.
2. Sleep/eat immediately after work: no undress; restore after waking/long idle.
3. Same WorkType again: keep work setup, no swap loop.
4. Different WorkType: old restore is cancelled, new pre-work wins.
5. Anchor full/unreachable/other WorkType: item drops at the pawn; compatible
   nearby anchor with free cell receives the local station drop.
6. Work-only resource/tool: released; mandatory/default/next-WorkType item kept.
7. PUAH enabled: released item is hauled normally; no API call/no double job.
8. PUAH absent: same cleanup works through the local drop job.
9. Map change/anchor missing: pending session is discarded safely.
10. Missing Def: no broken job; resolves when the mod returns.
