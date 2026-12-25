---
title: edit-equipment-sets
owner: TBD
sources:
  - docs/how-to/edit-equipment-sets.md
verified: 9ba4402
status: stale
---

# How to edit and save equipment sets

Last reviewed: **2026-12-24** (config UI refinement R7.3 docs closeout + JSON structure review suite 485 (docs-only; R7.1–R7.2 status/counts reconciled, JSON persistence structure audited sound and consistent with no refactor needed and noted in `docs/reference/save-and-config.md`): config UI refinement R7.2 suite 485: WorkType clothing group title is `WorkTypes and clothing`, obsolete separate-list notice/spacing removed, row reserve aligns name, conditional clothing button and color swatch with clean gaps, and the clothing action row adds `Clear all WorkType tags` (disabled without assignments, two-phase 5-second/outside-click confirmation, clears only template assignments, global tags/saves untouched); config UI refinement R7.1 suite 483: global tag/schedule/focus managers and pickers show only name + date with no content preview/tooltips, global config snapshot lists show only name + date, and global Focus/Schedule editors drop bottom summary/context labels; config UI refinement R6.3 suite 479: named global config snapshots in the fixed `Config/OrderedWork` folder (`*.owconfig.json`, default/prefill `global-config` keeps legacy compatibility, shared validation, strict refreshed list with metadata/invalid diagnostics, overwrite-confirm named export, footer-free import picker and existing destructive confirmation); config UI refinement R6.2 suite 475: global Focus editor WorkType-name-only drag rows with right-click hour-only removal, 8-column stacked hour grid with existing WorkType palette colors for occupied hours, dedicated hour label row below the name and footer-free WorkType picker; global Schedule editor reuses `ScheduleBrush`/`UiPaintGesture`/`ScheduleVisuals` colors over an 8-column stacked 24-hour paint grid with brush picker and right-click reset; global pickers are footer-free single-click select-close with five-row visible sizing and standalone X dialogs drop Cancel while destructive confirmations keep it; config UI refinement R6.1 suite 471: safe active-game/map guard for apparel tooltips and metadata previews with localized fallback; selected-only auto-import lists and WorkType clothing tag buttons between swatch and name; config UI refinement R5 docs closeout: suite 468 counts/status reconciled, pending in-game runtime checklist in odd/tasks/config-ui-refinement.md L8; config UI refinement R4: global config warning validation recognizes profile-defined synthetic `OrderedWork_*` WorkTypes (real missing defs/mods still warn and stay preserved), profiles consolidation proposal pending user decision; suite 468; config UI refinement R3 part 2: Scheduler/Focus global preset managers/editors with strict global create/update/delete/replace-content backend, previews, Scheduler-tab entry sections and blocking target confirmations while the Tags manager stays in Equipment; suite 466; config UI refinement R3 part 1: explicit `Update global...` action on the equipment/scheduler/focus save/export dialogs with refreshed strict global target picker, target-naming blocking confirmation, `replaceGlobalId` backend path preserving target Name/Id, no local save, invalid-file alert/log abort, adaptive action-button widths and EN/ES/ES-LatAm parity; suite 463; Batch 6 adds full global config export/import at `Config/OrderedWork/global-config.owconfig.json`, including the global equipment library and never the save-local sets; suite 456; rounds 26 and 36: shared picker standard and Enter/Esc behavior in the set dialogs; measures-aesthetics T5/T6: colored quality line and tinted Quality preview button in metadata without a dot; suite 363; measures-aesthetics T4: set dialogs/pickers use shared 10-row large / 5-row compact sizing and clamp to screen; suite 370; T7: shared name validation, Save/Export/Save & Export and Load Import/Import & Replace over the fixed global library with conflict/replace modals and missing-def alerts; suite 421; Batch 3b: Config Mod global tag manager panel and library-mode editor/load/name flows over the fixed global library; suite 428).


1. Open `Work Control → Equipment`.
2. Open the equipment editor.
3. Select a cell to filter `Available`, or skip this step to work globally. Shift-click a cell to toggle it in a multi-cell selection.
4. Right-click a candidate under `Available` to add it to every covered cell.
5. In `Added`, left-click selects metadata; drag the grip `≡` to reorder local priority; double-click or right-click removes the footprint.
6. Use the top actions:
   - the set-name button opens the equipment-set list (`Dialog_EquipmentSetLoad`), which loads an existing set with click + `Load` or double-click; its footer offers `Import`, `Import & Replace` and the name + `New` row; `New` creates an empty set from zero, `Import` copies a readable global tag as a new local set with an optional name, and `Import & Replace` requires selecting a local target row first, then picks a global source and asks for destructive confirmation before replacing content only (target name/id preserved);
   - `New set...` creates an empty set from zero;
   - `Save` overwrites the current set by Id;
   - `Save As...` creates a renamed copy with a new Id (the name prompt validates duplicates inline).
