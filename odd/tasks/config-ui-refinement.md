# Config Mod UI refinement — next implementation batch

Status: `R1 (WorkType clothing picker refinement), R2 (Config Mod tabs/placement + shared checkbox rows) and R3 part 1 (explicit Update global... export) implemented pending runtime validation; R3 part 2 (global managers) and R4–R5 planned.`

Date: 2026-12-24 (docs-only; no code, schema or UI changes).

Source: user post-implementation feedback after Batches 1–6 (per-save import/export, auto-import, global tag manager, Scheduler/Focus and full global config). The verbatim message is preserved in `## Log` L1. This document organizes the evaluated elements into the next implementation batch (R1–R5) and records what the current code does.

## Specs

- S1 (Config UI standardization — WorkType clothing picker): User: "el boton es mas pequeño y dinamico al texto interon hasta un limite para evitar luchar con el nombre dle worktype. dentro usar picker ya conocidos, enves de un boton de "ninguno" y "cancelar ,seleccionar" opto por sin botones, y que "ninguno" sea una opcion de la zebra."
  - The WorkType clothing tag button is compact and sized dynamically to its text up to a bounded limit so it does not fight the WorkType name.
  - The chooser uses the established picker pattern, with no footer Cancel/None/Select buttons; `None` is a zebra-row option in the list and clears the tag.
- S2 (Tabs/placement): User: "sobre la posicion de los export plantilla, mejor que esten cada uno en su tab respectivo. por ejemplo el de sheduler y foco van en foco que sera renombrado sheduler."
  - Each system's template/export-import controls live in its own tab.
  - Scheduler and Focus controls belong in the Focus tab, renamed to Scheduler.
- S3 (Checkbox row readability): User: "sugiero un diseño en worktype si es posible: mover el inoco del check a la isquierda antes del texto enves del otro extremo, O que al pasar sobre dicho checks se ilumine toda la fila para saber que check esta modificando y leyendo. la tercera opcion es agregar texto que toque el check como una linea de "---" y eso aplicarlo en toda la interfaz de config mod para facilitar su lectura."
  - Improve checkbox row readability across Config Mod: left-aligned check icon before the label, full-row hover highlight, and/or a separator/leader line joining the check to its text. Recommendation in R2 combines the reusable row pattern and evaluates the presentation choice with the user.
- S4 (Explicit update/replace export): User: "noto que el lote 2 falto un remplace export o update export. que es el guardar pero sobre un global ya existente."
  - Save/export dialogs must offer an explicit action to save the current item over a chosen existing global, preserving that global's name and id. Existing same-name conflict replacement stays.
- S5 (Global managers for Tags/Scheduler/Focus): User: "tambien note que no habia menu donde ver y tocar los globales. seria crear un espacio especifico para ver los globales guardados, revisarlos y poder actualizarlos, crear mas, borrarlos, y me atrevo a decir que seria para los 3 que tenemos, tags, shedulers,focos."
  - Provide a dedicated global-library manager surface for Tags, Scheduler presets and Focus presets to view/review, create, edit/update, delete and replace global records, accessible from their respective tabs.
- S6 (Global config warning + profile evaluation): User: "[Ordered Work] Global config import warnings: Defs faltantes conservadas como texto: OrderedWork_ds_1 ... esta si es mas inusual porque siento que te complicaste. vs usar perfiles, o quizas no se que son los perfilez y que tan bien se an mantenido, quizas una revision de estos seria bueno. pero mi pensamiento era que con perfiles se puediera cargar config para todo el mod para evitar configurar desde 0 si uno no quiere + seguridad de revision para evitar fallos al cargar."
  - Eliminate the false missing-def warning when importing a global config exported from the same environment (e.g. synthetic profile WorkType `OrderedWork_ds_1`).
  - Evaluate the existing profile system (what profiles contain, how they are maintained/saved/pending/backed up) against loading complete mod configuration, and propose whether profiles should become full-config snapshots or remain separate structural profiles, with validation/revision safety and no duplicate user-facing systems.

