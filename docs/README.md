---
title: README
owner: TBD
sources:
  - docs/README.md
verified: 9ba4402
status: stale
---

# Ordered Work documentation map

> Note: Documentation in this repository is AI-authored (el Gentleman) under the direction and review of the project owner (nightmare123487).

Start with the need, not the file list.
Last reviewed: **2026-12-22** (rounds 37-38 documentation sync: safe-zone global default switch, per-pawn Inherit/On/Off override, draft restore, explicit apply-to-all and remaining pickers; Round 39: layered safe-zone overrides per save; Round 40: map id 0 sentinel fix, source map cannot use or keep a map override, safe-zone candidates aggregated across all maps, always-interactive enable switch; Round 41: candidate picker, zone-list deselect; Round 42: Zone Manager panel reorder, uniform inheritance scope with no auto-isolation, follow-map-view switch, single header row; Round 43: unified scope/source control and deterministic scope menu with override toggle, contextual two-phase resets and source-heir choices only while inheriting, hover × removal removed, full-width title and header/map-row widths; Round 44: scope/source control opens the standard `Dialog_SafeZoneScopePicker` with action buttons (override toggle, Reset all overrides, Reset pawns, Reset maps), source-heir list only while inheriting, current-map reset removed and `ResetAllPawnOverrides` added; dynamic title/chip width allocation via `AllocateSafeZoneHeaderWidths`; Round 45: safe-zone title measured with the bold style (`WorkPanel.MeasureBoldWidth`) and the scope control with the normal row style (`WorkPanel.MeasureRowWidth`) before allocation, dead safe-zone helpers removed; Round 46: per-pawn per-map safe-zone override blocks carry the enable override, legacy pawn-wide fields migrate once into loaded-map entries, normal zones inherit the principal map by area name unless overridden, Details Zone module unified minimal controls with `Dialog_PawnZoneScopePicker`, clipboard/reset overrides, Zone Manager scope picker adds Reset pawn overrides on this map, map id 0 valid in normal-zone bindings and bold title measurement applied to Details Zone/Focus/Priorities/Schedule hours headers; Round 47: linked maps model replaces source-map inheritance — shared per-save safe config, per-map link override with `UiMiniCheck` next to map selectors, `Shared`/`Unique for this map` scope, scope picker without source heirs and disabled resets; pawn shared normal-zone assignment with per-map overrides (schema 8), consolidated Details cleanup and clipboard; suite 288).

## How-to

| Goal | Document |
|---|---|
| Install the mod | [install.md](how-to/install.md) |
| Use Work Control | [use-work-control.md](how-to/use-work-control.md) |
| Use the pawn Equipment tab | [use-pawn-equipment-tab.md](how-to/use-pawn-equipment-tab.md) |
| Create and edit equipment sets | [edit-equipment-sets.md](how-to/edit-equipment-sets.md) |
| Configure work rules and split/merge | [configure-work-rules.md](how-to/configure-work-rules.md) |
| Configure hourly focus | [schedule-focus.md](how-to/schedule-focus.md) |
| Build, test and install a dev build | [develop.md](how-to/develop.md) |
| Prepare a feature or extension | [prepare-change.md](how-to/prepare-change.md) |
| Before touching a module | [change-safety.md](how-to/change-safety.md) |
| Validate Equipment in game | [validate-equipment-runtime.md](how-to/validate-equipment-runtime.md) |

## Reference

