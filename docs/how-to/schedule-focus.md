---
title: schedule-focus
owner: TBD
sources:
  - docs/how-to/schedule-focus.md
verified: 9ba4402
status: stale
---

# How to configure hourly focus

Last reviewed: **2026-12-17** (rounds 22-23).


Use this when a pawn should prioritize specific WorkTypes during one hour without changing their saved work order.
The pawn detail tabs are **Work**, **Schedule** (and **Equipment** when the equipment system is enabled).
The **Schedule** tab is a mosaic of four panel modules: **Schedule hours** on top, **Priorities** and **Remaining** as two separate panels below, and **Zone** at the bottom.

## Set the number of priority columns

1. Open **Mod settings → General → Work Control**.
2. Use **Focus priority columns** (range 1..8, default 3).
3. The change applies immediately to the Focus editor, presets and the runtime overlay.

Reducing the number never deletes stored focus: entries beyond the new column count are ignored (the
editor shows a notice listing how many) and become active again if the column count grows.

## Paint focus into an hour

1. Open the pawn detail panel and select **Schedule**.
2. Click the target hour in the **Focus** hour row (right click clears that hour).
3. Pick a WorkType in the **Focus brush** palette, or click **Add** to open the searchable
   WorkType picker panel (search text, tooltips, skill name+level, passion) and add to the next priority slot.
4. Left click or drag over a priority row: the brush is written to that priority
   (1 = highest). Painting a WorkType that is already prioritized moves it to the painted column.
5. Drag priority rows to reorder them among themselves.
6. Right click a priority row to remove its focus.

Every paint/erase/add/reorder writes the hour override immediately; there is no apply button and the
colonist's vanilla work list is never touched. The runtime overlay applies the new
effective order at the next hour boundary.

## Read the layout

The Focus area is split into a **Priorities** panel (focus rows + actions column) and a
separate **Remaining** panel.

- The **Focus header** shows the hour arrows with the `HH:00` label between them, plus a
  short description (`InfoShort`) whose tooltip (also on the `Focus` title and label) explains
  that focus prioritizes work for the selected hour only and never edits vanilla priorities.
- Only filled **priority rows** are drawn and are drag-reorderable; the small `used/columns`
  counter beside the **Priorities** title has a tooltip with the used and available slots.
- The **Remaining after prioritized** area lists the works done after the prioritized
  N (works not in the priority columns, in the pawn's base work order). Each row shows the
  passion icon, skill level, skill name and WorkType name over the WorkType color fill;
  hovering shows the WorkType tooltip with its WorkGivers.
- The **Schedule hours** module uses a measured label gutter and flexible hour columns, and
  shows the current hour with vertical edge bars colored by the pure 24h gradient
  (blue/violet night → orange/yellow day → blue/violet night).

An unavailable WorkType is skipped; the next focus is used, then the base order's first entry.

## Clear focus

- Right click a priority row to remove that entry.
- Right click an hour cell to clear the whole hour; the message lists the removed entries.
- `Clear hour` in the actions column clears the selected hour's focus (same as right-clicking
  its hour cell); it is enabled only while the hour has focus.
- `Clear all` removes every focus override for the pawn. It is two-phase: the first click arms
  `Confirm clear all` for 5 seconds, the second click clears.

Clearing focus never changes `PawnWorkOrder.workTypeOrder`.

## Assign a zone

The **Zone** module is the third module inside the **Schedule** tab; there is no separate Zone tab.
Assign an existing area to the selected pawn or open the vanilla area manager from it.

## Copy one hour

1. Select the source hour.
2. Click `Copy hour`.
3. Select another hour or pawn.
4. Click `Paste hour` and confirm the message.

Paste replaces the target hour's focus. Entries not in the target's work list or not capable are omitted. If none are valid, the previous focus is preserved.

## Save and load a focus preset

1. Click `Save preset`.
2. Enter a name and save.
3. Select another pawn and click `Load preset`.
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
