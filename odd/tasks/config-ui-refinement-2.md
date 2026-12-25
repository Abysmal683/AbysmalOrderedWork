# Config UI refinement — Round 2 (R6)

Status: `R6.1 implemented (S1/S2/S3, suite 471); R6.2 implemented (S4/S5/S6, suite 475); R6.3–R6.4 pending.`

Date: 2026-12-24 (R6.1/R6.2 implemented; R6.3–R6.4 planned).

Source: user feedback after the Config UI refinement round, including the tag editor crash stack trace and the global config export/import addendum. The verbatim messages are preserved in `## Log` L1 and L2. This document records the combined R6 specification, current-code audit mapping and planned implementation batches.

## Specs

- S1 (Auto-import list, all systems): Stop showing the whole library list. Use an add/remove list like the local tag list: only the selected/added items appear; adding goes through a picker; rows are selectable and **not** draggable; right-click removes only from the list (the global item is not deleted). Apply to all auto-import systems (tags/clothing, scheduler presets, focus presets).
- S2 (Crash opening the tag editor from Config Mod without an active game/map): Opening the tag editor from Config Mod throws `System.NullReferenceException` from `ThingIDMaker.GiveIDTo` <- `Thing.PostMake` <- `ThingMaker.MakeThing` at `Dialog_EquipmentEditor.BuildApparelTooltip` line 408 <- `EntryTooltip` <- `DrawAddedGlobal`. Avoid `ThingMaker` when there is no active game/map and use a safe tooltip fallback while preserving in-game tooltip stats. Stack trace is preserved verbatim in L1.
- S3 (WorkType tab unify WorkTypes + clothing compatibility): In the WorkType tab, show each WorkType's clothing tag button between the color swatch and the WorkType name, aligned with the color side, when the `Include tags assigned to WorkTypes` checkbox (`autoImportTagsIncludeWorkTypes`) is active. When it is off, the tag buttons disappear. Keep the existing picker, missing-tag warning and Apply-to-current-save behavior. Remove the separate clothing compatibility section/row layout.
- S4 (Focus global editor redesign): Use the drag system for ordering; remove the Up/Down/Remove/Clear buttons; right-click removes an item only from the hour list. Show only WorkType names (not all extra info). Put the hour label in its own comfortable space below the name. Visibly color hours that already contain work using the existing colors. Give hour cells wider/more horizontal room. Remove the picker's redundant footer buttons and use proper proportions.
- S5 (Scheduler global editor redesign): Reuse the existing schedule painter/brush module and current colors; simplify the editor; avoid crowded row pickers; remove redundant picker footer buttons; make hours understandable and manageable like the in-game schedule.
- S6 (Picker/library sizing + Cancel buttons): Fix library picker proportions (only 3 of 5 rows visible, oversized bottom button/text area; use the tag library design as reference). Remove Cancel buttons from standalone panels that already have the integrated X; keep Cancel only for rare internal modules/confirmations that genuinely need it.
- S7 (Global config export/import named snapshots): List all config files found in the fixed path (more flexible and safe). Export lets the user choose a name with a preset default prefilled, so they can deliberately overwrite or save another config without losing existing ones. Validate names, list/validate all found files, alert and log then abort on invalid/unreadable files, and confirm overwrite. Import lists all found options.
- S8 (Tests/docs/localization/runtime checklist): Update tests, documentation, localization and the runtime verification checklist for the R6 changes. Preserve missing-mod tolerance (unknown defs/names remain as stored text and produce warnings, never crashes).

## Audit findings

### 1. Crash in apparel tooltip (S2)

- `Source/UI/Dialogs/Dialog_EquipmentEditor.cs:408` calls `ThingMaker.MakeThing(def, ...)` inside `BuildApparelTooltip` (method starts around line 380) to read armor/insulation stats. With no active game/map this reaches `Thing.PostMake -> ThingIDMaker.GiveIDTo` and throws.
- The call is reached from `EntryTooltip` (`Source/UI/Dialogs/Dialog_EquipmentEditor.Added.Global.cs:494`) and `DrawAddedGlobal` hover paths (`Dialog_EquipmentEditor.Added.Global.cs:183,192`), and also from other tooltip callers such as `Dialog_EquipmentEditor.Cells.cs:148`, `Dialog_EquipmentEditor.Available.cs:100` and the Added local group partials.
- `Source/UI/Equipment/EquipmentMetadataPanel.cs:498` creates a preview thing via `ThingMaker.MakeThing` in `CreatePreviewThing`, the same potential no-game/no-map risk; guard it as well.
- Required guard: detect missing active game/map before creating any `Thing`, use a safe fallback tooltip/preview without `ThingMaker`, and keep the in-game stat lines unchanged.

