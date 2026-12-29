# Emergency equipment intent API (draft clothing without draft)

Status: implemented / owner-confirmed latest DLL validation generally (2026-12-29). External-caller auto-dress remains to verify when the future Security mod consumes the API (a future Security-integration scenario, not an invented itemized test and not marked done). Owner requested a way to activate the Emergency ("draft") equipment sets without vanilla draft so pawns dress themselves, with a public API other mods (notably the future Security mod) can call to signal emergency intent.

## Specs

- S1 (owner request, 2026-12-29):
```
comprobado, sin problemas dentro del juego, que seguiria?
quisiera agregar una forma de que sin draft, los peones se les active el vestuario de draft para que se vistan. que api se dejo disponible? actualmente solo esta activo de modo draft, pero cuando integremos el mod de seguridad, sera necesario una api para compatibilidad y otros mods para capturar la intención.
```
- S2 (owner scope choice, 2026-12-29): API-only + auto-dress, no new UI or persistence:
```
API pública + auto-vestido, sin UI
```
  - The API is runtime/session state keyed by caller source; no new save field, no manual UI toggle.
  - External intent is combined with vanilla `Pawn.Drafted` (effective Emergency active = drafted OR external intent) so existing draft behavior stays unchanged.
  - When external intent is active on a non-drafted colonist, existing autonomy/pre-work planning must see Emergency sets active and dress the pawn; clearing intent returns to normal planning. No per-frame scanning; use existing 180-tick autonomy path and plan-cycle state invalidation.

## Constraints

- Public API follows the `SafeZoneApi` precedent in `OrderedWork.Services`: guarded inputs (null pawns/empty sources), source-keyed multiple callers, error-isolated event subscribers, no hard dependency needed by callers beyond referencing `OrderedWork.dll` (optional/reflection-friendly).
- No static `Pawn` retention: use `ConditionalWeakTable` for per-pawn intent state; reset on new game/load/cleanup like other runtime trackers; no Scribe field.
- No UI changes, no localization changes unless an API-facing message is unavoidable (prefer none).
- Preserve vanilla draft behavior, WorkType/Principal/Mandatory/overrides, Focus/Scheduler, zones, and inventory rules.

## Tasks

- T1 | Pure rules + runtime intent service + public `OrderedWork.Services` API + tests.
- T2 | Wire effective Emergency active into plan/tag analysis, plan-cycle state hash, and game lifecycle reset; verify auto-dress path via source guards.
- T3 | Docs/task reconciliation, `pwsh scripts/verify.ps1`, runtime test checklist.

## Implementation

- T1 done: `Source/OrderedWork.Core/EquipmentEmergencyRules.cs` (pure `IsEmergencyActive(drafted, hasExternalIntent) => drafted || hasExternalIntent`, `NormalizeSource` trim/blank-null), `Source/Services/EquipmentEmergencyService.cs` (`ConditionalWeakTable<Pawn, State>` per-pawn source-keyed `Dictionary<string, int>` OrdinalIgnoreCase reference counts; idempotent `Set`, reference-counted `Request` returning a disposable weak-pawn subscription, `Release`/`Clear`/`ClearAll`/`ResetAll`; invalid pawn/source no-ops; change event only on external-intent false↔true flip with args `Pawn`/`ExternalIntentActive`/`EmergencyActive`, handler exceptions isolated per invocation with `Log.ErrorOnce`), and public `Source/Services/EquipmentEmergencyApi.cs` (`OrderedWork.Services.EquipmentEmergencyApi`: `IsEmergencyActive`, `HasEmergencyIntent`, `SetEmergencyIntent`, `RequestEmergencyIntent`, `ClearEmergencyIntent`, `ClearAllEmergencyIntents`, `EmergencyChanged`; public `EquipmentEmergencyChangedEventArgs` with internal setters; XML docs for external consumers/source/runtime semantics).
- T2 done: `EquipmentPlanBuilder.Build` computes `EquipmentEmergencyService.IsEmergencyActive(pawn)` and passes it to `EquipmentResolutionContext` `emergencyActive` and `EquipmentTagAnalysis.Analyze`; `EquipmentDressTracker.EquipmentStateHash` adds `e|1`/`e|0`; `EquipmentActionAvailability.HasAssignedSet` already counts `emergencyEquipmentSetIds`; auto-dress uses existing 180-tick `EquipmentAutonomyService` and `EquipmentPreWorkService` (no new tick loop); `EquipmentEmergencyService.ResetAll()` wired into `OrderedWorkGameComponent` constructor/LoadedGame/StartedNewGame/Cleanup and `SaveCleanupService.InvalidateAfterSaveCleanup`; no UI/localization/Scribe/schema changes.
- T3 done: tests first in `Tests/OrderedWork.Tests/Program.cs` (`TestEquipmentEmergencyRules`, `TestEquipmentEmergencyApiAndWiringSourceGuards`); `pwsh scripts/verify.ps1` build 0 warnings/0 errors, tests 522→524, localization 0 errors/0 warnings; docs added `docs/reference/equipment-intent-api.md` and reconciled assignments/features/how-to/docs map/README/STATUS/CHECKLIST/CHANGELOG.