## Audit findings

### 1. WorkType clothing picker (S1)

- `Source/Mod/OrderedWorkMod.WorkTypeClothing.cs:16-75` draws the WorkType clothing template rows: a fixed 45% label column and an ellipsis button across the remainder (`UiButtonBar.ButtonEllipsis` at line 55); there is no compact dynamic-width text button with a bounded maximum.
- The row label and button can still compete for width on long WorkType names.
- `Source/UI/Dialogs/Dialog_WorkTypeClothingTagPicker.cs:76-160` uses the standard frame/scroll/picker row rendering, but also reserves an action row at the bottom and draws `Cancel`, `None` and `Select` buttons (lines 131–160). There is no `None` row inside the zebra list, and selection requires selecting a row and then confirming with `Select` (or double-click/Enter).
- Existing exact-global-name-only behavior, missing tag tooltip (`no se encontró archivo con dicho nombre`) and clear semantics should be preserved when the picker is standardized.

### 2. Config Mod tabs and section placement (S2)

- `Source/Mod/OrderedWorkMod.SettingsTabs.cs:18-95` defines 6 tabs: General, Equipment, WorkType, Focus (enum `SchedulerFocus`, label key `OrderedWork.Config.SettingsTab.SchedulerFocus` = `Focus` in `Languages/English/Keyed/OrderedWork.Config.xml:138`), Zones and Advanced.
- Section map (`SectionKeysByTab`, lines 73–95):
  - General: core, `general-auto-import`, work control, profiles, danger.
  - Equipment: equipment system, quality colors, `equipment-global-tags` (global tag manager section).
  - WorkType: work order, `work-type-clothing-tags` (WorkType clothing template), recommendation pins/weights, split/merge order, skill tint colors.
  - Focus: `scheduler-focus` (focus planning toggle/priority columns only).
  - Zones: safe zones.
  - Advanced: diagnostics and `general-global-config` (full global configuration export/import).
- Current wiring:
  - Auto-import section is drawn in General (`Source/Mod/OrderedWorkMod.GeneralTab.cs:243`) and contains Tags, Scheduler presets and Focus presets together (`Source/Mod/OrderedWorkMod.AutoImport.cs:72-115`).
  - WorkType clothing template is in WorkType (`Source/Mod/OrderedWorkMod.RulesTab.cs:64-68`).
  - Global tag manager is in Equipment (`Source/Mod/OrderedWorkMod.SettingsTabs.cs:272-273`).
  - Full global config is in Advanced (`Source/Mod/OrderedWorkMod.SettingsTabs.cs:583-587`).
  - Only Tags have an explicit global manager (`Source/UI/Dialogs/Dialog_GlobalEquipmentTagManager.cs`); Scheduler/Focus only have import source pickers (`Dialog_ScheduleGlobalPresetPicker`, `Dialog_FocusGlobalPresetPicker`).
- Proposed organization: rename the Focus tab label to `Scheduler`; move Tags auto-import/template/import-export controls to Equipment; move Scheduler and Focus auto-import/template/import-export controls and global managers to the renamed Scheduler tab; keep full global configuration in Advanced unless the user chooses otherwise (confirmation point 1).
- The section keys and tab mapping are asserted by existing structural tests (`TestSettingsTabMapping` and related UI wiring tests), so moving sections must update those tests deliberately.

### 3. Checkbox row readability (S3)

- Config Mod currently uses vanilla `list.CheckboxLabeled` / `Widgets.CheckboxLabeled` directly across tabs, for example:
  - `Source/Mod/OrderedWorkMod.SettingsTabs.cs:185,197,221,234,240,382,422,443,468,559`
  - `Source/Mod/OrderedWorkMod.GeneralTab.cs:26,31,229,233,250,256`
  - `Source/Mod/OrderedWorkMod.RulesTab.cs:22,75`
  - `Source/Mod/OrderedWorkMod.AutoImport.cs:153,208`
