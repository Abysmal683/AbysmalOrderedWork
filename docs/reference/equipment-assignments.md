---
title: Equipment assignments — reference
owner: TBD
sources:
  - Source/Services/Equipment*.cs
verified: 2ab492e
status: current
---

# Equipment assignments — reference

Last reviewed: **2026-12-25** (Round 52: post-work restore and session-end inventory trim implemented; policy schema 10; suite 289; Round 53: clothing lifecycle simplification T1–T5 — local replace/drop cleanup, vanilla-drop post-work restore, generic container extraction; suite 299; equipment workflow refinement L1–L6 — split log scopes, one plan per tick cycle with pending-as-worn, `WorkDestination` reference, anchors as WorkType search + fast local release station, vanilla `JobDefOf.Wear` from outfit stands/apparel sources with explicit-only swap, 3-state `equipmentPrimaryMode`, pending container take and container-cell route for vanilla Wear; L1 follow-up log quiet cure (lifecycle actionable only, PreWork/PostWork/Autonomy diagnostics in Verbose, restore summary gated, throttled summaries); suite 314; B2 hunting 3-state policy (`huntingWeaponMode`, special-weapon exclusion/range selection, pre-work cancel/backoff/fallback, forced hunts); suite 322; B3 Zones button relocation (Work Control top bar and Equipment details action removed; Schedule Zone module switch row hosts the horizontal Zones button with `ZoneManagerMetrics.DetailsZoneRowWidths` and top-bar `TopBarZoneToggleLayout`); B4 anchors success audit/refinements (route-corridor search union, worn/pending no-downgrade comparison fix, recorded objective anchor release, direct next-WorkType cycle tests); suite 327; measures-aesthetics quality colors add quality-tinted covered cells in the pawn Equipment workspace (reserved yellow, empty default, no green) with updated `CellsLegendWorn` copy; suite 367; missing-mod/new-object tolerance T2b makes unknown defNames survive normalization/load/save round-trip including the hand-group mark, keeps unresolved defs out of Addable/Available while text rows stay reorderable, and skips them in planning/execution until resolved; suite 380; per-save equipment T5 makes in-game equipment sets and the WorkType→set assignment map authoritative from the save container while keeping the global library behind explicit library methods; suite 405; T6 backend adds tag export/import/replace between the save-local container and the fixed global library with shared name validation, strict validation, conflict/global replace semantics, pre-import backups and local cache/revision invalidation (no UI yet; suite 419); clipboard-scheduler-equipment T2 adds session-only Equipment sets clipboard beside the `Sets` title with pure capture/filter/replace rules and replacement of only Mandatory/Emergency/Principal role lists; suite 518; emergency equipment intent API adds effective Emergency = draft OR external per-source intent, plan/tag/hash/lifecycle wiring and suite 524).


Persistence split:

```text
PawnWorkOrder
  mandatoryEquipmentSetIds
  emergencyEquipmentSetIds
  principalEquipmentSetIds
  equipmentOverrides
  pendingWorkRestore (work type, session map id, session identity, anchor, origin, grace)

AbysmalOrderedWorkGameComponent.saveEquipmentConfig
  equipmentSets[]
  workTypeEquipmentSetMap[] (WorkTypeDefName -> EquipmentSetId)
```

## Tag export/import backend (T6)

Equipment tags can be exported to the fixed global library
(`Config/AbysmalOrderedWork/EquipmentSets`), imported as fresh save-local copies with a readable
unique name, or have an imported global source replace an existing local target's
content while preserving target name/id and all WorkType/pawn links. Invalid or
unreadable files abort with structured errors and no changes; imports/replaces write a
pre-import backup under `Config/AbysmalOrderedWork/backups/` first. This is backend only;
Save/Load dialog wiring is T7. See `save-and-config.md`.

## WorkType → set map (T5)

During a loaded game `WorkTypeConfig.EquipmentSetId` is only the global-profile
migration source; resolution and edits use the save-local
`AbysmalOrderedWorkGameComponent.saveEquipmentConfig.workTypeEquipmentSetMap`
(`WorkTypeDefName -> EquipmentSetId`). Planning, execution, autonomy, pre-work,
inventory cleanup, the WorkType palette, the pawn Equipment tab and in-game
assignment edit/delete read or write this map through `EquipmentSetStore`.
Assignment edits persist with the save and never rewrite the global profile JSON;
deleting a local set clears matching map links and pawn role-list ids. Unknown or
missing set ids stay as text and resolve as no set without throwing. Outside a
loaded game the existing global profile/library behavior remains for menu/tests.

## Pawn sets

