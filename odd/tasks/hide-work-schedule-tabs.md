# Hide Work / Schedule main tabs (optional switches)

Status: Planned — design approved, Config Mod → General placement confirmed; not started, pending user go-ahead.
Test runner (when implemented): `scripts/verify.ps1` and `Tests/OrderedWork.Tests`
Related: `odd/tasks/mod-suite-roadmap.md` (suite split and next modules), `odd/tasks/module-master-switches.md` (existing persisted switches and hidden-module pattern), `odd/tasks/config-module-tabs.md` (Config Mod settings tabs)

## Specs

- S1: User request (verbatim clause):

```
algo que se me olvido pedirte, es meter 1 task mas, que es la opcion de ocultar work y sheduler si el jugador quiere, como switch apagado en termino de que no oculta. ya que hay mods que tambien buscan aveces modificar eso. pero si no es el caso, ofrecer poder reducir las entradas puede ser util.
```

- S2: Add two independent persisted Config Mod switches, one for the vanilla `Work` main tab and one for the vanilla `Schedule` main tab. Both default OFF, and OFF means "do not hide" (vanilla tabs remain visible). Turning either switch ON hides only that vanilla main tab.
- S3: Our own `WorkControl` main tab (`Defs/MainButtonDefs/WorkControl.xml`, `defName` `WorkControl`, order 15) stays visible regardless of either switch. Neither switch hides, disables, or reorders `WorkControl`.
- S4: Hiding is presentation-only. Toggle the vanilla main-tab button visibility through `MainButtonDef.buttonVisible` or the equivalent safe runtime mechanism verified against the RimWorld assembly. Never delete, rename or replace vanilla `MainButtonDef` defs (`Work`, `Schedule`), their `tabWindowClass`, or any other defs. Never block or conflict with other mods that patch the Work/Schedule tabs; the underlying vanilla tabs, windows, hotkeys and patch behavior remain intact so another mod can still open or patch them.
- S5: Reversible at runtime: turning a switch OFF again (or resetting config) restores the vanilla button visibility immediately. Restore state on uninstall/load without the mod as well. Handle missing `Work`/`Schedule` defs safely (no exception, no error log per frame); if a def is absent there is nothing to hide.
- S6: No save-data changes: no changes to existing `ExposeData`/scribe keys, defaults, save schema, or stored vanilla data. New switches are ordinary persisted settings (with a version/default migration if a settings-version field is added) and do not alter existing setting keys.
- S7: Evaluate and explicitly define hotkey behavior when a vanilla tab is hidden (the vanilla F1/F2 main-tab hotkeys / any `MainButtonDef` hotkey binding), so hidden tabs cannot be opened accidentally or crash via hotkey; document the chosen behavior and whether it is per-tab or global. Follow existing RimWorld main-tab input behavior where safe.
- S8: No impact on the Work Control Details dialog's own Work and Schedule tabs (`Dialog_WorkControlDetails`). Those are internal editor modules, not the vanilla main tabs, and must remain fully functional and visible.
- S9: Tests: pure rule tests for the new switches/defaults/visibility mapping/resolution and source-guard tests proving no vanilla def replacement/deletion, no `WorkControl` hiding, and reversible application. Localization EN/ES/ES-LatAm keys for labels/tooltips (and Config Mod placement matching the existing one-keyword tab layout). Verification: build 0 warnings/0 errors, tests pass, localization parity, and a runtime manual checklist.
- S10: Keep the switch controls in the existing Config Mod settings structure (confirmed placement: Config Mod → General); reuse existing helpers (`DrawSettingsSection`, `ConfigText`, existing tab/scroll architecture) and add no per-frame work, logs or disk reads.

## Current relevant facts

- `Defs/MainButtonDefs/WorkControl.xml` defines our `MainButtonDef` `WorkControl` with `tabWindowClass` `OrderedWork.UI.MainTabWindow_WorkControl`, order 15.
- Vanilla main-tab `defName`s verified in RimWorld Core `MainButtons.xml`: `Work` and `Schedule`.
- `Source/Harmony/WorkTabViewPatch.cs` currently only postfixes `MainTabWindow_Work.DoWindowContents` to add the "View: Draw" button that opens `WorkControl`; it does not hide or replace tabs.
- Existing persisted settings live in `Source/Config/OrderedWorkSettings.cs`; Config Mod tabs/settings live under `Source/Mod/OrderedWorkMod.SettingsTabs.cs` / related General tab partials.
- Persisted switch conventions and hidden-module behavior precedent: `odd/tasks/module-master-switches.md`.
- Design decision (user): the two tab-visibility switches belong in Config Mod → General (general setting view). Implementation approach approved in plan; work is not started until the user gives the go-ahead.

## Tasks (planned, not implemented)

- T1: Evaluation and design record. Verify the actual RimWorld API for main-tab visibility (`MainButtonDef.buttonVisible` or equivalent), where main-tab buttons/hotkeys are drawn and processed, how other mods commonly patch Work/Schedule, and how save/uninstall restoration works. Record the exact hook/toggle point, missing-def behavior, and the hotkey decision for hidden tabs. No code changes beyond the design note.
- T2: Pure rules and settings. Add the two persisted switches (default OFF = do not hide) and pure rules mapping switch state + def presence to visibility, keeping existing settings/save keys untouched. Add pure tests first (defaults, independence, missing defs, reversible state).
- T3: Runtime toggle + lifecycle. Implement the presentation-only visibility toggle for `Work` and `Schedule`, keep `WorkControl` visible, preserve vanilla defs/windows/patch compatibility, restore on toggle-off/unload, and handle hidden-tab hotkeys per T1. Add source-guard tests. No save schema changes.
- T4: Config Mod UI, localization, docs, verification. Add the two switches to Config Mod with EN/ES/ES-LatAm labels/tooltips; update relevant docs; run build/tests/localization and the runtime manual checklist.

## Verification / runtime checklist (for implementation)

- Default install: vanilla `Work` and `Schedule` main tabs remain visible; `WorkControl` visible.
- `Hide Work` ON only: `Work` hidden, `Schedule` and `WorkControl` visible.
- `Hide Schedule` ON only: `Schedule` hidden, `Work` and `WorkControl` visible.
- Both ON: `Work` and `Schedule` hidden, `WorkControl` visible.
- Toggle OFF live restores each tab immediately; no restart required.
- Hidden-tab hotkeys follow the documented decision; no crash or accidental opening.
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
