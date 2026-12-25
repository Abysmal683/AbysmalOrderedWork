# Config UI polish — R7

## Status

R7.1 implemented in code/tests/docs (suite 483, build 0 warnings/0 errors, localization 0/0), pending in-game runtime visual validation. Global library pickers/managers and global config snapshot lists now show only name + date; the global Focus/Schedule editors no longer reserve a bottom summary/context label.

## Specs

- S1 (Library pickers/managers show only name + date): global Focus, Schedule and Tag library managers and the Focus, Schedule and Tag global pickers list rows with the display name plus the modified date only. Content previews (`FocusPresetPreview.Describe`, `SchedulePresetPreview.Describe`, set details) leave the rows and tooltips; tooltips keep name/date plus the action hint only. Modified dates use `LibraryRowRules` consistent formatting with a localized fallback when empty/invalid. Selection, hover, double-click/Enter activation, strict invalid-file diagnostics and actions stay unchanged.
- S2 (Global config import/export lists show only name + date): `Dialog_GlobalConfigImportPicker` and the existing list in `Dialog_GlobalConfigExport` show only snapshot name + date, never content metadata/counts or content preview tooltips. Invalid snapshots stay minimally marked (date + Invalid) and selecting one still logs/alerts and aborts with no state change; the list is refreshed from `ListGlobalConfigSnapshots` on every open.
- S3 (No summary/context labels in global editors): `Dialog_GlobalSchedulePresetEditor` drops the bottom message row that showed `SchedulePresetPreview.Describe` (no empty reserved message area; brush/paint grid, name validation and Save remain). `Dialog_GlobalFocusPresetEditor` drops the bottom preview/context message row and the `HourDescribe` context in hour label/tooltip, keeping a concise `Hour {0}` label and the colored hour grid, hour list, empty state, validation and Save. Core preview helpers stay available for API/tests.
- S4 (Tests/docs/localization): add pure `LibraryRowRules` date/label/tooltip tests with deterministic fallback, structural/localization guards for name+date-only rows and removed summary labels, preserve the existing 479 tests, and update docs/counts/task log. EN/ES/ES-LatAm parity for every added/reworded/removed key.

## Tasks

- R7.1 (S1–S4): implement shared `LibraryRowRules`; update Tag/Schedule/Focus managers and pickers, global config import/export rows/helper, and Focus/Schedule global editors; update localization and docs/counts; add tests first and run `pwsh scripts/verify.ps1`. Done.

## Log

- L1 (user feedback, verbatim):

```text
evaluando se ve mucho mejor el foco, pero en el picker de biblioteca, solo debe mostrar fecha y nombre, no el contenido hasta que se abra. igual con sheduler, y quitar ese label que no dice nada practicamente abajo del editor que intenta resumir el horario, eso ya lo hace la propia vista al editar. ... conclucion solo ajustar los piker de sheduler y editor ya que sobre ese label 'resumen' y 'contexto'. todo lo demas bien. procede con la limpieza y retoques ... tambien una revision si el sistema actual de json aun esta bien estructurado.
```

- L2 (2026-12-24): Implemented R7.1. Added pure Core `Source/OrderedWork.Core/LibraryRowRules.cs` (`FormatDate`, `RowText`, `Tooltip`) with invariant `yyyy-MM-dd HH:mm` local formatting and caller-supplied localized fallback. Tag/Schedule/Focus managers and global pickers now render name + modified date only and tooltips with name/date + action hint; config export list and import picker render snapshot name + date only (invalid entries keep a minimal `Invalid` marker, tooltips keep name/date/path/hint without metadata counts), and the import picker still refreshes from `ListGlobalConfigSnapshots` and aborts on invalid selection with the existing alert/log path. Removed `Snapshot.Meta`, `Snapshot.NoDate` and `ImportPicker.Invalid`; added shared `OrderedWork.Library.NoDate`. Focus/Schedule global editors removed the bottom message row, `SchedulePresetPreview.Describe`/`FocusPresetPreview.Describe` calls, `notice` fields and `HourDescribe` context; `HourTip` is now concise `Hour {0}`/`Hora {0}`. Tests first: added `TestLibraryRowRulesDateFormattingAndLabels`, `TestGlobalLibraryRowsNameAndDateOnly`, `TestGlobalConfigRowsNameAndDateOnly`, `TestGlobalEditorsDropSummaryLabels` and updated the R3/R6 wiring assertions; observed RED (compile failure for missing `LibraryRowRules`, then local timezone expectation fixed), GREEN suite 479→483, build 0/0, localization 0/0 (`pwsh scripts/verify.ps1`). No commit/DLL copy; runtime visual validation pending.
