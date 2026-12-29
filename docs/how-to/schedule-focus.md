---
title: schedule-focus
owner: TBD
sources:
  - docs/how-to/schedule-focus.md
verified: 9ba4402
status: stale
---

# How to configure hourly focus

Last reviewed: **2026-12-25** (T1 scheduler full-schedule clipboard: Schedule hours title-row `Clipboard` FloatMenu with Copy/Replace for the pawn's complete 24-hour vanilla timetable, immediate full replacement through the existing live write path, sanitize fallback and session-only memory; suite 514; previous: rounds 22-45: zones/safe zones, pickers, threat gating, calm/draft restore, shared default and per-pawn overrides, scope picker/resets, dynamic header widths and bold title measurement, dead-helper cleanup; Round 46: per-pawn per-map override blocks with `enabledOverride`, normal-zone principal inheritance; Round 47: linked maps model replaces source-map inheritance — shared per-save safe config independent of any map, per-map link override, `Shared`/`Unique for this map` scope, scope picker without source heirs and disabled resets, pawn shared normal-zone assignment with per-map overrides, Details cleanup; Round 48: zones/safe-zone module legacy removal (no legacy saves accepted, schema 9), removed map-selector link checks/`UiMiniCheck`, Details switch rows with whole-pawn `Reset overrides`/`Clipboard`, global apply-all normal zone modal; Round 49: apply-all dialog renamed **Assign Area to All Colonists** (no Cancel — close via X/Esc; side-by-side equal-width **Assign all**/**Unlink & assign all** via `PresetDialogMetrics.SideBySideWidths`, explicit scope tooltips) and localized vanilla area default names (`AreaDefaultLabel` base via `ZoneAssignmentService.DefaultAreaName`/`ZonePolicyRules.NextDefaultAreaName`/`FormatDefaultAreaName`/`NormalizeAreaLabelFormat`, vanilla `AreaManager.TryMakeNewAllowed`); suite 288; Round 50: zones/safe-zone module refactored into partial files (`SafeZoneRules` `.Effective`/`.Scope`/`.Zones`, `SafeZoneService` `.Resolution`/`.Lifecycle`, `ZoneAssignmentService` `.Assign`/`.Resolve`, `Dialog_ZoneManager` `.List`/`.SafeZones`/`.MapActions`, `Dialog_WorkControlDetails.Zone` `.Normal`/`.Safe`/`.Clipboard`) with shared helpers (`SafeZoneStore` lookups/effective helpers, `ZoneAssignmentService.IsUsablePawn`/`MatchesAreaIdentity`, `ZoneUiText`, `ZoneColorUi.UnrestrictedSwatch`, `ZoneManagerRects.RowSwatchRect`, `UiPresetDialog.DrawMessage`, scope-picker `TwoPhaseLabel`/`ResetTooltip`) and dead code removed (`ZoneDefinitionStore.cs` deleted, `ZoneDefinition`/`FindDefinition`/`ResolveBindingZoneLabel`/label-only fallback/definitions plumbing removed from `ZonePolicyRules`, legacy `ResolveArea` overload, `SafeZoneStore`/`ZoneAssignmentService`/`UiSpacing`/`WorkPanel` dead members, dead key `AbysmalOrderedWork.Zone.Manager.SafeZoneDragTip`); behavior unchanged; suite 288; B1 strict active/visible safe-zone threats in resolved areas on standable cells with guarded visibility compatibility; B2 hunting 3-state policy; B3 Zones button relocation to Schedule Zone module beside the override switch (Equipment action removed; B3 follow-up restored direct Work Control top-bar Zones button next to Equipment); B4 anchors search/release refinements (route-corridor union, pending/worn no-downgrade, objective-anchor release, no objective-cell deposit); suite 327; module master switches T1/T2 docs sync (Focus tab path for priority columns, Zones tab root hierarchy and Advanced diagnostics path, focus-off/zones-off UI hiding and stored-data preservation); suite 336; measures-aesthetics T2/T3 standardize workspace input through UiWindowPolicy, use GameFont.Small measured Details navigation and add PawnPicker portraits; suite 356).


Use this when a pawn should prioritize specific WorkTypes during one hour without changing their saved work order.
The pawn detail tabs are **Work**, **Schedule** (and **Equipment** when the equipment system is enabled).
The **Schedule** tab is a mosaic of four panel modules: **Schedule hours** on top, **Priorities** and **Remaining** as two separate panels below, and **Zone** at the bottom (the pawn-only Zone module is split into aligned **Zone** and **Safe zones** columns; global zone management lives in the Zone Manager window). With the Focus tab `Enable focus planning` switch off, the Focus hour row and the **Priorities**/**Remaining** panels are hidden and **Zone** uses the freed space while stored focus plans stay saved. With the Zones tab `Enable zones system` switch off the whole **Zone** module is hidden; with the safe-zone root off (zones on) the right **Safe zones** column is hidden and the left **Zone** column uses full width.

## Set the number of priority columns

1. Open **Mod settings → Focus** (the `Scheduler / Focus` section; the `Enable focus planning` master switch above it must be on).
2. Use **Focus priority columns** (range 1..8, default 3).
3. The change applies immediately to the Focus editor, presets and the runtime overlay.

When `Enable focus planning` is off the section shows an inactive notice and hides the slider/note, hourly focus stops applying, active focus overlays are restored to the stored base order, and stored focus plans/presets stay saved; turn it back on to edit.

Reducing the number never deletes stored focus: entries beyond the new column count are ignored (the
editor shows a notice listing how many) and become active again if the column count grows.

## Focus an hour

1. Open the pawn detail panel and select **Schedule** (the **Focus** hour row is hidden while `Enable focus planning` is off).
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
- The **Schedule hours** module draws the title, `Load`/`Save`, the `Clipboard` button
  and the assignment brush on one title row (the brush drops first when the row narrows,
  then `Clipboard`, then `Load`/`Save`); its label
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

1. Open the pawn's **Details → Schedule** tab and click **Zones** (`AbysmalOrderedWork.Zone.Open`) beside the normal-zone override switch in the left **Zone** column (it opens the Zone Manager preselected to the pawn's map and is disabled when no map is available). This Schedule Zone module button stays; the Equipment details actions no longer include a Zones button (B3), while the direct Work Control top-bar **Zones** button next to Equipment is available again (B3 follow-up). Global zone and safe-zone controls are hidden while `Enable zones system` is off in **Mod settings → Zones**; the safe-zone section and controls are hidden while `Enable safe zones` (child root) is off.
2. Pick the map in the top row. The map row has the map selector and a session-only default-OFF `Follow map view` switch (the link mini check was removed in Round 48). With `Follow map view` ON, selecting another panel map (or turning it ON while the selected map is not current) moves the camera to that map (`CameraJumper.TryJump(map.Center, map)`); OFF leaves the camera untouched. Below run search + `New`, the six zone actions (rename/color/delete/expand/reduce/invert), the global **Assign Area to All Colonists** action row (modal `Dialog_ZoneManagerApplyAllNormalZone`: pick an area of the current map including Unrestricted; no Cancel button — close via X/Esc; side-by-side equal-width **Assign all** and **Unlink & assign all** buttons with explicit scope tooltips: **Assign all** changes the shared pawn normal zone on a linked map so linked maps follow and changes only that map on an unlinked map, while **Unlink & assign all** unlinks and assigns only this map; warnings/tooltips), the live zone list and the bottom **Safe zones** section.
3. The zone list shows the selected map's Home and player-created allowed areas (including vanilla `Area 1`/`Area 2`/`Area 3`) with a color swatch read live from the area, its name and used-by count. Zones are map areas: the same zone name may exist on different maps. Technical vanilla areas (BuildRoof, NoRoof, SnowOrSandClear, PollutionClear, etc.) are excluded and never assignable. Selecting or hovering previews its cells on the map and the tooltip shows the area size in cells; a red border means the area exists on this map but has zero cells.
4. Type a name in the search box and click **New**: empty text creates the next free localized vanilla-style default name from RimWorld's `AreaDefaultLabel` base (`Area 1`, `Area 2`, ... in English; `Área 1`, ... in Spanish/ES-LatAm) via `ZoneAssignmentService.DefaultAreaName`/`ZonePolicyRules.NextDefaultAreaName`/`FormatDefaultAreaName`/`NormalizeAreaLabelFormat` and vanilla `AreaManager.TryMakeNewAllowed`, unique within the map; entered text is used when valid and free on the selected map.
5. Select a zone and use **Rename** (inline edit, Enter saves and consumes the event so the window stays open, Esc cancels), **Color**, **Delete**, **Expand**, **Reduce** or **Invert**. Click the selected row again, click the empty list area below the rows or press Esc to clear the selection (Esc clears first, closes only when nothing is selected); without a selection those actions stay disabled with `Select zone first.`. Home supports only Expand/Reduce/Invert; other allowed zones support all six actions. Selecting never assigns a pawn. Right-click a row for every applicable action plus **Make safe zone**/**Remove safe zone** and **Assign to all pawns in map**; double-click toggles safe-zone membership. Rename edits the actual area label; color uses the game color picker (HSV wheel plus 8-color palette) from `Color` or the swatch and writes the live `area.Color`, staying bidirectional with vanilla. Expand/Reduce minimize the window to a small bar while the vanilla designator works and restore automatically; Invert keeps the window open. Delete opens a confirmation listing affected pawns; reassign them to `Unrestricted` or another zone, then delete the actual area (with zero affected pawns the reassign selector stays visible but disabled).

The window is resizable and draggable and stays non-modal through `UiWindowPolicy.ApplyWorkspace`, so vanilla camera pan/zoom and time speed/pause keys behave exactly as with no panel open; the Equipment Editor and Details use the same policy and text focus guard. Zone identity is the map's own areas; old `Config/AbysmalOrderedWork/zones/*.json` files are no longer read or written since Round 50 deleted `ZoneDefinitionStore`.

## Assign a zone to a pawn

The **Zone** module inside the **Schedule** tab is pawn-only; global zone management lives in the Zone Manager.

- Left column **Zone**: choose the map on the title row (no link check since Round 48). The normal-zone per-map override is a switch row `Unique for this map: On/Off` (`SafeZoneRules.ResolveNormalZoneOverrideSwitch`/`FormatSwitchLabel`; `ZoneAssignmentService.ToggleNormalZoneLink`) laid out horizontally beside the **Zones** button that opens `Dialog_ZoneManager` for the selected/pawn map (`ZoneManagerMetrics.DetailsZoneRowWidths`, `UiFlex.Columns`, `UiButtonBar.ButtonEllipsis`). The normal-zone selector shows `Linked: {0}`, `Unique for this map: {0}` or the live area/`Unrestricted` label. Clicking opens assign (`Link to shared zone` when overridden, `Unrestricted`, Home/player allowed areas); right-click relinks an override to the shared zone. Assigning without an override sets the pawn's shared normal-zone assignment inherited by every linked map by area name; unlinking a map copies that assignment into a per-map override (including explicit none) that can be edited independently. `Clipboard` opens a FloatMenu with `Copy zone config` / `Replace zone config` (copies the pawn's shared normal zone, per-map normal overrides and per-map own safe-zone lists with enabled overrides; replace keeps `safeZoneRestore` memories and applies the effective normal zone live; `No copied zone configuration.` when empty). `Reset overrides` beside it is two-phase (confirm within 5 s), is directly visible, is disabled when the pawn has nothing to reset, clears every override of this pawn (normal-zone per-map overrides, safe-zone per-map lists/enabled states) and keeps the shared normal-zone base. `Apply to all pawns in map` is removed. If the saved area is missing, a warning keeps the saved reference.
- Right column **Safe zones**: bold header only. The per-map own override is a switch row `Own override: On/Off` (`SafeZoneRules.ResolvePawnSafeZoneOwnSwitch`/`TogglePawnSafeZoneMode`/`FormatSwitchLabel`; `SafeZoneStore.SetPawnMapMode`). `Inheriting` shows the map's effective safe-zone list read-only inline (default `[Home]` when unset, explicit empty stays empty). `Own` copies the effective map list and enabled state into this pawn's per-map override and shows the `Safe zones: On/Off` enable switch plus editable label-only own rows up to 5 names reordered with the shared drag ghost and tooltip, removed by right-click, and `Add (n/5)` opening the standard candidate picker over Home and allowed areas of every loaded map (one two-line row per unique zone name, map labels on the second line and wrapped tooltip; search, Up/Down, Enter, no initial selection, draggable, non-resizable, 10 rows then scroll). The per-map reset button and `Dialog_PawnZoneScopePicker` were removed in Round 48.