### 2. Auto-import list (S1)

- `Source/Mod/OrderedWorkMod.AutoImport.cs` `DrawAutoImportSystem` (line 127) currently builds the union of available library names and selected names via `BuildAutoImportItems` (line 215) and renders every item as a checkbox row (lines 184-206).
- Required change: selected-only add/remove list matching the local tag list pattern, with a picker for adding, selectable non-draggable rows, and right-click removal from the selection only. Applies to the three call sites (`DrawTagsAutoImportSection`, `DrawSchedulerAutoImportSection`, `DrawFocusAutoImportSection`).
- The `Include tags assigned to WorkTypes` checkbox is rendered at `OrderedWorkMod.AutoImport.cs:158-165`; keep its behavior and use `Settings.autoImportTagsIncludeWorkTypes` for S3.

### 3. WorkType tab clothing compatibility (S3)

- `Source/Mod/OrderedWorkMod.WorkTypeClothing.cs:16-90` draws a separate clothing compatibility section: its own info labels, rows with a fixed 45% WorkType label and a compact tag button at the right (button creation around lines 50-74), plus the Apply button.
- `Source/Mod/OrderedWorkMod.RulesTab.cs:64-68` renders that clothing section as a separate `WorkTypeClothingSection` under the WorkType tab, after the `WorkTypes and order` section (`RulesTab.cs:55-60`).
- Required change: unify into the WorkType tab's work-order rows: embed each WorkType's tag button between the color swatch and the WorkType name on the color side, shown only while `autoImportTagsIncludeWorkTypes` is on and hidden when off; preserve the picker, missing-tag warning, and Apply-to-current-save behavior.

### 4. Focus global editor (S4)

- `Source/UI/Dialogs/Dialog_GlobalFocusPresetEditor.cs` has footer Cancel/Save action buttons (lines 109-110 and 202), a separate hour action row (line 262 `DrawHourActions`) with Add/Clear buttons (lines 270-291), and an hour list with Up/Down/Remove buttons (lines 345-357) instead of dragging and right-click removal.
- `DrawHourGrid` (line 218) uses `HourColumns = 12` (line 22), cramped cells with only hour number/count (lines 241-242), and the hour label/message is placed below the list (lines 191-195) instead of under the preset name in its own space. The row list shows extra focus info rather than only WorkType names.
- Nested `Dialog_GlobalFocusWorkTypePicker` (line 543) includes redundant footer buttons including Cancel (line 681) and needs proper proportions/removal of redundant buttons.
- Required change: reuse the drag system, right-click remove from hour list, remove Up/Down/Remove/Clear buttons, show only names, move hour label below the name, color occupied hours with existing colors, give hour cells wider horizontal room, and simplify the picker.

### 5. Scheduler global editor (S5)

- `Source/UI/Dialogs/Dialog_GlobalSchedulePresetEditor.cs` uses a 24-row click list with row pickers and footer Cancel/Save action rows (Cancel at lines 104, 231, 489), plus nested `Dialog_GlobalScheduleAssignmentPicker` (line 344). It does not reuse the existing schedule painter/brush.
- Existing reusable painter/brush modules: `Source/UI/Dialogs/ScheduleBrush.cs` (schedule brush selection/paint, `UiPaintPalette`) and `Source/UI/Dialogs/ScheduleEditorView.cs` (Schedule tab hours module, `UiPaintGesture`); `Source/UI/Layout/UiPaintBrush.cs` is the shared paint helper.
- Required change: reuse that painter/brush module and current schedule colors in the global schedule preset editor, simplify the layout, remove crowded row pickers and redundant picker buttons, and make hours understandable/manageable like the in-game schedule.

### 6. Library picker sizing and Cancel buttons (S6)

