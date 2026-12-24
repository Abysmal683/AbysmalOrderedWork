# Runtime WorkGiverDef copies per WorkType — evidence evaluation ("curado y desenglose")

Status: discarded / not planned — user decision after evidence & ROI analysis (copy layer unnecessary/not profitable with current Split/Merge/Order + per-pawn order; retain doc for future reference)
Date: 2026-12-23
Evidence audit: 2026-12-24
Related: `odd/tasks/module-master-switches.md` (S6/T4), `docs/reference/save-and-config.md` §4.1 (giver identity), `odd/tasks/split-merge-safety.md`

## Question

Could Ordered Work let expert players create runtime copies of a `WorkGiverDef` so the same
giver class (for example hauling or construction delivery) can appear under more than one
WorkType with independent ordering/priority, without forking the vanilla def or requiring a
third-party mod? This document records the evaluation only; no code, settings, schema or UI
was added.

## Bottom line

- **Vanilla proves engine tolerance, not a trivial toggle.** Core and the five DLCs contain
  multiple concrete `WorkGiverDef` instances that share a `giverClass` across different
  WorkTypes (and even within one WorkType). They are separate static XML defs with distinct
  `defName`s, WorkTypes, priorities and field sets; they are not one def attached to two
  WorkTypes.
- **Runtime copy creation is technically feasible** through Ordered Work's existing startup
  def-injection path (`DefDatabase<WorkTypeDef>.Add`, `PostLoad`, rebuilding
  `workGiversByPriority`, WorkTab column injection and `CacheWorkGiversInOrder`), but a
  correct copy must own fresh identity, fresh worker/cached state, complete cloned fields,
  profile schema/versioning, pruning/fallback and cache refresh.
- **Recommendation:** keep this as an **opt-in expert/advanced feature**, not default
  behavior. Complexity is **medium-high** (runtime def lifecycle, save/job references,
  profile schema, per-pawn ordering, mod/WorkTab interactions, UI and tests). Current
  codebase has **no copy implementation**; Split/Merge/Order only move existing defs by
  `defName`.

---

## 1. Vanilla evidence: real `WorkGiverDef` duplication

### 1.1 Core Construction vs Hauling (exact excerpts)

Source: `D:\SteamLibrary\steamapps\common\RimWorld\Data\Core\Defs\WorkGiverDefs\WorkGivers.xml`

| `defName` | `giverClass` | `workType` | `priorityInType` | `verb` / `gerund` | `label` | `requiredCapacities` / flags | `equivalenceGroup` |
|---|---|---|---:|---|---|---|---|
| `ConstructDeliverResourcesToFrames` | `WorkGiver_ConstructDeliverResourcesToFrames` | Construction | 70 | `work on` / `working on` | deliver resources to frames | `Manipulation`; `nonColonistsCanDo=true`; `prioritizeSustains=true` | `AssistInConstruction` |
| `ConstructDeliverResourcesToBlueprints` | `WorkGiver_ConstructDeliverResourcesToBlueprints` | Construction | 60 | `work on` / `working on` | deliver resources to blueprints | `Manipulation`; `nonColonistsCanDo=true`; `prioritizeSustains=true` | `AssistInConstruction` |
| `DeliverResourcesToFrames` | `WorkGiver_ConstructDeliverResourcesToFrames` | Hauling | 10 | `deliver to` / `delivering to` | deliver resources to frames | `Manipulation`; `nonColonistsCanDo=true`; `prioritizeSustains=true` | `AssistInConstruction` |
| `DeliverResourcesToBlueprints` | `WorkGiver_ConstructDeliverResourcesToBlueprints` | Hauling | 9 | `deliver to` / `delivering to` | deliver resources to blueprints | `Manipulation`; `nonColonistsCanDo=true`; `prioritizeSustains=true` | `AssistInConstruction` |

Construction entries, lines 705-735:

```xml
  <WorkGiverDef>
    <defName>ConstructDeliverResourcesToFrames</defName>
    <label>deliver resources to frames</label>
    <giverClass>WorkGiver_ConstructDeliverResourcesToFrames</giverClass>
    <workType>Construction</workType>
    <priorityInType>70</priorityInType>
    <verb>work on</verb>
    <gerund>working on</gerund>
    <requiredCapacities>
      <li>Manipulation</li>
    </requiredCapacities>
    <nonColonistsCanDo>true</nonColonistsCanDo>
    <prioritizeSustains>true</prioritizeSustains>
    <equivalenceGroup>AssistInConstruction</equivalenceGroup>
  </WorkGiverDef>

  <WorkGiverDef>
    <defName>ConstructDeliverResourcesToBlueprints</defName>
    <label>deliver resources to blueprints</label>
    <giverClass>WorkGiver_ConstructDeliverResourcesToBlueprints</giverClass>
    <workType>Construction</workType>
    <priorityInType>60</priorityInType>
    <verb>work on</verb>
    <gerund>working on</gerund>
    <requiredCapacities>
      <li>Manipulation</li>
    </requiredCapacities>
    <nonColonistsCanDo>true</nonColonistsCanDo>
    <prioritizeSustains>true</prioritizeSustains>
    <equivalenceGroup>AssistInConstruction</equivalenceGroup>
  </WorkGiverDef>
```

Hauling entries, lines 1378-1408:

