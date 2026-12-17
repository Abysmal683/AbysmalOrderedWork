# Safe zone assigner (research + design first)

## Status
Research/design requested — do not implement before the design proposal is reviewed.

## User request (verbatim summary)
Extra in Zone module inspired by mods like AAAA: assigner of safe zones configurable with simple API connectable to other elements. Configure up to 5 safe zones per pawn (default personal or global or both like tag editor). When a safe zone loses "safety", pawn falls back to the next. Safety detected via RimWorld API (+ possibly web/mod ideas). Evaluate with weights (distance, danger [enemies, temperature, environment]) instead of pure priority order. Draft mode: should not influence (avoid "elements outside safe zone" issues) — undrafted pawns only. Evaluate comparable mods to improve the design.

## Tasks
- T1 | Research RimWorld APIs (AreaManager/Area/safe area checks, threat/danger, temperature/environment, distance) and comparable mods; write design proposal (data model, personal/global/both override, 5-zone list, weights/draft rule, safety evaluation, API surface).
- T2 | Implement after design approval.

L1. User clarified: "web" = research similar cases on the internet; if reviewing other mods, read their licenses to avoid detrimental licenses for development — explicitly open licenses are fine. Do not copy code from closed/unclear-license mods; design independently from API docs + open-license references.
