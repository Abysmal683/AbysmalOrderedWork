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
