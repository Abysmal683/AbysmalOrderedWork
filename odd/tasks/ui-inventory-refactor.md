# UI inventory refactor (R1 + R2)

Health audit follow-up: split the hot pawn inventory expected UI and move pure rules out of the UI layer.

## Specs

S1. "bien procede" — proceed with the recommended plan R1 + R2 from the health audit.

S2. R1 (low risk): mechanical split of `Source/UI/Dialogs/Dialog_WorkControlDetails.Equipment.Pawn.Inventory.Expected.cs` into partials by responsibility (expected cards/data, local list, global overrides, colors) with NO behavior change; build + all tests green.

S3. R2 (medium risk): extract pure rules that currently live in UI into Core/Services with deterministic tests (row state/local-global override reasons, effective plan rules, override row building), so the UI only renders; tests fail before implementation (RED then GREEN).

## Tasks

- T1 | S1-S2 | route: gentle-ai-worker | R1 split Expected partials (no behavior change)
- T2 | S1, S3 | route: gentle-ai-worker | R2 extract pure rules to Core/Services + tests

## Status

Complete — implemented in code/tests; no pending implementation or runtime requirement recorded.
Audited 2026-12-24 (current suite 370, build/localization clean): complete; no pending implementation or runtime requirement.

- T1 (R1) done — `aa5a5a1`; T2 (R2) done — `d2b30aa`; T3 (R3) done — `819cabe` with follow-ups `a951adb` and `82c58ed`; T4 (R4) done — `3b9ed1b`.
- All four slices are complete; the suite count at the 2026-12-16 documentation pass is 140 tests (up from 131 at R4).
- Docs synced 2026-12-16: `docs/explanation/equipment-technical-debt.md` (R1-R4 lines, weak caches, remaining open items), `docs/reference/ui-gadgets.md`, `docs/reference/equipment-settings.md`, `docs/how-to/edit-equipment-sets.md`, `STATUS.md`, `CHANGELOG.md`.

## Log

L1. "bien procede" — user approved starting R1 + R2 of the health-audit refactor plan.

## Log (continued)

L2. T1 done: Expected split into 5 partials (Expected 226 / Cards 508 / Colors 175 / Local 438 / Global 527), body-line multiset identical; commit aa5a5a1; verify passed 119 tests.

L3. T2 done: pure rules extracted to Source/OrderedWork.Core/EquipmentInventoryViewRules.cs (local row build + state precedence, override reason flags, Required/Personal border state) with 6 tests RED->GREEN; commit d2b30aa; independent verifier: met, no blockers (differential probe identical); enum contract test added; 126 tests.

## T3 (R3) — dedupe Editor <-> pawn local/global list logic

S4. Share the pure pieces of the local/global list between the Equipment Editor and the pawn tab without changing behavior in either: row state/labels and state->color mapping (editor currently bypasses Core row builders/state), reorder index math (editor EquipmentSetEditing.MoveAlternative vs pawn MoveRequiredAlternative manual mutation), count step/clamp (editor ChangeGroupCount vs pawn AdjustInventoryGroup). Editor keeps editing the set; the pawn keeps editing per-pawn overrides; only pure rules/helpers become shared, with Core tests.

## Log (continued)

L4. T3 (R3) done: shared pure helpers in EquipmentInventoryViewRules (BuildPlanStates, MoveTargetIndex, MoveItem, StepCount) + EquipmentListUi.LocalRowStateColor shared by editor and pawn; editor local rows built via Core; pawn uses shared reorder/count helpers; Core duplicate clamp in EquipmentSetEditing.ChangeGroupCount removed (131 tests). Independent verification of the R3 commit is pending.

## T4 (R4) — static UI flags/caches and layout constants

S5. Clean the risky static mutable state in UI and consolidate repeated layout literals:
- Remove static game-object caches or make them reload-safe: `WorkControlRows.cachedGame` (Game cache), `EquipmentMannequinPreview` cached Graphic fields (verify cache invalidation), `WorkTypePaletteView.suppressTooltipUntilFrame` converted to instance/local frame state if safe; keep genuinely frame-only ints (e.g. UiCameraControls.handledFrame) unless trivially localizable. No static Pawn/Thing/Game caches remain.
- Consolidate the top repeated layout literals (e.g. row height 20f, header 28f, body offset 24f, button width 120f, icon sizes 16/20/24) into UiSpacing/EquipmentUiMetrics helpers where semantics match; bounded batch, behavior identical.
- No hardcoded user-facing strings left unlocalized (audit found none; re-verify).

## Log (continued)

L5. T4 (R4) done: static Game/Graphic caches replaced with per-Game ConditionalWeakTable weak-key caches (WorkControlRows lane cache, EquipmentMannequinPreview graphics); WorkTypePaletteView tooltip suppress frame moved to MainTabWindow instance state (ref); repeated layout literals consolidated into UiSpacing/EquipmentUiMetrics (CompactRowHeight 20, SectionBodyOffset 22, ControlHeight 24, ControlWidthWide 120, QuantityButtonWidth 20, CompactEmptyState); no unlocalized strings. 131 tests.

## T5 (R5) — mechanical split + tidy of hot files

S6. Split the largest UI/Core files by responsibility into partials with zero behavior change (body-line multiset identical per R1), build+tests+verify green, and tidy dead members/unused usings inside the split files (report them). Targets: Dialog_WorkControlDetails.Equipment.Pawn.Inventory.Expected.Actions.cs (1271), Dialog_EquipmentEditor.Inventory.cs (1100), Dialog_EquipmentEditor.Added.Local.cs (834), Dialog_WorkControlDetails.Equipment.cs (721), EquipmentSetEditing.cs (752).

L6. T5 (R5) done: mechanical split with body-line partition verified — Expected.Actions 1271→417 (+4 partials), EquipmentEditor.Inventory 1100→216 (+3), Added.Local 834→223 (+2), WorkControlDetails.Equipment 721→308 (+2, dead IsAssigned removed), EquipmentSetEditing 752→162 (+2 partials, class made partial); unused usings dropped; 175 tests.
