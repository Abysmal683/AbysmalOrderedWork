---
title: use-pawn-equipment-tab
owner: TBD
sources:
  - docs/how-to/use-pawn-equipment-tab.md
verified: 9ba4402
status: stale
---

# How to use the pawn Equipment tab

Last reviewed: **2026-12-14**.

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

- **Cells**: worn icon plus planned color/blocker. `P` marks a planned item that
  is not worn; `L` marks a forced/locked item.
- **Addable**: candidates for the current context. Category filter chips use
  expressive context-aware text ("Hand weapons", "Apparel", "Other items").
  With no cell selected it lists map apparel/weapons; selecting cells filters
  apparel; in Required a draft group lists candidate defs by category.
- **Weapons**: current primary weapon and its actions.
- **Summary**: effects of the currently worn apparel only.
- **Sets**: assigned sets by role. `Job` lists every WorkType with an assigned
  set; the current WorkType is marked `Active`.
- **Inventory**: Required and Personal (Actual) views, described below.

## Selection and visual language

All modules use the border-only visual language: default 1px border; hover 3px
green on top; selected 2px green; state 2px (primary/hand = gold `PrimaryState`,
forced = red + gold lock; compare = blue). The background never changes by
state. In Personal (Actual) view hover and state (primary, carried) are shown;
there is no selected state except on the `+` cell.

## Inventory views

### Personal (Actual)
Read-only printout of the pawn's current content: one card per carried identity.
Hover shows details; state borders mark primary items (gold) and carried items.
No editing there. `+` keeps showing the map-available options as before.

### Required
The assembling/arranging surface:
- Cards are groups (count, alternatives); drag to reorder the pawn order.
- Single click selects a card (selected border); clicking it again deselects.
  The old double-click interaction was removed. `Edit group` opens the group
  editor in the Equipment editor.
- `−` / `+` adjust the pawn override for that group (Shift x10, Ctrl x100,
  Ctrl+Shift x1000).
- `+` creates a temporary draft group and the workspace Addable lists candidate
  defs by category (no separate picker panel). Repeated clicks on `+` do not
  create more groups until the draft has at least one element; leaving the view
  or changing selection evaluates/cleans empty drafts.
- The header toggles **two panel views**:
  - **Group / Local**: the selected required cell's local list (alternatives
    with states disabled/extra/default and counts).
  - **Overrides**: every override — locks (primary lock, forced garments, hand
    groups) and pawn overrides/custom groups not coming from a set/tag
    requirement. Quick unlock and count adjust. Entries neither modified nor
    locked show clean with context ("from set: X" / "no override").
- If nothing is modified or locked, the overrides view shows the clean context.

The stock search prefers the best available quality, then the most intact copy,
then material value, then distance. Fixed/Dynamic inventory jobs are skipped
while the pawn is drafted.

## Forced and planned

- A **worn** item can be locked through vanilla `OutfitForcedHandler`.
- A **planned** item can be forced through Ordered Work overrides; it is not
  treated as worn.
- `P` means planned only. `L` means forced/locked.
- Removing a worn item queues a vanilla `RemoveApparel` job and only moves it to
  inventory after the job ends.

## Equip now

`Equip now` resolves every assigned role, not the selected set. It skips items
already worn/equipped and does not cancel a pawn's current work.

## Debugging

- Equipment debug category: see the mod logging settings.
- Runtime validation: `docs/how-to/validate-equipment-runtime.md`.
- If the workspace seems inconsistent, read
  `docs/explanation/equipment-technical-debt.md` before adding another cache.
