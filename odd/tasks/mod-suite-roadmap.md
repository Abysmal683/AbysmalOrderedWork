# Mod suite roadmap and core extraction

Status: Planning — decisions recorded; Security implementation next, Medical last; no code yet. Documentation-only planning task.
Related: `odd/tasks/hide-work-schedule-tabs.md` (new hide-vanilla-tabs task), `odd/tasks/defend-zone-assigner.md` (moved to future Security mod), `odd/tasks/safe-zone-assigner.md`, `odd/tasks/module-master-switches.md`, `docs/how-to/change-safety.md`

## Suite decisions

- **Work & Clothes = current Ordered Work (standalone).** Keeps work ordering, schedule/focus, clothing/equipment/inventory. **Hunting stays in Work**: melee/ranged weapon fallback depends on equipment/weapon resolution, splitting it out adds nothing functional, and the user explicitly kept it in Work.
- **Security = next mod.** Owns safe zones, threat evaluation, security triggers and response, plus the future defend-zone assigner. `odd/tasks/defend-zone-assigner.md` moves here. Ordered Work keeps optional integration only (for example reading work/equipment state through an optional API), never a hard dependency.
  - Normal zone assignment ownership: recommendation/decision note — proposal is that normal work-zone assignment stays in Work & Clothes as a work constraint. Separation for safe/defend/hunting is: hunting stays in Work, safe/defend go to Security. Mark this as **open** if the user has not explicitly decided normal zone ownership; do not assume it as settled.
- **Medical/Sanity = last mod.** Recommended focus is a Medical Hub: medicine quality/type policy, drug policy, tending/medical priorities, medical inventory retention; reference/adapters for Choose Your Medicine, Pharmacist: Represcribed, and Medical Tab; no hard dependencies; delegate when an external provider is active. Sanity/mental-health stays a separate module/later item only if there is a concrete need; do not mix it into Medical v1.
- **Not published yet.** Clean boundary changes are allowed before Steam publication. After publication, preserve `packageId`, defNames and save-facing types. Publication order: Work & Clothes → Security → Medical. Each mod is standalone-first; no duplicate DLLs; integration is optional.

## Core extraction evaluation

- Current `Source/OrderedWork.Core` remains the internal Work & Clothes core. **Do not share it wholesale**: it includes equipment models/resolvers, WorkConfig/profile, schedule/focus, and JSON/snapshot databases tied to Work & Clothes.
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
- Next (future, not started here): Security mod core and implementation, with Ordered Work optional integration only; then Medical/Sanity last.

## Log

- L1: User message (verbatim, 2026-12-24):

```
bien del punto security dejaria el de hunting en work, ya que no aporta nada separarlo y es necesario para que funcione en caso de portar armas mele.
y de paso aun no se publica. apenas estoy considerando terminado este mod en terminos de funcionalidad de uso, ahora toca ampliar el caso.
algo que se me olvido pedirte, es meter 1 task mas, que es la opcion de ocultar work y sheduler si el jugador quiere, como switch apagado en termino de que no oculta. ya que hay mods que tambien buscan aveces modificar eso. pero si no es el caso, ofrecer poder reducir las entradas puede ser util.
con esto dicho entonces seria ver que sera el core a extraer aprovechable y en orden seria ahora seguridad y de ultimo medicina.
```

- L2: Decisions recorded: Work & Clothes (current Ordered Work standalone; hunting stays in Work), Security next (safe zones/threat/triggers/response + defend-zone assigner moved here; normal zone ownership proposal marked open), Medical/Sanity last (Medical Hub focus, sanity separate/later). Not published yet; clean boundaries allowed before Steam, stable packageId/defNames/save-facing types after publication; order Work & Clothes → Security → Medical, standalone-first, no duplicate DLLs. Core: keep `OrderedWork.Core` internal, copy/keep reusable infrastructure per mod for v1, only create tiny pure `Suite.Contracts`/Core before Security publication if shared contracts become necessary; Security and Medical cores own only their domain rules with optional adapters and no hard dependencies. Hide vanilla Work/Schedule task captured in `odd/tasks/hide-work-schedule-tabs.md`.
