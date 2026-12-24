---
title: Mod Settings — six module-centered tabs
owner: TBD
sources:
  - docs/reference/mod-settings.md
verified: 9ba4402
status: current
---

# Mod Settings — six module-centered tabs

Last reviewed: **2026-12-23** (measures-aesthetics T1: removed the Work Control auto-hide scrollbar option/behavior and always draws overflow tracks; suite 352; scroll unification T2/T3 part B: candidate lists, giver/merge columns and Order columns share the scroll core with uniform tracks, overflow-only gutters and row snapping, no Ctrl+wheel exception; suite 352; six module-centered tabs: General, Equipment, WorkType, Focus, Zones, Advanced; measures-aesthetics T6 slice 1: WorkType rows expose a color swatch with click/right-click reset, WorkType tab adds `Skill capacity colors` with per-stop/reset-all controls, whole-mod reset clears WorkType/skill/quality color overrides; suite 362).

## Mod Settings window

- The settings window has six module-centered tabs with one-keyword labels: **General**, **Equipment**, **WorkType**, **Focus**, **Zones** and **Advanced** (Spanish: General / Equipo / WorkType / Foco / Zonas / Avanzado).
- Tab selection and each tab's scroll offset/measured content height are session-only UI state (`OrderedWorkMod.settingsTab`, `SettingsTabScrollState`); they are never scribed to `OrderedWorkSettings` or written to JSON. Switching tabs keeps each tab's own scroll position and content height.
- Sections use `OrderedWorkMod.DrawSettingsSection` over `UiCollapsibleSection`. Sections start **expanded**; only explicitly collapsed section keys are remembered in a session-only set. Integer sliders use the shared `DrawSettingsSlider` one-row control; module master switches, where present, are the first row of the tab.
- **General**:
  - **General**: restart notice, mod version, `Auto recommend new colony`, `Keep orders for destroyed pawns`.
  - **Work Control**: `Show Work Control drag slot body`, `Show Work Control zone column`, and the `UI snapshot refresh interval: {0} ticks` slider (`uiRefreshIntervalTicks`, default 60, clamped 15..250; affects view snapshot caches only, never game logic or jobs).
  - **Profiles**: active profile dropdown and profile actions.
  - **Danger zone**: `Reset config mod all` with two-step confirmation and whole-mod wording.
- **Equipment**: `Enable equipment system` master toggle first. When enabled, the **Equipment system** section holds `Search whole map outside work`, `Search radius`, `Anchor search margin`, `Anchors explored`, `Warn about overlapping dressing anchors`, the 3-state `Hunting policy: Vanilla / Search ranged / Melee fallback` control, the 3-state `Automatic primary/tool: Off / Secondary / Primary` control plus status line, `Lock manually equipped primary`, and `Show apparel drag slot body`. When disabled, the section shows the inactive notice instead of those controls.
- **WorkType**: `Work types and order` (drag to reorder; each row shows a live WorkType color swatch left of the drag handle — click opens the shared color wheel picker and persists the override, right-click resets that WorkType to its deterministic default, with a tooltip explaining both; right-click elsewhere on a row toggles hidden and shows `[hidden]`; includes the hint that hidden WorkTypes stay active but disappear from Work tab and Work Control; when any WorkType color override exists, a compact `Reset WorkType colors` button clears them all), `Recommendation pins` (`Prioritize low-level passion over work without skill`, drag-reorder pins, `Add recommendation pin` dropdown), `Recommendation passion weights`, `Split / Merge / Order` (Split notice, `Allow empty origin (Rules-wide)`, split/merge/order editor and restart notice), and `Skill capacity colors` (`skill-capacity-colors`, collapsible): five rows for `Lowest`, `Low`, `Mid`, `High` and `Above cap` with live swatches — click opens the shared color wheel and persists `skillTintColors` overrides, right-click resets that stop, and a compact `Reset skill capacity colors` button appears when overrides exist; changes apply live to the Work Control and Work Panel skill/passion border colors.
- **Focus**: `Enable focus planning` master toggle (`focusPlanningEnabled`, default ON) first, then the `Scheduler / Focus` section with the `Focus priority columns` slider (clamped to the focus stack minimum/maximum) and a note that schedule presets and hourly focus editors remain in the Details Schedule tab and their own panels. When disabled the section shows an inactive notice and hides the slider/note.
- **Zones**: `Enable zones system` master toggle (`zoneSystemEnabled`, default ON) first; when off the tab shows an inactive notice and hides all child controls. When on, the child `Enable safe zones` root toggle (`safeZoneModuleEnabled`, default ON) follows; when off, the **Safe zones** section shows an inactive notice (normal zones stay active, safe-zone UI is hidden and stored safe-zone config is kept). When both roots are on, **Safe zones** shows `Enable safe zones (inheriting default)` (`SafeZonesEnabled` key; writes the per-save default, new saves default Off), the weights info line, and five weight sliders: Danger 40, Temperature 25, Environment 15, Comfort 15, Distance 20 (each 0..100, normalized into a 0..1 safety score, with row tooltips).
- **Advanced**: **Diagnostics** section with ten log category checkboxes (Work Control, Schedule / focus, Stores, Passion / VSE, Equipment lifecycle, Equipment search / anchors, Equipment verbose diagnostics, Safe zones, Config mod, Harmony), the verbose-diagnostics hint, the `Show dressing search areas` debug overlay checkbox, and the technical dense-rank spike (`Test dense rank on colonists (log)`; logs dense rank 1..N to free colonists; requires a loaded map).

