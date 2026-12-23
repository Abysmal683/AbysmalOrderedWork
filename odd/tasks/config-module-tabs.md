# Config module tabs

Goal: split the monolithic General config page into module-centered tabs (General, Clothing/Equipment, WorkType, Scheduler/Focus, Zones/Safe zones, Advanced/Diagnostics) so each disable-able or dedicated module is centralized, less information is shown at once, and the user finds exactly what is needed.

Status: planned
Test runner: `scripts/verify.ps1` and `Tests/OrderedWork.Tests`
Related: `odd/tasks/config-panels-components.md` (panel extraction), `odd/tasks/config-localization.md` (Config text keys), `odd/tasks/schedule-focus.md`, `odd/tasks/zones-unification.md`, `odd/tasks/log-categories.md`

## Specs

- S1: User request (verbatim, 2026-12-23): "tambien como nuevo task o agrupado a uno parecido, en config mod, quiero agregar nuevas pestañas. con el fin de centralizar cada modulo desactivable o dedicado, por ejemplo el modulo de clothes system, modulo de worktype, modulo de shelduler, modulo de zones, avanzados y generales. asi es menos informacion de golpe y se busca justo lo que se necesita."
- S2: Each tab centralizes one disable-able or dedicated module; its module master switch (where one exists) is the first setting of that tab.
- S3: No setting key, `ExposeData` scribe name, save format or default value changes; existing saves load unchanged.
- S4: Tab selection and per-tab scroll offsets are session UI state only; never scribed to `OrderedWorkSettings` and never persisted to JSON.
- S5: Tab labels, section headers and tooltips use EN/ES/ES-LatAm keys via `ConfigText` (no hardcoded user-facing strings); existing keys stay stable.
- S6: Tab content reuses the existing helpers (`DrawSettingsSection`, `DrawSettingsSlider`, `DrawLogCategory`, `DrawSafeZoneWeightSlider`, `ConfigText`, `UiButtonBar`, `UiSpacing`, `OrderedTabStrip`); no duplicate config-drawing helpers.
- S7: Every tab scrolls inside the existing settings scroll body without adding per-frame work, logs or disk reads.
- S8: `Reset config mod all` keeps one global two-step confirmation; its scope is stated explicitly (whole mod, not the current tab) and existing behavior of untouched fields is not silently changed.

## Current state

`Source/OrderedWorkMod.cs`:
- The Mod settings window already has a session-only tab field `settingsTab` (default `TabRules = 0`), drawn by `DrawSettingsTabs` in `Source/Mod/OrderedWorkMod.RulesUI.cs` through `Ui/Shared/OrderedTabStrip.cs` (`TabDrawer.DrawTabs`).
- The strip has only two tabs today: `Rules` (index 0) and `General` (index 1). Switching tabs calls `ResetEditorUiState()`.
- One shared `scroll` vector and one `settingsContentHeight` measure drive a single outer `Listing_Standard` scroll body for whichever tab is selected. Changing tab keeps the previous scroll offset.

`Source/Mod/OrderedWorkMod.GeneralTab.cs` (`DrawGeneralTab`) draws one long `Listing_Standard` with collapsible sections in this order:
- `general-core` (General): restart notice, mod version, `Auto recommend new colony`, `Keep orders for destroyed pawns`.
- `general-work-control` (Work Control): `Auto-hide scrollbars`, `Show Work Control drag slot body`, `Show Work Control zone column`, `Focus priority columns` slider (1..8).
- `general-safezones` (Safe zones): `Enable safe zones (global default)` via `SafeZoneStore.CopyDefaultEnabled`/`SaveDefaultEnabled` (mirrors the persisted global default), info line, five weight sliders (danger, temperature, environment, comfort, distance).
- `general-equipment` (Equipment system): `Enable equipment system` master toggle; when enabled: `Search whole map outside work`, `Search radius` (5..80), `Anchor search margin` (0..100%), `Anchors explored` (1..10), `Warn about overlapping dressing anchors`, `Show dressing search areas` (`equipmentDebugSearchAreas`), 3-state `Hunting policy: Vanilla / Search ranged / Melee fallback` segmented control (`DrawHuntingWeaponMode`), 3-state `Automatic primary/tool` control (`DrawPrimaryControlMode`) plus status line (`PrimaryControlStatusText`), `Lock manually equipped primary`, `Show apparel drag slot body`. When disabled: disabled-search-area notice.
- `general-profiles` (Profiles): `ProfilesPanel` draw.
- `general-diagnostics` (Diagnostics): ten `DrawLogCategory` checkboxes (Work Control, Schedule/focus, Stores, Passion/VSE, Equipment lifecycle, Equipment search/anchors, Equipment verbose diagnostics, Safe zones, Config mod, Harmony) and the dense-rank spike button/notice (`ApplyTestDenseRank`).
- `general-danger` (Danger zone): `Reset config mod all` two-step confirmation calling `ResetAllSettings`, plus backup warning.

