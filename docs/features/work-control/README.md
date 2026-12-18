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
- **Zones** (`PawnZoneBinding`, `ZoneDefinitionStore`, `ZoneAssignmentService`, `Dialog_ZoneManager`) — global zone definitions (key/label/color) resolved per map to allowed areas, non-modal resizable Zone Manager listing every map area with size tooltip and red missing-area state, vanilla `Dialog_ColorPickerBase` color picker, pawn-only Details Zone module, safe delete with reassignment, expand/reduce that minimize the window and restore when the designator ends, and a direct invert.
- **Work Control zone column** (`WorkControlZoneColumnMetrics`, `ZonePolicyRules.ZoneColumnCell`, `WorkControlRows.DrawZoneColumn`, `WorkControlInteraction.OpenZoneMenu`/`OpenApplyAllZoneMenu`) — hidden-by-default per-pawn quick zone column behind the scribed `workControlZoneColumn` setting, with a per-pawn zone FloatMenu picker and an `Apply to all` header using the shared bulk assignment.
- **Safe zone assigner** (`SafeZoneRules`, `SafeZoneStore`, `SafeZoneService`, `SafeZoneApi`, `SafeZoneTriggers`) — per-map-name safe-zone lists (schema 2, max 5 each, legacy schema-1 migration to the current map), per-pawn `Inherit`/`Own` override, weighted danger/temperature/environment/distance scoring, threat-gated assignment (`ShouldAssign`: safe current is a no-op, unsafe current falls back, no current requires a real threat need), cached threat snapshots, triggers (draft, threat, map, spawn, load, 250-tick periodic) and the `SafeZoneChanged` event.

## External dependencies

- RimWorld/Verse (WorkTypeDef, WorkGiverDef, schedule).

## Open questions

- TBD (owner: maintainer): runtime validation of drag/split/merge.
- TBD (owner: maintainer): stale docs cleanup (see below).