```xml
  <WorkGiverDef>
    <defName>DeliverResourcesToFrames</defName>
    <label>deliver resources to frames</label>
    <giverClass>WorkGiver_ConstructDeliverResourcesToFrames</giverClass>
    <workType>Hauling</workType>
    <priorityInType>10</priorityInType>
    <verb>deliver to</verb>
    <gerund>delivering to</gerund>
    <requiredCapacities>
      <li>Manipulation</li>
    </requiredCapacities>
    <nonColonistsCanDo>true</nonColonistsCanDo>
    <prioritizeSustains>true</prioritizeSustains>
    <equivalenceGroup>AssistInConstruction</equivalenceGroup>
  </WorkGiverDef>

  <WorkGiverDef>
    <defName>DeliverResourcesToBlueprints</defName>
    <label>deliver resources to blueprints</label>
    <giverClass>WorkGiver_ConstructDeliverResourcesToBlueprints</giverClass>
    <workType>Hauling</workType>
    <priorityInType>9</priorityInType>
    <verb>deliver to</verb>
    <gerund>delivering to</gerund>
    <requiredCapacities>
      <li>Manipulation</li>
    </requiredCapacities>
    <nonColonistsCanDo>true</nonColonistsCanDo>
    <prioritizeSustains>true</prioritizeSustains>
    <equivalenceGroup>AssistInConstruction</equivalenceGroup>
  </WorkGiverDef>
```

**Conclusion for Construction vs Hauling:** the paired defs use the same work
algorithm/class and the same target/eligibility semantics, but they are **not the same
def instance or identity**. `defName`, `workType`, `priorityInType`, `verb` and `gerund`
all differ. Vanilla deliberately gives the two copies separate defs so each WorkType can
order, prioritize and label the giver independently.

### 1.2 Equivalence groups across defs

`WorkGiverEquivalenceGroupDef` lives at
`D:\SteamLibrary\steamapps\common\RimWorld\Data\Core\Defs\Misc\WorkGiverEquivalenceGroupDef\WorkGiverEquivalenceGroup.xml`:

```xml
  <WorkGiverEquivalenceGroupDef>
    <defName>ReleasePrisoner</defName>
  </WorkGiverEquivalenceGroupDef>

  <WorkGiverEquivalenceGroupDef>
    <defName>FeedPatientAnimals</defName>
  </WorkGiverEquivalenceGroupDef>

  <WorkGiverEquivalenceGroupDef>
    <defName>AssistInConstruction</defName>
  </WorkGiverEquivalenceGroupDef>
```

`AssistInConstruction`, `ReleasePrisoner` and `FeedPatientAnimals` show that vanilla
**intentionally coordinates equivalent givers across different defs** instead of treating
one `giverClass` as one identity. A runtime copy must preserve the source's
`equivalenceGroup` when it still represents equivalent work; changing/omitting it can
change assignment/job coordination semantics.

### 1.3 Full Core + 5 DLC XML scan

Read-only scan of `Data\{Core,Royalty,Ideology,Biotech,Anomaly,Odyssey}\Defs\**\*.xml`
found **153 concrete `WorkGiverDef` defNames** across the six packs:

| Pack | Concrete `WorkGiverDef` defNames |
|---|---:|
| Core | 105 |
| Royalty | 0 |
| Ideology | 9 |
| Biotech | 26 |
| Anomaly | 12 |
| Odyssey | 1 |
| **Total** | **153** |

(Biotech also contains an abstract template `<WorkGiverDef Name="HaulToBase" Abstract="True">`;
it has no `defName` and is not one of the 153 concrete defs.)

#### Shared `giverClass` across more than one WorkType

| `giverClass` | Def count | WorkTypes / defs / priorities | Field/equivalence notes |
|---|---:|---|---|
| `WorkGiver_ConstructDeliverResourcesToFrames` | 2 | Construction 70 (`ConstructDeliverResourcesToFrames`); Hauling 10 (`DeliverResourcesToFrames`) | `equivalenceGroup=AssistInConstruction`; verb/gerund differ per WorkType |
| `WorkGiver_ConstructDeliverResourcesToBlueprints` | 2 | Construction 60 (`ConstructDeliverResourcesToBlueprints`); Hauling 9 (`DeliverResourcesToBlueprints`) | `equivalenceGroup=AssistInConstruction`; verb/gerund differ per WorkType |
| `WorkGiver_DoBill` | 22 | Art 1; Cooking 4; Crafting 6 (incl. Anomaly); Doctor 2; Hauling 2; Smithing 6 (incl. Anomaly/Biotech); Tailoring 1 | Same class but per-def fields differ: `fixedBillGiverDefs`, `billGiversAll*`, humanlike/animal/mech flags, priority, verb/gerund |
| `WorkGiver_FeedPatient` | 3 | `DoctorFeedHumanlikes` (Doctor, 80); `DoctorFeedAnimals` (Doctor, 40); `HandlingFeedPatientAnimals` (Handling, 150, `ParentName="FeedAnimals"`) | Humanlikes: `feedHumanlikesOnly=true`, `canBeDoneByMechs=true`; Animals: `feedAnimalsOnly=true`, `canBeDoneByMechs=false`, `equivalenceGroup=FeedPatientAnimals`; Handling child inherits `WorkGiver_FeedPatient`, `feedAnimalsOnly`, parent flags and `FeedPatientAnimals` via `ParentName` |
| `WorkGiver_Warden_ReleasePrisoner` | 2 | `ReleasePrisoner` (Warden, 100); `BasicReleasePrisoner` (BasicWorker, 100, `ParentName="ReleasePrisoner"`) | `ReleasePrisoner` has `equivalenceGroup=ReleasePrisoner`; `BasicReleasePrisoner` inherits class/label/verb/gerund/capacities/equivalenceGroup via `ParentName` |

#### Same-class duplicates within one WorkType

