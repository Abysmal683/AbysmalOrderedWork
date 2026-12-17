---
title: Work Panel reference
owner: TBD
sources:
  - Source/UI/WorkPanel/**
verified: d51fb7e
status: current
---

# Work Panel reference

Last reviewed: **2026-12-17** (round 17).

The Work Panel is the **Work** tab of `Dialog_WorkControlDetails` (opened from
Work Control **Details**). It edits one pawn's WorkType order, givers, skills and
stats. Selection/pin and hover rules live in `WorkEditorState`, separate from
layout and widgets.

## Work list

- Rows draw zebra and a hover border only (`UiBorderStyle.Standard`, hover flag);
  hover is suppressed while the row is being dragged.
- Clicking a row selects (pins) it, expands Givers and loads its giver draft;
  pressing the selected row again deselects it.
- Right-click removes the WorkType from the assigned list: removing a
  non-selected row leaves the selection untouched; removing the selected row
  deselects it.
- Adding a WorkType from the add dropdown selects it.
- Rows reorder through the shared `UiDragList` drag model: body gap or insertion
  line per the apparel drag slot body setting (`equipmentApparelDragGap`) and a
  floating row preview.
- Column padding and margins use `UiSpacing` (`RowPadding`, `Pad`); titles and
  rows that can overflow use `Widgets.LabelEllipses` with tooltips.

## Specialized stats

- `WorkEditorState.MetadataWorkTypeName` returns the pinned selection while
  pinned and otherwise the hovered WorkType, so the specialized stats panel
  follows hover until a WorkType is pinned/selected and stays fixed while pinned.
- The last hovered row is remembered, so `Pin` can lock it after the pointer
  leaves the list.
- `Pin`/`Unpin` and `Deselect` buttons sit beside the `Specialized stats` title:
  `Pin` locks the hovered WorkType and loads its giver draft; `Unpin` and
  `Deselect` clear the selection so stats follow hover again. `Pin` is disabled
  without a hovered or pinned WorkType; `Deselect` is enabled only while pinned.
- Stat and skill rows are ellipsized with tooltips.

## Givers list

- Giver rows are hover-only: hover draws the standard border and there is no
  selected state. The header title is ellipsized with a tooltip.

## Add WorkType dropdown

- `WorkPanelAddTypeWindow` replaces the generic dropdown for this panel: panel
  colors (`UiColors.PanelBody`), compact dynamic size capped at 10 visible rows
  with its own scroll pane.
- Rows draw zebra and a hover border only (no hover fill), a passion icon instead
  of passion text (`WorkTypePaletteView.DrawPassionIcon`), and a
  `labelShort · skill level` label ellipsized to the row.
- Hovering a row shows the full WorkType tooltip (label, description, relevant
  skills and givers); selecting a row closes the window.

## Keys

`OrderedWork.Stats.Pin`, `OrderedWork.Stats.Unpin`, `OrderedWork.Stats.PinTip`,
`OrderedWork.Stats.UnpinTip`, `OrderedWork.Stats.Deselect`,
`OrderedWork.Stats.DeselectTip`.

## Related documents

- [work-control.md](work-control.md) — Work Control tab and the Details dialog.
- [equipment-drag-model.md](../explanation/equipment-drag-model.md) — shared drag model.
