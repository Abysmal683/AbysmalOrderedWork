---
title: addable
owner: TBD
sources:
  - docs/reference/addable.md
verified: 68f6510
status: stale
---

# Addable module

Last reviewed: **2026-12-14**.

## Modes

- `Wear`: no selected cells; map apparel only.
- `Primary`: primary weapon/tool candidates.
- `Inventory`: map items that can be taken into inventory.
- `CellFilter`: apparel compatible with selected cells.
- `RequiredGroup`: pawn Required view draft/selected group; lists candidate defs by category (all categories allowed), excluding defs already in the target group; cached by target + category.

## Category filters

- Categories: Primary (hand weapons), Clothes/Equipment (apparel), Others.
- Editor filter bar uses compact P/C labels; the pawn workspace uses expressive context-aware labels ("Hand weapons", "Apparel", "Other items").
- When the selected inventory cell is the hand/primary group, candidates filter to Primary only.

## Interaction

- Left click executes the mode action on the exact Thing (or adds the def to the required draft group).
- Right click opens Info card / Use / Consume.
- Shift/Ctrl toggles cell selection; Inventory has no shift selection.
- Forbidden items are shown and unforbidden on selection.
- Reserved or unreachable copies are excluded.
- Identical copies are grouped by def, stuff, quality, HP, style and graphic index; the count is the number of free copies.

## Performance

- Source lists come from `listerThings.ThingsInGroup`.
- The scan is incremental: 96 Things per UI batch.
- Results are cached for 30 ticks and invalidated by mode, cell, plan, catalog or click.
- The UI shows `Scanning x/y` while a batch scan is in progress.

> Migrated content: see the corresponding feature/operations doc; this reference is retained for lookup.