- Picker/computed sizing uses `PresetDialogMetrics.PickerWindowSize` in `Dialog_FocusGlobalPresetPicker.cs:55-75` and `Dialog_ScheduleGlobalPresetPicker.cs:55-75`; footers/action rows reserve large fixed areas (for example `FooterHeight` at lines 171-179 in both, action rows at 144-157), matching the report of only 3 of 5 rows visible and an oversized bottom button/text area.
- Cancel buttons appear in standalone dialogs that already have an integrated close X, including `Dialog_FocusGlobalPresetPicker.cs:154-157`, `Dialog_ScheduleGlobalPresetPicker.cs:154-157`, `Dialog_EquipmentGlobalTagPicker.cs:153-156`, `Dialog_GlobalFocusPresetEditor.cs:110,202`, `Dialog_GlobalSchedulePresetEditor.cs:104,231,489`, `Dialog_GlobalLibraryConfirm.cs:80`, `Dialog_GlobalEquipmentTagManager.cs:424,533`, and many other dialogs under `Source/UI/Dialogs`.
- Required change: fix library picker proportions using the tag library design as visual reference (visible rows, compact footer/action area, no oversized text block), and remove Cancel from standalone X-panels while keeping it only in internal modules/confirmations that truly need it.

### 7. Global config snapshots (S7)

- The global config is currently one fixed file: `Source/Config/WorkConfigPaths.cs:16` `GlobalConfigFile = "global-config.owconfig.json"` and `GlobalConfigPath` at lines 42-44 (under `GenFilePaths.ConfigFolderPath/OrderedWork`). `Source/Services/GlobalConfigService.cs:27,88` reads/writes that fixed path.
- `Source/OrderedWork.Core/GlobalConfigSnapshotService.cs` handles export/import of the single snapshot; timestamped backup names are generated around lines 556-562.
- `Source/Mod/OrderedWorkMod.GlobalConfig.cs` (`DrawGlobalConfigSection`, export/import request and confirmation handlers, lines 20-145) currently shows the fixed path and uses `Dialog_GlobalConfigConfirm.cs` (class at line 14, Cancel action at line 82) for overwrite/import confirmation.
- Required change: use a fixed folder that lists multiple named `.owconfig.json` files; validate names and every found file; show an alert and log then abort on invalid/unreadable files; import lists all found options; export asks for a name with a prefilled default so users can overwrite deliberately or save another config without losing existing files, with overwrite confirmation.

## Tasks

- R6.1 (Crash + auto-import + WorkType tab unification — implemented 2026-12-24): Scope: `Source/UI/Dialogs/Dialog_EquipmentEditor.cs` and partials, `Source/UI/Equipment/EquipmentMetadataPanel.cs`, `Source/Mod/OrderedWorkMod.AutoImport.cs`, `Source/Mod/OrderedWorkMod.WorkTypeClothing.cs`, `Source/Mod/OrderedWorkMod.RulesTab.cs`, plus shared UI/picker helpers as needed. Route: guard all tooltip/preview `ThingMaker` paths by active game/map (S2); convert all auto-import systems to selected-only add/remove lists with standard picker (S1); embed WorkType clothing tag button between color swatch and name conditioned on `autoImportTagsIncludeWorkTypes` while preserving picker/missing warning/Apply (S3).
- R6.2 (Focus/scheduler editors + pickers + Cancel cleanup — implemented 2026-12-24): Scope: `Source/UI/Dialogs/Dialog_GlobalFocusPresetEditor.cs`, `Dialog_GlobalSchedulePresetEditor.cs`, `Dialog_FocusGlobalPresetPicker.cs`, `Dialog_ScheduleGlobalPresetPicker.cs`, `Dialog_EquipmentGlobalTagPicker.cs`, shared `PresetDialogMetrics`/`UiPresetDialog` and affected standalone dialogs, reusing `ScheduleBrush.cs`/`ScheduleEditorView.cs`/`UiPaintBrush.cs`. Route: implement drag ordering, right-click-only removal, names-only rows, own hour label space below name, existing-color occupied hours, wider hour cells, painter/brush-based scheduler hours (S4/S5); fix picker proportions and remove Cancel from standalone X-panels, keeping only required internal confirmations (S6).
- R6.3 (Global config named snapshots): Scope: `Source/Config/WorkConfigPaths.cs`, `Source/OrderedWork.Core/GlobalConfigSnapshotService.cs`, `Source/Services/GlobalConfigService.cs`, `Source/Mod/OrderedWorkMod.GlobalConfig.cs`, `Source/UI/Dialogs/Dialog_GlobalConfigConfirm.cs` and new/updated export-name/import-list dialogs, plus localization keys. Route: switch from fixed single file to fixed folder of named `.owconfig.json` files; list/validate all found files; alert+log abort on invalid/unreadable; prefilled export name dialog with overwrite confirmation; import lists all found options (S7).
- R6.4 (Tests, localization, docs and runtime closeout): Scope: `Tests/OrderedWork.Tests`, localization EN/ES/ES-LatAm, relevant docs/task closeout and runtime checklist. Route: cover crash guard/no-game fallback, auto-import add/remove/right-click semantics, WorkType checkbox visibility, editor interactions, picker sizing/Cancel policy, named snapshot validation/list/overwrite/import; preserve missing-mod tolerance and unknown-def warnings (S8). Run `pwsh scripts/verify.ps1` and record runtime validation checklist evidence.

