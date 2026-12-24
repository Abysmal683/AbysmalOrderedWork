# Per-save configuration + import/export (future task)

## Status
Design refined with user answers — planning open items remain; not implemented.
Evaluation / design proposal — pending user decision; not implemented.
Deferred — requested by the user for when the current feature rounds are finished.
Audited 2026-12-24 (current suite 372, build/localization clean): deferred until feature rounds finish; not planned now.
Evaluated 2026-12-24 (design-only, docs-only change; suite 372, build/localization clean): full store/scope inventory, classification, copy-on-import/export model, contract and phased plan T3..T10 below. No runtime code, schema or store was changed.

## Specs
S1. Evaluate per-save local persistence of configuration (separate configuration per save/game so different colonies can vary) instead of only shared/mod-level config.
S2. Evaluate/implement export and import of configuration between saves (portable payload, validation, conflicts/merge strategy, destructive import confirmation).
S3. Missing-mod/new-object tolerance for stored equipment config (cross-cutting prerequisite to tag import/export): if a mod that adds equipment/objects is absent, its equipment/object def entries remain as text and do not interfere; they cannot be chosen again in Addable; they can still be reordered in the local/global Added lists; when the mod returns, they resolve and become valid for decisions/execution. Unknown defNames are preserved on load/import/export/round-trip and never stripped.

## Tasks
- T1 | S1 | evaluate which stores are global vs per-save (settings, equipment sets, anchors, work orders, profiles, rules) and design per-save scoping/migration.
  - Evaluated: see §1 (inventory) and §2 (classification + proposed model). Design only; no implementation.
- T2 | S2 | design/implement import/export between saves with clear conflict handling.
  - Evaluated: see §3 (import/export contract) and §4 (phased T3..T10). Design only; no implementation. Refined by L3: first scope is equipment sets (UI "tags"/layers) with Export / Import / Replace-content actions; entry points anchored in the equipment Save/Load dialogs (§5).
- T2b | S3 | audit and implement missing-mod/new-object tolerance for stored equipment defs (text placeholder, not selectable in Addable, still reorderable in local/global Added lists, resolves when the mod returns); prerequisite to tag import/export.
  - Design and planned audit: see §5.1 and §4 T2b. Not implemented.

## Log
L1. User: "task futuro cuando todo esté ya listo, evaluación de guardado locales por partidas e importación y exportación entre partidas, con fines de separar las configuraciones entre partidas y permitir más variación entre estas."
L2. User: "va planenado el guardado por partida vs guardado global. la idea es simple, algunos guardados es preferible que sean por guardados, ya que influye en el momento de la partida, vs otros guardados interesa poder exportarlo controladamente si interesa replicarlos en otra partida, la idea es importar y exportar una copia que al modificarse ya se vuelve propia de la partida al momento de guardarse. al exportar ya se captura un momento de dicho elemento que se puede mover entre partida con importar."
L3. User (verbatim):
> vale respondiendo, despues organiza y vemos que falta planear
> 1. los mods que implementan equipamiento y objectos nuevos debe ser soportados por el sistema de ropa con una soluccion muy simple: si el mod no existe, queda el texto y no interfiere, tampoco se puede volver elegir en el addle, pero si reorganizar en el local list/global list. cuando regrese, se resuelve y ya es valido para deciciones. con eso dicho el primer posible export e import son los tags. me interesa la opciones, importar , exportar, remplazar con un importado (el contenido no el nombre), esta ultima es util para actualizar si ya esta en uso.
> 2. correcto, config mod y acciones muy globales se mantienen igual, la importaccion ahi mas parecido que tenemos es para pegar configuracion de otro jugadores.
> 3. no se que es el tuning de recomendaciones global.
> 4. biblioteca global actual esta bien, y una copia local en la partidas que ya existian.
> 5. no, la safe zone es totalmente local junto las zones.
> 6. estoy considerando una accion explicita. hagamoslo asi, es posible dar la accion dentro del panel de guardado y cargado? dejo que evalues casos reales. pero considero que en guardar exista la opcion para exportar, asi guarda y exporta directamente con 3 botones (guardar,exportar,guardar y exportar). y en el menu de cargar esta la de importar, que es importar e importar y remplazar, en una guarda un nuevo elemento que elijas de la lista actualizada para importar, y el otro debe primero seleccionar una opcion para ser remplazada su contenido.

---

## 1. Research evidence — every persisted store and its scope (read-only audit)

All paths are repository-relative. "Save" means RimWorld Scribe data inside the colony save; "Config" means `GenFilePaths.ConfigFolderPath/OrderedWork` (`Source/Config/WorkConfigPaths.cs`).

### 1.1 Global ModSettings XML — `OrderedWorkSettings`

File: `Config/Mod_OrderedWork_OrderedWorkMod.xml` (Scribe `ExposeData`, `Source/Config/OrderedWorkSettings.cs`). Global for the installation; read live by services. Fields fall into three groups:

| Group | Fields | Notes |
|---|---|---|
| UI / cosmetics / diagnostics | `workControlHeight`, `workControlDragSlotBody`, `workControlZoneColumn`, `workControlZoneColumnVersion`, `uiRefreshIntervalTicks`, `workTypeColors`, `skillTintColors`, `qualityColors`, `logCategories`, `equipmentDebugSearchAreas`, `equipmentAnchorOverlapWarning`, `equipmentApparelDragGap`, `autoRecommendNewColony` | View-only or tooling; never affect game rules. |
| Recommendation tooling | `recommendationPins`, `passionWeights`, `prioritizeLowSkillPassion`, `skillFilterLevel`, `skillFilterPassion`, `skillFilterExpertise`, `skillFilterMods` | Scoring/UI filters; no persisted cross-references so far. |
| Gameplay rules / tuning | `keepDestroyedPawnOrders`, `allowEmptyOrigin`, `focusPlanningEnabled`, `focusPriorityColumns`, `equipmentEnabled`, `equipmentIdleWholeMap`, `equipmentSearchRadius`, `equipmentAnchorSearchMarginPercent`, `equipmentAnchorSearchCount`, `equipmentPrimaryMode` (legacy `equipmentAutoPrimary`, `equipmentDeferWeaponsToSidearms` read-only migration inputs), `huntingWeaponMode` (legacy `allowMeleeUnarmedHunting` read-only), `lockManualPrimary`, `zoneSystemEnabled`, `safeZoneModuleEnabled`, `safeZonesEnabled` (legacy no-game fallback), `safeZoneDangerWeight`, `safeZoneTemperatureWeight`, `safeZoneEnvironmentWeight`, `safeZoneDistanceWeight`, `safeZoneComfortWeight` | These change behavior at the gameplay moment (jobs, dressing, focus overlay, safe-zone selection) yet are shared by every save. Safe-zone *names* are per save (`safeZoneNames`), while *weights* and master gates are global — an existing asymmetry. |

### 1.2 Global JSON stores — `Config/OrderedWork/`

All written with atomic temp-file then `File.Replace`/`File.Move`; `AtomicJsonRecordStore<T>` (`Source/OrderedWork.Core/AtomicJsonRecordStore.cs`) gives per-record `.bak` (only when the current main record is valid), recovery from `.bak` on load, schema min/max bounds, normalization and explicit id/file policy; `LoadAll` reads only exact `*.json` (not `.json.bak`).