7. Delete remains inside the load manager (inline confirmation bar). Deleting the current set clears the editor and shows Load/New actions.
8. If the editor has unsaved changes, closing/load/new asks (`Dialog_EquipmentUnsaved`):
   - `Save`
   - `Discard`
   - `Cancel`

Names are edited only in `New`, `Save As...` and `Import`. The current set name is read-only. `Dialog_EquipmentSetName` offers `Save`, `Export` and `Save & Export`: `Save` persists locally, `Export` writes the current in-memory normalized set immediately to the fixed global library (`Config/OrderedWork/EquipmentSets`) without touching the local store, and `Save & Export` saves locally first and only then exports. An export name conflict opens a modal confirmation to replace the existing global tag content keeping its global name/id or cancel; invalid/unreadable/failed exports show a temporary alert plus log and abort without local mutation. The explicit `Update global...` action opens a refreshed picker of existing global tags (strict: empty library shows the empty state; invalid/unreadable global files alert plus log and abort before opening with no mutation), then a blocking confirmation naming the chosen target; confirming replaces that global's content through `ExportTagToGlobal(..., replaceGlobalId: target.Id)`, preserving the target's global name/id and showing backend warnings without saving the local set. All save/import name fields share `UiNameField`/`SaveNameFieldRules` validation (`SaveNameRules` plus optional uniqueness): invalid or duplicate names show a red border, disable the action buttons and show a temporary error message. Import/Replace validations abort invalid/unreadable global files with a temporary alert plus log and no state change; missing-def warnings from the backend are shown after import/replace.

The load list, global source picker (`Dialog_EquipmentGlobalTagPicker`, refreshed from the fixed global library on open), name prompt, import name prompt, assign picker (`Dialog_EquipmentSetPicker`: searchable list with `New set`, double-click or `Assign`) and unsaved prompt share `UiPresetDialog`: title on the plain window background (close X unobstructed), click to select, double-click to activate, Enter confirms the primary action (load manager: loads the selected set, or opens the bottom name row as `New` when nothing is selected; name prompt: `Save`; picker: `Assign`; unsaved prompt: `Save`), Esc closes the dialog, Up/Down moves the list selection, right-aligned action buttons, ellipsis + tooltip and inline empty-state messages. Both list pickers use the shared picker standard (round 36): draggable, non-resizable, width from the row content, height content-capped to 10 rows large / 5 compact based on usable screen height plus title/search/footer with scroll beyond and screen clamping, no default selection (`selectedIndex = -1`, hover/keyboard only) and `UiPresetDialog.DrawPickerRow` rows.

Equipment sets are stored save-locally during play; the global library under `Config/OrderedWork/EquipmentSets` is the source/export folder, and pre-import backups go to `Config/OrderedWork/backups/import-<yyyyMMddHHmmss>.owcfg.json`. Only the current schema version (3) is accepted; older schema files are rejected and legacy `ClothingPresets` are not read. Replace, global-replace and update-global confirmation modals block background input; invalid `Import & Replace` without a selected local target row is disabled with a clear hint.

## Global tag library manager

Config Mod → Equipment → `Global tag library` (`equipment-global-tags`) has a clearly labeled info line and `Open global tag manager` button opening `Dialog_GlobalEquipmentTagManager`. It works outside or during a game and edits only the fixed global library; it never changes the active save until you explicitly import a tag or apply the WorkType template. The manager refreshes the global list on open and after operations; invalid/malformed global files are reported with a temporary alert plus log and skipped. The equivalent Scheduler and Focus global managers live in Config Mod → Scheduler → Global schedule presets / Global focus presets and follow the same fixed-global-only, name + date rows only (R7.1, no content preview), blocking-confirmation, missing-def-warning and no-save-mutation contract (R3 part 2). R6.2 removes footer Cancel/Select behavior from global source pickers (`Dialog_EquipmentGlobalTagPicker`, `Dialog_FocusGlobalPresetPicker`, `Dialog_ScheduleGlobalPresetPicker`): single click or Enter chooses and closes, Esc/X closes unchanged, and the global picker sizing shows at least five rows at normal screen height; standalone global editors/pickers with the integrated X no longer draw Cancel while destructive confirmations keep explicit Cancel. R7.1 adds modified dates to every global tag/schedule/focus manager and picker row and removes content previews/tooltips. R7.2 renames the WorkType tab clothing group to `WorkTypes and clothing`, removes the obsolete separate-list notice/spacing, keeps clean conditional row alignment, and adds `Clear all WorkType tags` beside `Apply to current save` (disabled without assignments; two-step 5-second/outside-click reset confirmation that clears only template assignments, never global tag files or save-local maps).

