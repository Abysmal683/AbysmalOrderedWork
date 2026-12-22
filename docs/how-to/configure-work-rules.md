---
title: configure-work-rules
owner: TBD
sources:
  - docs/how-to/configure-work-rules.md
verified: 9ba4402
status: stale
---

# How to configure work rules

Last reviewed: **2026-12-22** (Zone Manager, safe-zone weights, Work Control zone column setting/default, zones/safe zones through Round 45; Round 46: per-pawn per-map override blocks with `enabledOverride`, normal-zone principal inheritance; Round 47: linked maps model replaces source-map inheritance — shared per-save safe config independent of any map, per-map link override, `UiMiniCheck` next to map selectors, `Shared`/`Unique for this map` scope, scope picker without source heirs and disabled resets, pawn shared normal-zone assignment with per-map overrides (schema 8), Details cleanup; suite 288).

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
10. Settings are grouped into collapsible sections (all expanded by default; click a section header to collapse it). The **General** tab sections are:
    - `General`: `Auto recommend new colony`, `Keep orders for destroyed pawns`.
    - `Work Control`: `Auto-hide scrollbars`, `Show Work Control drag slot body` (default on; off shows the insertion line on Work Control drags and keeps the source card visible), and `Show Work Control zone column` (default **on**; older configs migrate to on and explicit off is preserved; adds the per-pawn zone column with its `Apply to all` header and mirrors the top-bar `Zone column` toggle).
    - `Safe zones`: `Enable safe zones (global default)` checkbox and the five safe-zone weight sliders. The checkbox reads/writes the per-save shared enabled default (`safeZoneDefaultEnabled`) through `SafeZoneStore`, seeded once from legacy ModSettings `safeZonesEnabled` (default **off**), and notifies the safe-zone service. It is the default for linked maps/pawns; explicit per-map and per-pawn enabled overrides keep their own value and explicit `On` works even with the shared default off. The Zone Manager left panel runs map row (map selector + 16 px link check + session-only default-OFF `Follow map view` switch), search/`New`, zone actions, zone list, then Safe zones. The Safe zones header has one 22 px row allocated dynamically between the title (preferred width, minimum 56 px, bold-measured) and the unified scope control (normal-measured); the control shows `Shared` or `Unique for this map` and opens the standard `Dialog_SafeZoneScopePicker` with the link/override toggle and two-phase resets `Reset everything`, `Reset all pawn overrides`, `Reset pawn overrides on this map` and `Reset all map overrides`, each disabled when its layer has nothing to reset. There is no source-map selector, fallback warning or source-heir list. `Add (n/5)` opens the candidate picker and the `Safe zones: On/Off` switch follows the map link (shared default for a linked map, unique enabled default for an unlinked map). One per-save shared config (`safeZoneNames` max 5 + `safeZoneDefaultEnabled`) is independent of any map; maps are linked by default, any map can be unlinked into an isolated override (`SafeZoneMapOverride`), and `PrepareMapEdit` never auto-creates an override. Safe-zone rows remove by right-click only (double-click no longer removes; no hover ×). The Details Zone module uses the same linked model: left Zone column has the normal-zone link check next to the map selector (`Linked` / `Unique for this map`), `Clipboard` (shared normal zone + per-map overrides + per-map own safe list/enabled state) and a two-phase `Reset overrides` disabled when the pawn has nothing to reset; right Safe zones has `Inheriting`/`Own` opening `Dialog_PawnZoneScopePicker` (override toggle + two-phase map-scoped pawn reset); when Own, scope, enable and reset share one row and reset is disabled when nothing can reset on that map; no read-only `Inherited: On/Off` card. Normal zones use one per-pawn shared assignment (`hasSharedNormalZone`/`sharedNormalZoneUnrestricted`/`sharedNormalZoneArea`, policy schema 8) inherited by linked maps by area name plus per-map overrides (`zones[]` holds overrides only, explicit Unrestricted included); `Reset overrides` clears overrides while keeping the shared base. The five safe-zone weights default to danger 40, temperature 25, environment 15, comfort 15 and distance 20 (0..100 each, normalized over total 115): comfort values area size plus buildings, beds, items and food, an enemy inside multiplies the score by 0.25 and is never safe, and equal scores tie-break by more food, then more comfort, then list order. Per-pawn per-map safe lists live on `PawnSafeZoneList` (schema 8; legacy pawn-wide safe-zone fields migrate once to loaded-map entries and stay fallback); the legacy shared `safe-zones.json` is read-only and migrated once per save.
    - `Equipment system`: equipment toggles, search radius/margin/anchors, apparel drag slot body.
    - `Profiles`.
    - `Diagnostics`: log categories including `Safe zones` (`OrderedWorkLogCategory.SafeZone`, bit 128), dense-rank spike.
    - `Danger zone`: `Reset config mod all` with two-step confirmation; pawn priorities are untouched.
    The **Rules** tab sections are `Work types and order`, `Recommendation pins` (with `Prioritize low-level passion over work without skill`), `Recommendation passion weights` and `Split / Merge / Order`.
11. Restart RimWorld as a safe boundary. Saved actions also apply through the startup pipeline immediately where possible.
