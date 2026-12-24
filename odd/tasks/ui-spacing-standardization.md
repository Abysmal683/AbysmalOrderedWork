# UI spacing standardization

## Status

Complete — T1–T6 done (2026-12-24). `UiSpacing` is the shared spacing source of truth, the full `Source/UI/**` + `Source/Mod/**` literal audit is classified, true spacing literals were migrated with pixel-identical values, docs are reconciled with the actual constants, and `TestUiSpacingContractGuard` pins the contract and audit markers (suite 371 at completion; current suite 373). Runtime confirmation 2026-12-24: latest DLL checked by user in game and spacing values were visually confirmed with no visual change observed. Measures-aesthetics T4 still owns panel/picker sizing separately.

## Specs

S1. Create a single source of truth for paddings/margins/gaps/row heights in `UiSpacing` (already created with Pad, Gap, RowPadding, RowHeight, RowGap).

S2. Audit all hardcoded spacing literals across `Source/UI/**` and `Source/Mod/**` (4, 6, 8, 10, 12, 24, 28, 32, etc.) and classify: spacing vs. size vs. layout-specific.

S3. Migrate view by view (batches), replacing literals with `UiSpacing.*` constants. Behavior-preserving: no visual change.

S4. Keep `verify.ps1` passing after each batch; commit per batch.

S5. Document the new constants in `docs/reference/ui-layout-rules.md`.

## Tasks (batches)

T1. Design UiSpacing.cs with full set of constants (Pad, Gap, RowPadding, RowHeight, RowGap, CardPadding, SectionGap, IconSize, etc.) — DONE (initial; values unchanged in T2–T6).
T2. Audit hardcoded literals; produce a checklist of files to migrate — DONE (2026-12-24; full audit and classification in `docs/reference/ui-layout-rules.md` → Ui spacing audit).
T3. Batch 1: migrate MainTab/WorkControl*.cs — DONE (2026-12-24; `MainTabWindow_WorkControl`, `WorkControlRows.Render` padding/row references now use `UiSpacing`; remaining literal is row/dimension geometry).
T4. Batch 2: migrate Dialogs/Equipment*.cs — DONE (2026-12-24; `Dialog_EquipmentEditor*`, `Dialog_WorkControlDetails.Equipment*`, `EquipmentMetadataPanel`, `Dialog_SearchableStuff`, `EquipmentTagStatusView` migrated).
T5. Batch 3: migrate remaining UI (Panels, Layout, Palette, WorkPanel) — DONE (2026-12-24; Layout defaults/helpers, Profile panels, Anchor Config, WorkType dropdown, Schedule/Details rows and Mod panels/SplitMerge migrated).
T6. Verify parity + commit each batch; update docs — DONE for verification/docs (2026-12-24: `pwsh scripts/verify.ps1` build 0/0, tests 371/371, localization 0/0; docs and counts synced; no commits/DLL copies performed in this task).

## Log

