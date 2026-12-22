---
title: schedule-focus
owner: TBD
sources:
  - docs/how-to/schedule-focus.md
verified: 9ba4402
status: stale
---

# How to configure hourly focus

Last reviewed: **2026-12-22** (rounds 22-38: zones/safe zones, pickers, threat gating, calm/draft restore, global default and per-pawn overrides; Round 39: layered safe-zone overrides per save; Round 40: map id 0 valid with -1 unset and legacy 0 migration, source map cannot use or keep a map override, safe-zone candidates aggregated from all maps, always-interactive enable switch with map label; Round 41: safe-zone candidate picker, zone-list deselect; Round 42: Zone Manager panel reorder, uniform inheritance scope with no auto-isolation, follow-map-view camera switch, single header row; Round 43: unified scope/source control, deterministic scope menu with override toggle, contextual two-phase resets and source-heir choices only while inheriting, right-click removal (hover × removed), full-width title and adjusted header/map-row widths; Round 44: scope/source control opens the standard `Dialog_SafeZoneScopePicker` with action buttons (override toggle, Reset all overrides, Reset pawns, Reset maps), source-heir list only while inheriting, current-map reset removed and `ResetAllPawnOverrides` added; dynamic title/chip width allocation via `AllocateSafeZoneHeaderWidths`; Round 45: the safe-zone title is measured with the bold style (`WorkPanel.MeasureBoldWidth`) and the scope control with the normal row style (`WorkPanel.MeasureRowWidth`) before allocation; Round 46: per-pawn per-map safe-zone override blocks carry `enabledOverride`, legacy pawn-wide fields migrate once to loaded-map entries, normal zones inherit the principal map by area name unless overridden, Details Zone uses `Dialog_PawnZoneScopePicker` + Clipboard/Reset overrides, Zone Manager scope picker adds Reset pawn overrides on this map, map id 0 valid in zone binding upsert, and bold title measurement applies to Details Zone/Focus/Priorities/Schedule hours; suite 287).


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
2. Pick the map in the top row. The left panel runs map row (map selector + session-only `Follow map view: On/Off` switch, default OFF), search + `New`, zone actions row, zone list, then the bottom Safe zones section. With `Follow map view` ON, selecting another panel map moves the game camera to that map (`CameraJumper.TryJump(map.Center, map)`); turning it ON jumps immediately to the selected map when it is not already the current map, and OFF leaves the camera untouched. The list shows that map's live Home and player-created allowed areas (including vanilla `Area 1`/`Area 2`/`Area 3`) with a color swatch read live from the area, its name and its used-by pawn count on that map. Zones are map areas: the same zone name may exist on different maps. Technical vanilla areas (BuildRoof, NoRoof, SnowOrSandClear, PollutionClear, etc.) are excluded and never assignable; a separate optional view is deferred. Selecting or hovering a row previews its cells on the map and the tooltip shows the area size in cells. A red border means the area exists on this map but has zero cells.
3. Type a name in the search box and click **New** to create a zone; with empty text **New** stays enabled and creates the next free vanilla-style default name (`Area 1`, `Area 2`, ...), while entered text is used when it is a valid name not already used on the selected map (the new allowed area is created on that map only). The **New** tooltip explains both paths.
4. Select a zone and use **Rename** (inline edit in the row, Save/Cancel; the rename field gets keyboard focus immediately so you can type right away), **Color**, **Delete**, **Expand**, **Reduce** or **Invert**. Click the selected row again, click the empty list area below the rows or press Esc to clear the selection (Esc clears the selection first and only closes the window when nothing is selected); with no selection those actions stay disabled with a `Select zone first.` tooltip. Home only supports Expand/Reduce/Invert (no Rename, Delete or Color); other allowed zones support all six actions. Selecting a zone only marks and previews it; it never assigns the pawn. Right-click a zone row for a menu with every applicable action plus **Make safe zone**/**Remove safe zone** and **Assign to all pawns in map**; double-click a row toggles its safe-zone membership. Rename edits the actual area label on that map and follows it in stored bindings and in the safe-zone name list; while the rename field is focused, Enter saves the rename and consumes the event so the window does not accept/close; Esc cancels it (the field tooltip says so), and Esc keeps its normal window behavior once the field loses focus.
5. **Color** opens the game color picker (HSV wheel plus the 8-color palette); clicking the row swatch opens the same picker. It starts from the area's current color and saving writes the area color directly (`Area_Allowed.SetColor`), so vanilla and Ordered Work stay in sync; every swatch, cell and preview always shows the live area color.
6. **Expand**/**Reduce** are enabled for an allowed or Home area on the currently viewed map (`CanUseAreaActions`), use the vanilla area designators (allowed: `Designator_AreaAllowed.selectedArea` + `Designator_AreaAllowedExpand`/`Clear`; Home: `Designator_AreaHomeExpand`/`Clear`) with selected-designator verification, shrink the window to a small status bar while the designator is active and return automatically when it ends (right-click or Esc cancels the designator). **Invert** also requires the current map, inverts the allowed or Home area directly and keeps the window open with refreshed data.
7. **Delete** opens a confirmation listing affected pawns; reassign them to `Unrestricted` or another zone, then delete the actual area on that map. When no pawn uses the zone the reassign selector stays visible but disabled (its tooltip says reassignment is not needed).