| `giverClass` | Repeated WorkType(s) | Concrete defs / distinguishing fields |
|---|---|---|
| `WorkGiver_DoBill` | Cooking (4), Crafting (6 incl. Anomaly), Doctor (2), Hauling (2), Smithing (6 incl. Anomaly/Biotech) | Different bill filters, flags, priority and verb/gerund per def (e.g. `DoBillsCook`, `DoBillsMedicalAnimalOperation`, `DoBillsCremate`) |
| `WorkGiver_FeedPatient` | Doctor (2) | `DoctorFeedHumanlikes` vs `DoctorFeedAnimals` (humanlike-only vs animal-only, different priority/equivalence) |
| `WorkGiver_OperateScanner` | Research (2) | `LongRangeScan` (`scannerDef=LongRangeMineralScanner`) and `GroundPenetratingScan` (`scannerDef=GroundPenetratingScanner`), both priority 50 and otherwise same verb/gerund/capacities/`canBeDoneByMechs=false` |

The scanner pair is especially important: two defs with the same class, same WorkType,
same priority and near-identical fields are still semantically distinct solely through
`scannerDef`. A runtime copy that copies only the class/identity breaks this class of
behavior.

### 1.4 XML `ParentName` inheritance proves field-set inheritance

Core `WorkGivers.xml` defines named parents and derives child defs:

```xml
  <WorkGiverDef Name="FeedAnimals">
    <defName>DoctorFeedAnimals</defName>
    <label>feed animals</label>
    <giverClass>WorkGiver_FeedPatient</giverClass>
    <workType>Doctor</workType>
    <verb>feed</verb>
    <gerund>feeding</gerund>
    <priorityInType>40</priorityInType>
    <requiredCapacities>
      <li>Manipulation</li>
    </requiredCapacities>
    <prioritizeSustains>true</prioritizeSustains>
    <feedAnimalsOnly>true</feedAnimalsOnly>
    <equivalenceGroup>FeedPatientAnimals</equivalenceGroup>
    <canBeDoneByMechs>false</canBeDoneByMechs>
  </WorkGiverDef>

  <WorkGiverDef ParentName="FeedAnimals">
    <defName>HandlingFeedPatientAnimals</defName>
    <workType>Handling</workType>
    <priorityInType>150</priorityInType>
  </WorkGiverDef>

  <WorkGiverDef Name="ReleasePrisoner">
    <defName>ReleasePrisoner</defName>
    <label>release prisoners</label>
    <giverClass>WorkGiver_Warden_ReleasePrisoner</giverClass>
    <workType>Warden</workType>
    <verb>release</verb>
    <gerund>releasing</gerund>
    <priorityInType>100</priorityInType>
    <requiredCapacities>
      <li>Manipulation</li>
    </requiredCapacities>
    <equivalenceGroup>ReleasePrisoner</equivalenceGroup>
  </WorkGiverDef>

  <WorkGiverDef ParentName="ReleasePrisoner">
    <defName>BasicReleasePrisoner</defName>
    <workType>BasicWorker</workType>
    <priorityInType>100</priorityInType>
  </WorkGiverDef>
```

Biotech additionally uses an abstract parent (`Name="HaulToBase" Abstract="True"`) for
`HaulToCarrier` and `HaulToSubcoreScanner`. **Implication for copies:** XML inheritance
means a def's effective behavior comes from a **set of fields** (class, label, verb,
gerund, capacities, flags, bill/feed/scanner fields, equivalence group, etc.), not from
`giverClass` alone. A runtime copy has no XML parent; it must copy the effective/resolved
functional fields from the live source def.

---

## 2. Runtime reflection evidence: fields, worker cache and engine consumers

Reflection evidence from the current
`D:\SteamLibrary\steamapps\common\RimWorld\Assembly-CSharp.dll` (read/inspected only; no
DLL was copied into the repository).

### 2.1 `RimWorld.WorkGiverDef` fields

| Category | Fields | Copy consequence |
|---|---|---|
| Implementation / WorkType | `giverClass` (`Type`), `workType` (`WorkTypeDef`) | Copy keeps the same `giverClass`; copy sets `workType` to the target WorkType |
| Ordering / display / behavior | `priorityInType`, `verb`, `gerund`, `label`, `description`, `descriptionHyperlinks`, `scanThings`, `scanCells`, `emergency`, `directOrderable`, `prioritizeSustains`, `nonColonistsCanDo`, `tagToGive`, `canBeDoneWhileDrafted`, `autoTakeablePriorityDrafted`, `forceMote`, `forceFleck`, `canBeDoneByMechs`, `doesSmoothing` | Must be copied or deliberately overridden per copy; never assume class-identical means field-identical |
| Requirements / work metadata | `workTags`, `requiredCapacities`, `equivalenceGroup` | Must preserve effective requirements and equivalence semantics |
| Bill / feed / scanner specialization | `fixedBillGiverDefs`, `billGiversAllHumanlikes/Corpses`, `billGiversAllMechanoids/Corpses`, `billGiversAllAnimals/Corpses`, `feedHumanlikesOnly`, `feedAnimalsOnly`, `scannerDef` | **Mandatory for copies**: `WorkGiver_DoBill`, `WorkGiver_FeedPatient` and `WorkGiver_OperateScanner` differ only/primarily through these fields |
| Cached implementation | private `workerInt` (`WorkGiver`) | Bound to the source def; must not be shared (see 2.2) |
| `Def` base identity / metadata | `defName`, `label`, `description`, `descriptionHyperlinks`, `modExtensions`, `ignoreConfigErrors`, `shortHash`, `index`, `modContentPack`, `fileName`, `defNameHash`, `cachedLabelCap`, `generated`, `debugRandomId` | Copy needs a fresh deterministic `defName`, own index/hash/registration metadata; preserve `modContentPack` source ownership as appropriate |

### 2.2 Lifecycle and derived caches

