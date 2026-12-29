# Mod suite extraction and UI plan

Status: Planning — decisions requested; no code changes in this task. Documentation-only artifact.
Related: `odd/tasks/mod-suite-roadmap.md` (suite decisions, publication order, history), `odd/tasks/core-extraction-evaluation.md`, `odd/tasks/safe-zone-assigner.md`, `odd/tasks/defend-zone-assigner.md`, `odd/tasks/emergency-equipment-intent-api.md`

## 1. SecuritySuite identity & scope

Status: Open for owner confirmation.

- **Identity (proposed):** workspace label `SecuritySuite` is internal only. Recommended public mod identity: `Abysmal Security`, `packageId` `Abysmal683.Security`, author `Abysmal683`. Folder can stay `SecuritySuite` until the owner renames it.
- **Framework dependency:** Abysmal Framework 0.2.0+.
- **Scope source of truth (v1):** safe zones, threat evaluation, triggers and response migrated from Abysmal Ordered Work, plus the later defend-zone assigner. Normal zone assignment and hunting remain in Abysmal Ordered Work. No hard cross-mod dependencies; optional APIs/adapters only.
- **Not committed v1 scope:** SecuritySuite README items for alerts, combat response, and guard-patrol are candidate ideas only; they require explicit owner scope confirmation.
- **Agent scaffold order:** security agent scaffold was sent via the orchestrator (scaffold requirements only; no code duplicated here).
- **Open questions for owner:**
  1. Final name / `packageId` / workspace folder.
  2. Save migration: clean break vs bridge from Abysmal Ordered Work saves.
  3. Confirm v1 scope (safe zones/threat/triggers/response + defend-zone assigner only).

## 2. Safe-zone extraction plan (Abysmal Ordered Work → Security)

Status: Planned — awaiting owner go-ahead and save-migration choice.

### Inventory (reported; verify exact counts at extraction time)

- `SafeZoneRules*.cs` (~1.85k lines)
- `SafeZoneService*.cs` (~2.6k lines)
- `SafeZoneApi`
- `SafeZoneStore` (~675 lines)
- Shared `ZoneAssignmentService` parts
- UI safe-zone dialogs/columns
- ~75 localization keys, ~50 tests
- Normal zones stay in Abysmal Ordered Work.

### Phases

1. Scaffold Security mod (identity, Framework dependency, own Core layout).
2. Move pure Core rules and their tests.
3. Move runtime/persistence to Security's own save, config and cleanup.
4. Move UI/settings; strip Abysmal Ordered Work safe-zone fields, keys, tests and docs.
5. Adjust policy schema, cleanup and global snapshot in Abysmal Ordered Work.
6. Optional integration: call `EquipmentEmergencyApi.RequestEmergencyIntent(pawn, "Abysmal683.Security")` when Abysmal Ordered Work is present.
7. Verify both mods standalone and together.

### Open decisions

- Clean save break vs migration bridge.
- No-publish before/after extraction: Abysmal Ordered Work is not yet uploaded; avoid uploading with safe zones if the owner wants them out. Extraction is large and not an incidental patch.

## 3. UI integration / tab hosting & caller order

Status: Options recorded — recommendation pending owner decision.

- **Option A — shared UI shell/tab registry in Abysmal Framework (recommended long-term):** mods register tabs; Framework host calls providers. Works/Clothes/Security/Medical register; no mod-to-mod UI dependency. Needs Framework Slice 3/shell work; standalone fallback when only one mod is loaded.
- **Option B — host extension API in Abysmal Ordered Work:** Security optionally registers into the Abysmal Ordered Work panel, with fallback to its own window when Work is absent. Coupling/fork risk for Medical/Clothes.
- **Option C — independent panels per mod:** simplest; no shared panel.

Recommendation: lease a generic tab host/registry to Abysmal Framework before integrating Security/Medical tabs; keep Abysmal Ordered Work `WorkControl` unchanged for now.

Data compatibility direction only (optional, not UI coupling): Security → Abysmal Ordered Work public API (e.g. `EquipmentEmergencyApi`); Abysmal Ordered Work never references Security.

### Caller order

1. Framework host loads.
2. Mods register tabs/providers with Framework.
3. Host invokes tab callbacks.
4. Mod-to-mod only through optional public API/adapters; fail gracefully if the other mod is absent.

### MedicalSuite note

MedicalSuite likely needs a new interface: reuse Framework shell/tabs; Security/Medical/Work tabs can coexist; preserve standalone-first.

## 4. Clothes extraction evaluation (future option; no implementation now)

Status: Future evaluation — owner decision deferred until after Security migration.

- **Why standalone Clothes is attractive:** fashion/outfit users; other mods (medical/security) can reuse the equipment system via API.
- **Coupling that must be untangled:**
  - WorkType → equipment map / tag button / WorkType palette
  - Pre-work hooks keyed by WorkType
  - Hunting weapon fallback currently in Work
  - Schedule/WorkControl integration
  - Equipment UI/cleanup
  - Per-save config/global libraries
  - Framework dependency
- **Suggested evaluation/target:** `Abysmal Clothes` standalone with own Core/UI/API depending only on Framework; Abysmal Ordered Work optional adapter/API if installed; hunting decision needed (move with clothes or keep thin weapon API in Work); no hard dependencies. Evaluate after Security migration, not now. Open owner decision.

## 5. Integration with LFS UI Rethemed (StrayaJake/LazyFriday Studio)

Status: Compatibility note only — no code action; runtime testing needed before recommending or patching.

- Retheme suite (Core + Work/Schedule/Assign/Inspector/MainBar/etc.) requires Harmony + Core and replaces/rethemes vanilla tabs/windows with added interactive features.
- High UI overlap with Abysmal Ordered Work's Work/Schedule/Assign surfaces.
- Modular per-tab opt-out exists in settings.
- Not declared incompatible; runtime compatibility testing is needed before recommending or patching.

## 6. Ordered decision list

Status: Awaiting owner decisions.

1. Final Security identity/name/`packageId`/folder.
2. Start security scaffold (done / ordered).
3. Safe-zone extraction go-ahead + save migration choice (clean break vs bridge).
4. UI shell choice (Framework registry vs Work host vs separate).
5. Clothes extraction: evaluate/decide later (after Security migration).
6. LFS compatibility test/caveat if desired.
7. Abysmal Ordered Work not yet uploaded/published.
