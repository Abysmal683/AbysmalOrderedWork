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
- **Zones** (`PawnZoneBinding`, `ZoneDefinitionStore`, `ZoneAssignmentService`, `Dialog_ZoneManager`) — global zone definitions (key/label/color) resolved per map to allowed areas; Zone Manager lists only Home and player allowed areas (including vanilla `Area 1`, promoted via `EnsureDefinitionForArea` on rename/color/safe-zone add; technical vanilla areas excluded and never assignable, optional separate view deferred), hides definitions without an area on the current map, shows red only for an existing zero-cell area (`IsZoneEmpty`), previews selected/hovered area cells on the map (`Area.MarkForDraw`), shows a right-click action FloatMenu (applicable actions plus Make/Remove safe zone and Assign to all pawns in map) and toggles safe-zone membership on double-click. Home allows only expand/reduce/invert while allowed zones allow all actions (`CanRenameZone`/`CanDeleteZone`/`CanColorZone`/`CanUseAreaActions`); allowed expand/reduce uses `Designator_AreaAllowed.selectedArea` with the AreaAllowed designators, Home uses the AreaHome designators, and Invert works for both. Safe-zone lists are per map name (schema 2, max 5 each, unset maps default to `[Home]`, explicit empty preserved, Home addable/resolvable via `ResolveSafeZoneArea`, legacy schema-1 migration to the current map); label-only safe-zone rows left-drag reorder (parent window drag blocked), right-click/double-click remove, default border when resolved and red only when no area is assigned on this map (`UiColors.SafeZoneOk` removed), with `Add (n/5)` kept and map-switch missing zones hidden. Dead zone helpers/store aliases and unused config keys were removed in Round 31.
- **Work Control zone column** (`WorkControlZoneColumnMetrics`, `ZonePolicyRules.ZoneColumnCell`/`ZonePickerMatches`, `WorkControlRows.DrawZoneColumn`, `WorkControlInteraction.BeginZonePaint`/`UpdateZonePaint`/`OpenZoneMenu`/`OpenApplyAllZoneMenu`, `Dialog_ZonePicker`) — per-pawn quick zone column default **on** through the scribed `workControlZoneColumn` setting (older configs migrate to on via `workControlZoneColumnVersion`/`ResolveWorkControlZoneColumn`, explicit off preserved). Pressing a pawn's cell and dragging across rows paints the source zone onto every traversed pawn (pure `PaintDragThreshold` 4, `PaintRowAt`, `TraversedRows`; paint state participates in `IsAnyDragging` and clears on release/outside release/map switch, yielding to card/palette drags); a plain click opens the scrollable searchable `Dialog_ZonePicker` (`UiPresetDialog`/`UiSearchField`/`UiScrollPane`, swatch/label/tooltip/hover/selected, click/Enter assign, Up/Down, Esc) with `Unrestricted` plus Home/player allowed areas only (technical vanilla excluded), and the `Apply to all` header opens the same picker using the shared bulk assignment.
- **Safe zone assigner** (`SafeZoneRules`, `SafeZoneStore`, `SafeZoneService`, `SafeZoneApi`, `SafeZoneTriggers`) — per-map-name safe-zone lists (schema 2, max 5 each, unset maps default to `[Home]`, explicit empty preserved, Home addable/resolvable via `ResolveSafeZoneArea`, legacy schema-1 migration to the current map), per-pawn `Inherit`/`Own` override, weighted danger/temperature/environment/distance scoring, threat-gated assignment (`ShouldAssign`: no candidate list or no genuine threat need never applies, a safe current zone is a no-op, unsafe current/new zones require a real threat need; explicit `ApplySafeZone` still applies), downed/drafted/mental/ineligible skip, `SafeZoneRules.ContainsKey`/`ToggleEntry`, cached threat snapshots, triggers (draft, threat, map, spawn, load, 250-tick periodic), the `SafeZoneChanged` event, and `OrderedWorkLogCategory.SafeZone` (bit 128, in `All`, Diagnostics checkbox `LogSafeZone`) trigger/evaluate/assign/skip logging with a per-trigger summary.

## External dependencies

- RimWorld/Verse (WorkTypeDef, WorkGiverDef, schedule).

## Open questions

- TBD (owner: maintainer): runtime validation of drag/split/merge.
- TBD (owner: maintainer): stale docs cleanup (see below).