- `New` opens the equipment editor in library mode and starts the shared name prompt; `Edit` opens the selected global tag in the same library-mode editor. In library mode New/Save/Save As/Load/Delete and name uniqueness operate only on the fixed global library (`LoadLibraryAll`/`SaveLibrary`/`DeleteLibrary` or strict validated equivalents), never the save-local container or active save, while the cells/inventory/execution/missing-mod behavior is the same editor. The name prompt reuses the shared red-border/disabled/temporary-message validation and only offers Save.
- `Delete` opens a blocking confirmation naming the tag and deletes it from the global library only; local copies in the active save are untouched.
- `Replace content` requires a selected global target, picks a global source tag, then opens a blocking confirmation naming the target and source. The normalized source content replaces the target's content while keeping the target global name and id; missing-def warnings are shown and the list refreshes. Invalid/unreadable/malformed global files show a temporary alert plus log and abort with no mutation or list refresh.
- `Edit`'s load button opens the library-mode tag list (`Dialog_EquipmentSetLoad`), which lists valid global tags with the same alert/log diagnostics, loads strictly, creates new global tags, and deletes global tags only; its info text states the global-library-only behavior. Normal in-game Save/Load dialogs keep their save-local behavior and Import/Import & Replace actions unchanged.

## Unsaved prompt

Closing or loading while dirty opens a modal window (`Dialog_EquipmentUnsaved`, Save / Discard / Cancel; Enter saves, Esc cancels). The editor stays visible behind it, but the modal blocks background input.

## Inventory (cells)

- Inventory is a grid of dynamic group cells (one per group, created on demand) plus a `+` cell; there is no separate Primary/Weapon module. The hand weapon is a group with `EquipInHand`.
- Click `+` to create a new inventory group and open its Local view. Click a group cell to select it and open its Local view (alternatives with priority drag, add via Available, remove, count); clicking the selected group collapses back to Global only while Added is already on Local (`EquipmentInventoryLocalNavigation.ShouldCollapseSelection`), and double-click still toggles primary. Adding an alternative to the selected inventory group or creating a group opens Local automatically.
- The `+` add tile draws a centered, larger `+` glyph than the card labels (tooltip `Create a new inventory group.`).
- Card content (the left priority/alternative label and the right group count) sits inside a 6px inner padding, so the hover/selected border never covers it. The `−` / `+` steppers use the same padding at the bottom corners.
- Empty groups follow the pawn Required rules (`EquipmentSetEditing.IsEmptyInventoryGroup` / `RemoveEmptyInventoryGroups`): an inventory group is deleted automatically when it is deselected or emptied (including emptying the count to 0). The empty group just created by `+` stays alive while it is the selected draft; clicking `+` again keeps that draft instead of stacking empty groups. Non-empty groups are never removed.
- Count `+` / `-` live in the Added Global row (normal x1, Shift x10, Ctrl x100, Ctrl+Shift x1000); Global rows (apparel cells and inventory groups) use the sublabel `#N · AN · location`, where `AN` is the alternatives indicator (for example `A2`), the location is `body part · layer` for Clothes or `Inventory` for groups, quantities stay only in the counter, and the counter has a 999+ display cap.
- The per-group count is shown again in the Added Global rows and in the Local group header, where it sits between `−` and `+`. Both use the same shared counter as the inventory cards (same step modifiers, `999+` display cap, step and count tooltips).
- Drag destinations in the Added Global/Local lists and in the inventory cells use the shared destination preview: `Show apparel drag slot body` (`OrderedWorkSettings.equipmentApparelDragGap`, default on) opens a real phantom-slot gap at the drop position and lifts the dragged source row/card out of the list; off draws the insertion line only and keeps the source visible. Both axes are supported. The floating drag card mirrors the real row/card content through the preview hook (icon, label, live `#N`, state) and carries ~10% extra width (`UiDragCardLayout.ExtraSpaceFactor`); the Added Global inventory ghost shows the sublabel `#N · AN · location` with the original `#N` (no live change while dragging), the alternatives indicator and `Inventory`, and no quantity, with clean labels and no overlaps.
- Double-click a group cell to make it primary (hand): border state gold `PrimaryState`, no icon; double-click it again to clear. Setting another primary clears the previous one. Non-hand-homogeneous groups show an alert.
- Right-click a group cell: eligible groups show a float menu (Make/Remove primary, Delete); non-eligible groups go straight to delete confirmation. Delete always asks confirmation.
- Drag a cell to reorder the shared `ExecutionOrder`; cells render in that order.
- Addable category filters apply in inventory context (Primary / Clothes-Equipment / Others); the hand group filters to Primary only.

