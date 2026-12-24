# Per-save configuration + import/export (future task)

## Status
Deferred — requested by the user for when the current feature rounds are finished.
Audited 2026-12-24 (current suite 370, build/localization clean): deferred until feature rounds finish; not planned now.

## Specs
S1. Evaluate per-save local persistence of configuration (separate configuration per save/game so different colonies can vary) instead of only shared/mod-level config.
S2. Evaluate/implement export and import of configuration between saves (portable payload, validation, conflicts/merge strategy, destructive import confirmation).

## Tasks
- T1 | S1 | evaluate which stores are global vs per-save (settings, equipment sets, anchors, work orders, profiles, rules) and design per-save scoping/migration.
- T2 | S2 | design/implement import/export between saves with clear conflict handling.

## Log
L1. User: "task futuro cuando todo esté ya listo, evaluación de guardado locales por partidas e importación y exportación entre partidas, con fines de separar las configuraciones entre partidas y permitir más variación entre estas."
