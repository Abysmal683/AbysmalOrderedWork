# Equipment workflow refinement — 6 lotes

Goal: refine the equipment workflow around one plan per tick cycle, a default work destination as reference, anchors as both search station and fast local release, the vanilla mannequin/outfit-stand path, scoped logs (Lifecycle / Search+Anchors / Verbose) and a 3-state (`Off` / `Secondary` / `Primary`) Simple Sidearms integration, while simplifying what the current system + planned system can share.

Status: **active**

## Specs

- S1 (user message, verbatim):
  > bien refinamos.
  > 1. evaluar el flujo de vestir automatico de toda las fuentes para evitar doble vestir inecesario, lo correcto es un plan y realizar trabajo hasta el siguiente ciclo de tiks.
  > 2. las anclas sirven tanto como punto de referencia a buscar elementos para el worktypes (ropa,primary e inventory), como a su ves soltar/limpiar en nuestro sistema. esto ayuda que el peon libere espacio sin irse muy lejos y que otro peon encargado de haul, ya ordene como se deba, si tenemos puah, lo esperado es que el peon solo marque para que a futuro tire de manera mas ordenada, dicho de otro modo, nuestro sistema solo se encarga de soltar rapido y barato, con otro mod, le heredamos el trabajo pesado de liberar inventario, el soltar ropa ya lo hace vanilla al vestirse, si no hay anclas lo mas normal es tirar lo sobrante justo donde esta parado el peon si no hay sistema puah o alternativa para heredar.
  > 3. la reparacion de vestir de maniqui. en el sistema anterior propio, se metia la prenda al inventario y luego se vestia dicha prenda, en modo vanilla no se como lo haga el peon por su cuenta, te dejo la investigacion y cual es la mejor opcion, la idea final es usar la prenda de maniqui como lo haria el sistema vanilla, y una pega a tener en cuenta, no recuerdo si el maniqui de rimworld dlc odissy intercambiaba su prenda con la del maniqui, o solo lo hacia con la accion explicita.
  > 4. mejorar el sistema de log para no saturar el log, separando sus alcanzes.
  > 5. refinar el sistema de anclas. el concepto del ancla es una estaccion de camino al trabajo y al final del trabajo para buscar y dejar elementos. tienen un menu que permite indicar que trabajos se pueden cumplir con dicho ancla y naturalmente dejarlas prendas en anclas.
  > desenglosa lo mencionado y como quedaria los lotes de ajuste
- S2 (user message, verbatim):
  > bien bien, y un detalle mas, evalua si con el sistema actual + el planeado, se podria simplificar a algo igual de funcional y mas facil o comodo de manejar.
  > sobre doctores y todo que sea tratar con un peon o unidad diferente. se deberia por default considerar el destino como referencia (mesa de trabajo, camas, area de trabajo). esto ayuda casos como hospitales.
  > como quedaria los lotes?
- S3 (previous refinement from the user, verbatim):
  > 1. mi primer modelo buscaba no tirar nada al piso. ahora respectamos vanilla para que el intercambio de ropa si suelte al piso, eso naturalmente deja la ropa anterior disponible.
  > 2. las anclas sirven para liberar inventario y buscar prendas para el trabajo que espera complacer, esto permite liberar inventario sin viajar muy lejos y que otro peon dedicado o entidad se encargue de ordenar.
  > 3. el inventario y primary debe funcionar como los equipables, ver y buscar si es en anclas, mapa completo, entre otros casos ya evaluados.
  > 4. los poco casos de mantener ropa vieja u objectos de inventario se limita a acciones explicita del jugador,o cumplir requerimientos de inventario.

## Design decisions

