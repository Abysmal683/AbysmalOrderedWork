---
title: verification
owner: TBD
sources:
  - docs/reference/verification.md
verified: 9ba4402
status: stale
---

# Build verification

Last reviewed: **2026-12-25**. Current suite: **519/519**.

## `scripts/verify.ps1`

Run from the repository root:

```powershell
pwsh scripts/verify.ps1
```

It performs:

1. `dotnet build ../AbysmalFramework/Source/Abysmal.Framework.csproj -c Release` (sibling path derived from the repo root's parent; `RimWorldDir` is forwarded when supplied). It fails clearly before continuing if the framework project or its output `Assemblies/Abysmal.Framework.dll` is missing.
2. `dotnet build Source/OrderedWork.csproj -c Release`
3. `dotnet run --project Tests/OrderedWork.Tests/OrderedWork.Tests.csproj -c Release`
4. EN/ES/ES-LatAm key parity and duplicate-key checks for all keyed files

The main project references `Abysmal.Framework.dll` with `Private=false`, so `Assemblies/` never contains a framework DLL; the test project references the same DLL with `Private=true`, so it is copied only into the test output. It does **not** install the mod and it is **not** a CI workflow.

## Build path overrides

The project has local defaults, but no hardcoded path is required for another machine:

```powershell
pwsh scripts/verify.ps1 `
  -RimWorldDir "D:\path\to\RimWorld" `
  -HarmonyDir "D:\path\to\Harmony\Assemblies"
```

Equivalent MSBuild properties are `RimWorldDir` and `HarmonyDir`. `RimWorldDir` is also passed to the Abysmal Framework build; `HarmonyDir` applies only to Ordered Work. The framework repository is resolved as `../AbysmalFramework` relative to this repo root.

## Nullable and analyzers

| Project | Nullable | Analyzers |
|---|---|---|
| `OrderedWork.Core` | enabled | enabled; warning-free |
| `OrderedWork` main | enabled; all files migrated | enabled; nullable warnings as errors |
| Tests | disabled | not enabled |

The main project is nullable-enabled and warning-free. Keep new equipment/UI code free of `!` and per-frame allocations.

## CI

No host workflow is configured yet. The local verification command is the current gate; a CI job should call the same script once a host is chosen.
> Migrated content: see the corresponding feature/operations doc; this reference is retained for lookup.
