---
title: equipment-drag-model
owner: TBD
sources:
  - docs/explanation/equipment-drag-model.md
verified: 9ba4402
status: stale
---

# Equipment drag model

This is the contract for the equipment UI drag. The goal is a small pointer
state machine; visuals never decide state.

## Validated state

The row and card drags are validated on `62ea536` and later card fixes:

- click does not start a visual drag;
- a different row/card becomes the target;
- the insertion line uses the destination axis;
- drop moves the entry;
- cancel/close clears state;
- drag completion runs before child controls consume `MouseUp`.

## Truth

The core owns one intent:

```text
DragIntent
  source: (surface, key, index)
  target: (surface, key, index)
  before: bool
  valid: bool
```

`MouseUp` commits or cancels exactly that intent. Visuals are projections of it.

## States

```text
Idle
  ↓ MouseDown over an item
Pending
  ↓ pointer reaches a different valid target and threshold
Dragging
  ↓ MouseUp
Drop or Cancel
```

- `Pending` creates no source, no ghost and no target.
- `Dragging` exists only after a valid different target.
- Returning to the source clears target and drag.
- `MouseUp` always clears, including after drop.
- Right-click never enters this machine.

## Stable keys

`UiDragState` now exposes both visual indices and opaque `SourceKey`/
`TargetKey`. Indices drive the line/target visual; keys drive the apply step so
filtering, grouping or insertion cannot silently retarget the drop. Group header
keys use the execution entry key; group row keys use `cell::def`.

## API (DR1 completed)

The final API is:

```text
Begin(int index, string key, Vector2 mouse)
Hover(UiDragTarget target, Vector2 mouse)
TryComplete(out UiDragResult result)
```

`UiDragTarget` carries `Index`, `Key`, `Before`; `UiDragResult` carries:

```text
SourceIndex / SourceKey
TargetIndex / TargetKey
Before
Moved
```

Rules:

- One result object replaces four/five `out` parameters.
- Source/target keys are opaque strings; never domain objects.
- Index is for rendering; key is for commit.
- Every surface uses keys; there is no index-only path.
- Do not introduce interfaces or inheritance per surface.

## Target

A target belongs to the same surface as its source. A Global source cannot target
Local; a Local source cannot target Global.

Target selection is one computation:

```text
Pointer -> surface row/card
-> index
-> before/after
-> same value used by ghost and commit
```

No duplicated index calculations in UI.

## Visual projections

- Floating card: follows `Event.current.mousePosition`; represents the source. `UiDragGhost.DrawFloating(icon, label, mouse, preferredSize, preview)` shapes the card like the dragged element with the text inside it: width from the measured label between `UiDragCardLayout` min/max, height from the label line count, optional icon column, multi-line labels stacked. Every floating card carries ~10% extra width (`UiDragCardLayout.ExtraSpaceFactor` = 1.1 through `ExtraWidth(width)`): `CardWidth` applies it to the measured width and `DrawFloating` applies it to a caller `preferredSize` width, so text and borders never sit flush. A positive `preferredSize` overrides the measured shape; Work Control lanes and the palette pass the lane card size (`WorkControlMetrics.CardWidth`/`CardHeight`) so the pre-drop preview matches the lane card. Editor, pawn lists, Work Control and the palette all use this card.
- Preview hook: `DrawFloating` takes an optional `Action<Rect> preview`. When supplied, the caller draws the mirror of the real card inside `card` and the default label/border are skipped. `UiCardPreview.Draw` is the non-interactive mirror (same fill, icon, labels and border state as `UiCard`, never resolving hover or consuming clicks). Editor Added Global/Local rows, inventory cards, assigned-set rows, pawn Required cards/local rows, Work Control lane cards (`WorkControlRows.DrawCardSurface`) and the palette all pass their real surface as preview, so the ghost shows icon, name, count, priority/state and badges exactly as the drop will. Since round 22 the Work Control lane card and palette surfaces paint the translucent WorkType fill through `WorkTypeColorRules.CardFill` (alpha 0.28, 0.55 while lifted), which the drag previews inherit. Since round 20 the editor Added Global inventory ghost shows the icon, name and the `#N · AN · location` sublabel (`GroupGhostSubLabel`: original execution `#N`, alternatives indicator, `Inventory`) with the original `#N` kept during the drag and no quantity overlay; clothing/cell entries share the `#N · AN · location` format and keep their substitute/reserved badges.
- Insertion line/gap/target card: represents `(target, before)`; lives at the
  destination and never follows the pointer.
