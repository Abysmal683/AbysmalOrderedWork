---
title: Equipment — feature
owner: TBD
sources:
  - Source/Services/Equipment*.cs
  - Source/AbysmalOrderedWork.Core/Equipment*.cs
  - Source/UI/Dialogs/Dialog_EquipmentEditor*.cs
  - Source/UI/Dialogs/Dialog_WorkControlDetails.Equipment*.cs
verified: 9ba4402
status: draft
---

# Equipment

Apparel, weapons and inventory management per pawn and per WorkType.

## Components (C4 level 3)

- **Equipment sets** (`EquipmentSet`, `EquipmentSetStore`) — named selections of apparel/primary/inventory.
- **Editor** (`Dialog_EquipmentEditor*`) — neutral editor with cells, addable, weapons, inventory, summary, sets.
- **Pawn workspace** (`Dialog_WorkControlDetails.Equipment.Pawn.*`) — compact header, cells, addable, weapons, inventory, summary, sets.
- **Metadata panel** (`EquipmentMetadataPanel`, `EquipmentMannequinPreview`) — summary/detail/compare plus the static mannequin preview (no Pawn objects; head/body anchors, worn-graphic transforms, head-covering garments drawn after the head, per-Game weak graphic cache).
- **Execution** (`EquipmentExecutionService*`) — vanilla Wear/Equip jobs; Equip now uses every assigned role.
- **Pre-work** (`EquipmentPreWorkService`, `EquipmentPreWorkRules`) — dress before work; skips emergency givers; one plan per tick cycle (pending-as-worn, 600-tick no-op backoff); minimal local surplus release on a session change or carried surplus.
- **WorkDestination** (`WorkDestinationRules`, `EquipmentSearchOrigin.WorkCenterFor`) — building/bed `InteractionCell`, target pawn/unit/bed, target cell, pawn fallback; shared by search origin, anchor eligibility and release.
- **Anchors** (`DressingAnchorService`) — map-scoped radius/WorkType stations for search and fast local release (drop cell near `InteractionCell`; PUAH keeps mark/handoff; fallback is the pawn cell); never a storage destination.
- **Cleanup** (`InventoryCleanupService`, `JobDriver_CleanInventory`) — keeps plan-required defs and drops surplus locally at the optional anchor station drop cell or the pawn cell; PUAH stays an optional mark/handoff.
- **Post-work restore** (`PendingWorkRestore`, `PendingWorkRestoreRules`, `EquipmentAutonomyService`, `EquipmentExecutionService.RestoreAfterWork`) — restores the normal plan after grace in a safe idle state.
- **Container sources** (`EquipmentStockService`, `EquipmentContainerRules`, `EquipmentRouteRules`) — vanilla `JobDefOf.Wear` for outfit stands/`IApparelSource` (explicit-only `UseOutfitStand` swap), take-then-wear/equip for generic `ThingOwner` containers, container-cell route ordering, pending container-take inventory cards.
- **Logs** (`AbysmalOrderedWorkLogCategory`, `EquipmentDiagnostics`, `AbysmalOrderedWorkLogRouting`) — `Equipment` (64) lifecycle, `EquipmentSearch` (256) anchor/search summaries, `EquipmentVerbose` (512) probes/skips/verbose SafeZone, with dedupe and throttling.

## Detailed reference (migrated pointers)

- Assignments: `docs/reference/equipment-assignments.md`
- Execution: `docs/reference/equipment-execution.md`
- Settings: `docs/reference/equipment-settings.md`
- Metadata panel: `docs/reference/equipment-metadata-panel.md`
- Vanilla API boundaries: `docs/reference/equipment-vanilla-api.md`
- Technical debt: `docs/explanation/equipment-technical-debt.md`
- Drag model (destination line vs body gap): `docs/explanation/equipment-drag-model.md`

## External dependencies

- RimWorld/Verse (jobs, apparel, storage).
- Optional: Pick Up And Haul (PUAH), Simple Sidearms.

## Open questions

- TBD (owner: maintainer): runtime validation of UI and jobs.
- TBD (owner: maintainer): runtime validation of pre-work local release and post-work restore in game.
