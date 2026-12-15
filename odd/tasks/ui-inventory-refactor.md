# UI inventory refactor (R1 + R2)

Health audit follow-up: split the hot pawn inventory expected UI and move pure rules out of the UI layer.

## Specs

S1. "bien procede" — proceed with the recommended plan R1 + R2 from the health audit.

S2. R1 (low risk): mechanical split of `Source/UI/Dialogs/Dialog_WorkControlDetails.Equipment.Pawn.Inventory.Expected.cs` into partials by responsibility (expected cards/data, local list, global overrides, colors) with NO behavior change; build + all tests green.

S3. R2 (medium risk): extract pure rules that currently live in UI into Core/Services with deterministic tests (row state/local-global override reasons, effective plan rules, override row building), so the UI only renders; tests fail before implementation (RED then GREEN).

## Tasks

- T1 | S1-S2 | route: gentle-ai-worker | R1 split Expected partials (no behavior change)
- T2 | S1, S3 | route: gentle-ai-worker | R2 extract pure rules to Core/Services + tests

## Log

L1. "bien procede" — user approved starting R1 + R2 of the health-audit refactor plan.
