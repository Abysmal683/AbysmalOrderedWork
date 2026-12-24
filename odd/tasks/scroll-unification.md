# Scroll unification

Status: Complete — T1–T4 implementation/docs/build/tests/localization and user runtime scroll/wheel/Shift/nested/drag verification confirmed (last DLL behavior approved); closed by [measures-aesthetics.md](measures-aesthetics.md) T1.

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
- T2: Migrate every native/custom surface onto the shared core. Done (parts A `1f9d958b` + B `10b86e1b`).
  - Part A: Settings outer scroll, SplitMerge candidate lists (`DrawScrollableList`), Details outer scroll (`DrawScrollableTab`) and WorkPanel stacked outer scroll (`DrawStacked`) use `UiScrollPane.Draw`; `UiScrollPane.ResetScrollState()` is wired on game construction, `LoadedGame` and `StartedNewGame`.
  - Part B: Split/Merge giver and merge destination columns (`SplitMergePanel.Columns.cs` to `UiScrollPane.DrawCustom`, shared external track, dynamic overflow-only gutters, row-height scroll snap, local-coordinate rows and preserved drag/drop/gap/hover/target geometry; dead custom scrollbar helpers removed), `OrderEditorPanel` (shared local columns/rows with preserved reorder drag/preview/gap, 10-row cap and buttons; dead `OrderedWorkMod.HandleCtrlWheel`/`ApplyWheelStep` removed), `UiDragList` (`UiScrollPane.Draw`, vertical shared track/wheel, local rows, drag/gap/preview preserved), `WorkControlGrid` (`UiScrollPane.DrawCustom` with explicit right gutter and horizontal bar above the matrix, auto-hide, drag/drop and row/paint drawing preserved, raw `Widgets.BeginScrollView` removed), `WorkTypePaletteView` (horizontal-only shared core with auto-hide preserved, plain wheel horizontal fallback/Shift horizontal, uniform track, drag chips unchanged; palette height 88 = 72 content + 12 track + 4 gap). Sweep confirms zero raw `Widgets.BeginScrollView`/`WorkGridScrollView.Handle*/Draw*` calls outside `UiScrollPane`/`WorkGridScrollView` and no custom scrollbar drawings; Focus horizontal strip and WorkType combo already use the shared core (`UiDragList`/`UiScrollPane`). `Dialog_EquipmentEditor` keeps the deprecated `ctrlWheel: true` no-op argument for source compatibility (file not in the part B edit surface).
- T3: Uniform scrollbar visuals and overflow-only gutters across migrated surfaces. Done (`10b86e1b`).
  - Apply `WorkGridScrollView` thickness/track/thumb/hover visuals and external tracks everywhere; reserve gutters only on overflow where existing behavior allows; preserve drag/drop geometry, scroll state and auto-hide behavior. All surfaces now share the single `WorkGridScrollView.DrawTrackAndThumb` path (12 px thickness, uniform colors/hover); WorkControlGrid keeps its existing explicit right gutter and above-matrix horizontal track, palette uses shared overflow-only gutter with auto-hide.
- T4: Final docs, tests, build/localization and runtime verification pass. Done (docs/build/tests/localization `10b86e1b`; runtime scroll/wheel/Shift/nested/drag behavior confirmed by user in-game, recorded in measures-aesthetics L1).
  - Removed `ctrlWheel` from `UiScrollPane.Draw`, updated all callers to the current 8-argument signature (including cleaning redundant trailing positional booleans), updated `docs/reference/ui-layout-rules.md` and `docs/explanation/equipment-drag-model.md` to the current wheel contract, and synced active docs; the second evaluation (user decision 5) is recorded below, and the remaining step is the in-game mouse wheel/Shift-wheel/nested/drag runtime check.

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
- [x] Settings outer scroll (`OrderedWorkMod.DoSettingsWindowContents` via `UiScrollPane.Draw`, per-tab `SettingsTabScrollState`, nested Profiles/SplitMerge list wheel priority, overflow-only external track).
- [x] SplitMerge candidate lists (`SplitMergePanel.Lists.DrawScrollableList` via `UiScrollPane.Draw`, 10-visible-row cap, clamped scroll state and row interaction preserved; giver columns remain part B).
- [x] Details outer scroll (`Dialog_WorkControlDetails.DrawScrollableTab` via `UiScrollPane.Draw` with `minWidth`/`minHeight` and nested inner list priority).
- [x] WorkPanel stacked outer scroll (`WorkPanel.DrawStacked` via `UiScrollPane.Draw`, preserved section heights and column coordinates).
- [x] SplitMerge giver/merge destination columns (`SplitMergePanel.Columns.cs` via `UiScrollPane.DrawCustom`, row snap, overflow-only external track, preserved drag/drop/gap/hover/target).
- [x] OrderEditorPanel (local columns/rows via `UiScrollPane.DrawCustom`, 10-row cap, reorder drag/preview/gap preserved; `HandleCtrlWheel` removed).
- [x] UiDragList (vertical via `UiScrollPane.Draw`, shared plain/Shift wheel and uniform track; slot/gap/body-mode drag and row hitboxes preserved).
- [x] WorkControlGrid (explicit right gutter and horizontal bar above the matrix via `UiScrollPane.DrawCustom`, auto-hide, drag/drop and row/paint drawing preserved; no raw BeginScrollView).
- [x] WorkTypePaletteView (horizontal-only via shared core, auto-hide preserved, uniform track, plain wheel horizontal fallback and Shift horizontal, drag chips unchanged).