## Configure safe zones

1. In the **Zone Manager** select the map and use the **Safe zones** section. Every map is **linked by default** to one per-save shared config: the shared safe-zone list (up to 5 names; unset defaults to `[Home]`, explicit empty stays empty) and the shared enabled default. Editing a linked map changes that shared config for every linked map. Unlink any map (through the scope picker's toggle) to give it a unique config copied from the shared list + enabled default; edits on an unlinked map stay isolated. There is no source map and no source-map fallback warning.
2. The single 22 px header row allocates width dynamically: the title takes its preferred width (minimum 56 px) and the unified scope control its preferred width; the title shrinks only while the control text needs room and recovers once it fits (bold-measured title, normal-measured control). The scope control shows `Shared` or `Unique for this map` and opens the standard `Dialog_SafeZoneScopePicker` (draggable, non-resizable) with action buttons for the link/override toggle (`Link this map to shared config` / `Unlink this map (unique for this map)`) and the two-phase resets `Reset everything`, `Reset all pawn overrides`, `Reset pawn overrides on this map` and `Reset all map overrides`; each reset is disabled (with `There is nothing to reset.`) while its layer has nothing to reset. Next to it sit `Add (n/5)` and the always-interactive `Safe zones: On/Off` switch (on a linked map it edits the shared enabled default; on an unlinked map it edits that map's unique enabled default). `Add (n/5)` opens the standard safe-zone candidate picker (search, Up/Down, Enter, no initial selection, draggable, non-resizable, 10 rows then scroll) listing one 44 px two-line row per unique zone name aggregated from every loaded map (Home plus allowed areas, deduped case-insensitively, already-present names filtered; second line and wrapped tooltip show map labels; technical vanilla areas never offered).
3. Rows are label-only with the full padded row width: drag a row (shared drag ghost with the row tooltip) to reorder; remove with right-click only (double-click no longer removes, no hover ×; parent window drag is blocked while dragging rows). A row keeps the default border when a zone with that name exists on the current map and turns red with a tooltip naming the missing zone when it does not; hovering previews its cells on the map.
4. The per-save shared config is stored in `AbysmalOrderedWorkGameComponent` (`safeZoneNames` + `safeZoneDefaultEnabled`, default off, no ModSettings seeding); each unlinked map stores a `SafeZoneMapOverride` in `safeZoneMapOverrides`. The zones/safe-zone module no longer accepts legacy saves (breaking): old `safe-zones.json` layouts, schema/pawn migrations, legacy pawn-wide fields and retired source-map fields are removed; policy schema is 10 (schema 10 adds additive `pendingWorkRestore`). Stored empty lists are preserved and unset resolves to `[Home]`.
5. Optional per pawn: open **Details → Schedule → Zone**. The left **Zone** column has the normal-zone per-map override switch row `Unique for this map: On/Off` plus the directly visible `Clipboard` and whole-pawn two-phase `Reset overrides`. On the right **Safe zones** column, the per-map own override is a switch row `Own override: On/Off`; Inheriting shows the map's effective list read-only; Own creates the pawn's per-map override block (`names` + `enabledOverride`), shows the `Safe zones: On/Off` enable switch and editable own list (`Add (n/5)` opens the same candidate picker, shared drag ghost reorder, right-click remove). Per-map enabled overrides live on `PawnSafeZoneList.enabledOverride` (policy schema 10); the per-map reset button and `Dialog_PawnZoneScopePicker` were removed in Round 48.
6. The **Safe zones: On/Off** switch in the Zone Manager header is always interactive and follows the map link: linked maps edit the shared enabled default, unlinked maps edit their unique enabled default. **Mod settings → Zones** has the root hierarchy `Enable zones system` (top) > `Enable safe zones` (child), and beneath both the **Safe zones** section with the bound checkbox `Enable safe zones (inheriting default)` (existing `SafeZonesEnabled` key). The inheriting-default checkbox and the Zone Manager switch both read/write the per-save shared default (`safeZoneDefaultEnabled`, default off, no ModSettings seeding) and notify the service immediately. Inheriting pawns follow it without deleting zone lists or remembered areas; triggers are skipped and logged as `disabled=true reason=global_default` only when no enabled source exists (shared default off, no map unique enabled, no pawn explicit On). Explicit per-pawn per-map enabled overrides still win. Turning `Enable safe zones` off keeps normal zones active, hides safe-zone UI and makes triggers/evaluation/application no-ops while preserving stored safe config/lists; turning `Enable zones system` off hides all child zone controls and suspends both normal and safe zones without deleting stored data.
7. Tune the safety weights in **Mod settings → Zones → Safe zones** (visible while both root switches are on; danger 40, temperature 25, environment 15, comfort 15, distance 20 by default; 0..100 each, normalized over their total of 115). Comfort values bigger and richer areas: area cells, buildings, beds, items and food stacks raise the score; an area with an enemy inside is multiplied by 0.25 and never counts as safe. On an equal score more food wins, then richer comfort, then the earlier list entry.
8. Prisoners, world/caravan pawns and drafted pawns are not assigned; mental, downed and incapable pawns receive the allowed area so they head to the safe zone on recovery (a drafted pawn under safe mode is restored to its pre-safe area first). Assignments only happen with a cause: a safe current zone is left alone, and an unsafe current zone or a pawn outside its safe-zone list changes only when a real threat need exists (a calm periodic/load check does nothing; explicit `ApplySafeZone` API calls still apply). Only live hostile enemy pawns and manhunter pawns on the map count as candidates, and the strict B1 active-threat gate requires the threat to be spawned and not dead or downed, awake (not sleeping or unconscious), not dormant or inactive, and visible or detected (invisible undetected enemies do not trigger; visible or detected enemies do, with guarded reflection over `InvisibilityUtility`/`CompSightstealer` and visible fallback when APIs are missing). The threat must stand on a standable cell inside a resolved eligible safe-zone area for that pawn (effective map default/override or its own safe list); if no candidate safe-zone area resolves, nothing triggers. Active threat points feed `EnemyInside`/danger scoring and the threat snapshot is rebuilt on every trigger. When the danger ends (threats present → none), the calm trigger restores the pawn's previous allowed area — or unrestricted when it had none — and clears the memory; a remembered area deleted meanwhile behaves like vanilla deletion (the pawn is left unrestricted instead of pointing at a dead area), and ineligible pawns keep their memory until eligible again (a drafted pawn's memory is kept through its draft restore so undrafting can reactivate). Drafting a pawn under safe mode restores its pre-safe remembered area immediately without clearing the memory (log `draft_restore`, `memoryKept=true`), and undrafting re-evaluates/reactivates it under a present threat respecting the effective enabled state (log `reactivate`); a pawn disabled by the effective default logs `skip=disabled`. Enable **Mod settings → Advanced → Diagnostics → Safe zones** (`AbysmalOrderedWorkLogCategory.SafeZone`) to log trigger, evaluation, assignment, draft restore, reactivation, calm restore (`from`/`to`) and skip reasons with active threat counts, `threatsInArea`/`threatsOutsideArea`/`threatsNonStandable`, excluded downed/sleeping/unconscious/inactive/hidden counts, cache age, weights, candidate scores and a per-trigger summary; verbose logging adds a `threat_filter` summary of excluded threats. While the zones system or the safe-zone root is off, safe-zone triggers/evaluation/application are no-ops: active safe assignments are released back to the remembered area or normal-zone binding (then the effective normal zone when zones are on) and stored safe config/lists are preserved for re-enable.

## Copy the full schedule

1. Open a colonist's **Details → Schedule** tab.
2. Click `Clipboard` in the **Schedule hours** title row beside `Load`/`Save` and choose
   `Copy schedule`.
3. Switch to another colonist (or another hour/pawn tab) and click `Clipboard` →
   `Replace schedule`.

Replace overwrites all 24 hours of the open colonist's vanilla timetable immediately, like
loading a preset (the copied snapshot is kept only in memory for the session). It copies
only the 24 timetable assignments: Focus overrides, presets, zones and WorkType
priorities are never copied or changed. Unknown or missing `TimeAssignmentDef`s fall back
to `Anything` (else the first available assignment) using the same sanitize rules as
preset load; copying or replacing with no timetable is rejected safely. Empty clipboard and
missing-def messages use the `AbysmalOrderedWork.ScheduleClipboard.*` keys in
`AbysmalOrderedWork.ScheduleFocus.xml` (EN/ES/ES-LatAm parity).

## Copy one hour

1. Select the source hour.
2. Click `Clipboard` and choose `Copy hour`.
3. Select another hour or pawn.
4. Click `Clipboard` and choose `Replace hour`; the result is reported in a message.

Replace overwrites the target hour's focus. Entries not in the target's work list or not capable are omitted. If none are valid, the previous focus is preserved.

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
- Replacing a copied full schedule overwrites all 24 timetable hours without changing Focus
  overrides, presets, zones or WorkType priorities.
- Focus applies at the next hour boundary, not immediately.
- Sleep, food and recreation are not interrupted.
- Copying an empty hour is rejected.
- An all-invalid replacement preserves the previous focus.
- Reducing Focus priority columns ignores overflow without deleting it.
- See `docs/reference/schedule-focus.md` for fields and `docs/reference/ui-layout-rules.md` for layout constraints.
