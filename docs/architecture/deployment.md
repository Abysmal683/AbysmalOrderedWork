---
title: Deployment
owner: nightmare123487
sources:
  - About/About.xml
  - scripts/verify.ps1
verified: 77dce71
status: current
---

# Deployment

Ordered Work is a RimWorld mod, not a service. There is no server-side deployment.

## Environments

- **Development**: local RimWorld install pointed to by `RimWorldDir` in `Source/OrderedWork.csproj`.
- **Release**: zipped mod folder copied to `RimWorld/Mods/OrderedWork`.

## Release steps

1. Run `pwsh scripts/verify.ps1` (build + tests + localization parity).
2. Copy `Assemblies/OrderedWork.dll` and `Assemblies/OrderedWork.Core.dll` plus `Defs/`, `Languages/`, `Textures/`, `About/` to the release folder.
3. Bump `modVersion` in `About/About.xml` and update `CHANGELOG.md`.

> Inferred: release is manual; no CI pipeline is present in the repository.