- Mandatory, Emergency and Principal are ordered lists of set ids.
- Duplicate and empty ids are removed during normalization.
- WorkType owns one `EquipmentSetId` in the save-local WorkType→set map during play (migrated once from the global profile).
- The Equipment tab's `Sets` title row has a session-only `Clipboard` button opening a FloatMenu with `Copy sets` and `Replace sets`. Copy snapshots the pawn's Mandatory, Emergency and Principal id lists in order (normalized, resolved against the current local set list); Replace overwrites those three lists on the currently open pawn, clearing a role when the copied role list is empty. Missing or dangling local set ids are skipped in order and counted in the localized copy/replace feedback. The clipboard never changes the global WorkType→set map, set definitions or local library content, WorkType rows, equipment or inventory overrides, or other pawns, and it is not scribed or held in static Pawn/Thing fields.
- Pawn assignment does not edit the saved set.
- The **assignment role is authoritative** when the plan is built. A set saved
  as Default but assigned to Mandatory resolves as Mandatory; a set assigned to
  Emergency resolves as Emergency while the pawn is drafted OR has external
  Emergency intent through `EquipmentEmergencyApi` (effective Emergency =
  draft OR intent; otherwise the Emergency tag is Paused). WorkType already
  used this rule. External intent is runtime/session-only per-source reference
  state (not scribed, reset on lifecycle/cleanup) and is combined with vanilla
  draft so behavior is unchanged when no intent is set. See
  [equipment-intent-api.md](equipment-intent-api.md).
- The UI label for the stored `Principal` role is **Default**. The persisted
  role value and save schema are unchanged.

## Primary reserve switch

Each tag with a primary weapon may expose a per-tag switch:

```text
Reserve primary when a higher primary exists
```

When on and another tag wins the hand primary, this tag contributes one
inventory target for its primary/first entry. When off, it contributes no
reserve. Secondary alternatives never contribute a reserve. The default for
the switch is still open; the player must be able to see whether the tag is
reserving an item.

## Automatic primary control and Simple Sidearms

- `equipmentPrimaryMode` (Equipment tab → Equipment system → `Automatic primary/tool:
  Off / Secondary / Primary`, default `Secondary`) is the single 3-state
  setting for automatic primary/tool selection: `Off` (no automatic
  primary/tool selection or switching anywhere; explicit player actions still
  work), `Secondary` (enabled but subordinate: Simple Sidearms owns the primary
  choice when loaded, Abysmal Ordered Work acts normally when not loaded) and `Primary`
  (Abysmal Ordered Work prioritizes its own primary/tool choice even when Simple
  Sidearms is loaded, with a conflict warning).
- The pure rule `PrimaryControlRules.Resolve(mode, sidearmsLoaded)` resolves
  `Owner` (`Off`/`Sidearms`/`AbysmalOrderedWork`) plus `Conflict`, `Warning`, `Info`
  and `AllowAutomaticPrimary`. `EquipmentPrimaryPlanner` gates pre-work,
  autonomy, post-work restore and equipment plans through
  `ShouldPlanPrimary(explicitIntent)`; `Off` skips automatic planning but keeps
  explicit intent (`Equip now`, the `Equip` primary button, `EquipPrimaryNow`, a
  queued `Equip now` intent job and manual equips).
- With Simple Sidearms loaded in `Secondary`, the rule/lock patch yields the
  hand to Simple Sidearms; in `Primary`, neither the planner nor the lock patch
  yields and the General settings plus the Equipment gizmo tooltip show the
  warning that Simple Sidearms' own weapon/tool management should be disabled.
- `SimpleSidearmsCompat.IsLoaded` is a reflection-only check with no hard
  dependency; `HasExplicitWeaponIntent` and `IsSidearmCarrier` remain optional
  API V1 queries. Simple Sidearms' own tool/weapon mod setting is not reliably
  detectable via its API V1 or type reflection, so the status is based on the
  documented mode + loaded assumption (see
  `docs/reference/equipment-settings.md`).
- Legacy configs missing `equipmentPrimaryMode` migrate from the old pair:
  `equipmentAutoPrimary = false` → `Off`; `true + defer = true` → `Secondary`;
  `true + defer = false` → `Primary`. Old fields remain read-only compatibility
  and new configs write the mode.

## Hunting weapon policy

