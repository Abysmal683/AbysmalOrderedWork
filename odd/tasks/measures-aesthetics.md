# Measures & Aesthetics

Status: In progress — T1–T3 and T5 complete (commits `ccbc77bf`, `884661b1`, `dd971419`); T4 evaluation documented in [panel-size-audit.md](panel-size-audit.md) (implementation pending); T6 complete pending runtime visual/input validation (quality config UI, quality backgrounds, WorkType + skill capacity colors implemented); T7 remaining docs/build/tests sync + runtime visual/input checks. Current suite 363; build 0 warnings / 0 errors; localization 0 errors / 0 warnings.

Goal: remove the remaining Work Control scroll exception and standardize input, panel sizing/content fit, quality colors and Mod Config color customization across the mod.

Related:
- [scroll-unification.md](scroll-unification.md)
- [panel-size-audit.md](panel-size-audit.md)
- [worktype-color-tool.md](worktype-color-tool.md)
- [equipment-settings.md](../../docs/reference/equipment-settings.md)
- [ui-layout-rules.md](../../docs/reference/ui-layout-rules.md)

## Specs

- S1: Close the scroll unification task after the user's runtime confirmation; preserve its history/log and record a final note.
- S2: Remove the Work Control dynamic auto-hide scrollbar option and behavior; always draw external tracks on real overflow like every other panel. Remove the persisted setting (`autoHideScrollbars`), Scribe line, reset assignment, Mod Settings checkbox, localization keys and dead reveal state/rules; old saves/configs containing the obsolete key are ignored safely.
- S3: Standardize key capture and camera pan/zoom, time speed/pause and movement while active panels are open so they match the game without panels; no duplicate or manual speed differences.
- S4: Make the Details Find pawn button font size consistent/fixed and show a small pawn portrait in each PawnPicker row.
- S5: Audit panel sizes and content fit across the mod, applying 10 visible elements when large/wide and 5 when small/compact (evaluate/update the existing `panel-size-audit.md`).
- S6: Implement a quality color system for clothing/equipment so quality is recognizable visually at a glance.
- S7: Provide color customization for qualities and WorkTypes in Mod Config (not a daily-use control), tracked in [worktype-color-tool.md](worktype-color-tool.md).
- S8: Keep docs, localization (EN/ES/ES-LatAm parity), tests and build passing for each task; update counts.

## Tasks

- T1: Remove dynamic auto-hide scrollbar option/behavior and close scroll unification. Done (this work; runtime visual check remains in T7).
  - Spec: S1, S2, S8 (auto-hide slice).
  - Route: `Source/Config/OrderedWorkSettings.cs`, `Source/OrderedWorkMod.cs`, `Source/Mod/OrderedWorkMod.GeneralTab.cs`, `Source/OrderedWork.Core/UiScrollRules.cs`, `Source/UI/Layout/UiScrollPane.cs`, `Source/UI/WorkPanel/WorkGridScrollView.cs`, `Source/UI/MainTab/MainTabWindow_WorkControl.cs`, `Source/UI/MainTab/WorkControlGrid.cs`, `Source/UI/Palette/WorkTypePaletteView.cs`, `Languages/{English,Spanish,SpanishLatin}/Keyed/OrderedWork.Config.xml`, `Tests/OrderedWork.Tests/Program.cs`, task/reference/how-to docs.
  - Commit: `ccbc77bf` (suite 352).
- T2: Standardize key capture and camera/time/movement input across active panels. Done (this work; runtime visual check in T7).
  - Spec: S3.
  - Route: mod/window/dialog input handling (`Source/Mod/OrderedWorkMod*.cs`, `Source/UI/Dialogs/Dialog_*.cs`, `Source/UI/MainTab/*.cs`, `Source/UI/Layout/*.cs`), docs and tests.
  - Commit: `884661b1` (shared with T3; suite 356).
- T3: Detail Find button font size and PawnPicker pawn portraits. Done (this work; runtime visual check in T7).
  - Spec: S4.
  - Route: `Source/UI/Dialogs/Dialog_WorkControlDetails*.cs`, `Source/UI/Dialogs/Dialog_PawnPicker.cs`, docs and tests.
  - Commit: `884661b1` (shared with T2; suite 356).