| Lookup | Document |
|---|---|
| Current features and limitations | [features.md](reference/features.md) |
| Architecture and dependency rules | [architecture.md](reference/architecture.md) |
| Work Control behavior | [work-control.md](reference/work-control.md) |
| Work Panel (Details Work tab) behavior | [work-panel.md](reference/work-panel.md) |
| Equipment assignments and overrides | [equipment-assignments.md](reference/equipment-assignments.md) |
| Equipment execution | [equipment-execution.md](reference/equipment-execution.md) |
| Addable module | [addable.md](reference/addable.md) |
| Equipment and vanilla API boundaries | [equipment-vanilla-api.md](reference/equipment-vanilla-api.md) |
| Equipment metadata panel (editor) | [equipment-metadata-panel.md](reference/equipment-metadata-panel.md) |
| Equipment technical debt and simplification | [equipment-technical-debt.md](explanation/equipment-technical-debt.md) |
| Equipment settings | [equipment-settings.md](reference/equipment-settings.md) |
| Mod Settings behavior | [mod-settings.md](reference/mod-settings.md) |
| Policy data model | [policy-data.md](reference/policy-data.md) |
| Save and config layout | [save-and-config.md](reference/save-and-config.md) |
| Hourly focus, zones and safe zones reference | [schedule-focus.md](reference/schedule-focus.md) |
| UI layout constraints | [ui-layout-rules.md](reference/ui-layout-rules.md) |
| UI gadgets | [ui-gadgets.md](reference/ui-gadgets.md) |
| Build verification | [verification.md](reference/verification.md) |
| Localization boundaries | [localization.md](reference/localization.md) |
| Credits and compatibility | [credits.md](reference/credits.md) |

## Architecture (new)

| Document | Purpose |
|---|---|
| [C4 context](architecture/c4-context.md) | System and external actors |
| [C4 containers](architecture/c4-containers.md) | Deployable units |
| [Glossary](glossary.md) | Domain terms |
| [Equipment feature](features/equipment/README.md) | Equipment subsystem |
| [Work Control feature](features/work-control/README.md) | Work Control subsystem |
| [Security](security/auth.md) | Auth, data classification, threat model |
| [ADR 0001](adr/0001-dressing-anchors-map-scoped.md) | Dressing anchors |
| [ADR 0002](adr/0002-dense-rank-per-pawn-orders.md) | Dense rank per-pawn orders |
| [ADR 0003](adr/0003-hourly-focus-overlay.md) | Hourly focus overlay |
| [Operations](operations/local-setup.md) | Local setup, deploy, config, errors |

## Explanation

| Understand | Document |
|---|---|
| Equipment design | [clothing-equipment-design.md](explanation/clothing-equipment-design.md) |
| Pre-work equipment analysis | [pre-work-equipment-analysis.md](explanation/pre-work-equipment-analysis.md) |
| Design history notebook | [design-notebook.md](explanation/design-notebook.md) |
| Why hourly focus is an overlay | [schedule-focus.md](explanation/schedule-focus.md) |
| Split/merge rationale | [split-merge.md](explanation/split-merge.md) |
| Project health and boundaries | [project-health-audit.md](explanation/project-health-audit.md) |
| Hidden and always-active WorkTypes | [worktype-visibility.md](explanation/worktype-visibility.md) |
| Frame-time strategy | [performance.md](explanation/performance.md) |
| Nullable migration | [nullable-migration.md](explanation/nullable-migration.md) |

## Archive

Historical material, not current guidance:

- [Alpha 4 summary](explanation/archive/alpha4-summary.md)
- [Dense-rank spike](explanation/archive/dense-rank-spike.md)
- [Checklist through alpha.338](explanation/archive/checklist-through-alpha338.md)
- [Status through alpha.338](explanation/archive/status-through-alpha338.md)
- [Legacy policy data](explanation/archive/policy-data-legacy.md)
- [Legacy clothing design](explanation/archive/clothing/README.md)

## Project state

Working files, not Diátaxis docs:

- [STATUS.md](../STATUS.md)
- [CHECKLIST.md](../CHECKLIST.md)
- [CHANGELOG.md](../CHANGELOG.md)
- [Equipment next batches](../odd/tasks/equipment-next-batches.md) — current functions/tags, B2 integration order, E/C, reserves and roadmap.
- [Archived equipment batches](../odd/tasks/archive/README.md) — historical B0/B1 plan and the superseded UiDragSession drag design.
- [Equipment drag model](./explanation/equipment-drag-model.md) — truth vs visual projections, ownership, API and debugging law.
- [Equipment naming](./reference/equipment-naming.md) — canonical domain/surface/view vocabulary and rename workflow.
