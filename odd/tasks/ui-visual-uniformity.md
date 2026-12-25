# UI visual uniformity pass

## Status

Complete — implemented and user-confirmed at runtime (2026-12-24; no issues observed).
Audited 2026-12-24 (suite 510, build/localization clean): implementation complete and user-confirmed at runtime; historical notes preserved.

## Specs

S1. Standard border: normal = `Widgets.DrawBox(rect, 1)` on full rect; selected = `Widgets.DrawBox(rect, 2)` on full rect; forced/lock = `Widgets.DrawBox(rect, 2)` red on full rect.

S2. Hover = `Widgets.DrawHighlight(rect)` on full rect (RimWorld standard). No extra border on hover.

S3. Content inset = `UiSpacing.RowPadding` (6f) inside the rect. Borders never use inset (`UiInset.All(rect, 2)` removed for borders).

S4. No outset (`ExpandedBy`) for borders — avoids overlap with neighbors.

S5. Border thickness only 1px (normal) or 2px (selected/hover/forced). No intermediate values.

S6. Apply to all modules: WorkPanel (work types, givers, metadata), Equipment cells, Inventory cards, Weapons, Summary, Work Control rows, Anchor config, filter dropdowns.

## Tasks

T1. Document standard (this file). Route: inline.
T2. Define helper in UiCard or UiColors: `DrawBorder(rect, selected, forced)` and `DrawHover(rect)`.
T3. Migrate WorkPanel (work types, givers, metadata).
T4. Migrate Equipment (cells, inventory, weapons, summary, sets).
T5. Migrate Work Control (rows, palette).
T6. Migrate remaining (anchor, presets, dialogs).
T7. Verify visual parity in-game; commit per batch.

## Log

L1. User noted inconsistent hover/selected/border across modules (some inset, some outset, some full rect). Proposed unified standard.

## Round 15 — modular batches (borders, passion colors, exact drag ghost, config layout)

S1 (Batch A — Work Control + Palette + drag ghost) — done (`fb166f0`):
- Work Control: remove double-click remove (keep right-click only); update hints/tooltips.
- Remove the left "lenguita"/accent strip on Work Control cards; it becomes the full card border colored by the worktype's skill passion/level for the shown pawn. Respect existing UiBorder precedence (hover 3px > selected 2px green > state border).
- Palette cards gain the same border + passion/skill color system, reacting to the selected pawn (passion/skill of that colonist); with no pawn selected the border stays visible neutral default.
  - Done: `WorkTypeColorRules.CardStyle` uses `UiColors.BorderDefault` when no single pawn is selected; `WorkTypePaletteView` draws the chip border through `UiBorder`.
- Color scale must be data-driven (not hardcoded thresholds): worst = black/near-black, best = yellow/gold (`UiColors.PrimaryState` family), interpolating through dark red/orange; adapts when skill/passion caps or ranges change (min/max level settings), works for both palette and assigned cards and both passion numbers.
- Drag ghost fidelity: floating drag card should mirror the real card content (same appearance/internal elements as the element being dragged) via a flexible preview hook (e.g. a draw-content delegate/recipe in UiDragGhost.DrawFloating). Work Control shows the resulting lane card content (name/skill/passion/incapable) as preview; editor/pawn show their real row/card content (icon, name, count, priority/state).
  - Done: `DrawFloating(..., Action<Rect>? preview)` plus `UiCardPreview.Draw`; Work Control/palette pass `WorkControlRows.DrawCardSurface`, editor/assigned-set/inventory use `UiCardPreview`, pawn lists re-run their real row/card drawers. Body-mode drags lift the dragged source (`UiDragGap.Hidden`/`VisibleIndex`/`VisibleGapIndex`/`SlotCount`) across editor Added Global/Local, inventory, pawn Required/local and assigned sets; Work Control lifts in body mode and keeps the source in line mode.