| Store | Files / layout | Schema | Key / id | Cross-references out | References into it |
|---|---|---|---|---|---|
| Work config profile (`WorkConfigStore`, `WorkConfigSerializer`, `WorkConfigResolver`, `WorkConfigPaths`, `Source/Config/WorkConfig*.cs`) | `profiles/<name>.json`, `profiles/<name>.pending.json`, `reference.json`, `active-profile.txt`, `backups/<name>.<ts>.json` | 3 (rejects any other version on load) | profile name (sanitized filename) | `WorkTypeConfig.EquipmentSetId` → `EquipmentSet.Id`; defName keys for WorkTypes and Givers; `Mods` package ids | `OrderedWorkStartup` static ctor applies the selected profile at game start and `DynamicWorkTypeFactory` injects `WorkTypeDef`/`PawnColumnDef` into `DefDatabase`; runtime `ApplyProfileNow` is restart-backed |
| Equipment sets (`EquipmentSetStore`, `EquipmentSetJsonStore`) | `EquipmentSets/<id>.json` (+ `.bak`) | 3 (min 3) | `EquipmentSet.Id` (Guid "N") | `WorkTypeDefName`; `Cells[].Cell` = `ApparelSlotKey(Body, BodyPartGroup, Layer)`; `CellAlternative.DefName`; `Inventory[].Id` (group Guid, referenced by `ExecutionOrder[].GroupId` and pawn `equipmentOverrides[].groupId`); `Alternatives[].DefName`; `ExecutionOrder[].EquipmentEntryKind` | `WorkTypeConfig.EquipmentSetId`; `PawnWorkOrder.mandatory/emergency/principalEquipmentSetIds`; `WorkPreset` is defName-only (no id) |
| Work presets (`WorkPresetStore`) | `WorkPresets/<name>.json` | 2 (min 1) | `Name` (sanitized filename, name-keyed) | WorkType/Giver defNames, mod package ids | nothing persisted references it (lists only) |
| Schedule presets (`SchedulePresetStore`) | `schedules/<id>.json` | 2 (min 1) | `SchedulePreset.Id` (Guid "N") | `Slots[24]` = `TimeAssignmentDef` defNames, `Mods`/`SlotMods` | `PawnWorkOrder.schedulePresetId` (no FK enforcement; manual hour edit clears it) |
| Focus presets (`WorkFocusPresetStore`) | `focus/<id>.json` | 1 (min 1) | `WorkFocusPreset.Id` (Guid "N") | `Slots[24]` = ordered `WorkTypeDef` defNames | nothing persisted references it (pawn focus overrides are inline) |

`EquipmentSetStore` also keeps a process-static 250-tick cache plus a `Version` counter; `WorkConfigStore` keeps process-static cached active/editing profiles invalidated by `InvalidateCache()`.

### 1.3 Per-save Scribe state — `OrderedWorkGameComponent`

File: `Source/Game/OrderedWorkGameComponent.cs` (GameComponent, Scribe): `entries` (`List<PawnWorkOrder>`), `dressingAnchors` (`List<DressingAnchorSettings>`), `safeZoneNames`, `safeZoneDefaultEnabled`, `safeZoneMapOverrides`, `initialized`. Lifecycle hooks: ctor + `LoadedGame()` (reconcile anchors, `SafeZoneStore.EnsureInitialized`, cache invalidation, hidden-layer refresh), `StartedNewGame()`, `ExposeData()` (LoadingVars normalization + PostLoadInit `Cleanup()`), `GameComponentTick()` (2500/250 tick maintenance).

`PawnWorkOrder` (policy schema 10, `Source/Game/PawnWorkOrder.cs`, `Source/Game/PolicyModels.cs`):

| Field | Content | Save-scoped references |
|---|---|---|
| `pawn`, `pawnId` | `Scribe_References` pawn + `GetUniqueLoadID()` diagnostic | pawn identity (save-unique) |
| `workTypeOrder` | ordered WorkType defNames | defNames only |
| `workOverrides` | `PawnWorkOverride { workTypeDefName, giverDefNames[], source }` | defNames |
| `workGiverOrders` | `PawnWorkGiverOrder { workTypeDefName, rank, enabled, locked, source }` | defNames |
| `schedulePresetId` | link to a global `SchedulePreset.Id` | global id (soft) |
| `scheduleOverrides` | `PawnScheduleOverride { hour, assignmentDefName, source }` | defNames |
| `hourFocusOverrides` | `PawnHourFocusOverride { hour, workTypeDefNames[], source }` | defNames |
| `zones`, `hasSharedNormalZone`, `sharedNormalZoneUnrestricted`, `sharedNormalZoneArea` | map normal-zone bindings: `mapUniqueId`, `areaId`, `areaUniqueId`, `areaLabel`, `unrestricted`, `source`, `zoneKey` | map unique id + live `Area_Allowed` id/unique id + area label |
| `safeZoneMapLists`, `safeZoneRestore` | per-map safe-zone name lists/overrides and restore memory | map unique id + area id/unique id/label |
| `mandatory/emergency/principalEquipmentSetIds` | equipment set id lists | global `EquipmentSet.Id` strings (soft) |
| `equipmentOverrides` | `PawnEquipmentOverride { kind, defName, groupId, count }` (`kind`: primary_equipment, inventory group add/remove/order, …; groupId may be a set group id or a pawn-owned group id) | defNames + group Guids |
| `inventoryOrder`, `inventoryGroups` | required-inventory order (group ids) and pawn-owned `PawnInventoryGroup { id, count, equipInHand, alternatives[](defName, priority) }` | group Guids |
| `pendingWorkRestore` | post-work restore session: `workTypeDefName`, `mapUniqueId`, `sessionId`, `anchorThingId`, origin x/z, ticks | map unique id + thing id (save-unique) |

Other per-save records:

- `DressingAnchorSettings` (`Source/Game/DressingAnchorSettings.cs`): `mapUniqueId`, `thingId`, `radius`, `workTypes[]` (defNames). Anchors resolve to a live `Thing` by `mapUniqueId + thingIDNumber` (`DressingAnchorService.FindAnchorById`), reconciled/pruned on load and every 2500 ticks. `DressingAnchorConfigClipboard` (`Source/Services/DressingAnchorConfigClipboard.cs`) is a session-only copy/paste of radius + workTypes.
- Safe-zone config (`Source/Config/SafeZoneStore.cs`): `safeZoneNames` (≤5 logical names, `Home` canonical, null → `[Home]`), `safeZoneDefaultEnabled`, `safeZoneMapOverrides` (`SafeZoneMapOverride { mapUniqueId, names, enabledDefault }`). All save-scoped.

### 1.4 Vanilla world/map data referenced (never owned by Ordered Work)

- `Pawn.timetable` (per-pawn `TimeAssignmentDef` per hour) — vanilla save data; `schedulePresetId` is only a soft link, not the schedule.
- `map.uniqueID` — save-local int; appears in anchors, zone bindings, safe-zone overrides/restores, `pendingWorkRestore`.
- `Area_Allowed` — created through `map.areaManager.TryMakeNewAllowed` (`Source/Services/ZoneAssignmentService.Assign.cs`); referenced by int `areaId`, save-unique `areaUniqueId` (`GetUniqueLoadID`) and `areaLabel`.
- `Thing.thingIDNumber` — save-local; anchors and `pendingWorkRestore.anchorThingId`.
- `Pawn.outfits` (`CurrentApparelPolicy`, `forcedHandler.ForcedApparel`) — read/influenced by equipment jobs, vanilla save data.
- `DefDatabase` defNames: WorkType, WorkGiver, ThingDef (apparel/weapon/inventory), TimeAssignmentDef, BodyDef/BodyPartGroupDef/ApparelLayerDef, TraitDef/PawnCapacityDef, etc. — installation/mods, not per save.

### 1.5 Cross-reference / breakage analysis

