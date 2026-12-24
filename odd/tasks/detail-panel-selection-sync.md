# Detail panel selection sync

Status: Implemented in code/tests — runtime validated by user on latest DLL (2026-12-24).
Audited 2026-12-24 (current suite 372 at initial delivery, build/localization clean): pure rule + UI wiring complete; runtime in-game validation confirmed by user on the latest DLL ("sobre los dll actuales, ya probe y funcionan correctamente toda las pruebas indicadas").
Follow-up 2026-12-24 (current suite 373, build/localization clean): `<`/`>` navigation tooltips append the current vanilla bound hotkey with plain fallback.

## Specs

- S1: User request (verbatim): "me interesa que ... agregues una pequeña funcionalidad para detail panel. que cuando se intercambia entre colonos, lo cual selecciona al personaje, usando las teclas rapida: el panel detail tambien intercambie de manera bidireccional. asi es mas comodo buscar el pandel de detalle de cada peon."
- S2: Detail → world selection keeps working: Find/step and `Dialog_PawnPicker` switch the detail pawn and select it through `Find.Selector.ClearSelection()`/`Select`, with no selection feedback loop.
- S3: World → Detail selection follows only a single selected object that is a pawn, is an eligible detail colonist (`!Dead && IsFreeColonist && Spawned`, same rule as `BuildDetailPawnList`) and differs from the current detail pawn; empty, multiple, non-pawn, ineligible and same pawn selections keep the current pawn.
- S4: Following a world selection uses the same state reset and list/index rebuild as `SetPawn` but does not reselect the world; the selector-sync guard suppresses loop suppression while Detail pushes its own selection. A null/dead current pawn is replaced by an eligible selected colonist.
- S5: Pure decision logic stays in `OrderedWork.Core` (`DetailSelectionSyncRules`); RimWorld selector access stays in `Dialog_WorkControlDetails`. No new localization keys, no static pawn/thing caches and no per-frame allocations beyond the simple selector read.

## Tasks

- [x] T1. Add test-first pure rule coverage for empty/none, non-pawn, multiple, ineligible, same, eligible/different and sync-guard suppression — S3, S5. Route: inline. Commit ownership stays with parent.
  - RED: `TestDetailSelectionSyncRules` failed to compile with CS0103 missing `DetailSelectionSyncRules`.
  - GREEN: `Source/OrderedWork.Core/DetailSelectionSyncRules.cs` added and `Dialog_WorkControlDetails` wired through the rule.
- [x] T2. Wire world-selection following into `Dialog_WorkControlDetails` before drawing, shared `ApplyPawn(selected, selectWorld)` reset path, `SetPawn` delegates with `selectWorld: true`, world follow uses `selectWorld: false` and the `syncingDetailSelection` loop guard — S2–S4. Route: inline.
- [x] T3. Update docs and test counts — S1–S5. Route: inline.
  - Updated `docs/reference/work-control.md`, `docs/how-to/use-work-control.md`, `docs/reference/features.md`, `docs/README.md`, `README.md`, `STATUS.md`, `CHECKLIST.md` and `CHANGELOG.md`; suite 372.
- [x] T4. Verify: `pwsh scripts/verify.ps1` passed with build 0 warnings / 0 errors, 372/372 tests and localization 0 errors / 0 warnings. No commit/DLL copy.
- [x] T5. Runtime in-game validation: switch colonists with vanilla Next/Previous colonist hotkeys while Details is open and confirm the panel follows both ways without flicker or reselect loop. Route: user-confirmed 2026-12-24 on latest DLL ("sobre los dll actuales, ya probe y funcionan correctamente toda las pruebas indicadas").

## Log

- L1: 2026-12-24 — implemented bidirectional detail selection follow per S1–S5. `DetailSelectionSyncRules.ShouldFollowSelection(syncSuppressed, selectedCount, selectedIsPawn, selectedIsEligibleColonist, selectedIsCurrentPawn)` returns true only for `!syncSuppressed && selectedCount == 1 && selectedIsPawn && selectedIsEligibleColonist && !selectedIsCurrentPawn`. `Dialog_WorkControlDetails.SyncDetailPawnToWorldSelection()` runs at the start of `DoWindowContents` before the unavailable-pawn guard, reads `Find.Selector.SelectedObjects`/`SingleSelectedThing as Pawn`, shares `IsDetailColonist` with `BuildDetailPawnList`, and calls `ApplyPawn(selectedPawn!, selectWorld: false)`. `SetPawn` delegates to `ApplyPawn(selected, selectWorld: true)`, which resets `workPanel`, schedule, focus, equipment, zone state and scrolls, rebuilds the list/index and wraps `Find.Selector.ClearSelection()`/`Select` in `syncingDetailSelection` try/finally. Test-first RED (CS0103 missing rule) then GREEN: build 0 warnings / 0 errors, 372/372 tests, `pwsh scripts/verify.ps1` localization 0 errors / 0 warnings. No new localization keys; no static caches; no commit/DLL copy.
- L2: 2026-12-24 — user runtime approval on latest DLL: all indicated tests work correctly. Follow-up request: make Details navigation button tooltips more explicit that the action also works via hotkeys/access keys. Implemented `Source/OrderedWork.Core/DetailNavigationTooltipRules.cs` (`FormatTooltip` with blank/invalid fallback), `UiKeyBindings.BoundKeyLabel` (reads live `KeyBindingDef.MainKeyLabel`/`MainKey` from current `KeyPrefs`; null/unbound/blank/exception fallback), and `Dialog_WorkControlDetails.DrawPawnNavigation` uses `KeyBindingDefOf.PreviousColonist`/`NextColonist` + localized `OrderedWork.Main.HotkeyTip` (EN `{0} (hotkey: {1})`, ES/ES-LatAm `{0} (tecla rápida: {1})`) for `<`/`>`, leaving Find tooltip and navigation behavior unchanged. Test-first `TestDetailNavigationHotkeyTooltips` observed RED (CS0103 missing rule) then GREEN: 373/373 tests, localization 0/0 (`pwsh scripts/verify.ps1`).