S2 (Batch B — Editor tag) — done (`c855047`):
- Remove the left "lenguita"/accent strip in the editor tag/local rows; the full card border takes over its state color with the established hover (3px) / selected (2px green) / state precedence. Done: `DrawStateStrip`/`DrawCellStateStrip` removed from editor Added Global/Local, Inventory, Rows and candidate rows; state colors pass into `UiCard`/`UiCardPreview`/`UiBorder`.

S3 (Batch C — mod config UI) — done (`2f97a2a`):
- Reorganize mod settings options into clearer, comfortable groups; keep sections expanded by default; reduce error-prone/repeated layout; list what changed.
  - Done: `OrderedWorkMod.DrawSettingsSection` (collapsible header over `UiCollapsibleSection`, starts expanded, remembers only collapsed keys) and `DrawSettingsSlider` (one `UiSpacing.ControlHeight` integer row). General tab: General / Work Control / Equipment system / Profiles / Diagnostics / Danger zone; Rules tab: Work types and order / Recommendation pins / Recommendation passion weights / Split / Merge / Order. New header keys `OrderedWork.Config.General.GeneralSection` (`General`) and `OrderedWork.Config.General.WorkControlSection` (`Work Control`). Dead `EquipmentUiMetrics.StateStrip*` metrics removed.

### Round 15 log

- Spec routing commit: `cf39bdc` (`docs: round 15 modular batches`).
- Batch A implementation: `fb166f0` (`feat(ui): passion-colored borders, exact drag previews, right-click-only remove, lifted drag source (batch A)`); suite 155 tests (`WorkTypeTint` scale, drag lift helpers, right-click-only remove).
- Batch B implementation: `c855047` (`refactor(ui): remove editor tag left state strip; state color moves to card border (batch B)`).
- Batch C implementation: `2f97a2a` (`feat(ui): group mod settings sections expanded by default; remove dead strip metrics (batch C)`).
- Docs synced: `docs/reference/work-control.md`, `docs/how-to/use-work-control.md`, `docs/explanation/equipment-drag-model.md`, `docs/explanation/equipment-technical-debt.md`, `docs/reference/equipment-settings.md`, `docs/reference/ui-gadgets.md`, `docs/how-to/configure-work-rules.md`, `docs/how-to/edit-equipment-sets.md`, `docs/how-to/use-pawn-equipment-tab.md`, `docs/reference/equipment-assignments.md`, `docs/reference/equipment-metadata-panel.md`, `CHANGELOG.md`, `STATUS.md`, `README.md` (test count 155).
- Open: in-game visual verification of border tints, lifted drag source and settings sections.

## Round 16

S1 (tint overcap): when a skill exceeds the reference cap (vanilla 20, or SkillRecord.MaxLevel when lower), keep the black->gold gradient up to it and use a NEW distinct "beyond cap" color for levels above it so reaching 20 isn't "bad" and overcap is meaningful; data-driven, tests.
S2 (stuck drag ghost): releasing the mouse outside the panel/list leaves the floating drag preview stuck following the mouse until a click (editor lists, Work Control palette drop etc.). Fix centrally in the drag state/helpers: detect mouse button release (Input.GetMouseButton(0)) outside MouseUp events and cancel/clear the drag + preview + related hover/ghost state; keep leaving/re-entering while holding working.
S3 (editor ghost stale content): editor tag drag ghost does not update its content during drag (fields update only on release) unlike Work Control which rebuilds card content live; make editor/pawn previews rebuild from live state each frame (same source as the real row/card) so counts/state/color reflect changes; report remaining limitations.
S4: include Work Panel and Scheduler in the drag standardization (WorkPanel highlight + priority/rules reorder panels + Split/Merge + Scheduler brush where applicable) with the shared drag model, body gap/line setting, lifted source and exact previews.

### Round 16 status

