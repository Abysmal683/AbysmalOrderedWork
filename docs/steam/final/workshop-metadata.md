# Steam Workshop publication metadata

English publish checklist for the Abysmal Ordered Work Workshop item. The paste-ready page body is
`workshop-description.bbcode`; this file holds everything Steam asks for around it.

## Item

- Title: `Abysmal Ordered Work`
- Version: 0.3.0 stable (annotated Git tag v0.3.0 at release commit 0d7167d2; About.xml, README.md and STATUS.md all report 0.3.0, no alpha suffix).
- Suite public names: Abysmal Framework, Abysmal Ordered Work, Abysmal Security, Abysmal Equipment, Abysmal Medicine.
- Technical identifiers: packageId `Abysmal683.AbysmalOrderedWork`; assemblies `AbysmalOrderedWork.dll` and `AbysmalOrderedWork.Core.dll`; install folder `RimWorld/Mods/AbysmalOrderedWork`; config folder `Config/AbysmalOrderedWork`; localization key prefix `AbysmalOrderedWork.*`; workspace folder `AbysmalOrderedWork`. The GitHub repository URL is https://github.com/Abysmal683/AbysmalOrderedWork (the repository was renamed to `Abysmal683/AbysmalOrderedWork`).
- Breaking for pre-rename test installs: the old OrderedWork packageId, config folder, DLLs and localization keys are no longer read; the annotated tag v0.3.0 (commit 0d7167d2) preserves the previous baseline.
- Item type: Mod
- Game: RimWorld 1.7

## Required items

- Abysmal Framework 0.2.0 or newer - Workshop item 3865877972 (https://steamcommunity.com/sharedfiles/filedetails/?id=3865877972)

Set this under Required items after the first upload, so the dependency order is correct.

## Description

Paste `workshop-description.bbcode` after replacing the six URL tokens with the uploaded image URLs.
The tokens are only placeholders: every one of them is replaced with the URL Steam gives the
uploaded gallery image, and no token stays in the published page.

| Token | Asset | Inline section |
|---|---|---|
| `__BANNER_URL__` | `inline/banner.png` | top of the page |
| `__HOW_IT_WORKS_URL__` | `inline/how-it-works.png` | How it works |
| `__02_SPLIT_MERGE_URL__` | `inline/02-split-merge.png` | Order your work |
| `__04_WORK_CONTROL_URL__` | `inline/04-work-control.png` | Rules per colonist |
| `__05_ZONES_MANAGER_URL__` | `inline/05-zones-manager.png` | Zones and safe zones |
| `__06_EQUIPMENT_TAB_URL__` | `inline/06-equipment-tab.png` | Equipment sets |

Description budget: 5,893 UTF-8 bytes of the 8,000-byte Steam limit, before the 6 URLs are
substituted.

## Gallery

Upload the gallery images in the order documented in `../raw/README.md` under
`## Gallery order` (impact first, settings last). The files live in `gallery/` and `inline/`:

1. `01-worktab-editor.png` (hero, first image)
2. `02-split-merge.png`
3. `04-work-control.png`
4. `06-equipment-tab.png`
5. `03-order-action-word.png`
6. `07-set-editor.png`
7. `05-zones-manager.png`
8. `13-config-advanced.png`
9. `09-config-equipment.png`
10. `11-config-scheduler.png`
11. the how-it-works diagram
12. `opt-config-general.png` (only if you want a full settings sweep)

The banner must also be uploaded to the gallery so Steam gives it a URL for the inline
`__BANNER_URL__` slot; the five inline section images reuse the URL of their own gallery upload,
so nothing is uploaded twice.

Optional extras, only if wanted: `extra-merge-panel.png`, `extra-worktype-order-hidden.png`,
`extra-worktype-changes-actions.png`, `extra-equipment-tabs-cells.png`,
`extra-advanced-diagnostics.png`.

## Preview

The item preview is `About/Preview.png` (512x512). Steam takes it from the mod folder at upload,
not from the gallery; it is the same image as `Preview.png` here.

## Tags

- `Mod`
- `1.7`
- Add `UI` and `Mod Settings` only if Steam offers them for RimWorld.

## Languages

- Page: English.
- The mod ships: English (EN), Spanish (ES) and Spanish (Latin America) (ES-LatAm).

## Visibility

1. Upload with the item Private (the default on first upload).
2. Set Required items to Abysmal Framework 0.2.0+ - 3865877972.
3. Paste the description with the six tokens replaced.
4. Check that every inline image renders in the description body.
5. Make the item Public.

## Change notes

Paste `workshop-changenotes.txt` into the change notes field.

## Version note

Version: 0.3.0 stable (annotated Git tag v0.3.0 at release commit 0d7167d2; About.xml, README.md and STATUS.md all report 0.3.0, no alpha suffix).
