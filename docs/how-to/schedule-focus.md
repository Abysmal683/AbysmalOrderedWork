---
title: schedule-focus
owner: TBD
sources:
  - docs/how-to/schedule-focus.md
verified: 9ba4402
status: stale
---

# How to configure hourly focus

Last reviewed: **2026-12-21** (rounds 22-33: zone permissions/preview, safe-zone threat gating/logging, Work Control zone paint, scrollable zone picker).


Use this when a pawn should prioritize specific WorkTypes during one hour without changing their saved work order.
The pawn detail tabs are **Work**, **Schedule** (and **Equipment** when the equipment system is enabled).
The **Schedule** tab is a mosaic of four panel modules: **Schedule hours** on top, **Priorities** and **Remaining** as two separate panels below, and **Zone** at the bottom (the pawn-only Zone module is split into aligned **Zone** and **Safe zones** columns; global zone management lives in the Zone Manager window).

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

## Manage global zones (Zone Manager)

1. Click **Zones** (`OrderedWork.Zone.Open`) next to **Equipment** in the Work Control top bar, or the **Zones** button in the pawn Details **Equipment** tab (which preselects the pawn's map).
2. Pick the map in the top row. The list shows the map's Home and player-created allowed areas plus global zone definitions (including vanilla `Area 1`) with their color swatch, name and used-by pawn count on that map. Technical vanilla areas (BuildRoof, NoRoof, SnowOrSandClear, PollutionClear, etc.) are excluded and never assignable; a separate optional view is deferred. Zones without an area on the selected map are hidden; selecting or hovering a row previews its cells on the map and the tooltip shows the area size in cells. A red border means the area exists on this map but has zero cells.
3. Type a name in the search box and click **New** to create a zone; `New` is enabled only when the text is a valid, unused name (a global definition plus an allowed area on the selected map).
4. Select a zone and use **Rename** (inline edit in the row, Save/Cancel), **Color**, **Delete**, **Expand**, **Reduce** or **Invert**. Home only supports Expand/Reduce/Invert (no Rename, Delete or Color); other allowed zones support all six actions. Selecting a zone only marks and previews it; it never assigns the pawn. Right-click a zone row for a menu with every applicable action plus **Make safe zone**/**Remove safe zone** and **Assign to all pawns in map**; double-click a row toggles its safe-zone membership. Allowed-area rows without a definition (including `Area 1`) are promoted to a global definition on Rename, Color or safe-zone add, so they become normal editable zones.
5. **Color** opens the game color picker (HSV wheel plus the 8-color palette); clicking the row swatch opens the same picker. Saving recolors the global definition and every matching map area; a definition-less allowed-area row is promoted first (SetAreaColor is only a fallback).
6. **Expand**/**Reduce** are enabled for an allowed or Home area on the currently viewed map (`CanUseAreaActions`), use the vanilla area designators (allowed: `Designator_AreaAllowed.selectedArea` + `Designator_AreaAllowedExpand`/`Clear`; Home: `Designator_AreaHomeExpand`/`Clear`) with selected-designator verification, shrink the window to a small status bar while the designator is active and return automatically when it ends (right-click or Esc cancels the designator). **Invert** also requires the current map, inverts the allowed or Home area directly and keeps the window open with refreshed data.
7. **Delete** opens a confirmation listing affected pawns; reassign them to `Unrestricted` or another zone, then delete. The global zone definition is removed when no map uses it.

The window is resizable and draggable and stays non-modal, so the camera and time keys keep working while it is open; mouse-wheel camera zoom also works while the Equipment Editor and Details dialogs are open. Zone definitions are global logical keys (`Config/OrderedWork/zones/*.json`, key/label/color) resolved to each map's allowed area by name.

## Assign a zone to a pawn

The **Zone** module inside the **Schedule** tab (there is no separate Zone tab) is pawn-only now; global zone management lives in the Zone Manager.

- Left column: choose the map, then use the zone selector to assign an allowed area to the selected pawn (only Home and player allowed areas are offered). **Right-click** the selector (or use `Clear restriction` in its menu) to clear the restriction; there is no separate `Unrestricted` button. `Apply to all pawns in map` assigns the selected pawn's current zone to every pawn on that map. If the saved area is missing, a warning keeps the saved reference.
- Right column **Safe zones**: `Inherit global` shows the effective list for this map name (default `[Home]` when unset; an explicit stored empty list stays empty) read-only. `Own list` uses this pawn's own list: label-only rows up to 5, left-drag to reorder and right-click to remove (no per-row up/down/remove buttons), with the `Add (n/5)` picker kept (Home, definitions and allowed areas promoted on add).

## Configure safe zones

1. In the **Zone Manager** select the map and use the **Safe zones — {map}** section to build that map name's order: a map without a stored list starts with the default Home entry (explicit empty stays empty; Home is addable/resolvable), `Add (n/5)` adds up to 5 zones (Home, definitions, or allowed areas promoted on add), and rows have no per-row buttons: left-drag a row to reorder, right-click or double-click to remove (parent window drag is blocked while dragging rows). A row keeps the default border when the zone resolves to an area on this map and turns red only when no area is assigned on this map (blue removed); hovering previews its cells and explains the state with the stored key and map name. The list refreshes when switching maps and zones missing on that map are hidden.
2. Lists are stored per map name, so another map keeps its own order; the same map name shares one list. Stored empty lists are preserved and a legacy global list migrates to the current map only.
3. Optional per pawn: open **Details → Schedule → Zone → Safe zones** and switch to `Own list` (rows left-drag reorder and right-click remove; `Add (n/5)` remains), or keep `Inherit global` to read the effective map list.
4. Tune the safety weights in **Mod settings → General → Safe zones** (danger 40, temperature 25, environment 15, distance 20 by default; 0..100 each).
5. Downed pawns, drafted pawns, prisoners, pawns in a mental state and world/caravan pawns are never moved automatically. Assignments only happen with a cause: a safe current zone is left alone, and an unsafe current zone or a pawn outside its safe-zone list changes only when a real threat need exists (a calm periodic/load check does nothing; explicit `ApplySafeZone` API calls still apply). Enable **Mod settings → General → Diagnostics → Safe zones** (`OrderedWorkLogCategory.SafeZone`) to log trigger, evaluation, assignment and skip reasons with a per-trigger summary.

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
