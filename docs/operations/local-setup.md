---
title: Local setup
owner: nightmare123487
sources:
  - scripts/verify.ps1
  - Source/OrderedWork.csproj
verified: db7006b
status: current
---

# Local setup

1. Install RimWorld 1.7 and Harmony.
2. Clone into `RimWorld/Mods/OrderedWork`.
3. Build: `pwsh scripts/verify.ps1` (paths overridable via `RimWorldDir`, `HarmonyDir`).
4. Enable the mod in the game's mod list.

See `docs/how-to/develop.md` for details.
