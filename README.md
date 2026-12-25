# Ordered Work

Ordered Work is a RimWorld 1.7 work-management mod. It orders WorkTypes and WorkGivers, supports split/merge editing, and adds per-pawn Work Control, schedule presets, hourly focus, zones and an Equipment system.

Mod Settings is organized into six module-centered tabs: **General**, **Equipment**, **WorkType**, **Scheduler**, **Zones** and **Advanced** (the Focus tab was renamed Scheduler). Tab selection and per-tab scroll state are session-only. Config Mod checkbox rows use the shared left-aligned `UiCheckboxRow` helper (checkbox before the label, full-row hover highlight, subtle theme-aware leader/separator line, disabled/tooltip support and whole-row/label click toggling). The pawn Details window follows colonist selection bidirectionally: switching colonists with the vanilla hotkeys updates the open detail pane, Details Find/step buttons still select that pawn in the world, and the `<`/`>` button tooltips name the currently bound vanilla hotkeys.

Clothing and equipment views use a shared quality color system: opaque quality-tinted card/cell backgrounds plus colored quality labels, with seven readable palette slots, deterministic extras for higher slots and optional Mod Settings overrides. Covered pawn Equipment cells use the worn piece's quality-tinted background (no green fill; reserved cells stay yellow and empty cells default), and the legend describes quality color instead of green. Config Mod → Equipment → `Quality colors` lets you customize any quality slot (either mouse button on a swatch opens the shared color wheel, reset-all when overrides exist); Config Mod → WorkType lets you customize WorkType colors (row swatches; `Reset WorkType colors` sits in the work-order action row) and the five skill capacity border colors (Lowest, Low, Mid, High, Above cap). Panels, pickers and dialogs share the 10-visible-row large / 5-row compact rule based on usable screen height (`PanelSizeRules`), and their windows clamp to the screen bounds (including at 2x UI scale).

Missing-mod/new-object tolerance keeps stored equipment set/tag defNames as text when a mod is unloaded: unknown defs are not selectable in Addable/Available, remain reorderable in local/global Added and required lists, survive normalization and load/save round-trip, and resolve for planning/execution when the mod returns.

Each save keeps its own equipment configuration: save-local equipment sets (tags) and the WorkType→set assignment map live in an additive `saveEquipmentConfig` Scribe block on `OrderedWorkGameComponent`. Existing saves copy the current global library/profile once, new saves are seeded from it at new-game start, and after the migration marker is set the save never re-syncs from global files. During play the editor, pickers, pawn Equipment tab, WorkType palette, planning/execution/autonomy/pre-work and inventory cleanup all read/write these save-local copies; in-game WorkType assignment edits persist only in the save map, and the global library stays available behind explicit library methods for migration and the T6/T7 export/import dialogs.

Batch 1 foundations for the per-save config/import-export plan are persisted in ModSettings XML without UI yet: per-system new-save auto-import settings for Tags, Scheduler and Focus (`None`/`List`/`All`, default `None`, selected name lists, Tags include-WorkType-tags checkbox) plus the global one-tag-per-WorkType clothing compatibility template, all normalized on load with pure Core rules (`AutoImportRules`, `SaveNameRules`, `WorkTypeClothingTagRules`) and reset by whole-mod reset.