- **One plan per cycle (S1.1):** dressing from every source is planned once per tick cycle. The tracker is the single source of truth; pending items are treated as already worn/equipped (pending-as-worn) so no source re-plans the same need. No replanning until the next cycle or the existing failure backoff expires; queued work is executed cyclically without duplicate dress/equip jobs.
- **WorkDestination resolver (S2):** when the work target is a different pawn or unit (doctor/patient, tending, rescue, etc.) or a building, the work destination is the default reference instead of the pawn cell: building/table `InteractionCell`, bed cell, target pawn/unit position, work-area center, with the pawn position as final fallback. Reused by search origin and release routing (hospital cases).
- **Anchors = station for search + local fast release (S1.2, S1.5, S3.2, S3.3):** anchors are a station on the way to work and at the end of work. Search: apparel, primary and inventory filter by the anchor's WorkTypes (same resolver for all three, S3.3). Release: prefer the nearest compatible anchor on route or at the pawn cell; with Pick Up and Haul loaded, only mark/hand off and let haul do the heavy lifting; without PUAH or an alternative, drop surplus at the pawn cell. Vanilla clothing drops on wear swap stay untouched (S3.1). Player-explicit keep/old-item exceptions and inventory requirements remain (S3.4).
- **Unified item source resolver + vanilla mannequin path (S1.3, S3.3):** one item source resolver covers ground/storage, pawn inventory, outfit stands/mannequins (`Building_OutfitStand`, `Building_KidOutfitStand`) and generic `IThingHolder` containers using vanilla jobs (`JobDefOf.Wear`, `JobDefOf.Equip`, take-then-wear/equip). Investigation item: how vanilla RimWorld and Odyssey (outfit stand swap) move apparel/weapons — automatic swap on wear/equip vs explicit swap action — and align our job shape to vanilla; keep our extension minimal.
- **Logs split (S1.4):** three scopes named Lifecycle, Search+Anchors and Verbose diagnostics. Defaults stay summary-level; verbose diagnostics are opt-in per scope. Dedupe and rate-limit repeated hits so the log is not flooded; technical warnings/errors stay unchanged.
- **Simple Sidearms 3-state (S1.1, S3.3):** replace the pair of booleans with a single enum `Off` / `Secondary` / `Primary` (who owns automatic primary weapon/tool choice), with migration from the legacy `equipmentAutoPrimary` + `equipmentDeferWeaponsToSidearms` values and a clear warning when `Primary` conflicts with Simple Sidearms loaded.
- **Simplification principles (S2):** prefer reusing existing APIs (`EquipmentSearchOrigin`, `DressingAnchorService`, `EquipmentDressTracker`, `EquipmentJobOrderer`, `EquipmentContainerRules`, `PickUpAndHaulCompat`, `SimpleSidearmsCompat`) before adding anything; introduce a new abstraction only when a second real consumer exists. Respect no per-frame work, no static `Pawn`/`Thing` caches, EN/ES/ES-LatAm parity, and no hard dependency on Simple Sidearms or PUAH.

## Tasks

- L1 (S1.4) — Logs split/quiet: Lifecycle / Search+Anchors / Verbose scopes with summary defaults, dedupe and rate-limit — route hints: `Source/Config/OrderedWorkLogCategory.cs`, `Source/Mod/OrderedWorkMod.GeneralTab.cs`, `Source/Services/EquipmentDiagnostics.cs`, `Source/Services/DressingAnchorService.cs` — commit: `<pending>`.
- L2 (S1.1, S2) — Single plan per tick cycle: pending-as-worn, `EquipmentDressTracker` as single truth, no replan until next cycle/backoff — route hints: `Source/Services/EquipmentDressTracker.cs`, `Source/Services/EquipmentJobPlanner.cs`, `Source/Services/EquipmentExecutionService.Equip.cs`, `Source/Services/EquipmentAutonomyService.cs` — commit: `<pending>`.
- L3 (S1.2, S1.5, S2, S3.2) — `WorkDestination` resolver (table/building InteractionCell, bed, target pawn/unit, work area, pawn fallback) + anchor station search/release (WorkType-filtered apparel/primary/inventory, local fast release, PUAH mark/handoff, pawn-cell drop) + Doctor/patient destination fix — route hints: `Source/Services/DressingAnchorService.cs`, `Source/Services/EquipmentSearchOrigin.cs`, `Source/Services/InventoryCleanupService.cs`, `Source/Services/EquipmentPreWorkService.cs` — commit: `<pending>`.
- L4 (S1.3, S3.3) — Mannequin/vanilla source resolver: investigate vanilla + Odyssey outfit-stand wear/equip and swap (automatic vs explicit), unify item source resolution and job shape — route hints: `Source/Services/EquipmentStockService.cs`, `Source/OrderedWork.Core/EquipmentPreWorkRules.cs`, `Source/Services/EquipmentJobFactory.cs`, `Source/Jobs/JobDriver_WearFromInventory.cs`, `Source/Jobs/JobDriver_TakeFromContainer.cs` — commit: `<pending>`.
- L5 (S1.1, S3.3) — Simple Sidearms 3-state enum `Off`/`Secondary`/`Primary` with legacy migration and `Primary` conflict warning (settings + tooltip + localization) — route hints: `Source/Config/OrderedWorkSettings.cs`, `Source/Services/SimpleSidearmsCompat.cs`, `Source/Services/EquipmentPrimaryPlanner.cs`, `Source/Mod/OrderedWorkMod.GeneralTab.cs`, `Languages/*` — commit: `<pending>`.
- L6 (S1–S3, S2) — Health/docs/runtime checklist: dead code and duplicate paths, docs/status/changelog/test counts, verification script and in-game runtime checklist — route hints: `docs/`, `odd/tasks/equipment-next-batches.md`, `STATUS.md`, `CHECKLIST.md`, `CHANGELOG.md`, `Tests/OrderedWork.Tests`, `scripts/verify.ps1` — commit: `<pending>`.

## Log

- L1: User message (verbatim):
  > bien procede con los lotes.
- L2: Preparation note: this document records S1–S3 verbatim, the design decisions and the L1–L6 lot breakdown from the evaluation above; status active, no code changed and no commits made.
