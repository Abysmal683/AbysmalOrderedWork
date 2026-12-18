---
title: Work Control — feature
owner: TBD
sources:
  - Source/UI/WorkPanel/**
  - Source/UI/MainTab/MainTabWindow_WorkControl*.cs
  - Source/Services/WorkOrderService*.cs
  - Source/Services/WorkGiverOrderService.cs
verified: 9ba4402
status: draft
---

# Work Control

Per-pawn work priorities, WorkType/WorkGiver ordering, schedule presets, hourly focus and zones.

## Components (C4 level 3)

- **WorkType ordering** (`WorkOrderService`, `WorkGiverOrderService`) — per-pawn order and overrides.
- **Split/merge** (`OrderedWorkMod.SplitMerge`) — edit WorkTypes and WorkGivers.
- **Work Control tab** (`MainTabWindow_WorkControl`, `WorkPanel`) — selection, filters, drag/drop, recommendations.
- **Schedule presets** (`ScheduleAdapter`, `HourFocusService`) — presets and hourly focus overlays.
- **Zones** (`PawnZoneBinding`, `ZoneDefinitionStore`, `ZoneAssignmentService`, `Dialog_ZoneManager`) — global zone definitions (key/label/color) resolved per map to allowed areas; Zone Manager lists only Home and player allowed areas (including vanilla `Area 1`, promoted via `EnsureDefinitionForArea` on rename/color/safe-zone add; technical vanilla areas excluded and never assignable, optional separate view deferred) with size tooltip and red missing-area state, vanilla `Dialog_ColorPickerBase` color picker, pawn-only Details Zone module, safe delete with reassignment, expand/reduce enabled for an allowed area on the current map via `CanUseAreaActions` and direct `Designator_AreaAllowed.selectedArea` activation (minimizing the window and restoring when the designator ends), and a direct invert. Safe-zone lists are per map name (schema 2, max 5 each, unset maps default to `[Home]`, explicit empty preserved, Home addable/resolvable via `ResolveSafeZoneArea`, legacy schema-1 migration to the current map); label-only safe-zone rows left-drag reorder and right-click remove with `Add (n/5)` kept and map-switch refresh fixed. Dead zone helpers/store aliases and unused config keys were removed in Round 31.
- **Work Control zone column** (`WorkControlZoneColumnMetrics`, `ZonePolicyRules.ZoneColumnCell`, `WorkControlRows.DrawZoneColumn`, `WorkControlInteraction.OpenZoneMenu`/`OpenApplyAllZoneMenu`) — per-pawn quick zone column default **on** through the scribed `workControlZoneColumn` setting (older configs migrate to on via `workControlZoneColumnVersion`/`ResolveWorkControlZoneColumn`, explicit off preserved), with a per-pawn zone FloatMenu picker (`Unrestricted` plus Home/player allowed areas only; technical vanilla excluded) and an `Apply to all` header using the shared bulk assignment.
- **Safe zone assigner** (`SafeZoneRules`, `SafeZoneStore`, `SafeZoneService`, `SafeZoneApi`, `SafeZoneTriggers`) — per-map-name safe-zone lists (schema 2, max 5 each, unset maps default to `[Home]`, explicit empty preserved, Home addable/resolvable via `ResolveSafeZoneArea`, legacy schema-1 migration to the current map), per-pawn `Inherit`/`Own` override, weighted danger/temperature/environment/distance scoring, threat-gated assignment (`ShouldAssign`: safe current is a no-op, unsafe current falls back, no current requires a real threat need), cached threat snapshots, triggers (draft, threat, map, spawn, load, 250-tick periodic) and the `SafeZoneChanged` event.

## External dependencies

- RimWorld/Verse (WorkTypeDef, WorkGiverDef, schedule).

## Open questions

- TBD (owner: maintainer): runtime validation of drag/split/merge.
- TBD (owner: maintainer): stale docs cleanup (see below).
