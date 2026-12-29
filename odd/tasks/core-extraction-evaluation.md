# `OrderedWork.Core` extraction and sharing evaluation

Status: Evaluation complete — accepted by the owner (2026-12-29); no `AbysmalOrderedWork.Core` extraction. Next step: Equipment module extraction into a separate independent complementary mod in a new workspace not opened yet (candidate empty folder `../AbysmalEquipment`).
Date: 2026-12-24
Related: `odd/tasks/mod-suite-roadmap.md` (suite boundaries, publication order and decisions), `docs/how-to/change-safety.md` (pure rules in Core, extract only for a real second consumer), `odd/tasks/defend-zone-assigner.md`

## Question

Should `Source/OrderedWork.Core` be extracted or shared as a suite-level core across Work & Clothes, the future Security mod and the future Medical mod? What should move, what should stay internal, and what is the realistic integration model?

## Facts: current `Source/OrderedWork.Core`

- `Source/OrderedWork.Core` is a pure C# rules/library assembly inside the Work & Clothes mod. It has **no RimWorld UI**; the UI/Main assembly holds adapters, Harmony patches, dialogs and services.
- Current size: **~22.8k lines across ~86 `.cs` files** (source files only; generated `obj/` files excluded).
- File groups:
  - **Equipment / Clothes / Sets: 32 files, ~8.8k lines** — `EquipmentModels`, `EquipmentResolver`/`Resolver.Overrides`/`Resolver.Sets`, `EquipmentPlanAnalysis`, `EquipmentPreWorkRules`, inventory models/order/view rules, `EquipmentSetEditing`, sets JSON/snapshots/naming/reference rules, `SaveEquipmentConfig`, quality/color rules, `WorkTypeClothingTagRules`.
  - **Schedule / Focus / Work presets: 25 files, ~4.2k lines** — preset data/editor/JSON/snapshot/cache/local config, `HourFocusStack`, `ScheduleRules`, `DenseRank`, `RecommendationScorePolicy`, `WorkPresetData`.
  - **Zones / Security: 6 files, ~2.7k lines** — `SafeZoneRules.cs`, `SafeZoneRules.Effective.cs`, `SafeZoneRules.Scope.cs`, `SafeZoneRules.Zones.cs`, `ZoneFeatureRules.cs`, `ZonePolicyRules.cs`.
  - **JSON / config / cleanup / snapshots: 17 files, ~4.8k lines** — `AtomicJsonRecordStore`, `GlobalConfigSnapshot*`, cleanup rules/backends, `SaveNameRules`, `AutoImportRules`, `SnapshotModels`, `LibraryRowRules`, config text helpers.
  - **UI/layout pure helpers: 6 files, ~0.7k lines** — `UiScrollRules`, `UiRefreshRules`, `FrameTimingRules`, `PanelSizeRules`, `DetailNavigationTooltipRules`, `DetailSelectionSyncRules`.
- **Why clothes appears in Core:** Core is this mod's testable pure-logic layer, not a shared suite core. Equipment predicates and models were deliberately placed in Core so unit tests can exercise them without RimWorld. Their presence is not evidence that they belong in a shared suite package.

## Extraction feasibility classification

### KEEP in Work & Clothes internal Core

Equipment/clothes models, resolvers, sets, clothing tags, inventory rules, equipment JSON/snapshots/save configs; schedule/focus/work profiles/presets; hunting rules; normal-zone policy and `ZonePolicyRules`; Work-UI layout pure helpers; global config/profile snapshots tied to Ordered Work settings/libraries.

Moving or removing these would contaminate other mods or force the suite onto a shared dependency carrying clothes/work configuration.

### MOVE to Security's own core (when Security mod is created)

- `SafeZoneRules.cs`, `SafeZoneRules.Effective.cs`, `SafeZoneRules.Scope.cs`, `SafeZoneRules.Zones.cs`.
- Security-specific pieces of `ZoneFeatureRules` and safe-zone gates.
- Future defend-zone/threat/response pure rules.

Normal-zone assignment (`ZonePolicyRules` / normal schedule-zone integration) **stays in Work & Clothes** per the roadmap decision. Security's core must not reference Equipment/Clothes types or Schedule/Focus presets.

### CREATE Medical's own core (last)

Medicine/drug/tending/medical inventory retention policy pure rules. No equipment/clothes resolver and no WorkType order. Optional integration with Work through an adapter/inventory API.

### OPTIONAL tiny shared infrastructure (never the full Core)