## Deliberate native/custom exceptions (prior baseline; eliminated by T2/T3 per S1)

- [x] Settings global scroll (`Listing_Standard`; migrated in part A via `UiScrollPane.Draw`).
- [x] SplitMerge per-column scrollbars (migrated in part B; shared external track with row snap).
- [x] Details Overrides/Clothing (single text panel, no nested local list; already shared/native; no raw surface remains).
- [x] Focus visible horizontal strip (uses shared `UiDragList`/`UiScrollPane`; no raw surface remains).
- [x] WorkType combo custom thin bar (uses shared `UiScrollPane` picker; no custom thin bar remains).
- [x] OrderEditorPanel, WorkControlGrid, WorkTypePaletteView, UiDragList (migrated in part B).

## Verification

- [x] Docs/active references synced.
- [x] Build 0 warnings / 0 errors.
- [x] Core tests pass (352/352).
- [x] Localization 0 errors / 0 warnings.
- [x] Runtime scroll/wheel/shift-wheel/nested/drag check — user confirmed the last DLL behavior looks good ("ya comprobe y se ve muy bien el comportamiento", measures-aesthetics L1); closed in measures-aesthetics T1.

## Second evaluation

- Architecture: one shared scroll core across every scrollable surface — pure rules in `UiScrollRules` (wheel axis/fallback, overflow/gutter layout, thumb geometry, row snap, auto-hide reveal, nested owner selection), `UiScrollPane` (`Draw`/`DrawCustom`/`Layout`, input before content, tracks after content, deferred nested wheel ownership with `ResetScrollState`), and `WorkGridScrollView` (single `DrawTrackAndThumb` path with uniform thickness/colors/hover).
- Wheel contract: plain wheel scrolls vertically when vertically scrollable, falling back to horizontal only when there is no vertical overflow; Shift+wheel scrolls horizontally when horizontally scrollable, falling back to vertical otherwise; axis selection uses real Shift (`Event.current.shift`/`UiKeyBindings.HorizontalScroll`), never increment modifiers, with no `ctrlWheel`/`ctrlOnly` flags.
- Nested priority: the innermost scrollable region under the pointer consumes the wheel first; the outer page takes over outside the inner region or when the inner region cannot scroll the requested axis.
- Visuals: uniform external tracks (12 px thickness, shared colors/hover, optional tooltip), overflow-only gutters where existing behavior allows, and no raw `Widgets.BeginScrollView` or custom scrollbar drawings outside the shared core. No `Deliberate native/custom` exceptions remain.
- Remaining: only runtime validation in-game (wheel, Shift+wheel, nested priority, drag/drop) by the user; implementation/docs/build/tests/localization and commit `10b86e1b` are complete.

## Log

