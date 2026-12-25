# Equipment editor: inventory groups as dynamic cells (T5)

## Status

Complete — implemented and user-confirmed at runtime (2026-12-24; no issues observed).

## Specs

S1. Remove the Primary/Weapon module from the editor; Inventory takes that space. The hand weapon is just a group marked EquipInHand inside inventory.

S2. The Added Global view becomes the cell grid of the set:
- Apparel cells exist always (like clothes cells).
- Inventory group cells are dynamic: they exist only while a group exists.
- A "+" cell adds a new inventory group (click on it creates a group and switches context).

S3. Clicking a cell opens its Local view (alternatives of that cell/group), instead of a single Local view of the whole inventory. Local per cell.

S4. Right-click on an inventory group cell opens a dynamic float menu: "Make primary" (only when the group can be a hand group: alternatives are hand-equippable) and "Delete". Right-click on apparel cells keeps current behaviour.

S5. Primary/hand is shown with the state color (yellow) on the cell instead of an "H" symbol. The Addable list filters to primary/hand equipment when that cell is the hand group.

S6. The global view = the set inventory cells (what the pawn will carry); Local = alternatives of the selected cell. Drag reorder of cells still drives the execution order.

S7. No whole-module hover over inventory; each cell has its own hover/selected/state using the border-only visual language (yellow state for primary).

## Tasks

T1. Remove DrawWeapon panel; Inventory panel takes the bottom area.
T2. Rework DrawAdded Global into the cell grid (apparel cells + dynamic inventory group cells + "+" cell) with per-cell hover/selected/state, drag reorder, right-click float menu (Make primary / Delete).
T3. Local view per cell: group alternatives list with priority drag, count, add via Available; apparel cell local as before.
T4. Primary via yellow state color; Addable filter to hand-equippable when hand group context.
T5. Localization, tests, verify.ps1, sync DLL, docs.

## Log

L1. User: remove primary module (inventory takes the space); Added view shows per-cell content with dynamic cells (created on +, edited on click, right-click float menu Make primary/Delete); primary shown by yellow state color instead of H; local view per cell; global view becomes the inventory; saving bug: inventory groups were wiped on save.

## Interaction decisions (user answers)

I1. Left click on a group cell = opens its Local view (edit alternatives/count), same as apparel cells.
I2. Double click on a group cell = make it primary (EquipInHand): if the group is hand-eligible (homogeneous, all alternatives hand-equippable), set primary and FIRST clear any other group's primary (auto-unique; leave room for future 2-hand mods). Double-click on an already-primary group = deselect (remove primary). If the group cannot be primary, show an alert (not silent).
I3. Right click on a group cell: if hand-eligible, open the float menu (Make primary / Remove primary + Delete); if not hand-eligible, go straight to the delete confirmation alert. Choosing Delete in the float menu also goes through the confirmation alert.
I4. No icon for primary: only the cell border state color marks it (yellow state). Use a dedicated UiColors constant `PrimaryState` (gold/amber, e.g. 0.95, 0.80, 0.30) — not WarningText.
I5. Second click on the selected (primary) state deselects it.

## Round 2 corrections (user after in-game test)

C1. Restore the Added Global view to a LIST (rows in ExecutionOrder order, #N, label, count controls for inventory groups, drag reorder, selection, hover, click opens Local). Remove the flow cell grid and the "+" add-group cell from Added Global. Inventory groups appear as list rows like any other entry (same properties: #N, drag, selection, hover). Adding belongs to the Inventory module (parent).
C2. Inventory module keeps the dynamic cell grid (apparel-like cells created per group + "+" cell; click opens Local; double-click primary; right-click float menu/delete confirm).
C3. Inventory Available/Addable: the 3 category filters are active in inventory context. Equipment filter shows clothes/equipment; when the selected cell is the primary (hand) group, the list filters to Primary only.
C4. Pawn personal inventory module (Required/Actual workspace): no changes in this round (specs come after editor refinement).
C5. Mannequin preview list ("Dressed as") becomes selectable: clicking an item selects/focuses the corresponding garment cell in the editor Cells module so the user can interact with it there. Use border-only hover/selected.
C6. Verify editor hover/selected coordinates: after the list restoration, confirm hover/selected capture the mouse position correctly (inside scrolled views, row/view-local rects) and fix any offset/misalignment.

## Round 3 corrections (user after in-game test)

R3-1. Global inventory row counter: the middle number must be centered in its own rect (not right-aligned next to the + button); spacing between −, value and + balanced. Visual cap: values above 99 show "99+" in the control; the tooltip shows the real count. The number grows from the center and the label keeps context.
R3-2. Global inventory group rows must behave like the other rows: a plain click (press+release without drag) on the row body (not on the counter buttons) opens Local mode for that cell, same as apparel rows.
R3-3. Mannequin preview: a full-body garment such as a burqa is drawn too high (as if anchored to the head). IsHeadApparel must treat only head-ONLY apparel as head layers (all bodyPartGroups are Head/FullHead/UpperHead); multi-area garments (head + torso/legs) are drawn at the body center like body apparel with their own graphic drawSize/drawOffset. Hats/head-only items must keep their current position.

## Implementation status

Complete — implemented and user-confirmed at runtime (2026-12-24; no issues observed).
Audited 2026-12-24 (suite 510, build/localization clean): implementation complete and user-confirmed at runtime; history preserved.

Implemented: dynamic inventory cells in the Inventory module (commit e91a508), round 2 restore Added Global list + inventory filters + selectable mannequin list + hover/selected coordinates (bd319ff), round 3 centered capped counters + group row click + burqa head fix (b68f763), then burqa fix reverted and count moved to the row enumeration cap 999+ (2c48910).
