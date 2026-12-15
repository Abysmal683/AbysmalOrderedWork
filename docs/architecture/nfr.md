---
title: Non-functional requirements
owner: nightmare123487
sources:
  - docs/explanation/performance.md
  - AGENTS.md
verified: 9ba4402
status: current
---

# Non-functional requirements

## Performance

- No per-frame work, logs or disk reads (see `AGENTS.md`).
- No static `Pawn`/`Thing` caches.
- See `docs/explanation/performance.md` for frame-time strategy.

## Compatibility

- RimWorld 1.7 only (`About/About.xml`).
- Requires Harmony (`brrainz.harmony`).

## Quality gate

- `pwsh scripts/verify.ps1` must pass: build, 92 Core/profile tests, keyed localization parity.
