---
title: post-work-cleanup-plan
owner: TBD
sources:
  - docs/explanation/post-work-cleanup-plan.md
verified: a783b58
status: current
---

# Post-work and inventory cleanup — implementation plan

Last reviewed: **2026-12-22**

This document records the design boundary and current implementation. Inventory
cleanup is implemented for Equip Now, autonomous Equip Now and post-work
session end. Post-work restore and session-end inventory trim are implemented;
runtime in-game validation remains pending.

## Current state

- `EquipmentPreWorkService` prepares apparel, primary and inventory before direct
  and queued work jobs, then hands the pawn to the work job. It does **not**
  queue inventory cleanup or PUAH marking (removed 2026-12-09); cleanup belongs
  to Equip Now, idle autonomy and the post-work/session-end flow.
- `EquipmentDressTracker` tracks the equipment jobs that belong to one dress
  attempt and can cancel them.
- `EquipmentTransferService` stores a replaced primary/apparel or drops it near
  the pawn when storage fails.
- `EquipmentExecutionService.DropNonRequiredInventory` remains manual UI cleanup.
- `InventoryCleanupService` releases non-required inventory on Equip Now,
  autonomous Equip Now and post-work restore, using PUAH when detected or a
  grouped cleanup job otherwise. Post-work passes `trimExcess`, explicit
  work-only defs, next-WorkType required defs and the session origin.
- `PendingWorkRestore` is persisted in `PawnWorkOrder` (policy schema 10) and
  drives the `EndCurrentJob` hook, pre-work cancellation and the autonomy
  restore pass.
- The anchor is the work-session storage reference; it is not a new container.

## Post-work contract

`PendingWorkRestore` is persisted in `PawnWorkOrder`, scoped to the pawn and
work type. It is not a static `Pawn`/`Thing` cache. It stores the ended WorkType
def name, session map id, equipment session identity, optional anchor thing id,
session origin cell, recorded tick and grace-until tick; normalization clears
invalid/blank sessions.

On work end, the implemented flow is:

1. Record the ended WorkType, session map id, session identity, nearest
   compatible anchor and session origin; set the 300-tick grace deadline.
2. Wait for the grace window and a safe, non-work, non-need state, then run the
   normal equipment plan (apparel -> primary -> inventory) with the ended
   WorkType tag excluded, restoring the civilian/normal outfit and primary.
3. Run inventory cleanup: required items stay, work-only WorkType items go to
   the nearest compatible anchor, non-WorkType leftovers go to a cleanup
   basket/storage per the destination order, and surplus of required stacks is
   trimmed to the plan target.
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
civilian/normal plan first
-> work-only inventory and tools
-> anchor-compatible storage
-> origin-side storage
-> unlocked ground near the session origin
```

Never delete an item because a destination is full. Keep required, forced,
mandatory, emergency, default and next-WorkType items.

## Inventory cleanup implementation

`InventoryCleanupService` runs after the equipment plan on Equip Now, autonomous
Equip Now and post-work restore, never before the work plan and not on ordinary
pre-work.

It ignores items that are still required by:
- a positive inventory target;
- a selected apparel/primary plan;
- a primary alternative;
- the next queued WorkType's configured set (plus explicit next-WorkType keep
  defs).

When PUAH is detected at runtime, those non-required items are registered with
`CompHauledToInventory`; the unload request is queued only after the dress jobs,
so PUAH cannot unload before the outfit is worn. Ordered Work does not duplicate
the hauling.

Without PUAH, one cleanup job per accepted destination cell walks there,
reserves the cell, and places the inventory stack directly:
- WorkType-sourced items go to the nearest compatible anchor storage; if no
  compatible anchor exists they are kept, never thrown;
- other items go to the nearest anchor with `Allow cleanup drops at this anchor`;
- if no release anchor storage is available they use map-wide accepting storage;
- only when no storage accepts an item is it dropped at the pawn (or the
  recorded session origin for post-work restore).

Cleanup runs after the dress jobs and is skipped while working, with queued
work, drafted, downed, in a mental state, or under a player-forced job. Worn
pieces are targeted only when a queued removal/store job can move them;
work-only clothing replaced by a storing wear job is routed to the work anchor.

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
- release work-only resources and tools (routed to the work anchor when one
  exists, otherwise kept rather than thrown);
- trim surplus of required stacks to the target with `SplitOff` into a
  non-merging stack; the release quantity comes from the pure
  `PendingWorkRestoreRules.SurplusToRelease` rule;
- try anchor storage first, then origin-side storage, then unlocked ground near
  the origin;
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
- if the mod is absent, the same path uses vanilla storage/drop.

The anchor is the basket. No new basket building is introduced.

## Failure cases

- anchor full: next anchor, origin storage, unlocked ground;
- anchor unreachable: same fallback; do not hold items forever;
- map destroyed or pawn teleported: discard session, restore only what is
  already worn/equipped;
- work interrupted: cancel pending restore and let the next pre-work decide;
- sleeping/eating: do not swap clothes; use grace and wake/next-work triggers;
- missing mod Def: keep the name in the save, skip it at runtime, resolve again
  when the Def returns;
- Simple Sidearms owns the hand: restore apparel/inventory normally, but do not
  emit primary equip jobs against Sidearms' hand.

## Test plan

Automated pure coverage now asserts the post-work rules:

- grace deadline and elapsed check (`PendingWorkRestoreRules.GraceUntil`
  `GraceElapsed`, 300 ticks);
- same-WorkType cancel/keep, different-WorkType cancel/replace and no-work
  restore decisions (`ResolveWorkStart`);
- map change and missing recorded anchor discard (`ShouldDiscardSession`);
- sleeping/downed/drafted/mental/short-need mutation gates and sleep/eat/idle
  job classification;
- required-stack surplus math (`SurplusToRelease`) and policy schema 10.

Runtime/in-game validation remains pending for the job/hook scenarios:

1. End a WorkType and go idle: restore normal outfit after grace.
2. Sleep/eat immediately after work: no undress; restore after waking/long idle.
3. Same WorkType again: keep work setup, no swap loop.
4. Different WorkType: old restore is cancelled, new pre-work wins.
5. Anchor full/unreachable: item goes to next storage or unlocked ground.
6. Work-only resource/tool: released; mandatory/default/next-WorkType item kept.
7. PUAH enabled: released item is hauled normally; no API call/no double job.
8. PUAH absent: same cleanup works through vanilla.
9. Map change/anchor missing: pending session is discarded safely.
10. Missing Def: no broken job; resolves when the mod returns.
