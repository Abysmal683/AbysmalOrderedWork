# WorkConfigStore split

Goal: separate path layout, JSON IO and profile resolution while preserving the public facade.

## Status

Complete — implemented and user-confirmed at runtime (2026-12-24; no issues observed).
Audited 2026-12-24 (suite 510, build/localization clean): implementation complete and user-confirmed at runtime; historical notes preserved.

## Tasks

- [x] Add `WorkConfigPaths`.
- [x] Add `WorkConfigSerializer`.
- [x] Add `WorkConfigProfileService`.
- [x] Add `WorkConfigResolver`.
- [x] Reduce `WorkConfigStore` to a compatibility facade.
- [x] Preserve profile schema, backup policy and active/pending fallback.
- [x] Build 0/0 and tests pass.
- [x] Runtime profile save/load and pending promotion check (user-confirmed at runtime 2026-12-24; no issues observed).

## Log

- L1. Paths own the filesystem layout.
- L2. Serializer owns JSON, temp write, replace, backups and reference initialization.
- L3. Resolver owns active/pending/editing selection and selected-profile file.
- L4. Profile service owns visible ordering, normalization and vanilla reference profile construction.