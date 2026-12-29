# Suite rename — public display name "Abysmal Ordered Work"

Status: Done — display rename applied; S3 tag already exists at `0d7167d2`; S4 folder/repo rename and Steam docs still deferred. Technical identifiers were later renamed in batch 2 (`odd/tasks/technical-rename.md`); display-batch history is preserved below. Parent verification completed.
Baseline tag: `v0.3.0` at release commit `0d7167d2` (created and pushed before rename changes).

## Specs

- S1: Public display name is **Abysmal Ordered Work**. Chosen over "Priority Work" for suite consistency, existing work-order identity and broader scope than priorities.
- S2: At the time of this display-only batch, technical identifiers stayed unchanged to preserve saves, configs and tests (packageId, assembly names, namespaces, Scribe fields, config paths, localization key prefix, and workspace folder name); batch 2 later renamed them to `Abysmal683.AbysmalOrderedWork`, `AbysmalOrderedWork.dll`/`AbysmalOrderedWork.Core.dll`, `Config/AbysmalOrderedWork` and `AbysmalOrderedWork.*` (see `odd/tasks/technical-rename.md`).
- S3: Stable baseline annotated tag `v0.3.0` created at release commit `0d7167d2` and pushed before rename changes.
- S4: Workspace folder and repository kept their original names during this display-only batch because the active workspace could not be renamed then. Owner may close the workspace and rename the folder to `AbysmalOrderedWork` later; renaming the GitHub repository is optional later.
- S5: Steam documents (`docs/steam/**`) are delegated to the Steam session and untouched here.
- S6: Verification evidence is recorded by the parent; this file does not invent validation results.

## Tasks

- T1 (display name): `About/About.xml` name and description opening updated; `AbysmalOrderedWork.Profile.Title` updated in EN/ES/ES-LatAm; `README.md` H1, opening paragraph, display-name note and Quick install folder reference updated; `docs/README.md` H1 updated; `docs/how-to/install.md` user-facing name/folder references updated. Done in working tree.
- T2 (technical identifiers unchanged in this display-only batch): no changes to packageId, assemblies, namespaces, Scribe fields, config paths or localization key prefixes at that time. Done; superseded by batch 2 (`odd/tasks/technical-rename.md`).
- T3 (baseline tag): `v0.3.0` present at `0d7167d2` before rename changes. Done.
- T4 (folder/repo rename): workspace folder rename and optional GitHub repo rename deferred to owner. Pending owner.
- T5 (Steam docs): delegated to Steam session. Out of scope here.
- T6 (verification): Done. Parent re-ran `pwsh -NoProfile scripts/verify.ps1` (exit 0, 524/524 tests, localization 0 errors/0 warnings, Verification passed) and confirmed via `git diff` that only the allowed 8 surfaces changed with pre-existing Steam files untouched.

## Log

- Owner request summary: apply the approved public display-name rename to "Abysmal Ordered Work" with technical identifiers unchanged at that time, keeping Steam docs and other session's pending files untouched; create `odd/tasks/suite-rename.md`; run `pwsh -NoProfile scripts/verify.ps1` and confirm `git diff --check` and allowed edit surfaces; record validation as pending parent verification.
- Verification: parent confirmed `pwsh -NoProfile scripts/verify.ps1` exit 0, 524/524 tests PASS, localization 0 errors/0 warnings, Verification passed; diff scope limited to the 8 allowed surfaces (pre-existing `odd/tasks/steam-workshop-assets.md`, `About/ModIcon.png`, `docs/brand/` untouched). S4 folder/repo rename and S5 Steam docs remain deferred.