New-save equipment seeding now follows the Config Mod → Equipment Tags auto-import settings (`Ninguno / Lista / Todo`, with Lista optionally including tags assigned to WorkTypes) and the Config Mod → WorkType one-tag-per-WorkType clothing template (compact text-dynamic tag button clamped to a readable min/max with ellipsis/full-name tooltip; standard zebra picker with `None` first to clear, existing exact global tag names, no footer actions, immediate click/Enter selection and a warning row for a stored missing name; active-game-only `Apply to current save`); missing or not-included template names keep exact-name dangling fallbacks in the save and reconnect when a matching local tag appears. The dedicated global tag manager panel is implemented in Config Mod → Equipment → Global tag library (`Dialog_GlobalEquipmentTagManager`): New/Edit open the tag editor in global-library mode (New/Save/Save As/Load/Delete/name validation operate only on the fixed global library, never the active save), Delete and Replace content use destructive modal confirmations naming the target, Replace preserves the global target name/id and reports missing-def warnings; invalid/malformed global files alert plus log and abort with no mutation. The T6 equipment-tag export/import backend and T7 Save/Load UI are implemented: exports write immediately to the fixed global library folder (`Config/OrderedWork/EquipmentSets`) with shared name validation and same-id update or explicit replace keeping the global name/id; imports validate files/schema, create fresh save-local copies with readable unique names, preserve unknown defNames, warn on missing defs, and write a pre-import backup under `Config/OrderedWork/backups/`; replace-content requires confirmation and preserves the local target name/id. Invalid or unreadable files abort with structured errors, log diagnostics and no store changes. T7 adds the Save/Export/Save & Export dialog actions, shared name validation with red border/disabled actions, global source picker, optional import name, target-first Import & Replace with destructive modal confirmation, missing-def warnings and editor refresh. The R3 part 1 explicit `Update global...` action (also in Scheduler and Focus save/export dialogs) opens a refreshed strict global target picker and blocking confirmation naming the target, then calls the explicit `replaceGlobalId` backend path to replace the chosen global's content while preserving its Name/Id; it never saves the local store, alerts/logs and aborts invalid/unreadable libraries with no mutation, and keeps the existing same-name export conflict modal.

Scheduler presets now follow the same per-save model (Batch 4): an additive `saveScheduleConfig` block stores save-local schedule presets (unknown `TimeAssignmentDef` defNames preserved); existing saves copy the global `schedules` library once and new saves seed from Config Mod → Scheduler → Scheduler auto-import (`Ninguno/Lista/Todo` + selected list) at `StartedNewGame`, with no re-sync after the marker. In-game `SchedulePresetStore` routes reads/writes to the save-local container while explicit `LoadLibraryAll`/`SaveLibrary`/`DeleteLibrary` use the fixed global folder; deleting a local preset leaves pawn `schedulePresetId` links dangling-safe. `Dialog_SchedulePreset` adds Save/Export/Save & Export over the fixed global library (shared name validation, blocking replace-or-cancel conflict modal) and Load Import/Import & Replace (refreshed global picker, optional validated name/readable suffix, target-first destructive confirmation, pre-import backups and missing-def warnings); invalid or unreadable files alert/log and abort with no mutation. Save mode also offers explicit `Update global...` (refreshed global picker, target-naming blocking confirmation, `replaceGlobalId` preserving target name/id, no local save). Work preset import remains absent.

Focus presets now follow the same per-save model (Batch 5): an additive `saveFocusConfig` block stores save-local focus presets (unknown `WorkTypeDef` defNames preserved); existing saves copy the global `focus` library once and new saves seed from Config Mod → Scheduler → Focus auto-import (`Ninguno/Lista/Todo` + selected list) at `StartedNewGame`, with no re-sync after the marker. In-game `WorkFocusPresetStore` routes reads/writes to the save-local container while explicit `LoadLibraryAll`/`SaveLibrary`/`DeleteLibrary` use the fixed global folder; local deletion only removes the preset and never touches pawn data. `Dialog_FocusPreset` adds Save/Export/Save & Export over the fixed global library (shared name validation, blocking replace-or-cancel conflict modal) and Load Import/Import & Replace (refreshed global picker, optional validated name/readable suffix, target-first destructive confirmation, pre-import backups and missing-def warnings); invalid or unreadable files alert/log and abort with no mutation. Save mode also offers explicit `Update global...` (refreshed global picker, target-naming blocking confirmation, `replaceGlobalId` preserving target name/id, no local save). Work preset import remains absent.