| Member | Engine behavior / reflection evidence | Copy implication |
|---|---|---|
| `WorkGiverDef.Worker` | Lazily creates and caches `workerInt` | Copy must obtain a fresh bare instance/worker, not the source's cached worker |
| `WorkGiverDef.ClearCachedData()`, `PostLoad()`, `ResolveReferences()`, `PostSetIndices()`, `ResolveDefNameHash()` | Def lifecycle hooks that clear/rebuild derived data | Run/verify required lifecycle after constructing and registering the copy |
| `RimWorld.WorkGiver.def` (`WorkGiverDef`) | Each runtime `WorkGiver` carries its def | A new def must get a fresh `WorkGiver` whose `def` is the copy, and caches must rebuild from defs |
| `Verse.WorkTypeDef` private `List<WorkGiverDef> workGiversByPriority` | Cached per-WorkType giver list | Rebuild affected source and target WorkType lists after adding/removing/changing a copy |
| `Verse.AI.Job` (`WorkGiverDef workGiverDef`) | Jobs reference the giver def | Save/job references to a removed/renamed copy defName must be normalized or fallen back |
| `RimWorld.Pawn_WorkSettings` | Exposes `WorkGiversInOrderNormal`, `WorkGiversInOrderEmergency`, `CacheWorkGiversInOrder`, `Notify_UseWorkPrioritiesChanged`, `Notify_DisabledWorkTypesChanged` | Refresh per-pawn caches after def graph changes so existing pawns see/order the copy |

**Critical constraint:** `WorkGiverDef.Worker` caches `workerInt`. A naive
`MemberwiseClone()` would copy `workerInt` and cached data bound to the source def,
including a `WorkGiver` whose `def` may still point at the source. The clone path must
clear/reset cached data and ensure a fresh worker bound to the new def. Never share
`workerInt` between source and copy.

---

## 3. Existing Ordered Work behavior and current gap

### 3.1 Giver identity and profile storage

`Source/Config/WorkConfigModels.cs:7-8,35-40`:

```csharp
/// Canonical global work configuration. Givers are keyed by defName; giverClass and
/// priority are deliberately not identities (Core repeats classes/priorities).
public sealed class GiverConfig
{
    public string DefName { get; set; } = "";
    public int Order { get; set; }
    public string Mod { get; set; } = "";
}
```

Profile schema is currently **3**: `Source/Config/WorkConfigStore.cs:13` declares
`CurrentSchemaVersion = 3`, and `Source/Config/WorkConfigSerializer.cs:30` rejects a
loaded profile whose `SchemaVersion` differs from the current value. Startup promotes a
pending file (`WorkConfigStore.PromotePending` called by `Source/Startup/OrderedWorkStartup.cs`),
then loads active/pending with fallback. `WorkConfigProfileService.Normalize` deduplicates
givers by `DefName`; `ReconcileWithLive` appends missing live WorkTypes/givers by
`defName`.

### 3.2 Existing runtime def and cache mutation

`Source/Startup/DynamicWorkTypeFactory.cs:62-79` already creates synthetic WorkTypes at
runtime and injects them into the def database:

```csharp
DefDatabase<WorkTypeDef>.Add(def);
CopyLifeStageAndMech(def, baseDef);
CopyTraitWorkTypeReferences(def, baseDef);

foreach (GiverConfig giverConfig in split.Givers.Where(g => g != null))
{
    WorkGiverDef giver = DefDatabase<WorkGiverDef>.GetNamedSilentFail(giverConfig.DefName);
    if (giver != null)
    {
        giver.workType = def;
    }
}
def.PostLoad();
def.workGiversByPriority = DefDatabase<WorkGiverDef>.AllDefsListForReading
    .Where(g => g != null && g.workType == def)
    .OrderByDescending(g => g.priorityInType)
    .ToList();
EnsureWorkTabColumn(def);
```

`EnsureWorkTabColumn` creates a synthetic `PawnColumnDef` (`WorkPriority_<defName>`) and
resets `WorkTab.Controller.allColumns` when WorkTab is present.

`Source/Startup/OrderedWorkStartup.cs:105-114,231-245` applies the profile to existing
givers and rebuilds caches:

```csharp
WorkGiverDef giver = DefDatabase<WorkGiverDef>.GetNamedSilentFail(giverConfig.DefName);
if (giver == null)
{
    continue;
}
giver.workType = def;
giver.priorityInType = 10000 - giverOrder * 10;
```

```csharp
private static void RebuildCaches()
{
    FieldInfo? field = typeof(WorkTypeDef).GetField("workGiversByPriority", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    if (field == null)
    {
        return;
    }
    foreach (WorkTypeDef workType in DefDatabase<WorkTypeDef>.AllDefsListForReading)
    {
        List<WorkGiverDef> list = DefDatabase<WorkGiverDef>.AllDefsListForReading
            .Where(g => g.workType == workType)
            .OrderByDescending(g => g.priorityInType)
            .ToList();
        field.SetValue(workType, list);
    }
}
```

`ApplyProfile` also hides stale `OrderedWork_*` WorkTypes not present in the profile,
reorders WorkTab columns and invalidates `WorkOrderService`'s WorkType cache.
`ApplyProfileNow` calls the same `ApplyProfile` pipeline for immediate UI feedback.

### 3.3 Split/Merge/Order are ownership moves, not copies

`Source/Mod/SplitMerge/SplitMergePanel.Split.cs`, `.Merge.cs` and
`Source/Config/WorkConfigReconciler.cs` implement **moves** keyed by `GiverConfig.DefName`:

- `CreateSplit` removes incoming giver defNames from every WorkType profile list and adds
  them to the new split WorkType's list (`WorkConfigReconciler.cs:49-69`).
- `SaveMerge` removes each incoming giver defName from all profile WorkTypes and appends
  it to the target WorkType (`SplitMergePanel.Merge.cs:48-66`).
- `DeleteSplit` returns the split's givers to the origin and removes the split profile
  entry (`SplitMergePanel.Split.cs:103-121`).
- `Order` only reorders givers already present.

