# Log categories

Goal: replace one global verbose switch with subsystem-specific diagnostics.

## Status

Implemented in code/tests — pending only user in-game runtime validation (runtime category toggles).
Audited 2026-12-24 (current suite 370, build/localization clean): implementation checklist complete; runtime check with one category enabled at a time remains open.

## Tasks

- [x] Add `OrderedWorkLogCategory` flags.
- [x] Migrate legacy `verboseLogging` to all categories on load.
- [x] Add category checkboxes in Diagnostics.
- [x] Tag Work Control, Schedule, Passion and Config diagnostics.
- [x] Keep technical warnings/errors unchanged.
- [x] Document the categories.
- [ ] Runtime check with one category enabled at a time.

## Log

- L1. Categories: WorkControl, Schedule, Stores, Passion, Config, Harmony.
- L2. Legacy verbose=true maps to All when no category has been chosen.