## Added scopes

- `Global` is a list of every execution entry (apparel cells and inventory groups) in dressing order, with `#N`; both apparel-cell and inventory rows show the sublabel `#N · AN · location` (`AN` = alternatives indicator, quantity only in the counter); inventory groups appear as normal rows (no add list there; adding belongs to the Inventory module).
- `Local` lists the selected cell or inventory group alternatives; adding an inventory alternative or creating a group opens it automatically.
- The search field filters the active scope.
- A single global click selects the cell; double-click switches to local.
- Right-click a global row to remove that cell completely and matching apparel from the other cells, after confirmation.
- Use `Group` to keep cells with the same primary apparel together.
- Drag a global row to change the dressing order.

## Editor layout

The upper work area is split into three columns:

```text
Cells (top) + Inventory (bottom) | Added (Global/Local) | Available
```

Metadata stays below them. The tabs are the six vanilla apparel layers plus `Other` for modded layers; rows are body-part groups. Editor cards and rows carry their state color on the full card/row border (hover 3px > selected 2px green > state 1px, `UiBorder` precedence); there is no left state strip.

## General and cell modes

- With no cell selected, `Available` shows all allowed apparel.
- Select a cell to filter candidates to that exact cell.
- Hovering a candidate outlines its footprint.
- Empty target cells show the candidate icon at 50%; occupied cells only get the outline.

## Global configuration backup (Batch 6 + R6.3)

Mod Settings → **Advanced → Global configuration** exports/imports the whole global configuration (settings, profiles and global equipment/schedule/focus/work libraries) as named snapshots `<validated name>.owconfig.json` in the fixed folder `Config/OrderedWork` (`global-config` is prefilled by default so the legacy `global-config.owconfig.json` stays compatible without migration; other names coexist). Export validates the name with the shared widget, lists existing snapshots, asks for blocking overwrite confirmation naming the target and keeps the overwritten target's `.bak` without touching other configs or live state; import opens a refreshed footer-free picker listing all found snapshots with name + date only (R7.1, minimal Invalid marker) (invalid/unreadable selection alerts + logs and aborts with no change), then a valid snapshot continues to the destructive confirmation, backs up current global config under `Config/OrderedWork/backups/`, replaces global state all-or-nothing and never changes the current save's local equipment sets or WorkType assignments.

## Metadata

Apparel tooltips and metadata previews guard `ThingMaker` behind an active game and current map (`EquipmentThingSafety`): with no loaded game map the Config Mod tag editor tooltip shows a safe localized stats-unavailable line instead of crashing (`ThingIDMaker.GiveIDTo`), while in-game armor/insulation stats and preview info cards stay unchanged.

- Clear the cell selection to see all allowed apparel in `Available`.
- Select an added alternative to show its detail.
- `Summary` lists the active set's body-part/layer coverage and armor values.
- `Detail` shows material, default quality, and the vanilla stats report. The quality value line uses the shared quality palette color and the Quality preview button is tinted with the matching preview quality color (default palette: muted gray Awful, brown Poor, light Normal, green Good, blue Excellent, purple Masterwork, gold Legendary; slots >= 7 use deterministic golden-angle defaults); optional `qualityColors` overrides are edited in Config Mod → Equipment → `Quality colors` and apply live.
- `Info card` opens `Dialog_InfoCard` for the selected item.
- The editor uses default material/quality; the pawn Equipment tab will use actual values.