**There is no clone/copy creation anywhere today.** A source search for
`OrderedWorkCopy`, `MemberwiseClone`, `new WorkGiverDef` and
`DefDatabase<WorkGiverDef>.Add` returns no matches in `Source`/`Tests`. Because one
profile giver entry is unique (`GiverConfig.DefName`, normalized once per profile; each
giver appears in one WorkType), the same original `WorkGiverDef` **cannot** remain in both
source and target WorkTypes without constructing a second def: moving it removes it from
the source, and `ApplyProfile` only mutates the existing def's `workType`/`priorityInType`.

### 3.4 Per-pawn ordering and Harmony integration

`Source/Services/WorkGiverOrderService.cs`:

- `GetGlobalOrder(WorkTypeDef)` (`:17-57`) first reads active profile givers in order, then
  appends live `DefDatabase<WorkGiverDef>.AllDefsListForReading` entries whose `workType`
  matches, ordered by `priorityInType`.
- Per-pawn overrides are `PawnWorkGiverOrder` entries keyed by `workTypeDefName` and
  `giverDefNames` (`:82-85`, `:120-128`); `PawnWorkOrder.workGiverOrders` is scribed in
  saves (`Source/Game/PawnWorkOrder.cs:25,88`; `Source/Game/PolicyModels.cs:17-30`).
- `TryReorder` (`:159-258`) groups runtime `WorkGiver` instances by
  `giver.def.workType.defName` and orders them by stored defName rank.
- `AppendRuntimeGivers` (`:260-274`) reads `pawn.workSettings.WorkGiversInOrderNormal` so
  runtime-only givers are included.

Harmony integration:

- `Source/Harmony/WorkGiverOrderPatch.cs:21,28` postfixes
  `Pawn_WorkSettings.WorkGiversInOrderNormal` / `WorkGiversInOrderEmergency` and calls
  `WorkGiverOrderService.TryReorder`.
- `Source/Harmony/HiddenWorkTypePatches.cs:44,58-59` postfixes
  `Pawn_WorkSettings.CacheWorkGiversInOrder` and reorders normal/emergency lists.
- `Source/Services/HiddenWorkTypeService.cs:43-57` `RefreshPawn` calls
  `Traverse.Create(pawn.workSettings).Method("CacheWorkGiversInOrder").GetValue()`.

**Consequence:** once a copy exists in `DefDatabase<WorkGiverDef>` and affected
`workTypeDef.workGiversByPriority`/pawn caches are rebuilt, existing global-order,
per-pawn-order and Harmony paths can place it by its new defName without redesigning order
storage. The hard parts are def lifecycle, data lifecycle and cache invalidation, not the
ordering key shape.

### 3.5 Current feature status

- **Not implemented.** Split/Merge/Order only moves existing defs; no copy metadata,
  schema field, runtime clone or UI exists.
- Vanilla duplicate defs are **static XML defs** shipped by Core/DLC. A mod could mimic a
  specific pair through XML patches or a reference-profile/partial-template approach, but a
  general player-created runtime copy still requires all of the lifecycle work in section 4.
- Current docs remain accurate: `docs/reference/features.md:82` states "No runtime
  `WorkGiverDef` cloning."

---

## 4. Copy creation blueprint with real constraints

This is the implementation shape a future authorized task would need to validate; it is
not implemented here.

### 4.1 Deterministic identity and naming

- Derive a deterministic synthetic defName from fixed prefix + source defName + target
  WorkType defName, e.g. `OrderedWorkCopy_<SourceDefName>_<TargetWorkTypeDefName>`
  (sanitize invalid characters and collision-check against the def database).
- Never derive identity from display labels, list indices or timestamps.
- Make creation **get-or-create/idempotent** by deterministic defName so
  `ApplyProfileNow` and repeated startup/apply runs do not duplicate defs.
- Keep copy identity stable across restarts so saves, jobs and per-pawn orders can keep
  referencing its defName; changing naming later needs explicit migration/fallback.

### 4.2 Clone semantics (source def must remain untouched)

- Construct a fresh `WorkGiverDef` rather than sharing or implicitly copying worker state;
  if using `MemberwiseClone`, immediately clear/reset cached data and `workerInt`, then bind
  a fresh def identity.
- Set/verify: new `defName`, `workType = targetWorkTypeDef`,
  `giverClass = source.giverClass`, `modContentPack = source.modContentPack` (ownership
  metadata), labels/description, `priorityInType` (profile/target policy), and **every
  functional field** required by the source class:
  `workTags`, `requiredCapacities`, `verb`, `gerund`, `scanThings`, `scanCells`,
  `emergency`, `directOrderable`, `prioritizeSustains`, `nonColonistsCanDo`, `tagToGive`,
  `canBeDoneWhileDrafted`, `autoTakeablePriorityDrafted`, `forceMote`, `forceFleck`,
  `canBeDoneByMechs`, `doesSmoothing`, `equivalenceGroup`, `fixedBillGiverDefs`,
  `billGiversAllHumanlikes/Corpses`, `billGiversAllMechanoids/Corpses`,
  `billGiversAllAnimals/Corpses`, `feedHumanlikesOnly`, `feedAnimalsOnly`, `scannerDef`.
- **Never mutate the source def** as part of copy creation. Current `ApplyProfile`
  mutates `giver.workType`/`giver.priorityInType` for ownership moves; copies must be
  separate defs so the source remains in its original WorkType unless the player also
  explicitly moves the source.

### 4.3 Registration, lifecycle and cache rebuild

- Register the clone in `DefDatabase<WorkGiverDef>.Add` (or the verified startup
  injection path), then run/verify `PostLoad`, `ResolveReferences`, `PostSetIndices`,
  `ResolveDefNameHash`, `ClearCachedData` and any index/defName-hash maintenance needed;
  validate the exact call order in a runtime prototype before shipping.
