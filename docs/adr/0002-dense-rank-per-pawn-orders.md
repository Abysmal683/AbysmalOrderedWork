---
title: ADR 0002 — Dense ranks for per-pawn work orders
owner: nightmare123487
sources:
  - Source/Services/WorkOrderService.cs
  - docs/reference/policy-data.md
verified: 5019f43
status: accepted
---

# 0002 — Dense ranks for per-pawn work orders

## Status

Accepted.

## Context

RimWorld priorities are 0–4. Ordered Work supports arbitrary ordering beyond 4 levels (dense ranks 1..N) for per-pawn work orders, so users can express fine-grained preference without losing granularity.

## Decision

Write dense ranks directly into the private `Pawn_WorkSettings.priorities` map (via reflection), falling back to `SetPriority` when the field is unavailable. A Harmony postfix on `SetPriority` captures genuine vanilla edits and rebuilds the stored order, ignoring our own writes.

## Consequences

- Good: preserves ordering above priority 4; integrates with vanilla Work tab.
- Good: tick-scoped caches avoid retaining pawns between ticks.
- Bad: relies on private field reflection; fragile across RimWorld updates.
- Bad: re-entrancy guards (`IsApplying`, 120-tick post-spawn window) add complexity.

## Alternatives considered

- Vanilla priorities only: rejected (loses fine-grained order).
- Separate storage only: rejected (would not reflect in vanilla Work tab).
