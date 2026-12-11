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
