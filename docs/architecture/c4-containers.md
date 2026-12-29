---
title: Abysmal Ordered Work — C4 containers
owner: TBD
sources:
  - Source/AbysmalOrderedWork.csproj
  - Source/AbysmalOrderedWork.Core/AbysmalOrderedWork.Core.csproj
  - Tests/AbysmalOrderedWork.Tests/AbysmalOrderedWork.Tests.csproj
verified: 9ba4402
status: draft
---

# C4 containers

| Container | Tech | Role |
|---|---|---|
| AbysmalOrderedWork.dll | C# (RimWorld mod) | Harmony patches, UI, jobs, services |
| AbysmalOrderedWork.Core.dll | C# (pure Core) | Models, resolver, editor context (testable without RimWorld) |
| AbysmalOrderedWork.Tests | C# test runner | Core/profile rules (327/327) |

## Notes

- Core is kept RimWorld-free so tests run without Assembly-CSharp.
- `verify.ps1` builds all three and runs Core tests + localization parity.
