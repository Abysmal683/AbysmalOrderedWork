# Scroll unification

Status: in progress. T1 closes the shared scroll core and pure rules; T2/T3 migrate every
surface; T4 runs the docs/build/localization/runtime pass.

Goal: one external-track scroll pane for local lists and dialogs.

## Specs

- S1: No permanent scroll exceptions; all scrollable surfaces refactor onto the shared scroll core.
- S2: Identical scrollbar visuals everywhere (thickness/track/thumb/hover from `WorkGridScrollView`), external tracks, reserve only on overflow where existing behavior allows.
- S3: Wheel contract fixed: plain wheel = vertical when vertically scrollable (fallback horizontal only when no vertical overflow); Shift+wheel = horizontal when horizontally scrollable (fallback vertical if no horizontal); direction must use real Shift (`Event.current.shift`/`UiKeyBindings.HorizontalScroll`), never `ModifierIncrement_10x`/`100x` (user keybinds bind 10x=Ctrl, 100x=Shift, which inverted axes); remove/fix the misnamed `ctrlWheel`/`ctrlOnly` flags.
- S4: Nested parent/inner scroll priority: innermost scrollable region under pointer handles the wheel first; outer page handles outside inner or when inner cannot scroll requested axis (Settings outer vs Profiles/SplitMerge/OrderEditor inner, Details/Equipment outer vs inner lists, WorkPanel outer vs inner lists, etc.).
- S5: Preserve drag/drop geometry, scroll state, wheel Ctrl-free usability, no per-frame allocation/log/disk; existing tests stay green.
- S6: Docs/task sync and runtime verification after all surfaces migrated.

## Tasks

- T1: Shared scroll core and pure rules. Done.
  - Add pure `Source/OrderedWork.Core/UiScrollRules.cs` for wheel axis/fallback, viewport gutter reservation, thumb geometry and nested-region ownership selection, with tests written first (RED).
  - Fix `Source/UI/WorkPanel/WorkGridScrollView.cs`: no keybind-based axis inversion; real Shift horizontal, plain vertical with horizontal fallback; keep external track drag/wheel input; one shared track/thumb drawing path with uniform thickness/colors and optional tooltip.
  - Refactor `Source/UI/Layout/UiScrollPane.cs` into the shared core: keep `Draw(...)` source-compatible and treat `ctrlWheel` as a deprecated no-op; add `Layout`/`DrawCustom` for clipped/manual surfaces; nested wheel priority; tracks after content and input before content; reset hook for nested state.
  - Update the scroll contract in `docs/reference/ui-layout-rules.md`.
- T2: Migrate every native/custom surface onto the shared core. Pending.
  - Settings global scroll vs Profiles/SplitMerge/OrderEditor inner surfaces, Details/Equipment outer vs inner lists, WorkPanel stacked view, WorkControlGrid, Palette, UiDragList, Focus strip, WorkType combo and every item under the old exception list.
- T3: Uniform scrollbar visuals and overflow-only gutters across migrated surfaces. Pending.
  - Apply `WorkGridScrollView` thickness/track/thumb/hover visuals and external tracks everywhere; reserve gutters only on overflow where existing behavior allows; preserve drag/drop geometry, scroll state and auto-hide behavior.
- T4: Final docs, tests, build/localization and runtime verification pass. Pending.
  - Sync all references/task docs, run full suite/build/localization, verify mouse wheel/Shift-wheel/nested/drag in game, then perform the second evaluation (user decision 5).

## Migrated

- [x] `UiScrollPane` wrapper.
- [x] Focus preset dialog.
- [x] Schedule preset dialog.
- [x] Work preset dialog.
- [x] Pawn picker.
- [x] WorkType dropdown.
- [x] WorkPanel Skills.
- [x] WorkPanel Stats (specialized and generic).
- [x] WorkPanel Unable WorkTypes.
- [x] Details Overview.
- [x] Schedule and Zone horizontal tracks when compressed.

## Deliberate native/custom exceptions (prior baseline; to be eliminated by T2/T3 per S1)

- [ ] Settings global scroll (`Listing_Standard`; not a local list).
- [ ] SplitMerge per-column scrollbars (special fixed columns).
- [ ] Details Overrides/Clothing (single text panel, no nested local list).
- [ ] Focus visible horizontal strip (horizontal behavior).
- [ ] WorkType combo custom thin bar (keyboard/Any row behavior).

## Verification

- [x] Build 0/0.
- [x] Core tests pass.
- [ ] Runtime scroll/wheel/shift-wheel check.

## Log

- Baseline: previous scroll unification migrated the listed wrappers and dialogs; prior exceptions were accepted as native/custom. Verification baseline had build 0/0 and core tests passing, with runtime scroll/wheel/shift-wheel check pending.
- T1 user decisions (verbatim):
  - "1. preferiria no acceptar exepciones, optaria refactorizar para volverlas mas manejables a futuro."
  - "2. sugiero que si se inspecciones los controles de tecla y la diferenciacion de padres y modulos internos con scroll. lo que e ido notando es que con shift se mueve de manera vertical y sin shift, el horizontal."
  - "3. optaria que el scroll bar se vea igual en todo los sitios, manteniendo el aspecto homogeneo."
  - "4. si, la correciones cuando este todo lo demas aplicado para hacer una sola pasada."
  - "5. el ultimo punto dependeria de las acciones de las anteriores, cuando finalices se realiza una segunda evaluacion."
- T1: Shared scroll core and pure rules implemented. `UiScrollRules` (axis/fallback, overflow/gutter layout, thumb geometry, nested owner selection) plus tests written first; RED focused run failed to compile before the rules existed; GREEN focused run passed all 349 tests. `WorkGridScrollView` now uses real Shift horizontal / plain vertical with fallback, removed the misnamed `ctrlOnly` flag and the increment-keybind path, and exposes one shared track/thumb drawing path with uniform constants/colors and optional tooltip. `UiScrollPane` keeps source-compatible `Draw` (`ctrlWheel` deprecated no-op), adds `Layout`/`DrawCustom`, deferred nested wheel priority with a balanced ancestor counter (no cross-frame geometry, `ResetScrollState` hook) and keeps track input before content and track drawing after content. `pwsh scripts/verify.ps1`: build 0 warnings / 0 errors, 349 tests passed, localization 0 errors / 0 warnings. Remaining surfaces remain for T2/T3; runtime verification remains pending T4.
