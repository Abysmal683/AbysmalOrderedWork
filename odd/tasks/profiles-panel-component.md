# ProfilesPanel component

Goal: move profile list/save/pending state out of `OrderedWorkMod`.

## Status

Complete — implemented and user-confirmed at runtime (2026-12-24; no issues observed).
Audited 2026-12-24 (suite 510, build/localization clean): implementation complete and user-confirmed at runtime; historical notes preserved.

## Tasks

- [x] Add `ProfilesPanel` with its own initialization and `newProfileName` state.
- [x] Pass active profile, shared status and persist callback explicitly.
- [x] Remove the old profile partial and `newProfileName` from the mod.
- [x] Preserve profile selection, save, pending and reference display.
- [x] Build 0/0 and tests pass.
- [x] Runtime check of select/save/write-pending (user-confirmed at runtime 2026-12-24; no issues observed).

## Log

- L1. Active profile and status remain shared because other tabs consume them.
- L2. The panel owns only its local name/initialization state.