---
title: ADR 0003 — Hourly focus as an overlay, not a rewriter
owner: nightmare123487
sources:
  - docs/explanation/schedule-focus.md
  - Source/Services/HourFocusService.cs
verified: 5019f43
status: accepted
---

# 0003 — Hourly focus as an overlay

## Status

Accepted.

## Context

Hourly focus changes which WorkTypes are active per hour. Rewriting work orders each hour would be destructive and hard to revert.

## Decision

Hourly focus is an **overlay** on top of the stored work order: it toggles availability per hour without mutating the underlying profile or per-pawn order. Schedule presets and hourly focus presets are separate records stored via `AtomicJsonRecordStore<T>`.

## Consequences

- Good: non-destructive; reverting is trivial (remove overlay).
- Good: presets are isolated files with atomic writes and backup.
- Bad: overlay logic must be applied consistently across Work Control and vanilla Work tab.

## Alternatives considered

- Rewrite work orders each hour: rejected (destructive, hard to revert).
