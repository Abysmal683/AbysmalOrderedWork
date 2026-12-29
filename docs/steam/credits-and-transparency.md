# Steam Workshop page copy

> **Paste-ready copy for the Steam Workshop page.** This file holds the page copy only: the page opens with the mod itself and closes with the declarations. The page renders Steam BBCode, and the whole description must stay under 8000 bytes, so paste only the page copy blocks below and never this guidance.

## Page order

1. `[h2]Abysmal Ordered Work[/h2]` plus the one-line pitch.
2. Banner image.
3. Three bullets.
4. `[h2]How it works[/h2]` plus the diagram image.
5. Feature sections, each with one inline image: Order your work; Rules per colonist; Zones and safe zones; Equipment sets; Turn off what you don't need.
6. Performance.
7. Runs alongside your mods.
8. Before you install (RimWorld 1.7, Harmony, Abysmal Framework, backup, throwaway colony, restart boundary).
9. Links (changelog, repository).
10. Credits and inspiration; Transparency.

Rule: nothing about licences, credits, AI assistance or disclaimers appears before "Before you install".

## Image placement

Steam shows images in two places: the item gallery (the interchangeable media carousel at the top of the page) carries most of the visual overview, and the description body carries `[img]URL[/img]` images that illustrate the section they sit in. An image is uploaded once to the item gallery and the description reuses the same URL inline, so nothing is uploaded twice.

| Shot file | Gallery | Inline section |
|---|---|---|
| `01-worktab-editor.png` | yes (hero, first gallery image) | - |
| `02-split-merge.png` | yes | Order your work |
| `03-order-action-word.png` | yes | - (gallery only) |
| `04-work-control.png` | yes | Rules per colonist |
| `05-zones-manager.png` | yes | Zones and safe zones |
| `06-equipment-tab.png` | yes | Equipment sets |
| `07-set-editor.png` | yes | - (gallery only) |
| `09-config-equipment.png` | yes | - |
| `11-config-scheduler.png` | yes | - |
| `13-config-advanced.png` | yes | - |
| how-it-works diagram (produced separately) | yes | How it works |
| banner (produced separately) | - | top of the page |
| `opt-*.png` optional shots | optional gallery | where relevant |

inline images are limited to six (banner, how-it-works diagram, 02, 04, 05, 06) - about one image per 75 words of visible text - to avoid overwhelming the page; everything else lives in the gallery.

The Workshop item preview thumbnail is a separate `About/Preview.png` at 512x512, not a gallery image. `About/Preview.png` is the Workshop item preview, composed from the hero capture. Composed final assets live in `docs/steam/final/` (`gallery/`, `inline/`, `Preview.png`), and `About/Preview.png` is the Workshop item preview.

## Opening copy (mod-first)

```text
[h2]Abysmal Ordered Work[/h2]
Who does what, when, and in the right gear: order your colony's work, give each colonist their own rules, and dress them for the job.

[list][*]Choose the exact order of your colony's work — split, merge and reorder jobs from a window instead of editing files.
[*]Give each colonist their own rules: which work is on, their daily schedule, hourly focus and safe zones.
[*]Dress colonists by work type: a set of gear per pawn, applied automatically.[/list]
```

## Feature sections (inline images)

```text
[h2]How it works[/h2]
Your edits are saved per colony, with a global library to share presets between saves. A restart refreshes the work definitions the game uses.
[img]URL[/img]
```

```text
[h2]Order your work[/h2]
Choose the order of the colony's work types and the jobs inside them: split, merge or reorder from one window.
[img]URL[/img]
```

```text
[h2]Rules per colonist[/h2]
Work Control per pawn: turn work types on or off for that colonist, pick a schedule preset, and set hourly focus and zones.
[img]URL[/img]
```

```text
[h2]Zones and safe zones[/h2]
Give a colonist a normal zone and up to five safe zones; when an area stops being safe, the pawn moves to the next safe option.
[img]URL[/img]
```

```text
[h2]Equipment sets[/h2]
Build a set of gear for a job, keep it with your colony, and let colonists carry and wear it for the work type you assigned.
[img]URL[/img]
```

Guidance (not for the page): this section is text-only on the page because the settings tabs live in the gallery, so no inline image goes here.

```text
[h2]Turn off what you don't need[/h2]
Every system has its own switch in Mod Settings — Equipment, Focus planning, Zones and Safe zones. Turn one off and its window disappears and stops acting, while your saved settings stay.
```

## Trust blocks

```text
[h2]Performance[/h2]
Work rules run on ticks and events, never per frame. The window refresh interval is yours to tune, and caches and logs stay bounded.
```

```text
[h2]Runs alongside your mods[/h2]
Work mods load first; passion-icon mods are detected softly; equipment sets keep unknown item names as text, so removing another mod doesn't break your saved sets. Adds no items, buildings or creatures, and works with mods that add work types or gear.
```

```text
[h2]Before you install[/h2]
Requires RimWorld 1.7, Harmony and [url=https://steamcommunity.com/sharedfiles/filedetails/?id=3865877972]Abysmal Framework[/url]. Back up your save and try a throwaway colony first: version 0.3.0, and a restart is when the work order you configure takes effect. The mod keeps its settings per save and writes nothing into the game's own work definitions. Removing the mod is safe: disable it and the work tab returns to its vanilla order; Config Mod -> Advanced -> Uninstall cleanup removes the mod's own files after a backup.
```