- S1 done (`70c1063`): `WorkTypeTint.ReferenceCap` = `min(20, SkillRecord.MaxLevel)`, `IsOvercap`, `WorkTypeTint.Overcap` = `UiColors.Overcap` `(0.45, 0.88, 1.0)`; level 20 stays in the gradient, above the cap returns the cyan overcap color. Tests: `TestTintScaleOvercapColor`, `TestTintReferenceCap`.
- S2 done (`70c1063`): `UiDragRelease.ShouldCancel` + `UiDragState.CancelIfReleased`/`CancelIfReleased(int button)` poll `Input.GetMouseButton` on the Repaint pass; wired into editor lists/inventory (`PollEditorDragReleased`), pawn lists, assigned sets, Work Control card/palette (`PollReleasedDrags`), `UiDragList`, Split/Merge and the scheduler brush. Test: `TestDragReleasePoll`.
- S3 done (`70c1063`): editor/pawn previews resolve live state by key each frame (counts, priority, order, state color, assigned-set tag state). Remaining limitations: `UiDragList` and the settings reorder coordinator resolve source/preview by list index; WorkPanel, settings reorder and Split/Merge floating previews are label-only rows; editor/pawn/`UiDragList`/settings/Split-Merge previews are drawn only while the drag has an active destination (`drag.Active`), while Work Control keeps its held card visible for the whole drag.
- S4 done (`9b4ce34`, `762d049`): WorkPanel rows via `UiDragList` (`DrawRowDragHighlight` removed), settings reorder panels via the shared coordinator (`HandleReorderDrag`/`DrawReorderRow` removed), Split/Merge via `UiDragState` + `SplitMergeDragRules`, scheduler brush via `UiDragState`/`UiDragPaintGesture` (no gap: painting edits cells in place). Only the Work Control resize grip (a handle) remains; scrollbars excluded by design.
- Suite: 168 tests. Docs synced in the round 16 documentation pass (no commit by the writer).

## Round 17 — Work Panel (Work tab) interaction details + editor Global ghost fix

S1. Work Panel work list: add hover and selected/pin state. Specialized stats metadata follows hover until a worktype is pinned/selected; pressing the selected worktype again deselects; right-click removes the work from the assigned list (if removing the selected one, deselect it; removing a non-selected one leaves selection untouched); adding a work selects it; drag keeps body ghost + floating preview; add a deselect button next to the specialized stats name; verify padding/margins inside the panel; truncated text gets "..." or tooltip.
S2. Add-work dropdown: consistent colors, adjusted size, hover border only (no fill), passion icon instead of passion text, worktype tooltip.
S3. Givers list: hover only (no selected state).
S4. Editor tag Global drag ghost still shows stale content (does not update live during drag); fix so it mirrors live state like Local.

### Round 17 status

- S1 done (`d51fb7e`): `WorkEditorState` owns selection/pin and hover (`MetadataWorkTypeName` follows hover until pinned); work rows draw a hover border and selected state, clicking the selected row deselects, right-click removes it (non-selected removal keeps the selection, selected removal deselects), adding selects, and rows keep `UiDragList` body gap + floating preview. `Pin`/`Unpin` and `Deselect` sit beside the `Specialized stats` title; padding uses `UiSpacing` and long titles/rows are ellipsized with tooltips.
- S2 done (`d51fb7e`): `WorkPanelAddTypeWindow` (panel colors, compact size capped at 10 rows, hover border only, passion icon, WorkType tooltip).
- S3 done (`d51fb7e`): giver rows are hover-only.
- S4 done (`d51fb7e`): editor Added Global row and drag ghost resolve live by key (`EquipmentGlobalPreviewResolution.Resolve`/`OrderOf`), and the ghost mirrors the group alternative badge/count and cell badges.
- Suite: 168 tests. Docs synced in the round 17 documentation pass (no commit by the writer). Open: in-game visual verification of the Work Panel hover/pin states, stats header buttons and add-worktype dropdown.

### Round 17 log

