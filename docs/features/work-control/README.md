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
- **Zones** (`PawnZoneBinding`, `ZoneDefinitionStore`, `ZoneAssignmentService`, `Dialog_ZoneManager`) — global zone definitions (key/label/color) resolved per map to allowed areas, pawn-only Details Zone module, safe delete with reassignment, expand/reduce/invert designators.
- **Safe zone assigner** (`SafeZoneRules`, `SafeZoneStore`, `SafeZoneService`, `SafeZoneApi`, `SafeZoneTriggers`) — global safe-zone list (max 5), per-pawn `Inherit`/`Own` override, weighted danger/temperature/environment/distance scoring, cached threat snapshots, triggers (draft, threat, map, spawn, load, 250-tick periodic) and the `SafeZoneChanged` event.

## External dependencies

- RimWorld/Verse (WorkTypeDef, WorkGiverDef, schedule).

## Open questions

- TBD (owner: maintainer): runtime validation of drag/split/merge.
- TBD (owner: maintainer): stale docs cleanup (see below).
