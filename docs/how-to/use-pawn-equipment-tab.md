---
title: use-pawn-equipment-tab
owner: TBD
sources:
  - docs/how-to/use-pawn-equipment-tab.md
verified: 9ba4402
status: stale
---

# How to use the pawn Equipment tab

Last reviewed: **2026-12-29** (measures-aesthetics T5/T6: quality color backgrounds in clothing/equipment views, configurable palette; suite 363; quality cell background refinement tints covered Equipment cells by worn quality with reserved yellow, empty default and updated `CellsLegendWorn` copy; suite 367; the user approved the equipment cell color result (“aprobado se ve muy lindo”); measures-aesthetics T4 clamps Equipment Editor and picker/material dialogs to screen bounds with shared row caps; suite 370; clipboard-scheduler-equipment T2 adds the session-only `Clipboard` button beside the `Sets` title with `Copy sets`/`Replace sets`; suite 518; emergency equipment intent API activates Emergency sets while drafted OR with external runtime intent via `EquipmentEmergencyApi`, no UI or persistence; suite 524).

## Open it

1. Select a pawn.
2. Open `Details`.
3. Open the `Equipment` tab.
4. You can also use the pawn inspect-pane `Profile` tab or the Equipment gizmo
   right-click menu.

## Layout

```text
[ header: portrait, weight/carrying, active Work/set ]
[ Cells        ] [ Addable ] [ Sets    ]
[ Weapons      ] [ Summary ] [         ]
[ Inventory    ] [         ] [         ]
```

- **Cells**: worn icon plus quality-tinted background for covered cells (worn piece quality; default card when no quality, no green fill); reserved/blocked cells without a worn piece stay yellow and empty cells use the default card background. `P` marks a planned item that
  is not worn; `L` marks a forced/locked item. The Cells legend describes quality color = covered, yellow = reserved/blocked, gray/default = empty and `L` = forced.
- **Addable**: candidates for the current context. Category filter chips use
  expressive context-aware text ("Hand weapons", "Apparel", "Other items").
  With no cell selected it lists map apparel/weapons; selecting cells filters
  apparel; in Required a draft group lists candidate defs by category.
- **Weapons**: current primary weapon and its actions.
- **Summary**: effects of the currently worn apparel only.
- **Sets**: assigned sets by role. `Job` lists every WorkType with an assigned
  set; the current WorkType is marked `Active`. A `Clipboard` button sits beside
  the `Sets` title; open it to `Copy sets` from the current colonist or `Replace sets`
  onto the current colonist (described below).
- **Inventory**: Required and Personal (Actual) views, described below.

## Copy and replace sets

1. Select the source colonist and open `Details` → `Equipment`.
2. Click `Clipboard` beside `Sets` and choose `Copy sets`.
3. Select the target colonist, open `Details` → `Equipment`, and choose
   `Clipboard` → `Replace sets`.

Copy captures the Mandatory, Emergency and Default (Principal) role lists with
their order; it does not copy WorkType assignments because that map is global and
shared. Replace overwrites those three role lists on the open colonist exactly,
including clearing a role when the copied role list is empty. Only set ids that
still exist in the local set list are applied; missing/dangling ids are skipped
in order and the localized copy/replace message names the source/target and the
omitted count when any were skipped. The clipboard lives only for the current
session and never changes set definitions, the local library, inventory
overrides, other pawns, or the shared WorkType→set map.

## Quality colors

Quality is recognizable at a glance through opaque quality-tinted card backgrounds and colored quality text. The palette has seven built-in readable slots (Awful muted gray, Poor brown, Normal light, Good green, Excellent blue, Masterwork purple, Legendary gold) and deterministic golden-angle HSV defaults for extra slots >= 7, all lightened for dark-panel readability:

- **Cells (Equipment workspace)**: covered cells tint the background with the worn piece's quality color (default `UiColors.Card` when the piece has no quality; no green fill); reserved/blocked cells without a worn piece stay yellow and empty cells stay default; selection/hover/forced borders are unchanged.
- **Worn apparel rows**: the row background is tinted by the item's quality and the quality line stays colored.
- **Weapons**: the primary weapon card background is tinted by the primary/pending item's quality and the quality text stays colored.
- **Addable**: candidate rows with an actual Thing quality tint the row background and color the quality details line; no-quality items and non-quality details such as Required group category labels stay on the default card background.
- **Personal (Actual) inventory cards**: entries with quality tint the card background; the tooltip quality text is unchanged.
- **Metadata Detail**: the quality value line uses the selected preview color and the Quality preview button is tinted with the matching quality color (no dot).
- **Expected/Required plan cards** have no concrete Thing quality and stay on the default `UiColors.Card` background.