- Only one destination visual is active at a time.
- No visual is drawn in `Idle` or `Pending`.

## Destination preview: line vs body gap

`UiDragGhost.DrawDestination(rect, axis, before, bodyMode, icon, label)` is the
single destination primitive:

- **Line mode** (`bodyMode: false`) draws the insertion line on the hovered
element.
- **Body mode** (`bodyMode: true`) draws the phantom slot body (shared preview
fill, clean border, translucent icon and label) inside the gap slot the list
reserved; the following items are already shifted along the axis, so no
insertion line is drawn and the hovered item keeps a clean border.

Pure helpers, free of engine types so tests cover both axes:

```text
UiDragMidpoint.IsBefore(cursor, start, length)   -> cursor < start + length/2
UiDragGap.InsertIndex(targetIndex, before)       -> gap index, or NoGap (-1)
UiDragGap.ShiftedIndex(itemIndex, gapIndex)      -> flat index once the gap claims one slot
UiDragGhost.GapIndex(drag, bodyMode)             -> gap for the active drag, or NoGap
UiDragGhost.IsBefore(anchor, axis, cursor)       -> midpoint rule on the anchor rect
UiDragCardLayout.LineCount/CardWidth/CardHeight   -> floating card shape
UiDragLane.VisibleGhostIndex(target, dragged)    -> ghost boundary once the dragged card is hidden
UiDragLane.SlotFor(visible, ghost, bodyMode)     -> drawn slot of a visible Work Control card
UiDragLane.SlotCount(visibleCount, ghost, body)  -> slots before the add control
UiDragGap.Hidden/VisibleIndex/VisibleGapIndex    -> lift the dragged source out of the list in body mode
UiDragGap.SlotCount(items, gap, source)          -> slots once the source is lifted and the gap added
UiDragCardGesture.IsRemove(button, clicks)       -> right-click removes a card (double-click does not)
UiDragCardGesture.IsDragStart(button, clicks)    -> plain left press starts the card drag
```

Axis convention (`UiDragAxis` names the insertion **line**, not the flow):

- `Horizontal` is a horizontal line drawn between rows, so the items themselves
are stacked vertically and the split uses the cursor's `y`.
- `Vertical` is a vertical line drawn between cards, so the items sit in a
horizontal flow and the split uses the cursor's `x`.

The player setting `AbysmalOrderedWorkSettings.equipmentApparelDragGap`
(`Show apparel drag slot body`, default on) selects body gap (On) or insertion
line (Off) through `UiDragGhost.DestinationBodyEnabled`. It applies to both axes
in the editor Added Global/Local lists, editor inventory cells, the pawn
local/required lists and the assigned-set list. Lists reserve the gap with
`UiDragGhost.GapIndex`/`UiDragGap.ShiftedIndex` so body mode opens a real gap at
the destination.

Work Control has its own scoped setting:
`AbysmalOrderedWorkSettings.workControlDragSlotBody` (`Show Work Control drag slot body`,
default on) selects body gap (On) or insertion line (Off) for Work Control card
and palette destinations through `UiDragGhost.WorkControlDestinationBodyEnabled`.
It is independent from `equipmentApparelDragGap`, which keeps controlling the
editor and pawn lists.

## Lifted source in body mode

Body mode lifts the dragged source: `UiDragGap.Hidden` skips the source item and
`VisibleIndex`/`VisibleGapIndex`/`SlotCount` compact the list around it, so the
destination gap replaces the source slot instead of adding one. Line mode
(`gapIndex == NoGap`) keeps every item, including the source, and draws only the
insertion line. This applies to the editor Added Global list, Added Local cells
and grouped items, inventory cells/cards, pawn Required cards, pawn local list
and the assigned-set list. Work Control lanes follow the same rule through
`workControlDragSlotBody`: body mode lifts the dragged card, line mode keeps it
visible.

## Card gestures

