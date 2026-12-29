---
title: schedule-focus
owner: TBD
sources:
  - docs/reference/schedule-focus.md
verified: 9ba4402
status: stale
---

# Schedule focus reference

Last reviewed: **2026-12-25** (T1 scheduler full-schedule clipboard: `ScheduleClipboardRules`/`ScheduleClipboard` capture sanitized 24-hour timetable snapshots, session-only Copy/Replace FloatMenu beside Load/Save/Brush with 96 px Clipboard title-row slot (`HoursClipboardWidth`), live 24-hour replacement via `ScheduleAdapter.SetHour`, fallback for unknown/missing defs, no Focus/preset/zone/WorkType edits; suite 514; previous: config UI refinement R7.3 docs closeout + JSON structure review suite 485 (docs-only; R7.1–R7.2 status/counts reconciled, JSON persistence structure audited sound and consistent with no refactor needed and noted in `docs/reference/save-and-config.md`): config UI refinement R7.2 suite 485: WorkType clothing group title is `WorkTypes and clothing`, obsolete separate-list notice/spacing removed, and the clothing action row adds the template-only `Clear all WorkType tags` two-step action; config UI refinement R7.1 suite 483: global Schedule/Focus managers and pickers show only name + date with no content preview/tooltips, global config snapshot lists show only name + date, and the global Focus/Schedule editors drop bottom summary/context labels while keeping concise hour labels; config UI refinement R6.4 docs closeout suite 479, build 0 warnings/0 errors, localization 0/0, pending runtime validation; config UI refinement R6.3 suite 479: named global config snapshots in the fixed `Config/AbysmalOrderedWork` folder (`*.owconfig.json`, default/prefill `global-config` compatible with legacy file, shared name validation, refreshed strict list with invalid/unreadable diagnostics, overwrite-confirm named export, footer-free import picker); config UI refinement R6.2 suite 475: global Focus editor WorkType-name-only drag rows with right-click hour-only removal, 8-column stacked hour grid with existing WorkType palette colors for occupied hours, dedicated hour label row below the name and footer-free WorkType picker; global Schedule editor reuses `ScheduleBrush`/`UiPaintGesture`/`ScheduleVisuals` colors over an 8-column stacked 24-hour paint grid with brush picker and right-click reset; global pickers are footer-free single-click select-close with five-row visible sizing and standalone X dialogs drop Cancel while destructive confirmations keep it; config UI refinement R5 docs closeout: suite 468 counts/status reconciled, pending in-game runtime checklist in odd/tasks/config-ui-refinement.md L8; config UI refinement R4: global config warning validation recognizes profile-defined synthetic `AbysmalOrderedWork_*` WorkTypes (real missing defs/mods still warn and stay preserved), profiles consolidation proposal pending user decision; suite 468; config UI refinement R3 part 2: Scheduler/Focus global preset managers/editors and strict global create/update/delete/replace-content backend with previews, blocking target confirmations, invalid-file abort and Scheduler-tab entry sections; suite 466; config UI refinement R3 part 1: explicit `Update global...` action on the equipment/scheduler/focus save/export dialogs with refreshed strict global target picker, target-naming blocking confirmation, `replaceGlobalId` backend path preserving target Name/Id, no local save, invalid-file alert/log abort, adaptive action-button widths and EN/ES/ES-LatAm parity; suite 463; config UI refinement R2: Focus tab renamed Scheduler; Scheduler and Focus auto-import sections (`scheduler-auto-import`, `focus-auto-import`) live in the Scheduler tab while Tags auto-import moved to Equipment and General dropped the combined section; Config Mod checkboxes use the shared left-aligned `UiCheckboxRow`; suite 460; Batch 6 full global config export/import includes the global schedule and focus preset libraries plus Scheduler/Focus auto-import settings in the fixed global config snapshot without touching save-local presets; suite 456; Batch 5 focus per-save store + export/import/replace UI: additive `saveFocusConfig` local presets, one-time copy migration and new-save Focus auto-import seeding, explicit fixed-library `WorkFocusPresetStore` methods, `FocusPresetSnapshotService` fixed-folder export/import/replace with backups and missing-def warnings, and `Dialog_FocusPreset` Save/Export/Save & Export + Import/Import & Replace UI; suite 450; Batch 4 scheduler per-save store + export/import/replace UI: save-local presets in additive `saveScheduleConfig`, one-time copy migration and new-save auto-import seeding, explicit fixed-library `SchedulePresetStore` methods, `SchedulePresetSnapshotService` backups/strict reads/conflict-or-replace, and `Dialog_SchedulePreset` Save/Export/Save & Export + Import/Import & Replace; suite 439; scroll unification T2/T3 part B: every remaining scroll surface, including the Focus remaining list and pickers, uses the shared `UiScrollPane` core with uniform tracks and plain/Shift wheel priority, suite 352; rounds 22-38: zones/safe zones, pickers, threat gating, calm/draft restore, shared default and per-pawn overrides; Round 39-45: layered safe-zone overrides per save, map id 0 valid with -1 unset, scope picker/resets, follow-map-view switch, dynamic header allocation and bold title measurement, dead-helper cleanup; Round 46: `PawnSafeZoneList.enabledOverride`, normal-zone principal inheritance; Round 47: linked maps model replaces source-map inheritance — shared per-save safe config independent of any map, per-map link override, `Shared`/`Unique for this map` scope labels, scope picker without source heirs and disabled resets, pawn shared normal-zone assignment with per-map overrides; Round 48: zones/safe-zone module legacy removal (no legacy saves accepted, policy schema 9), removed map-selector link `UiMiniCheck`/metrics so map safe config is only via the scope picker, Details switch rows with whole-pawn `Reset overrides` + `Clipboard` directly visible (per-map reset and `Dialog_PawnZoneScopePicker` removed), global `Assign normal zone to all pawns` modal with link-aware/unlink actions; Round 49: apply-all dialog renamed **Assign Area to All Colonists** (no Cancel — close via X/Esc; side-by-side equal-width **Assign all**/**Unlink & assign all** via `PresetDialogMetrics.SideBySideWidths` with explicit scope tooltips) and localized vanilla area default names (`ZoneAssignmentService.DefaultAreaName` → `ZonePolicyRules.NextDefaultAreaName`/`FormatDefaultAreaName`/`NormalizeAreaLabelFormat` over vanilla `AreaDefaultLabel` `Area {0}`/`Área {0}`, created through vanilla `AreaManager.TryMakeNewAllowed`); suite 288; Round 50: zones/safe-zone module refactored into partial files (`SafeZoneRules` `.Effective`/`.Scope`/`.Zones`, `SafeZoneService` `.Resolution`/`.Lifecycle`, `ZoneAssignmentService` `.Assign`/`.Resolve`, `Dialog_ZoneManager` `.List`/`.SafeZones`/`.MapActions`, `Dialog_WorkControlDetails.Zone` `.Normal`/`.Safe`/`.Clipboard`) with shared helpers (`SafeZoneStore` lookups/effective helpers, `ZoneAssignmentService.IsUsablePawn`/`MatchesAreaIdentity`, `ZoneUiText`, `ZoneColorUi.UnrestrictedSwatch`, `ZoneManagerRects.RowSwatchRect`, `UiPresetDialog.DrawMessage`, scope-picker `TwoPhaseLabel`/`ResetTooltip`) and dead code removed (`ZoneDefinitionStore.cs` deleted, `ZoneDefinition`/`FindDefinition`/`ResolveBindingZoneLabel`/label-only fallback/definitions plumbing removed from `ZonePolicyRules`, legacy `ResolveArea` overload, `SafeZoneStore`/`ZoneAssignmentService`/`UiSpacing`/`WorkPanel` dead members, dead key `AbysmalOrderedWork.Zone.Manager.SafeZoneDragTip`); behavior unchanged; suite 288; Round 51: legacy cleanup audit removed equipment set schema<3 migration (current schema 3 only), legacy equipment settings/anchor migrations, `PolicySource.Legacy`, persisted `forced_apparel` overrides, `PassionWeightPolicy` migration, `verboseLogging` and dead Config helpers; suite 288; B1: strict active/visible safe-zone threats (`SafeZoneRules.IsActiveThreat`/`IsThreatVisible`/`IsThreatCellInSafeZone`/`HasThreatNeed(activeInArea, hasResolvedArea)`), active-filtered threat snapshots, candidate-area requirement, guarded invisibility/detection reflection, diagnostics and tests; suite 317; B2 hunting policy settings/controls did not change schedule behavior; B3 Zones button relocation (removed from Equipment actions, horizontal beside the normal-zone override switch in the Details Schedule Zone module via `ZoneManagerMetrics.DetailsZoneRowWidths`/`UiFlex.Columns`/`UiButtonBar.ButtonEllipsis`; B3 follow-up restored the direct Work Control top-bar Zones button next to Equipment while keeping this Schedule Zone module button; suite 327); B4 anchors success refinements do not change schedule/focus layout (suite 327); config module tabs T1–T4 move the Focus priority columns slider to the Focus tab and keep schedule presets/editors in their own panels; config UI refinement R2 renames the Focus tab to Scheduler (ES Planificador) and moves Scheduler/Focus auto-import into separate `scheduler-auto-import`/`focus-auto-import` sections there (Tags auto-import moves to Equipment; General drops the combined section) with shared `UiCheckboxRow` rows, suite 460; module master switches T1 shortens tab labels to one keyword (General / Equipment / WorkType / Focus / Zones / Advanced; ES General / Equipo / WorkType / Foco / Zonas / Avanzado), adds persisted `focusPlanningEnabled` (default ON) with a Scheduler / Focus master toggle, hides the Focus hour row and Priorities/Remaining modules while giving the freed height to the Zone module, disables `HourFocusService` and restores active focus overlays to the stored base order immediately and at the next hour boundary while keeping stored focus plans; module master switches T2 adds persisted `zoneSystemEnabled`/`safeZoneModuleEnabled` root gates (default ON): zones off hides the Schedule Zone module and reserves no gap/minimum height, safe root off hides the Details Safe zones column (normal Zone column full width) and the Zone Manager safe section, safe-zone triggers/evaluation/application become no-ops and active safe assignments are released to the remembered area or normal zone while stored data stays; suite 336; measures-aesthetics T2/T3 standardize workspace windows through UiWindowPolicy (non-blocking flags + text focus guard), remove manual camera/time handlers, use GameFont.Small measured Details navigation and add PawnPicker portraits; suite 356; measures-aesthetics T4 applies shared PanelSizeRules 10-row large / 5-row compact caps and screen clamps across pickers/dialogs including Details/Zone Manager/Anchor Config; suite 370).

## Runtime fields

| Location | Field | Meaning |
|---|---|---|
| `PawnWorkOrder` | `workTypeOrder` | Stored base work order; never modified by focus |
| `PawnWorkOrder` | `hourFocusOverrides` | Sparse hour → ordered defNames; up to 8 stored per hour |
| `PawnHourFocusOverride` | `hour` | Local hour, 0–23 |
| `PawnHourFocusOverride` | `workTypeDefNames` | Ordered focus entries (storage cap, 8) |
| `PawnHourFocusOverride` | `source` | Policy provenance |
| `WorkFocusPreset` | `Slots` | 24 lists of up to 8 defNames |

`HourFocusStack.MaxFocus` is the storage cap (8, equal to `MaxPriorityColumns`).
The applied priority count is `AbysmalOrderedWorkSettings.FocusPriorityColumns`
(`focusPriorityColumns`, default 3, clamped to 1..8 by `HourFocusStack.ClampPriorityColumns`).
The Focus planning master switch is `focusPlanningEnabled` (Scribe key
`focusPlanningEnabled`, default true via `HourFocusStack.DefaultFocusPlanningEnabled`,
backwards compatible): `AbysmalOrderedWorkSettings.FocusPlanningEnabled` delegates to
`HourFocusStack.ResolveFocusPlanningEnabled`, which resolves missing/legacy configs to on.

## Priority columns and the remaining area

| Rule | Behavior |
|---|---|
| `PriorityColumns(focus, N)` | One slot per configured priority column; missing columns are empty |
| `OverflowFocus(focus, N)` | Stored entries beyond N; kept in the save, ignored until N grows |
| `RemainingWorks(base, focus, N)` | Base order entries not in the prioritized N, in base order |
| `PaintPriority(focus, i, work, N)` | Core rule for painting priority i+1 (an already focused work moves there; clamped to N); kept for the pure tests after the round 24 Focus UI removed its brush, so the editor only adds, drag-reorders and right-click erases |
| `ErasePriority(focus, i, N)` | Removes priority i+1; later priorities shift up |
| `MovePriority(focus, from, to, N)` | Drag-reorders the applied priority rows; moving into an empty row past the end places the entry last; invalid or no-op moves return the normalized applied list untouched |
| `AddPriority(focus, work, N)` | Appends a WorkType to the next free priority row within N; blank, duplicate or full-column requests return the list untouched |
| Reducing N | Never deletes stored entries: only the first N apply; the UI lists the ignored overflow |

The colonist's vanilla work list (`PawnWorkOrder.workTypeOrder`) is never modified by painting,
erasing, dragging, adding, copying, replacing or loading a focus preset.

## Current-hour indicator

`ScheduleRules.HourColor(float hour)` returns a pure `ScheduleHourColor` (R/G/B in 0..1)
interpolated between fixed stops: night blue/violet at 00 and 24, morning orange at 07,
noon yellow at 12, evening orange at 17 and back to blue/violet at 19. Hours wrap across
24 h and `NaN`/infinite input falls back to midnight.

The Schedule UI uses the color as a marker instead of a translucent overlay:
`ScheduleVisuals.DrawCurrentHourBars(cell, hour)` draws 2 px vertical bars on the left and
right cell edges for the current hour in the timetable row and in the Focus hour row.
The old semi-transparent hour overlay and the `?` hint sign are removed; the Schedule info
tooltip now sits on the Schedule title.

## Effective order

```text
valid focus entries in focus order (first N stored entries)
+ base order entries not already emitted
```

`BuildEffectiveOrder` skips entries outside the base list and entries rejected by the availability predicate. The base list is not mutated. The runtime overlay clamps the stored focus to the configured N before building the effective order.

## Application contract

| Event | Behavior |
|---|---|
| Hour boundary | Resolve the entering hour and apply if the effective signature changed |
| Focus planning off | `HourFocusService.OnHourBoundary` skips application and restores active overlays; `HourFocusService.OnFocusPlanningDisabled` triggers the same safe restore immediately from the settings checkbox |
| Active focus restore | Pawns whose runtime state has `HasFocus` receive their stored base order through `WorkOrderService.Apply(baseOrder, false)` and all runtime focus state clears; stored focus plans are untouched |
| No valid focus | Use the base order |
| Focus removed | Restore the base order at the next boundary |
| Missing WorkType | Skip that entry and continue |
| Per tick | No work |
| Current job | Never stopped |
| N reduced | Overflow stored entries are ignored by runtime and UI until N grows |

## Schedule editor components

| Component | Responsibility |
|---|---|
| `ScheduleEditorState` | name and one-shot timetable sanitize per pawn |
| `ScheduleBrush` | assignment brush palette and paint/erase |
| `ScheduleApplyController` | load and save presets (save-local in game, global outside a game) |
| `ScheduleEditorView` | Schedule hours (`Horario`) module (`UiPanel`) on top of the Schedule tab mosaic; title measured with `WorkPanel.MeasureBoldWidth` before `ScheduleTabMetrics.HoursTitleRow`, title/Load/Save/Clipboard/brush share one title row (`ScheduleHoursTitleSlots`), measured 40-120 px label gutter (labels + `UiSpacing.EllipsisSlack`), flexible hour width, clipboard button 96 px wide, brush swatch 96..240 px wide, timetable drawing and current-hour bars; accepts a null focus-row delegate to hide the Focus hour row/separator and measure the label gutter from Hour/Edit only when focus planning is off; the inline paint hint label is gone (`AbysmalOrderedWork.Schedule.Info` stays on the title tooltip) |
| `ScheduleClipboard` | Session-only clipboard for the pawn's complete 24-hour vanilla timetable: stores sanitized assignment defNames plus the source label only (no Pawn/Thing, no Scribe), copies the 24 timetable slots through `ScheduleClipboardRules.Capture`, and replaces through `ResolveForApply` + `ScheduleAdapter.SetHour` immediately without touching Focus overrides, presets, zones or WorkType priorities |
| `ScheduleClipboardRules` (`AbysmalOrderedWork.Core`) | Pure capture/validate/resolve rules for 24-hour timetable snapshots: captures sanitized slots with `ScheduleRules` fallback, validates exactly 24 non-empty slots, resolves unknown/missing defNames to Anything/fallback/first available for replacement and rejects null or malformed snapshots |
| `ScheduleVisuals` | assignment labels and colors, current-hour bars from `ScheduleRules.HourColor`; width-aware `ShortLabel(TimeAssignmentDef, float)` only (round 25 removed the single-argument `ShortLabel(TimeAssignmentDef)` overload) |
| `Dialog_WorkControlDetails.Schedule.cs` | Schedule tab mosaic: hours in its own `UiPanel` on top; Priorities and Remaining split below as two separate `UiPanel` modules (`UiFlex.Columns` 1.35:1); Zone in its own panel; when `focusPlanningEnabled` is off it hides the Focus hour row and Priorities/Remaining modules and lays out only Schedule hours (104 px) + Zone using the freed space (`HoursModuleHeightFor`, `ZoneModuleHeight(contentHeight, focusVisible)`) while focus-on layout stays unchanged |
| `Dialog_WorkControlDetails.Zone.cs` | Pawn-only unified minimal Zone module (R48; B3 adds the Zones button): two `UiFlex.Columns` 1.15:1 columns — left **Zone** (bold `Zone` title measured with `WorkPanel.MeasureBoldWidth`, map selector, switch row for the normal-zone per-map override `Unique for this map: On/Off` via `ZoneAssignmentService.ToggleNormalZoneLink` laid out horizontally with the **Zones** button `AbysmalOrderedWork.Zone.Open`/`OpenTip` opening `Dialog_ZoneManager(detailZoneMap)` using `ZoneManagerMetrics.DetailsZoneRowWidths`/`DetailsZoneActionButtonWidth`, normal-zone state selector `Linked: {0}`/`Unique for this map: {0}`/live label with swatch and link/assign menu, right-click relink on an override, `Clipboard` + whole-pawn two-phase `Reset overrides` disabled when `PawnHasOverrides` is false and directly visible, missing-area warning), right **Safe zones** (bold header only, safe-zone own override switch `Own override: On/Off` via `SafeZoneStore.SetPawnMapMode`, `Safe zones: On/Off` enable switch when Own, read-only effective list when inheriting, editable own list when Own with `Add (n/5)` / `Dialog_SafeZoneCandidatePicker`, drag/right-click remove; per-map reset button removed) |
| `Dialog_ZoneManager.cs` | `Dialog_ZoneManager` window (`ZoneManagerMetrics` default 560x540, min 460x420, initial/effective minimum and minimized sizes clamped to screen via `PanelSizeRules`, resizable/draggable and non-modal via `UiWindowPolicy.ApplyWorkspace`, `UiPresetDialog.DrawFrame`) with map row (map selector + session-only default-OFF `Follow map view` switch via `SafeZoneRules.ShouldFollowMapView`/`CameraJumper.TryJump`, no link mini check since R48), search+`New`, six zone actions, global **Assign Area to All Colonists** action opening modal `Dialog_ZoneManagerApplyAllNormalZone` (link-aware **Assign all** or explicit **Unlink & assign all** side-by-side equal-width buttons via `PresetDialogMetrics.SideBySideWidths`, explicit scope tooltips, no Cancel — close via X/Esc; empty `New` uses vanilla `AreaDefaultLabel` local base via `ZonePolicyRules.NextDefaultAreaName`/`FormatDefaultAreaName`/`NormalizeAreaLabelFormat`), searchable list built live from the map's Home and player allowed areas (`ZonePolicyRules.BuildZoneList`; technical vanilla areas excluded, red only for an existing zero-cell area, same name allowed on other maps), selected/hovered cell preview (`Area.MarkForDraw`), right-click action FloatMenu and double-click safe-zone toggle, inline rename (Enter commits and consumes the event; Esc cancels/cancels selection), click-again/empty-area/Esc deselect (`ZoneListSelection.Toggle`), live area color picker, delete and the minimized designator bar, vanilla `Dialog_ColorPickerBase` subclass `Dialog_ZoneColorPicker`/`ZoneColorUi`, and `Dialog_ZoneDeleteConfirm`; bottom **Safe zones** section has one 22 px header row (`ZoneManagerRects.SafeZoneHeaderSlots`) allocated by `AllocateSafeZoneHeaderWidths` (bold-measured title via `WorkPanel.MeasureBoldWidth`, control via `WorkPanel.MeasureRowWidth`), unified **Shared**/**Unique for this map** scope control opening `Dialog_SafeZoneScopePicker` with only the link/override toggle and two-phase resets Reset everything / Reset all pawn overrides / Reset pawn overrides on this map / Reset all map overrides (disabled when its layer has nothing to reset), `Add (n/5)` (`Dialog_SafeZoneCandidatePicker` over aggregated candidates) and `Safe zones: On/Off` switch; linked maps edit shared config, unlinked maps isolate their override |
| `UiPaintGesture` (`Source/UI/Layout/UiPaintBrush.cs`) | shared paint/erase drag gesture over `UiDragState`/`UiDragPaintGesture` |
| `UiPaintPalette` (`Source/UI/Layout/UiPaintBrush.cs`) | shared brush swatch + float-menu picker |

The in-game scheduler hour grid and the R6.2 global schedule editor are the current `UiPaintGesture`/`ScheduleBrush` paint owners (`UiPaintPalette` remains in the in-game brush and shared paint helper):
the assignment brush still paints with the left button, resets to Anything with the right
button, paints per drag step and cleans up on `MouseUp` plus outside release through
`UiDragState.CancelIfReleased`. The Focus WorkType brush button and its paint path were
removed; Focus priorities are edited with the `Add work` picker, row drag reorder and
right-click erase.

### Schedule clipboard (T1)

The Schedule hours module title row has a `Clipboard` button (localized `AbysmalOrderedWork.ScheduleClipboard.Clipboard`,
96 px `ScheduleTabMetrics.HoursClipboardWidth`) opening a FloatMenu with `Copy schedule`
(`AbysmalOrderedWork.ScheduleClipboard.CopySchedule`) and `Replace schedule`
(`AbysmalOrderedWork.ScheduleClipboard.PasteSchedule`). Copy captures the open pawn's complete
24-hour vanilla timetable through `ScheduleClipboardRules.Capture` and stores only the
sanitized `TimeAssignmentDef` defNames plus the source label in the session-only static
`ScheduleClipboard` (no Scribe, no Pawn/Thing retention). Replace validates the snapshot
(`ScheduleClipboardRules.IsValid`), resolves unknown/missing defs through
`ScheduleClipboardRules.ResolveForApply` with the same fallback as preset load/sanitize
(Anything, else the first available assignment), then writes every hour live through
`ScheduleAdapter.SetHour` (immediate, full replacement; manual writes clear any linked
preset id). Copy/replace never touches Focus overrides, presets, zones or WorkType priority
data. Null pawn/timetable, empty clipboard and failed replacements are rejected with localized
messages (`CopyFailed`, `ClipboardEmpty`, `PasteFailed`); success messages use `Copied` and
`Pasted` with source/destination labels. `TestScheduleClipboardCapture`,
`TestScheduleClipboardValidation`, `TestScheduleClipboardApply` and
`TestScheduleClipboardWiringAndLocalization` cover the pure rules, source wiring and
EN/ES/ES-LatAm key parity (suite 514).

### Scheduler presets per-save + transfer (Batch 4)

Schedule presets follow the same model as Tags: a fixed global library plus per-save local copies.
`AbysmalOrderedWorkGameComponent` scribes the additive `saveScheduleConfig` block (`schemaVersion` 1,
`initialized` marker, `schedulePresets[]` of slots/mods/slotMods) through
`Source/Game/SaveScheduleConfig.cs`. Existing saves copy the current global `schedules` library
once on `LoadedGame` preserving ids/names/slots and unknown `TimeAssignmentDef` defNames;
new saves seed at `StartedNewGame` from `AbysmalOrderedWorkSettings.autoImportSchedulerMode`
(`None` = no presets, `Lista` = exact selected names with missing names logged, `Todo` = all
global presets). Once the marker is set the save never re-syncs from global files and global
files are never modified. In-game `SchedulePresetStore.LoadAll`/`LoadCached`/`TryLoadById`/
`Save`/`Delete` route to the save-local container (revision + cache invalidation on local
save/delete/import/migration and game lifecycle); pawn `schedulePresetId` resolution follows
the same store, manual timetable edits still clear it, and deleting a local preset leaves pawn
links dangling-safe (resolution falls back to the current timetable without deleting pawn
data). Explicit `LoadLibraryAll`/`TryLoadLibraryById`/`SaveLibrary`/`DeleteLibrary` operate on
the fixed global `Config/AbysmalOrderedWork/schedules` folder and outside-game behavior is unchanged.

`SchedulePresetSnapshotService` (Core) and `ScheduleConfigSnapshotService` (adapter) implement
export/import/replace over that fixed folder plus `Config/AbysmalOrderedWork/backups`: export writes or
updates a schema-2 global record immediately, rejects name conflicts unless `replaceGlobalId`
explicitly replaces the existing global content preserving its name/id; import strict-validates
files and creates a fresh-Guid local copy with a validated custom name or readable ` (Imported)`
suffix; Import & Replace requires an existing local target plus `confirmReplace` and preserves the
target name/id while replacing content; a pre-import `import-<yyyyMMddHHmmss>.owcfg.json` backup
is written before applying (failure aborts with no mutation) and unknown `TimeAssignmentDef`
defNames are kept with `SnapshotCode.MissingDef` warnings. `Dialog_SchedulePreset` wires Save mode
`Save`/`Export`/`Save & Export` with shared `SaveNameFieldRules`/`UiNameField` validation (red
border, disabled actions, temporary reject message) and blocking `Dialog_ScheduleExportConflict`
replace-or-cancel, and Load mode `Import`/`Import & Replace` with refreshed
`Dialog_ScheduleGlobalPresetPicker`, optional `Dialog_ScheduleImportName`, target-first blocking
`Dialog_ScheduleReplaceConfirm`, list refresh and missing-def notices; failures alert/log and
abort before refresh/update. R3 part 1 adds explicit `Update global...` to Save mode: it opens
`Dialog_ScheduleGlobalPresetPicker` in strict mode (empty library shows the empty state; invalid
or unreadable global files alert plus log and abort with no mutation; only the fixed global
schedule library is listed), then the blocking `Dialog_ScheduleReplaceConfirm` update-global
overload naming the target. Confirming calls `ExportPresetToGlobal(..., replaceGlobalId: target.Id)`,
replacing the target global content while preserving its Name/Id and surfacing missing-def
warnings, without saving the local store (Save & Export and the same-name conflict modal stay
unchanged); failures alert/log with no mutation. Work preset import remains absent.

### Focus presets per-save + transfer (Batch 5)

Focus presets follow the same model as Tags and Scheduler: a fixed global library plus per-save local copies.
`AbysmalOrderedWorkGameComponent` scribes the additive `saveFocusConfig` block (`schemaVersion` 1,
`initialized` marker, `focusPresets[]` with 24 ordered WorkType defName slots per preset) through
`Source/Game/SaveFocusConfig.cs`. Existing saves copy the current global `focus` library once on
`LoadedGame` preserving ids/names/slots and unknown `WorkTypeDef` defNames; new saves seed at
`StartedNewGame` from `AbysmalOrderedWorkSettings.autoImportFocusMode`/`autoImportFocusList` (`None` = no
presets, `Lista` = exact selected names with missing names logged, `Todo` = all global presets).
Once the marker is set the save never re-syncs from global files and global files are never
modified. In-game `WorkFocusPresetStore.LoadAll`/`LoadCached`/`TryLoadById`/`Save`/`Delete` route to
the save-local container (revision + cache invalidation on local save/delete/import/migration and
game lifecycle); deleting a local preset only removes the preset and never touches pawn data.
Explicit `LoadLibraryAll`/`TryLoadLibraryById`/`SaveLibrary`/`DeleteLibrary` operate on the fixed
global `Config/AbysmalOrderedWork/focus` folder and outside-game behavior is unchanged.

`FocusPresetSnapshotService` (Core) and `FocusConfigSnapshotService` (adapter) implement
export/import/replace over that fixed folder plus `Config/AbysmalOrderedWork/backups`: export writes or
updates a schema-1 global record immediately, rejects name conflicts unless `replaceGlobalId`
explicitly replaces the existing global content preserving its name/id; import strict-validates
files and creates a fresh-Guid local copy with a validated custom name or readable ` (Imported)`
suffix; Import & Replace requires an existing local target plus `confirmReplace` and preserves the
target name/id while replacing content; a pre-import `import-<yyyyMMddHHmmss>.owcfg.json` backup
is written before applying (failure aborts with no mutation) and unknown `WorkTypeDef` defNames
are kept with `SnapshotCode.MissingDef` warnings. `Dialog_FocusPreset` wires Save mode
`Save`/`Export`/`Save & Export` with shared `SaveNameFieldRules`/`UiNameField` validation (red
border, disabled actions, temporary reject message) and blocking `Dialog_FocusExportConflict`
replace-or-cancel, and Load mode `Import`/`Import & Replace` with refreshed
`Dialog_FocusGlobalPresetPicker`, optional `Dialog_FocusImportName`, target-first blocking
`Dialog_FocusReplaceConfirm`, list refresh and missing-def notices; failures alert/log and abort
before refresh/update. R3 part 1 adds explicit `Update global...` to Save mode: it opens
`Dialog_FocusGlobalPresetPicker` in strict mode (empty library shows the empty state; invalid or
unreadable global files alert plus log and abort with no mutation; only the fixed global focus
library is listed), then the blocking `Dialog_FocusReplaceConfirm` update-global overload naming
the target. Confirming calls `ExportPresetToGlobal(..., replaceGlobalId: target.Id)`, preserving
the target global Name/Id while replacing its content and surfacing missing-def warnings, without
saving the local store (Save & Export and the same-name conflict modal stay unchanged); failures
alert/log with no mutation. Existing load/save/overwrite/delete flows are preserved, Work preset
import remains absent, and EN/ES/ES-LatAm `AbysmalOrderedWork.Focus.*` keys are in parity.

### Global Scheduler/Focus managers + library backend (R3 part 2)

Config Mod → Scheduler exposes `Global schedule presets` (`scheduler-global-presets`) and `Global focus presets` (`focus-global-presets`) with global-only info and buttons opening `Dialog_GlobalSchedulePresetManager` / `Dialog_GlobalFocusPresetManager` (workspace windows via `UiWindowPolicy`; work outside or during a game and edit only the fixed global library, never an active save or save-local container). Both refresh the fixed global list strictly on open and after operations (`ListGlobalLibrary`; invalid/unreadable/malformed files alert + log and are skipped, while strict actions abort with no mutation), show each preset's name plus `SchedulePresetPreview`/`FocusPresetPreview` review detail and tooltip, and offer `New`, `Edit`, `Delete`, `Replace content` and `Close` with empty-state and selection-required hints. `New`/`Edit` open standalone X-only editors (no Cancel footer) sharing exact name validation via `SaveNameFieldRules`/`UiNameField`, normalization and missing-def warnings. `Dialog_GlobalFocusPresetEditor` draws an 8-column stacked 24-hour grid where occupied hours use the existing WorkType palette and empty hours stay default, a dedicated hour-label row below the name with a compact `Add work` action, WorkType-name-only rows in the shared `UiDragList` (drag to reorder, right click removes only from that hour), and footer-free `Dialog_GlobalFocusWorkTypePicker` (click a row or Enter picks and closes; Esc/X closes). `Dialog_GlobalSchedulePresetEditor` reuses `ScheduleBrush` and `UiPaintGesture` over an 8-column stacked 24-hour paint grid with `ScheduleVisuals.AssignmentColor` colors, a footer-free `Dialog_GlobalScheduleAssignmentPicker` brush picker, click/drag painting and right-click reset to the fallback assignment; unknown `TimeAssignmentDef`/`WorkTypeDef` defNames stay stored text with `MissingDef` warnings. Global library pickers are footer-free single-click/Enter choose-close, reserve footer space only for warning rows and show at least five rows at normal screen height; destructive confirmations keep explicit Cancel. `New` creates a fresh id via `CreateGlobalPreset` (strict whole-library scan, exact trimmed name duplicate check); `Edit` updates content and name while preserving id via `UpdateGlobalPreset`; `Delete` calls strict `DeleteGlobalPreset`; `Replace content` opens the strict source picker, keeps the target Name/Id and calls `ReplaceGlobalPresetContent(confirmReplace: true)` after a blocking `Dialog_GlobalLibraryConfirm` naming the target. Delete/replace failures alert + log and abort before any refresh or mutation. All global operations reuse the existing atomic save/`.bak` library mechanics, preserve unknown `TimeAssignmentDef`/`WorkTypeDef` defNames with `MissingDef` warnings and never touch the save-local containers; adapter methods log failures and invalidate host auto-import caches. R3 part 1 `Update global...` flows and the per-save preset dialogs are unchanged.

## UI controls

The Schedule tab mosaic is four `UiPanel` modules: **Schedule hours** on top,
**Priorities** and **Remaining** as separate panels below (1.35:1), then
**Zone** (pawn-only, two columns: left **Zone**, right **Safe zones**). When
focus planning is off, only **Schedule hours** (without the Focus hour row; 104 px)
and **Zone** render, with the Zone module taking the freed Focus space. When the zones
system switch is off, the Zone module is hidden too and no gap or minimum height is
reserved for it; when the safe-zone root switch is off (zones on) the right **Safe
zones** column is hidden and the left **Zone** column uses the full width. The Priorities panel holds the focused rows plus an actions column
(**priorities | actions**). The actions column is 156 px wide and stacks six full-width
`UiSpacing.ControlHeight` buttons (`Add work`, `Clear hour`, `Save preset`, `Load preset`,
`Clipboard`, `Clear all`), which fit `FocusModuleHeight` 212 (`FocusContentHeight(6, 6)`).
`Add work` is the first button; the Priorities header no longer carries its own Add button
and uses the full width for its title/tooltip.

| Control | Effect |
|---|---|
| Focus header | Title `Focus` (tooltip `AbysmalOrderedWork.ScheduleFocus.Info`; the explanatory text exists only as a tooltip), hour arrows with the `HH:00` label between them spaced by `UiSpacing.Pad`, then one priority-slots label `{available}/{columns} available slots` (`AbysmalOrderedWork.ScheduleFocus.AvailableSlots`, format `{0}/{1} available slots`, e.g. `2/3 available slots`); every rect is measured with `UiSpacing.FitLabelWidth` and the arrow/hour/counter block is hidden when it no longer fits |
| Focus hour row | Left click selects the hour; right click clears that hour's focus; the current hour shows the gradient bars; the `Focus` label has the `Info` tooltip |
| Hour arrows (`<` / `>`) | Step the selected hour by one |
| Priority rows | Only filled rows are drawn, numbered `1..N` (`FocusRowNumbers.Priority`, Work tab style) with drag handle, WorkType name, skill level and passion icon over `WorkTypeColorRules.CardFill`; drag a row to reorder priorities; right click removes that entry; hover tooltip `AbysmalOrderedWork.ScheduleFocus.CellTip` (`Priority {0}: {1} · Drag to reorder · Right click: remove`) plus passion and level |
| `Priorities` title | Tooltip `AbysmalOrderedWork.ScheduleFocus.PrioritiesTip` (`Drag rows to reorder priorities · Right click a row to remove focus · Right click an hour cell: clear hour`) |
| Priority-slots counter | Single label `{available}/{columns} available slots` (`AbysmalOrderedWork.ScheduleFocus.AvailableSlots`: format `{0}/{1} available slots`, arguments available and total columns; round 26 removed the separate `used/columns` counter) in the Focus header, drawn at the normal row text size with tooltip `AbysmalOrderedWork.ScheduleFocus.PrioritySlotsTip` (`Priority slots: {0} of {1} used · {2} available`) |
| `Add work` button | First button in the actions column (full column width, `UiSpacing.ControlHeight`, localized key `AbysmalOrderedWork.ScheduleFocus.AddWork`); opens the searchable WorkType picker panel (search text, tooltips, skill name+level, passion) for the next priority slot |
| Remaining area | Read-only list of the works done after the prioritized N, numbered continuing the priority list (`FocusRowNumbers.Remaining`: numbering starts at the configured priority column count plus one): number, WorkType name taking the full remaining width, passion icon and skill level only (no skill name), filled with `WorkTypeColorRules.CardFill`; hover tooltip lists position and WorkType name, description, `Level: <n> (<skill label>)`, `Passion`, every relevant skill when the type has more than one, and WorkGivers |
| Overflow notice | Shown when stored focus exceeds N; tooltip lists the ignored entries |
| `Clear hour` | Clears all focus for the selected hour (same as right-clicking its hour cell); enabled only while the hour has focus; tooltip `AbysmalOrderedWork.ScheduleFocus.ClearHourTip` |
| `Clear all` | Remove all per-pawn focus overrides; requires a second click (`Confirm clear all`) within 5 seconds |
| `Clipboard` | Single button (tooltip `AbysmalOrderedWork.ScheduleFocus.ClipboardTip`) opening a FloatMenu with `Copy hour` (copy the selected hour's focus into local memory; rejected when empty) and `Replace hour` (validate against the pawn's work list and replace the selected hour's focus) |
| `Save preset` | Save 24 hours × up to 8 focus entries to JSON |
| `Load preset` | Load a preset, validating against the current pawn |

The small preview-of-result ("Visible") strip was removed. Editing needs no apply button:
erase/add/reorder in the Focus editor (and the scheduler's paint/erase) writes the hour
override or timetable immediately, and the runtime applies the new focus at the next hour
boundary.

Round 22 removed the empty priority placeholders and their `CellEmptyTip` key (priorities
show only filled rows) and added the Focus `Clear hour` action and the `PrioritySlotsTip`
tooltip. Round 24 removed the Focus WorkType brush button, its paint path and the inline
hint texts: the keys `AbysmalOrderedWork.Schedule.PaintHint`, `AbysmalOrderedWork.ScheduleFocus.PaintHint`,
`AbysmalOrderedWork.ScheduleFocus.InfoShort` and `AbysmalOrderedWork.ScheduleFocus.BrushTip` are gone,
`PrioritiesTip`, `Clipboard` and `ClipboardTip` were added, and `CellTip` was reworded
(there is no left-click paint). `AbysmalOrderedWork.Schedule.BrushTip` remains for the scheduler
assignment brush. The explanatory `Info` text lives only in tooltips now (Focus title,
Focus hour-row label); the priority-slots counter moved from the `Priorities` header into
the freed Focus header space at normal row text size.

Round 25 narrowed the shared picker (`AddTypeRowLayout.MinWindowWidth` 340 /
`MaxWindowWidth` 630, ~30% narrower), moved the `Add work` button (`ScheduleFocus.AddWork`)
to the first actions-column slot and added the localized available-slots wording to the
counter (`ScheduleFocus.AvailableSlots`; EN/ES/ES-LatAm parity). `WorkPanel.WorkTypes.cs` was
split into `.Layout.cs` (`AddTypeRowLayout`) and `.Picker.cs` (`WorkPanelAddTypeWindow`), and
`Dialog_WorkControlDetails.Focus.cs` into `.Rows.cs` (priority/remaining rows and tooltips)
with dead code/unused usings removed; `HourFocusStack.PaintPriority` stays because the pure
tests use it (suite 197 at that point).

Round 26 (`dda4fa7`) keeps only the single `{available}/{columns} available slots` label in
the Focus header (the separate `used/columns` counter is gone) and moves the Schedule hours
`Load`/`Save` buttons and assignment brush onto the title row beside the `Schedule` title
(`ScheduleHoursTitleSlots` / `ScheduleTabMetrics.HoursTitleRow`); the hours module height
drops from 164 to 136 px. The parent dialog dimensions are now derived from those metrics:
`DefaultWindowWidth` 1100, `DefaultWindowHeight` 692, `MinWindowWidth` 940,
`MinWindowHeight` 560, with `WindowContentWidth`/`WindowContentHeight` and
`WindowViewportWidth`/`WindowViewportHeight` helpers; the window stays resizable and
draggable. Round 26 also added `TestScheduleHoursTitleRow` and `TestWorkPanelUnableSectionHeight`
(suite 199), and the preset dialog standardization added four `PresetDialog*` tests (suite
203).

The Focus picker is the shared `WorkPanelAddTypeWindow`: it measures the real content row
and clamps its width to 340..630 (`AddTypeRowLayout.WindowWidth`), additionally capped by
the available screen width minus `ScreenMargin` 16 px on each side (`MaxWindowWidthForScreen`),
reserves the scrollbar gutter (`WorkGridScrollView.Thickness`) only when more than 12 rows
can overflow, fits its height to the visible 28 px rows (no forced vertical scrollbar) and
keeps the title-safe background (panel fill starts below the title bar); labels still elide
only at the width cap (`TextWidth`/`IconX`). All Schedule tab and picker scroll surfaces use
the shared `UiScrollPane` core: the outer Details tab scrolls with plain wheel/Shift+wheel,
inner lists (Focus remaining, Focus priorities via `UiDragList`, pickers) consume the wheel
first when they can scroll the requested axis, and there is no Ctrl+wheel exception. The Schedule tab panel sizes are pixel constants in `ScheduleTabMetrics`: hours 136, Focus
212, Zone minimum 160 with 148 content, gaps 8 (`UiSpacing.Small`), minimum content
860x524 (`MinContentHeight`), default content height 544 (524 + the 20 px scroll gutter),
which fits the default 1100x692 window without scrolling; the minimum window is 940x560
(shorter windows scroll the Schedule tab). The Schedule hours title shares one row with
`Load`/`Save`, the `Clipboard` button and the brush (`ScheduleTabMetrics.HoursTitleRow`, title yields/elides first,
then the brush drops, then Clipboard drops, then Load/Save when the row is too narrow); the row label gutter is
measured and clamped to 40-120 px (`MeasureLabelColumn`, including the 13 px ellipsis slack),
and the 24 hour cells share the remaining width proportionally.

## Zone module (Details, Phase A)

- The zones/safe-zone module **no longer accepts legacy saves** (breaking, Round 48): old `safe-zones.json`, legacy schemas, legacy pawn-wide safe-zone fields and retired source-map fields are removed and not read/migrated. The remaining legacy follow-up audit items outside this module were resolved in Round 51 (`odd/tasks/legacy-cleanup-audit.md`).
- Feature gates (module master switches T2): with the zones system off (`zoneSystemEnabled` false) the whole Schedule Zone module is hidden and `ScheduleTabMetrics.MinContentHeightFor(focusVisible, zonesVisible)`/`ZoneModuleHeight(contentHeight, focusVisible, zonesVisible)` reserve no Zone height or gap; with the safe-zone root off (zones on) `DrawZoneModuleBody` hides the right **Safe zones** column and draws the normal Zone column at full width. Re-enabling restores the stored UI/behavior without deleting config.
- Left column **Zone** (`UiFlex.Columns` 1.15:1): bold `Zone` title measured with
  `WorkPanel.MeasureBoldWidth` (tooltip `AbysmalOrderedWork.Zone.ScheduleTitleTip`), map selector
  button on the title row sized by `ZoneManagerMetrics.DetailsMapButtonWidth` (no link
  check reserved since R48). The normal-zone per-map override is a switch row
  `Unique for this map: On/Off` (`SafeZoneRules.ResolveNormalZoneOverrideSwitch`/
  `FormatSwitchLabel`, `ZoneAssignmentService.ToggleNormalZoneLink(pawn, mapId)`; checked
  = unlinked override, off = linked to the pawn's shared normal-zone assignment). The
  normal-zone selector shows a 16 px live-color swatch and state label `Linked: {0}` /
  `Unique for this map: {0}` / live area label or `Unrestricted` (click opens assign /
  `Link to shared zone` when overridden / `Unrestricted` / Home and player allowed areas;
  right-click on an override relinks it). `Clipboard` (FloatMenu `Copy zone config` /
  `Replace zone config`) copies/replaces the pawn's full configuration: shared normal-zone
  assignment (`hasSharedNormalZone`, `sharedNormalZoneUnrestricted`, `sharedNormalZoneArea`),
  per-map normal-zone overrides (`zones[]`) and per-map own safe-zone lists with
  `enabledOverride`; replace keeps `safeZoneRestore` and applies the effective normal zone
  live. Next to it sits the directly visible whole-pawn two-phase `Reset overrides` button
  (`Confirm reset` within 5 s) calling `SafeZoneService.ResetPawnOverrides(pawn)`, disabled
  when `SafeZoneService.PawnHasOverrides(pawn)` is false; it clears every override of the
  pawn (normal-zone per-map overrides, safe-zone per-map lists/enabled states) and keeps the
  shared normal-zone base. The missing-area warning preserves the saved reference. No
  `Apply to all pawns in map`, zone list/search/create/rename/delete button lives here;
  the **Zones** button (`AbysmalOrderedWork.Zone.Open`/`OpenTip`) sits horizontally beside the
  override switch and opens `Dialog_ZoneManager(detailZoneMap)` (disabled without a map).
- Right column **Safe zones**: per-pawn safe-zone configuration. Bold header only. The
  per-map own override is a switch row labelled `Own override: On/Off`
  (`SafeZoneRules.ResolvePawnSafeZoneOwnSwitch`/`TogglePawnSafeZoneMode`/`FormatSwitchLabel`;
  `SafeZoneStore.SetPawnMapMode`); when Own, `Safe zones: On/Off` enable switch
  (`SafeZoneRules.EnabledOverrideFor`) and the editable label-only Own rows share the
  layout. Inheriting shows the map's effective safe-zone list read-only inline (default
  `[Home]` when unset, explicit empty stays empty); there is no read-only
  `Inherited: On/Off` card and no per-map reset button. `Own` copies the effective map
  list + enabled state into a per-pawn per-map block
  (`PawnSafeZoneList { mapUniqueId, names, enabledOverride }`), and shows editable own
  rows up to 5 zone names reordered through the shared `UiDragState("pawn-safe-zone")/
  UiDragGhost` body-gap ghost plus tooltip and `UiDragState.DragThreshold`, removed by
  right-click only. `Add (n/5)` opens `Dialog_SafeZoneCandidatePicker` over Home and
  allowed areas of every loaded map (`SafeZoneCandidates` → `SafeZoneRules.AggregateZoneNames`,
  one row per unique zone name with map labels as detail, Round 41 two-line rows). The
  per-map reset button and `Dialog_PawnZoneScopePicker` were removed in Round 48.
- Normal zones use the linked maps model (policy schema 10): one per-pawn shared
  normal-zone assignment inherited by linked maps plus per-map overrides. `ZoneAssignmentService`
  exposes `ToggleNormalZoneLink`,
  `IsNormalZoneLinked`, `ResolveEffectiveNormalZone`, `ResolveEffectiveNormalArea`,
  `ApplyEffectiveNormalZone`, `RefreshEffectiveNormalZones`,
  `ResetNormalZoneOverrides`/`ResetNormalZoneOverrideForMap`, `ClearNormalZoneOverride`,
  `ApplyNormalZoneToAllPawns`/`UnlinkMapAndApplyNormalZoneToAllPawns` and
  `ApplyPawnZoneClipboard`. Normal zones inherit by area name
  (`SafeZoneRules.ResolveNormalZone`), so a shared binding or explicit override names the
  area resolved on each map.
- `PawnZoneBinding` keeps `mapUniqueId`/`areaId`/`areaUniqueId`/`areaLabel`/
  `unrestricted`/`source` and adds the additive `zoneKey`. `ResolveArea(map, binding)`
  matches the live area `ID`/`GetUniqueLoadID()` first, then a non-empty `zoneKey` matched
  as a zone name (`SafeZoneRules.MatchesAreaName`, Home alias included); the legacy
  `definitions` overload, the definition lookup (`ResolveBindingZoneLabel`) and the
  label-only fallback were removed in Round 50.

## Zone Manager window

- `Dialog_ZoneManager` (`Source/UI/Dialogs/Dialog_ZoneManager.cs`): resizable, draggable,
  non-modal 560x540 window (min 460x420) with `UiPresetDialog.DrawFrame`; applies
  `UiWindowPolicy.ApplyWorkspace(this)` (non-blocking flags + text focus guard); `PreOpen`
  clears focus and sets the vanilla resizer minimum; vanilla camera pan/zoom and time
  speed/pause keys stay active and match no-panel; the Equipment Editor and Details share the
  same policy with no manual camera/time handler.
- Left panel vertical order: map row (measured `Map` label + map selector + session-only
  default-OFF `Follow map view` switch; the link mini check was removed in R48), search row
  (`New` right button), six zone actions, the global **Assign Area to All Colonists**
  action row (`Dialog_ZoneManagerApplyAllNormalZone`; link-aware
  `SafeZoneApi.AssignNormalZoneToAllPawns` via **Assign all**, explicit
  `UnlinkMapAndAssignNormalZoneToAllPawns` via **Unlink & assign all**),
  searchable zone list, bottom **Safe zones** section. When the safe-zone root is off, the bottom **Safe zones** section is not drawn (`SafeZoneSectionHeightFor(entryCount, false)` is 0) and the zone list extends to the content bottom with no leftover gap (`ZoneManagerMetrics.ZoneListBottom`), keeping the map layout compact; the safe-zone row menu, double-click toggle and tooltip safe-zone hint are also hidden. When the zones system is off, the Zone Manager entry points in Work Control and Details are hidden.
  `Follow map view` ON calls `CameraJumper.TryJump(map.Center, map)` via
  `SafeZoneRules.ShouldFollowMapView` on panel selection or when toggled ON while the
  selected map is not current; OFF leaves the camera untouched.
- Zone list: live Home + player allowed areas only (`ZonePolicyRules.BuildZoneList`;
  technical vanilla areas excluded and never assignable; same name allowed on different maps,
  duplicates rejected only on the same map); 18 px live `area.Color` swatch, ellipsized
  label, used-by count, cell-size tooltip, red border only for existing zero-cell area;
  selecting/hovering previews cells (`Area.MarkForDraw`); click selected row again /
  empty area / Esc clears selection (`ZoneListSelection.Toggle`; actions disabled with
  `SelectZoneTip`); right-click row action FloatMenu with applicable actions plus
  Make/Remove safe zone and Assign to all pawns in map; double-click toggles safe-zone
  membership; inline rename focuses immediately, Enter commits and consumes the event, Esc
  cancels; create empty text makes the next free localized vanilla-style default area name
  (vanilla `AreaDefaultLabel` base `Area {0}`/`Área {0}` via `ZoneAssignmentService.DefaultAreaName`
  → `ZonePolicyRules.NextDefaultAreaName`/`FormatDefaultAreaName`/`NormalizeAreaLabelFormat`,
  map-local case-insensitive uniqueness, created through vanilla `AreaManager.TryMakeNewAllowed`),
  entered text creates that name when free; color picker is `Dialog_ColorPickerBase` subclass `Dialog_ZoneColorPicker` (HSV +
  8-color palette) writing live `area.Color` from `Color` or the swatch; safe delete lists
  affected pawns and reassigns before deleting the actual area (`Dialog_ZoneDeleteConfirm`;
  reassign selector visible but disabled with zero pawns); expand/reduce use vanilla
  designators via `CanUseAreaActions`/direct `Designator_AreaAllowed.selectedArea` (or
  `AreaHome` ones), minimize the window to a 440x96 bar and restore when the designator ends;
  Invert stays open; Home allows only expand/reduce/invert, other allowed areas also rename/
  color/delete (`CanRenameZone`/`CanDeleteZone`/`CanColorZone`/`CanUseAreaActions`).
- **Safe zones section**: hidden entirely while the safe-zone root switch is off (zones system on); rows/menu entries `Make safe zone`/`Remove safe zone` and double-click membership toggle are gated by the same feature switch. While visible, one 22 px header/control row (`ZoneManagerRects.SafeZoneHeaderSlots`)
  allocated by `AllocateSafeZoneHeaderWidths` (`SafeZoneHeaderWidths`): title preferred
  width `SafeZoneTitlePreferredWidth` (minimum `SafeZoneTitleMinWidth` 56, measured bold via
  `WorkPanel.MeasureBoldWidth`) and unified scope control preferred width
  `SafeZoneScopePreferredWidth` (measured via `WorkPanel.MeasureRowWidth`); title shrinks
  only while the control needs room and recovers to preferred once it fits; extra space goes
  to the control. Slots return `Title`/`ScopeControl`/`Add`/`Switch` (no warning slot).
  There is no link check next to the map selector since Round 48 (removed `UiMiniCheck` and
  metrics `MapRowCheckSize`/`MapRowCheckX`/`ZoneManagerRects.MapRowCheckRect`); map
  safe-zone configuration lives only behind the scope control, which shows `Shared` or
  `Unique for this map` (`SafeZoneRules.ResolveScopeControlState`/`ScopeControlLabel`,
  no map `No map`) and opens the standard `Dialog_SafeZoneScopePicker`
  (`ScopePickerTitle`): only the link/override toggle (`Link this map to shared config`
  / `Unlink this map (unique for this map)`, `CanToggleMapOverride(hasMap)`) and
  two-phase resets `Reset everything` (`ResetAllOverrides`/`ResetEverything`),
  `Reset all pawn overrides` (`ResetAllPawnOverrides`), `Reset pawn overrides on this
  map` (`ResetAllPawnOverridesOnMap`, enabled by `HasPawnOverridesOnMap`) and
  `Reset all map overrides` (`ResetAllMapOverrides`), each disabled with
  `ScopeResetDisabledTip` while its layer has nothing to reset; no source-heir list and no
  fallback warning. `Add (n/5)` opens `Dialog_SafeZoneCandidatePicker` over aggregated
  candidates (44 px two-line rows, map labels + wrapped tooltip, search, Up/Down, Enter, no
  initial selection, draggable, non-resizable, shared 10-row large / 5-row compact cap then scroll, clamped to screen); the switch reads
  `Safe zones: On/Off`. The map row also hosts the global **Assign Area to All Colonists**
  action row above the list; clicking opens the modal
  `Dialog_ZoneManagerApplyAllNormalZone` that picks an area of the current map including
  Unrestricted. It has no Cancel button (closed via X/Esc) and places the shortened
  **Assign all** / **Unlink & assign all** buttons side by side at equal width
  (`PresetDialogMetrics.SideBySideWidths`) with explicit scope tooltips: **Assign all** is
  link-aware (linked/shared map changes the shared pawn normal zone across linked maps;
  unlinked map affects only that map) and **Unlink & assign all** unlinks and assigns only
  this map (`UnlinkMapAndAssignNormalZoneToAllPawns`), with warnings/tooltips
  (`NormalZoneApplyAllMode`/`ResolveNormalZoneApplyAllMode`/`ApplyAllNormalZoneAffectsLinkedMaps`).
  Rows are label-only with shared `UiDragState("safe-zone")/UiDragGhost` body-gap ghost
  reorder and right-click removal only (no hover ×, double-click no longer removes),
  default border when the name resolves on the map and red `UiColors.SafeZoneInvalid` when
  missing; parent window drag is blocked during row drags.
- Reception: `EnsureSafeZoneEntries` caches on store version and map id; the section
  refreshes after resets through `RefreshSafeZonesAfterChange`.

## Safe zone assigner (Phase B)

### Runtime layers and storage (Round 48 linked maps, legacy-free)

- `AbysmalOrderedWorkGameComponent` stores the save's one shared safe-zone config:
  `safeZoneNames` (max 5 normalized logical names, unset defaults to `[Home]`, explicit
  empty preserved; null on load resolves to `[Home]`) and `safeZoneDefaultEnabled`
  (default `false`, new saves default Off, no ModSettings seeding), plus optional per-map
  override blocks `safeZoneMapOverrides` (`SafeZoneMapOverride { mapUniqueId, names,
  enabledDefault }`). The retired source-map fields/flags and
  `safeZoneNamesInitialized`/`safeZoneDefaultEnabledInitialized` are removed in Round 48.
  Every map is linked by default (uses shared config); any map can be unlinked
  (`SafeZoneStore.EnableMapOverride` copies shared list + enabled default;
  `DisableMapOverride` relinks; `SaveMapOverride` edits the block). Linked maps edit the
  shared default for all linked maps (`SafeZoneRules.ResolveEditScope(isUniqueMap)`/
  `ResolveEnabledSwitchScope(isUniqueMap)`); only an unlinked map's override isolates
  edits, and `PrepareMapEdit` never auto-creates an override. There is no special source
  map (`SafeZoneApi.ResolveSourceMapUniqueId` remains only as a legacy -1 shim).
- **No legacy saves are accepted by the zones/safe-zone module** (breaking, Round 48):
  `SafeZoneStore` no longer reads/migrates the legacy shared `Config/AbysmalOrderedWork/
  safe-zones.json` (schema 1/2/3) and has no schema or per-pawn migration helpers;
  `ZoneDefinitionStore.LegacyKeyToNameMap` is removed, and Round 50 deleted
  `ZoneDefinitionStore.cs` with the legacy zone definition lookup. `RenameName` follows area renames
  in shared, map override and pawn lists; `ToggleName` backs membership toggling. Names
  resolve per map by trimmed case-insensitive area label (`MatchesAreaName`/
  `ResolveSafeZoneArea`; the reserved Home name/key also matches `Area_Home` regardless
  of the localized Home area label — live behavior, not a legacy alias); missing name = `MissingZone` (red row + tooltip),
  zero-cell area = `NoSpace`, else `Ok` (`ResolveEntryState`).
- Per-pawn overrides live only in per-map `PawnWorkOrder.safeZoneMapLists`
  (`PawnSafeZoneList { mapUniqueId, names, enabledOverride }`, presence = Own override,
  normalized per map by `PolicyValidation.NormalizeSafeZoneMapLists`; policy schema 10).
  The legacy pawn-wide `safeZoneMode`/`safeZoneKeys`/`safeZoneEnabledOverride` fields and
  key-name migration are removed. Effective names = pawn-map Own ?? map override
  (unlinked) ?? shared default. Effective enabled = per-map entry `enabledOverride`
  (Inherit follows effective map enabled: unlinked override `enabledDefault`, else shared
  default; `SafeZoneRules.EffectivePawnEnabled`). Only explicit resets clear overrides.
  Store helpers include `CopyPawnMapOverride`, `DisablePawnMapOverride`,
  `SavePawnMapEnabled`, `CopyEffectivePawnEnabled`, `ResolvePawnMapEnabledOverride`,
  `ClearPawnSafeZoneOverrides`, `ClearPawnSafeZoneOverrideForMap`; Round 50 removed the dead
  `HasPawnMapOverride`/`AddPawnMapName`/`RemovePawnMapName` helpers and consolidated the
  shared lookups/effective helpers.
- Normal zones (policy schema 10): additive `PawnWorkOrder` fields
  `hasSharedNormalZone`, `sharedNormalZoneUnrestricted`, `sharedNormalZoneArea`; one
  shared assignment inherited by linked maps by area name plus per-map overrides;
  `zones[]` holds per-map overrides only (explicit Unrestricted included).
  `SafeZoneRules.ResolveNormalZone(hasShared, sharedUnrestricted, sharedAreaName, overrides,
  mapUniqueId)` returns `NormalZoneResolutionKind` `None`/`Shared`/`Override`;
  `NormalZoneAreaName`, `NormalizeSharedAreaName`, `CreateNormalZoneOverrideFromInherited`,
  `UpsertNormalZoneOverride`, `RemoveNormalZoneOverride`, `RemoveAllNormalZoneOverrides`,
  `HasNormalZoneOverrides`, `HasNormalZoneOverrideForMap`, `IsNormalZoneLinked`; no
  legacy normal-zone migration runs. `ZoneAssignmentService.ToggleNormalZoneLink`,
  `IsNormalZoneLinked`,
  `ResetNormalZoneOverrides`/`ResetNormalZoneOverrideForMap` (remove overrides, keep
  shared base), `ApplyNormalZoneToAllPawns`/`UnlinkMapAndApplyNormalZoneToAllPawns` and
  `ApplyPawnZoneClipboard` (copies shared + overrides) support the UI;
  `ZoneAssignmentService.ResolveEffectiveNormalZone`/`ResolveEffectiveNormalArea`/
  `ApplyEffectiveNormalZone` (skips safe-memory pawns unless forced)/
  `RefreshEffectiveNormalZones` resolve live restrictions (called on safe-zone triggers,
  assignment, safe delete, resets and replacement). `ZonePolicyRules.UpsertBinding` treats map id
  0 as valid (`mapUniqueId >= 0`, only negative unset).
- Weights: `AbysmalOrderedWorkSettings.safeZoneDangerWeight` 40, `safeZoneTemperatureWeight` 25,
  `safeZoneEnvironmentWeight` 15, `safeZoneDistanceWeight` 20, `safeZoneComfortWeight`
  15 (`SafeZoneWeights.DefaultComfort`), clamped 0..100 by `SafeZoneWeights.Clamp`/
  `Clamped(...)` and read through `AbysmalOrderedWorkSettings.CurrentSafeZoneWeights`. Total =
  `BaseTotal` (danger + temperature + environment + distance) + comfort = 115 by default;
  the legacy 4-component `WeightedScore` overload divides by `BaseTotal`. `ComfortScore` =
  0.30 × cells/120 + 0.25 × buildings/12 + 0.15 × items/24 + 0.20 × `FoodScore(food, 24)` +
  0.10 × beds/6 (each term clamped 0..1; capacities 120/12/24/24/6). `EnemyInside`
  multiplies the five-component score by 0.25 and makes `IsSafe` false. Equal scores
  (`ScoreTieEpsilon` 0.0001) tie-break higher Food, then higher Comfort, then list order.
- Pure rules (`SafeZoneRules`): normalized 0..1 component scores; `WeightedScore`;
  `IsSafe` = score ≥ 0.5 and danger ≥ 0.5 and never true with `EnemyInside`;
  `Select` keeps a safe current zone, otherwise picks the highest score and falls back to
  `BestScore` or `KeepCurrent`; `ShouldAssign` requires a genuine threat need for every
  automatic change (no candidate list or no threat need never applies; safe current zone is
  a no-op; unsafe current/no current safe-zone match requires a real threat need; explicit
  `ApplySafeZone` still applies); eligibility (`CanAutoAssign`) rejects non-free-colonist/
  prisoner/drafted/unspawned/no-map/world, while keeping mental/downed/incapable pawns
  eligible; switch/override rules `IsEnabled`, `NormalizeEnabledOverride`,
  `ResolvePawnSafeZoneOwnSwitch`, `TogglePawnSafeZoneMode`,
  `ResolveNormalZoneOverrideSwitch`, `FormatSwitchLabel`, `ShouldRestoreForDraft`,
  `ShouldReactivateAfterDraft`, `ShouldClearMemoryAfterRestore`; name helpers
  `NormalizeNames`/`EffectiveNames`/`DefaultNames`/`ContainsName`/`ToggleName`/`RenameName`/
  `MatchesAreaName`/`IsHomeKey`/`HomeName`/`HomeKey`; legacy name/map/pawn/normal-zone
  migration helpers were removed in Round 48; entry states `ResolveEntryState`;
  calm/memory rules `IsCalmTransition`/`ShouldRememberPreviousArea`/
  `ShouldRestoreRememberedArea`/`ResolveRestoreTarget`; scope/link rules
  `UnsetMapUniqueId` (-1; only `< 0` dropped from map overrides, pawn lists, memories and
  clipboard), `MapEffectiveNames(hasMapOverride, ...)`, `UseMapOverride(hasMapOverride)`,
  `IsMapLinked(hasMap, hasMapOverride)`, `CanToggleMapOverride(hasMap)`,
  `ResolveEditScope(isUniqueMap)`, `ResolveEnabledSwitchScope(isUniqueMap)`,
  `ResolveScopeControlState(hasMap, hasMapOverride)`, `ScopeControlLabel`,
  `BuildScopeMenuEntries(state, canToggleOverride, hasAnyMapOverrides,
  hasAnyPawnOverrides, hasMapPawnOverrides)` (kinds `ToggleOverride`/`ResetAllOverrides`/
  `ResetAllPawnOverrides`/`ResetAllMapOverrides`/`ResetPawnOverridesOnMap`; no
  source-heir entries), `ShouldFollowMapView`, clipboard types
  (`SafeZoneClipboardList`, `PawnZoneClipboardSnapshot` with `HasSharedNormalZone`/
  `SharedNormalZoneUnrestricted`/`SharedNormalZoneArea`) and copy helpers
  (`CopyClipboardBindings`/`CopyClipboardSafeLists`/`CopyClipboardSnapshot`).
  Cross-map candidate aggregation `AggregateZoneNames` (`SafeZoneZoneSource` →
  `SafeZoneZoneName`). Round 41 candidate row formatting (`CandidateRowLabel`,
  `CandidateMapsDetail`, `CandidateMapsTooltip`, `CandidateTooltip`,
  `CandidateMatchesSearch`). `BuildPawnScopeMenuEntries` was removed with the picker in
  Round 48. Global normal-zone apply-all rules: `NormalZoneApplyAllMode`
  (`SharedLinked`/`MapOverrideOnly`), `ResolveNormalZoneApplyAllMode`,
  `ApplyAllNormalZoneAffectsLinkedMaps`, `NormalZoneApplyAllScope`, `ResolveNormalZoneApplyAllScope`,
  `ResolveNormalZoneApplyAll`, `NormalZoneApplyAllPlan`.

### Service, triggers and API

- `SafeZoneService` feature gates (module master switches T2): `ReconcileFeatureState` runs from `Tick`/`HandleTrigger`/`Evaluate`/`ApplySafeZone` and from the settings tabs. While the safe-zone feature (`zoneSystemEnabled && safeZoneModuleEnabled`) is off, `Tick`, `HandleTrigger`, `Evaluate` and `ApplySafeZone` are no-ops (trigger/evaluate/apply return without evaluation, `ApplySafeZone` returns false, `Evaluate` returns null) and one transition release restores active safe assignments/memories back to the remembered area (or normal-zone binding when the zones system is on, then applying the effective normal zone) and clears the active `safeZoneRestore` memories while preserving all stored safe-zone config/map blocks/pawn lists/enabled overrides. A single summary log line (`feature_disabled released=N`, summary-log gated) is emitted per transition, never per frame. Load with switches off reconciles through the existing `Load` trigger and 250-tick `Tick` hooks; re-enabling restores normal/safe behavior through the existing triggers/refresh path. `ZoneAssignmentService.ReconcileFeatureState` similarly releases managed live normal-zone restrictions that match the saved effective binding when the zones system is off (never manual vanilla restrictions), keeps stored bindings, and reapplies stored bindings through `RefreshEffectiveNormalZones` when re-enabled/loaded.
- `SafeZoneService`: candidate lists from resolved named areas of the current map
  (`SafeZoneRules.EffectiveNames` + `ZoneAssignmentService.ResolveSafeZoneArea`, absent
  names skipped). `SafeZoneTrigger` kinds `Manual`, `Draft`/`Undraft`, `Threat`/
  `ThreatChanged`/`HostileChange`, `MapChange`/`MapChanged`, `Spawn`/`Spawned`,
  `Load`/`Loaded`, `Periodic`, `Calm` (= 8); public `SafeZoneTriggers.Notify(kind,
  map?)`. Per-map threat snapshots (`ConditionalWeakTable<Map, ...>`) keep only
  active threats: live hostile/manhunter pawns that are spawned/non-dead, not
  downed, awake/not sleeping/not unconscious, not dormant/inactive and visible
  or detected (`SafeZoneRules.IsActiveThreat`/`IsThreatVisible`). Invisibility
  and detection use guarded reflection over installed
  `RimWorld.InvisibilityUtility` (`IsHiddenFromPlayer`/
  `IsPsychologicallyInvisible`; `HediffComp_Invisibility` is hidden when
  `visibleToPlayer` is false and not psychologically visible
  (`ForcedVisible || FadePct > 0`), and `CompSightstealer.CheckDetected` reveals
  via `BecomeVisible(false)`/`lastDetectedTick` with a 1200-tick window; a missing
  API falls back to visible). `RestUtility.Awake`/`capacities.CanBeAwake` gate
  sleep/unconscious, `CompCanBeDormant.Awake`, `CompActivity.IsActive`/
  `Deactivated` and `RestUtility.IsDeactivated`/`IsSelfShutdown` gate
  dormant/inactive. `HandleTrigger` resolves per-map candidate safe-zone areas
  (effective map names + per-pawn own names) and passes them into `ProcessMap`;
  `EvaluateForMap` resolves per-pawn candidates and sets `ThreatPresent` only
  when `IsThreatCellInSafeZone(area[cell], map standable)` matches an active
  point (`HasThreatNeed(activeInArea, hasResolvedArea)`), so no resolved
  candidate areas means no trigger. Snapshots are invalidated on every trigger,
  checked for freshness/TTL and rebuilt on explicit apply.
- Candidate scoring: zone danger samples up to 16 cells and counts threats inside or within
  12 cells using the active-filtered snapshot points (nearby danger does not require the
  threat to be inside the area, but `EnemyInside` requires an active point inside the area
  on a standable cell); temperature compares sampled cells with
  `GenTemperature.ComfortableTemperatureRange(pawn)`; environment blends roof (0.4), light
  (0.3) and standable terrain (0.3); distance uses the nearest sampled cell; external rule
  bonuses are clamped to -1..1; per-area `AreaContentStats` caches cells (`area.TrueCount`),
  buildings/beds/ingestible food/other items from `map.listerThings.AllThings`.
- `ShouldApply` applies only when `ShouldAssign` allows it, using
  `ThreatPresent || explicitApply`. Eligibility keeps mental/downed/incapable pawns and
  rejects prisoners, world/caravan, unspawned/no-map and drafted assignment. Gating:
  `HasAnyEnabledSource` combines shared default, any map override enabled and any explicit
  pawn On; `HasAnyMapOverrides`/`HasAnyPawnOverrides`/`HasPawnOverridesOnMap`
  (`HasPawnOverridesOnMap` finds a per-map safe-zone entry or normal-zone override for any
  pawn on the map); `PawnHasOverrides(pawn)` drives the Details reset enabled state;
  `HandleTrigger` skips everything only when no enabled source exists (logging
  `disabled=true reason=global_default`), otherwise disables individual pawns with
  `skip=disabled`. Resets: `ResetAllOverrides()`/`ResetEverything()` clears map blocks +
  pawn per-map/legacy own lists/enabled states + normal-zone per-map overrides;
  `ResetAllPawnOverrides()`, `ResetAllMapOverrides()`, `ResetAllPawnOverridesOnMap(mapId)`,
  `ResetPawnOverridesOnMap(pawn, mapId)` and `ResetPawnOverrides(pawn)` share
  `ResetPawnOverridesInternal`; all clear normal-zone per-map overrides and refresh live
  normal zones. `ResetCurrentMapOverride` was removed in Round 44 and the combined
  `HasAnyOverrides` in Round 45. Draft restore runs before eligibility for an effectively
  enabled drafted pawn with a remembered area (`ShouldRestoreForDraft`): restores the
  remembered area or unrestricted, keeps the memory, raises `SafeZoneChanged.Restored` and
  logs `draft_restore`/`memoryKept=true`; undraft with a present threat logs
  `reactivate`. Calm detonator: per-map `MapThreatState` falling edge to zero threats
  becomes `SafeZoneTrigger.Calm` and restores remembered `safeZoneRestore` records; a
  record only restores when `threatSeen`, is resolved live-only by area id/unique load id
  (missing → unrestricted), cleared on restore and neutralized on area deletion like vanilla
  `Notify_AreaRemoved`; ineligible pawns keep their memory; memories are pruned on dead
  pawns and removed maps. Logging under `AbysmalOrderedWorkLogCategory.SafeZone` (bit 128, in
  `All`, Advanced checkbox `LogSafeZone`) covers trigger/evaluate/assign/skip
  details plus threat counts, cache age, weights, scores, decision inputs,
  `threat_start`/`calm`/`restore from-to`/`reactivate` lines and per-trigger summary.
  B1 diagnostics add active `threats` plus `threatsInArea`/`threatsOutsideArea`/
  `threatsNonStandable` and excluded `downed`/`sleeping`/`unconscious`/`inactive`/
  `hidden` counts on evaluation/skip lines; a verbose `threat_filter` line
  summarizes excluded threats once per snapshot, while summary counts stay active.
- `SafeZoneApi`: `Evaluate(pawn, force)`, `ApplySafeZone(pawn)`, `EffectiveKeys(pawn)`,
  `RegisterRule`/`RegisterEvaluator` (return `IDisposable`), `UnregisterRule`,
  `ClearRules`, `SafeZoneChanged` event with `SafeZoneChangedEventArgs { Pawn, Map,
  OldKey, NewKey, Score, Fallback, Restored }`, and `SafeZoneRuleContext` with
  `Comfort`/`Food`/`EnemyInside`/`AreaSize`/`BuildingCount`/`ItemCount`/`FoodCount`/
  `BedCount`; Round 48 adds `AssignNormalZoneToAllPawns(map, areaName)` and
  `UnlinkMapAndAssignNormalZoneToAllPawns(map, areaName)`. `ResolveSourceMap` was removed;
  `ResolveSourceMapUniqueId` remains only as a legacy -1 shim. There is no per-frame
  work: `AbysmalOrderedWorkGameComponent.GameComponentTick` calls `SafeZoneService.Tick()` every
  250 ticks, and `LoadedGame`/`StartedNewGame` reset the service and notify
  `Load`/`Spawn`.
- UI (see above): `Dialog_ZoneManager` Safe zones section, `Dialog_ZonePicker`,
  `Dialog_SafeZoneCandidatePicker`, `Dialog_SafeZoneScopePicker`,
  `Dialog_ZoneManagerApplyAllNormalZone`, and the Details Zone module. `UiMiniCheck` was
  removed in Round 48 with the map-selector link checks.
- Pure test coverage (suite 356): `TestZoneFeatureGateRules`,
  `TestZoneFeatureUiAndReleaseRules`, `TestZoneHiddenScheduleLayout`,
  `TestZoneManagerHiddenSafeZoneLayout`, `TestWorkControlZoneControlsHiddenLayout`,
  `TestFocusPlanningSettingGate`,
  `TestFocusPlanningHiddenScheduleLayout`, `TestSettingsTabMapping`,
  `TestUiRefreshRulesDefaultsAndClamp`, `TestUiRefreshRulesFreshness`,
  `TestUiRefreshRulesSnapshotReuse`, `TestFrameTimingAccumulatorSummary`,
  `TestFrameTimingAccumulatorFrameWindow`, `TestFrameTimingAccumulatorClockReset`,
  `TestFrameTimingElapsedAndSanitize`,
  `TestSafeZoneWeights`, `TestSafeZoneWeightedScore`,
  `TestSafeZoneScoreHelpers`, `TestSafeZoneSelectionKeepsSafeCurrent`,
  `TestSafeZoneSelectionBestAndTieBreak`, `TestSafeZoneSelectionFallback`,
  `TestSafeZoneGuards`, `TestSafeZoneEffectiveList`, `TestSafeZoneKeyNormalization`,
  `TestSafeZoneEntryState`,
  `TestSafeZoneAssignmentDecision`, `TestSafeZoneSelectionStableAfterSwitch`,
  `TestZoneTechnicalFilter`, `TestWorkControlZoneColumnDefault`,
  `TestSafeZoneHomeDefault`, `TestZonePermissions`, `TestZoneEmptyState`,
  `TestSafeZoneToggle`, `TestSafeZoneLogCategory`,
  `TestWorkControlZoneColumnPaintRowHit`, `TestWorkControlZonePaintTraversal`,
  `TestZonePickerSearch`, `TestZoneLegacyBindingLabel`, `TestZoneAreaList`,
  `TestZoneAreaLabelRules`, `TestZoneColorSourceLive`,
  `TestSafeZoneNameResolution`, `TestSafeZoneRenameName`,
  `TestZonePickerSelection`, `TestZoneDefaultAreaName`,
  `TestApplyAllDialogSideBySideLayout`,
  `TestZoneCreateAvailability`, `TestZoneDeleteReassignState`,
  `TestSafeZoneThreatRules`, `TestSafeZoneActiveThreatRules`,
  `TestSafeZoneThreatCellRules`, `TestSafeZonePerPawnSelectionPreserved`,
  `TestZonePickerWindowHeight`, `TestSafeZoneComfortScore`,
  `TestSafeZoneComfortTieBreak`, `TestSafeZoneCalmRestoreRules`,
  `TestSafeZoneEnemyInsideRules`, `TestSafeZoneMasterSwitch`,
  `TestSafeZoneDraftRestoreRules`, `TestMigratedPickerMetrics`,
  `TestSafeZoneEnabledOverrideRules`, `TestSafeZoneOverridePersistence`,
  `TestSafeZoneLayeredOverrides`, `TestSafeZoneLegacyNormalizationRemoved`,
  `TestSafeZoneLegacyFreeNormalization`, `TestSafeZoneEditScope`,
  `TestPawnZoneClipboardSnapshot`, `TestSafeZoneAggregatedCandidates`,
  `TestSafeZoneSwitchScopeRules`, `TestSafeZoneCandidatePickerFormatting`,
  `TestZoneListSelectionToggle`, `TestSafeZoneFollowMapView`,
  `TestSafeZoneScopeControlRules`, `TestSafeZoneScopeMenuEntries`,
  `TestSafeZoneScopeResetOptionSet`, `TestSafeZoneHeaderLayoutMetrics`,
  `TestZoneBindingMapZero`, `TestSafeZonePawnMapOverrideHierarchy`,
  `TestNormalZoneInheritanceRules`, `TestNormalZoneResetAndScopeRules`,
  `TestNormalZoneApplyAllRules`, `TestNormalZoneUnlinkOverrideRules`,
  `TestPawnZoneSwitchRules`, `TestNormalZoneApplyAllModeRules`,
  `TestNormalZoneLinkRules`, `TestSafeZoneLinkedMapScopes`,
  `TestSafeZoneLinkedMapOverrideRules`,
  `TestZoneManagerMetrics`, `TestZoneColorFormat`,
  `TestZoneDefinitionKeyAndColor`, `TestZonePickerSelection`,
  `TestScrollRulesSnapScroll`, `TestScrollRulesNoAutoHideOption`,
  `TestScrollRulesExplicitOverflow`, `TestWorkspaceWindowPolicy`,
  `TestDetailsHeaderNavigationMetrics`, `TestPickerRowIconWidth`,
  `TestDetailsAndPawnPickerPolish`.

## Files

| Path | Role |
|---|---|
| `Source/AbysmalOrderedWork.Core/HourFocusStack.cs` | Pure normalization, column partitioning, remaining list, `PaintPriority` (kept for pure tests)/`ErasePriority`, `MovePriority`/`AddPriority` and effective order |
| `Source/AbysmalOrderedWork.Core/ScheduleRules.cs` | Pure 24-hour slot sanitize rules and `ScheduleHourColor`/`HourColor` gradient |
| `Source/AbysmalOrderedWork.Core/ScheduleClipboardRules.cs` | Pure capture/validate/resolve rules for complete 24-hour schedule clipboard snapshots with sanitize fallback |
| `Source/UI/Dialogs/ScheduleClipboard.cs` | Session-only 24-hour timetable clipboard (sanitized defNames + source label only; live replace via `ScheduleAdapter.SetHour`) |
| `Source/AbysmalOrderedWork.Core/SchedulePresetData.cs` / `SchedulePresetJsonStore.cs` | Pure schedule preset model (schema 2, unknown defNames preserved) and strict/permissive JSON store |
| `Source/AbysmalOrderedWork.Core/SaveScheduleConfig*.cs` / `SchedulePresetCache.cs` | Save-local scheduler container, copy/migration/seeding/local-store rules and revision+context cache |
| `Source/AbysmalOrderedWork.Core/SchedulePresetSnapshotService.cs` | Pure-ish fixed-library export/import/replace with names, conflicts, backups and missing-def warnings |
| `Source/Config/SchedulePresetStore.cs` | Save-local/global routing facade with explicit `*Library` methods and cache invalidation |
| `Source/Game/SaveScheduleConfig.cs` / `Source/Services/ScheduleConfigSnapshotService.cs` | Scribe adapter for `saveScheduleConfig` and RimWorld transfer adapter (`schedules`, `backups`, def predicate, logging) |
| `Source/UI/Dialogs/Dialog_SchedulePreset.cs` / `Dialog_Schedule*.cs` | Schedule Save/Load dialog plus scheduler global picker, import-name, export-conflict, replace-confirm and transfer helper |
| `Source/UI/Dialogs/Dialog_GlobalSchedulePresetManager.cs` / `Dialog_GlobalSchedulePresetEditor.cs` | Global scheduler manager (fixed-global name + date rows only (R7.1, no content preview), New/Edit/Delete/Replace/Close, strict diagnostics) and standalone X-only R6.2 painter editor (8-column stacked 24-hour `UiPaintGesture`/`ScheduleBrush` grid, colors, footer-free brush picker, click/drag paint and right-click reset, Save only) |
| `Source/Config/WorkFocusPreset.cs` | Portable 24-hour preset model (storage cap 8) |
| `Source/AbysmalOrderedWork.Core/FocusPresetData.cs` / `FocusPresetJsonStore.cs` | Pure focus preset model (schema 1, unknown defNames preserved) and strict/permissive JSON store |
| `Source/AbysmalOrderedWork.Core/SaveFocusConfig*.cs` / `FocusPresetCache.cs` | Save-local focus container, copy/migration/seeding/local-store rules and revision+context cache |
| `Source/AbysmalOrderedWork.Core/FocusPresetSnapshotService.cs` | Pure-ish fixed-library focus export/import/replace with names, conflicts, backups and missing-def warnings |
| `Source/Config/WorkFocusPresetStore.cs` | Save-local/global routing facade with explicit `*Library` methods and cache invalidation |
| `Source/Game/SaveFocusConfig.cs` / `Source/Services/FocusConfigSnapshotService.cs` | Scribe adapter for `saveFocusConfig` and RimWorld transfer adapter (`focus`, `backups`, WorkType def predicate, logging) |
| `Source/Services/HourFocusService.cs` | Hour-boundary runtime overlay clamped to the configured N; master-switch gate, immediate `OnFocusPlanningDisabled` restore and next-boundary restore of active `HasFocus` overlays to the stored base order |
| `Source/UI/Dialogs/Dialog_WorkControlDetails.Focus.cs` | Focus editor state, hour row, Focus header (bold title measured with `WorkPanel.MeasureBoldWidth`, hour arrows, `HH:00`, single `available/columns available slots` label), Priorities/Remaining composition and actions column (`Add work` first) |
| `Source/UI/Dialogs/Dialog_WorkControlDetails.Focus.Rows.cs` | Priority rows (bold Priorities title measured with `WorkPanel.MeasureBoldWidth`) and remaining rows plus tooltips |
| `Source/UI/Dialogs/Dialog_WorkControlDetails.Focus.Actions.cs` | Right-click erase (`EraseFocusPriority`), `MovePriority`/`AddPriority`, searchable picker over the pawn work list, hour copy/replace Clipboard menu, two-phase clear |
| `Source/UI/Dialogs/ScheduleVisuals.cs` | Assignment labels/colors and current-hour bars; width-aware `ShortLabel(TimeAssignmentDef, float)` only |
| `Source/UI/Dialogs/Dialog_WorkControlDetails.Focus.Presets.cs` | Preset capture/apply |
| `Source/UI/Layout/UiPaintBrush.cs` | Shared paint gesture and brush palette (scheduler assignment brush only since round 24) |
| `Source/UI/Dialogs/Dialog_FocusPreset.cs` / `Dialog_Focus*.cs` | Preset load/save dialog on the shared `UiPresetDialog` plus focus global picker, import-name, export-conflict, replace-confirm and transfer helper |
| `Source/UI/Dialogs/Dialog_GlobalFocusPresetManager.cs` / `Dialog_GlobalFocusPresetEditor.cs` / `Dialog_GlobalLibraryConfirm.cs` | Global focus manager (fixed-global name + date rows only (R7.1, no content preview), New/Edit/Delete/Replace/Close), standalone X-only R6.2 focus editor (8-column stacked colored hour grid, dedicated hour label row, WorkType-name-only `UiDragList` rows with drag reorder and right-click hour-only removal, footer-free `Dialog_GlobalFocusWorkTypePicker`, Save only) plus shared blocking confirm modal (keeps explicit Cancel) |
| `Source/AbysmalOrderedWork.Core/SchedulePresetPreview.cs` / `FocusPresetPreview.cs` | Pure review/preview summaries for stored global schedule/focus values (R3 part 2) |
| `Source/UI/Dialogs/Dialog_ZoneManager.cs` (+ `.List`/`.SafeZones`/`.MapActions` partials, Round 50) | `Dialog_ZoneManager` window (map row + `Follow map view` switch (no link check), search+New (empty text uses localized vanilla `AreaDefaultLabel` base via `ZonePolicyRules.NextDefaultAreaName`/`FormatDefaultAreaName`/`NormalizeAreaLabelFormat` and vanilla `AreaManager.TryMakeNewAllowed`), six actions, global **Assign Area to All Colonists** row opening modal `Dialog_ZoneManagerApplyAllNormalZone` (side-by-side equal-width **Assign all**/**Unlink & assign all** via `PresetDialogMetrics.SideBySideWidths`, explicit scope tooltips, no Cancel — X/Esc), live Home/allowed area list, bottom Safe zones section with one 22 px dynamically allocated header row, `Shared`/`Unique for this map` scope control opening `Dialog_SafeZoneScopePicker` without source heirs, resets disabled when nothing to reset, `Add (n/5)` `Dialog_SafeZoneCandidatePicker`, `Safe zones: On/Off` switch, drag-reorder/right-click-only rows), `Dialog_SafeZoneCandidatePicker` (44 px two-line rows, wrapped map tooltip, search, no initial selection, draggable non-resizable, 10 rows + scroll), `Dialog_ZoneColorPicker`/`ZoneColorUi` (vanilla `Dialog_ColorPickerBase` subclass), `Dialog_ZoneDeleteConfirm` (reassign disabled with zero pawns) |
| `Source/UI/Dialogs/Dialog_SafeZoneScopePicker.cs` | Standard safe-zone scope picker (`Window`, draggable, non-resizable, close X, title `ScopePickerTitle`): link/override toggle (`Link this map to shared config` / `Unlink this map (unique for this map)`) and two-phase resets `Reset everything` / `Reset all pawn overrides` / `Reset pawn overrides on this map` / `Reset all map overrides`, each disabled with `ScopeResetDisabledTip` when its layer has nothing to reset; no source-heir list |
| `Source/UI/Dialogs/Dialog_SafeZoneCandidatePicker.cs` | R41 standard candidate picker: `UiPresetDialog.DrawFrame`, `UiSearchField`, `UiScrollPane` private owner, 44 px two-line rows via `DrawPickerRowTwoLine`, wrapped map tooltip (3 maps/row), search via `CandidateMatchesSearch`, `selectedIndex = -1`, `draggable = true`, `resizeable = false`, shared 10-row large / 5-row compact cap then scroll and screen clamp |
| `Source/UI/Dialogs/Dialog_WorkControlDetails.Zone.cs` (+ `.Normal`/`.Safe`/`.Clipboard` partials, Round 50; B3 Zones button) | Pawn-only Zone module (R48): left Zone column (bold title, map selector, normal-zone override switch `Unique for this map: On/Off` beside the horizontal **Zones** button opening `Dialog_ZoneManager(detailZoneMap)` via `ZoneManagerMetrics.DetailsZoneRowWidths`/`UiFlex.Columns`/`UiButtonBar.ButtonEllipsis`, state selector `Linked: {0}`/`Unique for this map: {0}`, click/right-click override menu, directly visible `Clipboard` + whole-pawn two-phase `Reset overrides` disabled when `PawnHasOverrides` is false, missing-area warning), right Safe zones column (bold header only, safe-zone override switch `Own override: On/Off` via `SetPawnMapMode`, read-only effective list when Inheriting, when Own the `Safe zones: On/Off` enable switch and editable own list with `Add (n/5)` `Dialog_SafeZoneCandidatePicker`, drag/right-click remove; per-map reset removed) |
| `Source/AbysmalOrderedWork.Core/ZoneFeatureRules.cs` | Pure root gates: `DefaultZoneSystemEnabled`/`DefaultSafeZoneModuleEnabled` true, `ResolveZoneSystemEnabled`/`ResolveSafeZoneModuleEnabled`/`ResolveSafeZoneFeatureEnabled` (absent -> true), `IsSafeZoneFeatureEnabled` (zones && safe module), `IsSafeZoneEnabled` keeping the existing safe-zone default/override chain beneath the roots, UI visibility mappings (`ShowWorkControlZoneColumn`, `ShowZoneEntryPoints`, `ShowZoneModule`, `ShowSafeZoneUi`) and release/apply decisions (`ShouldApplyNormalZone`, `ShouldReleaseManagedNormalZone`, `ShouldApplySafeZone`, `ShouldReleaseSafeZone`, `ShouldReleaseSafeZoneRestriction`) |
| `Source/AbysmalOrderedWork.Core/ZonePolicyRules.cs` | Pure zone rules: `CanCreateZoneArea`/`NextDefaultAreaName`/`FormatDefaultAreaName`/`NormalizeAreaLabelFormat`/`DefaultAreaLabelFormat` (`Area {0}`), `CanReassignOnDelete`, `ZoneAreaKind`/`ZoneAreaInfo` (`Allowed`/`Home`/`Technical`), `IsImportantArea`, `IsValidAreaLabel`, per-map `IsAreaLabelAvailable`, permissions (`CanRenameZone`/`CanDeleteZone`/`CanColorZone`/`CanUseAreaActions`), `ZoneListEntry` + `BuildZoneList`/`FindListEntry`/`AreaEntryKey`/`IsZoneEmpty`, color formatting, `ZoneColumnCell`/`ColumnCellForArea`, `ZonePickerMatches`, `ZonePickerSelection`, matching/upsert (map id 0 valid)/bulk assign/affected pawns/reassignment; Round 50 removed the legacy `ZoneDefinition`/`FindDefinition`/`ResolveBindingZoneLabel` rules and the `definitions` plumbing from `ColumnCell`/`ColumnCellForArea` |
| `Source/AbysmalOrderedWork.Core/SafeZoneRules.cs` (+ `.Effective`/`.Scope`/`.Zones` partials, Round 50) | Pure safe-zone evaluator and linked-maps rules: weights/scoring/comfort/food/enemy-inside, `ShouldAssign`, eligibility, switch/override/draft/calm/memory, name normalization (legacy migration helpers removed in R48), `ResolveEntryState`, candidate formatting/aggregation, linked-map layers (`MapEffectiveNames`, `UseMapOverride`, `IsMapLinked`, `CanToggleMapOverride`, `ResolveEditScope(isUniqueMap)`, `ResolveEnabledSwitchScope(isUniqueMap)`, `ResolveScopeControlState(hasMap, hasMapOverride)`, `ScopeControlLabel`, `BuildScopeMenuEntries`, `ShouldFollowMapView`, clipboard copy types/helpers), switch rules (`ResolvePawnSafeZoneOwnSwitch`, `TogglePawnSafeZoneMode`, `ResolveNormalZoneOverrideSwitch`, `FormatSwitchLabel`), normal-zone linked rules (`ResolveNormalZone`/`None`/`Shared`/`Override`, `NormalZoneAreaName`, `NormalizeSharedAreaName`, `CreateNormalZoneOverrideFromInherited`, `UpsertNormalZoneOverride`, `RemoveNormalZoneOverride`, `RemoveAllNormalZoneOverrides`, `HasNormalZoneOverrides`, `HasNormalZoneOverrideForMap`, `IsNormalZoneLinked`), apply-all rules (`NormalZoneApplyAllMode`/`ResolveNormalZoneApplyAllMode`/`ApplyAllNormalZoneAffectsLinkedMaps`, `NormalZoneApplyAllScope`/`ResolveNormalZoneApplyAllScope`/`ResolveNormalZoneApplyAll`/`NormalZoneApplyAllPlan`); source-map types/functions removed in R47, `BuildPawnScopeMenuEntries` removed in R48 |
| `Source/Config/SafeZoneStore.cs` | Per-save linked-maps safe-zone store backed by `AbysmalOrderedWorkGameComponent` (`safeZoneNames` shared max 5, `safeZoneDefaultEnabled` default Off, `safeZoneMapOverrides` per-map blocks; map id 0 valid; explicit empty preserved; default Home; `EnsureInitialized` normalization only, no legacy migration since R48; `Version`, `SaveNames`, `SaveDefaultEnabled`, `HasMapOverride`, `EnableMapOverride`, `DisableMapOverride`, `SaveMapOverride`, `PrepareMapEdit` (never auto-creates), `CopyEffectiveMapNames`/`CopyEffectiveMapEnabled`, per-pawn `SetPawnMapMode`/`SavePawnMapNames`/`CopyEffectivePawnNames`/`CopyEffectivePawnEnabled`/`CopyPawnMapOverride`/`DisablePawnMapOverride`/`SavePawnMapEnabled`/`ResolvePawnMapEnabledOverride`/`ClearPawnSafeZoneOverrides`/`ClearPawnSafeZoneOverrideForMap`, `RenameName`; Round 50 consolidated the lookups/effective helpers and removed the dead `HasPawnMapOverride`/`AddPawnMapName`/`RemovePawnMapName`) |
| `Source/Game/AbysmalOrderedWorkGameComponent.cs` | Save-scoped `GameComponent`: per-pawn entries, dressing anchors, shared safe-zone list and enabled default, per-map overrides (R48 removed retired source-map fields/flags and initialization flags); `EnsureInitialized` runs on load/new game; prunes `safeZoneRestore` for dead/destroyed pawns |
| `Source/Game/PolicyModels.cs` | Per-pawn policy records including `PawnSafeZoneMemory` `{ mapUniqueId, hadArea, areaId, areaUniqueId, areaLabel, threatSeen }`, `PawnSafeZoneList` `{ mapUniqueId, names, enabledOverride }`, `SafeZoneMapOverride` `{ mapUniqueId, names, enabledDefault }`, and normalizers `NormalizeSafeZoneMemories`/`NormalizeSafeZoneMapLists`/`NormalizeSafeZoneMapOverrides` |
| `Source/Game/PawnWorkOrder.cs` | Per-pawn save record (policy schema 10): shared normal-zone fields `hasSharedNormalZone`/`sharedNormalZoneUnrestricted`/`sharedNormalZoneArea`, `zones[]` per-map overrides only, `safeZoneRestore`, `safeZoneMapLists`, `pendingWorkRestore`; schema 9 removed legacy pawn-wide `safeZoneMode`/`safeZoneKeys`/`safeZoneEnabledOverride` fields, and schema 10 adds additive `pendingWorkRestore` |
| `Source/Services/ZoneAssignmentService.cs` (+ `.Assign`/`.Resolve` partials, Round 50) | RimWorld zone adapter: live map areas only (Home + player allowed), filtering/merging/describe, create/rename/delete (`TryCreateZoneArea` via vanilla `AreaManager.TryMakeNewAllowed`, `DefaultAreaName` using localized vanilla `AreaDefaultLabel`, `RenameArea`/`DeleteAreaSafe`; `DeleteAreaSafe` neutralizes `safeZoneRestore` for the deleted area), live color (`SetAreaColor`/`ToColorHex`), `ResolveEntryArea`, `ResolveSafeZoneArea`, `ResolveRememberedArea`, `SafeZoneCandidates(presentNames)` aggregating all loaded maps, binding resolution (`ResolveArea(map, binding)`), assign/bulk apply (`IsUsablePawn`/`MatchesAreaIdentity` shared helpers), `ToggleNormalZoneLink`/`IsNormalZoneLinked` (normal-zone writes go through the private `SetSharedNormalZone`/`SetNormalZoneOverride`; the dead `AssignSharedNormalZone`/`AssignNormalZoneOverride` wrappers were removed in Round 50), `ResolveEffectiveNormalZone`/`ResolveEffectiveNormalArea`/`ApplyEffectiveNormalZone`/`RefreshEffectiveNormalZones`, `ResetNormalZoneOverrides`/`ResetNormalZoneOverrideForMap`/`ClearNormalZoneOverride`, `ApplyPawnZoneClipboard`, usages/labels, expand/reduce designator activation and `Invert` |
| `Source/Services/SafeZoneService.cs` (+ `.Resolution`/`.Lifecycle` partials, Round 50) | Safe-zone assigner adapter: triggers (incl. `Calm = 8`, `Draft`/`Undraft`), threat snapshots (live hostile/manhunter pawns only, cache, TTL, explicit rebuild), per-area content stats and scoring, `ShouldApply`/`ApplySafeZone`, eligibility, calm restore/memory pruning, gating (`HasAnyEnabledSource`, `HasAnyMapOverrides`, `HasAnyPawnOverrides`, `HasPawnOverridesOnMap`, `PawnHasOverrides`), resets (`ResetAllOverrides`/`ResetEverything`, `ResetAllPawnOverrides`, `ResetAllMapOverrides`, `ResetAllPawnOverridesOnMap`, `ResetPawnOverridesOnMap`, `ResetPawnOverrides`), draft restore/undraft reactivation, `AbysmalOrderedWorkLogCategory.SafeZone` logging with diagnostics/summary, 250-tick tick; `ResolveSourceMap`/`ResolveSourceMapUniqueId` removed |
| `Source/Services/SafeZoneApi.cs` | Public API: `Evaluate`, `ApplySafeZone`, `EffectiveKeys`, `RegisterRule`/`RegisterEvaluator`, `UnregisterRule`, `ClearRules`, `SafeZoneChanged` event, rule context extras (`Comfort`/`Food`/`EnemyInside`/`AreaSize`/`BuildingCount`/`ItemCount`/`FoodCount`/`BedCount`), `Restored` event arg; `ResolveSourceMap` removed; `ResolveSourceMapUniqueId` legacy -1 shim only |
| `Source/UI/Layout/UiPresetDialog.cs` | Shared preset/picker layout (`PresetDialogMetrics.SideBySideWidths` in R49; `UiMiniCheck` removed in R48; `DrawMessage` is the shared message row since Round 50, also used by the scope picker's `TwoPhaseLabel`/`ResetTooltip` helpers) |
| `Source/UI/Layout/WorkPanelLayout.cs` | `ZoneManagerMetrics`/`ZoneManagerRects` (R48 removed `MapRowCheckSize`/`MapRowCheckX`/`MapRowCheckRect`; Round 50 added the shared `RowSwatchRect(row, size)`; `ZoneUiText` holds the shared zone map/safe-zone labels and tooltips; `DetailsMapButtonWidth`, `MapRowFollowWidth`/`MapRowMapButtonWidth` no longer reserve a check; no warning slot, `SafeZoneHeaderSlots` `Title`/`ScopeControl`/`Add`/`Switch`; B3 adds `DetailsZoneActionButtonWidth`/`DetailsZoneActionGap`/`DetailsZoneRowWidths` and B3 follow-up adds `WorkControlZoneColumnMetrics.TopBarZoneControlsLayout` (direct Work Control top-bar Zones button + zone-column toggle) with a zones-visible gate; T2 adds `SafeZoneSectionHeightFor(entryCount, safeZoneVisible)`, `ZoneManagerMetrics.ZoneListBottom` for the compact no-gap hidden layout, and `ScheduleTabMetrics.ZoneSystemVisible`/`MinContentHeightFor(focusVisible, zonesVisible)`/`ZoneModuleHeight(contentHeight, focusVisible, zonesVisible)`), `WorkControlZoneColumnMetrics`, `ScheduleTabMetrics`, `WorkPanelMetrics` |
| `Languages/<locale>/Keyed/AbysmalOrderedWork.ScheduleFocus.xml` | UI strings |

## Storage

- Zone bindings: per-pawn `PawnWorkOrder.zones` holds per-map normal-zone overrides only (unlinked maps, explicit Unrestricted included; additive `zoneKey`, map id 0 valid); the linked default is the pawn's shared normal-zone assignment (`hasSharedNormalZone`, `sharedNormalZoneUnrestricted`, `sharedNormalZoneArea`; policy schema 10). Live zone identity is the map's RimWorld areas (no new global zone definition files; the old `Config/AbysmalOrderedWork/zones/*.json` files are no longer read or written since Round 50 deleted `ZoneDefinitionStore`).
- Safe zones (Round 48): `AbysmalOrderedWorkGameComponent` stores one shared config independent of any map (`safeZoneNames` max 5 normalized, default `[Home]` on null, explicit empty preserved; `safeZoneDefaultEnabled` default Off, no ModSettings seeding; R48 removed initialization flags and retired source-map fields) and optional per-map override blocks (`safeZoneMapOverrides`, `SafeZoneMapOverride { mapUniqueId, names, enabledDefault }`). Maps are linked by default and use the shared config; unlinking copies shared list + enabled default into the map block. The zones/safe-zone module **no longer accepts legacy saves**: legacy `safe-zones.json` and migrations are not read. The remaining legacy follow-up audit items outside this module were resolved in Round 51.
- Per-pawn overrides: `PawnWorkOrder.safeZoneMapLists` (`PawnSafeZoneList { mapUniqueId, names, enabledOverride }`, presence = Own) and remembered previous area `safeZoneRestore` (one `PawnSafeZoneMemory` per map). Policy schema is 10 (`PawnWorkOrder.CurrentPolicySchemaVersion`; schema 9 removed legacy pawn-wide fields; schema 10 adds additive `pendingWorkRestore`). The Details `Clipboard` is session-only (`PawnZoneClipboard`) and never persisted; the Details Zone module uses switch rows for normal-zone and safe-zone per-map overrides, with whole-pawn `Reset overrides` + `Clipboard` directly visible. The Work Control quick zone column toggle is the scribed mod setting `workControlZoneColumn` (default true; older configs migrate to on; explicit off preserved).
- Schedule clipboard: the Details Schedule hours `Clipboard` is session-only (`ScheduleClipboard`) and never persisted; it stores only sanitized `TimeAssignmentDef` defNames plus the source label, and the replace action writes the complete 24-hour vanilla timetable live through `ScheduleAdapter.SetHour` without changing Focus overrides, presets, zones or WorkType priorities.
- Schedule presets: one JSON file per preset under `Config/AbysmalOrderedWork/schedules` (schema 2, legacy schema 1 accepted with normalization); the global library is read only by migration or explicit `SchedulePresetStore` library/transfer methods, while in-game reads/writes use the save-local `saveScheduleConfig` block. Unknown `TimeAssignmentDef` defNames are preserved through normalize/load/save/export/import; missing defs warn on transfer and resolve again when the mod returns.
- Focus presets: one JSON file per preset under `Config/AbysmalOrderedWork/focus` (schema 1); the global library is read only by migration or explicit `WorkFocusPresetStore` library/transfer methods, while in-game reads/writes use the save-local `saveFocusConfig` block. Unknown `WorkTypeDef` defNames are preserved through normalize/load/save/export/import; missing defs warn on transfer and resolve again when the mod returns.
- Save path: temp file, then `File.Replace`; existing files get `.bak`.
- Schema and normalization run on load and save.
- `focusPriorityColumns` lives in the mod settings (Scribe key `focusPriorityColumns`); loading clamps it to 1..8.
- `focusPlanningEnabled` lives in the mod settings (Scribe key `focusPlanningEnabled`, default true, backwards compatible); existing setting keys/defaults and stored focus plans are unchanged.
- Presets contain no pawn, map, colony or timetable data.
- Per-pawn focus lives in the save; it is not duplicated in JSON.

## Related documents

- `docs/explanation/schedule-focus.md` — rationale and boundaries.
- `docs/how-to/schedule-focus.md` — user workflow.
- `docs/reference/ui-layout-rules.md` — layout constraints.

## Global configuration snapshot (Batch 6 + R6.3)

Named global config snapshots (`<validated name>.owconfig.json`) live directly in the fixed `Config/AbysmalOrderedWork` folder with `global-config` prefilled by default (the legacy `Config/AbysmalOrderedWork/global-config.owconfig.json` stays compatible without migration and other names coexist). Each snapshot captures the fixed global `schedules` and `focus` preset libraries and all Scheduler/Focus settings (`autoImportSchedulerMode`/`List`, `autoImportFocusMode`/`List`, `focusPlanningEnabled`, `focusPriorityColumns`). Export validates the name and confirms overwrite of an existing snapshot without touching other configs or live state; import lists all found snapshots with name + date only and a minimal Invalid marker (R7.1), alerts and logs then aborts on an invalid/unreadable selection, otherwise validates strictly, backs up current global config under `Config/AbysmalOrderedWork/backups/`, replaces only global libraries/settings after a blocking confirmation, preserves unknown `TimeAssignmentDef`/`WorkTypeDef` names with warnings, and never changes save-local schedule/focus presets or the active save.

> Migrated content: see the corresponding feature/operations doc; this reference is retained for lookup.