Backgrounds blend the quality color into the card color without changing existing border/hover/selection/state colors or count/forced/icon/text layout; no dot or badge reserves remain. Colors come from `QualityColorRules` defaults plus optional `AbysmalOrderedWorkSettings.qualityColors` overrides edited in Config Mod → Equipment → `Quality colors` (click a swatch with either mouse button for the shared color wheel, `Reset quality colors` clears all overrides; changes apply live, and extra stored slots appear below the enum qualities).

## Selection and visual language

All modules use the border-only visual language: default 1px border; hover 3px
green on top; selected 2px green; state 2px (primary/hand = gold `PrimaryState`,
forced = red + gold lock; compare = blue). The background never changes by
state. In Personal (Actual) view hover and state (primary, carried) are shown;
there is no selected state except on the `+` cell.

## Inventory views

### Personal (Actual)
Read-only printout of the pawn.s current content: one card per carried identity. Hover shows details; border state colors mark equipped (gold), carried (blue), forced-not-equipped-available (red), equipped-mismatch (orange). No editing there. `+` keeps showing the map-available options as before.

### Required
The assembling/arranging surface:
- Cards are groups (count, alternatives); drag to reorder the pawn order.
- Single click selects a card (selected border); clicking it again deselects.
  The old double-click interaction was removed. `Edit group` opens the group
  editor in the Equipment editor.
- `−` / `+` adjust the pawn override for that group (Shift x10, Ctrl x100, Ctrl+Shift x1000); a set/tag group can be decreased down to zero (negative override created).
- `+` creates a temporary draft group at the END of the cells (selected and interactive so it can keep expanding) and the workspace Addable lists ALL candidate defs (no tag/category filter; defs already in a group are marked). Repeated clicks on `+` do not create more groups until the draft has at least one element; leaving the view or changing selection evaluates/cleans empty drafts.
- Selecting any Required card loads its override into the **Sets module Overrides area** (no panel inside Required). The Sets Overrides area is a small Local/Global switchable list with search: Local shows the selected Required cell.s local list (alternatives and states); Global shows every override: locks (primary lock, forced garments, hand groups) and pawn overrides/custom groups not from a set/tag requirement, with quick unlock and count adjust. Clean entries show context ("from set: X" / "no override").

The stock search prefers the best available quality, then the most intact copy,
then material value, then distance. Fixed/Dynamic inventory jobs are skipped
while the pawn is drafted.

## Forced and planned

- A **worn** item can be locked through vanilla `OutfitForcedHandler`.
- A **planned** item can be forced through Abysmal Ordered Work overrides; it is not
  treated as worn.
- `P` means planned only. `L` means forced/locked.
- Removing a worn item queues a vanilla `RemoveApparel` job and only moves it to
  inventory after the job ends.

## Equip now

`Equip now` resolves every assigned role, not the selected set. It skips items
already worn/equipped and does not cancel a pawn's current work.

## Emergency sets without draft

Emergency sets remain active while the pawn is drafted, and other mods can also
activate them on an undrafted pawn through the public runtime/session-only
`EquipmentEmergencyApi` in `AbysmalOrderedWork.Services` (for example the Security
mod). Effective Emergency is vanilla draft OR external intent; automatic
dressing uses the existing 180-tick autonomy pass and pre-work hook, and
clearing intent returns to normal planning. There is no UI toggle and intent is
not saved; mods must reapply it after load. See
[equipment-intent-api.md](../reference/equipment-intent-api.md).

## Debugging

- Equipment debug category: see the mod logging settings.
- Runtime validation: `docs/how-to/validate-equipment-runtime.md`.
- If the workspace seems inconsistent, read
  `docs/explanation/equipment-technical-debt.md` before adding another cache.

## Round 4 adjustments (pawn inventory)