- Implementation: `d51fb7e` (`feat(ui): Work Panel hover/pin selection, stats metadata, add popup styling, givers hover; live Global drag ghost`).
- Tests: 6 new tests (`TestWorkEditorSelectionToggle`, `TestWorkEditorHoverFollow`, `TestWorkEditorPinToggle`, `TestWorkEditorRemoveSemantics`, `TestWorkEditorAddSelects`, `TestEquipmentGlobalPreviewResolution`); suite 168.
- Keys: `OrderedWork.Stats.Pin`/`Unpin`/`PinTip`/`UnpinTip`/`Deselect`/`DeselectTip`.
- Docs synced: `docs/reference/work-panel.md` (new), `docs/README.md`, `docs/reference/work-control.md`, `docs/how-to/use-work-control.md`, `docs/reference/ui-layout-rules.md`, `docs/explanation/equipment-drag-model.md`, `CHANGELOG.md`, `STATUS.md`, `README.md` (168/168), `odd/tasks/ui-visual-uniformity.md`.

## Round 18 (Work Panel fixes + Editor Global inventory rows/ghost)

S1. Work Panel stats actions: Deselect and Pin/Unpin are the same — remove Pin/Unpin entirely; keep only a Deselect button whose only job is deselecting the selected worktype.
S2. Specialized stats must follow hover (and giver hover when expanded), and stay fixed when a worktype is selected. Currently hover tracking does not work.
S3. Assigned worktype list labels: add internal padding and vertical centering; with hover/selected the text sticks to the bottom. Audit pixel sizes and use standard multiples of 4; check other surfaces with similar hover/selected text misposition or badly fixed sizes.
S4. Add-worktype dropdown: remove the title and remove the panel background fill (keep hover); a small popup with big-panel background clashes visually. Rows hover-only clean.
S5. Editor Added Global inventory rows:
- Remove the "AN" (priority/alternatives badge) from the row.
- Replace "Units" in the sublabel "#N · units · location" with AN (alternatives count): sublabel becomes #N · AN · location.
- Quantities live only in the middle counter between − and +; also remove the quantity value from the floating ghost (ghost only).
- Ghost: remove AN and Units; update priority #N live; fix overlapping labels and make ghost size match the real row better; give the ghost card ~10% extra width/space.
- Inventory Global rows should look like Clothes Global rows.

### Round 18 status

- S1 done (`f54ecf0`): `Pin`/`Unpin` removed (`WorkEditorState.TogglePin`/`IsPinned` deleted; `HasSelection` added); only `Deselect` remains beside `Specialized stats`, enabled while a WorkType is selected. Keys `OrderedWork.Stats.Pin`/`Unpin`/`PinTip`/`UnpinTip` removed from EN/ES/ES-LatAm.
- S2 done (`f54ecf0`): the work list publishes its hover target every frame (`state.SetHover(hoveredWorkType)` including `null`), hovering a giver row while the giver list is expanded keeps the stats on the selected work (`HoverSelectedGiver`), no auto-selection on open (`selectedWorkType = null`), and paste/preset clear the selection and hover (`Recom.` still selects the first recommended WorkType).
- S3 done (`f54ecf0`): work and giver rows use an 8px inset (`RowInset = UiSpacing.Small`) with labels centered over the full row height (`WorkPanel.RowSlice`/`DrawRowText`/`DrawCellText`); fixed sizes audited to multiples of 4 (handle/index 20, level 24, `Changed` 60, header buttons 64/72/76, `UiCard.Measure` floors 40/32).
- S4 done (`f54ecf0`): `WorkPanelAddTypeWindow` has no title header (`OrderedWork.Work.AddType` removed), no window background fill and no shadow (`doWindowBackground = false`, `drawShadow = false`); rows draw zebra plus hover border only.
- S5 done (`41ed57a`): the `AN` badge is removed from Added Global inventory rows (`AlternativeBadgeTip` removed) and the sublabel reads `#N · AN · location` (`EquipmentGlobalPreviewResolution.GroupSubLabel`); quantities live only in the `−`/`+` counter; the inventory ghost uses `GroupGhostSubLabel` (`#N · location`, live `#N`) with no AN or quantity overlay; the shared floating ghost gets +10% width (`UiDragCardLayout.ExtraSpaceFactor` 1.1 / `ExtraWidth`).
- Suite: 171 tests (`TestDragCardLayoutExtraSpace`, `TestEquipmentGlobalGroupSubLabel`; `TestDragCardLayoutWidth` updated; `TestWorkEditorPinToggle` replaced by `TestWorkEditorDeselect` and `TestWorkEditorGiverHover`).

