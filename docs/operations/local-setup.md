---
title: Local setup
owner: nightmare123487
sources:
  - scripts/verify.ps1
  - Source/OrderedWork.csproj
  - Source/OrderedWork.Core/OrderedWork.Core.csproj
verified: 4cfc2b8
status: current
---

# Local setup

1. Install RimWorld 1.7 and Harmony.
2. Clone into `RimWorld/Mods/OrderedWork`.
3. Build and test:

```powershell
dotnet build Source/OrderedWork.Core/OrderedWork.Core.csproj -c Release
dotnet build Source/OrderedWork.csproj -c Release
dotnet run --project Tests/OrderedWork.Tests/OrderedWork.Tests.csproj -c Release
```

Or run the full gate: `pwsh scripts/verify.ps1` (build + tests + localization parity). Paths overridable via `RimWorldDir`, `HarmonyDir`.
4. Enable the mod in the game's mod list.

Migrated from `docs/how-to/develop.md` and `docs/how-to/install.md` (now stale).