- **WorkType → equipment set**: `WorkTypeConfig.EquipmentSetId` lives inside the *global* profile JSON but points at a *global* `EquipmentSet.Id`. If sets become save-local, this link must move into the save too (e.g., a per-save `workTypeDefName → setId` map), otherwise a save-local set is invisible to WorkType worksets and deleting a set leaves a stale global id.
- **Pawn → set/schedule**: `*EquipmentSetIds` and `schedulePresetId` are plain string ids with no FK; deleting/replacing a set or preset silently changes or breaks pawn behavior. Importing a copied object with a fresh id leaves existing pawn links pointing at the old object (desired). Replacing in place keeps links and changes behavior immediately (needs confirmation).
- **Group ids**: `InventoryGroup.Id` is used inside `ExecutionOrder[].GroupId` and in `PawnEquipmentOverride.groupId`. Copying a set keeps internal group ids self-consistent; importing into a save with its own pawn-owned group ids could theoretically collide (Guid "N" — practically no collision, but the policy must say group ids are namespaced per set/pawn and never remapped globally).
- **Thing/area/map ids**: anchors, zone bindings and restore sessions cannot survive a cross-save import at all — `thingIDNumber`, `map.uniqueID` and `areaUniqueId` are save-local. Any bundle touching pawn/map state would be invalid by construction; keep those out of exportable kinds.
- **Def names**: defNames are stable across saves only when the same mod set is loaded. Import into a save whose mod list differs produces dangling defNames; current project behavior (profile reconciliation) is to keep unknown entries and report missing ones, never silently delete.
- **Structural profile (splits/merges/labels/hidden)**: `OrderedWorkStartup` applies the selected profile in a `[StaticConstructorOnStartup]` constructor and `DynamicWorkTypeFactory` calls `DefDatabase<WorkTypeDef>.Add` / `DefDatabase<PawnColumnDef>.Add`, plus edits race `lifeStageWorkSettings`, `mechEnabledWorkTypes`, trait lists. Per-save structural profiles are therefore *not* safe to apply at save load without a restart boundary (or a new game-start pipeline): they mutate global DefDatabase state that vanilla saves also reference by defName. This is the main technical constraint on S1.
- **Caches/lifecycle**: `EquipmentSetStore` static cache (250-tick TTL + `Version`), `WorkConfigStore` static cache, `EquipmentCatalogBuilder` snapshots (invalidated on `LoadedGame`/`StartedNewGame`/ctor), `SafeZoneStore.Version` (`NotifyGameContextChanged`), `HourFocusService`/`ActiveWorkService` resets. Any per-save store must be invalidated when the game context changes; static caches must never survive across saves.
- **Existing reusable helpers**: `AtomicJsonRecordStore<T>` (atomic write, `.bak`, `.tmp`, `File.Replace`, schema bounds, `.json`-only listing, `SanitizeFileName`), `WorkConfigSerializer.WriteAtomic`, `SafeZoneRules.NormalizeNames`, `EquipmentSet.Normalize()`, `WorkFocusPreset.Normalize()`, `SchedulePolicyResolver.SanitizePreset`, `WorkPresetStore.Normalize`, `PolicyValidation.NormalizeSafeZoneMapOverrides`, `PolicyValidation.NormalizeSafeZoneMapLists`. Import/export must reuse these rather than re-implement validation.
- **Save lifecycle events**: `GameComponent.LoadedGame`/`StartedNewGame`/`ExposeData`/`GameComponentTick` (`OrderedWorkGameComponent`), `[StaticConstructorOnStartup] OrderedWorkStartup`, `Mod.DoSettingsWindowContents` (Mod settings, reachable both from the main menu and in-game), `MainTabWindow_WorkControl` (in-game Work Control tab) and per-module dialogs (`Dialog_EquipmentSetLoad`, `Dialog_WorkPreset`, `Dialog_SchedulePreset`, `Dialog_FocusPreset`, `Dialog_ZoneManager`). There is no file-picker dialog or export/import path anywhere today.

---

## 2. Classification and proposed model

### 2.1 Classification table

"Proposed scope" uses the four buckets requested: **per-save gameplay state**, **per-save reusable config**, **global user preference**, **global template**. Rationale is tied to L2: data that shapes what happens inside *this* colony at the moment of play is per-save; data worth replicating into another colony is exported as a *snapshot* and imported as the save's own copy; installation-wide UI/tooling stays global.

