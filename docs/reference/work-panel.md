---
title: Work Panel reference
owner: TBD
sources:
  - Source/UI/WorkPanel/**
verified: 46b4337
status: current
---

# Work Panel reference

Last reviewed: **2026-12-17** (round 20).

The Work Panel is the **Work** tab of `Dialog_WorkControlDetails` (opened from
Work Control **Details**). It edits one pawn's WorkType order, givers, skills and
stats. Selection and hover rules live in `WorkEditorState`, separate from layout
and widgets. There is no separate pin action: selecting a WorkType is the only
way to fix the specialized stats.

## Work list

- Rows draw zebra and a hover border only (`UiBorderStyle.Standard`, hover flag);
  hover is suppressed while the row is being dragged.
- Clicking a row selects it, expands Givers and loads its giver draft; pressing
  the selected row again deselects it.
- Right-click removes the WorkType from the assigned list: removing a
  non-selected row leaves the selection untouched; removing the selected row
  deselects it.
- Adding a WorkType from the add popup selects it.
- Opening the panel selects nothing, so the specialized stats follow hover from
  the first frame instead of freezing on the first WorkType. Pasting a clipboard
  order (`PasteClipboard`) or applying a preset (`ApplyPreset`) also clears the
  selection and hover; `Recom.` selects the first recommended WorkType.
- Rows reorder through the shared `UiDragList` drag model: body gap or insertion
  line per the apparel drag slot body setting (`equipmentApparelDragGap`) and a
  floating row preview.
- Row layout: 8px horizontal inset (`RowInset = UiSpacing.Small`) and labels
  centered over the whole row height through `WorkPanel.RowSlice`/`DrawRowText`/
  `DrawCellText` (`TextAnchor.MiddleLeft`/`MiddleCenter` + `LabelEllipses`), so a
  hover/selected border never pushes the text toward the bottom edge. Fixed
  columns are multiples of 4 (`UiSpacing`: handle 20, index 20, level 24,
  "Changed" 60, header/filter buttons 64/72/76); giver and unable rows use the
  same layout.
- `UiCard` measured row floors are multiples of 4 too (40 two-line, 32 one-line).

## Specialized stats

- `WorkEditorState.MetadataWorkTypeName` returns the selected WorkType when there
  is a selection (`HasSelection`) and otherwise the hovered WorkType, so the
  specialized stats follow hover and stay fixed once a WorkType is selected.
- The work list publishes its hover target on every frame (`state.SetHover` with
  `null` when the pointer leaves the rows), so the stats stop following a row the
  pointer left instead of sticking to the last hovered WorkType.
- While the giver list is expanded, hovering a giver row calls
  `state.HoverSelectedGiver()`, which keeps the stats on the selected WorkType
  instead of blanking them while the pointer is off the work rows. Without a
  selection the giver hover leaves the hover target untouched.
- The giver list reads the same selection-or-hover target as the stats, so
  while nothing is selected its rows show and update for the hovered WorkType.
  Moving the pointer into the giver column keeps that hovered WorkType (and its
  giver rows) visible; leaving the column clears it. With a selection the giver
  list stays fixed on the selected WorkType.
- The header `Givers` toggle is always enabled, even with nothing selected
  (`WorkEditorState.ToggleGivers`): it expands/collapses the giver column to
  switch between the giver and Specialized stats views. Expanding loads the
  giver draft for the selected-or-hovered WorkType (`MetadataWorkType ??
  SelectedWorkType`). Its tooltip key `OrderedWork.Work.GiversTip` reads `Show or
  hide the WorkGiver column for the selected or hovered WorkType.`
- A single `Deselect` button sits beside the `Specialized stats` title, enabled
  only while a WorkType is selected; it clears the selection so the stats follow
  hover again. There is no `Pin`/`Unpin` action.
- Stat and skill rows use `UiSpacing.CompactRowHeight`, the same row text inset
  and `LabelEllipses`, with tooltips on skill, stat and capacity rows.

## Givers list

- Giver rows are hover-only: hover draws the standard border and there is no
  selected state. The header (`Givers · workType`) title is ellipsized with a
  tooltip; `Reset` and `Reset all` use `UiSpacing.ControlHeight`.
- The displayed WorkType is the selection when set, otherwise the hovered
  WorkType (`MetadataWorkType`); giver draft, drag and commit plus the
  per-WorkType `Reset` use that displayed work. `Reset all` clears every
  override and reloads all drafts.
- Givers and stats share the expanded body: the header buttons and list use the
  same padded, vertically centered row layout as the work rows, and the stats
  panel still renders while the list is expanded and nothing is selected.

## Add WorkType popup

- `WorkPanelAddTypeWindow` replaces the generic dropdown for this panel (and is also the
  Focus priority picker): a small popup with the shared panel background (`UiColors.PanelBody`
  over the standard window background, `doWindowBackground = true`, `drawShadow = true`) and a
  title header (`OrderedWork.Work.AddType`; the Focus picker uses
  `OrderedWork.ScheduleFocus.PickWorkType`).
- A text search box (`UiSearchField`, tooltip `OrderedWork.WorkTypes.SearchTip`) filters the
  list by label, short label, defName or the row label (which includes the skill). With no
  matches it shows `OrderedWork.Common.NoMatches` (`No matches`) instead of the list.
- Rows are capped at 10 visible rows with their own scroll pane (`UiScrollPane`).
  Each row is one `UiSpacing.ControlHeight` tall.
- Rows draw zebra over the panel background plus a hover border only (no extra
  per-row fill). Each row shows the WorkType + skill level text and a passion
  icon placed next to the skill level text by the pure `AddTypeRowLayout`
  helper (the label is clamped to the row edge when too long).
- Hovering a row shows the full WorkType tooltip (label, description, relevant
  skills and givers); selecting a row closes the window.

## Keys

`OrderedWork.Stats.Deselect`, `OrderedWork.Stats.DeselectTip`; round 19
restored `OrderedWork.Work.AddType` (the add-worktype popup title) in
EN/ES/ES-LatAm. Round 20 updated `OrderedWork.Work.GiversTip` in EN/ES/ES-LatAm
to name the selected or hovered WorkType. Round 21 added
`OrderedWork.WorkTypes.SearchTip` in EN/ES/ES-LatAm.

Removed in round 18: `OrderedWork.Stats.Pin`, `OrderedWork.Stats.Unpin`,
`OrderedWork.Stats.PinTip`, `OrderedWork.Stats.UnpinTip`.

## Related documents

- [work-control.md](work-control.md) — Work Control tab and the Details dialog.
- [equipment-drag-model.md](../explanation/equipment-drag-model.md) — shared drag model.
