# Technical rename — AbysmalOrderedWork

Status: Done — technical rename applied and verified; parent owns commit and follow-up batch 2.
Related: odd/tasks/suite-rename.md

## Specs

- S1: Public display name is `Abysmal Ordered Work`; full technical identity is `AbysmalOrderedWork`.
- S2: Token mapping across code/tests/scripts/About/Languages (contents AND file/directory names): `OrderedWork` -> `AbysmalOrderedWork`; lowercase `orderedwork` -> `abysmalorderedwork`; existing `Abysmal Ordered Work` must not be doubled; spaced `Ordered Work` -> `Abysmal Ordered Work` when not already preceded by `Abysmal `.
- S3: This changes packageId `Abysmal683.AbysmalOrderedWork`, assemblies `AbysmalOrderedWork.dll`/`AbysmalOrderedWork.Core.dll`, projects/dirs `AbysmalOrderedWork`/`AbysmalOrderedWork.Core`/`AbysmalOrderedWork.Tests`, namespaces/classes, localization files/keys prefix `AbysmalOrderedWork.*`, Config path `Config/AbysmalOrderedWork`, settings/cleanup names, global-config/backup format strings, synthetic WorkType prefixes, log tags/messages. Existing test saves/config from pre-rename are intentionally incompatible; no migration required; tag v0.3.0 preserves baseline.
- S4: Excluded from this batch: `docs/steam/**` (Steam agent owns), `docs/brand/**`, `About/ModIcon.png`, `odd/tasks/steam-workshop-assets.md`; historical docs/directories committed later in batch 2; no runtime behavior changes beyond identifiers/paths/strings.
- S5: Marker `Abysmal.Framework` dependency reference/path remains unchanged (`..\..\AbysmalFramework` etc); never bundle framework DLL.

## Tasks

- T1: Write plan. Done.
- T2: Mechanical rename/apply. Done across `Source`, `Tests`, `scripts`, `About/About.xml`, `Languages` (contents and 32 file + 2 directory names); stale old `Assemblies/OrderedWork*` DLL/PDB removed before rebuild.
- T3: Verify/record evidence. Done.

## Log

- L1: Owner request summary: full technical rename selected after stable baseline tag `v0.3.0`; breaking packageId/assembly/namespace/config/save identity; worker does not commit.
- L2: Applied ordered regex mapping (`OrderedWork` -> `AbysmalOrderedWork`, `orderedwork` -> `abysmalorderedwork`, `Ordered Work` -> `Abysmal Ordered Work` without doubling) to 422 text files; preserved 20 UTF-8 BOMs and 72 CRLF/350 LF files. Renamed 32 files and 2 directories; About.xml name stays `Abysmal Ordered Work`, packageId `Abysmal683.AbysmalOrderedWork`; localization keys `AbysmalOrderedWork.*` and title value `Abysmal Ordered Work`; framework reference paths unchanged.
- L3: `pwsh -NoProfile scripts/verify.ps1` exit 0: 524/524 tests passed, localization 0 errors/0 warnings, Verification passed; Assemblies rebuilt as `AbysmalOrderedWork.dll`/`AbysmalOrderedWork.Core.dll` (+PDB) with no framework DLL. All 53 warnings are pre-existing CS8632 nullable-annotation warnings in the Tests project (`Nullable` disabled on base). `git diff --check` exit 0; specified token check count 0; `AbysmalAbysmal` count 0; no old renamed paths remain.
- L4: Residual cleanup: renamed camelCase `orderedWork*` identifiers to `abysmalOrderedWork*` in `GlobalCleanupRules.cs`, `SaveCleanupBackend.cs`, `SaveCleanupRules.cs` and Tests `Program.cs`; renamed script env vars to `ABYSMALORDEREDWORK_RIMWORLD_DIR` / `ABYSMALORDEREDWORK_HARMONY_DIR` in `scripts/verify.ps1`. Reran `pwsh -NoProfile scripts/verify.ps1` exit 0: 524/524 tests passed, localization 0 errors/0 warnings, Verification passed; Source/Core build 0 warnings/0 errors; residual old-token checks 0; `git diff --check` exit 0.
