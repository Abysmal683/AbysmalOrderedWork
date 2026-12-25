# Abysmal Framework slice 1 migration (review and plan only)

Status: **planning only — no Ordered Work code changed.** Review of the shared framework slice 1 finished (2026-12-25); the owner chose "solo revisar y planificar" before any migration write. The migration itself is a large task that adds a required mod dependency, so it waits for the owner's go-ahead.

## Specs

- S1 (user decision, 2026-12-25): review the framework scaffold, verify signature parity and write the refactor plan without touching Ordered Work code:

```
Solo revisar y planificar — Reviso el andamiaje del framework, verifico paridad de firmas y dejo el plan del refactor por escrito sin tocar código de Ordered Work.
```

- S2 (shared plan, 2026-12-25): the shared framework is Abysmal Framework (`Abysmal.Framework` / `Abysmal.Framework.dll`, packageId `Abysmal683.AbysmalFramework`, UI keys `Abysmal.Framework.*`, author prefix `Abysmal683`). Framework -> Work & Clothes -> Security -> Medical. Slice 1 = leaf types; slice 2 = `UiScrollPane`/`UiDrag*` after layout constants; `UiWindowPolicy` + Config Mod shell last. Domain rules stay in each mod. No duplicate DLL; dependents declare `modDependencies` + `loadAfter`.

## Review evidence (read-only)

- Framework location: `D:/RimWorld_ModProjects/AbysmalFramework` (it was previously at `ColonySuite/Framework`; `ColonySuite/` now holds only its `README.md`). Contents: `About/About.xml`, `Assemblies/Abysmal.Framework.dll`, `Source/Abysmal.Framework.csproj`, `Source/Core/*.cs`, `Source/UI/Layout/*.cs`, `Source/Localization/AbysmalFrameworkText.cs`, `Languages/{English,Spanish,SpanishLatin}/Keyed/Abysmal.Framework.xml`, `Tests/Abysmal.Framework.Tests/`, plus `API.md` (frozen slice 1 API and migration contract) and `README.md`.
- API: `API.md` lists the frozen slice 1 surface: `AtomicJsonRecordStore<T>`, `CleanupPathRules`, `CleanupNameRules`, `LibraryRowRules`, `SaveNameRules`/`SaveNameValidation`/`SaveNameError`, `UiSpacing`, `UiColors`, `UiBorder`/`UiBorderStyle`/`UiBorderLayer`/`UiBorderPrecedence`, `SaveNameFieldState`/`SaveNameFieldRules`, `UiNameField`, `UiText`, `AbysmalFrameworkText.T`.
- Parity: normalized diff (namespace names and text helper names normalized) of each framework file against its Ordered Work duplicate shows 1 differing line for `AtomicJsonRecordStore`, `CleanupNameRules`, `CleanupPathRules`, `LibraryRowRules`, `SaveNameRules`, `UiSpacing`, `UiColors`, `UiBorder`, `UiValidation`; `UiNameField` shows 5 differing lines, explained by the new `UiText` helper (`API.md` §3 states identical metrics, padding, alignment and clipping; only the text lookup changes to `AbysmalFrameworkText.T`).
- Localization move: `SaveNameFieldRules.ErrorKey` now returns `Abysmal.Framework.Name.Error.Empty/ControlCharacter/InvalidCharacter/ReservedDeviceName/TrailingDotOrSpace` (5 keys EN/ES/ESLat). Ordered Work has 23 occurrences of `OrderedWork.Name.Error` in `Source/UI/Dialogs/Dialog_EquipmentSetImportName.cs`, `Dialog_FocusImportName.cs`, `Dialog_ScheduleImportName.cs`, `Source/UI/Layout/UiValidation.cs` and the three `Languages/*/Keyed/OrderedWork.xml`.
- Duplicates to delete in Ordered Work: `Source/OrderedWork.Core/{AtomicJsonRecordStore,CleanupPathRules,CleanupNameRules,LibraryRowRules,SaveNameRules}.cs` and `Source/UI/Layout/{UiSpacing,UiColors,UiBorder,UiValidation,UiNameField}.cs`.
- Reference surface in Ordered Work (`Source` files / `Tests` files): `UiSpacing` 102/1, `UiColors` 90/1, `UiBorder` 46/1, `SaveNameFieldState` 11/1, `SaveNameFieldRules` 11/1, `UiNameField` 11/1, `LibraryRowRules` 10/1, `SaveNameRules` 9/1, `AtomicJsonRecordStore` 5/1, `CleanupNameRules` 3/1, `CleanupPathRules` 3/1.
- Build wiring (`API.md` §4): Ordered Work `Source/OrderedWork.csproj` gets `<Reference Include="Abysmal.Framework">` with `<HintPath>..\..\AbysmalFramework\Assemblies\Abysmal.Framework.dll</HintPath>` and `<Private>false</Private>` (never bundle a duplicate DLL); the test project `Tests/OrderedWork.Tests/OrderedWork.Tests.csproj` references the same DLL with `<Private>true</Private>` (three levels up) or a `ProjectReference` to the Framework project; `scripts/verify.ps1` builds Ordered Work, runs the tests and `verify-localization.ps1` (`dotnet build Source\OrderedWork.csproj`, `dotnet run --project Tests\OrderedWork.Tests\OrderedWork.Tests.csproj`, localization check) and needs a Framework build step first.
- `About/About.xml` today: `packageId` `Abysmal683.OrderedWork`, `modVersion` 0.3.0-alpha.339, `supportedVersions` 1.7, `loadAfter` Harmony, RimWorld, Biotech, JobSplitter, Some More Jobs, Compact Work Tab; no `modDependencies`. `Assemblies/` holds `OrderedWork.dll`, `OrderedWork.Core.dll` and their PDBs.

