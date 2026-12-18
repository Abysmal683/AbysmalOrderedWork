---
title: use-work-control
owner: TBD
sources:
  - docs/how-to/use-work-control.md
verified: 9ba4402
status: stale
---

# How to use Work Control

Last reviewed: **2026-12-17** (rounds 22-26, zone phase 1 and preset widening).


1. Open the **Work Control** tab below the vanilla Work tab.
2. Filter by pawn name or WorkType; choose whether the Work filter applies to lines, palette, or both.
3. Select one or more pawns in the colonist column.
4. Drag WorkType cards to reorder them, or use `+` to add a capable WorkType.
5. Right-click a card to remove it from that pawn's lane (double-click does not remove).
6. Open **Details** for the first selected pawn to edit work, schedule (hours, focus and zone) and equipment. Its tabs are **Work**, **Schedule** and (**Equipment** when enabled); the separate Zone tab was removed. The **Schedule** tab is a mosaic of separate panel modules: Schedule hours on top (its paint hint is a tooltip on the title, and the title, `Load`/`Save` and assignment brush share one title row), Priorities and Remaining as two separate panels below, and Zone at the bottom (two aligned panels: **Map zones** on the left with map selector, search, `New`/`Rename`/`Delete` allowed zones and swatch/label/tooltip/used-by rows, **Assignment** on the right with the selected pawn's zone selector, `Unrestricted` and `Apply to all pawns in map`; deleting a zone confirms after listing affected pawns and reassigning them to `Unrestricted` or another zone); its current-hour indicator is drawn with vertical bars colored by the pure 24h gradient. Priorities show only filled rows, numbered 1..N, with one `available/columns available slots` label in the Focus header; there is no Focus brush (add from the picker, drag to reorder, right click to remove), Remaining rows keep counting and show only the skill level, one `Clipboard` button copies or pastes an hour through a FloatMenu, and actions include `Clear hour`. Its **Work** tab is the Work Panel: there is no top `Work` title band; the three modules (Work types, Givers / Specialized stats, Skills / Base stats) each sit in their own `UiPanel` frame with a bold title and descriptive tooltip, and `Load` / `Save` / `Clipboard` live inside the Work types module header and toolbar. The Cannot/Incapacities section grows with its rows up to 5 visible rows and scrolls beyond that. The detail window size is derived from the panel metrics (default 1100x692, minimum 940x560) and stays resizable and draggable. The specialized stats and giver list follow the hovered work row; click a WorkType to select it (click again to deselect), right-click to remove it, and use the single `Deselect` button beside `Specialized stats` to clear the selection so stats follow hover again. While nothing is selected the giver list shows the hovered WorkType; moving the pointer into the giver column keeps that hovered work and leaving clears it. While the giver list is expanded, hovering a giver keeps the stats on the selected WorkType, and giver edits/Reset apply to the displayed work. The `Givers` header toggle is always enabled, even with nothing selected, and switches between the giver and Specialized stats views using the selected-or-hovered WorkType. Work rows are filled with the translucent WorkType color (`CardFill`) and always draw the WorkType-tinted border; the active WorkType state rides that border color and selection only raises its thickness. The `+` add-worktype popup (also the Focus picker) keeps its title on the normal window background with the gray panel fill starting below it, measures its real content row and is clamped to 340-630 px (capped by the screen width, 28 px rows, up to 12 visible rows, no forced scrollbar), and has zebra rows with the passion icon beside the skill level plus a search box with a `No matches` state; see `docs/reference/work-panel.md`.
7. Right-click a palette WorkType to assign, reassign, unassign, create or open its global equipment set.

Dropping on a selected group applies the move to the whole selection; dropping outside it affects only the hovered row. Shift+wheel scrolls the lanes horizontally. The General setting `Show Work Control drag slot body` (default on) toggles the phantom slot on drag. With it on, the dragged card lifts out of its slot and the floating card mirrors the real lane card; with it off, an insertion line is drawn and the source card stays visible. Releasing the mouse outside the panel cancels the drag without dropping, instead of leaving the floating card stuck to the cursor; the floating card keeps updating from live pawn/skill data while you drag.

Work Control cards, palette chips and Work Panel rows are filled with the translucent WorkType color (`WorkTypeColorRules.CardFill`) and bordered by the WorkType skill/passion tint for the shown pawn; palette chips use the single selected pawn and fall back to a neutral border when none is selected. The tint scale tops out at the reference cap `min(20, SkillRecord.MaxLevel)` (gold at level 20 with max passion); skills above that cap are painted bright cyan instead.

See `docs/reference/work-control.md` for layout and behavior details.