Work Control lane cards have no delete button. `UiDragCardGesture` owns the pure
gesture rule: right-click removes the card through the remove path (off,
priority 0); double-click is not a remove gesture, and a plain left press starts
the reorder drag. The top hint and the lane tooltip say `right-click remove`.
`+` still opens the candidate picker.

## Release outside the panel (R16)

`MouseUp` is only delivered inside the panel/list that owns the drag, so a drag
released outside it never receives the event and used to keep its floating ghost
alive. `UiDragRelease.ShouldCancel(dragActive, buttonHeld, repaintPass)`
(`../AbysmalFramework/Source/UI/Layout/UiDragState.cs`, `Abysmal.Framework.UI.Layout`) is the single rule, and
`UiDragState.CancelIfReleased()` / `CancelIfReleased(int button)` poll
`Input.GetMouseButton(button)` on the Repaint pass: an inside release still
completes normally in the same frame, while a release outside cancels the drag
without dropping. Owners clear their payload/hover fields when the call returns
true:

- editor lists and inventory: `Dialog_EquipmentEditor.PollEditorDragReleased`;
- pawn Required/local lists and the assigned-set list;
- Work Control card/palette drags: `WorkControlInteraction.PollReleasedDrags`;
- `UiDragList` (WorkPanel rows, Focus list) and the settings reorder
  coordinator (`AbysmalOrderedWorkMod.BeginReorderDragFrame`);
- Split/Merge (`ResetSplitMergeDrag`) and the scheduler brush
  (`ScheduleEditorView.PollPaintDrag`, per button: left paints, right erases).

## Live ghost previews (R16)

The floating card is rebuilt from live state every frame while the drag has an
active destination:

- editor Added Global/Local, inventory cards and local rows, pawn Required/local
  rows and the assigned-set row re-resolve the dragged entry, group or set (and
  its `EquipmentTagState`) by `SourceKey` from the live list, so label, count,
  priority, order and state color update during the drag; since round 17 the
  Added Global row and ghost share `EquipmentGlobalPreviewResolution.Resolve`/
  `OrderOf`, and the preview mirrors the group alternative badge and count or
  the cell substitute/reserved badges of the live row. Since round 20 both
  apparel-cell and inventory Global rows use the alternatives indicator inside
  the sublabel (`CellSubLabel`/`GroupSubLabel`: `#N · AN · location`, e.g.
  `#3 · A2 · Inventory`) and keep quantities only in the `−`/`+` counter; the
  inventory ghost uses `GroupGhostSubLabel` with the same `#N · AN · location`
  shape, keeps the original `#N` during the drag, shows no quantity and renders
  without overlapping labels;
- Work Control rebuilds the lane card from the dragged pawn and the palette card
  from the hovered pawn each frame.

Remaining limitations: `UiDragList` and the settings reorder coordinator resolve
the source and its preview by list index, so a list that reorders or filters
mid-drag retargets the preview; the WorkPanel, settings reorder and Split/Merge
floating previews are label-only rows (no icon), and the editor/pawn,
`UiDragList`, settings reorder and Split/Merge previews are drawn only while the
drag has an active destination (`drag.Active`) — Work Control keeps its held card
visible for the whole drag.

## Skill tint overcap (R16)

`WorkTypeColorRules.MaxSkillLevel` is the reference cap
`WorkTypeTint.ReferenceCap(SkillRecord.MaxLevel)` = `min(20, SkillRecord.MaxLevel)`:
20 with a vanilla cap, lower when a mod lowers it, still 20 when a mod raises or
removes it. Levels up to the cap use the black → dark red → orange → gold
gradient (gold at level 20 with max passion); levels above the cap return
`UiColors.Overcap` (bright cyan `0.45, 0.88, 1.0`) instead of wrapping the
gradient.

## Scroll modifier

Every scroll surface uses the shared `UiScrollPane` core: plain wheel scrolls
vertically with horizontal fallback, Shift+wheel scrolls horizontally with vertical
fallback, and nested inner lists consume the wheel first when they can scroll the
requested axis (see [`docs/reference/ui-layout-rules.md`](../reference/ui-layout-rules.md)).
The axis uses real Shift through `UiKeyBindings.HorizontalScroll` (`Event.current.shift`,
the same semantics as vanilla multi-selection), never the vanilla 10x/100x increment
keybindings whose default key is Ctrl and can invert the expected axes.