- T4: Panel size/content-fit audit (10 rows large/wide, 5 small/compact). Evaluation done (documentation only, no resizing code yet); implementation planned.
  - Spec: S5.
  - Evaluation: `odd/tasks/panel-size-audit.md` (L2) catalogs the current sizing systems (`PresetDialogMetrics`, `UiPresetDialog`, `WorkPanelMetrics`, `ScheduleTabMetrics`, `ZoneManagerMetrics`, `DetailsHeaderMetrics`, dialog default/min sizes, hardcoded literals), records that pickers cap at 10 rows with no 5-row compact rule and several panels ignore available screen height, and lists the follow-up decisions/actions (compact threshold, shared `PanelSize`/`RowCapacity` rule, dialog default/min audit, literal migration, pure metric tests, in-game 1x/2x UI scale checks).
  - Route: `odd/tasks/panel-size-audit.md`, layout/picker metrics and panel UI files (`Source/UI/Layout/*`, `Source/UI/Dialogs/*`, `Source/UI/MainTab/*`), docs and tests.
  - Commit: `<pending>`
- T5: Quality color system for clothing/equipment. Done (runtime visual check remains in T7).
  - Spec: S6.
  - Route: `Source/OrderedWork.Core/QualityColorRules.cs`, `Source/Config/OrderedWorkSettings.cs`, `Source/UI/Layout/QualityColorRegistry.cs`, `Source/UI/Layout/QualityUi.cs`, `Source/UI/Dialogs/Dialog_WorkControlDetails.Equipment.Pawn.{Worn,Weapons,Addable.View,Inventory}.cs`, `Source/UI/Equipment/EquipmentMetadataPanel.cs`, `Source/UI/Equipment/EquipmentItemDetails.cs`, `Tests/OrderedWork.Tests/Program.cs`, task/reference/how-to docs.
  - Commit: `dd971419` (suite 359).
- T6: Mod Config color customization for quality colors and WorkType colors. Done pending runtime validation — quality color config UI (`Equipment → Quality colors`), dynamic non-negative quality slots + merge helper, quality-colored opaque card/cell backgrounds replacing dots, WorkType colors + skill capacity colors all implemented (shared `Dialog_ColorWheelPicker`, registries, resets; suite 363).
  - Spec: S7 (tracked in [worktype-color-tool.md](worktype-color-tool.md)).
  - Remaining: runtime visual/input check of quality color rows/swatches/backgrounds, WorkType swatches, skill tint swatches and live border updates; follow-up verification after final docs/test-count sync.
  - Route: `OrderedWorkSettings` persistence/defaults, Mod Config color section/picker UI, existing WorkType/quality color rules, localization, docs and tests.
  - Commit: `<pending>`
- T7: Final docs, localization, tests, build and runtime verification. Planned — remaining docs/build/tests sync plus runtime visual/input checks.
  - Spec: S8 (all specs) plus in-game runtime checks.
  - Remaining: runtime visual/input checks for T1–T3/T5 (always-visible overflow tracks, workspace camera/time/movement keys and text-focus guard, Details Find/step font and PawnPicker portraits, quality labels/dots), remaining docs/test-count sync after T4/T6, final `pwsh scripts/verify.ps1`.
  - Route: `docs/`, `odd/tasks/`, `Tests/OrderedWork.Tests/Program.cs`, `scripts/verify.ps1`; user runtime check.
  - Commit: `<pending>`

## Log

### L1 — User message (verbatim)