Only generic helpers: `AtomicJsonRecordStore`, `SaveNameRules`, `CleanupPathRules`/`CleanupNameRules`, and possibly generic snapshot naming/storage helpers.

Two options:

1. **Copy internally per mod for v1 standalone-first (recommended)** — no shared package or cross-mod coupling.
2. A tiny stable shared `Suite.Core`/`Suite.Contracts` mod, extracted **before** Security publication, only if typed cross-mod contracts are truly needed.

Never move shared equipment/work models, UI helpers or the global Work snapshot schema into shared infrastructure.

### Integration model

Standalone-first: each mod ships its own internal pure core. Optional integration via public adapter/API/registry/reflection or guarded Harmony patches; no hard cross-mod dependencies; no duplicate DLLs. Harmony is optional only for runtime patching, not as a shared data model. Do not require Vanilla Expanded Framework unless a concrete feature justifies it; avoid forcing VEF/Harmony coupling.

## Recommendation

- **Do not extract or share `OrderedWork.Core` wholesale.** Keep it internal to Work & Clothes, create Security and Medical internal cores, and duplicate only small generic infrastructure or extract a tiny shared helper package later before Security release.
- Publication order remains **Work & Clothes → Security → Medical**.
- If a shared Core is chosen, it must be pure, stable, have its own `packageId`, avoid duplicate DLLs, and be extracted before Security publication.

Feasibility:

- Moving SafeZone rules to Security: **moderate** — pure C# package/shared namespace changes, and Security save data/fields must be migrated later; the files themselves have no RimWorld dependencies.
- Sharing the entire Core: **high coupling, low ROI**.
- Extracting generic helpers: **low risk**, but adds dependency/package overhead.

## Module ownership table

| Module | Owns | Core location |
|---|---|---|
| **Work & Clothes** | Work ordering, schedule/focus, work presets, clothing/equipment/inventory, hunting, **normal zones** (`ZonePolicyRules`, normal schedule-zone integration), Work UI helpers | Own internal `OrderedWork.Core` (stays internal) |
| **Security** | Safe zones, security/defend zones, threat evaluation, triggers and response; Security-specific parts of `ZoneFeatureRules` and safe-zone gates | Own pure core; no Equipment/Clothes or Schedule/Focus types; evaluated to receive `SafeZoneRules*.cs` |
| **Medical** | Medicine/drug/tending/medical inventory policies | Own pure core (created last); no clothes resolver or WorkType order; optional Work adapter/API |
| **Shared candidates (optional)** | Generic JSON record storage, save/cleanup name and path rules, generic snapshot storage/naming helpers | Duplicated per mod for v1, or tiny `Suite.Contracts`/`Suite.Core` only if typed contracts are truly needed before Security publication |

## Log

- User message (verbatim, 2026-12-24):

```
vale sobre las zonas, se queda pero no porque limiten la zona de trabajo, si no porque debiamos cubrir la funcion de sheduler ya que vanilla era la primera fuente para cambiar la zona. ahora se integro en worktypes en 2 lugares y mejoro su control entre mapas.
sobre el core y su creacion. no se exactamente que contiene. segun yo los modulos y apis diseñadas. per mencionas que tiene entradas de clothes, lo cual me sorprende. para eso queria evaluar que tan factible es extraerlo y que dejar en el propio mod para no contaminar los otros. al final tomo como referencia vanilla expande framework u harmony.
```

- Decision recorded in `odd/tasks/mod-suite-roadmap.md`: normal zones stay in Work & Clothes (covers vanilla Schedule zone function and WorkTypes integration, not a work-job-limit rationale); Core extraction evaluation complete, recommendation pending user decision. No code changes.

- L2: Owner message (verbatim, 2026-12-29):

```
el sheduler tab que se enfocaba? en teoria ya se implemento las acciones para ocultar.
sobre el core extraction ya fue hecho, ahora seria el nuevo task junto otor workspace aun no abierto, para extraer el equipment modul para que sean 2 mods idependientes que se complementan.
el security ya se te avisa por medio de un agente.
los cheklist no los toco yo, solo confirmo que coincida con lo esperado.
```

  Accepted: the Core extraction evaluation is closed with no `AbysmalOrderedWork.Core` extraction. The Equipment module extraction is a new task for a new workspace not opened yet (candidate empty folder `../AbysmalEquipment`); this workspace tracks it as pending in `odd/tasks/mod-suite-extraction-and-ui-plan.md` § 6.