## Ownership

One named state per surface:

- `Dialog_EquipmentEditor` owns `addedGlobalDrag`, `addedLocalCellDrag`,
  `addedLocalWeaponDrag`, `addedLocalGroupDrag`,
  `addedLocalGroupHeaderDrag`, `inventoryLocalDrag` and `inventoryCardDrag`.
- Pawn Required owns `requiredCardDrag`.
- Pawn sets/roles own `assignedSetDrag` for reordering assigned tags across a role list.
- Work Control owns `cardDrag` and `paletteDrag` with `slotIndex: true`, so
  target indices are insertion slots (`0..count`) and a slot equal to the source
  index is still a valid target.
- `Window.draggable` is false while any surface state is pending or dragging.
- `UiScrollPane` yields `MouseDrag` while the owner is active.
- Cross-surface targets are rejected.
- Grouped header and row drags use the same `UiDragState`; the source row is
  never passed to `Hover`, and a center dead zone prevents before/after
  flicker. The solid body slot is implemented (rounds 11-13); apparel body or
  line is selected by `equipmentApparelDragGap`. Work Control lanes place the
  phantom slot and shifted cards through `UiDragLane` and select body or line
  with `workControlDragSlotBody`.

## Remaining ad-hoc drag modules (audit)

Shared today: WorkPanel lists (`UiDragList`), the Equipment Editor and pawn
Equipment tab (`UiDragState`/`UiDragGhost`), `Dialog_WorkControlDetails.Focus`
(`UiDragList`), Work Control lanes/cards and the WorkType palette (`UiDragState`
+ `UiDragGhost`), `UiDragToggle`/`UiDragPriority`, the mod-settings reorder
lists (shared coordinator in `AbysmalOrderedWorkMod.Helpers.cs` over `UiDragState`,
used by `AbysmalOrderedWorkMod.RulesTab.cs`, `WorkOrderRulesPanel.cs` and
`OrderEditorPanel.cs`), Split/Merge and the scheduler brush.

Migrated in R16 (S4):

- WorkPanel rows: `WorkPanel.DrawRowDragHighlight` was removed; both lists use
  `UiDragList` gap/line destination (per the apparel drag slot body setting),
  lifted source and exact row preview.
- Settings reorder panels: `HandleReorderDrag` and `DrawReorderRow` were removed
  in favour of the shared coordinator (`BeginReorderDragFrame`,
  `HandleReorderRowInput`, `EndReorderRows`, `ReorderGapIndex`) with gap/line,
  lifted source and exact row preview.
- Split/Merge panel: `UiDragState` (`slotIndex: true`) with gap/line, lifted
  source, floating row preview and `SplitMergeDragRules` drop resolution.
- Scheduler brush: paint drag runs through `UiDragState` with per-button release
  cleanup and `UiDragPaintGesture`; painting edits cells in place, so there is
  no gap or insertion line.

Only remaining, by design:

- Work Control resize grip (`MainTabWindow_WorkControl`, a resize handle rather
  than a reorder).

Out of scope by design: scrollbars (`WorkGridScrollView.cs`,
`MainTabWindow_WorkControl.Search.cs`).

## Where to look

