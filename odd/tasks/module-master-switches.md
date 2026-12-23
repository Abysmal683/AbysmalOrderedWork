# Module master switches and module evaluation

Goal: shorten Mod settings tab labels to one keyword each, add persisted master switches for Focus planning and the Zones/Safe zones module hierarchy, keep WorkType always enabled, and evaluate (without implementing) runtime `WorkGiverDef` copies per WorkType for expert players.

Status: in progress (T1 implemented and verified; T2–T4 pending)
Test runner: `scripts/verify.ps1` and `Tests/OrderedWork.Tests`
Related: `odd/tasks/config-module-tabs.md` (settings tabs), `odd/tasks/safe-zone-assigner.md` (safe zones), `odd/tasks/safe-zone-hunting-refinement.md` (safe-zone threat rules and Schedule Zone module), `odd/tasks/clothing-lifecycle-simplification.md` (equipment settings and lifecycle baseline)

## Specs

- S1: User request (verbatim, 2026-12-23):

```
mejoremos:
el texto limitalo a 1 palabra clave en el tab enves de 2.
en planificar foco sugiero agregar para desactivarse, menos ruido visual para el jugador basicamente.
con zonas segura igual, activar y desactivar la funcionalidad de raiz, y por encima de eso activar, desactivar el sistema de zonas.
el unico que no gana boton de apagado seria el de worktype, ya que es la base del mod. pero sugiero plantear la posibilidad de generar "copias" de giverdef si fuera posible claro, esto con el fin de casos como haul y construccion, tienen una copia de un supuesto misme giverdef en ambos, y quisiera evaluar si es rentable permitir esta funcionalidad al jugadores experimentados o dedicados al ajuste.
espero tu evaluacion.
```
- S2: Settings tab labels become one keyword per tab (EN `General`/`Equipment`/`WorkType`/`Focus`/`Zones`/`Advanced`; Spanish `General`/`Equipo`/`WorkType`/`Foco`/`Zonas`/`Avanzado`; ES-LatAm equivalent), preserving existing label keys, section keys and tab order.
- S3: Focus planning (`focusPriorityColumns` feature) gains a persisted master switch default ON: off hides the Schedule Focus row, Priorities and Remaining modules (the Zone module uses the freed space), disables `HourFocusService` application, restores active focus overlays to base order, preserves stored focus plans and existing settings keys.
- S4: Zones/Safe zones tab gains two persisted root switches default ON: top-level `Enable zones system` (above) and child `Enable safe zones` (root safe-zone feature); existing `Enable safe zones (global default)` remains as child default for inheriting pawns/maps. When zones are off: hide zone UI entry points/column/module/manager and do not apply/evaluate normal or safe zones; release managed active restrictions and keep stored data. When the safe root is off (zones on): normal zones keep working; safe-zone service/evaluation/triggers/overrides/UI are hidden or no-op; release active safe-zone assignment and restore memories; stored data preserved. Re-enable restores stored behavior without data loss. No changes to existing setting keys/defaults/save schema.
- S5: WorkType has no off button (base of the mod).
- S6: Evaluate only (do not implement) duplicate runtime `WorkGiverDef` copies per WorkType (e.g. Hauling/Construction delivery givers): feasibility, save/def persistence, UI/API surfaces, risks, recommendation for expert players.
- S7: Localization EN/ES/ES-LatAm, docs, pure tests, build/Tests/verify.

## Tasks

