# UI spacing standardization

## Status

Partially implemented — `UiSpacing` constants and docs exist and are used; migration audit/batches T2–T6 remain partial/backlog (some literals remain, e.g. `ProfileSummaryPanel`/`WorkControlRows`); measures-aesthetics T4 covers panel sizing separately. Open backlog, not blocking current rounds.
Audited 2026-12-24 (current suite 370, build/localization clean): partial/backlog remains open; not complete and not discarded.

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