## Split / Merge / Order and reset behavior

- The editor under `WorkType → Split / Merge / Order` has `Split` / `Merge` / `Order` modes. Split and Merge use two columns with the left column always **Origin**; the right header is `Split destination` or `Destination`.
- Split and Merge action buttons expose tooltips. `Add split`, `Merge selected`, `Merge all` and `Cancel draft` explain their effect on hover.
- Candidate lists, the Order editor columns and the Split/Merge giver/merge destination columns show at most **10 rows**. All of them use the shared scroll core: the hovered list or column scrolls with the plain wheel (falling back to horizontal only when vertical cannot scroll), Shift+wheel scrolls horizontally when available (falling back vertically), and a plain wheel outside the list/columns scrolls the outer settings page. Nested lists take wheel priority and there is no Ctrl+wheel exception. Giver/merge columns use the same thin external track, reserve the gutter only on overflow, snap to whole rows and preserve drag/drop geometry.
- Right-click a WorkType order row to toggle hidden. Hidden entries show `[hidden]`, stay in config order and remain available to Split/Merge/Order, but disappear from Work tab and Work Control. The WorkType tab shows a short hint explaining this.
- Merge destination = existing target Givers marked `(fixed)` at the top, then incoming origin Givers, which are draggable and reorderable.
- Each Giver column has the shared 12 px external scrollbar with a draggable thumb and the shared hover colors; the dead custom scrollbar hint key was removed and the editor tip explains the plain/Shift wheel contract.
- Drafts are UI-only and are not persisted. Saved profile entries are applied by the profile pipeline and are safe across restart.
- Split metadata: `Label`, `Action word` and `Description` are editable. `defName` and `Base` are immutable. `Action word` maps to `gerundLabel`; blank falls back to the name.
- Split rows provide `Edit` and two-step `Delete`. Delete returns Givers to `Base` and is blocked when `Base` is missing.
- Merge and Order candidate rows provide `Revert` with two-step confirmation. Merge returns extra Givers to their reference owner and restores the selected WorkType; Order restores the reference sequence.
- There are no persistent `Reset split`, `Reset merge` or `Reset order` buttons. Use split `Delete` or candidate-row `Revert`.
- `Reset config mod all` in `General → Danger zone` clears UI settings, colors, toggles, passion weights and drafts, then rebuilds the active profile from `reference.json`. Color resets include `workTypeColors`, `skillTintColors` and `qualityColors` (and invalidate their registries). Other profile, pending and reference JSON files are not deleted; pawn priorities are untouched.
- The outer settings scroll uses `UiScrollPane` with the shared external overflow-only track and is sized from `Listing_Standard.CurHeight` per tab, so each tab only spans its current content (`SettingsTabScrollState`). Nested Profiles, SplitMerge lists and columns, and the Order editor handle the wheel before the outer page.

## Component ownership

The WorkType order row has `Apply work order`, `Cancel work order` and `Restore reference order`. Restore uses a two-step confirmation, is disabled when the current order already matches `reference.json`, and does not touch pawn priorities. Confirmation buttons use the shared red danger tint. Row color swatches live inside `WorkOrderRulesPanel` (right side, left of the drag handle); the `Reset WorkType colors` and skill color reset buttons are measured compact buttons rendered by `OrderedWorkMod.RulesTab` when overrides exist.

`ProfilesPanel`, `WorkOrderRulesPanel`, `OrderEditorPanel` and `SplitMergePanel` own their local draft state. `SplitMergePanel` owns the split/merge editor state, metadata, candidate list state and persistence actions; the host provides profile selection and shared status callbacks.
> Migrated content: see the corresponding feature/operations doc; this reference is retained for lookup.
