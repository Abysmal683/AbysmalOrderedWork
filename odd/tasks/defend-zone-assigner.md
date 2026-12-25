# Defend zone assigner (future / Security mod)

## Status
Moved out of Ordered Work to the future **Security** mod. Historical idea/specs below are preserved; do not implement in Ordered Work now. Ordered Work may later provide optional integration via API, not implementation here.
Audited 2026-12-24 (current suite 370, build/localization clean): future/deferred; not planned now.
Audited 2026-12-24 (current suite 510, build/localization clean): moved to future Security mod per suite decision (2026-12-24); not planned in Ordered Work.

## Suite decision (2026-12-24)
- Ownership: future **Security** mod (safe zones/threat evaluation/security triggers/response; next mod in `odd/tasks/mod-suite-roadmap.md`).
- Ordered Work role: optional integration only via API/adapters, not implementation here.
- Original idea and tasks below remain as historical context.

## Idea
Inverse counterpart of the safe zones ("zona a defender"): instead of fleeing to the safest zone, assign high-value zones to defend for:
- allied mechs,
- combat pawns (with mods that provide their own combat behaviour).

Keep it very simple and aligned with the clothing/safe-zone systems. Evaluate "zones of highest value to defend" (e.g. area contents/value: home, stockpiles, food, beds, structures/wealth) reusing the same area/zone identity and scoring pieces from SafeZoneRules where sensible; respect master switches, per-pawn/per-map override layering and triggers/API to stay compatible with the safe-zone design.

## Tasks
- T1 | Evaluate available vanilla/mod APIs for allied mech/combat pawn control & zone assignment; design minimal value scoring and API hooks.
- T2 | Implement only after safe-zone layering (Round 39) lands and the user approves.

## Log

- L1: User decision (verbatim, 2026-12-24):

```
bien del punto security dejaria el de hunting en work, ya que no aporta nada separarlo y es necesario para que funcione en caso de portar armas mele.
y de paso aun no se publica. apenas estoy considerando terminado este mod en terminos de funcionalidad de uso, ahora toca ampliar el caso.
algo que se me olvido pedirte, es meter 1 task mas, que es la opcion de ocultar work y sheduler si el jugador quiere, como switch apagado en termino de que no oculta. ya que hay mods que tambien buscan aveces modificar eso. pero si no es el caso, ofrecer poder reducir las entradas puede ser util.
con esto dicho entonces seria ver que sera el core a extraer aprovechable y en orden seria ahora seguridad y de ultimo medicina.
```

- L2: Moved defend-zone assigner to the future Security mod; Ordered Work integration remains optional later via API. Original idea/tasks kept unchanged above as historical. See `odd/tasks/mod-suite-roadmap.md`.
