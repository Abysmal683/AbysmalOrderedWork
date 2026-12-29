---
title: Local setup
owner: Abysmal683
sources:
  - scripts/verify.ps1
  - Source/AbysmalOrderedWork.csproj
  - Source/AbysmalOrderedWork.Core/AbysmalOrderedWork.Core.csproj
verified: 9ba4402
status: current
---

# Local setup

1. Install RimWorld 1.7 and Harmony.
2. Clone into `RimWorld/Mods/AbysmalOrderedWork`.
3. Build and test:

```powershell
dotnet build Source/AbysmalOrderedWork.Core/AbysmalOrderedWork.Core.csproj -c Release
dotnet build Source/AbysmalOrderedWork.csproj -c Release
dotnet run --project Tests/AbysmalOrderedWork.Tests/AbysmalOrderedWork.Tests.csproj -c Release
```

Or run the full gate: `pwsh scripts/verify.ps1` (build + tests + localization parity). Paths overridable via `RimWorldDir`, `HarmonyDir`.
4. Enable the mod in the game's mod list.

Migrated from `docs/how-to/develop.md` and `docs/how-to/install.md` (now stale).