- T1: Focus master switch and one-keyword tab labels. Add persisted Focus planning master switch (default ON), wire it to Schedule Focus row/Priorities/Remaining visibility (Zone module uses freed space), `HourFocusService` application, active overlay restore to base order and stored plan preservation; shorten tab labels per S2 while keeping existing label/section keys.
  - Spec: S1, S2, S3, S5
  - Route: `Source/Mod/OrderedWorkMod.SettingsTabs.cs`, `Source/Config/OrderedWorkSettings.cs`, `Source/Services/HourFocusService.cs`, `Source/UI/Dialogs/Dialog_WorkControlDetails.Schedule.cs`, `Source/UI/Dialogs/Dialog_WorkControlDetails.Focus.cs`, `Source/UI/Dialogs/Dialog_WorkControlDetails.Focus.Rows.cs`, `Source/UI/Dialogs/Dialog_WorkControlDetails.Focus.Actions.cs`, `Source/Game/OrderedWorkGameComponent.cs`
  - Done: tab labels/fallbacks shortened to General / Equipment / WorkType / Focus / Zones / Advanced (ES/ES-LatAm General / Equipo / WorkType / Foco / Zonas / Avanzado) with keys/sections intact; `focusPlanningEnabled` persisted default true with `HourFocusStack.ResolveFocusPlanningEnabled`/`OrderedWorkSettings.FocusPlanningEnabled`; Focus tab checkbox first, inactive notice when off; `HourFocusService.OnFocusPlanningDisabled` and hour-boundary gate restore active `HasFocus` overlays via `WorkOrderService.Apply(baseOrder, false)` and clear state; Schedule tab hides Focus hour row/Priorities/Remaining and Zone uses freed space (`HoursModuleHeightFor`, `FocusModuleHeightFor`, `MinContentHeightFor`, `ZoneModuleHeight(contentHeight, focusVisible)`, `ScheduleEditorView` null focus delegate); stored focus plans untouched. Evidence: build 0 warnings/0 errors, suite 331/331, localization 0 errors/0 warnings. Docs updated.
  - Commit: <pending>
- T2: Zones/Safe zones root switch hierarchy. Add persisted `Enable zones system` and child `Enable safe zones` (both default ON) above the existing global-default child switch; hide/disable zone and safe-zone UI entry points, evaluation, triggers and application while keeping stored data and releasing managed active restrictions/memories as specified; preserve existing setting keys/defaults/save schema.
  - Spec: S1, S4
  - Route: `Source/Config/OrderedWorkSettings.cs`, `Source/Mod/OrderedWorkMod.SettingsTabs.cs`, `Source/Config/SafeZoneStore.cs`, `Source/Services/SafeZoneService.cs`, `Source/Services/ZoneAssignmentService.cs`, `Source/Game/OrderedWorkGameComponent.cs`, `Source/UI/Dialogs/Dialog_ZoneManager*.cs`, `Source/UI/Dialogs/Dialog_WorkControlDetails.Zone*.cs`, `Source/UI/Dialogs/Dialog_WorkControlDetails.Equipment*.cs`
  - Commit: <pending>
- T3: Localization, docs, pure tests and verification for T1/T2 (EN/ES/ES-LatAm labels and tooltips, docs sync, pure tests for switches/labels/tab mapping, build, Tests and `scripts/verify.ps1`).
  - Spec: S1, S2, S3, S4, S7
  - Route: `Languages/English/Keyed/OrderedWork.Config.xml`, `Languages/Spanish/Keyed/OrderedWork.Config.xml`, `Languages/SpanishLatin/Keyed/OrderedWork.Config.xml`, `Tests/OrderedWork.Tests/Program.cs`, `docs/how-to/configure-work-rules.md`, `docs/reference/save-and-config.md`, `docs/reference/schedule-focus.md`, `docs/reference/features.md`, `odd/tasks/module-master-switches.md`
  - Commit: <pending>
- T4: Evaluation report only (no implementation) for duplicate runtime `WorkGiverDef` copies per WorkType: feasibility, save/def persistence, UI/API surfaces, risks and recommendation for expert players.
  - Spec: S1, S6
  - Route: `odd/tasks/module-master-switches.md` (evaluation section), `Source/Harmony/HiddenWorkTypePatches.cs`, `Source/Harmony/WorkGiverOrderPatch.cs`, `Source/Config/WorkConfigProfileService.cs`, `Source/Game/PawnWorkOrder.cs`, `Source/Game/PolicyModels.cs`
  - Commit: <pending>

## Log

- L1: Original user request (verbatim):

