# Accessibility: Work Control filter dropdown

Status: Complete — implemented and user-confirmed at runtime (2026-12-24; no issues observed).
Audited 2026-12-24 (suite 510, build/localization clean): implementation complete and user-confirmed at runtime; historical notes below preserved.

## Specs

S1. The "Filtrar trabajo" (Filter work) dropdown in Work Control must remain usable with 100+ WorkTypes: no button grid that overflows or requires excessive scrolling.

S2. Replace selectable buttons with zebra-striped rows with a visible border, so each row is recognizable as selectable (not just clickable text).

S3. Add a search box at the top of the dropdown that filters rows by WorkType name OR WorkGiver name (case-insensitive, language-aware via localization keys, not hardcoded strings).

S4. The search must update results dynamically as the user types (no submit button), and must handle empty results gracefully ("no matches").

S5. Reuse existing `UiSearchField` (`Source/UI/Layout/UiSearchField.cs`) and localization keys; do not introduce new hardcoded UI strings.

S6. Preserve existing behavior: filter scope (Line/Palette/Both), Not toggle, and the 10-row visible limit with scrollbar for overflow beyond search.

## Tasks

- [x] T1. Document current implementation (Dialog_WorkControlDetails / MainTabWindow_WorkControl filter) — S1-S6. Route: inline. Commit.
  - Done: current Work Control filter picker verified in `Source/UI/MainTab/MainTabWindow_WorkControl.Search.cs` (`MainTabWindow_WorkControl.WorkTypeComboWindow`); documented in this task and the current reference docs. Commit ownership stays with parent.
- [x] T2. Implement zebra+border rows + search box in filter dropdown — S2, S3, S4. Route: inline (small). Commit.
  - Done: initial implementation `45a940b2` (search + zebra rows), visual polish `a6491faa` (padding, tooltip, hover), shared picker standard `5696f717`; current code uses `UiPresetDialog.DrawFrame`, `UiSearchField.Draw`, `UiPresetDialog.DrawPickerRow` (`UiZebra.Draw` + `UiBorder` hover/selected), `UiPresetDialog.DrawEmptyState` with `OrderedWork.Common.NoMatches`, and `UiScrollPane` with a private owner.
- [x] T3. Verify localization parity (ES/ES-LatAm) and run verify.ps1 — S5. Route: inline. Commit.
  - Done: `pwsh scripts/verify.ps1` passed; localization 0 errors / 0 warnings and tests 343/343. Commit ownership stays with parent.

## Visual polish (post-test feedback)

- [x] T4. Add internal padding to filter rows so text is not flush with border.
  - Done: shared `UiPresetDialog.DrawPickerRow` applies `PresetDialogMetrics.CardInset` before drawing the label text (`Source/UI/Layout/UiPresetDialog.cs`).
- [x] T5. Soften row border; use Ui zebra intercalation; make hover highlight identify selected row (instead of border on every row). Reference: anchor gizmo styling.
  - Done: `DrawPickerRow` draws `UiZebra.Draw` alternating row backgrounds and `UiBorder.Draw` only on hover/selected; color standardization touched `e57630b7` and `4051b574`.
- [x] T6. Increase row height slightly for readability.
  - Done: `WorkTypeComboWindow.RowRect` uses `PresetDialogMetrics.RowHeight` (32) and `PresetDialogMetrics.RowGap` (4).
- [x] T7. Verify in-game; run verify.ps1 + sync DLL (user-confirmed at runtime 2026-12-24; no issues observed).
  - Confirmed: runtime visual verification user-confirmed in-game 2026-12-24 with no issues observed; `verify.ps1` passed (343/343 at the time, localization 0/0); DLL sync/copy remains parent-owned.

## Implementation evidence

Current state reference: `Source/UI/MainTab/MainTabWindow_WorkControl.Search.cs` at `d4639e57` (initial filter dropdown `45a940b2`, polish `a6491faa`, shared picker standardization `5696f717`).

- S1: the picker is a content-capped draggable, non-resizable `Window` sized through `PresetDialogMetrics.PickerWindowSize` / `PickerRowWidth` and scrolled through `UiScrollPane`, instead of a button grid.
- S2: rows are drawn by `UiPresetDialog.DrawPickerRow`, which calls `UiZebra.Draw(row, rowIndex)` and applies `UiBorder.Draw` on hover/selected rows; labels remain selectable by click/double-click/Enter and Up/Down.
- S3: `UiSearchField.Draw` filters `WorkOrderService.GetAvailableWorkTypes()` case-insensitively by localized WorkType display name (`WorkTypePaletteView.DisplayName`) or any giver `defName` in `workGiversByPriority`; the current selected filter is excluded and the search placeholder uses the localized `OrderedWork.WorkControl.FilterSearchTip` key.
- S4: filtering runs on every `DoWindowContents` draw update with no submit button; search changes reset selection/scroll; a zero-result list renders `UiPresetDialog.DrawEmptyState` with the localized `OrderedWork.Common.NoMatches` label ("No matches"). `showAny` adds the localized `Any` row only when a Work filter is active.
- S5: the dropdown uses the shared `UiSearchField` and existing localization keys (`FilterWork`, `FilterSearchTip`, `Any`, `AnyTip`, `Common.NoMatches`, giver tooltip keys); ES/ES-LatAm parity verified 0/0.
- S6: the surrounding Work Control search row still exposes the `Line`/`Palette`/`Both` scope cycle (`NextScope`), the `Not` invert toggle (`invertWorkFilter`), and the 10-visible-row cap (`PresetDialogMetrics.MaxVisibleRows` / content-capped picker height) with `UiScrollPane` overflow.
- T1: implementation documented from current source and reference docs (`docs/reference/work-control.md`, `docs/reference/ui-gadgets.md`).
- T2: implemented and verified against current code (`WorkTypeComboWindow` above).
- T3: verified with `pwsh scripts/verify.ps1` (suite 343/343, localization 0 errors / 0 warnings).
- T4-T6: verified against `UiPresetDialog.DrawPickerRow` padding/border/zebra behavior and `WorkTypeComboWindow.RowRect` row height.
- T7: in-game runtime visual verification user-confirmed 2026-12-24 with no issues observed; DLL sync remains parent-owned.

## Log

L1. User reported: filter dropdown not scalable with many WorkTypes; suggested zebra rows + bordered + search by name/giver, language-dynamic.

L2. Closed as documentation: verified S1-S6/T1-T7 against current source and `pwsh scripts/verify.ps1` (tests 343/343, localization 0 errors / 0 warnings), updated task checkboxes with done notes, and left T7 runtime visual verification and DLL sync explicitly pending. No code changes, commit, or DLL copy in this docs-only pass.
