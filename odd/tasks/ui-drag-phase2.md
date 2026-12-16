# UI drag standardization — phase 2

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
Ad-hoc to migrate:
- Work Control lanes/cards: `WorkControlInteraction.cs:16-27`, `WorkControlRows.Render.cs:94-165`.
- Palette: `WorkTypePaletteView.cs:63-278` (`DrawGhostSlot`).
- Work Panel row highlight: `WorkPanel.WorkTypes.cs:76-102` (`DrawRowDragHighlight` using UiDragList state).
- Rules/pins/order editor: `OrderedWorkMod.Helpers.cs:21-121` (`HandleReorderDrag`) used by `OrderedWorkMod.RulesTab.cs:91`, `WorkOrderRulesPanel.cs:90`, `OrderEditorPanel.cs:123`.
- Split/Merge: `OrderedWorkMod.SplitMerge.Drag.cs:22-73`, `SplitMergePanel.Columns.cs:36-61`, `OrderedWorkMod.SplitMerge.Columns.cs`.
- Scheduler brush: `ScheduleEditorView.cs:138-140`, `ScheduleBrush.cs` (paint drag, optional shared preview).
- Work Control resize grip: `MainTabWindow_WorkControl.cs:203-209` (handle, not reorder).
Out of scope by design: scrollbars (`WorkGridScrollView.cs`, `MainTabWindow_WorkControl.Search.cs`).

## Round 12 — body gap refinement (body mode)

S1. Body mode must open a real gap where the item will land (like Work Control lane ghost index): the following items shift along the axis by the slot size and the empty translucent slot (or dragged item body) is drawn in that gap; no insertion line in body mode; borders stay clean (no highlight bleed on the target item). Line mode keeps the insertion line.
S2. Setting `equipmentApparelDragGap` chooses body gap (On) vs insertion line (Off), both axes, across editor local/global lists, editor inventory cells, pawn local/required lists.

## Round 13 — T4 Work Control + Palette migration

S1. Migrate Work Control row/card drag (WorkControlInteraction state + WorkControlRows.Render/WorkControlTop/palette drag) to shared UiDragState/UiDragList where the state fits, and shared UiDragGhost visuals (DrawFloating, DrawDestination/DrawSlot gap) instead of inline highlights/ghost slots.
S2. Palette DragGhostSlot uses shared UiDragGhost.DrawSlot.
S3. Preserve drag/drop behavior (lane gap index, palette→pawn, cancel, ghost opening a real gap like before) and the body/line config behavior where applicable.