- Personal (Actual): border colors: equipped = yellow; carried in hand (carry tracker) = blue; inventory items = default gray; forced but not equipped = red; equipped mismatch = orange.
- Required: every entry is selectable (including phantom/ghost primary and forced). Click a local row/override opens the group; right-click on Required cards shows only Info card, Delete, Open group.
- Phantom primary (equipped primary not in a group): +/- creates a hand group naturally so it can be increased/decreased.
- Force primary menu: Force; if a forced weapon exists, Unforce; both when the forced one is a different weapon.
- Addable in Required toggles: click adds the def to the selected group, second click removes it.
- Sets Overrides module: Local = drag list of the selected cell's alternatives (priority drag, one-click delete, icon/name/current/expected count, multiline source rows, +/-); Global auto-selected when nothing is selected in Required, defined rows with click-to-remove for forced locks/overrides.
- Empty/disabled groups remain selectable.

## Round 6 adjustments (local list, selection, tag override, Addable marks)

- Required card click: left click selects the clicked card's own group (fixed: only the first card was selectable).
- Tag/set groups are never edited from the pawn tab: adding/removing defs on a tag group is a per-pawn list override (persisted as pawn override records), honored by execution, Clean and dressing while the set contribution stays intact.
- Local list (Sets -> Overrides -> Local): rows show icon, name, current count; small header with group name + origin, Expected/Actual and +/-; Edit group button removed; own groups drag to reorder (tag rows fixed order) with drag ghost; right-click = Info card + Deactivate (tag, red override, reversible) or Delete alternative (own group) / Delete tag extra.
- Tag rows never disappear: red = removed from list, blue = added extra, near-black = deactivated by higher-priority group, yellow = active/fulfilling (excess lights only Clean-protected defs).
- Hand tag groups (EquipInHand) restrict Personal Local to hand-equippable weapons.
- Required red border also when a tag group list is not pure (extra/removed defs), in addition to count overrides.
- Addable dots always shown: yellow in its group, blue added extra, red removed from tag list (re-addable), gray in another higher-priority group / elsewhere.

## Round 7 adjustments

- Tag groups are reorderable by per-pawn override (`inventoryGroupOrder`); removing a def hides it from the pawn Local list and keeps it deactivated by the pawn; adding appends it at the end of the list; the group counts as overridden when its list/order differs from the set/tag list.
- Double click on a Local row runs the same remove/deactivate action as right-click.
- Addable dots and rows refresh after Editor and override changes; color hierarchy: red (deactivated naturally or by override/another group) > yellow (active in its group / Clean-protected) > blue (added extra) > gray (default).
- Global overrides view: hover-only rows (no selected), two-line rows with icon, case label and action buttons only when meaningful (count +/-), tooltip with case detail and consequences; locks section shows only real user locks (primary lock, forced apparel); single click focuses the case (apparel cell, inventory group, primary weapon); remove via double click or right-click (Info card + Remove/Unlock); the no-override section is removed.

## Round 8 adjustments (group labels, local header, drag preview)

- Required group cards and the Local group header name the group by its owner: the owning set name for a set/tag group, a localized `Custom group` label for pawn-owned groups, or the def label for phantom/equipped-primary entries. The first alternative name is no longer used as the group label. Long names are ellipsized and get a tooltip.
- The Local group header prints one datum per line — origin (`set: X` / `pawn group` / `equipped primary`), `Expected: N`, `Actual: N`, plus `Hand group`, `disabled` or `extra` when they apply — so long names and counts stay readable. Each truncated line carries its own tooltip.
- Drag destinations in Required cards and the pawn Local list use the shared destination preview. The `Show apparel drag slot body` mod setting (`AbysmalOrderedWorkSettings.equipmentApparelDragGap`, default on) draws a phantom slot body and shifts the following rows to open a real gap; off draws only the insertion line. See `docs/explanation/equipment-drag-model.md`.

## Round 15 adjustments (exact drag ghost, lifted source)

- Dragging a Required card or Local row in body mode lifts (hides) the dragged source item while the phantom gap takes its slot; with the setting off (line mode) the source stays visible.
- The floating drag card mirrors the real Required card or Local row (icon, name, count, priority/state badge) through the `UiDragGhost.DrawFloating` preview hook instead of a generic label.