- There is no shared Config Mod checkbox-row helper that places the check icon to the left of its text, highlights the entire row on hover, or draws a separator/leader line (`---`) from the check to the label.
- The vanilla layout places the checkbox at the left of its own rect but without a shared full-row hover/separator treatment; long labels and dense sections are harder to scan across tabs.
- Proposal: add one reusable Config Mod checkbox row helper (not per-tab copies) with left-aligned icon, full-row hover highlight, and optional separator/leader line, then migrate Config Mod checkboxes to it. Which of the three user-suggested treatments to adopt is a confirmation point (2).

### 4. Export update/replace gap (S4)

- Same-name export conflict replacement exists for all three systems:
  - Tags: `Source/UI/Dialogs/Dialog_EquipmentSetName.cs:321` opens `Dialog_EquipmentSetExportConflict` (`Source/UI/Dialogs/Dialog_EquipmentSetExportConflict.cs`), retrying export with `replaceGlobalId` and preserving the existing global name/id.
  - Scheduler: `Source/UI/Dialogs/Dialog_SchedulePreset.cs:575-580` opens `Dialog_ScheduleExportConflict`.
  - Focus: `Source/UI/Dialogs/Dialog_FocusPreset.cs:579-584` opens `Dialog_FocusExportConflict`.
- What is missing: an explicit action to export/save the current item over a chosen existing global whose name/id differs from the current item (user: `replace export` / `update export`).
- Backend note: Tags already exposes strict global load/delete/replace-content operations (`TryLoadGlobalTag`, `DeleteGlobalTag`, `ReplaceGlobalTagContent`); Scheduler/Focus snapshot services expose `ListGlobalLibrary` and strict `TryLoadGlobalPreset` plus export/import/replace-local operations, but no global delete/replace-content operations yet. R3 needs the equivalent replacement backend for Scheduler/Focus (or a shared deterministic contract) while preserving target global name/id and existing conflict behavior.

### 5. Global managers for Tags/Scheduler/Focus (S5)

- Existing manager: only `Source/UI/Dialogs/Dialog_GlobalEquipmentTagManager.cs` provides view/review/create/edit/delete/replace for global equipment tags (library-mode editor/load/name flows over the fixed global library).
- Scheduler and Focus have import-source pickers only; there is no global manager panel to review or modify global scheduler/focus presets.
- Store layer already has explicit global library APIs:
  - `EquipmentSetStore` (`LibraryDirectoryPath`, `LibraryPathFor`, `LoadLibraryAll`, `TryLoadLibraryById`, `SaveLibrary`, `DeleteLibrary`)
  - `SchedulePresetStore` (same explicit global library methods)
  - `WorkFocusPresetStore` (same explicit global library methods)
- Need one consistent manager experience for all three: list/refresh with strict diagnostics, create, edit/update, delete with destructive confirmation, replace content with destructive confirmation, fixed global folder only, no writes to active save-local containers, cache/name invalidation on change, and localized EN/ES/ES-LatAm strings.

### 6. Global config warning and profile system (S6)

