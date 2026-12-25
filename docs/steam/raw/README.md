# Steam Workshop raw captures

## Purpose

This folder is the drop workspace for raw, unannotated gameplay captures that feed the Steam
Workshop page presentation. Composed 640 px infographics are built later from these files.

Nothing in this folder is mod content, and nothing in this folder ships in the mod.

## Before you capture (session setup)

Start every capture session with this baseline, so all images look consistent on the page:

- Window resolution: 1920x1080 (2560x1440 preferred when the monitor allows).
- UI Scale: 1.0-1.25.
- Game language: English.
- Disable the learning helper, tutorial popups and notifications.
- Dev mode off when capturing.
- Capture while the game is paused, in daylight.
- Use a throwaway colony, never the main save.
- Capture at native resolution and crop later, never upscale.

## File naming

- Still images: `NN-shot-name.png` (JPEG only if PNG is unavailable).
- One capture per file, no annotations, no collages.
- Videos are optional: `NN-shot-name.mp4`, 1920x1080, 60 fps, no voice-over.

## Mandatory shots (8)

- `01-worktab-editor.png` - Work tab with the split/merge/order editor open, full screen (used for the thumbnail and banner).
- `02-split-merge.png` - one expanded WorkType with its WorkGivers split into columns, close crop.
- `03-order-action-word.png` - ordering state showing the Action word column and one pending delete with the Revert button visible.
- `04-work-control.png` - Work Control tab for one pawn: work type list, schedule preset dropdown open, hourly focus grid.
- `05-zones.png` - Zone Manager with a normal zone and a safe zone.
- `06-equipment-tab.png` - Pawn Equipment tab: mannequin, assigned set, coverage rows and the quality legend.
- `07-set-editor.png` - Equipment set editor with 5-6 items, assigned and unassigned states, gap cells.
- `08-mod-settings.png` - Mod Settings General and Equipment tabs showing quality color swatches (or WorkType with capacity border colors).

## Optional shots (6)

- `opt-tag-library.png` - global tag library dialog with the tag editor open.
- `opt-export-validation.png` - export/save dialog with a validation error, red border and disabled actions.
- `opt-gizmo-menu.png` - equipment gizmo context menu on a pawn.
- `opt-inspect-tab.png` - pawn inspect pane with the mod tab.
- `opt-auto-import.png` - General tab with auto-import set to List and the template warning tooltip.
- `opt-missing-def.png` - unknown defNames kept after a mod is removed.

## Scenario baseline

All mandatory and optional shots come from one throwaway colony set up like this:

- 3 pawns.
- One WorkType with 4 WorkGivers and one split.
- One schedule preset, with hourly focus set.
- One normal zone and one safe zone.
- One equipment set (helmet, armor, weapon) plus loose items of poor/normal/excellent/masterwork
  quality for the quality colors.
- One global equipment tag next to the local one.

## Where the outputs go

- Composed 640 px PNGs land in `docs/steam/final/` (created later).
- The Workshop item preview is `About/Preview.png` at 512x512, and changing it requires
  re-uploading the mod.
- The in-game mod list icon is a separate `About/ModIcon.png` at 32x32.

## Where each shot goes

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

## Exclusions

- Never include this folder in the Steam Workshop upload: exclude `docs/`, `Source/`, `Tests/`,
  `scripts/` and `odd/` from the uploaded package.
- Do not include saves, `Config/OrderedWork` files or personal data in captures.
