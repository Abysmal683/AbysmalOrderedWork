# Worktype and quality color customization tool (in progress)

## Status
In progress — WorkType colors and skill capacity colors are implemented in Config Mod (shared `Dialog_ColorWheelPicker`, WorkType row swatches + `WorkTypeColorRegistry` reset helpers, `skillTintColors` + pure `SkillTintRules` + `WorkTypeTintRegistry`). Quality color config UI and the remaining background elements are next. Originally requested while switching worktype cards from left accent strip to color fill; preserved below.

**T5 hook:** `OrderedWorkSettings.qualityColors` (`List<QualityColorEntry>`, Scribe key `qualityColors`, entry fields `quality`/`r`/`g`/`b`, clamped on load, missing key loads as empty overrides = default palette) and `QualityColorRegistry.Invalidate()` exist for the future quality config UI; no quality config UI has been built yet.

**Implemented (T6 slice 1):** `workTypeColors` overrides are editable from the existing Work types and order rows; `skillTintColors` overrides are editable from the new WorkType → `Skill capacity colors` section; both reset helpers and whole-mod reset coverage are in place (suite 362).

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
- L4 (measures-aesthetics T6 slice 1): WorkType + skill capacity colors implemented. Shared `Source/UI/Dialogs/Dialog_ColorWheelPicker.cs` extracts the area color picker (`Dialog_ColorPickerBase` HSV wheel + palette, opaque colors) for area colors, WorkType colors, skill capacity colors and later quality colors; `Dialog_ZoneColorPicker` removed from `Dialog_ZoneManager.List.cs` and the area picker uses the shared class. Work types and order rows show an 18 px live color swatch left of the drag handle: left-click opens the shared wheel and persists through `WorkTypeColorRegistry.SetOverride`; right-click calls new `ClearOverride` to reset to the deterministic hash default; tooltip explains both; `ClearAllOverrides`/`HasAnyOverride`/`Invalidate` added; `Reset WorkType colors` appears in the section when overrides exist; reorder drag/drop, hidden right-click, Changed label and handle stay intact. `skillTintColors` (`List<SkillTintColorEntry>`, Scribe key `skillTintColors`, defaults empty) stores stop 0..4 + r/g/b clamped on load; pure `SkillTintRules`/`SkillTintPalette` (Lowest/Low/Mid/High/Above cap matching `WorkTypeTint`, overrides clamped, smooth progress + overcap evaluation) with `WorkTypeTint` palette overloads; `WorkTypeTintRegistry` (`Invalidate`, `GetColor`, `SetOverride`, `ClearOverride`, `ClearAllOverrides`, `HasAnyOverride`, `Evaluate`) drives `WorkTypeColorRules.ForValues` so Work Control/WorkPanel/palette/Focus borders update live; `UiColors.Overcap` removed. Config Mod WorkType tab adds collapsible section `Skill capacity colors` (`SettingsTabs.SkillTintColorsSection = "skill-capacity-colors"`) listing the five stops with click wheel / right-click reset / reset-all when overrides exist. `OrderedWorkMod.ResetAllSettings` clears `workTypeColors`, `skillTintColors` and `qualityColors` and invalidates the three registries. EN/ES/ES-LatAm keys added with 0 dead keys. Test-first: `TestSkillTintDefaultsMatchWorkTypeTint`, `TestSkillTintOverridesClampAndDynamic` observed RED then GREEN; `TestSkillTintSettingsAndUiWiring` plus updated `TestSettingsTabMapping` pass; suite 362. `pwsh scripts/verify.ps1` passed: build 0 warnings / 0 errors, 362/362 tests, localization 0 errors / 0 warnings. No commit/DLL copy. Remaining: quality color config UI (using the shared picker and `QualityColorRegistry.Invalidate()` on save) and any remaining background elements.
