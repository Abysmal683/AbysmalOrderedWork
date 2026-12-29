# Abysmal Framework slice 2 migration (Implemented; runtime validation pending)

Status: **Implemented — automated verification complete; runtime validation pending (not validated in-game).** Abysmal Framework 0.2.0 is published and exposes the Slice 2 types in `Abysmal.Framework.UI.Layout` / `Abysmal.Framework.Core`; Ordered Work now consumes them, deletes the 10 local duplicates and wires the four framework hooks once at startup.

## Specs

- S1 (user decision, 2026-12-29): implement Slice 2 consumption after the owner authorized proceeding:

```text
vale procede
```

- S2 (scope, 2026-12-29): delete exactly the 10 local duplicates (`Source/OrderedWork.Core/UiScrollRules.cs`, `Source/UI/Layout/UiInset.cs`, `UiKeyBindings.cs`, `UiDragGhost.cs`, `UiDragPriority.cs`, `UiDragToggle.cs`, `UiDragState.cs`, `UiDragList.cs`, `UiScrollPane.cs`, `Source/UI/WorkPanel/WorkGridScrollView.cs`), migrate all `Source/**/*.cs` and `Tests/OrderedWork.Tests/Program.cs` references to `Abysmal.Framework.UI.Layout`/`Abysmal.Framework.Core` without behavior changes, configure the framework hooks once in `OrderedWorkStartup` before any early return/settings access, update moved-source guards and add `TestAbysmalFrameworkSlice2MigrationContract`, create this task record with runtime validation pending, and reconcile docs/current state. No duplicate `Abysmal.Framework.dll` in `Assemblies/`; framework-first `scripts/verify.ps1` stays intact; no commit and no RimWorld sync.

## Scope and design

- Deleted the 10 duplicate local source files listed in S2; all local `OrderedWork.Core.UiScrollRules` and `OrderedWork.UI.Layout.{UiInset,UiKeyBindings,UiDrag*,UiScrollPane}` definitions are gone (and `OrderedWork.UI.WorkGridScrollView` moved to `Abysmal.Framework.UI.Layout`).
- Migrated references across 22 `Source/**/*.cs` files total: 21 files received the missing framework usings for their moved-type references (existing `OrderedWork.*` domain usings preserved; no reference rewrites beyond usings) and `Source/Startup/OrderedWorkStartup.cs` adds the hook wiring plus `using Abysmal.Framework.UI.Layout;`. `Tests/OrderedWork.Tests/Program.cs` already imported both framework namespaces; only its moved-source guards, repository-root marker and contract test changed.
- No behavior or unrelated refactor changed. Framework types/members are ported verbatim per `AbysmalFramework/API.md` §6 (including the provider/logger/move-target adaptations and the accessibility widenings in the framework).

## Framework hooks (`OrderedWorkStartup.ConfigureFrameworkHooks`)

Called at the top of the static constructor before the `try`/settings early-return so hooks are always assigned even without settings access:

```csharp
UiDragGhost.DestinationBodyProvider = () => OrderedWorkMod.Settings?.equipmentApparelDragGap;
UiDragGhost.WorkControlDestinationBodyProvider = () => OrderedWorkMod.Settings?.workControlDragSlotBody;
UiDragState.Log = (category, message) => OrderedWorkMod.DebugLog(
    "[OrderedWork]" + message,
    category == "WorkControl" ? OrderedWorkLogCategory.WorkControl : OrderedWorkLogCategory.Config);
UiDragList.MoveTargetIndex = EquipmentInventoryViewRules.MoveTargetIndex;
```

The logger lambda prepends `[OrderedWork]` because `OrderedWorkMod.DebugLog` itself prepends `[OrderedWork] `, preserving the legacy player-log output byte-for-byte.

## Evidence

