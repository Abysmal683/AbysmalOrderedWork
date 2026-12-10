# UI spacing standardization

## Specs

S1. Create a single source of truth for paddings/margins/gaps/row heights in `UiSpacing` (already created with Pad, Gap, RowPadding, RowHeight, RowGap).

S2. Audit all hardcoded spacing literals across `Source/UI/**` and `Source/Mod/**` (4, 6, 8, 10, 12, 24, 28, 32, etc.) and classify: spacing vs. size vs. layout-specific.

S3. Migrate view by view (batches), replacing literals with `UiSpacing.*` constants. Behavior-preserving: no visual change.

S4. Keep `verify.ps1` passing after each batch; commit per batch.

S5. Document the new constants in `docs/reference/ui-layout-rules.md`.

## Tasks (batches)

T1. Design UiSpacing.cs with full set of constants (Pad, Gap, RowPadding, RowHeight, RowGap, CardPadding, SectionGap, IconSize, etc.) — DONE (initial).
T2. Audit hardcoded literals; produce a checklist of files to migrate.
T3. Batch 1: migrate MainTab/WorkControl*.cs.
T4. Batch 2: migrate Dialogs/Equipment*.cs.
T5. Batch 3: migrate remaining UI (Panels, Layout, Palette, WorkPanel).
T6. Verify parity + commit each batch; update docs.

## Log

L1. User requested standardization of padding/margin to remove hardcoded values, starting with the constants file.
