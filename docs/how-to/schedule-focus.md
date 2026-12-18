---
title: schedule-focus
owner: TBD
sources:
  - docs/how-to/schedule-focus.md
verified: 9ba4402
status: stale
---

# How to configure hourly focus

Last reviewed: **2026-12-17** (rounds 22-26, zone phase 1 and preset widening).


Use this when a pawn should prioritize specific WorkTypes during one hour without changing their saved work order.
The pawn detail tabs are **Work**, **Schedule** (and **Equipment** when the equipment system is enabled).
The **Schedule** tab is a mosaic of four panel modules: **Schedule hours** on top, **Priorities** and **Remaining** as two separate panels below, and **Zone** at the bottom (the Zone module is itself split into aligned **Map zones** and **Assignment** panels).

## Set the number of priority columns

1. Open **Mod settings → General → Work Control**.
2. Use **Focus priority columns** (range 1..8, default 3).
3. The change applies immediately to the Focus editor, presets and the runtime overlay.

Reducing the number never deletes stored focus: entries beyond the new column count are ignored (the
editor shows a notice listing how many) and become active again if the column count grows.

## Focus an hour

1. Open the pawn detail panel and select **Schedule**.
2. Click the target hour in the **Focus** hour row (right click clears that hour).
3. Click **Add work** (the first action button) to open the searchable WorkType picker panel
   (search text, tooltips, skill name+level, passion) and add a WorkType to the next priority slot.
4. Drag priority rows to reorder them (the first row is highest); the list is numbered 1..N.
5. Right click a priority row to remove its focus.

There is no Focus brush button and no left-click paint: priorities are added from the picker,
reordered by drag and removed by right click. Every add/reorder/erase writes the hour override
immediately; there is no apply button and the colonist's vanilla work list is never touched.
The runtime overlay applies the new effective order at the next hour boundary.

## Read the layout

The Focus area is split into a **Priorities** panel (focus rows + actions column) and a
separate **Remaining** panel.

- The **Focus header** shows the hour arrows with the `HH:00` label between them and one
  priority-slots label, `available/columns available slots` (localized
  `ScheduleFocus.AvailableSlots`, format `{0}/{1} available slots`, e.g. `2/3 available
  slots`; tooltip lists used, total and available slots). The
  explanatory text is a tooltip on the **Focus** title and on the `Focus` label of the hour
  row: focus prioritizes work for the selected hour only and never edits vanilla priorities.
- The actions column stacks six buttons with **Add work** first, followed by `Clear hour`,
  `Save preset`, `Load preset`, `Clipboard` and `Clear all`.
- Only filled **priority rows** are drawn, numbered 1..N like the Work tab list, and are
  drag-reorderable; the **Priorities** title tooltip explains drag reorder and right-click
  removal. Right click removes a row.
- The **Remaining after prioritized** area lists the works done after the prioritized
  N (works not in the priority columns, in the pawn's base work order) and keeps counting
  from there (the first remaining row is the configured priority column count + 1). Each row shows the number,
  the WorkType name over the full row width, the passion icon and only the skill level over
  the WorkType color fill; hovering shows the WorkType tooltip with description, level and
  skill name, passion, all relevant skills and WorkGivers.
- The **Schedule hours** module draws the title, `Load`/`Save` and the assignment brush on
  one title row (the brush drops first when the row narrows, then the buttons); its label
  gutter is measured (40-120 px, sized with the ellipsis slack so labels are never cut) and
  hour columns are flexible, and it shows the current
  hour with vertical edge bars colored by the pure 24h gradient (blue/violet night →
  orange/yellow day → blue/violet night). Its paint hint is a tooltip on the **Schedule**
  title; there is no inline hint label.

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

The **Zone** module is the third module inside the **Schedule** tab (there is no separate Zone tab) and uses two aligned panels:

- **Map zones** (left): pick the map, search zones, and create, rename or delete allowed zones. Each row shows a color swatch, the ellipsized name with a tooltip, and how many pawns use the zone (saved bindings plus live map restrictions). Clicking a row assigns that zone to the selected pawn.
- **Assignment** (right): shows the selected pawn's current zone on this map; use the zone selector to change it or `Unrestricted` to clear it. `Apply to all pawns in map` is one-shot bulk assignment of the selected pawn's current zone to every pawn on the map. If the saved area is missing, a warning keeps the saved reference.

`Rename` and `Delete` apply only to allowed zones. `New` creates an allowed area through the map's area manager (with a unique name; disabled at the allowed-zone limit). Deleting opens a confirmation that lists affected pawns and lets you reassign them to `Unrestricted` or another zone before the area is removed, so no saved binding points at a deleted area.

## Copy one hour

1. Select the source hour.
2. Click `Clipboard` and choose `Copy hour`.
3. Select another hour or pawn.
4. Click `Clipboard` and choose `Paste hour`; the result is reported in a message.

Paste replaces the target hour's focus. Entries not in the target's work list or not capable are omitted. If none are valid, the previous focus is preserved.

## Save and load a focus preset

1. Click `Save preset`.
2. Enter a name and click `Save` (Enter confirms; Esc closes; an empty name disables saving).
3. Select another pawn and click `Load preset`.
4. Choose the preset with a click then `Load` or double-click (Up/Down moves the selection,
   Enter loads the selected row; `Delete` asks for confirmation in the dialog); valid entries
   are applied and invalid entries are reported.

Presets contain only 24 hours × up to 8 ordered WorkTypes. They do not contain pawns, maps, schedules or apparel policies.

## Verify

- The target pawn's saved work order is unchanged.
- Focus applies at the next hour boundary, not immediately.
- Sleep, food and recreation are not interrupted.
- Copying an empty hour is rejected.
- All-invalid paste preserves the previous focus.
- Reducing Focus priority columns ignores overflow without deleting it.
- See `docs/reference/schedule-focus.md` for fields and `docs/reference/ui-layout-rules.md` for layout constraints.