L1. User requested standardization of padding/margin to remove hardcoded values, starting with the constants file.
L2. 2026-12-24 (suite 371, build/localization clean): completed T2–T6 audit/migration. Scanned `Source/UI/**` + `Source/Mod/**` (412 candidate spacing/layout literal lines at start), classifying true spacing vs component dimensions/ratios/centering. Migrated true spacing with identical numeric values to existing `UiSpacing.*` constants and shared defaults: `UiRows` default `RowGap`, `UiGrid`/`UiTable` default `RowPadding`, `UiCard`/`UiCardPreview` `RowPadding`/`Pad`/`LargeGap`, `UiCollapsibleSection` `ControlHeight`/`RowGap`, `UiFieldRow` `Pad`, `UiDragList` `ControlHeight`/`Micro`, `UiDragGhost` its card/insertion/body paddings, `UiPaintPalette` `IconSmall`/`Pad`, `UiSourceIcons` `IconSmall`/`Micro`, `UiButtonBar` `Medium`, `UiPresetDialog` `XLarge`; `ProfileSummaryPanel` `Pad`/`Gap`/`CompactRowHeight`/`ControlHeight`; `PassionWeightsView` `RowHeight`/`ControlHeight`/`IconSmall`/`Pad`; `EquipmentMetadataPanel` `ControlHeight`/`RowPadding`/`RowGap`/`CompactRowHeight`/`RowHeight`/`Large`; `Dialog_SearchableStuff`/`EquipmentTagStatusView`; `Dialog_EquipmentEditor*` headings/search rows `CompactRowHeight`/`SectionBodyOffset`/`ControlHeight` and gaps `Pad`/`RowGap`; `Dialog_WorkControlDetails.Equipment*` row heights/gaps/icons; Details Focus/Role/Schedule, Work Control header/row, Anchor Config/WorkType dropdown, and Mod General/WorkType/Rules/SplitMerge controls. Candidate literal lines dropped to 196; remaining literals are documented exceptions in `docs/reference/ui-layout-rules.md`: component-specific dimensions/anchors (button/column/portrait/icon-cap sizes, insertion-line 6 px thickness, 28 px icon cap, bespoke 22 px row/header heights), ratios/centering (mannequin ratios, weighted columns, glyph offsets, font line heights 13/16/17/18/19), colors/thresholds/data (RGBA, drag/paint thresholds 4 px, range values) and one-off local offsets. No new constant or `UiRects` abstraction was added because existing constants covered every repeated true spacing literal and repeated 22 px values have different meanings. Added `TestUiSpacingContractGuard` test-first (RED: missing `UiSpacing` defaults/audit markers; GREEN after migration/docs) pinning `UiSpacing` constant values, shared defaults, `ProfileSummaryPanel`/`EquipmentMetadataPanel` migrations and doc/task markers (suite 370 → 371). `pwsh scripts/verify.ps1` passed (build 0 warnings/0 errors, 371/371 tests, localization 0 errors/0 warnings); no commit or DLL copy.
L3. 2026-12-24 — runtime confirmation: user tested the latest DLL and reported all indicated in-game checks work; spacing standardization values were visually confirmed with no visual change observed. Current automated suite is 373 after the detail navigation hotkey tooltip follow-up (`odd/tasks/detail-panel-selection-sync.md` L2); no spacing code changed since L2.

## Panel sizes (dynamic and fixed)

### Dynamic (percentage-based, clamped)
- Left column (Work Control): `Mathf.Clamp(width * 0.22f, LeftColumnMin, LeftColumnMax)` → ~22%, min 120, max 260.
- Body height: `Mathf.Max(40f, inRect.yMax - Pad - bodyTop)`.
- Panel width: `Mathf.Clamp(width * 0.8f, 400f, 900f)` (suggested for modals).

### Fixed (absolute)
- Resize grip: 160×12, centered top.
- Close button: 18×18, top-right.
- Row height: 28px, gap 4px.
- Icon small/medium/large: 16/20/24.
- Dropdown width: 200-260px.
- Max visible rows without scroll: 8-10.

### Constants to add to UiSpacing
- `LeftColumnRatio = 0.22f`, `LeftColumnMin = 120f`, `LeftColumnMax = 260f`.
- `MinPanelWidth = 400f`, `MaxPanelWidth = 900f`, `MinBodyHeight = 40f`.
- `ResizeGripWidth = 160f`, `ResizeGripHeight = 12f`.
- `CloseButtonSize = 18f`.
- `IconSmall = 16f`, `IconMedium = 20f`, `IconLarge = 24f`.
- `DropdownMinWidth = 200f`, `DropdownMaxWidth = 260f`.
- `MaxVisibleRows = 10`.

## Repeated Rect patterns (candidates for Ui helpers)

- `new Rect(area.x, area.y, area.width, 20f)` (×6) → `UiRects.FullWidthRow(area, 20f)` or `UiSpacing.LabelRowHeight`.
- `new Rect(0f, 0f, inRect.width, 28f)` (×6) → `UiRects.HeaderRow(inRect)`.
- `new Rect(0f, y, width, 20f)` (×3) → row helper.
- `new Rect(rect.x, rect.y + 24f, rect.width, Mathf.Max(0f, rect.height - 24f))` (×3) → `UiRects.BodyBelowHeader(rect, 24f)`.
- `new Rect(inRect.xMax - Pad - 120f, titleY + 2f, 120f, 24f)` etc. → button row helper.

Proposed: create `UiRects` (or extend `UiSpacing`) with helper methods for these repeated patterns, then migrate views to use them (behavior-preserving).
