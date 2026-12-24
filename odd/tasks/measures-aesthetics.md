# Measures & Aesthetics

Status: In progress — T1 complete pending final runtime visual check (T7); T2–T7 planned.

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
  - Commit: `<pending>`
- T2: Standardize key capture and camera/time/movement input across active panels. Planned.
  - Spec: S3.
  - Route: mod/window/dialog input handling (`Source/Mod/OrderedWorkMod*.cs`, `Source/UI/Dialogs/Dialog_*.cs`, `Source/UI/MainTab/*.cs`, `Source/UI/Layout/*.cs`), docs and tests.
  - Commit: `<pending>`
- T3: Detail Find button font size and PawnPicker pawn portraits. Planned.
  - Spec: S4.
  - Route: `Source/UI/Dialogs/Dialog_WorkControlDetails*.cs`, `Source/UI/Dialogs/Dialog_PawnPicker.cs`, docs and tests.
  - Commit: `<pending>`
- T4: Panel size/content-fit audit (10 rows large/wide, 5 small/compact). Planned.
  - Spec: S5.
  - Route: `odd/tasks/panel-size-audit.md`, layout/picker metrics and panel UI files (`Source/UI/Layout/*`, `Source/UI/Dialogs/*`, `Source/UI/MainTab/*`), docs and tests.
  - Commit: `<pending>`
- T5: Quality color system for clothing/equipment. Planned.
  - Spec: S6.
  - Route: pure color/quality rules in `Source/OrderedWork.Core`, clothing/equipment UI renderers (`Source/UI/Equipment/*`, `Source/UI/WorkPanel/*`), localization, docs and tests.
  - Commit: `<pending>`
- T6: Mod Config color customization for quality colors and WorkType colors. Planned.
  - Spec: S7 (tracked in [worktype-color-tool.md](worktype-color-tool.md)).
  - Route: `OrderedWorkSettings` persistence/defaults, Mod Config color section/picker UI, existing WorkType color rules, localization, docs and tests.
  - Commit: `<pending>`
- T7: Final docs, localization, tests, build and runtime verification. Planned.
  - Spec: S8 (all specs) plus in-game runtime checks.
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
