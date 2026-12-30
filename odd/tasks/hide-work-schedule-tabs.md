# Hide Work / Schedule main tabs (optional switches)

Status: Implemented — T1–T4 complete and verified (2026-12-30, suite 524→526, build 0 warnings/0 errors, localization 0 errors/0 warnings); in-game runtime validation pending.
Test runner (when implemented): `scripts/verify.ps1` and `Tests/OrderedWork.Tests`
Related: `odd/tasks/mod-suite-roadmap.md` (suite split and next modules), `odd/tasks/module-master-switches.md` (existing persisted switches and hidden-module pattern), `odd/tasks/config-module-tabs.md` (Config Mod settings tabs)

## Specs

- S1: User request (verbatim clause):

```
algo que se me olvido pedirte, es meter 1 task mas, que es la opcion de ocultar work y sheduler si el jugador quiere, como switch apagado en termino de que no oculta. ya que hay mods que tambien buscan aveces modificar eso. pero si no es el caso, ofrecer poder reducir las entradas puede ser util.
```

- S2: Add two independent persisted Config Mod switches: `Hide Work` in the Config Mod → WorkType tab for the vanilla `Work` main tab and `Hide Schedule` in the Config Mod → Scheduler tab for the vanilla `Schedule` main tab. Both switches are always visible (no master gate) and default OFF, and OFF means "do not hide" (vanilla tabs remain visible). Turning either switch ON hides only that vanilla main tab.
- S3: Our own `WorkControl` main tab (`Defs/MainButtonDefs/WorkControl.xml`, `defName` `WorkControl`, order 15) stays visible regardless of either switch. Neither switch hides, disables, or reorders `WorkControl`.
- S4: Hiding is presentation-only. Toggle the vanilla main-tab button visibility through `MainButtonDef.buttonVisible` or the equivalent safe runtime mechanism verified against the RimWorld assembly. Never delete, rename or replace vanilla `MainButtonDef` defs (`Work`, `Schedule`), their `tabWindowClass`, or any other defs. Never block or conflict with other mods that patch the Work/Schedule tabs; the underlying vanilla tabs, windows, hotkeys and patch behavior remain intact so another mod can still open or patch them.
- S5: Reversible at runtime: turning a switch OFF again (or resetting config) restores the vanilla button visibility immediately. Restore state on uninstall/load without the mod as well. Handle missing `Work`/`Schedule` defs safely (no exception, no error log per frame); if a def is absent there is nothing to hide.
- S6: No save-data changes: no changes to existing `ExposeData`/scribe keys, defaults, save schema, or stored vanilla data. New switches are ordinary persisted settings (with a version/default migration if a settings-version field is added) and do not alter existing setting keys.
- S7: Hotkey behavior is per-tab and silent: while `Hide Work` is ON the vanilla `Work` main-tab hotkey (F1 by default, i.e. whatever `MainButtonDef.hotKey` currently binds) is suppressed, and while `Hide Schedule` is ON the `Schedule` hotkey (F2 by default) is suppressed; all other main-tab hotkeys are untouched. No message is shown, no crash occurs, and a missing def is a no-op. The def's `hotKey`/`KeyBindingDef` stays assigned so rebinding remains intact, `MainTabsRoot.ToggleTab` still opens the window for other mods (S4), and switching OFF restores hotkey opening immediately. If a hidden tab is the current open tab when its switch turns ON, it is closed.
- S8: No impact on the Work Control Details dialog's own Work and Schedule tabs (`Dialog_WorkControlDetails`). Those are internal editor modules, not the vanilla main tabs, and must remain fully functional and visible.
- S9: Tests: pure rule tests for the new switches/defaults/visibility mapping/resolution and source-guard tests proving no vanilla def replacement/deletion, no `WorkControl` hiding, and reversible application. Localization EN/ES/ES-LatAm keys for labels/tooltips (and Config Mod placement matching the existing one-keyword tab layout). Verification: build 0 warnings/0 errors, tests pass, localization parity, and a runtime manual checklist.
- S10: Keep the switch controls in the existing Config Mod settings structure (confirmed placement: `Hide Work` first row of the Config Mod → WorkType tab, `Hide Schedule` top-level row of the Config Mod → Scheduler tab, both outside collapsible sections and always visible); reuse existing helpers (`DrawSettingsSection`, `UiCheckboxRow.Draw`, `ConfigText`, existing per-tab/scroll architecture) and add no new section keys, no per-frame work, logs or disk reads.

## Current relevant facts

