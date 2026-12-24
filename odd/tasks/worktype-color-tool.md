# Worktype and quality color customization tool (planned)

## Status
Planned — expanded by [measures-aesthetics.md](measures-aesthetics.md) S7 (T6). Originally requested while switching worktype cards from left accent strip to color fill; preserved below.

**Storage hook ready (T5):** `OrderedWorkSettings.qualityColors` (`List<QualityColorEntry>`, Scribe key `qualityColors`, entry fields `quality`/`r`/`g`/`b`, clamped on load, missing key loads as empty overrides = default palette) and `QualityColorRegistry.Invalidate()` exist for the future config color tool. This task still owns the Mod Config color UI for both quality colors and WorkType colors; no config UI has been built yet.

## Original spec (preserved)
Allow the player to change the worktype card color (passion/skill tint or custom per-worktype color) via a small tool and apply it to all cards consistently (palette, Work tab, scheduler/focus). Evaluate storing per-save/per-config overrides, reset to default, and apply-to-all.

## Expanded scope (measures-aesthetics S7 / T6)
- Provide color customization in **Mod Config** (not a daily-use in-panel action) for multiple aesthetic elements:
  - **Quality colors** (the S6 clothing/equipment quality recognition system).
  - **WorkType colors** (the existing worktype tint/color system, including saved `workTypeColors` and default palette).
- Persisted settings with documented defaults and whole-mod reset coverage:
  - persisted color values in Mod Settings (per project config policy; `OrderedWorkSettings` + Scribe, written by existing profile/reset paths where applicable),
  - default palette per quality and WorkType,
  - reset-to-default per color and reset-all for the color section,
  - reset/backwards compatibility: old configs without the new color fields keep defaults; existing `workTypeColors` values stay valid.
- Player-facing editing experience:
  - a color picker/swatch control for each quality and each WorkType row,
  - live previews/swatches showing the chosen color on representative cards/rows/equipment visuals before closing,
  - explanation/consequence copy and tooltip noting that these are Mod Config aesthetic settings (not daily panel controls) and which screens use each color.
- Integration:
  - quality colors feed the S6 quality visual system in clothing/equipment screens;
  - WorkType colors feed palette, Work tab, scheduler/focus and Work Control cards consistently using the shared color rules (no duplicate color resolution paths);
  - localization keys in EN/ES/ES-LatAm parity with no hardcoded labels; docs and tests updated.
- Related links: [measures-aesthetics.md](measures-aesthetics.md), [equipment-settings.md](../../docs/reference/equipment-settings.md), [ui-layout-rules.md](../../docs/reference/ui-layout-rules.md).

## Log
- L1 (historical): Created as a future task while moving worktype cards from a left accent strip to color fill; original spec evaluated per-save/per-config overrides, reset-to-default and apply-to-all.
- L2 (measures-aesthetics T1): Status remains planned; expanded via measures-aesthetics S7/T6 to Mod Config customization for both quality colors (S6) and WorkType colors, with persisted settings, defaults/resets, previews, color picker and reset-to-default. Original spec preserved above; no implementation started.
- L3 (measures-aesthetics T5): Persisted quality override storage hook added (`OrderedWorkSettings.qualityColors`, `QualityColorEntry`, Scribe key `qualityColors`, load clamp, missing -> empty overrides) plus `QualityColorRegistry.Invalidate()` for future config saves. No config UI built; this task still owns the Mod Config color editor for quality colors and WorkType colors.