- `huntingWeaponMode` (Equipment tab → Equipment system segmented control `Hunting policy: Vanilla / Search ranged / Melee fallback`; `HuntingWeaponMode` enum `Vanilla = 0`, `SearchRanged = 1`, `MeleeFallback = 2`; default `SearchRanged`) replaces the old `allowMeleeUnarmedHunting` boolean. Legacy configs migrate read-only (`true` → `MeleeFallback`, `false`/absent → `SearchRanged`); saves write only `huntingWeaponMode` and unknown values normalize to `SearchRanged`.
- `HuntingWeaponRules` (pure `AbysmalOrderedWork.Core`) defines suitability metadata (`IsRanged`, `HasProjectile`, `EffectiveRange`, `Explosive`, `Throwable`, `Launcher`, `SingleUse`, `Reloadable`, `Conditional`) and excludes grenades/throwables, launchers, explosive, single-use and reloadable/conditional/effect weapons conservatively (S6). Selection ranks usable candidates by greatest effective range, then `WeaponComparer.Score`, then quality, then deterministic def name.
- `HuntingWeaponAdapter` reads def metadata only (verbs/projectiles/comps/tags/categories/verb classes; no `ThingMaker`, no `CompUniqueWeapon`). `EquipmentStockService.FindBestHuntingWeapon` searches inventory, worn primary (via `HasUsableRangedHuntingWeapon`), spawned ground/storage and player `ThingOwner` containers within the existing search origin/anchors/work destination and gates (ownership, forbidden, reachable, reservable, biocode, pending).
- `HuntingMeleePatch` has no effect in `Vanilla`, allows hunt start for `SearchRanged`/`MeleeFallback` when vanilla skips for lack of a usable ranged weapon (preserving shield/other vanilla skips), suppresses retry loops during SearchRanged backoff and respects forced hunts. `EquipmentPreWorkService` handles Hunting before the normal plan: equips the best valid ranged weapon + hunt as one plan cycle when found, continues normal when already armed, blocks/cancels `SearchRanged` with per-pawn 600-tick backoff when none exists, allows melee/unarmed hunting in `MeleeFallback` with a 300-tick negative-search throttle, and respects forced hunts. Logs are throttled in `Equipment`/`EquipmentVerbose`; suite 322.

## Tag status

The pawn set list shows a read-only status next to each assigned tag:

- **Complete** — every desired direct cell of the tag is worn with a matching
  piece, including primary, secondary or alternative choices.
- **Contributing** — at least one desired cell is worn with a matching piece,
  but not all of them.
- **Pending** — the piece is planned/expected, but the pawn has not put it on
  yet. The row is blue while pending.
- **Paused** — the function is not currently active (for example an Emergency
  tag outside draft and without external Emergency intent). The row is blue but
  labeled Paused, not Pending. A foreign plan selection from another tag does
  not create Pending.
- **Inactive** — no desired cell is worn and no matching piece is pending.

A tag is measured per desired direct apparel cell. A cell is satisfied only
when the pawn is actually wearing an item whose DefName is one of that cell's
alternatives (primary, secondary or alternative). An occupied cell with a
different Def does not satisfy it. No quality, durability or plan-selection
match is required. A cell claimed by a higher function is blocked; Pending and
Paused only appear while at least one desired cell is still open. Blocked/yellow
cells can leave a tag incomplete when no alternative avoids the block. The floor/view status is read from actual worn
apparel; the editor preview may still use the resolved plan because it has no
pawn. Blue remains editor-only for alternatives and is not an equip state; the
pending row uses blue as a status color.

### Shared tags

Two active tags may request the same Def for the same cell. The resolver keeps
one owner (EquipmentSelection.SetId). The other tag must not be marked
Inactive merely because it did not own the selection.

Proposed shared status:

`	ext
Owner complete   = selected item belongs to this tag
Shared complete  = selected item matches this tag's alternative for that cell
                 and all other desired cells are covered
Shared contrib.  = some desired cells match, but not all
Inactive         = no desired cell matches a selected Def
`

The higher-priority tag owns the item; lower tags may show Shared. This is a
status/attribution change, not a resolver-priority change. Removing a shared
tag must not remove an item owned by another tag.

## Overrides

`PawnEquipmentOverride` is absolute per pawn.

Kinds:

- `primary_equipment`: requires def.
- `inventoryGroup` (groupId + signed count delta) and `inventoryGroupAdd`/`inventoryGroupRemove`/`inventoryGroupOrder` (groupId + defName).

Legacy def-based `inventory` and persisted `forced_apparel` overrides are dropped on
normalize; forced apparel comes only from vanilla `OutfitForcedHandler`. Overrides are
normalized by kind + groupId + def; the last value wins.

## Pawn Equipment workspace

