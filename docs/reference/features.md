---
title: Features and limitations
owner: TBD
sources:
  - Source/**
verified: 9ba4402
status: stale
---

# Features and limitations

Last reviewed: **2026-12-17** (Zone Manager Phase A and safe zone assigner Phase B). Version: `0.3.0-alpha.339`.

## What it does

- Orders WorkTypes and WorkGivers.
- Splits a WorkType from a base type plus selected Givers.
- Merges Givers into an existing WorkType.
- Adds per-pawn Work Control with selection, filters, drag/drop and recommendations.
- Stores schedule presets, hourly focus, zone policy and safe-zone overrides per pawn.
- Stores global zone definitions (key/label/color) and the global safe-zone list outside the save.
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
- Schedule presets, hourly focus, zones and safe zones follow the implemented policy slices. The Schedule tab is a mosaic of Schedule hours, Priority/Focus and Zone modules (no separate Zone tab); the Zone module is pawn-only — **Zone** (map selector, per-pawn zone selector, right-click clear restriction, `Apply to all pawns in map`, missing-area warning) and **Safe zones** (per-pawn `Inherit global` / `Own list` override, max 5). Global zones live in the dedicated **Zone Manager** window (opened from the Work Control top-bar **Zones** button and the Equipment tab): map selector, searchable list with swatch/label/used-by count, create from the search box, inline rename, 8-color palette, safe delete with affected-pawn reassignment, expand/reduce via vanilla area designators and invert via `Area.Invert()`, plus the global **Safe zones** list (add/enable/reorder/remove, max 5). Selecting a zone in the manager never assigns it to a pawn.
- The safe zone assigner moves undrafted free colonists to the best safe zone by weighted danger/temperature/environment/distance scoring (weights in General settings, defaults 40/25/15/20, clamped 0..100) on draft/undraft, threat, map/spawn/load and 250-tick periodic triggers; drafted pawns, prisoners, pawns in a mental state and world/caravan pawns are skipped. See `odd/tasks/safe-zone-assigner.md` and `docs/reference/schedule-focus.md`.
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
