---
title: use-work-control
owner: TBD
sources:
  - docs/how-to/use-work-control.md
verified: 9ba4402
status: stale
---

# How to use Work Control

Last reviewed: **2026-12-17** (rounds 22-23).


1. Open the **Work Control** tab below the vanilla Work tab.
2. Filter by pawn name or WorkType; choose whether the Work filter applies to lines, palette, or both.
3. Select one or more pawns in the colonist column.
4. Drag WorkType cards to reorder them, or use `+` to add a capable WorkType.
5. Right-click a card to remove it from that pawn's lane (double-click does not remove).
6. Open **Details** for the first selected pawn to edit work, schedule (hours, focus and zone) and equipment. Its tabs are **Work**, **Schedule** and (**Equipment** when enabled); the separate Zone tab was removed. The **Schedule** tab is a mosaic of separate panel modules: Schedule hours on top, Priorities and Remaining as two separate panels below (priorities show only filled rows plus a `used/columns` slot counter, and actions include `Clear hour`), and Zone at the bottom; its current-hour indicator is drawn with vertical bars colored by the pure 24h gradient. Its **Work** tab is the Work Panel: there is no top `Work` title band; the three modules (Work types, Givers / Specialized stats, Skills / Base stats) each sit in their own `UiPanel` frame with a bold title and descriptive tooltip, and `Load` / `Save` / `Clipboard` live inside the Work types module header and toolbar. The specialized stats and giver list follow the hovered work row; click a WorkType to select it (click again to deselect), right-click to remove it, and use the single `Deselect` button beside `Specialized stats` to clear the selection so stats follow hover again. While nothing is selected the giver list shows the hovered WorkType; moving the pointer into the giver column keeps that hovered work and leaving clears it. While the giver list is expanded, hovering a giver keeps the stats on the selected WorkType, and giver edits/Reset apply to the displayed work. The `Givers` header toggle is always enabled, even with nothing selected, and switches between the giver and Specialized stats views using the selected-or-hovered WorkType. Work rows are filled with the translucent WorkType color (`CardFill`). The `+` add-worktype popup (also the Focus picker) keeps its title on the normal window background with the gray panel fill starting below it, is measured from its widest row label (460-760 px wide, 28 px rows, 12 visible rows), and has zebra rows with the passion icon beside the skill level plus a search box with a `No matches` state; see `docs/reference/work-panel.md`.
7. Right-click a palette WorkType to assign, reassign, unassign, create or open its global equipment set.

Dropping on a selected group applies the move to the whole selection; dropping outside it affects only the hovered row. Shift+wheel scrolls the lanes horizontally. The General setting `Show Work Control drag slot body` (default on) toggles the phantom slot on drag. With it on, the dragged card lifts out of its slot and the floating card mirrors the real lane card; with it off, an insertion line is drawn and the source card stays visible. Releasing the mouse outside the panel cancels the drag without dropping, instead of leaving the floating card stuck to the cursor; the floating card keeps updating from live pawn/skill data while you drag.

Work Control cards, palette chips and Work Panel rows are filled with the translucent WorkType color (`WorkTypeColorRules.CardFill`) and bordered by the WorkType skill/passion tint for the shown pawn; palette chips use the single selected pawn and fall back to a neutral border when none is selected. The tint scale tops out at the reference cap `min(20, SkillRecord.MaxLevel)` (gold at level 20 with max passion); skills above that cap are painted bright cyan instead.

See `docs/reference/work-control.md` for layout and behavior details.
