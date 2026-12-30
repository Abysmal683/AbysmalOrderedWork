---
title: verification
owner: TBD
sources:
  - docs/reference/verification.md
verified: 9ba4402
status: stale
---

# Build verification

Last reviewed: **2026-12-30**. Version: **0.3.0** (first functional release version, alpha suffix dropped). Current suite: **528/528** (Hide Work/Schedule main-tab switches added 2 focused tests, 524→526; Defs technical-rename completion bugfix added 1 focused test, 526→527; recommendation pins right-click removal added 1 focused test, 527→528), build 0 warnings/0 errors, localization 0/0.

## `scripts/verify.ps1`

Run from the repository root:

```powershell
pwsh scripts/verify.ps1
```

It performs:

1. `dotnet build ../AbysmalFramework/Source/Abysmal.Framework.csproj -c Release` (sibling path derived from the repo root's parent; `RimWorldDir` is forwarded when supplied). It fails clearly before continuing if the framework project or its output `Assemblies/Abysmal.Framework.dll` is missing.
2. `dotnet build Source/AbysmalOrderedWork.csproj -c Release`
3. `dotnet run --project Tests/AbysmalOrderedWork.Tests/AbysmalOrderedWork.Tests.csproj -c Release`
4. EN/ES/ES-LatAm key parity and duplicate-key checks for all keyed files; the localization check also scans source `ConfigText(...)`/local `T(...)` references (the missing `AbysmalOrderedWork.Config.Common.Cancel` key at Config Mod → WorkTypes → Split → edit existing split → Cancel was restored in EN/ES/ES-LatAm)

The main project (`Source/AbysmalOrderedWork.csproj`) references `Abysmal.Framework.dll` with `Private=false`, and `Source/AbysmalOrderedWork.Core/AbysmalOrderedWork.Core.csproj` references `..\..\..\AbysmalFramework\Assemblies\Abysmal.Framework.dll` with `Private=false`, so `Assemblies/` never contains a framework DLL; the test project references the same DLL with `Private=true`, so it is copied only into the test output. The final migration guard test `TestAbysmalFrameworkMigrationContract` pins the `About/About.xml` dependency/loadAfter entries, all three csproj references, the framework-first verify step, absence of the 10 duplicate framework source files and bundled DLL, and no old pre-rename name-error keys or extracted namespaces in `Source/`. It does **not** install the mod and it is **not** a CI workflow. Abysmal Framework slice 1 migration T1-T5 is complete: T5 is closed as an owner-reported runtime pass (2026-12-28, general pass not itemized per checklist entries 1-5) with coordinator log evidence from `C:/Users/navar/AppData/LocalLow/Ludeon Studios/RimWorld by Ludeon Studios/Logs/Player.log` (1627 lines, 2026-12-28 20:24): 0 Exception lines, 0 assembly-load/missing-dependency failures, load order line 910 `- Abysmal683.AbysmalFramework` before line 922 `- Abysmal683.AbysmalOrderedWork`; one startup WARN line 289 `Mod Abysmal Ordered Work dependency (Abysmal683.AbysmalFramework) needs to have <downloadUrl> and/or <steamWorkshopUrl> specified.` is a framework-side `About.xml` gap owned by the framework session, not Abysmal Ordered Work. The slice 2 guard test `TestAbysmalFrameworkSlice2MigrationContract` pins the 10 deleted duplicates, the required `Abysmal.Framework.Core`/`Abysmal.Framework.UI.Layout` types and source usings, the four `AbysmalOrderedWorkStartup` hook assignments, no old local namespaces, and no old local source reads in tests. Abysmal Framework **0.2.0 or later** is required for the consumed Slice 2 APIs; the UI scroll/drag/log hook runtime is closed as an owner-reported pass (2026-12-29, general pass not itemized, no issues observed in-game, ES: "comprobado, sin problemas dentro del juego").

The Defs technical rename guard `TestDefsTechnicalRenameGuard` scans `Defs/**/*.xml` for pre-rename `(?<!Abysmal)OrderedWork` tokens and asserts the job defNames/driver classes and WorkControl `tabWindowClass` equal the current prefixed identifiers used by `Source/`.

Owner-confirmed runtime validation (2026-12-29; latest DLL): the Scheduler and Equipment clipboards and the WorkType display-language fix are owner-confirmed working in-game (clipboards and WorkType language explicitly confirmed); latest DLL validation is owner-confirmed generally, including the hidden-WorkType reference reset and Emergency equipment intent API build compatibility (external-caller auto-dress remains a future Security-integration scenario, not an invented itemized test).

## Build path overrides

The project has local defaults, but no hardcoded path is required for another machine:

```powershell
pwsh scripts/verify.ps1 `
  -RimWorldDir "D:\path\to\RimWorld" `
  -HarmonyDir "D:\path\to\Harmony\Assemblies"
```

Equivalent MSBuild properties are `RimWorldDir` and `HarmonyDir`. `RimWorldDir` is also passed to the Abysmal Framework build; `HarmonyDir` applies only to Abysmal Ordered Work. The framework repository is resolved as `../AbysmalFramework` relative to this repo root.

## Nullable and analyzers

| Project | Nullable | Analyzers |
|---|---|---|
| `AbysmalOrderedWork.Core` | enabled | enabled; warning-free |
| `AbysmalOrderedWork` main | enabled; all files migrated | enabled; nullable warnings as errors |
| Tests | disabled | not enabled |

The main project is nullable-enabled and warning-free. Keep new equipment/UI code free of `!` and per-frame allocations.

## CI

No host workflow is configured yet. The local verification command is the current gate; a CI job should call the same script once a host is chosen.
> Migrated content: see the corresponding feature/operations doc; this reference is retained for lookup.
