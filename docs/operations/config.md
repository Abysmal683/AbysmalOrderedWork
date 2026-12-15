---
title: Configuration
owner: nightmare123487
sources:
  - Source/Config/OrderedWorkSettings.cs
  - Source/Config/WorkConfigPaths.cs
  - Source/Config/WorkConfigSerializer.cs
  - Source/Config/WorkConfigResolver.cs
  - Source/Config/WorkConfigProfileService.cs
verified: 4cfc2b8
status: current
---

# Configuration

## Scopes

- **Global / installation**: WorkType order, giver order, splits, merges, descriptions, visibility — global mod config (profile JSON).
- **Per-pawn**: work orders and WorkGiver overrides — stored in the save.
- **ModSettings XML**: UI settings, colors, toggles, passion weights, drafts.

## Preset stores

Schedule, hourly focus and Work presets use `AtomicJsonRecordStore<T>`: one file per record, `.tmp` then `File.Replace`, `.bak` before overwrite (only when main valid), fallback to `.bak` on invalid main, then repair.

## Work config services

| Service | Responsibility |
|---|---|
| `WorkConfigPaths` | directories, file names, profile sanitization |
| `WorkConfigSerializer` | JSON read/write, `.tmp`, `File.Replace`, backups, reference bootstrap |
| `WorkConfigResolver` | active/pending/editing selection, fallback, selected-profile file |
| `WorkConfigProfileService` | visible ordering, normalization, vanilla reference profile |
| `WorkConfigStore` | compatibility facade only |

## Mod settings UI

Two in-memory tabs: **Rules** (WorkType order, Split/Merge/Order editor) and **General** (auto settings, dense-rank spike, reset). Tab selection not persisted. See `docs/reference/mod-settings.md` for the full rules.

Migrated from `docs/reference/mod-settings.md` and `docs/reference/save-and-config.md`.
