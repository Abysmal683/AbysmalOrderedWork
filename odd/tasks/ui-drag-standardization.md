# UI drag standardization batch

## Status

Complete — implemented in code/tests; no pending implementation or runtime requirement recorded.
Audited 2026-12-24 (current suite 370, build/localization clean): complete; no pending implementation or runtime requirement.

## Specs

S1. Create a reusable `UiDragToggle` helper (in Source/UI/Layout/UiDragToggle.cs) for drag-to-toggle groups: first affected row decides the target value; dragging across other rows applies that value; click toggles only once; disabled rows are skipped; MouseUp resets state. Migrate `Dialog_SkillFilter` and `Dialog_AnchorConfig` to use it. Behavior-preserving.

S2. Create a reusable `UiDragPriority` helper (in Source/UI/Layout/UiDragPriority.cs) that blocks parent window drag while the pointer is over a module rect (`BlockOver(Rect)` / `IsBlocked`). Migrate the existing `windowDragBlocked` usage in Dialog_WorkControlDetails, Dialog_EquipmentEditor, Dialog_AnchorConfig, Dialog_SkillFilter.

S3. Migrate `WorkTypePaletteView` (Source/UI/Palette/) to use `UiSpacing` and `UiColors` instead of hardcoded literals where they are spacing/colors (not domain icon sizes, which stay as literals).

S4. Behavior-preserving: verify.ps1 must pass (build, 92 tests, localization parity). Update docs only if needed.

## Tasks

T1. Create UiDragToggle + migrate Dialog_SkillFilter and Dialog_AnchorConfig. Route: inline.
T2. Create UiDragPriority + migrate windowDragBlocked usages. Route: inline.
T3. Migrate WorkTypePaletteView to UiSpacing/UiColors. Route: inline.
T4. Build/verify.ps1 + sync DLL. Route: inline.

## Log

L1. User asked to standardize drag UI across the ecosystem: identify ad-hoc drag, evaluate missing drag UI, standardize drag + hover/selected/state.
