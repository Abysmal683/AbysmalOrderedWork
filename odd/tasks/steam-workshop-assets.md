# Steam Workshop page assets (trust-oriented presentation)

Status: T1-T4 done — drop folder, license/contributing/credits groundwork, Steam page copy reordered and rewritten (mod-first opening, inline feature sections, trust blocks, condensed end block, gallery vs inline image placement, 3,155 bytes of page copy). Pending: captures (waiting for the other session's remaining tasks), throwaway-colony removal check before any removal wording, 640 px compositions, final BBCode page with image URLs, commit decision.

## Specs

- S1: The user wants a folder in the workspace where raw gameplay images can be dropped once the pending tasks are finished (no editing or recording tools available, so only good raw images are provided):

```
como no tengo herramienta de eddicion ni grabacion, me limitare dar buenas imagenes. dejame una carpeta donde subirtelos cuando termine, tambien esperare que el otro agente termine los ultimos task que se implementaran, quiero meter basicamente imagenes y banners como algunos mods lo hacen para asi dar mas confianza a mi mods y que no buscamos malicia, un ejemplo es el mod psycast2 que fue hecho con agente pero es muy bien recibidido y cuidado.
```

- S2: The presentation shows the mod in two layers, a short overview and a longer usage-detail layer:

```
basicmaente quiero demostrar el mod una parte resumida y otra mas extensa sobre detalles relevantes de uso.
```

- S3: Raw captures are inputs for the Steam page, never mod content: they stay out of version control and out of the uploaded Workshop package.

- S4: Reference and inspiration mods must be credited on the public page with how far their intervention went, plus the GitHub link so readers can review the work in depth:

```
tambien recomiendo que los mods que fueron como referencia e inspiracion sean incluidos indicando hasta donde llego su introveccion, y por ultimo el github para tener acceso al trabajo si necesitan revisar mas a profundo. dejo que revises los temas de licencia, aportes y transparencia.
```

- S5 (user decision, 2026-12-24): license = **MIT (code and assets)**, copyright holder `nightmare123487`, renamed to `Abysmal683` by S12 (2026-12-25).
- S6 (user decision, 2026-12-24): contributions = **issues and PRs with verification** (build and `pwsh scripts/verify.ps1` green, EN/ES/ES-LatAm key parity, tests when behavior changes, clean-room rule against restrictive-license code, AI assistance declared in the PR, maintainer has the last word).
- S7 (user decision, 2026-12-24): bundled icon `Textures/UI/Gizmos/equipment_gizmo.png` is **AI-generated** for this project; no third-party icon set, no external attribution obligation.
- S8: The Workshop page opens with the mod itself; bureaucratic material (license, credits, declarations, development method) closes the page:

```
bien otro dato es el orden de entrada, las primeras lineas deben ser para el mod y no para todo lo burocratico. al final de la info seria todo esa informacion junto la declaraciones y demas.
```

- S9 (user decision, 2026-12-24): the draft is accepted, and stating what the mod was developed with and by which method is considered truthful and stays in the end-of-page block.
- S10 (user decision, 2026-12-24): the evaluation-based rewrite is approved with this split for images:

```
bien apruebo que hagas ese ajuste que seria alimentada con imagenes breves. en la parte de arriba de imagenes intercambiable de steam estarian la mayoria que den informacion visual del mod, en la parte textual estaria imagenes que contribuyen a la seccion y contenido ofrecido y su funcionalidad.
```

  Meaning: the Workshop item gallery at the top of the page carries most of the visual overview images; the description body carries the images that illustrate each section and its functionality.
- S12 (user decision, 2026-12-24/25): author prefix renamed to `Abysmal683` for the whole suite; framework brand is **Abysmal Framework** (`Abysmal.Framework` / `Abysmal683.AbysmalFramework`, localization prefix `Abysmal.Framework.*`), superseding `ColonySuite.Framework` / `nightmare123487.ColonySuiteFramework` and Nightmare. Ordered Work suite at the time of the shared plan record: 510 tests. Shared framework slice plan confirmed with the other session: slice 1 leaf types, slice 2 `UiScrollPane`/`UiDrag*` after layout-constant extraction, `UiWindowPolicy` + Config Mod shell last; the Ordered Work dependency refactor is owned by this session. Ordered Work tracked files were renamed in commit `6cd91893` by the owner's other session; the untracked legal/Steam files owned by this session follow the same rename.
- S11 (user decision, 2026-12-24): technical jargon stays out of the opening copy, the text stays clear and concise about what the mod offers and how it affects a save, and the page exposes the trust points (family-friendly content, module switches, performance, settings, mod interaction, install/removal in an existing save). Removal wording is published only after the runtime check is recorded.

## Tasks

- T1 | Create `docs/steam/raw/` with an English `README.md` (purpose, capture settings, mandatory and optional shot file names, exclusions) and a `.gitignore` that keeps captures untracked. Done (both files created). Route: bounded writer.
- T2 | License and contribution groundwork plus the Steam credits draft: root `LICENSE` (MIT), root `CONTRIBUTING.md`, updated `docs/reference/credits.md` (license, asset provenance, inspiration/comparison table with the extent of each intervention), README license/contributing section, and `docs/steam/credits-and-transparency.md` ready to paste. Done (all five deliverables written). Route: bounded writer.
- T3 | Reorder the Steam draft: first lines about the mod, bureaucratic block (credits, development method, license, limits, verification, contributions) at the very end. Done. Route: bounded writer.
- T5 | Align the session-owned untracked/legal files with the `Abysmal683` author rename: `LICENSE` copyright holder, `docs/reference/credits.md` owner and license line, `docs/steam/credits-and-transparency.md` authorship bullet. Route: bounded writer.
- T4 | Apply the approved evaluation to `docs/steam/credits-and-transparency.md` (player-language opening, feature sections with inline images, trust blocks, condensed transparency end block, byte budget, gallery vs inline image placement) and record the gallery/inline split in `docs/steam/raw/README.md`. Done (page copy blocks total 3,155 bytes of the 8,000-byte limit; default branch `main` resolved for the links). Route: bounded writer.

## Log

L1. User request recorded verbatim in S1 and S2 (2026-12-24). Deliverable for this step: only the drop folder and its capture instructions; captures happen after the other session's pending tasks land.
L2. Review of license, contributions and transparency (2026-12-24): repository is public with no LICENSE file, no CONTRIBUTING.md, `docs/reference/credits.md` front matter marked `owner: TBD` / `status: stale`, and one bundled icon (`Textures/UI/Gizmos/equipment_gizmo.png`) without recorded provenance. User decisions recorded in S5 (MIT), S6 (issues and PRs with verification) and S7 (icon AI-generated). Reference and inspiration mods with the extent of their intervention already have evidence in `docs/reference/credits.md`, `docs/explanation/design-notebook.md` (D12, X6, license survey) and `docs/explanation/archive/clothing/clothing-design-draft.md` (comparable mods survey).
L3. User accepted the draft and fixed the page order (2026-12-24): first lines about the mod only, all bureaucratic content (credits, development method, license, declarations) at the end. First impression and reception are the priority. Recorded in S8 and S9; T3 reorders the Steam draft.
L5. Author rename (2026-12-25): the owner's other session committed `6cd91893` renaming Ordered Work metadata to `Abysmal683` (`About.xml` author and packageId `Abysmal683.OrderedWork`, Harmony id, docs front matter). The remaining `nightmare123487` references sat only in this session's untracked/uncommitted files (`LICENSE`, `docs/reference/credits.md`, `docs/steam/credits-and-transparency.md`, this task file); T5 aligns them. Owner authorized writing the ack into `D:/RimWorld_ModProjects/ColonySuite/Framework/README.md`, which is outside this workspace.
L4. Evaluation delivered and approved (2026-12-24): opening copy rewritten in player language, feature sections each paired with a short inline image, trust blocks added (module switches, performance, mod interaction, before you install), end block condensed to Credits and Transparency, 8000-byte BBCode budget documented at roughly 4,400 bytes. Image split recorded in S10. Install/removal wording stays pending the throwaway-colony removal check, recorded inside the Steam draft.
