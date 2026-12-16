# UI visual uniformity pass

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

S1 (Batch A — Work Control + Palette + drag ghost):
- Work Control: remove double-click remove (keep right-click only); update hints/tooltips.
- Remove the left "lenguita"/accent strip on Work Control cards; it becomes the full card border colored by the worktype's skill passion/level for the shown pawn. Respect existing UiBorder precedence (hover 3px > selected 2px green > state border).
- Palette cards gain the same border + passion/skill color system, reacting to the selected pawn (passion/skill of that colonist); with no pawn selected the border stays visible neutral default.
- Color scale must be data-driven (not hardcoded thresholds): worst = black/near-black, best = yellow/gold (`UiColors.PrimaryState` family), interpolating through dark red/orange; adapts when skill/passion caps or ranges change (min/max level settings), works for both palette and assigned cards and both passion numbers.
- Drag ghost fidelity: floating drag card should mirror the real card content (same appearance/internal elements as the element being dragged) via a flexible preview hook (e.g. a draw-content delegate/recipe in UiDragGhost.DrawFloating). Work Control shows the resulting lane card content (name/skill/passion/incapable) as preview; editor/pawn show their real row/card content (icon, name, count, priority/state).

S2 (Batch B — Editor tag):
- Remove the left "lenguita"/accent strip in the editor tag/local rows; the full card border takes over its state color with the established hover (3px) / selected (2px green) / state precedence.

S3 (Batch C — mod config UI):
- Reorganize mod settings options into clearer, comfortable groups; keep sections expanded by default; reduce error-prone/repeated layout; list what changed.
