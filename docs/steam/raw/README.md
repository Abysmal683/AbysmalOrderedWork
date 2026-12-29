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
- Capture each Config Mod tab scrolled to the top; the General tab shows the mod version.

## File naming

- Still images: `NN-shot-name.png` (JPEG only if PNG is unavailable).
- One capture per file, no annotations, no collages.
- Videos are optional: `NN-shot-name.mp4`, 1920x1080, 60 fps, no voice-over.

## Mandatory shots (10)

- `01-worktab-editor.png` - Work tab with the split/merge/order editor open, full screen (used for the thumbnail and banner).
- `02-split-merge.png` - one expanded WorkType with its WorkGivers split into columns, including the metadata columns (Action word visible), close crop.
- `03-order-action-word.png` - ordering state: Action word column, a work type marked `[hidden]`, the order action row (Apply / Cancel / Restore reference order, and `Reset WorkType colors` when a color override exists) and one pending two-step delete with Revert visible.
- `04-work-control.png` - Work Control tab for one pawn: work type list, schedule preset dropdown open, hourly focus grid.
- `05-zones-manager.png` - Zone Manager with a normal zone and a safe zone.
- `06-equipment-tab.png` - Pawn Equipment tab: mannequin, assigned set, coverage rows and the quality legend.
- `07-set-editor.png` - Equipment set editor with 5-6 items, assigned and unassigned states, gap cells.
- `09-config-equipment.png` - Config Mod Equipment tab: Equipment system master toggle and child controls, Quality colors swatches, Tags auto-import section, Global tag library section.
- `11-config-scheduler.png` - Config Mod Scheduler tab: Enable focus planning and Focus priority columns, Scheduler auto-import and Focus auto-import with the selected names list visible, and both global preset manager sections.
- `13-config-advanced.png` - Config Mod Advanced tab: Diagnostics log-category checkboxes, Config profiles section with its manager button, and Uninstall cleanup (`Clean up global files`, `Remove Abysmal Ordered Work data from this save`).

## Optional shots (14)

- `opt-tag-manager.png` - Global tag manager dialog with a few tags and one selected.
- `opt-schedule-editor.png` - Global Scheduler preset editor with the 24-hour grid painted in two colors.
- `opt-focus-editor.png` - Global Focus preset editor with ordered WorkType rows and its hour grid.
- `opt-config-profiles.png` - Global config profiles dialog listing two or three named snapshots with dates.
- `opt-export-validation.png` - Export/save name dialog with an invalid name: red border, disabled action and the existing-name hint.
- `opt-color-wheel.png` - the shared color wheel open from a WorkType color swatch.
- `opt-worktype-clothing-picker.png` - WorkType clothing tag picker open with a missing-name warning row.
- `opt-gizmo-menu.png` - equipment gizmo context menu on a pawn.
- `opt-inspect-tab.png` - pawn inspect pane with the mod tab.
- `opt-auto-import-list.png` - auto-import set to List with the Add... picker open.
- `opt-missing-def.png` - an equipment set or imported profile after removing another mod, showing the unknown def name kept as text.
- `opt-cleanup.png` - Advanced Uninstall cleanup confirmation with the backup notice.
- `opt-config-general.png` - Config Mod General tab (lowest value of the six tabs; optional gallery).
- `opt-colony-context.png` - a colony/gameplay shot showing the mod in context (optional, useful as a banner background or gallery context).

## Scenario baseline

Throwaway colony in English (same session setup as above) with:

- 3 pawns.
- One WorkType with 4 WorkGivers, one split, one giver with an edited Action word and one work type
  marked `[hidden]`.
- One schedule preset and hourly focus set.
- One normal zone and one safe zone.
- One equipment set (helmet, armor, weapon) plus loose items of poor/normal/excellent/masterwork
  quality.
- One global equipment tag next to a local one.
- One global Scheduler preset and one global Focus preset.
- One saved global config profile.
- At least one color override on a quality slot, one WorkType color and one skill capacity border
  color so the reset buttons appear.
- Tags auto-import set to List with two or three selected names.

## Where the outputs go

- Composed 640 px PNGs land in `docs/steam/final/` (created later).
- The Workshop item preview is `About/Preview.png` at 512x512, and changing it requires
  re-uploading the mod. `About/Preview.png` is not in the repository yet and is composed from
  the hero capture.
- The in-game mod list icon is a separate `About/ModIcon.png` at 32x32.

## Gallery order

Upload the gallery in this order (impact first, settings last):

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
11. how-it-works diagram
12. `opt-config-general.png` (only if you want a full settings sweep)

## Where each shot goes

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

## Exclusions

- Never include this folder in the Steam Workshop upload: exclude `docs/`, `Source/`, `Tests/`,
  `scripts/` and `odd/` from the uploaded package.
- Do not include saves, `Config/AbysmalOrderedWork` files or personal data in captures.
