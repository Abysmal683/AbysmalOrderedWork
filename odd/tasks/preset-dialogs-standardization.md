# Save/Load preset dialogs standardization

## Specs
S1. Audit all save/load dialogs (Work preset, Focus preset, Schedule preset, equipment set load/picker/name, profiles save/load panels) and standardize them into one RimWorld-complementary design: efficient space use, consistent interaction (title bar with close X on plain panel background, name input + primary save action, list rows with hover/selected, row actions load/overwrite/rename/delete, double-click load, Enter/Esc, right-aligned action buttons, consistent size/spacing/Ui components, ellipsis + tooltip).
S2. Shared UI component/helper to avoid duplication across dialogs; preserve persistence/behavior and localization parity.

## Tasks
- T1 | S1-S2 | audit + shared layout + migrate all save/load dialogs + tests/docs

## Log
L1. User: review and optimize save/load pickers for space and RimWorld-complementary design; evaluate all save panels for standardization.