### Round 18 log

- Implementation: `f54ecf0` (`feat(ui): Work Panel single Deselect, working hover stats, padded centered labels, borderless add popup`), `41ed57a` (`fix(ui): Global inventory rows use AN sublabel and no badge; cleaner live ghost, +10% ghost space`).
- Tests: suite 171 (`TestWorkEditorSelectionToggle`, `TestWorkEditorHoverFollow`, `TestWorkEditorDeselect`, `TestWorkEditorGiverHover`, `TestWorkEditorRemoveSemantics`, `TestWorkEditorAddSelects`, `TestEquipmentGlobalPreviewResolution`, `TestEquipmentGlobalGroupSubLabel`, `TestDragCardLayoutWidth`, `TestDragCardLayoutExtraSpace`).
- Keys: kept `OrderedWork.Stats.Deselect`/`DeselectTip`; removed `OrderedWork.Stats.Pin`/`Unpin`/`PinTip`/`UnpinTip`, `OrderedWork.Work.AddType` and `OrderedWork.Equipment.Editor.AlternativeBadgeTip`.
- Docs synced: `docs/reference/work-panel.md`, `docs/reference/work-control.md`, `docs/how-to/use-work-control.md`, `docs/reference/ui-gadgets.md`, `docs/reference/ui-layout-rules.md`, `docs/reference/equipment-assignments.md`, `docs/how-to/edit-equipment-sets.md`, `docs/explanation/equipment-drag-model.md`, `CHANGELOG.md`, `STATUS.md`, `README.md` (171/171), `odd/tasks/ui-visual-uniformity.md`.
- Open: in-game visual verification of the hover/selected row centering, the borderless add-worktype popup and the Global inventory ghost width/sublabel.

## Round 19 (Work Panel giver hover + add-worktype popup restore)

S1. Givers list must follow hover like the stats: visible/updated on hovered worktype while nothing is selected; keeps fixed on the selected worktype; hovering a giver row when a worktype is selected keeps stats on the selection.
S2. Add-worktype dropdown restore: bring back the shared panel background (same `PanelBody`/window background used by other panels) and the title; remove the extra per-row background that clashed with the zebra — keep only panel background + zebra; keep hover border, tooltip, passion icon, worktype + skill with skill level; place the skill passion icon NEXT TO the skill level text.

### Round 19 status

- S1 done (`046ea48`): `WorkEditorState.SetHover` takes `keepWhenEmpty`; the work list passes `Mouse.IsOver(layout.Givers)` so entering the giver column keeps the hovered WorkType while leaving clears it. The giver column reads `MetadataWorkType` (selection else hover), so giver rows show/update for the hovered work while nothing is selected and stay fixed on the selection; hovering a giver row keeps the selected stats (`HoverSelectedGiver`). `CurrentGiverDraft`/`CurrentGiverBaseline`, per-WorkType `Reset` and `CommitGivers` use the displayed work. Test: `TestWorkEditorGiversFollowHover`.
- S2 done (`046ea48`): `WorkPanelAddTypeWindow` restores `doWindowBackground = true`, `drawShadow = true`, the `UiColors.PanelBody` background and the title header (`OrderedWork.Work.AddType` re-added in EN/ES/ES-LatAm). Rows draw zebra over the panel background plus a hover border only (no extra per-row fill), keep the full WorkType tooltip, and place the passion icon beside the WorkType + skill level text through the pure `AddTypeRowLayout` helper. Test: `TestAddTypeRowLayout`.
- Suite: 173 tests (171 + 2 new).

### Round 19 log

