# Runtime WorkGiverDef copies per WorkType — evaluation

Status: evaluated / proposed (not implemented in this task)
Date: 2026-12-23
Related: `odd/tasks/module-master-switches.md` (S6), `docs/reference/save-and-config.md` §4.1 (giver identity), `odd/tasks/split-merge-safety.md`

## Question

Could Ordered Work let expert players create runtime copies of a `WorkGiverDef` so the same
giver class (for example hauling or construction delivery) can appear under more than one
WorkType with independent ordering/priority, without forking the vanilla def or requiring a
third-party mod? This document records the evaluation only; no code, settings, schema or UI
was added.

## Evidence

- Vanilla Core already ships duplicate `WorkGiverDef` definitions that share the same
  `giverClass` under different defNames and WorkTypes, proving the engine and def system
  tolerate multiple def instances of the same giver implementation:
  - `ConstructDeliverResourcesToFrames` and `ConstructDeliverResourcesToBlueprints`
    (Construction) vs `DeliverResourcesToFrames` and `DeliverResourcesToBlueprints`
    (Hauling) are distinct defs with the same giver class, each with its own `workType`
    and `priorityInType`.
  - `docs/reference/save-and-config.md` §4.1 also records `WorkGiver_DoBill` in 18 defs and
    `ConstructDeliverResourcesToFrames`/`ToBlueprints` in both Construction and Hauling
    under different defNames; duplicate `workType + priority` also occurs in Core.
- Work items are keyed by **defName**, never by `giverClass` or priority
  (`Source/Config/WorkConfigModels.cs`: `GiverConfig.DefName`; `docs/reference/save-and-config.md`
  §4.1). A copy therefore needs a deterministic, stable defName and must be treated as its
  own giver identity.
- Ordered Work already mutates the def database at startup and rebuilds the derived
  WorkType lists: `Source/Startup/DynamicWorkTypeFactory.cs` creates split `WorkTypeDef`s,
  calls `DefDatabase<WorkTypeDef>.Add(def)`, runs `PostLoad()`, rebuilds
  `workTypeDef.workGiversByPriority` from `DefDatabase<WorkGiverDef>.AllDefsListForReading`,
  and injects WorkTab columns (including resetting `WorkTab.Controller.allColumns` when
  present). `Source/Startup/OrderedWorkStartup.cs` (`ApplyProfile`, `RebuildCaches`) already
  rewrites `WorkGiverDef.workType`/`priorityInType` from the active profile, rebuilds every
  `workType.workGiversByPriority`, hides stale `OrderedWork_` WorkTypes, and invalidates
  `WorkOrderService`'s WorkType cache.
- Per-pawn giver order overrides are stored by defName and applied by Harmony postfixes
  (`Source/Services/WorkGiverOrderService.cs`: `PawnWorkGiverOrder.workTypeDefName` +
  `giverDefNames`, `TryReorder`, `AppendRuntimeGivers`); `Source/Harmony/WorkGiverOrderPatch.cs`
  reorders `Pawn_WorkSettings.WorkGiversInOrderNormal`/`Emergency`, and
  `Source/Harmony/HiddenWorkTypePatches.cs` reorders/refreshes the per-pawn cache through
  `CacheWorkGiversInOrder` (`HiddenWorkTypeService.RefreshPawn`). Any new defName that enters
  the def database therefore flows through the existing per-pawn order path once caches are
  rebuilt.
- The global giver order already falls back to live `DefDatabase<WorkGiverDef>` entries for
  a WorkType (`WorkGiverOrderService.GetGlobalOrder`), and Split/Merge/Order is profile-backed
  with ownership moves/reverts keyed by defName (`Source/Mod/SplitMerge/*`,
  `Source/Config/WorkConfigReconciler.cs`).
- Profile persistence uses schema-versioned canonical JSON (`WorkConfigStore.CurrentSchemaVersion`
  = 3, strict schema check in `WorkConfigSerializer.TryLoad`), pending files promoted at startup
  (`WorkConfigStore.PromotePending` in `OrderedWorkStartup`), and reconciliation of live defs
  against the profile (`WorkConfigProfileService.ReconcileWithLive`).

## Feasibility

Feasible, with careful ownership boundaries. A copy can be built as a runtime clone rather
than a new XML def:

- **Runtime factory**: for each configured copy, clone the source `WorkGiverDef` (new
  `WorkGiverDef` instance) with a deterministic defName, copying identity/labels, `giverClass`,
  `workType`, `priorityInType`, requirements/capacities/mental-state restrictions,
  `equivalenceGroup`, scanner flags and other def fields. Register it through
  `DefDatabase<WorkGiverDef>.Add` (or the same startup injection path used by
  `DynamicWorkTypeFactory`), set `workType` to the target `WorkTypeDef`, then call `PostLoad`
  where required and rebuild `workType.workGiversByPriority` for every affected WorkType.
- **Per-pawn caches**: rebuild `Pawn_WorkSettings` caches (for example via the existing
  `CacheWorkGiversInOrder` path used by `HiddenWorkTypeService.RefreshPawn` or an equivalent
  guarded cache refresh on load/apply) so spawned pawns see the copy and existing
  `WorkGiverOrderService`/Harmony reordering can place it. The copy's `WorkGiver` instance is
  created from the cloned def by the vanilla cache path, not cached statically.
