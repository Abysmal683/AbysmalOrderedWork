# Defend zone assigner (future / compatibility)

## Status
Future idea — captured for compatibility with the safe-zone system. Do not implement now.
Audited 2026-12-24 (current suite 370, build/localization clean): future/deferred; not planned now.

## Idea
Inverse counterpart of the safe zones ("zona a defender"): instead of fleeing to the safest zone, assign high-value zones to defend for:
- allied mechs,
- combat pawns (with mods that provide their own combat behaviour).

Keep it very simple and aligned with the clothing/safe-zone systems. Evaluate "zones of highest value to defend" (e.g. area contents/value: home, stockpiles, food, beds, structures/wealth) reusing the same area/zone identity and scoring pieces from SafeZoneRules where sensible; respect master switches, per-pawn/per-map override layering and triggers/API to stay compatible with the safe-zone design.

## Tasks
- T1 | Evaluate available vanilla/mod APIs for allied mech/combat pawn control & zone assignment; design minimal value scoring and API hooks.
- T2 | Implement only after safe-zone layering (Round 39) lands and the user approves.