`ResetAllSettings` (`Source/OrderedWorkMod.cs`) currently resets `autoRecommendNewColony`, `autoHideScrollbars`, `keepDestroyedPawnOrders`, `allowEmptyOrigin`, `workControlHeight`, `prioritizeLowSkillPassion`, `logCategories`, `skillFilter*`, `lockManualPrimary`, `recommendationPins`, `workTypeColors`, `passionWeights`, rebuilds the active profile from `reference.json`, clears editor drafts and messages. It does not reset `equipmentEnabled`, equipment search/anchor settings, primary mode, safe-zone weights or `focusPriorityColumns`.

`Source/Mod/OrderedWorkMod.RulesTab.cs` (`DrawRulesTab`) draws the Rules tab sections: `Work types and order`, `Recommendation pins` (`prioritizeLowSkillPassion`, pin reorder/add), `Recommendation passion weights`, `Split / Merge / Order` (`DrawAllowEmptyOriginToggle`, `SplitMergePanel`).

`Source/Config/OrderedWorkSettings.cs` persists (scribe keys must not be renamed):
- `autoRecommendNewColony`, `autoHideScrollbars`, `keepDestroyedPawnOrders`, `allowEmptyOrigin`, `workControlHeight`, `workControlDragSlotBody`, `workControlZoneColumn`, `workControlZoneColumnVersion`, `focusPriorityColumns`, `prioritizeLowSkillPassion`
- `equipmentEnabled`, `equipmentIdleWholeMap`, `equipmentSearchRadius`, `equipmentAnchorSearchMarginPercent`, `equipmentAnchorSearchCount`, `equipmentPrimaryMode` (+ legacy read-only `equipmentAutoPrimary`, `equipmentDeferWeaponsToSidearms` migration), `huntingWeaponMode` (+ legacy read-only `allowMeleeUnarmedHunting` migration: true -> `MeleeFallback`, false/absent -> `SearchRanged`; default `SearchRanged`; new configs write only the mode), `equipmentAnchorOverlapWarning`, `equipmentDebugSearchAreas`, `equipmentApparelDragGap`, `lockManualPrimary`
- `logCategories`, `skillFilterLevel`, `skillFilterPassion`, `skillFilterExpertise`, `skillFilterMods` (read by `WorkPanel` skill filter, not rendered in the Mod settings window today)
- `recommendationPins`, `passionWeights`, `workTypeColors` (managed through `WorkTypeColorRegistry`, not drawn in the Mod settings window)
- `safeZonesEnabled` (global default enabled flag mirrored through `SafeZoneStore`) and `safeZoneDangerWeight`, `safeZoneTemperatureWeight`, `safeZoneEnvironmentWeight`, `safeZoneDistanceWeight`, `safeZoneComfortWeight` (clamped through `SafeZoneWeights`).

Other facts that constrain the mapping:
- No Mod settings fields exist for Personal or Jobs; those are runtime/pawn-inspect features. No schedule/focus settings exist beyond `focusPriorityColumns`; schedule presets live in profile/runtime data, not `OrderedWorkSettings`.
- `Follow map view` is a session-only Zone Manager switch (`Dialog_ZoneManager`), not a persisted Mod setting.
- Cleanup/PUAH has log scopes only, no dedicated settings fields.
- `docs/how-to/configure-work-rules.md` documents the current General tab sections and the Rules tab; it must be updated with the new tab layout.
- `odd/tasks/config-panels-components.md` tracks extracting config panels out of `OrderedWorkMod` (Profiles, WorkOrderRules, OrderEditor, SplitMerge). This task owns the tab shell and section placement; extracted panels keep their own state.

## Design

Tab bar:
- Keep the existing `OrderedTabStrip.Draw` strip and replace the 2-label array with a module tab list; keep `settingsTab` in `OrderedWorkMod` as session UI state (default the first tab). Reuse `UiSpacing` for the strip/body gap; no new tab control class unless `OrderedTabStrip` cannot express the layout.
- Keep one outer `Listing_Standard` scroll body per tab, but give each tab its own session scroll offset (array/dictionary keyed by tab index) and its own measured content height so switching tabs does not inherit another tab's scroll position. Keep `maxOneColumn = true` and the existing measured-height approach.
- Every tab uses the same collapsible `DrawSettingsSection` helper with globally unique section keys (keep existing `general-*`/`work-order`/`recommendation-*`/`split-merge-order` keys stable so collapsed state and keys do not collide). Module master switches are the first row inside the tab, before other sections.

Proposed tab mapping (T1 produces the authoritative inventory/mapping table; no new settings are invented):

