---
title: configure-work-rules
owner: TBD
sources:
  - docs/how-to/configure-work-rules.md
verified: 9ba4402
status: stale
---

# How to configure work rules

Last reviewed: **2026-12-22** (Zone Manager, safe-zone weights, Work Control zone column setting/default, zones/safe zones through Round 38; Round 39 layered safe-zone defaults per save; Round 40 map id 0 valid with -1 unset and legacy 0 migration, source map cannot use or keep a map override, candidates aggregated from all maps, always-interactive enable switch; Round 41 candidate picker/zone deselect; Round 42 panel reorder, uniform inheritance scope with no auto-isolation, follow-map-view switch, scope chip/single header row/source picker with fallback warning, hover × removal; suite 278).


## Use

1. Open `Options -> Mod Settings -> Ordered Work`.
2. Pick the **Rules** tab. Reorder WorkTypes by dragging the vertical rows (the `≡` handle).
3. Split mode: pick the origin WorkType, enter a name, the optional `Action word` and an optional description. The `defName` preview appears below the fields. Drag origin Givers into `Split destination` and click `Add split`.
4. Split rows show `Edit` and two-step `Delete`. `Delete` returns the split's Givers to its `Base`; it is blocked when `Base` is missing.
5. Merge mode: pick the origin and a different target. The destination shows the target's existing Givers fixed at the top. Drag origin Givers in, reorder them, and click `Merge selected`; `Merge all` moves every origin Giver.
6. Merge candidates are listed below the editor. Select a row to load it, or use `Revert` with confirmation to return its Givers to the reference layout.
7. Order mode: pick a WorkType and drag its Giver list. `Apply giver order` saves the sequence; `Cancel giver order` restores the editor draft.
8. Order candidates are listed below the editor. Select a row to review it, or use `Revert` with confirmation to restore the reference order.
9. Candidate lists and Order columns show 10 rows at a time. Use the scrollbar or `Ctrl+wheel` over that area; a plain wheel scrolls the settings page.
10. Settings are grouped into collapsible sections (all expanded by default; click a section header to collapse it). The **General** tab sections are `General` (`Auto recommend new colony`, `Keep orders for destroyed pawns`), `Work Control` (`Auto-hide scrollbars`, `Show Work Control drag slot body`, default on; off shows the insertion line on Work Control drags and keeps the source card visible, and `Show Work Control zone column`, default **on** (older configs migrate to on; explicit off preserved), which adds the per-pawn zone column with its `Apply to all` header and mirrors the top-bar `Zone column` toggle), `Safe zones` (`Enable safe zones (global default)` checkbox reads/writes the per-save `safeZoneDefaultEnabled` through `SafeZoneStore`, seeded once from legacy ModSettings `safeZonesEnabled`, default **off**; it is a default for inheriting pawns — explicit per-pawn On/Off overrides in Details → Schedule → Zone → Safe zones keep their value and On works even with the default off; toggling notifies the safe-zone service; the Zone Manager left panel runs map row (map selector + session-only default-OFF `Follow map view` switch using `CameraJumper.TryJump`), search/`New`, zone actions, zone list, then Safe zones; its one 22 px header row holds the title, scope chip (`Original` / `Own for this map` — click toggles the map override, source map cannot use one; right-click opens the two-phase `Reset overrides` menu), compact source-map picker with fallback `!` warning, `Add (n/5)` (standard `Dialog_SafeZoneCandidatePicker` over candidates aggregated from all loaded maps) and the `Safe zones: On/Off` switch. Uniform inheritance: inheriting/source maps edit the global default; only an active `Own for this map` override isolates edits; no override is auto-created. Safe-zone rows remove by right-click or hover `×` (double-click no longer removes); plus the five safe-zone weights — danger 40, temperature 25, environment 15, comfort 15, distance 20 by default, 0..100 each, normalized over their total of 115 into a 0..1 safety score used by the automatic safe-zone assigner; comfort values area size plus buildings, beds, items and food, an area with an enemy inside is multiplied by 0.25 and is never safe, and equal scores tie-break by more food, then more comfort, then list order), `Equipment system`, `Profiles`, `Diagnostics` (log categories including `Safe zones`, dense-rank spike) and `Danger zone` (`Reset config mod all`, two-step confirmation; pawn priorities are untouched). The **Rules** tab sections are `Work types and order`, `Recommendation pins` (with `Prioritize low-level passion over work without skill`), `Recommendation passion weights` and `Split / Merge / Order`.
11. Restart RimWorld as a safe boundary. Saved actions also apply through the startup pipeline immediately where possible.