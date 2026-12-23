---
title: Equipment — feature
owner: TBD
sources:
  - Source/Services/Equipment*.cs
  - Source/OrderedWork.Core/Equipment*.cs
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
- **Pre-work** (`EquipmentPreWorkService`, `EquipmentPreWorkRules`) — dress before work; skips emergency givers; minimal local surplus release on a session change or carried surplus.
- **Anchors** (`DressingAnchorService`) — map-scoped radius/WorkType search reference; never a cleanup or storage destination.
- **Cleanup** (`InventoryCleanupService`, `JobDriver_CleanInventory`) — keeps plan-required defs and drops surplus locally at the pawn; PUAH stays an optional mark/handoff.
- **Post-work restore** (`PendingWorkRestore`, `PendingWorkRestoreRules`, `EquipmentAutonomyService`, `EquipmentExecutionService.RestoreAfterWork`) — restores the normal plan after grace in a safe idle state.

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
