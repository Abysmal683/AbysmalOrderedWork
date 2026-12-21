---
title: Features and limitations
owner: TBD
sources:
  - Source/**
verified: 9ba4402
status: stale
---

# Features and limitations

Last reviewed: **2026-12-21** (rounds 22-33: zone permissions/preview, safe-zone threat gating/logging, Work Control zone paint, scrollable zone picker). Version: `0.3.0-alpha.339`.

## What it does

- Orders WorkTypes and WorkGivers.
- Splits a WorkType from a base type plus selected Givers.
- Merges Givers into an existing WorkType.
- Adds per-pawn Work Control with selection, filters, drag/drop and recommendations.
- Stores schedule presets, hourly focus, zone policy and safe-zone overrides per pawn.
- Stores global zone definitions (key/label/color) and the per-map-name safe-zone lists outside the save.
- Stores global equipment sets and per-pawn role assignments.
- Executes equipment through vanilla `Wear`/`Equip` and `TakeInventory` jobs.
- Prepends dressing before allowlisted work and cancels pending dress jobs on interruption.

It does not delete WorkTypes or WorkGivers.

## Work and policy

- JSON profiles store WorkType order, Giver order, split/merge state, visibility and reference baseline.
- `active`, `pending` and `reference` files use atomic writes and backups.
- Split WorkTypes copy work tags, skills, life-stage, mech and trait/backstory constraints.
- Hidden WorkTypes remain configured but leave the Work tab and Work Control.
- Work Control follows the colonist bar, uses `Find.Selector`, and persists per-pawn order in the save.
- Schedule presets, hourly focus, zones and safe zones follow the implemented policy slices. The Schedule tab is a mosaic of Schedule hours, Priority/Focus and Zone modules (no separate Zone tab); the Zone module is pawn-only — **Zone** (map selector, per-pawn zone selector limited to Home/player allowed areas, right-click clear restriction, `Apply to all pawns in map`, missing-area warning) and **Safe zones** (per-pawn `Inherit global` / `Own list` override, max 5; Inherit shows the effective map list defaulting to Home when unset and explicit empty stays empty; Own rows are label-only with left-drag reorder and right-click remove plus `Add (n/5)`). Global zones live in the dedicated **Zone Manager** window (opened from the Work Control top-bar **Zones** button and the Equipment tab): a resizable, draggable, non-modal 560x540 window (min 460x420; game camera and time keys stay active), map selector, searchable list of **Home and player allowed areas** plus global definitions (including vanilla `Area 1`, promoted to a definition on rename/color/safe-zone add via `EnsureDefinitionForArea`; technical vanilla areas such as BuildRoof/NoRoof/SnowOrSandClear/PollutionClear are excluded from the list and never assignable, optional separate view deferred), swatch/label/used-by count plus a cell-count tooltip (definitions without an area on the current map are hidden; a red border marks only an existing zero-cell area), selected/hovered cells previewed on the map (`Area.MarkForDraw`), create from the search box, inline rename, color picker from the `Color` button or the swatch (vanilla `Dialog_ColorPickerBase` with HSV wheel and the 8-color palette; Home cannot be recolored), right-click row FloatMenu with every applicable action plus Make/Remove safe zone and Assign to all pawns in map, double-click safe-zone toggle, safe delete with affected-pawn reassignment (allowed areas only), expand/reduce enabled for allowed or Home areas on the current map via `CanUseAreaActions` with direct `Designator_AreaAllowed.selectedArea` activation for allowed areas or vanilla `AreaHome` designators for Home (minimizing the window to a 440x96 bar and restoring it when the vanilla area designator ends), an `Invert` that keeps the window open, plus the per-map-name **Safe zones** list (default `[Home]` for maps without a stored list, explicit empty preserved, Home addable/resolvable; label-only rows left-drag reorder and right-click/double-click remove with no per-row buttons, parent window drag blocked during row drag, default border when resolved and red only when no area is assigned, `Add (n/5)` remains, map-switch missing zones hidden, max 5). Selecting a zone in the manager never assigns it to a pawn. Home allows only expand/reduce/invert; other zones allow rename/color/delete too (`CanRenameZone`/`CanDeleteZone`/`CanColorZone`/`CanUseAreaActions`).
- The safe zone assigner moves undrafted free colonists to the best safe zone by weighted danger/temperature/environment/distance scoring (weights in General settings, defaults 40/25/15/20, clamped 0..100) on draft/undraft, threat, map/spawn/load and 250-tick periodic triggers; drafted pawns, prisoners, pawns in a mental state and world/caravan pawns are skipped. Assignments are threat-gated: a safe current zone is a no-op, and any change (an unsafe current zone or a pawn with no current safe-zone match) requires a genuine threat need (a calm periodic/load check does nothing; explicit `SafeZoneApi.ApplySafeZone` still applies). Downed pawns are skipped alongside drafted, mental, world/caravan and ineligible pawns. Diagnostics → Safe zones (`OrderedWorkLogCategory.SafeZone`) logs trigger/evaluation/assign/skip reasons. Safe-zone lists are stored per map name (`Config/OrderedWork/safe-zones.json`, schema 2, max 5 each); maps without a stored list default to `[Home]` (`SafeZoneRules.DefaultMapEntries`/`EffectiveMapEntries`), explicit empty lists stay empty, Home is addable/resolvable, and a legacy global list migrates only to the current map. Technical vanilla areas are never safe-zone candidates. See `odd/tasks/safe-zone-assigner.md` and `docs/reference/schedule-focus.md`.
- Work Control has a per-pawn **zone column** (scribed setting `workControlZoneColumn`, default **on**; older configs migrate to on through `workControlZoneColumnVersion`/`ResolveWorkControlZoneColumn`, explicit off preserved; General -> Work Control checkbox `Show Work Control zone column` and top-bar `Zone column` toggle). Cells show a swatch plus ellipsized label; pressing and dragging across rows paints the source zone to every traversed pawn (vanilla-like), while a plain click opens the scrollable searchable `Dialog_ZonePicker` with `Unrestricted` and the current map's assignable areas (Home + player allowed areas only; technical vanilla areas excluded; search by label or key, click/Enter assign, Up/Down, Esc), replacing the vanilla FloatMenu. The column header `Apply to all` opens the same picker and assigns the chosen zone to every colonist of the current map. Paint state participates in `IsAnyDragging`, clears on outside release/map switch and yields to/from card and palette drags; pure `WorkControlZoneColumnMetrics.PaintDragThreshold`/`PaintRowAt`/`TraversedRows` cover the hit and paint span. See `docs/reference/work-control.md`.
- Camera mouse-wheel zoom works while the Equipment Editor, Details and Zone Manager windows are open (`preventCameraMotion`/`focusWhenOpened` false).
- Equipment is an additional system controlled by `equipmentEnabled`.

## Equipment

- WorkType assignment belongs in `WorkTypeConfig.EquipmentSetId`.
- Pawn roles: Mandatory, Emergency, Principal.
- Priority: Forced/Locked > Mandatory > Emergency > WorkType > Principal.
- Multiple complementary sets are allowed for Mandatory/Emergency/Principal; one WorkType set per WorkType.
- The editor is neutral; `Open editor` is both view and edit.
- `Equip now` uses vanilla reservations and jobs.
- Forced cells read vanilla `OutfitForcedHandler` plus Ordered Work overrides; removal/drop queues vanilla jobs.
- Pre-work uses an allowlist and `StartJob` priority Last.
- Interruption removes remaining dress jobs and preserves original work.
- Inventory is queued after apparel and primary equipment.
- Legacy clothing code, fields, presets and keys are removed; old files are ignored.

## Known limitations

- Runtime verification is still required for Harmony, pre-work, cancellation, gizmo, palette menus and `TakeInventory`.
- The Work tab column order is applied from the profile at generation time; per-frame hooks are removed. Alternate Work-tab replacements still need compatibility checks.
- Equipment search starts at the current worktable when one exists; otherwise at the pawn. Remote work has no workstation/home anchor yet.
- Doctor non-urgent work, Growing cooldown, multi-pawn editing and assigned-workbench priority remain deferred.
- The safe-zone assigner's in-game behavior (area switching on threats, draft skip) still needs runtime validation; automated tests cover only the pure rules.
- Custom equipment reservations and advanced layout are not implemented.
- The pawn Equipment workspace is three-column: Cells/Weapons, Addable/Summary, Sets. It uses actual worn gear for Summary and distinguishes planned items with `P`.
- The color registry has no picker.
- The `Sort by WorkType` header button is not implemented.
- Not safe for a main save; use a throwaway colony.

## Non-goals

- No runtime `WorkGiverDef` cloning.
- No parallel zone system: the Zone Manager and zone adapter create, rename, color and safely delete vanilla allowed areas through `map.areaManager` (deletion reassigns affected pawns first) and store only logical zone definitions alongside them.
- No parallel schedule/apparel/area systems.
- No full compatibility while replacing the vanilla Work tab.

> Migrated content: see the corresponding feature/operations doc; this reference is retained for lookup.