estuve evaluando y me gustaria que ya en work control se quite la opcion de ocultar dinamicamente el scrollbar. ya que otras pantallas no lo hacen y no aporta nada.
otro detalle son la captura de teclas, e notado que sin paneles y con paneles las velocidades son diferentes. tambien que se fue aprendiendo nuevos metodos para poder alejar acercar, acelerar, pausar y moverse en el juego mientras la pantalla esta activa, me gustaria estandarizar si aun no lo esta.
un ajuste que nunca logre entender es el boton del panel detail para buscar peones.
me interesa que se ajuste su tamaño de letra, y que su picker muestre un pequeño retrato del peon en la lista.
y otro tema es que no se si ya evaluaste el tamaño de todo los paneles para cumplir con el tamaño correcto de medidas y mostraccion de contenido (10 elementos si es amplio, 5 si es pequeño.
tambien otro detalle visual es implementar ya un sistema de color para la calidades con el fin de ayudar en el sistema de ropa reconocer la calidad con solo la vista.
y el task enfocado al coloreo que buscaria permitir al jugador ajustar los colores de multiples elementos esteticos como son la calidades y worktypes. esto en config mod ya que no es algo dia a dia.
sobre el ultimo dll, ya comprobe y se ve muy bien el comportamiento. pero si noto algo inusual a futuro te indicare. mientras considero cerrado el task de scroll bar y abriria el task de medidas y estetica

### L2 — T1 implementation

- Closed `odd/tasks/scroll-unification.md` after user runtime confirmation (S1) and expanded `odd/tasks/worktype-color-tool.md` for Mod Config quality + WorkType color customization (S7).
- Removed Work Control auto-hide scrollbar option/behavior (S2): deleted `OrderedWorkSettings.autoHideScrollbars`/Scribe/reset, General → Work Control checkbox, EN/ES/ES-LatAm `OrderedWork.Config.General.AutoHideScrollbars`/`...Tip` keys, `UiScrollRules.ShouldRevealTracks`, `UiScrollPane` `autoHide` parameters and reveal state, `WorkGridScrollView` recent-scroll tracking and palette/grid/Work Control plumbing. Tracks are now always drawn on real overflow; wheel/Shift/nested priority, drag/drop, explicit matrix track overrides and palette height stay unchanged. Old configs with the obsolete key are ignored safely.
- Test-first: replaced the removed reveal test with `TestScrollRulesNoAutoHideOption` (source/key guard); observed RED before implementation (`removed auto-hide scrollbar code must not remain: autoHide (...OrderedWorkSettings.cs)`) then GREEN (all 352 tests pass).
- Verification: `pwsh scripts/verify.ps1` passed — build 0 warnings / 0 errors, 352/352 tests passed, localization 0 errors / 0 warnings. No commit/DLL copy performed. Follow-up outside T1 allowed edit surfaces: `docs/reference/equipment-settings.md` still lists `Auto-hide scrollbars` in the General → Work Control settings summary; parent should authorize that doc update.
### L3 — T2/T3 implementation

- T2 (S3): added `Source/UI/Layout/UiWindowPolicy.cs` with workspace flags constants and `ApplyWorkspace(Window)` (`absorbInputAroundWindow=false`, `closeOnClickedOutside=false`, `forcePause=false`, `preventCameraMotion=false`, `focusWhenOpened=false`; resizeable/draggable/close flags preserved per window). Applied to workspace panels `Dialog_WorkControlDetails`, `Dialog_EquipmentEditor`, `Dialog_ZoneManager`, `Dialog_AnchorConfig`. Small chooser/preset/confirm pickers remain modal (`absorbInputAroundWindow=true`) and `MainTabWindow_WorkControl` is untouched as a vanilla main tab. Added a shared `FocusGuard`/`FocusGuardRect` bridge through vanilla `Window.CommonSearchWidget` (workspace windows override `CommonSearchWidget`/`QuickSearchWidgetRect`) so vanilla key bindings ignore movement/time keys while a text field owns keyboard focus; Escape still reaches window/inline-rename cancel; no Harmony patch, no polling loop, no new per-frame update work. Removed manual `UiCameraControls.HandlePanZoom` calls, Details `HandleTimeHotkeys`/`PlayTimeSound`, and the `UiCameraControls` helper code (file emptied pending parent deletion; no references remain) so vanilla camera pan/zoom and time speed/pause match no-panel exactly without duplicate movement.
- T3 (S4): `Dialog_WorkControlDetails.DrawPawnNavigation` sets `GameFont.Small` explicitly (restores previous font) and sizes **Find**/`<`/`>` from measured widths via new pure `DetailsHeaderMetrics.FindButtonWidth`/`StepButtonWidth` (`FindMinWidth` 68, `StepMinWidth` 26, `NavigationHeight` 24). `Dialog_PawnPicker` draws a 32 px `PortraitsCache.Get(pawn, new Vector2(32f, 32f), Rot4.South)` portrait per row through `UiPresetDialog.DrawPickerRow`'s icon overload (widened to `Texture?`, null-safe, no static Pawn/Thing caches); `PresetDialogMetrics` adds `PickerIconSize` 24, `PickerIconRowInset` 8, `PickerIconReserve` = icon size + `CardInset` and `PickerRowWidth(maxLabelWidth, actions, hasIcon)`; PawnPicker initial width passes `hasIcon: true`, preserving 10-row cap/search/keys/zebra/hover.
- Tests (test-first): added `TestWorkspaceWindowPolicy` (policy constants/source guards: workspace constructors call `UiWindowPolicy.ApplyWorkspace(this)`, no manual camera/time tokens remain, modal PawnPicker stays blocking), `TestDetailsHeaderNavigationMetrics`, `TestPickerRowIconWidth`, `TestDetailsAndPawnPickerPolish`; observed RED (compile failure for missing helpers) then GREEN. Suite 356 tests.
- Verification: `pwsh scripts/verify.ps1` passed — build 0 warnings / 0 errors, 356/356 tests passed, localization 0 errors / 0 warnings. No commit/DLL copy performed.
### L4 — T5 implementation

- Added pure `Source/OrderedWork.Core/QualityColorRules.cs` with seven engine-free `QualityColor` slots matching `QualityCategory` order: Awful muted gray (0.52, 0.50, 0.48), Poor brown (0.68, 0.52, 0.36), Normal light (0.82, 0.82, 0.80), Good green (0.45, 0.78, 0.42), Excellent blue (0.38, 0.68, 0.95), Masterwork purple (0.72, 0.48, 0.95), Legendary gold (0.98, 0.80, 0.28); all alpha 1 and dark-panel readable. Rules cover `ClampQuality`/`Clamp01`/`ClampColor`, `Default`/`Resolve` override clamping, `RelativeLuminance`, stable `ToHex` and `TryParseHex` (`#RRGGBB` or `RRGGBB`).
- Added persisted override storage hook (no config UI): `OrderedWorkSettings.qualityColors` (`List<QualityColorEntry>`, Scribe key `qualityColors`), `QualityColorEntry : IExposable` (`quality`, `r`, `g`, `b`; slot and RGB clamp on load), missing key loads as empty overrides = default palette. `odd/tasks/worktype-color-tool.md` notes the hook and that T6 still owns the Mod Config color UI for qualities + WorkTypes.
- Added `Source/UI/Layout/QualityColorRegistry.cs` (`GetColor(QualityCategory)`, `TryGetColor(Thing?, out Color)`, `Invalidate()`, loads overrides once, defaults fallback, no static Pawn/Thing/Game cache, no per-frame disk work) and `Source/UI/Layout/QualityUi.cs` (colored labels saving/restoring `GUI.color` and `Text.Font`, 8 px dark-bordered dot and top-right card badge, `DotReserve`).
- Applied: worn apparel quality line + dot; primary weapon quality text + dot; Addable candidate rows with actual Thing quality (colored details + dot; Required-group category labels unchanged); Personal/Actual inventory card quality dot (tooltip quality text preserved); metadata Detail quality value line colored from `line.Quality` and Quality preview button dot from `preview.Quality`. Expected/Required plan cards unchanged; border/state/hover/selection unchanged; dots do not overlap counts, forced marks or ellipses.
- Test-first: added `TestQualityColorDefaults`, `TestQualityColorOverridesAndHex` and `TestQualityColorSettingsAndUiWiring`; observed RED compile failure for missing `QualityColor`/`QualityColorRules` before implementation, then GREEN. No new user-facing strings/localization keys (EN/ES/ES-LatAm parity 0/0).
- Verification: `pwsh scripts/verify.ps1` passed — build 0 warnings / 0 errors, 359/359 tests passed, localization 0 errors / 0 warnings. No commit/DLL copy performed. Note: `OrderedWorkMod.ResetAllSettings` lives outside the T5 allowed edit surfaces, so its existing whole-mod reset does not yet call `qualityColors.Clear()`; parent should authorize that one-line reset hook for T6 or a follow-up.

### L5 — Final docs/audit pass (T1/T2/T3/T5)

- Recorded commits: T1 `ccbc77bf`, T2/T3 `884661b1`, T5 `dd971419`; T6 remains planned in [worktype-color-tool.md](worktype-color-tool.md) with the storage hook (`OrderedWorkSettings.qualityColors`/`QualityColorEntry`, `QualityColorRegistry.Invalidate()`) already in place and the Mod Config color UI pending; T7 keeps the remaining docs/build/tests sync and the runtime visual/input checks.
- Docs sync: removed the stale `Auto-hide scrollbars` entry from the General → Work Control summary in `docs/reference/equipment-settings.md` and listed the current Work Control settings (`Show Work Control drag slot body`, `Show Work Control zone column`, `UI snapshot refresh interval` slider); replaced the removed test name `TestScrollRulesAutoHideReveal` with `TestScrollRulesNoAutoHideOption` in `docs/reference/schedule-focus.md`. Grep over the reference/how-to docs found no other stale `auto-hide`/`Auto-hide`/`AutoHideScrollbars`/`UiCameraControls`/`HandleTimeHotkeys`/`HandlePanZoom` references on active pages (remaining hits describe the removal itself or historical task logs such as `odd/tasks/config-module-tabs.md`, `odd/tasks/equipment-next-batches.md`, `odd/tasks/scroll-unification.md`, `odd/tasks/ui-inventory-refactor.md`).
- T4 evaluation: appended the current sizing-system catalog, the requirement evaluation (10 rows large/wide vs 5 compact) and the concrete T4 follow-up decisions/actions to `odd/tasks/panel-size-audit.md` (L2); documentation only, no resizing code yet.
- Verification: `pwsh scripts/verify.ps1` passed — build 0 warnings / 0 errors, 359/359 tests passed, localization 0 errors / 0 warnings. No commit/DLL copy performed.

### L6 — T6 slice 1 (WorkType + skill capacity colors)

- Added shared `Source/UI/Dialogs/Dialog_ColorWheelPicker.cs` (`Dialog_ColorPickerBase` HSV wheel + palette, opaque colors, `DefaultPalette()` from `ZonePolicyRules.ColorPalette`) used by area colors (replacing/removing `Dialog_ZoneColorPicker`), WorkType colors, skill capacity colors and later quality colors.
- WorkType colors: `WorkOrderRulesPanel` rows draw an 18 px live swatch left of the drag handle (`RowSwatchRect`), left-click opens the shared wheel and saves through `WorkTypeColorRegistry.SetOverride`, right-click resets with `ClearOverride`; `Changed` label shifts left of the swatch; hidden-row right-click and reorder drag/drop are skipped when the swatch handles the click; tooltip `OrderedWork.Config.Rules.WorkTypeColorSwatchTip`; `WorkTypeColorRegistry` adds `Invalidate()`, `ClearOverride`, `ClearAllOverrides` and `HasAnyOverride`; WorkType tab shows a compact `Reset WorkType colors` button when overrides exist.
- Skill capacity colors: `OrderedWorkSettings.skillTintColors` (`List<SkillTintColorEntry>`, Scribe key `skillTintColors`, stop 0..4 + r/g/b clamped on load, defaults empty); pure `SkillTintRules`/`SkillTintPalette` (Lowest/Low/Mid/High/Above cap matching `WorkTypeTint`, `ClampStop`/`Clamp01`/`ClampColor`/`Resolve`, smooth progress/overcap evaluation, duplicate overrides last-wins) plus `WorkTypeTint.Evaluate`/`EvaluateAt` palette overloads preserving legacy API; `WorkTypeTintRegistry` (`Invalidate`, `GetColor`, `GetDefaultColor`, `Evaluate`, `SetOverride`, `ClearOverride`, `ClearAllOverrides`, `HasAnyOverride`) drives `WorkTypeColorRules.ForValues`; `UiColors.Overcap` removed. WorkType tab adds collapsible `Skill capacity colors` (`SettingsTabs.SkillTintColorsSection = "skill-capacity-colors"`) with five localized rows, shared wheel on click, per-stop right-click reset, reset-all button when overrides exist and live border updates.
- Whole-mod reset clears `workTypeColors`, `skillTintColors` and `qualityColors` and invalidates `WorkTypeColorRegistry`/`WorkTypeTintRegistry`/`QualityColorRegistry`. New EN/ES/ES-LatAm keys (`WorkTypeColorSwatchTip`, `ResetWorkTypeColors`/`Tip`, `SkillTintSection`, `SkillTintInfo`, `SkillTintLowest`/`Low`/`Mid`/`High`/`AboveCap`, `SkillTintSwatchTip`, `ResetSkillTintColors`/`Tip`).
- Test-first: `TestSkillTintDefaultsMatchWorkTypeTint` and `TestSkillTintOverridesClampAndDynamic` observed RED (unclamped stops and ignored overrides) then GREEN; `TestSkillTintSettingsAndUiWiring` and updated `TestSettingsTabMapping` pass; suite 362.
- Verification: `pwsh scripts/verify.ps1` passed — build 0 warnings / 0 errors, 362/362 tests passed, localization 0 errors / 0 warnings. No commit/DLL copy performed. Remaining: quality config UI/background (T6) and T7 runtime checks.

### L7 — T6 slice 2 (quality color config UI, dynamic slots and card backgrounds)

- `QualityColorRules` now accepts any non-negative quality slot (lower clamp >= 0 only), keeps the seven built-in readable defaults and derives deterministic distinct golden-angle HSV defaults (lightened toward white for dark-panel readability) for slots >= 7; added pure `MergeSlots(known, overrides)` sorted-unique helper; `Default`/`Resolve`/`ToHex`/`TryParseHex` preserved. `QualityColorEntry.Normalize` clamps `quality >= 0` with no 6 cap and null lists normalize on load; Scribe key `qualityColors` unchanged. `QualityColorRegistry` supports arbitrary slots, adds `GetColor(int)`, `SetOverride`, `ClearOverride`, `ClearAllOverrides`, `HasOverride`, `HasAnyOverride`, persists sorted overrides to `settings.qualityColors` with live reads and defaults fallback, no pawn/thing/game cache.
- Config Mod → Equipment adds collapsible `Quality colors` (`SettingsTabs.EquipmentQualityColorsSection = "equipment-quality-colors"`, Equipment section list updated): enabled-only content plus inactive notice while equipment is disabled; lists enum quality slots merged with stored extra override slots (`MergeSlots`), localized labels via `QualityUtility.GetLabel` or localized `Quality {0}` for unknown dynamic slots, 24 px zebra rows with 18 px live swatches, click opens shared `Dialog_ColorWheelPicker` and persists via `QualityColorRegistry.SetOverride`, right-click `ClearOverride`, tooltip explains both, and `Reset quality colors` appears when overrides exist. New EN/ES/ES-LatAm keys (`EquipmentQualityColorsSection`, `EquipmentQualityColorsInfo`, `EquipmentQualityColorsDisabled`, `QualityColorSlot`, `QualityColorSwatchTip`, `ResetQualityColors`, `ResetQualityColorsTip`) parity 0/0 with no dead keys.
- `QualityUi` replaces dot/badge helpers/constants with `CardBackground(Thing?)` / `CardBackground(Color, Thing?)` (default base when no quality; opaque blended quality background when quality exists, readable with light text) and keeps colored `DrawLabel` (restoring `GUI.color`/`Text.Font`). Applied to worn apparel rows, primary weapon card, Addable actual-Thing candidate rows and Personal/Actual inventory cards; Expected/Required plan cards stay default; metadata keeps colored quality value line and tints the Quality preview button (no dot); existing border/hover/selection/count/forced/icon/text layout preserved.
- Test-first: added `TestQualityColorDynamicSlotsAndMerge` (dynamic defaults deterministic/distinct/readable, merge/override slot ordering, no-cap lower clamp) and updated `TestQualityColorDefaults`/`TestQualityColorOverridesAndHex`; observed RED compile failure for missing `MergeSlots` then GREEN. Updated `TestQualityColorSettingsAndUiWiring` for registry/config/background/localization wiring and `TestSettingsTabMapping` (Equipment section list length 14); suite 363. `pwsh scripts/verify.ps1` passed — build 0 warnings / 0 errors, 363/363 tests passed, localization 0 errors / 0 warnings. No commit/DLL copy performed. T6 runtime visual/input validation remains pending in T7.