- Build: `pwsh scripts/verify.ps1` exit 0; Abysmal Framework Release build 0 warnings/0 errors; OrderedWork Release build 0 warnings/0 errors (pre-existing test-project CS8632 nullable warnings remain).
- Tests: suite 521→522; `All tests passed.`; new registered `TestAbysmalFrameworkSlice2MigrationContract` pins the 10 duplicates absent, framework types/usings in source, the 4 startup hook assignments before the startup `try`, no old `OrderedWork.Core.UiScrollRules`/`OrderedWork.UI.Layout.{UiInset,UiKeyBindings,UiDrag*,UiScrollPane}` (plus `OrderedWork.UI.WorkGridScrollView`) namespace references in `Source`, and no old local moved-file reads left in tests.
- Moved-type source guards repointed to sibling framework files (`../AbysmalFramework/Source/Core/UiScrollRules.cs`, `../AbysmalFramework/Source/UI/Layout/{UiScrollPane,WorkGridScrollView,UiKeyBindings,UiDragGhost}.cs`), preserving coverage.
- Localization: 0 errors / 0 warnings; no localization changes.
- Duplicate DLL rule: `Assemblies/Abysmal.Framework.dll` absent; `Private=false` on `Source`/`Core` references; `Private=true` only on tests; framework-first `scripts/verify.ps1` unchanged.
- Docs/current state reconciled (11 docs in scope plus this task): `README.md`, `STATUS.md`, `CHANGELOG.md`, `CHECKLIST.md`, `docs/README.md`, `docs/reference/features.md`, `docs/reference/verification.md`, `docs/how-to/develop.md`, `docs/how-to/install.md`, `docs/explanation/equipment-drag-model.md`, `docs/reference/ui-gadgets.md`; old local source paths updated to framework paths; Abysmal Framework **0.2.0+** prerequisite documented.
- TDD RED evidence: before implementation the repository build failed with 32 `CS0104` ambiguity errors between local `OrderedWork.UI.Layout` types and the published `Abysmal.Framework.UI.Layout` types; after implementation the focused test passed and the suite reached 522/522.

## Runtime pending (not validated in-game)

- Runtime validation of the consumed UI scroll/drag/log hooks is **pending** and must not be marked validated here: in a throwaway colony with Abysmal Framework 0.2.0+ active before Ordered Work, verify `UiScrollPane`/`WorkGridScrollView` scrolling and Shift+wheel behavior, drag previews/gap/slot-body behavior following `OrderedWorkSettings` through the startup providers, `UiDragList` reorder via `EquipmentInventoryViewRules.MoveTargetIndex`, and Diagnostics WorkControl/Config drag log output through `UiDragState.Log` (silent when disabled, legacy `[OrderedWork]` output when enabled), with no duplicate framework DLL in `Assemblies/`.

## Risk

- The framework is a required external dependency (0.2.0+); a missing/older framework DLL breaks the build or drops the consumed Slice 2 types. `scripts/verify.ps1` builds the sibling framework first and task guards pin the hook wiring, but in-game behavior of the moved UI helpers and logger hook remains unvalidated until runtime testing.

## Log

L1. Slice 2 consumption implemented (2026-12-29; owner request S1 "vale procede"): deleted the 10 local duplicates; migrated references in 22 `Source/**/*.cs` files (21 adding required framework usings, 1 startup hook wiring) plus `Tests/OrderedWork.Tests/Program.cs`; added `OrderedWorkStartup.ConfigureFrameworkHooks()` with the four hook assignments before the existing try/settings early-return; repointed moved-type source guards to sibling `AbysmalFramework/Source/...` files (including `FindRepoRoot` marker to `Source/OrderedWork.csproj`); added registered `TestAbysmalFrameworkSlice2MigrationContract` (suite 521→522). Observed RED as the pre-implementation compile failure (`CS0104` ambiguity between local and framework Slice 2 types), then GREEN: `pwsh scripts/verify.ps1` exit 0, Framework/OrderedWork builds 0 warnings/0 errors, tests 522/522 passed, localization 0 errors/0 warnings; no bundled `Abysmal.Framework.dll`; no commit or RimWorld sync. Runtime validation of UI scroll/drag/log hooks remains pending (see `## Runtime pending`). Docs reconciled preserving history: `README.md`, `STATUS.md`, `CHANGELOG.md`, `CHECKLIST.md`, `docs/README.md`, `docs/reference/features.md`, `docs/reference/verification.md`, `docs/how-to/develop.md`, `docs/how-to/install.md`, `docs/explanation/equipment-drag-model.md`, `docs/reference/ui-gadgets.md`.