- **Profile schema extension**: add copy metadata to the profile (for example a stable copy
  id/defName plus source `WorkGiverDef` defName and target WorkType) with a schema-version
  bump and strict fallback; keep `GiverConfig` keyed by defName so Split/Merge/Order and
  per-pawn saved orders keep working by defName. Alternatively store copies as a separate
  table referenced from `WorkTypeConfig.Givers` to avoid confusing copy sources with player
  splits.
- **Startup ordering**: regenerate copies before save load/def application (StaticConstructorOnStartup
  or a pre-load hook) so saves/jobs referencing copy defNames resolve during load, then apply
  the profile pipeline and rebuild `workTypeDef.workGiversByPriority` and WorkTab columns if
  needed. `ApplyProfileNow` must stay idempotent (get-or-create by deterministic defName) so
  immediate UI apply does not duplicate defs.
- **Deterministic naming**: derive the defName from a fixed prefix plus stable source id and
  target WorkType (for example `OrderedWork_Copy_<SourceDefName>_<TargetWorkTypeDefName>`),
  sanitized and collision-checked against existing defs; never derive from display labels,
  list indices or timestamps.
- **Prune/fallback**: on load/reconcile, remove copies whose source def, target WorkType or
  profile entry is missing, drop dangling defNames from profile giver lists and per-pawn
  `workGiverOrders` without touching unrelated entries, and fall back to the source giver in
  its original WorkType when the copy cannot be created. Consider retiring deleted copy
  defNames deterministically so stale saves fall back cleanly.
- **Save/job references**: worker jobs and per-pawn orders store defNames. Keeping the
  deterministic defName stable across restarts preserves references; deleting/renaming a copy
  must normalize or fall back rather than leaving an unresolved defName that blocks jobs.
  Copies must never mutate the source def's `workType`/`priorityInType` (clone first).
- **Existing SplitMergePanel / WorkGiverOrderService / global order**: copies enter the
  profile WorkType giver lists and therefore appear in Split/Merge/Order ownership and
  ordering. The panel needs to distinguish copies from vanilla/mod givers (create/delete copy
  instead of moving/deleting the source), while global order and `GetGlobalOrder` already read
  profile givers and live defs by defName; per-pawn order overrides also keep working by
  defName. Avoid re-implementing ownership inline: reuse profile normalization/ownership
  rules and `WorkConfigProfileService.Normalize`/`ReconcileWithLive`.

## Risks

- **Save compatibility and dangling defs**: defNames persisted in profiles, per-pawn
  `workGiverOrders` and vanilla/ordered jobs can outlive a profile edit, mod removal or
  schema/version change. Deleting or renaming a copy without prune/fallback leaves unresolved
  defs; bumping the profile schema strictly (current `TryLoad` rejects mismatches) can also
  drop old profiles unless migration/fallback is explicit.
- **Duplicate scanner cost**: every copy instantiates another `WorkGiver` scanner per managed
  pawn (and potentially per WorkType across all pawns), increasing WorkGiver scanning/ticking
  cost. The WorkType/giver tooltips and global order also enumerate more defs; a copy cap and
  clear ownership are needed to keep performance bounded.
- **Other mods / WorkTab**: other mods may assume one giver class per def, patch
  `WorkGiverDef`/`WorkTypeDef` lists, or mirror defs into WorkTab columns/controllers. Runtime
  def injection works for existing Split WorkTypes but can interact with WorkTab caches and
  other mod scanners; load order and restart boundaries matter.
- **UI complexity**: copy creation needs source picker, target WorkType picker, naming/badges,
  validation, delete/revert flows and tooltips explaining copy semantics — substantial new UI
  surface in an already dense config panel; risk of confusing copies with Split WorkTypes and
  with existing Split/Merge/Order moves.
- **Save size**: copy metadata in profiles plus per-pawn giver orders referencing copy defs
  grows profile JSON and pawn save data modestly; duplicates scatter across profiles and saves.
- **Player confusion**: expert-only feature; players may expect copies to be independent
  modded defs, wonder why changing the source affects copies, or break their own giver order
  when deleting copies. Needs explicit badges and warnings.

## Recommendation

Worthwhile **only as an opt-in expert/advanced feature**, not default behavior. Complexity is
medium-high (runtime def injection, lifecycle/versioning, UI, tests). Treat it as a future
phased feature rather than a small config switch.

Proposed phased plan (for a future task, not implemented here):

1. **Runtime factory + audit prototype**: pure clone/name/cap rules plus a startup factory
   that clones one `WorkGiverDef` per target WorkType from a hardcoded/test profile, rebuilds
   `workGiversByPriority` and pawn caches, and audits def counts, scanner behavior and
   WorkTab/mod interactions in a throwaway colony.
2. **Schema + startup + prune**: extend the profile schema (copy metadata/source), regenerate
   copies before save load, prune/fallback missing sources or dangling defNames, and update
   reconciliation/per-pawn order normalization with tests.
3. **UI copy/delete + docs/tests**: add copy create/delete flows and badges to the WorkType
   panel/SplitMergePanel integration, plus localization, docs, pure tests and runtime checks.

Guardrails: cap copies per WorkType/source (for example small fixed limit), deterministic
defNames, clear copy badges and ownership in config/tooltips, fallback/revert that restores the
source giver and removes orphan copies, and an expert/advanced opt-in switch. Not implemented
in the current task.
