# Mod suite roadmap and core extraction

Status: Planning only — suite boundaries and owner decisions recorded. Security work is owned by the `../AbysmalSecurity` workspace and Medical by `../AbysmalMedicine`, so this workspace keeps only its own tasks plus optional API/complement integration; pending list in `odd/tasks/mod-suite-extraction-and-ui-plan.md` § 6. `odd/tasks/core-extraction-evaluation.md` is closed (owner accepted, 2026-12-29); next pending is Equipment module extraction into a new independent complementary mod in a new workspace not opened yet (candidate empty folder `../AbysmalEquipment`, not created as a repository). No code yet; documentation-only planning task.
Related: `odd/tasks/core-extraction-evaluation.md` (full Core extraction evaluation and module ownership table), `odd/tasks/hide-work-schedule-tabs.md` (new hide-vanilla-tabs task), `odd/tasks/defend-zone-assigner.md` (moved to future Security mod), `odd/tasks/safe-zone-assigner.md`, `odd/tasks/module-master-switches.md`, `docs/how-to/change-safety.md`
Related plan: `odd/tasks/mod-suite-extraction-and-ui-plan.md` (SecuritySuite identity/scope, safe-zone extraction, UI tab hosting, Clothes evaluation, LFS compatibility, open decisions)

## Suite decisions

- **Work & Clothes = current Abysmal Ordered Work (standalone).** Keeps work ordering, schedule/focus, clothing/equipment/inventory. **Hunting stays in Work**: melee/ranged weapon fallback depends on equipment/weapon resolution, splitting it out adds nothing functional, and the user explicitly kept it in Work.
- **Security = next mod.** Owns safe zones, threat evaluation, security triggers and response, plus the future defend-zone assigner. `odd/tasks/defend-zone-assigner.md` moves here. Abysmal Ordered Work keeps optional integration only (for example reading work/equipment state through an optional API), never a hard dependency.
  - **Normal zone assignment stays in Work & Clothes.** User decision: Work & Clothes covers the vanilla Schedule tab's zone function (vanilla Schedule was the primary place to change allowed zones), and normal zone control is integrated into WorkTypes in two places plus improved cross-map control. The rationale is covering that Schedule zone function and WorkTypes integration, **not** that zones are work-job limits. Safe zones/security stay in Security; hunting stays in Work.
- **Medical/Sanity = last mod.** Recommended focus is a Medical Hub: medicine quality/type policy, drug policy, tending/medical priorities, medical inventory retention; reference/adapters for Choose Your Medicine, Pharmacist: Represcribed, and Medical Tab; no hard dependencies; delegate when an external provider is active. Sanity/mental-health stays a separate module/later item only if there is a concrete need; do not mix it into Medical v1.
- **Not published yet.** Clean boundary changes are allowed before Steam publication. After publication, preserve `packageId`, defNames and save-facing types. Publication order: Work & Clothes → Security → Medical. Each mod is standalone-first; no duplicate DLLs; integration is optional.

## Core extraction evaluation

Full evaluation, file breakdown, feasibility classification and module ownership table: `odd/tasks/core-extraction-evaluation.md`.

- Summary decision: `Source/AbysmalOrderedWork.Core` is the mod's internal pure-logic/domain layer, not automatically shareable suite infrastructure. **Do not extract/share it wholesale**: it includes equipment models/resolvers, WorkConfig/profile, schedule/focus, and JSON/snapshot databases tied to Work & Clothes.
- Salvageable/reusable infrastructure candidates if sharing becomes necessary later: `AtomicJsonRecordStore`, `SaveNameRules`, `CleanupPathRules`/`NameRules`, backup naming, and generic config snapshot/review/cleanup patterns.
- Recommendation: keep these copied/internal per mod for v1 standalone-first, aligned with the archived alpha4 three-mod suite where each mod had its own internal core and no shared core v1. If shared contracts become truly necessary, create a tiny stable pure `Suite.Contracts`/Core mod **before** Security publication, with its own `packageId`/dependency, avoiding Work/Clothes-specific types.
- Security own Core: safe-zone/threat scoring, defend, and security response rules only. No hunting/equipment/WorkType ordering. Integrate through optional adapters/API/events: read work/equipment state if present, otherwise fall back to standalone behavior.
- Medical own Core: medicine/drug/tending policies and rules only. No clothing/equipment resolver or WorkType order. Optional inventory-requirement integration through the Work API.
- No hard cross-mod dependencies. Optional adapters via interfaces/registry/reflection and fail gracefully when the other mod is absent.
- Order: Work & Clothes stable now → Security core/mod next → Medical/Sanity last.

## Tasks

