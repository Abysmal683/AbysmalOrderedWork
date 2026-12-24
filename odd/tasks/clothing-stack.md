# Clothing stack — Phase 1

Status: superseded / archived — do not implement

Branch: `feat/clothing-stack`

## Resolution

This file is superseded by the current live Equipment Sets + Equipment Editor + Required/Personal inventory system. Do not implement the historical Phase 1/1.5/editor design, `ClothingPresetStore` or the old Clothing UI.

- Historical scope: an early Phase 1/1.5/editor branch (`feat/clothing-stack`) for flat clothing presets (`Locked`/`Emergency`/`Work`/`Free`) with an `ApparelPolicy`-aware resolver, `ClothingPresetStore` JSON persistence, `WorkTypeConfig.ClothingPresetId`, Details Clothing preview/editor and no execution jobs.
- Removed from current code: no `ClothingStack`, `ClothingPresetStore`, `ClothingPresetId` or `ClothingPreset` references remain in `Source/` or `Tests/`. Legacy `ClothingPresets` files are intentionally ignored (`docs/how-to/edit-equipment-sets.md`, `docs/reference/equipment-assignments.md`, `odd/tasks/legacy-cleanup-audit.md`).
- Replaced by the Equipment Sets + Equipment Editor + Required/Personal inventory system:
  - `EquipmentSet` / `EquipmentSetStore` schema 3 (`Source/OrderedWork.Core/EquipmentModels.cs`, `Source/Config/EquipmentSetStore.cs`, `docs/how-to/edit-equipment-sets.md`) and `WorkTypeConfig.EquipmentSetId` (`Source/Config/WorkConfigModels.cs`);
  - `EquipmentSetEditing`, `InventoryGroup`, alternatives and execution order (`Source/OrderedWork.Core/EquipmentSetEditing*.cs`, `EquipmentInventoryGroups.cs`, `EquipmentInventoryOrder.cs`);
  - `EquipmentResolver` and planner (`Source/OrderedWork.Core/EquipmentResolver*.cs`, `Source/Services/EquipmentJobPlanner.cs`);
  - `Dialog_EquipmentEditor` and the `Dialog_WorkControlDetails` Equipment views (`Source/UI/Dialogs/`);
  - [clothing-lifecycle-simplification.md](clothing-lifecycle-simplification.md) T1–T5: replace+drop cleanup, anchors/search and local release station, vanilla outfit-stand/container extraction, 3-state primary control and one plan per tick cycle; current work continues in [clothing-equipment.md](clothing-equipment.md) and [equipment-next-batches.md](equipment-next-batches.md);
  - quality colors for clothing/equipment via [worktype-color-tool.md](worktype-color-tool.md) and [measures-aesthetics.md](measures-aesthetics.md) S6/T5/T6 (`QualityColorRules`, `QualityColorRegistry`, `QualityUi`).
- Historical specs/tasks/log below are retained for the record; there are no pending implementation items. Any future clothing change goes through the current [clothing-equipment.md](clothing-equipment.md), [clothing-lifecycle-simplification.md](clothing-lifecycle-simplification.md), [equipment-next-batches.md](equipment-next-batches.md) or a new task.

## Specs

- S1: A clothing preset is a flat ordered list of rules.
- S2: Rule phase order is `Locked`, `Emergency`, `Work`.
- S3: A rule targets apparel or a tool.
- S4: Apparel rules select by body slot and body layer; tools select by tool slot.
- S5: A rule can contain multiple ordered candidate defNames.
- S6: The ApparelPolicy is authoritative; a candidate it denies is never selected.
- S7: A denied Locked rule produces a policy-contradiction conflict and is not forced.
- S8: A lower-priority rule cannot replace an already-filled slot/layer.
- S9: Multiple apparel rules can fill different body layers of the same slot.
- S10: Unassigned slots remain Free; Phase 1 does not invent a Free rule.
- S11: The resolver is pure and returns selections, conflicts and free slots.
- S12: No jobs, pathfinding, equip/return, UI or save migration in Phase 1.

## Tasks

- T1: Add pure clothing models in `OrderedWork.Core`. Done.
- T2: Add pure resolver and slot-key logic. Done.
- T3: Add tests for phase order, policy denial, layers, duplicate slots, tools and free slots. Done (9 tests).
- T4: Build and run all tests; commit the work unit. Done.

- T5: Add `ClothingPresetStore` JSON persistence. Done.
- T6: Add nullable RimWorld adapter for policy/defs/slots. Done.
- T7: Add read-only Details Clothing preview. Done.
- T8: Add shared clothing editor and Work Control overview. Done.
- T9: Add searchable ThingDef candidate picker. Done.
- T10: Add editor slot grid, clothing icons and essential tooltips. Done.
- T11: Add multi-select candidate picker. Done.
- T12: Replace candidate rows with touch cards and add right-click grid removal. Done.
- T13: Make card tap add immediately, without an Add-selected button. Done.
- T14: Fix editor layout overlap by stacking grid, rule list and editor sequentially. Done.

## Log

- L1: User requested implementation after approving the flat model: presets contain ordered rules; `Locked > Emergency > Work > Free`; policy is law; tool rules included.
- L2: Phase 1 is intentionally model/resolver only; no execution or UI.
- L3: Build 0/0; 37 tests pass; resolver handles null inputs and ApparelPolicy denial.
- L4: Phase 1.5 adds JSON persistence and a read-only ThingDef/ApparelPolicy adapter. 39 tests pass.
- L5: Read-only Details preview uses a 60-tick cached context/resolution and does not equip.
- L6: WorkType assignment stored in `WorkTypeConfig.ClothingPresetId`; editor and Work Control overview are functional; no equip jobs.
- L7: Candidate picker searches ThingDefs by label/defName and appends one candidate at a time.
- L8: Editor grid selects/creates rules by slot; icons use ThingDef.uiIcon; tooltips expose label, layers, body parts and description.
- L9: Candidate picker supports checkbox multi-select and Add selected.
- L10: Cards add immediately on tap; right-click a grid cell removes its rule.
- L11: Editor uses computed vertical positions to prevent grid/rule/editor overlap.
- L12 (2026-12-24): User requested untangling/closing `odd/tasks/clothing-stack.md` as documentation-only while preserving all existing specs/tasks/log. Added the top `superseded / archived — do not implement` status, documented the current replacement system and evidence in `## Resolution`, repaired literal `\n` escapes in the retained task/log formatting without changing their text, and recorded that no pending implementation remains; future clothing work goes through current tasks. No code changes, no commit, no DLL copy.
