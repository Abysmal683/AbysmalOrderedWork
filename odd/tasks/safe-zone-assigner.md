# Safe zone assigner (research + design first)

## Status
Implementation done (Phase 2, commit `e666693`, suite 222). The original design proposal is kept below; the implemented surface is summarized in Round 28.

## User request (verbatim summary)
Extra in Zone module inspired by mods like AAAA: assigner of safe zones configurable with simple API connectable to other elements. Configure up to 5 safe zones per pawn (default personal or global or both like tag editor). When a safe zone loses "safety", pawn falls back to the next. Safety detected via RimWorld API (+ possibly web/mod ideas). Evaluate with weights (distance, danger [enemies, temperature, environment]) instead of pure priority order. Draft mode: should not influence (avoid "elements outside safe zone" issues) — undrafted pawns only. Evaluate comparable mods to improve the design.

## Tasks
- T1 | Research RimWorld APIs (AreaManager/Area/safe area checks, threat/danger, temperature/environment, distance) and comparable mods; write design proposal (data model, personal/global/both override, 5-zone list, weights/draft rule, safety evaluation, API surface). Done (design proposal below).
- T2 | Implement after design approval. Done (Round 28, S1-S4, commit `e666693`; 9 new pure tests, suite 222).

L1. User clarified: "web" = research similar cases on the internet; if reviewing other mods, read their licenses to avoid detrimental licenses for development — explicitly open licenses are fine. Do not copy code from closed/unclear-license mods; design independently from API docs + open-license references.
L2. Design proposal recorded (Phase 2 after zones unification Phase 1, done in `a61f614`): global default + per-pawn inherit/own override, up to 5 safe zones per pawn, configurable global weights (danger/enemies 40, temperature 25, environment 15, distance 20), event + periodic ~250-tick cached triggers, draft skip, comparable AAAA threat/restore behavior designed independently with no code copied. Implementation remains pending design approval.
L3. Round 28 implementation done (commit `e666693`, suite 222): `Source/OrderedWork.Core/SafeZoneRules.cs` (pure evaluator), `Source/Config/SafeZoneStore.cs` (`Config/OrderedWork/safe-zones.json`, max 5 normalized entries, schema 1, cached), additive `PawnWorkOrder.safeZoneMode`/`safeZoneKeys` (+ `PolicyValidation.NormalizeSafeZoneKeys`), `OrderedWorkSettings` weights (`safeZoneDangerWeight` 40, `safeZoneTemperatureWeight` 25, `safeZoneEnvironmentWeight` 15, `safeZoneDistanceWeight` 20, clamped 0..100, read via `CurrentSafeZoneWeights`), `Source/Services/SafeZoneService.cs` (`SafeZoneTrigger` kinds `Manual`/`Draft`/`Undraft`/`Threat`/`MapChange`/`Spawn`/`Load`/`Periodic`, `SafeZoneTriggers.Notify`, cached per-map threat snapshots, scoring danger/temperature/environment/distance, apply only to undrafted free colonists, 250-tick tick), `Source/Services/SafeZoneApi.cs` (`Evaluate`/`ApplySafeZone`/`EffectiveKeys`/`RegisterRule`/`RegisterEvaluator`/`UnregisterRule`/`ClearRules`/`SafeZoneChanged`), `OrderedWorkGameComponent` hooks (`SafeZoneService.Reset()` in the component constructor, `LoadedGame` and `StartedNewGame`; `Notify(Load)` in `LoadedGame`, `Notify(Spawn)` in `StartedNewGame`; `SafeZoneService.Tick()` every 250 ticks in `GameComponentTick`), Zone Manager global Safe zones section, Details Zone tab per-pawn Inherit/Own override, General settings Safe zones section with 4 weight sliders, and EN/ES/ES-LatAm parity for the new keys. Pure tests: `TestSafeZoneWeights`, `TestSafeZoneWeightedScore`, `TestSafeZoneScoreHelpers`, `TestSafeZoneSelectionKeepsSafeCurrent`, `TestSafeZoneSelectionBestAndTieBreak`, `TestSafeZoneSelectionFallback`, `TestSafeZoneGuards`, `TestSafeZoneEffectiveList`, `TestSafeZoneKeyNormalization`. In-game behavior (threat snapshot area switches, draft skip, designator/invert flows) remains to be validated at runtime.

