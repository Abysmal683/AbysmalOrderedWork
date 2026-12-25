# UI drag standardization — phase 2

## Status

Complete — implemented and user-confirmed at runtime (2026-12-24; no issues observed). T1–T7 implemented.
Audited 2026-12-24 (suite 510, build/localization clean): T1–T7 complete and user-confirmed at runtime; historical notes preserved.

## Order
1. **Standardize where Ui drag is already used** (consistency, no new abstraction):
   - WorkPanel: switch any residual highlight/drag styling to UiDragGhost/UiBorder; ensure drag uses UiDragState/UiDragList consistently.
   - Equipment Editor + Pawn workspace: unify all drag visual feedback to UiDragGhost (DrawFloating / DrawInsertion) and UiBorder; remove any leftover inline highlight/drag rects.
   - Verify no ad-hoc `DrawBox` borders on drag visuals.
2. **Then apply to autonomous drag models**:
   - Work Control (`WorkControlInteraction`, `WorkControlRows.Render`, `WorkTypePaletteView.DrawGhostSlot`): migrate to `UiDragState` + `UiDragGhost` (including a generalized phantom body/slot in UiDragGhost).
   - Verify drag/drop behavior preserved.

## Tasks
T1. Audit existing Ui drag usages (WorkPanel, Equipment Editor, Pawn workspace) for inconsistencies; list fixes.
T2. Apply consistency fixes (UiDragGhost/UiBorder) — behavior-preserving.
T3. Generalize phantom body in UiDragGhost (horizontal card slot).
T4. Migrate Work Control drag to UiDragState/UiDragGhost.
T5. verify.ps1 + sync DLL.

## Task status

- T1 done: audit listed under "Drag audit" below.
- T2 done (`9b4ce34`): Equipment Editor and pawn workspace drag visuals go through `UiDragGhost`/`UiBorder`; `WorkPanel.DrawRowDragHighlight` was removed and the WorkPanel rows use `UiDragList` gap/line, lifted source and exact preview.
- T3 done (`e970c36`): `UiDragGhost.DrawSlot` phantom card primitive.
- T4 done (`6120105`): Work Control lanes/cards and the palette use `UiDragState` with `slotIndex: true` and `UiDragGhost` (`DrawFloating`, `DrawDestination`, `DrawSlot`); the floating drag card is the shared 54x54 card.
- T5: `pwsh scripts/verify.ps1` and the DLL copy are not run by the 2026-12-16 documentation pass; in-game verification stays with the human/owner.
- T6 done (`003c91e`, `ea194aa`, `228818a`): axis-agnostic destination ghost (line or body), `UiDragMidpoint`/`UiDragGap` helpers, `equipmentApparelDragGap` wired into every destination ghost on both axes.
- T7 done (`b0321e2`): round 14 unified drag polish — shaped floating card with text inside (`UiDragCardLayout`, `preferredSize` for lane cards), Work Control right-click/double-click remove with no `×` button (`UiDragCardGesture`), Work Control-scoped `workControlDragSlotBody`, `UiDragLane` pure lane helpers, Shift horizontal scroll (`UiKeyBindings.HorizontalScroll`).

## Log
L1. User: first standardize where Ui drag is already used, then apply to autonomous drag models.

L2. T3 done (parent): UiDragGhost.DrawSlot(Rect, fill?, state?) phantom card for horizontal slots; existing DrawFloating/DrawInsertion untouched.
L3. Round 10 wrap-up: mannequin burqa fixed (644d89c); health inspection delivered (no static Pawn/Thing/Game caches; largest files Expected.Actions 1271 / EquipmentEditor.Inventory 918; 133 tests).

## Round 11 — phantom body for both axes, midpoint rule, config integration

S1. Phantom body must work for vertical and horizontal drag slots (not only horizontal).
S2. Player choice: insertion line only vs phantom body drawn at the destination; integrate the existing mod setting `OrderedWorkSettings.equipmentApparelDragGap` ("Show apparel drag gap": On = reserve empty slot/phantom body, Off = insertion line only). The old attempt left it effectively dead (`Dialog_EquipmentEditor.Added.Local.cs` `useGap` unused) — wire it into the new model everywhere a destination ghost is drawn (editor local/global, pawn required/local lists, inventory cells).
S3. Follow the midpoint rule to decide before/after: cursor in the first half of the hovered element -> before; second half -> after (avoid chaotic shifting). Centralize the before/after and marker drawing in UiDragGhost helpers.

## Tasks
T6. Axis-agnostic destination ghost (line or body) + midpoint helper + config integration.

## Drag audit (modules with ad-hoc drag)

Already shared: WorkPanel lists (UiDragList), Equipment Editor (UiDragState/UiDragGhost), pawn Equipment tab, Dialog_WorkControlDetails.Focus (`UiDragList`), UiDragToggle/UiDragPriority.
Ad-hoc to migrate (status at round 13):
- Work Control lanes/cards: `WorkControlInteraction.cs`, `WorkControlRows.Render.cs` — **migrated** (`6120105`, `UiDragState` with `slotIndex: true` + `UiDragGhost.DrawDestination`).
- Palette: `WorkTypePaletteView.cs` — **migrated** (`6120105`, `UiDragGhost.DrawSlot`/`DrawFloating`).
Status at round 16 (audit list updated):
- Work Panel rows: `WorkPanel.DrawRowDragHighlight` — **migrated** (`9b4ce34`, removed; `UiDragList` gap/line, lifted source, exact preview).
- Rules/pins/order editor: `OrderedWorkMod.Helpers.HandleReorderDrag`/`DrawReorderRow` used by `OrderedWorkMod.RulesTab.cs`, `WorkOrderRulesPanel.cs`, `OrderEditorPanel.cs` — **migrated** (`9b4ce34`, shared coordinator `BeginReorderDragFrame`/`HandleReorderRowInput`/`EndReorderRows`/`ReorderGapIndex` over `UiDragState`).
- Split/Merge: `OrderedWorkMod.SplitMerge.Drag.cs`, `SplitMergePanel.Columns.cs`, `OrderedWorkMod.SplitMerge.Columns.cs` — **migrated** (`762d049`, `UiDragState` with `slotIndex: true`, gap/line, lifted source, floating row preview, `SplitMergeDragRules`).
- Scheduler brush: `ScheduleEditorView.cs`, `ScheduleBrush.cs` — **migrated** (`762d049`, `UiDragState` gesture + per-button outside-release cleanup, `UiDragPaintGesture`; no gap or insertion line because painting edits cells in place).
- Work Control resize grip: `MainTabWindow_WorkControl.cs` (handle, not reorder) — **remaining**.
Out of scope by design: scrollbars (`WorkGridScrollView.cs`, `MainTabWindow_WorkControl.Search.cs`).