- `Source/Services/GlobalConfigService.cs:92-108` builds `GlobalConfigValidationContext` using only live `DefDatabase<...>.GetNamedSilentFail` checks for ThingDef, WorkTypeDef, WorkGiverDef and TimeAssignmentDef, plus `ModLister` for mods.
- Synthetic/profile-generated WorkTypes (for example split names built by `Source/Mod/SplitMerge/SplitMergePanel.cs:504-522` as `OrderedWork_<label>_<n>`, such as `OrderedWork_ds_1`) exist in profile data but not as live `DefDatabase<WorkTypeDef>` entries. Exporting and re-importing the same snapshot therefore emits a false missing-def warning (`Defs faltantes conservadas como texto: OrderedWork_ds_1`) even though nothing is actually missing.
- Existing profile system (audit input, not yet changed):
  - `WorkConfigProfile` stores structural WorkType data: split/merged definitions, labels/action words/descriptions, visibility/hidden flags, order, mod ownership, giver order/mod, and WorkType→equipment-set assignment.
  - `WorkConfigProfileBuilder` captures live defs into that profile shape; `WorkConfigProfileService` handles ordering, normalization and live reconciliation (new mods/WorkTypes/Givers).
  - `WorkConfigStore` + serializer/resolver support active profile, selected profile name, pending edits (`*.pending.json`, applied on next startup) and backup copies when saving profiles.
  - `ProfilesPanel` (`Source/Mod/Panels/ProfilesPanel.cs`) exposes profile list, selection, pending write and persistence on restart.
  - The full global config snapshot (`GlobalConfigSnapshot` / `GlobalConfigService`) already includes ModSettings, all global profiles with active profile, and the global equipment/schedule/focus/work libraries. Its scope overlaps conceptually with "profiles as full config".
- Required evaluation before any large profile rewrite: document what profiles are today, what they cover and do not cover, and whether to (a) keep the low-level structural profile system and add a separate user-facing full-config profile, or (b) consolidate profiles as complete safe mod-config snapshots with validation/revision/backup behavior, avoiding duplicate user-facing systems. Fix the false warning in either direction.

## Next batch plan

- R1 — WorkType clothing picker UI standardization (S1). — **Done 2026-12-24 (suite 458; pending in-game visual/input validation)**: compact text-dynamic picker button (measured + `CompactTagButtonPadding`, clamped to `CompactTagButtonMinWidth`/`CompactTagButtonMaxWidth`, ellipsized with full-name tooltip) and standardized `Dialog_WorkTypeClothingTagPicker` (None first zebra row, existing global tag rows, missing stored name warning row, no footer buttons, click/Enter selects and closes, Esc/X closes unchanged); see L3.
  - Scope: compact dynamic-width tag button bounded to a maximum so long WorkType names keep space; standardize `Dialog_WorkTypeClothingTagPicker` to the known picker pattern, remove footer Cancel/None/Select buttons, add `None` as the first zebra row option (clearing the tag), preserve click/double-click/keyboard selection, exact-global-name list, missing-tag tooltip and clear behavior.
  - Files: `Source/Mod/OrderedWorkMod.WorkTypeClothing.cs`, `Source/UI/Dialogs/Dialog_WorkTypeClothingTagPicker.cs`, shared picker/metrics helper if needed, EN/ES/ES-LatAm keys, focused UI wiring/structure tests.
  - Acceptance/tests: picker exposes `None` in the list and no footer action row; row button is bounded to the text with a max limit; selection still updates the WorkType template and missing tags still show the exact tooltip.

- R2 — Config Mod tabs/placement + checkbox rows across Config Mod (S2, S3). — **Done 2026-12-24 (suite 460; pending in-game visual/input validation)**: renamed the Focus tab label to `Scheduler` (EN/ES/ES-LatAm one-word labels; existing enum/section key `SchedulerFocus` kept), moved Tags auto-import to Equipment next to the global tag library (`equipment-auto-import-tags`), moved Scheduler/Focus auto-import into the Scheduler tab as separate sections (`scheduler-auto-import`/`focus-auto-import`), removed the combined General auto-import section (General now 4 unique sections), kept the WorkType clothing template in WorkType and full global config in Advanced, and added shared `Source/UI/Layout/UiCheckboxRow.cs` (checkbox left of label, full-row hover, subtle leader/separator line, disabled/tooltip, whole-row/label toggling, `UiSpacing.ControlHeight` rows) migrated across all Config Mod checkboxes; see L4.
  - Scope: rename the Focus tab label to `Scheduler`; move Tags auto-import/template/import-export sections to Equipment; move Scheduler and Focus auto-import/template/import-export controls and global manager entry points to the Scheduler tab; keep full global configuration in Advanced pending confirmation; add a reusable Config Mod checkbox row helper (left icon before text, full-row hover highlight, optional separator/leader line) and migrate Config Mod checkboxes to it; update section keys, tab mapping and scroll state while preserving existing settings values and behavior.
  - Files: `Source/Mod/OrderedWorkMod.SettingsTabs.cs`, `Source/Mod/OrderedWorkMod.GeneralTab.cs`, `Source/Mod/OrderedWorkMod.RulesTab.cs`, `Source/Mod/OrderedWorkMod.AutoImport.cs`, new shared row helper under `Source/UI/Layout/` (name chosen in implementation), `Languages/*/Keyed/OrderedWork*.xml`, `Tests/OrderedWork.Tests` structural/localization tests.
  - Acceptance/tests: `TestSettingsTabMapping` and UI wiring tests updated for new placements and `Scheduler` label; checkbox helper is the single row path used by Config Mod tabs; EN/ES/ES-LatAm key parity 0/0; all existing checkbox settings still toggle and persist.