## Design proposal (decisions L2)

Decisions: Phase 2 (after zones unification Phase 1); list scope = global default + per-pawn override (inherit global / own list, like tag editor); weights configurable globally in mod settings (defaults: danger/enemies 40, temperature 25, environment 15, distance 20); triggers = events + periodic ~250 ticks cached.

### Data
- Global list: up to 5 `SafeZoneEntry` (mapUniqueId, areaId/areaUniqueId, areaLabel, enabled) stored in global config (per-save scoping may come with the future per-save task).
- Per-pawn override: `PawnWorkOrder` field (e.g. safeZoneMode inherit/own + own list max 5), normalized/additive migration.
- Weights: mod settings ints/sliders (danger, temperature, environment, distance), defaults 40/25/15/20, clamped.

### Evaluation (pure Core, testable)
- `SafeZoneContext` per candidate: danger score (hostiles near/inside area from map.attackTargetsCache/map.mapPawns hostile pawns, manhunters, fire), temperature score (GenTemperature/room vs comfort range), environment score (RoofGrid roofed/outdoors, GlowGrid darkness, TerrainDef walkability), distance score (pawn/area distance, Normalize). Weighted sum -> 0..1 safety score.
- Selection: if current zone is unsafe (danger above threshold / score below safe threshold), evaluate remaining candidates; choose highest weighted score; preserve list order as tie-break (priority fallback). If none safe, stay/fallback to safest candidate policy (config: keep last safe vs best score) — default keep best candidate.
- Draft rule: skip evaluation/assignment while `pawn.Drafted` (draft has no influence, avoids "outside safe zone" drafts); only free colonists (non-prisoner, spawned, current map, no mental break), map guards (no world/caravan).
- Cost: no per-frame work; cache per map/tick, refresh on triggers, evaluate at most once per trigger/period per pawn.

### Triggers + comfortable API
- Trigger kinds: draft/undraft, threat/raid/manhunter/hostile change, map change/spawn/load, periodic (~250 ticks).
- API surface in Services: `SafeZoneTriggers.Notify(SafeZoneTrigger kind, Map? map = null)` callable by other modules/harmony patches; `SafeZoneApi.RegisterEvaluator(...)` optional extra rule hook; `SafeZoneApi.Evaluate(pawn, force)`; `SafeZoneApi.ApplySafeZone(pawn)`; event/callback `SafeZoneChanged`. Others can hook without touching internals.
- Comparable mod (research): AAAA (Allowed Area Automatic Adapter) auto-switches allowed area on threats (raiders, manhunter packs, predators, hostile pods, mech clusters, insect hives) and restores when clear; no code copied (license unknown/closed) — design independent.

## Round 28 — Fase 2 implementation

S1. Global safe-zone list (up to 5 zone keys from ZoneDefinition) stored in config; per-pawn override in PawnWorkOrder (mode inherit/own list, max 5, additive scribe/normalize).
S2. Core SafeZoneRules pure evaluator: candidate context scoring (danger/enemies, temperature, environment, distance), normalized scores + weights from OrderedWorkSettings (danger 40, temperature 25, environment 15, distance 20, clamped), selection with list order tie-break/fallback, draft skip, free-colonist/map guards.
S3. Services SafeZoneService + triggers/API comfy: SafeZoneTriggers.Notify(SafeZoneTrigger kind, Map? map), SafeZoneApi (Evaluate/ApplySafeZone/RegisterRule/event SafeZoneChanged), periodic ~250 ticks via OrderedWorkGameComponent (cached, no per-frame work), apply allowed area for undrafted free colonists on map changes/threat changes/draft changes.
S4. UI: Zone Manager global safe-zone list section (add zone key, reorder, enable, remove, max 5); Details Zone tab per-pawn override (Inherit global vs Own list); General settings sliders for weights.