- Baseline: previous scroll unification migrated the listed wrappers and dialogs; prior exceptions were accepted as native/custom. Verification baseline had build 0/0 and core tests passing, with runtime scroll/wheel/shift-wheel check pending.
- T1 user decisions (verbatim):
  - "1. preferiria no acceptar exepciones, optaria refactorizar para volverlas mas manejables a futuro."
  - "2. sugiero que si se inspecciones los controles de tecla y la diferenciacion de padres y modulos internos con scroll. lo que e ido notando es que con shift se mueve de manera vertical y sin shift, el horizontal."
  - "3. optaria que el scroll bar se vea igual en todo los sitios, manteniendo el aspecto homogeneo."
  - "4. si, la correciones cuando este todo lo demas aplicado para hacer una sola pasada."
  - "5. el ultimo punto dependeria de las acciones de las anteriores, cuando finalices se realiza una segunda evaluacion."
- T1: Shared scroll core and pure rules implemented. `UiScrollRules` (axis/fallback, overflow/gutter layout, thumb geometry, nested owner selection) plus tests written first; RED focused run failed to compile before the rules existed; GREEN focused run passed all 349 tests. `WorkGridScrollView` now uses real Shift horizontal / plain vertical with fallback, removed the misnamed `ctrlOnly` flag and the increment-keybind path, and exposes one shared track/thumb drawing path with uniform constants/colors and optional tooltip. `UiScrollPane` keeps source-compatible `Draw` (`ctrlWheel` deprecated no-op), adds `Layout`/`DrawCustom`, deferred nested wheel priority with a balanced ancestor counter (no cross-frame geometry, `ResetScrollState` hook) and keeps track input before content and track drawing after content. `pwsh scripts/verify.ps1`: build 0 warnings / 0 errors, 349 tests passed, localization 0 errors / 0 warnings. Remaining surfaces remain for T2/T3; runtime verification remains pending T4.
- T2/T3 part A: migrated Settings outer scroll (`OrderedWorkMod.DoSettingsWindowContents` onto `UiScrollPane.Draw` with per-tab `SettingsTabScrollState` offsets and measured `list.CurHeight + SettingsTabs.ContentBottomPadding`, `maxOneColumn = true`, nested ProfilesPanel/SplitMerge list priority), SplitMerge candidate lists (`SplitMergePanel.Lists.DrawScrollableList` onto `UiScrollPane.Draw` with `Vector2` scroll conversion/clamping, `contentHeight = count * SplitMergeRowHeight`, 10-row cap, local row coordinates, UiZebra/buttons/tooltips), Details outer scroll (`Dialog_WorkControlDetails.DrawScrollableTab` onto `UiScrollPane.Draw(..., minHeight, this, draw, contentWidth: minWidth)`), and WorkPanel stacked outer scroll (`WorkPanel.DrawStacked` onto `UiScrollPane.Draw` with preserved heights and column coordinates). Wired `UiScrollPane.ResetScrollState()` in `OrderedWorkGameComponent` constructor, `LoadedGame` and `StartedNewGame`. Updated `docs/reference/ui-layout-rules.md`, `docs/reference/mod-settings.md` and `docs/how-to/configure-work-rules.md`: migrated lists have no Ctrl+wheel exception (plain wheel scrolls the inner list, Shift+wheel horizontal with fallback, outer outside); no exceptions claimed for migrated surfaces. Verification: `pwsh scripts/verify.ps1` exited 0 — OrderedWork build 0 warnings/0 errors, tests 349/349 passed, localization 0 errors/0 warnings (test project emitted pre-existing CS8632 nullable warnings). Remaining raw/custom scroll grep: `Source/UI/Palette/WorkTypePaletteView.cs`, `Source/UI/MainTab/WorkControlGrid.cs`, `Source/UI/Layout/UiDragList.cs`, `Source/Mod/Panels/OrderEditorPanel.cs`, `Source/Mod/OrderedWorkMod.Helpers.cs` (`HandleCtrlWheel` used by OrderEditorPanel), plus Split/Merge/Order giver columns and other remaining surfaces listed under T2; `UiScrollPane.cs`/`WorkGridScrollView.cs` shared core and `Dialog_EquipmentEditor` deprecated `ctrlWheel: true` parameter retained source compatibility. No new pure rules/helpers or extracted layout were added, so no new test-first case was applicable; existing suite remains green.
- T2/T3 part B: migrated the remaining surfaces with test-first pure rules: added `UiScrollRules.SnapScroll` (clamped row-step snap), `ShouldRevealTracks` (auto-hide reveal) and `ResolveOverflow` (explicit viewport per-axis overflow) plus focused tests written first (RED: compile failure missing new rules) then GREEN (352 tests). `UiScrollPane.DrawCustom` gained `snapStep`, `autoHide`, optional explicit viewport/track/wheel-area overrides and track tooltips; `BeginContentGroup`/`EndContentGroup`/`ContentToScreen` provide clip/translation for manual drawers; `DrawCore` clamps/snaps scroll before content/after input/after deferred wheel and keeps input-before-content/tracks-after-content. `SplitMergePanel.Columns.cs` moved to shared external tracks (row snap, overflow-only gutter, local coords, preserved drag/drop/gap/hover/target), `SplitMergePanel.cs` removed dead `ScrollDragColumn`/`SplitMergeScrollbarWidth`, `OrderEditorPanel.cs` uses shared local columns/rows with preserved reorder drag/preview/gap and `OrderedWorkMod.Helpers.cs` lost dead `HandleCtrlWheel`/`ApplyWheelStep`; `UiDragList.cs` uses `UiScrollPane.Draw`; `WorkControlGrid.cs` uses `UiScrollPane.DrawCustom` explicit tracks (right gutter + horizontal bar above matrix) preserving auto-hide/drag/drop/row/paint; `WorkTypePaletteView.cs` uses horizontal-only shared core with auto-hide and palette height `72 + 12 + 4 = 88` (MainTab uses `WorkTypePaletteView.PaletteHeight`); `SplitMerge.Tip` reworded and dead `SplitMerge.ScrollbarTip` removed in EN/ES/ES-LatAm parity. Grep proof: raw `Widgets.BeginScrollView`/`WorkGridScrollView.HandleVertical|HandleHorizontal|DrawVertical|DrawHorizontal|HandleWheel` occurrences remain only inside `Source/UI/Layout/UiScrollPane.cs`; zero custom scrollbar drawings (`DrawColumnScrollbar`/`ScrollDragColumn`/`HandleCtrlWheel`/`ApplyWheelStep`/`SplitMergeScrollbarWidth` gone); zero `ctrlOnly`/increment keybind axis code. Docs/task/test counts synced to suite 352; build 0 warnings / 0 errors, localization 0 errors / 0 warnings after final verify. Only T4 runtime verification remains.
- T4: removed the deprecated `ctrlWheel` parameter from `UiScrollPane.Draw` and updated every caller to the 8-argument signature, cleaning the redundant trailing positional booleans where safe; grep confirms no `ctrlWheel`/`ctrlOnly` references remain in source. Updated `docs/reference/ui-layout-rules.md` for the current `Draw`/`DrawCustom` signatures and options, and `docs/explanation/equipment-drag-model.md` for the current shared wheel contract; active-doc grep found no stale `Deliberate native/custom` or old Ctrl+wheel instructions (historical task/archive logs preserved). Observed: `dotnet build Source/OrderedWork.csproj -c Release` 0 warnings / 0 errors; `dotnet run --project Tests/OrderedWork.Tests/OrderedWork.Tests.csproj -c Release` all 352 tests passed; `pwsh scripts/verify.ps1` passed with localization 0 errors / 0 warnings. Commit pending. Remaining: runtime scroll/wheel/shift/nested/drag in-game check by user, then second evaluation.
- L: Final implementation records commits: T1 `3d3b79c3`, T2/T3 part A `1f9d958b`, and T2/T3/T4 part B + cleanup `10b86e1b`. Final suite 352/352 passed; `pwsh scripts/verify.ps1` passed (build 0 warnings / 0 errors, localization 0 errors / 0 warnings, DLL and Languages synced); raw scroll grep proof shows `Widgets.BeginScrollView`/`WorkGridScrollView` handle/draw calls and shared track drawing only inside `UiScrollPane`/`WorkGridScrollView` with zero custom scrollbar drawings and no `ctrlWheel`/`ctrlOnly` references; zero exceptions remain. Second evaluation recorded above; only runtime wheel/Shift/nested/drag verification remains pending user test.
- Close (measures-aesthetics T1): user runtime-verified the final scroll DLL and confirmed the behavior looks good; runtime scroll/wheel/Shift/nested/drag verification is recorded complete and this task is closed. No scroll implementation changes were needed for this close; the Work Control auto-hide scrollbar removal is tracked separately in `odd/tasks/measures-aesthetics.md` T1.