- R3 — Global managers for Tags/Scheduler/Focus + explicit Update existing global export (S4, S5). — **Part 1 done 2026-12-24 (suite 463; pending in-game validation): explicit `Update global...` added to all three save/export surfaces with refreshed strict global target picker, blocking update-global confirmation naming the target, `replaceGlobalId` backend path preserving target Name/Id, no local save, failure alert/log and missing-def warnings; shared adaptive action-button widths via `PresetDialogMetrics.FitActionButtonWidth`/`UiPresetDialog.MeasureActionButtonWidth`; see L5. Part 2 (global managers for Tags/Scheduler/Focus, including Scheduler/Focus delete/replace-content backend) remains planned.**
  - Scope: provide consistent global-library manager UI for Tags, Scheduler presets and Focus presets accessible from their tabs: view/review list with strict diagnostics, create, edit/update, delete (destructive confirmation), replace content (destructive confirmation), fixed global folder only, no save-local writes, cache invalidation. Add explicit `Update existing global...` in Tags/Scheduler/Focus save/export dialogs: choose a target existing global, preserve target global name/id, replace its content through the backend, with confirmation; keep existing same-name conflict replace. Add any missing Scheduler/Focus global replace/delete backend needed by the shared manager.
  - Files: `Source/UI/Dialogs/Dialog_GlobalEquipmentTagManager.cs` (generalize/reuse), Scheduler/Focus manager dialogs or shared panel, `Source/UI/Dialogs/Dialog_EquipmentSetName.cs`, `Dialog_SchedulePreset.cs`, `Dialog_FocusPreset.cs`, `Source/Services/*SnapshotService.cs`, `Source/OrderedWork.Core/*SnapshotService.cs`, `Source/Mod/OrderedWorkMod.SettingsTabs.cs`, EN/ES/ES-LatAm keys, tests.
  - Acceptance/tests: each manager lists and mutates only fixed global libraries; invalid files alert + log and abort without mutation; update-existing-export preserves target name/id and content is replaced with confirmation; no local store changes from manager operations; localized UI parity and structural tests.

- R4 — Global config false-warning fix + profile system audit/consolidation proposal (S6).
  - Scope: fix `GlobalConfigService.BuildContext` validation so profile-defined synthetic WorkTypes (e.g. `OrderedWork_ds_1`) are recognized/validated from profile data during export→import in the same environment instead of being warned as missing, while truly missing defs/mods still warn and remain preserved as text. Audit the existing profile system and produce a documented design proposal (before any large rewrite) covering: structural profile vs complete full-mod config profile, relationship with global config snapshot, pending/revision/backup safety, validation, migration and avoiding duplicate user-facing systems. Ask the user's direction (confirmation point 4) before implementing a consolidation.
  - Files: `Source/Services/GlobalConfigService.cs`, `Source/OrderedWork.Core/GlobalConfigSnapshot*.cs`, `Source/Config/WorkConfigProfile*.cs`, `Source/Config/WorkConfigStore.cs`, `Source/Config/WorkConfigSerializer.cs`, `Source/Mod/Panels/ProfilesPanel.cs`, docs, tests.
  - Acceptance/tests: export→import same environment with a synthetic profile WorkType produces no false missing warning and preserves profile data; a genuinely missing def still produces a warning and preserved text; profile audit/proposal document updated; profile round-trip/pending/backup safety covered if touched.