| # | Data item (source) | Current scope / storage | Proposed scope | Export / import? | Rationale (L2 rule) |
|---|---|---|---|---|---|
| 1 | Work orders, `workTypeOrder`, `workOverrides`, `workGiverOrders` (`PawnWorkOrder`) | Per save (Scribe, policy 10) | Per-save gameplay state | No | Pawn-specific; contains `Pawn` reference; purged with destroyed pawns; meaningless in another colony. |
| 2 | Schedule overrides, hour focus overrides, timetable (`PawnWorkOrder` + `Pawn.timetable`) | Per save | Per-save gameplay state | No | Per-pawn moment-of-play; timetable is vanilla save data. |
| 3 | Zone bindings, `hasSharedNormalZone`, `sharedNormalZoneArea`, per-map `zones[]` | Per save | Per-save gameplay state | No | `mapUniqueId`/`areaId`/`areaUniqueId` are save-local; cannot resolve in another save. |
| 4 | Equipment assignments (`mandatory/emergency/principalEquipmentSetIds`), `equipmentOverrides`, `inventoryOrder`, `inventoryGroups` | Per save | Per-save gameplay state | No | Pawn-owned; group ids are pawn-owned; tied to the set ids currently in the save. |
| 5 | `pendingWorkRestore`, `safeZoneRestore` | Per save | Per-save gameplay state | No | Ephemeral runtime sessions referencing map/thing ids. |
| 6 | Dressing anchors (`dressingAnchors[]`) | Per save | Per-save gameplay state | No (session clipboard only) | `thingId` + `mapUniqueId` identity is save-local; already per-save by design. |
| 7 | `initialized` flag | Per save | Per-save runtime flag | No | Lifecycle marker, not configuration. |
| 8 | Safe-zone config (`safeZoneNames`, `safeZoneDefaultEnabled`, `safeZoneMapOverrides`) | Per save | Per-save reusable config | No — strictly save-local, non-exportable (O5 answered by L3 #5: safe zones are local together with zones) | Already per save, reusable across maps/pawns of one colony. Never exported/imported; areas and map ids are save-local. |
| 9 | Equipment sets (`EquipmentSets/<id>.json`; UI "tags"/layers) | Global JSON (`AtomicJsonRecordStore`, schema 3) | Per-save reusable config; existing global folder stays the current global library and existing saves receive a local copy (O4 answered by L3 #4) | Yes — first export/import scope (L3 #1) | Core "replicate my setup in another colony" candidate: pure defName/cell/inventory data, no pawn/map refs, stable `Id`. Import creates the save's own object (copy-on-import); Replace replaces content keeping target name and id/in-use references. |
| 10 | WorkType → equipment set link (`WorkTypeConfig.EquipmentSetId`) | Global profile JSON | Per-save reusable config if sets become per-save (per-save `workType → setId` map); otherwise unchanged | With the set bundle | Currently a global→global link; if sets are save-local, the link must live in the save to keep "editing affects only this save". |
| 11 | Schedule presets (`schedules/<id>.json`) | Global JSON (schema 2) | Per-save reusable config | Yes | Pure 24-slot `TimeAssignmentDef` defName lists. `PawnWorkOrder.schedulePresetId` resolves inside the save after the move. |
| 12 | Focus presets (`focus/<id>.json`) | Global JSON (schema 1) | Per-save reusable config | Yes | Pure 24×defName focus stacks; no persisted references, so import is low risk. |
| 13 | Work presets (`WorkPresets/<name>.json`) | Global JSON (schema 2) | Per-save reusable config (O4 answered by L3 #4: global library kept, local copy for existing saves; new-save behavior open) | Yes (later phase; first export/import scope is equipment sets only) | Name-keyed defName lists of work types/givers; no references into it, cleanest import/export kind. |
| 14 | Work config profile structure: WorkType order, labels, `actionWord`, description, `visible`/`hidden`, splits/merges, givers, `Mods`, `reference.json` | Global JSON (schema 3); applied at startup | Global installation structure (exportable/importable *template*, applied at next startup); NOT per-save in v1 (O2 answered by L3 #2: global mod config and very global actions stay unchanged) | Yes as template (see §3.5) (later phase) | DefDatabase injection (`StaticConstructorOnStartup`, `DynamicWorkTypeFactory`) cannot be safely switched per save at load; per-pawn variation is already per-save items 1–2. |
| 15 | `reference.json` | Global JSON | Global installation reference | No | Derived from the current mod set; rebuilt per installation. |
| 16 | ModSettings UI / cosmetics / diagnostics: `workControlHeight`, `workControlDragSlotBody`, `workControlZoneColumn`, `workControlZoneColumnVersion`, `uiRefreshIntervalTicks`, `workTypeColors`, `skillTintColors`, `qualityColors`, `logCategories`, `equipmentDebugSearchAreas`, `equipmentAnchorOverlapWarning`, `equipmentApparelDragGap`, `autoRecommendNewColony` | Global ModSettings | Global user preference | No | UI/cosmetics/tooling; no gameplay effect. |
| 17 | Recommendation tuning: `recommendationPins`, `passionWeights`, `prioritizeLowSkillPassion`, `skillFilter*` (`skillFilterLevel`, `skillFilterPassion`, `skillFilterExpertise`, `skillFilterMods`) | Global ModSettings | Global user preference (proposed global-only; O3 still to confirm — L3 #3 asked what it is, see §5.1) | No (default) | User tooling/scoring preference used to generate recommendations; affects recommendation scoring/filters, not colony rules. |
| 18 | Gameplay rule toggles: `equipmentEnabled`, `equipmentPrimaryMode`, `huntingWeaponMode`, `lockManualPrimary`, `equipmentSearchRadius`, `equipmentIdleWholeMap`, `equipmentAnchorSearchMarginPercent`, `equipmentAnchorSearchCount`, `focusPlanningEnabled`, `focusPriorityColumns`, `zoneSystemEnabled`, `safeZoneModuleEnabled`, safe-zone weights (`safeZone*Weight`), `keepDestroyedPawnOrders` | Global ModSettings | Per-save reusable config (per-save rule block seeded from global defaults) — pending O1 (still open; L3 did not answer O1) | Yes (rule block in bundle, later phase) | They change what happens at the gameplay moment (which jobs fire, how focus overlays, how zones are gated), so different colonies may legitimately want different values. |
| 19 | `allowEmptyOrigin` | Global ModSettings | Global editing preference (or per-save rule block — O1) | No | It is a Split/Merge editing-flow guard, not runtime behavior. |
| 20 | `safeZonesEnabled` (legacy no-game fallback) | Global ModSettings | Retire or leave as global legacy fallback | No | Existing docs already say it is only a no-game fallback; the per-save `safeZoneDefaultEnabled` is authoritative. |

### 2.2 Proposed model for the L2 rule

**Three scopes, one rule each:**

1. **Global user preferences** (ModSettings XML): UI layout, colors, diagnostics, recommendation tooling. Installation-wide, never exported, never copied into saves. Optionally a "Restore defaults" action. This is the only thing that stays a single global ModSettings store.

2. **Per-save reusable config** (new save-scoped container, Scribed): equipment sets, schedule presets, focus presets, work presets, the WorkType→set map, the gameplay rule block, and the existing safe-zone config. **Local copies are authoritative.** Runtime services resolve against the current save's copies; global config files are not read at runtime for these kinds once the per-save model is active (except the migration/template path below). Editing a local copy affects only that save. Existing saves receive a local copy of the current global reusable objects (L3 #4; copy migration, see §3.9). Safe-zone config stays save-local and is never exported (L3 #5).

3. **Global library / templates:** the existing global `Config/OrderedWork/{EquipmentSets,schedules,focus,WorkPresets,profiles}` folders stay as they are (L3 #4: "biblioteca global actual esta bien"). They remain usable as sources and for the structural WorkType profile, and are never live-linked to a save after the local copy migration. A future "save to global library" action is an explicit copy, not a sync.

**Copy-on-import (the user rule):**

- Export captures an immutable-at-that-moment snapshot: a portable JSON payload with format tag, schema version, exported timestamp, optional source metadata (mod version, object kind/name; no save name, no pawn/map ids, no personal data), and the object content. The payload has no live link to anything.
- L3 #1 defines the first user actions on equipment-set tags: **Export**, **Import** (adds a new local tag), and **Replace existing content** (replaces only the content of an existing local tag, keeping its name and id/in-use references; useful to update an in-use tag).
- Import validates the payload, then creates **the target save's own object**: a fresh copy with normalized content. If the game later edits that copy, only the save changes. Re-exporting creates a new snapshot; the first snapshot stays unchanged.
- Importing a later export of the same object is just another import: collision policy (Copy / Replace / Skip, §3.3) decides; nothing syncs implicitly.
- Source save changes or is deleted after export: the exported file and any imported copies are unaffected; no synchronization, no source pointer. Conversely, editing an imported copy never touches the payload file.
- Exporting a save-scoped object writes only to the export file/folder; it does not modify the save.

**Global library vs import/export dialog:**

- The **existing global library stays** (L3 #4); existing saves get a local copy (copy migration, §3.9). The export/import entry points are **inside the equipment Set Save/Load dialogs** (L3 #6; concrete design in §5.2 and revised §3.7), plus one export folder under `Config/OrderedWork/exports/`.
- A dedicated library UI ("copy to global library", "browse library") is optional phase T9 and should wait for a user decision; copy-to-library remains an explicit copy, not a sync.

**Behavior when a source save changes/deletes:** none — payloads and imported copies are independent snapshots. The only similarity checks are user-facing: on import, name/id collisions against objects already in the target save, and validation warnings for missing defs/mods.

### 2.3 Open decisions that need the user

- **O1 — gameplay rule block scope.** Which of the §2.1 row 18 ModSettings fields move to a per-save rule block (proposed: all of them, with global ModSettings acting as defaults for new saves and for "reset to defaults")? If the user prefers minimal churn, a smaller first set could be `equipmentEnabled`, `equipmentPrimaryMode`, `huntingWeaponMode`, `equipmentSearchRadius/IdleWholeMap`, `focusPlanningEnabled/focusPriorityColumns`, `zoneSystemEnabled/safeZoneModuleEnabled/safeZone*Weight`, `lockManualPrimary`. `keepDestroyedPawnOrders` and `allowEmptyOrigin` could stay global if preferred. **Status: still open (L3 did not answer O1; see §5.4).**
- **O2 — structural WorkType profile.** Confirm that the WorkType structure (splits/merges/order/labels/visibility/givers) stays global-and-startup (exportable/importable template applied on restart) and is *not* per-save, because `DefDatabase` injection runs at `[StaticConstructorOnStartup]`. The alternative (per-save profile applied at save load) needs a restart prompt on every save switch and risks DefDatabase collisions with vanilla saves; recommend against it. **Answered (L3 #2):** global mod config and very global actions stay unchanged, so the structural profile remains global/startup terrain. The closest global analog the user named is pasting configuration from other players (a separate future global import feature, not per-save tag export/import).
- **O3 — recommendation tuning:** global-only (recommended) or part of exportable preference snapshots? **Still to confirm (L3 #3):** user asked what global recommendation tuning is; explanation added in §5.1; proposed global-only.
- **O4 — existing global reusable objects + migration.** Options: (a) keep the global folders as read-only template library and lazily copy an object into a save on first per-save edit/import (recommended, least data loss); (b) auto-copy everything into a save on first load (duplicates per save, edits stop propagating globally); (c) start per-save empty and only explicit import/promote fills it. Also: new saves default to an empty per-save config or to a copy of a chosen template? **Answered (L3 #4):** keep the current global library as-is, and existing saves get a local copy (copy migration). Still open: new-save default (copy vs empty) and copy-migration details (§5.4).
- **O5 — safe-zone names export:** include the save's safe-zone name list/enabled default in exportable config (area labels resolve by name in the target save, missing names warned) or keep safe-zone config strictly per-save and non-exportable? **Answered (L3 #5):** safe zones are totally local together with zones; non-exportable, option removed.
- **O6 — collision default and transport:** default import action = Copy (non-destructive, unique name suffix) vs Replace; transport = file in `Config/OrderedWork/exports/` listed by an in-game picker, clipboard paste/export text, or both? **Answered (L3 #6):** actions live inside the equipment Save and Load panels (§5.2): Save dialog offers 3 buttons (Save, Export, Save & Export); Load dialog offers Import and Import & Replace (target selected first). Remaining details (export-without-save semantics, name collision policy, exports folder/filename/file-picker) are in §5.4.

---

## 3. Import/export contract (design)

### 3.1 Payload format

Single JSON container per export file, `.owcfg.json` extension under `Config/OrderedWork/exports/` (name `<kind>-<objectName>-<yyyyMMddHHmmss>.owcfg.json`), reusing `AtomicJsonRecordStore` write mechanics (temp file + `File.Replace`/`File.Move`; no write into the save).

Envelope:

```json
{
  "format": "orderedwork.snapshot",
  "schemaVersion": 1,
  "exportedUtc": "2026-12-24T12:00:00.0000000Z",
  "source": {
    "modVersion": "0.0.0",
    "gameVersion": "1.6",
    "kind": "bundle",
    "activeMods": ["Ludeon.RimWorld", "..."]
  },
  "objects": [
    { "kind": "equipmentSet", "schemaVersion": 3, "data": { } },
    { "kind": "schedulePreset", "schemaVersion": 2, "data": { } },
    { "kind": "focusPreset", "schemaVersion": 1, "data": { } },
    { "kind": "workPreset", "schemaVersion": 2, "data": { } },
    { "kind": "ruleBlock", "schemaVersion": 1, "data": { } }
  ]
}
```

- **First milestone (L3 #1):** only `kind: "equipmentSet"` (schema 3, UI "tags"/layers) is exported/imported. The other kinds in the example are later phases. `safeZoneConfig` is removed (O5 answered by L3 #5: safe zones are save-local with zones, never exported).

- One container, many objects ("bundle"). Single-object export is a bundle with one object. Exporting a whole "config snapshot" is a bundle of the selected kinds.
- `source.activeMods` is advisory metadata used for missing-mod warnings, never auto-installed.
- `data` for each kind is exactly the same shape as the store's own JSON (`EquipmentSet`, `SchedulePreset`, `WorkFocusPreset`, `WorkPreset`, new `SaveRuleBlock`); safe-zone config is not a payload kind, so the existing `Normalize()` methods validate and upgrade content unchanged. `data` never contains `pawn`, `pawnId`, `mapUniqueId`, `areaId`, `areaUniqueId`, `thingId`, `anchorThingId`, `pendingWorkRestore`, `safeZoneRestore`, `initialized`, or profile/`reference.json` content.
- No live links, no checksums of live saves, no absolute paths.
- Payload is readable text; an unknown `kind` is ignored with a warning; a future `schemaVersion` (greater than the current supported max) is rejected with a message, and older versions are accepted only through the per-store migration bounds already encoded in `AtomicJsonRecordStore`/`Normalize`.

### 3.2 Validation (before anything is applied)

Order: parse JSON → check `format` and `schemaVersion` → per-object kind/schema bounds → normalize through the existing store normalizer (`EquipmentSet.Normalize`, `SchedulePolicyResolver.SanitizePreset`, `WorkFocusPreset.Normalize`, `WorkPresetStore.Normalize`, rule block clamp) → compile a **preview/plan** (added / replaced / copied with new id / skipped / warnings) → show confirmation → apply atomically in memory after confirmation.

- Missing defs (WorkType/WorkGiver/ThingDef/TimeAssignmentDef/BodyDef/BodyPartGroupDef/ApparelLayerDef not in the current `DefDatabase`) and missing mods: **keep the entries unchanged in the imported object**, flag them in the preview and in the result summary (consistent with the profile rule "Missing mods: report; do not silently delete"). Do not strip unknown defNames. Per S3 (L3 #1), an unknown equipment/object entry remains as text, cannot be chosen again in Addable, can still be reordered in local/global Added lists, and resolves once its mod returns.
- Invalid/empty/duplicate entries are removed by the normalizers (dropped alternatives, invalid cells, duplicate group ids, out-of-range hours, unknown clamp values), with counts in the warnings.
- Invalid payload: no state change and an error message; no partial import.
- No disk reads on tick paths: validation runs only from the user action (dialog open/confirm).

### 3.3 ID remapping / collision policy

Collisions are compared inside the **target save only** (and, if O4(a) applies, against the global template source only for display context, never merged).

| Kind | Identity | On collision, user picks per object | Notes |
|---|---|---|---|
| `equipmentSet` (first milestone) | `EquipmentSet.Id` (Guid) | **Import** (L3 #1): adds a new local set with a fresh Guid; name collision policy still open (unique suffix via `EquipmentSetNaming.UniqueName` vs prompt, §5.4). **Replace existing content** (L3 #1): user first selects an existing local target row; content only is replaced while the target's **name and id are preserved**, keeping in-use references; no third Skip option needed (cancel instead) | Import keeps `Cells`, `Inventory[].Id`, `ExecutionOrder[].GroupId`, `Role`, `WorkTypeDefName` verbatim — they are internal or defName-based. The imported copy is unassigned: pawn `*EquipmentSetIds` are untouched; the per-save `workType → setId` map is untouched unless the user also maps it. Replace keeps existing pawn/WorkType links so those pawns now resolve the imported content — destructive confirmation required. |
| `schedulePreset` | `SchedulePreset.Id` | Copy (new Guid) / Replace / Skip | Copy leaves `PawnWorkOrder.schedulePresetId` pointing to the existing preset; Replace changes the slots those pawns resolve. If an imported `schedulePresetId` (not included in payload) is dangling, resolve to empty link on load (`ScheduleAdapter` already clears on manual edit; add a dangling-link fallback at resolution). |
| `focusPreset` | `WorkFocusPreset.Id` | Copy (new Guid) / Replace / Skip | No persisted references; lowest risk. |
| `workPreset` | Name (file key) | Copy (unique name suffix) / Replace / Skip | No persisted references. |
| `ruleBlock` | singleton per save | Merge (field-by-field from payload) / Replace whole block / Skip | Fields absent from the payload keep local values; out-of-range values clamp. |

Safe-zone config was removed from this table (O5 answered by L3 #5: safe zones and zones stay strictly save-local, non-exportable).

- Never remap defNames, group Guids or inventory ids: Guids are already random (Guid "N"), and quotes/paths are not identity.
- On a copied set, references *inside* the object stay consistent; references *to* the object from outside (pawn lists, WorkType map) stay where they were and are not rewritten automatically.
- Dangling local references after any import (e.g., a `schedulePresetId` or set id that no longer exists) resolve as "unlinked"/ignored at read time, never deleted during import.

### 3.4 Conflicts / merge / replace and confirmations

- No bulk "merge everything" automation. In the first milestone the Load panel exposes **Import** (adds a new local element) and **Import & Replace** (requires selecting the target row first, then the imported source); later kinds may present per-object Copy/Replace/Skip rows.
- **Destructive confirmation** is a real modal window (stops background input, consistent with the project's modal rule) when at least one Replace is selected: it lists replaced objects, warns that pawns/WorkTypes linked to a replaced id will resolve the imported content immediately, and offers "Export current first" pre-check.
- **Backup/atomicity:** per-object global records keep the existing `.bak` mechanism; for save-scoped objects (Scribed, no per-record file) the importer writes a pre-import backup of the affected local objects to `Config/OrderedWork/backups/import-<yyyyMMddHHmmss>.owcfg.json` before applying, and the whole apply happens in memory only after full validation; a failure leaves the save untouched. The save itself persists the applied copies at the next save (the user should keep a save copy; documented in the confirmation).
- Import never touches pawn orders, anchors, zone bindings, `pendingWorkRestore`, or vanilla `Pawn.timetable`/areas.

### 3.5 Structural WorkType profile (template-only path, O2)

The profile JSON (`WorkConfigProfile`, schema 3) stays a global-startup artifact (O2 answered by L3 #2: global mod config stays unchanged; this template path is not per-save). Import/export of it is a separate, clearly labeled **template** flow in the Mod settings (not inside a save): export writes the same envelope with `kind: "workTypeProfile"`; import writes a new named profile file (`profiles/<newName>.json`, never overwriting an existing profile unless the user selects Replace) and requires a restart prompt; it is not applied to the running game unless `WorkConfigStore.PromotePending`/restart semantics are respected. A save never stores its own profile in v1; the profile's per-save effects (pawn order, overrides, WorkType→set link) live in the save.

### 3.6 Localization

New keys in `Languages/{English,Spanish,SpanishLatin}/Keyed/OrderedWork.Config.xml` (or a new `OrderedWork.ImportExport.xml` in each language folder) under a dedicated namespace, e.g. `OrderedWork.Config.ImportExport.*` (dialog title, Export, Import, Preview/Apply, action labels Copy/Replace/Skip, confirmation copy, warnings: missing defs, missing mods, unknown kind, invalid payload, backup path, result counts). No raw strings; all three languages in parity (verified by `scripts/verify-localization.ps1` inside `verify.ps1`).

### 3.7 UI placement (revised by L3 #6 — anchored to equipment Save/Load dialogs)

Real code cases inspected (read-only):
- `Dialog_EquipmentSetName` (`Source/UI/Dialogs/Dialog_EquipmentSetName.cs`): name-only prompt for **New** and **Save As** (`Dialog_EquipmentEditor.OpenNewSet`, `OpenSaveAs`, and `Dialog_EquipmentSetLoad.OpenNameDialog`); buttons Cancel + Save with `isUnique` validation.
- `Dialog_EquipmentSetLoad` (`Source/UI/Dialogs/Dialog_EquipmentSetLoad.cs`): load/store manager — per-row Load/Delete, delete confirmation bar, New name field + New button; reloads `EquipmentSetStore.LoadAll()` on open and after delete; reports `onLoad`/`onDeleted`.
- `Dialog_EquipmentSetPicker` (`Source/UI/Dialogs/Dialog_EquipmentSetPicker.cs`): searchable assign-only picker used from pawn tabs; no management actions.
- `Dialog_EquipmentEditor` header (`DrawHeader`, `Source/UI/Dialogs/Dialog_EquipmentEditor.cs`): set-name/Load, New set..., Save, Save As...; `dirty` guards Load via `PromptUnsaved`.

First-milestone entry points (detailed design in §5.2):
- **Save panel** (`Dialog_EquipmentSetName`): three action buttons `Save`, `Export`, `Save & Export` (localized).
- **Load panel** (`Dialog_EquipmentSetLoad`): `Import` (picks an exported snapshot from the refreshed list and adds a new local element) and `Import & Replace` (target row selected first, then imported source; target name/id preserved, content replaced).
- `Dialog_EquipmentSetPicker` and the editor header keep their current roles; the editor updates when the Load dialog loads/imports/replaces.
- The earlier proposal of a separate `Dialog_ConfigImportExport` in `MainTabWindow_WorkControl` is superseded for the equipment-set milestone (kept only as a possible future entry for later kinds if needed).
- **Mod settings (global, accessible in-game too):** only clearly-labeled global scope — user preferences (existing tabs) and the template profile import/export (T8, O2). The tab copy must state "global — applies to every save" to prevent editing the wrong scope.

### 3.8 Save-scoped reset

- Per object: Delete (existing store `Delete` semantics; confirm). For a replaced object, "reset" means Replace back from a prior export or re-import; keep it explicit, no history.
- Rule block: "Reset to global defaults" copies the current ModSettings gameplay defaults (O1) into the save's rule block, with confirmation.
- Safe-zone config: existing scope picker resets remain authoritative ("Reset everything / Reset all pawn overrides / Reset map overrides") — no second reset model.

### 3.9 Migration of existing saves and defaults for new saves

- **Existing saves** (no per-save container written yet; O4 answered by L3 #4): on first load, the per-save container is created with defaults; rule block seeded from current ModSettings values (so behavior does not change silently); **a local copy of the current global library** (equipment sets, schedule/focus/work presets, WorkType→set map) is copied into the save as its own copies (copy migration; the global library itself stays unchanged). Details still open (proposal in §5.4): exact copy trigger (first load vs first edit), copy happens once and is never re-synced, and preserving ids on copy so existing links (pawn `*EquipmentSetIds`, WorkType→set map) remain valid inside the save. No migration for zones/safe zones (legacy `safe-zones.json` is already unreadable and removed; policy schema 10 is additive); safe zones stay save-local.
- **New saves**: per-save container with default rule block (from ModSettings defaults at creation) and empty or library-copied reusable objects — **still open** (§5.4). `StartedNewGame()` already exists as the hook for seeding.
- **Scribe compatibility**: additive fields only on `OrderedWorkGameComponent` (never rename/remove existing Scribe keys); all new lists null-safe and normalized in `LoadingVars` + `PostLoadInit`, following the existing policy pattern. Prefer a new per-save container object/fields over changing `PawnWorkOrder` (keep policy schema at 10 unless a field is truly pawn-scoped).
- **Cache invalidation**: per-save config changes bump the relevant store revision and invalidate `EquipmentCatalogBuilder`; load/game-context switches reset per-save caches; static 250-tick caches in `EquipmentSetStore` must not be used for save-scoped reads.

---

## 4. Phased task breakdown (design only — T3..T10)

Test-first acceptance is written for the project's custom Core test harness (`Tests/OrderedWork.Tests/Program.cs`, one registered `Run("...", TestX)` per behavior, `PASS` lines; suite is 372 today). Pure rules stay in `Source/OrderedWork.Core`; RimWorld/UI adapters stay outside. Every phase ends with build 0 warnings, tests, localization parity and updated docs per `docs/how-to/change-safety.md`.

| Task | Route / scope | Files/surfaces (proposed) | Test-first acceptance (RED → GREEN) |
|---|---|---|---|
| **T2b** | Missing-mod/new-object tolerance (S3), cross-cutting prerequisite for T6/T7 tag import/export. Pure normalization + UI adapters. | Audit `EquipmentSet` load/save normalization (`EquipmentSetJsonStore`/`EquipmentSet.Normalize`), `EquipmentCatalogBuilder`, `Dialog_EquipmentEditor` Added local/global panels (`Added.cs`, `Added.Local*.cs`, `Added.Global.cs`) and Available/Addable panel (`Available.cs`), equipment plan/execution resolvers; rules in `Source/OrderedWork.Core`; tests in `Tests/OrderedWork.Tests/Program.cs`. | RED: save/load/import/export round-trip preserves unknown defNames in cells/alternatives/inventory; unknown def not offered by Available/Addable selection; unknown def row renders as text and can be reordered in local/global Added lists; normalize does not delete unknown entries; resolution/execution skips unknown without exception; when the def exists (simulated def/catalog provider), it resolves and is valid for decisions. GREEN: implement. PRESERVE: existing catalog/footprint/editor tests and Available filtering unchanged. |
| **T3** | Core payload/marriage models + validation/planning (pure). No file IO, no UI. First milestone covers `equipmentSet` only. | New `Source/OrderedWork.Core/SnapshotModels.cs` (envelope, object kinds, `SnapshotPlan`, `SnapshotAction`, warnings), `SnapshotValidator`/`SnapshotPlanner` (pure: parse/normalize via delegates, collision plan, id remap, unknown kind/def reporting). Tests in `Tests/OrderedWork.Tests/Program.cs`. | RED: envelope round-trip preserves objects; future `schemaVersion` rejected with zero plan; unknown kind ignored with warning; unknown defName kept + warned; duplicate/invalid entries dropped by normalizer with counts; collision matrix (Copy → fresh Guid + unique name; Replace → same id; Skip) for each kind; rule-block merge keeps absent fields and clamps ranges; dangling local refs reported, not rewritten. GREEN: implement minimum. PRESERVE: existing `AtomicJsonRecordStore`/`EquipmentSetJsonStore` tests unchanged and still passing. |
| **T4** | Per-save container + copy migration/seeding (Scribe adapter + pure rules). | `Source/Game/` new save-config container (fields inside `OrderedWorkGameComponent` or a Scribe child object), `LoadingVars` normalization, `StartedNewGame` defaults; copy migration of current global library into existing saves (deep copy, global files unchanged, ids preserved to keep pawn/WorkType links valid); pure `SaveRuleBlock` defaults/clamp/merge in Core; `Source/Config/OrderedWorkSettings.cs` unchanged in shape (defaults read-only); tests for pure defaults/clamping/merge/migration. | RED: rule-block default from ModSettings snapshot; clamp 1..8 etc.; merge keeps local fields absent from payload; unknown field ignored; safe-zone names normalize via `SafeZoneRules.NormalizeNames` (save-local, never exported); per-map overrides with foreign map ids dropped; existing-save migration deep-copies global reusable objects into the save, preserves ids, does not modify global files, and does not re-sync on later loads. GREEN: implement. PRESERVE: existing save-load normalization tests (policy schema, safe-zone names) still pass; no Scribe key renamed. Manual in-game check: old save loads with local copy and seeded defaults, new save behavior per §5.4. |
| **T5** | Per-save store resolution + runtime switch (resolution layer, no UI). | `Source/Config/EquipmentSetStore.cs`, `SchedulePresetStore.cs`, `WorkFocusPresetStore.cs`, `WorkPresetStore.cs` gain a save-scoped read/write path (or new `SaveConfigStore` facade) used by all callers (`EquipmentPlanBuilder`, `EquipmentExecutionService`, `EquipmentAutonomyService`, `EquipmentPreWorkService`, `ScheduleAdapter`, `Dialog_*Preset`); `WorkTypeConfig.EquipmentSetId` resolved through the per-save `workType → setId` map when sets are per-save; cache invalidation on `LoadedGame`/`StartedNewGame`. | RED: resolution prefers save copy over global template when both exist; falls back to global per O4(a) only until promoted; delete clears pawn/WorkType references consistently; `Version` bumps on save/delete; no static cache leak across game contexts (test through a pure seam/facade). GREEN: implement. PRESERVE: every existing equipment-set/schedule/focus/work preset store test (round-trip, `.bak` recovery, schema rejection, `LoadAll` ignoring `.bak`) still passes unchanged; differential check on store file layout (`Config/OrderedWork/**` global files unchanged by default). |
| **T6** | Snapshot export/import apply path (Core planner + RimWorld adapter), backups, cache invalidation, no UI yet. First milestone = equipment set snapshots (schema 3). | `Source/Services/ConfigSnapshotService.cs` (export equipment set snapshot + later selected save objects; read/validate payload; build `SnapshotPlan`; apply to per-save container after confirmation flag; write pre-import backup under `Config/OrderedWork/backups/`; bump revisions + invalidate caches); `WorkConfigPaths.ExportsDirectory` helper. | RED (pure): export→import produces expected new local set with fresh Guid (S3 fixture with unknown defNames preserved); Replace-content keeps target name/id and updates content/in-use resolution only; without confirm flag replace makes no mutation; backup path recorded; apply is all-or-nothing (invalid payload leaves container byte-identical); apply never touches pawn orders/anchors/zones (`PawnWorkOrder` fields unchanged); safe zones never appear in payload. GREEN: implement. PRESERVE: existing profile/save-config file paths and `AtomicJsonRecordStore` semantics untouched. Manual: export from save A, import into save B, save, reload, verify own copies. |
| **T7** | Save/Load panel integration (L3 #6) + localization: `Dialog_EquipmentSetName` gets `Save`, `Export`, `Save & Export`; `Dialog_EquipmentSetLoad` gets `Import` (source picked from refreshed export list, adds new local element) and `Import & Replace` (target row selected first, then source; content only, target name/id preserved); confirmation + validation preview + list refresh. | `Source/UI/Dialogs/Dialog_EquipmentSetName.cs`, `Dialog_EquipmentSetLoad.cs` (+ small partial/source-picker dialog if needed), optional row actions later for `Dialog_WorkPreset`/`Dialog_SchedulePreset`/`Dialog_FocusPreset`; keys in `Languages/{English,Spanish,SpanishLatin}/Keyed/OrderedWork.Config.xml`. | RED (structural/localization): keys present and parity for every new string (Save/Export/Save & Export/Import/Import & Replace, warnings, confirmation); wiring tests in the style of existing UI-wiring tests (three buttons in name dialog; import/replace actions in load dialog; Replace requires target selected first; modal confirmation used for Replace); no raw strings. GREEN: implement UI. Manual UI check per `change-safety`: default/min size, scroll owners, hover/click contracts, destructive confirm blocks background, missing-def warnings displayed. |
| **T8** | Global template profile import/export (O2 path) + Mod settings labeling. | `Source/Mod/OrderedWorkMod.SettingsTabs.cs` / `ProfilesPanel.cs` (template import writes `profiles/<new>.json`, export uses same envelope `kind: workTypeProfile`), `WorkConfigPaths.ExportsDirectory`; restart prompt copy. | RED: import creates a new profile file and never overwrites an existing profile unless Replace selected; exported profile passes `WorkConfigProfileService.Normalize` round-trip; future schema rejected. GREEN: implement. PRESERVE: existing profile save/fallback/pending-promote tests unchanged. Manual: import template, restart, verify defs. |
| **T9** | Global library UI (optional; global library already kept per O4 answered by L3 #4) — browse global `EquipmentSets`/`schedules`/`focus`/`WorkPresets` as import sources and "copy this local object to global library". | Panel/dialog in Mod settings + per-save dialog source toggle; reuse T6 apply path. | RED: library listing excludes `.bak` (existing `LoadAll` behavior), copy-to-library writes global record only after explicit confirmation, copy-to-save from library uses Copy policy and never live-links. GREEN: implement. PRESERVE: global store tests unchanged. |
| **T10** | Docs, status and closeout. | `docs/reference/save-and-config.md`, `docs/reference/mod-settings.md`, `docs/reference/work-control.md`, `docs/how-to/*` for export/import, `STATUS.md`, `CHECKLIST.md`, `CHANGELOG.md`, test counts, this task's status + log. | RED: documentation link checks (`docs/` links still resolve), test count sync. GREEN: update docs. Manual in-game runtime validation list appended to the task log. |

### Risks / high-risk notes

- **Irreversible data**: Replace-content overwrites the content of a selected save-local object (name/id preserved); save-scoped records have no per-object file backup. Mitigations: Import adds a new element (non-destructive), modal confirmation names the target object, pre-import backup file in `Config/OrderedWork/backups/`, "export current first" pre-check, and keep a save copy note.
- **Shared references**: Equipment set ids are referenced by pawn role lists and by `WorkTypeConfig.EquipmentSetId`; schedule ids by `PawnWorkOrder.schedulePresetId`. Per-save sets require moving the WorkType→set link into the save (T5), and any import must leave dangling local references resolvable and non-fatal. Do not remap group Guids or defNames.
- **Save corruption / Scribe compatibility**: additive fields only, never rename Scribe keys; normalize null/out-of-range on `LoadingVars`; no re-reading global files during save load; all `Scribe` collections must be initialized when null. Keep `PawnWorkOrder` at policy schema 10 unless pawn-scoped data must change.
- **DefDatabase mutation boundary**: `OrderedWorkStartup` applies the structural profile at startup and `DynamicWorkTypeFactory` adds `WorkTypeDef`/`PawnColumnDef` plus edits race/trait lists. Applying a different structural profile on save load is unsafe; hence T8 keeps the profile template-only/restart-backed. Do not add per-save def injection.
- **Cross-save leaks**: static caches (`EquipmentSetStore` 250-tick cache + `Version`, `WorkConfigStore` cache, `EquipmentCatalogBuilder` snapshots) must be invalidated or made save-keyed. `EquipmentSetStore.LoadCached` must never serve a previous save's sets after `LoadedGame`/`StartedNewGame`.
- **Missing defs/mods on import**: never silently delete unknown defNames or givers; report them in the preview/result (consistent with the profile's "missing mods reported, not deleted" rule). Equipment/image resolvers must tolerate missing defs during display.
- **No per-frame work / disk reads**: all snapshot IO happens only in user actions (dialog open/export/import); tick paths never read `exports/` or global store files.
- **Scope confusion (global vs save)**: Mod settings is reachable in-game and could be mistaken for a save-scoped edit. Label global surfaces ("global — applies to every save") and keep per-save export/import inside the equipment Save/Load dialogs (§5.2), not in Mod settings.
- **Localization**: new keys in three languages, parity verified by `scripts/verify-localization.ps1`; no raw strings in new dialogs.
- **Open decisions block implementation**: remaining planning items in §5.4 (O1 rule fields, O3 tuning confirm, new-save copy vs empty, export-without-save semantics, import name collision policy, exports folder/file-picker, profile-global confirm, config-from-other-players as separate task, runtime validation plan) should be resolved before coding the affected phase to avoid a second schema change. O2/O4/O5/O6 were answered by L3. Nothing in this document implements code or touches stores.

---

## 5. User decisions (L3) and refined design

### 5.1 Decisions recorded from L3 (with interpretations and evidence)

1. **First export/import scope = Equipment Sets (UI "tags"/layers), schema 3, as `.owcfg.json` snapshots** (existing §3.1 design). Actions: **Export**, **Import** (adds a new local tag; collision/name behavior still to define, §5.4), and **Replace existing content** (keeps target name and id/in-use references, replaces only content; useful to update an in-use tag). Safe-zone export option is removed: safe zones and zones stay strictly save-local, non-exportable (L3 #5). O5 export design removed from §2.1 row 8, §3.1, §3.2, §3.3.
2. **Missing-mod / new-object tolerance (new S3, cross-cutting prerequisite to tag import/export).** If a mod is absent, its equipment/object def entries remain as text and do not interfere; they cannot be chosen again in Addable; they can still be reordered in the local/global Added lists; when the mod returns, they resolve and become valid for decisions/execution. Applied to imported/stored tags and round-trip: preserve unknown defNames on load/import/export, never strip them; hide unknown defs from Addable selection only; keep rows/cells reorderable and stable; normalize/validate without deleting unknown entries; execution/resolution skips unknown until resolved. Planned audit (read-only; no code changed here): `EquipmentSet` serialization/normalization (`Source/OrderedWork.Core/EquipmentSetJsonStore.cs`, `EquipmentSet.Normalize`), `EquipmentCatalogBuilder` snapshots, Added local/global panels (`Dialog_EquipmentEditor.Added.cs`, `Added.Local*.cs`, `Added.Global.cs`), Available/Addable panel (`Dialog_EquipmentEditor.Available.cs` — candidates already come from `catalog.Footprints` resolved with `DefDatabase<ThingDef>.GetNamedSilentFail`), equipment plan/execution resolvers, and existing tests in `Tests/OrderedWork.Tests/Program.cs`; acceptance tests are listed under §4 T2b.
3. **Global scope confirmed (L3 #2):** Mod Config and very global actions remain global/unchanged; structural Work Config/profile stays global/startup template terrain (O2 answered). The closest existing global analog is copying/pasting configuration from other players — a separate future global import feature, distinct from per-save tag export/import.
4. **Global library (L3 #4, O4 answered):** keep the current global folders/library as-is; existing saves get a local copy (copy migration; §3.9). Still open: new-save default (copy vs empty) and copy-migration details (§5.4).
5. **Safe zones (L3 #5, O5 answered):** safe zones are totally local together with zones; non-exportable, no export option.
6. **Save/Load integration (L3 #6, O6 answered):** an explicit action inside the equipment Save and Load panels. Save dialog offers 3 buttons (`Save`, `Export`, `Save & Export`); Load menu offers `Import` and `Import & Replace` — the first saves a new element chosen from the refreshed export list; the second requires first selecting a target element whose content will be replaced. Real code cases evaluated in §5.2.
7. **O3 — global recommendation tuning explanation (still to confirm):** the global "recommendation tuning" fields in `OrderedWorkSettings` are `recommendationPins`, `passionWeights`, `prioritizeLowSkillPassion`, and `skillFilterLevel`/`skillFilterPassion`/`skillFilterExpertise`/`skillFilterMods`. They are user tooling/scoring preferences used to generate work recommendations (pinned work types, passion weights, low-skill-passion prioritization, and recommendation skill filters) — not colony gameplay rules, and they have no persisted cross-references. Proposed scope: global-only (never exported with per-save tags). Still to confirm with the user.

### 5.2 Save/Load panel integration — concrete proposal from real code cases

**Inspected code (read-only):**
- `Source/UI/Dialogs/Dialog_EquipmentSetName.cs` — name-only prompt used for New and Save As; buttons Cancel + Save; `isUnique` name check; validation error for duplicate names (`OrderedWork.Equipment.Editor.NameExists`).
- `Source/UI/Dialogs/Dialog_EquipmentSetLoad.cs` — load manager: Load/Delete per row, delete confirm bar, New name field + New button at the bottom; reloads `EquipmentSetStore.LoadAll()` on open and after delete; invokes `onLoad(EquipmentSet)` / `onDeleted(string id)`.
- `Source/UI/Dialogs/Dialog_EquipmentSetPicker.cs` — searchable assign-only picker from pawn tabs (Assign / Activate + optional New set); no management actions.
- `Source/UI/Dialogs/Dialog_EquipmentEditor.cs` — header flow (`DrawHeader`) with set name (opens `OpenLoad`), `New set...` (`OpenNewSet`), `Save` (`SaveSet`), `Save As...` (`OpenSaveAs`); `dirty` guard before Load via `PromptUnsaved`; `SaveSet` calls `set.Normalize()` + `EquipmentSetStore.Save(set)`.

**Save panel (`Dialog_EquipmentSetName`) — 3 buttons:**
- `Save`: current behavior (persist the named set via the existing `onAccept` path and uniqueness check).
- `Export`: export a snapshot of the **current in-memory editor content** (normalized copy) under the entered name as `.owcfg.json` without writing to the local store; analyze whether Export should also require a unique name — proposal: Export alone does not persist, so uniqueness is only required for `Save`/`Save & Export`; export filename de-duplication handles repeated exports. Recommendation: Export snapshots current editor content transiently (so unsaved edits can be exported), never saves implicitly.
- `Save & Export`: run the existing save path (including `isUnique`), and only if the save succeeds, export the saved object snapshot.
- Note: New creates an empty set, so `Export`/`Save & Export` there would export an empty/minimal snapshot; allowed but low value — can stay enabled for consistency or be disabled for untouched new sets (minor open detail).

**Load panel (`Dialog_EquipmentSetLoad`) — `Import` and `Import & Replace`:**
- `Import`: opens a source list of exported `.owcfg.json` snapshots (list refreshed when opened and after export/import), validates/previews (missing/unknown def warnings per S3), then adds a **new local element** (fresh Guid, name from snapshot; collision policy open: unique suffix via `EquipmentSetNaming.UniqueName` vs prompt). Save it via the same store path, refresh the list, and let the editor receive it through `onLoad` if the user picks it (or keep selection and require Load).
- `Import & Replace`: requires selecting the **target row first** (existing local set to preserve name and id/in-use references), then choosing the imported source; preview shows content diff/validation; destructive modal confirmation naming the target; apply content-only replacement (name, id preserved), refresh the list, and notify the editor if the replaced set is currently open (reload its content).
- `Dialog_EquipmentSetPicker` stays assign-only; imported local sets appear there as ordinary sets. Editor header stays as-is (`Save`/`Save As...`); the requested export lives inside the Save name dialog per L3 #6 (an extra editor-header Export button is not required; can be evaluated at T7).

**Transport / exports list (proposed, details open):**
- Proposed folder: `WorkConfigPaths.RootDirectory` is `GenFilePaths.ConfigFolderPath/OrderedWork`; add `ExportsDirectory = Path.Combine(RootDirectory, "exports")` in `Source/Config/WorkConfigPaths.cs`.
- Extension/filename: `.owcfg.json`, existing pattern `<kind>-<objectName>-<yyyyMMddHHmmss>.owcfg.json`, reusing filename sanitization.
- Refresh mechanism: source list built on dialog open and after each export/import; no per-frame work or disk reads on tick paths. Missing/unknown defs shown as warnings in preview/result. Keep open: final folder path/naming and whether an OS file picker is needed instead of/alongside the in-folder list.

### 5.3 Reconciliation / errata (supersedes L2-era proposal text)

- O2, O4, O5, O6 are now answered (see §2.3 and §5.1); O1 remains open; O3 still to confirm.
- Safe-zone export was removed everywhere in the proposed design (§2.1 row 8, §3.1 payload kinds, §3.2 normalizers, §3.3 collision table): safe zones stay local with zones.
- First milestone narrowed to equipment sets/tags only (schema 3, `.owcfg.json`), rather than a multi-kind bundle.
- §3.9 existing-save migration changed from lazy promotion (O4(a)) to **copy migration** (local copy of current global library in existing saves; global library unchanged).
- §3.7 placement changed from a new `Dialog_ConfigImportExport` in `MainTabWindow_WorkControl` to the equipment Save/Load panels (§5.2); the separate dialog is only a possible future entry for later kinds.
- §1 research audit, L1/L2/L3 log entries, and all prior status/evidence lines are preserved unchanged.

### 5.4 Remaining planning questions

- **O1 gameplay rule block membership (unanswered):** which §2.1 row 18 ModSettings fields become per-save? Options: (a) all row 18 fields in the per-save rule block with global defaults (as proposed); (b) minimal runtime set (`equipmentEnabled`, `equipmentPrimaryMode`, `huntingWeaponMode`, equipment search fields, focus/zone gates and safe-zone weights, `lockManualPrimary`) leaving `keepDestroyedPawnOrders`/`allowEmptyOrigin` global. Recommendation: (a) for consistency, or (b) if the user prefers smaller churn.
- **O3 recommendation tuning confirm:** global-only (proposed; explained in §5.1) vs exportable preference snapshot. Recommendation: global-only.
- **New saves: copy of global library vs empty vs chosen template:** L3 #4 covered existing saves only. Options: (a) new saves start with a local copy of the current global library (parity with existing saves/migration); (b) new saves start empty and rely on explicit Import; (c) prompt/template choice at game start. Recommendation: (a) for least behavior surprise.
- **Milestone timing/scope:** first milestone = equipment tags export/import only (as L3 #1 says) vs all reusable stores (schedules/focus/work presets/rule block) at once. Recommendation: tags only first; other stores later phases as in §4.
- **Export without Save content semantics:** (a) Export snapshots current in-memory editor content transiently, no store write (recommended); (b) Export only exports the last saved state (requires Save or Save & Export).
- **Import name collision policy for `Import`:** (a) automatic unique suffix via `EquipmentSetNaming.UniqueName` (recommended, non-blocking, shown in preview); (b) prompt for a name on collision; (c) skip. `Replace` already preserves target name and id per L3 #1.
- **Exports transport/folder:** confirm `Config/OrderedWork/exports` folder, `.owcfg.json` filename pattern, and in-dialog refreshed list; alternatives: OS file picker, custom folder setting, clipboard text. Recommendation: folder + refreshed list (matches existing `WorkConfigPaths` layout).
- **Structural profile stays global (confirm):** implied by L3 #2; confirm explicitly before T8 template import/export.
- **Config-from-other-players import:** separate future global task (mirrors user's "pegar configuracion de otro jugadores" analog) vs part of this task. Recommendation: separate task.
- **Runtime validation/approval after implementation:** needs an in-game manual checklist (export, import new tag, replace in-use tag, missing-mod tag text/reorder/resolve, dialog refresh, confirmation blocking) — to be appended to the log at T10.
