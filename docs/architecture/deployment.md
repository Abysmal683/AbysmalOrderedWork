---
title: Deployment
owner: Abysmal683
sources:
  - About/About.xml
  - scripts/verify.ps1
verified: 9ba4402
status: current
---

# Deployment

Abysmal Ordered Work is a RimWorld mod, not a service. There is no server-side deployment.

## Environments

- **Development**: local RimWorld install pointed to by `RimWorldDir` in `Source/AbysmalOrderedWork.csproj`.
- **Release**: zipped mod folder copied to `RimWorld/Mods/AbysmalOrderedWork`.

## Release steps

1. Run `pwsh scripts/verify.ps1` (build + tests + localization parity).
2. Copy `Assemblies/AbysmalOrderedWork.dll` and `Assemblies/AbysmalOrderedWork.Core.dll` plus `Defs/`, `Languages/`, `Textures/`, `About/` to the release folder.
3. Bump `modVersion` in `About/About.xml` and update `CHANGELOG.md`.

> Inferred: release is manual; no CI pipeline is present in the repository.