- R5 — Docs, localization, tests and runtime validation.
  - Scope: update all affected reference/how-to docs and task docs, localization EN/ES/ES-LatAm, test counts, README/STATUS/CHECKLIST/CHANGELOG as required by `docs/how-to/change-safety.md`; add manual in-game runtime checklist for moved tabs, standardized picker/checkbox rows, global managers, update-existing-export and global config import warning. Run `pwsh scripts/verify.ps1` and record exact build/test/localization evidence.
  - Files: `docs/**`, `Languages/**`, `Tests/**`, `odd/tasks/config-ui-refinement.md`, `odd/tasks/per-save-config-import-export.md`, README/STATUS/CHECKLIST/CHANGELOG.
  - Acceptance: verification passes with 0 build warnings/errors and localization parity 0/0; runtime validation items remain tracked as pending until observed in-game.

## Open confirmation points

1. Tab placement: confirm Tags auto-import/template/export-import controls move to Equipment, Scheduler+Focus auto-import/template/export-import controls and managers move to the tab renamed from Focus to Scheduler, and full global configuration stays in Advanced. (Should full global configuration move elsewhere?)
2. Checkbox style: confirm the shared Config Mod checkbox row should use the recommended combination (left icon before text + full-row hover highlight + optional separator/leader line), or choose only one of the three user-suggested treatments.
3. R3 update existing global UI: confirm the explicit `Update existing global...` action appears in the Save/Export dialog, lets the user select an existing global target, and replaces its content while preserving the target global name and id (alongside the existing same-name conflict replace).
4. Profiles direction: after the R4 audit, confirm whether profiles should become complete mod-config profiles/full snapshots (with validation/revision/backup safety) or remain low-level structural profiles separate from full global config. The false missing-def warning is fixed regardless.

## Log

L1. User (verbatim):
> evaluando, esta algo tosco pero para iniciar es util.
> sugiero entonces buscar estandarizar el diseño implementado para que coincida con lo ya acostunbrado a usar.
> por ejemplo con worktypes config mod:
> el boton es mas pequeño y dinamico al texto interon hasta un limite para evitar luchar con el nombre dle worktype.
> dentro usar picker ya conocidos, enves de un boton de "ninguno" y "cancelar ,seleccionar" opto por sin botones, y que "ninguno" sea una opcion de la zebra.
> sobre la posicion de los export plantilla, mejor que esten cada uno en su tab respectivo. por ejemplo el de sheduler y foco van en foco que sera renombrado sheduler.
> sugiero un diseño en worktype si es posible: mover el inoco del check a la isquierda antes del texto enves del otro extremo, O que al pasar sobre dicho checks se ilumine toda la fila para saber que check esta modificando y leyendo. la tercera opcion es agregar texto que toque el check como una linea de "---" y eso aplicarlo en toda la interfaz de config mod para facilitar su lectura.
> noto que el lote 2 falto un remplace export o update export. que es el guardar pero sobre un global ya existente.
> tambien note que no habia menu donde ver y tocar los globales. seria crear un espacio especifico para ver los globales guardados, revisarlos y poder actualizarlos, crear mas, borrarlos, y me atrevo a decir que seria para los 3 que tenemos, tags, shedulers,focos.
> ya comprobe que almenos funcione el sistema, lo cual lo solicitado son extras y refinar la interfaz.
> ,acabo de usar lo de export e import global de avanzado;
> [Ordered Work] Global config import warnings: Defs faltantes conservadas como texto: OrderedWork_ds_1
>     at Verse.Log.Warning(String text) ...
>  esta si es mas inusual porque siento que te complicaste. vs usar perfiles, o quizas no se que son los perfilez y que tan bien se an mantenido, quizas una revision de estos seria bueno.
> pero mi pensamiento era que con perfiles se puediera cargar config para todo el mod para evitar configurar desde 0 si uno no quiere + seguridad de revision para evitar fallos al cargar.
>
> fueron varios elementos que vi asi que primero seria bueno reorganizar lo evaluado para la siguiente tanda.

