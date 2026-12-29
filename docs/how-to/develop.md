---
title: develop
owner: TBD
sources:
  - docs/how-to/develop.md
verified: 9ba4402
status: stale
---

# How to build and test

Last reviewed: **2026-12-29**.

## Prerequisites

- **Abysmal Framework 0.2.0 or later** is required: Slice 2 consumes its `Abysmal.Framework.Core.UiScrollRules` types, `Abysmal.Framework.UI.Layout` layout/drag/scroll types (`UiInset`, `UiKeyBindings`, `UiDrag*`, `UiScrollPane`, `WorkGridScrollView`) and the startup hooks assigned once by `AbysmalOrderedWorkStartup.ConfigureFrameworkHooks()`.
- The sibling `AbysmalFramework` repository next to this repo (`../AbysmalFramework`), with `Source/Abysmal.Framework.csproj`.
- `Source/AbysmalOrderedWork.csproj` references `..\..\AbysmalFramework\Assemblies\Abysmal.Framework.dll` with `Private=false` so Abysmal Ordered Work never bundles a duplicate framework DLL.
- `Source/AbysmalOrderedWork.Core/AbysmalOrderedWork.Core.csproj` also references `..\..\..\AbysmalFramework\Assemblies\Abysmal.Framework.dll` with `Private=false` so Core resolves the shared framework types without copying the DLL.
- `Tests/AbysmalOrderedWork.Tests/AbysmalOrderedWork.Tests.csproj` references `..\..\..\AbysmalFramework\Assemblies\Abysmal.Framework.dll` with `Private=true`, so the DLL is copied only to the test output.

## Build and test

`pwsh scripts/verify.ps1` builds Abysmal Framework first (passing `RimWorldDir` when supplied), fails clearly if the framework project or its output DLL is missing, then builds Abysmal Ordered Work, runs the tests and checks localization.

Manual equivalent, in order:

```powershell
dotnet build ../AbysmalFramework/Source/Abysmal.Framework.csproj -c Release
dotnet build Source/AbysmalOrderedWork.Core/AbysmalOrderedWork.Core.csproj -c Release
dotnet build Source/AbysmalOrderedWork.csproj -c Release
dotnet run --project Tests/AbysmalOrderedWork.Tests/AbysmalOrderedWork.Tests.csproj -c Release
```