## Evidence

- RED: `pwsh scripts/verify.ps1` — tests build failed on missing `EquipmentEmergencyRules`/`EquipmentEmergencyApi` types (CS0103/CS0246), as intended before implementation.
- GREEN: `pwsh scripts/verify.ps1` — build 0 warnings/0 errors (OrderedWork and OrderedWork.Core; Tests has pre-existing CS8632 warnings), all 524 tests passed, localization 0 errors/0 warnings.
- Wiring source guards pin: public API method/event/args signatures, weak-keyed reference-counted service markers and event isolation, effective Emergency in plan builder/tag analysis, `e|` token in `EquipmentStateHash`, lifecycle/save-cleanup `ResetAll`, no PawnWorkOrder/Scribe/UI/localization additions, Emergency ids counted by `HasAssignedSet`, and existing 180-tick autonomy path.

## Runtime validation

Owner confirmation (2026-12-29): latest DLL runtime validation is owner-confirmed generally, covering Emergency equipment intent API build compatibility in the latest DLL (not itemized per scenario). External-caller auto-dress remains to verify when Security consumes the API. The itemized checklist below was not individually tested by the owner and is retained for that future Security integration.

- [ ] Assign an Emergency set to an undrafted colonist in a throwaway colony; hold a request via `EquipmentEmergencyApi.RequestEmergencyIntent(pawn, "Security")` (or `SetEmergencyIntent`) and verify the pawn dresses the Emergency set on the existing 180-tick autonomy path or next work start through vanilla jobs.
- [ ] Clear intent (`Dispose`/`ClearEmergencyIntent`/`ClearAllEmergencyIntents`) and verify the plan-cycle cache replans back to normal and Emergency returns to Paused.
- [ ] Verify multiple source tokens are independent (disposing one keeps other active) and invalid inputs are no-ops.
- [ ] Verify `EmergencyChanged` fires only on external-intent false↔true flips with correct `ExternalIntentActive`/`EmergencyActive`, handler exceptions do not break state, and vanilla draft behavior remains unchanged with no intent.
- [ ] Reload a save and verify intent state is not persisted (mods must reapply).

## Log

- L1. Owner confirmation (2026-12-29): latest DLL runtime validation owner-confirmed generally (Emergency equipment intent API build compatibility in the latest DLL); external-caller auto-dress behavior remains to verify when the future Security mod consumes the API and is not marked done. Release version 0.3.0 and the missing `OrderedWork.Config.Common.Cancel` localization fix recorded in current docs.

## Risk

Risk: none (scoped additive public intent API; draft behavior preserved when no intent is set; pure rules/source guards added; latest DLL validation owner-confirmed generally 2026-12-29; external-caller auto-dress remains to verify when Security consumes the API).