Guidance (not for the page): the removal sentence is published after the completed check recorded in `## Removal verification (completed)`.

## Links

```text
[h2]Links[/h2]
[url=https://github.com/Abysmal683/AbysmalOrderedWork]Source code, issues and full history[/url] · [url=https://github.com/Abysmal683/AbysmalOrderedWork/blob/main/CHANGELOG.md]Changelog[/url]
Requires [url=https://steamcommunity.com/sharedfiles/filedetails/?id=3865877972]Abysmal Framework[/url] on the Steam Workshop - [url=https://github.com/Abysmal683/AbysmalFramework]source and releases[/url]
```

## End-of-page block

### Credits and inspiration

The following mods and projects were consulted as design or interaction references only. No third-party code, DLLs or assets are bundled in Abysmal Ordered Work.

| Mod / project | Role | Extent of intervention |
|---|---|---|
| Work Tab (MIT code, CC BY-SA 4.0 original content) | Design reference for per-pawn/per-giver ordering, hourly work windows and the Work tab UX | Concepts and data-model comparison only; no code or assets copied |
| Automatic Work Assignment (MIT) | Automation reference (conditions, fitness, amounts, priorities) | Concepts only; no code or assets copied |
| Work Manager (CC-BY-NC-SA) | Explicitly not used; clean-room | Automation concepts only; no code or assets copied |
| PriorityMaster (no visible license) | Explicitly not used; clean-room | Priority-range behavior reference only; no code or assets copied |
| WorkRoles (AGPL-3.0) | Not copied and not linked; clean-room profile preset schema and role concepts | Profile/preset schema, ordered jobs and per-colonist panel concepts; no code, no library linking, no assets copied |
| AAAA / Allowed Area Automatic Adapter (license unknown or closed) | Safe-zone inspiration (auto-switch allowed area on threats and restore when clear) | Independent design; no code or assets copied |
| Clothing and work interaction survey: Outfit Manager (CC-BY-NC-SA), Automatic Outfit Manager, Dress Code [NS], Outfitted 1.6, Compositable Loadouts, Better Pawn Control (MIT), Numbers (license not confirmed) and other surveyed clothing/loadout mods | Interaction-model references for clothing/loadout, policy assignment and table UI | Interaction concepts only; no code or assets copied |

If you are an author of one of these mods and want a different attribution or arrangement, please open an issue on the repository and we will adjust it.

Abysmal Framework is a separate companion mod by the same author: a library-only shared dependency with the UI kit and generic helpers, no gameplay rules, no bundled third-party code, MIT licence and no telemetry or network; AI assistance is disclosed on its own page. It is a required dependency and its DLL is not bundled in Abysmal Ordered Work. Steam Workshop: https://steamcommunity.com/sharedfiles/filedetails/?id=3865877972 - source and releases: https://github.com/Abysmal683/AbysmalFramework (v0.2.0).

The full reference list, including RimWorld 1.7, the decompiled reference (`josh-m/RW-Decompile`), Vanilla Skills Expanded, Alpha Skills, Passion On Level Up Plus and Harmony, is in `docs/reference/credits.md` in the repository.

### Transparency

```text
[h2]Transparency[/h2]
[list][*]Source code, issues and full history: https://github.com/Abysmal683/AbysmalOrderedWork
[*]Built by Abysmal683 with AI assistance (el Gentleman, Organic Driven Development: specification-first tasks, test-first changes and a verification suite); every decision and review is the maintainer's.
[*]MIT licence for code and assets.
[*]No telemetry, no network access, no runtime downloads. Settings live in your own Config/AbysmalOrderedWork folder, and per-save configuration travels with your save as JSON.
[*]It does not delete or rewrite vanilla work types or their jobs.
[*]It does not bundle the Abysmal Framework DLL: Abysmal Framework is a separate required mod (https://steamcommunity.com/sharedfiles/filedetails/?id=3865877972).
[*]Verify it yourself: read the history and run pwsh scripts/verify.ps1. The test count is the one in README.md at publication time.
[*]Issues and pull requests are welcome under CONTRIBUTING.md.[/list]
```

## Byte budget

| Block | Estimated bytes |
|---|---:|
| Title and pitch | 200 |
| 6 inline images (banner + five section images) | 850 |
| Three bullets | 330 |
| 5 feature sections | 1,050 |
| Turn off, Performance, Runs alongside, Before you install | 750 |
| Links | 120 |
| Transparency | 900 |
| **Total** | **about 4,200 of the 8,000-byte description limit** |

The visible text should stay around 450 words because the images carry the explanation.

## Removal verification (completed)

Owner-reported removal check completed in a throwaway colony (2026-12-28). The removal sentence is now published in "Before you install".

## BBCode conversion note

The Workshop page renders Steam BBCode, not Markdown. When pasting: links become `[url=URL]text[/url]`, headings become `[h2]...[/h2]`, bullet lists become `[list][*]item[/list]`, and tables become `[table][tr][th]...[/th][/tr][tr][td]...[/td][/tr][/table]`. Horizontal rules become `[hr]`. The description limit is 8000 bytes of BBCode including tags.