## Log

- L1 (user message, verbatim):

```text
evaluando, se ve mucho mejor el caso pero sugiero lo siguiente.
1. la lista enves de mostrar todo (contraproducente). que sea agregable y eliminable como si fuera la lista local de tag, asi es mas facil gestionar, no sean arrastrables, solo seleccionable y con click derecho permitir quitar solamente de la lista.
2. salto log al abrir el editor tag en config mod: Exception filling window for OrderedWork.UI.Dialog_EquipmentEditor: System.NullReferenceException: Object reference not set to an instance of an object.
[Ref E6EBACA4]
   at Verse.ThingIDMaker.GiveIDTo(Thing t) in Assembly-CSharp.dll:token 0x600187e+0x43
   at Verse.Thing.PostMake() in Assembly-CSharp.dll:token 0x6002a8d+0x0
   at Verse.ThingWithComps.PostMake() in Assembly-CSharp.dll:token 0x6002b7f+0x0
   at Verse.ThingMaker.MakeThing(ThingDef def, ThingDef stuff) in Assembly-CSharp.dll:token 0x6002ae4+0x138
   at OrderedWork.UI.Dialog_EquipmentEditor.BuildApparelTooltip(...) in D:\RimWorld_ModProjects\OrderedWork\Source\UI\Dialogs\Dialog_EquipmentEditor.cs:line 408
   at OrderedWork.UI.Dialog_EquipmentEditor.EntryTooltip(EquipmentEntry entry) in ...Added.Global.cs:line 505
   at ...DrawAddedGlobal...
3. mejor unifiquemos en work control tab a tipos de trabajo y compatibilidad. la idea es si esta activo el check de incluir tags de worktypes, aparescan los botones entre el color y el nombre, alineandose en el lado del color, y si se apaga, desaparecerian los botones.
4. no habia revisado la interfaz de foco para gestionar, esta casi bien, pero por ejemplo el picker volviste cometer el problema de agregar botones inecesarios, se ve apretada las "horas cells" sugiero mas lineas para tener mas espacio horizontal y que cambie de color para saber que ya tiene un trabajo adentro en dicha hora. tambien te complicaste a no usar el sistema de drag, quita botones y click derecho para quitar,la hora esta abajo, eso es incomodo, mejor que aparesca debajo de nombre como un espacio propio, note que ademas trata de mostrar toda la info dentro del foco. mejor simplificar eso a la vista del editor, y que solo muestre el nombre. BOTONES de cancelar se quitan si el panel tiene la x integrada, solo se usa cancelar si es para un modulo interno que lo necesite y muy rara ves lo usamos. son casos especifico.
note que el picker que muestra la biblioteca esta algo mal proporcionado, solo veo 3 elementos de 5 y esta muy alto un tipo de espacio donde se ubica los botones y un texto, basicamente el diseño de tag biblioteca es una buena referencia si no estuviera con error de log.
el gestor de horario ni se diga el diseño. literal pudiste usar el modulo de pintor y seria mas que suficiente, junto los colores actualmetne usado(eso en ambos editores).
resumiendolo, simplifica responsabilidades, y utiliza un diseño mas agradable, apruebo que se apile en filas las horas pero deben entenderse lo que se ve y facil de gestionar como en el juego.
```

- L2 (latest addendum, verbatim):

```text
otro punto con el exportar e importar, deberia listar toda las opciones que encuentra de ruta, es mas flexible y seguro. y al exportar igual, permitir elegir un nombre pero dejar ya un nombre prestablecido, asi si quiere sobre escribir o guargar otra config, no se pierda.
```

