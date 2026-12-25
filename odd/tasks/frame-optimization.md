# Frame optimization

Goal: remove per-frame profile IO and lane rebuilding.
Status: Complete — implemented and user-confirmed at runtime (2026-12-24; no issues observed).
Audited 2026-12-24 (suite 510, build/localization clean): implementation complete and user-confirmed at runtime; historical notes preserved.

## Applied

- [x] Cached active profile and selected profile name with invalidation.
- [x] WorkGiverOrderService uses the cached active profile.
- [x] WorkControlRows lane cache keyed by PawnWorkOrder.orderVersion, refreshed at most every 60 ticks for capability changes.
- [x] SetOrder increments the runtime order revision.
- [x] Documented frame vs tick boundaries.

- [x] Optional UI refresh interval (`uiRefreshIntervalTicks`, default 60, clamp 15..250, missing/invalid -> 60) with pure `UiRefreshRules`, General → Work Control slider and EN/ES/ES-LatAm keys.
- [x] View snapshot TTLs replaced with `OrderedWorkSettings.UiRefreshIntervalTicks`: lane cache, filtered colonist cache (actual cached return restored on matching signature + freshness), Details equipment catalog/pawn plan, Work Panel skill tooltips and `StatTooltipService`; gameplay/job/store TTLs untouched.
- [x] Stopwatch frame timing under `OrderedWorkLogCategory.WorkControl`: total + top/filter, palette, grid phases aggregated into one InvariantCulture summary per 250 frames or 60 ticks; no timing/allocation work when disabled; timing failures swallowed.
- [x] Pure tests for refresh rules, snapshot reuse, elapsed conversion and frame timing accumulator; suite 343.

## Next

- [x] Work Control filter snapshot.
- [x] Details Overview snapshot.
- [x] Optional UI refresh interval.
- [x] Stopwatch logging under the WorkControl category.
- [x] Runtime frame-time check with a large colony (user-confirmed at runtime 2026-12-24; no issues observed).

## Log

- L1: Added `UiRefreshRules` + `FrameTimingAccumulator`/`FrameTimingRules` with RED (compile errors for missing types) then GREEN; fixed one test arithmetic expectation (`ElapsedMilliseconds(100,600,200) == 2500ms`) and reran all 343 tests passing.
- L2: Persisted `uiRefreshIntervalTicks` default 60 with Scribe key `uiRefreshIntervalTicks`, load/save/read clamp via `UiRefreshRules.ResolveInterval`; General → Work Control slider resolves before display and clamps after input; tooltip states view snapshots only, never game logic/jobs.
- L3: Replaced hardcoded 60-tick view TTLs; `GetFilteredColonists` now returns `cachedFilteredColonists` when signature matches and `UiRefreshRules.IsSnapshotReusable` is fresh, rebuilding on filter change, expiry or clock reset/new game.
- L4: `DoWindowContents` timing path enabled only by one `IsLogEnabled(WorkControl)` check; measures total and top/filter, palette, grid phases with `Stopwatch.GetTimestamp`/pure conversion; emits one aggregated summary through `DebugLog(..., WorkControl)` per 250 frames or 60 ticks.
- Evidence: `dotnet build Source/OrderedWork.csproj -c Release` 0 warnings/0 errors; `dotnet run --project Tests/OrderedWork.Tests/OrderedWork.Tests.csproj -c Release` 343/343 pass; `pwsh scripts/verify.ps1` build 0 warnings/0 errors, all tests passed, localization verification passed: 0 errors, 0 warnings.
- Next: run the large-colony frame-time check in-game with `Work Control` logging on; confirm the summary cadence/values and that gameplay/job/store timings are unaffected.