- The tab shows the actual pawn portrait, weight/carrying, active WorkType/set and worn/forced/plan counts as a compact header.
- The workspace is three columns: **Cells** over **Weapons & equipables** on the left; **Addable** over **Summary** in the middle; **Sets** full-height on the right.
- **Cells** is a read-only layer/body grid grouped with the editor's `OnSkin`/`Middle`/`Shell`/`Belt`/`Overhead`/`EyeCover`/`Other` tabs; the layer selector is a combo float. The worn item icon comes from `pawn.apparel.WornApparel`; covered cells use the worn piece's quality-tinted card background via `QualityUi.CardBackground(UiColors.Card, shown)` (default `UiColors.Card` when the piece has no quality, no green fill), cells reserved/blocked by a worn footprint without a worn piece stay yellow `UiColors.PreviewWarningFill`, empty cells keep `UiColors.Card`, and the layer legend `AbysmalOrderedWork.Equipment.CellsLegendWorn` names quality color, yellow, gray/default and `L` forced. Selection/hover/forced borders are unchanged. The tooltip names `Worn` and `Planned` when they differ. Click selects one cell, Shift/Ctrl toggles cells, and the selected cells filter Addable.
- **Weapons & equipables** shows the current primary weapon and inventory. Clicking the primary row filters Addable to available map primary weapons. The material picker lists every material in the game (not only map materials) and narrows the weapon list.
- **Addable** shows map apparel and primary weapons when nothing is selected. Cell selection filters apparel; primary selection filters weapons. It lists spawned copies plus items held by player buildings that own inventory (outfit stands, shelves/storage, bookcases; the vanilla `Map.haulDestinationManager.AllHaulSourcesListForReading` list read through `IThingHolder.GetDirectlyHeldThings()`), skipping forbidden or unreachable copies; held items are reached and reserved through their container building. Source classification is unified through `EquipmentStockService.ClassifySource` (`EquipmentContainerRules.Classify`): spawned = ground, pawn carriers = inventory, building-held = outfit stand / apparel source / generic container. Clicking queues the vanilla-consistent job for that exact copy: vanilla `JobDefOf.Wear` for apparel in any `IApparelSource` building (same shape as the outfit stand's own Wear float menu; reserves the parent holder, walks to `InteractionCell`, removes through `IApparelSource.RemoveApparel`, replaced apparel drops on the ground and never swaps onto the stand), take-then-inventory-wear for generic `ThingOwner` containers, vanilla `JobDefOf.Equip` for weapons from a `Building_OutfitStand` (take-then-equip from other containers), and Take for inventory (container take job when the stack is held by a building). A queued container take (`AbysmalOrderedWork_TakeFromContainer`) is reported by `EquipmentDressTracker.PendingInventory`, so the pawn Inventory view shows it as incoming and Addable does not offer it twice. Blocked candidates are warning-colored and non-interactive.
- **Mannequin/outfit-stand swap behavior (vanilla-verified):** `Building_OutfitStand` implements `IApparelSource`/`IThingHolder`/`IHaulSource` (not `ISlotGroupParent`). Vanilla only swaps worn clothing or a held weapon with the stand through the explicit `JobDriver_UseOutfitStand` (`Swap outfit` float menu or gizmo); individual Wear/Equip float menu actions and `JobGiver_OptimizeApparel` issue `JobDefOf.Wear`/`JobDefOf.Equip` and never swap old gear onto the stand. Abysmal Ordered Work matches that: automatic and direct wear/equip never swap (replaced apparel drops, old primary drops via `MakeRoomFor`); the pure `OutfitStandSwapRules` test pins the explicit-only swap behavior.
- **Summary** renders the currently worn apparel's equipped offsets and special comp features only. It does not use the plan, weight or body-group coverage; Cells owns body coverage.
- Set role lists show assigned sets only with zebra rows and read/handle tooltips. `+` opens a searchable set picker (click selects, double-click or `Assign` assigns, `New set` creates; Up/Down move, Enter confirms, Esc closes); drag reorders; right-click removes. `Job` appears only when the active WorkType has a global set. `Equip now` builds the plan from every assigned role, not the selected set.
- The metadata detail panel and the separate worn-apparel list were removed from this tab; the editor keeps the metadata panel.

## Post-work restore

- One plan per cycle (L2): `EquipmentDressTracker` is the single truth for
  pending equipment jobs (tracked or untracked `Wear`, `Equip`, `TakeInventory`,
  `TakeFromContainer`, `EquipmentIntent`, clean and wear defs). Pre-work and
  autonomy never build a second plan while any plan job is current or queued;
  the work job waits behind them and the queued work job is marked covered so
  it does not plan twice when it starts from the queue. Every job list
  registers in the tracker before the first job is started or queued.
- Pending-as-worn (L2): a pending wear/equip target owns its slot, so the
  apparel planner compares it with the worn priority/def/quality rules and
  never queues another piece for that slot (inventory, ground, containers,
  outfit stands); pending equip targets own the hand slot; pending takes count
  as carried and pending targets are excluded from stock searches.
- No-op churn (L2): the last no-op plan signature (`WorkType` + equipment state
  hash of worn apparel, primary and equippable inventory) is remembered per pawn
  with a 600-tick backoff; repeated pre-work/autonomy for the same signature
  skips planning and logs a summary only when the signature changes. A new
  cycle starts on a different WorkType, a changed equipment state, an explicit
  manual action or when the backoff elapsed; same WorkType keeps its setup.
- `PawnWorkOrder.pendingWorkRestore` is additive and normalized; invalid/blank
  sessions clear to an empty record. The policy schema is 10.
- Work end records the ended WorkType, map id, per-session identity, nearest
  compatible anchor (destination-aware via the pure `WorkDestinationRules` /
  `EquipmentSearchOrigin.WorkCenterFor`), origin cell and 300-tick grace
  deadline. Doctor/patient jobs use the patient/bed destination instead of the
  doctor cell. Building/thing destinations use safe cell helpers that skip
  frames/blueprints and unspawned/map-less targets (falling back to the building
  position) and catch vanilla `InteractionCell` failures; destination/anchor
  resolution failure degrades to the pawn position/null anchor instead of
  throwing from `NoteWorkEnded`. The `EndCurrentJob` prefix records it before
  the next queued job can start.
- Pre-work cancels the pending restore on the next work job: the same WorkType
  keeps the work setup; a different WorkType lets its pre-work plan replace it.
- The autonomy pass restores the normal plan (WorkType tag excluded) after the
  grace in a safe idle state. It never mutates while sleeping, downed, drafted,
  in a mental state, during a short need job or with equipment jobs pending;
  eating resets the grace. Map changes or a missing recorded anchor discard the
  session.
- The post-work cleanup keeps required/forced/mandatory/emergency/default/
  next-WorkType items, drops work-only items and other leftovers locally at a
  nearby compatible anchor station (optional station drop cell near its
  `InteractionCell`) or at the pawn cell (replace + drop, vanilla-style, no
  storage destination routing), trims surplus of required stacks to target with
  `SurplusToRelease`, and never deletes an item. Anchor WorkType filters apply
  to release; PUAH uses the existing `PickUpAndHaulCompat` seam with mark/handoff
  only; replaced apparel is dropped normally (`storeReplaced: false`) so it
  remains a normal haulable. B4 passes the recorded session anchor position as
  `releaseDestination` to `InventoryCleanupService.BuildJobs`, so post-work
  restore releases surplus at the compatible anchor near the work objective
  when it exists and otherwise falls back to normal local/pawn drop; the
  objective-cell-only deposit fallback is deliberately discarded and not
  implemented.

## Anchors success criteria (S5 / B4)

Verified success behavior and its implementation mapping:

- **Search union around a pending WorkType**: `EquipmentJobPlanner.BuildDressJobs`
  resolves the active WorkType anchors with `DressingAnchorService.FindBest`
  around the work destination (`EquipmentSearchOrigin.WorkCenterFor` from the
  pure `WorkDestinationRules`), then builds the shared search area with
  `EquipmentSearchOrigin.FromAnchors`: pawn center + work objective + each
  candidate anchor center with its own radius. B4 also unions the route
  corridor between pawn and objective (`DressingAnchorService.RouteNodes` +
  pure `AnchorStationRules.RouteCorridorCells`, radius 1) into the same area.
  Apparel, primary and inventory searches all consume that origin while pawn
  inventory is read unconditionally (`EquipmentStockService.FindInventory*`,
  `EquipmentPlanBuilder.PopulateInventoryAvailability`).
- **No downgrade of better worn/carried/pending gear**: `EquipmentApparelPlanner`
  compares the candidate against worn apparel through
  `EquipmentPendingWearRules.WornBlocksCandidate` (tag/set priority first, then
  same-Def armor/comfort/quality replacement via `ShouldReplaceApparel`) and
  against pending wear/equip targets through
  `EquipmentPendingWearRules.PendingBlocksCandidate`. The B4 fix makes a worse
  pending target stop blocking a better candidate (previously
  `PendingBlocksSelection` ignored `PendingMatchesOrBeats` and always blocked);
  primary comparisons use `WeaponComparer.IsBetter` / tool score and never
  replace a better same-Def primary or tool, and inventory keeps every active
  alternative while `TrimExcessInventory`/`TryScheduleUpgrade` release only
  surplus/worst-priority copies without dropping below target.
- **Work-end release station**: `EquipmentPreWorkService.NoteWorkEnded` records
  the ended WorkType and the nearest compatible anchor around the work objective
  (falling back to pawn position). `RestoreAfterWork` restores the normal plan
  without the ended WorkType tag, then B4 routes cleanup to the recorded anchor
  near the objective; otherwise cleanup uses the normal local/pawn drop. No
  objective-cell deposit fallback is attempted. Vanilla replaced clothes still
  drop (`storeReplaced: false`); PUAH marking/handoff stays optional.
- **Direct next-WorkType cycle / no pending WorkType**: with no active/queued
  work the autonomy/restore path builds the normal plan with no WorkType tag;
  when a different WorkType is already queued, `CancelPendingRestoreOnWork`
  returns `CancelReplace`, `IsDifferentWorkSession` marks the transition and
  pre-work builds the next WorkType plan directly (`NeedsInventoryReleaseBeforeWork`),
  preserving next-WorkType required defs via `NextWorkTypeRequiredDefs` and
  starting a fresh `EquipmentCycleRules` cycle without an intermediate normal
  restore. Same-WorkType queued work keeps its setup (`CancelKeepSetup`).
- **Verification**: pure tests cover route corridor cells, anchor release
  eligibility/fallback (no objective fallback), worn/pending no-downgrade
  comparisons, direct WorkType cycle rules, Details switch+Zones row metrics and
  top-bar zone-column toggle layout (`TestAnchorRouteCorridorAndRelease`,
  `TestEquipmentWornAndPendingNoDowngrade`, `TestDirectNextWorkTypeCycleRules`,
  `TestDetailsZoneRowLayout`, `TestWorkControlTopBarZoneToggleLayout`); suite 327.
  Runtime check in-game: assign work near anchors/route stocks, verify a pawn
  keeps a better worn piece and upgrades a worse pending one, leaves surplus at
  the objective anchor or local pawn drop, and dresses directly for a queued
  different WorkType.

## Missing mods and unknown defs

- Equipment set cells, cell alternatives, inventory group alternatives and execution order keep stored defNames verbatim when their ThingDef is absent; `EquipmentSet.Normalize` and JSON load/save never filter by `DefDatabase`, and the hand-group `EquipInHand` mark is preserved through the pure `EquipmentInventoryRules.IsDefResolved` seam (RimWorld registers `EquipmentDefRules.HasThingDef`) instead of treating an unresolved def as non-equippable.
- Unresolved defs are excluded from Addable/Available candidate lists (editor catalog footprints, inventory/weapon candidates and pawn required-group candidates only enumerate resolved defs) and cannot be chosen again while absent; they still render as text rows (label fallback to the stored defName, icon lookup through `GetNamedSilentFail`) and stay reorderable by defName in editor Added Local/Global and pawn Required local/global lists.
- Resolver/planning/execution skip unresolved entries without breaking other entries (known alternatives still resolve; unresolved inventory groups stay visible with text fallback and keep stored definitions), use `GetNamedSilentFail` stock lookups, and resolve the stored def at its priority when the mod returns. Import/export/validation must preserve unknown defNames (T2b prerequisite for snapshot import/export); suite 380.

## Save behavior

- Fields are additive to `PawnWorkOrder`; old saves load with empty lists and an
  empty pending-restore record (no legacy migration).
- Equipment sets accept only the current schema (3); older set files are rejected and
  legacy `ClothingPresets` are not read.
- The pawn Equipment tab manages Mandatory/Emergency/Principal and overrides. The WorkType palette manages the save-local WorkType→set map during play (global `WorkTypeConfig.EquipmentSetId` only outside a loaded game).

## WorkType palette

Right-click a drawn WorkType chip in the palette:

- `Assign equipment set...` appears when there is no assignment; `Reassign equipment set...` appears when one exists.
- `Unassign equipment set` appears only when a set is assigned.
- `Create equipment set...` creates a WorkType set, assigns it, and opens the editor.
- The same apparel may appear in different sets. Only duplicate alternatives inside one cell/set are rejected.
- Inventory cards show icon, count and quantity buttons; local inventory rows keep the name.
- `Open editor` is always available; it opens the assigned set, or the general editor when there is none.
- A WorkType with an assigned set shows a clothing icon on its palette chip and drag card; the palette tooltip adds `Equipment: <set name>`. The icon is read-only (`Apparel_Duster` icon, with Tribal/Pants fallback).

A WorkType owns one set in the save-local map during play. Deleting a save-local equipment set clears its WorkType map links and pawn role-list references; outside a loaded game the global delete still clears matching `WorkTypeConfig.EquipmentSetId` links.

Related: `../explanation/clothing-equipment-design.md`, `../how-to/edit-equipment-sets.md`, `../how-to/use-work-control.md`.

## Inventory module

- Starts with a `+` card.
- Clicking `+` puts `Available` in inventory mode with search.
- Items use square cards in a responsive flow grid: many columns when wide, one column when narrow.
- Each inventory card shows icon, top-right count and `+`/`-` controls; the name is tooltip-only.
- Quantity modifiers: normal x1, Shift x10, Ctrl x100, Ctrl+Shift x1000.
- Local inventory rows keep the item name, count and quantity controls.
- The inventory grid reserves the vertical scrollbar gutter while calculating columns.
- The inventory module gets a green frame while selected.
- Weapon metadata opens the vanilla InfoCard when no Thing instance exists.
- Inventory accepts any haulable non-corpse item, including reserve weapons.
- Inventory cards render in `ExecutionOrder`; dragging a card or a `Local` row shows a ghost preview and commits the same execution-entry move on drop. A plain card click selects the group and opens `Local`; clicking the selected group again collapses to Global only while Added is already on Local (`EquipmentInventoryLocalNavigation.ShouldCollapseSelection`), and double-click still toggles primary. Adding an alternative to the selected group or creating a new group opens `Local` automatically.
- Set saves/deletes increment `EquipmentSetStore.Version`; the pawn tab invalidates its set and plan caches when it changes.
- Selecting an inventory entry switches `Added` to Local and shows quantity controls there; drag reorders the inventory execution entries.

## Inventory local list

When inventory is selected, `Added → Local` lists inventory entries with `+` / `-` controls and drag reordering. Global remains the full execution order.
## Added scopes

The `Added` module has `Global` and `Local` modes and its own search.

- `Global` lists ordered execution entries: apparel cells, the hand group (EquipInHand inventory group) and inventory groups. Each row shows its display name; both apparel-cell and inventory rows carry the sublabel `#N · AN · location` (`#N` = execution position, `AN` = alternatives count, location = `body part · layer` for cells or `Inventory` for groups) and keep the quantity only in the `−`/`+` counter. The Global inventory drag ghost shows the same `#N · AN · location` sublabel with the original `#N` (no live change while dragging), the alternatives indicator and location, and no quantity, with clean labels and no overlaps. Inventory groups hold priority-ordered alternatives; a def belongs to one group per set; the hand group is homogeneous and unique.
- A single global click selects the entry and switches `Added` to Local; `Available` follows the selected context. Exactly one context (cell, weapon or inventory) is active; selecting another clears the previous one.
- Candidate cards and local rows share `Dialog_EquipmentEditor.Rows.cs`; the local row keeps the name, order and drag handle, and callers draw quantity buttons or match markers.
- Adding apparel with no cell selected selects the first footprint cell in layout order, switches to its tab and previews the footprint.
- Footprints keep direct coverage for placement and summary; the interfering groups are blocked-cell hints for the preview and tabs. Compatibility uses `ApparelUtility.CanWearTogether`, so a scarf and cap that are naturally compatible do not false-conflict.
- Cell colors come from the effective plan and are never replaced by the selection fill: green = the primary piece is equipped, blue = a valid fallback alternative is equipped, yellow = blocking/interference space reserved by a selected piece, gray = free or a hole. There is no red. Selection is a green border only (no fill change).
- Yellow is a hard reservation: several selected pieces may reserve the same cell, but no other piece may occupy it. If a later piece tries to occupy a reserved cell it fails and the cell stays yellow; if a higher-priority piece occupies the cell first, the piece that needed it free is evaluated later and fails.
- Green/blue are terminal: a winner's cell is never overwritten. Yellow is a hard reservation; a hole is only a rule that produced no selected piece. A later piece may fill a hole or reserve it.
- A rule that cannot place any alternative marks only its own cell as a hole. Conflict marking is deferred until every alternative fails, so a same-rule fallback (blue) is born before the hole is written. The failed piece is still a valid alternative (blue), not an error.
- Evaluation reads a candidate's direct cells as: yellow (reserved, cannot occupy), green/blue (occupied, cannot occupy or reserve), hole/gray (can occupy). Its blocked cells may stack on yellow or hole cells, never on green/blue.
- Piece states are derived: green = equipped primary; blue = any alternative with a footprint (selected fallback, covered piece, or a piece behind a higher-priority one); gray = no footprint. Blue pieces reserve their yellow cells internally but do not paint them; only green pieces paint yellow.
- The editor header shows `Set ready` when every cell rule is green/blue, or `Holes: N` with a tooltip naming the cell, the piece that wanted it and the blocker. That is the authoritative answer to “can this set be assembled?”. Hole cells are neutral gray, not red, so unfilled cells that are expected to stay empty do not add visual noise.
- The main icon of a cell or Global row is always the local first (primary). Blue cells/rows keep that main icon and show the substitute in the corner; yellow cells keep the main icon and show the reserver in the corner. This keeps the sprite stable during drag and still makes the actual outcome clear.
- Available candidates use the same full-border state color (no left strip): green = can be added as a primary in the current state, blue = would be a fallback or is covered, yellow = blocked by an occupied/reserved cell or an incompatible piece, gray = no footprint. Blue rows show the dominating primary icon; yellow rows show the blocker icon; the tooltip names it. The check is computed from the cached effective plan and does not rebuild it.
- Every rule with two or more alternatives shows a blue count badge; this is the persistent signal for valid alternatives when the cell itself is already green.
- The editor plan and the real equip share `EquipmentResolver`: the editor builds a Principal preview set from the open set and maps the resolver's selections and per-cell states, so the summary, colors and equipped gear cannot diverge.
- The resolver walks cells in `EquipmentSet.ExecutionOrder` (falling back to layout order), enforces `ApparelUtility.CanWearTogether` and tries each cell's alternatives in priority order; the first compatible one wins. The plan is rebuilt only when the set changes, not during drawing.
- Dragging a piece in the global execution order moves all its cells together; dragging a cell inside its own group reorders that cell only.
- Hovering Local, Global or Available temporarily hides the persistent colors and shows only the affected cells of the hovered piece. Right-click a cell to remove the piece from every cell it occupies, with a confirmation.
- Double-click is not a scope action in Global.
- Right-click an apparel row removes the cell and shared apparel; right-click a weapon/inventory row removes that entry after confirmation.
- `Group` reorders cells by primary apparel, keeping the first occurrence as the group anchor and preserving order inside each group.
- Dragging a global row changes `EquipmentSet.ExecutionOrder`, which is the dressing order, the `#N` source and the resolver's first-wins order. Apparel Cell order is kept synchronized when cells are added or removed.
- Plain cell click selects one cell; Shift or Ctrl toggles a cell in the multi-selection; clicking the only selected cell keeps it. `Local` lists one cell editably; with multiple cells it shows grouped blocks in `EquipmentSet.ExecutionOrder` order with the same `#N` as Global and local priority inside each block. Clicking a block header or row only updates metadata and keeps the multi-selection; dragging a block header moves that cell, and dragging an alternative inside a block reorders that cell's local priority.
- `EquipmentSet.Cells` is layout only; `ExecutionOrder` is the single selection/dressing order, and `CellAlternative.Priority` is the priority inside one cell.
- Shift-click selects multiple global rows; hover marks the row in green without changing selection.

## Overrides view

The Equipment tab's Overrides view lists the current pawn's equipment overrides. Right-click a row to remove it; Clear all removes every equipment override. Switching pawns resets the equipment tab state, so the list always belongs to the visible pawn.

The plan builder and the current-gear badges share `EquipmentOverridesMapper` and `EquipmentPlanBuilder`; there is no second override mapping path.

## Editor grouping

The equipment editor uses raw apparel layers as tabs, in vanilla draw order:

```text
OnSkin  skin
Middle  middle
Shell   outer
Belt    utility
Overhead headgear
EyeCover eyes
```

Modded layers are grouped in the `Other` tab; they are not folded into invented Body/Head/Accessory groups.

Rows are `BodyPartGroupDef` values. A row contains the cells for that body-part group within the selected layer.
- Each cell shows `#N` (execution order) top-left; the alternatives count appears bottom-left only from 2 onward.
## Editor layout pass

- Header: the set-name button opens the standardized load manager (`UiPresetDialog` list with Load/Delete, double-click to load and inline delete confirm; its bottom row enters a name and `New` creates a set, and Enter opens it); `New set...` creates an empty set; Save/Save As unchanged.
- Body: `Cells / Added / Available` in 4:3:3 columns with 8px gaps.
- Each module has its own established background color and 6px inner padding via `UiPanel`.
- Metadata sits below the three modules.
- The editor window is 5% shorter at its maximum height.
- Scroll tracks are reserved only when content actually overflows; short lists keep the full module width.
- The cells panel has horizontal scrolling; Added and Available have horizontal scrolling when squeezed.
- The cell grid uses a dynamic cell size to fit its 4/3 column.
- Configured cells show the first apparel icon, `#N` order badge and local count badge; `#N` follows `EquipmentSet.ExecutionOrder`, the same order used for dressing.
- Summary and Added Global rows derive their height from the text line height instead of squeezing into a fixed card.
- Empty cells show body part + official layer in tiny ellipsized text; only the hovered cell dim-highlights and the selected cell stays green.
- Empty-cell tooltips include body part · layer, the empty state and the available click actions.
- Cell rows use a subtle zebra background.
- Hovering a footprint highlights affected tabs when the target cell is in another layer tab.
- A body-level vertical scroll appears only when the editor is squeezed below the minimum module height.
## Weapon / Tool slot

The editor has one large primary-equipment card below the cell grid.

- Reads and writes `EquipmentSet.PrimaryEquipmentDefName`.
- Left-click the card opens primary-equipment candidates in `Available`.
- Right-click the card clears the slot.
- Candidates are `ThingDef.equipmentType == Primary` items; click or right-click adds an alternative.
- The weapon slot is selected in the cell module; `Agregados Local` lists its ordered alternatives.
- Execution tries the first available weapon and stops after one succeeds.
- Clicking another apparel cell or toggling the weapon card leaves the weapon picker.
- The local weapon list is the shared `Added → Local` list, using one name row per alternative.
- The card tooltip shows range, damage, penetration, burst, warmup, cooldown, accuracy, and melee tool values.
- Two-column dual-wield rendering is a future adapter; the model stores one ordered primary slot list.

> Migrated content: see the corresponding feature/operations doc; this reference is retained for lookup.