- Generate/regenerate copies **before** profile application resolves givers and before
  save/job load needs copy defNames where possible; startup static-constructor order and
  `WorkConfigStore.PromotePending` must be accounted for.
- Rebuild `workTypeDef.workGiversByPriority` for **both source and target** WorkTypes (and
  any WorkType whose list changed) using the existing reflected-field pattern in
  `OrderedWorkStartup.RebuildCaches`.
- Refresh per-pawn caches: `Pawn_WorkSettings.CacheWorkGiversInOrder` (the path used by
  `HiddenWorkTypeService.RefreshPawn` and `HiddenWorkTypePatches`), plus
  `Notify_UseWorkPrioritiesChanged`/`Notify_DisabledWorkTypesChanged` where vanilla
  requires. Per-pawn `WorkGiverOrderService` data remains keyed by WorkType/defName and
  will resolve the copy once caches rebuild.
- Inject/refresh WorkTab column/cache only if the target WorkType is new/generated (reuse
  `DynamicWorkTypeFactory.EnsureWorkTabColumn`/profile column reorder; avoid duplicating
  WorkTab logic inline).
- Do not introduce static `Pawn`/`Thing` caches; resolve runtime state on demand and keep
  cache invalidation tied to def/profile lifecycle.

### 4.4 Profile schema extension, pruning and fallback

- Extend the profile schema (currently 3) additively with copy metadata, for example a
  stable `copyDefName`/`DefName`, `sourceDefName` and `targetWorkTypeDefName` (or a
  separate copy table referenced from `WorkTypeConfig.Givers` to keep copy sources distinct
  from ordinary givers). Bump `WorkConfigStore.CurrentSchemaVersion` and update
  `WorkConfigSerializer.TryLoad` with explicit migration/fallback; current strict equality
  rejects mismatched schemas.
- On load/reconcile, **prune** copies whose source def, target WorkType or profile entry is
  missing; remove their generated defs/entries deterministically and drop dangling
  `defName`s from profile giver lists and per-pawn `PawnWorkGiverOrder.giverDefNames`
  without touching unrelated entries.
- Fall back to the source giver in its original WorkType when a copy cannot be created;
  consider deterministic retirement of deleted copy defNames so stale jobs/orders resolve
  or normalize cleanly rather than remaining unresolved.
- Keep `WorkConfigProfileService.Normalize`/`ReconcileWithLive` and
  `WorkConfigReconciler` ownership rules authoritative; do not reimplement profile
  normalization inline in copy UI/factory.

### 4.5 Save/job reference safety

- Saves and jobs reference defNames: `PawnWorkOrder.workGiverOrders` (workTypeDefName +
  giverDefNames) and vanilla `Verse.AI.Job.workGiverDef` (and any mod data) can outlive a
  profile edit or mod removal. Deterministic stable copy defNames preserve references
  across restarts; delete/rename paths must normalize dangling defNames or restore the
  source fallback.
- Removing a copy def from the database while a save still references it is a data-loss /
  broken-job risk unless normalization runs on load before jobs resolve.

### 4.6 UI/ownership integration

- Split/Merge/Order UI currently treats every profile giver as an owned def that can be
  moved/deleted. Copies need distinct create/delete flows, clear badges/ownership, source
  and target display, validation, tooltips and revert behavior so a user cannot confuse a
  **copy** (keeps source in place) with a **move/merge/split** (changes ownership of the
  existing def).
- Reuse existing profile persistence/apply paths (`WorkConfigReconciler`, pending/active
  profile save, `ApplyProfileNow`) and reuse new shared helpers when introduced; avoid new
  static caches.

### 4.7 Guardrails and cap

- Cap copies per source or per WorkType (small fixed limit, e.g. enough for expert cases
  without unbounded def/scanner growth).
- Expert/advanced opt-in switch, not default; clear badges and warnings; fallback/revert
  that restores the source and removes orphan copies.

---

## 5. Risks (detailed)

| Risk | Evidence / mechanism | Impact | Mitigation direction |
|---|---|---|---|
| Duplicate scanner/work cost | Every copy is another `WorkGiver` scanner per managed pawn and another def in `workGiversByPriority`; `DoBill`/`FeedPatient`/`OperateScanner` already show many defs | CPU/tick cost grows with copies × pawns | Copy cap; prototype profiling; avoid per-frame work/logs/disk reads; no static pawn/thing caches |
| Duplicate jobs where same class lacks equivalence group | `equivalenceGroup` coordinates equivalent work (`AssistInConstruction`, `ReleasePrisoner`, `FeedPatientAnimals`); same-class copies without a group may be treated as independent work | Duplicate/conflicting job assignment or double reservation | Preserve `equivalenceGroup`; warn/validate when copying ungrouped classes that can target the same things |
| Per-class assumptions/state | Vanilla `WorkGiver_*` classes may read `def` fields or assume one def/workType; `workerInt` caches state per def | Wrong targets, stale `def`, subtle behavior bugs | Clone all fields, fresh worker per def, runtime audit per source class, never share `workerInt` |
| Save compatibility / dangling defs | Strict schema 3 check (`WorkConfigSerializer.TryLoad`), profiles + `PawnWorkOrder.workGiverOrders` + `Job.workGiverDef` store defNames; profile removal/mod removal can orphan refs | Profiles rejected or dangling defNames/jobs | Schema bump + explicit fallback/migration; prune/normalize dangling defNames on load; stable deterministic names; revert/fallback |
| Other mods / WorkTab | `DynamicWorkTypeFactory` already reflection-patches WorkTab `allColumns`; mods may patch `WorkGiverDef`/`WorkTypeDef` lists or assume one def name per class | Cache desync, missing columns, mod conflicts | Guard reflection like existing code; prototype with WorkTab; keep source provenance (`modContentPack`); document load/restart boundary |
| Save size / profile clutter | Copy metadata + per-pawn order entries referencing new defNames | Larger profile JSON/save data | Cap copies; keep metadata minimal; normalize stale entries |
| UI complexity / player confusion | Dense config panel already has Split/Merge/Order ownership moves; copies are a different ownership model | Misuse, accidental deletion, inability to tell copy from move | Explicit badges, distinct create/delete copy actions, tooltips/warnings, optional expert gate |
| Runtime def injection lifecycle | `DefDatabase` mutations cannot be cleanly rolled back (`OrderedWorkStartup.ApplyProfileNow` comment); `PostLoad`/indices/hash must be valid | Broken startup or stale def DB on immediate apply | Idempotent get-or-create, regenerate at startup boundary, runtime prototype for hook order, guarded errors |
| No static `Pawn`/`Thing` caches | Project rules prohibit static Pawn/Thing caches; copies add another def/worker | Leaks/stale references after pawn/thing lifecycle | Resolve runtime per call; tie invalidation to profile/def lifecycle |