R3 part 2 adds dedicated global library managers for Scheduler and Focus presets in Config Mod → Scheduler → `Global schedule presets` (`scheduler-global-presets`) and `Global focus presets` (`focus-global-presets`): refreshed strict fixed-global list with invalid-file alert/log, preview/review details and tooltips, `New`, `Edit`, `Delete`, `Replace content` and `Close`; Delete/Replace use blocking confirmations naming the target and preserve the target name/id on replace, while practical modal editors provide 24 schedule `TimeAssignmentDef` slots (with assignment picker) or 24 ordered focus WorkType lists (hour grid, Up/Down/Remove, Clear hour, WorkType picker). Backend `CreateGlobalPreset`/`UpdateGlobalPreset`/`DeleteGlobalPreset`/`ReplaceGlobalPresetContent` for Scheduler/Focus use shared `SaveNameRules` validation, strict whole-library validation, atomic saves/backups and missing-def warnings while never touching the active save or save-local containers; Tags management remains in Equipment.

R4 fixes the false global-config missing-def warning for profile-defined synthetic WorkTypes (`OrderedWork_*`, e.g. `OrderedWork_ds_1`): global config validation now merges synthetic profile WorkTypes from the active/pending profile and the imported snapshot's own profiles as defined by the configuration itself, while genuinely unknown external defs and missing mods still warn and remain preserved as text. A profiles audit/consolidation proposal (recommended Option A: full global config as the user-facing config profile with named slots and review/safety, structural WorkType profiles internal) is documented in `odd/tasks/config-ui-refinement.md` and remains pending user decision; no profile system rewrite yet.

R5 docs closeout reconciles R1–R4 documentation, counts and status (suite 468, build 0/0, localization 0/0) and tracks the pending in-game runtime validation checklist (WorkType compact picker + None zebra row, renamed Scheduler tab and per-tab auto-import, Config Mod checkbox rows, explicit Update global across Tags/Scheduler/Focus, Scheduler/Focus global managers and editors, same-environment global config import with split WorkType, restart/profile behavior, missing-mod tolerance) in `odd/tasks/config-ui-refinement.md` L8 and `CHECKLIST.md`; R4 consolidation options A/B/C remain pending user decision and no runtime validation has been observed yet.

R6.3 implements named global config snapshots (S7, suite 479): global config files are `<validated name>.owconfig.json` snapshots directly in the fixed `Config/OrderedWork` folder (`global-config` remains the default/prefill so the legacy `global-config.owconfig.json` stays compatible without migration; other names coexist). Names use the shared exact `SaveNameRules` validation (trim; invalid/path/control/reserved symbols blocked; case variants kept; fixed folder/pattern not configurable). Core lists all found snapshots deterministically on demand with strict validation and metadata/validity (invalid/unreadable entries marked and logged without mutation); named export returns conflict without confirmation and overwrites atomically with `.bak` on confirmation without touching other configs or live state; named import preserves strict validation, zero mutation, backup, rollback, confirmation and restart warnings. UI: Config Mod → Advanced → Global configuration opens a modal export dialog prefilled `global-config` (shared red-border validation, disabled Export until valid, existing snapshot list/hint, single Export action without footer Cancel, blocking target-naming overwrite confirmation or cancel to change the name, temporary message + log) and a footer-free modal import picker refreshed each open listing every snapshot with counts/date/validity and marked invalid rows (click/Enter choose, Esc/X close, clear empty state, invalid selection alerts + logs and aborts with no state change; valid selection continues to the existing destructive confirmation).

R7.1 implements the config UI polish cleanup (suite 483): global Tag/Schedule/Focus library managers and pickers plus global config export/import lists show only name + date (no content previews or content tooltips; invalid config snapshots keep a minimal marker), shared pure `LibraryRowRules` formats dates/labels with localized fallback, and the global Focus/Schedule editors drop their bottom summary/context labels while keeping concise hour labels; see `odd/tasks/config-ui-polish.md`.

