# Suite rename — public display name "Abysmal Ordered Work"

Status: Done — display rename applied; S3 tag already exists at `0d7167d2`; S4 folder/repo rename and Steam docs still deferred. Parent verification completed.
Baseline tag: `v0.3.0` at release commit `0d7167d2` (created and pushed before rename changes).

## Specs

- S1: Public display name is **Abysmal Ordered Work**. Chosen over "Priority Work" for suite consistency, existing work-order identity and broader scope than priorities.
- S2: Technical identifiers stay unchanged to preserve saves, configs and tests: packageId `Abysmal683.OrderedWork`, assembly names `OrderedWork.dll`/`OrderedWork.Core.dll`, namespaces, Scribe fields, `Config/OrderedWork` paths, localization key prefix `OrderedWork.*`, and the current workspace folder name.
- S3: Stable baseline annotated tag `v0.3.0` created at release commit `0d7167d2` and pushed before rename changes.
- S4: Workspace folder remains `OrderedWork` because it cannot be renamed while the active workspace is open. Owner may close the workspace and rename the folder to `AbysmalOrderedWork` later; renaming the GitHub repository is optional later.
- S5: Steam documents (`docs/steam/**`) are delegated to the Steam session and untouched here.
- S6: Verification evidence is recorded by the parent; this file does not invent validation results.

## Tasks

- T1 (display name): `About/About.xml` name and description opening updated; `OrderedWork.Profile.Title` updated in EN/ES/ES-LatAm; `README.md` H1, opening paragraph, display-name note and Quick install folder reference updated; `docs/README.md` H1 updated; `docs/how-to/install.md` user-facing name/folder references updated. Done in working tree.
- T2 (technical identifiers unchanged): no changes to packageId, assemblies, namespaces, Scribe fields, config paths or localization key prefixes. Done.
- T3 (baseline tag): `v0.3.0` present at `0d7167d2` before rename changes. Done.
- T4 (folder/repo rename): workspace folder rename and optional GitHub repo rename deferred to owner. Pending owner.
- T5 (Steam docs): delegated to Steam session. Out of scope here.
- T6 (verification): Done. Parent re-ran `pwsh -NoProfile scripts/verify.ps1` (exit 0, 524/524 tests, localization 0 errors/0 warnings, Verification passed) and confirmed via `git diff` that only the allowed 8 surfaces changed with pre-existing Steam files untouched.

## Log

- Owner request summary: apply the approved public display-name rename from "Ordered Work" to "Abysmal Ordered Work" with technical identifiers unchanged, keeping Steam docs and other session's pending files untouched; create `odd/tasks/suite-rename.md`; run `pwsh -NoProfile scripts/verify.ps1` and confirm `git diff --check` and allowed edit surfaces; record validation as pending parent verification.
- Verification: parent confirmed `pwsh -NoProfile scripts/verify.ps1` exit 0, 524/524 tests PASS, localization 0 errors/0 warnings, Verification passed; diff scope limited to the 8 allowed surfaces (pre-existing `odd/tasks/steam-workshop-assets.md`, `About/ModIcon.png`, `docs/brand/` untouched). S4 folder/repo rename and S5 Steam docs remain deferred.
