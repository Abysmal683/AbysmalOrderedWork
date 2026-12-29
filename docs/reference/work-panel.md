---
title: Work Panel reference
owner: TBD
sources:
  - Source/UI/WorkPanel/**
verified: 9077a1b
status: current
---

# Work Panel reference

Last reviewed: **2026-12-17** (rounds 22-26).

The Work Panel is the **Work** tab of `Dialog_WorkControlDetails` (opened from
Work Control **Details**). It edits one pawn's WorkType order, givers, skills and
stats. Selection and hover rules live in `WorkEditorState`, separate from layout
and widgets. There is no separate pin action: selecting a WorkType is the only
way to fix the specialized stats.

## Module frames and layout

- Round 23 removed the redundant top **Work** title band (`WorkPanelRects.Header`
  is gone; modules start at the panel content area). The three columns are
  `UiPanel` modules with the standard background/padding: **Work types**,
  **Givers / Specialized stats** and **Skills / Base stats**.
- Pure layout metrics live in `WorkPanelMetrics` and `WorkTypesHeaderSlots`
  (`Source/UI/Layout/WorkPanelLayout.cs`), so the column widths, header slots
  and section heights are covered by tests: left column 0.32 clamped 320..420,
  middle column 0.33 clamped 300..440, metadata min 260 and takes the surplus;
  stacked heights 392/304/372; skills section 58% clamped 160..440; expanded
  stats 30% clamped 96..180; Cannot section `UnableSectionHeight(count)`
  (`MaxUnableVisibleRows` 5, `UnableRowHeight` 24).
- Round 26 (S26): the **Cannot** (Incapacities) section no longer takes a fixed
  share of the body. `WorkPanelMetrics.UnableSectionHeight(count)` is 0 for an
  empty list and otherwise the title band (`UiSpacing.Pad` +
  `ModuleHeaderHeight` + `UiSpacing.Pad`) plus `min(count, 5)` rows of 24 px, so
  it grows dynamically up to 5 visible rows; beyond 5 it stays capped and the
  shared `UiScrollPane` scrolls the overflow. `WorkPanel.WorkTypes.cs` also caps
  the height to the available body height minus the module gap.
- Module titles are bold (`WorkPanel.DrawBoldRowText`) with descriptive
  tooltips (`WorkPanel.DrawModuleTitle`): `AbysmalOrderedWork.Work.TypesTip`,
  `AbysmalOrderedWork.Work.GiversTitleTip`, `AbysmalOrderedWork.Work.CannotTip`,
  `AbysmalOrderedWork.Skills.TitleTip`, `AbysmalOrderedWork.Stats.BaseTip` and
  `AbysmalOrderedWork.Stats.SpecializedTip`. The removed top title key was
  `AbysmalOrderedWork.Work.Title`.
- **Load / Save / Clipboard** live inside the Work types module
  (`WorkPanelMetrics.WorkTypesHeader(contentWidth)`): Load and Save (64 px
  each) sit on the title row right edge, and the second toolbar row holds
  Recom. / Givers / Add / Clipboard. Tooltips are `AbysmalOrderedWork.Work.LoadTip`
  and `AbysmalOrderedWork.Work.SaveTip`. The `Cannot` sub-list no longer paints its
  own panel fill; it sits inside the Work types content.

## Work list

- Rows draw zebra plus the translucent WorkType fill; since round 24 the
  WorkType-tinted border is always drawn over the fill (`WorkTypeColorRules.CardStyle`
  through `UiBorder.Draw`, hover flag; hover is suppressed while the row is being dragged).
  The active WorkType state rides that border color (`UiColors.ActiveState`, 1 px) instead
  of a left green strip, and selection raises the border to 2 px while keeping the state
  color (`state+selected` precedence; hover at 3 px still wins).
- Clicking a row selects it, expands Givers and loads its giver draft; pressing
  the selected row again deselects it.
- Right-click removes the WorkType from the assigned list: removing a
  non-selected row leaves the selection untouched; removing the selected row
  deselects it.
- Adding a WorkType from the add popup selects it.
- Opening the panel selects nothing, so the specialized stats follow hover from
  the first frame instead of freezing on the first WorkType. Replacing a clipboard
  order (`PasteClipboard`) or applying a preset (`ApplyPreset`) also clears the
  selection and hover; `Recom.` selects the first recommended WorkType.
- Rows reorder through the shared `UiDragList` drag model: body gap or insertion
  line per the apparel drag slot body setting (`equipmentApparelDragGap`) and a
  floating row preview.
- Round 22: every row (including the drag preview) is filled with the shared
  translucent WorkType color `WorkTypeColorRules.CardFill(workType)` instead of
  a flat card background or left accent strip.
- Round 24: the row number and skill level columns are measured with
  `UiSpacing.FitLabelWidth` (measured text + 13 px ellipsis slack + 1 px, bounded), so
  two-digit numbers and levels are not elided while they fit.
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
  SelectedWorkType`). Its tooltip key `AbysmalOrderedWork.Work.GiversTip` reads `Show or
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

- `WorkPanelAddTypeWindow` (`WorkPanel.WorkTypes.Picker.cs` since round 25; `AddTypeRowLayout`
  lives in `WorkPanel.WorkTypes.Layout.cs`) replaces the generic dropdown for this panel (and is
  also the Focus priority picker): a small popup with the shared panel background (`UiColors.PanelBody`
  over the standard window background, `doWindowBackground = true`, `drawShadow = true`) and a
  title header (`AbysmalOrderedWork.Work.AddType`; the Focus picker uses
  `AbysmalOrderedWork.ScheduleFocus.PickWorkType`).
- A text search box (`UiSearchField`, tooltip `AbysmalOrderedWork.WorkTypes.SearchTip`) filters the
  list by label, short label, defName or the row label (which includes the skill). With no
  matches it shows `AbysmalOrderedWork.Common.NoMatches` (`No matches`) instead of the list.
- Round 24/25 proportions: the popup measures its real content row once in the small
  font (`ComputeInitialSize`): the widest label plus `UiSpacing.EllipsisSlack`/
  `EllipsisPadding`, the passion icon and their gap (`AddTypeRowLayout.ContentWidth`),
  then adds the chrome and clamps through `AddTypeRowLayout.WindowWidth(rowWidth, chrome,
  min, max)` with `min 340` and `max = AddTypeRowLayout.MaxWindowWidthForScreen(Verse.UI.screenWidth)`
  (`MaxWindowWidth` 630, about 30% narrower than round 24's 900; additionally capped to the
  screen width minus `ScreenMargin` 16 px on each side, and a non-positive screen width
  falls back to 630). The chrome reserves the scrollbar gutter (`WorkGridScrollView.Thickness`)
  only when `types.Count > MaxVisibleRows` (more than 12 rows), so a short list gets no forced
  vertical scrollbar and no wasted gutter. The height is exactly the visible rows
  (`HeaderHeight` + search row + `VisibleRows * RowHeight`, up to 12 rows of
  `UiSpacing.RowHeight` 28 px). The same window is the Focus priority picker, so both pickers
  share these proportions, and labels still elide only at the width cap (`TextWidth`/`IconX`).
- Round 22 title-safe background: the gray panel fill (`UiColors.PanelBody`)
  starts below the title bar; the title sits on the normal window background
  and is drawn with `GameFont.Medium`, so the vanilla close X is never covered.
- Rows draw zebra over the panel background plus a hover border only (no extra
  per-row fill). Each row shows the WorkType + skill level text and a passion icon:
  `AddTypeRowLayout.TextWidth` gives the label the whole text area left of the icon and
  `IconX` places the icon right after the measured text (clamped to the row edge), so a
  label elides only when it truly runs out of space instead of being truncated while the
  row still has room.
- Hovering a row shows the full WorkType tooltip (label, description, relevant
  skills and givers); selecting a row closes the window.

## Keys

`AbysmalOrderedWork.Stats.Deselect`, `AbysmalOrderedWork.Stats.DeselectTip`; round 19
restored `AbysmalOrderedWork.Work.AddType` (the add-worktype popup title) in
EN/ES/ES-LatAm. Round 20 updated `AbysmalOrderedWork.Work.GiversTip` in EN/ES/ES-LatAm
to name the selected or hovered WorkType. Round 21 added
`AbysmalOrderedWork.WorkTypes.SearchTip` in EN/ES/ES-LatAm. Round 23 added the module
and action tips `Work.TypesTip`, `Work.GiversTitleTip`, `Work.LoadTip`,
`Work.SaveTip`, `Work.CannotTip`, `Skills.TitleTip`, `Stats.BaseTip` and
`Stats.SpecializedTip`, and removed `AbysmalOrderedWork.Work.Title`.

Removed in round 18: `AbysmalOrderedWork.Stats.Pin`, `AbysmalOrderedWork.Stats.Unpin`,
`AbysmalOrderedWork.Stats.PinTip`, `AbysmalOrderedWork.Stats.UnpinTip`.

Round 21 added the search box (`WorkTypes.SearchTip`), round 22 added
`TestAddTypeWindowWidth` (suite 189), round 23 added
`TestWorkPanelColumnLayout`, `TestWorkPanelWorkTypesHeader` and
`TestWorkPanelSectionHeights` (suite 192), and round 24 added
`TestAddTypeWindowContentRow`, `TestEllipsisSlackFitting` and `TestUiBorderStateSelection`
(suite 197). Round 24 changed no Work Panel keys. Round 25 split the popup partials and
updated the picker width assertions in `TestAddTypeWindowWidth` to min 340 / max 630
(suite 197 at that point). Round 26 added `TestWorkPanelUnableSectionHeight` (dynamic
Cannot height capped at 5 rows) and `TestScheduleHoursTitleRow`; the suite is 203 tests
(the preset dialog standardization added four `PresetDialog*` tests).

## Related documents

- [work-control.md](work-control.md) — Work Control tab and the Details dialog.
- [equipment-drag-model.md](../explanation/equipment-drag-model.md) — shared drag model.