- Implementation: `046ea48` (`fix(ui): giver list follows hover until selection; restore add-worktype panel background/title and move passion icon beside skill level`).
- Tests: 2 new tests (`TestWorkEditorGiversFollowHover`, `TestAddTypeRowLayout`); suite 173.
- Keys: restored `OrderedWork.Work.AddType` in EN/ES/ES-LatAm.
- Docs synced: `docs/reference/work-panel.md`, `docs/reference/work-control.md`, `docs/how-to/use-work-control.md`, `docs/reference/ui-layout-rules.md`, `CHANGELOG.md`, `STATUS.md`, `odd/tasks/ui-visual-uniformity.md`.
- Open: in-game visual verification of the giver list following hover, the restored add-worktype popup background/title and the passion icon beside the skill level.

## Round 20 (AN standardization, inventory ghost sublabel, local view open, Work tab giver button)

S1. Standardize the alternatives indicator as AN in Clothes/Editor tag Global rows like inventory: sublabel `#N · AN · location` (AN between position and location) for inventory AND clothing/cell global rows.
S2. Inventory ghost: restore the alternatives indicator as AN between position and location; ghost keeps the original (static) #N plus alternatives (AN) and cell/location name (`#N · AN · location`), cleaned without overlaps; #N not required to change live in ghost.
S3. Editor inventory: expanding/adding a new element to an inventory list (local rows) must open the Local view automatically (currently rows can expand without opening the local screen).
S4. Work tab Giver button: stays always functional even with nothing selected (not blocked), allowing switching between Giver and Specialized stats views (use selection-or-hover work when available).

### Round 20 status

- S1 done (`46b4337`): the alternatives indicator is `AN` between position and location for both inventory and Clothes/cell Global rows: `EquipmentGlobalPreviewResolution.CellSubLabel`/`GroupSubLabel` format `#N · AN · location` (`AlternativeBadgeText` produces `A{count}`; Clothes location is `body part · layer`, inventory location is `Inventory`) and quantities stay only in the counter. Test: `TestEquipmentGlobalGroupSubLabel`.
- S2 done (`46b4337`): the inventory Global drag ghost uses `GroupGhostSubLabel` (`#N · AN · location` with the original/static `#N`, the alternatives indicator and `Inventory`), shows no quantity and draws clean labels without overlaps; `GhostSubLabel` passes the alternatives badge text for the group.
- S3 done (`46b4337`): the pure click rule `EquipmentInventoryLocalNavigation.ShouldCollapseSelection` collapses a selected inventory group back to Global only when Added is already on Local; clicking the group from Global opens Local. `AssignInventory` switches Added to Local when adding an alternative to the selected group and a newly created group opens Local through `EnterInventoryContext`; `+` creation already opens Local. Double-click primary toggle and plain selection are unchanged. Test: `TestInventoryLocalNavigationRules`.
- S4 done (`46b4337`): `WorkEditorState.ToggleGivers` toggles the Givers column; the Work Panel header button is always enabled (the `selectedWorkType != null` gate was removed), expanding loads the giver draft for the selection-or-hover WorkType (`MetadataWorkType() ?? SelectedWorkType()`), and `OrderedWork.Work.GiversTip` reads `Show or hide the WorkGiver column for the selected or hovered WorkType.` in EN/ES/ES-LatAm. Test: `TestWorkEditorGiversToggleWithoutSelection`.
- Suite: 175 tests (173 + 2 new: `TestWorkEditorGiversToggleWithoutSelection`, `TestInventoryLocalNavigationRules`; `TestEquipmentGlobalGroupSubLabel` updated).

### Round 20 log