- `Defs/MainButtonDefs/WorkControl.xml` defines our `MainButtonDef` `WorkControl` with `tabWindowClass` `AbysmalOrderedWork.UI.MainTabWindow_WorkControl`, order 15.
- Vanilla main-tab `defName`s verified in RimWorld Core `MainButtons.xml`: `Work` and `Schedule`.
- `Source/Harmony/WorkTabViewPatch.cs` currently only postfixes `MainTabWindow_Work.DoWindowContents` to add the "View: Draw" button that opens `WorkControl`; it does not hide or replace tabs.
- Existing persisted settings live in `Source/Config/AbysmalOrderedWorkSettings.cs`; Config Mod tabs/settings live under `Source/Mod/AbysmalOrderedWorkMod.SettingsTabs.cs` / related tab partials (`Source/Mod/AbysmalOrderedWorkMod.RulesTab.cs`, `Source/Mod/AbysmalOrderedWorkMod.GeneralTab.cs`).
- Persisted switch conventions and hidden-module behavior precedent: `odd/tasks/module-master-switches.md`.
- Design decision (user, final placement, see L4 and `## Design (T1)`): `Hide Work` in Config Mod → WorkType tab, `Hide Schedule` in Config Mod → Scheduler tab, two independent always-visible switches default OFF. This supersedes the earlier L3 Config Mod → General placement note.

## Design (T1)

Recorded 2026-12-30 from the owner go-ahead in L4. T1 is evaluation and design only: this section plus the spec/status/checklist edits are the only changes (no source, UI, settings, tests or localization edited).

### Owner decisions

- Placement (supersedes L3): `Hide Work` switch in Config Mod → WorkType tab; `Hide Schedule` switch in Config Mod → Scheduler tab.
- Display: two independent switches, always visible (no master gate); both default OFF = nothing hidden (vanilla).
- Intent: coexist with other mods that hide `Work`/`Schedule`; only when the player enables a switch does our mod hide that vanilla main-tab entry.

### RimWorld API evidence

Tooling used: `pwsh 7` + `System.Reflection.Metadata` (`PEReader` / `MetadataReader`) metadata dumps against `D:\SteamLibrary\steamapps\common\RimWorld\Assembly-CSharp.dll` (the default `RimWorldDir` in `Source/AbysmalOrderedWork.csproj:12`), plus a small IL disassembler compiled in-process with `Add-Type` to dump the relevant method bodies and a field-usage scan of all method bodies. `ilspycmd`, `monodis` and `ildasm` are not installed; `strings` was only an initial lead (`buttonVisible` present) and every conclusion below was verified from metadata/IL.