- T1: Record suite boundaries, publication order, core extraction evaluation and module ownership (this document). Done — planning only, no code.
- T2: Create `odd/tasks/hide-work-schedule-tabs.md` for the user's new optional hide-vanilla-tabs task. Done — planning only, no code.
- T3: Update `odd/tasks/defend-zone-assigner.md` to record the move to future Security while preserving original idea/specs as historical. Done — documentation only.
- T4: Evaluate `Source/AbysmalOrderedWork.Core` extraction/sharing feasibility and module ownership; record normal-zone decision. Done — documentation only, recommendation accepted by the owner (2026-12-29); closed (`odd/tasks/core-extraction-evaluation.md`).
- Next: Equipment module extraction into a new independent complementary mod in a new workspace not opened yet (candidate empty folder `../AbysmalEquipment`, not created as a repository; no task document yet). Security mod core/implementation and its scope assessment are tracked in the AbysmalSecurity workspace (`../AbysmalSecurity/odd/tasks/scope-discussion.md`, owner-run); Medical is last and tracked in `../AbysmalMedicine`. Abysmal Ordered Work contributes only optional API/complement integration when Security notifies that it starts the safe-zone cut. This workspace's own pending list is `odd/tasks/mod-suite-extraction-and-ui-plan.md` § 6.

## Log

- L1: User message (verbatim, 2026-12-24):

```
bien del punto security dejaria el de hunting en work, ya que no aporta nada separarlo y es necesario para que funcione en caso de portar armas mele.
y de paso aun no se publica. apenas estoy considerando terminado este mod en terminos de funcionalidad de uso, ahora toca ampliar el caso.
algo que se me olvido pedirte, es meter 1 task mas, que es la opcion de ocultar work y sheduler si el jugador quiere, como switch apagado en termino de que no oculta. ya que hay mods que tambien buscan aveces modificar eso. pero si no es el caso, ofrecer poder reducir las entradas puede ser util.
con esto dicho entonces seria ver que sera el core a extraer aprovechable y en orden seria ahora seguridad y de ultimo medicina.
```

- L2: Decisions recorded: Work & Clothes (current Abysmal Ordered Work standalone; hunting stays in Work), Security next (safe zones/threat/triggers/response + defend-zone assigner moved here; normal zone ownership proposal marked open), Medical/Sanity last (Medical Hub focus, sanity separate/later). Not published yet; clean boundaries allowed before Steam, stable packageId/defNames/save-facing types after publication; order Work & Clothes → Security → Medical, standalone-first, no duplicate DLLs. Core: keep `AbysmalOrderedWork.Core` internal, copy/keep reusable infrastructure per mod for v1, only create tiny pure `Suite.Contracts`/Core before Security publication if shared contracts become necessary; Security and Medical cores own only their domain rules with optional adapters and no hard dependencies. Hide vanilla Work/Schedule task captured in `odd/tasks/hide-work-schedule-tabs.md`.

- L3: User message (verbatim, 2026-12-24) recorded in `odd/tasks/core-extraction-evaluation.md` `## Log`: normal zones stay in Work & Clothes to cover the vanilla Schedule zone function, integrated into WorkTypes in two places plus improved cross-map control (not because zones are work-job limits). Core extraction evaluation completed: `AbysmalOrderedWork.Core` is domain logic not automatically shareable; recommendation pending user decision (`odd/tasks/core-extraction-evaluation.md`). No code changes.

- L4: Owner message (verbatim, 2026-12-29):

```
rectifica, algunas acciones ya fueron completadas y otras no son de esta harea almenos que sea neceario api y complementacion o trabajo mutuo.
actuliza lo pendiente de aqui, ya me encargo de security con el agente responsable.
```

  Reconciled: the two suite planning docs now state only this workspace's pending list (hide Work/Schedule tabs, pending core extraction recommendation, optional API/complement work including external-caller auto-dress verification, open `CHECKLIST.md` runtime validations) plus the owner's 10 recorded Security decisions. Security scope assessment, safe-zone cut, threat API and defend-zone assigner moved to `../AbysmalSecurity/odd/tasks/scope-discussion.md`; Medical/Sanity to `../AbysmalMedicine`; Steam publication to the Steam session. Docs only, no code/tests/localization changes.

- L5: Owner message (verbatim, 2026-12-29):

```
el sheduler tab que se enfocaba? en teoria ya se implemento las acciones para ocultar.
sobre el core extraction ya fue hecho, ahora seria el nuevo task junto otor workspace aun no abierto, para extraer el equipment modul para que sean 2 mods idependientes que se complementan.
el security ya se te avisa por medio de un agente.
los cheklist no los toco yo, solo confirmo que coincida con lo esperado.
```

  Reconciled: Core extraction evaluation closed/accepted with no `AbysmalOrderedWork.Core` extraction; next pending is Equipment module extraction into a new independent complementary mod in a new workspace not opened yet (`../AbysmalEquipment`, empty folder, not yet a git repository). Checklist ownership: the owner does not edit checklists (`CHECKLIST.md`) and only confirms they match what is expected, so unchecked legacy `- [ ]` boxes are not pending work. Security notifications arrive through an agent (`../AbysmalSecurity`), so Security work stays outside this workspace. Hide-vanilla-tabs: no `MainButtonDef`/`buttonVisible` toggle found in `Source/` or the framework; only the module master switches exist, so the task stays planned/not started pending owner confirmation.
