---
title: schedule-focus
owner: TBD
sources:
  - docs/how-to/schedule-focus.md
verified: 9ba4402
status: stale
---

# How to configure hourly focus

Last reviewed: **2026-12-17**.


Use this when a pawn should prioritize specific WorkTypes during one hour without changing their saved work order.

## Set the number of priority columns

1. Open **Mod settings → General → Work Control**.
2. Use **Focus priority columns** (range 1..8, default 3).
3. The change applies immediately to the Focus editor, presets and the runtime overlay.

Reducing the number never deletes stored focus: entries beyond the new column count are ignored (the
editor shows a notice listing how many) and become active again if the column count grows.

## Paint focus into an hour

1. Open the pawn detail panel and select **Schedule**.
2. Click the target hour in the **Focus** hour row (right click clears that hour).
3. Pick a WorkType in the **Focus brush** palette.
4. Left click or drag over a priority column: the brush is written to that priority
   (1 = highest). Painting a WorkType that is already prioritized moves it to the painted column.
5. Right click a priority column cell to remove its focus.

Every paint/erase writes the hour override immediately; there is no apply button and the
colonist's vanilla work list is never touched. The runtime overlay applies the new
effective order at the next hour boundary.

## Read the layout

- The **1..N priority columns** are side by side like the Work Type grid.
- The **Remaining after prioritized** area on the right lists the works done after the
  prioritized N (works not in the priority columns, in the pawn's base work order).
- The **Visible** strip repeats the effective order of the selected hour.

An unavailable WorkType is skipped; the next focus is used, then the base order's first entry.

## Clear focus

- Right click a priority column cell to remove that entry.
- Right click an hour cell to clear the whole hour; the message lists the removed entries.
- `Limpiar todo` removes every focus override for the pawn.

Clearing focus never changes `PawnWorkOrder.workTypeOrder`.

## Copy one hour

1. Select the source hour.
2. Click `Copiar hora`.
3. Select another hour or pawn.
4. Click `Pegar hora` and confirm the message.

Paste replaces the target hour's focus. Entries not in the target's work list or not capable are omitted. If none are valid, the previous focus is preserved.

## Save and load a focus preset

1. Click `Guardar preset`.
2. Enter a name and save.
3. Select another pawn and click `Cargar preset`.
4. Choose the preset; valid entries are applied and invalid entries are reported.

Presets contain only 24 hours × up to 8 ordered WorkTypes. They do not contain pawns, maps, schedules or apparel policies.

## Verify

- The target pawn's saved work order is unchanged.
- Focus applies at the next hour boundary, not immediately.
- Sleep, food and recreation are not interrupted.
- Copying an empty hour is rejected.
- All-invalid paste preserves the previous focus.
- Reducing Focus priority columns ignores overflow without deleting it.
- See `docs/reference/schedule-focus.md` for fields and `docs/reference/ui-layout-rules.md` for layout constraints.
