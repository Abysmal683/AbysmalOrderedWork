# Accessibility: Work Control filter dropdown

## Specs

S1. The "Filtrar trabajo" (Filter work) dropdown in Work Control must remain usable with 100+ WorkTypes: no button grid that overflows or requires excessive scrolling.

S2. Replace selectable buttons with zebra-striped rows with a visible border, so each row is recognizable as selectable (not just clickable text).

S3. Add a search box at the top of the dropdown that filters rows by WorkType name OR WorkGiver name (case-insensitive, language-aware via localization keys, not hardcoded strings).

S4. The search must update results dynamically as the user types (no submit button), and must handle empty results gracefully ("no matches").

S5. Reuse existing `UiSearchField` (`Source/UI/Layout/UiSearchField.cs`) and localization keys; do not introduce new hardcoded UI strings.

S6. Preserve existing behavior: filter scope (Line/Palette/Both), Not toggle, and the 10-row visible limit with scrollbar for overflow beyond search.

## Tasks

T1. Document current implementation (Dialog_WorkControlDetails / MainTabWindow_WorkControl filter) — S1-S6. Route: inline. Commit.
T2. Implement zebra+border rows + search box in filter dropdown — S2, S3, S4. Route: inline (small). Commit.
T3. Verify localization parity (ES/ES-LatAm) and run verify.ps1 — S5. Route: inline. Commit.

## Log

L1. User reported: filter dropdown not scalable with many WorkTypes; suggested zebra rows + bordered + search by name/giver, language-dynamic.

## Visual polish (post-test feedback)

T4. Add internal padding to filter rows so text is not flush with border.
T5. Soften row border; use Ui zebra intercalation; make hover highlight identify selected row (instead of border on every row). Reference: anchor gizmo styling.
T6. Increase row height slightly for readability.
T7. Verify in-game; run verify.ps1 + sync DLL.