R6.2 implements the second Round 2 batch (suite 475): the global Focus editor is simplified to WorkType-name-only drag rows with right-click hour-only removal, an 8-column stacked 24-hour grid colored for occupied hours using existing WorkType colors, a dedicated hour label row below the name with compact Add work, and a footer-free picker; the global Schedule editor reuses `ScheduleBrush`/`UiPaintGesture` and current assignment colors over an 8-column stacked paint grid (click/drag paint, right-click reset, footer-free brush picker); global library pickers and editor pickers drop footer Cancel/Select buttons, choose on click/Enter and fit at least five rows; standalone X dialogs drop Cancel while destructive confirmations keep it.

R6.1 implements the first Round 2 batch (suite 471): Config Mod apparel tooltips and metadata previews guard `ThingMaker` behind an active game and current map with a localized safe fallback (`EquipmentThingSafety`); all three auto-import systems show only the selected names in selectable non-draggable rows, add through a compact `Add...` button opening the footer-free standard picker, and remove only from the selection on right-click; WorkType clothing tag buttons sit between each WorkType row's color swatch and name only while `Include tags assigned to WorkTypes` is on, preserving the compact picker, missing-tag tooltip and Apply to current save.

It does not delete WorkTypes or WorkGivers.

> Current build: **0.3.0-alpha.340**. Automated state: **483/483 tests**, 0 warnings, EN/ES/ES-LatAm parity. Test in a throwaway colony; do not use it in a main save.

**Documentation reviewed:** 2026-12-24.

## Start here

| I need to... | Read |
|---|---|
| Install the mod | [How to install](docs/how-to/install.md) |
| Use Work Control | [How to use Work Control](docs/how-to/use-work-control.md) |
| Use the pawn Equipment tab | [How to use the pawn Equipment tab](docs/how-to/use-pawn-equipment-tab.md) |
| Create and edit equipment sets | [How to edit equipment sets](docs/how-to/edit-equipment-sets.md) |
| Configure work rules and split/merge | [How to configure work rules](docs/how-to/configure-work-rules.md) |
| Configure hourly focus | [How to configure hourly focus](docs/how-to/schedule-focus.md) |
| Manage zones and safe zones | [Use the Work Control tab](docs/how-to/use-work-control.md) · [Zones and safe zones](docs/how-to/schedule-focus.md#manage-global-zones-zone-manager) |
| Build, test or install a dev build | [How to build and test](docs/how-to/develop.md) |
| Prepare a feature or extension | [How to prepare a change](docs/how-to/prepare-change.md) |
| Before touching a module | [Change safety checklist](docs/how-to/change-safety.md) |
| Look up current behavior | [Features and limitations](docs/reference/features.md) |
| Understand Equipment behavior | [Equipment assignments](docs/reference/equipment-assignments.md) · [Execution](docs/reference/equipment-execution.md) · [Settings](docs/reference/equipment-settings.md) |
| Understand the architecture | [Architecture](docs/reference/architecture.md) |

Full documentation map: [docs/README.md](docs/README.md).

## Quick install

1. Copy this folder to `RimWorld/Mods/OrderedWork`.
2. Enable it after work-related mods.
3. Back up the save before enabling.

## Build and test

```powershell
pwsh scripts/verify.ps1
```

The script builds, runs the 483 tests and checks keyed localization parity. Build paths can be overridden with `RimWorldDir` and `HarmonyDir`; see [verification.md](docs/reference/verification.md).

Install both `OrderedWork.dll` and `OrderedWork.Core.dll` from `Assemblies`.

## Project state

- [STATUS.md](STATUS.md) — current implementation and runtime gaps.
- [CHECKLIST.md](CHECKLIST.md) — current verified, pending and deferred work.
- [CHANGELOG.md](CHANGELOG.md) — version history.
- [Credits](docs/reference/credits.md) — compatibility references and licensing posture.

Historical material lives under [docs/explanation/archive](docs/explanation/archive/).

## License and contributing

Ordered Work is released under the [MIT License](LICENSE) (code and assets), copyright 2026 nightmare123487. Contributions follow [CONTRIBUTING.md](CONTRIBUTING.md). The public repository is [Abysmal683/OrderedWork](https://github.com/Abysmal683/OrderedWork).
