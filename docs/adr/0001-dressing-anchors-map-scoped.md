---
title: ADR 0001 — Dressing anchors as map-scoped storage references
owner: nightmare123487
sources:
  - Source/Services/DressingAnchorService.cs
  - docs/explanation/clothing-equipment-design.md
verified: 6e5e277
status: accepted
---

# 0001 — Dressing anchors as map-scoped storage references

## Status

Accepted.

## Context

Pre-work dressing needs a nearby storage to search for apparel. Originally the search used the pawn or a global scan. As equipment grew (inventory cleanup, WorkType sets, multiple storage buildings), a single pawn-centered radius became insufficient and a global scan was too expensive and imprecise.

## Decision

Introduce explicit **dressing anchors**: player storage buildings marked with a gizmo. Pre-work prefers the nearest compatible anchor; search is wall-aware and radius-bounded. Anchors are map-scoped (legacy save migration + stale-map pruning). Casual/other set dressing skips anchors and uses pawn-local or whole-map search per setting.

## Consequences

- Good: predictable, cheap, wall-aware search; user-controllable storage.
- Good: anchors only affect WorkType dressing/undressing, keeping casual dressing simple.
- Bad: requires user setup; defaults may need migration handling.
- Pending: post-work deposition and WorkType filtering (next slices).

## Alternatives considered

- Global map scan: rejected for cost and imprecision.
- Pawn-centered only: rejected for large bases with distant storage.
