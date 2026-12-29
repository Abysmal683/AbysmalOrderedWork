# WorkType display-language fix

Status: **Complete/closed** (implemented 2026-12-28; suite 520→521, build 0 warnings/0 errors, localization 0 errors/0 warnings; runtime validation owner-confirmed working in-game 2026-12-29).

## Specs

- S1 (owner request, verbatim): "WorkTypes in Work Control show Spanish even when the game is English."
- S2 (root cause confirmed by investigation): profiles store localized `Label`/`ActionWord`/`Description` captured in Spanish, and `OrderedWorkStartup` overwrote live `WorkTypeDef` text for every profile entry including vanilla/live WorkTypes.
- S3 (fix contract):
  - `OrderedWork.Core.WorkTypeLanguageRules` is the pure owner of the language decision: stored text applies only to custom/split entries (`!vanilla`), and display labels prefer live text for vanilla entries and stored text for custom splits with stored/live/defName fallbacks.
  - `OrderedWorkStartup.ApplyProfile` keeps live `labelShort`, `pawnLabel`, `gerundLabel` and `description` for vanilla/live WorkTypes; it still applies visibility/hidden, natural priority, giver wiring/order, split creation, and stored text for custom/split work types.
  - `WorkConfigProfileService.ReconcileWithLive` refreshes stored vanilla/live metadata (`Label`, `ActionWord`, `Description`) from the current live defs each reconciliation; custom splits stay untouched.
  - Split/Merge candidate labels resolve live labels for vanilla entries and stored labels for custom splits.
  - Profile JSON files are not migrated or modified; no framework repository changes.

## Root cause

Profile files captured the localized WorkType text at creation time (Spanish in the reported session). `OrderedWorkStartup.ApplyProfile` then assigned that stored text unconditionally to the live `WorkTypeDef` (`labelShort`, `pawnLabel`, `gerundLabel`, `description`), so switching RimWorld to English still displayed the stored Spanish labels in Work Control and every other live-def consumer. Split/Merge candidate rows also preferred the stored profile label over the live def label.

## Solution

- Added pure Core `Source/OrderedWork.Core/WorkTypeLanguageRules.cs`:
  - `ShouldApplyStoredText(bool vanilla)` returns true only for custom/split entries.
  - `ResolveDisplayLabel(vanilla, storedLabel, liveLabel, defName)` prefers non-empty live label for vanilla, non-empty stored label for custom splits, then the other source and finally `defName`.
- `Source/Startup/OrderedWorkStartup.cs`: `ApplyProfile` gates stored label/action-word/description assignment on `ShouldApplyStoredText(wt.Vanilla)`; visibility, hidden/`alwaysStartActive`, natural priority, giver wiring/order, split factory and cache rebuild remain unchanged. Custom split fallback behavior is preserved inside the guard.
- `Source/Config/WorkConfigProfileService.cs`: `ReconcileWithLive` refreshes `Label = workType.labelShort`, `ActionWord = workType.gerundLabel` and `Description = workType.description` for existing entries with `config.Vanilla`; custom splits keep stored metadata and the remaining giver/visibility reconciliation is unchanged.
- `Source/Mod/SplitMerge/SplitMergePanel.Candidates.cs`: both Order and Merge candidate label expressions use `WorkTypeLanguageRules.ResolveDisplayLabel(current?.Vanilla ?? true, current?.Label, liveDef?.labelShort, pair.Key)`.
- Audited other stored-label consumers: existing-splits list/editor paths only show custom splits (`!Vanilla`) and keep custom labels/behavior; profile metadata serialization and pure diff/snapshot code do not display vanilla labels in Work Control and were left unchanged.

## Log

- L1. User request (2026-12-28): "WorkTypes in Work Control show Spanish even when the game is English." Investigation confirmed profile-stored localized `Label`/`ActionWord`/`Description` captured in Spanish and `OrderedWorkStartup` overwriting live `WorkTypeDef` text for every profile entry including vanilla/live WorkTypes; requested fix now.
- L2. Resolution (2026-12-28): implemented `WorkTypeLanguageRules` plus ApplyProfile guard, ReconcileWithLive vanilla metadata refresh and Split/Merge candidate resolver, and added focused `TestWorkTypeLanguageRulesAndSourceGuards` (pure rule cases for both directions/fallbacks; source guards for ApplyProfile gating, ReconcileWithLive refresh and Candidates resolver). TDD: added the test first and observed RED (`dotnet run --project Tests/OrderedWork.Tests/OrderedWork.Tests.csproj -c Release` exit 1, `CS0103` missing `WorkTypeLanguageRules`), then implemented and observed GREEN (same command exit 0, all tests pass; suite 520→521). Docs updated: `docs/explanation/worktype-visibility.md`, `docs/reference/save-and-config.md`, current-state counts/entries in `README.md`, `STATUS.md`, `CHANGELOG.md`, `CHECKLIST.md`, `docs/README.md`, `docs/reference/features.md`, `docs/reference/verification.md`. Evidence: `pwsh scripts/verify.ps1` build 0 warnings/0 errors, tests 521/521, localization 0 errors/0 warnings. No profile JSON files, framework repo, `docs/steam/*` or `odd/tasks/steam-workshop-assets.md` touched; no commit or RimWorld sync.
- L3. Closeout (2026-12-29): owner-confirmed working in-game — the owner explicitly confirmed the WorkType display-language fix working in-game on 2026-12-29. Current docs reconciled to release version 0.3.0 and the missing `OrderedWork.Config.Common.Cancel` localization fix; task closed as Complete.