---

## 6. Recommendation and decision options

**Haul/Construction proves the engine tolerates multiple defs of the same giver class;
it does not prove runtime copy creation is a trivial toggle.** Treat this as an
expert/advanced, opt-in feature with medium-high complexity, pending runtime verification.

Backlog framing: evaluate/implement only if expert demand justifies the lifecycle and UI
cost.

### Concrete choices

1. **Stop at evaluation (default for now).** Keep the feature out of the mod; document
   that Split/Merge/Order move existing defs only and that vanilla duplicates are static
   XML defs.
2. **Authorize a throwaway prototype only (recommended next step if interest is real).**
   Hardcoded/test profile creates one copy via deterministic name, fresh clone/cleared
   cache, `DefDatabase<WorkGiverDef>.Add`, `PostLoad`/lifecycle, rebuilds
   `workGiversByPriority` and `CacheWorkGiversInOrder`, then audits def counts, duplicate
   job behavior, WorkTab/mod interaction, save/load with jobs and scanner cost in a
   throwaway colony. No UI/schema shipped.
3. **Authorize full phased implementation** only if option 2 passes: schema + startup +
   prune/fallback, then UI create/delete/badges + docs/localization/tests.
4. **Static-def alternative.** For a specific known pair, a mod XML patch/template could
   add a second static `WorkGiverDef` (closer to vanilla's duplicates) without runtime
   cloning; that does not solve player-configurable arbitrary copies and still needs
   identity/field correctness.

### Proposed phased plan (if option 2/3 is later authorized)

1. **Runtime factory + audit prototype**: pure deterministic naming/cap rules plus a
   startup factory that clones one `WorkGiverDef` per target WorkType from a
   hardcoded/test profile, rebuilds `workGiversByPriority` and pawn caches, audits def
   counts/scanner behavior/WorkTab/mod interactions in a throwaway colony; verify save/job
   reference behavior and remove/re-add cleanup.
2. **Schema + startup + prune**: extend the profile schema (copy metadata/source/target
   stable names), regenerate copies before save load/profile application, prune/fallback
   missing sources/targets/hidden/stale defNames, update `WorkConfigReconciler`/
   `WorkGiverOrderService` normalization and add tests.
3. **UI copy/delete + docs/tests**: add copy create/delete flows, ownership badges and
   copy-vs-move validation to the WorkType/SplitMergePanel integration, plus localization,
   docs, pure tests and runtime checks.

Guardrails for every phase: small copy cap, deterministic defNames, complete field clone
(including `scannerDef`/bill/feed/equivalenceGroup/capacities/flags), fresh worker/cache,
source def never mutated by copy creation, explicit badge/ownership, fallback/revert, no
static Pawn/Thing caches, no per-frame work/logs/disk reads.

---

## Cost/benefit: is a copy layer worth it?

### 1. What the current system already covers (exact)

- **Split:** creates a new synthetic `OrderedWork_*` WorkType from selected origin givers;
  selected defs move (`giver.workType` changed) and the origin loses them (it may be
  allowed empty/hidden); deleting the split returns the givers to the base WorkType.
- **Merge:** moves selected/all origin giver defNames into the target profile WorkType and
  removes them from every profile WorkType list
  (`SplitMergePanel.Merge.SaveMerge`); the original def is not duplicated.
- **Order:** stores global per-WorkType giver order in the profile (`GiverConfig.Order`),
  applied via `WorkGiverDef.priorityInType` at startup; per-pawn
  `PawnWorkGiverOrder` only reorders givers within an enabled WorkType; per-pawn
  WorkType priority enables/disables entire WorkTypes. There is no per-pawn giver
  enable/disable and no per-pawn transfer between WorkTypes.
- **Conclusion:** current tools cover global regroup/reorder (Split/Merge/Order) and
  per-pawn order within a WorkType, but they cannot keep the same giver def active under
  two WorkTypes simultaneously. Copies are the only way to have the same class/behavior in
  two WorkTypes without sacrificing one side.

### 2. Vanilla scan facts

- Core + 5 DLC contain **153 `WorkGiverDef`s**: 151 have a direct `giverClass` and 2
  inherit via `ParentName` (`BasicReleasePrisoner` from `ReleasePrisoner`;
  `HandlingFeedPatientAnimals` from `FeedAnimals`/`DoctorFeedAnimals`), with **126 distinct
  direct classes**.
- Cross-WorkType shared classes (including XML inheritance) are only **5**:
  - `WorkGiver_DoBill` (22 defs across 6 WorkTypes; generic configurable bill class with
    per-def `fixedBillGiverDefs`/bill/feed flags),
  - `WorkGiver_ConstructDeliverResourcesToFrames` (2),
  - `WorkGiver_ConstructDeliverResourcesToBlueprints` (2),
  - `WorkGiver_FeedPatient` (3),
  - `WorkGiver_Warden_ReleasePrisoner` (2).
- Excluding generic `DoBill`, only **4 classes / 9 defs (~5.9% of 153)** are intentionally
  duplicated across WorkTypes.
- Same-WorkType repeats (`DoBill` in Cooking/Crafting/Doctor/Hauling/Smithing;
  `OperateScanner` LongRangeScan/GroundPenetratingScan with distinct `scannerDef`) are
  field-specialized variants, not arbitrary duplicates.

### 3. Cases where a copy helps (concrete)

- **Vanilla proof:** Construction/Hauling delivery needs the same behavior under both
  because a colonist can have Construction enabled and Hauling disabled (the builder still
  delivers) or vice versa; each def gets independent WorkType priority/verb/gerund/defName,
  and `AssistInConstruction` equivalence coordinates them.
- **Custom/modded WorkType** needs a shared behavior without mutating the original: e.g., a
  custom split of Hauling or a mod WorkType wanting `CleanFilth` or `DoBillsCook` while the
  original Cleaning/Cooking stays intact for other pawns (current Merge would remove it
  from the original; current Split only uses origin givers and removes them).
- **Different pawns need different subsets/groupings** of the same giver: the profile is
  globally shared; e.g., some pawns clean as Cleaning priority while others clean inside a
  Hauling/custom lane. Current per-pawn behavior only reorders givers inside each enabled
  WorkType and can disable whole WorkTypes, not move a giver to another WorkType.
- **Splitting one WorkType into two roles** that both need the same shared giver (e.g., two
  construction/repair roles both needing deliver resources or repair scanner); without a
  copy one side loses the giver globally.

### 4. Cases where a copy is redundant or harmful

- **Only different order per pawn:** existing `PawnWorkGiverOrder` already does it; a copy
  adds scan cost.
- **Only global regroup:** Split/Merge/Order move/reorder existing defs; a copy is
  unnecessary and duplicates scanners.
- **Need new behavior/logic:** a copy only clones existing class/def fields; it creates no
  new scanner behavior.
- **Both WorkTypes enabled on the same pawn:** both defs scan; without `equivalenceGroup`
  or field differentiation this can duplicate job consideration/performance and create
  ambiguous priority; vanilla uses `equivalenceGroup` for delivery duplicates. Players must
  enable only one overlapping WorkType per pawn, and there is no per-pawn giver disable.
- **High cost/risk:** schema bump/copy metadata, deterministic defNames, startup
  regeneration before saves, `workerInt`/cache reset, `Pawn_WorkSettings` cache rebuild,
  prune/fallback for dangling `Job`/`PawnWorkGiverOrder` defs, WorkTab/mod interactions,
  UI create/delete/badges; copy scanner cost per pawn/per active WorkType; only global
  profile scope (not a per-pawn copy choice).

### 5. ROI verdict

Technically feasible and a proven pattern, but practical benefit is niche; with current
Split/Merge/Order plus per-pawn order, the layer is likely unnecessary for most players.
Evidence: vanilla duplicates only ~9/153 defs cross-WorkType outside generic `DoBill` and
has built-in equivalence groups. **Recommend DO NOT implement now**; revisit only if a
concrete modded/custom use case demands the same giver in two independently enabled
WorkTypes without sacrificing the original. If later approved: keep it opt-in advanced,
cap copies, use deterministic names, add equivalence/edge warnings, and prototype a phased
runtime slice first; do not build the full schema/UI preemptively.

---

## Log

- 2026-12-24 — Evidence audit ("curado y desenglose", documentation only; no source,
  settings, schema or UI changes; no commit or copied DLLs). Rewrote/expanded the
  preliminary evaluation with exact Core Construction/Hauling excerpts and tables
  (`WorkGivers.xml` lines 705-735 and 1378-1408), `WorkGiverEquivalenceGroupDef` file
  evidence, the 153-def Core+5 DLC scan shared-class/same-WorkType tables, XML
  `ParentName` inheritance excerpts, reflected `WorkGiverDef`/`WorkTypeDef`/
  `Pawn_WorkSettings`/`Job` fields and worker-cache constraints from the installed
  `Assembly-CSharp.dll`, current Ordered Work code-path evidence
  (`WorkConfigModels`, `DynamicWorkTypeFactory`, `OrderedWorkStartup`,
  `SplitMergePanel`, `WorkGiverOrderService`, Harmony patches,
  `HiddenWorkTypeService`), and a constrained copy blueprint/prune/fallback/risks/
  decision options. Status updated to "evaluated with real evidence; not implemented";
  original question preserved. Cross-linked and updated `docs/reference/save-and-config.md`
  §4.1 with the 153-def scan/shared-class evidence.
- L2: Cost/benefit and overlap-with-current-systems evaluation (documentation only; no
  code changes). Recorded current Split/Merge/Order and per-pawn ordering coverage, the
  153-def/126-class vanilla scan (only 5 cross-WorkType shared classes, ~9/153 defs outside
  generic DoBill), concrete copy-benefit and redundancy/harm cases, cost/risk inventory, and
  the ROI verdict: do not implement now; revisit only for a concrete custom/modded need
  keeping the same giver in two independently enabled WorkTypes without sacrificing the
  original.
- 2026-12-24 — User decision recorded ("vale queda descartado y apuntado el porque"):
  the runtime per-WorkType `WorkGiverDef` copy layer is **discarded / not planned**. Based
  on the evidence and ROI analysis above, the copy layer is unnecessary / not profitable
  with the current Split/Merge/Order tools plus per-pawn ordering; the document is kept
  for future reference. Documentation only — no code, settings, schema or UI changes; no
  commit or copied DLLs.
