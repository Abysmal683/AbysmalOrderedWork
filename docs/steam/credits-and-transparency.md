# Steam Workshop page copy

> **Paste-ready copy for the Steam Workshop page.** This file holds the page copy only: the page opens with the mod itself and closes with the declarations. The page renders Steam BBCode, and the whole description must stay under 8000 bytes, so paste only the page copy blocks below and never this guidance.

## Page order

1. `[h2]Ordered Work[/h2]` plus the one-line pitch.
2. Banner image.
3. Three bullets.
4. `[h2]How it works[/h2]` plus the diagram image.
5. Feature sections, each with one inline image: Order your work; Rules per colonist; Zones and safe zones; Equipment sets; Turn off what you don't need.
6. Performance.
7. Runs alongside your mods.
8. Before you install (RimWorld 1.7, Harmony, backup, throwaway colony, restart boundary).
9. Links (changelog, repository).
10. Credits and inspiration; Transparency.

Rule: nothing about licences, credits, AI assistance or disclaimers appears before "Before you install".

## Image placement

Steam shows images in two places: the item gallery (the interchangeable media carousel at the top of the page) carries most of the visual overview, and the description body carries `[img]URL[/img]` images that illustrate the section they sit in. An image is uploaded once to the item gallery and the description reuses the same URL inline, so nothing is uploaded twice.

| Shot file | Gallery | Inline section |
|---|---|---|
| `01-worktab-editor.png` | yes (hero, first gallery image) | - |
| `02-split-merge.png` | yes | Order your work |
| `03-order-action-word.png` | yes | Order your work (optional second) |
| `04-work-control.png` | yes | Rules per colonist |
| `05-zones.png` | yes | Zones and safe zones |
| `06-equipment-tab.png` | yes | Equipment sets |
| `07-set-editor.png` | yes | Equipment sets (optional second) |
| `08-mod-settings.png` | yes | Turn off what you don't need |
| how-it-works diagram (produced separately, not a capture) | - | How it works |
| banner (produced separately) | - | top of the page |
| `opt-*.png` optional shots | optional gallery | where relevant |

The Workshop item preview thumbnail is a separate `About/Preview.png` at 512x512, not a gallery image.

## Opening copy (mod-first)

```text
[h2]Ordered Work[/h2]
Who does what, when, and in the right gear: order your colony's work, give each colonist their own rules, and dress them for the job.

[list][*]Choose the exact order of your colony's work — split, merge and reorder jobs from a window instead of editing files.
[*]Give each colonist their own rules: which work is on, their daily schedule, hourly focus and safe zones.
[*]Dress colonists by work type: a set of gear per pawn, applied automatically.[/list]
```

## Feature sections (inline images)

```text
[h2]How it works[/h2]
Your order is written to a readable profile file; a restart refreshes the work definitions the game uses.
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

```text
[h2]Turn off what you don't need[/h2]
Every system has its own switch in Mod Settings — Equipment, Focus planning, Zones and Safe zones. Turn one off and its window disappears and stops acting, while your saved settings stay.
[img]URL[/img]
```

## Trust blocks

```text
[h2]Performance[/h2]
Work rules run on ticks and events, never per frame. The window refresh interval is yours to tune, and caches and logs stay bounded.
```

```text
[h2]Runs alongside your mods[/h2]
Work mods load first; passion-icon mods are detected softly; equipment sets keep unknown item names as text, so removing another mod doesn't break your saved sets.
```

```text
[h2]Before you install[/h2]
Requires RimWorld 1.7 and Harmony. Back up your save and try a throwaway colony first: this is an alpha, and a restart is when the work order you configure takes effect. The mod keeps its settings per save and writes nothing into the game's own work definitions.
```

Guidance (not for the page): no removal or safe-to-remove sentence is published until the check in `## Pending runtime verification before publishing removal wording` passes.

## Links

```text
[h2]Links[/h2]
[url=https://github.com/Abysmal683/OrderedWork]Source code, issues and full history[/url] · [url=https://github.com/Abysmal683/OrderedWork/blob/main/CHANGELOG.md]Changelog[/url]
```

## End-of-page block

### Credits and inspiration

The following mods and projects were consulted as design or interaction references only. No third-party code, DLLs or assets are bundled in Ordered Work.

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

The full reference list, including RimWorld 1.7, the decompiled reference (`josh-m/RW-Decompile`), Vanilla Skills Expanded, Alpha Skills, Passion On Level Up Plus and Harmony, is in `docs/reference/credits.md` in the repository.

### Transparency

```text
[h2]Transparency[/h2]
[list][*]Source code, issues and full history: https://github.com/Abysmal683/OrderedWork
[*]Built by Abysmal683 with AI assistance (el Gentleman, Organic Driven Development: specification-first tasks, test-first changes and a verification suite); every decision and review is the maintainer's.
[*]MIT licence for code and assets.
[*]No telemetry, no network access, no runtime downloads. Settings live in your own Config/OrderedWork folder, and per-save configuration travels with your save as JSON.
[*]It does not delete or rewrite vanilla work types or their jobs.
[*]Verify it yourself: read the history and run pwsh scripts/verify.ps1. The test count is the one in README.md at publication time.
[*]Issues and pull requests are welcome under CONTRIBUTING.md.[/list]
```

## Byte budget

| Block | Estimated bytes |
|---|---:|
| Title and pitch | 200 |
| 6 `[img]URL[/img]` | 850 |
| Three bullets | 330 |
| 5 feature sections | 1,050 |
| Turn off, Performance, Runs alongside, Before you install | 750 |
| Links | 120 |
| Transparency | 900 |
| **Total** | **about 4,200 of the 8,000-byte description limit** |

The visible text should stay around 450 words because the images carry the explanation.

## Pending runtime verification before publishing removal wording

1. With the mod active, save and quit.
2. Disable the mod and load the save.
3. Check the log is clean, the mod's tab is gone, and the work tab is back to its vanilla order.
4. Record the result here and only then add a removal line to "Before you install".

## BBCode conversion note

The Workshop page renders Steam BBCode, not Markdown. When pasting: links become `[url=URL]text[/url]`, headings become `[h2]...[/h2]`, bullet lists become `[list][*]item[/list]`, and tables become `[table][tr][th]...[/th][/tr][tr][td]...[/td][/tr][/table]`. Horizontal rules become `[hr]`. The description limit is 8000 bytes of BBCode including tags.