```
mejoremos:
el texto limitalo a 1 palabra clave en el tab enves de 2.
en planificar foco sugiero agregar para desactivarse, menos ruido visual para el jugador basicamente.
con zonas segura igual, activar y desactivar la funcionalidad de raiz, y por encima de eso activar, desactivar el sistema de zonas.
el unico que no gana boton de apagado seria el de worktype, ya que es la base del mod. pero sugiero plantear la posibilidad de generar "copias" de giverdef si fuera posible claro, esto con el fin de casos como haul y construccion, tienen una copia de un supuesto misme giverdef en ambos, y quisiera evaluar si es rentable permitir esta funcionalidad al jugadores experimentados o dedicados al ajuste.
espero tu evaluacion.
```
- L2: Preparation note (no code change). Created this task document from the verified current tree facts: `config-module-tabs.md` T1–T4 implemented in commit `cb80e7d9` (recorded suite 329/329, build 0/0, localization 0/0); `Source/Mod/OrderedWorkMod.SettingsTabs.cs` defines six tabs (`SettingsModuleTab`, `SettingsTabs`) with two-part labels (`Clothing / Equipment`, `Scheduler / Focus`, `Zones / Safe zones`, `Advanced / Diagnostics`; ES `Ropa / Equipo`, `Planificador / Foco`, `Zonas / Zonas seguras`, `Avanzado / Diagnóstico`; ES-LatAm same) and stable section keys (`general-core`, `general-work-control`, `general-profiles`, `general-danger`, `general-equipment`, `work-order`, `recommendation-pins`, `recommendation-weights`, `split-merge-order`, `scheduler-focus`, `general-safezones`, `general-diagnostics`); `focusPriorityColumns` is persisted in `OrderedWorkSettings` (default `HourFocusStack.DefaultPriorityColumns`, clamped 1..8) with no master switch, and `HourFocusService` applies hourly focus overlays only at hour boundaries; zones/safe zones rely on `SafeZoneStore` per-save config plus the existing `safeZonesEnabled` fallback setting (default false), `SafeZoneService`/`SafeZoneTriggers`, `workControlZoneColumn`, Zone Manager and Schedule Zone module entry points, with no root zones or root safe-zone switch. Only `odd/tasks/module-master-switches.md` was written; source, localization, tests, docs and existing setting keys/defaults/save schema are untouched. Status remains planned.
- L3: T1 implemented (S2/S3). One-keyword tab labels preserved keys/section keys (`SettingsTab.ClothingEquipment` → Equipment/Equipo, `SchedulerFocus` → Focus/Foco, `ZonesSafeZones` → Zones/Zonas, `AdvancedDiagnostics` → Advanced/Avanzado; ES `WorkType` label stays `WorkType`). Added `focusPlanningEnabled` (Scribe key same, default `HourFocusStack.DefaultFocusPlanningEnabled = true`, backwards compatible; existing keys/defaults/save schema untouched) plus pure `HourFocusStack.ResolveFocusPlanningEnabled`, `OrderedWorkSettings.FocusPlanningEnabled`/`ResolveFocusPlanningEnabled`. Scheduler/Focus tab master checkbox first with EN/ES/ES-LatAm label/tooltip, enabled section (slider/note), off inactive notice hiding controls. `HourFocusService.OnFocusPlanningDisabled()` and the hour-boundary gate restore active `HasFocus` overlays with `WorkOrderService.Apply(baseOrder, false)` and clear runtime state safely. Schedule tab hides Focus hour row and Priorities/Remaining when disabled; ScheduleEditorView accepts a null focus delegate; `ScheduleTabMetrics` adds focus-hidden layout helpers (`HoursModuleHeightNoFocus` 104, `HoursModuleHeightFor`, `FocusModuleHeightFor`, `MinContentHeightFor` 272 off vs 524 on, `ZoneModuleHeight(contentHeight, focusVisible)`), keeping focus-on layout/window baseline unchanged and mirroring runtime visibility for `MinContentHeight`. Stored focus plans/presets remain untouched. New pure tests `TestFocusPlanningSettingGate` and `TestFocusPlanningHiddenScheduleLayout`; extended tab mapping assertions; suite 331/331, build 0 warnings/0 errors, localization 0 errors/0 warnings. No commit/copy DLLs per worker contract.
