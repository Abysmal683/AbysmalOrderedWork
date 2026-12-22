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
- **Zones** (`PawnZoneBinding`, `ZoneAssignmentService`, `Dialog_ZoneManager`; `ZoneDefinitionStore` is a read-only legacy cache) — zone identity is the map's live RimWorld areas (`Area_Home` + `Area_Allowed`): the same zone name is allowed on different maps, duplicates are checked only per map (`IsAreaLabelAvailable`), rename/delete/color act on the actual area, and colors always read live from `area.Color` (color picker writes `Area_Allowed.SetColor`, bidirectional with vanilla). Zone Manager lists only the map's Home and player allowed areas (including vanilla `Area 1`/`Area 2`/`Area 3` via `ZonePolicyRules.BuildZoneList`; technical vanilla areas excluded and never assignable, optional separate view deferred), shows red only for an existing zero-cell area (`IsZoneEmpty`), previews selected/hovered area cells on the map (`Area.MarkForDraw`), shows a right-click action FloatMenu (applicable actions plus Make/Remove safe zone and Assign to all pawns in map) and toggles safe-zone membership on double-click. Home allows only expand/reduce/invert while allowed zones allow all actions (`CanRenameZone`/`CanDeleteZone`/`CanColorZone`/`CanUseAreaActions`); allowed expand/reduce uses `Designator_AreaAllowed.selectedArea` with the AreaAllowed designators, Home uses the AreaHome designators, and Invert works for both. Safe zones are one global ordered list of logical zone names (`SafeZoneStore` schema 3, max 5, unset defaults to `[Home]`, explicit empty preserved, schema 1/2 and per-pawn lists migrate to names), resolved per current map by trimmed case-insensitive area label (`ResolveSafeZoneArea`); a missing name shows a red border and a tooltip naming it. Safe-zone rows use the shared `UiDragState`/`UiDragGhost` body-gap ghost plus tooltip, right-click/double-click remove, `Add (n/5)` kept, parent window drag blocked; `UiDragState.DragThreshold` is shared with `UiDragList`.
- **Work Control zone column** (`WorkControlZoneColumnMetrics`, `ZonePolicyRules.ZoneColumnCell`/`ZonePickerMatches`/`ZonePickerSelection`, `WorkControlRows.DrawZoneColumn`/`DrawHeldCard`, `WorkControlInteraction.BeginZonePaint`/`UpdateZonePaint`/`PollReleasedDrags`/`OpenZoneMenu`/`OpenApplyAllZoneMenu`, `Dialog_ZonePicker`) — per-pawn quick zone column default **on** through the scribed `workControlZoneColumn` setting (older configs migrate to on via `workControlZoneColumnVersion`/`ResolveWorkControlZoneColumn`, explicit off preserved). Pressing a pawn's cell and dragging across rows paints the source zone onto every traversed pawn (pure `PaintDragThreshold` 4, `PaintRowAt`, `TraversedRows`) with the vanilla `SoundDefOf.Designate_ZoneAdd_AllowedArea` played once per gesture (NullOrUndefined-safe no-op fallback) and a floating zone ghost + `WorkControl.ZonePaintTip` tooltip near the cursor; paint state participates in `IsAnyDragging`, clears on map switch and on outside release through the shared every-frame release poll (`CancelIfReleased`), and yields to card/palette drags. A plain click opens the scrollable searchable `Dialog_ZonePicker` (`UiPresetDialog`/`UiSearchField`/`UiScrollPane`, 420 px wide with content-capped height up to 10 rows plus title/search and fixed height with scroll beyond, draggable but not resizable, zebra rows, swatch/label/tooltip/hover/selected, no default selection on open or after a search change, click/double-click/Enter assign, Up/Down, Esc, live map preview of the hovered/selected area via `Area.MarkForDraw` cleared on close) with `Unrestricted` plus Home/player allowed areas only (technical vanilla excluded), and the `Apply to all` header opens the same picker using the shared bulk assignment (same sound).
- **Safe zone assigner** (`SafeZoneRules`, `SafeZoneStore`, `SafeZoneService`, `SafeZoneApi`, `SafeZoneTriggers`) — per-save ordered safe-zone name list (stored in `OrderedWorkGameComponent` as `safeZoneNames`/`safeZoneNamesInitialized`, max 5 names, unset defaults to `[Home]`, explicit empty preserved, legacy shared `safe-zones.json` read-only and migrated once per save, schema 1/2 migration to names, resolved per map by trimmed case-insensitive area label via `MatchesAreaName`/`ResolveSafeZoneArea`), per-pawn `Inherit`/`Own` override (names, policy schema 5), weighted danger/temperature/environment/distance scoring, threat-gated assignment (`ShouldAssign`: no candidate list or no genuine threat need never applies, a safe current zone is a no-op, unsafe current/new zones require a real threat need; explicit `ApplySafeZone` still applies), downed/drafted/mental/ineligible skip, `SafeZoneRules.ContainsName`/`ToggleName`/`RenameName`, per-map threat snapshots built only from live hostile/manhunter pawns and invalidated on every trigger, triggers (draft, threat, map, spawn, load, 250-tick periodic), the `SafeZoneChanged` event, and `OrderedWorkLogCategory.SafeZone` (bit 128, in `All`, Diagnostics checkbox `LogSafeZone`) trigger/evaluate/assign/skip logging with threat counts, cache age, weights, candidate scores, decision inputs and a per-trigger summary.

## External dependencies

- RimWorld/Verse (WorkTypeDef, WorkGiverDef, schedule).

## Open questions

- TBD (owner: maintainer): runtime validation of drag/split/merge.
- TBD (owner: maintainer): stale docs cleanup (see below).
