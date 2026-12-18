# Save/Load preset dialogs standardization

## Specs
S1. Audit all save/load dialogs (Work preset, Focus preset, Schedule preset, equipment set load/picker/name, profiles save/load panels) and standardize them into one RimWorld-complementary design: efficient space use, consistent interaction (title bar with close X on plain panel background, name input + primary save action, list rows with hover/selected, row actions load/overwrite/rename/delete, double-click load, Enter/Esc, right-aligned action buttons, consistent size/spacing/Ui components, ellipsis + tooltip).
S2. Shared UI component/helper to avoid duplication across dialogs; preserve persistence/behavior and localization parity.

## Tasks
- T1 | S1-S2 | audit + shared layout + migrate all save/load dialogs + tests/docs. Done (commit `48bf8d8`).

## Log
L1. User: review and optimize save/load pickers for space and RimWorld-complementary design; evaluate all save panels for standardization.
L2. T1 done (commit `48bf8d8`): new shared `Source/UI/Layout/UiPresetDialog.cs` (`PresetDialogMetrics`, `PresetDialogSelection`; `UiPresetDialog.DrawFrame` title-safe, `DrawSaveRow`/`DrawNameField`, `DrawRow` hover/selected + ellipsis/tooltip + compact actions + double-click, `DrawActionRow` right-aligned, `DrawConfirmBar`, `DrawEmptyState`, `DrawMessage`, `TryConsumeConfirm` Enter, `HandleListKeys` Up/Down; Esc closes through `closeOnCancel`). Migrated `Dialog_WorkPreset`, `Dialog_FocusPreset`, `Dialog_SchedulePreset`, `Dialog_EquipmentSetLoad`, `Dialog_EquipmentSetName`, `Dialog_EquipmentSetPicker`, `Dialog_EquipmentUnsaved`, `ProfilesPanel`, and `WorkOrderRulesPanel`/`OrderEditorPanel` action rows. Added shared row hints/delete format/empty states/`Assign`/`NewSetNameTip`/`Profiles.Active` keys and reworded `SelectSetHint`/`AssignSetHint` (EN/ES/ES-LatAm parity), removed dead `Presets.DeleteConfirm`. Tests: 4 new pure tests (`TestPresetDialogWindowMetrics`, `TestPresetDialogRowLayout`, `TestPresetDialogActionRow`, `TestPresetDialogSelection`); suite 203/203. Docs synced: work-control/schedule-focus/work-panel/ui-layout-rules/ui-gadgets/how-tos/CHANGELOG/STATUS.