## Round 12 — body gap refinement (body mode)

S1. Body mode must open a real gap where the item will land (like Work Control lane ghost index): the following items shift along the axis by the slot size and the empty translucent slot (or dragged item body) is drawn in that gap; no insertion line in body mode; borders stay clean (no highlight bleed on the target item). Line mode keeps the insertion line.
S2. Setting `equipmentApparelDragGap` chooses body gap (On) vs insertion line (Off), both axes, across editor local/global lists, editor inventory cells, pawn local/required lists.

## Round 13 — T4 Work Control + Palette migration

S1. Migrate Work Control row/card drag (WorkControlInteraction state + WorkControlRows.Render/WorkControlTop/palette drag) to shared UiDragState/UiDragList where the state fits, and shared UiDragGhost visuals (DrawFloating, DrawDestination/DrawSlot gap) instead of inline highlights/ghost slots.
S2. Palette DragGhostSlot uses shared UiDragGhost.DrawSlot.
S3. Preserve drag/drop behavior (lane gap index, palette→pawn, cancel, ghost opening a real gap like before) and the body/line config behavior where applicable.

## Log (rounds 11-13)

L4. Round 11 implemented (`003c91e`, tests `228818a`): `UiDragGhost.DrawDestination` draws the insertion line or the phantom body; `UiDragGhost.DestinationBodyEnabled` reads `equipmentApparelDragGap`; `UiDragMidpoint.IsBefore` and `UiDragGap.InsertIndex`/`ShiftedIndex` are pure and tested on both axes; `UiDragAxis` now documents that it names the insertion LINE orientation. The dead editor `useGap` local was replaced.
L5. Round 12 implemented (`ea194aa`): body mode reserves the gap index (`UiDragGhost.GapIndex`) so the following cards/rows shift along the axis and the phantom body sits in the real gap with no insertion line and a clean target border; applied to editor Added Global/Local lists, editor inventory cells, pawn local/required lists and the assigned-set list.
L6. Round 13 implemented (`6120105`): Work Control (`cardDrag`/`paletteDrag`, `slotIndex: true`) and the palette use the shared `UiDragState`/`UiDragGhost`; the drag card is the shared 54x54 card. Behavior preserved (lane gap index, palette→pawn, cancel, gap opening).
L7. Round 13 docs pass (2026-12-16): `docs/explanation/equipment-drag-model.md` documents the destination preview, axis convention, ownership, remaining ad-hoc audit and history; `docs/reference/ui-gadgets.md`, `docs/reference/equipment-settings.md`, `docs/how-to/use-pawn-equipment-tab.md`, `docs/how-to/edit-equipment-sets.md`, `STATUS.md` and `CHANGELOG.md` synchronized. Remaining ad-hoc modules are still open (see audit). Suite is 140 tests.

L8. Round 14 done (`b0321e2` code, `e8fe31b` docs pass): `docs/reference/work-control.md`, `docs/how-to/use-work-control.md`, `docs/explanation/equipment-drag-model.md`, `docs/reference/equipment-settings.md`, `docs/reference/ui-gadgets.md`, `CHANGELOG.md`, `STATUS.md` and `README.md` synchronized with the round 14 code. Suite is 148 tests.

L9. Round 16 done (`70c1063`, `9b4ce34`, `762d049`): `WorkTypeTint.ReferenceCap`/`IsOvercap` + `UiColors.Overcap` bright cyan (0.45, 0.88, 1.0); outside-release cancellation through `UiDragRelease.ShouldCancel`/`UiDragState.CancelIfReleased` wired into every drag surface; editor/pawn live ghost previews resolved by key each frame; WorkPanel, settings reorder, Split/Merge and scheduler brush migrated (audit above). Suite: 162 tests.

## Round 14 — unified drag polish (floating ghost shape, Work Control remove, scroll modifier, config)

S1. Floating drag ghost (follows the mouse) should not be a fixed 54x54 square: shape it like the dragged element with its text inside (width adapts to label, text drawn inside the card, optional icon) — recovers Work Control's pre-drop card preview; applies to all DrawFloating callers (editor, pawn, work control, palette).
S2. Work Control: right-click OR double-click on a work card removes it (standard behavior); remove the × delete button from cards; update hint/tooltips.
S3. Work Control horizontal scroll (scrollbar/wheel/pan) must use Shift, not Ctrl, consistent with other modules (other drags work with Shift). Audit the Work Control horizontal scroll modifier path and make it Shift.
S4. Add a Work Control-scoped mod setting to disable the phantom body (independent from equipmentApparelDragGap), default on; when off, Work Control drag shows insertion line/old indication instead of the gap body.