- **General** (EN/ES/ES-LatAm labels): core toggles (`Auto recommend new colony`, `Keep orders for destroyed pawns`), restart notice/version, `Profiles`, `Danger zone` reset-all with explicit whole-mod wording and backup warning.
- **Clothing / Equipment**: `Enable equipment system` master toggle at top; when enabled: search whole map outside work, search radius, anchor margin, anchors explored, anchor overlap warning, 3-state hunting policy (`huntingWeaponMode`: Vanilla / Search ranged / Melee fallback, default Search ranged; replaces `allowMeleeUnarmedHunting` with migration in `odd/tasks/safe-zone-hunting-refinement.md` B2), primary/tool mode and status line, lock manual primary, apparel drag slot body; when disabled the existing inactive notice.
- **WorkType**: work type order, recommendation pins (`prioritizeLowSkillPassion`, pins), passion weights, split/merge/order. This tab absorbs the current Rules tab content so there is no duplicate or empty tab; T1 decides whether the label stays "Rules" or becomes a WorkType label, and whether any work-type/equipment-set/color settings that do not exist in Mod settings stay out (no fake controls). Existing Rules keys stay valid.
- **Scheduler / Focus**: `Focus priority columns` slider (moved from the Work Control section). T1 checks whether any other persisted scheduler/focus setting exists; none are invented. Per-tab note that schedule presets/editors stay in their existing panels.
- **Zones / Safe zones**: `Enable safe zones (global default)` via `SafeZoneStore` first, info line, five safe-zone weight sliders. `Follow map view` stays in the Zone Manager as a session switch; no setting is moved or added.
- **Advanced / Diagnostics**: log categories block (all ten `DrawLogCategory` toggles with tooltips), verbose diagnostics hint, `Show dressing search areas` debug overlay, anchor/search defaults and margins that T1 classifies as advanced defaults (T1 resolves overlap with the Clothing/Equipment copy so each setting appears exactly once; the split rule is: behavior settings live with their module, debug/verbose/advanced defaults and margins live here), dense-rank spike.

Evaluation of other groups:
- Personal/Job have no Mod settings fields; no tabs are created for them.
- Profiles stay in General because they are global configuration state; if T1 finds ProfilesPanel too tall, it can remain a collapsible section inside General rather than a separate tab.
- Existing setting keys, defaults, clamp/migration logic and `ExposeData` stay untouched; no field is added to `OrderedWorkSettings` for tab state.
- Reset semantics: keep `ResetAllSettings` as one global reset, move it to the General tab (Danger zone) with wording stating it resets the whole mod across all tabs and does not touch pawn work priorities; T1 documents the exact list of fields reset and leaves current reset scope unchanged unless a follow-up task explicitly changes it (no per-tab reset in this task).
- If section drawing grows, move tab-specific draw methods into a dedicated partial file (for example `OrderedWorkMod.SettingsTabs.cs`) reusing the existing helpers; leave `ProfilesPanel`, `SplitMergePanel`, `WorkOrderRulesPanel`, `OrderEditorPanel` ownership unchanged.

## Tasks

- T1: Settings inventory + tab mapping spec table (every GeneralTab/Rules setting to its tab and master switch, verify no duplicates; no behavior change). Route hints: `Source/Config/OrderedWorkSettings.cs`, `Source/Mod/OrderedWorkMod.GeneralTab.cs`, `Source/Mod/OrderedWorkMod.RulesTab.cs`, `docs/how-to/configure-work-rules.md`. Commit `<pending>`.
- T2: Tab framework + move all GeneralTab/Rules sections into module tabs with module master switches at top, per-tab scrolling and scroll state, consistent section headers, preserving keys/defaults/Reset semantics. Route hints: `Source/OrderedWorkMod.cs`, `Source/Mod/OrderedWorkMod.RulesUI.cs`, `Source/Mod/OrderedWorkMod.GeneralTab.cs`, optional `Source/Mod/OrderedWorkMod.SettingsTabs.cs`, `Source/UI/Shared/OrderedTabStrip.cs`. Commit `<pending>`.
- T3: Localization EN/ES/ES-LatAm for tab labels/section titles/tooltips + docs (`docs/how-to/configure-work-rules.md`, `docs/reference/save-and-config.md`, features docs) + pure tests for tab mapping/ordering if extracted to `OrderedWork.Core` (`Tests/OrderedWork.Tests/Program.cs`, `Languages/*/Keyed/OrderedWork.Config.xml`). Commit `<pending>`.
- T4: `pwsh scripts/verify.ps1`, runtime tab navigation/scroll/reset check, docs sync (test counts, review doc pointers). Route hints: `scripts/verify.ps1`, `odd/tasks/config-module-tabs.md`, `docs/how-to/configure-work-rules.md`. Commit `<pending>`.

## Log

- L1: "tambien como nuevo task o agrupado a uno parecido, en config mod, quiero agregar nuevas pestañas. con el fin de centralizar cada modulo desactivable o dedicado, por ejemplo el modulo de clothes system, modulo de worktype, modulo de shelduler, modulo de zones, avanzados y generales. asi es menos informacion de golpe y se busca justo lo que se necesita."
- L2: Preparation note. Created the task document from the verified current implementation (`Source/Config/OrderedWorkSettings.cs`, `Source/Mod/OrderedWorkMod.GeneralTab.cs`, `Source/Mod/OrderedWorkMod.RulesTab.cs`, `Source/Mod/OrderedWorkMod.RulesUI.cs`, `Source/OrderedWorkMod.cs`, `Source/Mod/OrderedWorkMod.Helpers.cs`, `docs/how-to/configure-work-rules.md`) and linked it from `odd/tasks/config-panels-components.md`. No code, localization or key changes; status planned.
