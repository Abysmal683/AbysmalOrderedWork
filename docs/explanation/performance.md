---
title: performance
owner: TBD
sources:
  - docs/explanation/performance.md
verified: 9ba4402
status: stale
---

# Frame-time and update strategy

Last reviewed: **2026-12-23** (frame optimization pass: optional UI refresh interval and Work Control timing logs).

The mod must not tie gameplay rules to frame rate. UI draw runs every frame; work rules run on ticks or explicit events.

## Applied

### Cached active profile

`WorkConfigStore.LoadCachedActive` caches the active profile and selected profile name. Saves, pending writes and profile selection invalidate it.

### Work Control lane cache

`WorkControlRows.BuildLane` caches the ordered `WorkTypeDef` list per pawn by `PawnWorkOrder.orderVersion`. The cache also refreshes at most every `AbysmalOrderedWorkSettings.UiRefreshIntervalTicks` (default 60, range 15..250) through `UiRefreshRules.IsFresh`.

### Work Control filter snapshot

`GetFilteredColonists` caches the filtered pawn list by search text, Work filter, invert flag, scope, sort direction, filtering flag and colonist count. It returns the cached list only while the signature matches and `UiRefreshRules.IsSnapshotReusable`/`IsFresh` reports it fresh; filter changes, expiry, a negative cache tick and backward clock jumps (clock reset/new game) rebuild it.

### Equipment catalog

`EquipmentCatalogBuilder` caches catalog snapshots by body, apparel policy ID and a hash of allowed def names. Entries are cleared on game load/start and capped at 32 with FIFO eviction.

### Equipment sets

`EquipmentSetStore.LoadCached` uses a 250-tick TTL. Saves and deletes invalidate it. The gizmo uses the cached list.

### Equipment badges

The current-gear badge map is cached by pawn, `orderVersion` and 60 ticks. Equipment assignment/override changes invalidate it.

### Equipment runtime

Execution uses `ListerThings.ThingsOfDef`, vanilla reservations, one bounded resolver pass and no per-tick re-equip loop. Pre-work only runs from `StartJob`; cancellation only from `EndCurrentJob`.

### Equipment stock search order

`ListerThings.ThingsOfDef(def)` is the cheapest entry point: it is a def-indexed
lookup, not a map scan. The recommended filter order is:

```text
def index
→ Spawned / Wearer / forbidden
→ search area distance
→ apparel policy Allows
→ CanReserve
→ quality/durability/protection ranking
→ CanReach only for the first ranked usable candidate
```

`CanReach` is pathfinding and must stay last; `GetStatValue` for protection is a
computed stat and should run after cheap filters, ideally cached by
def+stuff+quality within one search. Inventory and worn lists are small
in-memory sources and should be read before the ground search.

`FindAvailableApparel` and `FindAvailableEquipment` now run the area/policy/
reserve filters before sorting and call `CanReach` only while walking the
ranked candidates. The remaining inventory-haul helper still filters the full
list before sorting; keep it separate from candidate selection.

### Optional UI refresh interval

`AbysmalOrderedWorkSettings.uiRefreshIntervalTicks` is persisted (Scribe key `uiRefreshIntervalTicks`, default 60; missing keeps 60, positive values clamp to 15..250, invalid/missing resolved to 60) and exposed in Config → General → Work Control as `UI snapshot refresh interval: {0} ticks`. Pure `UiRefreshRules` owns the default/min/max constants, `ClampInterval`, `ResolveInterval`, `IsFresh` and `IsSnapshotReusable`. Only view snapshot caches use `AbysmalOrderedWorkSettings.UiRefreshIntervalTicks`: `WorkControlRows.BuildLane`, `GetFilteredColonists`, `Dialog_WorkControlDetails` equipment catalog and pawn plan caches, `WorkPanel` skill tooltips and `StatTooltipService`. Gameplay/job/backoff/store TTLs (600/300/250 ticks) stay independent; the setting never changes game logic or jobs.

### Work Control frame timing logs

When `AbysmalOrderedWorkMod.IsLogEnabled(AbysmalOrderedWorkLogCategory.WorkControl)` is true, `MainTabWindow_WorkControl.DoWindowContents` records total frame draw and top/filter, palette and grid phases with `Stopwatch.GetTimestamp()` and the pure `FrameTimingRules.ElapsedMilliseconds`. `FrameTimingAccumulator` accumulates frames, average/max totals and phase sums; every 250 frames or 60 ticks it returns one aggregated `WorkControl frame timing: ...` line (InvariantCulture, includes frame count, avg/max ms, phase averages and tick) emitted through `AbysmalOrderedWorkMod.DebugLog(..., AbysmalOrderedWorkLogCategory.WorkControl)` and resets. When the category is disabled only the category check runs: no Stopwatch reads, timing accumulation or allocations. Timing failures are caught and never break drawing. Clock resets drop the partial window. The runtime large-colony frame-time check remains pending.

### Existing tick budgets

`HourFocusService` runs once per 2500 ticks. VSE discovery retries every 300 ticks. Stat/skill tooltips cache for the configured UI refresh interval (default 60 ticks).

## Rules

- Game logic: ticks or explicit events.
- UI: revision checks, not FPS.
- Refresh settings may only affect view snapshots.
- A cache without a documented invalidation path is not allowed.
