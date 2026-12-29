---
title: Configuration
owner: Abysmal683
sources:
  - Source/Config/AbysmalOrderedWorkSettings.cs
  - Source/Config/WorkConfigPaths.cs
  - Source/Config/WorkConfigSerializer.cs
  - Source/Config/WorkConfigResolver.cs
  - Source/Config/WorkConfigProfileService.cs
verified: 9ba4402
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

Six module-centered in-memory tabs: **General** (General, Work Control, Profiles and Danger zone whole-mod reset), **Equipment** (master switch and Equipment system settings), **WorkType** (Work types and order, recommendation pins and passion weights, Split / Merge / Order editor), **Focus** (Enable focus planning master switch and Focus priority columns), **Zones** (Enable zones system, Enable safe zones and safe-zone weights), and **Advanced** (Diagnostics log categories, dressing search overlay and dense-rank spike). Tab selection and per-tab scroll offsets/measured heights are session-only and not persisted. See `docs/reference/mod-settings.md` for the full rules.

Migrated from `docs/reference/mod-settings.md` and `docs/reference/save-and-config.md`.