- `RimWorld.MainButtonDef` (base `Verse.Def`) declares a public **field** `public bool buttonVisible` (metadata field signature `06 02` = FIELD bool), not a property or `Visible`/`ShouldShow` member. Its `.ctor` sets `buttonVisible = true` (IL_0010-0016). Other relevant public fields: `Type workerClass` (ctor default `MainButtonWorker_ToggleTab`, IL_0001-000B), `Type tabWindowClass`, `int order`, `KeyCode defaultHotKey`, `KeyBindingDef hotKey`, `bool canBeTutorDenied` (default true), `bool validWithoutMap`, `bool minimized`, `bool closesWorldView`, `bool validWithClassicIdeo` (default true). `Worker` and `TabWindow` are public lazy properties (`workerInt`/`tabWindowInt`).
- `RimWorld.MainButtonWorker` declares `public virtual bool Visible { get; }` (`get_Visible`): returns false for classic ideo when `!def.validWithClassicIdeo`, otherwise returns `def.buttonVisible` (IL_0022-002D). It also declares `public virtual bool Disabled { get; }`, `public virtual void DoButton(Rect)`, `public virtual void InterfaceTryActivate()`.
- `RimWorld.MainButtonsRoot` (`private List<MainButtonDef> allButtonsInOrder`, private `VisibleButtonsCount` property, `public void MainButtonsOnGUI()`, `public void HandleLowPriorityShortcuts()`, `private void DoButtons()`) draws each button only when `def.Worker.Visible` is true (`DoButtons` IL_0018-001D and IL_00B7-00BC). `MainButtonsOnGUI` calls `DoButtons()`, then loops `allButtonsInOrder` and for each def checks only `!def.Worker.Disabled && def.hotKey != null && def.hotKey.KeyDownEvent`, calls `Event.current.Use()` and `def.Worker.InterfaceTryActivate()` (IL_0018-009B); it does **not** check `Visible`/`buttonVisible`. `HandleLowPriorityShortcuts` delegates to `MainTabsRoot.HandleLowPriorityShortcuts` and handles only cancel/world shortcut logic, no per-def hotkeys.
- Field usage scan (all method bodies in `Assembly-CSharp.dll`): `MainButtonDef.buttonVisible` is written only in `MainButtonDef::.ctor` and read only in `MainButtonWorker::get_Visible` (0x7B) and `MainButtonsRoot::get_VisibleButtonsCount` (0x7B); no vanilla runtime code mutates it and the private `VisibleButtonsCount` getter is not called by the other `MainButtonsRoot` methods. `MainButtonDef.hotKey` is read in `MainButtonsRoot::MainButtonsOnGUI` and written only in the implied-key-binding iterator (`<ImpliedKeyBindingDefs>d__1::MoveNext`).
- `RimWorld.MainTabsRoot`: `public MainButtonDef OpenTab { get; }` (reads the `MainTabWindow.def` on `Find.WindowStack`), `public void ToggleTab(MainButtonDef def, bool playSound)` toggles with no visibility check, `MainButtonWorker_ToggleTab.Activate()` calls `Find.MainTabsRoot.ToggleTab(def, true)`. `RimWorld.MainButtonDefOf` has static fields Inspect, Architect, Research, Menu, World, Quests, Factions, Ideos only (no `Work`/`Schedule`), so defs are resolved via `DefDatabase<MainButtonDef>.GetNamedSilentFail("Work"|"Schedule")` (same pattern as `Source/UI/MainTab/WorkControlTop.cs:93`).
- Vanilla data `D:\SteamLibrary\steamapps\common\RimWorld\Data\Core\Defs\Misc\MainButtonDefs\MainButtons.xml`: `Inspect` already uses `<buttonVisible>false</buttonVisible>` (`:5-8`), so `buttonVisible` is a supported data-level switch; `Work` (`:21-29`) is `order 10`, `defaultHotKey F1`, `tabWindowClass MainTabWindow_Work`; `Schedule` (`:31-40`) is `order 20`, `defaultHotKey F2`, `tabWindowClass MainTabWindow_Schedule`. Neither sets `workerClass`, so both use the default `MainButtonWorker_ToggleTab`.
- Repo reflection precedent: the repo already reflects into RimWorld members (`Source/Harmony/WorkGiverOrderPatch.cs:17-18` `AccessTools.FieldRefAccess`, `Source/Harmony/EquipmentPreWorkPatch.cs:13-14`, `Source/Services/HiddenWorkTypeService.cs:53` `Traverse`, `Source/Startup/AbysmalOrderedWorkStartup.cs:249` `typeof(WorkTypeDef).GetField("workGiversByPriority", ...)`, `Source/Startup/DynamicWorkTypeFactory.cs:100,117-120` `AccessTools.TypeByName`, `Source/Services/PassionRegistry.cs:55-60`). Existing main-tab Harmony coverage is only `Patch_WorkTab_ViewDrawButton` postfixing `MainTabWindow_Work.DoWindowContents` (`Source/Harmony/WorkTabViewPatch.cs:12-27`); nothing patches `MainButtonDef`, `MainButtonWorker` or `MainButtonsRoot` today. Patches are applied by `harmony.PatchAll(typeof(AbysmalOrderedWorkHarmony).Assembly)` under id `Abysmal683.AbysmalOrderedWork` (`Source/Harmony/AbysmalOrderedWorkHarmony.cs:20-21`).

### Chosen approach (recommended)

Presentation-only Harmony patches that **read** our settings and never mutate `MainButtonDef` / `MainButtonWorker` / `MainButtonsRoot` state:

1. Visibility (draw path): Harmony postfix on `RimWorld.MainButtonWorker.get_Visible` (`ref bool __result`). When `__result` is true and `MainTabVisibilityRules.IsHidden(defName, HideWorkTab, HideScheduleTab)` is true, set `__result = false`. `MainButtonsRoot.DoButtons` already calls `Worker.Visible` live for every def, so the button disappears on the next draw with no list rebuild or reorder.
2. Hotkey path (S7): Harmony prefix on `RimWorld.MainButtonWorker.InterfaceTryActivate` returning `false` when the same pure rule says that worker's def is hidden (the vanilla hotkey loop already consumed the key event, so the press becomes a silent no-op).

Why this and not mutating `MainButtonDef.buttonVisible`:

- `buttonVisible` is a shared public def field also loaded from XML and written/patched by other mods (vanilla's own `Inspect` def uses the XML tag), so hiding by writing it requires capturing and restoring a previous value, which can clobber another mod's later change or XML def patch and makes restoration depend on uninstall/toggle ordering. A read-only postfix composes: when our switch is OFF it never touches `__result`, so another mod's hide/show result stands exactly as before; when our switch is ON we only force false for our chosen def. `VisibleButtonsCount` (which reads `buttonVisible` directly) is private and unused by the other `MainButtonsRoot` methods.
- `get_Visible` is the exact member the draw path reads (`DoButtons` IL), and the patch body does no allocation, logging or disk read: it compares the incoming `def.defName` with two ordinals and reads two booleans from settings.
- `WorkControl` is untouched because the rule only matches exact defNames `Work` and `Schedule`; a missing def never matches (no `DefDatabase` lookup on the per-frame path), so no exception and no log spam.
- `Path:line` evidence for the chosen hook: `RimWorld.MainButtonWorker.get_Visible` (metadata method `Public, Virtual, HideBySig`), `RimWorld.MainButtonWorker.InterfaceTryActivate` (metadata method `Public, Virtual, HideBySig`; only declaration in the assembly), `RimWorld.MainButtonsRoot.DoButtons` / `MainButtonsOnGUI`.

Trade-off documented: while a switch is ON, activation through `InterfaceTryActivate` (vanilla hotkey or a mod calling it) is suppressed; `Find.MainTabsRoot.ToggleTab(def, true)` stays unpatched so other mods can still open/patch the tab and window as S4 requires, and `MainButtonDef.hotKey` stays assigned so rebinding stays intact. A mod that overrides `MainButtonWorker.Visible`/`InterfaceTryActivate` in a custom worker subclass for `Work`/`Schedule` would bypass the base-method patches; vanilla and the common def-patch/field-write approach do not.

### Restore and lifecycle plan

- Visibility is derived live from settings on every `get_Visible`/`InterfaceTryActivate` call: turning a switch OFF restores the tab and hotkey immediately, no restart, no stored state to unwind.
- No mutation of `MainButtonDef.buttonVisible`, `hotKey`, `workerClass`, `tabWindowClass`, defs, windows or `allButtonsInOrder`: loading without the mod (assembly/patches absent) or disabling the mod leaves vanilla state untouched (S5).
- Settings lifecycle: `hideWorkTab` / `hideScheduleTab` default `false`; add `Scribe_Values.Look(ref hideWorkTab, "hideWorkTab", false)` and `hideScheduleTab` as new keys only (no existing key/default/schema change, S6); add both resets to `AbysmalOrderedWorkSettings.ResetToDefaults()` (`Source/Config/AbysmalOrderedWorkSettings.cs:180-236`, also used by `ResetSettingsAfterGlobalCleanup` in `Source/Mod/AbysmalOrderedWorkMod.Cleanup.cs:36-60`) and set both `false` in `ResetAllSettings` (`Source/AbysmalOrderedWorkMod.cs:173-235`) so resetting config restores visibility.
- Transition on switch ON: if the tab just hidden is the current `Find.MainTabsRoot.OpenTab`, close it with `Find.MainTabsRoot.ToggleTab(def, false)` guarded by `OpenTab == def` (do not call `ToggleTab(def, false)` when `OpenTab != def`, because vanilla would open the tab in that case). Resolve the def only at that transition with `DefDatabase<MainButtonDef>.GetNamedSilentFail`; null means nothing to close. Track previous switch values per settings-tab draw like `DrawSchedulerFocusTab` / `DrawZonesSafeZonesTab` do for their master switches.
- Hide/disable our own Work Control "View: Numeric" entry (`Source/UI/MainTab/WorkControlTop.cs:91-98`, which calls `Find.MainTabsRoot.ToggleTab(workTab, true)` directly and would otherwise open a hidden Work tab) while `Hide Work` is ON, using the same pure rule; `WorkControl` itself stays visible (S3).

### Missing-def behavior

- Draw/hotkey patch paths only compare the incoming `def.defName` string; if `Work`/`Schedule` is absent (or the def/defName is null) the rule returns false: nothing hidden, no exception, no log.
- The transition close lookup uses `GetNamedSilentFail` and skips on null; no per-frame lookup or log.

### Hotkey decision (S7)

Per-tab, silent: `Hide Work` ON suppresses only the `Work` def's hotkey (F1 by default); `Hide Schedule` ON suppresses only the `Schedule` def's hotkey (F2 by default). The two are independent; all other main-tab hotkeys are untouched. No message is shown (the vanilla loop consumes the key event before our prefix declines activation). `MainButtonDef.hotKey` stays assigned so rebinding stays intact; turning a switch OFF restores hotkey opening immediately. No crash path exists without the def (defName comparison only). Programmatic `ToggleTab` calls remain allowed by design (S4).

### Config Mod placement (final)

- `Hide Work`: Config Mod → **WorkType** tab (`SettingsModuleTab.WorkType = 2`, `Source/Mod/AbysmalOrderedWorkMod.SettingsTabs.cs:23`), drawn by `DrawWorkTypeTab` (`Source/Mod/AbysmalOrderedWorkMod.RulesTab.cs:48`) as the first row of the tab, before the first `DrawSettingsSection` (`WorkOrderSection`). That tab has no master switch today, so this row is its first setting.
- `Hide Schedule`: Config Mod → **Scheduler** tab (`SettingsModuleTab.SchedulerFocus = 3`, `Source/Mod/AbysmalOrderedWorkMod.SettingsTabs.cs:24`), drawn by `DrawSchedulerFocusTab` (`Source/Mod/AbysmalOrderedWorkMod.SettingsTabs.cs:405`) as a top-level row immediately after the existing `Enable focus planning` master switch (`:407-420`) and before the first section (`SchedulerFocusSection`), so the module master switch keeps the first row per `odd/tasks/config-module-tabs.md` S2.
- Both rows sit outside any `DrawSettingsSection`, so they stay visible regardless of other switches or section collapse state (owner's "visibles siempre").
- Section keys: **no new section constants**; `SettingsTabs.SectionKeysByTab` (`Source/Mod/AbysmalOrderedWorkMod.SettingsTabs.cs:79-114`) stays unchanged — WorkType keeps `work-order`, `work-type-clothing-tags`, `recommendation-pins`, `recommendation-weights`, `split-merge-order`, `skill-capacity-colors`; Scheduler keeps `scheduler-focus`, `scheduler-auto-import`, `scheduler-global-presets`, `focus-auto-import`, `focus-global-presets`. Top-level module switches set the existing precedent (`equipmentEnabled` `:203`, `focusPlanningEnabled` `:407`, `zoneSystemEnabled` `:497`).
- Row helper: `UiCheckboxRow.Draw(list, ConfigText(key, fallback), ref Settings.hideWorkTab, false, ConfigText(tipKey, tipFallback))` (`Source/UI/Layout/UiCheckboxRow.cs:85-90`) followed by `list.Gap(UiSpacing.RowPadding)`, matching the existing master-switch rows; `DrawLogCategory` is not used (it is for the `logCategories` bitmask). Scroll and measured height use the existing per-tab `Listing_Standard` + `SettingsTabScrollState` (`Source/Mod/AbysmalOrderedWorkMod.SettingsTabs.cs:152-190`) with no new scroll owner.
- Names: settings fields `hideWorkTab`, `hideScheduleTab` (Scribe keys identical, default `false`, `AbysmalOrderedWorkSettings.DefaultHideWorkTab`/`DefaultHideScheduleTab` from the pure rule, static resolvers `HideWorkTab`/`HideScheduleTab` mirroring `FocusPlanningEnabled`); pure rule `MainTabVisibilityRules` in `Source/AbysmalOrderedWork.Core/` (`DefaultHideWorkTab = false`, `DefaultHideScheduleTab = false`, `WorkDefName = "Work"`, `ScheduleDefName = "Schedule"`, `IsHidableTab(defName)`, `IsHidden(defName, hideWork, hideSchedule)`, `ResolveHideWorkTab(bool?)`, `ResolveHideScheduleTab(bool?)`); localization keys `AbysmalOrderedWork.Config.Rules.HideWorkTab` / `.HideWorkTabTip` (WorkType tab key family) and `AbysmalOrderedWork.Config.SchedulerFocus.HideScheduleTab` / `.HideScheduleTabTip` (new Scheduler-family keys), EN fallbacks `Hide Work main tab` / `Hide Schedule main tab`, plus ES and ES-LatAm parity in T4.

### Implementation adjustments (2026-12-30)

- Global config snapshot coverage: an existing repo guard requires every persisted `AbysmalOrderedWorkSettings` Scribe key to appear in `GlobalConfigSettingsData`/`GlobalConfigService`; the new `hideWorkTab`/`hideScheduleTab` keys were added additively to the schema-1 snapshot DTO, `Clone`, capture and apply/rollback mapping (absent fields default false; applying a profile also closes an open hidden tab). No existing key/shape changed.
- The visibility patch explicitly specifies the getter (`[HarmonyPatch(typeof(MainButtonWorker), nameof(MainButtonWorker.Visible), MethodType.Getter)]`) so Harmony resolves `get_Visible`.
- The repository has no mod-unload/unpatch hook; the existing process-scoped `PatchAll` under `Abysmal683.AbysmalOrderedWork` remains the only Harmony lifecycle. Patches mutate no shared state, so an absent mod or process exit needs no restore.
- `View: Numeric` is hidden by skipping its draw/tooltip while keeping its reserved rect (no layout change).

### What T2 / T3 / T4 will do

- T2 (pure rules + settings, RED tests first): add `MainTabVisibilityRules`; add `hideWorkTab`/`hideScheduleTab` fields, defaults, resolvers, `ExposeData` keys and `ResetToDefaults`/`ResetAllSettings` resets without touching existing keys; pure tests for defaults OFF, independence, `WorkControl` never hidden, null/unknown/missing def false, absent-settings resolver false, ON→OFF reversibility; source-guard test pinning existing Scribe keys untouched.
- T3 (runtime toggle + lifecycle + source guards): add the two Harmony patch classes under `Source/Harmony/` (auto-applied by `PatchAll`), the transition close-open-tab helper, and the Work Control "View: Numeric" gating; source-guard tests proving no `MainButtonDef` mutation or def replacement (no `buttonVisible =` write, no def removal/rename, no `WorkControl` match), no per-frame disk/log/`DefDatabase` lookup in patch bodies, and reversible switch-off behavior. No save schema changes.
- T4 (Config Mod UI, localization, docs, verification): draw the two top-level `UiCheckboxRow.Draw` rows in `DrawWorkTypeTab` / `DrawSchedulerFocusTab`, add EN/ES/ES-LatAm keys/tooltips, update docs (`docs/how-to/configure-work-rules.md`, `docs/reference/save-and-config.md`, `docs/reference/work-control.md`, `STATUS.md`, `CHECKLIST.md`, `CHANGELOG.md`), run the exact verification commands and the runtime checklist.

## Tasks

- T1: Evaluation and design record. Verify the actual RimWorld API for main-tab visibility (`MainButtonDef.buttonVisible` or equivalent), where main-tab buttons/hotkeys are drawn and processed, how other mods commonly patch Work/Schedule, and how save/uninstall restoration works. Record the exact hook/toggle point, missing-def behavior, and the hotkey decision for hidden tabs. No code changes beyond the design note.
  - Done: recorded in `## Design (T1)` and L4 (2026-12-30); see also `### Implementation adjustments (2026-12-30)`.
- T2: Pure rules and settings. Add the two persisted switches (default OFF = do not hide) and pure rules mapping switch state + def presence to visibility, keeping existing settings/save keys untouched. Add pure tests first (defaults, independence, missing defs, reversible state).
  - Done: added pure Core `Source/AbysmalOrderedWork.Core/MainTabVisibilityRules.cs` (`DefaultHideWorkTab`/`DefaultHideScheduleTab` false, exact ordinal defNames `Work`/`Schedule`, `ResolveHideWorkTab`/`ResolveHideScheduleTab` absent→false, `IsHidableTab`, `IsHidden` null/empty/unknown safe, `WorkControl` never matched); `AbysmalOrderedWorkSettings` adds `DefaultHideWorkTab`/`DefaultHideScheduleTab`, persisted `hideWorkTab`/`hideScheduleTab` default `false`, new Scribe keys `hideWorkTab`/`hideScheduleTab` only, static `HideWorkTab`/`HideScheduleTab` + `ResolveHideWorkTab`/`ResolveHideScheduleTab`, and both fields reset in `ResetToDefaults()`; whole-mod `ResetAllSettings` resets both to defaults; existing keys/defaults/schema untouched. Pure tests `TestMainTabVisibilityRules` cover defaults, resolvers, exact defName matching, independence, both ON, `WorkControl`/null/empty/unknown defs and reversal. Evidence: suite 524→526; see L5.
- T3: Runtime toggle + lifecycle. Implement the presentation-only visibility toggle for `Work` and `Schedule`, keep `WorkControl` visible, preserve vanilla defs/windows/patch compatibility, restore on toggle-off/unload, and handle hidden-tab hotkeys per T1. Add source-guard tests. No save schema changes.
  - Done: `Source/Harmony/MainTabVisibilityPatch.cs` adds Harmony postfix on `MainButtonWorker.Visible` getter (`MethodType.Getter`, rewrites `__result` to false via `MainTabVisibilityRules.IsHidden` + `AbysmalOrderedWorkSettings.HideWorkTab`/`HideScheduleTab`) and prefix on `MainButtonWorker.InterfaceTryActivate` (returns false for hidden defs, per-tab silent hotkey suppression); no defs/windows/`MainButtonDef` fields mutated, `WorkControl` never matched, patch bodies have no logging, disk or `DefDatabase` access and run under the existing `PatchAll` lifecycle. `Source/Services/MainTabVisibilityService.cs` closes the currently open tab only when a switch turns ON while `Find.MainTabsRoot.OpenTab == def`, resolving via `DefDatabase<MainButtonDef>.GetNamedSilentFail` at that transition only (null skips). `Source/UI/MainTab/WorkControlTop.cs` hides the `View: Numeric` button while `Hide Work` is ON (Work Control itself stays visible). `GlobalConfigSnapshot`/`GlobalConfigService` carry additive `hideWorkTab`/`hideScheduleTab` fields (schema 1 unchanged; existing persisted-key coverage guard required it) and applying a profile runs the open-hidden-tab transition. Source-guard test `TestMainTabVisibilitySourceGuards` pins patch targets, pure-rule usage, settings defaults/scribe markers, WorkType/Scheduler row placement, Work Control gate, absence of any `buttonVisible` mutation or vanilla def deletion/replacement in `Source`, and localization parity. Evidence: suite 524→526; see L5.
- T4: Config Mod UI, localization, docs, verification. Add the two switches to Config Mod with EN/ES/ES-LatAm labels/tooltips; update relevant docs; run build/tests/localization and the runtime manual checklist.
  - Done: `DrawWorkTypeTab` draws `Hide Work main tab` as the first row of Config Mod → WorkType tab before any section (top-level `UiCheckboxRow.Draw`, no new section key); `DrawSchedulerFocusTab` draws `Hide Schedule main tab` as a top-level row immediately after the `Enable focus planning` master switch and before the first section; both rows stay outside collapsible sections and call the transition helper on change; existing per-tab `Listing_Standard`/`SettingsTabScrollState` scroll and measured height unchanged, `SectionKeysByTab` unchanged (23 unique sections). EN/ES/ES-LatAm `AbysmalOrderedWork.Config.xml` add `AbysmalOrderedWork.Config.Rules.HideWorkTab`/`HideWorkTabTip` and `AbysmalOrderedWork.Config.SchedulerFocus.HideScheduleTab`/`HideScheduleTabTip` (parity 0/0). Updated `docs/reference/mod-settings.md`, `docs/reference/features.md`, `docs/reference/work-control.md`, `docs/reference/equipment-execution.md`, `STATUS.md`, `CHECKLIST.md` (including one unchecked `- [ ]` runtime line), `CHANGELOG.md` and this task doc. Evidence: `pwsh -NoProfile scripts/verify.ps1` exit 0, build 0 warnings/0 errors, tests 526/526, localization 0 errors/0 warnings; see L5.

## Verification / runtime checklist (for implementation)

- Default install: vanilla `Work` and `Schedule` main tabs remain visible; `WorkControl` visible.
- `Hide Work` ON only: `Work` hidden, `Schedule` and `WorkControl` visible.
- `Hide Schedule` ON only: `Schedule` hidden, `Work` and `WorkControl` visible.
- Both ON: `Work` and `Schedule` hidden, `WorkControl` visible.
- Toggle OFF live restores each tab immediately; no restart required.
- Hidden-tab hotkeys follow the documented decision (S7: F1/F2 for the hidden tab do nothing; other tabs' hotkeys still work); no crash or accidental opening.
- Config Mod → WorkType tab shows `Hide Work` as first row; Config Mod → Scheduler tab shows `Hide Schedule` top-level right after the Focus planning master switch; both switches always visible, default OFF.
- Work Control `View: Numeric` entry is hidden/disabled while `Hide Work` is ON; Work Control itself stays visible.
- Work Control Details Work and Schedule tabs still open and work normally.
- Other mods that patch/open Work or Schedule still load and run; no defs deleted/renamed/replaced; underlying windows still instantiate.
- Missing `Work` or `Schedule` def (e.g. another mod removes it): no error/log spam; remaining tab behavior intact.
- Save/load and uninstall/re-enable preserve vanilla save/config data and restore visibility without the mod.

## Log

- L1: Task created from user request (verbatim, 2026-12-24):

```
bien del punto security dejaria el de hunting en work, ya que no aporta nada separarlo y es necesario para que funcione en caso de portar armas mele.
y de paso aun no se publica. apenas estoy considerando terminado este mod en terminos de funcionalidad de uso, ahora toca ampliar el caso.
algo que se me olvido pedirte, es meter 1 task mas, que es la opcion de ocultar work y sheduler si el jugador quiere, como switch apagado en termino de que no oculta. ya que hay mods que tambien buscan aveces modificar eso. pero si no es el caso, ofrecer poder reducir las entradas puede ser util.
con esto dicho entonces seria ver que sera el core a extraer aprovechable y en orden seria ahora seguridad y de ultimo medicina.
```

- L2: Planning only. Status Planned — not implemented. Scope recorded as two independent Config Mod switches default OFF (do not hide) for vanilla `Work` and `Schedule`; presentation-only visibility toggle preserving vanilla defs and other mods' patches; `WorkControl` always visible; reversible live and on uninstall; missing-def safety; no save changes; hotkey behavior to evaluate/define; tests and localization required; Work Control Details tabs unaffected. See `odd/tasks/mod-suite-roadmap.md` for suite context and ordering.

- L3: User approved the plan and confirmed placement (verbatim, 2026-12-25):

```
y sobre el task de ocultar, me parece buena el planteamiento. es una config general para mi forma de ver. te indico cuando empezarlo
```

  Recorded: switches live in Config Mod → General; implementation approved in plan but not started until the user says go. Status updated accordingly; specs/plan otherwise unchanged.

- L4: Owner go-ahead and final layout answers (verbatim, 2026-12-29/30):

```
bien prcedamos entonces resolver el task pendiente de ocultar, es simple lo que pido, default no oculta nada como esta en vanilla, si se activa, en config mod tanto workspace como sheduler, sale la opcion separada para "ocultar/apagar" la entrada, sin romper lo demas. asi el jugador si tiene otro mods de ocultar no hay conflicto directo. y si no hay mas mods, le damos la opcion de ocultar si esta comodo con el mod.
```

```
en worktype y sheduler respectivamente de config mod
```

```
Dos interruptores independientes, visibles siempre
```

  Placement change recorded: switches move from Config Mod → General (L3) to `Hide Work` in Config Mod → WorkType tab and `Hide Schedule` in Config Mod → Scheduler tab, two independent always-visible switches default OFF. T1 evaluation/design recorded in `## Design (T1)` (RimWorld API evidence, chosen Harmony toggle point, restore/lifecycle, missing-def behavior, per-tab hotkey decision, Config Mod placement/keys, T2–T4 plan). Status updated to implementation started; T2–T4 not started; no code, tests or localization changed.

- L5: T2/T3/T4 implemented (S1–S10) and verified (2026-12-30): added pure Core `Source/AbysmalOrderedWork.Core/MainTabVisibilityRules.cs`; persisted `hideWorkTab`/`hideScheduleTab` (default false, new Scribe keys only, existing keys/defaults/schema unchanged) in `Source/Config/AbysmalOrderedWorkSettings.cs` with static setters/resolvers and `ResetToDefaults()` resets, plus whole-mod `ResetAllSettings` resets; additive global config snapshot DTO/capture/apply/rollback coverage (`GlobalConfigSnapshot.cs`/`GlobalConfigService.cs`, schema 1 unchanged) required by the existing persisted-key guard. Added `Source/Harmony/MainTabVisibilityPatch.cs` (`MainButtonWorker.Visible` getter postfix + `MainButtonWorker.InterfaceTryActivate` prefix, pure-rule settings reads, no def/window mutation, no per-frame logs/disk/def lookups) and `Source/Services/MainTabVisibilityService.cs` guarded transition close (`OpenTab == def` + `GetNamedSilentFail`, `ToggleTab(def, false)`); gated Work Control `View: Numeric` in `Source/UI/MainTab/WorkControlTop.cs`; drew top-level always-visible `Hide Work main tab` first row in `DrawWorkTypeTab` and `Hide Schedule main tab` right after the Focus planning master switch in `DrawSchedulerFocusTab` (no new section keys; existing scroll unchanged); added EN/ES/ES-LatAm `AbysmalOrderedWork.Config.Rules.HideWorkTab(+Tip)` and `AbysmalOrderedWork.Config.SchedulerFocus.HideScheduleTab(+Tip)`; updated `docs/reference/mod-settings.md`, `docs/reference/features.md`, `docs/reference/work-control.md`, `docs/reference/equipment-execution.md`, `STATUS.md`, `CHECKLIST.md`, `CHANGELOG.md`, this task doc and `odd/tasks/mod-suite-extraction-and-ui-plan.md` § 6 item (a). TDD evidence: RED via `dotnet run --project Tests/AbysmalOrderedWork.Tests/AbysmalOrderedWork.Tests.csproj -c Release` exited 1 with CS0103 `MainTabVisibilityRules` missing (both new tests `TestMainTabVisibilityRules` and `TestMainTabVisibilitySourceGuards` registered first); after implementation the same command first exposed the existing guard failure `global config settings snapshot covers persisted key: hideWorkTab`, fixed by the additive snapshot mapping, then GREEN `All tests passed.` with 526/526 PASS (524 previous tests preserved + 2 new). Final `pwsh -NoProfile scripts/verify.ps1` exited 0 with Framework build 0 warnings/0 errors, mod build 0 warnings/0 errors, `All tests passed.` 526/526, `Localization verification passed: 0 errors, 0 warning(s).`, `Verification passed.` Design adjustments recorded in `### Implementation adjustments (2026-12-30)`. Runtime in-game validation remains pending (manual checklist kept above and one unchecked line added to `CHECKLIST.md`). No commit or DLL copy.