| Concern | Files |
|---|---|
| Drag state | `../AbysmalFramework/Source/UI/Layout/UiDragState.cs` |
| Visual primitives | `../AbysmalFramework/Source/UI/Layout/UiDragGhost.cs` (`UiDragAxis`, `UiDragMidpoint`, `UiDragGap`, `UiDragCardLayout`, `UiDragLane`, `UiDragCardGesture`, `UiCardPreview`, `DrawDestination`, `DrawSlot`, `DrawFloating`) |
| WorkType tint and fill | `Source/AbysmalOrderedWork.Core/WorkTypeTint.cs`, `Source/UI/Shared/WorkTypeColorRules.cs` (`CardStyle` border, `CardFill` translucent fill) |
| Scroll modifier | `../AbysmalFramework/Source/UI/Layout/UiKeyBindings.cs` (`HorizontalScroll`), `../AbysmalFramework/Source/UI/Layout/WorkGridScrollView.cs` |
| Editor dispatch | `Source/UI/Dialogs/Dialog_EquipmentEditor.cs` |
| Added/list drag | `Source/UI/Dialogs/Dialog_EquipmentEditor.Added.cs` |
| Inventory drag | `Source/UI/Dialogs/Dialog_EquipmentEditor.Inventory.cs` |
| Required drag | `Source/UI/Dialogs/Dialog_WorkControlDetails.Equipment.Pawn.Inventory.Expected.Local.cs` |
| Settings reorder coordinator | `Source/Mod/AbysmalOrderedWorkMod.Helpers.cs` |
| Split/Merge drag | `Source/Mod/SplitMerge/SplitMergePanel.cs`, `Source/Mod/SplitMerge/SplitMergePanel.Columns.cs`, `Source/Mod/SplitMerge/AbysmalOrderedWorkMod.SplitMerge.Drag.cs` |
| Scheduler brush | `Source/UI/Dialogs/ScheduleEditorView.cs`, `Source/UI/Dialogs/ScheduleBrush.cs` |
| Scroll | `../AbysmalFramework/Source/UI/Layout/UiScrollPane.cs` |
| Work Control reference | `Source/UI/MainTab/WorkControlInteraction.cs`, `Source/UI/MainTab/WorkControlRows.Render.cs`, `Source/UI/Palette/WorkTypePaletteView.cs` |
| Tests | `Tests/AbysmalOrderedWork.Tests/Program.cs` |

## API evidence

- `Event.current.mousePosition` is the UI pointer coordinate on mouse events.
- `Mouse.IsOver(rect)` is the row/card hit test inside the current GUI context.
- `Widgets.ButtonInvisible` is a control/click primitive; it is not the drag
  state machine.
- `Window.draggable` / `GUI.DragWindow` makes window background draggable; module
  hover must temporarily suppress it.
- `Event.current.Use()` stops the panel/scroll from consuming the same event.

## Debugging law

If the same drag issue fails twice:

1. Stop patching.
2. Inspect the API, web/known behavior and code from the entry point.
3. Add temporary logs for pending/activate/drop/cancel, source/target rect and
   before/after.
4. Remove logs only after the flow is confirmed.

## Acceptance

Work Control cards are the exception to the right-click row: right-click removes
a card, double-click does nothing, and there is no remove button.

```text
click             -> no move, no ghost
click right       -> FloatMenu only
move in source    -> no activation
different target  -> drag + one destination visual
return to source  -> cancel
release no target -> cancel
release on target -> move exactly where the visual says
change surface    -> cancel
close             -> clear
```

## History

- `d199ab7`: D3 validated by the user.
- `07b5fd0`: D3 grouped gap; branch point for the clean drag reset.
- `9e2029d`: D4 Required migration; start of the complex regressions.
- Rounds 11-13: axis-agnostic destination ghost (line or body), midpoint rule,
  body mode opening a real gap, `equipmentApparelDragGap` wired into every
  destination ghost, Work Control + palette migrated to `UiDragState`/
  `UiDragGhost` (`slotIndex: true`). Task file:
  [`odd/tasks/ui-drag-phase2.md`](../../odd/tasks/ui-drag-phase2.md).
- Round 14 (`b0321e2`): floating drag card shaped like the dragged element with
  text inside (`UiDragCardLayout`, `preferredSize` for lane cards); Work Control
  cards removed by right-click or double-click (`UiDragCardGesture`, no `×`
  button); Work Control-scoped `workControlDragSlotBody`; `UiDragLane` pure lane
  helpers; Shift horizontal wheel scroll (`UiKeyBindings.HorizontalScroll`).
  Suite: 148 tests. Task file:
  [`odd/tasks/ui-drag-phase2.md`](../../odd/tasks/ui-drag-phase2.md).