- L3 (2026-12-24): Docs-only organization. Captured the evaluated Round 2 feedback and stack trace into this task file for the next implementation batch (R6); no code or schema changes.
- L4 (2026-12-24): Implemented R6.1 S1/S2/S3. S2: added `EquipmentThingSafety` (`CanCreateThing(Current.Game != null, Find.CurrentMap != null)`, `TryMakeThing`) and routed `Dialog_EquipmentEditor.BuildApparelTooltip` and `EquipmentMetadataPanel.CreatePreviewThing`/`OpenInfoCard` through it; no-game tooltip uses localized `OrderedWork.Equipment.Editor.StatsUnavailable`, in-game stats unchanged. S1: `OrderedWorkMod.AutoImport` lists only selected names in selectable non-draggable picker rows, adds via compact `Add...` opening new footer-free `Dialog_AutoImportItemPicker` (only unselected available names, click/Enter add-close, Esc/X close, empty state), right-click removes only from the selection, modes/retention/include-WorkTypes/notices/sections/caches preserved. S3: `WorkOrderRulesPanel` embeds the compact WorkType clothing tag button between the color swatch and name only while `autoImportTagsIncludeWorkTypes` is on, preserving picker/missing-tag tooltip/one-tag rule; removed standalone clothing row list, kept notices and Apply to current save. Tests: added `TestEquipmentThingSafetyGuards`, `TestAutoImportSelectedOnlyPickerWiring`, `TestWorkTypeTabClothingRowIntegration`; updated auto-import/WorkType wiring guards; observed RED (5 failures) then GREEN; suite 468→471, build 0/0, localization 0/0 (`pwsh scripts/verify.ps1`). Docs/counts synced; no commit/DLL copy; in-game runtime validation pending.

- L5 (2026-12-24): Implemented R6.2 S4/S5/S6. S4: `Dialog_GlobalFocusPresetEditor` now draws an 8-column stacked 24-hour grid colored by the existing `WorkTypeColorRegistry`/`WorkTypeColorRules` palette for occupied hours (empty default, row zebra, hover/selected border), a dedicated `DrawHourLabelRow` below the name with the hour summary and compact `Add work`, and a WorkType-name-only `UiDragList` list (drag reorder, right-click removes only from that hour via `FocusPresetEditorRules`); removed Up/Down/Remove/Clear action buttons and the footer Cancel; nested `Dialog_GlobalFocusWorkTypePicker` is footer-free single-click/Enter choose-close with `PickerWindowSize` and five-row sizing. S5: `Dialog_GlobalSchedulePresetEditor` reuses `ScheduleBrush`/`UiPaintGesture` over an 8-column stacked 24-hour `UiScrollPane` paint grid with `ScheduleVisuals.AssignmentColor`/`ShortLabel` colors, click/drag paint and right-click reset to the fallback assignment via `SchedulePresetEditorRules.Paint`, a footer-free `Dialog_GlobalScheduleAssignmentPicker` brush picker, preserved unknown def text/tooltip and Save-only actions. S6: global library pickers (`Dialog_EquipmentGlobalTagPicker`, `Dialog_ScheduleGlobalPresetPicker`, `Dialog_FocusGlobalPresetPicker`) drop footer action rows, choose on single click/Enter and reserve footer space only for a warning row so at least five rows fit at normal screen height; standalone R3/R6 X dialogs have no Cancel footer while destructive confirmations (`Dialog_GlobalLibraryConfirm`, `Dialog_GlobalEquipmentTagDeleteConfirm`, `Dialog_GlobalEquipmentTagReplaceConfirm`) keep explicit Cancel. Added EN/ES/ES-LatAm key `OrderedWork.GlobalSchedule.Editor.Brush` and updated Hint/RowTip/PickHint copy. Tests first: added `TestGlobalPresetEditorStateRules`, `TestFocusGlobalEditorRedesignWiring`, `TestScheduleGlobalEditorPainterWiring`, `TestGlobalPickerProportionsAndCancelPolicy` and updated R3 wiring markers; observed RED (compile failures for missing `FocusPresetEditorRules`/`SchedulePresetEditorRules`), then GREEN; suite 471→475, build 0/0, localization 0/0 (`pwsh scripts/verify.ps1`). Docs/counts synced; no commit/DLL copy; in-game runtime validation pending.
