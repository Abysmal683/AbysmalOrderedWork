---
title: Features and limitations
owner: TBD
sources:
  - Source/**
verified: 9ba4402
status: stale
---

# Features and limitations

Last reviewed: **2026-12-21** (rounds 22-35: zone permissions/preview, safe-zone threat gating/logging, Work Control zone paint feedback, scrollable zone picker without default selection, live-area zone identity, per-save safe zones, and Round 35 zone create default naming, rename focus, delete reassign disable, strict threat gating and picker sizing; Round 36: picker standard everywhere, focus-scoped inline rename keys, safe-zone calm restore and comfort/food scoring). Version: `0.3.0-alpha.339`.

## What it does

- Orders WorkTypes and WorkGivers.
- Splits a WorkType from a base type plus selected Givers.
- Merges Givers into an existing WorkType.
- Adds per-pawn Work Control with selection, filters, drag/drop and recommendations.
- Stores schedule presets, hourly focus, zone policy and safe-zone overrides per pawn.
- Stores one ordered safe-zone name list per save (in `OrderedWorkGameComponent`, so saves no longer share it); zones themselves are the maps' live RimWorld areas, and the old global zone definition files and `safe-zones.json` are only read for migration.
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
- Schedule presets, hourly focus, zones and safe zones follow the implemented policy slices. The Schedule tab is a mosaic of Schedule hours, Priority/Focus and Zone modules (no separate Zone tab); the Zone module is pawn-only — **Zone** (map selector, per-pawn zone selector limited to Home/player allowed areas, right-click clear restriction, `Apply to all pawns in map`, missing-area warning) and **Safe zones** (per-pawn `Inherit global` / `Own list` override, max 5 zone names; Inherit shows the save's effective safe-zone name list defaulting to Home when unset and explicit empty stays empty; Own rows are label-only with the shared drag ghost reorder and right-click or double-click remove plus `Add (n/5)`). Global zones live in the dedicated **Zone Manager** window (opened from the Work Control top-bar **Zones** button and the Equipment tab): a resizable, draggable, non-modal 560x540 window (min 460x420; game camera and time keys stay active), map selector, searchable list built live from the map's **Home and player allowed areas** (`ZonePolicyRules.BuildZoneList`, including vanilla `Area 1`/`Area 2`/`Area 3`; technical vanilla areas such as BuildRoof/NoRoof/SnowOrSandClear/PollutionClear are excluded from the list and never assignable, optional separate view deferred), swatch/label/used-by count plus a cell-count tooltip (same zone name allowed on different maps; duplicates rejected only on the same map; a red border marks only an existing zero-cell area), selected/hovered cells previewed on the map (`Area.MarkForDraw`), create from the search box (empty text creates the next free vanilla-style `Area N`; entered text creates that name when free on the current map), auto-focused inline rename of the actual area, color picker from the `Color` button or the swatch (vanilla `Dialog_ColorPickerBase` with HSV wheel and the 8-color palette; starts from and writes the live `area.Color`, so it stays bidirectionally in sync with vanilla; Home cannot be recolored), right-click row FloatMenu with every applicable action plus Make/Remove safe zone and Assign to all pawns in map, double-click safe-zone toggle, safe delete of the actual area with affected-pawn reassignment (allowed areas only; the reassign selector stays visible but disabled when zero pawns use the zone), expand/reduce enabled for allowed or Home areas on the current map via `CanUseAreaActions` with direct `Designator_AreaAllowed.selectedArea` activation for allowed areas or vanilla `AreaHome` designators for Home (minimizing the window to a 440x96 bar and restoring it when the vanilla area designator ends), an `Invert` that keeps the window open, plus the save's **Safe zones** name list (stored per save in `OrderedWorkGameComponent.safeZoneNames`/`safeZoneNamesInitialized`; the legacy `Config/OrderedWork/safe-zones.json` is read-only for one-time migration, up to 5 logical zone names, default `[Home]` when unset, explicit empty preserved, resolved per map by trimmed case-insensitive area label; label-only rows reorder with the shared drag ghost + tooltip and right-click/double-click remove with no per-row buttons, parent window drag blocked during row drag, default border when the name resolves on the current map and red only when it is missing there, `Add (n/5)` remains). Selecting a zone in the manager never assigns it to a pawn. Home allows only expand/reduce/invert; other zones allow rename/color/delete too (`CanRenameZone`/`CanDeleteZone`/`CanColorZone`/`CanUseAreaActions`).
- The safe zone assigner moves undrafted free colonists to the best safe zone by weighted danger/temperature/environment/distance/comfort scoring (weights in General settings, defaults 40/25/15/20/15, clamped 0..100, total 115; comfort values area size plus buildings, beds, items and food, an enemy inside multiplies the score by 0.25 and is never safe, and equal scores tie-break on higher comfort, then higher food, then list order) on draft/undraft, threat, map/spawn/load and 250-tick periodic triggers; drafted pawns, prisoners, pawns in a mental state and world/caravan pawns are skipped. Assignments are threat-gated: a safe current zone is a no-op, and any change (an unsafe current zone or a pawn with no current safe-zone match) requires a genuine threat need (a calm periodic/load check does nothing; explicit `SafeZoneApi.ApplySafeZone` still applies). Threat need counts only live hostile enemy pawns and manhunter pawns on the map (fires and non-pawn colony-hostile attack targets no longer count); the per-map threat snapshot is invalidated on every trigger, checked for freshness/TTL, and rebuilt on explicit apply. Downed pawns are skipped alongside drafted, mental, world/caravan and ineligible pawns. Diagnostics → Safe zones (`OrderedWorkLogCategory.SafeZone`) logs trigger/evaluation/assign/skip reasons plus trigger, threat counts, cache age, weights, candidate scores and decision inputs. Safe zones are stored per save as one ordered list of logical zone names in `OrderedWorkGameComponent` (up to 5 names; the legacy `Config/OrderedWork/safe-zones.json` schema 1/2/3 file is read-only and migrated once into the current save); unset resolves to `[Home]` (`SafeZoneRules.EffectiveNames`), explicit empty stays empty, names resolve per current map by trimmed case-insensitive area label (`SafeZoneRules.MatchesAreaName`) with a missing name shown red and named in the tooltip, and schema 1/2 per-map lists plus per-pawn own lists migrate to names. Per-pawn `Own` names are unchanged. Technical vanilla areas are never safe-zone candidates. Round 36 adds the calm detonator and restore: the falling edge of the map threat state (threat present → none) becomes `SafeZoneTrigger.Calm` (= 8), the previous allowed area is remembered per pawn and map in the additive `PawnWorkOrder.safeZoneRestore` (`PawnSafeZoneMemory { mapUniqueId, hadArea, areaId, areaUniqueId, areaLabel, threatSeen }`) before the first safe assignment, and on a calm map a remembered pawn (only once `threatSeen`) restores that area or unrestricted and clears the memory; a remembered area deleted meanwhile is neutralized to unrestricted (vanilla `Notify_AreaRemoved` semantics), resolution is live-only (missing → unrestricted), ineligible pawns keep their memory, memories are pruned on dead pawns and removed maps, and logs add `threat_start`, `calm`, `previous`/`remembered` and `restore from/to`. See `odd/tasks/safe-zone-assigner.md` and `docs/reference/schedule-focus.md`.
- Work Control has a per-pawn **zone column** (scribed setting `workControlZoneColumn`, default **on**; older configs migrate to on through `workControlZoneColumnVersion`/`ResolveWorkControlZoneColumn`, explicit off preserved; General -> Work Control checkbox `Show Work Control zone column` and top-bar `Zone column` toggle). Cells show a swatch read live from the area plus ellipsized label; pressing and dragging across rows paints the source zone to every traversed pawn (vanilla-like) with the vanilla `Designate_ZoneAdd_AllowedArea` sound once per gesture and a floating zone ghost + tooltip near the cursor, while a plain click opens the scrollable searchable `Dialog_ZonePicker` (420 px wide, draggable but not resizable, height content-capped to 10 rows plus title/search with a fixed height and scroll beyond — the shared picker metrics every list picker uses since round 36) with `Unrestricted` and the current map's assignable areas (Home + player allowed areas only; technical vanilla areas excluded; no default selection — hover/keyboard only, zebra rows, live map preview of the hovered area, search by label or key, click/double-click/Enter assign, Up/Down, Esc), replacing the vanilla FloatMenu. The column header `Apply to all` opens the same picker and assigns the chosen zone to every colonist of the current map (same sound). Paint state participates in `IsAnyDragging`, clears on map switch, yields to/from card and palette drags, and clears on an outside release through the shared every-frame release poll (`CancelIfReleased`); pure `WorkControlZoneColumnMetrics.PaintDragThreshold`/`PaintRowAt`/`TraversedRows` cover the hit and paint span. See `docs/reference/work-control.md`.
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
- The safe-zone assigner's in-game behavior (area switching on threats, calm restore, draft skip) still needs runtime validation; automated tests cover only the pure rules.
- Custom equipment reservations and advanced layout are not implemented.
- The pawn Equipment workspace is three-column: Cells/Weapons, Addable/Summary, Sets. It uses actual worn gear for Summary and distinguishes planned items with `P`.
- The color registry has no picker.
- The `Sort by WorkType` header button is not implemented.
- Not safe for a main save; use a throwaway colony.

## Non-goals

- No runtime `WorkGiverDef` cloning.
- No parallel zone system: zone identity is the map's own areas. The Zone Manager and zone adapter create, rename, color and safely delete vanilla allowed areas through `map.areaManager`/`Area` (deletion reassigns affected pawns first) and keep no shadow definition store (the old `ZoneDefinitionStore` files are read-only legacy data for migration).
- No parallel schedule/apparel/area systems.
- No full compatibility while replacing the vanilla Work tab.

> Migrated content: see the corresponding feature/operations doc; this reference is retained for lookup.