- Round 15 (`fb166f0` batch A, `c855047` batch B, `2f97a2a` batch C): floating
drag card mirrors the real card content through the `DrawFloating` preview hook
(`UiCardPreview`, `WorkControlRows.DrawCardSurface`); body mode lifts the
dragged source across editor/pawn lists and Work Control, line mode keeps it;
Work Control removes on right-click only; WorkType/passion border colors
(`WorkTypeTint`/`WorkTypeColorRules`); editor tag left state strip removed (state
color on the full border); `UiDragGap` lift helpers. Suite: 155 tests. Task file:
[`odd/tasks/ui-visual-uniformity.md`](../../odd/tasks/ui-visual-uniformity.md).
- Round 16 (`70c1063` tint overcap, outside-release cancel and live previews;
  `9b4ce34` WorkPanel and settings reorder migration; `762d049` Split/Merge and
  scheduler brush migration): `WorkTypeTint.ReferenceCap`/`IsOvercap` and
  `UiColors.Overcap`; `UiDragRelease.ShouldCancel` with
  `UiDragState.CancelIfReleased` wired into every drag surface; live previews
  resolved by key per frame; WorkPanel, settings reorder, Split/Merge and
  scheduler brush migrated; audit reduced to the resize grip and scrollbars.
  Suite: 162 tests. Task file:
  [`odd/tasks/ui-visual-uniformity.md`](../../odd/tasks/ui-visual-uniformity.md),
  [`odd/tasks/ui-drag-phase2.md`](../../odd/tasks/ui-drag-phase2.md).
- Round 17 (`d51fb7e`): the editor Added Global drag ghost resolves the dragged
  entry and its execution order live by key
  (`EquipmentGlobalPreviewResolution.Resolve`/`OrderOf`) and mirrors the group
  alternative badge/count and cell substitute/reserved badges, fixing the stale
  Global preview; Work Panel hover/selected/pin selection with hover-following
  specialized stats and `Pin`/`Unpin`/`Deselect` buttons, hover-only givers and
  the restyled add-worktype dropdown. Suite: 168 tests. Task file:
  [`odd/tasks/ui-visual-uniformity.md`](../../odd/tasks/ui-visual-uniformity.md).
- Round 18 (`f54ecf0` Work Panel, `41ed57a` Global ghost and shared extra
  space): every floating ghost card gets +10% width
  (`UiDragCardLayout.ExtraSpaceFactor`/`ExtraWidth`); the editor Added Global
  inventory ghost shows `#N · location` with a live `#N` and no `AN`/quantity
  overlay while the real row moves the alternatives badge into its `#N · AN ·
  location` sublabel and keeps quantities in the counter. Suite: 171 tests. Task
  file: [`odd/tasks/ui-visual-uniformity.md`](../../odd/tasks/ui-visual-uniformity.md).
- Round 20 (`46b4337`): Global apparel-cell and inventory rows share the
  `#N · AN · location` alternatives sublabel (`CellSubLabel`/`GroupSubLabel`);
  the editor Added Global inventory ghost restores `AN` as `#N · AN · location`
  with the original `#N`, no quantity and clean labels (`GroupGhostSubLabel`);
  editor inventory group clicks collapse to Global only from Local and adding an
  alternative or group opens Local automatically
  (`EquipmentInventoryLocalNavigation`); the Work tab `Givers` toggle stays
  enabled with nothing selected (`WorkEditorState.ToggleGivers`). Suite: 175
  tests. Task file:
  [`odd/tasks/ui-visual-uniformity.md`](../../odd/tasks/ui-visual-uniformity.md).
- Round 22 (`71e3bc1`): WorkType card/row fill via `WorkTypeColorRules.CardFill` on Work Control cards, palette chips, Work Panel rows and Focus rows replaces the left accent strip; Focus mosaic splits into separate Priorities and Remaining panels and the add-worktype/Focus picker measures its width with `AddTypeRowLayout.WindowWidth`. Suite: 189 tests. Task file:
  [`odd/tasks/scheduler-rework.md`](../../odd/tasks/scheduler-rework.md).
- Round 23 (`9077a1b`): Work tab drops the redundant top title band; modules use `UiPanel` frames, bold titles with tooltips, and `WorkPanelMetrics` layout rules with Load/Save/Clipboard inside the Work types module. Suite: 192 tests. Task file:
  [`odd/tasks/ui-visual-uniformity.md`](../../odd/tasks/ui-visual-uniformity.md).
- `feat/equipment-v1`: historical branch with all attempts.
- `feat/equipment-drag-reset`: clean branch from `07b5fd0` for the rewrite.