The window is resizable and draggable and stays non-modal, so the camera and time keys keep working while it is open; mouse-wheel camera zoom also works while the Equipment Editor and Details dialogs are open. Zone identity is the map's own areas; the old global zone definition files (`Config/OrderedWork/zones/*.json`) are only read as a legacy cache for migrating old saves and are never written.

## Assign a zone to a pawn

The **Zone** module inside the **Schedule** tab (there is no separate Zone tab) is pawn-only now; global zone management lives in the Zone Manager.

- Left column: choose the map; the normal-zone selector shows `Principal: {0}` on the resolved principal/source map, `Own override: {0}` for a per-map override, `Inherited: {0}` when this map inherits the principal map's zone by area name, or the live area/`Unrestricted` label. Clicking opens assign (`Return to inherit`, `Unrestricted`, Home/player allowed areas); right-click returns an override to inherit only. Assigning on the principal map writes the principal base inherited by other maps by area name; assigning on another map writes that map's override (map id 0 is valid). `Clipboard` opens a FloatMenu with `Copy zone config` / `Paste zone config` (copy/paste the pawn's full zone configuration: per-map normal-zone bindings, per-map own safe-zone lists with enabled overrides, legacy enable override; paste keeps `safeZoneRestore` memories and applies the effective normal zone live; `No copied zone configuration.` when empty). `Reset overrides` beside it is two-phase (confirm within 5 s) and clears this pawn's normal-zone per-map overrides keeping the principal base, its safe-zone per-map lists/enabled states and legacy fields, refreshing the live restriction. `Apply to all pawns in map` was removed. If the saved area is missing, a warning keeps the saved reference.
- Right column **Safe zones**: bold header only (there is no `Open Zone Manager` button here). The scope control shows `Inherit` or `Own`; clicking it opens `Dialog_PawnZoneScopePicker` (title `Pawn safe-zone scope`, draggable, non-resizable) with the per-map override toggle (`Use own override for this map` / `Disable override (inherit)`) and two-phase `Reset this pawn's overrides on this map` (clears this pawn's safe-zone map entry and normal-zone override for that map only). `Inherit` shows the map's effective configuration read-only inline: effective name list (default `[Home]` when unset, explicit empty stays empty) and `Inherited: On/Off`. `Own` copies the effective map list and enabled state into this pawn's per-map override, shows the `Safe zones: On/Off` switch (per-map `enabledOverride`), and shows label-only own rows up to 5 zone names reordered with the shared drag ghost and tooltip, removed by right-click (double-click no longer removes); `Add (n/5)` opens the standard candidate picker over Home and allowed areas of every loaded map (one two-line row per unique zone name, map labels on the second line and in the wrapped tooltip; search, Up/Down, Enter, no initial selection, draggable, not resizable, 10 rows then scroll).

## Configure safe zones

1. In the **Zone Manager** select the map and use the **Safe zones** section. Its single 22 px header row allocates width dynamically: the title takes its preferred width (minimum 56 px) and the unified scope/source control its preferred width; the title shrinks only while the long control text needs room and recovers to preferred when the control fits, with extra space going to the control (Round 45 measures the title with the bold style `WorkPanel.MeasureBoldWidth`, matching the bold title render, and the control with `WorkPanel.MeasureRowWidth`). The control shows the inherited source map name while inheriting, or `Own for this map` while overriding without showing the source name. Clicking it opens the standard `Dialog_SafeZoneScopePicker` (`Safe zone scope`, draggable and non-resizable) with action buttons for the override toggle (`Use own override for this map` / `Disable override (inherit)`; disabled on the source map with `Source map cannot use an override`), `Reset everything`, `Reset all pawn overrides`, `Reset pawn overrides on this map` (R46 map-scoped pawn reset) and `Reset all map overrides`, plus a source-map list only while inheriting (default automatic first settlement/player-home map, stored as -1; map id 0 is a normal selectable map; stored choice wins while accessible, fallback shows the `!` warning and the control shows the resolved map used instead). An optional fallback `!` warning shows only while inheriting, then `Add (n/5)` and the `Safe zones: On/Off` switch. `Add (n/5)` opens the standard safe-zone candidate picker (search, Up/Down, Enter, no initial selection, draggable, not resizable, 10 rows then scroll) listing one 44 px two-line row per unique zone name aggregated from **every loaded map** (Home plus allowed areas, deduped case-insensitively, already-present names filtered; second line and wrapped tooltip show the map labels containing it; technical vanilla areas are never offered). **Override toggle**: enabling creates this map's override by copying the inherited effective list and enabled default; disabling returns to inherit. The source map cannot use an override. Uniform inheritance: a map with no override (including the source map) edits the global default for every inheriting map — no override is auto-created; only an active `Own for this map` override isolates list and enable edits to that map. Lists hold up to 5 logical zone names (default `[Home]` when unset; explicit empty preserved). Rows are label-only with the full padded row width: drag a row (shared drag ghost with the row tooltip) to reorder; remove with right-click (double-click no longer removes; parent window drag is blocked while dragging rows). A row keeps the default border when a zone with that name exists on the current map and turns red with a tooltip naming the missing zone when it does not; hovering previews its cells on the map.
2. The **Safe zones: On/Off** switch in the header is always interactive and follows the same scope: on an inheriting/source map it edits the global default for inheriting maps and pawns, and on an `Own for this map` override it edits that map's `enabledDefault`; it never auto-creates an override. The tooltip names the scope and map. **Mod settings → General → Safe zones** has the bound checkbox `Enable safe zones (global default)`. Both read/write the per-save default (`safeZoneDefaultEnabled`, seeded once from legacy ModSettings `safeZonesEnabled`) and notify the service immediately. Inheriting pawns follow it without deleting zone lists or remembered areas; triggers are skipped and logged as `disabled=true reason=global_default` only when no enabled source exists (global default off, no map unique enabled, no pawn explicit On). Explicit per-pawn per-map enabled overrides still win.
3. **Reset actions** in the same scope picker: `Reset everything` (enabled when any map or pawn override exists; clears map unique blocks plus pawn per-map/legacy own lists, enabled states and normal-zone per-map overrides through `ResetAllOverrides`/`ResetEverything`), `Reset all pawn overrides` (enabled when any pawn override exists; clears pawn own lists, enabled states and normal-zone per-map overrides through `ResetAllPawnOverrides`), `Reset pawn overrides on this map` (enabled when `HasPawnOverridesOnMap` finds any pawn with a per-map safe-zone entry or normal-zone override on the selected map; clears those map-scoped records through `ResetAllPawnOverridesOnMap` and refreshes live normal zones for pawns on that map) and `Reset all map overrides` (enabled when any map override exists; clears all valid map blocks via `ResetAllMapOverrides`). Each is two-phase inside the picker: selecting it arms the option with an armed tooltip, and selecting the same option again within 5 seconds (the label switches to `Confirm ...`) clears only that layer and reports the reset count; the picker closes after a reset or map pick. Disabled reset options stay visible with no action, and `Reset this map's override` was removed because disabling the override returns to inherit. Without using a reset, toggling the default never changes explicit per-pawn overrides.
4. The list stores logical zone names, so every map resolves the same names by its own area labels (trimmed, case-insensitive): a map that lacks one of the named zones shows it red there while other maps keep using it. Old per-map lists and per-pawn lists from earlier versions migrate to names/loaded-map entries automatically; a legacy shared `safe-zones.json` is copied into the current save once and never shared with other saves; stored empty lists are preserved.
5. Optional per pawn: open **Details → Schedule → Zone → Safe zones**; the scope control (`Inherit`/`Own`) opens `Dialog_PawnZoneScopePicker` for the per-pawn per-map override toggle and two-phase `Reset this pawn's overrides on this map`. Inheriting shows the map's effective list and `Inherited: On/Off` read-only; `Own` creates the pawn's per-map override block (`names` + `enabledOverride`) and shows the `Safe zones: On/Off` switch and editable own list (`Add (n/5)` opens the same candidate picker, shared drag ghost reorder, right-click remove). Per-map enabled overrides are stored on `PawnSafeZoneList.enabledOverride` (policy schema 7); legacy pawn-wide safe-zone fields migrate once to loaded-map entries and stay fallback without a per-map entry. The left Zone column handles normal zones: `Principal`/`Own override`/`Inherited` state selector, `Clipboard` full pawn config copy/paste, two-phase `Reset overrides` for all overrides of this pawn; normal zones inherit the resolved principal/source map by area name unless overridden.
6. Tune the safety weights in **Mod settings → General → Safe zones** (danger 40, temperature 25, environment 15, comfort 15, distance 20 by default; 0..100 each, normalized over their total of 115). The comfort weight values bigger and richer areas: area cells, buildings, beds, items and food stacks all raise the score, and an area with an enemy inside is heavily penalized (×0.25) and never counts as safe; on an equal score the area with more food wins, then the richer comfort, then the earlier list entry.
7. Prisoners, world/caravan pawns and drafted pawns are not assigned; mental, downed and incapable pawns now also receive the allowed area so they head to the safe zone on recovery (a drafted pawn under safe mode is restored to its pre-safe area first). Assignments only happen with a cause: a safe current zone is left alone, and an unsafe current zone or a pawn outside its safe-zone list changes only when a real threat need exists (a calm periodic/load check does nothing; explicit `ApplySafeZone` API calls still apply). Only live hostile enemy pawns and manhunter pawns on the map count as threats (fires and non-pawn attack targets do not), and the threat snapshot is rebuilt on every trigger. When the danger ends (the map goes from threats present to none) the calm trigger restores the pawn's previous allowed area — or unrestricted when it had none — and clears the memory; a remembered area deleted in the meantime behaves like vanilla deletion (the pawn is left unrestricted instead of pointing at a dead area), and ineligible pawns keep their memory until eligible again (a drafted pawn's memory is kept through its draft restore so undrafting can reactivate). Drafting a pawn under safe mode restores its pre-safe remembered area immediately without clearing the memory (log `draft_restore`, `memoryKept=true`), and undrafting re-evaluates/reactivates it under a present threat respecting the effective enabled state (log `reactivate`); a pawn disabled by the effective default logs `skip=disabled`. Enable **Mod settings → General → Diagnostics → Safe zones** (`OrderedWorkLogCategory.SafeZone`) to log trigger, evaluation, assignment, draft restore, reactivation, calm restore (`from`/`to`) and skip reasons with threat counts, cache age, weights, candidate scores and a per-trigger summary.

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