L2. 2026-12-24 — Docs-only organization (no code/schema/UI changes): evaluated post-implementation Config Mod feedback organized into Specs S1–S6, current-code audit findings, R1–R5 next-batch plan and open confirmation points; pointer added in `odd/tasks/per-save-config-import-export.md` L19.
L3. 2026-12-24 — R1 (S1) implemented (suite 456→458; build 0 warnings/0 errors; localization 0/0). `WorkTypeClothingTagRules` adds pure `CompactTagButtonWidth`/`FitCompactTagButtonLabel`/`BuildPickerOptions`/`InitialPickerSelection`/`ResolvePickerSelection` plus `WorkTypeClothingTagPickerOption` (None first, existing exact global names, missing stored name warning row, exact selection). `OrderedWorkMod.WorkTypeClothing.cs` replaces the full-width ellipsis tag button with a measured compact button clamped to 72–180 px (available width capped), ellipsized label with full-name tooltip, existing warning tint/tooltip and Apply flow unchanged. `Dialog_WorkTypeClothingTagPicker` now uses `UiPresetDialog.DrawPickerRow`/`UiScrollPane`/`HandleListKeys`/`TryConsumeConfirm`, has no footer None/Cancel/Select action row, selects None (clear) or a row immediately on click/Enter and closes, and shows the current selection (selected border) including a missing stored tag with the exact `no se encontró archivo con dicho nombre` warning tooltip; no free-text field. EN/ES/ES-LatAm `PickerHint` copy updated and unused `WorkTypeClothing.Select` removed with parity 0/0. Tests first: `TestWorkTypeClothingPickerRules` and `TestWorkTypeClothingPickerRefinementWiring` (plus updated existing wiring expectations) observed RED (missing rules/types) then GREEN; 458/458 tests.
L5. 2026-12-24 — R3 part 1 (S4) implemented (suite 460→463; build 0 warnings/0 errors; localization 0/0). Added explicit EN `Update global...` / ES-ES-LatAm `Actualizar global...` action to `Dialog_EquipmentSetName` (non-library), `Dialog_SchedulePreset` save mode and `Dialog_FocusPreset` save mode alongside Save/Export/Save & Export with measured adaptive action-button widths (`PresetDialogMetrics.FitActionButtonWidth`/`UiPresetDialog.MeasureActionButtonWidth`, wired widths included in initial window sizing) so all labels stay readable. The flow opens the refreshed single-select global picker (`Dialog_EquipmentGlobalTagPicker`/`Dialog_ScheduleGlobalPresetPicker`/`Dialog_FocusGlobalPresetPicker`, now with optional `strictLibrary` mode/`Blocked` flag: empty libraries show the existing empty state and disabled confirm; unreadable/invalid global files alert via `Messages.Message` + `Log.Warning` and abort before opening the picker with no mutation; pickers list only the fixed global library with shared zebra/scroll/row patterns and no per-frame disk reads). Selecting a target opens the blocking `Dialog_*ReplaceConfirm` update-global overload naming the target (keeps existing import/replace constructor/messages), and confirming calls `ExportTagToGlobal`/`ExportPresetToGlobal` with `replaceGlobalId: target.Id` so the backend normalizes content and preserves target global Name/Id while surfacing schedule/focus missing-def warnings via the transfer helpers. The action is disabled unless the shared name state is valid and an in-memory snapshot/capture exists; Update global never calls `onSave`/`SaveCurrent` or the local store, while Save & Export still saves local first and existing same-name `Dialog_*ExportConflict` behavior remains intact; backend failures alert/log and leave stores unchanged. Added EN/ES/ES-LatAm `OrderedWork.{Equipment,Schedule,Focus}.Export.UpdateGlobal*` keys (parity 0/0). Tests first: added `TestPresetActionWidths`, `TestUpdateGlobalExportWiringAndLocalization` and `TestUpdateGlobalExportBackendPreservesTargetAndWarnings` (observed RED compile failure missing `FitActionButtonWidth` then GREEN); 463/463 tests, `pwsh scripts/verify.ps1` build 0/0 + localization 0/0. In-game runtime validation of the three Update global flows remains pending; R3 part 2 global managers remain planned.
L4. 2026-12-24 — R2 (S2, S3) implemented (suite 458→460; build 0 warnings/0 errors; localization 0/0). `SettingsTabs` renames the tab fallback/label to `Scheduler` (key `OrderedWork.Config.SettingsTab.Scheduler`, EN `Scheduler`, ES/ES-LatAm `Planificador`; enum `SchedulerFocus` and section key `scheduler-focus` unchanged) and updates the section map to General 4 (core/work-control/profiles/danger), Equipment 4 (equipment/quality/tags-auto-import/global-tags), WorkType 6, Scheduler 3 (scheduler-focus/scheduler-auto-import/focus-auto-import), Zones 1, Advanced 2 = 20 unique sections. `OrderedWorkMod.AutoImport.cs` splits the draw path into `DrawTagsAutoImportSection`/`DrawSchedulerAutoImportSection`/`DrawFocusAutoImportSection` over the same `DrawAutoImportSystem` (3 segmented Ninguno/Lista/Todo buttons, Lista-only editable disabled-retained checkboxes, Tags/Lista-only include-WorkTypes checkbox, Lista/Todo notices, 1 s caches unchanged); `GeneralTab` drops the combined section; `SettingsTabs` Equipment hosts Tags before the global tag manager and Scheduler hosts Focus planning + both auto-import sections; WorkType clothing template and Advanced global config stay put (Scheduler/Focus global manager entry points remain R3). New `Source/UI/Layout/UiCheckboxRow.cs` (`UiCheckboxRowMetrics`/`CheckboxRowLayout` pure geometry + `UiCheckboxRow.Draw(Rect|Listing_Standard, label, ref bool, disabled, tooltip)`) draws a left checkbox, full-row `Widgets.DrawHighlight`, theme-aware `UiColors.BorderDefault` leader + bottom separator, ellipsized label and single row/icon click toggle with disabled/tooltip support; all Config Mod checkboxes in `OrderedWorkMod.GeneralTab.cs`/`RulesTab.cs`/`SettingsTabs.cs`/`AutoImport.cs` migrated with no direct `CheckboxLabeled`/`Widgets.Checkbox` left in `Source/Mod` (source guard). EN/ES/ES-LatAm `OrderedWork.xml` adds the Scheduler tab and three auto-import section title keys, removes the obsolete General auto-import and PendingSystemsNote keys (parity 0/0). Tests first: updated `TestSettingsTabMapping`/`TestAutoImportAndWorkTypeClothingUiWiring` and added `TestConfigModR2TabsAndPlacement`/`TestUiCheckboxRowGeometryAndSourceGuard`; observed RED (CS0103 `UiCheckboxRowMetrics`/CS0246 `CheckboxRowLayout`, missing new section/key markers) then GREEN; 460/460 tests, `pwsh scripts/verify.ps1` build 0/0 + tests pass + localization 0/0. Existing in-game runtime checks for renamed tabs, moved auto-import controls and checkbox rows remain pending.