## Tasks (planned, not started)

- T1 | Build and mod wiring: Framework build step in `scripts/verify.ps1`, `<Reference>` entries in both csproj files per `API.md` §4, `modDependencies` plus `loadAfter` entry for `Abysmal683.AbysmalFramework` in `About/About.xml`, and confirm no `Abysmal.Framework.dll` lands in `Assemblies/`.
- T2 | Namespace migration: replace `OrderedWork.Core`/`OrderedWork.UI.Layout` usings with `Abysmal.Framework.Core`/`Abysmal.Framework.UI.Layout` across the reference surface (about 250 files touch `UiSpacing`/`UiColors`/`UiBorder`), then delete the 10 duplicate files; keep the remaining domain types in `OrderedWork.Core`/`OrderedWork/UI`.
- T3 | Localization move: drop the five `OrderedWork.Name.Error.*` keys from the three language files, adapt the four source files that build or read those keys, and keep EN/ES/ESLat parity green in `verify-localization.ps1`.
- T4 | Tests: point the test project at the framework DLL, update assertions that expect the old error keys, and keep the Ordered Work suite green (510 tests at the last record).
- T5 | Runtime validation in a throwaway colony with the Framework mod installed: name-field errors in the equipment/focus/schedule import dialogs, save/export validation, cleanup dialog path checks and library rows; record the result.

## Risk

- item 5 (dependency and delivery): Ordered Work gains a required mod dependency (`Abysmal683.AbysmalFramework`) and a build-time reference to a DLL outside the repo. A missing or misplaced framework DLL breaks the build or, worse, ships a duplicate assembly. Mitigation: `Private=false` plus a verify.ps1 framework build step and a runtime check with the Framework mod installed.

## Decisions pending

- Owner go-ahead to start the migration (T1-T5).
- Whether Ordered Work's test project references the framework DLL by `HintPath` or by `ProjectReference` to the Framework csproj.
- Whether the `HintPath` stays relative (`..\..\AbysmalFramework\...`) or is driven by a property like `FrameworkDir` alongside `RimWorldDir`/`HarmonyDir`.

## Resolved

- Framework location confirmed permanent: `D:/RimWorld_ModProjects/AbysmalFramework` (folders renamed from `ColonySuite/Framework`; the user creates/opens that workspace).
- Wiring contract confirmed by the framework session from `API.md` §4: Source `HintPath` `..\..\AbysmalFramework\Assemblies\Abysmal.Framework.dll` with `Private=false`; Tests `HintPath` `..\..\..\AbysmalFramework\Assemblies\Abysmal.Framework.dll` with `Private=true` (the test project does copy it locally); runtime install of the Framework mod (`Abysmal683.AbysmalFramework`) with `modDependencies`/`loadAfter`; `verify.ps1` builds/checks the framework assembly before Ordered Work.
- Framework state: build 0/0, pure tests 8/8, keys 5/5/5 parity; paused after slice 1, no slice 2 yet; Ordered Work untouched.

## Log

L2. Framework session confirmed the new permanent path `D:/RimWorld_ModProjects/AbysmalFramework`, the §3 parity note and the §4 wiring contract; framework paused after slice 1 per the owner, no slice 2. Receipt acknowledged from this session; migration remains not started (owner go-ahead pending).
L1. Review-only decision recorded in S1 (2026-12-25). Framework slice 1 scaffold confirmed present and `API.md` frozen; Ordered Work untouched.