- Implementation: `46b4337` (`fix(ui): AN alternatives in clothes Global rows and inventory ghost, open Local on group add, always-enabled Givers toggle`).
- Tests: suite 175; 2 new tests (`TestWorkEditorGiversToggleWithoutSelection`, `TestInventoryLocalNavigationRules`) and `TestEquipmentGlobalGroupSubLabel` updated for `CellSubLabel`/`GroupGhostSubLabel`.
- Keys: `OrderedWork.Work.GiversTip` wording updated in EN/ES/ES-LatAm (no key added or removed).
- Docs synced: `docs/reference/work-panel.md`, `docs/reference/work-control.md`, `docs/how-to/use-work-control.md`, `docs/how-to/edit-equipment-sets.md`, `docs/reference/equipment-assignments.md`, `docs/explanation/equipment-drag-model.md`, `CHANGELOG.md`, `STATUS.md`, `odd/tasks/ui-visual-uniformity.md` (no commit by the writer).
- Open: in-game visual verification of the Clothes/inventory Global `AN` sublabels, the inventory Global ghost sublabel and overlaps, automatic Local opening on inventory add/expand, and the always-enabled Givers toggle with nothing selected.

## Round 23 — Work tab module titles/proportions + save/load placement

S1. Work Panel (Work tab): module titles in bold + descriptive tooltip each; review proportions; remove the redundant top title ("Work"/"Trabajo") that only takes space; relocate save/load buttons (currently detached and awkwardly placed) into their respective module panels with their own backgrounds (bounds respected); general reaccommodation to keep modules aligned.

### Round 23 status

- S1 done (`9077a1b`): the redundant top `Work`/`Trabajo` title band is removed (`WorkPanelRects.Header` deleted; content starts at the panel body). Each module draws through `UiPanel.Draw` with the standard background/padding: Work types, Givers/Specialized stats and Skills/Base stats; the `Cannot` sub-list no longer paints its own fill. Module titles are bold (`WorkPanel.DrawBoldRowText`) with descriptive tooltips (`WorkPanel.DrawModuleTitle`): `Work.TypesTip`, `Work.GiversTitleTip`, `Work.CannotTip`, `Skills.TitleTip`, `Stats.BaseTip`, `Stats.SpecializedTip`. `Load`/`Save` (64 px each) moved onto the Work types title row and `Clipboard` (96 px) into its action toolbar next to Recom./Givers/Add, all inside the module bounds through `WorkPanelMetrics.WorkTypesHeader(contentWidth)`/`WorkTypesHeaderSlots`; `WorkPanel.Actions` now exposes `OpenLoadWorkPreset`/`OpenSaveWorkPreset` with `Work.LoadTip`/`Work.SaveTip`.
- Pure layout rules in `WorkPanelMetrics` (`Source/UI/Layout/WorkPanelLayout.cs`): module padding/header metrics, column widths (left 0.32 clamp 320..420, middle 0.33 clamp 300..440, metadata min 260 and surplus), two-row Work types header (28 px title row + gap + 28 px toolbar), stacked heights 392/304/372, skills 58% clamp 160..440, expanded stats 30% clamp 96..180; skills rows also use the shared row slices/bar width.
- Keys: removed `OrderedWork.Work.Title`; added `OrderedWork.Work.TypesTip`, `GiversTitleTip`, `LoadTip`, `SaveTip`, `CannotTip`, `OrderedWork.Skills.TitleTip`, `OrderedWork.Stats.BaseTip`, `OrderedWork.Stats.SpecializedTip` (EN/ES/ES-LatAm).
- Tests: 3 new pure tests (`TestWorkPanelColumnLayout`, `TestWorkPanelWorkTypesHeader`, `TestWorkPanelSectionHeights`); suite 192/192. Earlier round 22 added `TestAddTypeWindowWidth` (suite 189).

### Round 23 log

- Implementation: `9077a1b` (`feat(ui): Work tab module headers/tooltips, remove redundant title, relocate save/load into module`).
- Docs synced: `docs/reference/work-panel.md`, `docs/reference/work-control.md`, `docs/how-to/use-work-control.md`, `docs/reference/ui-layout-rules.md`, `docs/reference/ui-gadgets.md`, `docs/explanation/equipment-drag-model.md`, `CHANGELOG.md`, `STATUS.md`, `README.md` (192/192), `odd/tasks/ui-visual-uniformity.md`.
- Open: in-game visual verification of the module frames, bold titles/tooltips and the relocated Load/Save/Clipboard controls.