Status: S1-S4 done in `e666693` (suite 222). Implementation: `SafeZoneRules` keeps a safe current zone, otherwise picks the best weighted score with list-order tie-break and configurable fallback (`BestScore` default / `KeepCurrent`); `SafeZoneService` refreshes cached threat snapshots on threat/periodic/load/spawn/map triggers, detects draft and map-signature changes from the 250-tick tick, and raises `SafeZoneChanged`; per-pawn `safeZoneMode` defaults to `Inherit` and invalid modes reset on normalize.

## Round 29 — Safe-zone section refinement + bug

S5. Zone Manager safe-zone editor expands dynamically up to 5 entries; entry dialog/controls sit next to the name; no checkbox; left drag reorders, right-click removes; hover (no selected state) + state + tooltip: state colors red = zone missing/no area or no space, blue = in order; tooltip explains. Data keyed by map name (evaluate/implement storage per map name so behavior in other maps is explicit), show what is stored.
S6. Bug: pawns enter safe zones without any reason (experimental behavior); assignments must only occur on real triggers (danger/threat/draft/periodic check with safety need), not random/without cause; verify safe selection and restore logic.
S7. Colors: state blue = resolved area exists and list OK; red = missing zone/no area.

Status: S5-S7 done in `bc9dcd4` (suite 229). `SafeZoneStore` schema 2 stores `Maps[] { MapName, Entries[] }` keyed by map name (trimmed, case-insensitive, max 5 entries per map, `Enabled` forced true); a legacy schema-1 list migrates only to the current map name and is dropped when no concrete map is available (`SafeZoneRules.NormalizeMapLists`/`EntriesForMap`/`WithMapEntries`). `SafeZoneRules.ResolveEntryState` returns `Ok`/`MissingZone`/`MissingArea`/`NoSpace`; `SafeZoneRules.ShouldAssign` + `SafeZoneService.ShouldApply` (with `ThreatPresent`) make a matched safe current zone a no-op, fall back from a matched unsafe current zone, and require a real threat need when the pawn has no current safe-zone match (calm periodic checks no longer assign). The Zone Manager safe-zone section now sizes dynamically (`ZoneManagerMetrics.SafeZoneSectionHeightFor(entryCount)`), shows the map name in its title and tooltips, and its hover-only rows drop the checkbox and ↑/↓ buttons for a `▾` picker next to the name, left-drag reorder (`UiDragState("safe-zone")`), right-click remove and blue `UiColors.SafeZoneOk` / red `UiColors.SafeZoneInvalid` state borders. New pure tests `TestSafeZoneMapStorage`, `TestSafeZoneEntryState`, `TestSafeZoneAssignmentDecision`, `TestSafeZoneSelectionStableAfterSwitch`.

L4. Round 29 done (commit `bc9dcd4`, suite 229): per-map-name safe-zone storage (schema 2 with legacy migration to the current map only), dynamic drag list with blue/red entry states, state/picker tooltips, and threat-gated `ShouldAssign` so pawns no longer enter safe zones without a real trigger need.

## Round 31 — Home default, drag rows and map-switch refresh

S8. Safe zones default to `[Home]` for maps without a stored list, but the player can remove Home and an explicit empty list stays empty; Home remains addable and resolves to the map's `Area_Home`. Technical vanilla areas are never safe-zone candidates. Safe-zone rows keep no per-row buttons: label-only rows left-drag reorder and right-click remove, `Add (n/5)` stays; switching maps refreshes the list.

Status: S8 done in `425ef4a` (suite 234). `SafeZoneRules.HomeKey`/`IsHomeKey`/`DefaultMapEntries`/`HasStoredMapList`/`EffectiveMapEntries` (explicit empty preserved; `WithMapEntries` stores empty lists), `SafeZoneStore.CopyEffectiveEntriesForMap` and `ZoneAssignmentService.ResolveSafeZoneArea`/`SafeZoneCandidates`/`EnsureDefinitionForArea`; Zone Manager `EnsureSafeZoneEntries` cache keys on map name and `SafeZoneStore.Version` and resets on map switch, and Details own-list rows use `UiDragState("pawn-safe-zone")` with right-click remove. Removed dead `SafeZoneStore` aliases `Load`/`CopyEntriesForMap`/`InvalidateCache`/`Save` and dead safe-zone row keys. New pure test `TestSafeZoneHomeDefault` (plus `TestZoneTechnicalFilter`); suite 234.
