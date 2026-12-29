# Steam Workshop final assets

Composed, publish-ready images for the Steam Workshop page: gallery copies, inline description
images and the item preview. Built locally from the raw captures in `docs/steam/raw/`; the raw
captures stay untracked and are never edited.

## Folder layout

| Path | Contents |
|---|---|
| `gallery/` | 16 PNG at 1920x1080, the workshop item gallery; upload order is documented in `../raw/README.md` and the file-to-raw-source mapping in `gallery/README.md`. |
| `inline/` | 6 images at 640 px wide, one per description section (banner plus five section images); each carries a one-line English caption. |
| `Preview.png` | 512x512 item preview, also copied to `About/Preview.png` as the Workshop item preview. |

## Publication package

| File | Contents |
|---|---|
| `workshop-description.bbcode` | Paste-ready Workshop description page, assembled from the verified copy blocks in `../credits-and-transparency.md`. |
| `workshop-metadata.md` | Publish checklist: item facts, required items, description tokens, gallery order, preview, tags, languages, visibility and change notes. |
| `workshop-changenotes.txt` | First-publication change notes, plain text for the Steam change notes field. |

Token -> asset map: `__BANNER_URL__` -> `inline/banner.png`; `__HOW_IT_WORKS_URL__` -> `inline/how-it-works.png`; `__02_SPLIT_MERGE_URL__` -> `inline/02-split-merge.png`; `__04_WORK_CONTROL_URL__` -> `inline/04-work-control.png`; `__05_ZONES_MANAGER_URL__` -> `inline/05-zones-manager.png`; `__06_EQUIPMENT_TAB_URL__` -> `inline/06-equipment-tab.png`.

The six tokens are placeholders: replace each one with the URL Steam gives the uploaded image before pasting the page into the Workshop description. No token stays in the published page.

## Inline mapping

| Inline file | Size | Description section |
|---|---|---|
| `inline/banner.png` | 640x160 | top of the page |
| `inline/how-it-works.png` | 640x380 | How it works |
| `inline/02-split-merge.png` | 640x335 | Order your work |
| `inline/04-work-control.png` | 640x422 | Rules per colonist |
| `inline/05-zones-manager.png` | 640x386 | Zones and safe zones |
| `inline/06-equipment-tab.png` | 640x441 | Equipment sets |

## Notes

- `gallery/13-config-advanced.png` is masked: the local Windows path is replaced with
  `<RimWorld config folder>` in three lines. Everything else in the gallery is a byte-identical
  copy of its raw source.
- Captures keep the author's Spanish work-type and set names.
- The banner shows the public name Abysmal Ordered Work and 0.3.0: kicker ABYSMAL + ORDERED WORK,
  meta line 0.3.0 - requires Abysmal Framework, plus an ordered priority-list motif (numbers,
  decreasing coloured bars and drag handles) kept clear of the subtitle.
- The how-it-works diagram is laid out in rows: You shape / It is saved / It applies, with a
  family-friendly footer naming Abysmal Ordered Work.
- `Preview.png` shows the public name Abysmal Ordered Work and 0.3.0 (ABYSMAL / ORDERED WORK /
  RimWorld 1.7 - Abysmal Framework - 0.3.0).
- Inline images carry a one-line English caption composed into the image.
- Sizes: inline images are 640 px wide, the preview is 512x512.

## File sizes (KB)

| File | KB |
|---|---:|
| `inline/banner.png` | 12.0 |
| `inline/how-it-works.png` | 31.2 |
| `inline/02-split-merge.png` | 82.1 |
| `inline/04-work-control.png` | 86.5 |
| `inline/05-zones-manager.png` | 38.3 |
| `inline/06-equipment-tab.png` | 122.2 |
| `Preview.png` | 96.5 |
| `gallery/13-config-advanced.png` | 1571.0 |

`About/Preview.png` is the same 512x512 file as `Preview.png` (96.5 KB once synced from it).
